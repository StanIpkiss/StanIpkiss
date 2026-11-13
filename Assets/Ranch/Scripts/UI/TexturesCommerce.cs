using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les textures des menus de commerce (2026-11-10, Benjamin : « le fond est bien, ça manque juste un peu de texture »), dessinées par
    // code à la taille de chaque élément (1 pixel par unité d'interface), faites une fois :
    //  - Papier : la surface crème, avec un grain fin, des variations douces (comme une feuille épaisse), des bords un peu assombris ;
    //  - Cuir : le panneau brun, avec un grain de cuir (pores, plis doux), des bords plus sombres et une couture claire à l'intérieur ;
    //  - Or : le bouton de vente, un dégradé doré légèrement brossé, un liseré sombre.
    // Discrètes : la lisibilité d'abord.
    public static class TexturesCommerce
    {
        static readonly Dictionary<string, Sprite> faites = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => faites.Clear();

        public static Sprite Papier(float largeur, float hauteur, float rayon, Color haut, Color bas, Color bord) =>
            Forme($"papier{largeur}x{hauteur}{haut}{bas}", largeur, hauteur, rayon, (x, y, t, e) =>
            {
                Color c = Color.Lerp(bas, haut, t);
                float doux = Mathf.PerlinNoise(x * 0.012f + 3.1f, y * 0.012f + 7.7f) - 0.5f;          // grandes variations
                float fibre = Mathf.PerlinNoise(x * 0.09f, y * 0.35f) - 0.5f;                          // fibres, plutôt horizontales
                float grain = Bruit(x, y) - 0.5f;
                float usure = e < 40f ? (1f - e / 40f) * 0.07f : 0f;
                c *= 1f + doux * 0.06f + fibre * 0.03f + grain * 0.035f - usure;
                if (e < 1.5f) c = Color.Lerp(bord, c, e / 1.5f);
                c.a = 1f;
                return c;
            });

        public static Sprite Cuir(float largeur, float hauteur, float rayon, Color haut, Color bas, Color bord, Color couture) =>
            Forme($"cuir{largeur}x{hauteur}{haut}{bas}", largeur, hauteur, rayon, (x, y, t, e) =>
            {
                Color c = Color.Lerp(bas, haut, t);
                float pores = Mathf.PerlinNoise(x * 0.32f + 11f, y * 0.32f + 5f) - 0.5f;
                float plis = Mathf.PerlinNoise(x * 0.025f + 2f, y * 0.04f + 9f) - 0.5f;
                float grain = Bruit(x, y) - 0.5f;
                float bordSombre = e < 28f ? (1f - e / 28f) * 0.22f : 0f;
                c *= 1f + pores * 0.09f + plis * 0.1f + grain * 0.05f - bordSombre;
                // la couture : des points clairs à 9 unités du bord
                if (e > 8f && e < 10f && Mathf.Repeat((x + y) * 0.5f, 7f) < 4f) c = Color.Lerp(c, couture, couture.a);
                if (e < 1.5f) c = Color.Lerp(bord, c, e / 1.5f);
                c.a = 1f;
                return c;
            });

        public static Sprite Or(float largeur, float hauteur, float rayon) =>
            Forme($"or{largeur}x{hauteur}", largeur, hauteur, rayon, (x, y, t, e) =>
            {
                // plus clair, moins orange (Benjamin, 2026-11-10 : « trop orange »)
                Color haut = new Color(0.98f, 0.9f, 0.62f), bas = new Color(0.9f, 0.76f, 0.44f), bord = new Color(0.6f, 0.46f, 0.22f);
                Color c = Color.Lerp(bas, haut, Mathf.SmoothStep(0f, 1f, t));
                float brosse = Mathf.PerlinNoise(x * 0.02f, y * 0.6f) - 0.5f;
                c *= 1f + brosse * 0.06f + (Bruit(x, y) - 0.5f) * 0.03f;
                if (t > 0.86f && e > 2f) c = Color.Lerp(c, new Color(1f, 0.93f, 0.7f), (t - 0.86f) / 0.14f * 0.45f);   // le reflet du haut
                if (e < 2f) c = Color.Lerp(bord, c, e / 2f);
                c.a = 1f;
                return c;
            });

        // Le bouton de vente, en vert (Benjamin, 2026-11-10 : « vendre au boucher, faudrait que ça soit vert ») : même dégradé brossé que l'or.
        public static Sprite Vert(float largeur, float hauteur, float rayon) =>
            Forme($"vert{largeur}x{hauteur}", largeur, hauteur, rayon, (x, y, t, e) =>
            {
                Color haut = new Color(0.47f, 0.68f, 0.34f), bas = new Color(0.31f, 0.51f, 0.22f), bord = new Color(0.17f, 0.3f, 0.11f);
                Color c = Color.Lerp(bas, haut, Mathf.SmoothStep(0f, 1f, t));
                float brosse = Mathf.PerlinNoise(x * 0.02f, y * 0.6f) - 0.5f;
                c *= 1f + brosse * 0.06f + (Bruit(x, y) - 0.5f) * 0.03f;
                if (t > 0.86f && e > 2f) c = Color.Lerp(c, new Color(0.8f, 0.95f, 0.7f), (t - 0.86f) / 0.14f * 0.35f);
                if (e < 2f) c = Color.Lerp(bord, c, e / 2f);
                c.a = 1f;
                return c;
            });

        // Le cadre d'un tampon encreur (le verdict sur la photo, 2026-11-10) : deux filets arrondis, l'encre un peu usée par endroits. Blanc :
        // il prend la couleur du verdict.
        public static Sprite Tampon(float largeur, float hauteur)
        {
            string cle = $"tampon{largeur}x{hauteur}";
            if (faites.TryGetValue(cle, out var deja) && deja) return deja;
            int l = Mathf.CeilToInt(largeur * 2f), h = Mathf.CeilToInt(hauteur * 2f);
            var pixels = new Color32[l * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < l; x++)
                {
                    float px = (x + 0.5f) / 2f, py = (y + 0.5f) / 2f;
                    float exterieur = Boite(px, py, largeur, hauteur, 2f, 9f), interieur = Boite(px, py, largeur, hauteur, 9f, 5f);
                    float trait = Mathf.Min(Mathf.Abs(exterieur) - 2.4f, Mathf.Abs(interieur) - 1.2f);
                    float a = Mathf.Clamp01(0.5f - trait * 2f);
                    float usure = Mathf.PerlinNoise(px * 0.12f + 4f, py * 0.12f + 1f) * 0.6f + Bruit(px * 3f, py * 3f) * 0.4f;
                    a *= Mathf.SmoothStep(0.18f, 0.42f, usure);
                    pixels[y * l + x] = new Color(1f, 1f, 1f, a);
                }
            var texture = new Texture2D(l, h, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, name = cle };
            texture.SetPixels32(pixels);
            texture.Apply(true);
            return faites[cle] = Sprite.Create(texture, new Rect(0f, 0f, l, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        // Distance au bord d'un rectangle arrondi posé dans (0, 0, largeur, hauteur), à `marge` du bord.
        static float Boite(float x, float y, float largeur, float hauteur, float marge, float rayon)
        {
            float qx = Mathf.Abs(x - largeur / 2f) - (largeur / 2f - marge - rayon), qy = Mathf.Abs(y - hauteur / 2f) - (hauteur / 2f - marge - rayon);
            return new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - rayon;
        }

        // Une pièce : un disque crème cerclé d'or (le « € » s'écrit par-dessus).
        public static Sprite Piece()
        {
            const int T = 96;
            if (faites.TryGetValue("piece", out var deja) && deja) return deja;
            var pixels = new Color32[T * T];
            Vector2 centre = new Vector2(T / 2f, T / 2f);
            Color creme = new Color(0.99f, 0.95f, 0.84f), anneau = new Color(0.55f, 0.38f, 0.12f), anneauClair = new Color(0.82f, 0.62f, 0.27f);
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), centre);
                    float r = T / 2f - 1f;
                    Color c = d > r - 6f ? Color.Lerp(anneauClair, anneau, Mathf.InverseLerp(r - 6f, r, d)) : d > r - 9f ? anneau : creme;
                    c.a = Mathf.Clamp01(r - d + 0.5f);
                    pixels[y * T + x] = c;
                }
            var texture = new Texture2D(T, T, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, name = "Pièce" };
            texture.SetPixels32(pixels);
            texture.Apply(true);
            return faites["piece"] = Sprite.Create(texture, new Rect(0f, 0f, T, T), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        // Un bruit fin, toujours le même pour un pixel donné.
        static float Bruit(float x, float y)
        {
            uint h = (uint)(Mathf.FloorToInt(x) * 374761393 + Mathf.FloorToInt(y) * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }

        // Une forme arrondie : `peinture(x, y, t, e)` donne la couleur : x, y en unités ; t de 0 en bas à 1 en haut ; e, la distance au bord.
        static Sprite Forme(string cle, float largeur, float hauteur, float rayon, System.Func<float, float, float, float, Color> peinture)
        {
            if (faites.TryGetValue(cle, out var deja) && deja) return deja;
            int l = Mathf.CeilToInt(largeur), h = Mathf.CeilToInt(hauteur);
            var pixels = new Color32[l * h];
            Vector2 demi = new Vector2(l / 2f - rayon, h / 2f - rayon);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < l; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - l / 2f) - demi.x, qy = Mathf.Abs(y + 0.5f - h / 2f) - demi.y;
                    float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - rayon;
                    Color c = peinture(x, y, (y + 0.5f) / h, -d);
                    c.a *= Mathf.Clamp01(0.5f - d);
                    pixels[y * l + x] = c;
                }
            var texture = new Texture2D(l, h, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4, name = cle };
            texture.SetPixels32(pixels);
            texture.Apply(true);
            return faites[cle] = Sprite.Create(texture, new Rect(0f, 0f, l, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
    }
}
