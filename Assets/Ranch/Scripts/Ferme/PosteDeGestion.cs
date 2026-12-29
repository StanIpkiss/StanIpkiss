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
    public partial class PosteDeGestion : MonoBehaviour, IInteractif
    {
        [Tooltip("La propriété du joueur : la vue s'ouvre sur elle, et sa limite y est tracée.")]
        [SerializeField] ZoneRanch zone;
        // La propriété que gère ce PC (ProprietesJoueur : où livrer).
        public ZoneRanch Zone => zone;
        [SerializeField] ReglagesRanch reglages;

        // (2026-12-02) Un PC posé EN JEU (la maison d'un terrain acheté aux Fox, TerrainAVendre) : sa propriété et l'étiquette de survol
        // (celle d'un autre PC de la scène : un seul PC est ouvert à la fois). À appeler avant son Awake (instance sous un parent inactif).
        public void Brancher(ZoneRanch propriete, TMP_Text etiquetteSurvol)
        {
            zone = propriete;
            if (etiquetteSurvol) etiquette = etiquetteSurvol;
            if (!reglages) reglages = ReglagesRanch.Charges;
        }
        public TMP_Text Etiquette => etiquette;
        [Tooltip("Distance de la caméra (en mètres) quand la vue iso s'ouvre.")]
        [SerializeField] float hauteurDepart = 55f;
        [Tooltip("Une propriété plus grande que ça (m) ne tient pas dans la vue : elle s'ouvre autour du PC, sur cette largeur.")]
        [SerializeField] float vueDepartMax = 70f;
        [Tooltip("Distance de la caméra au plus près et au plus loin (vue iso).")]
        [SerializeField] Vector2 limitesHauteur = new Vector2(20f, 90f);
        [Tooltip("Zoom à la molette : ce que change un cran, en % de la distance (plus grand = zoom plus rapide).")]
        [SerializeField, Range(1f, 30f)] float zoomParCran = 9f;
        [Tooltip("Douceur du zoom (plus petit = plus doux).")]
        [SerializeField, Range(2f, 30f)] float reactiviteZoom = 8f;
        [Tooltip("Dézoom maximal : la caméra ne recule pas plus loin que cette fois la distance qui cadre toute la propriété (1 : juste la propriété).")]
        [SerializeField, Range(1f, 3f)] float margeDezoom = 1.3f;
        [Tooltip("Vue iso : inclinaison de la caméra vers le sol (90 : vue de dessus).")]
        [SerializeField, Range(30f, 80f)] float inclinaisonVue = 50f;
        [Tooltip("Vue iso : la caméra regarde la propriété de biais (degrés par rapport à son axe).")]
        [SerializeField, Range(0f, 90f)] float angleVue = 45f;
        [Header("Naviguer dans la vue")]
        [Tooltip("Glisser la vue (clic gauche ou molette maintenus) : 1 = le sol suit exactement la souris, plus petit = plus lent.")]
        [SerializeField, Range(0.1f, 2f)] float vitesseGlisse = 0.6f;
        [Tooltip("Tourner la vue (clic droit maintenu) : degrés par pixel.")]
        [SerializeField, Range(0.02f, 1f)] float vitesseTour = 0.18f;
        [Tooltip("Douceur quand on glisse ou tourne la vue (plus petit = plus doux, avec plus de retard sur la souris).")]
        [SerializeField, Range(3f, 40f)] float reactiviteSouris = 14f;
        [Tooltip("Vitesse à laquelle la vue se recentre sur l'élément cliqué (plus petit = plus lent).")]
        [SerializeField, Range(1f, 20f)] float vitesseRecentrage = 6f;
        [Tooltip("Vitesse à laquelle ce qu'on tient rejoint la souris et tourne avec [R] (plus petit = plus doux).")]
        [SerializeField, Range(5f, 60f)] float reactiviteApercu = 20f;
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

        [Header("Poser contre une clôture (pâturages à la clôture)")]
        [Tooltip("Un pâturage tenu à moins de tant de mètres d'un autre se colle à lui (0 : jamais).")]
        [SerializeField, Range(0f, 10f)] float aimantCloture = 3.5f;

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
        int terrainAPoser;
        int poulaillerAPoser;
        // un bâtiment acheté à poser (grange, écurie, carrière… : la table de BatimentAchete) ; null : aucun
        TypeBatiment? batimentAPoser;
        // la bête du stock à mettre dans un pâturage (son rang dans ZoneRanch.BetesEnAttente + 1 ; 0 : aucune)
        int beteAPoser;
        // (2026-12-02) le cheval du stock à mettre dans une écurie (son rang dans ZoneRanch.ChevauxEnAttente + 1 ; 0 : aucun)
        int chevalAPoser;
        // (2026-12-07) le stock de foin à verser dans une grange (son rang dans ZoneRanch.FoinEnAttente + 1 ; 0 : aucun)
        int foinAPoser;
        float rotationFantome;
        Vector2 centreFantome, tailleFantome;
        // L'aperçu de ce qu'on pose, à sa future place.
        readonly Fantome apercu = new Fantome();

        public bool Ouvert => mains;
        // Le joueur a ouvert ce PC au moins une fois (pour le tutoriel : « regarder le PC »).
        public bool AEteOuvert { get; private set; }
        bool EnPose => selection || terrainAPoser > 0 || poulaillerAPoser > 0 || batimentAPoser.HasValue || beteAPoser > 0 || chevalAPoser > 0 || foinAPoser > 0 || constructionAPoser;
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

        // Les PC actifs de la scène (audit 2026-12-02 : ZoneRanch les cherchait dans la scène à chaque appel, plusieurs fois par image).
        static readonly List<PosteDeGestion> actifs = new List<PosteDeGestion>();
        public static IReadOnlyList<PosteDeGestion> Actifs => actifs;
        void OnEnable() { if (!actifs.Contains(this)) actifs.Add(this); }
        void OnDisable() => actifs.Remove(this);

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
            // (la tête du joueur, qui suit une maison déplacée, plutôt que la place de départ de la caméra : 2026-12-08)
            Vector3 tete = parentCamera ? parentCamera.TransformPoint(positionCamera) : departCamera;
            if (Vector3.Dot(face, tete - dalle.position) < 0f) face = -face;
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
            if (!dalle) return;
            var camera = cameraJoueur.GetComponent<Camera>();
            if (approche >= 1f)
            {
                // (2026-12-08, Benjamin : « au moment où j'ai posé ma cabane, ça me sort du PC et je ne peux plus jouer ») : la maison du PC
                // déplacée depuis le PC emmène l'écran ; la caméra (détachée du joueur) restait à l'ancienne place, l'appli se dessinait en
                // tout petit dans le moniteur, impossible à fermer. Elle suit maintenant l'écran tant que le PC est ouvert.
                PoseDevantLeMoniteur(camera, out var ici, out var sens);
                if ((cameraJoueur.position - ici).sqrMagnitude > 1e-6f) cameraJoueur.SetPositionAndRotation(ici, sens);
                return;
            }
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
            // (2026-12-02) le stock de toutes ses propriétés vient dans ce PC (ZoneRanch.ReprendreStock)
            if (ZoneRanch.EstAuJoueur(zone)) ZoneRanch.RassemblerStockDans(zone);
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
            focus = CentreDeDepart;
            hauteurVuePrete = false;   // (la hauteur du sol est reprise d'un coup à l'ouverture)
            lacet = LacetDeBase;
            lacetVoulu = null;
            distance = Mathf.Clamp(hauteurDepart, limitesHauteur.x, DistanceMax);
            focusVoulu = null;
            distanceVoulue = null;
            PlacerCamera();

            if (!ecran) ecran = EcranPC.Creer(CanvasDuPC(), this);
            mode = ModePC.Ecran;
            ecran.Ouvrir();
            // (2026-12-08) le PC s'ouvre sur le ranch : la vue, le stock à gauche
            OuvrirRanch();
            if (ecran.MontrerLaLivraison()) RevenirEcran();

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
            SuivreForet(false);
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
            batimentAPoser = null;
            beteAPoser = 0;
            chevalAPoser = 0;
            foinAPoser = 0;
            selectionDuStock = false;
            aVendre = null;
            stockAVendre = null;
            menu = null;
            menuTravail = null;
            constructionAPoser = null;
            apercu.Cacher();
            apercuPret = false;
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
            if (entree.objet > 0) { PrendreDuStock(entree.objet - 1); return; }
            Annuler();
            if (!PreparerPose(entree)) return;
            // (2026-12-08) on reste sur le ranch : l'objet suit la souris dans la vue
            mode = ModePC.Reorganiser;
            zone.Afficher(true);
        }

        // Le bandeau « Annuler » : ce qu'on pose ou déplace est lâché.
        // (2026-12-08, Benjamin : « on peut pas faire retour quand on sélectionne un objet ») : un déplacement lancé depuis le menu d'un
        // élément revient à ce menu.
        public void AnnulerPose()
        {
            frameClicUI = Time.frameCount;
            var retour = selection && !selectionDuStock ? selection : null;
            Annuler();
            contour.enabled = false;
            if (retour && retour.gameObject.activeInHierarchy) { menu = retour; RecentrerSur(retour); }
        }

        // (2026-12-08) Un objet rendu par un pâturage revendu (abreuvoir, grand râtelier) : il va dans l'inventaire, s'il y a de la place.
        void PrendreDuStock(int index)
        {
            frameClicUI = Time.frameCount;
            if (index < 0 || index >= zone.ObjetsEnAttente.Count) return;
            var inventaire = mains ? mains.Inventaire : null;
            if (!inventaire) return;
            var o = zone.ObjetsEnAttente[index];
            if (!inventaire.Ajouter(new ObjetAPoser(o.type, o.niveau)))
            {
                SonsInterface.Sons.commun.refus.Jouer();
                inventaire.Annoncer("Inventaire plein");
                return;
            }
            zone.RetirerObjet(index);
        }

        // ───── LE RANCH (2026-12-08, Benjamin : « un seul endroit où on peut organiser le terrain », « et une option pour les vendre » ;
        // plan validé) : le PC s'ouvre sur la vue du ranch (mode Reorganiser), le stock en colonne à gauche (EcranPC). Un clic sur un
        // élément posé ouvre SON MENU à côté de lui : Déplacer, Ranger au stock, Vendre (Revente.Prix : grisé avec la raison). Vendre ouvre
        // la confirmation « Vendre … pour … $ ? » ; une chose du stock achetée et pas posée se vend aussi (ProposerVente). ─────

        // La part de la vue cachée à gauche par la colonne du stock (pour cadrer au milieu de ce qui reste).
        const float PartColonneStock = 0.27f;
        // Celle que prend le menu d'un élément, à sa droite (EcranPC : 250 points et ses marges, sur 1048).
        const float PartMenu = 0.26f;

        Deplacable aVendre;
        EntreeStock? stockAVendre;
        Deplacable menu;

        // (2026-12-29, le ranch unique : 290 × 140 m) une propriété trop grande pour la vue s'ouvre sur la maison, pas sur son milieu, en pleine forêt.
        float TailleZone => Mathf.Max(zone.Taille.x, zone.Taille.y);
        bool TropGrande => TailleZone > vueDepartMax * 1.5f;
        Vector3 CentreDeDepart => TropGrande ? transform.position : zone.transform.position;

        public void OuvrirRanch()
        {
            Annuler();
            mode = ModePC.Reorganiser;
            zone.Afficher(true);
            lacetVoulu = null;
            CadrerSur(CentreDeDepart, Mathf.Min(TailleZone, TropGrande ? vueDepartMax : TailleZone), -PartColonneStock);
        }

        // L'élément dont le menu est ouvert (null : aucun), et la place qu'il prend dans la vue (pixels de l'écran du jeu) : le menu le suit
        // quand la vue bouge.
        public Deplacable ElementDuMenu => menu;
        public Rect PlaceDuMenu
        {
            get
            {
                var r = menu ? menu.EmpriseActuelle : menuTravail.Emprise;
                Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
                for (int i = 0; i < 4; i++)
                {
                    var p = SurEcran(r.Coin(i));
                    min = Vector2.Min(min, p);
                    max = Vector2.Max(max, p);
                }
                return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }
        }

        // Un point du terrain (x, z), au sol, en pixels de l'écran du jeu.
        Vector2 SurEcran(Vector2 p)
        {
            var monde = new Vector3(p.x, 0f, p.y);
            monde.y = HauteurSol(monde);
            return (Vector2)cameraVue.WorldToScreenPoint(monde) + cadreVue.min;
        }

        // Le menu se ferme quand son élément sort de la partie visible de la vue (pas pendant que la vue se recentre sur lui).
        void FermerMenuHorsVue()
        {
            if (!MenuOuvert || (focusVoulu.HasValue && !glisseVue)) return;
            var libre = cadreVue;
            libre.xMin += cadreVue.width * PartColonneStock;
            if (libre.Contains(SurEcran((menu ? menu.EmpriseActuelle : menuTravail.Emprise).centre))) return;
            menu = null;
            menuTravail = null;
        }

        public void FermerMenu()
        {
            frameClicUI = Time.frameCount;
            menu = null;
            menuTravail = null;
        }

        public void DeplacerDepuisMenu()
        {
            frameClicUI = Time.frameCount;
            if (!menu) return;
            var element = menu;
            Annuler();
            selection = element;
            selectionDuStock = false;
            rotationFantome = AngleAligne(element.transform.eulerAngles.y);
            centreFantome = element.CentreEmprise;
            tailleFantome = element.Emprise;
            if (element.TryGetComponent<PaturageCloture>(out var enclos)) enclos.MontrerEntiere();   // (l'aperçu, avec toute sa clôture)
        }

        public void RangerDepuisMenu()
        {
            frameClicUI = Time.frameCount;
            if (!menu || ZoneRanch.RefusStock(menu) != null) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            zone.Stocker(menu);
            menu = null;
            contour.enabled = false;
        }

        public void VendreDepuisMenu()
        {
            frameClicUI = Time.frameCount;
            if (!menu) return;
            Revente.Prix(menu, out var refus);
            if (refus != null) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            aVendre = menu;
            stockAVendre = null;
            menu = null;
        }

        // Ce qui attend la confirmation, en une question (null : rien).
        public string QuestionVente
        {
            get
            {
                if (aVendre) return $"Vendre {aVendre.Nom} pour {Revente.Prix(aVendre, out _)} $ ?";
                if (stockAVendre.HasValue)
                {
                    Decrire(stockAVendre.Value, out var nom, out _, out _, out _);
                    return $"Vendre : {nom} pour {Revente.PrixEnStock(stockAVendre.Value)} $ ?";
                }
                return null;
            }
        }

        // Une chose du stock (achetée, pas encore posée) : la confirmation s'ouvre.
        public void ProposerVente(EntreeStock entree)
        {
            frameClicUI = Time.frameCount;
            aVendre = null;
            stockAVendre = entree;
        }

        public void ConfirmerVente()
        {
            frameClicUI = Time.frameCount;
            bool vendu = aVendre ? Revente.Vendre(aVendre, zone) : stockAVendre.HasValue && Revente.VendreEnStock(stockAVendre.Value, zone);
            if (vendu) SonsInterface.Sons.commun.clic.Jouer();
            else SonsInterface.Sons.commun.refus.Jouer();
            AnnulerVente();
        }

        public void AnnulerVente()
        {
            frameClicUI = Time.frameCount;
            aVendre = null;
            stockAVendre = null;
        }

        // Déplacer ou ranger les éléments déjà posés : le ranch (même chose, gardé pour les appels existants).
        public void Reorganiser() => OuvrirRanch();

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
            // (2026-12-22, Benjamin : « beaucoup trop rapide ») le chemin du curseur à l'écran, pas `delta` : lui compte les pas bruts de la
            // souris, qui dépendent de son réglage (dpi) et vont plus vite que le curseur
            glisseSouris = Vector2.zero;
            if (souris != null)
            {
                Vector2 ici = souris.position.ReadValue();
                if (frameSouris == Time.frameCount - 1) glisseSouris = ici - derniereSouris;
                derniereSouris = ici;
                frameSouris = Time.frameCount;
            }
            // le clic droit maintenu tourne la vue ; un clic droit court (sans glisser) fait comme Échap
            if (souris != null && souris.rightButton.wasPressedThisFrame) glisseDroit = 0f;
            if (souris != null && souris.rightButton.isPressed) glisseDroit += Mathf.Abs(glisseSouris.x) + Mathf.Abs(glisseSouris.y);
            bool clicDroit = souris != null && souris.rightButton.wasReleasedThisFrame && glisseDroit < 6f;
            bool quitter = clavier != null && clavier[toucheQuitter].wasPressedThisFrame;
            if (Time.frameCount != frameOuverture)
            {
                // une vente à confirmer : Échap (ou clic droit) l'annule d'abord
                if ((echap || clicDroit) && QuestionVente != null) AnnulerVente();
                else if (mode == ModePC.Ecran || mode == ModePC.Reorganiser)
                {
                    // le ranch : d'abord ce qu'on pose ou déplace, puis le menu ouvert, puis le PC se ferme (Échap ; le clic droit ne ferme pas)
                    if ((echap || clicDroit) && EnPose) AnnulerPose();
                    else if ((echap || clicDroit) && MenuOuvert) FermerMenu();
                    else if (echap || (quitter && !EnPose)) { if (!ecran || !ecran.Retenir()) Fermer(); return; }
                }
                else if (echap || clicDroit)
                {
                    // les tâches d'un salarié : d'abord le choix en cours, puis retour aux Salariés
                    if (mode == ModePC.Taches && ecran.Taches.Echap()) { }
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
            SuivreForet(vue);
            if (!vue || souris == null) return;
            var cadre = ecran.ContenuEcran();
            PreparerImageVue(cadre);
            bool surUI = !cadre.Contains(souris.position.ReadValue()) || (EventSystem.current && EventSystem.current.IsPointerOverGameObject());
            // sur le ranch, le clic gauche maintenu glisse la vue ; un clic court (sans glisser) agit, au relâchement
            bool ranch = mode != ModePC.Taches;
            if (souris.leftButton.wasPressedThisFrame) { gaucheDansVue = !surUI && QuestionVente == null; glisseGauche = 0f; }
            if (souris.leftButton.isPressed) glisseGauche += Mathf.Abs(glisseSouris.x) + Mathf.Abs(glisseSouris.y);
            bool court = glisseGauche < SeuilGlisse;
            DeplacerVue(souris, surUI, ranch && gaucheDansVue && souris.leftButton.isPressed && !court);
            FermerMenuHorsVue();

            // Le point du sol sous la souris (arrondi au demi-mètre) ; hors de l'écran du moniteur, la souris ne vise rien.
            var camera = CameraVue;
            Vector2 positionSouris = souris.position.ReadValue();
            // (2026-12-02, Benjamin : « ce que j'ajoute dans mon terrain passe sous le sol, mon terrain est sur une pente ») : le vrai relief,
            // plus le plan y = 0
            Ray rayon = camera.ScreenPointToRay(positionSouris - cadreVue.min);
            SolSous(camera, positionSouris - cadreVue.min, out Vector3 solExact);
            Vector3 sol = new Vector3(Mathf.Round(solExact.x * 2f) / 2f, 0f, Mathf.Round(solExact.z * 2f) / 2f);
            sol.y = HauteurSol(sol);
            bool appui = ranch ? souris.leftButton.wasReleasedThisFrame && gaucheDansVue && court : souris.leftButton.wasPressedThisFrame;
            bool clic = appui && !surUI && Time.frameCount != frameClicUI && QuestionVente == null;

            switch (mode)
            {
                case ModePC.Poser:
                case ModePC.Reorganiser:
                    if (EnPose) Poser(sol, clic, clavier != null && clavier[toucheTourner].wasPressedThisFrame);
                    else Survoler(sol, clic, surUI || glisseVue);
                    ecran.PlacerMenu();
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

        // Une chose du stock : un terrain acheté (son niveau), un poulailler acheté (son rang), un bâtiment acheté (son type), une bête, un
        // cheval, ou un élément rangé.
        public struct EntreeStock
        {
            public int terrain;
            public int poulailler;
            public TypeBatiment? batiment;   // (audit 2026-12-02 : grange, écurie, carrière… ; null : pas un bâtiment acheté)
            public int bete;   // rang dans ZoneRanch.BetesEnAttente + 1 (0 : pas une bête)
            public int cheval;   // (2026-12-02) rang dans ZoneRanch.ChevauxEnAttente + 1 (0 : pas un cheval)
            public int foin;   // (2026-12-07) rang dans ZoneRanch.FoinEnAttente + 1 (0 : pas du foin)
            public int objet;   // (2026-12-08) rang dans ZoneRanch.ObjetsEnAttente + 1 (0 : pas un objet rendu par un pâturage revendu)
            public Deplacable element;
        }

        public List<EntreeStock> Stock()
        {
            var liste = new List<EntreeStock>();
            foreach (int niveau in zone.TerrainsEnAttente) liste.Add(new EntreeStock { terrain = niveau });
            foreach (int rang in zone.PoulaillersEnAttente) liste.Add(new EntreeStock { poulailler = rang });
            foreach (var fiche in BatimentAchete.Fiches)
                for (int i = 0; i < zone.BatimentsEnAttente(fiche.type); i++) liste.Add(new EntreeStock { batiment = fiche.type });
            for (int i = 0; i < zone.BetesEnAttente.Count; i++) liste.Add(new EntreeStock { bete = i + 1 });
            for (int i = 0; i < zone.ChevauxEnAttente.Count; i++) liste.Add(new EntreeStock { cheval = i + 1 });
            for (int i = 0; i < zone.FoinEnAttente.Count; i++) liste.Add(new EntreeStock { foin = i + 1 });
            for (int i = 0; i < zone.ObjetsEnAttente.Count; i++) liste.Add(new EntreeStock { objet = i + 1 });
            foreach (var element in zone.ElementsEnStock) liste.Add(new EntreeStock { element = element });
            return liste;
        }

        // Son nom, sa description, son image et sa catégorie (pour l'onglet Stock).
        public void Decrire(EntreeStock entree, out string nom, out string description, out Sprite image, out string categorie)
        {
            if (entree.objet > 0 && entree.objet <= zone.ObjetsEnAttente.Count)
            {
                var o = zone.ObjetsEnAttente[entree.objet - 1];
                var inventaire = mains ? mains.Inventaire : FindAnyObjectByType<InventaireJoueur>();
                image = inventaire ? inventaire.ImageDe(o.type) : null;
                string n = ObjetAPoser.Nom(o.type, o.niveau);
                nom = char.ToUpper(n[0]) + n.Substring(1);
                description = "";
                categorie = "Nourrir";
            }
            else if (entree.cheval > 0 && entree.cheval <= zone.ChevauxEnAttente.Count)
            {
                var s = zone.ChevauxEnAttente[entree.cheval - 1];
                image = null;
                nom = s.nom;
                description = EleveurChevaux.NomRace((RaceCheval)s.race);
                categorie = "Chevaux";
            }
            else if (entree.foin > 0 && entree.foin <= zone.FoinEnAttente.Count)
            {
                var s = zone.FoinEnAttente[entree.foin - 1];
                image = reglages.imageGrange;
                nom = s.Nom;
                description = $"Quantité : {s.quantite:0}";
                categorie = "Foin";
            }
            else if (entree.bete > 0 && entree.bete <= zone.BetesEnAttente.Count)
            {
                image = null;
                nom = zone.BetesEnAttente[entree.bete - 1].Nom;
                description = "";
                categorie = "Bêtes";
            }
            else if (entree.batiment.HasValue && BatimentAchete.FicheDe(entree.batiment.Value) != null)
            {
                var fiche = BatimentAchete.FicheDe(entree.batiment.Value);
                image = fiche.Image(reglages);
                nom = fiche.nom;
                description = fiche.description;
                categorie = fiche.categorie;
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
            if (entree.cheval > 0)
            {
                if (entree.cheval > zone.ChevauxEnAttente.Count || !reglages.modeleCheval) return false;
                chevalAPoser = entree.cheval;
                return true;
            }
            if (entree.foin > 0)
            {
                if (entree.foin > zone.FoinEnAttente.Count) return false;
                foinAPoser = entree.foin;
                return true;
            }
            if (entree.bete > 0)
            {
                if (entree.bete > zone.BetesEnAttente.Count || !reglages.modeleBovin) return false;
                beteAPoser = entree.bete;
                return true;
            }
            if (entree.batiment.HasValue)
            {
                var modeleBatiment = BatimentAchete.FicheDe(entree.batiment.Value)?.Modele(reglages);
                if (!modeleBatiment) return false;
                Deplacable.EmpriseDe(modeleBatiment, out var centreBatiment, out var tailleBatiment);
                if (modeleBatiment.TryGetComponent<Deplacable>(out var place)) { centreBatiment = place.CentreEmprise; tailleBatiment = place.Emprise; }   // (le support à foin a la sienne)
                batimentAPoser = entree.batiment.Value;
                rotationFantome = AngleAligne(0f);
                centreFantome = centreBatiment;
                tailleFantome = tailleBatiment;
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

        // ───── Le ranch : l'élément sous la souris, son menu ─────

        public bool TientUnElementPose => selection && !selectionDuStock;
        public bool EnTrainDePoser => EnPose;
        public string NomTenu => selection ? selection.Nom : constructionAPoser ? constructionAPoser.nom : null;
        // Ce qu'on tient se tourne avec cette touche (pas une bête, un cheval ou du foin).
        public bool PeutTourner => EnPose && beteAPoser == 0 && chevalAPoser == 0 && foinAPoser == 0;
        public string ToucheTourner => toucheTourner.ToString();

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

        // Rien en main : l'élément sous la souris est entouré, son nom suit la souris ; un clic ouvre son menu et recentre la vue sur lui (un
        // clic à côté le ferme).
        // Le menu ouvert, son élément reste entouré (couleur du survol) tant qu'on ne survole rien d'autre.
        void Survoler(Vector3 sol, bool clic, bool surUI)
        {
            if (menu && !menu.isActiveAndEnabled) menu = null;   // (vendu, rangé)
            if (SurvolerForet(sol, clic, surUI)) return;   // (un morceau de forêt, un chantier : PosteForet)
            var survole = surUI ? null : ElementSous(sol);
            var montre = survole ? survole : menu;
            contour.enabled = montre;
            nomAffiche = survole && survole != menu ? survole.Nom : null;
            if (montre) Tracer(montre.EmpriseActuelle, montre == menu ? CouleurMenu : couleurSurvol);
            if (!clic) return;
            menu = survole;
            if (menu) RecentrerSur(menu);
        }

        static readonly Color CouleurMenu = new Color(1f, 0.82f, 0.3f);

        // L'aperçu rejoint sa place et son angle en douceur (le contour, lui, montre tout de suite la vraie place).
        bool apercuPret;
        Vector3 centreApercu;
        float angleApercu;

        void MontrerApercu(GameObject modele, Vector3 position, float angle)
        {
            var decalage = new Vector3(centreFantome.x, 0f, centreFantome.y);
            Vector3 centre = position + Quaternion.Euler(0f, angle, 0f) * decalage;
            float k = apercuPret ? 1f - Mathf.Exp(-reactiviteApercu * Time.unscaledDeltaTime) : 1f;
            centreApercu = Vector3.Lerp(centreApercu, centre, k);
            angleApercu = Mathf.LerpAngle(angleApercu, angle, k);
            apercuPret = true;
            var rotation = Quaternion.Euler(0f, angleApercu, 0f);
            apercu.Montrer(modele, centreApercu - rotation * decalage, rotation);
        }

        // Un élément ou un terrain en main : son contour suit la souris ; clic pour poser, [R] pour tourner.
        void Poser(Vector3 sol, bool clic, bool tourner)
        {
            if (constructionAPoser) { PoserConstruction(sol, clic, tourner); return; }   // (PosteForet)
            if (beteAPoser > 0) { MettreBete(sol, clic); return; }
            if (chevalAPoser > 0) { MettreCheval(sol, clic); return; }
            if (foinAPoser > 0) { MettreFoin(sol, clic); return; }
            if (tourner) rotationFantome = (rotationFantome + 90f) % 360f;
            var ficheBatiment = batimentAPoser.HasValue ? BatimentAchete.FicheDe(batimentAPoser.Value) : null;
            nomAffiche = selection ? selection.Nom : ficheBatiment != null ? ficheBatiment.nomAuPC : poulaillerAPoser > 0 ? NomPoulailler(poulaillerAPoser) : $"le pâturage niveau {terrainAPoser}";
            var modele = selection ? selection.gameObject
                : ficheBatiment != null ? ficheBatiment.Modele(reglages)
                : poulaillerAPoser > 0 ? (Propriete.ModeleDePoulailler(poulaillerAPoser, propriete) ? Propriete.ModeleDePoulailler(poulaillerAPoser, propriete).gameObject : null)
                : Propriete.ModeleDeTerrain(terrainAPoser, propriete) ? Propriete.ModeleDeTerrain(terrainAPoser, propriete).gameObject : null;

            // La souris tient le centre de l'emprise : l'objet est placé en conséquence.
            float angle = rotationFantome;
            Vector3 position = sol - Quaternion.Euler(0f, angle, 0f) * new Vector3(centreFantome.x, 0f, centreFantome.y);
            EmpriseOrientee Ici(Vector3 p, float a) => Deplacable.EmpriseDe(p, a, centreFantome, tailleFantome);
            // (2026-12-22) un pâturage à la clôture se colle à son voisin
            var enclos = modele ? modele.GetComponent<PaturageCloture>() : null;
            if (enclos) PoseCloture.Coller(enclos, selection, position, angle, aimantCloture, p => EstValide(Ici(p, rotationFantome), enclos, p, rotationFantome), out position);
            var rotation = Quaternion.Euler(0f, angle, 0f);
            var rectangle = Ici(position, angle);
            position.y = HauteurDePose(rectangle, new Vector3(rectangle.centre.x, 0f, rectangle.centre.y), out float ecartPente);
            bool valide = EstValide(rectangle, enclos, position, angle);
            contour.enabled = true;
            Tracer(enclos ? enclos.PlaceA(position, angle) : rectangle, valide ? couleurValide : couleurInvalide);
            MontrerApercu(modele, position, angle);
            if (!clic || !valide) return;
            Debug.Log($"Ranch : PC : {nomAffiche} posé à ({position.x:0.0}, {position.y:0.00}, {position.z:0.0}) ; sol sous lui : {ecartPente:0.00} m de différence (le côté bas est au-dessus du sol d'autant).", this);

            if (selection)
            {
                if (selectionDuStock) zone.Sortir(selection);
                selection.Poser(position, angle);
            }
            else if (ficheBatiment != null)
            {
                BatimentAchete.Creer(ficheBatiment.type, reglages, position, rotation, NomLibre(ficheBatiment.nom));
                zone.RetirerBatiment(ficheBatiment.type);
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
                bool neuf = zone.RetirerTerrain(terrainAPoser);
                if (terrain.TryGetComponent<PaturageCloture>(out var aLaCloture)) aLaCloture.Garnir(neuf);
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

        // Un cheval du stock (acheté chez l'éleveur, 2026-12-02) : l'écurie sous la souris est entourée en vert si elle a un box libre, en
        // rouge sinon ; un clic l'y met (dans le box libre, tourné vers sa porte, débourré, à lui).
        void MettreCheval(Vector3 sol, bool clic)
        {
            apercu.Cacher();
            if (chevalAPoser > zone.ChevauxEnAttente.Count) { Annuler(); return; }
            var enStock = zone.ChevauxEnAttente[chevalAPoser - 1];
            var survole = ElementSous(sol);
            var ecurie = survole ? survole.GetComponent<EcurieAchetee>() : null;
            if (!ecurie)
            {
                contour.enabled = false;
                nomAffiche = enStock.nom;
                return;
            }
            var box = ecurie.BoxLibre();
            int total = ecurie.Box.Length, libres = 0;
            foreach (var b in ecurie.Box)
            {
                bool occupe = false;
                foreach (var c in Cheval.Tous) if (c && b.Contient(c.transform.position)) { occupe = true; break; }
                if (!occupe) libres++;
            }
            contour.enabled = true;
            Tracer(survole.EmpriseActuelle, box ? couleurValide : couleurInvalide);
            nomAffiche = box ? $"Mettre {enStock.nom} dans {survole.name} ({total - libres}/{total})" : $"{survole.name} : plus de box libre";
            if (!clic || !box) return;
            var position = box.PointAuHasard(1.2f);
            var cheval = Instantiate(reglages.modeleCheval, position, Quaternion.LookRotation(box.transform.forward));
            cheval.name = enStock.nom;
            cheval.MarquerAchete((RaceCheval)enStock.race);
            var sauvage = cheval.GetComponent<BeteSauvage>();
            if (sauvage) sauvage.PoserSauvage(false);
            zone.RetirerCheval(chevalAPoser - 1);
            Debug.Log($"Ranch : PC : « {cheval.name} » mis dans le box {box.name} de {survole.name}.", this);
            contour.enabled = false;
            Annuler();
        }

        // Un stock de foin (acheté chez Reed, 2026-12-07, Benjamin : « il va dans le PC du terrain ; après on a juste à le mettre ») : la
        // grange sous la souris est entourée en vert si elle accepte ce foin et a de la place, en rouge sinon ; un clic l'y verse. Ce qui ne
        // rentre pas reste au stock (la quantité baisse).
        void MettreFoin(Vector3 sol, bool clic)
        {
            apercu.Cacher();
            if (foinAPoser > zone.FoinEnAttente.Count) { Annuler(); return; }
            var enStock = zone.FoinEnAttente[foinAPoser - 1];
            var foin = enStock.Nourriture;
            var survole = ElementSous(sol);
            var enclos = foin ? PaturageSous(sol, survole) : null;
            if (enclos) { MettreBotte(enclos, foin, enStock.quantite, clic); return; }
            var grange = survole ? survole.GetComponentInChildren<Grange>() : null;
            if (!foin || !grange || !ZoneRanch.GrangeAuJoueur(grange))
            {
                contour.enabled = false;
                nomAffiche = enStock.Nom;
                return;
            }
            string nomGrange = survole.name;
            bool accepte = grange.Accepte(foin);
            float place = accepte ? grange.Contenu.QuantiteMax(foin, grange.CapacitePlace) : 0f;
            bool possible = place >= 0.5f;
            contour.enabled = true;
            Tracer(survole.EmpriseActuelle, possible ? couleurValide : couleurInvalide);
            nomAffiche = !accepte ? $"{nomGrange} contient déjà du {grange.Contenu.Nom}"
                : possible ? $"Mettre dans {nomGrange} ({grange.Contenu.quantite:0}/{grange.CapacitePlace:0})"
                : $"{nomGrange} : plus de place";
            if (!clic || !possible) return;
            float entre = grange.AjouterAuStock(foin, enStock.quantite, 0f);
            zone.ReduireFoin(foinAPoser - 1, enStock.quantite - entre);
            Debug.Log($"Ranch : PC : {entre:0} de {foin.Nom} versés dans {nomGrange} ({grange.Contenu.quantite:0}/{grange.CapacitePlace:0}) ; reste au stock : {enStock.quantite - entre:0}.", this);
            contour.enabled = false;
            Annuler();
        }

        // Le pâturage sous la souris, avec son devant (où est son support) ; null : aucun à lui.
        static PaturageCloture PaturageSous(Vector3 sol, Deplacable survole)
        {
            var ici = survole ? survole.GetComponent<PaturageCloture>() : null;
            if (!survole) foreach (var p in PaturageCloture.Tous) if (p.Passage.Contient(new Vector2(sol.x, sol.z))) ici = p;
            return ici && ici.Support && ZoneRanch.PaturageAuJoueur(ici.Paturage) ? ici : null;
        }

        // (2026-12-22) Le même foin, sur un pâturage : une botte entière et neuve sur son support, avec sa ficelle, seulement s'il est vide. Le reste attend au stock.
        void MettreBotte(PaturageCloture enclos, Nourriture foin, float enStock, bool clic)
        {
            var support = enclos.Support;
            bool vide = support.Quantite < 0.5f, assez = enStock >= support.PoidsBotte - 0.5f;
            contour.enabled = true;
            Tracer(enclos.PlaceA(enclos.transform.position, enclos.transform.eulerAngles.y), vide && assez ? couleurValide : couleurInvalide);
            nomAffiche = !vide ? "Il reste du foin sur ce support" : !assez ? "Pas assez de foin pour une botte" : "Mettre une botte sur le support";
            if (!clic || !vide || !assez) return;
            support.PoserBotte(foin);
            zone.ReduireFoin(foinAPoser - 1, enStock - support.PoidsBotte);
            Debug.Log($"Ranch : PC : une botte de {foin.Nom} ({support.PoidsBotte:0}) posée devant {enclos.name} ; reste au stock : {enStock - support.PoidsBotte:0}.", this);
            contour.enabled = false;
            Annuler();
        }

        // Dans la propriété, sans chevaucher un autre élément (se toucher est permis).
        bool DansLaPropriete(EmpriseOrientee rectangle)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector2 coin = rectangle.Coin(i);
                if (!zone.Contient(new Vector3(coin.x, 0f, coin.y))) return false;
            }
            return true;
        }

        // Le passage devant un pâturage à la clôture (« enclos », posé en « position ») reste libre, et le sien devant les autres.
        bool EstValide(EmpriseOrientee rectangle, PaturageCloture enclos = null, Vector3 position = default, float angle = 0f)
        {
            if (!DansLaPropriete(rectangle)) return false;
            if (Foret && !Foret.Libre(rectangle)) return false;   // (là où il reste des arbres)
            if (ForetDesCollines.ArbreDans(rectangle)) return false;   // (les sapins de la carte aussi)
            EmpriseOrientee passage = default;
            if (enclos && !DansLaPropriete(passage = enclos.PassageA(position, angle))) return false;
            foreach (var autre in Deplacable.Tous)
            {
                if (autre == selection) continue;
                var emprise = autre.EmpriseActuelle;
                if (emprise.Chevauche(rectangle, 0.1f) || (enclos && emprise.Chevauche(passage, 0.1f))) return false;
                if (autre.TryGetComponent<PaturageCloture>(out var voisin) && voisin.Passage.Chevauche(rectangle, 0.1f)) return false;
            }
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
                // (2026-12-02) au-dessus du relief, plus à y = 0.4 (sous le sol d'une colline)
                coins[i] = new Vector3(coin.x, HauteurSol(new Vector3(coin.x, 0f, coin.y)) + y, coin.y);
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
        // La souris : son chemin depuis l'image d'avant (pixels de l'écran) ; le clic gauche a commencé sur la vue, et ce qu'il a glissé.
        const float SeuilGlisse = 6f;
        Vector2 glisseSouris, derniereSouris;
        int frameSouris = -1;
        bool gaucheDansVue, glisseVue;
        float glisseGauche;
        // Vitesse du glissement en cours : celle d'un cadrage, d'un recentrage, ou de la souris.
        const float DouceurCadrage = 7f;
        float douceurFocus = DouceurCadrage, douceurLacet = DouceurCadrage;
        public float LacetDeBase => (zone ? zone.transform.eulerAngles.y : 0f) + angleVue;

        Quaternion RotationVue => Quaternion.Euler(inclinaisonVue, lacet, 0f);

        // (2026-12-02, Benjamin : « écran gris sur le terrain via le PC ») : le point visé est AU SOL sous le focus, pas à y = 0 (le Ranch du
        // col est en hauteur : la caméra se retrouvait sous la colline). La hauteur suit le relief en douceur quand on glisse la vue.
        float hauteurVue;
        bool hauteurVuePrete;

        void PlacerCamera()
        {
            var rotation = RotationVue;
            float sol = HauteurSol(focus);
            hauteurVue = hauteurVuePrete ? Mathf.Lerp(hauteurVue, sol, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime)) : sol;
            hauteurVuePrete = true;
            var vise = new Vector3(focus.x, hauteurVue, focus.z);
            cameraVue.transform.SetPositionAndRotation(vise - rotation * Vector3.forward * distance, rotation);
        }

        // La caméra au-dessus de ce point, assez loin pour voir « taille » mètres (elle y glisse). « partCachee » : la part de la vue
        // cachée à droite par un panneau (0 à 1) ; ce qu'on cadre se met au milieu de ce qui reste, et la taille vaut pour cette partie.
        // « lacetCible » : le lacet où tourne la vue (null : il ne change pas).
        public void CadrerSur(Vector3 centre, float taille, float partCachee = 0f, float? lacetCible = null)
        {
            if (lacetCible.HasValue) { lacetVoulu = lacetCible.Value; douceurLacet = DouceurCadrage; }
            var camera = CameraVue;
            float demi = Mathf.Tan((camera ? camera.fieldOfView : 60f) * 0.5f * Mathf.Deg2Rad);
            // (2026-12-08) « partCachee » négative : le panneau est à GAUCHE (la colonne du stock)
            float part = Mathf.Clamp(partCachee, -0.8f, 0.8f);
            float aspect = (camera ? Mathf.Max(0.5f, camera.aspect) : 1.7f) * (1f - Mathf.Abs(part));
            // la vue (sa partie libre) montre « taille » mètres sur sa plus petite dimension, avec de la marge
            float d = Mathf.Clamp(taille * 0.55f / (demi * Mathf.Min(1f, aspect * 0.75f)), DistanceMin, DistanceMax);
            // décalé vers la droite : le point cadré apparaît au milieu de la partie libre, à gauche du panneau
            float largeurVue = 2f * d * demi * (camera ? camera.aspect : 1.7f);
            Vector3 droite = Quaternion.Euler(0f, lacetVoulu ?? lacet, 0f) * Vector3.right;
            Vector3 point = new Vector3(centre.x, 0f, centre.z) + droite * (largeurVue * part * 0.5f);
            focusVoulu = point;
            douceurFocus = DouceurCadrage;
            distanceVoulue = d;
        }

        // Sur le ranch, le point visé par la caméra est à côté du milieu de la partie libre : la colonne du stock cache la gauche, et le menu
        // ouvert prend la droite (2026-12-22, Benjamin : « quand on clique, ça recentre mal » : le menu couvrait le pâturage).
        Vector3 DecalageColonne(float angle)
        {
            float largeur = 2f * (distanceVoulue ?? distance) * Mathf.Tan(cameraVue.fieldOfView * 0.5f * Mathf.Deg2Rad) * cameraVue.aspect;
            return Quaternion.Euler(0f, angle, 0f) * Vector3.right * (-largeur * (PartColonneStock - (MenuOuvert ? PartMenu : 0f)) * 0.5f);
        }

        // (2026-12-22, Benjamin : « quand on clique sur un pâturage, la caméra elle se recentre sur le pâturage ») : elle y glisse. Elle ne
        // recule que si l'élément ne tient pas entre la colonne du stock et son menu.
        void RecentrerSur(Deplacable element) => RecentrerSur(element.EmpriseActuelle);

        void RecentrerSur(EmpriseOrientee place)
        {
            var c = place.centre;
            zoomSouris = false;
            Vector3 droite = Quaternion.Euler(0f, lacet, 0f) * Vector3.right, avant = Quaternion.Euler(0f, lacet, 0f) * Vector3.forward;
            float demiLargeur = 0f, demiHauteur = 0f;
            for (int i = 0; i < 4; i++)
            {
                Vector2 coin = place.Coin(i) - c;
                demiLargeur = Mathf.Max(demiLargeur, Mathf.Abs(coin.x * droite.x + coin.y * droite.z));
                demiHauteur = Mathf.Max(demiHauteur, Mathf.Abs(coin.x * avant.x + coin.y * avant.z) * Mathf.Sin(inclinaisonVue * Mathf.Deg2Rad));
            }
            float demi = Mathf.Tan(cameraVue.fieldOfView * 0.5f * Mathf.Deg2Rad);
            // (1,15 : les coins proches de la caméra paraissent plus grands ; 0,7 : la hauteur libre au-dessus des touches)
            float recul = 1.15f * Mathf.Max(demiLargeur / (demi * cameraVue.aspect * (1f - PartColonneStock - PartMenu)), demiHauteur / (demi * 0.7f));
            if (recul > (distanceVoulue ?? distance)) distanceVoulue = Mathf.Min(recul, Mathf.Max(distance, DistanceMax));
            focusVoulu = new Vector3(c.x, 0f, c.y) + DecalageColonne(lacet);
            douceurFocus = vitesseRecentrage;
        }

        public void CadrerPropriete() => CadrerSur(zone.transform.position, Mathf.Max(zone.Taille.x, zone.Taille.y));

        // Clic gauche (sur le ranch : « gaucheGlisse ») ou molette maintenus : la vue glisse avec la souris. Clic droit maintenu : elle tourne.
        // La molette zoome là où on regarde (sauf au-dessus de l'interface). Tout suit la souris en douceur.
        void DeplacerVue(Mouse souris, bool surUI, bool gaucheGlisse)
        {
            var camera = CameraVue;
            bool glissait = glisseVue;
            glisseVue = gaucheGlisse || souris.middleButton.isPressed;
            if (glisseVue && !glissait) { focusVoulu = null; distanceVoulue = null; zoomSouris = false; }
            // clic droit maintenu : la vue tourne de gauche à droite
            if (souris.rightButton.isPressed && Mathf.Abs(glisseSouris.x) > 0.01f)
            {
                lacetVoulu = (lacetVoulu ?? lacet) + glisseSouris.x * vitesseTour;
                douceurLacet = reactiviteSouris;
            }
            if (lacetVoulu.HasValue)
            {
                float avantTour = lacet;
                lacet = Mathf.LerpAngle(lacet, lacetVoulu.Value, 1f - Mathf.Exp(-douceurLacet * Time.unscaledDeltaTime));
                if (Mathf.Abs(Mathf.DeltaAngle(lacet, lacetVoulu.Value)) < 0.05f) { lacet = Mathf.Repeat(lacetVoulu.Value, 360f); lacetVoulu = null; }
                // sur le ranch, elle tourne autour du milieu de la partie libre (l'élément recentré reste au milieu)
                if (mode != ModePC.Taches)
                {
                    Vector3 ecart = DecalageColonne(lacet) - DecalageColonne(avantTour);
                    focus += ecart;
                    if (focusVoulu.HasValue) focusVoulu += ecart;
                }
            }
            if (glisseVue && glisseSouris != Vector2.zero)
            {
                float metresParPixel = 2f * distance * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1f, camera.pixelHeight);
                var rotation = RotationVue;
                Vector3 droite = rotation * Vector3.right, avant = Vector3.ProjectOnPlane(rotation * Vector3.forward, Vector3.up).normalized;
                focusVoulu = (focusVoulu ?? focus) - (droite * glisseSouris.x + avant * glisseSouris.y / Mathf.Max(0.3f, Mathf.Sin(inclinaisonVue * Mathf.Deg2Rad)))
                    * (metresParPixel * vitesseGlisse);
                douceurFocus = reactiviteSouris;
            }
            if (focusVoulu.HasValue)
            {
                focus = Vector3.Lerp(focus, focusVoulu.Value, 1f - Mathf.Exp(-douceurFocus * Time.unscaledDeltaTime));
                if ((focus - focusVoulu.Value).sqrMagnitude < 0.0004f) { focus = focusVoulu.Value; focusVoulu = null; }
            }
            float minimum = DistanceMin, maximum = DistanceMax;
            // (hors de l'écran du moniteur, la molette ne zoome pas ; sur le menu d'un élément, si : il ne bloque pas le zoom)
            if (!surUI || ecran.SurLeMenu(souris.position.ReadValue()))
            {
                float brut = souris.scroll.ReadValue().y;
                // (un cran au plus par image : une molette lancée ne traverse pas tout le zoom d'un coup)
                float crans = Mathf.Clamp(Mathf.Abs(brut) >= 60f ? brut / 120f : brut, -1f, 1f);
                if (Mathf.Abs(crans) > 0.001f)
                {
                    distanceVoulue = Mathf.Clamp((distanceVoulue ?? distance) * Mathf.Pow(1f - zoomParCran / 100f, crans), minimum, maximum);
                    zoomSouris = true;
                    focusVoulu = null;
                    // (2026-12-22, Benjamin : « quand on dézoome, le petit pop-up il s'enlève »)
                    if (crans < 0f) { menu = null; menuTravail = null; }
                }
            }
            if (distanceVoulue.HasValue)
            {
                // en zoomant à la molette, le point du sol sous la souris reste sous la souris
                Vector2 ecranSouris = souris.position.ReadValue() - cadreVue.min;
                Vector3 avant = default;
                bool garder = zoomSouris && SolSous(camera, ecranSouris, out avant);
                float cible = distanceVoulue.Value;
                distance = Mathf.Abs(cible - distance) < 0.02f ? cible : Mathf.Lerp(distance, cible, 1f - Mathf.Exp(-(zoomSouris ? reactiviteZoom : 12f) * Time.unscaledDeltaTime));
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

        // Le point du sol sous ce point de l'écran : le relief (le terrain de la carte) ; sinon le plan à la hauteur de la propriété.
        // (2026-12-02 : avant, toujours le plan y = 0 : sur une pente, ce qu'on posait était enterré)
        readonly RaycastHit[] impactsSol = new RaycastHit[32];

        bool SolSous(Camera camera, Vector2 ecran, out Vector3 point)
        {
            Ray rayon = camera.ScreenPointToRay(ecran);
            point = default;
            int n = Physics.RaycastNonAlloc(rayon, impactsSol, 5000f, ~0, QueryTriggerInteraction.Ignore);
            float meilleure = float.MaxValue;
            for (int i = 0; i < n; i++)
                if (impactsSol[i].collider is TerrainCollider && impactsSol[i].distance < meilleure)
                {
                    meilleure = impactsSol[i].distance;
                    point = impactsSol[i].point;
                }
            if (meilleure < float.MaxValue) return true;
            float y = zone ? zone.transform.position.y : 0f;
            if (Mathf.Abs(rayon.direction.y) < 0.0001f) return false;
            float t = (y - rayon.origin.y) / rayon.direction.y;
            if (t <= 0f) return false;
            point = rayon.origin + rayon.direction * t;
            return true;
        }

        // La hauteur du sol (le relief de la carte) en ce point ; sans terrain : celle de la propriété.
        // (les terrains de décor « Fond », 3 m sous le relief, ne comptent pas : TerrainJeu.Sol)
        float HauteurSol(Vector3 p) => TerrainJeu.Sol(p, zone ? zone.transform.position.y : 0f);

        // La hauteur où poser un élément : le plus HAUT du sol sous ses quatre coins et son centre (rien ne s'enfonce ; sur une pente, le
        // côté bas est un peu au-dessus du sol). « ecart » : la différence de hauteur sous lui (m), pour le journal.
        float HauteurDePose(EmpriseOrientee rectangle, Vector3 centre, out float ecart)
        {
            float haut = HauteurSol(centre), bas = haut;
            for (int i = 0; i < 4; i++)
            {
                Vector2 c = rectangle.Coin(i);
                float h = HauteurSol(new Vector3(c.x, 0f, c.y));
                haut = Mathf.Max(haut, h);
                bas = Mathf.Min(bas, h);
            }
            ecart = haut - bas;
            return haut;
        }
    }
}
