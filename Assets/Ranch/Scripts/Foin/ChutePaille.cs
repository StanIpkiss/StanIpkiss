using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Ranch
{
    // UNE FOURCHÉE QUI TOMBE DANS LE RÂTELIER ET QUI Y RESTE (2026-12-22, validé dans Blender : « le râtelier, niquel ! »). Benjamin avait refusé trois fois le foin qui
    // disparaît pendant que le tas grossit (« ça monte direct », « il y a tout qui s'actualise après »). Ici, les brins qui tombent sont ceux qui restent : ils se
    // posent sur l'ancien foin, qui ne bouge pas, et rien n'est remplacé. Calcul seul ; CoucheFoin en fait un Mesh. Tout est dans le repère du foin du râtelier.
    public class ChutePaille
    {
        public const float Lache = 0.18f, Duree = 0.68f;   // les brins quittent la fourche ; tout est posé et tassé (s)
        public const float HautPlein = 0.48f;              // le foin d'un râtelier plein (m)
        const float Bord = 0.235f, Bout = 0.88f;
        const float Bosse = 0.14f, LargeBosse = 0.4f, Pente = 0.25f;   // là où on verse, c'est plus haut (m), et ça descend en s'éloignant (m par m) ; presque plus une fois plein

        readonly MouvementPaille.Brins b;
        readonly System.Random hasard = new System.Random();
        public readonly Vector3[] points, normales;

        struct Brin
        {
            public Vector3 depart, cible, axe;
            public Quaternion au, vers;
            public float debut, duree, tour, sol, rang;   // sol : le foin d'avant, dessous ; rang : mangé dans cet ordre (0 : le dernier)
            public bool parti;
        }
        readonly Brin[] brins;
        readonly Vector3[] corpsDepart, corpsPose;
        readonly float[] corpsSol;
        float taille;
        const int Cases = 60;
        readonly float[] epais = new float[Cases + 1], cumul = new float[Cases + 1];   // l'épaisseur le long du râtelier, et la part du foin avant chaque point
        bool corpsParti;

        public ChutePaille(MouvementPaille.Brins modele)
        {
            b = modele;
            points = new Vector3[b.points.Length];
            normales = new Vector3[b.points.Length];
            brins = new Brin[b.centres.Length];
            corpsDepart = new Vector3[b.corps];
            corpsPose = new Vector3[b.corps];
            corpsSol = new float[b.corps];
        }

        // L'épaisseur de cette couche ici, une fois posée.
        public float Epaisseur(float x, float z)
        {
            float c = Mathf.Clamp01((x + Bout) / (2f * Bout)) * Cases;
            int i = Mathf.Min((int)c, Cases - 1);
            return Mathf.Lerp(epais[i], epais[i + 1], c - i) * Mathf.Clamp01(1f - Mathf.Pow(Mathf.Abs(z) / 0.275f, 4f));
        }

        // Le foin va d'abord dans les creux (2026-12-22, Benjamin : « que ça remplisse un peu tout… on a l'impression qu'on peut mettre plus, alors que le jeu
        // n'autorise pas ») : une bosse là où on verse, de moins en moins marquée. Le volume est la vraie part du râtelier : plein, il se voit plein, partout.
        void Repartir(float x0, float part, float pleinApres, Func<float, float, float> sol)
        {
            float manque = Mathf.Max(0.2f, 1f - pleinApres),   // (plein : un léger relief, pas une planche)
                  volume = part * HautPlein * Cases;
            float[] forme = new float[Cases + 1], avant = new float[Cases + 1];
            for (int i = 0; i <= Cases; i++)
            {
                float x = -Bout + 2f * Bout * i / Cases, d = (x - x0) / LargeBosse;
                forme[i] = manque * (Bosse * Mathf.Exp(-0.5f * d * d) - Pente * Mathf.Abs(x - x0));
                avant[i] = sol(x, 0f);
            }
            float bas = -1f, haut = 3f;   // le niveau qui donne juste ce volume
            for (int k = 0; k < 30; k++)
            {
                float niveau = (bas + haut) / 2f, total = 0f;
                for (int i = 0; i <= Cases; i++) total += Mathf.Max(0f, niveau + forme[i] - avant[i]) * (i == 0 || i == Cases ? 0.5f : 1f);
                if (total > volume) haut = niveau; else bas = niveau;
            }
            for (int i = 0; i <= Cases; i++) epais[i] = Mathf.Max(0f, bas + forme[i] - avant[i]);
            cumul[0] = 0f;
            for (int i = 1; i <= Cases; i++) cumul[i] = cumul[i - 1] + (epais[i - 1] + epais[i]) / 2f;
        }

        // Un rang (0 à 1) devient un endroit : plus de brins là où la couche est épaisse.
        float Etale(float rang)
        {
            float v = Mathf.Clamp01(rang) * cumul[Cases];
            int i = 1;
            while (i < Cases && cumul[i] < v) i++;
            return -Bout + 2f * Bout * (i - 1 + Mathf.Clamp01((v - cumul[i - 1]) / Mathf.Max(1e-6f, cumul[i] - cumul[i - 1]))) / Cases;
        }

        // q, t : la charge une fois retournée, et sa taille ; x0 : l'endroit, le long du râtelier ; part : ce qu'elle remplit du râtelier, pleinApres : ce qu'il
        // contient avec elle (0 à 1) ; sol : le dessus du foin déjà là.
        public void Lancer(Quaternion q, float t, float x0, float part, float pleinApres, Func<float, float, float> sol)
        {
            taille = t;
            Repartir(x0, part, pleinApres, sol);
            corpsParti = false;
            int n = brins.Length;
            float[] rx = new float[n], ry = new float[n], rz = new float[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 d = q * (b.centres[i] * t);
                rx[i] = d.x; ry[i] = d.y; rz[i] = d.z;
            }
            var rx0 = rx;
            rx = Rangs(rx); ry = Rangs(ry); rz = Rangs(rz);
            var paquets = new float[36];   // le foin part par paquets, pas en pluie
            for (int k = 0; k < paquets.Length; k++) paquets[k] = H(0f, 1f);
            float Dessus(float x, float z) => sol(x, z) + Epaisseur(x, z);
            var hauteurs = new float[n];
            for (int i = 0; i < n; i++)
            {
                // chacun garde sa place par rapport aux autres : ceux de gauche tombent à gauche, ceux du dessus restent dessus
                float x = Mathf.Clamp(Etale(rx[i]) + H(-0.05f, 0.05f), -Bout, Bout), z = Mathf.Clamp((rz[i] * 2f - 1f) * (Bord + 0.01f) + H(-0.02f, 0.02f), -Bord, Bord);
                bool cote = Mathf.Abs(z) > 0.195f && H(0f, 1f) < 0.6f;   // contre les barreaux : le flanc du tas
                float s = sol(x, z), e = Epaisseur(x, cote ? 0.17f : z), f = cote ? H(0.05f, 1f) : ry[i] + H(-0.15f, 0.15f) > 0.35f ? 1f : H(0.1f, 1f);
                Vector3 face = cote ? new Vector3(0f, 0.35f, Mathf.Sign(z)).normalized
                                    : new Vector3(Dessus(x - 0.04f, z) - Dessus(x + 0.04f, z), 0.08f, Dessus(x, z - 0.03f) - Dessus(x, z + 0.03f)).normalized;
                Vector3 sens = (q * (b.points[b.debuts[i + 1] - 1] - b.points[b.debuts[i]])).normalized, dessus = q * b.dessus[i];
                Quaternion au = q;
                if (Vector3.Dot(dessus, face) < 0f)
                {
                    // un ruban : le retourner sur lui-même ne se voit pas
                    au = Tourner(sens, Mathf.PI) * q;
                    dessus = au * b.dessus[i];
                }
                float haut = e * f + H(0.004f, f >= 1f ? 0.03f : 0.012f);
                hauteurs[i] = haut;
                brins[i] = new Brin
                {
                    cible = new Vector3(x, s + haut, z), sol = s, au = au, vers = Tourner(face, H(-0.7f, 0.7f)) * DeA(dessus, face) * au,
                    axe = new Vector3(H(-1f, 1f), H(-1f, 1f), H(-1f, 1f) + 0.01f).normalized, tour = H(-0.8f, 0.8f), duree = H(1f, 1.15f) + 0.25f * Mathf.Abs(x - x0 - rx0[i]),   // (qui va plus loin met plus de temps)
                    debut = Lache * Mathf.Clamp01(0.5f * ry[i] + 0.45f * paquets[(int)(rx[i] * 5.99f) * 6 + (int)(rz[i] * 5.99f)] + H(-0.05f, 0.1f)),
                };
            }
            var rangs = Rangs(hauteurs);
            for (int i = 0; i < n; i++) brins[i].rang = rangs[i];
            float loin = 0.01f, gauche = Etale(0.004f), droite = Etale(0.996f);
            for (int k = 0; k < b.corps; k++) loin = Mathf.Max(loin, Mathf.Abs((q * (b.points[k] * t)).x));
            for (int k = 0; k < b.corps; k++)
            {
                Vector3 d = q * (b.points[k] * t);
                float x = Mathf.Lerp(gauche, droite, 0.5f + 0.5f * d.x / loin), z = Mathf.Clamp(d.z * 0.72f, -0.19f, 0.19f);
                corpsSol[k] = sol(x, z) - 0.015f;
                corpsPose[k] = new Vector3(x, corpsSol[k] + Mathf.Max(0f, Epaisseur(x, z) - 0.03f) * Mathf.Clamp01((d.y + 0.26f) / 0.32f), z);
            }
        }

        // La paille à cet instant ; m, q : où est la charge de la fourche (elle retient encore les brins pas partis).
        public void Calculer(float t, Vector3 m, Quaternion q)
        {
            // le cœur de la touffe s'étale, caché dans la paille
            float u = Mathf.Clamp01((t - 0.05f) / 0.36f), etale = Doux(u), serre = 1f - 0.6f * Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(t / 0.42f), 0.6f));
            Vector3 milieu = Vector3.zero;
            for (int k = 0; k < b.corps; k++)
            {
                if (t <= 0.05f || !corpsParti) corpsDepart[k] = m + q * (b.points[k] * taille);
                Vector3 a = corpsDepart[k], z = corpsPose[k];
                points[k] = new Vector3(Mathf.Lerp(a.x, z.x, etale), Mathf.Lerp(a.y, z.y, u * u), Mathf.Lerp(a.z, z.z, etale));
                normales[k] = Vector3.Lerp(q * b.normales[k], Vector3.up, etale).normalized;
                milieu += points[k] / b.corps;
            }
            corpsParti = true;
            milieu.y -= 0.04f * (1f - serre);
            for (int k = 0; k < b.corps; k++) points[k] = milieu + (points[k] - milieu) * serre;

            float gonfle = 1f + 0.12f * (1f - Doux((t - 0.34f) / 0.2f));   // il arrive gonflé et se tasse sous son poids
            const int Paquet = 128;
            Parallel.For(0, (brins.Length + Paquet - 1) / Paquet, paquet =>
            {
                for (int i = paquet * Paquet, fin = Mathf.Min(i + Paquet, brins.Length); i < fin; i++) Placer(i, t, m, q, gonfle);
            });
        }

        void Placer(int i, float t, Vector3 m, Quaternion q, float gonfle)
        {
            ref Brin v = ref brins[i];
            Vector3 centre = m + q * (b.centres[i] * taille);
            Quaternion sens = q;
            if (t >= v.debut)
            {
                if (!v.parti)
                {
                    v.parti = true;
                    v.depart = centre;
                    v.duree = Mathf.Clamp(v.duree * Mathf.Sqrt(2f * Mathf.Max(0.02f, centre.y - v.cible.y) / 9.81f), 0.02f, Mathf.Max(0.02f, Duree - 0.01f - v.debut));   // (tous posés à la fin)
                }
                float u = Mathf.Clamp01((t - v.debut) / v.duree), k = Doux(u);
                centre = new Vector3(Mathf.Lerp(v.depart.x, v.cible.x, k), Mathf.Lerp(v.depart.y, v.sol + (v.cible.y - v.sol) * gonfle, Mathf.Pow(u, 1.8f)), Mathf.Lerp(v.depart.z, v.cible.z, k));
                sens = Tourner(v.axe, v.tour * Mathf.Sin(Mathf.PI * u)) * Entre(v.au, v.vers, k);
            }
            Ecrire(i, centre, sens);
        }

        void Ecrire(int i, Vector3 centre, Quaternion sens)
        {
            for (int k = b.debuts[i], fin = b.debuts[i + 1]; k < fin; k++)
            {
                points[k] = centre + sens * ((b.points[k] - b.centres[i]) * taille);
                normales[k] = sens * b.normales[k];
            }
        }

        // Une fois posée : ce qu'il en reste (1 à 0) ; les bêtes mangent par le dessus.
        public void Manger(float reste)
        {
            float coeur = Mathf.Clamp01(reste * 1.15f - 0.25f);
            for (int k = 0; k < b.corps; k++) points[k] = new Vector3(corpsPose[k].x, Mathf.Lerp(corpsSol[k] - 0.04f, corpsPose[k].y, coeur), corpsPose[k].z);
            for (int i = 0; i < brins.Length; i++)
            {
                if (brins[i].rang <= reste) Ecrire(i, brins[i].cible, brins[i].vers);
                else for (int k = b.debuts[i], fin = b.debuts[i + 1]; k < fin; k++) points[k] = brins[i].cible;
            }
        }

        // ───── Outils ─────

        float H(float a, float z) => a + (z - a) * (float)hasard.NextDouble();

        // La place de chaque valeur dans l'ordre, de 0 à 1.
        static float[] Rangs(float[] v)
        {
            var i = new int[v.Length];
            for (int k = 0; k < i.Length; k++) i[k] = k;
            Array.Sort((float[])v.Clone(), i);
            var r = new float[v.Length];
            for (int k = 0; k < i.Length; k++) r[i[k]] = (k + 0.5f) / i.Length;
            return r;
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
            float s = x.magnitude;
            return s < 1e-5f ? Quaternion.identity : Tourner(x / s, Mathf.Atan2(s, Vector3.Dot(a, z)));
        }

        static Quaternion Entre(Quaternion a, Quaternion z, float k)
        {
            float g = 1f - k, d = a.x * z.x + a.y * z.y + a.z * z.z + a.w * z.w < 0f ? -k : k;
            float x = a.x * g + z.x * d, y = a.y * g + z.y * d, c = a.z * g + z.z * d, w = a.w * g + z.w * d, l = Mathf.Sqrt(x * x + y * y + c * c + w * w);
            return l < 1e-5f ? z : new Quaternion(x / l, y / l, c / l, w / l);
        }
    }
}
