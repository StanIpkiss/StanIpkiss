using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Ce que partagent les « coques » du cheval (Salissure : la boue, la terre, la poussière) : copies un peu plus grosses des morceaux du modèle, avec
    // une texture dont l'alpha est un masque. Trouver le point d'une coque que frappe un rayon (jet d'eau, brosse) et y percer un trou dans une copie de la
    // texture (alpha à 0 : la boue, les poils n'y sont plus), sans collider ni mesh lisible ailleurs que sur la coque.
    public static class OutilsCoque
    {
        public const int TaillePeinture = 128;

        // Les données du maillage (tous les morceaux du cheval sont des cubes : le même maillage), lues une fois.
        static Mesh cacheMaillage;
        static Vector3[] cacheSommets;
        static Vector2[] cacheUV;
        static int[] cacheIndices;

        static void Charger(Mesh maillage)
        {
            if (maillage == cacheMaillage) return;
            cacheMaillage = maillage;
            cacheSommets = maillage.vertices;
            cacheUV = maillage.uv;
            cacheIndices = maillage.triangles;
        }

        // Moller-Trumbore : le rayon (o, d) frappe-t-il le triangle ? « distance » : le multiple de d ; « uv » : coordonnées barycentriques (sommets 1 et 2).
        static bool RayonTriangle(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c, out float distance, out Vector2 uv)
        {
            distance = 0f;
            uv = default;
            Vector3 e1 = b - a, e2 = c - a, p = Vector3.Cross(d, e2);
            float det = Vector3.Dot(e1, p);
            if (Mathf.Abs(det) < 1e-8f) return false;
            float inv = 1f / det;
            Vector3 s = o - a;
            float u = Vector3.Dot(s, p) * inv;
            if (u < 0f || u > 1f) return false;
            Vector3 q = Vector3.Cross(s, e1);
            float v = Vector3.Dot(d, q) * inv;
            if (v < 0f || u + v > 1f) return false;
            distance = Vector3.Dot(e2, q) * inv;
            uv = new Vector2(u, v);
            return distance > 0f;
        }

        // Le morceau (parmi « rendus », ceux qui sont visibles) que le rayon (origine, direction) touche en premier : son indice dans la liste, le triangle,
        // les coordonnées barycentriques du point touché et sa distance.
        public static bool Toucher(List<Renderer> rendus, Vector3 origine, Vector3 direction, out int indice, out int triangle, out Vector2 coordonnees, out float distance)
        {
            indice = -1;
            triangle = 0;
            coordonnees = default;
            distance = float.MaxValue;
            for (int k = 0; k < rendus.Count; k++)
            {
                var rendu = rendus[k];
                if (!rendu || !rendu.enabled) continue;
                var filtre = rendu.GetComponent<MeshFilter>();
                if (!filtre || !filtre.sharedMesh) continue;
                var t = rendu.transform;
                Vector3 o = t.InverseTransformPoint(origine), d = t.InverseTransformVector(direction);
                Charger(filtre.sharedMesh);
                var sommets = cacheSommets;
                var indices = cacheIndices;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    if (!RayonTriangle(o, d, sommets[indices[i]], sommets[indices[i + 1]], sommets[indices[i + 2]], out float dist, out Vector2 uv)) continue;
                    if (dist >= distance) continue;
                    distance = dist;
                    indice = k;
                    triangle = i;
                    coordonnees = uv;
                }
            }
            return indice >= 0;
        }

        // Perce la peinture de cette coque autour du point touché : chaque texel de la fenêtre est ramené, par la carte (UV -> plan du triangle), à un point du
        // monde ; ceux qui sont à moins de « rayon » du point touché perdent leur masque (franchement au centre, en douceur au bord). La peinture est une copie
        // de la texture « reference » (créée au premier trou) dont la lecture doit être permise.
        public static void Percer(Renderer rendu, int triangle, Vector2 barycentre, Vector3 pointMonde, float rayon, Texture2D reference,
            ref Texture2D peinture, ref Color32[] pixels)
        {
            var maillage = rendu.GetComponent<MeshFilter>().sharedMesh;
            Charger(maillage);
            var sommets = cacheSommets;
            var coord = cacheUV;
            var indices = cacheIndices;
            int i0 = indices[triangle], i1 = indices[triangle + 1], i2 = indices[triangle + 2];
            Vector3 v0 = sommets[i0], e1 = sommets[i1] - v0, e2 = sommets[i2] - v0;
            Vector2 uv0 = coord[i0], du1 = coord[i1] - uv0, du2 = coord[i2] - uv0;
            float det = du1.x * du2.y - du1.y * du2.x;
            if (Mathf.Abs(det) < 1e-8f) return;
            var t = rendu.transform;
            Vector2 uvTouche = uv0 + du1 * barycentre.x + du2 * barycentre.y;

            if (!peinture)
            {
                peinture = new Texture2D(TaillePeinture, TaillePeinture, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Peinture" };
                pixels = new Color32[TaillePeinture * TaillePeinture];
                for (int y = 0; y < TaillePeinture; y++)
                    for (int x = 0; x < TaillePeinture; x++)
                        pixels[y * TaillePeinture + x] = reference.GetPixelBilinear((x + 0.5f) / TaillePeinture, (y + 0.5f) / TaillePeinture);
            }
            // La taille de la fenêtre : le rayon en UV (les UV par mètre le long des arêtes du triangle).
            float parMetre = Mathf.Max(du1.magnitude / Mathf.Max(1e-4f, t.TransformVector(e1).magnitude), du2.magnitude / Mathf.Max(1e-4f, t.TransformVector(e2).magnitude));
            float ru = rayon * parMetre * 1.25f;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((uvTouche.x - ru) * TaillePeinture)), x1 = Mathf.Min(TaillePeinture - 1, Mathf.CeilToInt((uvTouche.x + ru) * TaillePeinture));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((uvTouche.y - ru) * TaillePeinture)), y1 = Mathf.Min(TaillePeinture - 1, Mathf.CeilToInt((uvTouche.y + ru) * TaillePeinture));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 d = new Vector2((x + 0.5f) / TaillePeinture - uv0.x, (y + 0.5f) / TaillePeinture - uv0.y);
                    float s = (d.x * du2.y - d.y * du2.x) / det, u = (du1.x * d.y - du1.y * d.x) / det;
                    float ecart = (t.TransformPoint(v0 + e1 * s + e2 * u) - pointMonde).magnitude;
                    if (ecart >= rayon) continue;
                    // Au centre, plus rien ; vers le bord, de moins en moins.
                    float reste = Mathf.SmoothStep(0.45f, 1f, ecart / rayon);
                    var pixel = pixels[y * TaillePeinture + x];
                    pixel.a = (byte)(pixel.a * reste);
                    pixels[y * TaillePeinture + x] = pixel;
                }
            peinture.SetPixels32(pixels);
            peinture.Apply(false);
        }
    }
}
