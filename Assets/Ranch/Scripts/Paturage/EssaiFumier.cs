using System.IO;
using UnityEngine;

namespace Ranch
{
    // L'ESSAI DU FUMIER (2026-12-16, Docs/Fumier.md), dans la scène de la négociation : l'état de départ (quelques tas, une herbe usée, un peu
    // de foin) pour avoir tout de suite quelque chose à faire, John amené devant la barrière, le journal. La mécanique est dans FumierPaturage.
    public class EssaiFumier : MonoBehaviour
    {
        [SerializeField] FumierPaturage lieu;
        [SerializeField] Nourriture foin;
        [Tooltip("Où John arrive, face à la barrière.")]
        [SerializeField] Vector3 depart;
        [SerializeField, Min(0)] int tasAuDepart = 6;
        [SerializeField, Range(0f, 100f)] float herbeAuDepart = 55f;

        public static EssaiFumier Instance { get; private set; }
        public FumierPaturage Lieu => lieu;

        const string Journal = "Logs/Tests/fumier.txt";
        float prochain;
        int tasAvant;
        float reserveAvant;
        BacCompost bac;
        BacCompost.Etape etapeAvant;
        public BacCompost Bac => bac;
        bool saleAvant;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            Noter($"───── le fumier, {System.DateTime.Now:dd/MM HH:mm} ─────");
            lieu.EssaiSalir(tasAuDepart);
            lieu.Paturage.RestaurerHerbe(herbeAuDepart);
            foreach (var r in lieu.Paturage.Rateliers) if (foin) r.Deposer(foin, r.CapacitePlace * 0.5f, 0f);
            tasAvant = lieu.NombreTas;
            bac = FindAnyObjectByType<BacCompost>();
        }

        public void AllerAuPaturage() => EssaiNegociation.PlacerJohn(depart, Vector3.back);

        public int Betes(out float sante)
        {
            int n = 0;
            sante = 0f;
            foreach (var b in Bovin.Toutes) if (b && b.AuJoueur && b.Paturage == lieu.Paturage) { n++; sante += b.Sante; }
            if (n > 0) sante /= n;
            return n;
        }

        public string Etat()
        {
            int n = Betes(out float sante);
            return $"{n} bêtes, santé moyenne {sante:0} · {lieu.NombreTas} tas, fumier {lieu.Quantite:0} / {lieu.Limite:0} supportés · " +
                   $"herbe {lieu.Paturage.Herbe:0} / 100, encore {lieu.Herbe.Reserve:0} à pousser" + Detail();
        }

        // L'herbe là où on a épandu, et ailleurs ; les coups de fourche.
        string Detail()
        {
            lieu.Herbe.Comparer(out float ici, out float ailleurs);
            var fourche = FindAnyObjectByType<Fourche>(FindObjectsInactive.Include);
            return $" · brins : {ici * 100f:0} % là où tu as épandu, {ailleurs * 100f:0} % ailleurs · {lieu.Herbe.Mesure}" +
                   (fourche ? $" · {fourche.Coups} coups de fourche, dont {fourche.CoupsDansLeVide} dans le vide" : "") +
                   (bac ? $" · bac : {bac.EnClair}" : "");
        }

        // Ce que la sauvegarde doit garder, en une ligne : écrit avant (SAUVÉ) et après (RELU), pour comparer.
        string ASauver()
        {
            string t = $"jour {Temps.JourActuel} {(Temps.Horloge ? Temps.Horloge.HeureAffichee : "")} · {Etat()}";
            foreach (var f in Fourche.Toutes) if (f) t += $" · fourche {(f.EnMain ? "en main" : f.EstPose ? "posée" : "rangée")} : {f.Quantite:0}";
            foreach (var b in Brouette.Toutes) if (b) t += $" · {b.name} : {(b.Contenu.Vide ? "vide" : $"{b.Contenu.quantite:0} de {b.Contenu.Nom}")}";
            return t;
        }

#if UNITY_EDITOR
        public void SauverEtRecharger()
        {
            var sauvegarde = FindAnyObjectByType<Sauvegarde>();
            string avant = ASauver();
            if (sauvegarde && sauvegarde.EssaiSauverEtRecharger()) Noter("SAUVÉ : " + avant);
            else Debug.LogWarning("Fumier : la partie n'a pas pu être sauvée (voir la console).");
        }
#endif
        bool reprise;

        void Update()
        {
            if (Sauvegarde.Reprise) reprise = true;
            else if (reprise) { reprise = false; tasAvant = lieu.NombreTas; Noter("RELU : " + ASauver()); }
            bool sale = lieu.Salete > 1f;
            if (sale != saleAvant) Noter(sale ? "TROP SALE : les bêtes commencent à perdre de la santé" : "redevenu supportable");
            saleAvant = sale;
            int tas = lieu.NombreTas;
            if (tas < tasAvant) Noter($"{tasAvant - tas} tas ramassé(s), reste {tas}");
            if (tas > tasAvant) Noter($"NOUVEAU TAS au sol ({tas} en tout)");
            tasAvant = tas;
            if (lieu.Herbe.Reserve > 0f && reserveAvant <= 0f) Noter("épandage : l'herbe repousse");
            reserveAvant = lieu.Herbe.Reserve;
            if (bac && bac.Etat != etapeAvant)
            {
                etapeAvant = bac.Etat;
                Noter($"compost : {bac.EnClair}");
            }
            if (Time.time < prochain) return;
            prochain = Time.time + 30f;
            Noter(Etat());
        }

        static void Noter(string ligne)
        {
#if UNITY_EDITOR
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Journal));
                File.AppendAllText(Journal, $"[{Time.time:0}s] {ligne}\n");
            }
            catch (IOException) { }
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => Instance = null;
    }
}
