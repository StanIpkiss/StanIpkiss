using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer) : crée le prefab Objets/Lasso s'il n'existe pas ; dans le bac à sable (scène
    // ouverte), pose un lasso au sol entre les pâturages et la carrière s'il n'y en a pas. Il sert aussi de modèle aux
    // lassos achetés au magasin de matériel. Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Lasso (prefab, et posé dans le bac à sable)")]
        public static void AjouterLasso()
        {
            var faits = new List<string>();
            if (!TrouverPrefab(PrefabLasso))
            {
                PrefabModele(PrefabLasso, ConstruireModeleLasso, DossierObjets);
                faits.Add($"prefab {DossierObjets}/{PrefabLasso} créé");
            }
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path == CheminBacASable)
            {
                if (PoserLasso())
                {
                    faits.Add("lasso posé au sol entre les pâturages et la carrière");
                    EditorSceneManager.MarkSceneDirty(scene);
                }
            }
            else Debug.LogWarning($"Ranch : ouvre le bac à sable ({CheminBacASable}) et relance la migration pour y poser un lasso.");
            AssetDatabase.SaveAssets();
            Debug.Log(faits.Count == 0
                ? "Ranch : le lasso est déjà là, rien n'est touché."
                : $"Ranch : {string.Join(", ", faits)}. Enregistre la scène.");
        }
    }
}
