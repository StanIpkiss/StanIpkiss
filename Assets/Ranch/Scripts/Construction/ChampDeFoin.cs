using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE CHAMP DE FOIN (essai « Le ranch qui grandit », 2026-12-29, Docs/RanchQuiGrandit.md ; Benjamin : « la ressource, c'est nous qui la produisons ») : il pousse en un jour,
    // la nuit aussi ; mûr, il est haut et doré ; on le fauche touffe par touffe, John avec sa faux (OutilDuJoueur) ou un homme envoyé du PC. Le foin va au stock du PC,
    // et se voit sur le tas (TasDeFoin). Chaque touffe repousse là où elle a été coupée : un champ ne finit jamais.
    public class ChampDeFoin : TravailRanch
    {
        [SerializeField] Vector2 taille = new Vector2(14f, 12f);
        [Tooltip("Ses touffes, une par une.")]
        [SerializeField] Renderer[] touffes = System.Array.Empty<Renderer>();
        [Tooltip("Ce qu'il donne. Vide : le foin des réglages du jeu.")]
        [SerializeField] Nourriture foin;
        [Tooltip("Foin du champ entier, fauché mûr (kg ; une botte en fait 240).")]
        [SerializeField, Min(1f)] float recolte = 960f;
        [Tooltip("Heures de jeu pour qu'une touffe coupée soit de nouveau mûre (24 : le lendemain à la même heure).")]
        [SerializeField, Min(0.5f)] float heuresPousse = 24f;
        [Tooltip("Coché : déjà mûr au lancement.")]
        [SerializeField] bool murAuDepart;
        [SerializeField] Color verte = new Color(0.42f, 0.55f, 0.24f), mure = new Color(0.86f, 0.7f, 0.33f);
        [Tooltip("Hauteur d'une touffe tout juste coupée (1 : mûre).")]
        [SerializeField, Range(0.02f, 0.5f)] float ras = 0.14f;
        [Tooltip("Durée de la chute d'une touffe fauchée (s).")]
        [SerializeField, Min(0.05f)] float dureeChute = 0.28f;

        static readonly int CouleurBase = Shader.PropertyToID("_BaseColor");

        float[] coupeeA = System.Array.Empty<float>();   // l'heure de sa dernière coupe (Temps.Maintenant)
        int[] coupsRecus;
        readonly Dictionary<Employe, int> places = new Dictionary<Employe, int>();
        readonly List<(int touffe, float debut)> tombent = new List<(int, float)>();
        MaterialPropertyBlock teinte;
        float prochainRegard;
        bool enCours;
        int mures;

        public Vector2 Taille => taille;
        public int Mures => mures;
        public int Touffes => touffes.Length;

        public override string Nom => "le champ de foin";
        public override string Detail => mures > 0 ? $"Mûr à {100f * mures / Mathf.Max(1, touffes.Length):0} % : à faucher" : $"Il pousse : {Avancement * 100f:0} %";
        public override float Avancement
        {
            get
            {
                if (coupeeA.Length == 0) return 0f;
                float total = 0f;
                for (int i = 0; i < coupeeA.Length; i++) total += Pousse(i);
                return total / coupeeA.Length;
            }
        }
        public override bool Fini => false;
        public override bool Pret => enCours;
        public override GenreOutil Outil => GenreOutil.Faux;
        public override string CeQuIlFait => "fauche le foin";
        public override EmpriseOrientee Emprise => new EmpriseOrientee(new Vector2(transform.position.x, transform.position.z), taille / 2f, transform.eulerAngles.y);
        public override Vector3 PointVisages => transform.position + Vector3.up * 3f;

        void Awake()
        {
            coupeeA = new float[touffes.Length];
            coupsRecus = new int[touffes.Length];
            for (int i = 0; i < coupeeA.Length; i++) coupeeA[i] = murAuDepart ? -10000f : Temps.Maintenant;
        }

        void Start() => Regarder();

        float Pousse(int i) => Mathf.Clamp01((Temps.Maintenant - coupeeA[i]) / heuresPousse);
        bool Mure(int i) => Pousse(i) >= 1f;

        // Tout le champ mûr d'un coup (les étapes de l'essai).
        public void Murir()
        {
            for (int i = 0; i < coupeeA.Length; i++) coupeeA[i] = -10000f;
            Regarder();
        }

        void Update()
        {
            for (int k = tombent.Count - 1; k >= 0; k--)
            {
                var (i, debut) = tombent[k];
                float t = Mathf.Clamp01((Time.time - debut) / dureeChute);
                Montrer(i, Mathf.Lerp(1f, ras, t * t), t < 1f ? 1f : 0f);
                if (t >= 1f) tombent.RemoveAt(k);
            }
            if (Time.time < prochainRegard) return;
            Regarder();
        }

        void Regarder()
        {
            prochainRegard = Time.time + 0.5f;
            mures = 0;
            for (int i = 0; i < touffes.Length; i++)
            {
                float p = Pousse(i);
                if (p >= 1f) mures++;
                if (!tombent.Exists(x => x.touffe == i)) Montrer(i, Mathf.Lerp(ras, 1f, p), Mathf.InverseLerp(0.55f, 1f, p));
            }
            // (un homme n'y va pas pour une touffe : il attend que la moitié soit mûre, puis il finit)
            if (mures == 0) enCours = false;
            else if (mures * 2 >= touffes.Length) enCours = true;
        }

        void Montrer(int i, float haut, float doree)
        {
            var r = touffes[i];
            if (!r) return;
            var e = r.transform.localScale;
            if (!Mathf.Approximately(e.y, haut)) { e.y = haut; r.transform.localScale = e; }
            teinte ??= new MaterialPropertyBlock();
            teinte.SetColor(CouleurBase, Color.Lerp(verte, mure, doree));
            r.SetPropertyBlock(teinte);
        }

        void Couper(int i)
        {
            coupeeA[i] = Temps.Maintenant;
            coupsRecus[i] = 0;
            mures = Mathf.Max(0, mures - 1);
            tombent.Add((i, Time.time));
            var foret = ForetRanch.Actuelle;
            var zone = foret ? foret.Zone : ZoneRanch.DuJoueur();
            if (zone) zone.RecevoirFoin(Foin, recolte / touffes.Length);
            if (mures > 0) return;
            enCours = false;
            if (foret) foret.Noter($"un champ entier est fauché ({recolte:0} kg) ; foin au stock : {TasDeFoin.Stock(foret.Zone):0} kg");
        }

        Nourriture Foin => foin ? foin : ReglagesRanch.Charges ? ReglagesRanch.Charges.foinVendu : null;

        // ───── John, avec sa faux ─────

        static int Proches(Vector3 point, float rayon, bool couper)
        {
            int n = 0;
            foreach (var t in Tous)
            {
                if (t is not ChampDeFoin c || !c.isActiveAndEnabled) continue;
                for (int i = 0; i < c.touffes.Length; i++)
                {
                    if (!c.touffes[i] || !c.Mure(i)) continue;
                    Vector3 e = c.touffes[i].transform.position - point;
                    e.y = 0f;
                    if (e.sqrMagnitude > rayon * rayon) continue;
                    n++;
                    if (couper) c.Couper(i);
                    else return n;
                }
            }
            return n;
        }

        public static bool AFaucher(Vector3 point, float rayon) => Proches(point, rayon, false) > 0;
        public static int Faucher(Vector3 point, float rayon) => Proches(point, rayon, true);

        // ───── Un homme envoyé du PC ─────

        public override bool Place(Employe homme, out Vector3 pied, out Vector3 vise)
        {
            pied = vise = homme.transform.position;
            Quitter(homme);
            int choisie = -1;
            float plusPres = float.MaxValue;
            for (int i = 0; i < touffes.Length; i++)
            {
                if (!Mure(i) || places.ContainsValue(i)) continue;
                float d = (touffes[i].transform.position - homme.transform.position).sqrMagnitude;
                if (d < plusPres) { plusPres = d; choisie = i; }
            }
            if (choisie < 0) return false;
            places[homme] = choisie;
            vise = touffes[choisie].transform.position;
            Vector3 vers = homme.transform.position - vise;
            vers.y = 0f;
            pied = vise + (vers.sqrMagnitude > 0.01f ? vers.normalized : -transform.forward) * 1.05f;
            return true;
        }

        public override bool PlaceFinie(Employe homme) => !places.TryGetValue(homme, out int i) || !Mure(i);

        public override void Coup(Employe homme)
        {
            if (!places.TryGetValue(homme, out int i) || !Mure(i)) return;
            coupsRecus[i]++;
            if (coupsRecus[i] >= (ForetRanch.Actuelle ? ForetRanch.Actuelle.Reglages.coupsParTouffe : 2)) Couper(i);
        }

        public override void Quitter(Employe homme) => places.Remove(homme);

#if UNITY_EDITOR
        public void Configurer(Vector2 saTaille, Renderer[] sesTouffes) { taille = saTaille; touffes = sesTouffes; }
#endif
    }
}
