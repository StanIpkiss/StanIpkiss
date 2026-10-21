using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer : ce qui existe déjà est laissé tel quel) : les graines des poules.
    // Crée la fiche Nourritures/Graines, les sacs (Prefabs/Objets/SacGraines5kg, 10kg, 20kg) et la mangeoire
    // (Prefabs/Poulailler/Mangeoire, MangeoireMoyenne, MangeoireGrande) ; liste les sacs et les trois mangeoires dans
    // les réglages si leurs listes sont vides (en vente aux magasins d'alimentation et de matériel ; ce jour-là, la
    // mangeoire simple passe à 5 kg) ; pose une mangeoire dans chaque poulailler qui n'en a pas. Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        public static void AjouterGraines()
        {
            var faits = new List<string>();
            var reglages = ChargerOuCreerReglages();
            var mangeoire = PreparerGraines(reglages, faits);
            foreach (var (nom, _, _) in Poulaillers)
            {
                var prefab = TrouverPrefab(nom);
                if (!prefab) continue;
                ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
                {
                    var poulailler = contenu.GetComponent<Poulailler>();
                    if (!poulailler || contenu.GetComponentInChildren<Mangeoire>(true)) return false;
                    AjouterMangeoire(contenu.transform, new SerializedObject(poulailler).FindProperty("taille").vector2Value, mangeoire);
                    faits.Add($"mangeoire dans {nom}");
                    return true;
                });
            }
            AssetDatabase.SaveAssets();
            Debug.Log(faits.Count == 0
                ? "Ranch : les graines et les mangeoires sont déjà là, rien n'est touché."
                : $"Ranch : graines des poules : {string.Join(", ", faits)}.");
        }
    }
}
