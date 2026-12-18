using System.IO;
using UnityEngine;

namespace Ranch
{
    // Les bêtes que le joueur peut promettre (l'essai : TroupeauFictif ; plus tard, son vrai troupeau).
    public interface ITroupeauAVendre
    {
        // Combien seront prêtes dans ce nombre de jours (celles d'aujourd'hui comprises).
        int PretesDans(float jours);
    }

    // UN COMMERÇANT QUI NÉGOCIE (2026-12-16, Benjamin : « il passe à pas du tout fidèle, il s'en fiche, à fidèle » ; Docs/NegociationBoucherie.md).
    // Sur le prefab du PNJ : ses chiffres (inspecteur), sa FIDÉLITÉ, la négociation en cours et la vente à livrer.
    //  - Fidélité : on compte les bonnes négociations (2, puis 4, puis 6 de plus). Patience intacte 1, entamée ½, sans négocier 0, ratée −1.
    //  - Marché conclu : le joueur livre avant la fin du délai, payé bête par bête. En retard : les bêtes manquantes ne sont pas payées et
    //    restent au joueur ; la fidélité gagnée est reprise, et encore un peu moins.
    //  - Fermer l'écran ne remet rien à zéro : la même demande et la même patience l'attendent.
    // PAS ENCORE SAUVÉ (prototype, dit à Benjamin). Journal : Logs/Tests/negociation_boucherie.txt.
    public class NegociationCommercant : MonoBehaviour
    {
        public static readonly string[] NomsNiveaux = { "Il s'en fiche", "Il te teste", "Client", "Fidèle" };

        [Header("Sa fidélité (en bonnes négociations)")]
        [Tooltip("Combien de bonnes négociations pour passer de « il s'en fiche » à « il te teste », puis à « client », puis à « fidèle ».")]
        [SerializeField] float[] pourPasser = { 2f, 4f, 6f };
        [Tooltip("Une fois fidèle, il peut prendre encore cette avance : quelques négociations ratées ne le font pas redescendre tout de suite.")]
        [Min(0f)] [SerializeField] float avanceFidele = 3f;
        [Tooltip("Accord avec toute sa patience.")]
        [SerializeField] float gainParfait = 1f;
        [Tooltip("Accord avec une patience entamée.")]
        [SerializeField] float gainEntame = 0.5f;
        [Tooltip("Négociation ratée (plus de patience).")]
        [SerializeField] float perteRatee = 1f;
        [Tooltip("Livraison en retard : en plus de ce que la négociation avait rapporté.")]
        [SerializeField] float perteRetard = 1f;

        [Header("Ses demandes, par niveau de fidélité (FICTIF, à régler)")]
        [Tooltip("Son offre de départ ($ par bête), au plus bas.")]
        [SerializeField] int[] offreDeDepart = { 850, 900, 950, 1000 };
        [Tooltip("Son offre peut monter au hasard jusqu'à autant de plus ($, par pas de 50).")]
        [Min(0)] [SerializeField] int hasardOffre = 100;
        [Tooltip("Les bêtes qu'il demande (de X à Y).")]
        [SerializeField] Vector2Int[] betesDemandees = { new Vector2Int(3, 4), new Vector2Int(4, 5), new Vector2Int(5, 6), new Vector2Int(6, 7) };
        [Tooltip("Ce qu'il accepte au-dessus de son offre sans rien en échange ($ par bête, de X à Y) : plus il est fidèle, plus on négocie.")]
        [SerializeField] Vector2Int[] marge = { new Vector2Int(0, 30), new Vector2Int(50, 100), new Vector2Int(120, 200), new Vector2Int(200, 320) };
        [SerializeField] Negociation.Reglages regles = new Negociation.Reglages();

        [Header("Le temps")]
        [Tooltip("La durée d'un jour pour ses livraisons (s). Court pour l'essai.")]
        [Min(1f)] [SerializeField] float secondesParJour = 60f;

        // Ce qu'il dit en arrivant laisse deviner ce qui compte pour lui cette fois (une phrase au hasard dans sa liste).
        static readonly string[][] Accroches =
        {
            new[] { "Ma vitrine est vide.", "Je n'ai plus rien à vendre." },
            new[] { "J'ai un gros banquet ce week-end.", "Tout le monde me demande des steaks." },
            new[] { "Les Hill viennent de baisser leurs prix.", "Le mois est dur, je compte chaque dollar." },
        };

        public class Vente
        {
            public Negociation.Offre offre;
            public int livrees;
            public float fin, gain;
            public int Reste => Mathf.Max(0, offre.nombre - livrees);
        }

        public static ITroupeauAVendre Troupeau { get; set; }
        public static event System.Action<NegociationCommercant> DemandeFaite, VenteConclue, VenteLivree, VenteEnRetard;

        public Negociation EnCours { get; private set; }
        public Vente ALivrer { get; private set; }
        public float Points { get; private set; }
        public float DernierGain { get; private set; }      // ce que la dernière négociation a fait à la fidélité
        public bool DevaitLivrer { get; private set; }      // la dernière livraison a été ratée (il le dit, jusqu'à la négociation suivante)
        public Negociation.Reglages Regles => regles;
        public float SecondesParJour => secondesParJour;
        public int Jours(int delai) => regles.delais[Mathf.Clamp(delai, 0, regles.delais.Length - 1)];
        public int Pretes(int delai) => Troupeau?.PretesDans(Jours(delai)) ?? 0;

        string nomPnj;
        public string Nom
        {
            get
            {
                if (nomPnj != null) return nomPnj;
                var apparence = GetComponentInChildren<ApparencePnj>(true);
                return nomPnj = apparence && apparence.Profil ? apparence.Profil.nom : name;
            }
        }

        int tirages;

        // ───── La fidélité ─────

        public float PointsMax { get { float t = avanceFidele; foreach (float p in pourPasser) t += p; return t; } }

        public int Niveau
        {
            get
            {
                float seuil = 0f;
                for (int i = 0; i < pourPasser.Length; i++) { seuil += pourPasser[i]; if (Points < seuil - 0.001f) return i; }
                return pourPasser.Length;
            }
        }

        // Sa place sur la barre (0 à 1) : chaque niveau prend la même largeur.
        public float PlaceSurLaBarre
        {
            get
            {
                float bas = 0f;
                int n = pourPasser.Length + 1;
                for (int i = 0; i < n; i++)
                {
                    float large = i < pourPasser.Length ? pourPasser[i] : avanceFidele;
                    if (i == n - 1 || Points < bas + large - 0.001f) return (i + (large > 0f ? Mathf.Clamp01((Points - bas) / large) : 1f)) / n;
                    bas += large;
                }
                return 1f;
            }
        }

        void Changer(float ecart, string pourquoi)
        {
            float avant = Points;
            int niveau = Niveau;
            Points = Mathf.Clamp(Points + ecart, 0f, PointsMax);
            Noter($"fidélité {avant:0.#} → {Points:0.#} ({pourquoi}){(Niveau != niveau ? $" : il passe à « {NomsNiveaux[Niveau]} »" : "")}");
        }

        static T Au<T>(T[] liste, int i) => liste[Mathf.Clamp(i, 0, liste.Length - 1)];

        // ───── Négocier ─────

        public bool PeutNegocier => ALivrer == null;

        // Sa demande (la même tant qu'elle n'est pas réglée).
        public Negociation Demander()
        {
            if (ALivrer != null) return null;
            if (EnCours != null && EnCours.Fin == Negociation.Issue.EnCours) return EnCours;
            int n = Niveau;
            // les trois premières : une de chaque sorte, pour les voir toutes
            int b = tirages < 3 ? tirages : Random.Range(0, 3);
            tirages++;
            var betes = Au(betesDemandees, n);
            var m = Au(marge, n);
            var demande = new Negociation.Offre
            {
                prix = Au(offreDeDepart, n) + Random.Range(0, hasardOffre / 50 + 1) * 50,
                nombre = Random.Range(betes.x, betes.y + 1),
                delai = Mathf.Min(1, regles.delais.Length - 1),
            };
            EnCours = new Negociation(regles, (Negociation.Besoin)b, demande, Mathf.RoundToInt(Random.Range(m.x, m.y + 1) / 10f) * 10, n >= 2, Accroches[b][Random.Range(0, Accroches[b].Length)]);
            DevaitLivrer = false;
            DemandeFaite?.Invoke(this);
            Noter($"NOUVELLE DEMANDE ({NomsNiveaux[n]}) : {EnCours.Resume} ; prêtes : {Pretes(0)} / {Pretes(1)} / {Pretes(2)}");
            return EnCours;
        }

        public void Proposer(Negociation.Offre o)
        {
            if (EnCours == null || EnCours.Fin != Negociation.Issue.EnCours) return;
            EnCours.Proposer(o);
            Noter($"le joueur propose {o.nombre} bêtes à {o.prix} $, sous {Jours(o.delai)} j → « {EnCours.Parole} » (patience {EnCours.Patience})");
            Regler();
        }

        public void AccepterSonOffre()
        {
            if (EnCours == null || EnCours.Fin != Negociation.Issue.EnCours) return;
            EnCours.AccepterSonOffre();
            Noter("le joueur accepte son offre");
            Regler();
        }

        // La négociation vient de finir : la fidélité, et la vente à livrer.
        void Regler()
        {
            var n = EnCours;
            if (n.Fin == Negociation.Issue.EnCours) return;
            DernierGain = n.Fin != Negociation.Issue.Accord ? -perteRatee
                : n.ASonPrix && n.Refus == 0 ? 0f   // pris tel quel : il n'a pas négocié
                : n.Patience >= regles.patience && !n.ASonPrix ? gainParfait : gainEntame;
            if (DernierGain != 0f) Changer(DernierGain, n.Fin == Negociation.Issue.Accord ? "bonne négociation" : "négociation ratée");
            if (n.Fin == Negociation.Issue.Non) return;
            ALivrer = new Vente { offre = n.Conclu, gain = Mathf.Max(0f, DernierGain), fin = Time.time + Jours(n.Conclu.delai) * secondesParJour };
            Noter($"MARCHÉ CONCLU : {n.Conclu.nombre} bêtes à {n.Conclu.prix} $ ({n.Conclu.Total} $), à livrer en {ALivrer.fin - Time.time:0} s");
            VenteConclue?.Invoke(this);
        }

        // ───── Livrer ─────

        public float SecondesRestantes => ALivrer != null ? Mathf.Max(0f, ALivrer.fin - Time.time) : 0f;

        // Une bête entre chez lui : il la paye.
        public void LivrerUne()
        {
            if (ALivrer == null || ALivrer.Reste <= 0) return;
            ALivrer.livrees++;
            Argent.Ajouter(ALivrer.offre.prix);
            MenuBoucher.JouerSonVente();
            Noter($"une bête livrée ({ALivrer.livrees}/{ALivrer.offre.nombre}), payée {ALivrer.offre.prix} $ : le joueur a {Argent.Solde} $");
            if (ALivrer.Reste > 0) return;
            Noter($"LIVRAISON FINIE, {SecondesRestantes:0} s avant la fin");
            VenteLivree?.Invoke(this);
            ALivrer = null;
        }

        void Update()
        {
            if (ALivrer == null || Time.time < ALivrer.fin) return;
            Noter($"EN RETARD : {ALivrer.livrees}/{ALivrer.offre.nombre} livrées ; les autres restent au joueur, pas payées");
            Changer(-ALivrer.gain - perteRetard, "livraison en retard");
            DevaitLivrer = true;
            VenteEnRetard?.Invoke(this);
            ALivrer = null;
        }

        // ───── L'essai (fenêtre de debug) ─────

        public void EssaiNiveau(int niveau)
        {
            float bas = 0f;
            for (int i = 0; i < niveau && i < pourPasser.Length; i++) bas += pourPasser[i];
            Points = bas;
            if (EnCours != null && EnCours.Fin == Negociation.Issue.EnCours) EnCours = null;
            Noter($"essai : niveau « {NomsNiveaux[Niveau]} »");
        }

        public void EssaiFinirLeDelai() { if (ALivrer != null) ALivrer.fin = Time.time; }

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
                    journal.WriteLine($"Négocier avec un commerçant — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                }
                journal.WriteLine($"[{Time.time:0.0} s] {quoi}");
            }
            catch (System.Exception ex) { Debug.LogWarning($"Ranch : négociation : journal impossible ({ex.Message})."); }
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier()
        {
            journal?.Dispose();
            journal = null;
            Troupeau = null;
            DemandeFaite = VenteConclue = VenteLivree = VenteEnRetard = null;
        }
    }
}
