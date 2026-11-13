using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les ICÔNES de la carte de l'agence (2026-11-12, Benjamin : « mets des icônes : le bureau du shérif, une icône de shérif ») : dessinées
    // par code, en blanc (on les teinte), 96 px lissés. Une fois chacune, gardées.
    public static class IconesCarte
    {
        public enum Forme { Point, Etoile, Maison, Cle, Voiture, Mairie }

        static readonly Dictionary<Forme, Sprite> faites = new Dictionary<Forme, Sprite>();

        public static Sprite De(Forme forme)
        {
            if (faites.TryGetValue(forme, out var s) && s) return s;
            s = Dessiner(forme);
            faites[forme] = s;
            return s;
        }

        const int N = 96;

        static Sprite Dessiner(Forme forme)
        {
            var px = new Color32[N * N];
            const int sur = 3;   // 3 × 3 échantillons par pixel : bords lisses
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int dedans = 0;
                    for (int sy = 0; sy < sur; sy++)
                        for (int sx = 0; sx < sur; sx++)
                        {
                            // coordonnées de -1 à 1, y vers le haut
                            float u = ((x + (sx + 0.5f) / sur) / N) * 2f - 1f, v = ((y + (sy + 0.5f) / sur) / N) * 2f - 1f;
                            if (Dedans(forme, u, v)) dedans++;
                        }
                    byte a = (byte)(255 * dedans / (sur * sur));
                    px[y * N + x] = new Color32(255, 255, 255, a);
                }
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "Icône " + forme, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px);
            t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        }

        static bool Dedans(Forme forme, float u, float v)
        {
            switch (forme)
            {
                case Forme.Etoile:
                {
                    // l'étoile du shérif : six branches, une boule au bout de chaque, un trou rond au milieu
                    float r = Mathf.Sqrt(u * u + v * v);
                    if (r < 0.17f) return false;
                    for (int k = 0; k < 6; k++)
                    {
                        float a = Mathf.PI / 2f + k * Mathf.PI / 3f;
                        float bx = Mathf.Cos(a) * 0.8f, by = Mathf.Sin(a) * 0.8f;
                        if ((u - bx) * (u - bx) + (v - by) * (v - by) < 0.13f * 0.13f) return true;
                    }
                    float angle = Mathf.Atan2(v, u) - Mathf.PI / 2f;
                    float secteur = Mathf.Repeat(angle, Mathf.PI / 3f) - Mathf.PI / 6f;   // -30° à +30° autour d'une branche
                    float rayon = Mathf.Lerp(0.8f, 0.4f, Mathf.Abs(secteur) / (Mathf.PI / 6f));
                    return r < rayon;
                }
                case Forme.Maison:
                {
                    // un toit en pointe, un corps carré, une porte
                    bool corps = u > -0.55f && u < 0.55f && v > -0.7f && v < 0.1f;
                    bool toit = v >= 0.05f && v < 0.75f && Mathf.Abs(u) < (0.75f - v) * 1.15f;
                    bool porte = u > -0.15f && u < 0.15f && v > -0.7f && v < -0.25f;
                    return (corps || toit) && !porte;
                }
                case Forme.Cle:
                {
                    // un anneau, une tige, deux dents
                    float cx = -0.42f, cy = 0.35f;
                    float d = Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy));
                    bool anneau = d < 0.38f && d > 0.17f;
                    // la tige, en biais vers le bas à droite
                    float t = ((u - cx) * 0.7071f - (v - cy) * 0.7071f);
                    float ecart = Mathf.Abs((u - cx) * 0.7071f + (v - cy) * 0.7071f);
                    bool tige = t > 0.3f && t < 1.45f && ecart < 0.1f;
                    bool dent1 = t > 1.05f && t < 1.25f && (u - cx) * 0.7071f + (v - cy) * 0.7071f < 0f && ecart < 0.32f;
                    bool dent2 = t > 1.3f && t < 1.45f && (u - cx) * 0.7071f + (v - cy) * 0.7071f < 0f && ecart < 0.26f;
                    return anneau || tige || dent1 || dent2;
                }
                case Forme.Voiture:
                {
                    // la caisse, la cabine, deux roues (creusées dans la caisse)
                    bool roue1 = (u + 0.45f) * (u + 0.45f) + (v + 0.3f) * (v + 0.3f) < 0.2f * 0.2f;
                    bool roue2 = (u - 0.45f) * (u - 0.45f) + (v + 0.3f) * (v + 0.3f) < 0.2f * 0.2f;
                    bool tourRoue = (u + 0.45f) * (u + 0.45f) + (v + 0.3f) * (v + 0.3f) < 0.27f * 0.27f
                                 || (u - 0.45f) * (u - 0.45f) + (v + 0.3f) * (v + 0.3f) < 0.27f * 0.27f;
                    bool caisse = u > -0.85f && u < 0.85f && v > -0.3f && v < 0.12f;
                    bool cabine = v >= 0.1f && v < 0.48f && u > -0.45f + (v - 0.1f) * 0.5f && u < 0.4f - (v - 0.1f) * 0.6f;
                    return roue1 || roue2 || ((caisse || cabine) && !tourRoue);
                }
                case Forme.Mairie:
                {
                    // un fronton, trois colonnes, un socle : la mairie de la ville
                    bool fronton = v > 0.3f && v < 0.75f && Mathf.Abs(u) < (0.75f - v) * 1.9f;
                    bool linteau = v > 0.18f && v <= 0.3f && Mathf.Abs(u) < 0.82f;
                    bool colonne = v > -0.5f && v <= 0.18f && (Mathf.Abs(u) < 0.1f || Mathf.Abs(u - 0.5f) < 0.1f || Mathf.Abs(u + 0.5f) < 0.1f);
                    bool socle = v > -0.75f && v <= -0.5f && Mathf.Abs(u) < 0.85f;
                    return fronton || linteau || colonne || socle;
                }
                default:
                    return u * u + v * v < 0.5f * 0.5f;
            }
        }
    }
}
