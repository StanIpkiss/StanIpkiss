using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer) : dans chaque prefab de pâturage (terrains TerrainNiveau1…5 et pâturages de départ),
    // la pancarte sur poteau devient la pancarte accrochée à la clôture, la même que celle qu'on tient en main. Elle garde
    // sa place le long de la clôture (x) et ses liens ; seul son modèle change. Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        public static void AjouterPancartesPaturages()
        {
            var faits = new List<string>();
            var bois = MateriauExistant("BoisSombre", new Color(0.33f, 0.21f, 0.12f));
            var planche = MateriauExistant("Cloture", new Color(0.93f, 0.91f, 0.86f));
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { DossierPrefabs }))
            {
                string chemin = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                if (!prefab || !prefab.GetComponent<Paturage>() || !prefab.GetComponentInChildren<Pancarte>(true)) continue;
                ModifierPrefab(chemin, contenu =>
                {
                    var paturage = contenu.GetComponent<Paturage>();
                    var pancarte = contenu.GetComponentInChildren<Pancarte>(true);
                    if (!paturage || !pancarte) return false;
                    var taille = new SerializedObject(paturage).FindProperty("taille").vector2Value;
                    var t = pancarte.transform;
                    for (int i = t.childCount - 1; i >= 0; i--) Object.DestroyImmediate(t.GetChild(i).gameObject);
                    t.localPosition = PositionPancartePaturage(t.localPosition.x, taille);
                    t.localRotation = Quaternion.identity;
                    Lier(pancarte, "panneau", AccrocherPanneau(t, HauteurPancartePaturage, bois, planche));
                    faits.Add(prefab.name);
                    return true;
                });
            }
            AssetDatabase.SaveAssets();
            Debug.Log(faits.Count == 0
                ? "Ranch : aucun pâturage avec une pancarte, rien n'est touché."
                : $"Ranch : pancarte accrochée à la clôture sur {string.Join(", ", faits)}.");
        }
    }
}
