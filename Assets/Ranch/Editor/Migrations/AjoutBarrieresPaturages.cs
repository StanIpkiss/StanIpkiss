using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer : ce qui est déjà fait est laissé tel quel) : les barrières des pâturages.
    // 1) Prefabs : chaque prefab de pâturage (Prefabs/Paturages, terrains achetables compris) reçoit une barrière
    //    (prefab Barriere, fermée au départ) sur chacune de ses ouvertures, entre ses deux grands poteaux.
    // 2) Scènes générées : une barrière posée à part (celle du tutoriel, entre ton pâturage et la parcelle) est
    //    remplacée par celle du pâturage au même endroit (mêmes liens, même état au départ). Dans le tutoriel, les
    //    autres barrières sont ouvertes au départ (les bêtes ne s'y échappent pas). Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Ajouter les barrières des pâturages")]
        public static void AjouterBarrieresPaturages()
        {
            var faits = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { DossierPrefabs }))
            {
                string chemin = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                if (!prefab || !prefab.GetComponent<Paturage>()) continue;
                ModifierPrefab(chemin, contenu =>
                {
                    var cloture = contenu.transform.Find("Cloture");
                    if (!cloture || cloture.Find("EmplacementBarriere")) return false;
                    // Les grands poteaux, deux par ouverture, dans l'ordre : le second porte les gonds.
                    var poteaux = cloture.Cast<Transform>().Where(e => e.name == "Barriere" && e.GetComponent<MeshRenderer>()).ToList();
                    int ajoutees = 0;
                    for (int i = 0; i + 1 < poteaux.Count; i += 2)
                    {
                        Vector3 a = poteaux[i].localPosition, b = poteaux[i + 1].localPosition;
                        AjouterBarriereOuverture(cloture, b, b - a);
                        ajoutees++;
                    }
                    if (ajoutees > 0) faits.Add($"{prefab.name} ({ajoutees})");
                    return ajoutees > 0;
                });
            }
            AssetDatabase.SaveAssets();
            Debug.Log(faits.Count == 0
                ? "Ranch : les pâturages ont déjà leurs barrières."
                : $"Ranch : barrières posées dans les prefabs de pâturages : {string.Join(", ", faits)}.");

            ModifierScenesGenerees("barrières des pâturages dans les scènes", _ => RemplacerBarrieresAPart());
        }

        // Une barrière posée à part (pas celle d'un prefab de pâturage) tout près d'une barrière de pâturage : elle
        // lui laisse sa place (ses liens et son état au départ passent à celle du pâturage).
        static List<string> RemplacerBarrieresAPart()
        {
            var faits = new List<string>();
            var racines = SceneManager.GetActiveScene().GetRootGameObjects();
            var toutes = racines.SelectMany(r => r.GetComponentsInChildren<Barriere>(true)).ToList();
            bool DuPaturage(Barriere b)
            {
                var racine = PrefabUtility.GetOutermostPrefabInstanceRoot(b);
                return racine && racine != b.gameObject && racine.GetComponent<Paturage>();
            }
            var duPaturage = toutes.Where(DuPaturage).ToList();
            // (Les barrières des poulaillers ne sont jamais « à part » : elles restent.)
            foreach (var aPart in toutes.Where(b => !DuPaturage(b) && !b.GetComponentInParent<Poulailler>(true)).ToList())
            {
                var remplacante = duPaturage.OrderBy(b => (b.Milieu - aPart.Milieu).sqrMagnitude).FirstOrDefault();
                if (!remplacante || (remplacante.Milieu - aPart.Milieu).magnitude > 2f) continue;
                bool ouverte = new SerializedObject(aPart).FindProperty("ouverteAuDepart").boolValue;
                Rediriger(aPart, remplacante);
                Object.DestroyImmediate(aPart.gameObject);
                Regler(remplacante, "ouverteAuDepart", p => p.boolValue = ouverte);
                faits.Add("barrière à part remplacée par celle du pâturage");
            }
            // Le tutoriel : toutes ouvertes au départ, sauf celle qu'il apprend à ouvrir.
            var tutoriel = Object.FindAnyObjectByType<Tutoriel>(FindObjectsInactive.Include);
            if (tutoriel)
            {
                var apprise = new SerializedObject(tutoriel).FindProperty("barriere").objectReferenceValue as Barriere;
                foreach (var b in duPaturage)
                    if (b && b != apprise && !new SerializedObject(b).FindProperty("ouverteAuDepart").boolValue)
                    {
                        Regler(b, "ouverteAuDepart", p => p.boolValue = true);
                        faits.Add("barrière ouverte au départ (tutoriel)");
                    }
            }
            return faits;
        }
    }
}
