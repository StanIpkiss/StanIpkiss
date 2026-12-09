using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Ranch
{
    // Le style des interfaces du ranch (Benjamin, 2026-11-05, d'après sa planche « Clean Ranch Pro ») : les couleurs, les polices du projet (Merriweather pour les titres, Source Sans 3
    // pour le reste), les panneaux arrondis et les images. Tout se charge seul depuis Resources (Polices/, Fiche/) : rien à régler dans une scène ou un prefab. Docs/UI.md.
    public static class StyleRanch
    {
        public static readonly Color Creme = new Color(0.953f, 0.906f, 0.812f);
        public static readonly Color CremeClair = new Color(0.98f, 0.945f, 0.875f);
        public static readonly Color CremeSombre = new Color(0.82f, 0.74f, 0.62f);
        public static readonly Color Brun = new Color(0.45f, 0.29f, 0.18f);
        public static readonly Color BrunFonce = new Color(0.26f, 0.17f, 0.12f);
        public static readonly Color Encre = new Color(0.2f, 0.12f, 0.07f);
        public static readonly Color Or = new Color(0.86f, 0.62f, 0.22f);
        public static readonly Color Vert = new Color(0.36f, 0.58f, 0.2f);
        // Le survol d'une carte claire : un miel chaud, pas du blanc.
        public static readonly Color Survol = new Color(1f, 0.9f, 0.72f);
        public static readonly Color OrClair = new Color(0.94f, 0.77f, 0.46f);
        const float VitesseSurvol = 14f;

        // Le pivot au centre, sans bouger l'élément : il grossit alors autour de son milieu.
        public static void Centrer(RectTransform rect)
        {
            var milieu = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition += Vector2.Scale(milieu - rect.pivot, rect.rect.size == Vector2.zero ? rect.sizeDelta : rect.rect.size);
            rect.pivot = milieu;
        }

        // Une image : l'élément glisse vers sa couleur, et vers sa taille.
        public static void Approcher(Graphic image, Color cible) =>
            image.color = Color.Lerp(image.color, cible, 1f - Mathf.Exp(-VitesseSurvol * Time.unscaledDeltaTime));

        public static void Grossir(RectTransform rect, bool survole, float echelle)
        {
            // Au repos (écart sous 1e-4), rien n'est écrit : réécrire localScale chaque image marquerait le canvas à reconstruire pour rien.
            var actuelle = rect.localScale;
            var visee = Vector3.one * (survole ? echelle : 1f);
            if ((visee - actuelle).sqrMagnitude <= 1e-8f) return;
            rect.localScale = Vector3.Lerp(actuelle, visee, 1f - Mathf.Exp(-VitesseSurvol * Time.unscaledDeltaTime));
        }

        static TMP_FontAsset titre, courante, moyenne, grasse;
        static readonly Dictionary<string, Sprite> images = new Dictionary<string, Sprite>();

        public static TMP_FontAsset Titre => Police(ref titre, "Merriweather-Bold");
        public static TMP_FontAsset Courante => Police(ref courante, "SourceSans3-Regular");
        public static TMP_FontAsset Moyenne => Police(ref moyenne, "SourceSans3-Medium");
        public static TMP_FontAsset Grasse => Police(ref grasse, "SourceSans3-Bold");

        // La taille à laquelle les lettres sont dessinées dans l'atlas : assez pour les plus gros titres ; plus grand, chaque lettre coûte plus cher à créer.
        const int TailleLettres = 64, MargeLettres = 6;
        const string LettresCourantes = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 éèêëàâäçîïôöùûüÉÈÊÀÇŒœ'’.,:;!?%/()«»-–+";

        // Les lettres courantes tout de suite, au chargement : créées à la demande, elles font perdre des images au moment où elles s'affichent. Les autres langues s'ajoutent à mesure.
        public static void PrechaufferPolices()
        {
            foreach (var police in new[] { Titre, Courante, Moyenne, Grasse })
                if (police) police.TryAddCharacters(LettresCourantes);
        }

        // Une police du projet, convertie pour TextMesh Pro à la première demande (les lettres s'ajoutent à mesure, dans toutes les langues). Null si le fichier manque : le texte
        // garde alors la police de TextMesh Pro.
        static TMP_FontAsset Police(ref TMP_FontAsset asset, string nom)
        {
            if (asset) return asset;
            var fichier = Resources.Load<Font>("Polices/" + nom);
            if (!fichier)
            {
                Debug.LogWarning($"Ranch : police introuvable : Resources/Polices/{nom}.");
                return null;
            }
            asset = TMP_FontAsset.CreateFontAsset(fichier, TailleLettres, MargeLettres, GlyphRenderMode.SDFAA, 1024, 1024);
            if (asset) asset.name = nom;
            return asset;
        }

        // Une image de Resources/Fiche, en Sprite (null si elle manque).
        public static Sprite Image(string nom)
        {
            if (images.TryGetValue(nom, out var deja) && deja) return deja;
            var texture = Resources.Load<Texture2D>("Fiche/" + nom);
            if (!texture)
            {
                Debug.LogWarning($"Ranch : image introuvable : Resources/Fiche/{nom}.");
                return null;
            }
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            images[nom] = sprite;
            return sprite;
        }

        // ───── Le relief (d'après sa planche) : dessiné par code, à la taille de chaque élément ─────

        const float Densite = 3f;
        static readonly Dictionary<string, Sprite> reliefs = new Dictionary<string, Sprite>();

        // Une surface bombée : un dégradé de haut en bas, une bordure, un reflet clair en haut, un peu d'ombre en bas.
        public static Sprite Relief(float largeur, float hauteur, float rayon, Color haut, Color bas, Color bord, float reflet = 0.45f, float densite = Densite) =>
            Forme($"relief{largeur}x{hauteur}r{rayon}{haut}{bas}{bord}{reflet}", largeur, hauteur, rayon, 0, PeintureRelief(haut, bas, bord, reflet), densite);

        static System.Func<float, float, Color> PeintureRelief(Color haut, Color bas, Color bord, float reflet) => (t, e) =>
        {
            Color c = Color.Lerp(bas, haut, t);
            if (e < 1.2f) return Color.Lerp(bord, c, e / 1.2f);
            // Le bord bombé : très clair en haut, sombre en bas, et il se fond dans la surface.
            if (e < 4f)
            {
                float part = 1f - (e - 1.2f) / 2.8f;
                return Color.Lerp(c, t > 0.5f ? Color.white : bord, (t > 0.5f ? reflet * 1.6f : reflet) * part * part);
            }
            return c;
        };

        // (2026-12-09, saccades du téléphone : chaque bulle de message, à sa taille, faisait dessiner pixel par pixel une texture
        // neuve de ~700 × 200 pixels, 125-160 ms à l'ouverture d'une conversation ; la coque, 1 000 × 2 000 pixels au premier
        // affichage.) Le même relief, posé sur l'image en 9 tranches : une petite texture étirée, l'image identique à l'écran.
        // - sans dégradé ni reflet (haut = bas, reflet 0) : un carré, un seul par rayon et par couleur, étiré dans les deux sens ;
        // - sinon : une bande étroite à la hauteur de l'élément, étirée seulement en largeur (le dégradé reste exact).
        // Les colonnes à plus de (rayon + 4) du bord sont toutes pareilles (le coin et le bord bombé tiennent dans 4 unités) : c'est elles qu'on étire.
        public static void PoserRelief(UnityEngine.UI.Image image, float largeur, float hauteur, float rayon, Color haut, Color bas, Color bord, float reflet = 0.45f)
        {
            float marge = rayon + 4f, cote = 2f * marge + 2f;
            if (largeur <= cote)
            {
                image.sprite = Relief(largeur, hauteur, rayon, haut, bas, bord, reflet);
                image.type = UnityEngine.UI.Image.Type.Simple;
                return;
            }
            bool carre = haut == bas && reflet == 0f && hauteur > cote;
            float h = carre ? cote : hauteur;
            string cle = $"etire{h}r{rayon}{haut}{bas}{bord}{reflet}";
            if (!reliefs.TryGetValue(cle, out var sprite) || !sprite)
            {
                var plein = Forme(cle + "plein", cote, h, rayon, 0, PeintureRelief(haut, bas, bord, reflet));
                float bx = marge * Densite, by = carre ? marge * Densite : 0f;
                sprite = Sprite.Create(plein.texture, plein.rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(bx, by, bx, by));
                reliefs[cle] = sprite;
            }
            image.sprite = sprite;
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.fillCenter = true;
            image.pixelsPerUnitMultiplier = Densite;
        }

        // Une feuille de papier : un grain léger, et des bords un peu plus sombres, comme usés. Grande : un pixel par unité suffit.
        public static Sprite Feuille(float largeur, float hauteur, float rayon, Color couleur) =>
            Forme($"feuille{largeur}x{hauteur}{couleur}", largeur, hauteur, rayon, 0, (t, e) =>
            {
                float grain = Random.Range(-0.018f, 0.018f), usure = e < 26f ? (1f - e / 26f) * 0.09f : 0f;
                Color c = couleur * (1f + grain - usure);
                c.a = 1f;
                return c;
            }, 1f);

        // Une surface enfoncée : l'ombre tombe du bord sur elle, comme une feuille posée au fond d'un cadre.
        public static Sprite Creux(float largeur, float hauteur, float rayon, Color haut, Color bas) =>
            Forme($"creux{largeur}x{hauteur}r{rayon}{haut}{bas}", largeur, hauteur, rayon, 0, (t, e) =>
            {
                Color c = Color.Lerp(bas, haut, t);
                if (e >= 8f) return c;
                float part = 1f - e / 8f;
                return Color.Lerp(c, new Color(0.35f, 0.22f, 0.12f), part * part * (t > 0.5f ? 0.75f : 0.4f));
            });

        // Un voile qui part transparent en haut et devient presque opaque vers le bas : l'image au-dessous s'y fond.
        public static Sprite Voile(float largeur, float hauteur, Color couleur) =>
            Forme($"voile{largeur}x{hauteur}{couleur}", largeur, hauteur, 1f, 0, (t, e) =>
            {
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 0.42f, t));
                return new Color(couleur.r, couleur.g, couleur.b, Mathf.Lerp(0f, 0.93f, a));
            });

        // Une rainure gravée : l'ombre en haut, le reflet en bas, et ses graduations.
        public static Sprite Rainure(float largeur, float hauteur, Color fond, int graduations) =>
            Forme($"rainure{largeur}x{hauteur}{fond}{graduations}", largeur, hauteur, hauteur / 2f, graduations, (t, e) =>
            {
                Color c = Color.Lerp(fond, fond * 0.82f, t);
                c.a = 1f;
                if (e < 1f) return Color.Lerp(new Color(1f, 1f, 1f, 0.85f), c, t > 0.5f ? 0.25f : e);
                return c;
            });

        // Le remplissage d'une barre, à étirer et à teinter : blanc, plus clair en haut, le bout arrondi.
        public static Sprite Remplissage(float hauteur)
        {
            string cle = "remplissage" + hauteur;
            if (reliefs.TryGetValue(cle, out var deja) && deja) return deja;
            float cote = hauteur + 2f;
            var plein = Forme(cle + "plein", cote, hauteur, hauteur / 2f, 0, (t, e) => Color.Lerp(new Color(0.72f, 0.72f, 0.72f), Color.white, t * t * 0.9f + (t > 0.72f ? 0.2f : 0f)));
            float bord = hauteur / 2f * Densite;
            var sprite = Sprite.Create(plein.texture, plein.rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(bord, 0f, bord, 0f));
            reliefs[cle] = sprite;
            return sprite;
        }

        // Dessine une forme arrondie : `peinture(t, e)` donne la couleur : t, de 0 en bas à 1 en haut ; e, la distance au bord en unités.
        static Sprite Forme(string cle, float largeur, float hauteur, float rayon, int graduations, System.Func<float, float, Color> peinture, float densite = Densite)
        {
            if (reliefs.TryGetValue(cle, out var deja) && deja) return deja;
            int l = Mathf.CeilToInt(largeur * densite), h = Mathf.CeilToInt(hauteur * densite);
            float r = rayon * densite;
            var pixels = new Color32[l * h];
            Vector2 demi = new Vector2(l / 2f - r, h / 2f - r);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < l; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - l / 2f) - demi.x, qy = Mathf.Abs(y + 0.5f - h / 2f) - demi.y;
                    float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                    Color c = peinture((y + 0.5f) / h, -d / densite);
                    if (graduations > 0)
                    {
                        float pas = l / (float)(graduations + 1), ecart = Mathf.Abs(Mathf.Repeat(x + pas / 2f, pas) - pas / 2f);
                        if (x > pas / 2f && x < l - pas / 2f && ecart < Densite * 0.4f) c *= 0.8f;
                    }
                    c.a *= Mathf.Clamp01(0.5f - d);
                    pixels[y * l + x] = c;
                }
            // Avec ses réductions : dessinée plus grande qu'à l'écran, sans elles, elle se crénelle (les barres en dents de scie).
            var texture = new Texture2D(l, h, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            texture.SetPixels32(pixels);
            texture.Apply(true);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, l, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            reliefs[cle] = sprite;
            return sprite;
        }

        // Un élément en relief : une image déjà à sa taille.
        public static Image Surface(Transform parent, string nom, Sprite sprite)
        {
            var image = FabriqueUI.Panneau(parent, nom, Color.white);
            image.sprite = sprite;
            return image;
        }

        // Un trait épais et arrondi passant par ces points.
        static Sprite Trace(params Vector2[] points)
        {
            const int T = 64;
            const float Epaisseur = 6f;
            var pixels = new Color32[T * T];
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = float.MaxValue;
                    for (int i = 0; i + 1 < points.Length; i++) d = Mathf.Min(d, DistanceSegment(p, points[i], points[i + 1]));
                    pixels[y * T + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - (d - Epaisseur)));
                }
            var texture = new Texture2D(T, T, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, T, T), new Vector2(0.5f, 0.5f));
        }

        // Un filet aux coins arrondis, à étirer : un cadre fin, vide au centre.
        public static Image Filet(Transform parent, string nom, Color couleur, float finesse = 2f)
        {
            var image = FabriqueUI.Panneau(parent, nom, couleur);
            image.sprite = SpriteFilet();
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.fillCenter = false;
            image.pixelsPerUnitMultiplier = finesse;
            return image;
        }

        static Sprite filet;

        static Sprite SpriteFilet()
        {
            if (filet) return filet;
            const int T = 48;
            const float Rayon = 12f, Trait = 3f;
            var pixels = new Color32[T * T];
            Vector2 centre = new Vector2(T / 2f, T / 2f), demi = new Vector2(T / 2f - 0.5f - Rayon, T / 2f - 0.5f - Rayon);
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    Vector2 q = new Vector2(Mathf.Abs(x + 0.5f - centre.x), Mathf.Abs(y + 0.5f - centre.y)) - demi;
                    float bord = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - Rayon;
                    float alpha = Mathf.Clamp01(Trait / 2f + 0.5f - Mathf.Abs(bord + Trait / 2f));
                    pixels[y * T + x] = new Color(1f, 1f, 1f, alpha);
                }
            var texture = new Texture2D(T, T, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply();
            float coin = Rayon + 2f;
            return filet = Sprite.Create(texture, new Rect(0f, 0f, T, T), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(coin, coin, coin, coin));
        }

        // Une ombre douce sous une carte : le même arrondi, un peu plus bas, assombri.
        public static Image Ombre(Transform parent, Vector2 ancre, Vector2 position, Vector2 taille, float finesse = 2f)
        {
            // Une ombre large et diffuse, puis une ombre courte et plus dense : c'est ce qui décolle la carte.
            var large = Arrondi(parent, "Ombre large", new Color(0.25f, 0.15f, 0.08f, 0.16f), finesse);
            FabriqueUI.Placer(large.rectTransform, ancre, position + new Vector2(0f, -4f), taille);
            var ombre = Arrondi(parent, "Ombre", new Color(0.25f, 0.15f, 0.08f, 0.4f), finesse);
            FabriqueUI.Placer(ombre.rectTransform, ancre, position + new Vector2(0f, -2f), taille);
            return ombre;
        }

        // Une coche, dessinée par code, blanche (elle se teinte).
        public static Sprite Coche()
        {
            if (coche) return coche;
            return coche = Trace(new Vector2(10f, 32f), new Vector2(26f, 14f), new Vector2(54f, 50f));
        }

        static Sprite coche;

        static float DistanceSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        // Le sprite d'une image de Resources/Fiche, à étirer sans déformer ses bords.
        public static Sprite SpriteTranche(string nom, Vector4 bord)
        {
            string cle = "tranche" + nom;
            if (reliefs.TryGetValue(cle, out var sprite) && sprite) return sprite;
            var texture = Resources.Load<Texture2D>("Fiche/" + nom);
            if (!texture)
            {
                Debug.LogWarning($"Ranch : image introuvable : Resources/Fiche/{nom}.");
                return null;
            }
            return reliefs[cle] = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, bord);
        }

        // Une image de Resources/Fiche étirée sans déformer ses bords (`bord` en pixels : gauche, bas, droite, haut). `finesse` : plus c'est haut, plus ses bords sont fins.
        public static Image Tranchee(Transform parent, string nom, Vector4 bord, float finesse = 1f)
        {
            var image = FabriqueUI.Panneau(parent, nom, Color.white);
            image.sprite = SpriteTranche(nom, bord);
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = finesse;
            return image;
        }

        // Une image de Resources/Fiche, posée telle quelle (ses proportions gardées).
        public static Image Dessin(Transform parent, string nom, Color couleur)
        {
            var image = FabriqueUI.Panneau(parent, nom, couleur);
            image.sprite = Image(nom);
            image.preserveAspect = true;
            return image;
        }

        // Un panneau aux coins arrondis. `finesse` : plus c'est haut, plus les coins sont petits.
        public static Image Arrondi(Transform parent, string nom, Color couleur, float finesse = 2f)
        {
            var image = FabriqueUI.Panneau(parent, nom, couleur);
            image.sprite = IconesDessinees.Arrondi();
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = finesse;
            return image;
        }
    }
}
