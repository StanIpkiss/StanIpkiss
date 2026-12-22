using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Ranch
{
    // DU FOIN QU'ON REMET DANS LA BOTTE, BRIN PAR BRIN (2026-12-22) : les brins se détachent de la fourche, tombent en tournant et s'éparpillent sur la botte ; aucun ne
    // change de taille. Calcul seul (plusieurs cœurs, rien d'Unity) ; PailleEnMouvement en fait un Mesh. Prendre : PrisePaille. Le râtelier : ChutePaille.
    public class MouvementPaille
    {
        // Le modèle de la fourchée (FormePaille), découpé : le corps, puis les brins.
        public class Brins
        {
            public Vector3[] points, normales, centres, dessus;
            public Color[] couleurs;
            public int[] triangles, debuts;   // debuts : le premier point de chaque brin, et la fin
            public int corps;

            public Brins(Vector3[] p, Vector3[] n, Color[] c, int[] t)
            {
                points = p; normales = n; couleurs = c; triangles = t;
                while (corps < c.Length && c[corps].r == c[0].r && c[corps].g == c[0].g && c[corps].b == c[0].b) corps++;   // (le corps est d'une seule couleur)
                var d = new List<int>();
                int loin = corps - 1;
                for (int i = 0; i < t.Length; i += 3)
                {
                    int bas = Mathf.Min(t[i], Mathf.Min(t[i + 1], t[i + 2])), haut = Mathf.Max(t[i], Mathf.Max(t[i + 1], t[i + 2]));
                    if (bas < corps) continue;
                    if (bas > loin) d.Add(bas);
                    loin = Mathf.Max(loin, haut);
                }
                d.Add(p.Length);
                debuts = d.ToArray();
                centres = new Vector3[debuts.Length - 1];
                dessus = new Vector3[centres.Length];
                for (int i = 0; i < centres.Length; i++)
                {
                    int a = debuts[i], b = debuts[i + 1];
                    for (int k = a; k < b; k++) { centres[i] += p[k] / (b - a); dessus[i] += n[k]; }
                    dessus[i] = dessus[i].normalized;
                }
            }
        }

        struct Vol
        {
            public Vector3 depart, cible, axe;
            public Quaternion au, vers;
            public float debut, duree, lent, tour;
            public bool parti;
        }

        const float Pesanteur = 9.81f;
        public const float Lache = 0.16f, Monte = Lache + 0.1f;   // le foin quitte la fourche ; le tas est fini quand le dernier brin touche : rien ne se met à jour après

        readonly Brins b;
        readonly Vol[] vols;
        readonly System.Random hasard = new System.Random();
        public readonly Vector3[] points, normales;
        float finTas;

        public MouvementPaille(Brins brins)
        {
            b = brins;
            vols = new Vol[b.centres.Length];
            points = new Vector3[b.points.Length];
            normales = new Vector3[b.points.Length];
        }

        float H(float a, float z) => a + (z - a) * (float)hasard.NextDouble();

        // Au sol ou sur la botte : couché à plat, dans n'importe quel sens.
        Quaternion Couche(int i)
        {
            Vector3 n = b.dessus[i], axe = new Vector3(-n.z, 0f, n.x);   // n × haut
            float angle = Mathf.Acos(Mathf.Clamp(n.y, -1f, 1f));
            Quaternion plat = axe.sqrMagnitude > 1e-6f ? Tourner(axe.normalized, angle) : Quaternion.identity;
            return Tourner(Vector3.up, H(0f, Mathf.PI * 2f)) * plat;
        }

        // Verser : la fourche se retourne sur place ; chaque brin tombe sous lui, en s'écartant. ou : le dessous ; q, taille : la charge une fois retournée ;
        // poser : où il se pose (la surface), et de combien le foin monte là ; tasMonte : quand le tas est fini (s).
        public void Verser(Vector3 ou, Quaternion q, float taille, System.Func<Vector3, (Vector3 point, float monte)> poser, float tasMonte)
        {
            finTas = tasMonte;
            const int Meches = 40;   // du foin tombe par petits paquets, pas en pluie
            var lache = new float[Meches];
            var ecart = new Vector3[Meches];
            for (int k = 0; k < Meches; k++)
            {
                float a = H(0f, Mathf.PI * 2f), r = 0.17f * Mathf.Sqrt(H(0f, 1f));
                lache[k] = H(0f, 1f);
                ecart[k] = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            }
            for (int i = 0; i < vols.Length; i++)
            {
                int k = hasard.Next(Meches);
                Vector3 d = q * (b.centres[i] * taille);
                // le dessus de la touffe, maintenant dessous, part le premier
                float ordre = Mathf.Clamp01(0.45f * (1f - Mathf.Clamp01(b.centres[i].y / 0.25f)) + 0.5f * lache[k] + H(-0.05f, 0.1f));
                var (point, monte) = poser(ou + new Vector3(d.x, 0f, d.z) * H(1.1f, 1.8f) + ecart[k] + new Vector3(H(-0.05f, 0.05f), 0f, H(-0.05f, 0.05f)));
                vols[i] = new Vol
                {
                    cible = point + Vector3.up * (monte * ordre + H(0.005f, 0.045f)), vers = Couche(i),
                    axe = new Vector3(H(-1f, 1f), H(-1f, 1f), H(-1f, 1f) + 0.01f).normalized, tour = H(-1.6f, 1.6f),
                    debut = Lache * ordre, lent = H(1f, 1.12f),
                };
            }
        }

        // Dans combien de temps les premiers brins touchent (s) : chaque brin du tas apparaît pendant que le foin arrive.
        public static float Temps(float hauteur) => 0.02f + Mathf.Sqrt(2f * Mathf.Max(0.02f, hauteur) / Pesanteur);

        // La paille à cet instant ; m, q, taille : où est la charge de la fourche. Faux : c'est fini.
        public bool Calculer(float t, Vector3 m, Quaternion q, float taille)
        {
            // le corps (le cœur de la touffe) reste caché sous les brins déjà là
            float coeur = 1f - Doux(t / (Lache * 0.6f));
            for (int k = 0; k < b.corps; k++) { points[k] = m + q * (b.points[k] * (coeur * taille)); normales[k] = q * b.normales[k]; }
            const int Paquet = 128;
            int enVol = 0;
            Parallel.For(0, (vols.Length + Paquet - 1) / Paquet, paquet =>
            {
                bool reste = false;
                for (int i = paquet * Paquet, fin = Mathf.Min(i + Paquet, vols.Length); i < fin; i++) reste |= Placer(i, t, m, q, taille);
                if (reste) System.Threading.Interlocked.Increment(ref enVol);
            });
            return enVol > 0;
        }

        bool Placer(int i, float t, Vector3 m, Quaternion q, float taille)
        {
            ref Vol v = ref vols[i];
            Vector3 surLesDents = m + q * (b.centres[i] * taille), centre = surLesDents;
            Quaternion sens = q;
            bool reste = true, cache = false;
            if (t >= v.debut)
            {
                if (!v.parti)
                {
                    v.parti = true;
                    v.depart = surLesDents;
                    v.au = q;
                    v.duree = v.lent * Mathf.Sqrt(2f * Mathf.Max(0.02f, v.depart.y - v.cible.y) / Pesanteur);
                }
                float u = (t - v.debut) / v.duree;
                if (u < 1f)
                {
                    float cote = 1f - (1f - u) * Mathf.Sqrt(1f - u);
                    centre = new Vector3(Mathf.Lerp(v.depart.x, v.cible.x, cote), Mathf.Lerp(v.depart.y, v.cible.y, Mathf.Pow(u, 1.7f)), Mathf.Lerp(v.depart.z, v.cible.z, cote));
                    sens = Tourner(v.axe, v.tour * Mathf.Sin(Mathf.PI * u)) * Entre(v.au, v.vers, u);
                }
                else
                {
                    // arrivé : un brin du tas a pris sa place
                    centre = v.cible;
                    sens = v.vers;
                    cache = t > Mathf.Min(finTas, v.debut + v.duree + 0.05f);
                    reste = !cache;
                }
            }
            for (int k = b.debuts[i], fin = b.debuts[i + 1]; k < fin; k++)
            {
                points[k] = cache ? centre : centre + sens * ((b.points[k] - b.centres[i]) * taille);
                normales[k] = sens * b.normales[k];
            }
            return reste;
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

        static Quaternion Entre(Quaternion a, Quaternion z, float k)
        {
            float g = 1f - k, d = a.x * z.x + a.y * z.y + a.z * z.z + a.w * z.w < 0f ? -k : k;
            float x = a.x * g + z.x * d, y = a.y * g + z.y * d, c = a.z * g + z.z * d, w = a.w * g + z.w * d, l = Mathf.Sqrt(x * x + y * y + c * c + w * w);
            return l < 1e-5f ? z : new Quaternion(x / l, y / l, c / l, w / l);
        }
    }
}
