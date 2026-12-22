using System.IO;
using UnityEngine;

namespace Ranch
{
    // LE MAILLAGE DE LA GROSSE BOTTE (2026-12-22, Docs/Foin.md, « Le creux »). Le modèle vient de Blender (Paturage.blend, foin.py, exporter()) : un corps et une liste
    // de brins. Le foin qui manque est une grille de hauteurs vue de dessus (c'est tout l'état). Benjamin : « quand on prend du foin, les contours, ça paraît
    // buggé, il faudra faire très attention » : la pente s'éboule, une crête fine tombe, le bord s'arrondit, et chaque brin est REPOSÉ à sa vraie taille, jamais étiré.
    // Les mêmes règles que la classe Creux de foin.py. Calcul seul, sans objet Unity : il se fait
    // sur un autre fil (une dizaine de ms), SupportFoin en fait des Mesh.
    public class MaillageBotte
    {
        const float Pente = 1.15f;     // plus raide, le foin s'éboule
        const float Crete = 0.3f;      // vers le bord de la botte, le foin ne remonte pas plus raide
        const float Dessous = 0.035f;  // la paille du dessous tient entre le corps et le plancher
        const float Fond = Dessous + 0.03f;
        const float DemiX = 1.45f / 2f - 0.05f, DemiZ = 1.05f / 2f - 0.06f;

        struct Anneau { public Vector3 sol, n, d; }
        struct Brin
        {
            public int pas, debut;
            public float tirage, longueur, large, arc, courbe, libre;
            public Color couleur;
            public Vector3 milieu, n, sens;
        }

        // Une version de la botte : toute la paille de près, une partie (plus large) de loin.
        public class Niveau
        {
            public Vector3[] points, normales, serres;
            public Color[] couleurs;
            public int[] triangles;
            internal int[] brins;
            internal float largeur;
        }

        readonly Vector3[] corps, normalesCorps;
        readonly Color[] couleursCorps;
        readonly int[] trianglesCorps;
        readonly Brin[] brins;
        readonly Anneau[] anneaux;
        readonly int nx, nz;
        readonly float bx, bz;
        readonly float[] dessus, hauteurs, travail;
        readonly float moyenneNeuve;
        public readonly Niveau[] niveaux;
        public int[] TrianglesCorps => trianglesCorps;
        public Vector3[] Corps { get; }

        // Où passe la ficelle : juste assez enfoncée pour serrer.
        public float HautFicelle { get; }
        public float FondFicelle { get; }

        // parts : la part des brins gardée par chaque version ; largeurs : de combien ils grossissent pour couvrir pareil.
        public MaillageBotte(byte[] donnees, float[] parts, float[] largeurs)
        {
            using var r = new BinaryReader(new MemoryStream(donnees));
            Vector3 V() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            Color C() => new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), 1f);
            corps = new Vector3[r.ReadInt32()];
            trianglesCorps = new int[r.ReadInt32() * 3];
            brins = new Brin[r.ReadInt32()];
            couleursCorps = new Color[corps.Length];
            normalesCorps = new Vector3[corps.Length];
            Corps = new Vector3[corps.Length];
            for (int i = 0; i < corps.Length; i++) { corps[i] = V(); couleursCorps[i] = C(); }
            for (int i = 0; i < trianglesCorps.Length; i += 3) { trianglesCorps[i] = r.ReadInt32(); trianglesCorps[i + 2] = r.ReadInt32(); trianglesCorps[i + 1] = r.ReadInt32(); }   // (Unity tourne dans l'autre sens)
            nx = r.ReadInt32(); nz = r.ReadInt32(); bx = r.ReadSingle(); bz = r.ReadSingle();
            dessus = new float[nx * nz];
            for (int i = 0; i < dessus.Length; i++) dessus[i] = r.ReadSingle();
            hauteurs = (float[])dessus.Clone();
            travail = new float[dessus.Length];
            moyenneNeuve = Moyenne(dessus);
            var liste = new System.Collections.Generic.List<Anneau>();
            for (int i = 0; i < brins.Length; i++)
            {
                var b = new Brin { pas = r.ReadInt32(), debut = liste.Count, tirage = r.ReadSingle(), longueur = r.ReadSingle(), large = r.ReadSingle(), arc = r.ReadSingle(), courbe = r.ReadSingle(), libre = r.ReadSingle(), couleur = C(), milieu = V(), n = V(), sens = V() };
                for (int q = 0; q <= b.pas; q++) liste.Add(new Anneau { sol = V(), n = V(), d = V() });
                brins[i] = b;
            }
            anneaux = liste.ToArray();
            float haut = 0f, fond = 0f;
            foreach (var p in corps)
                if (Mathf.Abs(p.x) < 0.03f) { haut = Mathf.Max(haut, p.y); fond = Mathf.Max(fond, Mathf.Abs(p.z)); }
            HautFicelle = haut - 0.02f;
            FondFicelle = fond - 0.012f;
            niveaux = new Niveau[parts.Length];
            for (int i = 0; i < parts.Length; i++) niveaux[i] = Preparer(parts[i], largeurs[i]);
            Refaire();
        }

        Niveau Preparer(float part, float largeur)
        {
            var gardes = new System.Collections.Generic.List<int>();
            int points = corps.Length, coins = trianglesCorps.Length;
            for (int i = 0; i < brins.Length; i++)
            {
                if (brins[i].tirage >= part) continue;
                gardes.Add(i);
                points += (brins[i].pas + 1) * 3 + 1;
                coins += brins[i].pas * 12 + 6;
            }
            var v = new Niveau { points = new Vector3[points], normales = new Vector3[points], serres = new Vector3[points], couleurs = new Color[points], triangles = new int[coins], brins = gardes.ToArray(), largeur = largeur };
            System.Array.Copy(couleursCorps, v.couleurs, corps.Length);
            System.Array.Copy(trianglesCorps, v.triangles, trianglesCorps.Length);
            int p = corps.Length, t = trianglesCorps.Length;
            void Triangle(int a, int b, int c) { v.triangles[t++] = a; v.triangles[t++] = c; v.triangles[t++] = b; }
            foreach (int i in v.brins)
            {
                int pas = brins[i].pas, e = p + pas * 3;
                for (int a = p; a < e; a += 3)
                    for (int c = 0; c < 2; c++) { Triangle(a + c, a + c + 4, a + c + 1); Triangle(a + c, a + c + 3, a + c + 4); }
                Triangle(e + 3, e + 1, e);
                Triangle(e + 3, e + 2, e + 1);
                for (int a = p; a <= e + 3; a++) v.couleurs[a] = brins[i].couleur;
                p = e + 4;
            }
            return v;
        }

        // ───── La grille : combien de foin, où ─────

        public void Vider() { for (int i = 0; i < hauteurs.Length; i++) hauteurs[i] = Fond; }

        public void Remplir() { System.Array.Copy(dessus, hauteurs, dessus.Length); Refaire(); }

        // La botte passe à cette part (0 à 1), en creusant ou en remplissant ici (repère de la botte).
        public void Changer(float part, float x, float z, float largeur, bool remplir)
        {
            if (part >= 0.999f) { Remplir(); return; }
            float voulue = Fond + (moyenneNeuve - Fond) * Mathf.Clamp01(part), bas = Mathf.Log(0.005f), haut = Mathf.Log(200f);
            for (int n = 0; n < 18; n++)
            {
                float s = (bas + haut) / 2f;
                Essayer(Mathf.Exp(s), x, z, largeur, remplir);
                if (Moyenne(travail) > voulue == remplir) haut = s;
                else bas = s;
            }
            Essayer(Mathf.Exp(haut), x, z, largeur, remplir);
            System.Array.Copy(travail, hauteurs, travail.Length);
            Refaire();
        }

        void Essayer(float s, float x, float z, float largeur, bool remplir)
        {
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    float ex = X(i) - x, ez = Z(j) - z, poids = Mathf.Exp(-(ex * ex + ez * ez) / (2f * largeur * largeur)) + 0.01f;
                    int k = i * nz + j;
                    travail[k] = Mathf.Clamp(hauteurs[k] + (remplir ? s : -s) * poids, Fond, dessus[k]);
                }
            float px = X(1) - X(0), pz = Z(1) - Z(0);
            for (int n = 0; n < 40; n++)
            {
                bool bouge = false;
                for (int i = 0; i < nx; i++)
                    for (int j = 0; j < nz; j++)
                    {
                        int k = i * nz + j;
                        if (i + 1 < nx) bouge |= Glisser(k, k + nz, Pente * px);
                        if (j + 1 < nz) bouge |= Glisser(k, k + 1, Pente * pz);
                    }
                if (!bouge) break;
            }
            // une crête entre le trou et le vide ne tient pas
            for (int k = 5; k > 0; k--)
            {
                for (int j = 0; j < nz; j++) { Tomber((k - 1) * nz + j, k * nz + j, px); Tomber((nx - k) * nz + j, (nx - 1 - k) * nz + j, px); }
                for (int i = 0; i < nx; i++) { Tomber(i * nz + k - 1, i * nz + k, pz); Tomber(i * nz + nz - k, i * nz + nz - 1 - k, pz); }
            }
            for (int k = 0; k < travail.Length; k++) travail[k] = Mathf.Clamp(travail[k], Fond, dessus[k]);
        }

        bool Glisser(int a, int b, float permis)
        {
            // (là où le foin est intact des deux côtés, rien ne bouge)
            if (travail[a] >= dessus[a] && travail[b] >= dessus[b]) return false;
            float e = travail[a] - travail[b], trop = Mathf.Abs(e) - permis;
            if (trop <= 0.002f) return false;
            float d = Mathf.Sign(e) * trop / 2f;
            travail[a] -= d;
            travail[b] += d;
            return true;
        }

        void Tomber(int bord, int dedans, float d)
        {
            float perdu = dessus[dedans] - travail[dedans];
            if (perdu <= 0.02f) return;
            float limite = perdu < 0.06f ? Mathf.Max(travail[dedans], dessus[bord] - perdu) : travail[dedans] + Crete * d;
            travail[bord] = Mathf.Min(travail[bord], limite);
        }

        static float Moyenne(float[] g)
        {
            float s = 0f;
            foreach (float h in g) s += h;
            return s / g.Length;
        }

        float X(int i) => (2f * i / (nx - 1) - 1f) * bx;
        float Z(int j) => (2f * j / (nz - 1) - 1f) * bz;

        // Le foin ici (y), et ce qui manque ; près du bord, là où il en manque, il s'arrondit : jamais de lame fine.
        float Lire(float x, float z, out float manque)
        {
            float u = (Mathf.Clamp(x / bx, -1f, 1f) + 1f) / 2f * (nx - 1), v = (Mathf.Clamp(z / bz, -1f, 1f) + 1f) / 2f * (nz - 1);
            int i = Mathf.Min((int)u, nx - 2), j = Mathf.Min((int)v, nz - 2), k = i * nz + j;
            u -= i; v -= j;
            float a = (1f - u) * (1f - v), b = u * (1f - v), c = (1f - u) * v, d = u * v;
            float h = hauteurs[k] * a + hauteurs[k + nz] * b + hauteurs[k + 1] * c + hauteurs[k + nz + 1] * d;
            manque = dessus[k] * a + dessus[k + nz] * b + dessus[k + 1] * c + dessus[k + nz + 1] * d - h;
            float e = Mathf.Min(1f, Mathf.Max(0f, Mathf.Max(Mathf.Abs(x) - bx + 0.04f, Mathf.Abs(z) - bz + 0.04f)) / 0.12f);
            return Mathf.Max(Dessous + 0.025f, h - 0.1f * e * e * Mathf.Clamp01(manque / 0.12f));
        }

        public float Haut(float x, float z) => Lire(x, z, out _);

        void Surface(Vector3 p, out Vector3 sol, out Vector3 n)
        {
            float x = Mathf.Clamp(p.x, -DemiX, DemiX), z = Mathf.Clamp(p.z, -DemiZ, DemiZ);
            const float q = 0.03f;
            n = new Vector3(Haut(x - q, z) - Haut(x + q, z), 2f * q, Haut(x, z - q) - Haut(x, z + q)).normalized;
            sol = new Vector3(x, Haut(x, z), z);
        }

        // ───── Le maillage ─────

        readonly Anneau[] pose = new Anneau[8];

        void Refaire()
        {
            for (int i = 0; i < corps.Length; i++)
            {
                Vector3 p = corps[i];
                float h = Lire(p.x, p.z, out float manque);
                if (manque > 0.005f) p.y = Mathf.Min(p.y, h);
                Corps[i] = p;
                normalesCorps[i] = Vector3.zero;
            }
            for (int t = 0; t < trianglesCorps.Length; t += 3)
            {
                int a = trianglesCorps[t], b = trianglesCorps[t + 1], c = trianglesCorps[t + 2];
                Vector3 n = Vector3.Cross(Corps[b] - Corps[a], Corps[c] - Corps[a]);
                normalesCorps[a] += n; normalesCorps[b] += n; normalesCorps[c] += n;
            }
            for (int i = 0; i < corps.Length; i++) normalesCorps[i] = normalesCorps[i].sqrMagnitude > 1e-14f ? normalesCorps[i] / normalesCorps[i].magnitude : Vector3.up;
            foreach (var v in niveaux)
            {
                System.Array.Copy(Corps, v.points, corps.Length);
                System.Array.Copy(normalesCorps, v.normales, corps.Length);
                int p = corps.Length;
                foreach (int i in v.brins) { Poser(brins[i]); Ecrire(brins[i], v, ref p); }
            }
        }

        // Où est ce brin maintenant : à sa place d'origine, ou couché dans le creux.
        void Poser(in Brin b)
        {
            float h = Lire(b.milieu.x, b.milieu.z, out float manque), parti = b.milieu.y - h;
            if (b.n.y > -0.5f && manque > 0.01f && parti > 0.01f)
            {
                // il était sur du foin parti ; ceux des côtés se replient vers l'intérieur
                Vector3 d = new Vector3(b.sens.x, 0f, b.sens.z);
                if (d.magnitude < 0.3f) d = new Vector3(-b.n.x, 0f, -b.n.z);
                d.Normalize();
                Vector3 p = new Vector3(b.milieu.x - b.n.x * parti * 0.6f, 0f, b.milieu.z - b.n.z * parti * 0.6f) - d * (b.longueur * 0.45f);
                Surface(p, out _, out Vector3 n);
                for (int q = 0; q <= b.pas; q++)
                {
                    Surface(p, out Vector3 sol, out Vector3 ns);
                    n = (n + ns).normalized;
                    d = (d - n * Vector3.Dot(d, n)).normalized;
                    pose[q] = new Anneau { sol = sol, n = n, d = d };
                    d = (d + Vector3.Cross(d, n) * b.courbe).normalized;
                    p = sol + d * (b.longueur / b.pas);
                }
                return;
            }
            bool touche = false;
            for (int q = 0; q <= b.pas; q++)
            {
                var a = anneaux[b.debut + q];
                if (a.n.y > -0.5f && a.sol.y > Lire(a.sol.x, a.sol.z, out manque) && manque > 0.01f)
                {
                    // ce bout-là dépasse du bord du trou : il se couche dessus, sans s'allonger
                    if (q > 0) a.sol = pose[q - 1].sol + Vector3.ClampMagnitude(a.sol - pose[q - 1].sol, b.longueur / b.pas);
                    Surface(a.sol, out a.sol, out Vector3 ns);
                    a.n = ((q > 0 ? pose[q - 1].n : a.n) + ns).normalized;
                    touche = true;
                }
                pose[q] = a;
            }
            if (!touche) return;
            // un brin garde sa longueur : chaque morceau repart du précédent
            for (int q = 1; q <= b.pas; q++)
            {
                Vector3 e = pose[q].sol - pose[q - 1].sol;
                pose[q].sol = pose[q - 1].sol + Vector3.ClampMagnitude(e, b.longueur / b.pas);
                if (e.sqrMagnitude > 1e-8f) pose[q].d = e;
            }
            pose[0].d = pose[1].d;
            for (int q = 0; q <= b.pas; q++) pose[q].d = (pose[q].d - pose[q].n * Vector3.Dot(pose[q].d, pose[q].n)).normalized;
        }

        // Même largeur partout, bouts ronds. arc : le milieu se soulève ; libre : le bout se soulève.
        void Ecrire(in Brin b, Niveau v, ref int p)
        {
            float large = b.large * v.largeur;
            for (int q = 0; q <= b.pas; q++)
            {
                var a = pose[q];
                float u = q / (float)b.pas, haut = (q == 0 ? -0.01f : q < b.pas ? 0.004f : 0f) + b.arc * Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 0.9f + 0.05f)) + b.libre * Mathf.Pow(u, 1.6f);
                Vector3 w = Vector3.Cross(a.d, a.n), m = a.sol + a.n * haut;
                float l = large / 2f * (q == b.pas ? 0.88f : 1f);
                v.points[p] = m - w * l;
                v.points[p + 1] = m + a.n * (large * 0.24f);
                v.points[p + 2] = m + w * l;
                v.normales[p] = (a.n - w * 0.8f).normalized;
                v.normales[p + 1] = a.n;
                v.normales[p + 2] = (a.n + w * 0.8f).normalized;
                for (int c = 0; c < 3; c++) v.points[p + c].y = Mathf.Max(0.003f, v.points[p + c].y);
                p += 3;
                if (q < b.pas) continue;
                v.points[p] = m - a.n * (large * (b.libre == 0f ? 0.1f : -0.1f)) + a.d * (large * 0.45f);
                v.points[p].y = Mathf.Max(0.003f, v.points[p].y);
                v.normales[p++] = a.n;
            }
        }

        // La ficelle serre (1), se détend (0), le foin rebondit (négatif) : seulement autour du sillon.
        public Vector3[] Serrer(Niveau v, float serre)
        {
            if (serre == 0f) return v.points;
            for (int i = 0; i < v.points.Length; i++)
            {
                Vector3 p = v.points[i];
                float x = Mathf.Abs(p.x);
                if (x < 0.14f)
                {
                    float haut = HautFicelle - 0.012f + 0.7f * x, fond = FondFicelle - 0.012f + 0.45f * x;
                    p = Vector3.LerpUnclamped(p, new Vector3(p.x, Mathf.Min(p.y, haut), Mathf.Clamp(p.z, -fond, fond)), serre);
                }
                v.serres[i] = p;
            }
            return v.serres;
        }
    }
}
