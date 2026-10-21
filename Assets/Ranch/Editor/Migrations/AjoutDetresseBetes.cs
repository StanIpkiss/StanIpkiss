using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer : ce qui est déjà fait est laissé tel quel) : chaque prefab de bête (un Animal :
    // bœuf, poule…) reçoit sa Detresse (flash rouge, chancelle, cri quand elle perd de la santé), pour la régler dans
    // l'inspecteur. Sans elle, la bête l'ajoute au lancement avec les valeurs par défaut. Les prefabs de base passent
    // avant leurs variantes, qui en héritent.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Détresse des bêtes")]
        public static void AjouterDetresseAuxBetes()
        {
            var chemins = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Ranch/Prefabs" }))
            {
                string chemin = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                if (prefab && prefab.GetComponent<Animal>()) chemins.Add(chemin);
            }
            chemins.Sort((a, b) => EstVariante(a).CompareTo(EstVariante(b)));

            var faits = new List<string>();
            foreach (var chemin in chemins)
            {
                ModifierPrefab(chemin, contenu =>
                {
                    if (contenu.GetComponent<Detresse>()) return false;
                    contenu.AddComponent<Detresse>();
                    faits.Add(System.IO.Path.GetFileNameWithoutExtension(chemin));
                    return true;
                });
            }
            AssetDatabase.SaveAssets();
            Debug.Log(faits.Count == 0
                ? "Ranch : toutes les bêtes ont déjà leur détresse, rien n'est touché."
                : $"Ranch : détresse ajoutée à {string.Join(", ", faits)}.");
        }

        static bool EstVariante(string chemin) =>
            PrefabUtility.GetPrefabAssetType(AssetDatabase.LoadAssetAtPath<GameObject>(chemin)) == PrefabAssetType.Variant;
    }
}
