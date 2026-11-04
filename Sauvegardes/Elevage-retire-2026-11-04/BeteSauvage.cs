using UnityEngine;

namespace Ranch
{
    // Sauvage ou pas : ce composant est sur chaque bête qui peut l'être (prefabs Bovin, Cheval, TaureauNoir), avec sa
    // case « Sauvage ». Une bête sauvage est en liberté, à personne : elle ne se laisse pas attraper. Elle flâne sur
    // son territoire, s'enfuit quand on l'approche, et prise au lasso elle se débat : c'est le mini-jeu. Elle tire sur
    // la corde dans tous les sens, rue (elle bondit, tire plus fort, la caméra est secouée) et entraîne le joueur à
    // pied ; il faut cliquer vite (clic gauche) pour la maîtriser avant qu'elle ne se libère. Maîtrisée, la case se
    // décoche : la même bête devient ce que son espèce prévoit (IApprivoisable : un bœuf du ranch mené au lasso, un
    // cheval qu'on peut monter…). Libérée (ou lasso enlevé au clic droit), elle s'enfuit et la corde revient.
    // Une bête qui n'est pas sauvage (case décochée) est à quelqu'un : ce composant ne fait rien, son espèce la mène
    // et elle se laisse attraper. La case se coche et se décoche aussi en jeu, pour tester.
    [RequireComponent(typeof(CharacterController))]
    public class BeteSauvage : MonoBehaviour, ICibleLasso
    {
        enum Etat { Flane, Fuit, SeDebat }

        [Tooltip("Coché : en liberté, à personne ; elle fuit, et se débat au lasso (il faut la maîtriser). Décoché : elle " +
                 "est à quelqu'un et se laisse attraper. Se décoche toute seule une fois maîtrisée ; se change en jeu pour tester.")]
        [SerializeField] bool sauvage;
        [Tooltip("Son nom dans les messages, si son espèce n'en donne pas (un bœuf, un cheval ont le leur).")]
        [SerializeField] string nom = "la bête sauvage";

        [Header("Sur son territoire")]
        [Tooltip("Elle flâne à moins de tant (m) de l'endroit où elle est posée.")]
        [SerializeField, Min(1f)] float rayonTerritoire = 12f;
        [SerializeField, Min(0.1f)] float vitesseFlane = 1.2f;
        [Tooltip("Secondes de pause entre deux déplacements (au hasard entre les deux valeurs).")]
        [SerializeField] Vector2 pauseFlane = new Vector2(2f, 6f);
        [Tooltip("Elle s'enfuit quand le joueur s'approche à moins de tant (m).")]
        [SerializeField, Min(0f)] float distanceFuite = 8f;
        [SerializeField, Min(0.1f)] float vitesseFuite = 6f;
        [Tooltip("Secondes de fuite avant de se calmer, si on ne la suit plus.")]
        [SerializeField, Min(0.1f)] float dureeFuite = 3f;

        [Header("Cheval : s'en approcher (remplace distanceFuite)")]
        [SerializeField] ApprocheSauvage approche = new ApprocheSauvage();
        public ApprocheSauvage Approche => approche;

        [Header("Déplacements")]
        [Tooltip("Distance (m) à laquelle elle voit les obstacles devant elle (murs, clôtures, bêtes) : elle les contourne.")]
        [SerializeField, Min(0.5f)] float vueObstacles = 5f;
        [Tooltip("Directions essayées autour d'elle pour choisir où courir (plus : plus fin, mais plus coûteux).")]
        [SerializeField, Range(4, 32)] int directionsEssayees = 16;
        [Tooltip("Ce que coûte, dans son choix, une direction bouchée devant elle (clôture, mur), face aux 2 que vaut « loin du joueur ». À 3 (avant le " +
                 "2026-10-29), coincée contre la clôture d'un rond, elle restait face à elle et se laissait approcher à 1 m ; plus haut, elle longe la clôture ou " +
                 "file sur le côté du joueur.")]
        [SerializeField, Min(0f)] float poidsObstacles = 6f;

        [Header("Au lasso : le mini-jeu")]
        [Tooltip("Maîtrise au départ (0 à 1) : à 1, elle est maîtrisée ; à 0, elle se libère.")]
        [SerializeField, Range(0.05f, 0.95f)] float maitriseDepart = 0.35f;
        [Tooltip("Maîtrise gagnée à chaque clic gauche.")]
        [SerializeField, Min(0f)] float gainParClic = 0.06f;
        [Tooltip("Maîtrise perdue par seconde : elle se débat sans arrêt.")]
        [SerializeField, Min(0f)] float perteParSeconde = 0.22f;
        [Tooltip("Secondes entre deux ruades (au hasard entre les deux valeurs) : elle bondit, tire fort, la maîtrise chute.")]
        [SerializeField] Vector2 intervalleRuades = new Vector2(1f, 2.5f);
        [Tooltip("Maîtrise perdue d'un coup à chaque ruade.")]
        [SerializeField, Min(0f)] float perteRuade = 0.08f;
        [Tooltip("Hauteur (m) du bond d'une ruade.")]
        [SerializeField, Min(0f)] float hauteurRuade = 0.35f;
        [Tooltip("Vitesse à laquelle elle tire sur la corde (m/s) ; une ruade la multiplie un instant.")]
        [SerializeField, Min(0.1f)] float vitesseDebat = 3.5f;
        [Tooltip("Corde tendue, part de sa traction qui entraîne le joueur à pied (0 : le joueur ne bouge pas, 1 : il suit tout).")]
        [SerializeField, Range(0f, 1f)] float entrainement = 0.35f;
        [Tooltip("Secousse de la caméra (degrés) au plus fort d'une ruade.")]
        [SerializeField, Min(0f)] float secousseRuade = 4f;

        // Un CHEVAL sauvage au lasso, c'est son débourrage (Benjamin, 2026-10-29 ; Docs/Elevage.md) : comme une bête qui se débat, mais beaucoup plus brusque.
        // Il enchaîne, au hasard : TIRER (il tire et rue, comme les autres) ; CHARGER : il se cabre un instant (le signe), puis fonce sur le joueur — encore
        // dans sa course, le joueur est renversé et la maîtrise chute ; un pas de côté à temps, il passe ; TOURNER : il galope en rond autour du joueur, au
        // bout de la corde. Maîtrisé (les clics, comme pour les autres), il n'est plus sauvage : il est débourré.
        [System.Serializable]
        public class DebatCheval
        {
            [Header("Maîtrise (la sienne, plus longue que celle des autres bêtes : on a le temps de vivre ses coups)")]
            [Range(0.05f, 0.95f)] public float maitriseDepart = 0.35f;
            [Tooltip("Maîtrise gagnée à chaque clic. Avec ceux des autres bêtes (0,06 par clic, 0,22 perdu par s), il se libérait en 3 à 4 s.")]
            [Min(0f)] public float gainParClic = 0.02f;
            [Min(0f)] public float perteParSeconde = 0.06f;
            [Tooltip("Maîtrise perdue d'un coup à chaque ruade (quand il tire).")]
            [Min(0f)] public float perteRuade = 0.03f;
            [Header("Menaçant (Benjamin, 2026-10-29 : « il peut s'éloigner, mais ensuite il attaque »)")]
            [Tooltip("Le joueur plus près que ça (m), ou qui s'est approché pendant son dernier coup : il le menace.")]
            [Min(0.5f)] public float distanceMenace = 4f;
            [Tooltip("De combien (m) le joueur doit s'être approché pendant un coup pour que le cheval le prenne pour une menace.")]
            [Min(0f)] public float approcheMenace = 0.8f;
            [Tooltip("Menacé, après avoir tiré (il s'éloigne) ou tourné : la part des fois où il charge ensuite.")]
            [Range(0f, 1f)] public float probaAttaque = 0.85f;
            [Tooltip("Pendant un tour, le joueur plus près que ça (m) : il coupe son tour pour charger.")]
            [Min(0.5f)] public float distanceCoupeTour = 2.5f;
            [Tooltip("Ce qu'il choisit, entre deux coups (sans menace) : tirer, charger, tourner (poids relatifs).")]
            public Vector3 poidsTirerChargerTourner = new Vector3(0.3f, 0.4f, 0.3f);
            [Tooltip("Secondes où il tire et rue avant le coup suivant (min, max).")]
            public Vector2 dureeTirer = new Vector2(1.2f, 2.2f);
            [Header("Charger")]
            [Tooltip("Le signe avant la charge : il se cabre, face au joueur (s). C'est le moment de faire un pas de côté.")]
            [Min(0f)] public float dureeAvantCharge = 0.7f;
            [Tooltip("Vitesse de la charge (m/s).")]
            [Min(0.5f)] public float vitesseCharge = 6f;
            [Tooltip("Il corrige sa course vers le joueur au tout début de la charge (« dureeCorrection »), puis plus du tout : un pas de côté l'évite. " +
                     "(À 7,5 m/s, corrigée sur 30 % de la course et touchant à 1,3 m, aucune charge ne s'évitait : banc DebourrageLasso du 2026-10-29.)")]
            [Min(0f)] public float correctionCharge = 60f;
            [Tooltip("Secondes au début de la charge où il corrige encore sa course.")]
            [Min(0f)] public float dureeCorrection = 0.1f;
            [Tooltip("Secondes au plus d'une charge.")]
            [Min(0.2f)] public float dureeChargeMax = 1.4f;
            [Tooltip("Le joueur à moins de tant (m) de son corps (sa ligne, de l'arrière-main au poitrail) pendant la charge : renversé.")]
            [Min(0.2f)] public float distanceImpact = 0.8f;
            [Tooltip("Le joueur renversé est projeté : vitesse vers l'avant de la charge et vers le haut (m/s).")]
            public Vector2 projection = new Vector2(4f, 2.5f);
            [Tooltip("Secondes à terre (au moins, au plus).")]
            public Vector2 auSol = new Vector2(1.2f, 4f);
            [Header("Tourner")]
            [Tooltip("Secondes où il tourne autour du joueur (min, max).")]
            public Vector2 dureeTour = new Vector2(3f, 4.5f);
            [Tooltip("Vitesse au galop autour du joueur (m/s).")]
            [Min(0.5f)] public float vitesseTour = 6f;
            [Tooltip("Rayon le plus petit du tour (m) ; le plus grand : la corde, un peu moins.")]
            [Min(1f)] public float rayonTourMin = 3f;
            [Tooltip("À terre, le joueur ne tient plus la corde aussi bien : la maîtrise baisse d'autant plus vite (× ça).")]
            [Min(1f)] public float perteAuSol = 2f;
        }

        [Header("Cheval au lasso : son débourrage")]
        [SerializeField] DebatCheval debatCheval = new DebatCheval();

        enum Coup { Tirer, AvantCharge, Charger, Tourner }
        Coup coup;
        float finCoup, debutCoup, sensTour = 1f, distanceJoueur = 99f, distanceDebutCoup = 99f;
        ChevalAnimation animationCheval;
        Vector3 directionCharge;
        Cheval cheval;
        // Pour le banc : le coup en cours, et combien de fois il a renversé le joueur.
        public string CoupEnCours => cheval && etat == Etat.SeDebat ? coup.ToString() : "";
        public int Renversements { get; private set; }

        const float Gravite = 20f;

        public bool Sauvage => sauvage;
        // Le débogage : comme la case, en jeu (Update fait le changement).
        public void PoserSauvage(bool oui) => sauvage = oui;
        // Une bête sauvage se prend au lasso (pour se débattre) ; une bête à quelqu'un, c'est son espèce qu'on attrape.
        public bool PeutEtreAttrapee => sauvage && etat != Etat.SeDebat;
        public bool SeDebat => etat == Etat.SeDebat;
        // La maîtrise du mini-jeu (0 à 1).
        public float Maitrise => maitrise;
        // Son agitation au bout de la corde (0 à 1) : la main qui la tient tremble d'autant.
        public float Agitation { get; private set; }
        // Sa vitesse à plat (m/s) et sa rotation (degrés par seconde) : pour l'animation de son espèce (un cheval galope).
        public float Vitesse { get; private set; }
        public float VitesseLacet { get; private set; }

        // Le nom de son espèce s'il y en a un (« Gaston », « le cheval »), sinon le sien.
        public string Nom => GetComponent<Bovin>() is Bovin bovin && bovin ? bovin.Nom
                           : GetComponent<Cheval>() is Cheval cheval && cheval ? cheval.Nom : nom;

        CharacterController corps;
        Etat etat;
        Vector3 territoire, destination, directionDebat;
        float finPause, finFuite, maitrise, prochaineRuade, prochainChangement, ruade, longueurTenue;
        float lacet, bascule, vitesseVerticale, tempsBloque;
        // La fuite : la direction choisie, et quand la rechoisir.
        Vector3 directionFuite;
        float prochainChoix;
        readonly RaycastHit[] impacts = new RaycastHit[16];
        Mains meneur;
        Lasso lasso;
        Transform joueur;

        void Awake()
        {
            corps = GetComponent<CharacterController>();
            cheval = GetComponent<Cheval>();
            etaitSauvage = sauvage;
            CommencerLiberte();
        }

        void Start()
        {
            var j = FindAnyObjectByType<Joueur>();
            joueur = j ? j.transform : null;
        }

        void OnDisable()
        {
            ArreterSecousse();
            approche.Oublier(cheval);
            approche.RetirerAnneau();
        }

        // Son territoire est là où elle est quand elle devient sauvage (au départ, ou cochée en jeu).
        void CommencerLiberte()
        {
            territoire = transform.position;
            lacet = transform.eulerAngles.y;
            etat = Etat.Flane;
            destination = PointDuTerritoire();
        }

        bool etaitSauvage;

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            // La case changée en jeu (pour tester) : elle devient sauvage là où elle est, ou se calme.
            if (sauvage != etaitSauvage)
            {
                etaitSauvage = sauvage;
                if (sauvage) DevenirSauvage();
                else Calmer();
            }
            if (cheval) approche.Afficher(transform, sauvage);
            if (!sauvage) return;
            Vector3 avant = transform.position;
            float lacetAvant = lacet;
            switch (etat)
            {
                case Etat.Flane: Flaner(dt); break;
                case Etat.Fuit: Fuir(dt); break;
                case Etat.SeDebat: SeDebattre(dt); break;
            }
            // Maîtrisée pendant l'image : elle n'est plus sauvage (et reste droite), plus rien à faire.
            if (!sauvage) return;
            Vector3 fait = transform.position - avant;
            fait.y = 0f;
            Vitesse = Mathf.Lerp(Vitesse, fait.magnitude / dt, 1f - Mathf.Exp(-8f * dt));
            VitesseLacet = Mathf.DeltaAngle(lacetAvant, lacet) / dt;
            // Le corps penche : il rue (l'arrière se lève) au bout de la corde, galope en fuyant.
            float t = Time.time;
            float voulue = etat == Etat.SeDebat ? Mathf.Sin(t * 9f) * 12f * (0.3f + ruade)
                         : etat == Etat.Fuit ? Mathf.Sin(t * 7f) * 3f : 0f;
            bascule = Mathf.Lerp(bascule, voulue, 1f - Mathf.Exp(-15f * dt));
            transform.rotation = Quaternion.Euler(bascule, lacet, 0f);
        }

        // ───── Libre ─────

        void Flaner(float dt)
        {
            // Un cheval : on peut l'approcher, doucement (ApprocheSauvage) ; les autres bêtes s'enfuient dès qu'on est près.
            if (cheval && !animationCheval) animationCheval = GetComponentInChildren<ChevalAnimation>();
            if (cheval ? approche.Suivre(transform, cheval, animationCheval && animationCheval.SeCabre, dt) : JoueurProche())
            {
                if (cheval) Debug.Log($"Ranch : approche : {name} s'enfuit (joueur à {approche.VitesseJoueur:0.0} m/s).", this);
                approche.Oublier(cheval);
                CommencerFuite();
                return;
            }
            // Calmé à la caresse : il n'est plus sauvage et se laisse monter.
            if (cheval && approche.EstCalme)
            {
                Debug.Log($"Ranch : approche : {name} est calmé ({approche.DureeCalme:0} s de caresse).", this);
                approche.Oublier(cheval);
                Maitriser();
                cheval.AccepterLeCavalier();
                cheval.Raler(false, 0f);   // il souffle : c'est fini
                return;
            }
            // Confiant : il s'arrête et se laisse caresser.
            if (cheval && approche.Confiant)
            {
                approche.ArreterGestes(cheval);
                Deplacer(Vector3.zero, dt);
                return;
            }
            // Le joueur dans sa zone, il n'est pas à l'aise (Benjamin, 2026-11-04 : pas orienté vers lui, sa tête le suit, ChevalAnimation.Regarder) : figé, il surveille, et
            // réagit à ce que fait le joueur, jamais au hasard ni vers lui (ApprocheSauvage.Agiter), dans un petit périmètre pour qu'on puisse le rejoindre.
            if (cheval && approche.DansLaZone)
            {
                if (animationCheval && animationCheval.SeCabre)
                {
                    approche.ArreterGestes(cheval);
                    enEcart = false;
                    Deplacer(Vector3.zero, dt);
                    return;
                }
                bool libre = PointEcart(out Vector3 ecart);
                if (approche.Agiter(cheval, transform, !libre) && libre)
                {
                    destination = ecart;
                    enEcart = true;
                }
                if (enEcart)
                {
                    if (AllerVers(destination, approche.vitesseEcart, dt, approche.virageEcart)) enEcart = false;
                }
                else Deplacer(Vector3.zero, dt);
                return;
            }
            enEcart = false;
            if (Time.time < finPause)
            {
                Deplacer(Vector3.zero, dt);
                return;
            }
            if (AllerVers(destination, vitesseFlane, dt))
            {
                finPause = Time.time + Random.Range(pauseFlane.x, pauseFlane.y);
                destination = PointDuTerritoire();
            }
        }

        // La fuite : plusieurs fois par seconde, elle choisit où courir (loin du joueur, là où c'est libre), tourne vers
        // là et court, plus lentement près d'un obstacle. Tant que le joueur la suit, elle continue ; sinon elle se calme.
        void Fuir(float dt)
        {
            // (Un cheval se calme quand même : sinon, dans un rond, on ne pourrait plus jamais le réapprocher.)
            if (!cheval && JoueurProche(distanceFuite * 1.5f)) finFuite = Time.time + dureeFuite;
            if (Time.time >= finFuite)
            {
                etat = Etat.Flane;
                finPause = Time.time + Random.Range(pauseFlane.x, pauseFlane.y);
                destination = PointDuTerritoire();
                return;
            }
            Filer(vitesseFuite, 270f, dt);
        }

        // S'éloigner du joueur, vers là où c'est libre, plus lentement près d'un obstacle.
        void Filer(float vitesse, float degresParSeconde, float dt)
        {
            if (Time.time >= prochainChoix)
            {
                directionFuite = ChoisirDirection(LoinDuJoueur(), 2f, 1.5f, 0.1f);
                prochainChoix = Time.time + 0.2f;
            }
            Tourner(directionFuite, dt, degresParSeconde);
            Vector3 devant = Quaternion.Euler(0f, lacet, 0f) * Vector3.forward;
            float alignement = Mathf.Max(0.3f, Vector3.Dot(devant, directionFuite));
            float prudence = Mathf.Clamp(EspaceLibre(devant) / 2.5f, 0.25f, 1f);
            Deplacer(devant * vitesse * alignement * prudence, dt);
        }

        bool JoueurProche() => JoueurProche(distanceFuite);

        bool JoueurProche(float distance)
        {
            if (!joueur) return false;
            Vector3 ecart = joueur.position - transform.position;
            ecart.y = 0f;
            return ecart.magnitude < distance;
        }

        void CommencerFuite()
        {
            etat = Etat.Fuit;
            finFuite = Time.time + dureeFuite;
            prochainChoix = 0f;
        }

        // À plat, la direction qui l'éloigne du joueur (son cap, s'il n'y a pas de joueur).
        Vector3 LoinDuJoueur()
        {
            Vector3 loin = joueur ? transform.position - joueur.position : Vector3.zero;
            loin.y = 0f;
            return loin.sqrMagnitude > 0.01f ? loin.normalized : Quaternion.Euler(0f, lacet, 0f) * Vector3.forward;
        }

        // La meilleure direction parmi « directionsEssayees » autour d'elle : vers « fuir » (poids « poidsFuite »), libre
        // devant (un mur, une clôture ou une bête proche la rendent mauvaise), vers son territoire si elle en sort
        // (« poidsTerritoire »), proche de son cap (pas de demi-tour brusque), plus un peu de « hasard ».
        Vector3 ChoisirDirection(Vector3 fuir, float poidsFuite, float poidsTerritoire, float hasard)
        {
            Vector3 cap = Quaternion.Euler(0f, lacet, 0f) * Vector3.forward;
            Vector3 versCentre = territoire - transform.position;
            versCentre.y = 0f;
            float dehors = Mathf.Clamp01((versCentre.magnitude - rayonTerritoire) / rayonTerritoire);
            Vector3 retour = versCentre.sqrMagnitude > 0.01f ? versCentre.normalized : Vector3.zero;
            Vector3 meilleure = cap;
            float meilleurScore = float.MinValue;
            int nombre = Mathf.Max(4, directionsEssayees);
            for (int i = 0; i < nombre; i++)
            {
                Vector3 d = Quaternion.Euler(0f, i * 360f / nombre, 0f) * Vector3.forward;
                float libre = EspaceLibre(d) / vueObstacles;
                float score = poidsFuite * Vector3.Dot(d, fuir) + 0.5f * Vector3.Dot(d, cap)
                              + poidsTerritoire * dehors * Vector3.Dot(d, retour) + Random.Range(-hasard, hasard)
                              - poidsObstacles * (1f - libre) * (1f - libre);
                if (score <= meilleurScore) continue;
                meilleurScore = score;
                meilleure = d;
            }
            return meilleure;
        }

        // Combien de mètres (jusqu'à « vueObstacles ») elle peut courir dans cette direction avant de toucher quelque
        // chose de son corps : un mur, une clôture, une autre bête, le joueur. Pas le sol (une pente se monte).
        float EspaceLibre(Vector3 direction)
        {
            Vector3 centre = transform.position + Vector3.up * (corps.center.y);
            int nombre = Physics.SphereCastNonAlloc(centre, corps.radius * 0.8f, direction, impacts, vueObstacles, ~0, QueryTriggerInteraction.Ignore);
            float libre = vueObstacles;
            for (int i = 0; i < nombre; i++)
            {
                var c = impacts[i].collider;
                if (c.transform.IsChildOf(transform) || impacts[i].normal.y > 0.6f) continue;
                // Ce qui la touche déjà (distance 0) compte comme collé à elle.
                libre = Mathf.Min(libre, impacts[i].distance);
            }
            return libre;
        }

        // Un point de son territoire qu'elle peut rejoindre tout droit (sinon le premier essayé : elle ira ailleurs si
        // elle bute).
        // Où s'écarter : quelques pas qui l'éloignent du joueur, dans son petit périmètre, DE PROFIL (Benjamin, 2026-11-04 : à marcher droit à l'opposé, il tournait les
        // fesses vers le joueur à chaque fois) : parmi les directions de biais, celle qui lui demande le moins de tourner. Faux : il est acculé.
        bool enEcart;
        static readonly float[] AnglesEcart = { 90f, -90f, 60f, -60f, 30f, -30f };

        bool PointEcart(out Vector3 point)
        {
            Vector3 loin = LoinDuJoueur(), ici = transform.position, devant = Quaternion.Euler(0f, lacet, 0f) * Vector3.forward;
            float ecartJoueur = joueur ? Vector3.Distance(ici, joueur.position) : 0f, meilleur = float.MinValue;
            bool trouve = false;
            point = ici;
            foreach (float angle in AnglesEcart)
            {
                Vector3 sens = Quaternion.Euler(0f, angle, 0f) * loin;
                Vector3 essai = ici + sens * approche.longueurEcart;
                Vector3 depuisAncre = essai - approche.Ancre;
                depuisAncre.y = 0f;
                if (depuisAncre.magnitude > approche.rayonNerveux) essai = approche.Ancre + depuisAncre.normalized * approche.rayonNerveux;
                Vector3 pas = essai - ici;
                pas.y = 0f;
                if (pas.magnitude < approche.longueurEcart * 0.6f || (joueur && Vector3.Distance(essai, joueur.position) < ecartJoueur)) continue;
                float alignement = Vector3.Dot(pas.normalized, devant);
                if (alignement <= meilleur) continue;
                meilleur = alignement;
                point = essai;
                trouve = true;
            }
            return trouve;
        }

        Vector3 PointDuTerritoire()
        {
            Vector3 premier = territoire;
            for (int essai = 0; essai < 8; essai++)
            {
                var cercle = Random.insideUnitCircle * rayonTerritoire;
                Vector3 point = territoire + new Vector3(cercle.x, 0f, cercle.y);
                if (essai == 0) premier = point;
                if (!corps) return point;
                Vector3 ecart = point - transform.position;
                ecart.y = 0f;
                if (ecart.magnitude < 0.5f || EspaceLibre(ecart.normalized) >= Mathf.Min(ecart.magnitude, vueObstacles)) return point;
            }
            return premier;
        }

        // ───── Au lasso ─────

        public bool Attraper(Mains mains, Lasso lassoQuiPrend)
        {
            if (etat == Etat.SeDebat || mains.BeteMenee) return false;
            approche.Oublier(cheval);
            meneur = mains;
            lasso = lassoQuiPrend;
            etat = Etat.SeDebat;
            maitrise = cheval ? debatCheval.maitriseDepart : maitriseDepart;
            Ruer();
            prochainChangement = 0f;
            // La corde la tient à peu près là où elle a été prise.
            Vector3 ecart = transform.position - mains.Joueur.transform.position;
            ecart.y = 0f;
            longueurTenue = Mathf.Clamp(ecart.magnitude + 1f, 4f, lasso ? lasso.LongueurCorde : 16f);
            // Un cheval commence par tirer, puis enchaîne ses coups.
            coup = Coup.Tirer;
            finCoup = Time.time + Random.Range(debatCheval.dureeTirer.x, debatCheval.dureeTirer.y);
            return true;
        }

        bool JoueurAuSol => meneur && meneur.Joueur.GetComponent<ChuteJoueur>() is ChuteJoueur chute && chute && chute.AuSol;

        public bool TenueAuLasso(Mains mains, Lasso lassoQuiTient) => etat == Etat.SeDebat && meneur == mains && lasso == lassoQuiTient;

        // Clic droit : on lui enlève le lasso, elle s'enfuit.
        public void EnleverLeLasso(Mains mains)
        {
            if (etat == Etat.SeDebat) Liberer();
        }

        // Un clic gauche pendant qu'elle se débat : on la maîtrise un peu plus.
        public void Tirer()
        {
            // À terre (renversé par une charge), il ne tient plus la corde : les clics ne comptent pas.
            if (etat != Etat.SeDebat || JoueurAuSol) return;
            maitrise += cheval ? debatCheval.gainParClic : gainParClic;
            if (maitrise >= 1f) Maitriser();
        }

        void Ruer()
        {
            ruade = 1f;
            if (corps.isGrounded) vitesseVerticale = Mathf.Sqrt(2f * Gravite * hauteurRuade);
            prochaineRuade = Time.time + Random.Range(intervalleRuades.x, intervalleRuades.y);
            prochainChangement = 0f;
        }

        void SeDebattre(float dt)
        {
            // Le lasso rangé ou posé en plein mini-jeu : elle se libère.
            if (!meneur || !lasso || !ReferenceEquals(meneur.Inventaire.EnMain, lasso))
            {
                Liberer();
                return;
            }
            bool auSol = JoueurAuSol;
            maitrise -= (cheval ? debatCheval.perteParSeconde * (auSol ? debatCheval.perteAuSol : 1f) : perteParSeconde) * dt;
            bool tire = !cheval || coup == Coup.Tirer;
            if (tire && Time.time >= prochaineRuade)
            {
                Ruer();
                maitrise -= cheval ? debatCheval.perteRuade : perteRuade;
            }
            if (maitrise <= 0f)
            {
                Liberer();
                return;
            }

            Vector3 positionJoueur = meneur.Joueur.transform.position;
            if (cheval) DebattreCheval(dt, positionJoueur);
            else
            {
                // Elle tire dans tous les sens, surtout loin du joueur, mais pas dans un mur (beaucoup de hasard : elle se débat).
                if (Time.time >= prochainChangement)
                {
                    directionDebat = ChoisirDirection(LoinDuJoueur(), 1.5f, 0f, 0.9f);
                    prochainChangement = Time.time + Random.Range(0.4f, 1.1f);
                }
                Tourner(directionDebat, dt, 360f);
                Deplacer(directionDebat * vitesseDebat * (1f + ruade * 1.5f), dt);
            }
            if (etat != Etat.SeDebat) return;

            // La corde la retient : au-delà de sa longueur, elle est ramenée… et elle entraîne le joueur à pied.
            Vector3 ecart = transform.position - positionJoueur;
            ecart.y = 0f;
            float exces = ecart.magnitude - longueurTenue;
            if (exces > 0f)
            {
                Vector3 sens = ecart.normalized;
                var controleur = meneur.Joueur.GetComponent<CharacterController>();
                bool aPied = controleur && controleur.enabled;
                corps.Move(-sens * exces * (aPied ? 1f - entrainement : 1f));
                if (aPied) controleur.Move(sens * exces * entrainement);
            }

            ruade = Mathf.Max(0f, ruade - dt / 0.5f);
            Agitation = Mathf.Clamp01(0.35f + ruade * 0.65f + (cheval && coup != Coup.Tirer ? 0.3f : 0f));
            float force = secousseRuade * (0.15f + ruade);
            // À terre, c'est la chute qui mène la caméra.
            if (!auSol) meneur.Joueur.SecousseCamera = new Vector2(Mathf.Sin(Time.time * 37f), Mathf.Sin(Time.time * 29f + 1.3f)) * force;
        }

        // ───── Le cheval au lasso : tirer, charger, tourner ─────

        void DebattreCheval(float dt, Vector3 positionJoueur)
        {
            var d = debatCheval;
            Vector3 versJoueur = positionJoueur - transform.position;
            versJoueur.y = 0f;
            float distance = versJoueur.magnitude;
            Vector3 sensJoueur = distance > 0.01f ? versJoueur / distance : Quaternion.Euler(0f, lacet, 0f) * Vector3.forward;
            if (!animationCheval) animationCheval = GetComponentInChildren<ChevalAnimation>();
            bool seCabre = animationCheval && animationCheval.SeCabre;
            distanceJoueur = distance;
            // Le joueur s'approche pendant qu'il tourne autour de lui : il coupe son tour pour charger. Pendant qu'il tire (il s'éloigne), le joueur arrive
            // tout près : il cesse de s'éloigner et l'attaque (CoupSuivant voit la menace).
            if (coup == Coup.Tourner && distance < d.distanceCoupeTour) finCoup = Time.time;
            if (coup == Coup.Tirer && distance < d.distanceMenace && Time.time > debutCoup + 0.5f) finCoup = Time.time;
            // La charge attend la fin du cabrage (un cheval qui se cabre ne court pas).
            if (Time.time >= finCoup && !(coup == Coup.AvantCharge && seCabre && Time.time > debutCoup + 0.2f)) CoupSuivant(sensJoueur);
            cheval.Tension = 1f;
            // Le cabrage se déclenche au début du signe (un instant suffit : l'animation le joue en entier).
            cheval.Cabrage = coup == Coup.AvantCharge && Time.time < debutCoup + 0.15f ? 1f : 0f;
            // Pendant le cabrage, il ne se déplace pas, quel que soit son coup : il se tourne seulement.
            if (seCabre || coup == Coup.AvantCharge)
            {
                Tourner(sensJoueur, dt, 300f);
                Deplacer(Vector3.zero, dt);
                directionCharge = sensJoueur;
                return;
            }
            switch (coup)
            {
                case Coup.Tirer:
                    if (Time.time >= prochainChangement)
                    {
                        directionDebat = ChoisirDirection(LoinDuJoueur(), 1.5f, 0f, 0.9f);
                        prochainChangement = Time.time + Random.Range(0.4f, 1.1f);
                    }
                    Tourner(directionDebat, dt, 360f);
                    Deplacer(directionDebat * vitesseDebat * (1f + ruade * 1.5f), dt);
                    break;

                case Coup.AvantCharge:
                    // Le signe : il se cabre sur place, face au joueur.
                    Tourner(sensJoueur, dt, 400f);
                    Deplacer(Vector3.zero, dt);
                    directionCharge = sensJoueur;
                    break;

                case Coup.Charger:
                {
                    // Il fonce ; au début il corrige vers le joueur, ensuite il file tout droit (un pas de côté l'évite).
                    float ecoule = d.dureeChargeMax - (finCoup - Time.time);
                    if (ecoule < d.dureeCorrection)
                        directionCharge = Vector3.RotateTowards(directionCharge, sensJoueur, d.correctionCharge * Mathf.Deg2Rad * dt, 0f);
                    Tourner(directionCharge, dt, 540f);
                    Deplacer(directionCharge * d.vitesseCharge, dt);
                    // Le joueur contre son corps (de l'arrière-main au poitrail, pas seulement le poitrail : son corps bute sur le joueur avant que le poitrail
                    // ne l'atteigne, et aucune charge ne touchait).
                    Vector3 avantCorps = Quaternion.Euler(0f, lacet, 0f) * Vector3.forward;
                    Vector3 surCorps = transform.position + avantCorps * Mathf.Clamp(Vector3.Dot(positionJoueur - transform.position, avantCorps), -1f, 1.1f);
                    Vector3 versCorps = positionJoueur - surCorps;
                    versCorps.y = 0f;
                    if (versCorps.magnitude <= d.distanceImpact && !JoueurAuSol)
                    {
                        var leJoueur = meneur.Joueur;
                        ChuteJoueur.Renverser(leJoueur, directionCharge * d.projection.x + Vector3.up * d.projection.y, d.auSol.x, d.auSol.x, d.auSol.y);
                        Renversements++;
                        // Le joueur bousculé lâche : le lasso se défait, le cheval s'enfuit, il faut recommencer (Benjamin, 2026-10-29).
                        Liberer();
                        return;
                    }
                    // Passé le joueur (il s'éloigne de lui de nouveau) : la charge est finie.
                    else if (ecoule > 0.3f && Vector3.Dot(directionCharge, sensJoueur) < -0.2f && distance > 3f) finCoup = Time.time;
                    break;
                }

                case Coup.Tourner:
                {
                    // En rond autour du joueur, au bout de la corde : la tangente, plus ce qu'il faut pour garder le rayon.
                    float rayon = Mathf.Clamp(longueurTenue - 0.8f, d.rayonTourMin, longueurTenue);
                    Vector3 tangente = Vector3.Cross(Vector3.up, -sensJoueur) * sensTour;
                    Vector3 voulu = (tangente + sensJoueur * Mathf.Clamp((distance - rayon) * 0.6f, -0.8f, 0.8f)).normalized;
                    Tourner(voulu, dt, 360f);
                    Vector3 devant = Quaternion.Euler(0f, lacet, 0f) * Vector3.forward;
                    float prudence = Mathf.Clamp(EspaceLibre(devant) / 2f, 0.3f, 1f);
                    Deplacer(devant * d.vitesseTour * Mathf.Max(0.4f, Vector3.Dot(devant, voulu)) * prudence, dt);
                    // Bloqué (une clôture) : il repart dans l'autre sens.
                    if (prudence < 0.35f && Random.value < dt * 2f) sensTour = -sensTour;
                    break;
                }
            }
        }

        // Le coup suivant, au hasard selon les poids ; jamais deux charges de suite.
        void CoupSuivant(Vector3 sensJoueur)
        {
            var d = debatCheval;
            debutCoup = Time.time;
            // Menacé (le joueur tout près, ou qui s'est approché pendant le coup qui finit) : après s'être éloigné ou avoir tourné, il attaque, le plus souvent.
            bool menace = distanceJoueur < d.distanceMenace || distanceDebutCoup - distanceJoueur > d.approcheMenace;
            bool depuisTirerOuTourner = coup == Coup.Tirer || coup == Coup.Tourner;
            distanceDebutCoup = distanceJoueur;
            if (menace && depuisTirerOuTourner && Random.value < d.probaAttaque)
            {
                coup = Coup.AvantCharge;
                finCoup = Time.time + Mathf.Max(d.dureeAvantCharge, animationCheval ? animationCheval.DureeCabrage : 0f);
                return;
            }
            var poids = d.poidsTirerChargerTourner;
            if (coup == Coup.Charger || coup == Coup.AvantCharge) poids.y = 0f;
            float total = Mathf.Max(0.001f, poids.x + poids.y + poids.z), tirage = Random.value * total;
            if (coup == Coup.AvantCharge)
            {
                coup = Coup.Charger;
                finCoup = Time.time + d.dureeChargeMax;
                return;
            }
            if (tirage < poids.y)
            {
                coup = Coup.AvantCharge;
                // Le signe dure au moins le clip du cabrage (la charge part quand il est retombé).
                finCoup = Time.time + Mathf.Max(d.dureeAvantCharge, animationCheval ? animationCheval.DureeCabrage : 0f);
            }
            else if (tirage < poids.y + poids.z)
            {
                coup = Coup.Tourner;
                sensTour = Random.value < 0.5f ? -1f : 1f;
                finCoup = Time.time + Random.Range(d.dureeTour.x, d.dureeTour.y);
            }
            else
            {
                coup = Coup.Tirer;
                finCoup = Time.time + Random.Range(d.dureeTirer.x, d.dureeTirer.y);
            }
        }

        // Maîtrisée : elle n'est plus sauvage (la case se décoche) ; elle devient ce que son espèce prévoit
        // (IApprivoisable), et ce qu'elle laisse au bout de la corde y reste (un bœuf mené) ; sinon la corde revient.
        void Maitriser()
        {
            var mains = meneur;
            var lassoQuiTient = lasso;
            ArreterSecousse();
            meneur = null;
            lasso = null;
            Agitation = Vitesse = VitesseLacet = 0f;
            transform.rotation = Quaternion.Euler(0f, lacet, 0f);
            // Plus de débat (sinon « SeDebat » restait vrai après la maîtrise).
            etat = Etat.Flane;
            sauvage = etaitSauvage = false;
            var resteAuBout = GetComponent<IApprivoisable>()?.Apprivoiser(mains);
            if (lassoQuiTient) lassoQuiTient.ChangerDeCible(resteAuBout);
        }

        // Cochée en jeu : son espèce la lâche (plus de pâturage, plus de cavalier…), elle est en liberté là où elle est.
        void DevenirSauvage()
        {
            GetComponent<IApprivoisable>()?.DevenirSauvage();
            CommencerLiberte();
        }

        // Décochée en jeu : si elle se débattait, elle est lâchée ; elle se tient droite, son espèce reprend la main.
        void Calmer()
        {
            if (etat == Etat.SeDebat) Liberer();
            approche.Oublier(cheval);
            etat = Etat.Flane;
            Agitation = Vitesse = VitesseLacet = 0f;
            transform.rotation = Quaternion.Euler(0f, lacet, 0f);
        }

        // Elle se libère (ou on lui enlève le lasso) : elle s'enfuit, la corde revient.
        void Liberer()
        {
            ArreterSecousse();
            meneur = null;
            lasso = null;
            Agitation = 0f;
            CommencerFuite();
        }

        // La fin du mini-jeu (maîtrisée, libérée, calmée) : la caméra du joueur se calme, et un cheval quitte ses poses de débat (cabrage, tension).
        void ArreterSecousse()
        {
            if (meneur && meneur.Joueur && !JoueurAuSol) meneur.Joueur.SecousseCamera = Vector2.zero;
            if (cheval)
            {
                cheval.Cabrage = 0f;
                cheval.Tension = 0f;
            }
            coup = Coup.Tirer;
        }

        // Son territoire en debug (vue Scene ; vue Game avec les Gizmos) : le cercle où elle flâne, sélectionnée.
        void OnDrawGizmosSelected()
        {
            if (!sauvage) return;
            Vector3 c = Application.isPlaying ? territoire : transform.position;
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.9f);
            const int n = 48;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                Gizmos.DrawLine(c + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * rayonTerritoire + Vector3.up * 0.1f,
                                c + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * rayonTerritoire + Vector3.up * 0.1f);
            }
        }

        // ───── Le corps ─────

        // Vers « point », en tournant d'abord vers lui ; vrai une fois arrivée (ou bloquée : elle ira ailleurs).
        bool AllerVers(Vector3 point, float vitesse, float dt, float degresParSeconde = 180f)
        {
            Vector3 ecart = point - transform.position;
            ecart.y = 0f;
            if (ecart.magnitude < 0.3f) return true;
            Vector3 sens = ecart.normalized;
            Tourner(sens, dt, degresParSeconde);
            Vector3 devant = Quaternion.Euler(0f, lacet, 0f) * Vector3.forward;
            float alignement = Mathf.Max(0.2f, Vector3.Dot(devant, sens));
            Vector3 avant = transform.position;
            Deplacer(devant * vitesse * alignement, dt);
            Vector3 fait = transform.position - avant;
            fait.y = 0f;
            tempsBloque = fait.magnitude < vitesse * alignement * dt * 0.3f ? tempsBloque + dt : 0f;
            if (tempsBloque < 1.5f) return false;
            tempsBloque = 0f;
            return true;
        }

        void Tourner(Vector3 sens, float dt, float degresParSeconde)
        {
            if (sens.sqrMagnitude < 0.0001f) return;
            float voulu = Mathf.Atan2(sens.x, sens.z) * Mathf.Rad2Deg;
            float nouveau = Mathf.MoveTowardsAngle(lacet, voulu, degresParSeconde * dt);
            // Un cheval est long : en pivotant, sa tête ou sa croupe ne doit pas entrer dans un obstacle (il ne pivote pas plus).
            if (cheval && BoutsDansUnObstacle(nouveau) && !BoutsDansUnObstacle(lacet)) return;
            lacet = nouveau;
        }

        // Un pas : « horizontal » (m/s), avec la gravité (et le bond des ruades).
        void Deplacer(Vector3 horizontal, float dt)
        {
            if (corps.isGrounded && vitesseVerticale < 0f) vitesseVerticale = -2f;
            vitesseVerticale -= Gravite * dt;
            if (cheval) horizontal = GlisserLeLongDesObstacles(horizontal, dt);
            corps.Move((horizontal + Vector3.up * vitesseVerticale) * dt);
        }

        // ───── Un corps long (le cheval) : sa capsule n'est qu'au milieu de lui ─────
        // La tête et la croupe dépassent d'un mètre devant et derrière : sans ça, elles passaient à travers la clôture du rond (69 cm au plus, banc
        // DebourrageLasso du 2026-10-29). Avant chaque pas, une sphère au poitrail et une à la croupe, lancées dans le sens du pas : un obstacle devant, il
        // glisse le long au lieu d'y entrer ; en pivotant, il ne tourne pas plus si l'une d'elles y entrerait. Le joueur n'est pas un obstacle (la charge le touche).
        const float AvantDuCorps = 1.1f, ArriereDuCorps = 1.0f, RayonDesBouts = 0.3f;

        Vector3 BoutDuCorps(float lacetVoulu, float decalage) =>
            transform.position + Vector3.up * corps.center.y + Quaternion.Euler(0f, lacetVoulu, 0f) * Vector3.forward * decalage;

        bool ObstacleDuCorps(Collider c, Vector3 normale) =>
            c && !c.isTrigger && !c.transform.IsChildOf(transform) && normale.y <= 0.6f && !(joueur && c.transform.IsChildOf(joueur));

        readonly Collider[] chevauches = new Collider[8];

        bool BoutsDansUnObstacle(float lacetVoulu)
        {
            foreach (float d in new[] { AvantDuCorps, -ArriereDuCorps })
            {
                int n = Physics.OverlapSphereNonAlloc(BoutDuCorps(lacetVoulu, d), RayonDesBouts, chevauches, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var c = chevauches[i];
                    if (c is TerrainCollider || !ObstacleDuCorps(c, Vector3.zero)) continue;
                    // Le sol sous lui (une dalle, le sable) n'est pas un obstacle.
                    if (c.bounds.max.y <= transform.position.y + 0.15f) continue;
                    return true;
                }
            }
            return false;
        }

        Vector3 GlisserLeLongDesObstacles(Vector3 horizontal, float dt)
        {
            float pas = horizontal.magnitude * dt;
            if (pas < 1e-5f) return horizontal;
            for (int passe = 0; passe < 2; passe++)
            {
                Vector3 sens = horizontal.normalized;
                bool coupe = false;
                foreach (float d in new[] { AvantDuCorps, -ArriereDuCorps })
                {
                    int n = Physics.SphereCastNonAlloc(BoutDuCorps(lacet, d), RayonDesBouts, sens, impacts, pas + 0.05f, ~0, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < n; i++)
                    {
                        var h = impacts[i];
                        if (!ObstacleDuCorps(h.collider, h.normal) || h.collider is TerrainCollider) continue;
                        Vector3 normale = Vector3.ProjectOnPlane(h.normal, Vector3.up).normalized;
                        if (normale.sqrMagnitude < 0.01f || Vector3.Dot(horizontal, normale) >= 0f) continue;
                        // Il garde ce qui longe l'obstacle, pas ce qui y entre.
                        horizontal = Vector3.ProjectOnPlane(horizontal, normale);
                        coupe = true;
                    }
                }
                if (!coupe || horizontal.sqrMagnitude < 1e-6f) break;
                pas = horizontal.magnitude * dt;
            }
            return horizontal;
        }
    }
}
