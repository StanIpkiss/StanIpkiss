using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Le cheval qu'on monte : [E] pour monter et descendre. Trois allures, tenues tant qu'on garde les touches : [Z] le
    // pas ; [Z] deux fois vite (puis gardé) le trot ; [Maj] gardé avec [Z] le galop (il répond après un petit temps de
    // réaction, puis s'élance : poussée, cavalier rejeté en arrière, champ de vision qui s'ouvre ; [Maj] lâché, il revient
    // à l'allure d'avant). Lâcher [Z] : il ralentit sur son élan. [S] le retient, puis le fait reculer une fois arrêté. [Q]/[D]
    // tournent, [Espace] saute (au trot ou au galop).
    // Un vrai corps (CharacterController) : il bute sur les clôtures, monte les pentes douces, retombe après un saut.
    // Il ralentit de lui-même devant un mur ou une clôture plutôt que de s'y écraser, sauf devant la barre d'un
    // obstacle (ObstacleSaut) : là, c'est au cavalier de sauter, sinon la barre tombe.
    // Son mouvement (foulées, dos, tête, penché dans les virages) est dans AnimationCheval ; le cavalier, dont les yeux
    // sont dans le modèle, le ressent. Tout se règle sur le prefab Chevaux/Cheval.
    // Ce qui touche à ses COMPÉTENCES (Mener, Obéissance, Saut : refus, râles, résistance aux ordres, pas monté avant l'élevage) est dans ChevalCompetences.cs
    // (la même classe, en deux fichiers).
    [RequireComponent(typeof(CharacterController))]
    public partial class Cheval : Animal, IInteractif, IApprivoisable
    {
        [System.Serializable]
        public struct Allure
        {
            public string nom;
            [Tooltip("Vitesse (m/s).")]
            public float vitesse;
            [Tooltip("Degrés par seconde pour tourner à cette allure (plus large au galop).")]
            public float virage;
        }

        [Tooltip("Nom dans l'invite (« Monter sur … »).")]
        [SerializeField] string nom = "le cheval";
        [Tooltip("Les yeux du cavalier : un enfant du modèle, pour qu'ils suivent le dos du cheval.")]
        [SerializeField] Transform yeuxCavalier;
        [SerializeField] AnimationCheval animationCheval;

        [Header("Allures")]
        [Tooltip("Dans cet ordre : le pas ([Z]), le trot ([Z] deux fois vite), le galop ([Maj] + [Z]).")]
        [SerializeField] Allure[] allures =
        {
            new Allure { nom = "Pas", vitesse = 1.8f, virage = 100f },
            new Allure { nom = "Trot", vitesse = 4f, virage = 85f },
            new Allure { nom = "Galop", vitesse = 9f, virage = 55f },
        };
        [Tooltip("Secondes au plus entre deux appuis sur [Z] pour passer au trot.")]
        [SerializeField, Min(0.05f)] float delaiDoubleAppui = 0.3f;
        [Tooltip("Vitesse en reculant (m/s).")]
        [SerializeField, Min(0f)] float vitesseRecul = 1f;
        [Tooltip("Degrés par seconde pour pivoter sur place, à l'arrêt.")]
        [SerializeField, Min(0f)] float virageArret = 70f;
        [Tooltip("Accélération (m/s²) pour prendre l'allure demandée.")]
        [SerializeField, Min(0.1f)] float acceleration = 3f;
        [Tooltip("Ralentissement (m/s²) quand on lâche [Z] : il continue sur son élan.")]
        [SerializeField, Min(0.1f)] float ralentissement = 3f;
        [Tooltip("Ralentissement (m/s²) quand on le retient avec [S], ou devant un obstacle.")]
        [SerializeField, Min(0.1f)] float freinage = 7f;
        [Tooltip("Secondes pour que la direction réponde aux touches : il entre dans le virage, il ne pivote pas d'un coup.")]
        [SerializeField, Min(0.01f)] float douceurVirage = 0.2f;

        [Header("Saut")]
        [Tooltip("Hauteur du saut (m) au galop ; au trot, un quart de moins. À 1,3 m, le vertical (95 cm) passe au galop, " +
                 "le cavaletti (45 cm) dès le trot ; la lice de la carrière (1,4 m) ne passe jamais.")]
        [SerializeField, Min(0f)] float hauteurSaut = 1.3f;
        [Tooltip("En dessous de cette vitesse (m/s), il ne saute pas : au pas, il refuse.")]
        [SerializeField, Min(0f)] float vitesseMinSaut = 3f;

        [Tooltip("En Play : équiper ou retirer la selle, le licol, la longe d'une case, sans mini-jeu.")]
        [SerializeField] DebogageCheval debogage = new DebogageCheval();

        void OnValidate() => debogage?.Demander();
        [SerializeField] float gravite = -20f;

        [Header("Arrêt glissé (freiner au galop)")]
        [Tooltip("Freiné ([S]) à cette part de SON galop ou plus, il ne s'arrête pas : il glisse sur les postérieurs. Une part et pas une vitesse : le galop dépend de ses " +
                 "stats (7,2 à 11,7 m/s), et il roule sur son élan entre [Z] lâché et [S] (3 m/s²). À 0,75, le joueur a un peu plus de 0,6 s pour freiner.")]
        [SerializeField, Range(0.5f, 1f)] float partGalopGlisse = 0.75f;
        [Tooltip("En dessous de cette vitesse (m/s), la glisse est finie : à l'œil il est déjà arrêté, relâcher [S] ne l'interrompt plus.")]
        [SerializeField, Min(0.1f)] float vitesseFinGlisse = 1.5f;
        [Tooltip("Ralentissement (m/s²) pendant la glisse : plus faible que le freinage normal, il glisse plus loin (5 à 6 m depuis le galop).")]
        [SerializeField, Min(0.1f)] float freinageGlisse = 6.5f;
        [Tooltip("Un cheval qui n'est pas éduqué glisse vite et peu loin (m/s²) : à 10, environ 0,7 s et 2,7 m depuis son galop ; l'éducation (niveau d'arrêt glissé) l'amène à freinageGlisse.")]
        [SerializeField, Min(0.1f)] float freinageGlisseNovice = 10f;
        [Tooltip("Un cheval qui n'est pas éduqué dévie pendant la glisse (degrés par seconde, au plus) ; de moins en moins, à mesure qu'il apprend.")]
        [SerializeField, Min(0f)] float deviationGlisseMaladroite = 45f;

        [Header("Obstacles")]
        [Tooltip("Il s'arrête à cette distance (m) d'un mur ou d'une clôture.")]
        [SerializeField, Min(0f)] float margeObstacle = 0.4f;

        [Header("Chute (percuter un obstacle au galop)")]
        [Tooltip("Décoché : il ne tombe jamais et freine toujours devant les obstacles.")]
        [SerializeField] bool chuteActive = true;
        [Tooltip("À partir de cette vitesse (m/s), il ne freine plus tout seul devant un obstacle : s'il le percute, il tombe et le cavalier est projeté.")]
        [SerializeField, Min(0.5f)] float vitesseChute = 7f;
        [Tooltip("Santé perdue (sur 100) en percutant à la vitesse du galop ; moins en dessous.")]
        [SerializeField, Range(0f, 100f)] float santePerdueChute = 30f;
        [Tooltip("Demi-largeur et demi-hauteur (m) du corps, pour voir ce qu'il y a devant (ou derrière, en reculant).")]
        [SerializeField] Vector2 demiSection = new Vector2(0.35f, 0.45f);
        [Tooltip("Demi-longueur (m) du corps, de son milieu au poitrail (ou à la croupe).")]
        [SerializeField, Min(0.1f)] float demiLongueur = 1.05f;
        [Tooltip("Hauteur (m) du milieu du corps au-dessus du sol.")]
        [SerializeField, Min(0.1f)] float hauteurCorps = 1.3f;

        [Header("Cavalier")]
        [Tooltip("Secondes pour se mettre en selle (ou en descendre).")]
        [SerializeField, Min(0.05f)] float dureeMontee = 0.5f;
        [Tooltip("Au-dessus de cette vitesse (m/s), on ne peut pas descendre : il faut ralentir.")]
        [SerializeField, Min(0f)] float vitesseMaxDescente = 2.5f;
        [Tooltip("Part du tangage du cheval (dos, pente, saut) que ressent la caméra (0 : rien, 1 : tout).")]
        [SerializeField, Range(0f, 1f)] float suiviTangage = 0.5f;
        [Tooltip("Part du roulis du cheval (penché dans les virages) que ressent la caméra.")]
        [SerializeField, Range(0f, 1f)] float suiviRoulis = 0.6f;
        [Tooltip("Degrés de champ de vision en plus au galop.")]
        [SerializeField, Min(0f)] float champGalop = 6f;

        [Header("Galop ([Maj] gardé)")]
        [Tooltip("Secondes entre l'appui sur [Maj] (avec [Z]) et le moment où le cheval part au galop.")]
        [SerializeField, Min(0f)] float delaiReaction = 0.5f;
        [Tooltip("Secondes que dure l'élan quand il répond (la poussée, le cavalier rejeté en arrière, le champ de vision).")]
        [SerializeField, Min(0.05f)] float dureeElan = 0.7f;
        [Tooltip("Pendant l'élan, l'accélération est multipliée par 1 + cette valeur (au plus fort).")]
        [SerializeField, Min(0f)] float pousseeElan = 1.5f;
        [Tooltip("Degrés de champ de vision en plus au plus fort de l'élan (puis ça redescend).")]
        [SerializeField, Min(0f)] float champElan = 8f;
        [Tooltip("Degrés dont le regard du cavalier est rejeté vers le haut au plus fort de l'élan.")]
        [SerializeField, Min(0f)] float reculElan = 4f;

        // La glisse ressentie en selle (2026-11-02, Benjamin : « pas de feedback pour l'arrêt glissé ») : l'inverse de l'élan. Tout suit la vitesse de la glisse
        // (fort au début, rien à l'arrêt). Les traces dans le sable et le son de la glisse sont dans RetourGlisse.
        [Header("Glisse ressentie")]
        [Tooltip("Mètres dont la caméra du cavalier part en arrière pendant la glisse (cheval éduqué ; rien sans éducation).")]
        [SerializeField, Min(0f)] float reculGlisse = 0.45f;
        [Tooltip("Mètres dont elle descend, le cheval s'asseyant sur ses postérieurs (cheval éduqué ; rien sans éducation).")]
        [SerializeField, Min(0f)] float descenteGlisse = 0.15f;
        [Tooltip("Degrés dont le regard du cavalier bascule vers le haut pendant la glisse d'un cheval éduqué.")]
        [SerializeField, Min(0f)] float basculeGlisse = 9f;
        [Tooltip("Sans éducation, le seul effet : le regard monte vers le ciel comme s'il voulait se cabrer (degrés).")]
        [SerializeField, Min(0f)] float basculeGlisseMaladroite = 8f;
        [Tooltip("Mètres dont la caméra monte avec ce début de cabrage, sans éducation.")]
        [SerializeField, Min(0f)] float hausseGlisseMaladroite = 0.12f;
        [Tooltip("Secondes pour que ce début de cabrage monte, sans éducation : doux, là où le cheval éduqué est d'un coup.")]
        [SerializeField, Min(0.05f)] float attaqueGlisseMaladroite = 0.3f;
        [Tooltip("Secondes pour que la caméra revienne à sa place après la glisse.")]
        [SerializeField, Min(0.05f)] float dureeRetourGlisse = 0.55f;
        [Tooltip("Degrés de champ de vision en moins pendant la glisse d'un cheval éduqué.")]
        [SerializeField, Min(0f)] float champGlisse = 7f;
        [Tooltip("Secousse (degrés) du regard pendant la glisse d'un cheval éduqué : les sabots qui accrochent le sable.")]
        [SerializeField, Min(0f)] float secousseGlisse = 0.9f;
        [Tooltip("Rapidité de la secousse (par seconde).")]
        [SerializeField, Min(0f)] float frequenceSecousse = 14f;
        // La force de la glisse (0 à 1) : sa vitesse rapportée à celle du début ; adoucie à l'entrée et à la sortie.
        float forceGlisse;
        public float ForceGlisse => forceGlisse;
        // Le coup de la glisse sur la caméra (0 à 1) : d'un coup au début, quelle que soit la durée de la glisse (celle d'un cheval pas éduqué est très courte),
        // tenu pendant la glisse, puis il revient doucement.
        float coupGlisse;
        public float CoupGlisse => coupGlisse;
        const float AttaqueCoupGlisse = 0.08f;

        [Header("Touches")]
        [UnityEngine.Serialization.FormerlySerializedAs("toucheAllurePlus")]
        [SerializeField] Key toucheGalop = Key.LeftShift;
        [SerializeField] Key toucheSaut = Key.Space;

        // La fin d'une glisse : d'où elle est partie (position, direction, vitesse), où il s'est arrêté, et s'il est allé jusqu'au bout (sans
        // relâcher [S]).
        public struct ResultatGlisse
        {
            public Cheval cheval;
            public float vitesseDepart;
            public Vector3 depart, directionDepart, arrivee;
            public bool jusquAuBout;
            // Interrompue : ce qui l'a coupée, et à quelle vitesse.
            public string coupure;
            public float vitesseFin;
        }

        // Prévenu à la fin de chaque glisse (les exercices s'y abonnent : voir ExerciceArretGlisse).
        public static event System.Action<ResultatGlisse> GlisseTerminee;

        // Il glisse : freiné au galop, jusqu'à l'arrêt (l'animation s'assoit sur les postérieurs).
        public bool Glisse { get; private set; }
        // La qualité de sa glisse (0 : maladroite, 1 : parfaite) : son niveau d'arrêt glissé (voir EducationCheval), figé au début de la glisse.
        public float QualiteGlisse { get; private set; }
        float vitesseDebutGlisse;
        Vector3 positionDebutGlisse, directionDebutGlisse;

        const int Pas = 0, Trot = 1;
        Mains cavalier;
        // Le trot est demandé ([Z] deux fois vite) : il le garde tant que [Z] est tenu.
        bool trot;
        float dernierAppuiAvant = float.NegativeInfinity;
        // Le galop : accordé une fois le temps de réaction passé ([Maj] et [Z] tenus depuis « momentDemande » ; -1 : rien).
        bool galop;
        // Le galop est demandé ([Maj] tenu) : le modèle animé passe directement à l'animation de galop, sans repasser par le trot.
        public bool GalopDemande => galop;
        // Il est en train de tomber, ou de se relever, après avoir percuté un obstacle (ChuteCheval) : plus de commandes, plus de physique propre.
        public bool EnChute { get; private set; }
        bool chutePrevue;
        Vector3 chutePoint, chuteNormale;   // où et contre quoi il a percuté (ChuteCheval en fait une paroi)
        // La pesanteur du saut (m/s², positive) : le modèle animé en déduit combien de temps il reste en l'air.
        public float GravitePositive => Mathf.Abs(gravite);
        float momentDemande = -1f;
        // L'élan en cours : 1 quand il répond, puis 0 en « dureeElan ».
        float elan;
        float vitesse, vitesseVerticale, tourner, changementVirage, lacetPrecedent;
        // La mise en selle ou la descente en cours (transition de 0 à 1 ; 1 : finie).
        float transition = 1f;
        bool descend;
        Vector3 departTransition, arriveeTransition;
        Quaternion rotationDepart;
        // Ce que porte le cavalier (le seau en main…) : le corps du cheval passe au travers, sinon il buterait dessus.
        Collider[] collidersCavalier = new Collider[0];
        readonly RaycastHit[] impacts = new RaycastHit[16];

        public string Nom => nom;
        // Sauvage (case « Sauvage » de son composant BeteSauvage) : on ne le monte pas, c'est BeteSauvage qui le mène,
        // jusqu'à ce qu'on le maîtrise au lasso. Son animation suit alors l'allure que lui donne BeteSauvage.
        BeteSauvage sauvage;
        public bool Sauvage => sauvage && sauvage.Sauvage;
        // m/s, négative en reculant.
        public float Vitesse => Sauvage ? sauvage.Vitesse : vitesse;
        // Degrés par seconde (positive : il tourne à droite).
        public float VitesseLacet => Sauvage ? sauvage.VitesseLacet : vitesseLacet;
        float vitesseLacet;
        public float VitesseVerticale => vitesseVerticale;
        public bool AuSol { get; private set; } = true;
        // Le sol sous ses sabots (null en l'air).
        public Collider Sol { get; private set; }
        public int NombreAllures => allures.Length;
        // Sa décélération quand il cesse d'avancer (m/s²) : la longe s'en sert pour qu'il s'arrête à sa place, pas contre le joueur.
        public float Ralentissement => ralentissement;
        public float VitesseAllure(int i) => allures[Mathf.Clamp(i, 0, allures.Length - 1)].vitesse;
        // Endurance, vitesse, vie (StatsCheval).
        public StatsCheval Stats => stats;
        StatsCheval stats;
        // La vitesse de l'allure pour CE cheval : sa stat Vitesse règle le trot et le galop (le pas est le même pour tous).
        float VitesseDe(int i) => VitesseAllure(i) * (i >= Trot && stats ? stats.FacteurVitesse : 1f) * (i == allures.Length - 1 ? BonusGalop : 1f);
        // En selle, prêt à partir (ni en train de monter, ni de descendre).
        public bool EnSelle => cavalier && !descend && transition >= 1f;
        public bool PeutDescendre => EnSelle && AuSol && Mathf.Abs(vitesse) <= vitesseMaxDescente && !rodeo.EnCours && !peur.Active && !desensibilisation.Retenu;
        // La force de l'élan (0 à 1) : monte vite quand il répond à [Maj], puis retombe en douceur.
        public float Elan
        {
            get
            {
                float t = 1f - elan;
                if (elan <= 0f) return 0f;
                if (t < 0.15f) return t / 0.15f;
                float u = (t - 0.15f) / 0.85f;
                return 1f - u * u * (3f - 2f * u);
            }
        }

        protected override void Awake()
        {
            base.Awake();
            sauvage = GetComponent<BeteSauvage>();
            salissure = GetComponent<Salissure>();
            animationModele = GetComponent<ChevalAnimation>();
            // Le cou procédural (la bouche à la hauteur du repas) : ajouté s'il n'est pas sur le prefab (le mettre sur le prefab pour régler ses valeurs).
            cou = GetComponent<CouProcedural>();
            if (animationModele && !cou) cou = gameObject.AddComponent<CouProcedural>();
            if (chuteActive && !GetComponent<ChuteCheval>()) gameObject.AddComponent<ChuteCheval>();
            // Ses stats (endurance, vitesse, vie) : ajoutées si elles ne sont pas sur le prefab (les y mettre pour régler le barème).
            stats = GetComponent<StatsCheval>();
            if (!stats) stats = gameObject.AddComponent<StatsCheval>();
            // Le retour de la glisse (traces, son) et le souffle au galop : ajoutés s'ils manquent (les mettre sur le prefab pour leur donner des sons).
            if (!GetComponent<RetourGlisse>()) gameObject.AddComponent<RetourGlisse>();
            if (!GetComponent<SouffleCheval>()) gameObject.AddComponent<SouffleCheval>();
            if (!GetComponent<SelleSonore>()) gameObject.AddComponent<SelleSonore>();
            // Au pas, à des centaines d'images par seconde, il avance de moins d'un millimètre par image : avec le minimum
            // par défaut (1 mm), ces petits pas seraient ignorés et il ne partirait jamais.
            corps.minMoveDistance = 0f;
            if (!yeuxCavalier) Debug.LogError("Ranch : le cheval n'a pas les yeux de son cavalier (champ « Yeux Cavalier »).", this);
        }

        void Start() => PoserAuSol();

        static readonly System.Collections.Generic.List<Cheval> tous = new System.Collections.Generic.List<Cheval>();
        public static System.Collections.Generic.IReadOnlyList<Cheval> Tous => tous;
        void OnEnable()
        {
            tous.Add(this);
            Bruits.Inscrire(this);
        }

        void OnDisable()
        {
            tous.Remove(this);
            Bruits.Retirer(this);
            peur.Arreter(this);
            desensibilisation.Arreter();
            seanceCorde.Arreter();
            seanceTroupeau.Arreter();
            Corde.Detruire();
        }

        // Posé un peu dans le sol (le sable de la carrière dépasse de 5 cm), son corps resterait coincé dedans : il
        // pourrait tourner, mais plus avancer. Il est remonté sur ce qu'il a sous les sabots.
        void PoserAuSol()
        {
            var depart = transform.position + Vector3.up * 2f;
            int nombre = Physics.RaycastNonAlloc(depart, Vector3.down, impacts, 4f, ~0, QueryTriggerInteraction.Ignore);
            float sol = float.NegativeInfinity;
            for (int i = 0; i < nombre; i++)
                if (!impacts[i].collider.transform.IsChildOf(transform)) sol = Mathf.Max(sol, impacts[i].point.y);
            if (float.IsNegativeInfinity(sol)) return;
            corps.enabled = false;
            transform.position = new Vector3(transform.position.x, sol + 0.02f, transform.position.z);
            corps.enabled = true;
        }

        // ───── Monter, descendre ─────

        public string Decrire(Mains mains, out bool peutAgir)
        {
            if (EnChute)
            {
                peutAgir = false;
                return "";
            }
            if (Sauvage)
            {
                peutAgir = false;
                return null;
            }
            // (2026-12-02) dans la remorque : seulement le faire descendre
            if (Remorque)
            {
                peutAgir = true;
                return $"Faire descendre {nom}";
            }
            string refus = Refus(mains);
            peutAgir = refus == null && !cavalier;
            if (refus != null) return refus;
            // Le tuyau d'arrosage en main : on lave le cheval (dans son box), on ne le monte pas.
            if (TuyauEnMain(mains))
            {
                peutAgir = false;
                if (cavalier) return null;
                ActualiserTextes();
                if (Propre) return textePropre;
                peutAgir = true;
                return texteLaver;
            }
            ActualiserTextes();
            if (!EstSelle && SelleEnMain(mains) && !ADebourrer) return texteSeller;
            // Sellé, mains vides : la touche de dépose reprend toujours la selle (voir Interaction), et « Reprendre la selle » est dans la colonne
            // des actions ; aucune touche écrite à l'écran (règle du 2026-10-28).
            return texteMonter;
        }

        // Les phrases de Decrire (appelé à chaque image quand on vise le cheval) : refaites seulement si son nom change.
        string textesNom, textePropre, texteLaver, texteSeller, texteMonter;
        bool textesPrets;

        void ActualiserTextes()
        {
            if (textesPrets && textesNom == nom) return;
            textesPrets = true;
            textesNom = nom;
            textePropre = $"{nom} est propre";
            texteLaver = $"Laver {nom}";
            texteSeller = $"Seller {nom}";
            texteMonter = $"Monter sur {nom}";
        }

        // ───── Viser le cheval en entier ─────

        // Le cheval n'a pour collider qu'une capsule au milieu de son corps : on le vise plutôt par la boîte de son modèle (repère du cheval, calculée une fois).
        Bounds boiteLocale;
        bool boiteCalculee;

        Bounds BoiteLocale()
        {
            if (boiteCalculee) return boiteLocale;
            boiteCalculee = true;
            boiteLocale = new Bounds(new Vector3(0f, 1.2f, 0f), new Vector3(0.8f, 2.4f, 2.4f));
            var modele = transform.Find("Modele");
            if (!modele) return boiteLocale;
            bool premier = true;
            foreach (var filtre in modele.GetComponentsInChildren<MeshFilter>())
            {
                if (!filtre.sharedMesh || filtre.name == "Poils" || filtre.name == "Salissure") continue;
                Bounds mesh = filtre.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var coin = mesh.center + Vector3.Scale(mesh.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    Vector3 local = transform.InverseTransformPoint(filtre.transform.TransformPoint(coin));
                    if (premier)
                    {
                        boiteLocale = new Bounds(local, Vector3.zero);
                        premier = false;
                    }
                    else boiteLocale.Encapsulate(local);
                }
            }
            boiteLocale.Expand(0.15f);
            return boiteLocale;
        }

        // Le rayon touche-t-il le cheval en entier (la boîte de son modèle) à moins de « portee » ? « point » : où il entre (monde).
        public bool RayonTouche(Ray rayon, float portee, out float distance, out Vector3 point)
        {
            distance = 0f;
            point = rayon.origin;
            var local = new Ray(transform.InverseTransformPoint(rayon.origin), transform.InverseTransformDirection(rayon.direction));
            if (!BoiteLocale().IntersectRay(local, out float d) || d > portee) return false;
            distance = d;
            point = rayon.GetPoint(d);
            return true;
        }

        // Le cheval que le joueur regarde (le plus proche dont la boîte est sur le rayon), à moins de « portee ».
        public static Cheval Regarde(Ray rayon, float portee, out float distance)
        {
            Cheval meilleur = null;
            distance = float.MaxValue;
            foreach (var cheval in tous)
                if (cheval.RayonTouche(rayon, portee, out float d, out _) && d < distance)
                {
                    meilleur = cheval;
                    distance = d;
                }
            return meilleur;
        }

        // ───── La colonne des actions ([E], ChoixActions) ─────

        // Caresser, brosser quand on tient la brosse, le licol, la selle, la longe. Une action impossible est grisée, avec sa raison. L'action
        // habituelle (monter, seller : Interagir) est mise en tête de la colonne par Interaction.GererColonne.
        public override List<ActionColonne> ActionsColonne(Mains mains)
        {
            // Sauvage, il ne se laisse pas approcher : tout est grisé.
            string raisonGenerale = Sauvage ? "Il est sauvage" : cavalier ? "Quelqu'un est en selle" : Refus(mains);

            // Sauf la caresse, le joueur tout près de lui : elle le calme (ApprocheSauvage).
            string refusCaresse = Sauvage && sauvage.Approche.PeutCaresser ? null : raisonGenerale;
            var liste = new List<ActionColonne>
            {
                new ActionColonne
                {
                    nom = "Caresser", icone = IconesDessinees.Main(), possible = refusCaresse == null, raison = refusCaresse,
                    agir = () =>
                    {
                        // (La colonne a pu rester ouverte pendant qu'il se cabrait.)
                        if (Sauvage && !sauvage.Approche.PeutCaresser) return;
                        caresseJusque = Time.time + 3f;
                        mainsQuiCaressent = mains;
                        pasFaits = false;
                    },
                },
            };

            if (mains.Inventaire && mains.Inventaire.EnMain is Brosse brosse)
            {
                var pelage = GetComponent<Pelage>();
                // Le brossage n'a rien à voir avec la propreté : un cheval sale ne se brosse pas, il faut le laver d'abord.
                string refusBrosse = raisonGenerale ?? (!pelage ? "Il n'y a rien à brosser" : pelage.TropSale ? $"{nom} est trop sale : lave-le d'abord" : pelage.TouteBrossee ? "Son poil est déjà lisse" : null);
                liste.Add(new ActionColonne
                {
                    nom = "Brosser", icone = brosse.Image, possible = refusBrosse == null, raison = refusBrosse,
                    agir = () => brosse.Brosser(this, mains),
                });
            }

            // Le licol en main : son mini-jeu (brancher les deux mousquetons, MiniJeuLicol).
            if (mains.Inventaire && mains.Inventaire.EnMain is Licol licol)
            {
                var equipement = GetComponent<EquipementCheval>();
                string refusLicol = raisonGenerale ?? (equipement && licol.PieceSurLeCheval && equipement.Porte(licol.PieceSurLeCheval.name) ? $"{nom} a déjà un licol" : null);
                liste.Add(new ActionColonne
                {
                    nom = "Mettre le licol", icone = licol.Image, possible = refusLicol == null, raison = refusLicol,
                    agir = () => licol.MettreSur(this, mains),
                });
            }

            // Sellé, personne dessus : reprendre la selle (aussi [G] mains vides, en le visant).
            if (EstSelle && !cavalier)
            {
                string refusSelle = Sauvage ? "Il est sauvage" : mains.Inventaire && !mains.Inventaire.APlace ? "Inventaire plein" : null;
                liste.Add(new ActionColonne
                {
                    nom = "Reprendre la selle", icone = SelleSurLeDos.Image, possible = refusSelle == null, raison = refusSelle,
                    agir = () => Desseller(mains),
                });
            }
            // Sa longe lâchée, qui traîne : la reprendre en main (on ne la ramasse pas par terre).
            if (Longe && Longe.Lachee)
            {
                var longeLachee = Longe;
                string refusReprise = cavalier ? "Quelqu'un est en selle" : mains.Inventaire && !mains.Inventaire.APlace ? "Inventaire plein"
                    : !longeLachee.APortee(mains) ? "Trop loin" : null;
                liste.Add(new ActionColonne
                {
                    nom = "Reprendre la longe", icone = longeLachee.Image, possible = refusReprise == null, raison = refusReprise,
                    agir = () => longeLachee.Reprendre(mains),
                });
            }
            // La longe en main : l'attacher à l'anneau du licol (son mini-jeu, MiniJeuLonge), ou la détacher si c'est elle qui le mène.
            else if (mains.Inventaire && mains.Inventaire.EnMain is Longe longeEnMain)
            {
                if (Longe == longeEnMain)
                    liste.Add(new ActionColonne { nom = "Détacher la longe", icone = longeEnMain.Image, possible = true, agir = longeEnMain.Detacher });
                else
                {
                    var equipementLonge = GetComponent<EquipementCheval>();
                    bool aLicol = equipementLonge && (equipementLonge.Attache("Attache_Licol_G") || equipementLonge.Attache("Attache_Licol_D"));
                    string refusLonge = raisonGenerale ?? (Longe ? "Une autre longe le tient" : !aLicol ? $"{nom} n'a pas de licol" : null);
                    liste.Add(new ActionColonne
                    {
                        nom = "Attacher la longe", icone = longeEnMain.Image, possible = refusLonge == null, raison = refusLonge,
                        agir = () => longeEnMain.MettreSur(this, mains),
                    });
                }
            }
            return liste;
        }

        protected override float SeuilEtat => SeuilBienNourri;

        // Ses jauges en bas de l'écran quand on est en selle (JaugesMonture).
        public override List<Jauge> Jauges()
        {
            var jauges = base.Jauges();
            jauges.Add(new Jauge { nom = "Propreté", icone = IconesDessinees.Etincelles(), valeur = () => Proprete, seuil = SeuilBienNourri });
            // L'endurance (2026-11-02) : se vide au galop ; orange quand il ne pourrait pas regaloper.
            if (stats) jauges.Add(new Jauge { nom = "Endurance", icone = IconesDessinees.Eclair(), valeur = () => stats.EndurancePourcent, seuil = 25f, etat = false });
            return jauges;
        }

        // Caressé alors qu'il n'est pas en débourrage : il reste en place, détendu, un moment.
        float caresseJusque;
        Mains mainsQuiCaressent;

        // La main du joueur qui caresse (CorpsJoueur.MainDroiteSur) : sur le poil, là où il regarde le cheval (« point », pris sur la boîte du modèle,
        // ramené vers le milieu du corps : la boîte est plus large que le ventre), en allant et venant le long du cheval. À appeler à chaque image.
        // Rend vrai si la main touche vraiment le poil (le bras est assez long) : trop loin, elle se tend vers lui sans l'atteindre, et la caresse ne compte pas.
        public bool PoserMainQuiCaresse(Mains mains, Vector3 point)
        {
            var corps = mains && mains.Joueur ? mains.Joueur.GetComponent<CorpsJoueur>() : null;
            if (!corps) return true;
            Vector3 poil, long_ = transform.forward;
            var camera = mains.CameraJoueur;
            Ray regard = camera ? new Ray(camera.position, camera.forward) : default;
            // 1) La vraie peau du modèle animé, là où le regard la touche (le maillage « Corps » dans sa pose de cette image) ; 2) sinon le poil autour des os du dos
            // et du cou ; 3) sinon (cheval en cubes) la boîte du modèle, ramenée vers le milieu.
            if (camera && PeauTouchee(regard, PorteeCaresse, out poil, out Vector3 normale)) NormalePoil = normale;
            else if (!(camera && PoilSousLeRegard(regard, out poil, out long_)))
            {
                Vector3 local = transform.InverseTransformPoint(point);
                local.x *= rapprochementMain;
                poil = transform.TransformPoint(local);
            }
            // La main à plat : les doigts dans le sens du geste (du joueur vers le poil, couché sur la peau), la paume contre la peau. Le poignet est derrière la paume
            // (`reculPoignet`) et un peu au-dessus de la peau (`hauteurPaume`) : c'est la paume qui touche. Elle va et vient dans le sens des doigts.
            Vector3 doigts = camera ? Vector3.ProjectOnPlane(poil - camera.position, NormalePoil).normalized : long_;
            if (doigts.sqrMagnitude < 1e-6f) doigts = long_;
            float va = Mathf.Sin(Time.time * Mathf.PI * 2f * frequenceCaresse) * amplitudeCaresse;
            corps.MainDroiteSur = poil + NormalePoil * hauteurPaume - doigts * reculPoignet + doigts * va;
            corps.PaumeVers = -NormalePoil;
            corps.DoigtsSens = doigts;
            DernierPoil = poil;
            return corps.AtteintMainLibre(corps.MainDroiteSur ?? poil);
        }

        [Tooltip("La main qui caresse : le poignet est à cette distance (m) derrière le milieu de la paume, et à cette hauteur (m) au-dessus de la peau.")]
        [SerializeField, Min(0f)] float reculPoignet = 0.08f;
        [SerializeField, Min(0f)] float hauteurPaume = 0.05f;

        // La surface VISIBLE du modèle animé là où le regard la touche : la peau (le maillage « Corps ») et, par-dessus, le pelage (« Pelage… », les mèches) et la
        // crinière (« Criniere ») ;
        // recalculés dans leur pose de l'image (une fois par image au plus, seulement quand on caresse). Le point est le premier touché (moins de « portee » m) ;
        // la normale est celle de la peau (les mèches sont des cartes qui partent dans tous les sens), tournée vers le joueur.
        // Les sommets viennent de PeauAnimee (calculés depuis les os, dans le monde), jamais de BakeMesh (son échelle dépend des parents) : aucun maillage créé.
        class MaillageCuit
        {
            public SkinnedMeshRenderer rendu;
            public readonly System.Collections.Generic.List<Vector3> sommets = new System.Collections.Generic.List<Vector3>();
            public int[] triangles;
            public int image = -1;
        }
        MaillageCuit[] surfaces;

        // Public pour le banc (hauteur de la main au-dessus de la peau). « peauSeule » : seulement la peau (« Corps »), pas les mèches ni la crinière.
        public bool PeauTouchee(Ray rayon, float portee, out Vector3 point, out Vector3 normale, bool peauSeule = false)
        {
            point = normale = Vector3.zero;
            if (surfaces == null)
            {
                var liste = new System.Collections.Generic.List<MaillageCuit>();
                foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (r.sharedMesh && (r.name == "Corps" || r.name.StartsWith("Pelage") || r.name == "Criniere"))
                        liste.Add(new MaillageCuit { rendu = r, triangles = r.sharedMesh.triangles });
                // La peau d'abord : c'est elle qui donne la normale.
                liste.Sort((a, b) => (b.rendu.name == "Corps").CompareTo(a.rendu.name == "Corps"));
                surfaces = liste.ToArray();
            }
            if (surfaces.Length == 0 || surfaces[0].rendu.name != "Corps") return false;
            float pres = portee;
            bool peau = false;
            foreach (var s in surfaces)
            {
                if (!s.rendu || !s.rendu.enabled || !s.rendu.gameObject.activeInHierarchy || (peauSeule && s.rendu.name != "Corps")) continue;
                if (!Toucher(s, rayon, portee, out float dist, out Vector3 n)) continue;
                if (s.rendu.name == "Corps") { normale = n; peau = true; }
                pres = Mathf.Min(pres, dist);
            }
            if (!peau) return false;
            point = rayon.GetPoint(pres);
            return true;
        }

        // Le rayon et ce maillage (dans sa pose de l'image) : la distance du premier triangle touché et sa normale (monde, vers le joueur).
        static bool Toucher(MaillageCuit s, Ray rayon, float portee, out float distance, out Vector3 normale)
        {
            distance = portee;
            normale = Vector3.up;
            if (s.image != Time.frameCount)
            {
                s.image = Time.frameCount;
                // Les sommets déjà dans le monde (os × pose de liaison × poids, échelles des parents comprises) : PeauAnimee, comme Salissure.
                PeauAnimee.Sommets(s.rendu, s.sommets, null);
            }
            if (s.sommets.Count == 0) return false;
            // Tout est dans le monde : la direction du rayon est unitaire, « s » est une distance du monde.
            Vector3 o = rayon.origin, d = rayon.direction;
            var v_ = s.sommets;
            var tri = s.triangles;
            int trouve = -1;
            for (int i = 0; i + 2 < tri.Length; i += 3)
            {
                Vector3 a = v_[tri[i]], b = v_[tri[i + 1]], c = v_[tri[i + 2]];
                // Möller-Trumbore.
                Vector3 e1 = b - a, e2 = c - a, p = Vector3.Cross(d, e2);
                float det = Vector3.Dot(e1, p);
                if (Mathf.Abs(det) < 1e-9f) continue;
                float inv = 1f / det;
                Vector3 w = o - a;
                float u = Vector3.Dot(w, p) * inv;
                if (u < 0f || u > 1f) continue;
                Vector3 q = Vector3.Cross(w, e1);
                float v = Vector3.Dot(d, q) * inv;
                if (v < 0f || u + v > 1f) continue;
                float dist = Vector3.Dot(e2, q) * inv;
                if (dist <= 0f || dist >= distance) continue;
                distance = dist;
                trouve = i;
            }
            if (trouve < 0) return false;
            Vector3 n = Vector3.Cross(v_[tri[trouve + 1]] - v_[tri[trouve]], v_[tri[trouve + 2]] - v_[tri[trouve]]).normalized;
            if (Vector3.Dot(n, d) > 0f) n = -n;
            normale = n;
            return true;
        }

        // Pour le banc : le dernier point du poil où s'est posée la main qui caresse.
        public Vector3 DernierPoil { get; private set; }

        // Les os du dos et du cou du modèle animé (du bassin à la tête) et l'épaisseur du corps autour d'eux (m, dans le monde) : la surface du poil, à peu près.
        static readonly string[] NomsOsDuDos = { "pelvis", "spine_3", "neck_1", "head" };
        [Tooltip("Demi-épaisseur du corps (m) autour des os du bassin, du garrot, du haut du cou et de la tête : la main de la caresse s'y pose.")]
        [SerializeField] Vector4 rayonsDuCorps = new Vector4(0.30f, 0.27f, 0.15f, 0.12f);
        Transform[] osDuDos;
        // La direction du poil (hors de la peau, vers la main) au dernier point trouvé.
        public Vector3 NormalePoil { get; private set; } = Vector3.up;

        // Le point du poil que le regard désigne : le point des os (bassin → garrot → cou → tête) le plus proche du rayon, poussé jusqu'à la surface vers le joueur
        // (et un peu vers le haut : on caresse le dessus et le côté). « long_ » : le sens de l'os (le va-et-vient suit le poil).
        bool PoilSousLeRegard(Ray rayon, out Vector3 poil, out Vector3 long_)
        {
            poil = Vector3.zero;
            long_ = transform.forward;
            if (osDuDos == null)
            {
                osDuDos = new Transform[NomsOsDuDos.Length];
                foreach (var t in GetComponentsInChildren<Transform>(true))
                    for (int i = 0; i < NomsOsDuDos.Length; i++)
                        if (t.name == NomsOsDuDos[i] && !osDuDos[i]) osDuDos[i] = t;
            }
            for (int i = 0; i < osDuDos.Length; i++) if (!osDuDos[i]) return false;
            float meilleur = float.MaxValue;
            Vector3 surOs = Vector3.zero;
            float rayonCorps = 0f;
            for (int i = 0; i + 1 < osDuDos.Length; i++)
            {
                Vector3 a = osDuDos[i].position, b = osDuDos[i + 1].position;
                float s = ProcheSurSegment(rayon, a, b, out float ecart);
                if (ecart >= meilleur) continue;
                meilleur = ecart;
                surOs = Vector3.Lerp(a, b, s);
                rayonCorps = Mathf.Lerp(rayonsDuCorps[i], rayonsDuCorps[i + 1], s);
                long_ = (b - a).normalized;
            }
            Vector3 versJoueur = rayon.origin - surOs;
            Vector3 cote = versJoueur - long_ * Vector3.Dot(versJoueur, long_);
            Vector3 normale = (cote.normalized + Vector3.up * 0.6f).normalized;
            NormalePoil = normale;
            poil = surOs + normale * rayonCorps;
            return true;
        }

        // Le point du segment [a, b] le plus proche du rayon (part de 0 à 1), et leur écart.
        static float ProcheSurSegment(Ray rayon, Vector3 a, Vector3 b, out float ecart)
        {
            Vector3 u = rayon.direction, v = b - a, w = rayon.origin - a;
            float uu = Vector3.Dot(u, u), uv = Vector3.Dot(u, v), vv = Vector3.Dot(v, v), uw = Vector3.Dot(u, w), vw = Vector3.Dot(v, w);
            float d = uu * vv - uv * uv;
            float s = d > 1e-6f ? Mathf.Clamp01((uu * vw - uv * uw) / d) : 0f;
            Vector3 p = a + v * s;
            float t = Mathf.Max(0f, Vector3.Dot(p - rayon.origin, u) / uu);
            ecart = (rayon.origin + u * t - p).magnitude;
            return s;
        }

        [Header("La main qui caresse")]
        [Tooltip("La boîte du modèle est plus large que le corps : le point visé est ramené vers le milieu (part de la demi-largeur gardée).")]
        [SerializeField, Range(0.3f, 1f)] float rapprochementMain = 0.72f;
        [Tooltip("Va-et-vient de la main le long du poil : demi-longueur (m) et allers-retours par seconde.")]
        [SerializeField, Min(0f)] float amplitudeCaresse = 0.09f;
        [SerializeField, Min(0f)] float frequenceCaresse = 1.1f;

        public bool EnCaresse => Time.time < caresseJusque;
        public void ProlongerCaresse() => caresseJusque = Mathf.Max(caresseJusque, Time.time + 0.5f);
        public void FinirCaresse() => caresseJusque = 0f;

        // Caresse hors débourrage : tant qu'elle dure et que le joueur regarde le cheval de près, sa main est posée dessus.
        void SuivreCaresse()
        {
            JoueurSeRapproche = false;
            if (Time.time >= caresseJusque || !mainsQuiCaressent) return;
            var camera = mainsQuiCaressent.CameraJoueur;
            if (!camera || !RayonTouche(new Ray(camera.position, camera.forward), PorteeCaresse, out _, out Vector3 point)) return;
            // Le bras ne l'atteint pas (Benjamin, 2026-11-04 : la main restait en l'air, à l'écart du cheval) : le joueur fait les pas qui manquent.
            // Une seule fois par caresse (Benjamin, 2026-11-04 : il continuait de marcher sur le cheval) : arrivé, il ne bouge plus, même si la main bouge un peu.
            bool touche = PoserMainQuiCaresse(mainsQuiCaressent, point);
            if (touche) pasFaits = true;
            else if (!pasFaits) Rapprocher(mainsQuiCaressent.Joueur);
        }

        const float PorteeCaresse = 4.5f;
        [Tooltip("La caresse : vitesse (m/s) à laquelle le joueur s'approche du cheval quand son bras ne l'atteint pas, et distance (m, à plat) où il s'arrête du point caressé.")]
        [SerializeField, Min(0.1f)] float vitesseRapprocheCaresse = 1.4f;
        [SerializeField, Min(0.1f)] float distancePourCaresser = 0.7f;
        bool pasFaits;
        // Le joueur fait ces pas tout seul (ApprocheSauvage ne les prend pas pour une agitation).
        public bool JoueurSeRapproche { get; private set; }

        void Rapprocher(Joueur joueur)
        {
            var controleur = joueur.GetComponent<CharacterController>();
            Vector3 vers = DernierPoil - joueur.transform.position;
            vers.y = 0f;
            if (!controleur || !controleur.enabled || vers.magnitude <= distancePourCaresser)
            {
                pasFaits = true;
                return;
            }
            JoueurSeRapproche = true;
            float pas = Mathf.Min(vitesseRapprocheCaresse * Time.deltaTime, vers.magnitude - distancePourCaresser);
            Vector3 avant = joueur.transform.position;
            controleur.Move(vers.normalized * pas);
            // Il bute contre le cheval : il est arrivé.
            if (Vector3.ProjectOnPlane(joueur.transform.position - avant, Vector3.up).magnitude < pas * 0.3f) pasFaits = true;
        }

        // Maîtrisé au lasso : il se laisse monter (la corde revient).
        public ICibleLasso Apprivoiser(Mains mains)
        {
            vitesse = 0f;
            return null;
        }

        // Devenu sauvage (case cochée en jeu) : son cavalier est posé à terre tout de suite.
        public void DevenirSauvage()
        {
            vitesse = 0f;
            rodeo.Arreter();
            ADebourrer = false;
            if (!cavalier) return;
            arriveeTransition = PlaceDescente();
            descend = true;
            FinirDescente();
        }

        public void Interagir(Mains mains)
        {
            if (EnChute) return;
            if (Remorque && !Sauvage) { Remorque.DechargerCheval(this); return; }
            if (Sauvage || cavalier || Refus(mains) != null) return;
            // La selle visée, à pied : poser la corde ou la reprendre.
            if (ManierCorde(mains)) return;
            var tuyau = TuyauEnMain(mains);
            if (tuyau)
            {
                if (!Propre) tuyau.Laver(this, mains);
                return;
            }
            // Une selle en main : on la lui met. Sinon on monte, avec ou sans selle (Benjamin, 2026-11-04 : à cru aussi).
            var selle = EstSelle || ADebourrer ? null : SelleEnMain(mains);
            if (selle)
            {
                Seller(mains, selle);
                return;
            }
            // À débourrer : il est monté à cru, et se débat (le temps de s'asseoir, puis un instant).
            if (ADebourrer)
            {
                rodeo.Demarrer(dureeMontee + 1.5f);
                pointsRodeo = -1;
                Objectifs.Ajouter(ObjectifRodeo, "Rester sur le cheval");
            }
            cavalier = mains;
            mains.Monture = this;
            mains.Joueur.GetComponent<CharacterController>().enabled = false;
            IgnorerCavalier(true);
            descend = false;
            CommencerTransition();
            lacetPrecedent = transform.eulerAngles.y;
        }


        // ───── La selle ─────

        [Header("Selle")]
        [Tooltip("Ce qui porte la selle et bouge avec son dos (vide : l'enfant « Modele »).")]
        [SerializeField] Transform dosSelle;
        [Tooltip("Place de la selle sur le dos, par rapport à ce qui la porte (le haut du corps du cheval).")]
        [SerializeField] Vector3 positionSelle = new Vector3(0f, 0.37f, -0.1f);

        public Selle SelleSurLeDos { get; private set; }
        public bool EstSelle => SelleSurLeDos;
        // Ce qui porte la selle, et sa place dessus (les pièces y sont posées).
        public Transform Dos => dosSelle ? dosSelle : (transform.Find("Modele") ? transform.Find("Modele") : transform);
        public Vector3 PlaceSelle => Dos.TransformPoint(positionSelle);
        // Il s'agite (le rodéo) : la tête haute, les oreilles couchées (RaleCheval).
        public bool Agite { get; set; }

        static TuyauArrosage TuyauEnMain(Mains mains) => mains.Inventaire ? mains.Inventaire.EnMain as TuyauArrosage : null;

        static Selle SelleEnMain(Mains mains) => mains.Inventaire ? mains.Inventaire.EnMain as Selle : null;

        void Seller(Mains mains, Selle selle)
        {
            mains.Inventaire.Retirer(selle);
            PoserSelle(selle);
        }

        // La selle sur le dos, sans passer par les mains (aussi le débogage, DebogageCheval).
        public void PoserSelle(Selle selle)
        {
            selle.MettreSur(this, Dos, positionSelle);
            SelleSurLeDos = selle;
        }

        // Débogage : la selle retirée du dos et détruite (personne en selle).
        public void EnleverSelle()
        {
            if (!EstSelle || cavalier) return;
            var selle = SelleSurLeDos;
            SelleSurLeDos = null;
            selle.QuitterLeCheval();
            Destroy(selle.gameObject);
        }

        // La selle revient dans les mains du joueur (null : fait ; sinon, ce qui l'en empêche).
        public string Desseller(Mains mains)
        {
            if (!EstSelle || cavalier) return null;
            if (!mains.Inventaire.APlace) return "Inventaire plein";
            var selle = SelleSurLeDos;
            SelleSurLeDos = null;
            selle.QuitterLeCheval();
            mains.Inventaire.Prendre(selle);
            return null;
        }

        string Refus(Mains mains)
        {
            if (mains.Brouette) return mains.LibererBrouette;
            // (2026-12-17) les bêtes qui suivent n'empêchent plus de monter : elles suivent sans corde, prises au lasso à pied ou à cheval.
            if (mains.PouleTenue) return "Pose d'abord la poule";
            if (mains.Tuyau) return "Pose d'abord le tuyau";
            return null;
        }

        public void Descendre()
        {
            if (!PeutDescendre) return;
            descend = true;
            arriveeTransition = PlaceDescente();
            CommencerTransition();
        }

        void CommencerTransition()
        {
            var joueur = cavalier.Joueur.transform;
            departTransition = joueur.position;
            rotationDepart = joueur.rotation;
            transition = 0f;
        }

        // On descend à gauche (le côté du montoir) ; si la place est prise, à droite, sinon derrière.
        Vector3 PlaceDescente()
        {
            var controleur = cavalier.Joueur.GetComponent<CharacterController>();
            float rayon = controleur.radius, hauteur = controleur.height;
            float cote = corps.radius + rayon + 0.25f;
            var places = new[] { -transform.right * cote, transform.right * cote, -transform.forward * (demiLongueur + rayon + 0.4f) };
            foreach (var decalage in places)
            {
                Vector3 pieds = transform.position + decalage + Vector3.up * 0.05f;
                Vector3 bas = pieds + Vector3.up * (rayon + 0.1f), haut = pieds + Vector3.up * (hauteur - rayon);
                if (!Physics.CheckCapsule(bas, haut, rayon, ~0, QueryTriggerInteraction.Ignore)) return pieds;
            }
            return transform.position + places[0] + Vector3.up * 0.05f;
        }

        void FinirDescente()
        {
            var joueur = cavalier.Joueur;
            joueur.transform.position = arriveeTransition;
            joueur.GetComponent<CharacterController>().enabled = true;
            IgnorerCavalier(false);
            joueur.TangagePorte = joueur.RoulisPorte = joueur.ChampPorte = 0f;
            joueur.DecalagePorte = Vector3.zero;
            cavalier.Monture = null;
            cavalier = null;
            descend = false;
        }

        // En selle, le cavalier et ce qu'il tient sont dans le corps du cheval : on ne se cogne pas (puis on le rétablit).
        void IgnorerCavalier(bool ignorer)
        {
            if (ignorer)
            {
                var liste = new System.Collections.Generic.List<Collider>();
                foreach (var c in cavalier.Joueur.GetComponentsInChildren<Collider>())
                    if (c.enabled && !(c is CharacterController)) liste.Add(c);
                collidersCavalier = liste.ToArray();
            }
            foreach (var c in collidersCavalier)
                if (c) Physics.IgnoreCollision(corps, c, ignorer);
            if (!ignorer) collidersCavalier = new Collider[0];
        }

        // La séance d'éducation en cours, ou son bilan un moment après (null : rien ; voir EducationCheval).
        public string TexteSeance
        {
            get
            {
                var education = GetComponent<EducationCheval>();
                return education ? education.TexteSeance : null;
            }
        }

        // ───── Piloté de l'extérieur (la longe : voir Longe) ─────

        // Sans cavalier, le cheval va où le dit qui le pilote : avancer, tourner (-1 à 1), et l'allure (0 pas, 1 trot, 2 galop). À chaque image, avant Cheval.Update.
        public bool Pilote { get; set; }
        public bool PiloteAvance { get; set; }
        public float PiloteDirection { get; set; }
        public int PiloteAllure { get; set; }
        // Piloté et sans avancer : il recule (à sa vitesse de recul), redemandé à chaque image.
        public bool PiloteRecule { get; set; }
        // Sa longe (Longe), clipsée au licol : tenue, c'est elle qui le pilote (il suit le joueur) ; lâchée, elle traîne et il est libre.
        public Longe Longe { get; set; }
        // Ce qu'il montre (lu par AnimationCheval) : sa tension (0 détendu, la tête basse ; 1 tendu, la tête haute et les oreilles en arrière), et les réactions de
        // peur : cabrer et ruer (0 à 1).
        public float Tension { get; set; }
        public float Cabrage { get; set; }
        public float Ruade { get; set; }
        // Détendu jusqu'à la tête basse et les oreilles de côté : il se laisse caresser (0 à 1).
        public float Detente { get; set; }
        // Un souffle : un signe de confiance (la tête qui s'abaisse, les oreilles qui se tournent vers soi), un instant (0 à 1).
        public float Soupir { get; set; }
        // Il broute, la tête basse, sans s'occuper du joueur (le calme du mini-jeu de l'approche) : lu par le modèle animé (ChevalAnimation : le clip du repas,
        // pas de regard vers le joueur). Faux : il relève la tête.
        public bool TeteBasse { get; set; }

        // Débourré : il se laisse monter. Règle de Benjamin (2026-10-29) : un cheval acheté est déjà débourré ; seul un cheval SAUVAGE (BeteSauvage) ne l'est pas,
        // et ne se laisse pas approcher (il se débourrera au lasso, à décider).
        public bool EstDebourre => !Sauvage;

        // ───── Dehors, il se balade (Benjamin, 2026-10-29 : « à l'arrêt il ne bouge pas, il mange, c'est tout : il faut que ce soit plus naturel ») ─────

        [Header("Dehors (hors du box) : il se balade")]
        [Tooltip("Il se balade à moins de tant (m) de son endroit (là où on l'a laissé : quand on l'emmène plus loin, monté ou à la longe, l'endroit suit). " +
                 "Le cercle se voit en debug (vue Scene ; vue Game avec les Gizmos).")]
        [SerializeField, Min(0.5f)] float rayonBalade = 8f;
        [Tooltip("Secondes entre deux déplacements, au repos (au hasard entre les deux).")]
        [SerializeField] Vector2 pauseBalade = new Vector2(4f, 10f);
        [Tooltip("Part des pauses après lesquelles il marche (sinon il reste, ou broute s'il a faim).")]
        [SerializeField, Range(0f, 1f)] float partBalade = 0.6f;
        [Tooltip("Coché : le cercle de balade se voit toujours (sinon seulement le cheval sélectionné).")]
        [SerializeField] bool montrerRayonBalade = true;

        Vector3 centreBalade;
        bool centreBaladeConnu;
        // Pour le banc : où il se balade.
        public Vector3 CentreBalade => centreBalade;
        public float RayonBalade => rayonBalade;
        public bool SeBalade => soin == Soin.Flane && !BoxCheval.Contenant(transform.position);

        // Son endroit : où il est la première fois, puis là où on l'a emmené (plus loin que son cercle).
        void TenirCentreBalade()
        {
            Vector3 ici = transform.position;
            Vector3 ecart = ici - centreBalade;
            ecart.y = 0f;
            if (!centreBaladeConnu || ecart.magnitude > rayonBalade * 1.25f)
            {
                centreBalade = ici;
                centreBaladeConnu = true;
            }
        }

        // Un point au hasard dans son cercle.
        Vector3 PointDeBalade()
        {
            Vector3 point = transform.position;
            for (int essai = 0; essai < 8; essai++)
            {
                var cercle = Random.insideUnitCircle * rayonBalade;
                point = new Vector3(centreBalade.x + cercle.x, transform.position.y, centreBalade.z + cercle.y);
                if (!RampeEntre(transform.position, point)) return point;
            }
            return transform.position;   // (une rampe de tous les côtés : il reste là)
        }

        void OnDrawGizmos()
        {
            if (montrerRayonBalade) DessinerRayonBalade();
        }

        void OnDrawGizmosSelected()
        {
            if (!montrerRayonBalade) DessinerRayonBalade();
        }

        void DessinerRayonBalade()
        {
            Vector3 c = Application.isPlaying && centreBaladeConnu ? centreBalade : transform.position;
            Gizmos.color = new Color(0.3f, 0.9f, 0.4f, 0.9f);
            const int n = 48;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                Gizmos.DrawLine(c + new Vector3(Mathf.Cos(a0), 0.1f, Mathf.Sin(a0)) * rayonBalade + Vector3.up * 0.1f,
                                c + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * rayonBalade + Vector3.up * 0.1f);
            }
            if (Application.isPlaying && soin == Soin.Flane) Gizmos.DrawLine(transform.position + Vector3.up * 0.2f, pointFlanerie + Vector3.up * 0.2f);
        }

        // ───── Ses besoins : manger, boire, santé (beaucoup plus lents que ceux des bovins) ─────

        [Header("Besoins (la faim et la soif baissent beaucoup moins vite que chez les bovins : 225 s et 300 s)")]
        [SerializeField] ReglagesRanch reglages;
        [Tooltip("Secondes pour que la faim passe de pleine (100) à vide.")]
        [SerializeField, Min(1f)] float secondesFaimPleineAVide = 1800f;
        [Tooltip("Secondes pour que la soif passe de pleine (100) à vide.")]
        [SerializeField, Min(1f)] float secondesSoifPleineAVide = 2400f;
        [Tooltip("Au-dessous de cette faim (0-100), laissé dans son box, il va à sa mangeoire.")]
        [SerializeField, Range(0f, 100f)] float seuilFaim = 60f;
        [Tooltip("Au-dessous de cette soif (0-100), laissé dans son box, il va à son bac.")]
        [SerializeField, Range(0f, 100f)] float seuilSoif = 60f;
        [Tooltip("Au-dessus de ce niveau de faim ET de soif, sa santé remonte ; en dessous, elle ne remonte plus.")]
        [SerializeField, Range(0f, 100f)] float seuilBienNourri = 50f;
        [Tooltip("Santé gagnée par minute quand il est bien nourri.")]
        [SerializeField, Min(0f)] float gainSanteParMinute = 0.5f;
        [Tooltip("Santé perdue d'un coup quand la faim ou la soif est à 0.")]
        [SerializeField, Min(0f)] float perteSante = 5f;
        [Tooltip("Secondes entre deux pertes de santé quand la faim OU la soif est à 0 ; quand les deux le sont.")]
        [SerializeField, Min(1f)] float secondesPerteUneJaugeVide = 120f, secondesPerteDeuxJaugesVides = 60f;
        [Tooltip("Points de faim regagnés par seconde en mangeant.")]
        [SerializeField, Min(0.1f)] float faimRegagneeParSeconde = 5f;
        [Tooltip("Hors du box, sur de l'herbe : part de `faimRegagneeParSeconde` qu'il regagne en broutant (l'herbe nourrit moins vite que le foin ; 0,4 : 2 points par seconde au lieu de 5).")]
        [SerializeField, Range(0.05f, 1f)] float partHerbe = 0.4f;
        [Tooltip("Herbe de la carte : distance (m) devant son centre où il broute (sa bouche, tête baissée).")]
        [SerializeField, Min(0f)] float distanceBouche = 1.1f;
        [Tooltip("Herbe de la carte : rayon (m) d'une bouchée ; ces brins disparaissent quand elle est finie (et repoussent : réglages du ranch, joursRepousseHerbeCarte).")]
        [SerializeField, Min(0.1f)] float rayonBouchee = 0.5f;
        [Tooltip("Herbe de la carte : secondes pour brouter une bouchée.")]
        [SerializeField, Min(0.5f)] float secondesParBouchee = 8f;
        [Tooltip("Herbe de la carte : quand sa bouchée est finie et qu'il a encore faim, il marche jusqu'à la touffe la plus proche à moins de cette distance (m).")]
        [SerializeField, Min(0f)] float rayonRechercheHerbe = 8f;
        [Tooltip("Points de soif regagnés par seconde en buvant.")]
        [SerializeField, Min(0.1f)] float soifRegagneeParSeconde = 8f;
        [Tooltip("Foin pris à la mangeoire (unités de place) par point de faim regagné.")]
        [SerializeField, Min(0.01f)] float foinParPointDeFaim = 0.4f;
        [Tooltip("Eau prise au bac (litres) par point de soif regagné.")]
        [SerializeField, Min(0.01f)] float eauParPointDeSoif = 0.2f;

        [Header("Propreté (voir Salissure : ce sur quoi il marche le salit ; la brosse de son box la lui rend)")]
        [Tooltip("Au-dessous de cette propreté, sa santé remonte moins vite.")]
        [SerializeField, Range(0f, 100f)] float seuilSale = 30f;
        [Tooltip("Part du gain de santé qui reste quand il est sale (0,5 : la moitié).")]
        [SerializeField, Range(0f, 1f)] float santeSiSale = 0.5f;

        [Header("État (modifiable en Play pour tester)")]
        [SerializeField, Range(0f, 100f)] float soif = 100f;
        [SerializeField, Range(0f, 100f)] float faim = 100f;
        [SerializeField, Range(0f, 100f)] float sante = 100f;

        public override float Soif => soif;
        public override float Faim => faim;
        public override float Sante => sante;
        public float SeuilBienNourri => seuilBienNourri;
        // 0 (couvert de boue) à 100 (propre) : celle de sa Salissure (100 s'il n'en a pas).
        public float Proprete => salissure ? salissure.Proprete : 100f;
        public bool Propre => !salissure || salissure.Propre;
        public Salissure Salissure => salissure;
        Salissure salissure;
        // Lavé par le joueur (LavageCheval) : il reste en place.
        public bool EnSoin { get; set; }
        // La propreté compte dans sa qualité, comme les autres jauges.
        protected override float JaugesActuelles => (Soif + Faim + Sante + Proprete) / 4f;

        float BaisseFaimParMinute => 100f * 60f / secondesFaimPleineAVide;
        float BaisseSoifParMinute => 100f * 60f / secondesSoifPleineAVide;

        void EvoluerAvecLeTemps(float minutes)
        {
            soif = Mathf.Max(0f, soif - BaisseSoifParMinute * minutes);
            faim = Mathf.Max(0f, faim - BaisseFaimParMinute * minutes);
            float gain = SanteGagnee(minutes, seuilBienNourri, gainSanteParMinute, perteSante,
                secondesPerteUneJaugeVide, secondesPerteDeuxJaugesVides);
            // Sale, il récupère moins vite (les pertes, elles, ne changent pas).
            if (gain > 0f && Proprete < seuilSale) gain *= santeSiSale;
            sante = Mathf.Clamp(sante + gain, 0f, 100f);
            SuivreJauges(minutes);
        }

        // ───── Laissé dans son box : il va manger et boire tout seul ─────

        enum Soin { Repos, VersManger, Mange, VersBac, Boit, Flane, Broute, VersHerbe }
        Soin soin = Soin.Repos;
        // Il mange ou il boit à son râtelier ou son bac, ou il broute (le modèle animé baisse la tête).
        // (Au meuble : seulement une fois placé face à lui ; pendant qu'il se place, la tête reste haute.)
        public bool EnTrainDeManger => (soin == Soin.Mange || soin == Soin.Boit) && placeAuMeuble || soin == Soin.Broute;
        // Le banc : où il veut se placer au meuble (sa place, le côté du meuble, l'écart d'angle) à la dernière image.
        public string EtatPlace { get; private set; } = "";
        public bool EnTrainDeBrouter => soin == Soin.Broute;
        bool EnSoinDuBox => soin == Soin.VersManger || soin == Soin.Mange || soin == Soin.VersBac || soin == Soin.Boit;
        // Il mange vraiment : la tête baissée (animation « Manger » en cours, ChevalAnimation) ; sans modèle animé, à l'arrêt. Avant, pendant qu'il
        // s'arrête ou que la tête descend, rien n'est mangé ni bu.
        public bool MangeVraiment => animationModele ? animationModele.TeteBaissee : Mathf.Abs(vitesse) < 0.3f;
        ChevalAnimation animationModele;
        CouProcedural cou;
        float debutDuTrajet, prochainEssai;
        // Sa vie de box quand il n'a besoin de rien : le point où il flâne.
        Vector3 pointFlanerie;

        // Sans cavalier : dans un box, quand il a faim ou soif, il va à sa mangeoire ou à son bac, puis mange ou boit jusqu'à être
        // rassasié ; dehors (ou rien à faire), il reste où il est. Rend ce qu'il commande à son corps : avancer (au pas) et tourner.
        void SoinsAuBox(float dt, out bool avance, out float direction)
        {
            avance = false;
            direction = 0f;
            var box = BoxCheval.Contenant(transform.position);
            if (!box)
            {
                BrouterDehors(dt, ref avance, ref direction);
                return;
            }
            if (soin == Soin.Broute || soin == Soin.VersHerbe) soin = Soin.Repos;
            bool foin = box.Manger && box.Manger.Contenu.quantite >= 0.5f;
            bool eau = box.Bac && box.Bac.Eau > 0.5f;
            if (soin == Soin.Repos && Time.time >= prochainEssai)
            {
                if (soif < seuilSoif && eau) Commencer(Soin.VersBac);
                else if (faim < seuilFaim && foin) Commencer(Soin.VersManger);
                // Rien à faire : il tourne un peu dans son box, ou reste en place un moment.
                else if (Random.value < 0.5f)
                {
                    pointFlanerie = box.PointAuHasard(1f);
                    Commencer(Soin.Flane);
                }
                else prochainEssai = Time.time + Random.Range(5f, 12f);
            }
            // (Il ne se tourne plus vers le joueur qui s'approche, 2026-10-28, Benjamin : « il fait sa vie » ; seul son regard le suit, ChevalAnimation.)
            switch (soin)
            {
                case Soin.Flane:
                {
                    Vector3 ecart = pointFlanerie - transform.position;
                    ecart.y = 0f;
                    if (ecart.magnitude < 0.5f || Time.time - debutDuTrajet > 10f)
                    {
                        Finir();
                        prochainEssai = Time.time + Random.Range(4f, 10f);
                        break;
                    }
                    float angle = Vector3.SignedAngle(transform.forward, ecart, Vector3.up);
                    direction = Mathf.Clamp(angle / 40f, -1f, 1f);
                    avance = Mathf.Abs(angle) < 70f;
                    break;
                }
                case Soin.VersManger:
                    if (!foin) { Finir(); break; }
                    meubleVise = box.Manger.transform;
                    Rejoindre(box.PlaceManger, box.Manger.transform.position, Soin.Mange, ref avance, ref direction);
                    break;
                case Soin.VersBac:
                    if (!eau) { Finir(); break; }
                    meubleVise = box.Bac.transform;
                    Rejoindre(box.PlaceBac, box.Bac.transform.position, Soin.Boit, ref avance, ref direction);
                    break;
                case Soin.Mange:
                {
                    if (!foin || faim >= Rassasiee) { Finir(); break; }
                    meubleVise = box.Manger.transform;
                    // Face au râtelier, à la bonne distance (pas de travers : il se tournait vers un bout et mangeait le long du bord).
                    if (!AuMeuble(box.Manger, box, 0.03f, ref avance, ref direction, out var foinIci)) break;
                    Repas(foinIci);   // la bouche dans le foin (cou procédural)
                    if (!MangeVraiment || !BoucheAuRepas) break;
                    var nourriture = box.Manger.Contenu.nourriture;
                    float points = faimRegagneeParSeconde * dt;
                    float pris = box.Manger.Retirer(points * foinParPointDeFaim);
                    float gagnes = pris / foinParPointDeFaim;
                    faim = Mathf.Min(100f, faim + gagnes);
                    if (nourriture) NoterRepas(nourriture, gagnes / Mathf.Max(0.01f, nourriture.valeurNutritive), reglages ? reglages.NoteNourriture(nourriture) : 50f);
                    break;
                }
                case Soin.Boit:
                {
                    if (!eau || soif >= Rassasiee) { Finir(); break; }
                    meubleVise = box.Bac.transform;
                    if (!AuMeuble(box.Bac, box, 0.02f, ref avance, ref direction, out var eauIci)) break;
                    Repas(eauIci);   // la bouche dans l'eau (cou procédural)
                    if (!MangeVraiment || !BoucheAuRepas) break;
                    float points = soifRegagneeParSeconde * dt;
                    float prise = box.Bac.Retirer(points * eauParPointDeSoif);
                    soif = Mathf.Min(100f, soif + prise / eauParPointDeSoif);
                    box.Bac.Agiter(0.4f * dt);
                    break;
                }
            }
        }

        // Hors du box (2026-10-28, Benjamin : « qu'il puisse manger de l'herbe où il y en a », moins nourrissant que le foin) : quand il a faim, il
        // broute, plus lentement qu'au foin (`partHerbe`) :
        //  - dans un pâturage, sur place, tant qu'il en reste ; il use sa réserve comme un bœuf ;
        //  - sur le terrain de la carte, ce sont les brins qui nourrissent (HerbeTerrain) : il broute une bouchée devant lui (`rayonBouchee`,
        //    `secondesParBouchee`), qui disparaît une fois finie et repousse en un jour de jeu ; à moitié repoussée, elle nourrit moitié moins. Puis,
        //    s'il a encore faim, il marche jusqu'à la touffe la plus proche (`rayonRechercheHerbe`) ; sans herbe autour, il attend ;
        //  - sur un autre sol marqué herbe (SolSonore : un objet nommé « herbe »), sur place, sans usure.
        const float HerbeMinimum = 0.3f;
        // Une touffe à moins de cela (m) de sa bouche se broute sans bouger (il tend le cou).
        const float PorteeBouche = 0.45f;
        // Portée du cou devant lui : une touffe à moins de `AngleCou` degrés de son axe, entre `distanceBouche` − `ReculCou` et `distanceBouche` +
        // `PorteeBouche` de son centre, se broute sans bouger ; il ne marche vers une touffe qu'une fois tourné vers elle (moins de `AngleMarche`).
        // (Sa tête se baisse droit devant, à `distanceBouche` : la fenêtre reste étroite, sinon il broute à côté de sa bouche.)
        const float AngleCou = 15f, ReculCou = 0.4f, AngleMarche = 20f;

        bool APortee(float distance, float angle) =>
            Mathf.Abs(angle) < AngleCou && distance > distanceBouche - ReculCou && distance < distanceBouche + ReculCou;
        Vector3 pointHerbe, lieuBouchee;
        float tempsBouchee, partBouchee;
        enum SorteHerbe { Aucune, Paturage, Carte, Sol }

        Vector3 Bouche => transform.position + Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized * distanceBouche;

        void BrouterDehors(float dt, ref bool avance, ref float direction)
        {
            TenirCentreBalade();
            if (soin != Soin.Repos && soin != Soin.Broute && soin != Soin.VersHerbe && soin != Soin.Flane) soin = Soin.Repos;   // sorti du box en route vers sa mangeoire
            if (soin == Soin.Repos)
            {
                if (Time.time < prochainEssai) return;
                if (faim < seuilFaim) { CommencerBouchee(); return; }
                // Pas faim : il se balade dans son cercle, ou reste là encore un moment.
                if (Random.value < partBalade)
                {
                    pointFlanerie = PointDeBalade();
                    Commencer(Soin.Flane);
                }
                else prochainEssai = Time.time + Random.Range(pauseBalade.x, pauseBalade.y);
                return;
            }
            if (soin == Soin.Flane)
            {
                // Au pas, vers son point ; arrivé (ou bloqué au bout de 15 s), il s'arrête un moment.
                Vector3 ecart = pointFlanerie - transform.position;
                ecart.y = 0f;
                if (ecart.magnitude < 0.8f || Time.time - debutDuTrajet > 15f)
                {
                    soin = Soin.Repos;
                    prochainEssai = Time.time + Random.Range(pauseBalade.x, pauseBalade.y);
                    return;
                }
                float angle = Vector3.SignedAngle(transform.forward, ecart, Vector3.up);
                direction = Mathf.Abs(angle) < 5f ? 0f : Mathf.Clamp(angle / 40f, -1f, 1f);
                avance = Mathf.Abs(angle) < AngleMarche;
                return;
            }
            if (faim >= Rassasiee)
            {
                if (soin == Soin.Broute && SorteIci(out _) == SorteHerbe.Carte && tempsBouchee > 0.5f * secondesParBouchee) HerbeTerrain.Brouter(lieuBouchee, rayonBouchee);
                Finir();
                return;
            }
            if (soin == Soin.VersHerbe)
            {
                // Il se tourne d'abord vers la touffe (sur place), puis il y marche ; elle se broute dès qu'elle est devant lui, à portée de cou.
                // (Avant : il avançait en tournant et sa bouche passait à côté : il tournait autour sans fin, mesuré 900° en 20 s.)
                Vector3 vers = pointHerbe - transform.position;
                vers.y = 0f;
                float angle = Vector3.SignedAngle(transform.forward, vers, Vector3.up);
                if (APortee(vers.magnitude, angle))
                {
                    lieuBouchee = pointHerbe;
                    tempsBouchee = 0f;
                    partBouchee = HerbeTerrain.Herbe(lieuBouchee, rayonBouchee);
                    Commencer(Soin.Broute);
                    return;
                }
                if (Time.time - debutDuTrajet > 15f)
                {
                    Finir();
                    return;
                }
                direction = Mathf.Clamp(angle / 30f, -1f, 1f);
                // Tourné vers elle mais trop près (sous son poitrail) : il ne s'en approche pas plus (il passerait par-dessus et repartirait en rond).
                avance = Mathf.Abs(angle) < AngleMarche && vers.magnitude > distanceBouche - ReculCou;
                return;
            }
            // Il broute.
            var sorte = SorteIci(out var paturage);
            if (sorte == SorteHerbe.Aucune || (sorte == SorteHerbe.Paturage && paturage.Herbe < 1f))
            {
                CommencerBouchee();
                return;
            }
            // La bouche sur la touffe (cou procédural) : au sol, là où il broute.
            Repas(sorte == SorteHerbe.Carte ? lieuBouchee : new Vector3(Bouche.x, transform.position.y, Bouche.z));
            if (!MangeVraiment) return;   // il s'arrête, la tête descend : rien n'est mangé, la bouchée n'avance pas
            float gagnes = faimRegagneeParSeconde * partHerbe * partBouchee * dt;
            faim = Mathf.Min(100f, faim + gagnes);
            if (paturage) paturage.Brouter();
            var herbe = paturage ? paturage.NourritureHerbe : Paturage.Tous.Count > 0 ? Paturage.Tous[0].NourritureHerbe : null;
            if (herbe) NoterRepas(herbe, gagnes / Mathf.Max(0.01f, herbe.valeurNutritive), reglages ? reglages.NoteNourriture(herbe) : 50f);
            if (sorte != SorteHerbe.Carte) return;
            tempsBouchee += dt;
            if (tempsBouchee < secondesParBouchee) return;
            // La bouchée est finie : ces brins disparaissent ; la suivante (ici s'il en reste, sinon à côté).
            HerbeTerrain.Brouter(lieuBouchee, rayonBouchee);
            CommencerBouchee();
        }

        // Une nouvelle bouchée : ici s'il y a assez d'herbe, sinon en marchant vers la touffe la plus proche ; sinon il attend (nouvel essai dans 3 s).
        void CommencerBouchee()
        {
            tempsBouchee = 0f;
            lieuBouchee = Bouche;
            var sorte = SorteIci(out var paturage);
            partBouchee = sorte == SorteHerbe.Carte ? HerbeTerrain.Herbe(lieuBouchee, rayonBouchee)
                        : sorte == SorteHerbe.Paturage ? (paturage.Herbe >= 1f ? 1f : 0f)
                        : sorte == SorteHerbe.Sol ? 1f : 0f;
            if (partBouchee >= HerbeMinimum)
            {
                if (soin != Soin.Broute) Commencer(Soin.Broute);
                return;
            }
            // (Les touffes sous son ventre, qu'il ne peut pas atteindre sans reculer, ne comptent pas.)
            if (sorte == SorteHerbe.Carte && HerbeTerrain.ChercherHerbe(Bouche, rayonRechercheHerbe, rayonBouchee, HerbeMinimum, out pointHerbe,
                    transform.position, distanceBouche - ReculCou))
            {
                // La touffe est à portée de bouche (à côté de celle qu'il vient de finir) : il la broute sans bouger ; sinon il y va.
                // (Sans ça : arrivé, il remesurait juste devant sa bouche, là où c'était déjà mangé, et repartait vers la même touffe sans fin.)
                Vector3 ecart = pointHerbe - Bouche, vers = pointHerbe - transform.position;
                ecart.y = vers.y = 0f;
                if (ecart.magnitude < PorteeBouche || APortee(vers.magnitude, Vector3.SignedAngle(transform.forward, vers, Vector3.up)))
                {
                    lieuBouchee = pointHerbe;
                    partBouchee = HerbeTerrain.Herbe(lieuBouchee, rayonBouchee);
                    if (soin != Soin.Broute) Commencer(Soin.Broute);
                    return;
                }
                Commencer(Soin.VersHerbe);
                return;
            }
            soin = Soin.Repos;
            prochainEssai = Time.time + 3f;
        }

        // Ce qui se broute ici : un pâturage, les brins du terrain de la carte, un autre sol marqué herbe, ou rien (sol relu toutes les secondes au plus).
        float solLuA = -10f;
        SorteHerbe solIci;
        Collider[] lesSiens;
        readonly RaycastHit[] impactsSol = new RaycastHit[8];
        SorteHerbe SorteIci(out Paturage paturage)
        {
            paturage = Paturage.Contenant(transform.position);
            if (paturage) return SorteHerbe.Paturage;
            if (Time.time - solLuA < 1f) return solIci;
            solLuA = Time.time;
            lesSiens ??= GetComponentsInChildren<Collider>(true);
            int n = Physics.RaycastNonAlloc(transform.position + Vector3.up * 0.5f, Vector3.down, impactsSol, 2.5f, ~0, QueryTriggerInteraction.Ignore);
            Collider sol = null;
            Vector3 point = transform.position;
            float meilleur = float.MaxValue;
            for (int k = 0; k < n; k++)
            {
                var c = impactsSol[k].collider;
                if (System.Array.IndexOf(lesSiens, c) >= 0 || c is CharacterController || impactsSol[k].distance >= meilleur) continue;
                meilleur = impactsSol[k].distance;
                sol = c;
                point = impactsSol[k].point;
            }
            // Le terrain : ses brins décident (la couche peinte n'y est pour rien). Un autre sol : d'après SolSonore.
            solIci = !sol ? SorteHerbe.Aucune
                   : sol is TerrainCollider ? SorteHerbe.Carte
                   : SolSonore.Lire(sol, point) == TypeSol.Herbe ? SorteHerbe.Sol : SorteHerbe.Aucune;
            return solIci;
        }

        void Commencer(Soin nouveau)
        {
            soin = nouveau;
            debutDuTrajet = Time.time;
            placeAuMeuble = false;
        }

        // Le point où il mange ou boit à cette image (le foin, l'eau, la touffe) : CouProcedural y amène sa bouche. Posé dans Update, lu dans LateUpdate.
        Vector3 pointRepas;
        int imageRepas = -1;
        public bool PointRepas(out Vector3 point)
        {
            point = pointRepas;
            return imageRepas == Time.frameCount;
        }
        void Repas(Vector3 point)
        {
            pointRepas = point;
            imageRepas = Time.frameCount;
        }

        // Dans le meuble, devant sa bouche : le point de sa boîte le plus proche de la bouche, rentré de `rentre` vers son milieu (dans le foin, dans
        // l'eau, pas sur le bord), à `sousLeBord` sous son dessus.
        Vector3 PointDansMeuble(Component meuble, float rentre, float sousLeBord)
        {
            var b = BoiteDu(meuble);
            Vector3 p = b.ClosestPoint(new Vector3(Bouche.x, b.center.y, Bouche.z));
            Vector3 versMilieu = new Vector3(b.center.x - p.x, 0f, b.center.z - p.z);
            p += Vector3.ClampMagnitude(versMilieu, rentre);
            p.y = b.max.y - sousLeBord;
            return p;
        }

        // Le meuble du box vers lequel il va ou où il mange : il ne freine pas devant lui (DistanceLibre ; le contact physique l'arrête quand même).
        // Sans ça, il s'arrêtait à `margeObstacle` du râtelier, trop loin pour y mettre la tête.
        Transform meubleVise;
        readonly System.Collections.Generic.Dictionary<Component, Bounds> boitesMeubles = new System.Collections.Generic.Dictionary<Component, Bounds>();

        Bounds BoiteDu(Component meuble)
        {
            if (boitesMeubles.TryGetValue(meuble, out var b)) return b;
            b = new Bounds(meuble.transform.position, Vector3.zero);
            foreach (var r in meuble.GetComponentsInChildren<Renderer>()) if (!(r is ParticleSystemRenderer)) b.Encapsulate(r.bounds);
            return boitesMeubles[meuble] = b;
        }

        // Le point du meuble (sa boîte) le plus proche de sa bouche, à hauteur du sol.
        Vector3 PointDuMeuble(Component meuble)
        {
            Vector3 p = BoiteDu(meuble).ClosestPoint(Bouche + Vector3.up * BoiteDu(meuble).center.y);
            p.y = transform.position.y;
            return p;
        }

        // Sa bouche (tête baissée, `distanceBouche` devant lui) est-elle au meuble ? À moins de `PorteeMeuble` de sa boîte, en plan.
        const float PorteeMeuble = 0.6f;
        bool BoucheAuMeuble(Component meuble)
        {
            Vector3 ecart = PointDuMeuble(meuble) - Bouche;
            ecart.y = 0f;
            return ecart.magnitude < PorteeMeuble;
        }

        // Prêt à manger ou boire à ce meuble : tourné vers lui, à la bonne distance. Avec le cou procédural, la bonne distance dépend de la hauteur du
        // repas (CouProcedural.PorteePour : sa bouche y arrive sans tordre le cou) : trop près, il recule ; trop loin, il avance (Benjamin : « il peut
        // reculer et garder une bonne forme »). Sans lui : la bouche (distanceBouche devant) sur le meuble.
        // Le cheval se présente face au meuble, perpendiculairement (pas de travers le long de lui), du côté du box : à `PorteePour(h)` du repas,
        // il y va (droit en avant ou en arrière s'il est déjà en face), puis se met dans l'axe. Placé, il ne bouge plus tant qu'il ne s'en est pas
        // écarté de `ToleranceReplacer` (pas de va-et-vient). Rend le point de repas (fixe : le milieu du meuble, de son côté, rentré de 15 cm).
        const float TolerancePlace = 0.1f, ToleranceReplacer = 0.2f;
        bool placeAuMeuble;
        bool AuMeuble(Component meuble, BoxCheval box, float sousLeBord, ref bool avance, ref float direction, out Vector3 repas)
        {
            bool insiste = Time.time - debutDuTrajet < 25f;   // coincé : il n'insiste pas sans fin
            Vector3 n = CoteDuMeuble(meuble, box);
            repas = RepasDuMeuble(meuble, n, sousLeBord);
            if (!cou || !cou.Pret)
            {
                direction = VersLe(PointDuMeuble(meuble));
                if (Mathf.Abs(direction) > 0.2f) return false;
                if (BoucheAuMeuble(meuble)) return true;
                avance = insiste;
                return false;
            }
            Vector3 place = repas + n * cou.PorteePour(repas.y - transform.position.y);
            Vector3 versPlace = place - transform.position;
            versPlace.y = 0f;
            float angleFace = Vector3.SignedAngle(transform.forward, -n, Vector3.up);
            EtatPlace = $"place {place} (côté {n}, à {versPlace.magnitude:F2} m, angle {angleFace:F0}°), repas {repas}, cheval {transform.position}, placé {placeAuMeuble}";
            if (versPlace.magnitude > (placeAuMeuble ? ToleranceReplacer : TolerancePlace))
            {
                placeAuMeuble = false;
                if (!insiste) return false;
                Vector3 local = transform.InverseTransformDirection(versPlace);
                if (Mathf.Abs(angleFace) < 35f && versPlace.magnitude < 1.5f && Mathf.Abs(local.x) < 0.5f)
                {
                    // déjà en face, juste pas à la bonne distance : droit en avant ou en arrière, en gardant le cap
                    direction = Mathf.Clamp(angleFace / 30f, -1f, 1f);
                    if (local.z < 0f) reculeSoin = true;
                    else avance = true;
                }
                else
                {
                    float angle = Vector3.SignedAngle(transform.forward, versPlace, Vector3.up);
                    direction = Mathf.Clamp(angle / 30f, -1f, 1f);
                    avance = Mathf.Abs(angle) < 20f;
                }
                return false;
            }
            placeAuMeuble = true;
            direction = Mathf.Abs(angleFace) < 6f ? 0f : Mathf.Clamp(angleFace / 30f, -1f, 1f);
            return Mathf.Abs(angleFace) < 10f;
        }

        // Le côté du meuble où se tient le cheval : celui de ses quatre axes (horizontaux) qui va le plus vers le milieu du box.
        Vector3 CoteDuMeuble(Component meuble, BoxCheval box)
        {
            var t = meuble.transform;
            Vector3 versBox = box.transform.position - BoiteDu(meuble).center;
            versBox.y = 0f;
            Vector3 meilleur = Vector3.forward;
            float plus = float.MinValue;
            foreach (var axe in new[] { t.forward, -t.forward, t.right, -t.right })
            {
                Vector3 a = Vector3.ProjectOnPlane(axe, Vector3.up).normalized;
                float d = Vector3.Dot(a, versBox);
                if (d > plus) { plus = d; meilleur = a; }
            }
            return meilleur;
        }

        // Le repas : DANS ce qui se mange (le foin qu'on voit, la surface de l'eau : `ZoneRepas` du râtelier ou du bac), sur sa ligne du milieu, en face
        // du cheval le long du meuble (à 15 cm au moins des bouts), un peu sous son dessus. Il n'a qu'à régler sa distance (droit en avant ou en
        // arrière). (Avant : 15 cm dans la boîte de TOUT le meuble, rambardes et pieds compris : il mangeait sur la rambarde, Benjamin, 2026-10-28.)
        Vector3 RepasDuMeuble(Component meuble, Vector3 n, float sousLeDessus)
        {
            var b = ZoneRepasDe(meuble);
            Vector3 le = Vector3.Cross(Vector3.up, n);
            float longueur = Mathf.Abs(le.x) * b.extents.x + Mathf.Abs(le.z) * b.extents.z;
            float enFace = Mathf.Clamp(Vector3.Dot(transform.position - b.center, le), -Mathf.Max(0f, longueur - 0.15f), Mathf.Max(0f, longueur - 0.15f));
            Vector3 p = b.center + le * enFace;
            p.y = b.max.y - sousLeDessus;
            return p;
        }

        // Ce qui se mange dans ce meuble (le foin du râtelier, l'eau du bac) ; un autre meuble : sa boîte entière.
        public Bounds ZoneRepasDe(Component meuble) =>
            meuble is Ratelier r ? r.ZoneRepas : meuble is Abreuvoir a ? a.ZoneRepas : BoiteDu(meuble);

        // Le bout du museau est vraiment au repas (le cou procédural y est arrivé, à 12 cm près) ; sans cou procédural : oui.
        bool BoucheAuRepas => !cou || !cou.Pret || cou.EcartRestant < 0.12f;

        // Il recule (demandé par AuMeuble cette image) : comme [S] tenu, à l'arrêt.
        bool reculeSoin;

        // Fini (ou impossible) : il se repose un moment avant de réessayer.
        void Finir()
        {
            soin = Soin.Repos;
            prochainEssai = Time.time + 8f;
        }

        // Marche jusqu'à sa place (au pas, en tournant d'abord s'il lui tourne le dos) ; arrivé, il passe à « arrive ».
        float bloqueDevantSaPlace;
        void Rejoindre(Vector3 place, Vector3 meuble, Soin arrive, ref bool avance, ref float direction)
        {
            Vector3 ecart = place - transform.position;
            ecart.y = 0f;
            // Coincé trop longtemps (une autre bête, un obstacle) : il renonce et réessaiera plus tard.
            if (Time.time - debutDuTrajet > 15f)
            {
                Finir();
                return;
            }
            float angle = Vector3.SignedAngle(transform.forward, ecart, Vector3.up);
            // Arrêté par le meuble (il garde `margeObstacle` devant son nez), face à sa place et tout près : il est arrivé. Sans ça, la place du
            // râtelier du box, trop près du râtelier, n'était jamais atteinte : il s'arrêtait à 0,53 m et renonçait (2026-10-28, banc ChevalBoxMange).
            if (Mathf.Abs(vitesse) < 0.05f && Mathf.Abs(angle) < 20f && ecart.magnitude < 1f) bloqueDevantSaPlace += Time.deltaTime;
            else bloqueDevantSaPlace = 0f;
            if (ecart.magnitude < 0.4f || bloqueDevantSaPlace > 0.3f)
            {
                bloqueDevantSaPlace = 0f;
                soin = arrive;
                return;
            }
            direction = Mathf.Clamp(angle / 40f, -1f, 1f);
            avance = Mathf.Abs(angle) < 70f;
        }

        // Pour se tourner vers un point : -1 à 1 (0 : face à lui, à quelques degrés près).
        float VersLe(Vector3 point)
        {
            Vector3 ecart = point - transform.position;
            ecart.y = 0f;
            if (ecart.sqrMagnitude < 0.01f) return 0f;
            float angle = Vector3.SignedAngle(transform.forward, ecart, Vector3.up);
            return Mathf.Abs(angle) < 8f ? 0f : Mathf.Clamp(angle / 40f, -1f, 1f);
        }

        // ───── Mener le cheval ─────

        void Update()
        {
            float dt = Time.deltaTime;
            debogage.Appliquer(this);
            // Sauvage : c'est BeteSauvage qui le mène ; la main du joueur peut quand même le caresser, quand il se laisse approcher.
            if (Sauvage && EnCaresse) SuivreCaresse();
            if (Sauvage) SuivreRale();
            if (dt <= 0f || Sauvage || EnChute) return;
            if (chutePrevue)
            {
                chutePrevue = false;
                Chuter();
                return;
            }
            // Il a faim, soif, et sa santé suit (lentement).
            EvoluerAvecLeTemps(Temps.MinutesEcoulees);
            // (2026-12-02) dans la remorque : il ne bouge plus (ChevalRemorque)
            if (Remorque) return;
            if (desensibilisation.EnCours) desensibilisation.Suivre(this, dt);
            if (seanceCorde.EnCours) seanceCorde.Suivre(dt);
            if (seanceTroupeau.EnCours) seanceTroupeau.Suivre(dt);
            var clavier = Keyboard.current;
            bool commande = EnSelle && clavier != null;
            bool avance = commande && clavier.wKey.isPressed;
            bool retient = commande && clavier.sKey.isPressed && !avance;
            float direction = 0f;
            // Personne en selle : dans son box, il va manger et boire (au pas).
            // (Pas pendant qu'on le brosse : il reste en place.)
            if (!cavalier && transition >= 1f && !EnSoin)
            {
                if (Pilote)
                {
                    avance = PiloteAvance;
                    direction = PiloteDirection;
                    if (PiloteRecule && !avance) retient = true;
                    // Redemandé à chaque image par qui le pilote (sinon il reculerait encore une fois l'ordre passé).
                    PiloteRecule = false;
                }
                else if (Time.time < caresseJusque)
                {
                    avance = false;
                    direction = 0f;
                    Detente = 1f;
                    SuivreCaresse();
                }
                else
                {
                    if (caresseJusque > 0f)
                    {
                        caresseJusque = 0f;
                        Detente = 0f;
                    }
                    reculeSoin = false;
                    SoinsAuBox(dt, out avance, out direction);
                    if (reculeSoin) retient = true;
                }
                trot = false;
            }
            else soin = Soin.Repos;
            if (commande)
            {
                if (clavier.dKey.isPressed) direction += 1f;
                if (clavier.aKey.isPressed) direction -= 1f;
                // [Z] deux fois vite : le trot, gardé tant que [Z] reste tenu ; un appui simple : le pas.
                if (clavier.wKey.wasPressedThisFrame)
                {
                    trot = Time.time - dernierAppuiAvant <= delaiDoubleAppui;
                    dernierAppuiAvant = Time.time;
                }
                if (Application.isEditor && clavier[peur.toucheEssai].wasPressedThisFrame) peur.Essayer(this);
            }
            // [Maj] tenu en avançant : il part au galop après son temps de réaction (et s'élance) ; lâché, il revient à
            // l'allure d'avant (le pas, ou le trot s'il avait été demandé).
            // (Vidé, il ne part pas : ni galop, ni élan.)
            if (commande && avance && clavier[toucheGalop].isPressed && !(stats && stats.EpuiseGalop))
            {
                if (!galop && momentDemande < 0f) momentDemande = Time.time;
                if (!galop && Time.time >= momentDemande + delaiReaction)
                {
                    galop = true;
                    momentDemande = -1f;
                    elan = 1f;
                }
            }
            else
            {
                galop = false;
                momentDemande = -1f;
            }
            elan = Mathf.Max(0f, elan - dt / dureeElan);

            // La vitesse voulue : l'allure tenue, rien (il s'arrête sur son élan), ou la marche arrière une fois arrêté.
            int allure = Pilote && !cavalier ? Mathf.Clamp(PiloteAllure, 0, allures.Length - 1) : galop ? allures.Length - 1 : trot ? Trot : Pas;
            // Le rodéo : il galope dans tous les sens, [Z] et [S] servent à se pencher (RodeoCheval). Devant un obstacle, il tourne d'avance et le freinage automatique
            // joue (plus de « fonce », plus bas) : il ne percute rien, le cavalier ne tombe que par ses erreurs.
            if (rodeo.EnCours)
            {
                SuivreRodeo();
                avance = rodeo.EnCours;
                retient = false;
                allure = allures.Length - 1;
                galop = rodeo.EnCours;
                direction = rodeo.Direction;
                if (DistanceLibre(1f, Mathf.Abs(vitesse)) < 5f) direction = direction < 0f ? -1f : 1f;
                // Pendant un coup, il casse son élan : il ne peut pas galoper cabré, et le joueur doit lire sa bascule.
                else if (rodeo.EnCoup) direction = 0f;
                if (rodeo.EnCoup) vitesse = Mathf.MoveTowards(vitesse, Mathf.Min(vitesse, rodeo.vitesseEnCoup), 14f * dt);
            }
            SuivreRale();
            // Son endurance vidée, il ne tient plus le galop (puis le trot) : il ralentit seul.
            if (stats) allure = stats.Limiter(allure, Trot, allures.Length - 1);
            // Le sprint : du moment où il touche la ligne jusqu'au vert, le joueur n'a plus les commandes : il s'arrête et se met seul dans le sens de la piste.
            if (sprint.Actif && EnSelle) sprint.Suivre(this, dt);
            if (sprint.AuDepart)
            {
                avance = retient = galop = trot = false;
                momentDemande = -1f;
                direction = sprint.Alignement(transform.forward);
            }
            // Le temps d'un écart ou d'une frayeur, il n'écoute plus (PeurCheval).
            if (peur.Active)
            {
                trot = galop = false;
                momentDemande = -1f;
                peur.Suivre(this, cavalier ? cavalier.Joueur : null, dt, ref avance, ref retient, ref direction, ref allure);
                if (stats) allure = stats.Limiter(allure, Trot, allures.Length - 1);
                galop = avance && allure >= allures.Length - 1;
            }
            // Il se cabre en séance : le joueur le calme au clic gauche (SeanceDesensibilisation).
            if (desensibilisation.Retenu)
            {
                avance = retient = trot = galop = false;
                momentDemande = -1f;
                direction = 0f;
            }
            float cible = avance ? VitesseDe(Mathf.Min(allure, allures.Length - 1)) : retient && vitesse <= 0.05f ? -vitesseRecul : 0f;
            // La peur donne des ailes : ses stats au plus bas (×0,7) ne le ralentissent pas, sinon son trot à 2,8 m/s jouerait le clip du pas (mesuré, Docs/Peur.md).
            if (peur.Active && avance) cible = Mathf.Max(cible, VitesseAllure(allure));
            bool freine = sprint.AuDepart || retient && vitesse > 0.05f;
            SuivreGlisse(retient);
            // Devant un obstacle, il ne va pas plus vite que ce qui lui permet de s'arrêter avant.
            float sens = Mathf.Abs(cible) > 0.01f ? Mathf.Sign(cible) : Mathf.Sign(vitesse);
            // À l'arrêt et sans rien demander (cible et vitesse nulles), le résultat n'a aucun effet (permise ≥ 0 : ni la cible ni la vitesse ne la dépassent) :
            // on saute le BoxCast. La valeur de repli est la portée maximale de DistanceLibre pour v = 0.
            float libre = cible != 0f || vitesse != 0f ? DistanceLibre(sens, Mathf.Max(Mathf.Abs(vitesse), Mathf.Abs(cible))) : margeObstacle + 2f;
            float permise = Mathf.Sqrt(2f * freinage * Mathf.Max(0f, libre - margeObstacle));
            // Au galop, en selle, il fonce : plus de freinage automatique (il percute, voir Chuter). Au pas et au trot, il freine toujours.
            // (Pas pendant un écart : une peur ne doit pas l'envoyer dans une clôture, c'est le joueur qui fonce, pas lui.)
            bool fonce = chuteActive && EnSelle && vitesse >= vitesseChute && !rodeo.EnCours && !peur.Active && !rampeDevant;
            if (!fonce && Mathf.Abs(cible) > permise) cible = Mathf.Sign(cible) * permise;
            if (!fonce && Mathf.Abs(vitesse) > permise) freine = true;

            bool accelere = Mathf.Abs(cible) > Mathf.Abs(vitesse) && (Mathf.Abs(vitesse) < 0.05f || Mathf.Sign(cible) == Mathf.Sign(vitesse));
            float taux = accelere ? acceleration : freine ? (Glisse ? Mathf.Lerp(freinageGlisseNovice, freinageGlisse, QualiteGlisse) : freinage) : ralentissement;
            // Il arrive en douceur à la vitesse voulue (pas d'à-coup en fin d'accélération).
            if (accelere) taux *= Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(Mathf.Abs(cible - vitesse) / 1.5f)) * (1f + pousseeElan * Elan) * (peur.Active ? peur.accelerationFuite : 1f);
            vitesse = Mathf.MoveTowards(vitesse, cible, taux * dt);
            if (peur.Pile || desensibilisation.Retenu) vitesse = Mathf.MoveTowards(vitesse, 0f, peur.freinageFrayeur * dt);
            // La course ne vide pas son endurance : à ses stats les plus basses, il ne tiendrait pas le galop demandé.
            if (stats && !sprint.EnCourse) stats.Suivre(dt, vitesse, VitesseDe(Pas), VitesseDe(Trot), VitesseDe(allures.Length - 1));
            // La force de la glisse (caméra du cavalier, son de RetourGlisse) : sa vitesse rapportée à celle du début, adoucie.
            float cibleGlisse = Glisse ? Mathf.Clamp01(vitesse / Mathf.Max(0.1f, vitesseDebutGlisse)) : 0f;
            forceGlisse = Mathf.MoveTowards(forceGlisse, cibleGlisse, dt * 6f);
            coupGlisse = Mathf.MoveTowards(coupGlisse, Glisse ? 1f : 0f, dt / (Glisse ? Mathf.Lerp(attaqueGlisseMaladroite, AttaqueCoupGlisse, QualiteGlisse) : dureeRetourGlisse));

            Tourner(direction, dt);
            Sauter(commande && !sprint.EnCourse && !sprint.AuDepart && !peur.Active && !desensibilisation.Retenu && clavier[toucheSaut].wasPressedThisFrame);
            Bouger(dt);
        }

        // Freiné au galop, il glisse jusqu'à l'arrêt ; il le dit à la fin (arrêté, ou [S] relâché avant). Il ne refuse jamais (règle retirée le 2026-10-28 :
        // monter dépend du débourrage, pas des compétences) ; sa glisse suit son niveau d'arrêt glissé (QualiteGlisse).
        void SuivreGlisse(bool retient)
        {
            if (!Glisse)
            {
                if (!retient || !AuSol || vitesse < partGalopGlisse * VitesseDe(allures.Length - 1)) return;
                var education = GetComponent<EducationCheval>();
                QualiteGlisse = education ? education.Qualite(CompetenceCompetition.ArretGlisse) : 0f;
                Glisse = true;
                vitesseDebutGlisse = vitesse;
                positionDebutGlisse = transform.position;
                directionDebutGlisse = transform.forward;
                return;
            }
            bool arrete = vitesse < vitesseFinGlisse;
            if (retient && AuSol && !arrete)
            {
                // Mal éduqué, il dévie : le cavalier le sent partir de travers.
                float bruit = (Mathf.PerlinNoise(Time.time * 2.5f, 0.37f) - 0.5f) * 2f;
                transform.Rotate(0f, bruit * deviationGlisseMaladroite * (1f - QualiteGlisse) * Time.deltaTime, 0f);
                return;
            }
            Glisse = false;
            GlisseTerminee?.Invoke(new ResultatGlisse
            {
                cheval = this, vitesseDepart = vitesseDebutGlisse, depart = positionDebutGlisse, directionDepart = directionDebutGlisse,
                arrivee = transform.position, jusquAuBout = arrete,
                coupure = !retient ? "[S] relâché ou [Z] pressé" : "quitté le sol", vitesseFin = vitesse,
            });
        }

        void Tourner(float direction, float dt)
        {
            tourner = Mathf.SmoothDamp(tourner, direction, ref changementVirage, douceurVirage);
            float lacet = tourner * VirageA(Mathf.Abs(vitesse)) * dt;
            transform.Rotate(0f, lacet, 0f);
            vitesseLacet = lacet / dt;
        }

        // Degrés par seconde pour tourner à cette vitesse : entre ceux des deux allures qui l'encadrent.
        float VirageA(float v) => sprint.EnCourse ? Mathf.Max(VirageAllures(v), sprint.VirageMini(v)) : VirageAllures(v);

        float VirageAllures(float v)
        {
            if (v <= allures[0].vitesse) return Mathf.Lerp(virageArret, allures[0].virage, v / Mathf.Max(0.01f, allures[0].vitesse));
            for (int i = 1; i < allures.Length; i++)
                if (v <= allures[i].vitesse)
                    return Mathf.Lerp(allures[i - 1].virage, allures[i].virage, Mathf.InverseLerp(allures[i - 1].vitesse, allures[i].vitesse, v));
            return allures[allures.Length - 1].virage;
        }

        // Au sol et assez vite : il s'élève, plus haut au galop qu'au trot.
        // Un choc de face contre quelque chose de fixe (pas le sol, pas la barre d'un obstacle, pas le cavalier, pas un objet qu'on pousse).
        bool ChocAssezFrontal(ControllerColliderHit impact)
        {
            if (Mathf.Abs(impact.normal.y) > 0.4f || Vector3.Dot(transform.forward, -impact.normal) < 0.5f) return false;
            var autre = impact.collider;
            if (autre.isTrigger || autre.transform.IsChildOf(transform)) return false;
            if (cavalier && autre.transform.IsChildOf(cavalier.Joueur.transform)) return false;
            var obstacle = autre.GetComponentInParent<ObstacleSaut>();
            if (obstacle && obstacle.EstBarre(autre)) return false;
            var corpsRigide = autre.attachedRigidbody;
            return !corpsRigide || corpsRigide.isKinematic;
        }

        // Il percute : il perd de la santé selon sa vitesse, le cavalier est projeté et le cheval s'effondre (ChuteCheval : ragdoll), puis ils se relèvent.
        void Chuter()
        {
            var chute = GetComponent<ChuteCheval>();
            if (!chute || !cavalier) return;
            float v = vitesse;
            // `santePerdueChute` est en points de vie : un cheval à plus de vie (StatsCheval.VieMax) en perd une plus petite part de sa santé.
            float pourcentParPoint = stats ? 100f / stats.VieMax : 1f;
            sante = Mathf.Max(0f, sante - santePerdueChute * pourcentParPoint * Mathf.Clamp01(v / Mathf.Max(0.1f, VitesseDe(allures.Length - 1))));
            var pilote = cavalier;
            var vitesseMonde = transform.forward * v;
            EnChute = true;
            vitesse = 0f;
            vitesseVerticale = 0f;
            trot = galop = false;
            momentDemande = -1f;
            elan = 0f;
            corps.enabled = false;
            var joueur = pilote.Joueur;
            joueur.TangagePorte = joueur.RoulisPorte = joueur.ChampPorte = 0f;
            joueur.DecalagePorte = Vector3.zero;
            IgnorerCavalier(false);
            pilote.Monture = null;
            cavalier = null;
            descend = false;
            transition = 1f;
            chute.Lancer(pilote, vitesseMonde, chutePoint, chuteNormale);
        }

        // Appelé par ChuteCheval quand il est de nouveau debout : le corps (CharacterController) reprend, au sol.
        public void FinDeChute()
        {
            corps.enabled = true;
            vitesse = 0f;
            vitesseVerticale = 0f;
            lacetPrecedent = transform.eulerAngles.y;
            PoserAuSol();
            EnChute = false;
        }

        public Vector3 DepartDuSaut => departDuSaut;

        // Le saut : tout cheval saute (Benjamin, 2026-11-04) ; sans la compétence, au plus bas : en retard, peu haut, et il se reçoit lourdement ; acquise, juste et haut.
        void Sauter(bool demande)
        {
            if (demande && AuSol && vitesse >= vitesseMinSaut && sautDemandeA < 0f) sautDemandeA = Time.time + Random.Range(0f, retardSautMaladroit) * (1f - QualiteSaut);
            if (sautDemandeA < 0f || Time.time < sautDemandeA) return;
            sautDemandeA = -1f;
            if (!AuSol || vitesse < vitesseMinSaut) return;
            float elan = Mathf.InverseLerp(vitesseMinSaut, allures[allures.Length - 1].vitesse, vitesse);
            vitesseAuSaut = vitesse;
            vitesseVerticale = Mathf.Sqrt(2f * -gravite * HauteurSautNiveau * Mathf.Lerp(0.75f, 1f, elan));
            elanVertical = vitesseVerticale;
            AuSol = false;
            sautEnCours = true;
            barreToucheeAuSaut = false;
            departDuSaut = transform.position;
            hauteurMaxSaut = transform.position.y;
            // L'obstacle visé : celui dont la barre est devant lui, à moins de 5 m. Le saut est jugé quand son corps passe la ligne de la barre, en l'air
            // ou retombé trop tôt (s'il l'accroche entre-temps, elle tombe : raté).
            obstacleVise = null;
            foreach (var obstacle in ObstacleSaut.Tous)
                if (obstacle && obstacle.EstFranchiPar(transform.position, transform.position + transform.forward * 5f)) { obstacleVise = obstacle; break; }
            // Le saut se juge à sa hauteur, pas au contact : le corps physique ne doit pas se poser sur la barre (voir JugerLeSaut).
            if (obstacleVise) IgnorerBarre(obstacleVise);
        }

        ObstacleSaut obstacleVise;

        // Le milieu du corps passe la ligne de la barre visée : le saut se juge là, à la hauteur où il passe (Benjamin, 2026-11-04 : « le niveau de progression doit être égal à
        // la hauteur » : au contact, il frôlait la barre et tombait dessus même en sautant assez haut). Trop bas, ou déjà retombé : la barre tombe. Le résultat attend que
        // tout le cheval soit passé.
        void JugerLeSaut()
        {
            if (!obstacleVise || !obstacleVise.EstFranchiPar(departDuSaut, transform.position)) return;
            obstaclePasse = obstacleVise;
            obstacleVise = null;
            hauteurAuPassage = sautEnCours ? transform.position.y - departDuSaut.y : -1f;
            if (hauteurAuPassage < obstaclePasse.HauteurActuelle)
            {
                barreToucheeAuSaut = true;
                RendreBarre();
                obstaclePasse.Renverser(corps, transform.forward * vitesse + Vector3.up * Mathf.Max(0f, vitesseVerticale));
            }
            finJugement = Time.time + 2f * demiLongueur / Mathf.Max(2f, Mathf.Abs(vitesse)) + 0.25f;
        }

        // La barre du saut en cours : le corps physique passe à travers, le temps du saut.
        Collider barreIgnoree;

        void IgnorerBarre(ObstacleSaut obstacle)
        {
            RendreBarre();
            barreIgnoree = obstacle.ColliderBarre;
            if (barreIgnoree) Physics.IgnoreCollision(corps, barreIgnoree, true);
        }

        void RendreBarre()
        {
            if (barreIgnoree) Physics.IgnoreCollision(corps, barreIgnoree, false);
            barreIgnoree = null;
        }

        // Tout le cheval est passé : la barre est en place, ou non.
        void FinirLeJugement()
        {
            if (Time.time < finJugement) return;
            var juge = obstaclePasse;
            obstaclePasse = null;
            RendreBarre();
            bool sansToucher = !(barreToucheeAuSaut || juge.Tombee);
            if (sansToucher) ObstaclesFranchis++;
            else BarresTombees++;
            // Le journal de chaque saut, dans la console : ce qui a décidé du résultat.
            Debug.Log($"Ranch : saut : {(sansToucher ? "franchi" : "barre touchée")}, barre à {juge.HauteurActuelle:0.00} m ; {(hauteurAuPassage < 0f ? "déjà retombé en arrivant à la barre" : $"il est monté de {hauteurAuPassage:0.00} m")}, parti à {vitesseAuSaut:0.0} m/s, endurance {(stats ? stats.EndurancePourcent : 100f):0} %.", this);
            Education.JugerSaut(juge, sansToucher);
        }

        ObstacleSaut obstaclePasse;
        float finJugement, hauteurAuPassage;

        float sautDemandeA = -1f, vitesseAuSaut;
        bool sautEnCours, barreToucheeAuSaut;
        Vector3 departDuSaut;
        // Pour le banc : la hauteur du dernier saut (m) et ce qu'il a donné.
        public float HauteurDernierSaut { get; private set; }
        public int ObstaclesFranchis { get; private set; }
        public int BarresTombees { get; private set; }
        float hauteurMaxSaut;

        // Retombé : une réception lourde.
        void Recevoir()
        {
            sautEnCours = false;
            HauteurDernierSaut = hauteurMaxSaut - departDuSaut.y;
            // Retombé avant la barre : il la prend de face, s'il continue.
            if (obstacleVise) RendreBarre();
            hauteurMaxSaut = float.MinValue;
            vitesse *= Mathf.Lerp(receptionMaladroite, 1f, QualiteSaut);
            reception = 1f;
        }

        EducationCheval education;
        // Son éducation (compétences de compétition) : posée au besoin.
        public EducationCheval Education
        {
            get
            {
                if (!education) education = GetComponent<EducationCheval>();
                if (!education) education = gameObject.AddComponent<EducationCheval>();
                return education;
            }
        }

        void Bouger(float dt)
        {
            if (AuSol && vitesseVerticale < 0f) vitesseVerticale = -2f;
            vitesseVerticale += gravite * dt;
            Vector3 avant = transform.position;
            // (2026-12-19) jamais un pas de plus vers la rampe d'une remorque
            if (vitesse != 0f && rampeDevant && DistanceRampe(Mathf.Sign(vitesse), 0.5f) <= Mathf.Abs(vitesse) * dt) vitesse = 0f;
            // (2026-12-20) la bête au bout de la corde ne vient plus : la corde le retient
            if (cavalier) vitesse = cavalier.Joueur.Corde.RetenirCheval(cavalier, transform.position, transform.forward, vitesse, dt);
            var contacts = corps.Move((transform.forward * vitesse + Vector3.up * vitesseVerticale + peur.Bond) * dt);
            AuSol = corps.isGrounded;
            if (!AuSol) Sol = null;
            if (sautEnCours)
            {
                hauteurMaxSaut = Mathf.Max(hauteurMaxSaut, transform.position.y);
                if (AuSol && vitesseVerticale <= 0f) Recevoir();
            }
            if (obstaclePasse) FinirLeJugement();
            if (obstacleVise)
            {
                JugerLeSaut();
                // Il s'est arrêté ou détourné loin de l'obstacle : plus rien à juger.
                if (obstacleVise && Vector3.Distance(transform.position, departDuSaut) > 8f)
                {
                    obstacleVise = null;
                    RendreBarre();
                }
            }
            // Bloqué contre quelque chose sur le côté (une clôture prise de biais, une bête) : il perd sa vitesse.
            if ((contacts & CollisionFlags.Sides) != 0)
            {
                float faite = Vector3.Dot(transform.position - avant, transform.forward) / dt;
                if (Mathf.Abs(faite) < Mathf.Abs(vitesse)) vitesse = Mathf.MoveTowards(vitesse, faite, freinage * 2f * dt);
            }
        }

        // La distance libre (m) devant le poitrail (sens 1) ou derrière la croupe (sens -1), jusqu'à ce qui
        // l'arrêterait : un mur, une clôture, une bête. Pas le sol (une pente se monte), ni la barre d'un obstacle.
        float DistanceLibre(float sens, float v)
        {
            float portee = v * v / (2f * freinage) + margeObstacle + 2f;
            Vector3 direction = transform.forward * sens;
            Vector3 depart = transform.position + Vector3.up * hauteurCorps + direction * (demiLongueur - 0.05f);
            var demi = new Vector3(demiSection.x, demiSection.y, 0.05f);
            int nombre = Physics.BoxCastNonAlloc(depart, demi, direction, impacts, transform.rotation, portee, ~0, QueryTriggerInteraction.Ignore);
            float libre = portee;
            for (int i = 0; i < nombre; i++)
            {
                var impact = impacts[i];
                if (impact.collider.transform.IsChildOf(transform) || impact.normal.y > 0.5f) continue;
                if (meubleVise && EnSoinDuBox && impact.collider.transform.IsChildOf(meubleVise)) continue;
                if (cavalier && impact.collider.transform.IsChildOf(cavalier.Joueur.transform)) continue;
                // La barre d'un obstacle : il la prend (au cavalier de sauter).
                var obstacle = impact.collider.GetComponentInParent<ObstacleSaut>();
                bool barre = obstacle && obstacle.EstBarre(impact.collider);
                if (barre) continue;
                if (impact.distance < libre) libre = impact.distance;
            }
            float rampe = DistanceRampe(sens, portee);
            rampeDevant = rampe < portee;
            // (il s'arrête à `margeObstacle` d'un mur ; la rampe a déjà sa marge)
            return Mathf.Min(libre, rampe + (rampeDevant ? margeObstacle : 0f));
        }

        // Ce qui l'arrête devant lui est la barre d'un obstacle qu'il ne peut pas sauter (DistanceLibre).

        // Le dernier collider touché et son obstacle (OnControllerColliderHit).
        Collider contactObstacle;
        ObstacleSaut contactObstacleSaut;
        float contactObstacleJusque;

        void OnControllerColliderHit(ControllerColliderHit impact)
        {
            if (impact.normal.y > 0.5f) Sol = impact.collider;
            if (chuteActive && !EnChute && !chutePrevue && EnSelle && vitesse >= vitesseChute && ChocAssezFrontal(impact))
            {
                chutePrevue = true;
                chutePoint = impact.point;
                chuteNormale = impact.normal;
            }
            // La barre d'un obstacle prise au lieu d'être sautée : elle tombe.
            // (Le sol touché à chaque image : l'obstacle de ce collider est retenu, et rechargé s'il change ou au bout d'une seconde.)
            if (impact.collider != contactObstacle || Time.time >= contactObstacleJusque)
            {
                contactObstacle = impact.collider;
                contactObstacleSaut = impact.collider.GetComponentInParent<ObstacleSaut>();
                contactObstacleJusque = Time.time + 1f;
            }
            var obstacle = contactObstacleSaut;
            if (obstacle && obstacle.EstBarre(impact.collider))
            {
                if (!obstacle.Tombee && (obstacle == obstacleVise || obstacle == obstaclePasse)) barreToucheeAuSaut = true;
                obstacle.Renverser(corps, transform.forward * vitesse + Vector3.up * Mathf.Max(0f, vitesseVerticale));
            }
        }

        // ───── Le cavalier ─────

        // Le modèle bouge d'abord (AnimationCheval), puis le cavalier est posé en selle, là où sont ses yeux.
        void LateUpdate()
        {
            if (EnChute) return;
            if (animationCheval) animationCheval.Animer(Time.deltaTime);
            Corde.Dessiner(this);
            if (!cavalier) return;
            var joueur = cavalier.Joueur;
            float lacet = Mathf.DeltaAngle(lacetPrecedent, transform.eulerAngles.y);
            lacetPrecedent = transform.eulerAngles.y;
            Vector3 enSelle = yeuxCavalier.position - Vector3.up * joueur.HauteurYeux;

            if (transition < 1f)
            {
                // Monter ou descendre : un petit arc, et en montant, le regard prend le cap du cheval.
                transition = Mathf.Min(1f, transition + Time.deltaTime / dureeMontee);
                float t = transition * transition * (3f - 2f * transition);
                Vector3 arrivee = descend ? arriveeTransition : enSelle;
                joueur.transform.position = Vector3.Lerp(departTransition, arrivee, t) + Vector3.up * (Mathf.Sin(transition * Mathf.PI) * 0.3f);
                if (!descend) joueur.transform.rotation = Quaternion.Slerp(rotationDepart, Quaternion.Euler(0f, transform.eulerAngles.y, 0f), t);
                if (descend && transition >= 1f)
                {
                    FinirDescente();
                    return;
                }
            }
            else
            {
                // Il tourne avec son cheval (et regarde toujours librement autour de lui).
                joueur.transform.position = enSelle;
                joueur.transform.Rotate(0f, lacet, 0f);
            }

            // Ce que le cavalier ressent : une part du tangage et du roulis du cheval, et la vitesse au galop.
            float present = descend ? 1f - transition : transition;
            // À l'élan, il est rejeté en arrière (le regard monte) et le champ de vision s'ouvre d'un coup.
            float tangage = animationCheval ? animationCheval.Tangage * suiviTangage : 0f;
            // La glisse d'un cheval éduqué : il s'assoit, la caméra part en arrière et descend, le regard bascule et tremble, le champ se resserre. Sans éducation,
            // seulement un début de cabrage, doux : le regard monte vers le ciel (tout passe de l'un à l'autre avec le niveau).
            SuivreSautRessenti(Time.deltaTime);
            float coup = coupGlisse * coupGlisse * (3f - 2f * coupGlisse);
            float qualite = QualiteGlisse;
            float tremble = secousseGlisse * coup * qualite;
            float secousse = (Mathf.PerlinNoise(Time.time * frequenceSecousse, 0.71f) - 0.5f) * 2f * tremble;
            float secousseRoulis = (Mathf.PerlinNoise(0.29f, Time.time * frequenceSecousse) - 0.5f) * 2f * tremble;
            joueur.DecalagePorte = ((-transform.forward * reculGlisse + Vector3.down * descenteGlisse) * qualite + Vector3.up * (hausseGlisseMaladroite * (1f - qualite))) * coup * present + (PlaceRodeo + PlaceSaut) * present;
            joueur.TangagePorte = (tangage - reculElan * Elan - Mathf.Lerp(basculeGlisseMaladroite, basculeGlisse, qualite) * coup + secousse + RegardRodeo + RegardSaut) * present;
            joueur.RoulisPorte = ((animationCheval ? animationCheval.Roulis * suiviRoulis : 0f) + secousseRoulis) * present;
            float galop = allures.Length > 1
                ? Mathf.InverseLerp(allures[allures.Length - 2].vitesse, allures[allures.Length - 1].vitesse, vitesse) : 0f;
            joueur.ChampPorte = (champGalop * galop + champElan * Elan - champGlisse * coup * qualite - rodeo.Bascule * ChampRodeo) * present;
        }
    }
}
