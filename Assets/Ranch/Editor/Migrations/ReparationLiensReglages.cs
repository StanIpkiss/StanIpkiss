using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ranch.Editeur
{
    // Réparation : tout composant dont le lien vers les réglages (champ « reglages », l'asset ReglagesRanch) est
    // vide le reçoit : d'abord dans les prefabs de Assets/Ranch/Prefabs (PNJ, animaux, objets…), puis dans les
    // scènes générées pour ce qui n'en vient pas. Seuls les liens vides sont remplis ; rien d'autre n'est touché.
    // (Un magasin sans réglages plante à chaque image : fenêtre vide, sans nom ni prix.)
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Réparer les liens vers les réglages")]
        public static void ReparerLiensReglages()
        {
            var reglages = ChargerOuCreerReglages();
            var prefabsRepares = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { DossierPrefabs }))
            {
                string chemin = AssetDatabase.GUIDToAssetPath(guid);
                ModifierPrefab(chemin, contenu =>
                {
                    int n = RemplirReglagesVides(contenu.GetComponentsInChildren<MonoBehaviour>(true), reglages, seulementHorsPrefab: true);
                    if (n > 0) prefabsRepares.Add($"{System.IO.Path.GetFileNameWithoutExtension(chemin)} ({n})");
                    return n > 0;
                });
            }
            AssetDatabase.SaveAssets();
            if (prefabsRepares.Count > 0) Debug.Log($"Ranch : réglages reliés dans les prefabs : {string.Join(", ", prefabsRepares)}.");

            ModifierScenesGenerees("liens vers les réglages", _ =>
            {
                var composants = SceneManager.GetActiveScene().GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
                int n = RemplirReglagesVides(composants, reglages, seulementHorsPrefab: false);
                return n > 0 ? new List<string> { $"{n} composants reliés aux réglages" } : new List<string>();
            });
        }

        // Remplit le champ « reglages » quand il est vide. Dans un prefab, on laisse ceux des prefabs imbriqués
        // (ils sont réparés dans leur propre prefab).
        static int RemplirReglagesVides(IEnumerable<MonoBehaviour> composants, ReglagesRanch reglages, bool seulementHorsPrefab)
        {
            int n = 0;
            foreach (var composant in composants)
            {
                if (!composant) continue;
                if (seulementHorsPrefab && PrefabUtility.IsPartOfPrefabInstance(composant)) continue;
                var objet = new SerializedObject(composant);
                var champ = objet.FindProperty("reglages");
                if (champ == null || champ.propertyType != SerializedPropertyType.ObjectReference || champ.objectReferenceValue) continue;
                if (champ.type != $"PPtr<${nameof(ReglagesRanch)}>") continue;
                champ.objectReferenceValue = reglages;
                objet.ApplyModifiedPropertiesWithoutUndo();
                n++;
            }
            return n;
        }
    }
}
