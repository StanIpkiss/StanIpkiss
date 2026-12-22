using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace Ranch
{
    // LE MAILLAGE DE LA GROSSE BOTTE (2026-12-22, Docs/Foin.md, « Le creux »). Le modèle vient de Blender (Paturage.blend, foin_fin.py, exporter()) : un corps et une liste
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
        const int Paquet = 256;
        const float DemiX = 1.45f / 2f - 0.05f, DemiZ = 1.05f / 2f - 0.06f;

        struct Anneau { public Vector3 sol, n, d; }
        struct Brin
        {
            public int pas, debut;
            public float tirage, longueur, large, arc, courbe, libre, couche, roulis;   // couche : sa hauteur dans la paille ; roulis : couché plus ou moins à plat
            public Color couleur;
            public Vector3 milieu, n, sens;
        }

        // Une version de la botte : toute la paille de près, une partie (plus large) de loin.
        public class Niveau
        {
            public Vector3[] points, normales, serres;
            public Vector3[] normalesVues;                      // pendant une fourchée (Melanger)
            internal Vector3[] pointsAvant, normalesAvant;
            public Color[] couleurs;
            public int[] triangles;
            internal int[] brins, places;   // places : le premier point de chaque brin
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
                var b = new Brin { pas = r.ReadInt32(), debut = liste.Count, tirage = r.ReadSingle(), longueur = r.ReadSingle(), large = r.ReadSingle(), arc = r.ReadSingle(), courbe = r.ReadSingle(), libre = r.ReadSingle(), couche = r.ReadSingle(), roulis = r.ReadSingle(), couleur = C(), milieu = V(), n = V(), sens = V() };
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
                points += (brins[i].pas + 1) * 2;
                coins += brins[i].pas * 6;
            }
            var v = new Niveau { points = new Vector3[points], normales = new Vector3[points], serres = new Vector3[points], couleurs = new Color[points], triangles = new int[coins], brins = gardes.ToArray(), places = new int[gardes.Count], largeur = largeur };
            // de loin, moins de brins : le corps prend leur couleur, sinon la botte brunit d'un coup
            Color paille = Color.clear;
            foreach (var b in brins) paille += b.couleur / brins.Length;
            for (int i = 0; i < corps.Length; i++) v.couleurs[i] = Color.Lerp(couleursCorps[i], paille, 0.8f * (1f - part));
            System.Array.Copy(trianglesCorps, v.triangles, trianglesCorps.Length);
            int p = corps.Length, t = trianglesCorps.Length;
            void Triangle(int a, int b, int c) { v.triangles[t++] = a; v.triangles[t++] = c; v.triangles[t++] = b; }
            for (int k = 0; k < v.brins.Length; k++)
            {
                ref readonly Brin b = ref brins[v.brins[k]];
                v.places[k] = p;
                int e = p + b.pas * 2;
                for (int a = p; a < e; a += 2) { Triangle(a, a + 3, a + 1); Triangle(a, a + 2, a + 3); }
                for (int a = p; a < e + 2; a++) v.couleurs[a] = b.couleur;
                p = e + 2;
            }
            return v;
        }

        // ───── La grille : combien de foin, où ─────

        public void Vider() { for (int i = 0; i < hauteurs.Length; i++) hauteurs[i] = Fond; }

        public void Remplir() { System.Array.Copy(dessus, hauteurs, dessus.Length); Refaire(); }

        // La grille, pour la sauvegarde ; la reprendre (faux : elle ne va pas avec ce modèle).
        public float[] Grille => (float[])hauteurs.Clone();

        public bool Reprendre(float[] grille)
        {
            if (grille == null || grille.Length != hauteurs.Length) return false;
            for (int i = 0; i < hauteurs.Length; i++) hauteurs[i] = Mathf.Clamp(grille[i], Fond, dessus[i]);
            Refaire();
            return true;
        }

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

        // Ce qui manque ici pour une botte entière (m).
        public float Manque(float x, float z)
        {
            Lire(x, z, out float manque);
            return Mathf.Max(0f, manque);
        }

        void Surface(Vector3 p, out Vector3 sol, out Vector3 n)
        {
            float x = Mathf.Clamp(p.x, -DemiX, DemiX), z = Mathf.Clamp(p.z, -DemiZ, DemiZ);
            const float q = 0.03f;
            n = new Vector3(Haut(x - q, z) - Haut(x + q, z), 2f * q, Haut(x, z - q) - Haut(x, z + q)).normalized;
            sol = new Vector3(x, Haut(x, z), z);
        }

        // Un brin qui dépasse le bord se plie et pend le long du côté.
        void ParDessusLeBord(Vector3 p, out Vector3 sol, out Vector3 n)
        {
            Surface(p, out sol, out n);
            Vector3 dehors = new Vector3(p.x - sol.x, 0f, p.z - sol.z);
            float e = dehors.magnitude;
            if (e < 0.001f) return;
            const float Bord = 0.04f;
            dehors /= e;
            float descend = Mathf.Max(0f, sol.y - p.y) + Mathf.Max(0f, e - Bord);
            sol += dehors * Mathf.Min(e, Bord);
            sol.y = Mathf.Max(0.01f, sol.y - descend);
            n = Vector3.Lerp(n, dehors, 0.3f + descend / 0.04f).normalized;
        }

        // ───── Le maillage ─────

        void Refaire()
        {
            for (int i = 0; i < corps.Length; i++)
            {
                Vector3 p = corps[i];
                float h = Lire(p.x, p.z, out float manque);
                if (manque > 0.005f) p.y = Mathf.Min(p.y, Mathf.Max(Dessous, h - 0.02f * Mathf.Clamp01(manque / 0.05f)));   // (sous la paille : jamais devant elle)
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
                // des milliers de brins, chacun à part : sur plusieurs cœurs
                Parallel.For(0, (v.brins.Length + Paquet - 1) / Paquet, () => new Anneau[8], (paquet, _, pose) =>
                {
                    for (int k = paquet * Paquet, fin = Mathf.Min(k + Paquet, v.brins.Length); k < fin; k++)
                    {
                        ref readonly Brin b = ref brins[v.brins[k]];
                        Poser(b, pose);
                        Ecrire(b, pose, v, v.places[k]);
                    }
                    return pose;
                }, _ => { });
            }
        }

        // Où est ce brin maintenant : à sa place d'origine, ou couché dans le creux.
        void Poser(in Brin b, Anneau[] pose)
        {
            float h = Lire(b.milieu.x, b.milieu.z, out float manque), parti = b.milieu.y - h;
            if (b.n.y > -0.5f && manque > 0.01f && parti > 0.01f)
            {
                // il était sur du foin parti ; ceux des côtés se replient vers l'intérieur
                Vector3 d = new Vector3(b.sens.x, 0f, b.sens.z);
                if (d.magnitude < 0.3f) d = new Vector3(-b.n.x, 0f, -b.n.z);
                d.Normalize();
                // (seulement ce qui regarde dehors : au sillon de la ficelle, les brins s'écartaient et laissaient une plaque nue)
                float versX = b.n.x * b.milieu.x > 0f ? b.n.x : 0f, versZ = b.n.z * b.milieu.z > 0f ? b.n.z : 0f;
                Vector3 p = new Vector3(b.milieu.x - versX * parti * 0.6f, 0f, b.milieu.z - versZ * parti * 0.6f) - d * (b.longueur * 0.45f);
                // la moitié de ceux des côtés reste au bord et pend par-dessus (sinon un liseré nu)
                if (Mathf.Abs(b.n.y) < 0.6f && b.tirage * 13f % 1f < 0.5f)
                {
                    d = (new Vector3(b.n.x, 0f, b.n.z).normalized + d * 0.7f).normalized;
                    p = new Vector3(Mathf.Clamp(b.milieu.x, -DemiX, DemiX), 0f, Mathf.Clamp(b.milieu.z, -DemiZ, DemiZ)) - d * (b.longueur * (0.2f + b.tirage * 29f % 1f * 0.5f));
                }
                Surface(p, out Vector3 depart, out Vector3 n);
                p.y = depart.y;
                for (int q = 0; q <= b.pas; q++)
                {
                    ParDessusLeBord(p, out Vector3 sol, out Vector3 ns);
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

        // Un ruban plat, de même largeur partout, bouts coupés net. arc : le milieu se soulève ; libre : le bout se soulève.
        static void Ecrire(in Brin b, Anneau[] pose, Niveau v, int p)
        {
            float l = b.large * v.largeur / 2f;
            for (int q = 0; q <= b.pas; q++, p += 2)
            {
                var a = pose[q];
                float u = q / (float)b.pas, haut = b.couche + b.arc * Mathf.Sin(Mathf.PI * u) + b.libre * Mathf.Pow(u, 1.6f) - (q == 0 ? 0.006f : 0f);
                Vector3 w = Vector3.Cross(a.d, a.n), m = a.sol + a.n * haut, cote = (w + a.n * b.roulis) * l;
                v.points[p] = m - cote;
                v.points[p + 1] = m + cote;
                v.normales[p] = (a.n - w * (b.roulis * 0.9f + 0.25f)).normalized;
                v.normales[p + 1] = (a.n - w * (b.roulis * 0.9f - 0.25f)).normalized;
                for (int c = 0; c < 2; c++) v.points[p + c].y = Mathf.Max(0.003f, v.points[p + c].y);
            }
        }

        // ───── Une fourchée se voit : de la forme d'avant à la nouvelle ─────

        // À appeler avant Changer ; vide : il n'y avait plus rien, le foin monte du plancher.
        public void GarderAvant(bool vide)
        {
            var v = niveaux[0];
            v.pointsAvant ??= new Vector3[v.points.Length];
            v.normalesAvant ??= new Vector3[v.points.Length];
            v.normalesVues ??= new Vector3[v.points.Length];
            System.Array.Copy(v.points, v.pointsAvant, v.points.Length);
            System.Array.Copy(v.normales, v.normalesAvant, v.points.Length);
            partis = null;
            if (vide) for (int i = 0; i < v.pointsAvant.Length; i++) v.pointsAvant[i].y = Mathf.Min(v.pointsAvant[i].y, Dessous);
        }

        // s : de la forme d'avant (0) à la nouvelle (1) ; tire : de combien le foin se soulève autour des dents (m) ; finie : la dernière fourchée, tout le
        // reste vient avec elle. La version de près seulement (dans v.serres et v.normalesVues). Avant la fin du calcul, seulement s = 0.
        public Niveau Melanger(float s, float tire, Vector3 ou, bool finie, bool enleve)
        {
            var v = niveaux[0];
            Parallel.For(0, (corps.Length + 4095) / 4096, paquet =>
            {
                for (int i = paquet * 4096, fin = Mathf.Min(i + 4096, corps.Length); i < fin; i++)
                {
                    Vector3 p = v.pointsAvant[i], n = v.normalesAvant[i];
                    // le corps descend avant la paille et remonte après elle : jamais devant, sinon une plaque nue
                    float k = s <= 0f ? 0f : finie ? 1f - Mathf.Pow(1f - s, 4f) : enleve ? Doux((s - Eboule(p, ou) + 0.05f) / 0.1f) : s * s * s * s;
                    if (finie) p = Vector3.LerpUnclamped(p, Reste(p, ou), k);
                    else if (k > 0f)
                    {
                        p = Vector3.LerpUnclamped(p, v.points[i], k);
                        n = Vector3.LerpUnclamped(n, v.normales[i], k);
                        p.y = Mathf.Max(Mathf.Min(p.y, Dessous), p.y - 0.05f * Mathf.Sin(Mathf.PI * k) * Mathf.Clamp01((v.pointsAvant[i] - v.points[i]).sqrMagnitude / 0.0025f));
                    }
                    // (la touffe se soulève sans le corps : il s'enfonce un peu, sinon il la perce)
                    p.y += partis != null && enleve ? -Mathf.Min(Mathf.Max(0f, p.y - Dessous), Souleve(p, ou, 0.035f)) * (1f - k) : Souleve(p, ou, tire);
                    v.serres[i] = p;
                    v.normalesVues[i] = n;
                }
            });
            Parallel.For(0, (v.brins.Length + Paquet - 1) / Paquet, paquet =>
            {
                for (int b = paquet * Paquet, dernier = Mathf.Min(b + Paquet, v.brins.Length); b < dernier; b++)
                {
                    int a = v.places[b], z = b + 1 < v.brins.Length ? v.places[b + 1] : v.points.Length;
                    Vector3 pied = v.pointsAvant[a];
                    // chaque brin à son tour : ceux de la touffe d'abord (elle les cache), puis le bord du trou s'éboule vers l'intérieur
                    float retard = 0.06f * (brins[v.brins[b]].tirage * 17f % 1f), k = s <= 0f ? 0f : finie ? s : enleve ? Doux((s - Eboule(pied, ou) - retard) / 0.14f) : s > 0.05f + retard * 15f ? 1f : 0f;   // (remis : à sa place, d'un coup, caché par le foin tombé)
                    if (k > 0f && !finie && (v.points[a] - pied).sqrMagnitude < 1e-8f && (v.points[z - 1] - v.pointsAvant[z - 1]).sqrMagnitude < 1e-8f) k = 0f;
                    if (partis != null && partis[b])
                    {
                        // parti avec la touffe : tout de suite à sa nouvelle place, sous elle (la dernière fourchée : il n'en a plus)
                        if (finie)
                        {
                            for (int i = a; i < z; i++) { v.serres[i] = pied; v.normalesVues[i] = v.normalesAvant[i]; }
                            continue;
                        }
                        k = 1f;
                    }
                    float taille = 1f;
                    Vector3 milieu = Vector3.zero;
                    if (k > 0f && k < 1f && !finie)
                    {
                        // en tournant, il garde sa longueur
                        Vector3 avant = v.pointsAvant[z - 1] - pied, apres = v.points[z - 1] - v.points[a], vu = Vector3.LerpUnclamped(avant, apres, k);
                        taille = Mathf.Min(3f, Mathf.Lerp(avant.magnitude, apres.magnitude, k) / Mathf.Max(0.001f, vu.magnitude));
                        milieu = Vector3.LerpUnclamped(pied + avant * 0.5f, v.points[a] + apres * 0.5f, k);
                    }
                    for (int i = a; i < z; i++)
                    {
                        Vector3 p = v.pointsAvant[i], n = v.normalesAvant[i];
                        if (k > 0f)
                        {
                            p = Vector3.LerpUnclamped(p, finie ? Reste(p, ou) : v.points[i], k);
                            if (!finie) n = Vector3.LerpUnclamped(n, v.normales[i], k);
                            if (taille != 1f) p = milieu + (p - milieu) * taille;
                        }
                        p.y += Souleve(p, ou, tire);
                        v.serres[i] = p;
                        v.normalesVues[i] = n;
                    }
                }
            });
            return v;
        }

        // Les brins que la touffe emporte : autour des dents (m), et qui ne sont plus à leur place dans la nouvelle forme. Après GarderAvant et Changer.
        bool[] partis;
        public System.Collections.Generic.List<PrisePaille.Brin> Partir(Vector3 m, bool finie)
        {
            var v = niveaux[0];
            var choisis = new bool[v.brins.Length];
            var liste = new System.Collections.Generic.List<PrisePaille.Brin>();
            for (int b = 0; b < v.brins.Length; b++)
            {
                int a = v.places[b], z = b + 1 < v.brins.Length ? v.places[b + 1] : v.points.Length;
                Vector3 pied = (v.pointsAvant[a] + v.pointsAvant[a + 1]) * 0.5f, bout = (v.pointsAvant[z - 1] + v.pointsAvant[z - 2]) * 0.5f, c = (pied + bout) * 0.5f, d = c - m;
                if (d.y < -0.06f || d.y > 0.3f || d.x * d.x + d.z * d.z > 0.13f) continue;
                Vector3 apres = (v.points[a] + v.points[a + 1] + v.points[z - 1] + v.points[z - 2]) * 0.25f;
                if (!finie && (apres - c).sqrMagnitude < 0.0004f) continue;
                choisis[b] = true;
                var teinte = v.couleurs[a];
                liste.Add(new PrisePaille.Brin { centre = c, sens = (bout - pied).normalized, dessus = v.normalesAvant[(a + z) / 2], fond = Haut(c.x, c.z), clair = teinte.r + teinte.g + teinte.b });
            }
            partis = choisis;
            return liste;
        }

        // Quand le foin d'ici part (0 à 1) : tout de suite sous la touffe, plus tard en s'éloignant.
        static float Eboule(Vector3 p, Vector3 ou)
        {
            float x = p.x - ou.x, z = p.z - ou.z;
            return 0.25f * Mathf.Clamp01((Mathf.Sqrt(x * x + z * z) - 0.16f) / 0.4f);
        }

        static float Souleve(Vector3 p, Vector3 ou, float tire)
        {
            float x = p.x - ou.x, z = p.z - ou.z;
            return tire * Mathf.Exp(-(x * x + z * z) / 0.055f) * Mathf.Clamp01(p.y / 0.3f);
        }

        static Vector3 Reste(Vector3 p, Vector3 ou) => new Vector3(ou.x + (p.x - ou.x) * 0.2f, p.y * 0.3f, ou.z + (p.z - ou.z) * 0.2f);

        static float Doux(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        // La ficelle serre (1), se détend (0), le foin rebondit (négatif) : seulement autour du sillon.
        public Vector3[] Serrer(Niveau v, float serre)
        {
            if (serre == 0f) return v.points;
            System.Array.Copy(v.points, v.serres, v.points.Length);
            for (int i = 0; i < v.serres.Length; i++)
            {
                float x = Mathf.Abs(v.serres[i].x);
                if (x >= 0.14f) continue;
                Vector3 p = v.serres[i];
                float haut = HautFicelle - 0.012f + 0.7f * x, fond = FondFicelle - 0.012f + 0.45f * x;
                v.serres[i] = Vector3.LerpUnclamped(p, new Vector3(p.x, Mathf.Min(p.y, haut), Mathf.Clamp(p.z, -fond, fond)), serre);
            }
            return v.serres;
        }
    }
}
