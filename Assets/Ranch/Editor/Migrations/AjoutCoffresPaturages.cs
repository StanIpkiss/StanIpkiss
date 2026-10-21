using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer : un pâturage qui a déjà son coffre est laissé tel quel) : crée le prefab Coffre
    // (Prefabs/Stockage) s'il n'existe pas, et en accroche un à chaque prefab de pâturage (terrains TerrainNiveau1…5 et
    // pâturages de départ), dehors à gauche de l'entrée, avec les cases de son niveau (4 à 12). Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        public static void AjouterCoffresPaturages()
        {
            var faits = new List<string>();
            var reglages = ChargerOuCreerReglages();
            var coffre = PrefabCoffre(faits);
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { DossierPrefabs }))
            {
                string chemin = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                if (!prefab || !prefab.GetComponent<Paturage>() || prefab.GetComponentInChildren<Stockage>(true)) continue;
                ModifierPrefab(chemin, contenu =>
                {
                    var paturage = contenu.GetComponent<Paturage>();
                    if (!paturage || contenu.GetComponentInChildren<Stockage>(true)) return false;
                    var objet = new SerializedObject(paturage);
                    var taille = objet.FindProperty("taille").vector2Value;
                    int niveau = objet.FindProperty("niveau").intValue;
                    if (niveau < 1) niveau = reglages.NiveauPourTaille(taille);
                    int cases = CasesCoffrePaturage(niveau);
                    AjouterCoffrePaturage(contenu.transform, taille, coffre, cases);
                    faits.Add($"coffre ({cases} cases) sur {prefab.name}");
                    return true;
                });
            }
            AssetDatabase.SaveAssets();
            Debug.Log(faits.Count == 0
                ? "Ranch : les pâturages ont déjà leur coffre, rien n'est touché."
                : $"Ranch : coffres des pâturages : {string.Join(", ", faits)}.");
        }
    }
}
