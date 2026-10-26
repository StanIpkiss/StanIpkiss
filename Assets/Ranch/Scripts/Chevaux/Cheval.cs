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
    [RequireComponent(typeof(CharacterController))]
    public class Cheval : Animal, IInteractif, IActionsRoue, IApprivoisable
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
        [SerializeField] float gravite = -20f;

        [Header("Arrêt glissé (freiner au galop)")]
        [Tooltip("Freiné ([S]) à cette vitesse (m/s) ou plus (le galop), il ne s'arrête pas : il glisse sur les postérieurs.")]
        [SerializeField, Min(0.1f)] float vitesseMinGlisse = 7.5f;
        [Tooltip("Ralentissement (m/s²) pendant la glisse : plus faible que le freinage normal, il glisse plus loin (5 à 6 m depuis le galop).")]
        [SerializeField, Min(0.1f)] float freinageGlisse = 6.5f;
        [Tooltip("Un cheval qui n'est pas éduqué freine très sec, et très peu loin (m/s²) ; l'éducation (niveau d'arrêt glissé) l'amène à freinageGlisse.")]
        [SerializeField, Min(0.1f)] float freinageGlisseMaladroit = 14f;
        [Tooltip("Un cheval qui n'est pas éduqué dévie pendant la glisse (degrés par seconde, au plus) ; de moins en moins, à mesure qu'il apprend.")]
        [SerializeField, Min(0f)] float deviationGlisseMaladroite = 45f;
        [Tooltip("Quand il refuse de glisser (pas assez éduqué), il ne tient pas compte du frein pendant ce nombre de secondes (min, max), puis s'arrête normalement.")]
        [SerializeField] Vector2 dureeRefus = new Vector2(0.9f, 1.6f);
        [Tooltip("Pendant un refus, le frein ne ralentit qu'à cette part de son effet normal.")]
        [SerializeField, Range(0f, 1f)] float freinDuRefus = 0.2f;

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
            // Il a refusé de glisser (pas assez éduqué) : l'essai est raté d'office.
            public bool refus;
        }

        // Prévenu à la fin de chaque glisse (les exercices s'y abonnent : voir ExerciceArretGlisse).
        public static event System.Action<ResultatGlisse> GlisseTerminee;

        // Il glisse : freiné au galop, jusqu'à l'arrêt (l'animation s'assoit sur les postérieurs).
        public bool Glisse { get; private set; }
        // La qualité de sa glisse (0 : maladroite, 1 : parfaite) : son niveau d'arrêt glissé (voir EducationCheval), figé au début de la glisse.
        public float QualiteGlisse { get; private set; }
        // Il refuse : sans éducation, il ne tient pas compte du frein un instant (voir SuivreGlisse), la tête haute.
        public bool EnRefus => refusActif && Time.time < finRefus;
        bool refusActif;
        float finRefus;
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
        public float VitesseAllure(int i) => allures[Mathf.Clamp(i, 0, allures.Length - 1)].vitesse;
        // En selle, prêt à partir (ni en train de monter, ni de descendre).
        public bool EnSelle => cavalier && !descend && transition >= 1f;
        public bool PeutDescendre => EnSelle && AuSol && Mathf.Abs(vitesse) <= vitesseMaxDescente;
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
            if (chuteActive && !GetComponent<ChuteCheval>()) gameObject.AddComponent<ChuteCheval>();
            // Au pas, à des centaines d'images par seconde, il avance de moins d'un millimètre par image : avec le minimum
            // par défaut (1 mm), ces petits pas seraient ignorés et il ne partirait jamais.
            corps.minMoveDistance = 0f;
            if (!yeuxCavalier) Debug.LogError("Ranch : le cheval n'a pas les yeux de son cavalier (champ « Yeux Cavalier »).", this);
        }

        void Start() => PoserAuSol();

        static readonly System.Collections.Generic.List<Cheval> tous = new System.Collections.Generic.List<Cheval>();
        public static System.Collections.Generic.IReadOnlyList<Cheval> Tous => tous;
        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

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
            string refus = Refus(mains);
            peutAgir = refus == null && !cavalier;
            if (refus != null) return refus;
            // Le tuyau d'arrosage en main : on lave le cheval (dans son box), on ne le monte pas.
            if (TuyauEnMain(mains))
            {
                peutAgir = false;
                if (cavalier) return null;
                if (!BoxCheval.Contenant(transform.position)) return "Il doit être dans son box pour être lavé";
                if (Propre) return $"{nom} est propre";
                peutAgir = true;
                return $"Laver {nom}";
            }
            // Pas débourré : il ne se monte pas (la caresse et le brossage se lancent par la roue d'actions) ; un soin en cours s'arrête.
            if (!EstDebourre)
            {
                var debourrage = GetComponent<Debourrage>();
                peutAgir = debourrage && debourrage.SoinEnCours;
                return peutAgir ? "Arrêter" : "Il n'est pas débourré";
            }
            if (selleObligatoire && !EstSelle)
            {
                if (SelleEnMain(mains)) return $"Seller {nom}";
                peutAgir = false;
                return "Il faut une selle (dans le box)";
            }
            // Les mains vides : la touche de dépose reprend la selle (voir Interaction).
            bool peutDesseller = EstSelle && !cavalier && mains.Inventaire && mains.Inventaire.EnMain == null;
            return peutDesseller ? $"Monter sur {nom}    [{ToucheDesseller}] Desseller" : $"Monter sur {nom}";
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

        // ───── La roue d'actions (appui long sur [E]) ─────

        // Caresser, monter (ou seller), et brosser quand on tient la brosse. Une action impossible est grisée, avec sa raison.
        public List<ActionRoue> ActionsRoue(Mains mains)
        {
            var debourrage = GetComponent<Debourrage>();
            bool enDebourrage = debourrage && !debourrage.Termine;
            string raisonGenerale = Sauvage ? "Il est sauvage" : cavalier ? "Quelqu'un est en selle" : Refus(mains);

            string refusCaresse = raisonGenerale ?? (enDebourrage ? debourrage.RefusSoin(false) : null);
            var liste = new List<ActionRoue>
            {
                new ActionRoue
                {
                    nom = "Caresser", icone = IconesRoue.Main(), possible = refusCaresse == null, raison = refusCaresse,
                    agir = () =>
                    {
                        if (enDebourrage) debourrage.CommencerSoin();
                        else caresseJusque = Time.time + 3f;
                    },
                },
            };

            bool aSeller = selleObligatoire && !EstSelle;
            string refusMonter = raisonGenerale ?? (!EstDebourre ? "Il n'est pas débourré" : aSeller && !SelleEnMain(mains) ? "Il faut une selle (dans le box)" : null);
            liste.Add(new ActionRoue
            {
                nom = aSeller && SelleEnMain(mains) != null ? "Seller" : "Monter", icone = Selle.Toutes.Count > 0 ? Selle.Toutes[0].Image : null,
                possible = refusMonter == null, raison = refusMonter, agir = () => Interagir(mains),
            });

            if (mains.Inventaire && mains.Inventaire.EnMain is Brosse brosse)
            {
                var pelage = GetComponent<Pelage>();
                // Le brossage n'a rien à voir avec la propreté : un cheval sale ne se brosse pas, il faut le laver d'abord.
                string refusBrosse = raisonGenerale ?? (!pelage ? "Il n'y a rien à brosser" : pelage.TropSale ? $"{nom} est trop sale : lave-le d'abord" : pelage.TouteBrossee ? "Son poil est déjà lisse" : enDebourrage ? debourrage.RefusSoin(true) : null);
                liste.Add(new ActionRoue
                {
                    nom = "Brosser", icone = brosse.Image, possible = refusBrosse == null, raison = refusBrosse,
                    agir = () => brosse.Brosser(this, mains),
                });
            }
            return liste;
        }

        // Caressé alors qu'il n'est pas en débourrage : il reste en place, détendu, un moment.
        float caresseJusque;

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
            if (!cavalier) return;
            arriveeTransition = PlaceDescente();
            descend = true;
            FinirDescente();
        }

        public void Interagir(Mains mains)
        {
            if (EnChute) return;
            if (Sauvage || cavalier || Refus(mains) != null) return;
            var tuyau = TuyauEnMain(mains);
            if (tuyau)
            {
                if (!Propre && BoxCheval.Contenant(transform.position)) tuyau.Laver(this, mains);
                return;
            }
            if (!EstDebourre)
            {
                var debourrage = GetComponent<Debourrage>();
                if (debourrage && debourrage.SoinEnCours) debourrage.ArreterSoin();
                return;
            }
            // Pas de selle : on la lui met (si on la tient), sinon on ne monte pas.
            if (selleObligatoire && !EstSelle)
            {
                var selle = SelleEnMain(mains);
                if (selle) Seller(mains, selle);
                return;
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
        [Tooltip("Coché : on ne monte pas sans selle (il faut la prendre dans le box et la lui mettre).")]
        [SerializeField] bool selleObligatoire = true;
        [Tooltip("Ce qui porte la selle et bouge avec son dos (vide : l'enfant « Modele »).")]
        [SerializeField] Transform dosSelle;
        [Tooltip("Place de la selle sur le dos, par rapport à ce qui la porte (le haut du corps du cheval).")]
        [SerializeField] Vector3 positionSelle = new Vector3(0f, 0.37f, -0.1f);

        // La touche qui reprend la selle (posée par Interaction, comme celle du coffre).
        public static string ToucheDesseller = "G";

        public Selle SelleSurLeDos { get; private set; }
        public bool EstSelle => SelleSurLeDos;
        Transform Dos => dosSelle ? dosSelle : (transform.Find("Modele") ? transform.Find("Modele") : transform);

        static TuyauArrosage TuyauEnMain(Mains mains) => mains.Inventaire ? mains.Inventaire.EnMain as TuyauArrosage : null;

        static Selle SelleEnMain(Mains mains) => mains.Inventaire ? mains.Inventaire.EnMain as Selle : null;

        void Seller(Mains mains, Selle selle)
        {
            mains.Inventaire.Retirer(selle);
            selle.MettreSur(this, Dos, positionSelle);
            SelleSurLeDos = selle;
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
            // Une bête au licol empêche de monter ; au bout d'un lasso, on l'emmène à cheval.
            if (mains.BeteMenee && !Lasso.Retient(mains.BeteMenee)) return $"Lâche d'abord {mains.BeteMenee.Nom}";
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

        // ───── Piloté de l'extérieur (le débourrage : voir Debourrage) ─────

        // Sans cavalier, le cheval va où le dit Debourrage : avancer, tourner (-1 à 1), et l'allure (0 pas, 1 trot, 2 galop). À chaque image, avant Cheval.Update.
        public bool Pilote { get; set; }
        public bool PiloteAvance { get; set; }
        public float PiloteDirection { get; set; }
        public int PiloteAllure { get; set; }
        // Ce qu'il montre (lu par AnimationCheval) : sa tension (0 détendu, la tête basse ; 1 tendu, la tête haute et les oreilles en arrière), et les réactions de
        // peur : cabrer et ruer (0 à 1).
        public float Tension { get; set; }
        public float Cabrage { get; set; }
        public float Ruade { get; set; }
        // Détendu jusqu'à la tête basse et les oreilles de côté : il se laisse caresser (0 à 1).
        public float Detente { get; set; }
        // Un souffle : un signe de confiance (la tête qui s'abaisse, les oreilles qui se tournent vers soi), un instant (0 à 1).
        public float Soupir { get; set; }

        // Débourré : il se laisse monter (sans composant Debourrage, c'est un cheval déjà dressé).
        public bool EstDebourre
        {
            get
            {
                var debourrage = GetComponent<Debourrage>();
                return !debourrage || debourrage.Termine;
            }
        }

        // Les commandes, affichées seulement à l'arrêt (elles disparaissent dès qu'on part).
        public string Consigne
        {
            get
            {
                var clavier = Keyboard.current;
                if (!EnSelle || Mathf.Abs(vitesse) > 0.05f || clavier == null) return null;
                string avant = clavier.wKey.displayName;
                return $"[{avant}] pas · [{avant}] ×2 trot · [{clavier[toucheGalop].displayName}] + [{avant}] galop · " +
                       $"[{clavier.sKey.displayName}] freiner / reculer · [{clavier.aKey.displayName}] [{clavier.dKey.displayName}] tourner · " +
                       $"[{clavier[toucheSaut].displayName}] sauter";
            }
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

        enum Soin { Repos, VersManger, Mange, VersBac, Boit, Flane }
        Soin soin = Soin.Repos;
        // Il mange ou il boit à son râtelier ou son bac (le modèle animé baisse la tête).
        public bool EnTrainDeManger => soin == Soin.Mange || soin == Soin.Boit;
        float debutDuTrajet, prochainEssai;
        // Sa vie de box quand il n'a besoin de rien : le point où il flâne, et le joueur qu'il regarde quand il passe près.
        Vector3 pointFlanerie;
        Joueur joueurProche;
        const float DistanceRegard = 7f;

        // Sans cavalier : dans un box, quand il a faim ou soif, il va à sa mangeoire ou à son bac, puis mange ou boit jusqu'à être
        // rassasié ; dehors (ou rien à faire), il reste où il est. Rend ce qu'il commande à son corps : avancer (au pas) et tourner.
        void SoinsAuBox(float dt, out bool avance, out float direction)
        {
            avance = false;
            direction = 0f;
            var box = BoxCheval.Contenant(transform.position);
            if (!box)
            {
                soin = Soin.Repos;
                return;
            }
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
            // Au repos, il suit des yeux le joueur qui passe près de son box (il se tourne vers lui).
            if (soin == Soin.Repos)
            {
                if (!joueurProche) joueurProche = FindAnyObjectByType<Joueur>();
                if (joueurProche)
                {
                    Vector3 versLui = joueurProche.transform.position - transform.position;
                    versLui.y = 0f;
                    if (versLui.magnitude < DistanceRegard) direction = VersLe(joueurProche.transform.position);
                }
            }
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
                    Rejoindre(box.PlaceManger, box.Manger.transform.position, Soin.Mange, ref avance, ref direction);
                    break;
                case Soin.VersBac:
                    if (!eau) { Finir(); break; }
                    Rejoindre(box.PlaceBac, box.Bac.transform.position, Soin.Boit, ref avance, ref direction);
                    break;
                case Soin.Mange:
                {
                    if (!foin || faim >= Rassasiee) { Finir(); break; }
                    direction = VersLe(box.Manger.transform.position);
                    if (Mathf.Abs(direction) > 0.2f) break;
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
                    direction = VersLe(box.Bac.transform.position);
                    if (Mathf.Abs(direction) > 0.2f) break;
                    float points = soifRegagneeParSeconde * dt;
                    float prise = box.Bac.Retirer(points * eauParPointDeSoif);
                    soif = Mathf.Min(100f, soif + prise / eauParPointDeSoif);
                    box.Bac.Agiter(0.4f * dt);
                    break;
                }
            }
        }

        void Commencer(Soin nouveau)
        {
            soin = nouveau;
            debutDuTrajet = Time.time;
        }

        // Fini (ou impossible) : il se repose un moment avant de réessayer.
        void Finir()
        {
            soin = Soin.Repos;
            prochainEssai = Time.time + 8f;
        }

        // Marche jusqu'à sa place (au pas, en tournant d'abord s'il lui tourne le dos) ; arrivé, il passe à « arrive ».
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
            if (ecart.magnitude < 0.4f)
            {
                soin = arrive;
                return;
            }
            float angle = Vector3.SignedAngle(transform.forward, ecart, Vector3.up);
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
            // Sauvage : c'est BeteSauvage qui le mène.
            if (dt <= 0f || Sauvage || EnChute) return;
            if (chutePrevue)
            {
                chutePrevue = false;
                Chuter();
                return;
            }
            // Il a faim, soif, et sa santé suit (lentement).
            EvoluerAvecLeTemps(Temps.MinutesEcoulees);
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
                }
                else if (Time.time < caresseJusque)
                {
                    avance = false;
                    direction = 0f;
                    Detente = 1f;
                }
                else
                {
                    if (caresseJusque > 0f)
                    {
                        caresseJusque = 0f;
                        Detente = 0f;
                    }
                    SoinsAuBox(dt, out avance, out direction);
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
            }
            // [Maj] tenu en avançant : il part au galop après son temps de réaction (et s'élance) ; lâché, il revient à
            // l'allure d'avant (le pas, ou le trot s'il avait été demandé).
            if (commande && avance && clavier[toucheGalop].isPressed)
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
            float cible = avance ? allures[Mathf.Min(allure, allures.Length - 1)].vitesse : retient && vitesse <= 0.05f ? -vitesseRecul : 0f;
            bool freine = retient && vitesse > 0.05f;
            SuivreGlisse(retient);
            // Devant un obstacle, il ne va pas plus vite que ce qui lui permet de s'arrêter avant.
            float sens = Mathf.Abs(cible) > 0.01f ? Mathf.Sign(cible) : Mathf.Sign(vitesse);
            float libre = DistanceLibre(sens, Mathf.Max(Mathf.Abs(vitesse), Mathf.Abs(cible)));
            float permise = Mathf.Sqrt(2f * freinage * Mathf.Max(0f, libre - margeObstacle));
            // Au galop, en selle, il fonce : plus de freinage automatique (il percute, voir Chuter). Au pas et au trot, il freine toujours.
            bool fonce = chuteActive && EnSelle && vitesse >= vitesseChute;
            if (!fonce && Mathf.Abs(cible) > permise) cible = Mathf.Sign(cible) * permise;
            if (!fonce && Mathf.Abs(vitesse) > permise) freine = true;

            bool accelere = Mathf.Abs(cible) > Mathf.Abs(vitesse) && (Mathf.Abs(vitesse) < 0.05f || Mathf.Sign(cible) == Mathf.Sign(vitesse));
            float taux = accelere ? acceleration : freine ? (Glisse ? Mathf.Lerp(freinageGlisseMaladroit, freinageGlisse, QualiteGlisse) : EnRefus ? freinage * freinDuRefus : freinage) : ralentissement;
            // Il arrive en douceur à la vitesse voulue (pas d'à-coup en fin d'accélération).
            if (accelere) taux *= Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(Mathf.Abs(cible - vitesse) / 1.5f)) * (1f + pousseeElan * Elan);
            vitesse = Mathf.MoveTowards(vitesse, cible, taux * dt);

            Tourner(direction, dt);
            Sauter(commande && clavier[toucheSaut].wasPressedThisFrame);
            Bouger(dt);
        }

        // Freiné au galop, il glisse jusqu'à l'arrêt ; il le dit à la fin (arrêté, ou [S] relâché avant). Pas assez éduqué (EducationCheval), il peut
        // REFUSER : il ne tient pas compte du frein un instant, puis s'arrête normalement, sans glisser ; l'essai est raté, et il le dit tout de suite.
        void SuivreGlisse(bool retient)
        {
            // Le frein relâché (ou presque arrêté) : un refus est fini.
            if (refusActif && (!retient || vitesse < 1f)) refusActif = false;
            if (!Glisse)
            {
                if (refusActif || !retient || !AuSol || vitesse < vitesseMinGlisse) return;
                var education = GetComponent<EducationCheval>();
                QualiteGlisse = education ? education.Qualite(CompetenceCompetition.ArretGlisse) : 0f;
                float chance = education ? education.ChanceDeRefus(CompetenceCompetition.ArretGlisse) : EducationCheval.ChanceDeRefusSansEducation;
                if (Random.value < chance)
                {
                    refusActif = true;
                    finRefus = Time.time + Random.Range(dureeRefus.x, dureeRefus.y);
                    GlisseTerminee?.Invoke(new ResultatGlisse
                    {
                        cheval = this, vitesseDepart = vitesse, depart = transform.position, directionDepart = transform.forward,
                        arrivee = transform.position, jusquAuBout = false, refus = true,
                    });
                    return;
                }
                Glisse = true;
                vitesseDebutGlisse = vitesse;
                positionDebutGlisse = transform.position;
                directionDebutGlisse = transform.forward;
                return;
            }
            bool arrete = vitesse < 0.3f;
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
        float VirageA(float v)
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
            sante = Mathf.Max(0f, sante - santePerdueChute * Mathf.Clamp01(v / Mathf.Max(0.1f, allures[allures.Length - 1].vitesse)));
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

        void Sauter(bool demande)
        {
            if (!demande || !AuSol || vitesse < vitesseMinSaut) return;
            float elan = Mathf.InverseLerp(vitesseMinSaut, allures[allures.Length - 1].vitesse, vitesse);
            vitesseVerticale = Mathf.Sqrt(2f * -gravite * hauteurSaut * Mathf.Lerp(0.75f, 1f, elan));
            AuSol = false;
        }

        void Bouger(float dt)
        {
            if (AuSol && vitesseVerticale < 0f) vitesseVerticale = -2f;
            vitesseVerticale += gravite * dt;
            Vector3 avant = transform.position;
            var contacts = corps.Move((transform.forward * vitesse + Vector3.up * vitesseVerticale) * dt);
            AuSol = corps.isGrounded;
            if (!AuSol) Sol = null;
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
                if (cavalier && impact.collider.transform.IsChildOf(cavalier.Joueur.transform)) continue;
                var obstacle = impact.collider.GetComponentInParent<ObstacleSaut>();
                if (obstacle && obstacle.EstBarre(impact.collider)) continue;
                libre = Mathf.Min(libre, impact.distance);
            }
            return libre;
        }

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
            var obstacle = impact.collider.GetComponentInParent<ObstacleSaut>();
            if (obstacle && obstacle.EstBarre(impact.collider))
                obstacle.Renverser(corps, transform.forward * vitesse + Vector3.up * Mathf.Max(0f, vitesseVerticale));
        }

        // ───── Le cavalier ─────

        // Le modèle bouge d'abord (AnimationCheval), puis le cavalier est posé en selle, là où sont ses yeux.
        void LateUpdate()
        {
            if (EnChute) return;
            if (animationCheval) animationCheval.Animer(Time.deltaTime);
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
            joueur.TangagePorte = (tangage - reculElan * Elan) * present;
            joueur.RoulisPorte = animationCheval ? animationCheval.Roulis * suiviRoulis * present : 0f;
            float galop = allures.Length > 1
                ? Mathf.InverseLerp(allures[allures.Length - 2].vitesse, allures[allures.Length - 1].vitesse, vitesse) : 0f;
            joueur.ChampPorte = (champGalop * galop + champElan * Elan) * present;
        }
    }
}
