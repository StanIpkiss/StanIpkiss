using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer : un poulailler qui a déjà sa barrière est laissé tel quel) : crée le prefab
    // BarrierePoulailler (Prefabs/Poulailler) s'il n'existe pas et en pose une à l'entrée de chaque poulailler.
    // Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Ajouter les barrières des poulaillers")]
        public static void AjouterBarrieresPoulaillers()
        {
            var faits = new List<string>();
            if (!TrouverPrefab(PrefabBarrierePoulailler)) faits.Add($"prefab {PrefabBarrierePoulailler}");
            var modele = PrefabBarriereDuPoulailler();
            foreach (var (nom, _, _) in Poulaillers)
            {
                var prefab = TrouverPrefab(nom);
                if (!prefab) continue;
                ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
                {
                    var poulailler = contenu.GetComponent<Poulailler>();
                    if (!poulailler || contenu.GetComponentInChildren<Barriere>(true)) return false;
                    AjouterBarrierePoulailler(contenu.transform, new SerializedObject(poulailler).FindProperty("taille").vector2Value, modele);
                    faits.Add($"barrière dans {nom}");
                    return true;
                });
            }
            AssetDatabase.SaveAssets();
            Debug.Log(faits.Count == 0
                ? "Ranch : les poulaillers ont déjà leur barrière, rien n'est touché."
                : $"Ranch : barrières des poulaillers : {string.Join(", ", faits)}.");
        }
    }
}
