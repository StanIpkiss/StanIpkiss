using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer) : pose (ou remplace) la pancarte dans les prefabs des trois poulaillers (petit,
    // moyen, grand), accrochée dehors sur le grillage de devant, à gauche de l'entrée. Toutes les scènes qui ont un poulailler
    // la reçoivent. Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        public static void AjouterPancartesPoulaillers()
        {
            var faits = new System.Collections.Generic.List<string>();
            foreach (var (nom, taille, _) in Poulaillers)
            {
                var prefab = TrouverPrefab(nom);
                if (!prefab) continue;
                ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
                {
                    if (!contenu.GetComponent<Poulailler>()) return false;
                    // Une pancarte déjà posée est remplacée par celle d'aujourd'hui (la même que celle des pâturages).
                    var ancienne = contenu.GetComponentInChildren<Pancarte>(true);
                    if (ancienne) Object.DestroyImmediate(ancienne.gameObject);
                    AjouterPancartePoulailler(contenu.transform, taille);
                    faits.Add(nom);
                    return true;
                });
            }
            AssetDatabase.SaveAssets();
            Debug.Log(faits.Count > 0
                ? $"Ranch : pancarte ajoutée à {string.Join(", ", faits)}."
                : "Ranch : les poulaillers ont déjà leur pancarte (ou il n'y a pas de prefab de poulailler), rien n'est touché.");
        }
    }
}
