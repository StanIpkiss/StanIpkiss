using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer : un poulailler qui a déjà son coffre est laissé tel quel) : crée le prefab Coffre
    // (Prefabs/Stockage) s'il n'existe pas, et en accroche un à chaque poulailler, dehors contre son grillage de gauche,
    // avec les cases de sa taille (4, 6, 8). Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        public static void AjouterCoffresPoulaillers()
        {
            var faits = new List<string>();
            var coffre = PrefabCoffre(faits);
            for (int i = 0; i < Poulaillers.Length; i++)
            {
                var (nom, _, _) = Poulaillers[i];
                var prefab = TrouverPrefab(nom);
                if (!prefab) continue;
                int cases = CasesCoffresPoulaillers[i];
                ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
                {
                    var poulailler = contenu.GetComponent<Poulailler>();
                    if (!poulailler || contenu.GetComponentInChildren<Stockage>(true)) return false;
                    AjouterCoffre(contenu.transform, new SerializedObject(poulailler).FindProperty("taille").vector2Value, coffre, cases);
                    faits.Add($"coffre ({cases} cases) sur {nom}");
                    return true;
                });
            }
            AssetDatabase.SaveAssets();
            Debug.Log(faits.Count == 0
                ? "Ranch : les poulaillers ont déjà leur coffre, rien n'est touché."
                : $"Ranch : coffres des poulaillers : {string.Join(", ", faits)}.");
        }
    }
}
