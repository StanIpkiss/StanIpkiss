using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un tas de fumier low poly fabriqué par code (dôme irrégulier à facettes plates, rayon 1, posé sur y = 0) : les tas du pâturage, ce que
    // porte la fourche et les mottes épandues. Quelques variantes, partagées.
    public static class FormeFumier
    {
        const int Variantes = 4, Cotes = 8;
        static readonly Mesh[] formes = new Mesh[Variantes];
        static AudioClip bruit;

        public static Mesh Dome(int variante)
        {
            int v = Mathf.Abs(variante) % Variantes;
            return formes[v] ? formes[v] : formes[v] = Creer(v);
        }

        static Mesh Creer(int variante)
        {
            var hasard = new System.Random(31 + variante);
            float Autour(float ecart) => 1f + ((float)hasard.NextDouble() * 2f - 1f) * ecart;
            float[] rayons = { 1f, 0.8f, 0.42f }, hauteurs = { 0f, 0.3f, 0.58f };
            var anneaux = new Vector3[3, Cotes];
            for (int a = 0; a < 3; a++)
                for (int c = 0; c < Cotes; c++)
                {
                    float angle = (c + a * 0.5f) / Cotes * Mathf.PI * 2f, r = rayons[a] * Autour(0.16f);
                    anneaux[a, c] = new Vector3(Mathf.Cos(angle) * r, hauteurs[a] * (a == 0 ? 0f : Autour(0.2f)), Mathf.Sin(angle) * r);
                }
            var sommet = new Vector3(0.08f, 0.72f, -0.05f);
            var points = new List<Vector3>();
            // (chaque facette a ses propres sommets : des facettes plates)
            void Facette(Vector3 a, Vector3 b, Vector3 c) { points.Add(a); points.Add(c); points.Add(b); }
            for (int c = 0; c < Cotes; c++)
            {
                int d = (c + 1) % Cotes;
                for (int a = 0; a < 2; a++)
                {
                    Facette(anneaux[a, c], anneaux[a, d], anneaux[a + 1, c]);
                    Facette(anneaux[a, d], anneaux[a + 1, d], anneaux[a + 1, c]);
                }
                Facette(anneaux[2, c], anneaux[2, d], sommet);
            }
            var triangles = new int[points.Count];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
            var forme = new Mesh { name = $"Fumier {variante}", hideFlags = HideFlags.DontSave };
            forme.SetVertices(points);
            forme.SetTriangles(triangles, 0);
            forme.RecalculateNormals();
            forme.RecalculateBounds();
            return forme;
        }

        // Une pelletée : un bruit mat et court.
        public static AudioClip Bruit
        {
            get
            {
                if (bruit) return bruit;
                const int frequence = 44100;
                var hasard = new System.Random(8);
                var donnees = new float[(int)(frequence * 0.28f)];
                float bas = 0f;
                for (int i = 0; i < donnees.Length; i++)
                {
                    float t = i / (float)donnees.Length;
                    bas += 0.06f * ((float)(hasard.NextDouble() * 2.0 - 1.0) - bas);
                    donnees[i] = bas * 2.6f * Mathf.Min(1f, t * 30f) * Mathf.Exp(-t * 6f);
                }
                bruit = AudioClip.Create("Pelletée", donnees.Length, 1, frequence, false);
                bruit.SetData(donnees, 0);
                return bruit;
            }
        }
    }
}
