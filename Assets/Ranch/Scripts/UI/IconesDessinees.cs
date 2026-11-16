using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // Les images d'interface qui n'existent pas en fichier, dessinées par code : un disque, des anneaux, un cadre arrondi, une main (pour caresser), des barres (l'état)
    // et les images des jauges (goutte, assiette et couverts, croix, étincelles).
    public static class IconesDessinees
    {
        static Sprite cercle, main, arrondi, barres, goutte, assiette, croix, etincelles, eclair;
        static readonly Dictionary<int, Sprite> anneaux = new Dictionary<int, Sprite>();

        public static Sprite Cercle()
        {
            if (cercle) return cercle;
            const int T = 128;
            var pixels = new Color32[T * T];
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(T / 2f, T / 2f)) - (T / 2f - 1f);
                    pixels[y * T + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
                }
            return cercle = Fabriquer(pixels, T);
        }

        // Un anneau : plein entre « partDuTrou » (du rayon extérieur) et le bord.
        public static Sprite Anneau(float partDuTrou)
        {
            int cle = Mathf.RoundToInt(partDuTrou * 1000f);
            if (anneaux.TryGetValue(cle, out var dejaFait) && dejaFait) return dejaFait;
            const int T = 256;
            var pixels = new Color32[T * T];
            float rext = T / 2f - 1f, rint = rext * partDuTrou;
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(T / 2f, T / 2f));
                    float alpha = Mathf.Clamp01(0.5f - (r - rext)) * Mathf.Clamp01(0.5f + (r - rint));
                    pixels[y * T + x] = new Color(1f, 1f, 1f, alpha);
                }
            return anneaux[cle] = Fabriquer(pixels, T);
        }

        // Un rectangle aux coins arrondis, à étirer (Image « Sliced ») : le cadre du panneau d'état.
        public static Sprite Arrondi()
        {
            if (arrondi) return arrondi;
            const int T = 48;
            const float Rayon = 12f;
            var pixels = new Color32[T * T];
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float d = DistBoite(new Vector2(x + 0.5f, y + 0.5f), new Vector2(T / 2f, T / 2f), new Vector2(T / 2f - 0.5f, T / 2f - 0.5f), Rayon);
                    pixels[y * T + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
                }
            return arrondi = Fabriquer(pixels, T, new Vector4(Rayon + 2f, Rayon + 2f, Rayon + 2f, Rayon + 2f));
        }

        // L'état : quatre barres de plus en plus hautes, crème.
        public static Sprite Barres()
        {
            if (barres) return barres;
            return barres = Dessiner(new Color(0.93f, 0.88f, 0.78f), p =>
            {
                for (int i = 0; i < 4; i++)
                {
                    float haut = 34f + i * 22f;
                    if (DistBoite(p, new Vector2(25f + i * 26f, 18f + haut / 2f), new Vector2(9f, haut / 2f), 3f) <= 0f) return true;
                }
                return false;
            });
        }

        // La soif : une goutte, la pointe en haut (un disque et le cône tangent qui monte jusqu'à la pointe).
        public static Sprite Goutte()
        {
            if (goutte) return goutte;
            const float Cx = 64f, Cy = 50f, R = 32f, Pointe = 118f;
            float d = Pointe - Cy, pente = R / Mathf.Sqrt(d * d - R * R), basCone = Cy + R * R / d;
            return goutte = Dessiner(Color.white, p =>
                (p - new Vector2(Cx, Cy)).sqrMagnitude <= R * R
                || (p.y >= basCone && p.y <= Pointe && Mathf.Abs(p.x - Cx) <= (Pointe - p.y) * pente));
        }

        // La faim : une assiette vue de dessus (le bord, un creux, le fond), une fourchette à gauche et un couteau à droite. Traits épais : l'image est petite à l'écran.
        public static Sprite Assiette()
        {
            if (assiette) return assiette;
            return assiette = Dessiner(Color.white, p =>
            {
                float r = Vector2.Distance(p, new Vector2(66f, 64f));
                if ((r >= 26f && r <= 36f) || r <= 18f) return true;
                // La fourchette : le manche, la base, deux dents.
                if (DistCapsule(p, new Vector2(15f, 12f), new Vector2(15f, 74f), 5f) <= 0f) return true;
                if (DistBoite(p, new Vector2(15f, 80f), new Vector2(11f, 7f), 4f) <= 0f) return true;
                if (DistCapsule(p, new Vector2(8f, 82f), new Vector2(8f, 114f), 3.5f) <= 0f || DistCapsule(p, new Vector2(22f, 82f), new Vector2(22f, 114f), 3.5f) <= 0f) return true;
                // Le couteau : le manche, la lame arrondie au bout, plus large d'un côté.
                if (DistCapsule(p, new Vector2(115f, 12f), new Vector2(115f, 62f), 5f) <= 0f) return true;
                return DistBoite(p, new Vector2(117f, 88f), new Vector2(7f, 28f), 6f) <= 0f;
            });
        }

        // La santé : une croix aux bouts arrondis.
        public static Sprite Croix()
        {
            if (croix) return croix;
            var c = new Vector2(64f, 64f);
            return croix = Dessiner(Color.white, p =>
                DistBoite(p, c, new Vector2(17f, 50f), 6f) <= 0f || DistBoite(p, c, new Vector2(50f, 17f), 6f) <= 0f);
        }

        // La propreté : trois étoiles à quatre branches (une grande, deux petites).
        public static Sprite Etincelles()
        {
            if (etincelles) return etincelles;
            return etincelles = Dessiner(Color.white, p =>
                DansEtoile(p, new Vector2(54f, 56f), 46f) || DansEtoile(p, new Vector2(100f, 102f), 20f) || DansEtoile(p, new Vector2(102f, 24f), 14f));
        }

        // L'endurance du cheval : un éclair (deux traits épais en zigzag, la pointe en bas).
        public static Sprite Eclair()
        {
            if (eclair) return eclair;
            var forme = new[] { new Vector2(80f, 124f), new Vector2(30f, 60f), new Vector2(62f, 60f), new Vector2(44f, 4f),
                                new Vector2(100f, 74f), new Vector2(68f, 74f), new Vector2(92f, 124f) };
            return eclair = Dessiner(Color.white, p => DansPolygone(p, forme));
        }

        // Le point est-il dans le polygone (règle du nombre de croisements) ?
        static bool DansPolygone(Vector2 p, Vector2[] sommets)
        {
            bool dedans = false;
            for (int i = 0, j = sommets.Length - 1; i < sommets.Length; j = i++)
                if ((sommets[i].y > p.y) != (sommets[j].y > p.y)
                    && p.x < (sommets[j].x - sommets[i].x) * (p.y - sommets[i].y) / (sommets[j].y - sommets[i].y) + sommets[i].x)
                    dedans = !dedans;
            return dedans;
        }

        // Une image de 128 × 128 d'une seule couleur : la forme (« dedans », en pixels depuis le coin bas gauche), adoucie en 4 × 4 points par pixel.
        static Sprite Dessiner(Color couleur, System.Func<Vector2, bool> dedans)
        {
            const int T = 128, S = 4;
            var pixels = new Color32[T * T];
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    int compte = 0;
                    for (int sy = 0; sy < S; sy++)
                        for (int sx = 0; sx < S; sx++)
                            if (dedans(new Vector2(x + (sx + 0.5f) / S, y + (sy + 0.5f) / S))) compte++;
                    var c = couleur;
                    c.a = compte / (float)(S * S);
                    pixels[y * T + x] = c;
                }
            return Fabriquer(pixels, T);
        }

        // « angle » en degrés : le grand axe (vertical à 0) penche vers la gauche quand l'angle est positif.
        static bool DansEllipse(Vector2 p, Vector2 centre, float demiLargeur, float demiHauteur, float angle)
        {
            float a = angle * Mathf.Deg2Rad, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            Vector2 q = p - centre;
            float x = q.x * cos + q.y * sin, y = -q.x * sin + q.y * cos;
            return (x * x) / (demiLargeur * demiLargeur) + (y * y) / (demiHauteur * demiHauteur) <= 1f;
        }

        // Une étoile à quatre branches fines (la courbe √|x| + √|y| = √rayon).
        static bool DansEtoile(Vector2 p, Vector2 centre, float rayon) =>
            Mathf.Sqrt(Mathf.Abs(p.x - centre.x)) + Mathf.Sqrt(Mathf.Abs(p.y - centre.y)) <= Mathf.Sqrt(rayon);

        // Une main ouverte, vue de face (la paume, quatre doigts, le pouce), couleur peau avec un contour brun.
        public static Sprite Main()
        {
            if (main) return main;
            const int T = 128;
            var pixels = new Color32[T * T];
            var peau = new Color(0.96f, 0.8f, 0.64f);
            var contour = new Color(0.42f, 0.26f, 0.15f);
            float[] doigtsX = { 41.5f, 54f, 66.5f, 79f };
            float[] doigtsHaut = { 100f, 110f, 106f, 94f };
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = DistBoite(p, new Vector2(60f, 44f), new Vector2(24f, 20f), 10f);
                    for (int i = 0; i < 4; i++)
                        d = Mathf.Min(d, DistCapsule(p, new Vector2(doigtsX[i], 56f), new Vector2(doigtsX[i], doigtsHaut[i]), 5.6f));
                    d = Mathf.Min(d, DistCapsule(p, new Vector2(38f, 38f), new Vector2(18f, 62f), 7.5f));
                    var couleur = d > -3.2f ? contour : peau;
                    couleur.a = Mathf.Clamp01(0.5f - d);
                    pixels[y * T + x] = couleur;
                }
            return main = Fabriquer(pixels, T);
        }

        // « bords » : les marges qui ne s'étirent pas (Image « Sliced »).
        static Sprite Fabriquer(Color32[] pixels, int taille, Vector4 bords = default)
        {
            var texture = new Texture2D(taille, taille, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, taille, taille), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, bords);
        }

        static float DistBoite(Vector2 p, Vector2 centre, Vector2 demi, float arrondi)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x - centre.x), Mathf.Abs(p.y - centre.y)) - (demi - Vector2.one * arrondi);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - arrondi;
        }

        static float DistCapsule(Vector2 p, Vector2 a, Vector2 b, float rayon)
        {
            Vector2 ab = b - a, ap = p - a;
            float t = Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude);
            return (ap - ab * t).magnitude - rayon;
        }
    }
}
