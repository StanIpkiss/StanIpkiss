using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Le lasso : un objet du joueur (inventaire), à pied comme à cheval. En main, clic gauche maintenu : la main se lève
    // et la boucle tourne au-dessus de la tête, un peu à droite, de plus en plus vite et de plus en plus large (la portée
    // grandit). Relâché : elle part vers le centre de l'écran, en cloche, avec l'élan de la main (au galop, elle va plus
    // loin). Si elle passe sur un bœuf libre (même échappé), elle se referme sur son cou : son poids et sa
    // qualité s'affichent (FicheLasso), et le joueur choisit (colonne) : il le suit sans corde, ou il est relâché. Sinon, elle
    // retombe et reste là jusqu'au clic gauche, qui la ramène. La corde ne dépasse pas sa longueur : tendue, elle retient la boucle.
    // La boucle et la corde sont dessinées en jeu (deux LineRenderer, dans le monde) ; le rouleau en main est un modèle.
    // En l'air, leur forme est calculée ; au sol, c'est une vraie corde simulée (CordeSimulee) : elle se déforme contre
    // les obstacles, s'y accroche, et la boucle traînée suit le sol.
    // Prefab Objets/Lasso ; son prix est dans ReglagesRanch (Matériel pour les bêtes).
    // Après Cheval (ordre d'exécution) : à cheval, la main est déjà à sa place quand la corde est dessinée.
    [DefaultExecutionOrder(100)]
    public partial class Lasso : ObjetTenu
    {
        // Enroule : le joueur tire la corde à lui (la boucle glisse au sol) ; Revient : la boucle, tout près, rentre dans le rouleau.
        enum Etat { Roule, Tourne, Vole, AuSol, Enroule, Revient, Attache }

        [Header("Modèle")]
        [Tooltip("Le rouleau de corde (à plat, centré sur son pivot) : la corde part de son bord.")]
        [SerializeField] Transform rouleau;
        [Tooltip("Rayon du rouleau (m) : la corde part du bord, en haut quand il est en main.")]
        [SerializeField, Min(0.01f)] float rayonRouleau = 0.13f;
        [Tooltip("La boucle, dessinée dans le monde (cachée tant que le lasso est roulé).")]
        [SerializeField] LineRenderer boucle;
        [Tooltip("La corde entre la main et la boucle, dessinée dans le monde.")]
        [SerializeField] LineRenderer corde;

        [Header("En main")]
        [Tooltip("Rotation du rouleau en main (degrés), par rapport à la caméra : il est tenu presque debout, face à soi.")]
        [SerializeField] Vector3 rotationEnMain = new Vector3(-70f, -20f, 0f);
        [Tooltip("La main qui fait tourner la boucle, à hauteur des yeux, à droite : position par rapport à la caméra.")]
        [SerializeField] Vector3 mainQuiTourne = new Vector3(0.4f, -0.05f, 0.5f);

        [Header("Faire tourner (clic gauche maintenu)")]
        [Tooltip("Centre de la boucle qui tourne, par rapport à la caméra : au-dessus de la tête, un peu à droite (on n'en " +
                 "voit que le bord, en haut de l'écran).")]
        [SerializeField] Vector3 centreAuDessus = new Vector3(0.45f, 0.55f, 0.35f);
        [Tooltip("Rayon de la boucle (m) au début et à pleine charge.")]
        [SerializeField] Vector2 rayonTourne = new Vector2(0.35f, 0.6f);
        [Tooltip("Tours par seconde au début et à pleine charge.")]
        [SerializeField] Vector2 toursParSeconde = new Vector2(1.2f, 2.8f);
        [Tooltip("La boucle qui tourne penche vers l'avant de tant (degrés) : presque à plat au-dessus de la tête.")]
        [SerializeField] float inclinaisonBoucle = 10f;
        [Tooltip("Secondes pour atteindre la pleine charge (portée maximum).")]
        [SerializeField, Min(0.05f)] float dureeCharge = 1.2f;

        [Header("Lancer (au relâché)")]
        [Tooltip("Vitesse de la boucle (m/s) lancée sans charge, puis à pleine charge.")]
        [SerializeField] Vector2 vitesseLancer = new Vector2(8f, 18f);
        [Tooltip("Elle part un peu au-dessus du centre de l'écran (degrés) : elle retombe en cloche.")]
        [SerializeField] float angleLancer = 6f;
        [Tooltip("Part de l'élan de la main (marche, galop, coup de poignet) donnée à la boucle.")]
        [SerializeField, Range(0f, 1f)] float partElanMain = 0.8f;
        [Tooltip("Gravité sur la boucle (m/s²).")]
        [SerializeField, Min(0f)] float gravite = 12f;
        [Tooltip("Rayon de la boucle ouverte, en vol (m).")]
        [SerializeField, Min(0.1f)] float rayonVol = 0.7f;
        [Tooltip("Une bête dont le corps passe à moins de tant (m) du centre de la boucle est attrapée.")]
        [SerializeField, Min(0.1f)] float rayonPrise = 0.8f;
        [Tooltip("Épaisseur de la boucle en vol, pour les collisions (m) : elle rebondit sur un poteau, glisse d'une barre.")]
        [SerializeField, Min(0.01f)] float rayonCollision = 0.12f;
        float tempsAttache;
        public Material MateriauCorde => corde ? corde.sharedMaterial : null;
        [Tooltip("Longueur de la corde (m) : la boucle ne va pas plus loin.")]
        [SerializeField, Min(2f)] float longueurCorde = 16f;

        [Header("Forme de la boucle")]
        [Tooltip("La boucle se resserre près du nœud, en goutte (1 : un cercle, 0,3 : très pincée).")]
        [SerializeField, Range(0.2f, 1f)] float pincement = 0.5f;
        [Tooltip("Irrégularité du contour (part du rayon) : une corde n'est jamais un cercle parfait.")]
        [SerializeField, Range(0f, 0.3f)] float irregularite = 0.08f;
        [Tooltip("La boucle ondule hors de son plan (part du rayon), en tournant et en vol.")]
        [SerializeField, Range(0f, 0.3f)] float ondulation = 0.07f;
        [Tooltip("En tournant, le côté loin de la main s'affaisse (part du rayon).")]
        [SerializeField, Range(0f, 0.6f)] float affaissement = 0.25f;
        [Tooltip("La corde et la boucle restent à tant (m) au-dessus du sol.")]
        [SerializeField, Min(0f)] float auDessusDuSol = 0.015f;

        [Header("Corde au sol (simulée : elle se déforme contre les obstacles)")]
        [SerializeField] CordeSimulee.Reglages simulationCorde = new CordeSimulee.Reglages
        {
            gravite = 9.81f, amortissement = 0.98f, frottement = 0.6f, raideurBoucle = 0.6f, rayonObstacles = 0.05f, passes = 8,
            vitesseMax = 6f,
        };

        [Header("Enrouler la corde (clic gauche, une fois la boucle retombée)")]
        [Tooltip("Mètres de corde enroulés par seconde, en moyenne : la main tire par à-coups, la boucle glisse au sol vers le joueur.")]
        [SerializeField, Min(0.1f)] float vitesseEnroulement = 5f;
        [Tooltip("Tractions par seconde (la main tire, puis revient chercher la corde).")]
        [SerializeField, Min(0.1f)] float tractionsParSeconde = 2.2f;
        [Tooltip("Taille du geste de la main qui enroule (m).")]
        [SerializeField, Min(0f)] float gesteEnroulement = 0.07f;
        [Tooltip("Le rouleau tourne de tant (degrés) par mètre de corde enroulé.")]
        [SerializeField] float tourParMetre = 60f;
        [Tooltip("Corde dehors, le rouleau est plus petit : sa taille quand toute la corde est déroulée (1 : pas de changement).")]
        [SerializeField, Range(0.5f, 1f)] float rouleauDeroule = 0.8f;
        [Tooltip("À cette distance (m, à plat), la boucle quitte le sol et rentre dans le rouleau.")]
        [SerializeField, Min(0.2f)] float distanceRangement = 1.2f;
        [Tooltip("Secondes au moins pour que la fin de la corde et la boucle, tout près, rentrent dans le rouleau (plus " +
                 "s'il reste beaucoup de corde : même rythme que l'enroulement).")]
        [SerializeField, Min(0.05f)] float dureeRetour = 0.3f;
        [Tooltip("La corde pend de tant (part de sa longueur) quand elle n'est pas tendue.")]
        [SerializeField, Range(0f, 0.5f)] float mou = 0.12f;
        [Tooltip("Rayon de la boucle refermée sur le cou d'une bête (m).")]
        [SerializeField, Min(0.05f)] float rayonCou = 0.28f;
        [Tooltip("Cheval : la boucle serre son vrai cou, entre les os « neck_1 » (0) et « neck_2 » (1) : où (0 à 1). (Entre neck_2 et la tête, elle était juste derrière la mâchoire.)")]
        [SerializeField, Range(0f, 1f)] float placeSurLeCou = 0.6f;
        [Tooltip("Cheval : ce que la boucle laisse entre elle et la peau du cou (m).")]
        [SerializeField, Range(0f, 0.1f)] float margeCou = 0.02f;

        // Des points serrés (une douzaine de centimètres sur la boucle) : elle ne passe pas entre eux autour d'un poteau.
        const int PointsBoucle = 36, PointsCorde = 64;

        // Tous les lassos (en main, rangés ou posés) : le premier sert de modèle aux lassos achetés.
        static readonly List<Lasso> tous = new List<Lasso>();
        public static IReadOnlyList<Lasso> Tous => tous;

        // Cette bête est-elle tenue au bout d'un lasso ? (on peut alors monter à cheval avec elle)
        public static bool Retient(Bovin bete) => QuiTient(bete);

        // Le lasso qui la tient (null : aucun).
        public static Lasso QuiTient(Bovin bete)
        {
            foreach (var lasso in tous) if (lasso.etat == Etat.Attache && ReferenceEquals(lasso.cible, bete)) return lasso;
            return null;
        }

        // Clic gauche, une bête du ranch au bout : il tire la corde à lui (Bovin.TenirTete).
        // Un coup par clic ; le garder ne fait rien de plus.
        public int Tirages { get; private set; }
        float dernierTirage = -10f;
        float poidsTire;

        // Roulé dans la main (ni lancé, ni au sol, ni sur une bête) : on peut le poser ([G]).
        public bool Roule => etat == Etat.Roule;

        // La bête du ranch au bout de la corde (null : rien, ou une bête sauvage, un cheval).
        public Bovin BeteTenue => Attachee as Bovin;

        // La boucle quitte son cou et la corde revient, sans la relâcher : elle suit le joueur (Bovin, « Faire suivre »).
        public void Detacher()
        {
            if (etat != Etat.Attache) return;
            Ramener();
            cible = null;
        }

        // La bête attrapée existe encore (pas détruite : vendue, devenue un taureau du ranch…).
        bool CibleValide => cible as Object;

        // La boucle est partie, en l'air.
        public bool EnVol => etat == Etat.Vole;
        // Ce qui est au bout de la corde (null : rien) : le cheval peut la tenir (CordeDeSelle).
        public ICibleLasso Attachee => etat == Etat.Attache && CibleValide ? cible : null;
        // Le cou d'une bête, dans le monde : la corde de selle y arrive.
        public static Vector3 CouDeLaBete(ICibleLasso bete) => bete.transform.TransformPoint(CouDe(bete));

        // Le cheval lui rend la corde : la boucle est de nouveau sur cette bête, le lasso en main.
        public void Rattacher(ICibleLasso bete)
        {
            cible = bete;
            sauvageTenue = null;
            couLocal = CouDe(bete);
            PreparerCou(bete);
            etat = Etat.Attache;
        }

        public override TypeObjet Type => TypeObjet.Lasso;
        public override string Nom => "le lasso";
        public float LongueurCorde => longueurCorde;

        Mains mains;
        Etat etat;
        float charge, angle, temps, poidsLevee, rayonBoucle;
        // La corde déroulée quand la boucle est tombée : on ne s'éloigne pas plus sans la traîner (elle raccourcit en enroulant).
        float longueurDeroulee;
        // Le geste d'enroulement (0 à 1), l'angle du rouleau qui tourne, sa taille du moment.
        float poidsEnroule, tempsEnroule, angleRouleau, tailleRouleau = 1f;
        Vector3 positionBoucle, vitesseBoucle, mainPrecedente, vitesseMain;
        // Le rangement final : la corde et la boucle figées, la distance de chaque point de corde à la main (le long de
        // la corde), la longueur à rentrer, la durée, le petit rebond du rouleau une fois rangé.
        readonly Vector3[] cheminCorde = new Vector3[PointsCorde];
        readonly Vector3[] cheminBoucle = new Vector3[PointsBoucle];
        readonly float[] abscisses = new float[PointsCorde];
        float longueurFinale, dureeFinale = 0.3f, rebondRouleau;
        ICibleLasso cible;
        // La bête attrapée, si elle est sauvage : le mini-jeu (elle se débat). Disparaît une fois maîtrisée.
        BeteSauvage sauvageTenue;
        Vector3 couLocal, dernierCou;
        readonly Collider[] proches = new Collider[16];
        readonly RaycastHit[] impacts = new RaycastHit[16];
        readonly Vector3[] pointsBoucle = new Vector3[PointsBoucle];
        readonly Vector3[] pointsCorde = new Vector3[PointsCorde];
        // Les irrégularités de la boucle, tirées au hasard à chaque lancer (et à chaque chute : elle retombe autrement).
        readonly float[] phases = { 0.7f, 2.1f, 4.4f };
        // La corde au sol, simulée (voir CordeSimulee), et sa sonde de collision.
        CordeSimulee simulation;

        void TirerForme()
        {
            for (int i = 0; i < phases.Length; i++) phases[i] = Random.Range(0f, Mathf.PI * 2f);
        }

        protected override void Awake()
        {
            base.Awake();
            tous.Add(this);
            // La sonde : une petite sphère (trigger, ignorée des rayons) qui mesure les chevauchements de la corde avec les obstacles.
            // Un lasso copié (acheté) a déjà celle de son modèle.
            var existante = transform.Find("SondeCorde");
            var sonde = existante ? existante.GetComponent<SphereCollider>() : null;
            if (!sonde)
            {
                var objetSonde = new GameObject("SondeCorde") { layer = 2 };
                objetSonde.transform.SetParent(transform, false);
                sonde = objetSonde.AddComponent<SphereCollider>();
                sonde.isTrigger = true;
            }
            simulation = new CordeSimulee(PointsCorde, PointsBoucle, sonde, auDessusDuSol,
                c => mains && (AuJoueur(c) || (CibleValide && c.transform.IsChildOf(cible.transform))), SolSous);
            Cacher();
        }

        void OnDestroy() => tous.Remove(this);

        // Un lasso neuf, rangé : une copie de celui-ci.
        public Lasso Copier()
        {
            var copie = Instantiate(this);
            copie.name = "Lasso";
            copie.Ranger();
            return copie;
        }

        // Ce qui est au bout de la corde change : une bête sauvage maîtrisée laisse sa place à son espèce (un bœuf
        // mené reste attaché) ; null : plus rien, la corde revient.
        public void ChangerDeCible(ICibleLasso nouvelle)
        {
            cible = nouvelle;
            sauvageTenue = nouvelle as BeteSauvage;
            if (nouvelle != null) couLocal = CouDe(nouvelle);
            PreparerCou(nouvelle);
        }

        // ───── En main ─────

        public override void Sortir(Mains mains)
        {
            this.mains = mains;
            Reinitialiser();
            base.Sortir(mains);
            mainPrecedente = PointMain();
            vitesseMain = Vector3.zero;
        }

        // Pas pendant un geste, un menu, au volant, ni curseur libre (le clic sert alors à l'interface).
        bool PeutUtiliser() => Cursor.lockState == CursorLockMode.Locked && !mains.Occupe && !mains.MenuOuvert && !mains.Vehicule
                               && ReferenceEquals(mains.Inventaire.EnMain, this);

        void Update()
        {
            if (!EnMain || !mains) return;
            float dt = Time.deltaTime;
            var souris = Mouse.current;
            bool peut = PeutUtiliser() && souris != null;
            bool appui = peut && souris.leftButton.isPressed;
            bool clic = peut && souris.leftButton.wasPressedThisFrame;
            bool clicDroit = peut && souris.rightButton.wasPressedThisFrame;
            if (BeteTenue && clic)
            {
                Tirages++;
                dernierTirage = Time.time;
            }
            switch (etat)
            {
                case Etat.Roule:
                    // (2026-12-17) même si des bêtes suivent déjà : elles suivent sans corde, on peut en prendre une autre.
                    // (2026-12-18, Benjamin : « pas du tout fan de pouvoir attraper plusieurs bêtes en même temps ») : une bête au bout de
                    // sa corde, à pied : le lasso ne se relance pas tant qu'on ne l'a pas lâchée ou déposée
                    if (clic && (mains.Monture || mains.BetesMenees.Count == 0))
                    {
                        etat = Etat.Tourne;
                        charge = 0f;
                    }
                    // (2026-12-18) clic droit : la dernière bête attrapée est lâchée (dans un pâturage, elle y vit ; dehors, elle reste là)
                    else if (clicDroit && !mains.Monture && mains.BetesMenees.Count > 0)
                        mains.BetesMenees[mains.BetesMenees.Count - 1].EnleverLeLasso(mains);
                    break;
                case Etat.Tourne:
                    if (!peut) etat = Etat.Roule;
                    else if (appui)
                    {
                        charge = Mathf.Min(1f, charge + dt / dureeCharge);
                        angle += 360f * Mathf.Lerp(toursParSeconde.x, toursParSeconde.y, charge) * dt;
                    }
                    else Lancer();
                    break;
                case Etat.Vole:
                    Voler(dt);
                    break;
                case Etat.AuSol:
                    // Elle reste où elle est tombée, jusqu'au clic ; si on s'éloigne trop, on la traîne (la corde simulée
                    // a sa longueur).
                    if (clic) Ramener();
                    break;
                case Etat.Enroule:
                    Enrouler(dt);
                    break;
                case Etat.Revient:
                    Rentrer(dt);
                    break;
                case Etat.Attache:
                    // Clic droit : on lui enlève le lasso. Un taureau qui se débat : chaque clic gauche le maîtrise un peu plus. Un cheval à soi : tenir le clic le tire vers soi.
                    if (CibleValide && clicDroit) cible.EnleverLeLasso(mains);
                    else if (sauvageTenue && (sauvageTenue.TenuDoux ? appui : clic && sauvageTenue.SeDebat)) sauvageTenue.Tirer();
                    // Lâchée, libérée, vendue… : la corde revient.
                    if (!CibleValide || !cible.TenueAuLasso(mains, this))
                    {
                        Ramener();
                        cible = null;
                    }
                    // (2026-12-18, Benjamin : « ça me met la corde au-dessus de la tête et ça lâche le lasso » → « oui, que le lasso reste sur la
                    // bête ») : la boucle ne revient plus toute seule après `delaiCorde` ; elle reste sur son cou jusqu'à ce qu'on la lâche
                    // (2026-12-17, Benjamin : « quand on prend une bête, ça affiche son poids et sa qualité »)
                    else if (!mains.Occupe && !mains.MenuOuvert) FicheLasso.Montrer(BeteTenue);
                    break;
            }
        }

        // Relâché : la boucle part du haut de sa rotation, vers le centre de l'écran, avec l'élan de la main.
        void Lancer()
        {
            var camera = mains.CameraJoueur;
            Vector3 direction = Quaternion.AngleAxis(-angleLancer, camera.right) * camera.forward;
            positionBoucle = camera.TransformPoint(centreAuDessus);
            vitesseBoucle = direction * Mathf.Lerp(vitesseLancer.x, vitesseLancer.y, charge) + vitesseMain * partElanMain;
            rayonBoucle = Mathf.Lerp(rayonTourne.x, rayonTourne.y, charge);
            temps = 0f;
            TirerForme();
            etat = Etat.Vole;
        }

        void Voler(float dt)
        {
            temps += dt;
            // En l'air, la boucle s'ouvre jusqu'à sa taille de vol.
            rayonBoucle = Mathf.MoveTowards(rayonBoucle, rayonVol, dt * 2f);
            Vector3 avant = positionBoucle;
            vitesseBoucle += Vector3.down * gravite * dt;
            positionBoucle += vitesseBoucle * dt;

            // La corde au bout : tendue, elle retient la boucle, qui retombe.
            Vector3 main = PointMain();
            Vector3 ecart = positionBoucle - main;
            if (ecart.magnitude > longueurCorde)
            {
                Vector3 sens = ecart.normalized;
                positionBoucle = main + sens * longueurCorde;
                float sortante = Vector3.Dot(vitesseBoucle, sens);
                if (sortante > 0f) vitesseBoucle -= sens * sortante;
            }

            var bete = BeteSous(positionBoucle);
            if (bete != null)
            {
                Attraper(bete);
                return;
            }
            if (Obstacle(avant, positionBoucle, out var touche))
            {
                Vector3 trajet = positionBoucle - avant;
                // Là où la boucle (son épaisseur) touche l'obstacle.
                Vector3 contre = avant + trajet.normalized * touche.distance;
                Vector3 vol = vitesseBoucle;
                vol.y = 0f;
                if (touche.normal.y >= 0.5f && Portee(contre, touche.point.y))
                {
                    // Un sol (ou un dessus assez large) : elle s'y pose.
                    positionBoucle = new Vector3(contre.x, touche.point.y, contre.z);
                    Tomber();
                    return;
                }
                if (touche.normal.y >= 0.5f)
                {
                    // Le dessus d'une barre, d'un poteau : trop étroit pour la porter, elle glisse et tombe à côté.
                    Vector3 aCote = contre - touche.collider.bounds.center;
                    aCote.y = 0f;
                    if (aCote.sqrMagnitude < 0.0001f) aCote = vol.sqrMagnitude > 0.0001f ? vol : Vector3.forward;
                    aCote.Normalize();
                    positionBoucle = contre + aCote * rayonBoucle * 0.8f;
                    vitesseBoucle = aCote;
                }
                else
                {
                    // De côté (un poteau, une lisse, un mur) : elle rebondit un peu et retombe.
                    positionBoucle = contre + touche.normal * 0.02f;
                    vitesseBoucle = Vector3.Reflect(vitesseBoucle, touche.normal) * 0.25f;
                }
            }
            if (temps > 3f)
            {
                positionBoucle = AuSol(positionBoucle, true);
                Tomber();
            }
        }

        // La boucle posée à cette hauteur est-elle portée ? Il faut un appui sous au moins trois de quatre points de son
        // tour (un sol, une table) ; une barre ou le haut d'un poteau ne la portent pas.
        bool Portee(Vector3 centre, float hauteur)
        {
            int appuis = 0;
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f;
                Vector3 point = centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rayonBoucle * 0.6f;
                if (SolSous(new Vector3(point.x, hauteur, point.z), hauteur + 0.15f) >= hauteur - 0.15f) appuis++;
            }
            return appuis >= 3;
        }

        // Une bête libre (bœuf du ranch, taureau sauvage…) dont le corps passe près du centre de la boucle (null sinon).
        ICibleLasso BeteSous(Vector3 centre)
        {
            // Une bête peut porter plusieurs cibles (un bœuf, et son composant sauvage) : la première qui se laisse prendre.
            int nombre = Physics.OverlapSphereNonAlloc(centre, rayonPrise, proches, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < nombre; i++)
                foreach (var bete in proches[i].GetComponentsInParent<ICibleLasso>())
                    if (bete.PeutEtreAttrapee) return bete;
            return null;
        }

        // Le premier obstacle que la boucle (une sphère de « rayonCollision ») touche entre deux positions : pas le
        // joueur, ni son cheval, ni ce qu'elle touchait déjà au départ (elle s'en dégage).
        bool Obstacle(Vector3 de, Vector3 a, out RaycastHit touche)
        {
            touche = default;
            Vector3 trajet = a - de;
            float distance = trajet.magnitude;
            if (distance < 0.0001f) return false;
            int nombre = Physics.SphereCastNonAlloc(de, rayonCollision, trajet / distance, impacts, distance, ~0, QueryTriggerInteraction.Ignore);
            float plusProche = float.MaxValue;
            for (int i = 0; i < nombre; i++)
            {
                if (impacts[i].distance <= 0f || AuJoueur(impacts[i].collider) || impacts[i].distance >= plusProche) continue;
                plusProche = impacts[i].distance;
                touche = impacts[i];
            }
            return plusProche < float.MaxValue;
        }

        bool AuJoueur(Collider collider) => collider.transform.IsChildOf(mains.Joueur.transform)
                                            || (mains.Monture && collider.transform.IsChildOf(mains.Monture.transform));

        void Attraper(ICibleLasso bete)
        {
            if (!bete.Attraper(mains, this))
            {
                Tomber();
                return;
            }
            cible = bete;
            sauvageTenue = bete as BeteSauvage;
            couLocal = CouDe(bete);
            PreparerCou(bete);
            etat = Etat.Attache;
            tempsAttache = Time.time;
        }

        // Un CHEVAL : la boucle serre son vrai cou, celui du modèle animé (Benjamin, 2026-10-29 : « le lasso doit correctement s'attacher au cou du cheval ») :
        // entre les os « neck_1 » et « neck_2 » (à `placeSurLeCou`, le milieu de l'encolure), dans le plan en travers du cou, d'un rayon mesuré sur sa peau (PeauAnimee) plus `margeCou`.
        // Elle suit le cou quand il baisse la tête ou galope. Les autres bêtes : un point fixe de leur repère (CouDe).
        Transform osCou, osTete;
        float rayonCouMesure;
        bool CouAnime
        {
            get
            {
                if (osCou is object && !osCou && cible != null && cible as Object) PreparerCou(cible);   // (elle a grandi pendant qu'on la tient : un autre corps)
                return osCou && osTete;
            }
        }

        void PreparerCou(ICibleLasso bete)
        {
            osCou = osTete = null;
            profilCou = null;
            trianglesCou = null;
            var c = bete != null ? bete.transform.GetComponent<Cheval>() : null;
            var b = !c && bete != null && bete.transform ? bete.transform.GetComponent<Bovin>() : null;
            if (b && b.CorpsVivant)
            {
                // une vache ou un taureau : la boucle serre sa vraie encolure
                osCou = b.CorpsVivant.Os("Cou");
                osTete = b.CorpsVivant.Os("Tete");
                rayonCouMesure = rayonCou;
                peauCou = b.CorpsVivant.Peau;
                if (osCou && osTete) MesurerProfilCou();
                return;
            }
            if (!c) return;
            foreach (var t in c.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "neck_1" && !osCou) osCou = t;
                else if (t.name == "neck_2" && !osTete) osTete = t;
            }
            if (!CouAnime) return;
            rayonCouMesure = rayonCou;
            peauCou = null;
            foreach (var r in c.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.name == "Corps" && r.sharedMesh && r.sharedMesh.isReadable) { peauCou = r; break; }
            MesurerProfilCou();
        }

        // Le profil du cou, mesuré sur la peau telle qu'elle est À CET INSTANT (PeauAnimee), remesuré toutes les quelques images (il se déforme quand le cheval
        // baisse ou lève la tête). Il n'est pas rond (haut et étroit : un cercle de sa plus grande largeur flottait de 10 cm sur les côtés). Dans chacune des
        // PointsBoucle directions autour de l'axe du cou, un rayon venu de 80 cm dehors, vers l'axe, sur les VRAIS triangles de la peau : le premier touché est
        // la surface (les sommets seuls, épars sur un maillage low poly, sous-estimaient le cou : la moitié de la boucle y entrait). Les directions sont gardées
        // dans le repère de l'os du cou (le profil tourne avec lui entre deux mesures).
        void MesurerProfilCou()
        {
            prochainProfil = Time.frameCount + 4;
            if (!peauCou || !CouAnime) return;
            if (trianglesCou == null) trianglesCou = peauCou.sharedMesh.triangles;
            PeauAnimee.Sommets(peauCou, sommetsCou, null);
            Vector3 centre = PointCou(), axe = NormaleCou();
            Vector3 haut = Vector3.ProjectOnPlane(Vector3.up, axe).normalized, cote = Vector3.Cross(axe, haut);
            var profil = new float[PointsBoucle];
            const float Loin = 0.8f;
            float plusLoin = 0f;
            for (int k = 0; k < PointsBoucle; k++)
            {
                float a = k / (float)PointsBoucle * Mathf.PI * 2f;
                Vector3 dir = haut * Mathf.Cos(a) + cote * Mathf.Sin(a);
                Vector3 o = centre + dir * Loin, d = -dir;
                float premier = float.MaxValue;
                for (int i = 0; i + 2 < trianglesCou.Length; i += 3)
                {
                    Vector3 p0 = sommetsCou[trianglesCou[i]], e1 = sommetsCou[trianglesCou[i + 1]] - p0, e2 = sommetsCou[trianglesCou[i + 2]] - p0, q = Vector3.Cross(d, e2);
                    float det = Vector3.Dot(e1, q);
                    if (det > -1e-10f && det < 1e-10f) continue;
                    float inv = 1f / det;
                    Vector3 w = o - p0;
                    float u = Vector3.Dot(w, q) * inv;
                    if (u < 0f || u > 1f) continue;
                    Vector3 r = Vector3.Cross(w, e1);
                    float v = Vector3.Dot(d, r) * inv;
                    if (v < 0f || u + v > 1f) continue;
                    float dist = Vector3.Dot(e2, r) * inv;
                    if (dist > 0f && dist < premier) premier = dist;
                }
                if (premier < Loin + 0.3f)
                {
                    profil[k] = Mathf.Max(0.02f, Loin - premier);
                    plusLoin = Mathf.Max(plusLoin, profil[k]);
                }
            }
            if (plusLoin <= 0.05f) return;
            rayonCouMesure = plusLoin + margeCou;
            hautCouLocal = osCou.InverseTransformDirection(haut);
            coteCouLocal = osCou.InverseTransformDirection(cote);
            // Une direction sans peau prend le plus grand de ses voisins ; plus la marge.
            for (int passe = 0; passe < PointsBoucle; passe++)
                for (int k = 0; k < PointsBoucle; k++)
                    if (profil[k] <= 0f) profil[k] = Mathf.Max(profil[(k + 1) % PointsBoucle], profil[(k + PointsBoucle - 1) % PointsBoucle]);
            if (profilCou == null) profilCou = new float[PointsBoucle];
            for (int k = 0; k < PointsBoucle; k++) profilCou[k] = profil[k] + margeCou;
        }

        int[] trianglesCou;
        SkinnedMeshRenderer peauCou;
        readonly List<Vector3> sommetsCou = new List<Vector3>();
        int prochainProfil;
        float[] profilCou;
        Vector3 hautCouLocal, coteCouLocal;

        // La boucle serrée sur le profil du cou ; le nœud en haut. Retourne le nœud.
        Vector3 TracerBoucleSurLeCou()
        {
            if (Time.frameCount >= prochainProfil) MesurerProfilCou();
            Vector3 centre = PointCou();
            Vector3 haut = osCou.TransformDirection(hautCouLocal).normalized, cote = osCou.TransformDirection(coteCouLocal).normalized;
            for (int k = 0; k < PointsBoucle; k++)
            {
                float a = k / (float)PointsBoucle * Mathf.PI * 2f;
                pointsBoucle[k] = centre + (haut * Mathf.Cos(a) + cote * Mathf.Sin(a)) * profilCou[k];
            }
            boucle.enabled = true;
            boucle.positionCount = PointsBoucle;
            boucle.SetPositions(pointsBoucle);
            return pointsBoucle[0];
        }

        Vector3 PointCou() => CouAnime ? Vector3.Lerp(osCou.position, osTete.position, placeSurLeCou)
                                       : cible.transform.TransformPoint(couLocal);
        Vector3 NormaleCou() => CouAnime ? (osTete.position - osCou.position).normalized : cible.transform.forward;
        float RayonCou => CouAnime ? rayonCouMesure : rayonCou;

        // Le cou d'une bête, dans son repère : devant, en haut de son corps.
        static Vector3 CouDe(ICibleLasso bete)
        {
            if (bete is IAttacheLasso attache) return attache.PointLasso;   // (un tronc : son bout)
            var bovin = bete.transform.GetComponent<Bovin>();
            if (bovin && bovin.CorpsVivant) return bete.transform.InverseTransformPoint(bovin.CorpsVivant.PointCou);
            var corps = bete.transform.GetComponent<CharacterController>();
            if (!corps) return new Vector3(0f, 1.1f, 0.8f);
            return new Vector3(0f, corps.center.y + corps.height * 0.3f, corps.radius * 1.4f);
        }

        void Tomber()
        {
            vitesseBoucle = Vector3.zero;
            temps = 0f;
            // Un peu de mou en plus de la distance : la corde ne se tend pas dès le premier pas.
            longueurDeroulee = Mathf.Min(longueurCorde, Vector3.Distance(PointMain(), positionBoucle) + 0.5f);
            TirerForme();
            PoserLaCorde();
            etat = Etat.AuSol;
        }

        // La boucle touche le sol : la corde et la boucle, telles qu'elles sont à cet instant, deviennent une corde
        // simulée (CordeSimulee) qui tombe, se couche et se déforme contre les obstacles.
        void PoserLaCorde()
        {
            Vector3 main = PointMain();
            Vector3 noeud = TracerBoucle(positionBoucle, Vector3.up, main - positionBoucle, rayonBoucle, 0f, Forme.Vol);
            TracerCorde(main, noeud, mou * 0.5f * Vector3.Distance(main, noeud));
            longueurDeroulee = Mathf.Min(longueurCorde, simulation.Initialiser(pointsCorde, pointsBoucle, longueurDeroulee, simulationCorde.raideurBoucle));
        }

        // On enroule la corde : la boucle (tombée du cou d'une bête lâchée, sinon là où elle est) est tirée au sol vers soi.
        void Ramener()
        {
            if (etat == Etat.Attache)
            {
                // Lâchée : la boucle tombe de son cou (là où il était, si la bête n'est plus là), la corde simulée part de là.
                positionBoucle = AuSol(CibleValide ? PointCou() : dernierCou, true);
                longueurDeroulee = Vector3.Distance(PointMain(), positionBoucle);
                rayonBoucle = rayonVol;
                PoserLaCorde();
            }
            tempsEnroule = 0f;
            etat = Etat.Enroule;
        }

        // Par à-coups : la main tire (la corde rentre vite), puis revient chercher la corde (elle ne rentre presque plus).
        // La boucle glisse au sol vers le joueur ; tout près, elle se lève et rentre dans le rouleau.
        void Enrouler(float dt)
        {
            tempsEnroule += dt;
            float traction = Mathf.Max(0f, Mathf.Sin(tempsEnroule * tractionsParSeconde * Mathf.PI * 2f));
            // Une demi-sinusoïde sur deux : la moyenne vaut 1/π, d'où le π pour garder la vitesse moyenne réglée.
            float enroule = Mathf.Min(longueurDeroulee, vitesseEnroulement * Mathf.PI * traction * dt);
            longueurDeroulee -= enroule;
            angleRouleau += enroule * tourParMetre;
            // La corde simulée raccourcit : elle tire la boucle vers soi (dessinée dans LateUpdate).
            Vector3 ecart = simulation.Noeud - PointMain();
            ecart.y = 0f;
            if (ecart.magnitude <= distanceRangement || longueurDeroulee <= 0.01f) CommencerRangement();
        }

        // Tout près : la corde est figée telle qu'elle est (sa forme exacte, au sol), puis elle rentre dans la main en
        // glissant le long de son propre chemin ; la boucle se resserre en suivant le nœud, jusque dans le rouleau.
        // Au même rythme que l'enroulement (pas plus vite que « dureeRetour »).
        void CommencerRangement()
        {
            System.Array.Copy(pointsCorde, cheminCorde, PointsCorde);
            System.Array.Copy(pointsBoucle, cheminBoucle, PointsBoucle);
            abscisses[0] = 0f;
            for (int i = 1; i < PointsCorde; i++) abscisses[i] = abscisses[i - 1] + Vector3.Distance(cheminCorde[i - 1], cheminCorde[i]);
            longueurFinale = abscisses[PointsCorde - 1];
            dureeFinale = Mathf.Max(dureeRetour, longueurFinale / (vitesseEnroulement * 1.2f));
            temps = 0f;
            etat = Etat.Revient;
        }

        // Le rangement avance : la main continue son geste, le rouleau tourne ; fini, il fait un petit rebond.
        void Rentrer(float dt)
        {
            temps += dt;
            tempsEnroule += dt;
            angleRouleau += longueurFinale / dureeFinale * dt * tourParMetre;
            if (temps < dureeFinale) return;
            etat = Etat.Roule;
            rebondRouleau = 1f;
        }

        // Le point du chemin figé à « abscisse » mètres de la main.
        Vector3 SurLeChemin(float abscisse)
        {
            if (abscisse <= 0f) return cheminCorde[0];
            for (int i = 1; i < PointsCorde; i++)
                if (abscisses[i] >= abscisse)
                    return Vector3.Lerp(cheminCorde[i - 1], cheminCorde[i], Mathf.InverseLerp(abscisses[i - 1], abscisses[i], abscisse));
            return cheminCorde[PointsCorde - 1];
        }

        // ───── Le dessin ─────

        void LateUpdate()
        {
            if (!EnMain || !mains) return;
            float dt = Time.deltaTime;
            poidsLevee = Mathf.MoveTowards(poidsLevee, etat == Etat.Tourne ? 1f : 0f, dt / 0.15f);
            poidsTire = Mathf.MoveTowards(poidsTire, BeteTenue && Time.time - dernierTirage < 0.25f ? 1f : 0f, dt / 0.12f);
            poidsEnroule = Mathf.MoveTowards(poidsEnroule, etat == Etat.Enroule || etat == Etat.Revient ? 1f : 0f, dt / 0.2f);
            AnimerTraction(dt);
            AnimerRouleau(dt);
            PlacerEnMain();
            Vector3 main = PointMain();
            // L'élan de la main (marche, galop, coup de poignet), lissé : il part avec la boucle.
            if (dt > 0f) vitesseMain = Vector3.Lerp(vitesseMain, Vector3.ClampMagnitude((main - mainPrecedente) / dt, 15f), 1f - Mathf.Exp(-12f * dt));
            mainPrecedente = main;
            Dessiner(main);
        }

        // La main se lève pour faire tourner la boucle (et suit un peu sa rotation) ; pour enrouler, elle tourne devant
        // soi au rythme des tractions (elle tire vers soi et vers le bas, puis revient chercher la corde).
        protected override void PlacerEnMain()
        {
            float s = Mathf.SmoothStep(0f, 1f, poidsLevee);
            float a = angle * Mathf.Deg2Rad;
            Vector3 cercle = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.03f * s;
            float g = tempsEnroule * tractionsParSeconde * Mathf.PI * 2f;
            Vector3 geste = new Vector3(Mathf.Cos(g) * 0.6f, -Mathf.Sin(g), -0.5f * (1f + Mathf.Sin(g))) * gesteEnroulement * poidsEnroule;
            // Une bête qui se débat au bout de la corde : la main tremble et est tirée vers l'avant.
            float agitation = etat == Etat.Attache && sauvageTenue && sauvageTenue.SeDebat ? sauvageTenue.Agitation : 0f;
            Vector3 secousse = (Random.insideUnitSphere * 0.025f + Vector3.forward * 0.06f) * agitation;
            // (2026-12-20) la corde au bout : la main est tirée vers la bête, et tremble
            if (TientJoueur)
            {
                var tendue = mains.Joueur.Corde;
                Vector3 versBete = mains.CameraJoueur.InverseTransformDirection(tendue.Vers);
                secousse += versBete * (0.07f * tendue.Effort + 0.08f * tendue.Choc) + GesteDeTraction();
            }
            // (2026-12-20) il agite les mains pour pousser ses bêtes : le rouleau monte et bat l'air avec la droite
            if (!corpsDuJoueur) corpsDuJoueur = mains.Joueur.GetComponentInChildren<CorpsJoueur>();
            float agite = corpsDuJoueur ? corpsDuJoueur.Agitation : 0f;
            Vector3 repos = agite > 0f ? Vector3.Lerp(positionEnMain, corpsDuJoueur.MainLevee(false), agite) : positionEnMain;
            transform.localPosition = Vector3.Lerp(repos, mainQuiTourne, s) + cercle + geste + secousse;
            transform.localRotation = Quaternion.Euler(0f, 0f, agite > 0f ? -18f * corpsDuJoueur.Balancement(false) * agite * (1f - s) : 0f) * Quaternion.Euler(rotationEnMain) * Quaternion.Euler(0f, 0f, -12f * Mathf.Sin(g) * poidsEnroule);
        }

        // Le rouleau tourne à mesure que la corde s'enroule ; il est plus petit quand la corde est dehors.
        void AnimerRouleau(float dt)
        {
            if (!rouleau) return;
            float dehors = etat switch
            {
                Etat.Vole => Vector3.Distance(PointMain(), positionBoucle),
                Etat.AuSol or Etat.Enroule => longueurDeroulee,
                Etat.Attache when CibleValide => Vector3.Distance(PointMain(), PointCou()),
                Etat.Revient => longueurFinale * (1f - Mathf.SmoothStep(0f, 1f, temps / dureeFinale)),
                _ => 0f,
            };
            float voulue = Mathf.Lerp(1f, rouleauDeroule, Mathf.Clamp01(dehors / longueurCorde));
            tailleRouleau = Mathf.Lerp(tailleRouleau, voulue, 1f - Mathf.Exp(-10f * dt));
            // Rangé : un petit rebond (le rouleau se gonfle un instant, puis revient).
            rebondRouleau = Mathf.Max(0f, rebondRouleau - dt / 0.25f);
            float rebond = 1f + 0.08f * Mathf.Sin(rebondRouleau * Mathf.PI);
            rouleau.localScale = Vector3.one * tailleRouleau * rebond;
            rouleau.localRotation = Quaternion.Euler(0f, angleRouleau, 0f);
        }

        // Le haut du rouleau : la corde en part.
        Vector3 PointMain() => rouleau ? rouleau.TransformPoint(0f, 0f, rayonRouleau) : transform.position;

        void Dessiner(Vector3 main)
        {
            switch (etat)
            {
                case Etat.Tourne:
                {
                    var camera = mains.CameraJoueur;
                    Vector3 normale = Quaternion.AngleAxis(inclinaisonBoucle, camera.right) * camera.up;
                    Vector3 axeA = Vector3.ProjectOnPlane(camera.forward, normale).normalized;
                    Vector3 noeud = TracerBoucle(camera.TransformPoint(centreAuDessus), normale, axeA,
                        Mathf.Lerp(rayonTourne.x, rayonTourne.y, charge), angle, Forme.Tourne);
                    TracerCorde(main, noeud, 0.03f);
                    break;
                }
                case Etat.Vole:
                {
                    // À plat, un peu penchée dans le sens du vol, le nœud du côté du joueur.
                    Vector3 normale = vitesseBoucle.sqrMagnitude < 0.01f
                        ? Vector3.up : Vector3.Lerp(Vector3.up, -vitesseBoucle.normalized, 0.25f).normalized;
                    Vector3 noeud = TracerBoucle(positionBoucle, normale, main - positionBoucle, rayonBoucle, 0f, Forme.Vol);
                    float d = Vector3.Distance(main, noeud);
                    TracerCorde(main, noeud, mou * d * Mathf.Clamp01(1f - d / longueurCorde));
                    break;
                }
                case Etat.AuSol:
                case Etat.Enroule:
                {
                    // Au sol : la corde simulée avance d'une image (la main au bout), puis on dessine ses points.
                    simulation.Avancer(Time.deltaTime, main, longueurDeroulee, simulationCorde);
                    simulation.CopierCorde(pointsCorde);
                    simulation.CopierBoucle(pointsBoucle);
                    positionBoucle = simulation.CentreBoucle;
                    corde.enabled = boucle.enabled = true;
                    corde.positionCount = PointsCorde;
                    corde.SetPositions(pointsCorde);
                    boucle.positionCount = PointsBoucle;
                    boucle.SetPositions(pointsBoucle);
                    break;
                }
                case Etat.Revient:
                {
                    // Chaque point de la corde avance vers la main le long du chemin figé (la main a pu bouger un peu :
                    // les points proches d'elle la suivent) ; la boucle se resserre autour du nœud qui arrive.
                    float e = Mathf.SmoothStep(0f, 1f, temps / dureeFinale);
                    float avance = longueurFinale * e;
                    Vector3 suivi = main - cheminCorde[0];
                    for (int i = 0; i < PointsCorde; i++)
                    {
                        float abscisse = Mathf.Max(0f, abscisses[i] - avance);
                        float poids = longueurFinale > 0.001f ? 1f - Mathf.Clamp01(abscisse / longueurFinale) : 1f;
                        pointsCorde[i] = SurLeChemin(abscisse) + suivi * poids;
                    }
                    Vector3 noeud = pointsCorde[PointsCorde - 1];
                    float serre = Mathf.Pow(1f - e, 1.5f);
                    for (int k = 0; k < PointsBoucle; k++) pointsBoucle[k] = noeud + (cheminBoucle[k] - cheminBoucle[0]) * serre;
                    corde.enabled = boucle.enabled = true;
                    corde.positionCount = PointsCorde;
                    corde.SetPositions(pointsCorde);
                    boucle.positionCount = PointsBoucle;
                    boucle.SetPositions(pointsBoucle);
                    break;
                }
                case Etat.Attache:
                {
                    if (!CibleValide) break;
                    // Refermée sur le cou, le nœud en haut ; la corde pend quand la bête est près, se tend quand elle traîne.
                    dernierCou = PointCou();
                    Vector3 noeud = CouAnime && profilCou != null ? TracerBoucleSurLeCou() : TracerBoucle(dernierCou, NormaleCou(), Vector3.up, RayonCou, 0f, Forme.Cou);
                    float d = Vector3.Distance(main, noeud);
                    float pend = mou * d * Mathf.Clamp01(1f - (d - 2.5f) / 4f) * (TientJoueur ? 1f - Mathf.Max(mains.Joueur.Corde.Tension, Mathf.Clamp01(mains.Joueur.Corde.Lutte * 3f)) : 1f) * (1f - poidsTire);
                    if (TientJoueur) TracerCordeTiree(main, noeud, pend);
                    else TracerCorde(main, noeud, pend);
                    break;
                }
                default:
                    Cacher();
                    break;
            }
        }

        enum Forme { Tourne, Vol, Cou }

        // La boucle, de centre « centre », dans le plan de normale « normale » ; le nœud (où la corde la rejoint) est
        // dans la direction « versNoeud », tourné de « angleNoeud » degrés. Pas un cercle : une goutte resserrée près
        // du nœud, au contour irrégulier ; en tournant et en vol elle ondule (et le côté loin s'affaisse en tournant).
        // (Au sol, c'est la corde simulée qui la dessine.) Retourne le nœud.
        Vector3 TracerBoucle(Vector3 centre, Vector3 normale, Vector3 versNoeud, float rayon, float angleNoeud, Forme forme)
        {
            Vector3 axeA = Vector3.ProjectOnPlane(versNoeud, normale);
            if (axeA.sqrMagnitude < 0.0001f) axeA = Vector3.ProjectOnPlane(Vector3.forward, normale);
            axeA = Quaternion.AngleAxis(angleNoeud, normale) * axeA.normalized;
            Vector3 axeB = Vector3.Cross(normale, axeA);
            float irregulier = forme == Forme.Cou ? irregularite * 0.3f : irregularite;
            float onde = forme == Forme.Tourne || forme == Forme.Vol ? ondulation : 0f;
            for (int i = 0; i < PointsBoucle; i++)
            {
                float a = i / (float)PointsBoucle * Mathf.PI * 2f;
                // 1 au nœud, 0 à l'opposé.
                float pres = (1f + Mathf.Cos(a)) * 0.5f;
                float bosse = 1f + irregulier * (0.6f * Mathf.Sin(2f * a + phases[0]) + 0.4f * Mathf.Sin(3f * a + phases[1]));
                float x = Mathf.Cos(a) * rayon * bosse;
                float y = Mathf.Sin(a) * rayon * bosse * Mathf.Lerp(1f, pincement, pres * pres);
                float h = rayon * onde * Mathf.Sin(2f * a + phases[2] + Time.time * 6f);
                if (forme == Forme.Tourne) h -= rayon * affaissement * (1f - pres);
                pointsBoucle[i] = centre + axeA * x + axeB * y + normale * h;
            }
            boucle.enabled = true;
            boucle.positionCount = PointsBoucle;
            boucle.SetPositions(pointsBoucle);
            return pointsBoucle[0];
        }

        // La corde de « de » à « a », qui pend de « fleche » (m) en son milieu ; là où elle toucherait le sol, elle s'y couche.
        // À pied, c'est cette corde-là qui retient le joueur (CordeTendue).
        bool TientJoueur => etat == Etat.Attache && mains && mains.Joueur && mains.Joueur.Corde.Retient(BeteTenue);

        void TracerCorde(Vector3 de, Vector3 a, float fleche)
        {
            for (int i = 0; i < PointsCorde; i++)
            {
                float t = i / (float)(PointsCorde - 1);
                pointsCorde[i] = AuSol(Vector3.Lerp(de, a, t) + Vector3.down * fleche * 4f * t * (1f - t), false);
            }
            corde.enabled = true;
            corde.positionCount = PointsCorde;
            corde.SetPositions(pointsCorde);
        }

        // Le point posé sur le sol (« plaque ») ou seulement remonté s'il passe dessous. Le sol : celui qui est à la
        // hauteur de « reference » (par défaut, le point lui-même), pas une barre ou une lisse au-dessus : la corde
        // passe dessous au lieu d'y grimper.
        Vector3 AuSol(Vector3 point, bool plaque) => AuSol(point, plaque, point.y);

        Vector3 AuSol(Vector3 point, bool plaque, float reference)
        {
            float sol = SolSous(point, reference + 0.3f);
            if (float.IsNegativeInfinity(sol)) return point;
            sol += auDessusDuSol;
            if (plaque || point.y < sol) point.y = sol;
            return point;
        }

        // La hauteur du sol sous un point : la surface la plus haute qui ne dépasse pas « plafond ». S'il n'y en a pas
        // (le point est sous le sol), la première surface au-dessus de lui (et ce qui est posé dessus de moins de 50 cm :
        // le sable de la carrière sur le sol). Pas le joueur, ni son cheval, ni la bête attrapée (la corde ne remonte
        // pas sur son dos). NegativeInfinity s'il n'y a rien.
        float SolSous(Vector3 point, float plafond)
        {
            float haut = Mathf.Max(point.y, plafond) + 2f;
            // Jusqu'à 6 m sous le point : à cheval, la main est haut au-dessus du sol.
            int nombre = Physics.RaycastNonAlloc(new Vector3(point.x, haut, point.z), Vector3.down, impacts, haut - point.y + 6f,
                ~0, QueryTriggerInteraction.Ignore);
            float dessous = float.NegativeInfinity, plusBas = float.PositiveInfinity;
            for (int i = 0; i < nombre; i++)
            {
                var collider = impacts[i].collider;
                if (AuJoueur(collider) || (CibleValide && collider.transform.IsChildOf(cible.transform))) continue;
                float y = impacts[i].point.y;
                if (y <= plafond) dessous = Mathf.Max(dessous, y);
                plusBas = Mathf.Min(plusBas, y);
            }
            if (!float.IsNegativeInfinity(dessous)) return dessous;
            if (float.IsPositiveInfinity(plusBas)) return float.NegativeInfinity;
            float sol = plusBas;
            for (int i = 0; i < nombre; i++)
            {
                var collider = impacts[i].collider;
                if (AuJoueur(collider) || (CibleValide && collider.transform.IsChildOf(cible.transform))) continue;
                float y = impacts[i].point.y;
                if (y <= plusBas + 0.5f) sol = Mathf.Max(sol, y);
            }
            return sol;
        }

        void Cacher()
        {
            if (boucle) boucle.enabled = false;
            if (corde) corde.enabled = false;
        }

        // ───── Rangé, posé ─────

        // Roulé : une bête attrapée reste menée (comme au licol), mais la corde n'est plus dessinée.
        void Reinitialiser()
        {
            etat = Etat.Roule;
            cible = null;
            charge = poidsLevee = poidsEnroule = poidsTire = rebondRouleau = 0f;
            tailleRouleau = 1f;
            OublierTraction();
            if (rouleau) rouleau.localScale = Vector3.one;
            Cacher();
        }

        public override void Ranger()
        {
            Reinitialiser();
            base.Ranger();
        }

        public override void PoserA(Vector3 position, float rotationY)
        {
            Reinitialiser();
            base.PoserA(position, rotationY);
        }
    }
}
