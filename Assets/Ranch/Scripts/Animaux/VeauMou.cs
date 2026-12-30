using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE CORPS MOU DU VEAU QUI NAÎT (2026-12-30, Docs/Croisement.md ; Benjamin : « comme un rigid body », « qu'il tire son corps par les pattes »). Des points aux
    // articulations, tenus par des distances : on en tire un, le reste suit, pend, touche le sol. Ce qui est encore dans la vache reste sur le chemin de sortie, n'avance
    // que si on tire, et lentement. Ce script ne connaît que des points ; NaissanceVeau les pose sur les os.
    public sealed class VeauMou
    {
        // patte avant gauche 0-3, avant droite 4-7, arrière gauche 8-11, arrière droite 12-15 (du haut au sabot) ; encolure 16-17, tête 18, museau 19, ventre 20
        public const int Cou = 16, Cou2 = 17, Tete = 18, Museau = 19, Ventre = 20, Nombre = 21;
        static readonly int[] tronc = { 0, 4, 8, 12, Cou, Ventre };
        static readonly float[] rayons = { 0.17f, 0.06f, 0.05f, 0.07f, 0.17f, 0.06f, 0.05f, 0.07f, 0.16f, 0.1f, 0.06f, 0.07f, 0.16f, 0.1f, 0.06f, 0.07f, 0.12f, 0.1f, 0.1f, 0.06f, 0.03f };
        const float Pas = 1f / 120f, Seuil = 0.03f;
        const int Passes = 14;

        struct Lien { public int a, b; public float l; public bool mini; }   // mini : jamais plus près que ça (une articulation ne se replie pas complètement)

        public readonly Vector3[] Points = new Vector3[Nombre];
        readonly Vector3[] vitesses = new Vector3[Nombre], depart = new Vector3[Nombre], cote = new Vector3[Nombre];
        readonly bool[] dedans = new bool[Nombre];
        readonly List<Lien> liens = new List<Lien>();
        readonly float taille;
        Vector3 ouverture, axe, dehors;
        float reste, le0;

        // points : dans la vache, au départ ; axe : le chemin de sortie ; dehors : la même direction, à plat.
        public VeauMou(Vector3[] points, float echelle, Vector3 ici, Vector3 sonAxe, Vector3 versDehors)
        {
            taille = echelle;
            ouverture = ici;
            axe = sonAxe.normalized;
            dehors = versDehors.normalized;
            for (int i = 0; i < Nombre; i++)
            {
                Points[i] = points[i];
                Vector3 v = points[i] - ici;
                cote[i] = v - axe * Vector3.Dot(v, axe);
                dedans[i] = Vector3.Dot(v, dehors) < Seuil;
            }
            le0 = Long(Milieu);
            for (int i = 0; i < tronc.Length; i++) for (int j = i + 1; j < tronc.Length; j++) Lier(tronc[i], tronc[j]);
            for (int p = 0; p < 16; p += 4)
            {
                for (int k = 0; k < 3; k++) Lier(p + k, p + k + 1);
                Garder(p, p + 2, 0.5f);
                Garder(p + 1, p + 3, 0.55f);
            }
            Lier(Cou, Cou2); Lier(Cou2, Tete); Lier(Tete, Museau);
            Garder(Cou, Tete, 0.8f); Garder(Cou2, Museau, 0.75f);
            // la tête ne passe pas dans le dos, un genou ne remonte pas jusqu'à la hanche, les pattes d'une paire ne se traversent pas
            foreach (int h in new[] { 8, 12 }) { Garder(Cou2, h, 0.85f); Garder(Tete, h, 0.7f); }
            Garder(1, 8, 0.55f); Garder(5, 12, 0.55f); Garder(9, 0, 0.6f); Garder(13, 4, 0.6f);
            for (int k = 1; k < 4; k++) { Garder(k, 4 + k, 0.4f); Garder(8 + k, 12 + k, 0.4f); }
        }

        void Lier(int a, int b) => liens.Add(new Lien { a = a, b = b, l = Vector3.Distance(Points[a], Points[b]) });
        void Garder(int a, int b, float part) => liens.Add(new Lien { a = a, b = b, l = part * Vector3.Distance(Points[a], Points[b]), mini = true });

        float Long(Vector3 p) => Vector3.Dot(p - ouverture, axe);
        public Vector3 Milieu => (Points[0] + Points[4] + Points[8] + Points[12]) / 4f;
        public bool EstDehors(int i) => !dedans[i];
        public bool ToutDehors { get { foreach (bool d in dedans) if (d) return false; return true; } }
        // 0 : au départ ; 1 : son corps est sorti (il reste les pattes arrière).
        public float Avancee => Mathf.InverseLerp(le0, 0.32f * taille, Long(Milieu));

        // tenu : le point dans la main (−1 : aucun). glisse : la vitesse permise à ce qui est encore dedans (m/s).
        public void Avancer(float dt, Vector3 ici, float sol, int tenu, Vector3 main, float glisse)
        {
            // (la vache bouge : ce qui est dedans bouge avec elle)
            Vector3 d = ici - ouverture;
            ouverture = ici;
            for (int i = 0; i < Nombre; i++) if (dedans[i]) Points[i] += d;
            reste = Mathf.Min(reste + dt, 10f * Pas);
            for (; reste >= Pas; reste -= Pas) UnPas(sol, tenu, main, tenu >= 0 ? glisse * Pas : 0f);
        }

        void UnPas(float sol, int tenu, Vector3 main, float glisse)
        {
            // les épaules passent moins bien, les hanches dehors il n'y a plus rien qui retient
            float epaules = Long((Points[0] + Points[4]) / 2f), hanches = Long((Points[8] + Points[12]) / 2f);
            if (epaules > -0.12f && epaules < 0.05f) glisse *= 0.6f;
            if (hanches > -0.08f) glisse *= 4f;

            for (int i = 0; i < Nombre; i++)
            {
                depart[i] = Points[i];
                if (dedans[i]) { vitesses[i] = Vector3.zero; continue; }
                vitesses[i] = Vector3.ClampMagnitude(vitesses[i] * 0.985f + Physics.gravity * Pas, 5f);
                Points[i] += vitesses[i] * Pas;
            }
            Vector3 but = tenu >= 0 ? depart[tenu] + Vector3.ClampMagnitude(main - depart[tenu], 0.03f) : Vector3.zero;
            for (int passe = 0; passe < Passes; passe++)
            {
                if (tenu >= 0) Points[tenu] += (but - Points[tenu]) * 0.35f;
                foreach (var l in liens)
                {
                    Vector3 v = Points[l.b] - Points[l.a];
                    float long0 = v.magnitude;
                    if (long0 < 1e-5f || (l.mini && long0 >= l.l)) continue;
                    float a = Poids(l.a), b = Poids(l.b);
                    v *= (long0 - l.l) / long0 / (a + b);
                    Points[l.a] += v * a;
                    Points[l.b] -= v * b;
                }
                for (int i = 0; i < Nombre; i++)
                {
                    if (dedans[i])
                    {
                        // sur son chemin : jamais en arrière, pas plus vite que permis
                        float avant = Long(depart[i]), ou = Mathf.Clamp(Long(Points[i]), avant, avant + glisse);
                        Vector3 aCote = Points[i] - ouverture - axe * Long(Points[i]);
                        Points[i] = ouverture + axe * ou + Vector3.Lerp(aCote, cote[i], 0.3f);
                        continue;
                    }
                    // la croupe de la vache est solide, le sol aussi
                    float loin = Vector3.Dot(Points[i] - ouverture, dehors);
                    if (loin < 0.01f) Points[i] += dehors * (0.01f - loin);
                    float bas = sol + rayons[i] * taille;
                    if (Points[i].y < bas) Points[i].y = bas;
                }
            }
            for (int i = 0; i < Nombre; i++)
            {
                if (dedans[i])
                {
                    if (Vector3.Dot(Points[i] - ouverture, dehors) >= Seuil) dedans[i] = false;
                    continue;
                }
                vitesses[i] = (Points[i] - depart[i]) / Pas;
                // l'herbe freine
                if (Points[i].y > sol + rayons[i] * taille + 0.004f) continue;
                vitesses[i].x *= 0.75f;
                vitesses[i].z *= 0.75f;
            }
        }

        // (le tronc est plus lourd que les pattes)
        static float Poids(int i) => i % 4 == 0 && i < 16 || i == Ventre || i == Cou ? 0.35f : 1f;
    }
}
