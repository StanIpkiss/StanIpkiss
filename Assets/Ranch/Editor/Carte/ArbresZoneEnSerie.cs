using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ranch.Editeur
{
    using Arbre = ForetDesCollinesDonnees.Arbre;

    // LES ARBRES DE LA ZONE EN SÉRIE (2026-12-08, Benjamin : « tu peux optimiser ? » → « arbres de la zone », Docs/Performances.md) : les arbres
    // qui restent dans le terrain (ceux de la zone jouable, les collines sont déjà dans « Forêt des collines ») sont dessinés par ForetDesCollines,
    // comme les sapins du pied des collines : MÊMES prefabs, mêmes niveaux de détail aux mêmes distances, même vent, mêmes saisons, même neige.
    // Le processeur ne traite plus chaque arbre à chaque image (mesuré : ~6 ms au ranch pour les arbres de la zone).
    // Les capsules des troncs (« Arbres du terrain (collisions) ») restent : on bute toujours dedans.
    // « Dessiner en série » : copie du terrain et des scènes dans Sauvegardes/ArbresZone_<date>/ ; données Genere/Carte/ArbresZone.asset ;
    // le terrain n'a plus d'arbres ; chaque scène du terrain reçoit l'objet « Arbres de la zone (en série) ». Rejouable (défait d'abord).
    // « Remettre » : les arbres reviennent dans le terrain (pour les peindre ou les gommer à la main), l'objet est retiré des scènes.
    // Les outils qui changent les arbres du terrain (gomme, peuplement…) le refusent tant que les arbres sont en série.
    public static partial class ConstructeurScene
    {
        const string CheminDonneesArbresZone = DossierCarte + "/ArbresZone.asset";
        const string NomArbresZone = "Arbres de la zone (en série)";
        const string FichierDernierArbresZone = "Sauvegardes/ArbresZone-dernier.txt";
        // côté des cases (m) : plus petit que dans les collines, le joueur est au milieu de ces arbres
        const float CoteArbresZone = 16f;

        public static bool ArbresZoneEnSerieActifs => LireReleveArbresZone(out _) != null;

        // Pour les outils qui changent les arbres du terrain : vrai (et un message) si les arbres de la zone sont en série.
        internal static bool RefuserSiArbresZoneEnSerie(string outil)
        {
            if (!ArbresZoneEnSerieActifs) return false;
            EditorUtility.DisplayDialog(outil, "Les arbres de la zone sont dessinés en série : ils ne sont plus dans le terrain.\n\n" +
                                               "Lance d'abord « Arbres de la zone : remettre dans le terrain », fais ton travail, puis « Arbres de la zone : dessiner en série ».", "OK");
            return true;
        }

        [OutilRanch("Ranch/Carte/Arbres de la zone : dessiner en série (plus d'images par seconde)")]
        static void MenuArbresZoneEnSerie()
        {
            if (ArreterLePlayPuis(MenuArbresZoneEnSerie)) return;
            var terrain = TerrainJeu.Principal;
            string cheminRelief = DossierCarte + "/Relief.asset";
            if (!terrain || !terrain.terrainData || AssetDatabase.GetAssetPath(terrain.terrainData) != cheminRelief)
            {
                EditorUtility.DisplayDialog("Arbres de la zone", "Ouvre la carte principale (le terrain « Relief ») d'abord.", "OK");
                return;
            }
            var scenes = ScenesDuTerrain(cheminRelief);
            if (!EditorUtility.DisplayDialog("Arbres de la zone",
                    "Les arbres du terrain (la zone de jeu) sont dessinés en série : les mêmes sapins, les mêmes détails selon la distance, les mêmes collisions. " +
                    "Ils quittent le terrain ; l'objet « " + NomArbresZone + " » est posé dans les scènes qui utilisent ce terrain :\n\n" +
                    string.Join("\n", scenes.Select(Path.GetFileNameWithoutExtension)) +
                    "\n\nCopie du terrain et de ces scènes avant, dans Sauvegardes/. « Arbres de la zone : remettre dans le terrain » défait tout. Les scènes sont enregistrées.",
                    "Dessiner en série", "Annuler")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var principale = SceneManager.GetActiveScene();
            var donnees = terrain.terrainData;
            Vector3 origine = terrain.transform.position;
            try
            {
                // 0. la pose d'avant, défaite (ses arbres remis) ; puis la copie
                EditorUtility.DisplayProgressBar("Arbres de la zone", "Copie du terrain et des scènes", 0.05f);
                int remis = RemettreSapinsDansTerrain(donnees, LireReleveArbresZone(out _));
                string dossier = $"Sauvegardes/ArbresZone_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}";
                Directory.CreateDirectory(dossier);
                AssetDatabase.SaveAssets();
                File.Copy(cheminRelief, Path.Combine(dossier, "Relief.asset"), true);
                foreach (var s in scenes) File.Copy(s, Path.Combine(dossier, Path.GetFileName(s)), true);

                // 1. les données : tous les arbres qui restent dans le terrain
                EditorUtility.DisplayProgressBar("Arbres de la zone", "Les arbres", 0.3f);
                var instances = donnees.treeInstances;
                var arbres = instances.Select(a => ForetCollines.DuTerrain(donnees, origine, a)).ToArray();
                var serie = ConstruireArbresZone(arbres, donnees.treePrototypes);

                // 2. le terrain sans ses arbres (relevé d'abord : « remettre » les rend)
                EditorUtility.DisplayProgressBar("Arbres de la zone", "Le terrain", 0.6f);
                var releve = new ReleveForet { terrain = cheminRelief };
                foreach (var a in instances)
                    releve.sapins.Add(new SapinRetire
                    {
                        position = a.position, largeur = a.widthScale, hauteur = a.heightScale, rotation = a.rotation, sorte = a.prototypeIndex,
                        couleur = a.color, couleurLumiere = a.lightmapColor,
                    });
                File.WriteAllText(Path.Combine(dossier, "arbres-zone.json"), JsonUtility.ToJson(releve));
                File.WriteAllText(FichierDernierArbresZone, dossier);
                donnees.SetTreeInstances(new TreeInstance[0], false);
                terrain.Flush();
                EditorUtility.SetDirty(donnees);
                AssetDatabase.SaveAssets();

                // 3. chaque scène du terrain : l'objet qui les dessine (les capsules des troncs ne bougent pas)
                var bilans = new List<string>();
                for (int k = 0; k < scenes.Count; k++)
                {
                    EditorUtility.DisplayProgressBar("Arbres de la zone", $"Scène {Path.GetFileNameWithoutExtension(scenes[k])}", 0.7f + 0.28f * k / scenes.Count);
                    bilans.Add(DansChaqueScene(scenes[k], sc => PoserArbresZoneDansScene(sc, serie)));
                }
                EditorSceneManager.SetActiveScene(principale);

                string bilan = $"Arbres de la zone en série ({DateTime.Now:yyyy-MM-dd HH:mm:ss}) : {arbres.Length} arbres sortis du terrain" +
                               (remis > 0 ? $" ({remis} remis d'abord : pose d'avant défaite)" : "") + $", dessinés par cases de {CoteArbresZone:0} m.\n" +
                               $"  Scènes : {string.Join(" ; ", bilans)}\n  Copie d'avant : {dossier}/ (Relief.asset et les scènes).";
                Debug.Log(bilan);
                Directory.CreateDirectory("Logs/Tests");
                File.WriteAllText("Logs/Tests/arbres_zone_serie.txt", bilan + "\n", System.Text.Encoding.UTF8);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [OutilRanch("Ranch/Carte/Arbres de la zone : remettre dans le terrain (pour les peindre ou les gommer)")]
        static void MenuRemettreArbresZone()
        {
            if (ArreterLePlayPuis(MenuRemettreArbresZone)) return;
            var releve = LireReleveArbresZone(out string dossier);
            if (releve == null) { EditorUtility.DisplayDialog("Arbres de la zone", "Rien à remettre : les arbres de la zone sont déjà dans le terrain.", "OK"); return; }
            var donnees = AssetDatabase.LoadAssetAtPath<TerrainData>(releve.terrain);
            if (!donnees) { Debug.LogError($"Arbres de la zone : terrain {releve.terrain} introuvable."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var active = SceneManager.GetActiveScene();
            try
            {
                EditorUtility.DisplayProgressBar("Arbres de la zone", "Le terrain", 0.1f);
                int remis = RemettreSapinsDansTerrain(donnees, releve);
                AssetDatabase.SaveAssets();
                var bilans = new List<string>();
                var scenes = ScenesDuTerrain(releve.terrain);
                for (int k = 0; k < scenes.Count; k++)
                {
                    EditorUtility.DisplayProgressBar("Arbres de la zone", $"Scène {Path.GetFileNameWithoutExtension(scenes[k])}", 0.3f + 0.65f * k / scenes.Count);
                    bilans.Add(DansChaqueScene(scenes[k], RetirerArbresZoneDeScene));
                }
                if (active.IsValid() && active.isLoaded) EditorSceneManager.SetActiveScene(active);
                File.Delete(FichierDernierArbresZone);
                Debug.Log($"Arbres de la zone remis dans le terrain : {remis} arbres ; {string.Join(" ; ", bilans)}. (Copie d'avant : {dossier}/.)");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        // Les données : les sortes du terrain et les arbres (pas de canopée). Le fichier est gardé d'une pose à l'autre (les scènes le visent).
        static ForetDesCollinesDonnees ConstruireArbresZone(Arbre[] arbres, TreePrototype[] prototypes)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CheminDonneesArbresZone));
            var donnees = AssetDatabase.LoadAssetAtPath<ForetDesCollinesDonnees>(CheminDonneesArbresZone);
            if (!donnees)
            {
                donnees = ScriptableObject.CreateInstance<ForetDesCollinesDonnees>();
                AssetDatabase.CreateAsset(donnees, CheminDonneesArbresZone);
            }
            donnees.sortes = prototypes.Select(p => p.prefab).ToArray();
            donnees.sapins = arbres;
            donnees.pointes = new Arbre[0];
            donnees.cones = new Mesh[0];
            donnees.nappe = new Mesh[0];
            donnees.materiauCanopee = null;
            donnees.bilan = $"{arbres.Length} arbres de la zone (sortis du terrain le {DateTime.Now:yyyy-MM-dd HH:mm}), dessinés en série";
            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssets();
            return donnees;
        }

        static string PoserArbresZoneDansScene(Scene scene, ForetDesCollinesDonnees donnees)
        {
            foreach (var racine in scene.GetRootGameObjects())
                if (racine.name == NomArbresZone) UnityEngine.Object.DestroyImmediate(racine);
            var objet = new GameObject(NomArbresZone);
            SceneManager.MoveGameObjectToScene(objet, scene);
            var composant = objet.AddComponent<ForetDesCollines>();
            var so = new SerializedObject(composant);
            so.FindProperty("donnees").objectReferenceValue = donnees;
            so.FindProperty("cote").floatValue = CoteArbresZone;
            so.ApplyModifiedPropertiesWithoutUndo();
            return "arbres posés";
        }

        static string RetirerArbresZoneDeScene(Scene scene)
        {
            int objets = 0;
            foreach (var racine in scene.GetRootGameObjects())
                if (racine.name == NomArbresZone) { UnityEngine.Object.DestroyImmediate(racine); objets++; }
            return $"objet retiré ({objets})";
        }

        static ReleveForet LireReleveArbresZone(out string dossier)
        {
            dossier = File.Exists(FichierDernierArbresZone) ? File.ReadAllText(FichierDernierArbresZone).Trim() : null;
            string fichier = dossier != null ? Path.Combine(dossier, "arbres-zone.json") : null;
            return fichier != null && File.Exists(fichier) ? JsonUtility.FromJson<ReleveForet>(File.ReadAllText(fichier)) : null;
        }
    }
}
