using UnityEngine;

namespace Ranch
{
    // LA FICELLE DE LA GROSSE BOTTE NEUVE et son NŒUD, un seul (« le joueur, il tire une fois ; ça serait encore plus satisfaisant ») (2026-12-22, Docs/Foin.md, à l'essai). Elle descend devant et derrière la botte, nouée sur le DESSUS par une
    // boucle de lacet (deux oreilles, deux bouts). On la dénoue à la souris (MiniJeuFicelle) : le bout tiré s'allonge, son oreille rétrécit, la ficelle
    // serre la botte, et le nœud lâche. Elle s'ouvre alors en DEUX BRINS COURTS : celui de devant vient avec la main, celui de derrière part derrière (Benjamin :
    // « il faudrait que ça se détache… là, ça passe à travers et le fil est hyper long »). Aucun point n'entre dans le foin (HorsDuFoin).
    // Attachée, elle empêche la fourche de piquer : elle vibre. Tout est dans le repère de la botte (devant : -Z).
    public class FicelleBotte : MonoBehaviour, IInteractif
    {
        [SerializeField] SupportFoin support;
        [Tooltip("La ficelle autour de la botte ; puis le brin de devant.")]
        [SerializeField] LineRenderer ligne;
        [Tooltip("Les deux oreilles et les deux bouts du nœud ; puis le brin de derrière.")]
        [SerializeField] LineRenderer noeud;
        [Tooltip("Le cœur du nœud.")]
        [SerializeField] Transform coeur;
        [SerializeField] Collider zone;
        [Header("Le geste")]
        [Tooltip("Combien il faut tirer pour que le nœud lâche (m).")]
        [SerializeField, Min(0.05f)] float course = 0.24f;

        const int N = 58, M = 24, ParOreille = 14, ParBout = 8;
        const float Pas = 0.01f, FinDuTas = 2f, RetraitNoeud = 0.25f, BoutLibre = 0.2f, Oreille = 0.2f;
        const float Accroche = 0.7f;   // à partir de là, le nœud résiste

        // Un brin libre : une petite corde simulée.
        class Brin
        {
            public readonly Vector3[] p = new Vector3[M], avant = new Vector3[M];
            public float mailleDepart, maille;
            public bool derriere;
        }
        readonly Brin devant = new Brin(), derriere = new Brin { derriere = true };

        readonly Vector3[] tour = new Vector3[N];
        readonly Vector3[] coins = new Vector3[4];         // bas devant, haut devant, haut derrière, bas derrière
        readonly float[] cumul = new float[4];
        readonly Vector3[] dessin = new Vector3[2 * (ParBout + ParOreille)];
        readonly float[] sorti = new float[2];             // la part de l'oreille déjà tirée, de chaque côté (0 à 1) : elle ne revient pas
        readonly Vector3[] bouts = new Vector3[2];         // où sont les deux bouts (gauche, droite)
        float temps, reste, vibre, sol, depuisLacher = float.MaxValue;
        int tire = -1;
        enum Etat { Attachee, Libre, AuSol }
        Etat etat;
        Vector3 main, bout;
        bool enMain, vibrait;

        public bool Attachee => etat == Etat.Attachee;
        public float Tension { get; private set; }

        // Une botte neuve : la ficelle est de nouveau autour, son nœud fait.
        public void Attacher()
        {
            float x = 0f, h = support.HautFicelle, z = support.FondFicelle;
            coins[0] = new Vector3(x, 0f, -z);
            coins[1] = new Vector3(x, h, -z);
            coins[2] = new Vector3(x, h, z);
            coins[3] = new Vector3(x, 0f, z);
            for (int i = 1; i < coins.Length; i++) cumul[i] = cumul[i - 1] + Vector3.Distance(coins[i - 1], coins[i]);
            etat = Etat.Attachee;
            vibre = Tension = 0f;
            depuisLacher = float.MaxValue;
            tire = -1;
            enMain = vibrait = false;
            for (int c = 0; c < 2; c++) { sorti[c] = 0f; bouts[c] = Repos(c); }
            zone.enabled = true;
            noeud.positionCount = dessin.Length;
            if (coeur) { coeur.gameObject.SetActive(true); coeur.localPosition = Noeud; }
            ligne.positionCount = N;
            DessinerTour(0f);
            DessinerNoeud();
        }

        // Pas de ficelle : support vide, ou botte déjà ouverte (au chargement).
        public void Enlever()
        {
            etat = Etat.AuSol;
            tire = -1;
            enMain = vibrait = false;
            vibre = Tension = 0f;
            zone.enabled = false;
            if (coeur) coeur.gameObject.SetActive(false);
            ligne.positionCount = noeud.positionCount = 0;
        }

        // ───── Le foin, pour la ficelle : rien n'y entre ─────

        // Le foin remonte de chaque côté du sillon ; la ficelle partie, le sillon se referme (il gonfle).
        Vector3 HorsDuFoin(Vector3 v, bool parDerriere = false)
        {
            float ecart = Mathf.Min(0.2f, Mathf.Abs(v.x - coins[1].x)), gonfle = Attachee ? 0f : Mathf.Clamp01(depuisLacher / 0.15f);
            float haut = coins[1].y + Mathf.Max(0.8f * ecart, 0.13f * gonfle), face = -coins[1].z + Mathf.Max(0.35f * ecart, 0.07f * gonfle);
            float enfonceHaut = haut - v.y, enfonceFace = parDerriere ? face - v.z : v.z + face;
            if (enfonceHaut <= 0f || enfonceFace <= 0f || v.y < 0f) return v;
            if (enfonceHaut < enfonceFace) v.y = haut;
            else v.z = parDerriere ? face : -face;
            return v;
        }

        // ───── Le nœud ─────

        Vector3 Noeud => coins[1] + new Vector3(0f, 0.02f, RetraitNoeud);
        static float Sens(int cote) => cote == 0 ? -1f : 1f;
        float LongueurBout(int cote) => BoutLibre + course * 0.85f * sorti[cote];
        // Posé sur le foin, vers le bord de devant.
        Vector3 Repos(int cote) => HorsDuFoin(Noeud + new Vector3(Sens(cote) * 0.35f, 0.2f, -0.9f).normalized * LongueurBout(cote));

        public Vector3 Bout(int cote) => transform.TransformPoint(bouts[cote]);

        public void Prendre(int cote)
        {
            if (!Attachee) return;
            tire = cote;
            main = bouts[cote];
        }

        // La main (monde) : le bout la suit, tant que le nœud laisse venir la ficelle. Vrai : le nœud vient de lâcher.
        public bool Tirer(Vector3 monde)
        {
            main = HorsDuFoin(transform.InverseTransformPoint(monde));
            if (!Attachee || tire < 0) return false;
            Vector3 vers = main - Noeud;
            float loin = vers.magnitude, voulu = (loin - BoutLibre) / course;
            // souple au début, dur à la fin : la ficelle vient deux fois moins que la main, puis lâche d'un coup
            float vient = voulu < Accroche ? voulu : Accroche + (voulu - Accroche) * 0.5f;
            sorti[tire] = Mathf.Clamp01(Mathf.Max(sorti[tire], vient / (Accroche + (1f - Accroche) * 0.5f)));
            Tension = Mathf.Clamp01(voulu);
            bouts[tire] = HorsDuFoin(Noeud + (loin > 0.001f ? vers / loin : Vector3.back) * Mathf.Min(loin, LongueurBout(tire)));
            support.Serrer(1f + 0.4f * Tension * Tension);
            if (voulu < 1f) return false;
            Lacher();
            return true;
        }

        // La main s'ouvre : le nœud reste où il en est ; le brin tenu tombe.
        public void Relacher()
        {
            enMain = false;
            tire = -1;
            if (!Attachee) return;
            Tension = 0f;
            support.Serrer(1f);
        }

        // Un seul trait : bout gauche → nœud → oreille gauche → nœud → oreille droite → nœud → bout droit.
        void DessinerNoeud()
        {
            Vector3 k = Noeud;
            int n = 0;
            for (int i = 0; i < ParBout; i++) dessin[n++] = Pendre(0, 1f - i / (float)ParBout);
            for (int c = 0; c < 2; c++)
            {
                float taille = Oreille * (1f - sorti[c]);
                for (int i = 0; i < ParOreille; i++)
                {
                    // un pétale couché sur le foin, un peu relevé au bout
                    float u = i / (ParOreille - 1f), angle = (10f + Mathf.Lerp(-34f, 34f, u)) * Mathf.Deg2Rad, r = taille * Mathf.Pow(Mathf.Sin(Mathf.PI * u), 0.7f);
                    dessin[n++] = k + new Vector3(Sens(c) * Mathf.Cos(angle) * r, 0.85f * r, Mathf.Sin(angle) * r);
                }
            }
            for (int i = 1; i <= ParBout; i++) dessin[n++] = Pendre(1, i / (float)ParBout);
            noeud.SetPositions(dessin);
        }

        // Le long d'un bout : droit s'il est tendu, un peu en travers s'il a du mou ; il passe par-dessus le bord de la botte.
        Vector3 Pendre(int cote, float t)
        {
            Vector3 k = Noeud;
            float mou = Mathf.Max(0f, LongueurBout(cote) - Vector3.Distance(k, bouts[cote]));
            return HorsDuFoin(Vector3.Lerp(k, bouts[cote], t) + new Vector3(Sens(cote) * 0.5f * mou, 0f, 0f) * Mathf.Sin(Mathf.PI * t));
        }

        // ───── Autour de la botte ─────

        void DessinerTour(float ampleur)
        {
            float longueur = cumul[3], demi = longueur / (N - 1) * 0.5f, onde = Mathf.Sin(Time.time * 95f) * ampleur;
            for (int j = 0; j < N; j++)
            {
                float s = longueur * j / (N - 1);
                int cote = s < cumul[1] ? 1 : s < cumul[2] ? 2 : 3;
                float t = Mathf.InverseLerp(cumul[cote - 1], cumul[cote], s);
                tour[j] = Vector3.Lerp(coins[cote - 1], coins[cote], t);
                // (un point tout près d'un coin s'y met : elle ne coupe pas les angles)
                for (int i = 1; i < 3; i++) if (Mathf.Abs(cumul[i] - s) <= demi) { tour[j] = coins[i]; t = 0f; }
                tour[j] = Arrondir(tour[j]);
                // elle vibre : le milieu bouge, pas les coins
                tour[j].x += onde * Mathf.Sin(Mathf.PI * t);
            }
            ligne.SetPositions(tour);
        }

        // La botte a les coins ronds : la ficelle les suit.
        Vector3 Arrondir(Vector3 v)
        {
            const float r = 0.11f;
            float y = v.y - (coins[1].y - r), z = Mathf.Abs(v.z) - (-coins[1].z - r);
            if (y <= 0f || z <= 0f) return v;
            float e = Mathf.Max(y, z) / Mathf.Sqrt(y * y + z * z);
            v.y = coins[1].y - r + y * e;
            v.z = Mathf.Sign(v.z) * (-coins[1].z - r + z * e);
            return v;
        }

        public void Vibrer() { if (Attachee) vibre = 1f; }

        // ───── Visée : elle ouvre le mini-jeu ─────

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = Attachee && support.Noeud;
            return peutAgir ? "Détacher la ficelle" : null;
        }

        public void Interagir(Mains mains)
        {
            if (Attachee && support.Noeud) support.Noeud.Interagir(mains);
        }

        void Update()
        {
            if (etat == Etat.AuSol) return;
            if (Attachee)
            {
                // les bouts que personne ne tient se reposent
                bool bouge = tire >= 0;
                for (int c = 0; c < 2; c++)
                {
                    if (c == tire || (bouts[c] - Repos(c)).sqrMagnitude < 1e-6f) continue;
                    bouts[c] = HorsDuFoin(Vector3.Lerp(bouts[c], Repos(c), 1f - Mathf.Exp(-9f * Time.deltaTime)));
                    bouge = true;
                }
                if (bouge) DessinerNoeud();
                vibre = Mathf.Max(0f, vibre - Time.deltaTime * 2.5f);
                // (tendue au bord de lâcher, elle tremble)
                float ampleur = Mathf.Max(vibre * 0.035f, Mathf.InverseLerp(Accroche, 1f, Tension) * 0.008f);
                if (ampleur > 0f || vibrait) DessinerTour(ampleur);
                vibrait = ampleur > 0f;
                return;
            }
            temps += Time.deltaTime;
            Detente();
            // le bout reste dans la main tant qu'elle le tient (elle ne va pas plus vite qu'un bras)
            if (enMain) bout = HorsDuFoin(Vector3.MoveTowards(bout, main, 5f * Time.deltaTime));
            reste = Mathf.Min(reste + Time.deltaTime, 0.05f);
            for (; reste >= Pas; reste -= Pas)
            {
                Avancer(devant);
                Avancer(derriere);
            }
            ligne.SetPositions(devant.p);
            noeud.SetPositions(derriere.p);
            if (temps >= FinDuTas && !enMain) etat = Etat.AuSol;   // elle reste par terre, jusqu'à la prochaine botte
        }

        // ───── Elle s'ouvre ─────

        void Lacher()
        {
            int autre = 1 - tire;
            bout = bouts[tire];
            // chaque brin : son bout, le nœud, le bord, le bas de la botte
            Preparer(devant, bout, coins[1], coins[0], Vector3.zero);
            Preparer(derriere, bouts[autre], coins[2], coins[3], new Vector3(0f, 1.2f, 2.6f));
            tire = -1;
            Tension = 0f;
            etat = Etat.Libre;
            enMain = true;
            temps = reste = depuisLacher = 0f;
            zone.enabled = false;
            if (coeur) coeur.gameObject.SetActive(false);
            ligne.positionCount = noeud.positionCount = M;
            sol = transform.InverseTransformPoint(support.transform.position + Vector3.up * 0.015f).y;
        }

        // Posé là où est la ficelle, un peu étiré ; il reprend vite sa longueur (celle du nœud au bas de la botte) : c'est lui qui tire son bas vers le haut.
        void Preparer(Brin b, Vector3 depart, Vector3 bord, Vector3 bas, Vector3 elan)
        {
            Vector3 k = Noeud;
            float l1 = Vector3.Distance(depart, k), l2 = Vector3.Distance(k, bord), l3 = Vector3.Distance(bord, bas), total = l1 + l2 + l3;
            for (int j = 0; j < M; j++)
            {
                float t = j / (M - 1f), s = total * t;
                Vector3 v = s <= l1 ? Vector3.Lerp(depart, k, s / Mathf.Max(l1, 0.001f)) : s <= l1 + l2 ? Vector3.Lerp(k, bord, (s - l1) / l2) : Vector3.Lerp(bord, bas, (s - l1 - l2) / l3);
                b.p[j] = HorsDuFoin(v, b.derriere);
                b.avant[j] = b.p[j] - elan * ((1f - t) * Pas);
            }
            b.mailleDepart = total / (M - 1);
            b.maille = Mathf.Min(total, l2 + l3) / (M - 1);
        }

        void Avancer(Brin b)
        {
            bool tenu = enMain && !b.derriere;
            var p = b.p;
            float maille = Mathf.Lerp(b.mailleDepart, b.maille, Mathf.Clamp01(depuisLacher / 0.15f));
            for (int j = 0; j < M; j++)
            {
                if (j == 0 && tenu) { p[0] = b.avant[0] = bout; continue; }
                Vector3 v = (p[j] - b.avant[j]) * 0.975f;
                b.avant[j] = p[j];
                p[j] += v + Vector3.down * (9.81f * Pas * Pas);
            }
            for (int n = 0; n < 8; n++)
                for (int j = 0; j < M - 1; j++)
                {
                    Vector3 e = p[j + 1] - p[j];
                    float d = e.magnitude;
                    if (d <= maille) continue;   // une ficelle : elle tire, elle ne pousse pas
                    e *= (d - maille) / d;
                    if (j == 0 && tenu) p[j + 1] -= e;
                    else { p[j] += e * 0.5f; p[j + 1] -= e * 0.5f; }
                }
            for (int j = tenu ? 1 : 0; j < M; j++)
            {
                p[j] = HorsDuFoin(p[j], b.derriere);
                // derrière : entre la botte et le dos du support, sur le plancher ; devant : le bord du plancher, puis le sol
                if (b.derriere) p[j].z = Mathf.Min(p[j].z, 0.585f);
                float bas = b.derriere || p[j].z > -0.57f ? 0.01f : sol;
                if (p[j].y >= bas) continue;
                if (!b.derriere && p[j].z > -0.6f && p[j].y < -0.05f) { p[j].z = -0.6f; continue; }
                p[j].y = bas;
                b.avant[j] = Vector3.Lerp(b.avant[j], p[j], 0.5f);   // il frotte
            }
        }

        // Le foin qu'elle serrait gonfle d'un coup, dépasse un peu, et se pose.
        const float DureeDetente = 0.65f;
        void Detente()
        {
            if (depuisLacher > DureeDetente) return;
            depuisLacher += Time.deltaTime;
            support.Serrer(depuisLacher >= DureeDetente ? 0f : 1.4f * Mathf.Exp(-6.5f * depuisLacher) * Mathf.Cos(20f * depuisLacher));
        }
    }
}
