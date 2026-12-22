using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA TÊTE DES COMMERÇANTS pour l'appli Contrats du téléphone (2026-12-22, Benjamin : « j'aimerais bien qu'on mette l'icône du commerçant ») : leur vrai
    // visage (PortraitsPnj : le personnage habillé selon sa fiche), dans un rond de couleur, écrit dans Resources/Telephone/Portraits/<nom>.png.
    //  - Tout seul, une fois par ouverture d'Unity : les photos qui MANQUENT ; jamais celles qui existent (Benjamin peut mettre les siennes).
    //  - L'outil de la fenêtre les refait toutes (un commerçant qui a changé de tête).
    public static class PortraitsCommercants
    {
        const string Dossier = "Assets/Ranch/Resources/" + EcranTelephone.DossierPortraits, DossierPnj = "Assets/Ranch/Prefabs/NPC";
        const string CleFait = "Ranch.PortraitsCommercants2";
        const int Taille = 256;
        static readonly Color[] Fonds =
        {
            new Color(0.78f, 0.36f, 0.29f), new Color(0.3f, 0.53f, 0.72f), new Color(0.44f, 0.6f, 0.36f), new Color(0.85f, 0.62f, 0.3f), new Color(0.52f, 0.42f, 0.68f), new Color(0.33f, 0.6f, 0.6f),
        };

        [InitializeOnLoadMethod]
        static void AuChargement()
        {
            if (Application.isBatchMode || SessionState.GetBool(CleFait, false)) return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                SessionState.SetBool(CleFait, true);
                Completer();
            };
        }

        public static void Completer() => Faire(false);

        [OutilRanch("Ranch/Outils/Photographier les commerçants (téléphone)")]
        static void ToutRefaire() => Faire(true);

        static void Faire(bool refaire)
        {
            if (Application.isPlaying) return;   // (elles se font avant le Play)
            int couleur = 0;   // (une couleur chacun, dans l'ordre des prefabs)
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { DossierPnj }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                var commercant = prefab ? prefab.GetComponentInChildren<NegociationCommercant>(true) : null;
                if (!commercant) continue;
                var apparence = commercant.GetComponentInChildren<ApparencePnj>(true);
                if (!apparence || !apparence.Profil) continue;
                string nom = apparence.Profil.nom, chemin = Dossier + nom + ".png";
                var fond = Fonds[couleur++ % Fonds.Length];
                if (string.IsNullOrEmpty(nom) || !refaire && File.Exists(chemin)) continue;
                var photo = PortraitsPnj.Nouvelle(apparence.Profil, Taille, fond, 1.2f);
                if (!photo) { Debug.LogWarning($"Ranch : photo de « {nom} » impossible : sa lettre à la place dans le téléphone."); continue; }
                var ronde = Arrondir(photo);
                Directory.CreateDirectory(Dossier);
                File.WriteAllBytes(chemin, ronde.EncodeToPNG());
                Object.DestroyImmediate(photo);
                Object.DestroyImmediate(ronde);
                Importer(chemin);
                Debug.Log($"Ranch : la tête de « {nom} » pour le téléphone : {chemin}");
            }
        }

        // Transparent hors du rond, le bord adouci.
        static Texture2D Arrondir(Texture2D photo)
        {
            int l = photo.width, h = photo.height;
            var pixels = photo.GetPixels32();
            float r = Mathf.Min(l, h) / 2f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < l; x++)
                {
                    float d = r - new Vector2(x + 0.5f - l / 2f, y + 0.5f - h / 2f).magnitude;
                    pixels[y * l + x].a = (byte)(255f * Mathf.Clamp01(d));
                }
            var ronde = new Texture2D(l, h, TextureFormat.RGBA32, false);
            ronde.SetPixels32(pixels);
            ronde.Apply();
            return ronde;
        }

        // Affichée de 30 à 120 pixels : des mipmaps, sinon la petite grésille.
        static void Importer(string chemin)
        {
            AssetDatabase.ImportAsset(chemin, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(chemin) is not TextureImporter importeur) return;
            importeur.textureType = TextureImporterType.Default;
            importeur.npotScale = TextureImporterNPOTScale.None;
            importeur.alphaIsTransparency = true;
            importeur.mipmapEnabled = true;
            importeur.wrapMode = TextureWrapMode.Clamp;
            importeur.filterMode = FilterMode.Trilinear;
            importeur.textureCompression = TextureImporterCompression.Uncompressed;
            importeur.SaveAndReimport();
        }
    }
}
