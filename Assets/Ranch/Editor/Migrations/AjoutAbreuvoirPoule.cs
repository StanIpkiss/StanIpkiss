using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer : un poulailler qui a déjà son abreuvoir est laissé tel quel) : crée les prefabs
    // AbreuvoirPoule, AbreuvoirPouleMoyen et AbreuvoirPouleGrand (Prefabs/Poulailler) s'ils n'existent pas, les met
    // en vente (réglages, si leur liste est vide) et pose le simple dans chaque poulailler qui n'en a pas.
    // Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        public static void AjouterAbreuvoirsPoules()
        {
            var faits = new List<string>();
            var reglages = ChargerOuCreerReglages();
            if (!TrouverPrefab(PrefabAbreuvoirPoule)) faits.Add($"prefab {PrefabAbreuvoirPoule}");
            var modele = PrefabAbreuvoirDesPoules(reglages);
            // Les abreuvoirs moyen et grand, en vente au magasin de matériel.
            PreparerAbreuvoirsPoules(reglages, faits);
            foreach (var (nom, _, _) in Poulaillers)
            {
                var prefab = TrouverPrefab(nom);
                if (!prefab) continue;
                ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
                {
                    var poulailler = contenu.GetComponent<Poulailler>();
                    if (!poulailler || contenu.GetComponentInChildren<Abreuvoir>(true)) return false;
                    AjouterAbreuvoirPoule(contenu.transform, new SerializedObject(poulailler).FindProperty("taille").vector2Value, modele);
                    faits.Add($"abreuvoir dans {nom}");
                    return true;
                });
            }
            AssetDatabase.SaveAssets();
            Debug.Log(faits.Count == 0
                ? "Ranch : les poulaillers ont déjà leur abreuvoir, rien n'est touché."
                : $"Ranch : abreuvoir des poules : {string.Join(", ", faits)}.");
        }
    }
}
