using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer : ce qui est déjà fait est laissé tel quel) : les prefabs AbreuvoirPoule,
    // AbreuvoirPouleMoyen et AbreuvoirPouleGrand, des bacs en métal, deviennent des abreuvoirs siphoïdes, modifiés sur
    // place : tous les poulaillers et toutes les scènes les ont aussitôt. Le bac est retiré, la cuve, ses pieds et sa
    // coupelle sont posés (ConstruireSiphon). Le stock d'eau, le temps de remplissage et l'eau au départ ne bougent
    // pas ; seule la forme du versement (le trou, sa hauteur, le cadrage, le jet) est recalée. Les photos du magasin
    // sont refaites. Un abreuvoir déjà siphoïde reçoit seulement ce qui lui manque (CompleterSiphon : le bouchon qu'on
    // ouvre d'un clic et son contour, le filet d'eau qui coule dans la coupelle, le glouglou).
    public static partial class ConstructeurScene
    {
        // Les pièces du bac d'avant.
        static readonly string[] PiecesBacPoule = { "Fond", "BordNord", "BordSud", "BordOuest", "BordEst", "SurfaceEau" };

        [MenuItem("Ranch/Migrations/Abreuvoirs des poules : siphoïdes")]
        public static void TransformerAbreuvoirsPoulesEnSiphon()
        {
            var faits = new List<string>();
            foreach (var (nom, echelle, _, _) in AbreuvoirsPoules)
            {
                var prefab = TrouverPrefab(nom);
                if (!prefab) continue;
                string chemin = AssetDatabase.GetAssetPath(prefab);
                bool transforme = false;
                ModifierPrefab(chemin, contenu =>
                {
                    var abreuvoir = contenu.GetComponent<Abreuvoir>();
                    var versement = contenu.GetComponent<Versement>();
                    if (!abreuvoir || !versement) return false;
                    // Déjà siphoïde : seulement ce qui lui manque (bouchon cliquable et son contour, filet d'eau, glouglou).
                    if (contenu.transform.Find("Cuve"))
                    {
                        var ajouts = new List<string>();
                        CompleterSiphon(contenu.transform, echelle, abreuvoir, versement, ajouts);
                        if (ajouts.Count == 0) return false;
                        faits.Add($"{nom} ({string.Join(", ", ajouts)})");
                        return true;
                    }
                    foreach (var piece in PiecesBacPoule)
                    {
                        var ancienne = contenu.transform.Find(piece);
                        if (ancienne) Object.DestroyImmediate(ancienne.gameObject);
                    }
                    var siphon = ConstruireSiphon(contenu.transform, echelle);
                    ReglerAbreuvoirSiphon(abreuvoir, siphon);
                    ReglerVersementSiphon(versement, siphon);
                    CompleterSiphon(contenu.transform, echelle, abreuvoir, versement, new List<string>());
                    transforme = true;
                    return true;
                });
                if (!transforme) continue;
                // La photo du magasin et de l'inventaire (même fichier : les réglages pointent toujours dessus).
                Photographier(AssetDatabase.LoadAssetAtPath<GameObject>(chemin), nom);
                faits.Add(nom);
            }
            AssetDatabase.SaveAssets();
            Debug.Log(faits.Count == 0
                ? "Ranch : les abreuvoirs des poules sont déjà siphoïdes, rien n'est touché."
                : $"Ranch : abreuvoirs siphoïdes : {string.Join(", ", faits)}.");
        }
    }
}
