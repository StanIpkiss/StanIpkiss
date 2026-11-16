using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Ranch > Carte > Supprimer les sapins sur les routes et trottoirs » (2026-11-10, Benjamin : « les sapins sur les routes
    // faut les supp »). D'où ils viennent : les petits arbres ronds de rue de Beckwood (2nd Street, avenues : groupe « Mobilier ») sont
    // devenus des sapins avec NatureCarte (2026-11-06, « les arbres ronds deviennent des sapins »), qui ne faisait pas la différence avec
    // la forêt.
    // Sur la scène ouverte, SUPPRIME chaque sapin (prefab Sapin_…, caché ou non) :
    //  - rangé dans un groupe « Mobilier » (les arbres de rue d'un générateur de ville), ou
    //  - l'arbre du jardin d'une maison (« Lot » du « Quartier résidentiel » ; Benjamin : « ils sont toujours devant ou à côté des
    //    maisons résidentielles »), ou
    //  - dont le pied repose sur une route, une rue, un trottoir, une ruelle, un passage, une jonction, un parking (le plus haut collider
    //    sous le tronc, à 1,5 m près de sa base, porte l'un de ces noms, ou l'un de ses parents).
    // Les forêts, les jardins et le parc ne sont pas touchés. Copie du fichier de la scène avant
    // (Sauvegardes/<scène>-avant-sapins-routes.unity) ; Ctrl+Z annule ; la console donne le compte. Benjamin enregistre (Ctrl+S).
    public static partial class ConstructeurScene
    {
        static readonly Regex NomDeVoie = new Regex(@"\b(route|routes|rue|ruelle|trottoir|trottoirs|street|avenue|chauss[ée]e|jonction\d*|passage|parking|carrefour)\b",
            RegexOptions.IgnoreCase);

        [OutilRanch("Ranch/Carte/Supprimer les sapins sur les routes et trottoirs")]
        public static void SupprimerSapinsSurLesRoutes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Sapins : sortir du mode Play d'abord."); return; }
            var scene = EditorSceneManager.GetActiveScene();

            // les sapins de la scène (racines d'instance des prefabs Sapin_…, cachés compris)
            var sapins = new List<GameObject>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var go = t.gameObject;
                if (go.scene != scene || !PrefabUtility.IsOutermostPrefabInstanceRoot(go)) continue;
                string chemin = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
                if (!string.IsNullOrEmpty(chemin) && Path.GetFileNameWithoutExtension(chemin).StartsWith("Sapin_")) sapins.Add(go);
            }

            Physics.SyncTransforms();
            var aSupprimer = new List<GameObject>();
            int parMobilier = 0, parJardin = 0, parVoie = 0;
            var surfaces = new Dictionary<string, int>();
            foreach (var s in sapins)
            {
                if (DansUnGroupe(s.transform, "Mobilier")) { aSupprimer.Add(s); parMobilier++; continue; }
                if (ArbreDeJardin(s.transform)) { aSupprimer.Add(s); parJardin++; continue; }
                string voie = VoieSous(s.transform);
                if (voie == null) continue;
                aSupprimer.Add(s);
                parVoie++;
                surfaces[voie] = surfaces.TryGetValue(voie, out int n) ? n + 1 : 1;
            }

            if (aSupprimer.Count == 0) { Debug.Log($"Sapins : aucun sapin sur une route ou un trottoir ({sapins.Count} sapins regardés)."); return; }

            string copie = $"Sauvegardes/{scene.name}-avant-sapins-routes.unity";
            if (!string.IsNullOrEmpty(scene.path) && File.Exists(scene.path))
            {
                Directory.CreateDirectory("Sauvegardes");
                File.Copy(scene.path, copie, true);
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Supprimer les sapins sur les routes");
            int groupe = Undo.GetCurrentGroup();
            foreach (var s in aSupprimer) if (s) Undo.DestroyObjectImmediate(s);
            Undo.CollapseUndoOperations(groupe);
            EditorSceneManager.MarkSceneDirty(scene);
            // les feuilles mortes sont une image du sol faite autour des arbres : refaite sans eux (sinon le tapis reste là où ils étaient)
            string feuilles = CarteFeuillesAutomne();
            if (!string.IsNullOrEmpty(feuilles)) Debug.Log("Sapins : feuilles mortes : " + feuilles);

            var detail = new List<string>();
            foreach (var kv in surfaces) detail.Add($"{kv.Key} : {kv.Value}");
            Debug.Log($"Sapins : {aSupprimer.Count} supprimés sur {sapins.Count} ({parMobilier} arbres de rue de la ville, {parJardin} devant les maisons, {parVoie} posés sur une voie" +
                      (detail.Count > 0 ? $" — {string.Join(", ", detail)}" : "") + $"). Copie de la scène d'avant : {copie}. Ctrl+Z pour annuler ; " +
                      "enregistrer la scène (Ctrl+S).");
        }

        // Après avoir supprimé ou déplacé des arbres à la main : le tapis de feuilles d'automne refait autour des arbres actifs.
        [OutilRanch("Ranch/Carte/Refaire les feuilles mortes autour des arbres")]
        static void MenuFeuillesMortes()
        {
            string bilan = CarteFeuillesAutomne();
            Debug.Log("Feuilles mortes : " + (string.IsNullOrEmpty(bilan) ? "refaites autour des arbres actifs." : bilan));
        }

        static bool DansUnGroupe(Transform t, string nom)
        {
            for (var p = t.parent; p; p = p.parent) if (p.name == nom) return true;
            return false;
        }

        // L'arbre du jardin d'une maison du quartier résidentiel (un « Lot » sur deux ou presque en a un, devant la maison).
        static bool ArbreDeJardin(Transform t) => DansUnGroupe(t, "Lot") && DansUnGroupe(t, "Quartier résidentiel");

        // Le nom de la voie (route, trottoir…) sur laquelle repose le pied de ce sapin ; null si ce n'en est pas une.
        static string VoieSous(Transform sapin)
        {
            Vector3 pied = sapin.position;
            RaycastHit? dessus = null;
            foreach (var h in Physics.RaycastAll(pied + Vector3.up * 1.5f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(sapin)) continue;            // le sapin lui-même
                if (dessus == null || h.point.y > dessus.Value.point.y) dessus = h;
            }
            if (dessus == null) return null;
            for (var p = dessus.Value.collider.transform; p; p = p.parent)
            {
                var m = NomDeVoie.Match(p.name);
                if (m.Success) return m.Value.ToLowerInvariant();
            }
            return null;
        }
    }
}
