using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un employé du ranch (prefab Prefabs/Employes/Ouvrier) : un PNJ qu'on embauche en lui parlant ([E]). Embauché, il va
    // attendre ses ordres devant la maison du ranch. Tout se règle au PC, onglet Salariés (EcranPC, VueTachesPC) : ses TÂCHES (au plus
    // ReglagesRanch.tachesMaxEmploye, 2 ; 2026-11-21, à la place des rôles Soigneur / Ramasseur). Une tâche (TacheEmploye) :
    // quoi, où, l'objet, où il le prend.
    // Il travaille seul pendant ses horaires. L'embauche ne coûte rien ; son salaire (ReglagesRanch, section Employés) se paie
    // chaque jour au PC (bouton « Payer ») : tant qu'il n'est pas payé du jour, il ne travaille pas. Sans tâche, sans travail ou
    // hors service, il attend devant la maison. Il fait d'abord la plus urgente de ses tâches :
    //   - l'eau : un seau pris dans le rangement de la tâche, rempli à la source de la tâche, vidé dans l'abreuvoir ;
    //   - le foin : la brouette de la tâche, chargée à la fourche à la grange, vidée dans le râtelier, puis ramenée là où il
    //     l'a prise ;
    //   - les graines : un sac pris dans le rangement de la tâche, versé dans la mangeoire (vide, le sac disparaît) ;
    //   - les œufs : un panier pris dans le rangement de la tâche (le coffre du poulailler d'office), les œufs des nids, et le
    //     panier rangé quand il est plein (ou qu'il n'y a plus d'œufs, ou en fin de journée).
    // Avant de passer à une autre tâche, il range l'objet qu'il tient s'il ne sert pas à la suivante.
    // Il passe par la barrière des enclos (il l'ouvre et la referme derrière lui) et marche en ligne droite d'une étape à
    // l'autre.
    public partial class Employe : MonoBehaviour, IInteractif
    {
        [SerializeField] ReglagesRanch reglages;
        [SerializeField] string nom = "Marcel";
        [Tooltip("Où il porte son seau : à hauteur de main, sur le côté (le seau est accroché par son fond).")]
        [SerializeField] Transform main;
        [Tooltip("Son visage (photo de sa tête) : montré au PC, au-dessus des zones dont il s'occupe.")]
        [SerializeField] Sprite visage;

        static readonly List<Employe> tous = new List<Employe>();
        public static IReadOnlyList<Employe> Tous => tous;

        Temps temps;
        Vector3 maison;
        int jourPaye = -1;

        // ───── La LOYAUTÉ envers le joueur (2026-11-18, Benjamin ; règles revues le 2026-11-22 ; Docs/Employes.md) ─────
        // À l'embauche : son trait Loyauté (CaracterePnj.loyaute). Ensuite : − pour une journée pas payée (une journée payée ne rapporte
        // rien), + pour une prime (une au plus tous les « joursEntrePrimes » jours). À partir de seuilVerrouLoyaute (80) elle est VERROUILLÉE
        // (ne descend plus jamais). Chaque matin (au changement de jour) :
        //   - à seuilDemissionPossible (25) ou moins, il peut DÉMISSIONNER (chance de chanceDemissionAuSeuil à chanceDemissionAZero) ;
        //   - à seuilRaleLoyaute (50) ou moins, il peut RÂLER : il ne travaille pas de la journée, même payé (chanceRaleAuSeuil → chanceRaleAZero).
        // Réglages : ReglagesRanch > Employés.
        [Header("Loyauté (lecture en Play)")]
        [SerializeField, Range(0f, 100f)] float loyaute = 50f;
        [SerializeField] bool loyauteVerrouillee;
        int jourCompte = -1;
        // le jour où il râle (il ne travaille pas ce jour-là), et celui de sa dernière prime
        int jourRale = -1, jourDernierePrime = -1000;

        public float Loyaute => loyaute;
        // Sa loyauté s'il est embauché à son prix (2026-11-24, Benjamin : « 85 alors que je ne l'ai pas embauché et que je n'ai pas de
        // renommée, ça n'a pas de sens ») : une base, un bonus selon son caractère (trait Loyauté), un bonus selon la Renommée du joueur,
        // jamais au-dessus du maximum ; « Loyal » se gagne ensuite.
        public float LoyauteDepart => Mathf.Min(Mathf.Max(reglages.loyauteDepartBase, reglages.loyauteDepartMax),
            reglages.loyauteDepartBase + reglages.loyauteDepartCaractere * CaracterePnj.De(transform).loyaute / 100f +
            reglages.loyauteDepartRenommee * Mathf.Clamp01(RenommeeDuJoueur / 100f));
        public bool LoyauteVerrouillee => loyauteVerrouillee;
        // Il râle aujourd'hui : il ne travaille pas, même payé.
        public bool Rale => Recrute && jourRale == Jour;

        // Ce qui arrive à la loyauté et à l'embauche (le panneau d'essai l'écrit dans son journal).
        public static event Action<Employe, string> Evenement;

        public void ChangerLoyaute(float ecart, string pourquoi)
        {
            if (ecart < 0f && loyauteVerrouillee) { Evenement?.Invoke(this, $"{pourquoi} : {ecart:+0;-0} ignoré (loyauté verrouillée)"); return; }
            float avant = loyaute;
            loyaute = Mathf.Clamp(loyaute + ecart, 0f, 100f);
            if (!loyauteVerrouillee && loyaute >= reglages.seuilVerrouLoyaute)
            {
                loyauteVerrouillee = true;
                Evenement?.Invoke(this, $"loyauté VERROUILLÉE à {loyaute:0} (elle ne descendra plus)");
            }
            Evenement?.Invoke(this, $"{pourquoi} : loyauté {avant:0} → {loyaute:0}");
            // le joueur la voit bouger (2026-11-23 : « faut plus de feedback, on ne voit pas sa loyauté »)
            BarreLoyaute.Montrer(this, avant, loyaute, EnConversation);
        }

        // L'embauche (le dialogue : « Est-ce que ça vous intéresserait de travailler pour moi ? » → carte Faire… « L'embaucher »).
        public void Embaucher()
        {
            if (Recrute) return;
            Recrute = true;
            loyaute = LoyauteDepart;
            loyauteVerrouillee = loyaute >= reglages.seuilVerrouLoyaute;
            jourCompte = Jour;
            jourRale = -1;
            jourDernierePrime = -1000;
            Evenement?.Invoke(this, $"embauché, loyauté de départ {loyaute:0}{(loyauteVerrouillee ? " (verrouillée)" : "")}");
            BarreLoyaute.Montrer(this, loyaute, loyaute, EnConversation);
        }

        // Une prime (le dialogue : « Lui donner une prime ») : faux si pas embauché, pas assez d'argent, ou trop tôt après la dernière.
        public bool PeutRecevoirPrime => Recrute && Argent.Solde >= reglages.primeEmploye && Jour - jourDernierePrime >= reglages.joursEntrePrimes;
        // Le jour où il pourra recevoir la prochaine prime.
        public int JourProchainePrime => jourDernierePrime + reglages.joursEntrePrimes;
        public bool DonnerPrime()
        {
            if (!PeutRecevoirPrime || !Argent.Depenser(reglages.primeEmploye)) return false;
            jourDernierePrime = Jour;
            PlaytestTracker.NoterAchat("Prime : " + nom, 1, reglages.primeEmploye);
            ChangerLoyaute(reglages.gainLoyautePrime, $"prime de {reglages.primeEmploye} $");
            return true;
        }

        // Chaque jour qui passe : la journée finie pas payée coûte de la loyauté ; puis, le matin, il peut démissionner ou râler.
        void Update()
        {
            if (!Recrute || !temps) return;
            if (jourCompte < 0) jourCompte = Jour;
            while (jourCompte < Jour && Recrute)
            {
                if (jourPaye != jourCompte) ChangerLoyaute(-reglages.perteLoyauteJourNonPaye, $"jour {jourCompte} PAS payé");
                jourCompte++;
                if (DecideDeDemissionner()) { Demissionner(); break; }
                DecideDeRaler(jourCompte);
            }
        }

        // La chance d'un matin : nulle au-dessus du seuil ; au seuil, « auSeuil » ; vers « aZero » quand la loyauté descend à 0.
        float Chance(float seuil, float auSeuil, float aZero) =>
            loyaute > seuil ? 0f : Mathf.Lerp(aZero, auSeuil, seuil > 0f ? Mathf.Clamp01(loyaute / seuil) : 1f);

        bool DecideDeDemissionner()
        {
            float chance = Chance(reglages.seuilDemissionPossible, reglages.chanceDemissionAuSeuil, reglages.chanceDemissionAZero);
            if (chance <= 0f) return false;
            bool part = UnityEngine.Random.value < chance;
            Evenement?.Invoke(this, $"matin : démission ? chance {chance:P0} (loyauté {loyaute:0}) → {(part ? "IL PART" : "il reste")}");
            return part;
        }

        void DecideDeRaler(int jour)
        {
            float chance = Chance(reglages.seuilRaleLoyaute, reglages.chanceRaleAuSeuil, reglages.chanceRaleAZero);
            if (chance <= 0f) return;
            bool rale = UnityEngine.Random.value < chance;
            if (rale) jourRale = jour;
            Evenement?.Invoke(this, $"matin : râler ? chance {chance:P0} (loyauté {loyaute:0}) → {(rale ? "IL RÂLE, il ne travaillera pas aujourd'hui" : "il travaille")}");
        }

        void Demissionner()
        {
            Evenement?.Invoke(this, $"DÉMISSIONNE (loyauté {loyaute:0})");
            var mains = FindAnyObjectByType<Mains>();
            if (mains && mains.Inventaire) mains.Inventaire.Annoncer($"{nom} a démissionné");
            Renvoyer();
        }

        public string Nom => nom;
        public Sprite Visage => visage;
        public bool Recrute { get; private set; }
        public Recipient Seau { get; private set; }

        // ───── Ses TÂCHES (2026-11-21) : au plus TachesMax ; voir TacheEmploye ─────

        readonly List<TacheEmploye> taches = new List<TacheEmploye>();
        public IReadOnlyList<TacheEmploye> Taches => taches;
        public int TachesMax => Mathf.Max(1, reglages.tachesMaxEmploye);
        public bool TachesPleines => taches.Count >= TachesMax;

        // Une nouvelle tâche, vide (null : il en a déjà le maximum). Se choisissent ensuite, dans l'ordre : la zone, ce qu'il y remplit,
        // où il prend l'objet (et la source pour l'eau).
        public TacheEmploye AjouterTache()
        {
            if (TachesPleines) return null;
            var tache = new TacheEmploye();
            taches.Add(tache);
            Evenement?.Invoke(this, "nouvelle tâche");
            return tache;
        }

        public void RetirerTache(TacheEmploye tache)
        {
            if (!taches.Remove(tache)) return;
            // Sa brouette (foin) n'est plus à lui s'il ne la pousse pas.
            if (tache.Prise is Brouette b && b == brouette && !pousse) brouette = null;
            Evenement?.Invoke(this, $"tâche retirée{(tache.TypeConnu ? " : " + TacheEmploye.Travail(tache.type) : "")}");
        }

        // 1. La zone (un poulailler, un pâturage). Une autre zone efface ce qu'il y remplissait (et sa provision).
        public bool ReglerZone(TacheEmploye tache, Component zone)
        {
            if (!taches.Contains(tache) || !TacheEmploye.EstZone(zone)) return false;
            if (tache.Zone != zone)
            {
                tache.Lieu = null;
                tache.Provision = null;
                tache.Depot = null;
            }
            tache.Zone = zone;
            return true;
        }

        // 2. Le rangement où il prend ses objets (armoire, coffre), ou la brouette (foin : retirée à l'employé qui l'avait).
        public bool ReglerPrise(TacheEmploye tache, Component prise)
        {
            if (!taches.Contains(tache) || !(prise is Stockage || prise is Brouette)) return false;
            if (tache.TypeConnu && !TacheEmploye.PriseConvient(tache.type, prise)) return false;
            if (prise is Brouette nouvelle)
            {
                if (pousse) return false;
                foreach (var autre in tous)
                    if (autre != this && !autre.pousse)
                        foreach (var t in autre.taches)
                            if (t.Prise == nouvelle) t.Prise = null;
            }
            tache.Prise = prise;
            return true;
        }

        // 3. Ce qu'il remplit dans sa zone (un abreuvoir, un râtelier, une mangeoire ; le poulailler : ses œufs) : le travail en découle.
        // Un autre travail efface la provision, et le rangement s'il ne lui convient pas (le foin veut une brouette).
        public bool ReglerLieu(TacheEmploye tache, Component lieu)
        {
            if (!taches.Contains(tache) || !TacheEmploye.LieuxDe(tache.Zone).Contains(lieu) || !TacheEmploye.TypeDe(lieu, out var type)) return false;
            if (!tache.TypeConnu || tache.type != type)
            {
                tache.Provision = null;
                tache.Depot = null;
            }
            tache.type = type;
            tache.Lieu = lieu;
            if (tache.Prise && !TacheEmploye.PriseConvient(type, tache.Prise)) tache.Prise = null;
            return true;
        }

        // 4. La provision : une source (eau), une grange (foin) ; pour les œufs, le rangement où il pose les paniers pleins.
        public bool ReglerProvision(TacheEmploye tache, Component provision)
        {
            if (!taches.Contains(tache)) return false;
            if (tache.AvecDepot)
            {
                if (provision is not Stockage depot) return false;
                tache.Depot = depot;
                return true;
            }
            if (!tache.AvecProvision) return false;
            if (tache.type == TypeTache.Eau ? provision is not Source : provision is not Grange) return false;
            tache.Provision = provision;
            return true;
        }

        // Une tâche d'un autre salarié (ou de lui) sur cet endroit (null : personne).
        public static Employe QuiSOccupeDe(Component lieu, out TacheEmploye laTache)
        {
            foreach (var e in tous)
                if (e.Recrute)
                    foreach (var t in e.taches)
                        if (t.Lieu == lieu) { laTache = t; return e; }
            laTache = null;
            return null;
        }
        // Ce qu'il fait en ce moment (affiché dans son menu).
        public string Activite { get; private set; } = "";

        // Son salaire par jour : celui conclu à l'embauche (selon le statut social du joueur et la négociation) ; sinon celui des réglages.
        public int Salaire => salaireConclu > 0 ? salaireConclu : reglages.salaireEmploye;
        int salaireConclu;

        // ───── L'embauche : le salaire qu'il demande selon le statut social du joueur, et la négociation (2026-11-23, Benjamin) ─────

        // La RENOMMÉE du joueur (0 à 100, toute la ville) : c'est elle qui fixe le salaire qu'il demande (2026-11-23, Benjamin : le
        // « statut social » de la négociation, c'est la Renommée, pas le respect d'un clan).
        public float RenommeeDuJoueur => Renommee.ValeurDe(null);

        // Le palier de la Renommée : -1 bas (il demande plus), 0 milieu, 1 haut (il demande moins).
        int Palier => RenommeeDuJoueur < reglages.renommeePalierBas ? -1 : RenommeeDuJoueur >= reglages.renommeePalierHaut ? 1 : 0;

        // Le salaire par jour qu'il demande au joueur.
        public int SalaireDemande => Mathf.Max(1, Mathf.RoundToInt(reglages.salaireEmploye *
            (Palier < 0 ? 1f + reglages.majorationStatutBas : Palier > 0 ? 1f - reglages.remiseStatutHaut : 1f)));

        // La négociation (2026-11-23, Benjamin) : une CHANCE d'accepter (palier de Renommée, « −10 % » ou « −25 % », un peu plus s'il est
        // loyal de caractère) ; s'il accepte une baisse, sa loyauté de départ baisse d'autant (ReglagesRanch > Employés).
        Vector2 ChancesNegociation => Palier < 0 ? reglages.chanceNegociationBas : Palier > 0 ? reglages.chanceNegociationHaut : reglages.chanceNegociationMoyen;
        Vector2 PertesNegociation => Palier < 0 ? reglages.perteLoyauteNegociationBas : Palier > 0 ? reglages.perteLoyauteNegociationHaut : reglages.perteLoyauteNegociationMoyen;

        // La chance qu'il accepte cette baisse (0 à 1), et la loyauté de départ qu'il perdrait.
        public float ChanceDAccepter(float baisse)
        {
            float chance = baisse <= 0.15f ? ChancesNegociation.x : ChancesNegociation.y;
            return Mathf.Clamp01(chance * (0.8f + 0.4f * CaracterePnj.De(transform).loyaute / 100f));
        }
        public float PerteDeLoyaute(float baisse) => baisse <= 0.15f ? PertesNegociation.x : PertesNegociation.y;
        // Il a refusé une offre : on ne peut plus lui demander de travailler avant « joursApresRefusEmbauche » jour(s).
        int jourRefus = -1000;
        public bool RefuseAujourdhui => Jour - jourRefus < reglages.joursApresRefusEmbauche;
        // La dernière offre a-t-elle été acceptée (le dialogue lit la réponse juste après) ?
        public bool OffreAcceptee { get; private set; }

        // Le joueur accepte son prix : il est embauché à ce salaire.
        public void EmbaucherAuPrixDemande()
        {
            if (Recrute || RefuseAujourdhui) return;
            salaireConclu = SalaireDemande;
            Evenement?.Invoke(this, $"embauche au prix demandé : {salaireConclu} $/jour (Renommée du joueur {RenommeeDuJoueur:0})");
            Embaucher();
        }

        // Le salaire que le joueur propose en baissant de « baisse » (0,1 = 10 %) : le montant affiché dans le choix du dialogue.
        public int SalairePropose(float baisse) => Mathf.Max(1, Mathf.RoundToInt(SalaireDemande * (1f - baisse)));

        // Le joueur propose « baisse » de moins (0,1 = 10 %) : un tirage (ChanceDAccepter). Accepté : il est embauché à ce salaire, avec une
        // loyauté de départ plus basse (PerteDeLoyaute) ; refusé : on ne peut plus lui demander de travailler de la journée.
        public bool Proposer(float baisse)
        {
            OffreAcceptee = false;
            if (Recrute || RefuseAujourdhui) return false;
            int prix = SalaireDemande, offre = SalairePropose(baisse);
            float chance = ChanceDAccepter(baisse), perte = PerteDeLoyaute(baisse);
            OffreAcceptee = UnityEngine.Random.value < chance;
            Evenement?.Invoke(this, $"négociation : demande {prix} $, offre {offre} $ (−{baisse:P0}), chance d'accepter {chance:P0} " +
                                    $"(Renommée du joueur {RenommeeDuJoueur:0}) → {(OffreAcceptee ? $"ACCEPTE, loyauté de départ −{perte:0}" : "REFUSE, plus de demande aujourd'hui")}");
            if (!OffreAcceptee)
            {
                jourRefus = Jour;
                return false;
            }
            salaireConclu = offre;
            Embaucher();
            // payé moins qu'il ne voulait : il commence moins loyal (et sa loyauté n'est verrouillée que si elle reste assez haute)
            float trait = loyaute;
            loyaute = Mathf.Clamp(loyaute - perte, 0f, 100f);
            loyauteVerrouillee = loyaute >= reglages.seuilVerrouLoyaute;
            Evenement?.Invoke(this, $"loyauté de départ après la négociation : {loyaute:0}{(loyauteVerrouillee ? " (verrouillée)" : "")}");
            // la baisse se voit : de sa loyauté s'il avait eu son prix, à celle de l'offre acceptée
            BarreLoyaute.Montrer(this, trait, loyaute, true);
            return true;
        }
        int Jour => temps ? temps.Jour : 1;
        float Heure => temps ? temps.Heure : 12f;
        public bool PayeAujourdhui => jourPaye == Jour;
        public bool EnService => Heure >= reglages.heureDebutTravail && Heure < reglages.heureFinTravail;
        public string Horaires => $"de {Temps.FormatHeure(reglages.heureDebutTravail)} à {Temps.FormatHeure(reglages.heureFinTravail)}";

        // Pourquoi il ne travaille pas en ce moment (null : il peut travailler).
        public string Empechement
        {
            get
            {
                if (!Recrute) return "pas embauché";
                if (!PayeAujourdhui) return "attend sa paie du jour";
                if (Rale) return $"râle : il ne travaille pas aujourd'hui (loyauté {loyaute:0})";
                if (!EnService) return $"hors service (il travaille {Horaires})";
                if (taches.Count == 0) return "attend une tâche";
                if (!taches.Exists(t => t.Complete)) return "attend que sa tâche soit complète";
                return null;
            }
        }

        bool Empeche() => Empechement != null;

        // Ce qu'il répond quand le joueur lui demande pourquoi il ne travaille pas (null : il travaille). Mis à jour
        // par sa journée, là où il s'arrête.
        string raison;
        public string Raison => raison;

        // Sa réponse quand quelque chose l'empêche de travailler (voir Empechement).
        string RaisonDEmpechement()
        {
            if (!PayeAujourdhui) return "Tu ne m'as pas payé aujourd'hui.";
            if (Rale) return "J'en ai marre. Aujourd'hui, je ne fais rien.";
            if (!EnService)
            {
                string debut = Temps.FormatHeure(reglages.heureDebutTravail);
                return Heure < reglages.heureDebutTravail ? $"Je commence à {debut}." : $"Ma journée est finie, je reprends demain à {debut}.";
            }
            if (taches.Count == 0) return "Tu ne m'as donné aucune tâche.";
            if (!taches.Exists(t => t.Complete)) return "Il me manque quelque chose pour ma tâche : regarde à l'ordinateur.";
            return null;
        }

        void Awake()
        {
            maison = transform.position;
        }

        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        void Start()
        {
            temps = FindAnyObjectByType<Temps>();
            StartCoroutine(Vivre());
        }

        // ───── Avec le joueur ─────

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = true;
            return $"Parler à {nom}";
        }

        // Au PC : le joueur lui paie sa journée (faux : déjà payé, ou pas assez d'argent). Sans paie du jour, il ne
        // travaille pas.
        public bool Payer()
        {
            if (!Recrute || PayeAujourdhui || !Argent.Depenser(Salaire)) return false;
            PlaytestTracker.NoterAchat("Salaire : " + nom, 1, Salaire);
            jourPaye = Jour;
            return true;
        }

        public void Interagir(Mains mains)
        {
            // Une conversation : il se tourne vers le joueur.
            Regarder(mains.transform.position);
            // Il a un dialogue (2026-11-18 : on embauche par le système de dialogue, « Est-ce que ça vous intéresserait de travailler pour
            // moi ? ») : c'est lui qui parle. Sinon, l'ancienne conversation codée (Marcel).
            var dialogue = GetComponentInChildren<DialoguePnj>();
            if (dialogue && dialogue.PeutParler)
            {
                dialogue.Interagir(mains);
                // à un employé, on voit sa loyauté pendant toute la conversation ; un candidat : seulement au moment de la négociation
                // (DialoguesEmploye.MontrerStatutSocial ; 2026-11-24, Benjamin)
                if (Recrute) BarreLoyaute.Montrer(this, loyaute, loyaute, true);
                return;
            }
            if (!Recrute)
            {
                // L'embauche ne coûte rien : il faut ensuite le payer au PC pour qu'il travaille.
                MenuDialogue.Ouvrir(mains, nom, $"Bonjour ! Je cherche du travail, pour {Salaire} € par jour.",
                    ("T'embaucher", () =>
                    {
                        Embaucher();
                        return "Merci chef ! Je t'attends devant la maison.";
                    }),
                    ("Au revoir", null));
                return;
            }
            // Embauché : s'il ne fait rien, on peut lui demander pourquoi (sa réponse est lue au moment de la question).
            if (raison != null)
                MenuDialogue.Ouvrir(mains, nom, "Oui chef ?",
                    ("Pourquoi tu ne travailles pas ?", () => raison ?? "Je m'y remets !"),
                    ("Au revoir", null));
            else
                MenuDialogue.Ouvrir(mains, nom, "Je suis au travail, chef.", ("Au revoir", null));
        }

        static readonly WaitForSeconds attenteEmpeche = new WaitForSeconds(0.5f);

        // Où il attend ses ordres (et la fin de sa journée) : devant la maison du ranch, à côté des autres salariés.
        // Sans maison dans la scène : là où il était au départ.
        // ───── Son TERRAIN (2026-11-18, Benjamin : « dans le dialogue, le joueur lui dit à quel terrain aller ») : la propriété où il travaille
        // (carte Faire… « Lui dire sur quel terrain travailler », DialoguesEmploye). Il attend ses ordres devant la maison (le PC) de ce
        // terrain ; un terrain sans maison : en son milieu. Aucun terrain donné : devant le premier PC trouvé, comme avant. ─────
        ZoneRanch terrain;
        public ZoneRanch Terrain => terrain;

        public void Affecter(ZoneRanch nouveau)
        {
            terrain = nouveau;
            posteGarde = null;
            Evenement?.Invoke(this, $"envoyé sur « {(nouveau ? nouveau.Nom : "aucun terrain")} »");
        }

        // Le poste de gestion (le PC de la maison) : celui de son terrain (un PC actif), sinon le premier ; cherché une fois, puis gardé.
        PosteDeGestion posteGarde;
        PosteDeGestion Poste
        {
            get
            {
                if (posteGarde) return posteGarde;
                foreach (var p in FindObjectsByType<PosteDeGestion>(FindObjectsSortMode.None))
                    if (p && (!terrain || p.Zone == terrain)) return posteGarde = p;
                return null;
            }
        }

        Vector3 PointAttente
        {
            get
            {
                var poste = Poste;
                if (!poste && terrain)
                {
                    Vector3 milieu = terrain.transform.position;
                    milieu.y = transform.position.y;
                    return milieu;
                }
                if (!poste) return maison;
                int rang = 0;
                foreach (var e in tous)
                {
                    if (e == this) break;
                    if (e.Recrute) rang++;
                }
                Vector3 point = poste.transform.root.TransformPoint(new Vector3(-1.5f + rang * 1.2f, 0f, 4.5f));
                point.y = transform.position.y;
                return point;
            }
        }


        // Les stocks qu'un soigneur peut remplir dans une zone : abreuvoirs (sauf ceux reliés à la source, qui se
        // remplissent seuls) et râteliers d'un pâturage ; abreuvoirs et mangeoires d'un poulailler.
        public static List<Component> StocksDe(Component zone)
        {
            var liste = new List<Component>();
            switch (zone)
            {
                case Paturage p:
                    foreach (var a in p.Abreuvoirs) if (a && !a.RelieALaSource) liste.Add(a);
                    if (p.Ratelier) liste.Add(p.Ratelier);
                    foreach (var r in p.Rateliers) if (r && !liste.Contains(r)) liste.Add(r);
                    break;
                case Poulailler q:
                    foreach (var a in q.Abreuvoirs) if (a) liste.Add(a);
                    foreach (var m in q.Mangeoires) if (m) liste.Add(m);
                    break;
                case BoxCheval b:
                    if (b.Bac && !b.Bac.RelieALaSource) liste.Add(b.Bac);
                    if (b.Manger) liste.Add(b.Manger);
                    break;
            }
            return liste;
        }

        // « Abreuvoir », « Râtelier 2 » (numéroté s'il y en a plusieurs dans sa zone) ; avec « · sa zone » au besoin.
        public static string NomDeStock(Component stock, bool avecZone = false)
        {
            string sorte = stock switch
            {
                Abreuvoir => "Abreuvoir",
                Ratelier => "Râtelier",
                Mangeoire => "Mangeoire",
                _ => "Stock",
            };
            var zone = ZoneDe(stock.transform.position);
            int numero = 0, memes = 0;
            if (zone)
                foreach (var autre in StocksDe(zone))
                {
                    if (autre.GetType() != stock.GetType()) continue;
                    memes++;
                    if (autre == stock) numero = memes;
                }
            string nom = memes > 1 ? $"{sorte} {numero}" : sorte;
            return avecZone && zone ? $"{nom} · {NomDeZone(zone)}" : nom;
        }

        // La grange où il charge sa brouette : la plus proche de sa brouette (null : aucune).
        Grange GrangeLaPlusProche()
        {
            Vector3 depuis = brouette ? brouette.transform.position : transform.position;
            Grange choisie = null;
            foreach (var g in FindObjectsByType<Grange>(FindObjectsSortMode.None))
                if (g.EmplacementBrouette && (!choisie || (g.transform.position - depuis).sqrMagnitude < (choisie.transform.position - depuis).sqrMagnitude))
                    choisie = g;
            return choisie;
        }

        // ───── Sa brouette (tâche du foin) : celle de la tâche, il va la prendre là où elle est ─────

        // La brouette de la tâche du foin en cours (celle qu'il va chercher, ou qu'il pousse).
        Brouette brouette;
        // Vrai pendant qu'il la pousse (elle est placée devant lui à chaque image).
        bool pousse;
        public Brouette Brouette => brouette;

        // Libre pour lui : dans le monde, ni dans les mains du joueur, ni poussée par un autre.
        bool BrouetteLibre(Brouette b) => b && b.gameObject.activeInHierarchy && !b.PousseeParLeJoueur && (!b.Employe || b.Employe == this);
        bool BrouetteDisponible => BrouetteLibre(brouette);

        // L'employé dont une tâche utilise cette brouette (null : personne).
        public static Employe AQuiEst(Brouette b)
        {
            foreach (var e in tous)
                if (e.Recrute)
                    foreach (var t in e.taches)
                        if (t.Prise == b) return e;
            return null;
        }

        void LateUpdate()
        {
            if (!pousse || !brouette) return;
            Vector3 devant = transform.forward;
            devant.y = 0f;
            devant.Normalize();
            brouette.transform.SetPositionAndRotation(transform.position + devant * DistanceBrouette, Quaternion.LookRotation(devant));
        }

        const float DistanceBrouette = 1.3f;

        void PrendreBrouette()
        {
            Regarder(brouette.transform.position);
            Vector3 sens = brouette.transform.forward;
            sens.y = 0f;
            if (sens.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(sens);
            brouette.PrendrePar(this);
            pousse = true;
        }

        void LacherBrouette(Vector3 position, Quaternion rotation)
        {
            pousse = false;
            brouette.LacherPar(this, position, rotation);
        }

        // Derrière une brouette posée là, prêt à la pousser.
        Vector3 DerriereLaBrouette(Vector3 position, Quaternion rotation)
        {
            Vector3 sens = rotation * Vector3.forward;
            sens.y = 0f;
            Vector3 point = position - sens.normalized * DistanceBrouette;
            point.y = transform.position.y;
            return point;
        }

        // La grange où il va charger (ou charge) sa brouette : la place devant le stock est à lui jusqu'à ce qu'il reparte.
        Grange chargeA;
        bool UnAutreCharge(Grange grange)
        {
            foreach (var e in tous) if (e != this && e.chargeA == grange) return true;
            return false;
        }

        // Un tour complet : prendre la brouette, la charger à la grange, la vider dans le râtelier, la ramener.
        // Seul un renvoi l'interrompt (il ne laisse pas la brouette au milieu du ranch à la fin de sa journée).
        IEnumerator Nourrir(Ratelier ratelier, Grange choisie)
        {
            Func<bool> renvoye = () => !Recrute;
            // la grange de la tâche (sa provision) ; sans elle, la plus proche
            var grange = choisie && choisie.EmplacementBrouette ? choisie : GrangeLaPlusProche();
            if (!grange)
            {
                Activite = "ne trouve pas de grange";
                raison = "Je ne trouve pas de grange.";
                yield return Attendre(2f, Empeche);
                yield break;
            }
            var stock = grange.Contenu;
            if (stock.Vide && brouette.Contenu.Vide)
            {
                Activite = "attend : la grange est vide";
                raison = "La grange est vide, je n'ai plus de foin.";
                yield return Attendre(2f, Empeche);
                yield break;
            }

            // Là où il prend la brouette : il l'y ramènera.
            Vector3 departPosition = brouette.transform.position;
            Quaternion departRotation = brouette.transform.rotation;
            Activite = "va chercher sa brouette";
            yield return Rejoindre(DerriereLaBrouette(departPosition, departRotation), ZoneDe(departPosition), renvoye);
            if (renvoye() || !BrouetteDisponible) yield break;
            PrendreBrouette();

            // À la grange : il la gare devant le stock et la remplit à la fourche, comme le joueur (le mini-jeu de la
            // grange : piquer le tas, porter au-dessus de la brouette, retourner), jusqu'à ce qu'elle soit pleine.
            var garage = grange.EmplacementBrouette;
            if (!stock.Vide && brouette.Contenu.Accepte(stock.nourriture) && brouette.Contenu.QuantiteMax(stock.nourriture, brouette.CapacitePlace) > 1f)
            {
                // un seul à la fois devant le stock (2026-11-24) : sinon deux brouettes se garent l'une dans l'autre
                while (!renvoye() && UnAutreCharge(grange))
                {
                    Activite = "attend son tour";
                    yield return null;
                }
                if (renvoye()) yield break;
                chargeA = grange;
                Activite = "charge sa brouette à la grange";
                yield return Rejoindre(DerriereLaBrouette(garage.position, garage.rotation), null, renvoye);
                if (renvoye()) yield break;
                LacherBrouette(garage.position, garage.rotation);
                Vector3 place = grange.PlaceDuGeste;
                place.y = transform.position.y;
                yield return Marcher(place, renvoye);
                Regarder(grange.PointDuGeste);
                while (!grange.Libre && !renvoye())
                {
                    Activite = "attend son tour";
                    yield return null;
                }
                Activite = "charge sa brouette à la grange";
                if (!renvoye() && grange.Utiliser(this))
                {
                    for (float limite = Time.time + 90f; !renvoye() && !grange.GesteFini && Time.time < limite;) yield return null;
                    grange.Liberer(this);
                    // La fourche retourne contre le tas.
                    yield return Attendre(0.3f, renvoye);
                }
                if (renvoye()) yield break;
                yield return Marcher(DerriereLaBrouette(garage.position, garage.rotation), renvoye);
                if (renvoye() || !BrouetteDisponible) yield break;
                PrendreBrouette();
                chargeA = null;
            }

            // Au râtelier : il la vide d'un coup, comme le joueur (dans un box, trop étroit : voir ViderAuBox).
            bool rienCharge = brouette.Contenu.Vide;
            if (!rienCharge && ZoneDe(ratelier.transform.position) is BoxCheval box)
            {
                yield return ViderAuBox(ratelier, box, renvoye);
                if (renvoye() || !pousse) yield break;
            }
            else if (!rienCharge)
            {
                var zone = ZoneDe(ratelier.transform.position);
                Activite = $"apporte du foin {NomDeZone(zone, dans: true)}";
                var forme = Abreuvoir.BoiteDesMeshes(ratelier.transform);
                Vector3 place = PlaceDevant(ratelier.transform, forme, zone, DistanceBrouette + 0.4f);
                yield return Rejoindre(place, zone, renvoye);
                if (renvoye()) yield break;
                Regarder(ratelier.transform.TransformPoint(forme.center));
                yield return Attendre(0.4f, renvoye);
                var charge = brouette.Contenu;
                charge.Retirer(ratelier.Deposer(charge.nourriture, charge.quantite, charge.age));
                yield return Attendre(0.4f, renvoye);
            }

            // Il la ramène là où il l'a prise.
            Activite = "range sa brouette";
            yield return Rejoindre(DerriereLaBrouette(departPosition, departRotation), ZoneDe(departPosition), renvoye);
            if (renvoye()) yield break;
            transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(departRotation * Vector3.forward, Vector3.up));
            LacherBrouette(departPosition, departRotation);
            // Il n'a rien pu charger : il ne recommence pas tout de suite (sinon il tournerait en rond).
            if (rienCharge)
            {
                Activite = "n'arrive pas à charger sa brouette";
                raison = "Je n'arrive pas à prendre de foin à la grange.";
                yield return Attendre(10f, renvoye);
            }
        }

        // Le foin d'un box (2026-11-25, Benjamin : la brouette rentrait dans le cheval, l'employé montait dans le bac) : la brouette reste
        // dans l'allée, à côté de la porte ; il entre à pied, une brassée de foin à la main, autant de fois qu'il faut, puis reprend la brouette.
        IEnumerator ViderAuBox(Ratelier ratelier, BoxCheval box, Func<bool> renvoye)
        {
            Activite = $"apporte du foin {NomDeZone(box, dans: true)}";
            Vector3 place = box.transform.TransformPoint(new Vector3(-DistanceBrouette, 0f, box.Taille.y * 0.5f + 0.95f));
            place.y = transform.position.y;
            var sens = Quaternion.LookRotation(Vector3.ProjectOnPlane(-box.transform.right, Vector3.up));
            yield return Rejoindre(DerriereLaBrouette(place, sens), null, renvoye);
            if (renvoye() || !pousse) yield break;
            Regarder(place);
            yield return Attendre(0.8f, renvoye);
            if (renvoye() || !pousse) yield break;
            LacherBrouette(place, sens);

            var forme = Abreuvoir.BoiteDesMeshes(ratelier.transform);
            while (!renvoye() && BrouetteDisponible && !brouette.Contenu.Vide)
            {
                var charge = brouette.Contenu;
                var nourriture = charge.nourriture;
                float age = charge.age;
                if (!ratelier.Contenu.Accepte(nourriture)) break;
                float quantite = Mathf.Min(reglages.capaciteFourche, ratelier.Contenu.QuantiteMax(nourriture, ratelier.CapacitePlace));
                if (quantite < 0.5f) break;
                Regarder(brouette.transform.position);
                yield return Attendre(0.5f, renvoye);
                if (renvoye() || !BrouetteDisponible) break;
                float pris = charge.Retirer(quantite);
                var brassee = Brassee();
                yield return Rejoindre(PlaceDevant(ratelier.transform, forme, box, 0.45f), box, renvoye);
                float depose = 0f;
                if (!renvoye())
                {
                    Regarder(ratelier.transform.TransformPoint(forme.center));
                    yield return Attendre(0.5f, renvoye);
                    if (!renvoye()) depose = ratelier.Deposer(nourriture, pris, age);
                }
                if (brassee) Destroy(brassee);
                // ce qui n'est pas entré retourne dans la brouette
                if (pris - depose > 0.01f && brouette) brouette.Contenu.Ajouter(nourriture, pris - depose, age, brouette.CapacitePlace);
                if (renvoye()) yield break;
                yield return Rejoindre(DerriereLaBrouette(place, sens), null, renvoye);
                if (depose <= 0f) break;
            }
            if (renvoye() || !BrouetteDisponible) yield break;
            PrendreBrouette();
        }

        // La brassée de foin, dans sa main.
        GameObject Brassee()
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name = "Brassée de foin";
            Destroy(o.GetComponent<Collider>());
            foreach (var r in brouette.GetComponentsInChildren<Renderer>(true))
                if (r.name == "Foin") { o.GetComponent<Renderer>().sharedMaterial = r.sharedMaterial; break; }
            var animator = GetComponentInChildren<Animator>();
            var os = animator && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            o.transform.SetParent(os ? os : main, false);
            o.transform.localPosition = Vector3.zero;
            var parent = o.transform.parent.lossyScale;
            o.transform.localScale = new Vector3(0.4f / Mathf.Max(0.001f, parent.x), 0.25f / Mathf.Max(0.001f, parent.y), 0.3f / Mathf.Max(0.001f, parent.z));
            return o;
        }

        // ───── Son seau (tâche de l'eau) : il le prend dans le rangement de la tâche, et l'y range en fin de journée ─────

        // Un seau (ou une bonbonne) qu'il a, ou un dans ce rangement.
        bool SeauDisponible(Stockage ou) => Seau || SeauDans(ou, out _);

        static bool SeauDans(Stockage ou, out Recipient trouve)
        {
            trouve = null;
            if (!ou) return false;
            for (int i = 0; i < ou.NombreCases; i++)
                if (ou.Case(i) is Recipient r)
                {
                    trouve = r;
                    return true;
                }
            return false;
        }

        // Rien n'est à l'abri : un seau à ranger (hors service, ou plus de tâche de l'eau), s'il y a de la place quelque part.
        bool SeauARanger => Recrute && Seau && (Empeche() || !taches.Exists(t => t.TypeConnu && t.type == TypeTache.Eau)) && OuRanger() && Time.time >= prochainRangement;
        float prochainRangement;

        // Le rangement de sa tâche de l'eau s'il a de la place, sinon l'armoire la plus proche qui en a (null : tout est plein).
        Stockage OuRanger() => OuRanger(RangementDe(TypeTache.Eau));

        Stockage OuRanger(Stockage prefere)
        {
            if (prefere && prefere.CaseLibre >= 0) return prefere;
            Stockage choisi = null;
            foreach (var a in Armoire.Toutes)
                if (a.CaseLibre >= 0 && (!choisi || (a.Devant - transform.position).sqrMagnitude < (choisi.Devant - transform.position).sqrMagnitude))
                    choisi = a;
            return choisi;
        }

        // Le rangement de sa première tâche de ce type (null : aucun).
        Stockage RangementDe(TypeTache type)
        {
            foreach (var t in taches) if (t.type == type && t.Rangement) return t.Rangement;
            return null;
        }

        // Il va au rangement, l'ouvre, prend un seau et le referme.
        IEnumerator ChercherSeau(Stockage ou)
        {
            if (!SeauDans(ou, out _)) yield break;
            Activite = $"va chercher un seau {(ou is Armoire ? "à l'armoire" : "au coffre")}";
            yield return Rejoindre(ou.Devant, null, Empeche);
            if (Empeche() || !ou) yield break;
            Regarder(ou.transform.position);
            ou.Ouvert = true;
            yield return Attendre(0.5f, () => false);
            if (SeauDans(ou, out var seau))
            {
                ou.Remplacer(ou.CaseDe(seau), null);
                seau.Porter(main);
                Seau = seau;
            }
            yield return Attendre(0.3f, () => false);
            ou.Ouvert = false;
        }

        // Il range son seau dans sa réserve (ou l'armoire la plus proche qui a de la place).
        IEnumerator RangerSeau()
        {
            var ou = OuRanger();
            if (!ou)
            {
                prochainRangement = Time.time + 5f;
                yield break;
            }
            Activite = $"range {Seau.Nom} {(ou is Armoire ? "dans l'armoire" : "dans le coffre")}";
            yield return Rejoindre(ou.Devant, null, () => !Recrute || !Seau);
            if (!Recrute || !Seau) yield break;
            Regarder(ou.transform.position);
            ou.Ouvert = true;
            yield return Attendre(0.5f, () => false);
            if (ou.CaseLibre >= 0 && Seau)
            {
                ou.Remplacer(ou.CaseLibre, Seau);
                Seau = null;
            }
            else prochainRangement = Time.time + 5f;
            yield return Attendre(0.3f, () => false);
            ou.Ouvert = false;
        }

        // Il est renvoyé : son seau retourne tout de suite dans sa réserve (ou une armoire qui a de la place ; sinon
        // posé à ses pieds).
        public void Renvoyer()
        {
            // Sa brouette reste là où elle est, et n'est plus à lui.
            if (pousse && brouette) LacherBrouette(brouette.transform.position, brouette.transform.rotation);
            brouette = null;
            chargeA = null;
            if (Seau)
            {
                var seau = Seau;
                Seau = null;
                var libre = OuRanger();
                if (libre) libre.Remplacer(libre.CaseLibre, seau);
                else seau.PoserA(transform.position + transform.right * 0.6f, transform.eulerAngles.y);
            }
            // Son panier retourne dans son coffre, son sac de graines dans l'armoire (pleins : posés à ses pieds).
            if (panier)
            {
                var coffre = coffreDuPanier;
                if (coffre && coffre.CaseLibre >= 0) coffre.Remplacer(coffre.CaseLibre, panier);
                else panier.PoserA(transform.position - transform.right * 0.6f, transform.eulerAngles.y);
                panier = null;
                coffreDuPanier = null;
            }
            if (sac)
            {
                var libre = OuRanger(RangementDe(TypeTache.Graines));
                if (libre) libre.Remplacer(libre.CaseLibre, sac);
                else sac.PoserA(transform.position + transform.forward * 0.6f, transform.eulerAngles.y);
                sac = null;
            }
            Recrute = false;
            taches.Clear();
            jourPaye = -1;
            salaireConclu = 0;
        }

        // ───── Sa journée ─────

        IEnumerator Vivre()
        {
            while (true)
            {
                // Le joueur lui parle : il reste là, tourné vers lui, jusqu'à la fin de la conversation.
                while (EnConversation) yield return null;
                raison = null;
                // Fin de journée (ou plus soigneur) : son seau retourne à l'abri.
                if (SeauARanger)
                {
                    yield return RangerSeau();
                    continue;
                }

                if (Empeche())
                {
                    // Le ramasseur range d'abord son panier dans le coffre.
                    if (Recrute && panier)
                    {
                        yield return RangerPanier();
                        continue;
                    }
                    Activite = Empechement;
                    if (Recrute) raison = RaisonDEmpechement();
                    var attente = PointAttente;
                    if (Recrute && (transform.position - attente).sqrMagnitude > 0.04f)
                    {
                        Activite = $"va devant la maison ({Empechement})";
                        yield return Rejoindre(attente, null, () => !Empeche() || SeauARanger);
                        // Tourné vers la porte : on le voit en sortant de la maison.
                        if (Empeche() && Poste is { } poste) Regarder(poste.transform.root.position);
                    }
                    // Empêché : inutile de tout recalculer à chaque image.
                    yield return attenteEmpeche;
                    continue;
                }

                // La plus urgente de ses tâches qu'il peut faire (le niveau rapporté à son seuil ; les œufs : plus il y en a, plus c'est
                // urgent).
                var tache = TacheLaPlusUrgente(out string pourquoiRien, out string reponse);
                if (tache == null)
                {
                    // Le panier n'attend pas dans ses mains : il le range.
                    if (panier)
                    {
                        yield return RangerPanier();
                        continue;
                    }
                    Activite = pourquoiRien;
                    raison = reponse;
                    yield return AttendreALaMaison();
                    continue;
                }
                // L'objet qu'il tient et qui ne sert pas à cette tâche retourne d'abord à l'abri.
                if (panier && tache.type != TypeTache.Oeufs)
                {
                    yield return RangerPanier();
                    continue;
                }
                if (Seau && tache.type == TypeTache.Oeufs && OuRanger())
                {
                    yield return RangerSeau();
                    continue;
                }
                // ce qu'il est en train de remplir (le PC le montre : VisagesPC)
                EnTrainDe = tache.Lieu;
                switch (tache.type)
                {
                    case TypeTache.Foin:
                        brouette = (Brouette)tache.Prise;
                        yield return Nourrir((Ratelier)tache.Lieu, tache.Grange);
                        chargeA = null;
                        break;
                    case TypeTache.Graines:
                        yield return RemplirMangeoire((Mangeoire)tache.Lieu, tache.Rangement);
                        break;
                    case TypeTache.Oeufs:
                        yield return Ramasser(tache);
                        break;
                    default:
                        // Pas de seau en main : il en prend un dans le rangement de la tâche.
                        if (!Seau)
                        {
                            yield return ChercherSeau(tache.Rangement);
                            if (!Seau) { EnTrainDe = null; continue; }
                        }
                        if (!Seau.EstPlein) yield return RemplirSeau(tache.Source);
                        if (ArretEau()) { EnTrainDe = null; continue; }
                        yield return Verser((Abreuvoir)tache.Lieu);
                        break;
                }
                EnTrainDe = null;
            }
        }

        // Ce qu'il remplit en ce moment (l'abreuvoir, le râtelier, la mangeoire, le poulailler de la tâche en cours ; null : rien).
        public Component EnTrainDe { get; private set; }

        // La tâche complète qu'il peut faire maintenant et qui en a le plus besoin (null : rien ; « activite » et « reponse » disent
        // pourquoi : il manque quelque chose, ou tout est fait).
        TacheEmploye TacheLaPlusUrgente(out string activite, out string reponse)
        {
            TacheEmploye choisie = null;
            float meilleure = float.MaxValue;
            activite = "attend : tout est fait";
            reponse = "J'ai fini, tout est fait.";
            foreach (var t in taches)
            {
                if (!t.Complete) continue;
                float urgence = Urgence(t, out string manque, out string manqueReponse);
                if (manque != null) { activite = manque; reponse = manqueReponse; }
                if (urgence < meilleure) { meilleure = urgence; choisie = t; }
            }
            return choisie;
        }

        // Le besoin d'une tâche, rapporté à son seuil (plus petit = plus urgent ; MaxValue : rien à faire, ou impossible : « manque »
        // dit alors ce qui lui manque).
        float Urgence(TacheEmploye t, out string manque, out string manqueReponse)
        {
            manque = manqueReponse = null;
            switch (t.type)
            {
                case TypeTache.Eau:
                {
                    var a = (Abreuvoir)t.Lieu;
                    if (a.Niveau >= reglages.seuilAbreuvoirEmploye) return float.MaxValue;
                    if (!SeauDisponible(t.Rangement))
                    {
                        manque = $"il manque un seau dans {NomDuRangement(t.Rangement)}";
                        manqueReponse = $"Il n'y a pas de seau dans {NomDuRangement(t.Rangement)}.";
                        return float.MaxValue;
                    }
                    return a.Niveau / Mathf.Max(0.01f, reglages.seuilAbreuvoirEmploye);
                }
                case TypeTache.Foin:
                {
                    var r = (Ratelier)t.Lieu;
                    if (NiveauDe(r) >= reglages.seuilRatelierEmploye) return float.MaxValue;
                    if (!BrouetteLibre((Brouette)t.Prise))
                    {
                        manque = "sa brouette n'est pas disponible";
                        manqueReponse = "Ma brouette n'est pas disponible.";
                        return float.MaxValue;
                    }
                    return NiveauDe(r) / Mathf.Max(0.01f, reglages.seuilRatelierEmploye);
                }
                case TypeTache.Graines:
                {
                    var m = (Mangeoire)t.Lieu;
                    if (NiveauDe(m) >= reglages.seuilMangeoireEmploye) return float.MaxValue;
                    if (!(sac && !sac.Vide) && !SacDans(t.Rangement, out _))
                    {
                        manque = $"il manque un sac de graines dans {NomDuRangement(t.Rangement)}";
                        manqueReponse = $"Il n'y a plus de sac de graines dans {NomDuRangement(t.Rangement)}.";
                        return float.MaxValue;
                    }
                    return NiveauDe(m) / Mathf.Max(0.01f, reglages.seuilMangeoireEmploye);
                }
                default:
                {
                    var p = (Poulailler)t.Lieu;
                    if (p.Oeufs <= 0) return float.MaxValue;
                    if (!panier && TacheEmploye.ObjetsDans(TypeTache.Oeufs, t.Rangement) == 0)
                    {
                        manque = $"il n'y a pas de panier dans {NomDuRangement(t.Rangement)}";
                        manqueReponse = $"Il n'y a pas de panier vide dans {NomDuRangement(t.Rangement)}.";
                        return float.MaxValue;
                    }
                    // Plus il y a d'œufs par nid, plus c'est urgent (entre 1 et 0,2).
                    return Mathf.Lerp(1f, 0.2f, Mathf.Clamp01(p.Oeufs / (float)Mathf.Max(1, p.NombreDeNids)));
                }
            }
        }

        static string NomDuRangement(Stockage s) => !s ? "le rangement" : s is Armoire ? "l'armoire" : "le coffre";

        bool ArretEau() => Empeche() || !Seau;

        // Rien à faire : il retourne attendre devant la maison, et en repart dès qu'il y a du travail (son activité
        // dit pourquoi il attend).
        IEnumerator AttendreALaMaison()
        {
            Func<bool> repartir = () => Empeche() || ADuTravail() || SeauARanger;
            var attente = PointAttente;
            if ((transform.position - attente).sqrMagnitude > 0.04f)
            {
                yield return Rejoindre(attente, null, repartir);
                // Tourné vers la porte : on le voit en sortant de la maison.
                if (!repartir() && Poste is { } poste) Regarder(poste.transform.root.position);
            }
            yield return Attendre(1f, repartir);
        }

        // Y a-t-il une de ses tâches qu'il peut faire maintenant ?
        bool ADuTravail() => TacheLaPlusUrgente(out _, out _) != null;

        static float NiveauDe(Ratelier r) => r.CapacitePlace > 0f ? r.Contenu.quantite / r.CapacitePlace : 1f;
        static float NiveauDe(Mangeoire m) => m.Contenance > 0f ? m.Contenu.quantite / m.Contenance : 1f;

        // ───── Les graines : un sac pris dans le rangement de la tâche ─────

        SacGraines sac;

        static bool SacDans(Stockage ou, out SacGraines trouve)
        {
            trouve = null;
            if (!ou) return false;
            for (int i = 0; i < ou.NombreCases; i++)
                if (ou.Case(i) is SacGraines s && !s.Vide)
                {
                    trouve = s;
                    return true;
                }
            return false;
        }

        IEnumerator RemplirMangeoire(Mangeoire mangeoire, Stockage ou)
        {
            // Un sac : celui qu'il porte encore, sinon un pris dans le rangement de la tâche.
            if (!sac || sac.Vide)
            {
                if (!SacDans(ou, out var nouveau)) yield break;
                var armoire = ou;
                Activite = $"va chercher un sac de graines {(armoire is Armoire ? "à l'armoire" : "au coffre")}";
                yield return Rejoindre(armoire.Devant, null, Empeche);
                if (Empeche()) yield break;
                Regarder(armoire.transform.position);
                armoire.Ouvert = true;
                yield return Attendre(0.5f, () => false);
                int place = armoire.CaseDe(nouveau);
                if (place >= 0)
                {
                    armoire.Remplacer(place, null);
                    nouveau.Porter(main);
                    sac = nouveau;
                }
                yield return Attendre(0.3f, () => false);
                armoire.Ouvert = false;
                if (!sac) yield break;
            }

            var zone = ZoneDe(mangeoire.transform.position);
            Activite = $"remplit la mangeoire {NomDeZone(zone, dans: true)}";
            var forme = Abreuvoir.BoiteDesMeshes(mangeoire.transform);
            yield return Rejoindre(PlaceDevant(mangeoire.transform, forme, zone, 0.5f), zone, Empeche);
            if (Empeche()) yield break;
            Regarder(mangeoire.transform.position);
            // Le sac penché au-dessus du bac ; les graines coulent.
            Vector3 versBac = APlat(mangeoire.transform.position, mangeoire.transform.position, 0f) - APlat(transform.position, transform.position, 0f);
            versBac = versBac.sqrMagnitude > 0.0001f ? versBac.normalized : transform.forward;
            Vector3 dessus = new Vector3(transform.position.x, mangeoire.HauteurSurface + 0.35f, transform.position.z) + versBac * 0.5f;
            yield return BougerObjet(sac.transform, dessus, Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, versBac, 0.8f)), 0.45f);
            var graines = sac.Graines;
            while (!Empeche() && sac && !sac.Vide && mangeoire.Accepte(graines) && !mangeoire.Pleine(graines))
            {
                float place = mangeoire.Contenu.QuantiteMax(graines, mangeoire.Contenance);
                mangeoire.Ajouter(graines, sac.Retirer(Mathf.Min(reglages.grainesParSecondeEmploye * Time.deltaTime, place)));
                yield return null;
            }
            if (sac && sac.Vide)
            {
                Destroy(sac.gameObject);
                sac = null;
            }
            else if (sac) yield return BougerObjet(sac.transform, null, Quaternion.identity, 0.4f);
        }

        // ───── Les œufs : un panier pris dans le rangement de la tâche (d'office, le coffre du poulailler) ─────

        Panier panier;
        Stockage coffreDuPanier;
        // Où il range ce panier une fois plein (ou quand il n'y a plus d'œufs) : le rangement choisi par le joueur pour la tâche.
        Stockage depotDuPanier;
        public Panier Panier => panier;

        IEnumerator Ramasser(TacheEmploye tache)
        {
            var poulailler = (Poulailler)tache.Lieu;
            // Panier plein : il le range ; pas de panier : il en prend un dans le rangement de la tâche.
            if (panier && panier.Plein)
            {
                yield return RangerPanier();
                yield break;
            }
            if (!panier)
            {
                var coffre = tache.Rangement;
                Panier vide = null;
                if (coffre)
                    for (int i = 0; i < coffre.NombreCases && !vide; i++)
                        if (coffre.Case(i) is Panier p && !p.Plein) vide = p;
                if (!vide)
                {
                    Activite = $"il n'y a pas de panier dans {NomDuRangement(coffre)}";
                    raison = $"Il n'y a pas de panier vide dans {NomDuRangement(coffre)}.";
                    yield return Attendre(2f, Empeche);
                    yield break;
                }
                Activite = $"prend un panier dans {NomDuRangement(coffre)}";
                yield return Rejoindre(coffre.Devant, null, Empeche);
                if (Empeche()) yield break;
                Regarder(coffre.transform.position);
                coffre.Ouvert = true;
                yield return Attendre(0.5f, () => false);
                int place = coffre.CaseDe(vide);
                if (place >= 0)
                {
                    coffre.Remplacer(place, null);
                    vide.Porter(main);
                    panier = vide;
                    coffreDuPanier = coffre;
                    depotDuPanier = tache.Depot;
                }
                yield return Attendre(0.3f, () => false);
                coffre.Ouvert = false;
                yield break;
            }

            // Il ramasse, nid par nid, jusqu'à ce que le panier soit plein. Plein : il va le ranger, revient prendre un panier vide et
            // continue tant qu'il reste des œufs (la boucle de sa journée le ramène ici) ; plus d'œufs : il range le panier et passe à la suite.
            Activite = "ramasse les œufs";
            for (int i = 0; i < poulailler.NombreDeNids && !panier.Plein; i++)
            {
                if (poulailler.OeufsDans(i) == 0) continue;
                var nid = poulailler.Nid(i);
                Vector3 local = poulailler.transform.InverseTransformPoint(nid.position);
                local.z -= 0.9f;
                yield return Rejoindre(poulailler.transform.TransformPoint(local), poulailler, Empeche);
                if (Empeche()) yield break;
                Regarder(nid.position);
                while (!Empeche() && panier && !panier.Plein && poulailler.OeufsDans(i) > 0)
                {
                    yield return Attendre(reglages.secondesParOeufEmploye, Empeche);
                    if (Empeche() || !panier) yield break;
                    GameObject oeuf = null;
                    foreach (var o in poulailler.OeufsDuNid(i)) { oeuf = o; break; }
                    if (!oeuf) break;
                    // Le foin et les plumes écartés, l'œuf vole jusqu'au panier.
                    var couverture = Poulailler.CouvertureDe(oeuf);
                    if (couverture)
                    {
                        couverture.SetParent(null, true);
                        Destroy(couverture.gameObject);
                    }
                    if (poulailler.PrendreOeuf(i, oeuf) && !panier.Recevoir(oeuf)) poulailler.RemettreOeuf(oeuf, i);
                }
            }
        }

        // Il range son panier là où le joueur l'a choisi (le rangement des œufs de la tâche) ; sinon là d'où il l'a pris, ou dans un
        // rangement d'une de ses tâches des œufs ; tous pleins : il le pose à ses pieds.
        IEnumerator RangerPanier()
        {
            var coffre = depotDuPanier && depotDuPanier.CaseLibre >= 0 ? depotDuPanier : coffreDuPanier;
            if (!coffre || coffre.CaseLibre < 0)
            {
                coffre = null;
                foreach (var t in taches)
                    if (t.TypeConnu && t.type == TypeTache.Oeufs)
                    {
                        if (t.Depot && t.Depot.CaseLibre >= 0) { coffre = t.Depot; break; }
                        if (t.Rangement && t.Rangement.CaseLibre >= 0) { coffre = t.Rangement; break; }
                    }
            }
            if (!coffre)
            {
                panier.PoserA(transform.position + transform.right * 0.6f, transform.eulerAngles.y);
                panier = null;
                yield break;
            }
            Activite = $"range son panier dans {NomDuRangement(coffre)}";
            yield return Rejoindre(coffre.Devant, null, () => !Recrute);
            if (!Recrute || !panier) yield break;
            Regarder(coffre.transform.position);
            coffre.Ouvert = true;
            yield return Attendre(0.5f, () => false);
            int place = coffre.CaseLibre;
            if (place >= 0 && panier)
            {
                coffre.Remplacer(place, panier);
                panier = null;
                coffreDuPanier = null;
                depotDuPanier = null;
            }
            yield return Attendre(0.3f, () => false);
            coffre.Ouvert = false;
        }

        static IEnumerator Attendre(float secondes, Func<bool> arreter)
        {
            for (float fin = Time.time + secondes; Time.time < fin && !arreter();) yield return null;
        }

        IEnumerator RemplirSeau(Source source)
        {
            if (!source)
            {
                Activite = "il lui manque une source";
                raison = "Tu ne m'as pas donné de source pour l'eau.";
                yield return Attendre(2f, ArretEau);
                yield break;
            }
            // Comme le joueur : le seau tenu sous le filet de la source, jusqu'à ce qu'il soit plein.
            Activite = "remplit son seau à la source";
            yield return GesteEau(source, () => Seau.EstPlein);
        }

        // Un mini-jeu de l'eau (source, abreuvoir), fait comme le joueur : il se place là où l'on fait le geste, attend
        // que personne ne s'en serve, y amène son seau, s'en sert (le mini-jeu tient le seau et fait couler l'eau) jusqu'à
        // « fini » (ou 40 s au plus), puis reprend son seau.
        IEnumerator GesteEau(PointEauMiniJeu point, Func<bool> fini)
        {
            Vector3 place = point.PlaceDuGeste;
            yield return Rejoindre(place, ZoneDe(place), ArretEau);
            if (ArretEau()) yield break;
            Regarder(point.PointDuGeste);
            string activite = Activite;
            while (!point.Libre && !ArretEau())
            {
                Activite = "attend son tour";
                yield return null;
            }
            Activite = activite;
            if (ArretEau()) yield break;
            point.PoseDepart(Seau, out var position, out var rotation);
            yield return BougerSeau(position, rotation, 0.45f);
            if (ArretEau() || !point.Utiliser(this, Seau))
            {
                yield return BougerSeau(null, Quaternion.identity, 0.4f);
                yield break;
            }
            for (float limite = Time.time + 40f; !ArretEau() && !fini() && Time.time < limite;) yield return null;
            point.Liberer(this);
            yield return BougerSeau(null, Quaternion.identity, 0.45f);
        }

        IEnumerator Verser(Abreuvoir abreuvoir)
        {
            var zone = ZoneDe(abreuvoir.transform.position);
            Activite = $"remplit l'abreuvoir {NomDeZone(zone, dans: true)}";
            // Comme le joueur : le mini-jeu du versement de cet abreuvoir (le jet, les éclaboussures), jusqu'à ce que le
            // seau soit vide ou l'abreuvoir plein.
            var versement = abreuvoir.GetComponentInChildren<Versement>();
            if (versement)
            {
                yield return GesteEau(versement, () => Seau.EstVide || abreuvoir.EstPlein);
                if (zone is Paturage pature) pature.SignalerEau();
                yield break;
            }
            // (Sans mini-jeu sur cet abreuvoir : il verse directement.)
            var forme = abreuvoir.FormeLocale;
            Vector3 place = PlaceDevant(abreuvoir.transform, forme, zone, 0.5f);
            yield return Rejoindre(place, zone, ArretEau);
            if (ArretEau()) yield break;
            Regarder(abreuvoir.transform.position);

            // Le seau au-dessus du bord le plus proche, penché vers le bac.
            float haut = abreuvoir.transform.TransformPoint(0f, forme.max.y, 0f).y;
            Vector3 centre = abreuvoir.transform.TransformPoint(forme.center);
            Vector3 versBac = APlat(centre, transform.position, 0f) - APlat(transform.position, transform.position, 0f);
            versBac = versBac.sqrMagnitude > 0.0001f ? versBac.normalized : transform.forward;
            Vector3 dessus = new Vector3(transform.position.x, haut + 0.25f, transform.position.z) + versBac * 0.55f;
            yield return BougerSeau(dessus, Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, versBac, 0.75f)), 0.45f);
            while (!ArretEau() && !Seau.EstVide && !abreuvoir.EstPlein)
            {
                float debit = Mathf.Min(Seau.DebitRemplissage, abreuvoir.DebitEntree) * Time.deltaTime;
                float sortie = Seau.Vider(debit);
                float entree = abreuvoir.Ajouter(sortie);
                if (entree < sortie) Seau.Remplir(sortie - entree);
                abreuvoir.Agiter(1.5f * Time.deltaTime);
                yield return null;
            }
            if (zone is Paturage paturage) paturage.SignalerEau();
            yield return BougerSeau(null, Quaternion.identity, 0.4f);
        }

        // Le seau va de sa main à « cible » (null : retour dans la main), en « duree » secondes.
        IEnumerator BougerSeau(Vector3? cible, Quaternion rotation, float duree) =>
            BougerObjet(Seau ? Seau.transform : null, cible, rotation, duree);

        // Un objet qu'il tient (seau, sac) va de sa main à « cible » (null : retour dans la main). S'il quitte sa main
        // entre-temps (le joueur le reprend), on le laisse.
        IEnumerator BougerObjet(Transform objet, Vector3? cible, Quaternion rotation, float duree)
        {
            if (!objet) yield break;
            Vector3 depart = objet.position;
            Quaternion rotationDepart = objet.rotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / duree)
            {
                if (!objet || objet.parent != main) yield break;
                float s = Mathf.SmoothStep(0f, 1f, t);
                Vector3 arrivee = cible ?? main.position;
                Quaternion rotationArrivee = cible.HasValue ? rotation : main.rotation;
                objet.SetPositionAndRotation(Vector3.Lerp(depart, arrivee, s), Quaternion.Slerp(rotationDepart, rotationArrivee, s));
                yield return null;
            }
            if (!objet || objet.parent != main) yield break;
            if (cible.HasValue) objet.SetPositionAndRotation(cible.Value, rotation);
            else objet.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        // ───── Se déplacer ─────

        // Jusqu'à « but » (dans « zoneBut », ou dehors si null) : il sort de l'enclos où il est par sa barrière, entre
        // dans celui du but par la sienne, puis y va. « arreter » interrompt le trajet (pas au milieu d'une barrière).
        IEnumerator Rejoindre(Vector3 but, Component zoneBut, Func<bool> arreter)
        {
            var ici = ZoneDe(transform.position);
            if (ici && ici != zoneBut)
            {
                yield return Traverser(ici, true, arreter);
                if (arreter()) yield break;
            }
            if (zoneBut && ZoneDe(transform.position) != zoneBut)
            {
                yield return Traverser(zoneBut, false, arreter);
                if (arreter()) yield break;
            }
            yield return Marcher(but, arreter);
        }

        // Passer la barrière d'un enclos : il l'ouvre si elle est fermée, passe, et la referme derrière lui.
        IEnumerator Traverser(Component zone, bool sortir, Func<bool> arreter)
        {
            if (!Passage(zone, out var barriere, out var dedans, out var dehors)) yield break;
            yield return Marcher(sortir ? dedans : dehors, arreter);
            if (arreter()) yield break;
            bool ouverteParLui = !barriere.Ouverte;
            if (ouverteParLui)
            {
                barriere.Ouvrir();
                yield return Attendre(0.8f, () => false);
            }
            // À travers la barrière ouverte : tout droit.
            yield return MarcherDroit(sortir ? dehors : dedans, () => false, false);
            if (ouverteParLui) barriere.Fermer();
        }

        readonly List<Vector3> chemin = new List<Vector3>();
        // Vrai quand MarcherDroit s'est arrêté devant un obstacle qui n'était pas là au départ.
        bool bloqueEnRoute;
        // Le rayon de son corps pour passer (plus large quand il pousse la brouette).
        float RayonDeMarche => pousse ? 0.55f : 0.35f;
        // Ce qui ne le gêne pas : lui-même (et ce qu'il porte), et la brouette qu'il pousse.
        Transform[] Ignores() => pousse && brouette ? new[] { transform, brouette.transform } : new[] { transform };

        // Jusqu'à « but », en contournant murs, clôtures et bâtiments (voir Chemin). Bloqué en route (une brouette posée,
        // une barrière refermée…), il cherche un autre chemin ; sans chemin, il y va tout droit.
        // ───── Son corps de PNJ (2026-11-23, Benjamin : « arrête de tester avec des mesh, prends un PNJ au hasard ») : habillé d'un vrai PNJ
        // (ApparencePnj), il marche par CorpsPnj comme tous les PNJ (des ORDRES : suivre un chemin, faire face) ; sans apparence (l'ancien
        // employé en capsule), il glisse comme avant. ─────
        CorpsPnj corps;
        bool corpsCherche;
        CorpsPnj Corps
        {
            get
            {
                if (corpsCherche) return corps;
                corpsCherche = true;
                if (GetComponentInChildren<ApparencePnj>(true)) corps = CorpsPnj.De(transform);
                return corps;
            }
        }

        // Le corps suit ces points jusqu'au bout (ou l'ordre d'arrêter, ou 60 s au plus).
        IEnumerator SuivreParLeCorps(IList<Vector3> points, Func<bool> arreter)
        {
            Corps.SuivreChemin(points);
            yield return null;
            for (float limite = Time.time + 60f; !arreter() && !Corps.CheminFini && Time.time < limite;) yield return null;
            if (!Corps.CheminFini) Corps.Arreter();
        }

        IEnumerator Marcher(Vector3 but, Func<bool> arreter)
        {
            but.y = transform.position.y;
            if (Corps)
            {
                yield return MarcherParLeCorps(but, arreter);
                yield break;
            }
            for (int essai = 0; essai < 3 && !arreter(); essai++)
            {
                bool trouve = Chemin.Trouver(transform.position, but, RayonDeMarche, Ignores(), chemin);
                if (!trouve) break;
                bloqueEnRoute = false;
                foreach (var point in chemin.ToArray())
                {
                    yield return MarcherDroit(point, arreter, true, but);
                    if (bloqueEnRoute || arreter()) break;
                }
                if (!bloqueEnRoute) yield break;
            }
            yield return MarcherDroit(but, arreter, false);
        }

        // Avec son corps de PNJ (2026-11-25, Benjamin : « ils montent sur les objets, améliore ça ») : il suit son chemin de près (Precis),
        // autour des objets et des grandes bêtes ; une bête se met devant lui : il s'arrête, attend un peu, et cherche un autre chemin.
        // Toujours bloqué après plusieurs essais : il passe quand même (il ne reste pas coincé).
        IEnumerator MarcherParLeCorps(Vector3 but, Func<bool> arreter)
        {
            Corps.Precis = true;
            const int Essais = 8;
            for (int essai = 0; essai <= Essais && !arreter(); essai++)
            {
                TrouverChemin(but, betes: essai < Essais);
                Corps.SuivreChemin(chemin.ToArray());
                yield return null;
                bool bloque = false;
                float controle = 0f;
                for (float limite = Time.time + 90f; !arreter() && !Corps.CheminFini && Time.time < limite;)
                {
                    if (essai < Essais && Time.time >= controle)
                    {
                        controle = Time.time + 0.2f;
                        Vector3 reste = but - transform.position;
                        reste.y = 0f;
                        if (reste.sqrMagnitude > 1f && BeteDevant()) { bloque = true; break; }
                    }
                    yield return null;
                }
                if (!Corps.CheminFini) Corps.Arreter();
                if (!bloque) yield break;
                yield return Attendre(1f, arreter);
            }
        }

        // Le chemin jusqu'à « but », dans « chemin » : autour des objets et des bêtes ; sinon sans compter les bêtes ; sinon en se faisant
        // plus mince ; en dernier, tout droit.
        void TrouverChemin(Vector3 but, bool betes)
        {
            bool trouve = false;
            if (betes)
            {
                Chemin.BetesGenent = true;
                try { trouve = Chemin.Trouver(transform.position, but, RayonDeMarche, Ignores(), chemin); }
                finally { Chemin.BetesGenent = false; }
            }
            if (!trouve) trouve = Chemin.Trouver(transform.position, but, RayonDeMarche, Ignores(), chemin);
            if (!trouve) trouve = Chemin.Trouver(transform.position, but, 0.28f, Ignores(), chemin);
            if (trouve) return;
            chemin.Clear();
            chemin.Add(but);
        }

        // Une grande bête juste devant lui (et devant la brouette qu'il pousse).
        bool BeteDevant()
        {
            Vector3 avant = Corps.Avant, p = transform.position;
            if (Chemin.BeteA(p + avant * 0.8f, 0.3f)) return true;
            return pousse && (Chemin.BeteA(p + avant * 1.5f, 0.4f) || Chemin.BeteA(p + avant * 2.2f, 0.4f));
        }

        // Tout droit jusqu'à « but ». « surveiller » : il s'arrête si un obstacle lui barre la route (sauf tout près de
        // son but final, souvent contre un bac ou une brouette).
        IEnumerator MarcherDroit(Vector3 but, Func<bool> arreter, bool surveiller, Vector3 butFinal = default)
        {
            if (Corps)
            {
                but.y = transform.position.y;
                yield return SuivreParLeCorps(new[] { but }, arreter);
                yield break;
            }
            Vector3 depart = transform.position;
            while (!arreter())
            {
                // En pleine conversation avec le joueur : il ne part pas (2026-11-18 : embauché, il s'en allait pendant que le joueur
                // choisissait son terrain).
                if (EnConversation) { yield return null; continue; }
                Vector3 ecart = but - transform.position;
                ecart.y = 0f;
                float distance = ecart.magnitude;
                if (distance <= 0.05f) yield break;
                Vector3 direction = ecart / distance;
                Vector3 suivant = transform.position + direction * Mathf.Min(reglages.vitesseEmploye * Time.deltaTime, distance);
                if (surveiller && (transform.position - depart).sqrMagnitude > 0.25f && (butFinal - suivant).sqrMagnitude > 1.5f
                    && !Chemin.Libre(suivant + direction * 0.2f, RayonDeMarche, Ignores()))
                {
                    bloqueEnRoute = true;
                    yield break;
                }
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 360f * Time.deltaTime);
                transform.position = suivant;
                yield return null;
            }
        }

        // Une conversation avec lui est en cours (son dialogue).
        bool EnConversation => DialoguePnj.Parle(transform);

        void Regarder(Vector3 point)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.0001f) return;
            // un vrai PNJ se tourne avec son corps (pas de rotation, pivot doux) ; l'ancien employé, d'un coup
            if (Corps) Corps.FaireFace(direction);
            else transform.rotation = Quaternion.LookRotation(direction);
        }

        // « point », à sa hauteur à lui, reculé de « recul » mètres vers « depuis ».
        Vector3 APlat(Vector3 point, Vector3 depuis, float recul)
        {
            Vector3 vers = depuis - point;
            vers.y = 0f;
            Vector3 resultat = point + (vers.sqrMagnitude > 0.0001f ? vers.normalized * recul : Vector3.zero);
            resultat.y = transform.position.y;
            return resultat;
        }

        // Où se tenir pour s'en servir : à « recul » mètres d'un des quatre côtés de l'objet (bac, râtelier), dans sa
        // zone, le plus près de lui.
        Vector3 PlaceDevant(Transform t, Bounds forme, Component zone, float recul)
        {
            Vector3 centre = t.TransformPoint(forme.center);
            Vector3 meilleure = APlat(centre, transform.position, 1f + recul);
            float meilleureDistance = float.MaxValue;
            foreach (var cote in new[] { t.forward * (forme.extents.z + recul), -t.forward * (forme.extents.z + recul),
                         t.right * (forme.extents.x + recul), -t.right * (forme.extents.x + recul) })
            {
                Vector3 place = centre + cote;
                place.y = transform.position.y;
                if (zone && !Contient(zone, place)) continue;
                float distance = (place - transform.position).sqrMagnitude;
                // une place occupée (un bac, un mur ; et, s'il pousse, là où irait la brouette) ne sert que s'il n'y en a pas d'autre
                // (2026-11-25 : dans un box, il choisissait le coin du bac d'eau)
                if (!PlaceLibre(place) || (pousse && !PlaceLibre(place - cote.normalized * 0.9f))) distance += 100000f;
                if (distance < meilleureDistance)
                {
                    meilleureDistance = distance;
                    meilleure = place;
                }
            }
            return meilleure;
        }

        // On peut s'y tenir : rien de solide, et pas dans un bac (creux : son milieu ne touche rien).
        bool PlaceLibre(Vector3 place)
        {
            foreach (var a in Abreuvoir.Tous)
            {
                if (!a || (a.transform.position - place).sqrMagnitude > 25f) continue;
                var f = a.FormeLocale;
                Vector3 local = a.transform.InverseTransformPoint(place);
                if (f.size.y > 0.3f && Mathf.Abs(local.x - f.center.x) < f.extents.x && Mathf.Abs(local.z - f.center.z) < f.extents.z) return false;
            }
            return Chemin.Libre(place, 0.28f, Ignores());
        }

        // ───── Les enclos (pâturages, poulaillers) ─────

        // L'enclos (poulailler, box à cheval, sinon pâturage) qui contient cette position (null : aucun).
        public static Component ZoneDe(Vector3 position)
        {
            foreach (var poulailler in Poulailler.Tous) if (poulailler.Contient(position)) return poulailler;
            var box = BoxCheval.Contenant(position);
            if (box) return box;
            return Paturage.Contenant(position);
        }

        // Les quatre coins d'un enclos, au sol (pour l'entourer sur la vue du ciel du PC).
        public static Vector3[] Coins(Component zone)
        {
            Vector2 taille = zone switch
            {
                Paturage p => p.Taille,
                Poulailler q => q.Taille,
                BoxCheval b => b.Taille,
                _ => Vector2.zero,
            };
            var t = zone.transform;
            float x = taille.x / 2f, z = taille.y / 2f;
            return new[] { t.TransformPoint(-x, 0f, -z), t.TransformPoint(x, 0f, -z), t.TransformPoint(x, 0f, z), t.TransformPoint(-x, 0f, z) };
        }

        public static bool Contient(Component zone, Vector3 position) => zone switch
        {
            Paturage p => p.Contient(position),
            Poulailler q => q.Contient(position),
            BoxCheval b => b.Contient(position),
            _ => false,
        };

        // Sa barrière (ou la porte du box), le point juste devant (dedans) et juste derrière (dehors). Faux : pas de barrière.
        static bool Passage(Component zone, out IPassage barriere, out Vector3 dedans, out Vector3 dehors)
        {
            dedans = dehors = Vector3.zero;
            barriere = null;
            switch (zone)
            {
                case Paturage p:
                    var b = p.BarriereDeLaPorte;
                    if (!b) return false;
                    barriere = b;
                    dedans = p.DevantLaBarriere(b, 1.5f);
                    dehors = p.DerriereLaBarriere(b, 1.5f);
                    return true;
                case Poulailler q:
                    if (!q.Barriere) return false;
                    barriere = q.Barriere;
                    dedans = q.DevantLaBarriere;
                    dehors = q.DerriereLaBarriere;
                    return true;
                case BoxCheval box:
                    if (!box.Porte) return false;
                    barriere = box.Porte;
                    dedans = box.DevantLaPorte;
                    dehors = box.DerriereLaPorte;
                    return true;
                default:
                    return false;
            }
        }

        // « Box 1 » (l'objet s'appelle « Box1 » dans l'écurie).
        static string NomDeBox(BoxCheval b) => b.name.StartsWith("Box") ? ("Box " + b.name.Substring(3).Trim()).Trim() : b.name;

        // Le nom d'une zone pour le menu (« le terrain niveau 1 », « Poulailler « PoulaillerPetit » ») ; avec
        // « dans » devant pour une phrase (« remplit l'abreuvoir dans le terrain niveau 1 »).
        public static string NomDeZone(Component zone, bool dans = false) => zone switch
        {
            Paturage p => dans ? $"dans {p.NomAffiche}" : p.NomAffiche,
            Poulailler q => dans ? $"dans le poulailler « {q.name} »" : $"Poulailler « {q.name} »",
            BoxCheval b => dans ? $"dans le {NomDeBox(b).ToLowerInvariant()}" : NomDeBox(b),
            _ => "",
        };
    }
}
