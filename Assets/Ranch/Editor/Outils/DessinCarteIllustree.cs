using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Ranch > Carte > Dessiner la carte illustrée (carte ouverte) » (2026-12-02, maquette de la carte du téléphone validée par Benjamin) :
    // la carte de TOUTE la vallée (vallée de l'ouest comprise) dans le style validé (CarteIllustree : arbres, sapins, cactus, montagnes
    // dessinés, bâtiments en léger relief, routes grises, couleurs douces), faite ICI une fois, enregistrée dans
    // Assets/Ranch/Genere/Carte/CarteIllustree.png et reliée à ReglagesRanch > Carte du téléphone : en jeu, l'appli Carte l'ouvre tout de suite.
    // À relancer quand la carte change (arbres, routes, bâtiments, relief). L'image est remplacée (générée, pas un travail à la main).
    public static class DessinCarteIllustree
    {
        const string Chemin = "Assets/Ranch/Genere/Carte/CarteIllustree.png";
        const int Taille = 3072;

        [OutilRanch("Ranch/Carte/Dessiner la carte illustrée (carte ouverte)")]
        static void Dessiner()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Carte illustrée : sortir du mode Play d'abord."); return; }
            var reglages = ReglagesRanch.Charges ? ReglagesRanch.Charges : AssetDatabase.LoadAssetAtPath<ReglagesRanch>("Assets/Ranch/ReglagesRanch.asset");
            if (!reglages) { Debug.LogError("Carte illustrée : ReglagesRanch introuvable."); return; }
            Physics.SyncTransforms();
            var zone = ZoneDeToutLeJeu();

            var etapes = CarteIllustree.Dessiner(zone, Taille);
            int n = 0;
            try
            {
                while (etapes.MoveNext())
                    if (++n % 3 == 0 && EditorUtility.DisplayCancelableProgressBar("Carte illustrée", "Dessin de toute la vallée…", Mathf.Min(0.99f, n / 420f)))
                    {
                        Debug.LogWarning("Carte illustrée : annulé, rien n'a été enregistré.");
                        return;
                    }
            }
            finally { EditorUtility.ClearProgressBar(); }
            var texture = CarteIllustree.Texture;
            if (!texture || !CarteIllustree.Prete) { Debug.LogError("Carte illustrée : le dessin n'a pas abouti."); return; }

            Directory.CreateDirectory(Path.GetDirectoryName(Chemin));
            File.WriteAllBytes(Chemin, texture.EncodeToPNG());
            AssetDatabase.ImportAsset(Chemin, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(Chemin) is TextureImporter import)
            {
                import.textureType = TextureImporterType.Default;
                import.npotScale = TextureImporterNPOTScale.None;
                import.mipmapEnabled = true;
                import.maxTextureSize = 4096;
                import.textureCompression = TextureImporterCompression.CompressedHQ;
                import.wrapMode = TextureWrapMode.Clamp;
                import.filterMode = FilterMode.Trilinear;
                import.sRGBTexture = true;
                import.SaveAndReimport();
            }
            var so = new SerializedObject(reglages);
            so.FindProperty("carteIllustree").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(Chemin);
            so.FindProperty("zoneCarteIllustree").rectValue = zone;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(reglages);
            AssetDatabase.SaveAssetIfDirty(reglages);
            Debug.Log($"Ranch : carte illustrée enregistrée ({Taille} px, x {zone.xMin:0}…{zone.xMax:0}, z {zone.yMin:0}…{zone.yMax:0} m) dans {Chemin}, reliée à ReglagesRanch > Carte du téléphone.");
        }

        // TOUTE la vallée (la carte, c'est tout : colline en haut à gauche, désert…) : les lieux et territoires (+ 100 m), les terrains à vendre,
        // les propriétés, la zone de l'agence (+ 80 m), objets cachés compris ; carrée, plus 60 m de bord.
        // (le calcul est commun avec la carte du téléphone et la photo vue du ciel : ZoneDuMonde)
        static Rect ZoneDeToutLeJeu()
        {
            if (!ZoneDuMonde.Calculer(100f, true, out var b)) return new Rect(-800f, -800f, 1600f, 1600f);
            float cote = Mathf.Max(b.width, b.height) + 120f;
            return new Rect(b.center.x - cote / 2f, b.center.y - cote / 2f, cote, cote);
        }
    }
}
