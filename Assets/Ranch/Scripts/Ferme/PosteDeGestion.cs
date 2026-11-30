using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // Le PC du bureau (refait le 2026-11-22 d'après la maquette validée par Benjamin « PC du ranch », Docs/Ferme.md) : [E] et la caméra
    // glisse jusque devant le vrai moniteur (sa « Dalle ») ; l'appli (EcranPC) s'allume sur sa dalle (Benjamin : « on voit l'écran du PC,
    // pas totalement full »), avec deux catégories :
    // - « Stock » : tout ce que le joueur possède et peut poser (terrains et poulaillers achetés, éléments rangés). « Poser » passe en
    //   VUE ISO du ranch : l'objet suit la souris (vert s'il tient dans la propriété sans chevaucher, rouge sinon), clic pour le poser,
    //   [R] pour tourner, puis retour au Stock. « Réorganiser » : la vue iso où l'on déplace un élément posé (clic dessus) ou le range ;
    // - « Salariés » : la paie et les stats ; « Gérer » passe en vue iso pour régler ses tâches (VueTachesPC).
    // Dans la vue : clic molette + glisser déplace la vue, la molette zoome ; Échap ou clic droit revient à l'appli ; dans l'appli, [E] ou
    // Échap ferme le PC.
    [DefaultExecutionOrder(10)]
    public class PosteDeGestion : MonoBehaviour, IInteractif
    {
        [Tooltip("La propriété du joueur : la vue s'ouvre sur elle, et sa limite y est tracée.")]
        [SerializeField] ZoneRanch zone;
        // La propriété que gère ce PC (ProprietesJoueur : où livrer).
        public ZoneRanch Zone => zone;
        [SerializeField] ReglagesRanch reglages;
        [Tooltip("Distance de la caméra (en mètres) quand la vue iso s'ouvre.")]
        [SerializeField] float hauteurDepart = 55f;
        [Tooltip("Distance de la caméra au plus près et au plus loin (vue iso).")]
        [SerializeField] Vector2 limitesHauteur = new Vector2(20f, 90f);
        [Tooltip("Zoom à la molette : la distance est multipliée par ce nombre à chaque cran (0,8 : 20 % de plus près ; plus petit = zoom plus rapide).")]
        [SerializeField, Range(0.5f, 0.95f)] float facteurZoom = 0.8f;
        [Tooltip("Dézoom maximal : la caméra ne recule pas plus loin que cette fois la distance qui cadre toute la propriété (1 : juste la propriété).")]
        [SerializeField, Range(1f, 3f)] float margeDezoom = 1.3f;
        [Tooltip("Vue iso : inclinaison de la caméra vers le sol (90 : vue de dessus).")]
        [SerializeField, Range(30f, 80f)] float inclinaisonVue = 50f;
        [Tooltip("Vue iso : la caméra regarde la propriété de biais (degrés par rapport à son axe).")]
        [SerializeField, Range(0f, 90f)] float angleVue = 45f;
        [Tooltip("Vue iso : clic droit maintenu + glisser de gauche à droite tourne la vue autour du point regardé (degrés par pixel).")]
        [SerializeField, Range(0.05f, 1f)] float vitesseRotation = 0.3f;
        [Header("L'écran du PC")]
        [Tooltip("Part de la hauteur de l'écran du jeu que prend l'écran du moniteur quand la caméra s'en approche (plus grand = plus près).")]
        [SerializeField, Range(0.4f, 0.98f)] float partEcran = 0.8f;
        [Tooltip("Durée (s) du mouvement de la caméra jusqu'au moniteur.")]
        [SerializeField, Range(0.05f, 2f)] float dureeApproche = 0.45f;
        [SerializeField] Key toucheQuitter = Key.E;
        [Tooltip("Tourne d'un quart de tour l'élément ou le terrain qu'on pose.")]
        [SerializeField] Key toucheTourner = Key.R;

        [Header("Organiser")]
        [Tooltip("Le contour de l'élément survolé ou en cours de déplacement.")]
        [SerializeField] LineRenderer contour;
        [SerializeField] Color couleurSurvol = Color.white;
        [SerializeField] Color couleurValide = new Color(0.3f, 0.9f, 0.3f);
        [SerializeField] Color couleurInvalide = new Color(0.95f, 0.25f, 0.2f);
        [Tooltip("Le nom de l'élément survolé, affiché à côté de la souris.")]
        [SerializeField] TMP_Text etiquette;

        [Header("Modèles à installer")]
        [Tooltip("Les modèles de terrain, pour installer ceux achetés (facultatif : seulement si on vend des terrains).")]
        [SerializeField] Propriete propriete;

        [Header("Ancien panneau du stock (caché depuis le 2026-11-22 : remplacé par EcranPC)")]
        [SerializeField] GameObject panneauInventaire;
        [SerializeField] TMP_Text titreInventaire;
        [SerializeField] RectTransform listeElements;
        [SerializeField] Button modeleLigne;
        [SerializeField] TMP_Text texteVide;
        [SerializeField] Button boutonRanger;
        [SerializeField] TMP_Text titreRanger;
        [SerializeField] TMP_Text detailRanger;

        static readonly Color CouleurRangerContour = new Color(0.35f, 0.65f, 1f);

        // ───── Ce que montre le PC ─────

        public enum ModePC { Ecran, Poser, Reorganiser, Taches }
        ModePC mode;
        public ModePC Mode => mode;
        EcranPC ecran;

        Mains mains;
        Transform cameraJoueur, parentCamera;
        Vector3 positionCamera;
        Quaternion rotationCamera;
        bool seauVisible;
        // L'objet tenu en main (panier, sac), caché le temps du PC.
        ObjetTenu objetCache;
        int frameOuverture, frameClicUI;

        // Ce qu'on est en train de poser : un élément existant, ou le niveau d'un terrain en attente (0 : aucun).
        Deplacable selection;
        // Vrai si l'élément en main sort du stock (caché) : il réapparaît une fois posé.
        bool selectionDuStock;
        // Vrai après un clic sur « Ranger un élément » : le prochain clic sur la vue range l'élément visé.
        bool modeRanger;
        int terrainAPoser;
        int poulaillerAPoser;
        bool grangeAPoser;
        // la bête du stock à mettre dans un pâturage (son rang dans ZoneRanch.BetesEnAttente + 1 ; 0 : aucune)
        int beteAPoser;
        float rotationFantome;
        Vector2 centreFantome, tailleFantome;
        // L'aperçu de ce qu'on pose, à sa future place.
        readonly Fantome apercu = new Fantome();

        public bool Ouvert => mains;
        // Le joueur a ouvert ce PC au moins une fois (pour le tutoriel : « regarder le PC »).
        public bool AEteOuvert { get; private set; }
        bool EnPose => selection || terrainAPoser > 0 || poulaillerAPoser > 0 || grangeAPoser || beteAPoser > 0;
        // La caméra de la vue iso : la sienne, qui ne dessine que dans l'écran du moniteur (EcranPC.ContenuEcran).
        Camera cameraVue;
        public Camera CameraVue => cameraVue;
        // La dalle du moniteur (l'objet « Dalle » sous le PC) : l'appli s'affiche dessus. Sans elle : en plein écran.
        Transform dalle;
        float approche;
        Vector3 departCamera;
        Quaternion departRotation;
        public Mains Mains => mains;
        public ReglagesRanch Reglages => reglages;

        void Awake()
        {
            if (modeleLigne) modeleLigne.gameObject.SetActive(false);
            if (panneauInventaire) panneauInventaire.SetActive(false);
            // (2026-11-08 : une copie de maison sans ses références d'interface ne bloque plus le démarrage du jeu)
            if (contour) contour.enabled = false;
            if (etiquette) etiquette.gameObject.SetActive(false);
            if (!contour || !etiquette) Debug.LogWarning($"Ranch : le PC de gestion « {name} » ({transform.root.name}) n'a pas son contour ou son étiquette : il ne servira pas.", this);
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == "Dalle") { dalle = t; break; }
        }

        // ───── La caméra du joueur devant le moniteur ─────

        // Là où se met la caméra : face à la dalle, assez près pour qu'elle prenne « partEcran » de la hauteur (et pas plus large que
        // l'écran du jeu).
        void PoseDevantLeMoniteur(Camera camera, out Vector3 position, out Quaternion rotation)
        {
            Vector3 face = dalle.forward;
            // la face visible de la dalle : celle tournée vers la pièce (là où était le joueur)
            if (Vector3.Dot(face, departCamera - dalle.position) < 0f) face = -face;
            float hauteur = dalle.lossyScale.y, largeur = dalle.lossyScale.x;
            float demi = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float d = Mathf.Max(hauteur * 0.5f / (demi * partEcran), largeur * 0.5f / (demi * Mathf.Max(0.3f, camera.aspect) * partEcran));
            position = dalle.position + face * d;
            rotation = Quaternion.LookRotation(-face, Vector3.up);
        }

        // L'écran du moniteur, en pixels de l'écran du jeu (faux : pas de dalle, ou derrière la caméra).
        public bool RectDuMoniteur(out Rect rect)
        {
            rect = default;
            var camera = cameraJoueur ? cameraJoueur.GetComponent<Camera>() : null;
            if (!dalle || !camera) return false;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 4; i++)
            {
                var coin = dalle.TransformPoint((i & 1) == 0 ? -0.5f : 0.5f, (i & 2) == 0 ? -0.5f : 0.5f, 0f);
                var e = camera.WorldToScreenPoint(coin);
                if (e.z <= 0.01f) return false;
                min = Vector2.Min(min, e);
                max = Vector2.Max(max, e);
            }
            rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return true;
        }

        // Pendant l'approche, l'appli attend (elle apparaît une fois la caméra arrivée).
        public bool EnApproche => approche < 1f;

        void Approcher()
        {
            if (!dalle || approche >= 1f) return;
            var camera = cameraJoueur.GetComponent<Camera>();
            approche = Mathf.Min(1f, approche + Time.unscaledDeltaTime / Mathf.Max(0.01f, dureeApproche));
            PoseDevantLeMoniteur(camera, out var position, out var rotation);
            float k = Mathf.SmoothStep(0f, 1f, approche);
            cameraJoueur.SetPositionAndRotation(Vector3.Lerp(departCamera, position, k), Quaternion.Slerp(departRotation, rotation, k));
        }

        // La caméra de la vue iso : une copie de celle du joueur, qui dessine dans une IMAGE (imageVue) que l'appli montre dans l'écran du
        // moniteur, sous ses panneaux (2026-11-22 : dessinée directement à l'écran, URP la passait par-dessus l'interface et cachait le
        // panneau des tâches).
        void PreparerCameraVue(Camera joueur)
        {
            if (cameraVue) return;
            cameraVue = new GameObject("Caméra de la vue du PC").AddComponent<Camera>();
            cameraVue.CopyFrom(joueur);
            cameraVue.rect = new Rect(0f, 0f, 1f, 1f);
            cameraVue.enabled = false;
        }

        RenderTexture imageVue;
        // La zone des pages, en pixels de l'écran du jeu : l'image de la vue y est posée à la même taille (un pixel pour un pixel).
        Rect cadreVue;
        // Pour passer d'un point de l'écran du jeu à un point de l'image de la vue, et l'inverse : le coin bas-gauche de la zone.
        public Vector2 DecalageVue => cadreVue.min;

        void PreparerImageVue(Rect cadre)
        {
            cadreVue = cadre;
            int l = Mathf.Max(16, Mathf.RoundToInt(cadre.width)), h = Mathf.Max(16, Mathf.RoundToInt(cadre.height));
            if (imageVue && imageVue.width == l && imageVue.height == h) return;
            if (imageVue)
            {
                cameraVue.targetTexture = null;
                imageVue.Release();
                Destroy(imageVue);
            }
            imageVue = new RenderTexture(l, h, 24) { name = "Vue du PC", antiAliasing = Mathf.Max(1, QualitySettings.antiAliasing) };
            cameraVue.targetTexture = imageVue;
            ecran.MontrerVue(imageVue);
        }

        void OnDestroy()
        {
            toits.Detruire();
            if (imageVue) { imageVue.Release(); Destroy(imageVue); }
            if (cameraVue) Destroy(cameraVue.gameObject);
        }

        public string Decrire(Mains mainsDuJoueur, out bool peutAgir)
        {
            peutAgir = zone && etiquette;   // (un PC branché sur rien, dans une scène d'essai, ne s'ouvre pas)
            return "Gérer le ranch";
        }

        public void Interagir(Mains mainsDuJoueur)
        {
            if (!zone || !etiquette) return;
            mains = mainsDuJoueur;
            AEteOuvert = true;
            frameOuverture = Time.frameCount;
            cameraJoueur = mains.CameraJoueur;
            parentCamera = cameraJoueur.parent;
            positionCamera = cameraJoueur.localPosition;
            rotationCamera = cameraJoueur.localRotation;
            cameraJoueur.SetParent(null, true);
            // la caméra du joueur glisse jusque devant le moniteur (sans dalle : elle reste là, l'appli est en plein écran)
            departCamera = cameraJoueur.position;
            departRotation = cameraJoueur.rotation;
            approche = dalle ? 0f : 1f;
            // la caméra de la vue iso attend au-dessus de la propriété ; elle ne dessine que dans l'écran du moniteur
            PreparerCameraVue(cameraJoueur.GetComponent<Camera>());
            focus = zone.transform.position;
            lacet = LacetDeBase;
            lacetVoulu = null;
            distance = Mathf.Clamp(hauteurDepart, limitesHauteur.x, DistanceMax);
            focusVoulu = null;
            distanceVoulue = null;
            PlacerCamera();

            if (!ecran) ecran = EcranPC.Creer(CanvasDuPC(), this);
            mode = ModePC.Ecran;
            ecran.Ouvrir();

            // Le seau tenu en main suit la caméra : on le cache le temps du PC.
            seauVisible = mains.Recipient.gameObject.activeSelf;
            if (mains.Recipient.EnMain) mains.Recipient.gameObject.SetActive(false);
            objetCache = mains.Inventaire.EnMain as ObjetTenu;
            if (objetCache) objetCache.gameObject.SetActive(false);

            mains.MiniJeuEnCours = true;
            mains.Joueur.RegardBloque = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SonsInterface.Ouverture();
        }

        // Le canvas de l'interface du joueur (celui de l'étiquette).
        Transform CanvasDuPC() => etiquette.canvas ? etiquette.canvas.rootCanvas.transform : etiquette.transform.parent;

        public void Fermer()
        {
            if (!Ouvert) return;
            Annuler();
            zone.Afficher(false);
            contour.enabled = false;
            etiquette.gameObject.SetActive(false);
            if (ecran) ecran.Fermer();
            if (cameraVue) cameraVue.enabled = false;
            toits.Regler(false);
            cameraJoueur.SetParent(parentCamera, false);
            cameraJoueur.localPosition = positionCamera;
            cameraJoueur.localRotation = rotationCamera;
            mains.Recipient.gameObject.SetActive(seauVisible);
            if (objetCache) objetCache.gameObject.SetActive(true);
            objetCache = null;
            mains.MiniJeuEnCours = false;
            mains.Joueur.RegardBloque = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            mains = null;
            SonsInterface.Fermeture();
        }

        void Annuler()
        {
            selection = null;
            terrainAPoser = 0;
            poulaillerAPoser = 0;
            grangeAPoser = false;
            beteAPoser = 0;
            selectionDuStock = false;
            modeRanger = false;
            apercu.Cacher();
        }

        // ───── Passer d'un écran à l'autre (appelé par EcranPC) ─────

        // Retour à l'appli (le ranch disparaît derrière elle).
        public void RevenirEcran()
        {
            Annuler();
            mode = ModePC.Ecran;
            zone.Afficher(false);
            contour.enabled = false;
            nomAffiche = null;
            etiquette.gameObject.SetActive(false);
        }

        // Poser un objet du stock : la vue iso s'ouvre, l'objet suit la souris.
        public void PoserDepuisStock(EntreeStock entree)
        {
            Annuler();
            if (!PreparerPose(entree)) return;
            mode = ModePC.Poser;
            zone.Afficher(true);
            CadrerPropriete();
        }

        // Déplacer ou ranger les éléments déjà posés.
        public void Reorganiser()
        {
            Annuler();
            mode = ModePC.Reorganiser;
            zone.Afficher(true);
            CadrerPropriete();
        }

        // Régler les tâches d'un salarié (la vue iso, et le panneau à droite : VueTachesPC).
        public void GererEmploye(Employe employe)
        {
            Annuler();
            mode = ModePC.Taches;
            zone.Afficher(false);
            CadrerPropriete();
        }

        void Update()
        {
            if (!Ouvert) return;
            var clavier = Keyboard.current;
            var souris = Mouse.current;
            bool echap = clavier != null && clavier.escapeKey.wasPressedThisFrame;
            // le clic droit maintenu tourne la vue ; un clic droit court (sans glisser) fait comme Échap
            if (souris != null && souris.rightButton.wasPressedThisFrame) glisseDroit = 0f;
            if (souris != null && souris.rightButton.isPressed) glisseDroit += Mathf.Abs(souris.delta.ReadValue().x) + Mathf.Abs(souris.delta.ReadValue().y);
            bool clicDroit = souris != null && souris.rightButton.wasReleasedThisFrame && glisseDroit < 6f;
            bool quitter = clavier != null && clavier[toucheQuitter].wasPressedThisFrame;
            if (Time.frameCount != frameOuverture)
            {
                if (mode == ModePC.Ecran)
                {
                    if (echap || quitter) { Fermer(); return; }
                }
                else if (echap || clicDroit)
                {
                    // dans la vue : d'abord ce qu'on tient, puis le choix en cours (tâches), puis retour à l'appli
                    if (mode == ModePC.Reorganiser && (EnPose || modeRanger)) Annuler();
                    else if (mode == ModePC.Taches && ecran.Taches.Echap()) { }
                    else ecran.RetourDepuisVue();
                }
            }

            Approcher();
            // l'appli cassée par un rechargement des scripts pendant le Play : on la refait, retour à l'appli
            if (!ecran || ecran.Cassee)
            {
                if (ecran) Destroy(ecran.gameObject);
                ecran = EcranPC.Creer(CanvasDuPC(), this);
                if (imageVue) ecran.MontrerVue(imageVue);
                RevenirEcran();
                ecran.Ouvrir();
            }
            ecran.Rafraichir();
            // la vue iso ne se dessine que dans l'écran du moniteur, sous l'appli
            bool vue = mode != ModePC.Ecran;
            if (cameraVue.enabled != vue) cameraVue.enabled = vue;
            toits.Regler(vue);
            if (!vue || souris == null) return;
            var cadre = ecran.ContenuEcran();
            PreparerImageVue(cadre);
            DeplacerVue(souris);

            // Le point du sol sous la souris (arrondi au demi-mètre) ; hors de l'écran du moniteur, la souris ne vise rien.
            var camera = CameraVue;
            Vector2 positionSouris = souris.position.ReadValue();
            bool dansLaVue = cadre.Contains(positionSouris);
            Ray rayon = camera.ScreenPointToRay(positionSouris - cadreVue.min);
            new Plane(Vector3.up, Vector3.zero).Raycast(rayon, out float d);
            Vector3 solExact = rayon.GetPoint(d);
            Vector3 sol = new Vector3(Mathf.Round(solExact.x * 2f) / 2f, 0f, Mathf.Round(solExact.z * 2f) / 2f);
            bool surUI = !dansLaVue || (EventSystem.current && EventSystem.current.IsPointerOverGameObject());
            bool clic = souris.leftButton.wasPressedThisFrame && !surUI && Time.frameCount != frameClicUI;

            switch (mode)
            {
                case ModePC.Poser:
                    // posé (ou annulé) : retour au stock
                    if (!EnPose) { ecran.RetourDepuisVue(); return; }
                    Poser(sol, clic, clavier != null && clavier[toucheTourner].wasPressedThisFrame);
                    break;
                case ModePC.Reorganiser:
                    if (EnPose) Poser(sol, clic, clavier != null && clavier[toucheTourner].wasPressedThisFrame);
                    else if (modeRanger) SurvolerPourRanger(sol, clic);
                    else Survoler(sol, clic);
                    break;
                case ModePC.Taches:
                    contour.enabled = false;
                    Collider vise = null;
                    Vector3 touche = solExact;
                    if (!surUI) vise = PremierVise(rayon, out touche);
                    // le point visé : là où le rayon touche (le sol de la carte n'est pas à hauteur 0 : le plan à 0 visait à côté, 2026-11-27)
                    nomAffiche = surUI ? null : ecran.Taches.Viser(vise, vise ? touche : solExact, clic);
                    break;
            }
            Etiqueter(souris.position.ReadValue());
        }

        // Les toits presque transparents pendant la vue iso ; la souris passe à travers.
        readonly ToitsPC toits = new ToitsPC();
        static readonly RaycastHit[] vises = new RaycastHit[32];

        Collider PremierVise(Ray rayon) => PremierVise(rayon, out _);

        Collider PremierVise(Ray rayon, out Vector3 point)
        {
            int n = Physics.RaycastNonAlloc(rayon, vises, 500f, ~0, QueryTriggerInteraction.Ignore);
            Collider premier = null;
            point = default;
            float distanceMin = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (vises[i].distance >= distanceMin || toits.EstUnToit(vises[i].collider)) continue;
                distanceMin = vises[i].distance;
                premier = vises[i].collider;
                point = vises[i].point;
            }
            return premier;
        }

        // ───── Le stock : ce que le joueur possède et peut poser ─────

        // Une chose du stock : un terrain acheté (son niveau), un poulailler acheté (son rang), ou un élément rangé.
        public struct EntreeStock
        {
            public int terrain;
            public int poulailler;
            public bool grange;
            public int bete;   // rang dans ZoneRanch.BetesEnAttente + 1 (0 : pas une bête)
            public Deplacable element;
        }

        public List<EntreeStock> Stock()
        {
            var liste = new List<EntreeStock>();
            foreach (int niveau in zone.TerrainsEnAttente) liste.Add(new EntreeStock { terrain = niveau });
            foreach (int rang in zone.PoulaillersEnAttente) liste.Add(new EntreeStock { poulailler = rang });
            for (int i = 0; i < zone.GrangesEnAttente; i++) liste.Add(new EntreeStock { grange = true });
            for (int i = 0; i < zone.BetesEnAttente.Count; i++) liste.Add(new EntreeStock { bete = i + 1 });
            foreach (var element in zone.ElementsEnStock) liste.Add(new EntreeStock { element = element });
            return liste;
        }

        // Son nom, sa description, son image et sa catégorie (pour l'onglet Stock).
        public void Decrire(EntreeStock entree, out string nom, out string description, out Sprite image, out string categorie)
        {
            if (entree.bete > 0 && entree.bete <= zone.BetesEnAttente.Count)
            {
                image = null;
                nom = zone.BetesEnAttente[entree.bete - 1].Nom;
                description = "";
                categorie = "Bêtes";
            }
            else if (entree.grange)
            {
                image = reglages.imageGrange;
                nom = "Grange";
                description = Grange.DescriptionAuPC;
                categorie = "Bâtiments";
            }
            else if (entree.poulailler > 0)
            {
                var modele = Propriete.ModeleDePoulailler(entree.poulailler, propriete);
                var emprise = modele ? modele.GetComponent<Deplacable>() : null;
                image = emprise ? emprise.Image : null;
                string n = NomPoulailler(entree.poulailler);
                nom = char.ToUpper(n[0]) + n.Substring(1);
                description = modele ? $"{modele.MaxPoules} poules au plus · {modele.NombreDeNids} nids" : "";
                categorie = "Bâtiments";
            }
            else if (entree.terrain > 0)
            {
                var niveau = reglages.Niveau(entree.terrain);
                var modeleTerrain = Propriete.ModeleDeTerrain(entree.terrain, propriete);
                var empriseTerrain = modeleTerrain ? modeleTerrain.GetComponent<Deplacable>() : null;
                image = empriseTerrain ? empriseTerrain.Image : null;
                nom = $"Pâturage niveau {entree.terrain}";
                description = $"{niveau.taille.x:0} × {niveau.taille.y:0} m · {niveau.maxBetes} bêtes max";
                categorie = "Terrains";
            }
            else
            {
                var element = entree.element;
                image = element.Image;
                nom = char.ToUpper(element.Nom[0]) + element.Nom.Substring(1);
                var paturage = element.GetComponent<Paturage>();
                description = paturage ? $"{paturage.Taille.x:0} × {paturage.Taille.y:0} m · {paturage.CapaciteBetes} bêtes max" : element.Description;
                categorie = paturage ? "Terrains"
                    : element.GetComponent<Stockage>() ? "Rangements"
                    : element.GetComponentInChildren<Abreuvoir>() || element.GetComponentInChildren<Mangeoire>() || element.GetComponentInChildren<Ratelier>() ? "Nourrir"
                    : element.GetComponent<Poulailler>() ? "Bâtiments" : "Autres";
            }
        }

        // Prendre une chose du stock pour la poser (faux : impossible, pas de modèle).
        bool PreparerPose(EntreeStock entree)
        {
            frameClicUI = Time.frameCount;
            if (entree.bete > 0)
            {
                if (entree.bete > zone.BetesEnAttente.Count || !reglages.modeleBovin) return false;
                beteAPoser = entree.bete;
                return true;
            }
            if (entree.grange)
            {
                if (!reglages.modeleGrange) return false;
                Grange.EmpriseDe(reglages.modeleGrange.gameObject, out var centreGrange, out var tailleGrange);
                grangeAPoser = true;
                rotationFantome = AngleAligne(0f);
                centreFantome = centreGrange;
                tailleFantome = tailleGrange;
                return true;
            }
            if (entree.poulailler > 0)
            {
                var modele = Propriete.ModeleDePoulailler(entree.poulailler, propriete);
                var emprise = modele ? modele.GetComponent<Deplacable>() : null;
                if (!emprise) return false;
                poulaillerAPoser = entree.poulailler;
                rotationFantome = AngleAligne(0f);
                centreFantome = emprise.CentreEmprise;
                tailleFantome = emprise.Emprise;
                return true;
            }
            if (entree.terrain > 0)
            {
                var modeleTerrain = Propriete.ModeleDeTerrain(entree.terrain, propriete);
                var modele = modeleTerrain ? modeleTerrain.GetComponent<Deplacable>() : null;
                if (!modele) return false;
                terrainAPoser = entree.terrain;
                rotationFantome = AngleAligne(0f);
                centreFantome = modele.CentreEmprise;
                tailleFantome = modele.Emprise;
                return true;
            }
            if (!entree.element) return false;
            selection = entree.element;
            selectionDuStock = true;
            rotationFantome = AngleAligne(selection.transform.eulerAngles.y);
            centreFantome = selection.CentreEmprise;
            tailleFantome = selection.Emprise;
            return true;
        }

        // ───── Réorganiser : déplacer un élément posé, ou le ranger dans le stock ─────

        public bool ModeRanger => modeRanger;
        public bool TientUnElementPose => selection && !selectionDuStock;
        public string NomTenu => selection ? selection.Nom : null;
        public string RefusRanger => TientUnElementPose ? ZoneRanch.RefusStock(selection) : null;

        // Le bouton « Ranger » : un élément posé en main va dans le stock ; sinon l'option s'active (le prochain clic sur la vue range
        // l'élément visé), et un second clic l'annule.
        public void Ranger()
        {
            frameClicUI = Time.frameCount;
            if (TientUnElementPose)
            {
                if (ZoneRanch.RefusStock(selection) != null) return;
                zone.Stocker(selection);
                Annuler();
                return;
            }
            bool activer = !modeRanger;
            Annuler();
            modeRanger = activer;
        }

        // L'élément sous la souris : le plus petit dont l'emprise la contient.
        static Deplacable ElementSous(Vector3 sol)
        {
            Deplacable survole = null;
            var point = new Vector2(sol.x, sol.z);
            foreach (var element in Deplacable.Tous)
            {
                var r = element.EmpriseActuelle;
                if (r.Contient(point) && (!survole || r.Surface < survole.Emprise.x * survole.Emprise.y)) survole = element;
            }
            return survole;
        }

        // Option « Ranger » : l'élément survolé est entouré en bleu s'il peut aller dans le stock, en rouge sinon (la raison suit la
        // souris) ; un clic le range.
        void SurvolerPourRanger(Vector3 sol, bool clic)
        {
            var survole = ElementSous(sol);
            string refus = survole ? ZoneRanch.RefusStock(survole) : null;
            contour.enabled = survole;
            nomAffiche = !survole ? null : refus == null ? $"Ranger {survole.Nom}" : $"{survole.Nom} : {refus}";
            if (!survole) return;
            Tracer(survole.EmpriseActuelle, refus == null ? CouleurRangerContour : couleurInvalide);
            if (!clic || refus != null) return;
            zone.Stocker(survole);
            Annuler();
        }

        // Rien en main : on montre l'élément sous la souris ; un clic le prend.
        void Survoler(Vector3 sol, bool clic)
        {
            var survole = ElementSous(sol);
            contour.enabled = survole;
            nomAffiche = survole ? survole.Nom : null;
            if (!survole) return;
            Tracer(survole.EmpriseActuelle, couleurSurvol);
            if (!clic) return;
            selection = survole;
            selectionDuStock = false;
            rotationFantome = AngleAligne(survole.transform.eulerAngles.y);
            centreFantome = survole.CentreEmprise;
            tailleFantome = survole.Emprise;
        }

        // Un élément ou un terrain en main : son contour suit la souris ; clic pour poser, [R] pour tourner.
        void Poser(Vector3 sol, bool clic, bool tourner)
        {
            if (beteAPoser > 0) { MettreBete(sol, clic); return; }
            if (tourner) rotationFantome = (rotationFantome + 90f) % 360f;
            var rotation = Quaternion.Euler(0f, rotationFantome, 0f);
            // La souris tient le centre de l'emprise : l'objet est placé en conséquence.
            Vector3 position = sol - rotation * new Vector3(centreFantome.x, 0f, centreFantome.y);
            var rectangle = Deplacable.EmpriseDe(position, rotationFantome, centreFantome, tailleFantome);
            bool valide = EstValide(rectangle);
            nomAffiche = selection ? selection.Nom : grangeAPoser ? Grange.NomAuPC : poulaillerAPoser > 0 ? NomPoulailler(poulaillerAPoser) : $"le pâturage niveau {terrainAPoser}";
            contour.enabled = true;
            Tracer(rectangle, valide ? couleurValide : couleurInvalide);
            var modele = selection ? selection.gameObject
                : grangeAPoser ? (reglages.modeleGrange ? reglages.modeleGrange.gameObject : null)
                : poulaillerAPoser > 0 ? (Propriete.ModeleDePoulailler(poulaillerAPoser, propriete) ? Propriete.ModeleDePoulailler(poulaillerAPoser, propriete).gameObject : null)
                : Propriete.ModeleDeTerrain(terrainAPoser, propriete) ? Propriete.ModeleDeTerrain(terrainAPoser, propriete).gameObject : null;
            apercu.Montrer(modele, position, rotation);
            if (!clic || !valide) return;

            if (selection)
            {
                if (selectionDuStock) zone.Sortir(selection);
                selection.Poser(position, rotationFantome);
            }
            else if (grangeAPoser)
            {
                var grange = Instantiate(reglages.modeleGrange, position, rotation);
                grange.name = NomLibre("Grange");
                grange.MarquerAchetee();
                zone.RetirerGrange();
            }
            else if (poulaillerAPoser > 0)
            {
                var poulailler = Instantiate(Propriete.ModeleDePoulailler(poulaillerAPoser, propriete), position, rotation);
                poulailler.name = NomLibre("Poulailler");
                poulailler.MarquerAchete(poulaillerAPoser);
                zone.RetirerPoulailler(poulaillerAPoser);
            }
            else
            {
                var terrain = Instantiate(Propriete.ModeleDeTerrain(terrainAPoser, propriete), position, rotation);
                terrain.name = NomDeTerrainLibre();
                terrain.MarquerAchete();
                zone.RetirerTerrain(terrainAPoser);
            }
            contour.enabled = false;
            Annuler();
        }

        // Une bête du stock (achetée au marché, 2026-11-29) : le pâturage sous la souris est entouré en vert s'il a de la place, en rouge
        // sinon ; un clic l'y met (à un point au hasard dedans).
        void MettreBete(Vector3 sol, bool clic)
        {
            apercu.Cacher();
            if (beteAPoser > zone.BetesEnAttente.Count) { Annuler(); return; }
            var enStock = zone.BetesEnAttente[beteAPoser - 1];
            var survole = ElementSous(sol);
            var paturage = survole ? survole.GetComponentInChildren<Paturage>() : null;
            if (!paturage || !ZoneRanch.PaturageAuJoueur(paturage))
            {
                contour.enabled = false;
                nomAffiche = enStock.Nom;
                return;
            }
            int dedans = ZoneRanch.BetesDans(paturage);
            bool place = dedans < paturage.CapaciteBetes;
            string nomPaturage = string.IsNullOrEmpty(paturage.NomAffiche) ? survole.Nom : paturage.NomAffiche;
            contour.enabled = true;
            Tracer(survole.EmpriseActuelle, place ? couleurValide : couleurInvalide);
            nomAffiche = place ? $"Mettre dans {nomPaturage} ({dedans}/{paturage.CapaciteBetes})" : $"{nomPaturage} : plus de place";
            if (!clic || !place) return;
            var sexe = (Bovin.Sexe)enStock.sexe;
            var modele = reglages.modeleBovin.ModelePour(sexe) ?? reglages.modeleBovin;
            var bete = Instantiate(modele, paturage.PointAleatoire(), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            bete.PreparerAchatAuPaturage(sexe, enStock.veau, paturage);
            zone.RetirerBete(beteAPoser - 1);
            contour.enabled = false;
            Annuler();
        }

        // Dans la propriété, sans chevaucher un autre élément (se toucher est permis).
        bool EstValide(EmpriseOrientee rectangle)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector2 coin = rectangle.Coin(i);
                if (!zone.Contient(new Vector3(coin.x, 0f, coin.y))) return false;
            }
            foreach (var autre in Deplacable.Tous)
                if (autre != selection && autre.EmpriseActuelle.Chevauche(rectangle, 0.1f)) return false;
            return true;
        }

        // L'angle le plus proche, par quarts de tour, de l'axe de la propriété.
        float AngleAligne(float angle)
        {
            float axe = zone ? zone.transform.eulerAngles.y : 0f;
            return axe + Mathf.Round((angle - axe) / 90f) * 90f;
        }

        // Le nom de ce qu'on survole (ou de ce qu'on déplace), juste à côté de la souris.
        string nomAffiche;

        void Etiqueter(Vector2 souris)
        {
            bool visible = !string.IsNullOrEmpty(nomAffiche) && !(EventSystem.current && EventSystem.current.IsPointerOverGameObject());
            if (etiquette.gameObject.activeSelf != visible) etiquette.gameObject.SetActive(visible);
            if (!visible) return;
            etiquette.transform.SetAsLastSibling();
            KitPC.Ecrire(etiquette, char.ToUpper(nomAffiche[0]) + nomAffiche.Substring(1));
            var canvas = (RectTransform)etiquette.rectTransform.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, souris, null, out var point);
            etiquette.rectTransform.localPosition = point + new Vector2(18f, -12f);
        }

        void Tracer(EmpriseOrientee rectangle, Color couleur)
        {
            const float y = 0.4f;
            contour.positionCount = 4;
            contour.loop = true;
            var coins = new Vector3[4];
            for (int i = 0; i < 4; i++)
            {
                Vector2 coin = rectangle.Coin(i);
                coins[i] = new Vector3(coin.x, y, coin.y);
            }
            contour.SetPositions(coins);
            contour.material.color = couleur;
        }

        static string NomPoulailler(int rang) => rang == 1 ? "le petit poulailler" : rang == 2 ? "le poulailler moyen" : "le grand poulailler";

        static string NomLibre(string base_)
        {
            int numero = 1;
            while (GameObject.Find(base_ + numero)) numero++;
            return base_ + numero;
        }

        internal static string NomDeTerrainLibre()
        {
            int numero = 1;
            while (GameObject.Find("Terrain" + numero)) numero++;
            return "Terrain" + numero;
        }

        // ───── La caméra de la vue iso : un point visé au sol et une distance ; inclinée, de biais par rapport à la propriété ─────

        Vector3 focus;
        float distance;
        // Là où elle glisse en douceur (null : nulle part).
        Vector3? focusVoulu;
        float? distanceVoulue;

        // Le lacet de la vue (degrés autour de la verticale) : celui de base (de biais sur la propriété) à chaque ouverture ; le clic droit le
        // tourne ; un cadrage peut le changer en douceur (lacetVoulu : face à une zone). Et ce qu'a glissé la souris pendant le clic droit.
        float lacet, glisseDroit;
        float? lacetVoulu;
        public float LacetDeBase => (zone ? zone.transform.eulerAngles.y : 0f) + angleVue;

        Quaternion RotationVue => Quaternion.Euler(inclinaisonVue, lacet, 0f);

        void PlacerCamera()
        {
            var rotation = RotationVue;
            cameraVue.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * distance, rotation);
        }

        // La caméra au-dessus de ce point, assez loin pour voir « taille » mètres (elle y glisse). « partCachee » : la part de la vue
        // cachée à droite par un panneau (0 à 1) ; ce qu'on cadre se met au milieu de ce qui reste, et la taille vaut pour cette partie.
        // « lacetCible » : le lacet où tourne la vue (null : il ne change pas).
        public void CadrerSur(Vector3 centre, float taille, float partCachee = 0f, float? lacetCible = null)
        {
            if (lacetCible.HasValue) lacetVoulu = lacetCible.Value;
            var camera = CameraVue;
            float demi = Mathf.Tan((camera ? camera.fieldOfView : 60f) * 0.5f * Mathf.Deg2Rad);
            float aspect = (camera ? Mathf.Max(0.5f, camera.aspect) : 1.7f) * (1f - Mathf.Clamp(partCachee, 0f, 0.8f));
            // la vue (sa partie libre) montre « taille » mètres sur sa plus petite dimension, avec de la marge
            float d = Mathf.Clamp(taille * 0.55f / (demi * Mathf.Min(1f, aspect * 0.75f)), DistanceMin, DistanceMax);
            // décalé vers la droite : le point cadré apparaît au milieu de la partie libre, à gauche du panneau
            float largeurVue = 2f * d * demi * (camera ? camera.aspect : 1.7f);
            Vector3 droite = Quaternion.Euler(0f, lacetVoulu ?? lacet, 0f) * Vector3.right;
            Vector3 point = new Vector3(centre.x, 0f, centre.z) + droite * (largeurVue * Mathf.Clamp(partCachee, 0f, 0.8f) * 0.5f);
            focusVoulu = point;
            distanceVoulue = d;
        }

        public void CadrerPropriete() => CadrerSur(zone.transform.position, Mathf.Max(zone.Taille.x, zone.Taille.y));

        // Clic molette maintenu : on « attrape » le sol et la vue suit la souris. La molette zoome là où on regarde (sauf au-dessus de
        // l'interface).
        void DeplacerVue(Mouse souris)
        {
            if (souris.middleButton.isPressed) { focusVoulu = null; distanceVoulue = null; }
            // clic droit maintenu : la vue tourne de gauche à droite autour du point regardé
            if (souris.rightButton.isPressed && Mathf.Abs(souris.delta.ReadValue().x) > 0.01f)
            {
                lacetVoulu = null;
                lacet = Mathf.Repeat(lacet + souris.delta.ReadValue().x * vitesseRotation, 360f);
            }
            else if (lacetVoulu.HasValue)
            {
                lacet = Mathf.LerpAngle(lacet, lacetVoulu.Value, 1f - Mathf.Exp(-7f * Time.unscaledDeltaTime));
                if (Mathf.Abs(Mathf.DeltaAngle(lacet, lacetVoulu.Value)) < 0.05f) { lacet = lacetVoulu.Value; lacetVoulu = null; }
            }
            float k = 1f - Mathf.Exp(-7f * Time.unscaledDeltaTime);
            if (focusVoulu.HasValue)
            {
                focus = Vector3.Lerp(focus, focusVoulu.Value, k);
                if ((focus - focusVoulu.Value).sqrMagnitude < 0.0004f) { focus = focusVoulu.Value; focusVoulu = null; }
            }
            var camera = CameraVue;
            if (souris.middleButton.isPressed)
            {
                float metresParPixel = 2f * distance * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1f, camera.pixelHeight);
                Vector2 glisse = souris.delta.ReadValue();
                var rotation = RotationVue;
                Vector3 droite = rotation * Vector3.right, avant = Vector3.ProjectOnPlane(rotation * Vector3.forward, Vector3.up).normalized;
                focus -= (droite * glisse.x + avant * glisse.y / Mathf.Max(0.3f, Mathf.Sin(inclinaisonVue * Mathf.Deg2Rad))) * metresParPixel;
            }
            // (hors de l'écran du moniteur, la molette ne zoome pas)
            bool surUI = !ecran.ContenuEcran().Contains(souris.position.ReadValue()) || (EventSystem.current && EventSystem.current.IsPointerOverGameObject());
            float minimum = DistanceMin, maximum = DistanceMax;
            if (!surUI)
            {
                float brut = souris.scroll.ReadValue().y;
                float crans = Mathf.Abs(brut) >= 60f ? brut / 120f : brut;
                if (Mathf.Abs(crans) > 0.001f)
                {
                    distanceVoulue = Mathf.Clamp((distanceVoulue ?? distance) * Mathf.Pow(facteurZoom, crans), minimum, maximum);
                    zoomSouris = true;
                }
            }
            if (distanceVoulue.HasValue)
            {
                // en zoomant à la molette, le point du sol sous la souris reste sous la souris
                Vector2 ecranSouris = souris.position.ReadValue() - cadreVue.min;
                Vector3 avant = default;
                bool garder = zoomSouris && SolSous(camera, ecranSouris, out avant);
                float cible = distanceVoulue.Value;
                distance = Mathf.Abs(cible - distance) < 0.02f ? cible : Mathf.Lerp(distance, cible, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
                PlacerCamera();
                if (garder && SolSous(camera, ecranSouris, out var apres)) focus += new Vector3(avant.x - apres.x, 0f, avant.z - apres.z);
                if (Mathf.Approximately(distance, cible)) { distanceVoulue = null; zoomSouris = false; }
            }
            PlacerCamera();
        }

        bool zoomSouris;

        // La caméra de la vue au plus près (mètres) : 6 jusqu'au 2026-11-22, puis 3,5 (« un plan plus proche »).
        const float DistanceMin = 3.5f;

        // La distance la plus loin : celle qui cadre toute la propriété (avec un peu de marge), dans « limitesHauteur ».
        float DistanceMax
        {
            get
            {
                var camera = CameraVue;
                if (!zone || !camera) return limitesHauteur.y;
                float demi = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
                float cadre = Mathf.Max(zone.Taille.x, zone.Taille.y) * 0.62f / (demi * Mathf.Min(1f, camera.aspect * 0.75f));
                return Mathf.Clamp(cadre * margeDezoom, limitesHauteur.x, limitesHauteur.y);
            }
        }

        // Le point du sol (y = 0) sous ce point de l'écran.
        static bool SolSous(Camera camera, Vector2 ecran, out Vector3 point)
        {
            Ray rayon = camera.ScreenPointToRay(ecran);
            point = default;
            if (Mathf.Abs(rayon.direction.y) < 0.0001f) return false;
            float t = -rayon.origin.y / rayon.direction.y;
            if (t <= 0f) return false;
            point = rayon.origin + rayon.direction * t;
            return true;
        }
    }
}
