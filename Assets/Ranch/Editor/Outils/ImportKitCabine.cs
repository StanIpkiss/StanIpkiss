using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // L'import du KIT UI de la cabine d'essayage (2026-11-12, Benjamin : « je t'ai mis les bordures, les designs… ajoute-les ») :
    // Assets/Ranch/Resources/Interface/Cabine/*.png → Sprite (2D and UI), sans mipmaps, non compressé, transparence propre, et ses
    // BORDURES 9-SLICE prises du manifeste du kit (manifest.csv : « slice_border »), pour qu'Image.Type.Sliced étire sans déformer les
    // coins. Rien à régler à la main dans le Sprite Editor. « Ranch > Interface > Réimporter le kit de la cabine » refait l'import.
    public class ImportKitCabine : AssetPostprocessor
    {
        const string Dossier = "Assets/Ranch/Resources/Interface/Cabine/";

        // les bordures du manifeste (en pixels, les mêmes des quatre côtés) ; une pièce absente : pas de 9-slice
        static readonly Dictionary<string, int> Bordures = new Dictionary<string, int>
        {
            { "01", 35 }, { "02", 35 }, { "03", 35 }, { "04", 35 },
            { "05", 36 }, { "06", 36 }, { "07", 36 }, { "08", 36 }, { "09", 36 }, { "10", 36 }, { "11", 36 },
            { "12", 33 }, { "13", 33 }, { "14", 33 }, { "15", 33 },
            { "16", 40 }, { "17", 40 }, { "18", 40 }, { "19", 40 }, { "20", 40 }, { "21", 40 },
            { "22", 40 }, { "23", 40 }, { "24", 40 }, { "25", 40 },
            { "26", 36 }, { "27", 36 }, { "28", 36 }, { "29", 36 },
            { "30", 26 }, { "31", 26 }, { "32", 26 }, { "33", 26 },
            { "34", 51 }, { "35", 39 }, { "36", 38 }, { "37", 35 }, { "38", 35 },
            { "39", 46 }, { "40", 46 }, { "41", 38 },
            { "44", 34 }, { "45", 34 },
            { "nuance", 26 },
        };

        // les étiquettes de prix de Benjamin (2026-11-12, PriceBorder / PriceBorder2, recadrées) : l'icône d'étiquette est dans le bord
        // gauche (elle ne s'étire jamais), seul le milieu s'étire ; (gauche, bas, droite, haut)
        static readonly Dictionary<string, Vector4> BorduresPrecises = new Dictionary<string, Vector4>
        {
            // réduites proprement à 80 px de haut (2 × l'affichage, lissage Lanczos en alpha prémultiplié : plus de gris ni d'icône brouillée)
            { "51", new Vector4(118f, 38f, 38f, 38f) },   // 51_prix_brun_etiquette : 407 × 80 (l'icône finit à x = 108)
            { "52", new Vector4(118f, 38f, 38f, 38f) },   // 52_prix_creme_etiquette : 407 × 80, refaite depuis la brune (crème pleine, icône brune ; 2026-11-12)
        };

        public override uint GetVersion() => 4;

        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').StartsWith(Dossier)) return;
            var importeur = (TextureImporter)assetImporter;
            importeur.textureType = TextureImporterType.Sprite;
            importeur.spriteImportMode = SpriteImportMode.Single;
            importeur.mipmapEnabled = false;
            importeur.alphaIsTransparency = true;
            importeur.filterMode = FilterMode.Bilinear;
            importeur.wrapMode = TextureWrapMode.Clamp;
            importeur.textureCompression = TextureImporterCompression.Uncompressed;
            importeur.spritePixelsPerUnit = 100f;
            string nom = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            string cle = nom.StartsWith("nuance") ? "nuance" : nom.Length >= 2 ? nom.Substring(0, 2) : nom;
            var reglages = new TextureImporterSettings();
            importeur.ReadTextureSettings(reglages);
            reglages.spriteMeshType = SpriteMeshType.FullRect;   // le 9-slice veut un rectangle plein
            reglages.spriteBorder = BorduresPrecises.TryGetValue(cle, out var precise) ? precise
                                  : Bordures.TryGetValue(cle, out int b) ? new Vector4(b, b, b, b) : Vector4.zero;
            importeur.SetTextureSettings(reglages);
        }

        [OutilRanch("Ranch/Interface/Réimporter le kit de la cabine")]
        static void Reimporter()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Dossier.TrimEnd('/') }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
            Debug.Log("Ranch : kit de la cabine réimporté (Sprites, bordures 9-slice).");
        }
    }
}
