using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ranch
{
    // UN COMMERÇANT QUI NÉGOCIE (2026-12-16, Benjamin : « il passe à pas du tout fidèle, il s'en fiche, à fidèle » ; Docs/NegociationBoucherie.md).
    // Sur le prefab du PNJ : ses chiffres (inspecteur), sa FIDÉLITÉ, la négociation en cours et la vente à livrer.
    //  - Fidélité : on compte les bonnes négociations (2, puis 4, puis 6 de plus). Patience intacte 1, entamée ½, sans négocier 0, ratée −1.
    //  - Les bêtes sont LES VRAIES (Bovin au joueur) : prête = adulte, ou qui le sera dans le délai (elle grandit dans son pâturage).
    //  - Accord : le joueur amène ses bêtes (au van, au licol) dans l'ENCLOS DE VENTE du commerçant (EnclosVente, le plus proche de lui), qui les
    //    COMPTE (« Livrer 1/4 bêtes ») ; elles restent au joueur. Le compte y est : il va LUI PARLER, marché conclu, TOUT est payé d'un coup
    //    (2026-12-16, Benjamin : « il touche l'argent une fois qu'il a réussi la mission »). Le compte n'y est pas à la fin du délai : rien
    //    n'est payé, les bêtes restent au joueur, la fidélité gagnée est reprise, et encore un peu moins.
    //    (2026-12-21) Client du grand abattoir (AbattoirCentral), il n'a plus d'enclos : on livre là-bas, puis on revient se faire payer par lui.
    //  - SON POIDS MINIMUM (2026-12-17, Benjamin) : une bête plus légère n'est pas comptée et reste au joueur. Fidèle, il propose EN PLUS, au choix du
    //    joueur dans le dialogue, une GROSSE COMMANDE : des bêtes plus lourdes, mieux payées.
    //  - Fermer l'écran ne remet rien à zéro : la même demande et la même patience l'attendent.
    // Sauvé : SauvegardeNegociation (2026-12-22). Journal : Logs/Tests/negociation_boucherie.txt.
    public partial class NegociationCommercant : MonoBehaviour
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
        [SerializeField] int[] offreDeDepart = { 1200, 1250, 1300, 1350 };
        [Tooltip("Son offre peut monter au hasard jusqu'à autant de plus ($, par pas de 50).")]
        [Min(0)] [SerializeField] int hasardOffre = 100;
        [Tooltip("Les bêtes qu'il demande (de X à Y).")]
        [SerializeField] Vector2Int[] betesDemandees = { new Vector2Int(3, 4), new Vector2Int(4, 5), new Vector2Int(5, 6), new Vector2Int(6, 7) };
        [Tooltip("Ce qu'il accepte au-dessus de son offre sans rien en échange ($ par bête, de X à Y), quand il est pressé ou veut plus de bêtes.")]
        [SerializeField] Vector2Int[] plusSansEchange = { Vector2Int.zero, Vector2Int.zero, new Vector2Int(60, 100), new Vector2Int(150, 250) };
        [Tooltip("Sa façon de négocier, par niveau : ses essais, ce qu'il dit quand il refuse, ce qu'il paye au plus en plus.")]
        [SerializeField] Negociation.Humeur[] humeurs =
        {
            new Negociation.Humeur { essais = 2, premierRefusGratuit = false, franchise = Negociation.Franchise.Ferme, plusMax = 50 },
            new Negociation.Humeur { essais = 2, premierRefusGratuit = false, franchise = Negociation.Franchise.DitCeQuiLeGene, plusMax = 100 },
            new Negociation.Humeur { essais = 3, premierRefusGratuit = true, franchise = Negociation.Franchise.DitTout, plusMax = 200 },
            new Negociation.Humeur { essais = 3, premierRefusGratuit = true, franchise = Negociation.Franchise.DitTout, plusMax = 400 },
        };
        [SerializeField] Negociation.Reglages regles = new Negociation.Reglages();

        [Header("Le poids de ses bêtes (kg)")]
        [Tooltip("Il ne prend pas une bête plus légère, à chaque livraison.")]
        [Min(0f)] [SerializeField] float poidsMin = 500f;

        [Header("Sa grosse commande (seulement une fois fidèle)")]
        [Tooltip("Le poids minimum (kg) de chaque bête : au-dessus de 600, seul un taureau y arrive.")]
        [Min(0f)] [SerializeField] float poidsGrosse = 620f;
        [Tooltip("Son offre de départ ($ par bête), au plus bas ; le même hasard en plus que ses autres offres.")]
        [Min(0)] [SerializeField] int offreGrosse = 2000;
        [Tooltip("Les bêtes qu'il demande (de X à Y).")]
        [SerializeField] Vector2Int betesGrosse = new Vector2Int(2, 3);

        [Header("Le temps")]
        [Tooltip("L'heure limite de ses livraisons, à l'horloge du jeu : « demain » = demain avant cette heure.")]
        [Range(6f, 24f)] [SerializeField] float heureLimite = 18f;

        [Header("La livraison")]
        [Tooltip("Où l'on livre, dans l'objectif à l'écran (« Livrer 1/3 bêtes à la boucherie »).")]
        [SerializeField] string livrerA = "à la boucherie";
        [Tooltip("Comment l'objectif le désigne (« Retourner voir le gérant du supermarché »). Vide : son nom.")]
        [SerializeField] string designation = "";

        [Header("Ce qu'il dit en arrivant (une phrase au hasard : elle laisse deviner ce qui compte pour lui)")]
        [Tooltip("Il veut être livré vite.")]
        [SerializeField] string[] accrochesPresse = { "Ma vitrine est vide.", "Je n'ai plus rien à vendre." };
        [Tooltip("Il veut plus de bêtes.")]
        [SerializeField] string[] accrochesNombre = { "J'ai un gros banquet ce week-end.", "Tout le monde me demande des steaks." };
        [Tooltip("Il ne regarde que le prix.")]
        [SerializeField] string[] accrochesPrix = { "Les Hill viennent de baisser leurs prix.", "Le mois est dur, je compte chaque dollar." };
        [Header("Son besoin : sa vitrine (VitrineBoucherie, 2026-12-18)")]
        [Tooltip("Son maximum monte d'autant ($ par bête) par cran de vitrine vide (à moitié : 1 cran, vide : 2).")]
        [Min(0)] [SerializeField] int plusParCranVide = 100;

        string Accroche(Negociation.Besoin b)
        {
            var liste = b == Negociation.Besoin.Delai ? accrochesPresse : b == Negociation.Besoin.Nombre ? accrochesNombre : accrochesPrix;
            return liste.Length > 0 ? liste[Random.Range(0, liste.Length)] : "";
        }

        [System.Serializable]
        public class Vente
        {
            public Negociation.Offre offre;
            public float poidsMin;
            public float echeance, gain;   // echeance : heure absolue du jeu (jour × 24 + heure)
            public bool duContrat;         // une livraison du contrat (ContratCommercant)
            public bool recue;             // l'abattoir a pris les bêtes (AbattoirCentral)
            public int plancher;           // ce qu'il paye au moins ($), même si tout est abîmé
            public float abime;            // ce que le transport a perdu (%, en moyenne sur les bêtes livrées)
            public int mise;               // l'argent du joueur posé sur le comptoir (ProblemeMise) : loupé, c'est lui qu'il perd, pas la fidélité

            // Veut-il une vache, un taureau ? Et le poids qu'il demande pour une bête de ce sexe.
            public bool VeutSexe(Bovin b) => !offre.sexes || (b.SexeBete == Bovin.Sexe.Taureau ? offre.taureaux : offre.Vaches) > 0;
            public float PoidsPour(Bovin b) => !offre.sexes ? poidsMin : b.SexeBete == Bovin.Sexe.Taureau ? offre.poidsTaureau : offre.poids;
            public bool Veut(Bovin b) => VeutSexe(b) && b.Poids >= PoidsPour(b);
        }

        public static event System.Action<NegociationCommercant> DemandeFaite, VenteConclue, VenteLivree, VenteEnRetard;

        public Negociation EnCours { get; private set; }    // la dernière ouverte
        readonly Negociation[] demandes = new Negociation[3];   // l'habituelle, la grosse, le contrat : chacune garde sa patience
        public Vente ALivrer { get; private set; }
        public float Points { get; private set; }
        public float DernierGain { get; private set; }      // ce que la dernière négociation a fait à la fidélité
        public bool DevaitLivrer { get; private set; }      // la dernière livraison a été ratée (il le dit, jusqu'à la négociation suivante)
        public Negociation.Reglages Regles => regles;
        public int Jours(int delai) => regles.delais[Mathf.Clamp(delai, 0, regles.delais.Length - 1)];

        public float PoidsMin => poidsMin;
        public float PoidsGrosse => poidsGrosse;
        // Le poids minimum dont on parle : la vente à livrer, sinon la négociation ouverte, sinon son habituel.
        public float PoidsDemande => ALivrer != null ? ALivrer.poidsMin : EnCours != null && EnCours.Fin == Negociation.Issue.EnCours ? EnCours.PoidsMin : poidsMin;

        // Les bêtes du joueur qui seront adultes et assez lourdes dans ce délai, bien nourries (celles d'aujourd'hui comprises).
        public int Pretes(int delai, float poids = 0f)
        {
            float minutes = MinutesPour(delai), lourde = poids > 0f ? poids : PoidsDemande;
            int n = 0;
            foreach (var b in Bovin.Toutes) if (AuJoueur(b) && b.MinutesAvantAdulte <= minutes && b.PoidsPrevu(minutes) >= lourde) n++;
            return Mathf.Max(0, n - PromisesAilleurs(lourde));
        }

        // Celles qu'il prendrait tout de suite : adultes et déjà assez lourdes (2026-12-17, Benjamin : « il dit 1 / 3 »).
        public int PretesMaintenant
        {
            get
            {
                float lourde = PoidsDemande;
                int n = 0;
                foreach (var b in Bovin.Toutes) if (AuJoueur(b) && b.EstAdulte && b.Poids >= lourde) n++;
                return Mathf.Max(0, n - PromisesAilleurs(lourde));
            }
        }

        // Ses vaches, ou ses taureaux, adultes et assez lourds dans tant de minutes (0 : maintenant).
        public int PretesDe(Bovin.Sexe sexe, float minutes, float poids)
        {
            int n = 0;
            foreach (var b in Bovin.Toutes)
                if (AuJoueur(b) && b.SexeBete == sexe && (minutes <= 0f ? b.EstAdulte && b.Poids >= poids : b.MinutesAvantAdulte <= minutes && b.PoidsPrevu(minutes) >= poids)) n++;
            return Mathf.Max(0, n - (sexe == Bovin.Sexe.Vache ? PromisesAilleurs(poids) : 0));
        }

        // Toutes ses bêtes, les jeunes et les légères comprises, sans celles promises à un autre (la taille d'une commande en gros).
        public int Troupeau
        {
            get
            {
                int n = 0;
                foreach (var b in Bovin.Toutes) if (AuJoueur(b)) n++;
                foreach (var autre in tous) if (autre && autre != this && autre.ALivrer != null && !autre.ALivrer.recue) n -= autre.ALivrer.offre.nombre;
                return Mathf.Max(0, n);
            }
        }

        CommandesCommercant commandes;
        public CommandesCommercant Commandes => commandes ? commandes : commandes = GetComponent<CommandesCommercant>();

        static readonly List<NegociationCommercant> tous = new List<NegociationCommercant>();
        public static IReadOnlyList<NegociationCommercant> Tous => tous;
        public bool Fidele => Niveau >= NomsNiveaux.Length - 1;
        void OnEnable()
        {
            tous.Add(this);
            RepereMauvaiseBete.Preparer();
        }
        void OnDisable() => tous.Remove(this);

        // CETTE BÊTE EST-ELLE DEMANDÉE ? (2026-12-21) Faux : personne n'attend de bête. « bonne » : quelqu'un la prendrait (adulte, assez lourde) ;
        // sinon « voulu » : le poids du moins difficile, et son enclos.
        public static bool Convient(Bovin b, out bool bonne, out int voulu, out EnclosVente enclos)
        {
            bonne = false;
            voulu = int.MaxValue;
            enclos = null;
            bool demande = false;   // (« voulu » à 0 : personne ne veut d'une vache, ou d'un taureau, en ce moment)
            foreach (var c in tous)
            {
                if (!c) continue;
                float poids;
                if (c.ALivrer != null && !c.ALivrer.recue)
                {
                    if (!c.ALivrer.VeutSexe(b))
                    {
                        demande = true;
                        if (!enclos) enclos = c.Enclos;
                        continue;
                    }
                    poids = c.ALivrer.PoidsPour(b);
                }
                else if (c.Probleme is ProblemeBetesMaigres p && p.Accepte && !p.Regle && !p.Remise) poids = p.PoidsMin;
                else continue;
                demande = true;
                if (b.EstAdulte && b.Poids >= poids) bonne = true;
                if (poids >= voulu) continue;
                voulu = Mathf.CeilToInt(poids);
                enclos = c.Enclos;
            }
            if (voulu == int.MaxValue) voulu = 0;
            return demande;
        }

        // Celles déjà promises à un autre commerçant (2026-12-17, plusieurs commerces) : on ne les promet pas deux fois. Un acheteur moins
        // difficile sur le poids reçoit d'abord des bêtes trop légères pour celui-ci.
        int PromisesAilleurs(float lourde)
        {
            int total = 0;
            foreach (var autre in tous)
            {
                if (!autre || autre == this || autre.ALivrer == null) continue;
                int legeres = 0;
                foreach (var b in Bovin.Toutes) if (AuJoueur(b) && b.EstAdulte && b.Poids >= autre.ALivrer.poidsMin && b.Poids < lourde) legeres++;
                total += Mathf.Max(0, autre.ALivrer.offre.nombre - legeres);
            }
            return total;
        }

        // L'échéance d'une livraison promise maintenant (heure absolue du jeu), et les minutes réelles à jouer d'ici là.
        float Echeance(int delai) => (Temps.JourActuel + Jours(delai)) * 24f + heureLimite;
        public float MinutesPour(int delai) => Temps.MinutesJusqua(Echeance(delai));

        // « 18:00 », « demain 18:00 », « jeudi 18:00 », « lundi prochain 18:00 » (après « avant »).
        public string Quand(int delai) => Quand(Echeance(delai));

        static string Quand(float echeance)
        {
            int jour = Mathf.FloorToInt(echeance / 24f), dans = jour - Temps.JourActuel;
            string heure = Temps.FormatHeure(echeance % 24f);
            if (dans <= 0) return heure;
            string nom = Temps.NomDuJour(jour);
            return $"{Langue.T(dans == 1 ? "demain" : dans < 7 ? nom : nom + " prochain")} {heure}";
        }

        static bool AuJoueur(Bovin b) => b && b.AuJoueur && !b.Sauvage;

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

        // Il vient recevoir ses livraisons à l'enclos (2026-12-17).
        public ReceptionCommercant Reception { get; private set; }
        void Awake()
        {
            Reception = GetComponent<ReceptionCommercant>();
            if (!Reception) Reception = gameObject.AddComponent<ReceptionCommercant>();
        }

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

        // Au moins ce niveau (une promesse tenue : ProblemeMise) ; jamais moins qu'avant.
        public void Atteindre(int niveau, string pourquoi)
        {
            float seuil = 0f;
            for (int i = 0; i < niveau && i < pourPasser.Length; i++) seuil += pourPasser[i];
            if (seuil > Points) Changer(seuil - Points, pourquoi);
        }

        static T Au<T>(T[] liste, int i) => liste[Mathf.Clamp(i, 0, liste.Length - 1)];

        // ───── Négocier ─────

        // Son problème, la porte d'entrée : pas réglé, il ne négocie pas (pas de problème : il négocie tout de suite).
        ProblemeCommercant probleme;
        public ProblemeCommercant Probleme => probleme ? probleme : probleme = GetComponent<ProblemeCommercant>();

        public bool PeutNegocier => ALivrer == null && Contrat == null && (!Probleme || Probleme.Regle);

        // Sa grosse commande : seulement fidèle.
        public bool PeutGrosse => PeutNegocier && Niveau >= pourPasser.Length;

        // Sa demande, l'habituelle ou la grosse (la même tant qu'elle n'est pas réglée).
        public Negociation Demander(bool grosse = false)
        {
            if (ALivrer != null || (grosse && !PeutGrosse)) return null;
            if (!grosse && PeutContrat) return DemanderContrat();   // fidèle : la dernière négociation
            int sorte = grosse ? 1 : 0;
            if (demandes[sorte] != null && demandes[sorte].Fin == Negociation.Issue.EnCours) return EnCours = demandes[sorte];
            int n = Niveau;
            // ce qui compte pour lui : son problème, s'il en a un qui le dit (2026-12-18) ; sinon au hasard, les trois premières une de chaque sorte
            int b = tirages < 3 ? tirages : Random.Range(0, 3);
            tirages++;
            if (!grosse) return Marchander(n, demandes[0]);
            var betes = grosse ? betesGrosse : Au(betesDemandees, n);
            var h = Au(humeurs, n);
            // (il ne regarde que le prix : rien à lui donner en échange, il monte de la moitié à tout son maximum)
            var m = (Negociation.Besoin)b == Negociation.Besoin.Prix ? new Vector2Int((h.plusMax + 1) / 2, h.plusMax) : Au(plusSansEchange, n);
            var demande = new Negociation.Offre
            {
                prix = (grosse ? offreGrosse : Au(offreDeDepart, n)) + Random.Range(0, hasardOffre / 50 + 1) * 50,
                nombre = Random.Range(betes.x, betes.y + 1),
                delai = Mathf.Min(1, regles.delais.Length - 1),
                poids = Mathf.RoundToInt(grosse ? poidsGrosse : poidsMin),
            };
            EnCours = demandes[sorte] = new Negociation(regles, h, (Negociation.Besoin)b, demande, Mathf.RoundToInt(Random.Range(m.x, m.y + 1) / 10f) * 10, n >= 2, Accroche((Negociation.Besoin)b), grosse ? poidsGrosse : poidsMin, grosse);
            DevaitLivrer = false;
            DemandeFaite?.Invoke(this);
            Noter($"NOUVELLE DEMANDE ({NomsNiveaux[n]}) : {EnCours.Resume}");
            return EnCours;
        }

        // ───── Marchander (2026-12-18) : son offre, son maximum caché ; son besoin vient de sa vitrine ─────
        int marchePasAvant;   // le joueur est parti, ou c'est fini pour aujourd'hui : rien avant ce jour

        VitrineBoucherie vitrine;
        public VitrineBoucherie Vitrine => vitrine ? vitrine : vitrine = VitrineBoucherie.De(this);

        Negociation Marchander(int n, Negociation ouverte)
        {
            if (ouverte != null && ouverte.Fin == Negociation.Issue.EnCours) return EnCours = ouverte;
            bool ratee = DevaitLivrer;
            if (Temps.JourActuel < marchePasAvant) return Negociation.Fermee("Pas aujourd'hui. Repasse demain.");
            var v = Vitrine;
            if (v && v.PleineDesHill && !essaiCommande) return Negociation.Fermee("Les Hill m'ont livré. Je n'ai besoin de rien pour l'instant.");
            int urgence = v ? v.Urgence : 1;
            var h = Au(humeurs, n);
            var demande = new Negociation.Offre
            {
                prix = Au(offreDeDepart, n) + Random.Range(0, hasardOffre / 50 + 1) * 50,
                nombre = Random.Range(Au(betesDemandees, n).x, Au(betesDemandees, n).y + 1),
                delai = Mathf.Min(1, regles.delais.Length - 1),
                poids = Mathf.RoundToInt(poidsMin),
            };
            // (2026-12-21) ses commandes à lui : des vaches, des taureaux, leur poids, selon le troupeau du joueur (CommandesCommercant)
            string sienne = null, parole = null;
            int manque = 0;
            essaiCommande = false;
            if (Commandes) demande = Commandes.Choisir(this, demande.prix, Au(betesDemandees, n).y, urgence, ratee, out sienne, out manque);
            // ce qu'il dit en premier vient de sa vitrine : vide, il est pressé
            string accroche = urgence >= 2 ? "Ma vitrine est vide." : urgence == 1 ? "Il me reste de quoi tenir un jour ou deux." : "Je n'ai pas besoin de grand-chose.";
            float mini = poidsMin;
            if (demande.sexes)
            {
                if (!string.IsNullOrEmpty(sienne) && urgence < 2) accroche = sienne;
                parole = CommandesCommercant.Parole(demande, accroche);
                mini = demande.Vaches > 0 ? demande.poids : demande.poidsTaureau;
            }
            else if (Commandes) { accroche = sienne; mini = demande.poids; }
            int betesMin = Commandes ? Commandes.Minimum : 0;
            EnCours = demandes[0] = new Negociation(regles, h, Negociation.Besoin.Prix, demande, 0, n >= 2, accroche, mini, false, false,
                demande.prix + h.plusMax + urgence * plusParCranVide, urgence >= 2, parole, betesMin);
            if (demande.sexes) Noter($"commande « {Commandes.Derniere.nom} », {Commandes.DerniereSorte} : prêtes maintenant {PretesDe(Bovin.Sexe.Vache, 0f, demande.poids)} vaches et {PretesDe(Bovin.Sexe.Taureau, 0f, demande.poidsTaureau)} taureaux, "
                + $"à la livraison {PretesDe(Bovin.Sexe.Vache, MinutesPour(demande.delai), demande.poids)} et {PretesDe(Bovin.Sexe.Taureau, MinutesPour(demande.delai), demande.poidsTaureau)}{(manque > 0 ? $", il en manquera {manque}" : "")}");
            else if (Commandes) Noter($"commande « {Commandes.Derniere.nom} » : {demande.nombre} bêtes ({betesMin} au moins) pour un troupeau de {Troupeau}, prêtes à la livraison {Pretes(demande.delai, mini)}");
            DevaitLivrer = false;
            DemandeFaite?.Invoke(this);
            Noter($"NOUVELLE DEMANDE ({NomsNiveaux[n]}, vitrine {(v ? v.Stock + "/" + v.Capacite : "?")}, urgence {urgence}) : {EnCours.Resume}");
            return EnCours;
        }

        public void DemanderPlus(Negociation.Offre o)
        {
            if (EnCours == null || EnCours.Fin != Negociation.Issue.EnCours) return;
            EnCours.DemanderPlus(o);
            Noter($"le joueur demande {o.nombre} bêtes ({o.taureaux} taureaux) avant {Quand(o.delai)} à {o.prix} $ → « {EnCours.Parole} » (son prix {EnCours.SonPrix} $, son maximum à ces conditions {EnCours.MaxPour(o.nombre, o.delai)} $, agacement {EnCours.Agacement}/{EnCours.AgacementMax})");
            Regler();
        }

        public void Partir()
        {
            if (EnCours == null || EnCours.Fin != Negociation.Issue.EnCours) return;
            EnCours.Partir();
            Noter($"le joueur se lève pour partir → « {EnCours.Parole} »");
            Regler();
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
            if (n.Contrat) { ReglerContrat(n); return; }
            if (n.Marchandage)
            {
                // parti : rien de perdu, il en reparle demain ; « va voir ailleurs » : la fidélité baisse ; un accord mieux payé que son offre : elle monte
                DernierGain = n.Fin == Negociation.Issue.Parti ? 0f : n.Fin == Negociation.Issue.Non ? -perteRatee
                    : n.Conclu.prix <= n.Demande.prix ? 0f : n.Agacement == 0 ? gainParfait : gainEntame;
                if (n.Fin != Negociation.Issue.Accord) { marchePasAvant = Temps.JourActuel + 1; demandes[0] = null; }
            }
            else DernierGain = n.Fin != Negociation.Issue.Accord ? -perteRatee
                : n.ASonPrix && n.Refus == 0 ? 0f   // pris tel quel : il n'a pas négocié
                : n.Patience >= n.PatienceMax && !n.ASonPrix ? gainParfait : gainEntame;
            if (DernierGain != 0f) Changer(DernierGain, n.Fin == Negociation.Issue.Accord ? "bonne négociation" : "négociation ratée");
            if (n.Fin != Negociation.Issue.Accord && n.Fin != Negociation.Issue.PrixDeDepart) return;
            ALivrer = new Vente { offre = n.Conclu, poidsMin = Mathf.Max(n.PoidsMin, n.Conclu.poids) /* le poids promis */, gain = Mathf.Max(0f, DernierGain), echeance = Echeance(n.Conclu.delai) };
            Noter($"ACCORD : {(n.Conclu.sexes ? CommandesCommercant.Betes(n.Conclu, true) : $"{n.Conclu.nombre} bêtes d'au moins {ALivrer.poidsMin:0} kg")} à {n.Conclu.prix} $ ({n.Conclu.Total} $), à livrer avant {Quand(ALivrer.echeance)} ({MinutesRestantes:0.0} min à jouer ; il est {Temps.FormatHeure(Temps.Maintenant % 24f)})");
            VenteConclue?.Invoke(this);
        }

        // Son prix de base, sans négocier.
        public int PrixHabituel => Au(offreDeDepart, Niveau);

        // Une vente promise sans négocier (son problème : ProblemeNombreImpose), au 2e délai (3 jours).
        public void Promettre(int nombre, int prix, int mise = 0)
        {
            if (ALivrer != null) return;
            int delai = Mathf.Min(1, regles.delais.Length - 1);
            ALivrer = new Vente { offre = new Negociation.Offre { prix = prix, nombre = nombre, delai = delai, poids = Mathf.RoundToInt(poidsMin) }, poidsMin = poidsMin, echeance = Echeance(delai), mise = mise };
            DevaitLivrer = false;
            Noter($"PROMIS sans négocier : {nombre} bêtes d'au moins {poidsMin:0} kg à {prix} $ ({ALivrer.offre.Total} $), avant {Quand(ALivrer.echeance)}");
            VenteConclue?.Invoke(this);
        }

        // ───── Livrer ─────

        // Les minutes réelles à jouer avant l'échéance (debug, journal), et l'échéance en clair.
        public float MinutesRestantes => ALivrer != null ? Temps.MinutesJusqua(ALivrer.echeance) : 0f;
        public string AvantQuand => ALivrer != null ? Quand(ALivrer.echeance) : "";

        EnclosVente enclos;
        // (2026-12-21) Le grand abattoir reçoit ses bêtes : c'est là qu'on les livre ; null : dans son propre enclos.
        public AbattoirCentral Abattoir => AbattoirCentral.Pour(this);
        public EnclosVente Enclos
        {
            get
            {
                var abattoir = Abattoir;
                if (abattoir) return abattoir.Enclos;
                return enclos ? enclos : enclos = EnclosVente.Pres(transform.position);
            }
        }

        // Combien de bêtes son enclos peut garder (on n'en promet pas plus).
        public int PlacesEnclos => Enclos ? Enclos.Capacite : int.MaxValue;

        // Les bêtes du joueur dans son enclos (adultes, lâchées : pas celle qui le suit ou qui y va, ni celles du van) ; à l'abattoir, seulement les siennes (Bovin.Pour).
        public List<Bovin> BetesApportees()
        {
            var liste = new List<Bovin>();
            if (Enclos)
                foreach (var b in Bovin.Toutes)
                    if (AuJoueur(b) && b.EstAdulte && !b.AvecLeJoueur && (!Abattoir || b.Pour == this) && Enclos.Contient(b.transform.position)) liste.Add(b);
            return liste;
        }

        // Celles qui sont assez lourdes pour la vente en cours, les plus légères d'abord (il ne prend pas la plus lourde pour rien).
        List<Bovin> BetesQuiConviennent()
        {
            var liste = BetesApportees();
            liste.RemoveAll(b => !ALivrer.Veut(b));
            liste.Sort((a, b) => a.Poids.CompareTo(b.Poids));
            // tant de vaches, tant de taureaux : une vache de trop ne remplace pas un taureau
            if (ALivrer.offre.sexes)
            {
                int v = ALivrer.offre.Vaches, t = ALivrer.offre.taureaux;
                liste.RemoveAll(b => b.SexeBete == Bovin.Sexe.Taureau ? t-- <= 0 : v-- <= 0);
            }
            return liste;
        }

        // Ce que l'enclos compte pour la vente en cours (pas plus que prévu).
        public int Comptees { get; private set; }
        public int TaureauxComptes { get; private set; }
        public int Reste => ALivrer != null ? Mathf.Max(0, ALivrer.offre.nombre - Comptees) : 0;
        bool Complet => ALivrer != null && Comptees >= ALivrer.offre.nombre;
        // On peut aller se faire payer : le compte y est, et l'abattoir les a prises (s'il les reçoit pour lui).
        public bool CompteBon => Complet && (ALivrer.recue || !Abattoir);

        // L'abattoir prend les bêtes promises, les plus légères d'abord ; la vente ne regarde plus l'enclos. Null : il en manque (elle vient de sortir).
        public bool PourLAbattoir => ALivrer != null && !ALivrer.recue && Complet;
        public List<Bovin> RemettreALAbattoir()
        {
            var betes = BetesQuiConviennent();
            int n = ALivrer.offre.nombre;
            if (betes.Count < n) return null;
            betes.RemoveRange(n, betes.Count - n);
            Comptees = n;
            TaureauxComptes = betes.FindAll(b => b.SexeBete == Bovin.Sexe.Taureau).Count;
            ALivrer.recue = true;
            ALivrer.abime = Abime(betes, n);
            ALivrer.plancher = Plancher(betes, n);
            foreach (var b in betes) b.Pour = null;   // (prises : elles ne comptent plus dans la vente suivante)
            return betes;
        }

        int tropLegeres;

        // LES BÊTES QU'IL A PRISES pour cette livraison (2026-12-21, Benjamin : « que dans la mission, on voie sur combien de bêtes le joueur a pris ») : dans la
        // remorque, sur la rampe ou en route vers l'enclos, et celles déjà dedans ; seulement celles qu'il a commandées.
        public int Prises { get; private set; }
        public int TaureauxPris { get; private set; }
        void CompterLesPrises()
        {
            int vaches = 0, taureaux = 0;
            foreach (var b in Bovin.Toutes)
            {
                if (!AuJoueur(b) || !b.EstAdulte || !ALivrer.Veut(b) || (b.Pour && b.Pour != this)) continue;
                if (!b.Transportee && !b.DansLeCheminDuVan && !b.VaDansEnclos && (b.AvecLeJoueur || !Enclos || !Enclos.Contient(b.transform.position))) continue;
                if (ALivrer.offre.sexes && b.SexeBete == Bovin.Sexe.Taureau) taureaux++; else vaches++;
            }
            TaureauxPris = Mathf.Min(taureaux, ALivrer.offre.taureaux);
            Prises = TaureauxPris + Mathf.Min(vaches, ALivrer.offre.Vaches);
        }

        void Compter()
        {
            if (ALivrer.recue) return;
            CompterLesPrises();
            var prises = BetesQuiConviennent();
            int bonnes = prises.Count, legeres = BetesApportees().FindAll(b => !ALivrer.Veut(b)).Count, n = Mathf.Min(bonnes, ALivrer.offre.nombre);
            TaureauxComptes = ALivrer.offre.sexes ? prises.FindAll(b => b.SexeBete == Bovin.Sexe.Taureau).Count : 0;
            if (legeres != tropLegeres)
            {
                tropLegeres = legeres;
                if (legeres > 0) Noter($"dans l'enclos : {legeres} bête(s) trop légère(s) ou pas demandée(s), pas comptée(s)");
            }
            if (n == Comptees) return;
            if (n > Comptees) SonsInterface.Sons.commun.clic.Jouer();   // (une de plus : le compte avance)
            Comptees = n;
            Noter($"dans l'enclos : {n}/{ALivrer.offre.nombre} ({MinutesRestantes:0.0} min à jouer avant la fin)");
        }

        static float Abime(List<Bovin> betes, int n)
        {
            float total = 0f;
            for (int i = 0; i < betes.Count && i < n; i++) total += betes[i].AbimeTransport;
            return total / Mathf.Max(1, Mathf.Min(n, betes.Count));
        }

        // LA PAIE SELON L'ÉTAT DU TRANSPORT (2026-12-28, Benjamin : « plus on met des dégâts, on gagne moins de sous à la vente » ; « le commerçant, quand il nous
        // donne les sous, il dit : désolé, mais là, les bêtes, elles ont pris un truc »). Ce qu'il vient de retirer ($), et sa phrase (null : rien à dire).
        public int DerniereRetenue { get; private set; }
        public string PhraseTransport { get; private set; }
        // JAMAIS À PERTE à cause du transport (2026-12-28, Benjamin : « il peut perdre des sous, mais il faut faire attention qu'il soit pas à perte ») : au moins le
        // prix d'achat des veaux, plus un petit gain.
        const int VeauInconnu = 500;
        int Plancher(List<Bovin> betes, int n)
        {
            int total = 0;
            for (int i = 0; i < betes.Count && i < n; i++) total += (betes[i].PrixAchatVeau > 0 ? betes[i].PrixAchatVeau : VeauInconnu) + regles.transportGainMini;
            return total;
        }

        int Retenir(int total, float abime, int plancher)
        {
            bool perd = 100f - abime < regles.transportSansPerte;
            DerniereRetenue = perd ? Mathf.RoundToInt(total * abime / 100f * regles.transportRetenue) : 0;
            DerniereRetenue = Mathf.Clamp(DerniereRetenue, 0, Mathf.Max(0, total - plancher));
            PhraseTransport = DerniereRetenue <= 0 ? null
                : Langue.T(abime < 40f ? $"Désolé, mais les bêtes ont pris des coups sur la route. Je te retire {Negociation.Dollars(DerniereRetenue)}."
                    : $"Désolé, mais regarde dans quel état elles arrivent. Je te retire {Negociation.Dollars(DerniereRetenue)}.");
            return total - DerniereRetenue;
        }

        // Marché conclu (dialogue) : il prend les bêtes et paye tout d'un coup.
        public void Conclure()
        {
            if (ALivrer == null) return;
            Compter();
            if (!CompteBon) return;
            var vente = ALivrer;
            // l'abattoir les a déjà ; sinon il les emmène lui-même dans son arrière-boutique (2026-12-20) ; sans arrière-boutique : elles s'en vont tout de suite
            var betes = vente.recue ? new List<Bovin>() : BetesQuiConviennent();
            for (int i = 0; i < betes.Count && i < vente.offre.nombre; i++)
                if (!Vitrine || !Vitrine.Emmenera(betes[i])) Destroy(betes[i].gameObject);
            if (!vente.recue) { vente.abime = Abime(betes, vente.offre.nombre); vente.plancher = Plancher(betes, vente.offre.nombre); }
            int paye = Retenir(vente.offre.Total, vente.abime, vente.plancher);
            RemiseArgent.Donner(transform, paye);   // de la main à la main
            Noter($"MARCHÉ CONCLU : {vente.offre.nombre} bêtes livrées (au moins {vente.poidsMin:0} kg), payées {paye} $ sur {vente.offre.Total} (transport à {100f - vente.abime:0} %) en liasses (le joueur avait {Argent.Solde} $)");
            Objectifs.Cocher(CleObjectif);
            Finir();
            if (vente.duContrat && Contrat != null) LivraisonFaite(vente);
            VenteLivree?.Invoke(this);
        }

        void Finir()
        {
            ALivrer = null;
            Comptees = TaureauxComptes = tropLegeres = Prises = TaureauxPris = 0;
            objectif = null;
        }

        float prochainCompte;

        void Update()
        {
            SuivreLeContrat();
            if (aRenegocier && (ALivrer != null || Contrat != null)) { aRenegocier = false; Objectifs.Cocher(CleRenegocier); }
            if (ALivrer == null) return;
            bool fini = Temps.Maintenant >= ALivrer.echeance;
            if (fini || Time.time >= prochainCompte)
            {
                prochainCompte = Time.time + 0.25f;
                Compter();
            }
            // le compte y est : plus d'heure limite, il attend que le joueur vienne
            if (!fini || Complet) { AfficherObjectif(); return; }
            Noter($"EN RETARD : {Comptees}/{ALivrer.offre.nombre} dans l'enclos ; rien n'est payé, les bêtes restent au joueur");
            // (Benjamin : « il a loupé le délai… la fidélité, elle diminue, il faut que ça soit clair »)
            Objectifs.Echouer(CleObjectif, ALivrer.mise > 0 ? $"Livraison ratée : {Nom} garde ta mise de {Negociation.Dollars(ALivrer.mise)}" : $"Livraison ratée : la fidélité de {Nom} baisse");
            if (ALivrer.mise == 0) Changer(-ALivrer.gain - perteRetard, "livraison en retard");
            DevaitLivrer = true;
            var ratee = ALivrer;
            bool duContrat = ratee.duContrat && Contrat != null;
            Finir();
            if (duContrat) LivraisonManquee(ratee);
            VenteEnRetard?.Invoke(this);
        }

        // PERDUE EN ROUTE (2026-12-29, Benjamin : « quand on meurt, il faudrait que la livraison, elle se finisse, on ne peut pas la recommencer ; il faudrait qu'on
        // renégocie avec le commerçant ») : la vente est annulée et un objectif dit de retourner négocier. LA FIDÉLITÉ NE BOUGE PAS (« si on meurt, la fidélité,
        // elle bouge pas ; la perte de bêtes est déjà suffisante ») ; un contrat continue, seule cette livraison est manquée. À qui étaient ces bêtes : celui
        // pour qui elles sont marquées ; sinon la vente la plus pressée qui en veut. Null : elles n'étaient promises à personne.
        public static NegociationCommercant PerdueEnRoute(List<Bovin> chargement)
        {
            NegociationCommercant qui = null;
            bool marquee = false;
            foreach (var c in tous)
            {
                if (!c || c.ALivrer == null || c.ALivrer.recue) continue;
                bool pourLui = chargement.Exists(b => b && b.Pour == c);
                if (!pourLui && !chargement.Exists(b => b && !b.Pour && c.ALivrer.Veut(b))) continue;
                if (qui && (marquee && !pourLui || marquee == pourLui && c.ALivrer.echeance >= qui.ALivrer.echeance)) continue;
                qui = c;
                marquee = pourLui;
            }
            if (!qui) return null;
            foreach (var b in chargement) if (b && b.Pour == qui) b.Pour = null;
            Noter($"PERDUE EN ROUTE : la vente avec {qui.Nom} est annulée");
            Objectifs.Retirer(qui.CleObjectif);
            if (qui.ALivrer.duContrat && qui.Contrat != null) qui.NoterLivraison(qui.ALivrer, false);
            qui.Finir();
            VenteEnRetard?.Invoke(qui);   // (ce qui dépendait de cette vente se termine aussi : la mise, le nombre imposé)
            if (qui.Contrat == null) { qui.aRenegocier = true; qui.AfficherRenegocier(); }
            return qui;
        }

        bool aRenegocier;   // (sauvé : SauvegardeNegociation)
        string CleRenegocier => "vente-negociee:refaire:" + name;
        void AfficherRenegocier()
        {
            Objectifs.Ajouter(CleRenegocier, $"Renégocier avec {Nom}");
            Objectifs.Placer(CleRenegocier, transform);
        }

        string CleObjectif => "vente-negociee:" + name;   // (un objectif par commerçant)
        string objectif;
        HorairesOuverture horaires;
        HorairesOuverture Horaires => horaires ? horaires : horaires = GetComponentInParent<HorairesOuverture>();

        // L'objectif à l'écran (le compte de l'enclos, l'heure limite) et son lieu sur la boussole : l'enclos, puis le commerçant.
        void AfficherObjectif()
        {
            bool bon = CompteBon;
            if (bon) Objectifs.Placer(CleObjectif, transform);   // (il vient au joueur : le lieu le suit)
            bool ouvert = !Horaires || Horaires.Ouvert;
            string cle = bon ? $"bon:{ouvert}" : $"{Prises}:{TaureauxPris}:{Comptees}:{Temps.JourActuel}";   // (le jour : « demain 18:00 » devient « 18:00 »)
            if (cle == objectif) return;
            // (2026-12-23, Benjamin : « il faut qu'il la valide et que le joueur comprenne qu'il a fait ») : la livraison se coche en vert, puis « Retourner voir… »
            if (bon && Abattoir && objectif != null && !objectif.StartsWith("bon:")) Objectifs.Cocher(CleObjectif);
            objectif = cle;
            if (bon) Objectifs.Ajouter(CleObjectif, $"Retourner voir {(designation.Length > 0 ? designation : Nom)} : {Comptees}/{ALivrer.offre.nombre} bêtes livrées", ouvert ? "" : string.Format(Langue.T("fermé jusqu'à {0}"), Temps.FormatHeure(Horaires.Ouverture)));
            else Objectifs.Ajouter(CleObjectif, $"{Langue.T("Livrer")} {AAmener} {(Abattoir ? $"{Langue.T("pour")} {Langue.T(Appele)}" : Langue.T(livrerA))}",   // (2026-12-23, Benjamin : « on sait pas du tout à qui ça appartient » ; le lieu : la boussole, et le détail au téléphone)
                $"{(Abattoir ? Langue.T("à l'abattoir") + "   " : "")}{Negociation.Dollars(ALivrer.offre.Total)}   {(Comptees > 0 ? string.Format(Langue.T("{0}/{1} déjà livrées"), Comptees, ALivrer.offre.nombre) : PoidsVoulus)}", ALivrer.echeance);
            if (!bon && Enclos) Objectifs.Placer(CleObjectif, Enclos.transform.position);
        }

        // ───── L'essai (fenêtre de debug) ─────

        public void EssaiNiveau(int niveau)
        {
            OublierLeContrat();
            float bas = 0f;
            for (int i = 0; i < niveau && i < pourPasser.Length; i++) bas += pourPasser[i];
            Points = bas;
            if (Probleme) Probleme.EssaiRegler();
            EnCours = demandes[0] = demandes[1] = demandes[2] = null;
            marchePasAvant = 0;
            Noter($"essai : niveau « {NomsNiveaux[Niveau]} »");
        }

        // Une vente déjà promise, sans négocier (l'essai du déchargement).
        public void EssaiVente(int nombre, int prix)
        {
            EssaiNiveau(1);
            ALivrer = new Vente { offre = new Negociation.Offre { prix = prix, nombre = nombre, delai = Mathf.Min(1, regles.delais.Length - 1), poids = Mathf.RoundToInt(poidsMin) }, poidsMin = poidsMin };
            ALivrer.echeance = Echeance(ALivrer.offre.delai);
            Comptees = tropLegeres = 0;
            Noter($"essai : {nombre} bêtes d'au moins {poidsMin:0} kg promises à {Nom}, {ALivrer.offre.Total} $");
        }

        // Il refait une demande tout de suite : celle-ci (un numéro de CommandesCommercant ; −1 : au hasard, comme en jeu), même si les Hill l'ont livré.
        bool essaiCommande;
        public void EssaiCommande(int laquelle)
        {
            if (!Commandes) return;
            if (ALivrer != null) { Objectifs.Retirer(CleObjectif); Finir(); }
            EssaiNiveau(Mathf.Clamp(Niveau, 1, 2));   // (fidèle : c'est le contrat)
            Commandes.Forcee = laquelle;
            essaiCommande = true;
        }

        // La phrase reste courte (2026-12-22, Benjamin : « ça prend de la place ») : « 1/3 bêtes », « 1/2 vaches et 0/1 taureau » ; les poids sont dessous.
        string AAmener
        {
            get
            {
                var o = ALivrer.offre;
                if (!o.sexes) return $"{Prises}/{o.nombre} {Langue.T("bêtes")}";
                string v = $"{Prises - TaureauxPris}/{o.Vaches} {Langue.T(o.Vaches > 1 ? "vaches" : "vache")}", t = $"{TaureauxPris}/{o.taureaux} {Langue.T(o.taureaux > 1 ? "taureaux" : "taureau")}";
                return o.taureaux == 0 ? v : o.Vaches == 0 ? t : $"{v} {Langue.T("et")} {t}";
            }
        }

        // « min. 500 kg », « vache 500 kg, taureau 600 kg ».
        string PoidsVoulus
        {
            get
            {
                var o = ALivrer.offre;
                if (o.sexes && o.taureaux > 0 && o.Vaches > 0) return $"{Langue.T("vache")} {o.poids} kg, {Langue.T("taureau")} {o.poidsTaureau} kg";
                return string.Format(Langue.T("min. {0} kg"), (o.sexes && o.taureaux > 0 ? o.poidsTaureau : ALivrer.poidsMin).ToString("0"));
            }
        }

        public void EssaiSansVente() { if (ALivrer != null) { Objectifs.Retirer(CleObjectif); Finir(); } }
        public void EssaiFinirLeDelai() { if (ALivrer != null) ALivrer.echeance = Temps.Maintenant; }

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
                    // (la partie d'avant est gardée : un défaut raconté après coup se lit encore)
                    if (File.Exists("Logs/Tests/negociation_boucherie.txt")) File.Copy("Logs/Tests/negociation_boucherie.txt", "Logs/Tests/negociation_boucherie_avant.txt", true);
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
            DemandeFaite = VenteConclue = VenteLivree = VenteEnRetard = null;
        }
    }
}
