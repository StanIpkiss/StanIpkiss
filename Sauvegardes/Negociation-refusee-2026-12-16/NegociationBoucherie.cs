using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ranch
{
    // PRENDRE LA BOUCHERIE AUX HILL EN NÉGOCIANT (2026-12-16, Benjamin : « comment avoir un client des Hill », « une vraie mécanique de jeu où
    // le joueur peut choisir » ; Docs/NegociationBoucherie.md). PROTOTYPE, dans sa scène d'essai seulement, avec des bêtes fictives.
    //  - La boucherie a besoin de `besoinParSemaine` bêtes. Au début, LES HILL LES LIVRENT TOUTES, à leur prix.
    //  - Le joueur parle au boucher et choisit la QUANTITÉ qu'il promet par semaine et son PRIX. Plus il est cher, plus le boucher en veut
    //    d'un coup pour lâcher les Hill (`minimumParPrix`) : promettre beaucoup (le risque), ou vendre moins cher.
    //  - Marché conclu : la part des Hill baisse d'autant, tout de suite (leurs bêtes en trop repartent), et le joueur a la semaine pour livrer.
    //  - Promesse tenue : payé à chaque bête, et le boucher lui fait plus confiance (il en demande moins pour un même prix).
    //  - Promesse ratée : les Hill reprennent tout, la confiance tombe à zéro, il ne négocie plus pendant `semainesFache`.
    //  - Chaque fin de semaine : les bêtes de l'enclos entrent à la boucherie ; chez le joueur, chaque bête adulte GARDÉE donne un veau, adulte
    //    la semaine d'après : vendre maintenant, ou garder pour en avoir plus.
    // Pas sauvé (prototype ; dit à Benjamin). Journal : Logs/Tests/negociation_boucherie.txt.
    public class NegociationBoucherie : MonoBehaviour
    {
        public const string CleObjectif = "negociation-boucherie";

        [Header("Les chiffres (FICTIFS, à régler)")]
        [Tooltip("Les bêtes dont la boucherie a besoin par semaine.")]
        [Min(1)] [SerializeField] int besoinParSemaine = 10;
        [Tooltip("La durée d'une semaine (s).")]
        [Min(30f)] [SerializeField] float secondesParSemaine = 180f;
        [Tooltip("Le prix d'une bête des Hill ($).")]
        [Min(1)] [SerializeField] int prixHill = 1000;
        [Tooltip("Les 4 prix que le joueur peut proposer ($), du moins cher au plus cher.")]
        [SerializeField] int[] prixProposes = { 800, 900, 1000, 1100 };
        [Tooltip("Pour chacun de ces prix : combien de bêtes par semaine le boucher veut au moins, sinon il garde les Hill.")]
        [SerializeField] int[] minimumParPrix = { 2, 4, 6, 8 };
        [Tooltip("À chaque semaine tenue, ces minimums baissent d'autant (il fait confiance au joueur).")]
        [Min(0)] [SerializeField] int confianceParSemaine = 2;
        [Tooltip("Promesse ratée : il ne négocie plus pendant ce nombre de semaines.")]
        [Min(0)] [SerializeField] int semainesFache = 1;
        [Tooltip("Veaux nés chaque semaine par bête adulte gardée chez le joueur.")]
        [Min(0f)] [SerializeField] float veauxParBeteGardee = 1f;

        [Header("Le marché aux bêtes")]
        [Min(1)] [SerializeField] int prixMarche = 800;
        [Tooltip("Les bêtes à vendre au marché, chaque semaine.")]
        [Min(0)] [SerializeField] int betesAuMarche = 4;

        [Header("Au départ")]
        [Min(0)] [SerializeField] int betesDuJoueur = 4;
        [Min(0)] [SerializeField] int veauxDuJoueur = 2;
        [Min(0)] [SerializeField] int betesDesHill = 24;

        [Header("La scène")]
        [SerializeField] BeteFictive modele;
        [SerializeField] EnclosFictif enclosBoucherie, enclosHill, enclosJoueur, enclosMarche;
        [Tooltip("La porte par où les bêtes entrent à la boucherie (dans son enclos).")]
        [SerializeField] Transform porteBetes;
        [SerializeField] ConvoiDesHill convoi;
        [Tooltip("L'enseigne du marché : son nom et le prix d'une bête.")]
        [SerializeField] TMPro.TMP_Text enseigneMarche;
        [SerializeField] Material robeHill, tacheHill, robeJoueur, tacheJoueur;

        public static NegociationBoucherie Instance { get; private set; }
        public EnclosFictif EnclosHill => enclosHill;
        public EnclosFictif EnclosJoueur => enclosJoueur;
        public ConvoiDesHill Convoi => convoi;
        public int Besoin => besoinParSemaine;
        public int PrixHill => prixHill;
        public int PrixMarche => prixMarche;

        // ───── où on en est ─────
        public int Semaine { get; private set; } = 1;
        public int Promis { get; private set; }          // par semaine ; 0 : pas de contrat
        public int PrixConvenu { get; private set; }
        public int Livrees { get; private set; }         // cette semaine
        public int SemainesTenues { get; private set; }
        public int PromisEnsuite { get; private set; }   // renégocié : à partir de la semaine d'après (0 : pareil)
        public int PrixEnsuite { get; private set; }
        public int PartHill => Mathf.Max(0, besoinParSemaine - Promis);
        public int Reste => Mathf.Max(0, Promis - Livrees);
        public float SecondesRestantes => Mathf.Max(0f, finSemaine - Time.time);
        public bool Fache => Semaine <= facheJusqua;

        float finSemaine;
        int facheJusqua;
        bool livre;
        Mains mains;
        int secondeAffichee = -1;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            mains = FindAnyObjectByType<Mains>();
            for (int i = 0; i < betesDesHill; i++) Creer(BeteFictive.Maitre.Hill, enclosHill, false, enclosHill.PointInterieur());
            for (int i = 0; i < betesDuJoueur; i++) Creer(BeteFictive.Maitre.Joueur, enclosJoueur, false, enclosJoueur.PointInterieur());
            for (int i = 0; i < veauxDuJoueur; i++) Creer(BeteFictive.Maitre.Joueur, enclosJoueur, true, enclosJoueur.PointInterieur());
            for (int i = 0; i < betesAuMarche; i++) Creer(BeteFictive.Maitre.Marche, enclosMarche, false, enclosMarche.PointInterieur());
            if (enseigneMarche) enseigneMarche.text = $"{Langue.T("Marché aux bêtes").ToUpper()}\n{prixMarche} $";
            finSemaine = Time.time + secondesParSemaine;
            Noter($"début : la boucherie veut {besoinParSemaine} bêtes par semaine ({secondesParSemaine:0} s) ; les Hill les livrent toutes à {prixHill} $ ; " +
                  $"le joueur a {betesDuJoueur} bêtes, {veauxDuJoueur} veaux et {Argent.Solde} $ ; marché : {betesAuMarche} bêtes à {prixMarche} $");
            if (convoi) convoi.Livrer(PartHill);
        }

        BeteFictive Creer(BeteFictive.Maitre maitre, EnclosFictif enclos, bool veau, Vector3 ou)
        {
            var b = Instantiate(modele, ou, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
            bool hill = maitre == BeteFictive.Maitre.Hill;
            b.name = hill ? "Bête des Hill" : veau ? "Veau" : "Bête";
            b.gameObject.SetActive(true);
            b.Preparer(maitre, enclos, veau, hill ? robeHill : robeJoueur, hill ? tacheHill : tacheJoueur);
            return b;
        }

        void Update()
        {
            LivrerSiArrive();
            AfficherObjectif();
            if (Time.time >= finSemaine) FinirSemaine();
        }

        // ───── Négocier (les cartes du dialogue : DialoguesNegociation) ─────

        public int NombrePrix => Mathf.Min(prixProposes.Length, minimumParPrix.Length);
        public int PrixPropose(int i) => prixProposes[Mathf.Clamp(i, 0, NombrePrix - 1)];

        // Ce que le boucher veut au moins par semaine, à ce prix (la confiance le fait baisser).
        public int MinimumPour(int i) =>
            Mathf.Max(1, Mathf.Min(besoinParSemaine, minimumParPrix[Mathf.Clamp(i, 0, NombrePrix - 1)]) - confianceParSemaine * SemainesTenues);

        public bool Accepte(int quantite, int indicePrix) => quantite >= MinimumPour(indicePrix);

        public void Conclure(int quantite, int indicePrix)
        {
            if (Fache) return;
            quantite = Mathf.Clamp(quantite, 1, besoinParSemaine);
            int prix = PrixPropose(indicePrix);
            int pretes = Compter(BeteFictive.Maitre.Joueur, false);
            if (Promis > 0)
            {
                PromisEnsuite = quantite;
                PrixEnsuite = prix;
                Noter($"renégocié pour la semaine {Semaine + 1} : {quantite} bêtes par semaine à {prix} $ (le joueur a {pretes} bêtes prêtes)");
                return;
            }
            Promis = quantite;
            PrixConvenu = prix;
            Livrees = 0;
            livre = false;
            finSemaine = Time.time + secondesParSemaine;
            Noter($"MARCHÉ CONCLU : {quantite} bêtes par semaine à {prix} $ (le joueur a {pretes} bêtes prêtes : {(pretes >= quantite ? "il les a" : $"il lui en manque {quantite - pretes}")}) ; " +
                  $"part des Hill : {PartHill}");
            RenvoyerLeSurplus();
        }

        // La part des Hill vient de baisser : leurs bêtes en trop repartent chez eux (celles de l'enclos d'abord, puis la fin de leur file).
        void RenvoyerLeSurplus()
        {
            if (convoi) convoi.Reduire(PartHill);
            var la = new List<BeteFictive>();
            foreach (var b in BeteFictive.Toutes) if (b.VientDesHill && !b.File && !b.EntreChezLeBoucher && b.Enclos == enclosBoucherie) la.Add(b);
            int enRoute = convoi && convoi.File ? convoi.File.Betes.Count : 0;
            int surplus = la.Count + enRoute - PartHill, renvoyees = 0;
            for (; surplus > 0 && la.Count > 0; surplus--, renvoyees++)
            {
                la[la.Count - 1].AllerA(enclosHill, BeteFictive.Maitre.Hill);
                la.RemoveAt(la.Count - 1);
            }
            for (; surplus > 0 && convoi && convoi.File && convoi.File.Betes.Count > 0; surplus--, renvoyees++)
                convoi.File.Betes[convoi.File.Betes.Count - 1].AllerA(enclosHill, BeteFictive.Maitre.Hill);
            if (renvoyees > 0) Noter($"{renvoyees} bêtes des Hill repartent chez eux");
        }

        // ───── Livrer ─────

        // Le joueur arrive à l'ouverture de l'enclos avec sa file : celles qu'il doit y entrent une à une, payées ; les autres restent avec lui.
        float prochaineEntree;

        void LivrerSiArrive()
        {
            if (Reste <= 0 || !mains || Time.time < prochaineEntree) return;
            var joueur = mains.Joueur.transform;
            if (!joueur.TryGetComponent<FileDeBetes>(out var file) || file.Betes.Count == 0) return;
            if ((joueur.position - enclosBoucherie.PorteDehors).sqrMagnitude > 6f * 6f && !enclosBoucherie.Contient(joueur.position)) return;
            prochaineEntree = Time.time + 0.6f;
            file.Betes[0].AllerA(enclosBoucherie, BeteFictive.Maitre.Boucher);
            Livrees++;
            Argent.Ajouter(PrixConvenu);
            MenuBoucher.JouerSonVente();
            Noter($"le joueur livre une bête ({Livrees}/{Promis}), payée {PrixConvenu} $ : il a {Argent.Solde} $");
            if (Reste == 0)
            {
                livre = true;
                AfficherObjectif(true);
                Objectifs.Cocher(CleObjectif);
                Noter($"PROMESSE TENUE pour la semaine {Semaine} ({SecondesRestantes:0} s avant la fin)");
            }
        }

        // L'homme des Hill est à l'enclos : ses bêtes entrent.
        public void RecevoirDesHill(FileDeBetes file)
        {
            int n = 0;
            while (file.Betes.Count > 0) { file.Betes[0].AllerA(enclosBoucherie, BeteFictive.Maitre.Boucher); n++; }
            Noter($"les Hill livrent {n} bêtes");
        }

        void AfficherObjectif(bool tout = false)
        {
            if (Promis <= 0 || (livre && !tout)) return;
            int s = Mathf.CeilToInt(SecondesRestantes);
            if (s == secondeAffichee && !tout) return;
            secondeAffichee = s;
            Objectifs.Ajouter(CleObjectif, $"Livrer {Livrees}/{Promis} bêtes à la boucherie", $"fin de la semaine dans {s / 60}:{s % 60:00} · {PrixConvenu} $ la bête");
            Objectifs.Placer(CleObjectif, enclosBoucherie.PorteDehors);
        }

        // ───── La semaine ─────

        public void FinirSemaineMaintenant() => finSemaine = Time.time;

        void FinirSemaine()
        {
            if (Promis > 0)
            {
                if (Reste == 0)
                {
                    SemainesTenues++;
                    Noter($"fin de la semaine {Semaine} : tenue ({Promis} bêtes) ; {SemainesTenues} semaine(s) tenue(s) d'affilée");
                    if (PromisEnsuite > 0) { Promis = PromisEnsuite; PrixConvenu = PrixEnsuite; }
                }
                else
                {
                    Noter($"fin de la semaine {Semaine} : PROMESSE RATÉE ({Livrees}/{Promis}) : les Hill reprennent tout");
                    Objectifs.Echouer(CleObjectif, "Promesse ratée : les Hill reprennent la boucherie");
                    Promis = 0;
                    SemainesTenues = 0;
                    facheJusqua = Semaine + semainesFache;
                }
            }
            else Noter($"fin de la semaine {Semaine} : pas de contrat, les Hill livrent tout");
            PromisEnsuite = PrixEnsuite = 0;
            Semaine++;
            Livrees = 0;
            livre = false;
            secondeAffichee = -1;
            finSemaine = Time.time + secondesParSemaine;

            // les bêtes livrées entrent à la boucherie, l'une après l'autre
            float dans = 0f;
            foreach (var b in new List<BeteFictive>(BeteFictive.Toutes))
                if (b.AQui == BeteFictive.Maitre.Boucher) { b.EntrerChezLeBoucher(porteBetes, dans); dans += 0.7f; }

            // chez le joueur : les veaux deviennent adultes, chaque adulte gardée a donné un veau
            var gardees = new List<BeteFictive>();
            foreach (var b in new List<BeteFictive>(BeteFictive.Toutes))
            {
                if (b.AQui != BeteFictive.Maitre.Joueur) continue;
                if (b.Veau) b.Grandir();
                else gardees.Add(b);
            }
            int veaux = Mathf.FloorToInt(gardees.Count * veauxParBeteGardee);
            for (int i = 0; i < veaux; i++)
                Creer(BeteFictive.Maitre.Joueur, enclosJoueur, true, gardees[i % gardees.Count].File ? enclosJoueur.PointInterieur() : gardees[i % gardees.Count].transform.position + gardees[i % gardees.Count].transform.right * 0.9f);

            // les Hill et le marché : de nouvelles bêtes sortent de leur abri
            Completer(BeteFictive.Maitre.Hill, enclosHill, betesDesHill);
            Completer(BeteFictive.Maitre.Marche, enclosMarche, betesAuMarche);

            Noter($"semaine {Semaine} : Hill {PartHill}, joueur {Promis}{(Promis > 0 ? $" à {PrixConvenu} $" : "")} ; le joueur a {Compter(BeteFictive.Maitre.Joueur, false)} bêtes prêtes, " +
                  $"{Compter(BeteFictive.Maitre.Joueur, true)} veaux ({veaux} nés) et {Argent.Solde} $");
            if (convoi && PartHill > 0) convoi.Livrer(PartHill);
        }

        void Completer(BeteFictive.Maitre maitre, EnclosFictif enclos, int voulues)
        {
            for (int i = Compter(maitre, false); i < voulues; i++)
                Creer(maitre, enclos, false, enclos.abri ? enclos.abri.position : enclos.PointInterieur());
        }

        public int Compter(BeteFictive.Maitre maitre, bool veaux)
        {
            int n = 0;
            foreach (var b in BeteFictive.Toutes) if (b.AQui == maitre && b.Veau == veaux) n++;
            return n;
        }

        // ───── L'essai (fenêtre de debug) ─────

        public void EssaiDonnerBetes(int n)
        {
            for (int i = 0; i < n; i++) Creer(BeteFictive.Maitre.Joueur, enclosJoueur, false, enclosJoueur.PointInterieur());
            Noter($"essai : {n} bêtes de plus chez le joueur");
        }

        // ───── Journal (Logs/Tests/negociation_boucherie.txt) et console ─────

        static StreamWriter journal;

        public static void Noter(string quoi)
        {
            Debug.Log($"Ranch : négociation : {quoi}");
#if UNITY_EDITOR
            try
            {
                if (journal == null)
                {
                    Directory.CreateDirectory("Logs/Tests");
                    journal = new StreamWriter("Logs/Tests/negociation_boucherie.txt", false) { AutoFlush = true };
                    journal.WriteLine($"Négocier avec la boucherie — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                }
                journal.WriteLine($"[{Time.time:0.0} s] {quoi}");
            }
            catch (System.Exception ex) { Debug.LogWarning($"Ranch : négociation : journal impossible ({ex.Message})."); }
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() { journal?.Dispose(); journal = null; Instance = null; }
    }
}
