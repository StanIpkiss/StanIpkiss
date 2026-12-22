using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Ranch
{
    // UNE FOURCHÉE QUI SORT DE LA BOTTE (2026-12-22, validé dans Blender). Avant, la touffe perçait le dessus de la botte comme une boule. Ici, elle est faite des brins
    // qui étaient à la surface (MaillageBotte.Partir), à leur place exacte : le morceau se soulève d'un bloc avec la fourche, puis se resserre sur les dents.
    // Un brin garde sa taille. Calcul seul, dans le repère de la botte ; PailleEnMouvement en fait un Mesh.
    public class PrisePaille
    {
        // Un brin de la botte qui part ; fond : le foin qui reste dessous ; clair : sa clarté.
        public struct Brin
        {
            public Vector3 centre, sens, dessus;
            public float fond, clair;
        }

        public const float Duree = 0.42f;   // tous les brins sont sur les dents (s)

        readonly MouvementPaille.Brins b;
        readonly System.Random hasard = new System.Random();
        public readonly Vector3[] points, normales;
        readonly Vector3[] depart;
        readonly Quaternion[] au;
        readonly float[] retard, serre;
        Vector3 m0;
        Quaternion q0Inverse;

        public PrisePaille(MouvementPaille.Brins modele)
        {
            b = modele;
            int n = b.centres.Length;
            points = new Vector3[b.points.Length];
            normales = new Vector3[b.points.Length];
            depart = new Vector3[n];
            au = new Quaternion[n];
            retard = new float[n];
            serre = new float[n];
        }

        // partis : ce que la touffe emporte ; m, q, taille : la charge de la fourche à cet instant.
        public void Lancer(List<Brin> partis, Vector3 m, Quaternion q, float taille)
        {
            m0 = m;
            q0Inverse = new Quaternion(-q.x, -q.y, -q.z, q.w);
            int n = b.centres.Length;
            for (int i = 0; i < n; i++)
            {
                depart[i] = m + q * (b.centres[i] * taille);
                au[i] = q;
                retard[i] = 0f;
                serre[i] = 0.1f;
            }
            if (partis.Count == 0) return;
            for (int i = partis.Count - 1; i > 0; i--)
            {
                int j = hasard.Next(i + 1);
                (partis[i], partis[j]) = (partis[j], partis[i]);
            }
            if (partis.Count > n) partis.RemoveRange(n, partis.Count - n);
            int dessus = partis.Count;
            // les plus clairs, et ceux du haut, prennent la place des brins de la surface ; clair contre clair : on ne voit pas l'échange
            var ordre = new int[n];
            var cle = new float[n];
            for (int i = 0; i < n; i++)
            {
                var c = b.couleurs[b.debuts[i]];
                ordre[i] = i;
                cle[i] = -(c.r + c.g + c.b) - 0.35f * (q * b.centres[i]).y + H(-0.03f, 0.03f);
            }
            Array.Sort(cle, ordre);
            partis.Sort((x, y) => y.clair.CompareTo(x.clair));
            const int Rangs = 5;
            for (int g = 0; g < Rangs; g++)
            {
                int de = dessus * g / Rangs, a = dessus * (g + 1) / Rangs;
                if (a > de) Marier(ordre, de, partis.GetRange(de, a - de), m, q);
            }
            if (dessus >= n) return;
            // le reste vient d'en dessous : la plupart juste sous la surface, les autres dans l'épaisseur
            var dedans = new List<Brin>(n - dessus);
            for (int i = 0; i < n - dessus; i++)
            {
                var s = partis[hasard.Next(dessus)];
                float f = H(0f, 1f) * (i < (n - dessus) * 0.6f ? 0.03f : 1f);
                s.centre += new Vector3(H(-0.025f, 0.025f), -Mathf.Clamp(s.centre.y - s.fond, 0.02f, 0.2f) * f - 0.016f, H(-0.03f, 0.03f));
                dedans.Add(s);
            }
            Marier(ordre, dessus, dedans, m, q);
        }

        // Chaque brin de la touffe prend la place d'un brin de la botte, son voisin autant que possible.
        void Marier(int[] ordre, int debut, List<Brin> places, Vector3 m, Quaternion q)
        {
            int n = places.Count;
            Vector3[] a = new Vector3[n], z = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                a[i] = q * b.centres[ordre[debut + i]];
                z[i] = places[i].centre;
            }
            int[] oa = Voisins(a), oz = Voisins(z);
            for (int i = 0; i < n; i++)
            {
                int k = ordre[debut + oa[i]], p = b.debuts[k], fin = b.debuts[k + 1];
                var s = places[oz[i]];
                Vector3 sens = (b.points[fin - 1] + b.points[fin - 2] - b.points[p] - b.points[p + 1]).normalized;
                Quaternion aligne = DeA(sens, s.sens);
                Vector3 face = aligne * b.dessus[k];
                face = (face - s.sens * Vector3.Dot(face, s.sens)).normalized;
                Vector3 voulue = (s.dessus - s.sens * Vector3.Dot(s.dessus, s.sens)).normalized;
                au[k] = Tourner(s.sens, Mathf.Atan2(Vector3.Dot(Vector3.Cross(face, voulue), s.sens), Vector3.Dot(face, voulue))) * aligne;
                depart[k] = s.centre + s.dessus * 0.005f;
                // ceux des dents d'abord, le bord ensuite ; quelques-uns restent accrochés
                float x = s.centre.x - m.x, y = s.centre.z - m.z, loin = Mathf.Clamp01((Mathf.Sqrt(x * x + y * y) - 0.14f) / 0.24f);
                bool traine = H(0f, 1f) < 0.03f + 0.1f * loin;
                retard[k] = traine ? H(0.1f, 0.18f) : 0.09f * loin + H(0f, 0.02f);
                serre[k] = traine ? H(0.14f, 0.2f) : H(0.16f, 0.26f);
            }
        }

        // La paille à cet instant ; m, q, taille : où est la charge de la fourche.
        public void Calculer(float t, Vector3 m, Quaternion q, float taille)
        {
            float coeur = Doux((t - 0.06f) / 0.2f) * taille;   // (le cœur de la touffe, caché dedans)
            for (int k = 0; k < b.corps; k++) { points[k] = m + q * (b.points[k] * coeur); normales[k] = q * b.normales[k]; }
            Quaternion tourne = q * q0Inverse;
            const int Paquet = 128;
            Parallel.For(0, (depart.Length + Paquet - 1) / Paquet, paquet =>
            {
                for (int i = paquet * Paquet, fin = Mathf.Min(i + Paquet, depart.Length); i < fin; i++)
                {
                    float suit = retard[i] < 0.03f ? 1f : Doux((t - retard[i] + 0.03f) / 0.07f), k = Doux((t - retard[i]) / serre[i]);
                    Vector3 centre = Vector3.LerpUnclamped(depart[i], m + tourne * (depart[i] - m0), suit);
                    centre = Vector3.LerpUnclamped(centre, m + q * (b.centres[i] * taille), k);
                    Quaternion sens = Entre(Entre(au[i], tourne * au[i], suit), q, k);
                    for (int j = b.debuts[i], bout = b.debuts[i + 1]; j < bout; j++)
                    {
                        points[j] = centre + sens * ((b.points[j] - b.centres[i]) * taille);
                        normales[j] = sens * b.normales[j];
                    }
                }
            });
        }

        // ───── Outils ─────

        float H(float a, float z) => a + (z - a) * (float)hasard.NextDouble();

        // Les points voisins à la suite : par tranches en x, puis en z.
        static int[] Voisins(Vector3[] p)
        {
            int n = p.Length, tranches = Mathf.Max(1, (int)Mathf.Sqrt(n / 2f)), large = (n + tranches - 1) / tranches;
            var o = new int[n];
            for (int i = 0; i < n; i++) o[i] = i;
            Array.Sort(o, (i, j) => p[i].x.CompareTo(p[j].x));
            var parZ = Comparer<int>.Create((i, j) => p[i].z.CompareTo(p[j].z));
            for (int k = 0; k < n; k += large) Array.Sort(o, k, Mathf.Min(large, n - k), parZ);
            return o;
        }

        static float Doux(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        static Quaternion Tourner(Vector3 axe, float radians)
        {
            float s = Mathf.Sin(radians / 2f);
            return new Quaternion(axe.x * s, axe.y * s, axe.z * s, Mathf.Cos(radians / 2f));
        }

        static Quaternion DeA(Vector3 a, Vector3 z)
        {
            Vector3 x = Vector3.Cross(a, z);
            float s = x.magnitude, c = Vector3.Dot(a, z);
            if (s >= 1e-5f) return Tourner(x / s, Mathf.Atan2(s, c));
            return c > 0f ? Quaternion.identity : Tourner(Vector3.Cross(a, Mathf.Abs(a.x) < 0.7f ? Vector3.right : Vector3.up).normalized, Mathf.PI);
        }

        static Quaternion Entre(Quaternion a, Quaternion z, float k)
        {
            float g = 1f - k, d = a.x * z.x + a.y * z.y + a.z * z.z + a.w * z.w < 0f ? -k : k;
            float x = a.x * g + z.x * d, y = a.y * g + z.y * d, c = a.z * g + z.z * d, w = a.w * g + z.w * d, l = Mathf.Sqrt(x * x + y * y + c * c + w * w);
            return l < 1e-5f ? z : new Quaternion(x / l, y / l, c / l, w / l);
        }
    }
}
