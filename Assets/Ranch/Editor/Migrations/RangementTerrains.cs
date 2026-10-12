using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration : les anciens terrains de Genere (refaits à chaque reconstruction) passent dans Prefabs/Paturages.
    // Déplacés, pas recréés : ils gardent leur identifiant, donc les scènes qui les utilisent restent branchées.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Ranger les terrains dans Prefabs/Paturages")]
        public static void RangerTerrains()
        {
            var deplaces = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("TerrainNiveau t:Prefab", new[] { DossierGenere }))
            {
                string chemin = AssetDatabase.GUIDToAssetPath(guid);
                string nom = System.IO.Path.GetFileNameWithoutExtension(chemin);
                if (TrouverPrefab(nom))
                {
                    Debug.LogWarning($"Ranch : {nom} existe déjà dans {DossierPrefabs}, l'ancien ({chemin}) est laissé où il est.");
                    continue;
                }
                CreerDossier(DossierRanch, "Prefabs");
                CreerDossier(DossierPrefabs, DossierPaturages);
                string erreur = AssetDatabase.MoveAsset(chemin, $"{DossierPrefabs}/{DossierPaturages}/{nom}.prefab");
                if (string.IsNullOrEmpty(erreur)) deplaces.Add(nom);
                else Debug.LogError($"Ranch : impossible de déplacer {chemin} : {erreur}");
            }
            Debug.Log(deplaces.Count == 0
                ? "Ranch : aucun terrain à ranger (déjà dans Prefabs/Paturages, ou pas encore créés)."
                : $"Ranch : terrains rangés dans {DossierPrefabs}/{DossierPaturages} : {string.Join(", ", deplaces)}.");
        }
    }
}
