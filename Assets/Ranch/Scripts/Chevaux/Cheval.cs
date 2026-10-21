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
    public class Cheval : MonoBehaviour, IInteractif, IApprivoisable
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

        [Header("Obstacles")]
        [Tooltip("Il s'arrête à cette distance (m) d'un mur ou d'une clôture.")]
        [SerializeField, Min(0f)] float margeObstacle = 0.4f;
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

        const int Pas = 0, Trot = 1;
        CharacterController corps;
        Mains cavalier;
        // Le trot est demandé ([Z] deux fois vite) : il le garde tant que [Z] est tenu.
        bool trot;
        float dernierAppuiAvant = float.NegativeInfinity;
        // Le galop : accordé une fois le temps de réaction passé ([Maj] et [Z] tenus depuis « momentDemande » ; -1 : rien).
        bool galop;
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

        void Awake()
        {
            corps = GetComponent<CharacterController>();
            sauvage = GetComponent<BeteSauvage>();
            // Au pas, à des centaines d'images par seconde, il avance de moins d'un millimètre par image : avec le minimum
            // par défaut (1 mm), ces petits pas seraient ignorés et il ne partirait jamais.
            corps.minMoveDistance = 0f;
            if (!yeuxCavalier) Debug.LogError("Ranch : le cheval n'a pas les yeux de son cavalier (champ « Yeux Cavalier »).", this);
        }

        void Start() => PoserAuSol();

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
            if (Sauvage)
            {
                peutAgir = false;
                return null;
            }
            string refus = Refus(mains);
            peutAgir = refus == null && !cavalier;
            return refus ?? $"Monter sur {nom}";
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
            if (!cavalier) return;
            arriveeTransition = PlaceDescente();
            descend = true;
            FinirDescente();
        }

        public void Interagir(Mains mains)
        {
            if (Sauvage || cavalier || Refus(mains) != null) return;
            cavalier = mains;
            mains.Monture = this;
            mains.Joueur.GetComponent<CharacterController>().enabled = false;
            IgnorerCavalier(true);
            descend = false;
            CommencerTransition();
            lacetPrecedent = transform.eulerAngles.y;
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

        // ───── Mener le cheval ─────

        void Update()
        {
            float dt = Time.deltaTime;
            // Sauvage : c'est BeteSauvage qui le mène.
            if (dt <= 0f || Sauvage) return;
            var clavier = Keyboard.current;
            bool commande = EnSelle && clavier != null;
            bool avance = commande && clavier.wKey.isPressed;
            bool retient = commande && clavier.sKey.isPressed && !avance;
            float direction = 0f;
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
            if (avance && clavier[toucheGalop].isPressed)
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
            int allure = galop ? allures.Length - 1 : trot ? Trot : Pas;
            float cible = avance ? allures[Mathf.Min(allure, allures.Length - 1)].vitesse : retient && vitesse <= 0.05f ? -vitesseRecul : 0f;
            bool freine = retient && vitesse > 0.05f;
            // Devant un obstacle, il ne va pas plus vite que ce qui lui permet de s'arrêter avant.
            float sens = Mathf.Abs(cible) > 0.01f ? Mathf.Sign(cible) : Mathf.Sign(vitesse);
            float libre = DistanceLibre(sens, Mathf.Max(Mathf.Abs(vitesse), Mathf.Abs(cible)));
            float permise = Mathf.Sqrt(2f * freinage * Mathf.Max(0f, libre - margeObstacle));
            if (Mathf.Abs(cible) > permise) cible = Mathf.Sign(cible) * permise;
            if (Mathf.Abs(vitesse) > permise) freine = true;

            bool accelere = Mathf.Abs(cible) > Mathf.Abs(vitesse) && (Mathf.Abs(vitesse) < 0.05f || Mathf.Sign(cible) == Mathf.Sign(vitesse));
            float taux = accelere ? acceleration : freine ? freinage : ralentissement;
            // Il arrive en douceur à la vitesse voulue (pas d'à-coup en fin d'accélération).
            if (accelere) taux *= Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(Mathf.Abs(cible - vitesse) / 1.5f)) * (1f + pousseeElan * Elan);
            vitesse = Mathf.MoveTowards(vitesse, cible, taux * dt);

            Tourner(direction, dt);
            Sauter(commande && clavier[toucheSaut].wasPressedThisFrame);
            Bouger(dt);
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
            // La barre d'un obstacle prise au lieu d'être sautée : elle tombe.
            var obstacle = impact.collider.GetComponentInParent<ObstacleSaut>();
            if (obstacle && obstacle.EstBarre(impact.collider))
                obstacle.Renverser(corps, transform.forward * vitesse + Vector3.up * Mathf.Max(0f, vitesseVerticale));
        }

        // ───── Le cavalier ─────

        // Le modèle bouge d'abord (AnimationCheval), puis le cavalier est posé en selle, là où sont ses yeux.
        void LateUpdate()
        {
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
