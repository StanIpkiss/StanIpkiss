using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE RACKET D'UNE BOUTIQUE : LA SCÈNE (validée par Benjamin le 2026-11-29, ClansMecaniques.md ; « l'IA est trop lente, trop calme ; fais
    // quelque chose de propre »). Les hommes du clan du quartier sont PRESSÉS ET SÛRS D'EUX (marche `allure`, ils courent dès que ça chauffe,
    // ils regardent toujours quelqu'un). Une boutique, un RacketClan :
    //  1. L'ARRIVÉE (Lancer) : leur voiture arrive par la rue et s'arrête net devant la boutique ; ils descendent et entrent d'un pas rapide.
    //     Dès qu'ils arrivent, son employé lui écrit sur le téléphone ; il a `secondesPourVenir` (1 min) pour venir à la boutique.
    //  2. LES RÔLES, visibles : le CHEF se plante au comptoir face à l'employé ; le GROS BRAS se colle à l'employé ; le GUETTEUR reste à la
    //     porte et fixe le joueur.
    //  3. LE FACE-À-FACE : le joueur entre (à `distanceFaceAFace` du chef) : le chef se tourne vers lui et parle (dialogue, carte Si…
    //     « racket_demande ») : « Je paie. » (racket_payer : ils repartent ; la part chaque semaine, prise dans la caisse) ; « Sortez de ma
    //     boutique. » (racket_tenir_tete : il est assez connu (`renommeeTenirTete`) ou son employé est armé → ils reculent : « On reviendra » ;
    //     sinon → « T'aurais pas dû dire ça » et la bagarre) ; « Je ne paierai rien. » (racket_refuser : la bagarre). Sans réponse, la TENSION
    //     monte toute seule (`secondesAvantExplosion`) : le gros bras bouscule l'employé, le guetteur s'approche du joueur, puis la bagarre.
    //     Le joueur n'est pas venu dans la minute : ils harcèlent l'employé, puis le chef vide la caisse et ils repartent.
    //  4. LA BAGARRE (le joueur refuse, ou frappe l'un d'eux à N'IMPORTE quel moment) : ils foncent TOUS, en courant, jusqu'au K.O. ; tous au
    //     sol : DÉFENDU (renommée + `renommeeDefense`, ses employés plus fidèles ; le clan s'en souviendra : `humiliations`) ; le joueur au sol :
    //     le chef vide la caisse et ils repartent.
    //  5. L'EMPLOYÉ ARMÉ (sa loyauté le permet ; le joueur lui donne une de ses armes, CommerceAVendre.DonnerArme) : il sort son arme (un objet dans sa main, en attendant le pack d'armes),
    //     tout le monde se fige, le chef : « Doucement… On repassera quand ton patron sera là » (s'il est là ; sinon le joueur est prévenu), ils
    //     reculent et repartent.
    // LES FOX NE RACKETTENT JAMAIS (2026-11-29, Benjamin : « les Fox ne vont jamais aller voir les boutiques et demander de l'argent ; on
    // n'en a jamais parlé ; il faut l'enlever ») : seuls les Hill et les Reed ; une boutique dans le quartier des Fox n'a pas de racket.
    // Le journal (Logs/Tests/achat_commerce.txt) mesure : l'arrivée, le temps jusqu'au face-à-face, la tension, la bagarre.
    // Pas encore : le vrai message sur le téléphone (une annonce pour l'instant), un homme qui s'en prend à l'employé pendant la bagarre, le
    // retour « plus nombreux » après une humiliation, les vraies armes, la carte principale, le respect chez le clan.
    //  SOUS LA MENACE (2026-11-30, Benjamin : « quand on a l'arme en main et qu'on vise un clan, des options avec la molette : intimider…
    //  à la Red Dead » ; options choisies : « Intimider », « Ordonner de partir ») : le joueur tient l'un d'eux en joue (Menace) : ils ne
    //  parlent plus et la tension s'arrête ; « Ordonner de partir » : ils s'en vont (« On reviendra. ») ; « Intimider » : selon sa renommée
    //  (`chanceIntimider` + renommée), ils détalent humiliés (renommée + `renommeeIntimider`), sinon ça explose (la bagarre).
    // (audit 2026-12-02) Une menace sur son commerce (IMenaceCommerce, inscrite dans MenacesCommerce) : le commerce ne connaît pas les clans.
    public class RacketClan : MonoBehaviour, IMenacable, IMenaceCommerce
    {
        public enum Etat { Calme, Arrivent, EnPlace, FaceAFace, Bagarre, Repartent, Paye, Defendu, Puni, Recules, Braquage, Fusillade }
        // ce que le chef a à dire quand il aborde le joueur (une carte Si… de son dialogue par cas)
        public enum Replique { Aucune, Demande, Recule, Enerve, ReculeArme }

        [SerializeField] CommerceAVendre commerce;
        [Tooltip("Les hommes du clan : le chef, le gros bras, le guetteur (vrais personnages ; créés par la scène d'essai).")]
        [SerializeField] GameObject[] hommes;
        [Tooltip("Leur voiture (prefab, avec un VehiculeAMoteur : PickUp4x4). Vide : ils arrivent à pied.")]
        [SerializeField] GameObject voiture;
        [Tooltip("D'où arrive leur voiture (sur la route, au bout de la rue).")]
        [SerializeField] Transform arrivee;
        // (2026-11-30) PLUS UTILISÉS : l'arme de l'employé (et celles du clan) passe par ArmePnj, le modèle du pistolet du joueur
        // (ReglagesRanch.prefabPistolet). Gardés pour ne pas casser la scène d'essai qui les remplit.
        [HideInInspector, SerializeField] GameObject armeEmploye;
        [HideInInspector, SerializeField] Vector3 priseArmePosition = new Vector3(0.02f, 0.06f, 0.04f);
        [HideInInspector, SerializeField] Vector3 priseArmeRotation = new Vector3(0f, 90f, 90f);

        [Header("Leur allure")]
        [Tooltip("Leur vitesse de marche (m/s ; un habitant : 1,35). Ils courent dès que ça chauffe.")]
        [Min(0.5f)] public float allure = 2.1f;
        [Min(1f)] public float vitesseVoiture = 9f;

        [Header("Le face-à-face")]
        [Min(0)] public int partParSemaine = 50;
        [Tooltip("Le joueur à cette distance du chef (m) : le face-à-face commence.")]
        [Min(2f)] public float distanceFaceAFace = 7f;
        [Tooltip("Sans réponse du joueur, secondes avant que ça explose (la tension monte toute seule).")]
        [Min(4f)] public float secondesAvantExplosion = 18f;
        [Tooltip("La renommée qu'il faut pour qu'un « Sortez de ma boutique » les fasse reculer (sans employé armé). FICTIF.")]
        [Range(0f, 100f)] public float renommeeTenirTete = 30f;
        // (2026-11-29, Benjamin : « dès que les clans arrivent pour racketter, l'employé envoie un message au joueur ; pendant 1 minute, si
        // le joueur n'est pas venu à la boutique, il s'est fait racketter, et le clan part »)
        [Tooltip("Secondes, à partir du message de l'employé (leur arrivée), pour que le joueur vienne à la boutique ; passé ce temps : ils prennent la caisse et repartent.")]
        [Min(5f)] public float secondesPourVenir = 60f;
        [Tooltip("Renommée gagnée quand le joueur les met tous au sol.")]
        [Min(0f)] public float renommeeDefense = 1f;

        // (2026-11-30, Benjamin : « ma renommée est à zéro, comment ça se fait qu'ils partent ? il faudrait un échange, de la tension » ;
        // choisi : le BRAS DE FER et des phrases courtes à l'écran)
        // (2026-11-30, étape 2 du plan, Benjamin : « ils me calculent pas alors que je suis à côté ; on a l'impression c'est robotisé, ils ont
        // une tâche ; il faut que ce soit naturel ») : à TOUT moment de leur venue, ils remarquent le joueur et viennent à lui
        [Header("Ils te remarquent")]
        [Tooltip("Le joueur à moins de ça (m) de l'un d'eux (descendus de voiture) : ils s'arrêtent, se tournent vers lui, le chef vient lui parler.")]
        [Min(2f)] public float distanceRemarque = 8f;
        [Tooltip("Le chef s'arrête à cette distance (m) du joueur pour lui faire sa demande ; ses hommes se placent de chaque côté, un peu en retrait.")]
        [Min(1f)] public float distanceParole = 2.2f;
        [Tooltip("Le joueur s'en va plus loin que ça (m) avant d'avoir répondu : ils reprennent leur place dans la boutique (et la minute compte de nouveau).")]
        [Min(8f)] public float distancePerdu = 20f;

        [Header("Sous la menace : le bras de fer (le joueur les tient en joue)")]
        [Tooltip("« Ordonner de partir » ne marche qu'à partir de cette renommée ; en dessous, ils refusent et avancent. FICTIF.")]
        [Range(0f, 100f)] public float renommeeOrdonner = 25f;
        [Tooltip("« Intimider » : la chance = renommée ÷ cette valeur (0 de renommée : aucune chance ; à cette renommée : sûr). Raté : ils avancent plus vite.")]
        [Min(1f)] public float renommeeIntimiderSur = 60f;
        [Tooltip("Renommée gagnée quand l'intimidation marche.")]
        [Min(0f)] public float renommeeIntimider = 1f;
        [Tooltip("Tenus en joue sans céder : toutes les tant de secondes, ils avancent d'un pas vers le joueur (plus vite une fois énervés).")]
        [Min(0.5f)] public float secondesParPas = 2.4f;
        [Tooltip("La longueur d'un pas (m).")]
        [Min(0.2f)] public float longueurPas = 0.9f;
        [Tooltip("Le chef arrive à cette distance (m) du joueur : il se jette sur lui, c'est la bagarre (le joueur garde son arme en main).")]
        [Min(0.8f)] public float distanceDesarmer = 1.7f;

        // LA RENOMMÉE SE SENT (2026-11-30, Benjamin : « il faut vraiment sentir la différence de quand tu as de la renommée et quand tu n'en
        // as pas » ; choisi : leur ATTITUDE en le voyant, le BRAS DE FER arme au poing, et ils viennent BEAUCOUP MOINS SOUVENT au-dessus d'un
        // seuil ; pas leurs paroles ni la somme). Une ligne par palier de renommée (Inconnu, Un nom, Quelqu'un, Une figure, Le boss :
        // seuils dans ReglagesRanch > Renommée). Les valeurs sont des PROPOSITIONS, à juger en jeu.
        [System.Serializable]
        public class Attitude
        {
            public string palier;
            [Tooltip("En le voyant, ils hésitent tant de secondes (ses hommes regardent le chef) avant que le chef vienne à lui.")]
            [Min(0f)] public float hesitation;
            [Tooltip("Le chef s'arrête plus loin de lui : `distanceParole` + tant de mètres.")]
            [Min(0f)] public float distanceEnPlus;
            [Tooltip("Ses deux hommes viennent l'encadrer (sinon ils restent où ils sont et le regardent).")]
            public bool encadrent = true;
            [Tooltip("Sans réponse, ils lui mettent la pression : le gros bras vient le coller, le guetteur s'approche.")]
            public bool pressent = true;
            [Tooltip("Sans réponse, la tension monte à cette vitesse (1 : `secondesAvantExplosion` ; 0,5 : deux fois plus lentement).")]
            [Min(0f)] public float tension = 1f;
            [Tooltip("Tenus en joue : 1 ils avancent pas à pas, 0 ils tiennent leur place, −1 ils reculent pas à pas (puis attendent sa décision).")]
            [Range(-1, 1)] public int pasEnJoue = 1;
            [Tooltip("Tenus en joue : le temps entre deux pas = `secondesParPas` × ceci.")]
            [Min(0.2f)] public float rythmeDesPas = 1f;
        }

        public Attitude[] attitudes =
        {
            new Attitude { palier = "Inconnu",    hesitation = 0f,   distanceEnPlus = 0f,   encadrent = true,  pressent = true,  tension = 1f,   pasEnJoue = 1,  rythmeDesPas = 1f },
            new Attitude { palier = "Un nom",     hesitation = 0.6f, distanceEnPlus = 0f,   encadrent = true,  pressent = false, tension = 0.8f, pasEnJoue = 1,  rythmeDesPas = 1.6f },
            new Attitude { palier = "Quelqu'un",  hesitation = 1.2f, distanceEnPlus = 0.8f, encadrent = false, pressent = false, tension = 0.6f, pasEnJoue = 0,  rythmeDesPas = 1f },
            new Attitude { palier = "Une figure", hesitation = 2f,   distanceEnPlus = 1.5f, encadrent = false, pressent = false, tension = 0.4f, pasEnJoue = -1, rythmeDesPas = 1f },
            new Attitude { palier = "Le boss",    hesitation = 2.5f, distanceEnPlus = 1.8f, encadrent = false, pressent = false, tension = 0.3f, pasEnJoue = -1, rythmeDesPas = 0.6f },
        };
        [Tooltip("Tenus en joue, quand ils reculent : au plus tant de pas en arrière ; puis ils s'arrêtent et attendent (ils ne partent que si le joueur les intimide ou leur ordonne de partir).")]
        [UnityEngine.Serialization.FormerlySerializedAs("pasAvantDePartir")]
        [Min(1)] public int pasDeReculMax = 2;
        [Tooltip("À partir de cette renommée, ils viennent beaucoup moins souvent (la visite de la semaine). PROPOSITION.")]
        [Range(0f, 100f)] public float renommeeMoinsSouvent = 60f;
        [Tooltip("Au-dessus de ce seuil, la chance qu'ils viennent dans la semaine (en dessous : ils viennent toujours).")]
        [Range(0f, 1f)] public float chanceVisiteAuDessus = 0.25f;

        // L'attitude d'après la renommée du joueur maintenant.
        public Attitude AttitudeActuelle
        {
            get
            {
                if (attitudes == null || attitudes.Length == 0) return new Attitude();
                return attitudes[Mathf.Clamp(Renommee.PalierDe(RenommeeJoueur), 0, attitudes.Length - 1)];
            }
        }

        // La chance qu'ils viennent cette semaine, d'après sa renommée.
        public float ChanceVisite => RenommeeJoueur >= renommeeMoinsSouvent ? chanceVisiteAuDessus : 1f;

        // LA VISITE DE LA SEMAINE : s'il paie, ils prennent leur part ; sinon, ils viennent (toujours, ou au-dessus du seuil de renommée,
        // `chanceVisiteAuDessus`). Pas encore appelé par le calendrier du jeu (À FAIRE 9) : le bouton de l'essai.
        public bool VisiteDeLaSemaine()
        {
            if (!mains) mains = FindAnyObjectByType<Mains>();
            if (EtatActuel == Etat.Paye) { SemainePayee(); return false; }
            float chance = ChanceVisite;
            bool viennent = Random.value < chance;
            Noter($"la visite de la semaine : renommée {RenommeeJoueur:0}, chance {chance * 100f:0} % : {(viennent ? "ILS VIENNENT" : "ils ne viennent pas")}");
            if (viennent) Lancer();
            return viennent;
        }

        // ARMÉS (2026-11-30, Benjamin : « arme aussi ceux qui rackettent ; dans tous les cas ils sont armés et ils braquent avec ; ce qui change
        // avec la renommée, c'est quand ils sont intimidés et quand ils peuvent tirer ; l'employé armé doit pouvoir se défendre ; je veux
        // voir une situation où ça dégénère ») : chaque homme a une arme (ArmePnj). Seuils PROPOSÉS :
        //  - sous `renommeeIlsTirent` : ils braquent, et TIRENT LES PREMIERS (face à l'employé armé, ou tenus en joue par le joueur) ;
        //  - entre les deux : ils braquent, mais ne tirent jamais les premiers (ils ripostent) ;
        //  - à partir de `renommeeIlsCedent` : intimidés, ils ne sortent pas leurs armes ; un coup de feu : ils s'enfuient.
        // Un coup de feu près d'eux (le joueur, l'employé, eux) : la FUSILLADE (Fusillade).
        [Header("Armés : quand ils braquent, quand ils tirent")]
        [Tooltip("Les hommes du clan ont une arme : ils la sortent pour braquer, et tirent quand ça dégénère.")]
        public bool hommesArmes = true;
        [Tooltip("Sous cette renommée, ils tirent LES PREMIERS (braqués par l'employé, ou tenus en joue par le joueur). PROPOSITION.")]
        [Range(0f, 100f)] public float renommeeIlsTirent = 30f;
        [Tooltip("À partir de cette renommée, ils ne sortent pas leurs armes (intimidés) et s'enfuient au premier coup de feu. Entre les deux : ils braquent mais ne tirent pas les premiers. PROPOSITION.")]
        [Range(0f, 100f)] public float renommeeIlsCedent = 60f;
        [Tooltip("Braqués par l'employé armé : le face-à-face des armes dure tant de secondes, puis ça se décide (ils tirent, ou ils partent).")]
        [Min(0.5f)] public float secondesBraquage = 4f;
        [Tooltip("Tenus en joue par le joueur, sous `renommeeIlsTirent` : au bout de tant de secondes, ils ouvrent le feu.")]
        [Min(0.5f)] public float secondesAvantDeTirer = 6f;
        public string[] phrasesBraquent = { "Pose ça.", "Doucement…", "Fais pas le con." };
        public string[] phrasesFeu = { "Descendez-le !", "Allez-y !" };

        [Header("Leurs phrases, tenus en joue (courtes, en bas de l'écran ; traduites dans anglais.txt)")]
        public string[] phrasesEnJoue = { "Baisse ça, gamin.", "Tu sais même pas t'en servir.", "Range ça avant de te blesser." };
        public string[] phrasesAvancent = { "Allez. Donne-moi ça.", "T'oseras pas.", "Regarde-moi. T'oseras pas." };
        public string[] phrasesRefus = { "Et sinon quoi ?", "On bouge pas d'ici.", "C'est toi qui vas partir." };
        public string[] phrasesIntimiderRate = { "T'as pas les tripes.", "Tu trembles, là." };
        public string[] phrasesPartent = { "D'accord, d'accord… On s'en va.", "Calme-toi. On repassera." };
        public string[] phrasesDetalent = { "OK ! OK ! On se casse !", "Il est fou, on y va !" };
        public string phraseDesarme = "Donne-moi ça !";
        public string phraseBaisse = "Voilà. Sois raisonnable.";

        public Etat EtatActuel { get; private set; }
        public Replique ARepliquer { get; private set; }
        public Clan Clan => commerce ? commerce.clanDuQuartier : Clan.Hill;
        public CommerceAVendre Commerce => commerce;
        public float Tension { get; private set; }
        // Le temps qu'il reste au joueur pour venir avant qu'ils vident la caisse (l'essai l'affiche ; 0 hors de l'attente).
        public float SecondesRestantes => EtatActuel == Etat.Arrivent || EtatActuel == Etat.EnPlace ? Mathf.Max(0f, finPourVenir - Time.time) : 0f;
        public int Humiliations { get; private set; }
        // les Fox ne rackettent pas : pas de racket dans leur quartier
        public bool Possible => Clan == Clan.Hill || Clan == Clan.Reed;

        // les hommes venus cette fois (même en train de repartir : une bagarre les prend tous) ; [0] le chef, [1] le gros bras, [2] le guetteur
        readonly List<Transform> enJeu = new List<Transform>();
        Transform Chef => enJeu.Count > 0 ? enJeu[0] : null;
        Transform GrosBras => enJeu.Count > 1 ? enJeu[1] : null;
        Transform Guetteur => enJeu.Count > 2 ? enJeu[2] : null;
        VehiculeAMoteur auto;
        readonly List<Transform> sieges = new List<Transform>();
        Transform mainGauche, mainDroite;
        float debut, finPourVenir;
        bool bagarre;
        Mains mains;
        Joueur joueur;

        public static readonly List<RacketClan> Tous = new List<RacketClan>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => Tous.Clear();
        void Awake() { if (!commerce) commerce = GetComponent<CommerceAVendre>(); Tous.Add(this); Menace.Inscrire(this); MenacesCommerce.Inscrire(this); }
        void OnDestroy() { Tous.Remove(this); Menace.Retirer(this); MenacesCommerce.Retirer(this); }

        // Au calme : pas de visite en cours (personne n'est venu, ou c'est fini : payé, défendu, puni, reculé).
        public bool AuCalme => EtatActuel == Etat.Calme || EtatActuel == Etat.Paye || EtatActuel == Etat.Defendu || EtatActuel == Etat.Puni || EtatActuel == Etat.Recules;
        // (IMenaceCommerce) une visite en cours : les clients ne viennent pas, ceux qui sont là s'enfuient
        public bool MenaceEnCours => !AuCalme;

        // ───── Sous la menace (l'arme du joueur sur l'un d'eux) ─────

        // L'un d'eux est-il tenu en joue ? (aussi : le joueur vise avec son arme, assez près, même pas pile sur l'un d'eux ; 2026-11-30, « j'étais
        // en train de viser et le dialogue apparaît et coupe tout le gameplay »)
        bool TenusEnJoue
        {
            get
            {
                if (Pistolet.JoueurVise && DistanceJoueur(Chef) < 15f) return true;
                foreach (var h in enJeu) if (h && Menace.EstVise(h)) return true;
                return false;
            }
        }

        public void OptionsSousLaMenace(Transform vise, Mains lesMains, List<ActionColonne> options)
        {
            if (De(vise) != this || bagarre) return;
            if (EtatActuel != Etat.Arrivent && EtatActuel != Etat.EnPlace && EtatActuel != Etat.FaceAFace && EtatActuel != Etat.Braquage) return;
            var h = vise.GetComponentInParent<HommeDeMain>();
            if (h && (h.AuSol || h.Assis)) return;
            options.Add(new ActionColonne { nom = "Intimider", agir = () => Intimider(lesMains) });
            options.Add(new ActionColonne { nom = "Ordonner de partir", agir = OrdonnerDePartir });
        }

        float RenommeeJoueur => mains ? Renommee.ValeurDe(mains) : 0f;

        // Le chef (ou un autre debout) dit une phrase courte, en bas de l'écran (pas de conversation : le jeu continue).
        void DireCourt(string phrase)
        {
            var qui = Chef && !Chef.GetComponent<HommeDeMain>().AuSol ? Chef : null;
            if (!qui) foreach (var h in enJeu) if (h && !h.GetComponent<HommeDeMain>().AuSol) { qui = h; break; }
            if (!qui || string.IsNullOrEmpty(phrase)) return;
            SousTitre.Dire(ProfilPnj.NomDe(qui), phrase);
            Noter($"{ProfilPnj.NomDe(qui)} : « {phrase} »");
        }

        static string AuHasard(string[] phrases) => phrases == null || phrases.Length == 0 ? null : phrases[Random.Range(0, phrases.Length)];

        // « Intimider » : la chance = renommée ÷ `renommeeIntimiderSur` (0 de renommée : aucune) ; raté : ils se moquent et avancent, plus vite.
        void Intimider(Mains lesMains)
        {
            if (lesMains) mains = lesMains;
            float chance = Mathf.Clamp01(RenommeeJoueur / renommeeIntimiderSur);
            if (Random.value >= chance)
            {
                Noter($"le joueur les intimide, arme au poing : RATÉ (renommée {RenommeeJoueur:0}, chance {chance * 100f:0} %) : ils avancent");
                DireCourt(AuHasard(phrasesIntimiderRate));
                enerves = true;
                prochainPas = Time.time + 0.4f;
                return;
            }
            StopAllCoroutines();
            brasDeFer = false;
            EtatActuel = Etat.Recules;
            ARepliquer = Replique.Aucune;
            Humiliations++;
            if (mains && renommeeIntimider > 0f) Renommee.Changer(mains, renommeeIntimider);
            Noter($"le joueur les intimide, arme au poing : ils détalent (chance {chance * 100f:0} %, renommée +{renommeeIntimider:0}, humiliation n° {Humiliations})");
            DireCourt(AuHasard(phrasesDetalent));
            StartCoroutine(Repartir(true));
        }

        // « Ordonner de partir » : seulement à partir de `renommeeOrdonner` ; en dessous, ils refusent et avancent d'un pas.
        void OrdonnerDePartir()
        {
            if (RenommeeJoueur < renommeeOrdonner)
            {
                Noter($"le joueur leur ordonne de partir, arme au poing : REFUS (renommée {RenommeeJoueur:0} < {renommeeOrdonner:0}) : ils avancent");
                DireCourt(AuHasard(phrasesRefus));
                prochainPas = Time.time + 0.4f;
                return;
            }
            StopAllCoroutines();
            brasDeFer = false;
            EtatActuel = Etat.Recules;
            Noter($"le joueur leur ordonne de partir, arme au poing : ils s'en vont (renommée {RenommeeJoueur:0})");
            DireCourt(AuHasard(phrasesPartent));
            StartCoroutine(Repartir());
        }

        // ───── Le bras de fer : tenus en joue, ils ne cèdent pas ; ils avancent pas à pas vers le joueur ─────
        bool brasDeFer, enerves, brasDeFerArme, tirentLesPremiers;
        float prochainPas, debutBrasDeFer;
        Attitude attitudeEnJoue = new Attitude();
        int pas;

        // Une image de la boucle du face-à-face pendant qu'ils sont tenus en joue ; vrai : la bagarre a commencé (désarmé).
        bool BrasDeFer()
        {
            if (!joueur) return false;
            if (!brasDeFer)
            {
                brasDeFer = true;
                enerves = false;
                pas = 0;
                attitudeEnJoue = AttitudeActuelle;
                prochainPas = Time.time + secondesParPas * attitudeEnJoue.rythmeDesPas;
                foreach (var h in enJeu) { var c = Corps(h); if (c && h) { c.Arreter(); c.FaireFace(joueur.transform.position - h.position); } }
                string sens = attitudeEnJoue.pasEnJoue > 0 ? "ils avanceront" : attitudeEnJoue.pasEnJoue == 0 ? "ils tiennent leur place" : "ils reculeront";
                Noter($"tenus en joue : le bras de fer commence (renommée {RenommeeJoueur:0}, {attitudeEnJoue.palier} : {sens})");
                // ceux qui reculent ne le narguent pas (« Baisse ça, gamin. » serait incohérent) : ils se taisent
                if (attitudeEnJoue.pasEnJoue >= 0) DireCourt(AuHasard(phrasesEnJoue));
                // ARMÉS (2026-11-30) : sous `renommeeIlsCedent`, ils sortent leurs armes et le braquent aussi ; sous `renommeeIlsTirent`, ils
                // tireront les premiers au bout de `secondesAvantDeTirer`
                float renommee = RenommeeJoueur;
                brasDeFerArme = hommesArmes && renommee < renommeeIlsCedent;
                tirentLesPremiers = brasDeFerArme && renommee < renommeeIlsTirent;
                debutBrasDeFer = Time.time;
                if (brasDeFerArme) foreach (var h in Debouts()) ArmeDe(h).Braquer(joueur.transform);
                Noter(brasDeFerArme ? $"ils sortent leurs armes et le braquent{(tirentLesPremiers ? $" : ils tireront dans {secondesAvantDeTirer:0} s s'il ne fait rien" : " (sans tirer les premiers)")}"
                                    : "intimidés : ils ne sortent pas leurs armes");
            }
            foreach (var h in enJeu) { var c = Corps(h); if (c && h && c.Arrive) c.FaireFace(joueur.transform.position - h.position); }
            if (tirentLesPremiers && Time.time - debutBrasDeFer >= secondesAvantDeTirer)
            {
                DireCourt(AuHasard(phrasesFeu));
                Fusillade($"tenus en joue {secondesAvantDeTirer:0} s : ils tirent les premiers (renommée {RenommeeJoueur:0} < {renommeeIlsTirent:0})");
                return true;
            }
            // armés, ils ne se jettent pas sur lui : ils s'arrêtent tout près, l'arme sur lui
            if (brasDeFerArme && DistanceJoueur(Chef) <= distanceDesarmer + 0.3f) return false;
            if (DistanceJoueur(Chef) <= distanceDesarmer)
            {
                // il arrive sur le joueur : il se jette sur lui, la bagarre ; L'ARME RESTE DANS SA MAIN (2026-11-30, Benjamin : « le joueur a
                // l'arme en main et il prend direct ses poings ; je ne veux pas : son arme reste ») : plus de désarmement forcé
                DireCourt(phraseDesarme);
                brasDeFer = false;
                Bagarre("le chef se jette sur lui (l'arme reste en main)");
                return true;
            }
            if (Time.time < prochainPas) return false;
            pas++;
            // (renommée) le sens des pas : un raté d'intimidation ou un ordre refusé les énerve, et les fait avancer même s'ils tenaient
            int sensPas = attitudeEnJoue.pasEnJoue;
            if (enerves && sensPas == 0) sensPas = 1;
            prochainPas = Time.time + secondesParPas * attitudeEnJoue.rythmeDesPas * (enerves ? 0.55f : 1f);
            if (sensPas == 0)
            {
                Noter($"bras de fer : ils tiennent leur place, le chef à {DistanceJoueur(Chef):0.0} m ({attitudeEnJoue.palier})");
                return false;
            }
            if (sensPas < 0 && pas > pasDeReculMax)
            {
                // (2026-11-30, Benjamin : « il faut que le joueur puisse quand il veut ; là, c'est lui qui décide de partir ») : assez
                // reculé, ils ne partent PAS d'eux-mêmes : ils s'arrêtent, face à lui, et attendent ce qu'il va faire (Intimider, Ordonner)
                if (pas == pasDeReculMax + 1) Noter($"bras de fer : ils ont reculé de {pasDeReculMax} pas, ils s'arrêtent et attendent ({attitudeEnJoue.palier})");
                return false;
            }
            // un pas vers le joueur (ou en arrière ; marche, sans courir), chacun garde sa place autour du chef
            Vector3 vers = Vector3.ProjectOnPlane(joueur.transform.position - Chef.position, Vector3.up);
            float avance = sensPas > 0 ? Mathf.Min(longueurPas, Mathf.Max(0f, vers.magnitude - distanceDesarmer + 0.2f)) : -longueurPas;
            Vector3 decalage = vers.normalized * avance;
            foreach (var h in enJeu)
            {
                var c = Corps(h);
                var hm = h ? h.GetComponent<HommeDeMain>() : null;
                if (!c || !hm || hm.AuSol) continue;
                c.Courir(false);
                c.AllureMarche = 1.1f;
                c.AllerA(h.position + decalage, joueur.transform.position - h.position);
            }
            if (sensPas > 0 && pas % 2 == 1) DireCourt(AuHasard(phrasesAvancent));
            Noter($"bras de fer : ils {(sensPas > 0 ? "avancent" : "reculent")} d'un pas ({Mathf.Abs(avance):0.0} m), le chef à {DistanceJoueur(Chef):0.0} m{(enerves ? ", énervés" : "")} ({attitudeEnJoue.palier})");
            return false;
        }

        // Le joueur baisse son arme pendant le bras de fer.
        void FinBrasDeFer()
        {
            if (!brasDeFer) return;
            brasDeFer = false;
            Noter("le joueur baisse son arme : le bras de fer s'arrête");
            DireCourt(phraseBaisse);
            if (brasDeFerArme) RangerArmesDuClan();   // ils rangent les leurs
            brasDeFerArme = tirentLesPremiers = false;
            foreach (var h in enJeu) { var c = Corps(h); if (c) c.AllureMarche = allure; }
        }

        public static RacketClan De(Transform pnj)
        {
            if (!pnj) return null;
            foreach (var r in Tous)
                foreach (var h in r.enJeu)
                    if (h && (pnj == h || pnj.IsChildOf(h) || h.IsChildOf(pnj))) return r;
            return null;
        }

        void Noter(string quoi) { if (commerce) commerce.Noter($"racket ({Clans.Nom(Clan)}) [{Time.time - debut:0.0} s] : {quoi}"); }

        // ───── les places ─────
        // (2026-12-01, les commerces sur la carte principale) des REPÈRES posés dans la scène par « Commerces achetables sur la carte » :
        // les boutiques de Beckwood n'ont ni le sens ni la taille de celle de l'essai ; vides (l'essai), les places d'avant. On les déplace
        // à la main dans la scène si besoin.
        [Header("Repères (carte principale ; vides : la boutique de l'essai)")]
        [SerializeField] Transform repereChef;
        [SerializeField] Transform repereGrosBras, repereGuetteur, repereArretVoiture, repereCaisse;

        Vector3 Local(float x, float z) => transform.TransformPoint(new Vector3(x, 0.12f, z));
        Vector3 PlaceChef => repereChef ? repereChef.position : Local(-2.2f, 4.1f);             // au comptoir, face à l'employé
        Vector3 PlaceGrosBras => repereGrosBras ? repereGrosBras.position : Local(-0.4f, 5.9f); // passé derrière le bout du comptoir, collé à l'employé
        Vector3 PlaceGuetteur => repereGuetteur ? repereGuetteur.position : Local(1.2f, 1.1f);  // juste après la porte, dedans
        Vector3 PlaceCaisse => repereCaisse ? repereCaisse.position : Local(-2.6f, 4.6f);       // devant la caisse (le chef qui la vide)
        Vector3[] Places => new[] { PlaceChef, PlaceGrosBras, PlaceGuetteur };
        Vector3 ArretVoiture => repereArretVoiture ? repereArretVoiture.position : new Vector3(transform.position.x + 1.5f, 0.05f, transform.position.z - 8.3f);
        Vector3 DepartVoiture => arrivee ? arrivee.position : ArretVoiture - transform.right * 40f;
        Quaternion SensArrivee => Quaternion.LookRotation(Vector3.ProjectOnPlane(ArretVoiture - DepartVoiture, Vector3.up).normalized);
        // ils repartent dans le même sens, 30 m plus loin (dans l'essai, sans sortir de ±44 m : son sol)
        Vector3 FinDeRue
        {
            get
            {
                Vector3 p = ArretVoiture + (SensArrivee * Vector3.forward) * 30f;
                if (!repereArretVoiture) p.x = Mathf.Clamp(p.x, -44f, 44f);
                return p;
            }
        }
        // (2026-11-29, Benjamin : « les dialogues buggent quand je rentre dans le commerce » ; mesure : le chef l'abordait à 7 m, or une
        // conversation se ferme toute seule au-delà de ReglagesRanch.distanceFinConversation (6 m) : elle s'ouvrait et se refermait dans la
        // même seconde) : le face-à-face commence toujours 1 m en deçà de cette distance (5 m : le joueur vient de passer la porte).
        float DistanceFaceAFace
        {
            get
            {
                var r = ReglagesRanch.Charges;
                return Mathf.Min(distanceFaceAFace, (r ? r.distanceFinConversation : 6f) - 1f);
            }
        }
        Transform Employe { get { foreach (var e in commerce.Equipe) if (e.AuPoste) return e.pnj; return null; } }
        float DistanceJoueur(Transform t) => t && joueur ? Vector3.Distance(joueur.transform.position, t.position) : float.MaxValue;
        CorpsPnj Corps(Transform t) => t ? CorpsPnj.De(t) : null;

        // ───── 1. L'arrivée ─────

        public void Lancer()
        {
            if (!commerce || !commerce.Achete || !AuCalme) return;
            if (!Possible) { Debug.LogWarning($"Ranch : racket : {Clans.Nom(Clan)} ne rackette pas les boutiques (seuls les Hill et les Reed) : rien ne se passe.", this); return; }
            StopAllCoroutines();
            Nettoyer();
            debut = Time.time;
            mains = FindAnyObjectByType<Mains>();
            joueur = FindAnyObjectByType<Joueur>();
            Tension = 0f;
            bagarre = false;
            fusillade = false;
            fuyards.Clear();
            dernierTirVu = Pistolet.DernierTir;
            ARepliquer = Replique.Aucune;
            EtatActuel = Etat.Arrivent;
            StartCoroutine(Scene());
        }

        IEnumerator Scene()
        {
            arretVoiture = 0f;
            int n = Mathf.Min(3, hommes.Length);
            for (int i = 0; i < n; i++) if (hommes[i]) enJeu.Add(Creer(hommes[i]));
            // (2026-11-29, Benjamin : « le dialogue de celui qui reste à l'entrée apparaît et disparaît vite ») : seul le CHEF parle ; les autres
            // ne s'ouvrent plus au dialogue (en passant devant le guetteur, son dialogue de base s'ouvrait, puis celui du chef le remplaçait)
            for (int i = 1; i < enJeu.Count; i++) NePasParler(enJeu[i]);
            Noter($"{n} homme(s) arrivent{(voiture ? " en voiture" : " à pied")}");
            // dès qu'ils arrivent : son employé lui écrit ; il a `secondesPourVenir` pour venir à la boutique
            Prevenir("arrivent");
            finPourVenir = Time.time + secondesPourVenir;
            Noter($"le joueur a {secondesPourVenir:0} s pour venir (il est à {DistanceJoueur(transform):0} m de la boutique)");

            // la voiture : ils y sont assis, elle roule jusque devant la boutique et s'arrête net
            if (voiture) yield return ArriverEnVoiture();
            // ils entrent, chacun à sa place, d'un pas rapide
            var places = Places;
            for (int i = 0; i < enJeu.Count; i++)
            {
                var c = Corps(enJeu[i]);
                if (!c) continue;
                c.AllureMarche = allure;
                c.SuivreChemin(commerce.Chemin(enJeu[i].position, places[i]), Regard(i));
            }
            StartCoroutine(MesurerMiseEnPlace(places));
            // (étape 2) en chemin, le joueur tout près : ils le remarquent tout de suite (plus besoin d'être à leur place)
            for (float t = 0f; t < 25f && !TousArrives(); t += 0.2f)
            {
                if (bagarre) yield break;
                if (JoueurRemarque()) break;
                yield return new WaitForSeconds(0.2f);
            }
            if (JoueurRemarque())
            {
                Noter($"le joueur est là dès leur arrivée (à {DistanceJoueur(Chef):0.0} m du chef) : ils le remarquent en chemin, au bout de {Time.time - debut:0.0} s");
                if (commerce.EmployeArme) { yield return BraquageEmploye(); yield break; }
                yield return FaceAFaceOuAttente();
                yield break;
            }
            if (!TousArrives())
            {
                // (mesure : 1er essai, « en place » alors qu'ils n'avaient pas bougé) : où est chacun, et pourquoi
                var etat = new System.Text.StringBuilder();
                for (int i = 0; i < enJeu.Count; i++)
                {
                    var h = enJeu[i];
                    if (!h) continue;
                    var hm = h.GetComponent<HommeDeMain>();
                    etat.Append($" {h.name} en ({h.position.x:0.0}, {h.position.z:0.0}){(hm && hm.Assis ? " ASSIS" : "")}, à {Vector3.Distance(h.position, places[Mathf.Min(i, 2)]):0.0} m de sa place ;");
                }
                Noter($"PAS tous à leur place au bout de 25 s :{etat}");
            }
            EtatActuel = Etat.EnPlace;
            Noter($"en place (chef au comptoir, gros bras à l'employé, guetteur à la porte) en {Time.time - debut:0.0} s");

            // l'employé armé : tout se fige
            if (commerce.EmployeArme) { yield return BraquageEmploye(); yield break; }
            yield return FaceAFaceOuAttente();
        }

        Transform Creer(GameObject prefab)
        {
            var pnj = Instantiate(prefab, DepartVoiture + Vector3.up * 0.05f, SensArrivee).transform;
            pnj.name = prefab.name;
            if (!pnj.GetComponent<HommeDeMain>()) pnj.gameObject.AddComponent<HommeDeMain>();
            var vie = Vie.De(pnj);
            vie.Touche += (degats, frappeur) =>
            {
                if (!frappeur || !frappeur.GetComponentInParent<Joueur>()) return;
                // une balle du joueur (il vient de tirer) : la fusillade ; un poing : la bagarre
                if (Time.time - Pistolet.DernierTir < 0.2f) Fusillade("le joueur leur tire dessus");
                else Bagarre("le joueur frappe");
            };
            vie.KoDebut += () => { if (bagarre && TousAuSol()) Defendu(); };
            return pnj;
        }

        // (2026-11-29, Benjamin : « si je paie, aucun retour de combien j'ai donné ») : le son de l'argent et le montant
        void Annoncer(string texte)
        {
            MenuBoucher.JouerSonVente();
            if (!mains) mains = FindAnyObjectByType<Mains>();
            if (mains) mains.Inventaire.Annoncer(texte);
        }

        IEnumerator ChefMuetApres()
        {
            var chef = Chef;
            while (chef && DialoguePnj.Parle(chef)) yield return null;
            NePasParler(chef);
        }

        // MESURE DU RYTHME (2026-11-30, étape 4 : 9,6 s entre l'arrêt de la voiture et « en place », sans savoir où passe ce temps) : pour
        // chacun, depuis l'arrêt de la voiture : debout, distance marchée (et la ligne droite jusqu'à sa place), vitesse moyenne et maximale
        // en marchant, chemin fini, tourné (arrivé). Une ligne par homme dans le journal.
        float arretVoiture;

        IEnumerator MesurerMiseEnPlace(Vector3[] places)
        {
            float t0 = arretVoiture > 0f ? arretVoiture : Time.time;
            int n = enJeu.Count;
            var debout = new float[n]; var finChemin = new float[n]; var arrive = new float[n];
            var marche = new float[n]; var tempsMarche = new float[n]; var vMax = new float[n]; var droite = new float[n];
            var avant = new Vector3[n];
            for (int i = 0; i < n; i++) { debout[i] = finChemin[i] = arrive[i] = -1f; if (enJeu[i]) avant[i] = enJeu[i].position; }
            for (float t = 0f; t < 25f; t += Time.deltaTime)
            {
                bool tous = true;
                for (int i = 0; i < n; i++)
                {
                    var h = enJeu[i];
                    if (!h || arrive[i] >= 0f) continue;
                    tous = false;
                    var hm = h.GetComponent<HommeDeMain>();
                    var c = Corps(h);
                    if (debout[i] < 0f && !(hm && hm.Assis)) { debout[i] = Time.time - t0; droite[i] = Vector3.ProjectOnPlane(places[Mathf.Min(i, 2)] - h.position, Vector3.up).magnitude; avant[i] = h.position; }
                    if (debout[i] >= 0f)
                    {
                        float pas = Vector3.ProjectOnPlane(h.position - avant[i], Vector3.up).magnitude;
                        marche[i] += pas;
                        if (c && c.Vitesse > 0.05f) { tempsMarche[i] += Time.deltaTime; vMax[i] = Mathf.Max(vMax[i], c.Vitesse); }
                    }
                    avant[i] = h.position;
                    if (c && finChemin[i] < 0f && debout[i] >= 0f && c.CheminFini) finChemin[i] = Time.time - t0;
                    if (c && debout[i] >= 0f && c.Arrive) arrive[i] = Time.time - t0;
                }
                if (tous || bagarre) break;
                yield return null;
            }
            string[] roles = { "chef", "gros bras", "guetteur" };
            for (int i = 0; i < n; i++)
            {
                if (!enJeu[i]) continue;
                float vMoy = tempsMarche[i] > 0.01f ? marche[i] / tempsMarche[i] : 0f;
                Noter($"rythme : {enJeu[i].name} ({roles[Mathf.Min(i, 2)]}) depuis l'arrêt : debout à {debout[i]:0.0} s ; marché {marche[i]:0.0} m " +
                      $"(ligne droite {droite[i]:0.0} m) en {tempsMarche[i]:0.0} s, {vMoy:0.00} m/s (max {vMax[i]:0.00}, allure réglée {allure:0.0}) ; " +
                      $"chemin fini à {finChemin[i]:0.0} s ; arrivé (tourné) à {arrive[i]:0.0} s");
            }
        }

        static void NePasParler(Transform pnj)
        {
            if (!pnj) return;
            foreach (var v in pnj.GetComponentsInChildren<VendeurMenu>(true)) Destroy(v);
            foreach (var d in pnj.GetComponentsInChildren<DialoguePnj>(true)) Destroy(d);
        }

        // Où chacun regarde une fois à sa place : le chef et le gros bras l'employé, le guetteur la porte (la rue).
        Vector3 Regard(int i) => i == 2 ? -transform.forward : transform.forward;

        IEnumerator ArriverEnVoiture()
        {
            var v = Instantiate(voiture, DepartVoiture, SensArrivee);
            v.name = $"Voiture ({Clans.Nom(Clan)})";
            var vitrine = v.GetComponent<VehiculeEnVitrine>();
            if (vitrine) Destroy(vitrine);
            auto = v.GetComponent<VehiculeAMoteur>();
            if (!auto)
            {
                // (2026-11-29, 1er essai : la voiture des Hill est un décor sans moteur ; ils restaient assis dedans, immobiles) : une voiture
                // qui ne roule pas est posée devant la boutique, et ils en descendent à pied
                Debug.LogError($"Ranch : racket : la voiture « {voiture.name} » n'a pas de VehiculeAMoteur (elle ne roule pas) : elle est posée devant la boutique, ils viennent à pied. Mettre PickUp4x4.", this);
                v.transform.SetPositionAndRotation(ArretVoiture, SensArrivee);
                foreach (var h in enJeu) if (h) h.position = ArretVoiture + transform.forward * 2.2f + Vector3.up * 0.1f;
                yield break;
            }
            PreparerSieges(v.transform);
            yield return new WaitForSeconds(0.6f);   // (leur apparence se monte au lancement : on les assoit habillés)
            for (int i = 0; i < enJeu.Count; i++) enJeu[i].GetComponent<HommeDeMain>()?.Asseoir(v.transform, sieges[Mathf.Min(i, sieges.Count - 1)], i == 0 ? mainGauche : null, i == 0 ? mainDroite : null);
            var pilote = PiloteTrajet.De(auto);
            pilote.Aller(new[] { ArretVoiture }, vitesseVoiture);
            Vector3 depart = auto.transform.position;
            for (float t = 0f; t < 25f && !pilote.Arrive; t += 0.1f) yield return new WaitForSeconds(0.1f);
            pilote.Aller(System.Array.Empty<Vector3>(), vitesseVoiture);
            for (float t = 0f; t < 3f && Mathf.Abs(auto.Vitesse) > 0.2f; t += 0.1f) yield return new WaitForSeconds(0.1f);
            float parcouru = Vector3.Distance(depart, auto.transform.position), reste = Vector3.Distance(auto.transform.position, ArretVoiture);
            arretVoiture = Time.time;
            Noter($"la voiture : {parcouru:0} m parcourus, à {reste:0.0} m de l'arrêt, en {Time.time - debut:0.0} s{(pilote.Arrive ? "" : " (PAS arrivée : coincée ?)")}");
            // ils descendent, côté trottoir et côté route
            for (int i = 0; i < enJeu.Count; i++)
            {
                var h = enJeu[i].GetComponent<HommeDeMain>();
                if (!h || !h.Assis) continue;
                Vector3 porte = auto.transform.TransformPoint(new Vector3(i % 2 == 0 ? -1.7f : 1.7f, 0f, i < 2 ? 0.4f : -1.2f));
                porte.y = 0.1f;
                h.SeLever(porte, transform.forward);
                yield return new WaitForSeconds(0.25f);
            }
        }

        void PreparerSieges(Transform v)
        {
            sieges.Clear();
            Transform volant = null;
            foreach (var t in v.GetComponentsInChildren<Transform>(true)) if (t.name == "SteeringWheel") { volant = t; break; }
            Vector3 s = volant ? v.InverseTransformPoint(volant.position) : new Vector3(-0.45f, 1.2f, 0.6f);
            var sol = v.GetComponent<RouesAuSol>();
            Transform Repere(string nom, Vector3 local)
            {
                var t = new GameObject(nom).transform;
                t.SetParent(sol && sol.Modele ? sol.Modele : v, false);
                t.SetPositionAndRotation(v.TransformPoint(local), v.rotation);
                return t;
            }
            sieges.Add(Repere("AssiseChef", s + new Vector3(0f, -0.38f, -0.55f)));
            sieges.Add(Repere("AssisePassager", new Vector3(-s.x, s.y, s.z) + new Vector3(0f, -0.38f, -0.55f)));
            sieges.Add(Repere("AssiseArriere", new Vector3(0f, s.y, s.z) + new Vector3(0f, -0.38f, -1.6f)));
            mainGauche = Repere("MainGauche", s + Vector3.left * 0.18f);
            mainDroite = Repere("MainDroite", s + Vector3.right * 0.18f);
        }

        bool TousArrives()
        {
            foreach (var h in enJeu) { var c = Corps(h); var hm = h ? h.GetComponent<HommeDeMain>() : null; if ((hm && hm.Assis) || (c && !c.Arrive)) return false; }
            return true;
        }

        // Son employé lui écrit sur le TÉLÉPHONE (2026-11-29, Benjamin : « les messages, ça va dans le téléphone, dans les messages des
        // contacts », pas une ligne à l'écran) : sorte = arrivent, caisse, part, arme (MessagesBoutique.Envoyer).
        void Prevenir(string sorte, int montant = 0)
        {
            string qui = null;
            var e = Employe;
            if (e) qui = ProfilPnj.NomDe(e);
            else foreach (var membre in commerce.Equipe) if (!membre.enRoute) { qui = membre.nom; break; }
            if (string.IsNullOrEmpty(qui)) { Noter($"personne pour prévenir le joueur ({sorte}) : aucun employé"); return; }
            MessagesBoutique.Envoyer(qui, sorte, Clan, montant);
            Noter($"{qui} écrit au joueur sur le téléphone ({sorte}{(montant > 0 ? $", {montant} $" : "")})");
        }

        // ───── 2-3. Le face-à-face (ou l'attente, s'il n'est pas là) ─────

        IEnumerator FaceAFaceOuAttente()
        {
            float attente = 0f, prochaineBousculade = 0f;
            bool guetteurApproche = false, bouscule = false, relance = false;
            demandeFaite = false;
            while (!bagarre && EtatActuel != Etat.Repartent)
            {
                bool present = JoueurRemarque();
                // le joueur est venu lui parler le premier : c'est le face-à-face (sa demande est dans son dialogue : Demande)
                if (DialoguePnj.Parle(Chef) && !demandeFaite)
                {
                    if (EtatActuel != Etat.FaceAFace) Noter($"le joueur parle au chef le premier : face-à-face au bout de {Time.time - debut:0.0} s");
                    EtatActuel = Etat.FaceAFace;
                    ARepliquer = Replique.Demande;
                    demandeFaite = true;
                }
                // ils regardent toujours quelqu'un : le guetteur le joueur, le chef le joueur dès qu'il est là
                if (Guetteur && joueur && !guetteurApproche && Corps(Guetteur) && Corps(Guetteur).Arrive) Corps(Guetteur).FaireFace(joueur.transform.position - Guetteur.position);
                // (2026-11-30) tenus en joue : pas de conversation (elle couperait le jeu) ; LE BRAS DE FER : des phrases courtes, ils avancent
                // pas à pas vers le joueur ; arrivés sur lui, ils le désarment (la bagarre)
                if (TenusEnJoue)
                {
                    // (2026-11-30, Benjamin : « quand je pointe mon arme et que je veux l'intimider, je peux pas ») : la conversation du chef
                    // ouverte cachait la colonne de l'arme ; tenus en joue, elle s'arrête : c'est le joueur qui décide quand il agit
                    foreach (var h in enJeu) if (h && DialoguePnj.Parle(h)) { DialoguePnj.Interrompre("le joueur les tient en joue"); break; }
                    if (BrasDeFer()) yield break;
                    yield return new WaitForSeconds(0.2f);
                    continue;
                }
                FinBrasDeFer();
                // (étape 2) le joueur est parti loin avant de répondre : ils reprennent leur place (et la minute compte de nouveau)
                if (EtatActuel == Etat.FaceAFace && !demandeFaite && DistanceJoueur(Chef) > distancePerdu)
                {
                    EtatActuel = Etat.EnPlace;
                    var places = Places;
                    for (int i = 0; i < enJeu.Count; i++) { var c = Corps(enJeu[i]); if (c) { c.AllureMarche = allure; c.SuivreChemin(commerce.Chemin(enJeu[i].position, places[Mathf.Min(i, 2)]), Regard(i)); } }
                    Noter($"le joueur s'en va (à {DistanceJoueur(Chef):0} m) : ils reprennent leur place");
                }
                else if (present || EtatActuel == Etat.FaceAFace)
                {
                    // (étape 2) ILS LE REMARQUENT : ils s'arrêtent, se tournent vers lui ; le chef vient lui parler, ses hommes de chaque côté
                    if (EtatActuel != Etat.FaceAFace) Remarquer();
                    if (!demandeFaite)
                    {
                        if (DistanceJoueur(Chef) > DistanceParole + 0.8f)
                        {
                            // il le rejoint (il suit s'il bouge), une fois l'hésitation passée
                            if (Time.time >= prochainSuivi) { prochainSuivi = Time.time + 0.6f; PlacerAutourDuJoueur(); }
                        }
                        else
                        {
                            Corps(Chef)?.FaireFace(joueur.transform.position - Chef.position);
                            Aborder(Replique.Demande);
                            demandeFaite = DialoguePnj.Parle(Chef);
                            if (demandeFaite) Noter($"le chef lui fait sa demande à {DistanceJoueur(Chef):0.0} m, au bout de {Time.time - debut:0.0} s");
                        }
                        yield return new WaitForSeconds(0.2f);
                        continue;
                    }
                    // ses hommes le regardent
                    if (GrosBras && Corps(GrosBras) && Corps(GrosBras).Arrive) Corps(GrosBras).FaireFace(joueur.transform.position - GrosBras.position);
                    // pas de réponse : la tension monte (pas pendant qu'il lui parle)
                    if (!DialoguePnj.Parle(Chef))
                    {
                        // (renommée) plus il est connu, plus la tension monte lentement, et sans qu'ils le pressent
                        var a = AttitudeActuelle;
                        Tension += 0.2f / secondesAvantExplosion * a.tension;
                        if (!bouscule && Tension > 0.3f) { bouscule = true; if (a.pressent) Presser(); }
                        if (!relance && Tension > 0.5f) { relance = true; Corps(Chef)?.FaireFace(joueur.transform.position - Chef.position); Aborder(Replique.Demande); Noter("le chef relance : « Alors ? »"); }
                        if (!guetteurApproche && Tension > 0.7f && Guetteur && joueur && a.pressent)
                        {
                            guetteurApproche = true;
                            var c = Corps(Guetteur);
                            Vector3 vers = joueur.transform.position - Guetteur.position;
                            vers.y = 0f;
                            c.SuivreChemin(commerce.Chemin(Guetteur.position, joueur.transform.position - vers.normalized * 1.3f), vers);
                            Noter("le guetteur s'approche du joueur");
                        }
                        if (Tension >= 1f) { Bagarre("sans réponse, ça explose"); yield break; }
                    }
                }
                else if (EtatActuel != Etat.FaceAFace)
                {
                    // il n'est pas là : ils harcèlent l'employé ; la minute passée depuis le message (`secondesPourVenir`), il s'est fait
                    // racketter : ils prennent la caisse et repartent (l'employé lui écrit combien)
                    attente += 0.2f;
                    if (attente >= prochaineBousculade) { prochaineBousculade = attente + 9f; Bousculer(); }
                    if (Time.time >= finPourVenir) { yield return ViderLaCaisseEtPartir($"le joueur n'est pas venu en {secondesPourVenir:0} s"); yield break; }
                }
                yield return new WaitForSeconds(0.2f);
            }
        }

        // ───── Ils te remarquent (étape 2, 2026-11-30) ─────
        bool demandeFaite;
        float prochainSuivi;

        // Le joueur est-il à moins de `distanceRemarque` de l'un d'eux, descendus de voiture et debout (lui pas en voiture) ?
        bool JoueurRemarque()
        {
            if (!joueur || (mains && mains.Vehicule)) return false;
            foreach (var h in enJeu)
            {
                var hm = h ? h.GetComponent<HommeDeMain>() : null;
                if (!hm || hm.AuSol || hm.Assis) continue;
                if (DistanceJoueur(h) < distanceRemarque) return true;
            }
            return false;
        }

        // Ils le remarquent : ils s'arrêtent net et se tournent vers lui ; puis le chef vient à lui, ses hommes de chaque côté.
        void Remarquer()
        {
            EtatActuel = Etat.FaceAFace;
            var a = AttitudeActuelle;
            Noter($"ils remarquent le joueur (à {DistanceJoueur(Chef):0.0} m du chef) au bout de {Time.time - debut:0.0} s, {Mathf.Max(0f, finPourVenir - Time.time):0} s avant la fin de la minute"
                  + $" ; renommée {RenommeeJoueur:0} ({a.palier}) : hésitent {a.hesitation:0.0} s, le chef s'arrête à {DistanceParole:0.0} m{(a.encadrent ? ", ses hommes l'encadrent" : ", ses hommes restent en retrait")}{(a.pressent ? ", ils le presseront" : "")}");
            foreach (var h in enJeu)
            {
                var c = Corps(h);
                var hm = h ? h.GetComponent<HommeDeMain>() : null;
                if (!c || !hm || hm.AuSol || hm.Assis) continue;
                c.Arreter();
                // (renommée) ils hésitent : ses hommes regardent le chef (« on fait quoi ? »), le chef regarde le joueur
                bool regardeLeChef = a.hesitation > 0f && h != Chef && Chef;
                c.FaireFace((regardeLeChef ? Chef.position : joueur.transform.position) - h.position);
            }
            prochainSuivi = Time.time + 0.5f + a.hesitation;   // (un temps pour se tourner, l'hésitation, puis ils y vont)
        }

        // Où le chef s'arrête pour lui parler : plus loin s'il est connu.
        float DistanceParole => distanceParole + AttitudeActuelle.distanceEnPlus;

        // Le chef vient se planter devant le joueur (à `distanceParole`) ; le gros bras et le guetteur de chaque côté, un peu en retrait.
        void PlacerAutourDuJoueur()
        {
            if (!joueur || !Chef) return;
            Vector3 p = joueur.transform.position;
            Vector3 dir = Vector3.ProjectOnPlane(Chef.position - p, Vector3.up);
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : -transform.forward;
            Vector3 cote = Vector3.Cross(Vector3.up, dir);
            float d = DistanceParole;
            bool encadrent = AttitudeActuelle.encadrent;
            Vector3[] buts = { p + dir * d, p + dir * (d + 0.7f) + cote * 1.5f, p + dir * (d + 1f) - cote * 1.7f };
            for (int i = 0; i < enJeu.Count && i < 3; i++)
            {
                var c = Corps(enJeu[i]);
                var hm = enJeu[i] ? enJeu[i].GetComponent<HommeDeMain>() : null;
                if (!c || !hm || hm.AuSol || hm.Assis) continue;
                // (renommée) connu : ses hommes ne viennent pas l'encadrer, ils restent où ils sont et le regardent
                if (i > 0 && !encadrent) { if (c.Arrive) c.FaireFace(p - enJeu[i].position); continue; }
                Vector3 but = buts[i];
                but.y = enJeu[i].position.y;
                c.Courir(false);
                c.AllureMarche = allure;
                c.SuivreChemin(commerce.Chemin(enJeu[i].position, but), p - but);
            }
        }

        // La tension monte : le gros bras bouscule l'employé s'il est à côté de lui, sinon il vient coller le joueur.
        void Presser()
        {
            var e = Employe;
            if (e && GrosBras && Vector3.Distance(e.position, GrosBras.position) < 2.5f) { Bousculer(); return; }
            if (!GrosBras || !joueur) return;
            Vector3 vers = Vector3.ProjectOnPlane(joueur.transform.position - GrosBras.position, Vector3.up);
            Corps(GrosBras)?.SuivreChemin(commerce.Chemin(GrosBras.position, joueur.transform.position - vers.normalized * 1.2f), vers);
            Noter("le gros bras vient coller le joueur");
        }

        // Le gros bras bouscule l'employé (il recule d'un pas, il le regarde).
        void Bousculer()
        {
            var e = Employe;
            if (!e || !GrosBras) return;
            Corps(GrosBras)?.FaireFace(e.position - GrosBras.position);
            Corps(e)?.Reculer(GrosBras.position, 0.45f);
            Noter("le gros bras bouscule l'employé");
        }

        void Aborder(Replique r)
        {
            ARepliquer = r;
            if (!Chef || !mains) return;
            var vendeur = Chef.GetComponentInChildren<VendeurMenu>();
            if (vendeur) vendeur.Aborder(mains);
        }

        // ───── les réponses du joueur (le dialogue du chef) ─────

        public bool PeutPayer => Argent.Solde >= partParSemaine;

        public void Payer()
        {
            if (!Argent.Depenser(partParSemaine)) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            Annoncer($"− {Dette.Montant(partParSemaine)} $ : part payée au racket ({Clans.Nom(Clan)})");
            ARepliquer = Replique.Aucune;
            EtatActuel = Etat.Paye;
            Noter($"le joueur paie {partParSemaine} $ (puis chaque semaine, pris dans la caisse) : ils repartent");
            StopAllCoroutines();
            StartCoroutine(Repartir());
        }

        public void TenirTete()
        {
            bool connu = mains && Renommee.ValeurDe(mains) >= renommeeTenirTete;
            if (connu || commerce.EmployeArme)
            {
                EtatActuel = Etat.Recules;
                Noter($"le joueur tient tête : ils reculent ({(connu ? "il est connu" : "son employé est armé")})");
                StartCoroutine(RepliqueEtPuis(Replique.Recule, Repartir()));
            }
            else
            {
                Noter("le joueur tient tête, mais il n'impressionne personne : ça explose");
                StartCoroutine(RepliqueEtPuis(Replique.Enerve, null, "« t'aurais pas dû dire ça »"));
            }
        }

        public void Refuser()
        {
            Noter("le joueur refuse sèchement : ça explose");
            StartCoroutine(RepliqueEtPuis(Replique.Enerve, null, "refus"));
        }

        // Le chef dit sa réplique (dès que la conversation d'avant est fermée), puis la suite (null : la bagarre).
        IEnumerator RepliqueEtPuis(Replique r, IEnumerator suite, string pourquoi = null)
        {
            yield return new WaitForSeconds(0.2f);
            while (Chef && DialoguePnj.Parle(Chef)) yield return null;
            Aborder(r);
            yield return new WaitForSeconds(0.3f);
            while (Chef && DialoguePnj.Parle(Chef)) yield return null;
            ARepliquer = Replique.Aucune;
            if (suite != null) yield return suite;
            else Bagarre(pourquoi ?? "refus");
        }

        // ───── 4. La bagarre ─────

        void Bagarre(string pourquoi)
        {
            if (bagarre || EtatActuel == Etat.Defendu || EtatActuel == Etat.Repartent) return;
            bagarre = true;
            EtatActuel = Etat.Bagarre;
            StopAllCoroutines();            if (!joueur) joueur = FindAnyObjectByType<Joueur>();
            foreach (var h in enJeu)
            {
                if (!h) continue;
                Corps(h)?.Courir(true);
                h.GetComponent<HommeDeMain>()?.SeBattre(joueur);
            }
            Noter($"BAGARRE ({pourquoi}) : ils foncent tous");
            // (2026-11-30) l'employé armé braque le chef pendant la bagarre (il ne tire pas : aux poings, personne ne tire ; un coup de feu
            // et c'est la fusillade)
            foreach (var e in EmployesArmes()) if (Chef) ArmeDe(e).Braquer(Chef);
            StartCoroutine(SuivreBagarre());
        }

        IEnumerator SuivreBagarre()
        {
            var vieJoueur = joueur ? Vie.De(joueur) : null;
            while (bagarre)
            {
                if (TousAuSol()) { Defendu(); yield break; }
                if (vieJoueur && vieJoueur.EstKO) { yield return ViderLaCaisseEtPartir("le joueur est K.O."); yield break; }
                yield return new WaitForSeconds(0.25f);
            }
        }

        bool TousAuSol()
        {
            int n = 0;
            foreach (var h in enJeu)
            {
                var hm = h ? h.GetComponent<HommeDeMain>() : null;
                if (hm && !hm.AuSol) return false;
                if (hm) n++;
            }
            return n > 0;
        }

        void Defendu()
        {
            if (EtatActuel == Etat.Defendu) return;
            StopAllCoroutines();
            bagarre = false;
            fusillade = false;
            EtatActuel = Etat.Defendu;
            ApaiserEmployes();
            Humiliations++;
            if (mains && renommeeDefense > 0f) Renommee.Changer(mains, renommeeDefense);
            var r = ReglagesRanch.Charges;
            if (r) foreach (var e in commerce.Equipe) if (e.AuPoste) commerce.ChangerLoyaute(e, r.loyauteDefendu, "le patron a défendu la boutique");
            Noter($"DÉFENDU en {Time.time - debut:0.0} s : tous au sol ; renommée +{renommeeDefense:0} ; humiliation n° {Humiliations} (le clan s'en souviendra)");
        }

        // Le chef va à la caisse, la vide, et ils repartent.
        IEnumerator ViderLaCaisseEtPartir(string pourquoi)
        {
            bagarre = false;
            EtatActuel = Etat.Puni;
            var caisse = commerce.Caisse;
            var chef = Chef;
            if (chef && caisse && !chef.GetComponent<HommeDeMain>().AuSol)
            {
                var c = Corps(chef);
                c.Courir(false);
                c.SuivreChemin(commerce.Chemin(chef.position, PlaceCaisse), transform.forward);
                for (float t = 0f; t < 10f && !c.Arrive; t += 0.2f) yield return new WaitForSeconds(0.2f);
                yield return new WaitForSeconds(1f);
            }
            int perdu = caisse ? Mathf.FloorToInt(caisse.Argent) : 0;
            if (caisse) caisse.Retirer(perdu);
            var r = ReglagesRanch.Charges;
            if (r) foreach (var e in commerce.Equipe) commerce.ChangerLoyaute(e, -r.loyauteSaccage, "laissé seul face au racket");
            Noter($"PUNI ({pourquoi}) : la caisse vidée ({perdu} $ perdus)");
            // (2026-11-29, Benjamin : « un retour quand le clan prend l'argent ? ») : son employé lui écrit combien est parti
            Prevenir("caisse", perdu);
            yield return Repartir();
        }

        // ───── 5. L'employé armé ─────

        // (2026-11-30, Benjamin : « que l'employé qui a l'arme puisse braquer les clans ; il faut faire ça intelligemment ») : l'employé
        // armé braque le chef. Selon la renommée du joueur :
        //  - intimidés (≥ `renommeeIlsCedent`) : ils ne sortent pas leurs armes, ils reculent et repartent ;
        //  - sinon : ils sortent leurs armes et le braquent aussi (le guetteur braque le joueur s'il est là) : `secondesBraquage` ;
        //    sous `renommeeIlsTirent`, le chef ouvre le feu (la fusillade) ; au-dessus, ils baissent leurs armes et repartent.
        // Le joueur peut agir pendant ce temps (tirer, les tenir en joue, Intimider, Ordonner de partir).
        // (2026-11-30, suite, Benjamin : « l'employé ne fait rien : c'est juste selon la renommée » ; choisi : c'est SON CARACTÈRE qui
        // décide ce qu'il fait, et quand le joueur n'est PAS là, le clan se décide sur l'employé) :
        //  - le clan : le joueur là (`distanceJoueurPresent`) → sa renommée, comme ci-dessus ; absent → l'employé : il recule devant lui
        //    avec la chance de son profil (ReglagesRanch : `clanReculePeureux` 0, `clanReculePrudent` 0,5, `clanReculeDur` 0,8), sinon ils
        //    sortent leurs armes ;
        //  - l'employé, quand ils sortent leurs armes : PEUREUX, il baisse la sienne en tremblant (absent : ils prennent la caisse ; là : le
        //    racket continue avec le joueur) ; DUR, il tire le premier (la fusillade) ; PRUDENT, il tient le braquage et ne tire que si on
        //    lui tire dessus (puis : ils partent, sauf si le joueur est là sous `renommeeIlsTirent`).
        [Tooltip("Le joueur à moins de ça (m) de la boutique : il est LÀ (le clan se décide sur sa renommée) ; plus loin : sur l'employé armé.")]
        [Min(2f)] public float distanceJoueurPresent = 12f;

        bool JoueurPresent() => joueur && DistanceJoueur(transform) <= distanceJoueurPresent;

        IEnumerator BraquageEmploye()
        {
            EtatActuel = Etat.Braquage;
            var employe = commerce.EmployeArmeAuPoste;
            var e = employe != null ? employe.pnj : Employe;
            var profil = CommerceAVendre.ProfilDe(employe);
            bool joueurLa = JoueurPresent();
            float renommee = RenommeeJoueur;
            if (e && Chef) ArmeDe(e).Braquer(Chef);
            foreach (var h in enJeu) { var c = Corps(h); if (c && e && h) { c.Arreter(); c.FaireFace(e.position - h.position); } }
            bool cedent;
            if (joueurLa) cedent = !hommesArmes || renommee >= renommeeIlsCedent;
            else
            {
                var r = ReglagesRanch.Charges;
                float chance = profil == CommerceAVendre.ProfilEmploye.Courageux ? (r ? r.clanReculeDur : 0.8f)
                             : profil == CommerceAVendre.ProfilEmploye.Prudent ? (r ? r.clanReculePrudent : 0.5f) : (r ? r.clanReculePeureux : 0f);
                cedent = !hommesArmes || Random.value < chance;
            }
            Noter($"l'employé armé braque le chef ; profil {profil} ({CommerceAVendre.RaisonProfil(employe)}) ; joueur {(joueurLa ? $"LÀ (renommée {renommee:0})" : $"absent (à {DistanceJoueur(transform):0} m) : ils jaugent l'employé")} : "
                  + (cedent ? "ils reculent sans sortir leurs armes" : "ils sortent leurs armes"));
            yield return new WaitForSeconds(1f);
            if (cedent)
            {
                if (DistanceJoueur(Chef) < DistanceFaceAFace)   // (à 10,5 m avant : le dialogue se refermait aussitôt)
                {
                    Aborder(Replique.ReculeArme);
                    yield return new WaitForSeconds(0.3f);
                    while (Chef && DialoguePnj.Parle(Chef)) yield return null;
                    ARepliquer = Replique.Aucune;
                }
                else
                {
                    DireCourt(AuHasard(phrasesPartent));
                    yield return new WaitForSeconds(1.5f);
                    Prevenir("arme");
                }
                Noter("intimidés : ils reculent devant l'arme et repartent");
                yield return Repartir();
                yield break;
            }
            // ils sortent leurs armes : le chef et le gros bras sur l'employé, le guetteur sur le joueur s'il est tout près
            foreach (var h in Debouts())
            {
                bool surJoueur = h == Guetteur && joueur && DistanceJoueur(h) < 12f;
                ArmeDe(h).Braquer(surJoueur ? joueur.transform : e);
            }
            DireCourt(AuHasard(phrasesBraquent));
            yield return new WaitForSeconds(0.8f);   // (le temps qu'ils lèvent leurs armes)
            if (fusillade) yield break;
            // l'employé réagit selon son caractère
            if (profil == CommerceAVendre.ProfilEmploye.Peureux)
            {
                if (e) ArmeDe(e).Baisser();
                Noter("PEUREUX : il baisse son arme en tremblant");
                yield return new WaitForSeconds(1.2f);
                if (fusillade) yield break;
                if (!joueurLa)
                {
                    yield return ViderLaCaisseEtPartir("l'employé peureux a baissé son arme");
                    yield break;
                }
                // le joueur est là : c'est à lui qu'ils ont affaire, le racket reprend (leurs armes rangées)
                if (e) ArmePnj.Sur(e)?.Ranger();
                RangerArmesDuClan();
                EtatActuel = Etat.EnPlace;
                yield return FaceAFaceOuAttente();
                yield break;
            }
            if (profil == CommerceAVendre.ProfilEmploye.Courageux)
            {
                Noter("DUR : ils sortent leurs armes, il tire le premier");
                if (e && Chef) ArmeDe(e).Feu(Chef);
                Fusillade("l'employé (dur) tire le premier");
                yield break;
            }
            Noter("PRUDENT : il tient le braquage, il ne tirera que si on lui tire dessus");
            for (float t = 0f; t < secondesBraquage; t += 0.2f)
            {
                if (fusillade) yield break;
                yield return new WaitForSeconds(0.2f);
            }
            if (joueurLa && renommee < renommeeIlsTirent)
            {
                DireCourt(AuHasard(phrasesFeu));
                Fusillade($"ils tirent les premiers (renommée {renommee:0} < {renommeeIlsTirent:0})");
                yield break;
            }
            Noter($"le braquage dure {secondesBraquage:0} s : personne ne tire, ils baissent leurs armes et repartent (renommée {renommee:0})");
            DireCourt(AuHasard(phrasesPartent));
            RangerArmesDuClan();
            Prevenir("arme");
            yield return Repartir();
        }

        // ───── La fusillade (2026-11-30, Benjamin : « je veux voir une situation où ça dégénère : le clan commence à tirer, l'employé se
        // défend ») : un coup de feu près d'eux. Chacun de son côté, à chaque instant :
        //  - un homme du clan : sous `renommeeIlsCedent`, il tire sur la menace la plus proche (le joueur, un employé armé) ; à partir de ce
        //    seuil, il s'enfuit (son arme rangée) ;
        //  - l'employé armé : il tire sur l'homme du clan debout le plus proche ;
        //  - fini : tous au sol → défendu ; il reste des fuyards → ils repartent ; le joueur K.O. → ils prennent la caisse.
        bool fusillade;
        float dernierTirVu;
        readonly List<Transform> fuyards = new List<Transform>();

        void Update()
        {
            // un tir du joueur près d'eux pendant leur visite : la fusillade (même s'il rate)
            if (fusillade || enJeu.Count == 0 || Pistolet.DernierTir <= dernierTirVu) return;
            dernierTirVu = Pistolet.DernierTir;
            if (EtatActuel == Etat.Calme || EtatActuel == Etat.Defendu || EtatActuel == Etat.Puni || EtatActuel == Etat.Paye) return;
            if (!Chef || Vector3.Distance(Pistolet.OuDernierTir, Chef.position) > 30f) return;
            if (Debouts().Count == 0) return;
            Fusillade("le joueur tire");
        }

        public void Fusillade(string pourquoi)
        {
            if (fusillade || EtatActuel == Etat.Defendu || EtatActuel == Etat.Puni) return;
            fusillade = true;
            bagarre = true;
            brasDeFer = false;
            EtatActuel = Etat.Fusillade;
            StopAllCoroutines();
            foreach (var h in Debouts()) { var c = CombattantPnj.De(h); if (c) c.Cesser("la fusillade"); }
            Noter($"FUSILLADE ({pourquoi}) : renommée {RenommeeJoueur:0} ; {(RenommeeJoueur >= renommeeIlsCedent || !hommesArmes ? "intimidés, ils s'enfuient" : "ils ripostent")}{(commerce.EmployeArme ? " ; l'employé armé se défend" : "")}");
            StartCoroutine(SuivreFusillade());
        }

        IEnumerator SuivreFusillade()
        {
            var vieJoueur = joueur ? Vie.De(joueur) : null;
            float debutFusillade = Time.time;
            while (true)
            {
                bool joueurAuSol = vieJoueur && vieJoueur.EstKO;
                bool cedent = !hommesArmes || RenommeeJoueur >= renommeeIlsCedent;
                var debouts = Debouts();
                // les hommes du clan
                foreach (var h in debouts)
                {
                    if (fuyards.Contains(h)) continue;
                    if (cedent)
                    {
                        // intimidés : ils s'enfuient en courant
                        fuyards.Add(h);
                        ArmePnj.Sur(h)?.Ranger();
                        var c = Corps(h);
                        c.Courir(true);
                        c.SuivreChemin(commerce.Chemin(h.position, auto ? auto.transform.position + (auto.transform.position - transform.position).normalized * 6f : DepartVoiture));
                        Noter($"{ProfilPnj.NomDe(h)} s'enfuit");
                        continue;
                    }
                    var cible = joueurAuSol ? null : MenaceLaPlusProche(h);
                    var arme = ArmeDe(h);
                    if (cible) arme.Feu(cible); else arme.Baisser();
                }
                // les employés armés : sur l'homme du clan debout le plus proche (pas sur ceux qui s'enfuient)
                foreach (var e in EmployesArmes())
                {
                    Transform proche = null;
                    float meilleure = float.MaxValue;
                    foreach (var h in debouts)
                    {
                        if (fuyards.Contains(h)) continue;
                        float d = Vector3.Distance(e.position, h.position);
                        if (d < meilleure) { meilleure = d; proche = h; }
                    }
                    var arme = ArmeDe(e);
                    if (proche) arme.Feu(proche); else if (arme.Braque) arme.Baisser();
                }
                // la fin
                int combattants = 0;
                foreach (var h in debouts) if (!fuyards.Contains(h)) combattants++;
                if (joueurAuSol)
                {
                    Noter($"le joueur est K.O. sous les balles (au bout de {Time.time - debutFusillade:0.0} s)");
                    RangerArmesDuClan();
                    ApaiserEmployes();
                    fusillade = false;
                    yield return ViderLaCaisseEtPartir("le joueur est K.O. (la fusillade)");
                    yield break;
                }
                if (combattants == 0)
                {
                    ApaiserEmployes();
                    if (debouts.Count == 0) { Noter($"la fusillade est finie en {Time.time - debutFusillade:0.0} s : tous au sol"); Defendu(); yield break; }
                    Noter($"la fusillade est finie en {Time.time - debutFusillade:0.0} s : {debouts.Count} s'enfui(en)t ; les autres au sol");
                    Defendu();
                    // les fuyards remontent en voiture et s'en vont (Defendu a coupé les coroutines : on relance le départ)
                    bagarre = false;
                    fusillade = false;
                    EtatActuel = Etat.Defendu;
                    StartCoroutine(Repartir(true));
                    yield break;
                }
                yield return new WaitForSeconds(0.25f);
            }
        }

        // Les hommes du clan debout (ni au sol, ni assis en voiture).
        List<Transform> Debouts()
        {
            var liste = new List<Transform>();
            foreach (var h in enJeu)
            {
                var hm = h ? h.GetComponent<HommeDeMain>() : null;
                if (hm && !hm.AuSol && !hm.Assis) liste.Add(h);
            }
            return liste;
        }

        // Les employés armés de la boutique qui se battent : à leur poste, debout, et pas peureux (un peureux ne tire jamais : il baisse
        // son arme, et le clan ne le compte pas comme une menace).
        List<Transform> EmployesArmes()
        {
            var liste = new List<Transform>();
            foreach (var e in commerce.Equipe)
            {
                if (!e.arme || !e.AuPoste || !e.pnj) continue;
                var v = Vie.De(e.pnj);
                if (v && (v.EstKO || v.Mort)) continue;
                if (CommerceAVendre.ProfilDe(e) == CommerceAVendre.ProfilEmploye.Peureux)
                {
                    var a = ArmePnj.Sur(e.pnj);
                    if (a && a.Braque) { a.Baisser(); Noter($"{e.nom} (peureux) baisse son arme : il ne tire pas"); }
                    continue;
                }
                liste.Add(e.pnj);
            }
            return liste;
        }

        // La menace la plus proche d'un homme du clan : le joueur (debout), ou un employé armé.
        Transform MenaceLaPlusProche(Transform h)
        {
            Transform proche = null;
            float meilleure = float.MaxValue;
            if (joueur) { var v = Vie.De(joueur); if (!v || !v.EstKO) { proche = joueur.transform; meilleure = Vector3.Distance(h.position, joueur.transform.position); } }
            foreach (var e in EmployesArmes())
            {
                float d = Vector3.Distance(h.position, e.position);
                if (d < meilleure) { meilleure = d; proche = e; }
            }
            return proche;
        }

        // Son arme (son journal va dans celui du racket).
        ArmePnj ArmeDe(Transform pnj)
        {
            var a = ArmePnj.De(pnj);
            if (a.Journal == null) a.Journal = l => Noter(l);
            return a;
        }

        void RangerArmesDuClan() { foreach (var h in enJeu) if (h) ArmePnj.Sur(h)?.Ranger(); }
        void ApaiserEmployes() { foreach (var e in commerce.Equipe) if (e.pnj) ArmePnj.Sur(e.pnj)?.Ranger(); }
        void CacherArme() { RangerArmesDuClan(); ApaiserEmployes(); }

        // ───── Repartir : à la voiture, et la voiture s'en va ─────

        // (vite : ils détalent en courant ; l'intimidation, 2026-11-30)
        IEnumerator Repartir(bool vite = false)
        {
            if (EtatActuel != Etat.Puni && EtatActuel != Etat.Paye && EtatActuel != Etat.Recules) EtatActuel = Etat.Repartent;
            RangerArmesDuClan();   // (ils partent : leurs armes rangées ; l'employé garde la sienne sur eux jusqu'à leur départ)
            // (2026-11-30, cohérence) ils s'en vont : le chef ne répond plus (sinon, son dialogue de base : « Tu parles au chef, pas à moi. ») ;
            // une fois sa dernière réplique finie
            StartCoroutine(ChefMuetApres());
            var debout = new List<HommeDeMain>();
            foreach (var h in enJeu)
            {
                var hm = h ? h.GetComponent<HommeDeMain>() : null;
                if (!hm || hm.AuSol) continue;
                debout.Add(hm);
                var c = Corps(h);
                c.Courir(vite);
                c.AllureMarche = allure;
                Vector3 but = auto ? auto.transform.TransformPoint(new Vector3(debout.Count % 2 == 1 ? -1.7f : 1.7f, 0f, debout.Count <= 2 ? 0.4f : -1.2f)) : DepartVoiture;
                but.y = 0.1f;
                c.SuivreChemin(commerce.Chemin(h.position, but));
            }
            for (float t = 0f; t < 25f; t += 0.2f)
            {
                bool tous = true;
                foreach (var hm in debout) if (hm && !hm.AuSol && !Corps(hm.transform).Arrive) tous = false;
                if (tous) break;
                if (bagarre) yield break;
                yield return new WaitForSeconds(0.2f);
            }
            if (auto)
            {
                for (int i = 0; i < debout.Count; i++)
                    if (debout[i] && !debout[i].AuSol) debout[i].Asseoir(auto.transform, sieges[Mathf.Min(i, sieges.Count - 1)], i == 0 ? mainGauche : null, i == 0 ? mainDroite : null);
                yield return new WaitForSeconds(0.6f);
                var pilote = PiloteTrajet.De(auto);
                pilote.Aller(new[] { FinDeRue }, vitesseVoiture);
                Noter("ils repartent en voiture");
                for (float t = 0f; t < 30f && !pilote.Arrive; t += 0.2f) yield return new WaitForSeconds(0.2f);
                while (auto && HommeDeMain.Vu(auto.transform.position, 60f)) yield return new WaitForSeconds(0.3f);
                if (auto) Destroy(auto.gameObject);   // (ceux qui y sont assis en sont les enfants)
                auto = null;
            }
            foreach (var hm in debout) if (hm && !hm.AuSol && !hm.Assis) Destroy(hm.gameObject);
            enJeu.RemoveAll(h => !h || !h.GetComponent<HommeDeMain>().AuSol);
            ApaiserEmployes();
        }

        // L'essai : une visite tout de suite, même s'ils sont encore là (la visite en cours est arrêtée net).
        public void Recommencer()
        {
            StopAllCoroutines();
            bagarre = fusillade = brasDeFer = false;
            EtatActuel = Etat.Calme;
            Lancer();
        }

        // Une nouvelle visite : la voiture d'avant et ceux qui étaient debout ne sont plus là (ceux restés au sol, oui : comme au vol des Hill).
        void Nettoyer()
        {
            CacherArme();
            foreach (var h in enJeu) if (h && !h.GetComponent<HommeDeMain>().AuSol) Destroy(h.gameObject);
            enJeu.Clear();
            if (auto) Destroy(auto.gameObject);
            auto = null;
        }

        // ───── La sauvegarde (audit 2026-12-02 : le moteur des clans lance le racket tout seul, son état ne se perdait plus au chargement) ─────
        // L'état qui dure (payé : la part chaque semaine ; défendu, puni, reculé) ; une visite en cours (arrivée, face-à-face, bagarre…) ne se
        // reprend pas : elle repart au calme, la caisse telle qu'elle était sauvée.
        static bool EtatQuiDure(Etat e) => e == Etat.Paye || e == Etat.Defendu || e == Etat.Puni || e == Etat.Recules;
        public int EtatASauver => EtatQuiDure(EtatActuel) ? (int)EtatActuel : (int)Etat.Calme;

        public void Restaurer(int etat, int humiliations)
        {
            var e = (Etat)etat;
            EtatActuel = System.Enum.IsDefined(typeof(Etat), e) && EtatQuiDure(e) ? e : Etat.Calme;
            Humiliations = Mathf.Max(0, humiliations);
            Tension = 0f;
        }

        // ───── L'essai : la semaine ─────

        public void SemainePayee()
        {
            if (EtatActuel != Etat.Paye || !commerce || !commerce.Caisse) return;
            commerce.Caisse.Retirer(partParSemaine);
            Prevenir("part", partParSemaine);   // son employé lui écrit (le téléphone), pas une ligne à l'écran
            Noter($"la part de la semaine : {partParSemaine} $ pris dans la caisse");
        }

        // Sa demande, aussi quand c'est le JOUEUR qui lui parle le premier, à n'importe quel moment de leur visite (2026-11-30, Benjamin : « avant
        // qu'il rentre, je lui parle et il me dit "il faut que tu parles au chef" alors que je m'adresse à lui » : son dialogue de base, le même
        // que ses hommes, passait quand la demande n'était pas encore lancée par lui).
        public bool Demande => !bagarre && (ARepliquer == Replique.Demande || ARepliquer == Replique.Aucune)
                               && (EtatActuel == Etat.Arrivent || EtatActuel == Etat.EnPlace || EtatActuel == Etat.FaceAFace);
    }
}
