using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // Le PC du bureau : [E] fait passer la caméra en vue du ciel, au-dessus de la propriété, pour organiser
    // le ranch. Le panneau de gauche est le stock (image et description) : ce qui est acheté ou rangé, pas encore
    // posé ; un clic sur une ligne le prend pour l'installer. Un clic sur un élément de la vue le prend pour le
    // déplacer, et le panneau propose alors de le ranger dans le stock (tout sauf la maison, et un pâturage seulement sans bêtes). Le contour suit la souris :
    // vert s'il tient dans la propriété sans chevaucher, rouge sinon. Clic gauche : poser ; [R] : tourner ;
    // clic droit (ou Échap) : annuler. Clic molette + glisser déplace la vue, la molette zoome, [E] ou Échap revient au joueur.
    // Deux onglets au-dessus du panneau : « Stock » (ci-dessus) et « Salariés » (PageSalaries : les ordres des employés ;
    // sur la vue, un clic sur un pâturage ou un poulailler le confie au salarié choisi, ou le lui retire).
    [DefaultExecutionOrder(10)]
    public class PosteDeGestion : MonoBehaviour, IInteractif
    {
        [Tooltip("La propriété du joueur : la vue du ciel s'ouvre au-dessus, et sa limite y est tracée.")]
        [SerializeField] ZoneRanch zone;
        [SerializeField] ReglagesRanch reglages;
        [SerializeField] float hauteurDepart = 55f;
        [SerializeField] Vector2 limitesHauteur = new Vector2(20f, 90f);
        [Tooltip("Zoom à la molette : la hauteur est multipliée par ce nombre à chaque cran (0,8 : 20 % de plus près ; plus petit = zoom plus rapide).")]
        [SerializeField, Range(0.5f, 0.95f)] float facteurZoom = 0.8f;
        [Tooltip("Dézoom maximal : la caméra ne monte pas plus haut que cette fois la hauteur qui cadre toute la propriété (1 : juste la propriété). " +
                 "Toujours dans les limites de hauteur ci-dessus.")]
        [SerializeField, Range(1f, 3f)] float margeDezoom = 1.3f;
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

        [Header("Panneau des éléments du joueur")]
        [Tooltip("Les modèles de terrain, pour installer ceux achetés (facultatif : seulement si on vend des terrains).")]
        [SerializeField] Propriete propriete;
        [SerializeField] GameObject panneauInventaire;
        [SerializeField] TMP_Text titreInventaire;
        [Tooltip("Le contenu de la liste qui défile.")]
        [SerializeField] RectTransform listeElements;
        [Tooltip("Ligne modèle (cachée), avec ses enfants Image, Nom et Description.")]
        [SerializeField] Button modeleLigne;
        [Tooltip("La phrase affichée quand le stock est vide.")]
        [SerializeField] TMP_Text texteVide;
        [Tooltip("La zone fixe « Ranger dans le stock », en bas du panneau.")]
        [SerializeField] Button boutonRanger;
        [SerializeField] TMP_Text titreRanger;
        [SerializeField] TMP_Text detailRanger;

        static readonly Color CouleurLigne = new Color(0.24f, 0.2f, 0.15f);
        static readonly Color CouleurChoisie = new Color(0.3f, 0.45f, 0.2f);
        static readonly Color CouleurRanger = new Color(0.22f, 0.38f, 0.55f);
        static readonly Color CouleurRefus = new Color(0.4f, 0.17f, 0.15f);
        static readonly Color CouleurModeRanger = new Color(0.6f, 0.45f, 0.12f);
        static readonly Color CouleurRangerContour = new Color(0.35f, 0.65f, 1f);

        class Ligne
        {
            public Image fond, image;
            public TMP_Text nom, description;
        }

        // Une ligne du stock : un terrain acheté (son niveau), ou un élément rangé.
        struct Entree
        {
            public int terrain;
            public int poulailler;      // rang (1 petit, 2 moyen, 3 grand) d'un poulailler acheté
            public Deplacable element;
        }

        readonly System.Collections.Generic.List<Entree> entrees = new System.Collections.Generic.List<Entree>();
        readonly System.Collections.Generic.List<Ligne> lignes = new System.Collections.Generic.List<Ligne>();
        readonly System.Collections.Generic.List<GameObject> objetsListe = new System.Collections.Generic.List<GameObject>();
        string formeListe;
        int ligneChoisie = -1;

        Mains mains;
        Transform cameraJoueur, parentCamera;
        Vector3 positionCamera;
        Quaternion rotationCamera;
        bool seauVisible;
        // L'objet tenu en main (panier, sac), caché le temps de la vue (il suit la caméra).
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
        float rotationFantome;
        Vector2 centreFantome, tailleFantome;
        // L'aperçu de ce qu'on pose, à sa future place (le contour montre la place qu'il prend).
        readonly Fantome apercu = new Fantome();

        // Les onglets et la page des salariés (créés à la première ouverture) ; vrai : on est sur la page des salariés.
        GameObject onglets;
        Button ongletStock, ongletSalaries;
        PageSalaries salaries;
        bool surSalaries;

        public bool Ouvert => mains;
        // Le joueur a ouvert ce PC au moins une fois (pour le tutoriel : « regarder le PC »).
        public bool AEteOuvert { get; private set; }
        bool EnPose => selection || terrainAPoser > 0 || poulaillerAPoser > 0;

        void Awake()
        {
            if (modeleLigne) modeleLigne.gameObject.SetActive(false);
            if (boutonRanger) boutonRanger.onClick.AddListener(Ranger);
            if (panneauInventaire) panneauInventaire.SetActive(false);
            contour.enabled = false;
            etiquette.gameObject.SetActive(false);
        }

        public string Decrire(Mains mainsDuJoueur, out bool peutAgir)
        {
            peutAgir = true;
            return "Gérer le ranch (vue du ciel)";
        }

        public void Interagir(Mains mainsDuJoueur)
        {
            mains = mainsDuJoueur;
            AEteOuvert = true;
            frameOuverture = Time.frameCount;
            cameraJoueur = mains.CameraJoueur;
            parentCamera = cameraJoueur.parent;
            positionCamera = cameraJoueur.localPosition;
            rotationCamera = cameraJoueur.localRotation;
            cameraJoueur.SetParent(null, true);
            cameraJoueur.SetPositionAndRotation(zone.transform.position + Vector3.up * Mathf.Min(hauteurDepart, HauteurMax), Quaternion.Euler(90f, 0f, 0f));
            hauteurVoulue = null;
            zone.Afficher(true);
            PreparerOnglets();
            onglets.SetActive(true);
            AfficherPage();

            // Le seau tenu en main suit la caméra : on le cache le temps de la vue.
            seauVisible = mains.Recipient.gameObject.activeSelf;
            if (mains.Recipient.EnMain) mains.Recipient.gameObject.SetActive(false);
            objetCache = mains.Inventaire.EnMain as ObjetTenu;
            if (objetCache) objetCache.gameObject.SetActive(false);

            mains.MiniJeuEnCours = true;
            mains.Joueur.RegardBloque = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Fermer()
        {
            Annuler();
            zone.Afficher(false);
            contour.enabled = false;
            etiquette.gameObject.SetActive(false);
            if (panneauInventaire) panneauInventaire.SetActive(false);
            if (onglets) onglets.SetActive(false);
            if (salaries)
            {
                salaries.Montrer(false, mains);
                salaries.AfficherVisages(null);
                salaries.ZoneCadree = null;
            }
            zoneCadree = null;
            vueCadree = false;
            cibleVue = null;
            nomAffiche = null;
            cameraJoueur.SetParent(parentCamera, false);
            cameraJoueur.localPosition = positionCamera;
            cameraJoueur.localRotation = rotationCamera;
            mains.Recipient.gameObject.SetActive(seauVisible);
            if (objetCache) objetCache.gameObject.SetActive(true);
            objetCache = null;
            mains.MiniJeuEnCours = false;
            mains.Joueur.RegardBloque = false;
            mains.Consigne = null;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            mains = null;
        }

        void Annuler()
        {
            selection = null;
            terrainAPoser = 0;
            poulaillerAPoser = 0;
            selectionDuStock = false;
            ligneChoisie = -1;
            modeRanger = false;
            apercu.Cacher();
        }

        void Update()
        {
            if (!Ouvert) return;
            var clavier = Keyboard.current;
            var souris = Mouse.current;
            bool echap = clavier != null && clavier.escapeKey.wasPressedThisFrame;
            bool clicDroit = souris != null && souris.rightButton.wasPressedThisFrame;
            if ((EnPose || modeRanger) && (echap || clicDroit))
            {
                Annuler();
                echap = false;
            }
            // Un choix de matériel (salariés) : Échap ou clic droit l'annule.
            else if (salaries && salaries.EnChoix && (echap || clicDroit))
            {
                salaries.AnnulerChoix();
                echap = false;
            }
            // La caméra sur une zone (salariés) : Échap ou clic droit revient à tout le ranch.
            else if (vueCadree && (echap || clicDroit))
            {
                QuitterCadrage();
                echap = false;
            }
            // Le choix de ce qu'il entretient (salariés) : Échap ou clic droit le ferme.
            else if (salaries && salaries.EnChoixEntretien && (echap || clicDroit))
            {
                salaries.FermerEntretien();
                echap = false;
            }
            else if (clavier != null && Time.frameCount != frameOuverture && (clavier[toucheQuitter].wasPressedThisFrame || echap))
            {
                Fermer();
                return;
            }

            DeplacerVue(souris);
            RafraichirInventaire();
            salaries.AfficherVisages(cameraJoueur.GetComponent<Camera>());
            if (souris == null) return;

            // Le point du sol sous la souris (arrondi au demi-mètre).
            var camera = cameraJoueur.GetComponent<Camera>();
            Ray rayon = camera.ScreenPointToRay(souris.position.ReadValue());
            new Plane(Vector3.up, Vector3.zero).Raycast(rayon, out float distance);
            Vector3 sol = rayon.GetPoint(distance);
            sol = new Vector3(Mathf.Round(sol.x * 2f) / 2f, 0f, Mathf.Round(sol.z * 2f) / 2f);
            bool surUI = EventSystem.current && EventSystem.current.IsPointerOverGameObject();
            bool clic = souris.leftButton.wasPressedThisFrame && !surUI && Time.frameCount != frameClicUI;

            if (surSalaries) GererSalaries(sol, clic, surUI, rayon);
            else if (EnPose) Poser(sol, clic, clavier != null && clavier[toucheTourner].wasPressedThisFrame);
            else if (modeRanger) SurvolerPourRanger(sol, clic);
            else Survoler(sol, clic);
            Etiqueter(souris.position.ReadValue());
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

        // Option « Ranger un élément » : l'élément survolé est entouré en bleu s'il peut aller dans le stock,
        // en rouge sinon (la raison suit la souris) ; un clic le range.
        void SurvolerPourRanger(Vector3 sol, bool clic)
        {
            var survole = ElementSous(sol);
            string refus = survole ? ZoneRanch.RefusStock(survole) : null;
            mains.Consigne = "Ranger dans le stock : clique l'élément à ranger    Clic droit : annuler";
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
            mains.Consigne = survole
                ? $"Clic : déplacer {survole.Nom}    Clic molette + glisser : vue    Molette : zoom    [{toucheQuitter}] ou Échap : quitter"
                : $"Ton ranch : {zone.Taille.x:0} × {zone.Taille.y:0} m    Clique un élément pour le déplacer    Clic molette + glisser : vue    [{toucheQuitter}] ou Échap : quitter";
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

        // Un élément ou un terrain en main : son contour suit la souris ; clic pour poser, [R] pour tourner
        // (le clic droit annule, voir Update).
        void Poser(Vector3 sol, bool clic, bool tourner)
        {
            if (tourner) rotationFantome = (rotationFantome + 90f) % 360f;
            var rotation = Quaternion.Euler(0f, rotationFantome, 0f);
            // La souris tient le centre de l'emprise : l'objet est placé en conséquence.
            Vector3 position = sol - rotation * new Vector3(centreFantome.x, 0f, centreFantome.y);
            var rectangle = Deplacable.EmpriseDe(position, rotationFantome, centreFantome, tailleFantome);
            bool valide = EstValide(rectangle);
            string nom = selection ? selection.Nom : poulaillerAPoser > 0 ? NomPoulailler(poulaillerAPoser) : $"le pâturage niveau {terrainAPoser}";
            nomAffiche = nom;
            mains.Consigne = $"{nom} : clic gauche pour poser    [{toucheTourner}] : tourner    Clic droit : annuler" + (valide ? "" : "    (ne rentre pas ici)");
            contour.enabled = true;
            Tracer(rectangle, valide ? couleurValide : couleurInvalide);
            var modele = selection ? selection.gameObject
                : poulaillerAPoser > 0 ? (propriete && propriete.ModelePoulailler(poulaillerAPoser) ? propriete.ModelePoulailler(poulaillerAPoser).gameObject : null)
                : propriete ? propriete.ModeleTerrain(terrainAPoser).gameObject : null;
            apercu.Montrer(modele, position, rotation);
            if (!clic || !valide) return;

            if (selection)
            {
                if (selectionDuStock) zone.Sortir(selection);
                selection.Poser(position, rotationFantome);
            }
            else if (poulaillerAPoser > 0)
            {
                var poulailler = Instantiate(propriete.ModelePoulailler(poulaillerAPoser), position, rotation);
                poulailler.name = NomLibre("Poulailler");
                poulailler.MarquerAchete(poulaillerAPoser);
                zone.RetirerPoulailler(poulaillerAPoser);
            }
            else
            {
                var terrain = Instantiate(propriete.ModeleTerrain(terrainAPoser), position, rotation);
                terrain.name = NomDeTerrainLibre();
                terrain.MarquerAchete();
                zone.RetirerTerrain(terrainAPoser);
            }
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

        // L'angle le plus proche, par quarts de tour, de l'axe de la propriété (une propriété alignée sur la route est tournée : les éléments
        // se posent dans son axe, comme son trait jaune).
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
            etiquette.gameObject.SetActive(visible);
            if (!visible) return;
            etiquette.text = char.ToUpper(nomAffiche[0]) + nomAffiche.Substring(1);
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

        // ───── Les onglets : le stock et les salariés ─────

        static readonly Color CouleurOnglet = new Color(0.24f, 0.2f, 0.15f);

        // Deux onglets juste au-dessus du panneau de gauche, et la page des salariés à la même place que le stock.
        void PreparerOnglets()
        {
            if (onglets) return;
            var canvas = panneauInventaire ? panneauInventaire.transform.parent : etiquette.transform.parent;
            var barre = FabriqueUI.Rect("OngletsPC", canvas);
            FabriqueUI.Placer(barre, new Vector2(0f, 0.5f), new Vector2(30f, 330f + 8f + 20f), new Vector2(440f, 40f));
            barre.pivot = new Vector2(0f, 0.5f);
            onglets = barre.gameObject;
            Button Onglet(string nom, float x, bool versSalaries)
            {
                var bouton = FabriqueUI.Bouton(barre, nom, nom, 19, CouleurOnglet);
                FabriqueUI.Placer((RectTransform)bouton.transform, new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(216f, 40f));
                bouton.onClick.AddListener(() =>
                {
                    frameClicUI = Time.frameCount;
                    Annuler();
                    QuitterCadrage();
                    surSalaries = versSalaries;
                    AfficherPage();
                });
                return bouton;
            }
            ongletStock = Onglet("Stock", 0f, false);
            ongletSalaries = Onglet("Salariés", 224f, true);
            salaries = PageSalaries.Creer(canvas, contour.sharedMaterial);
            salaries.Cadrer = CadrerSur;
            salaries.QuitterCadrage = QuitterCadrage;
            salaries.CadrerSurPoint = CadrerSurPoint;
        }

        // ───── La caméra sur une zone (salariés : on y choisit les stocks d'un soigneur) ou sur ce qu'on peut donner ─────

        Component zoneCadree;
        // Vrai tant que la caméra est partie de la vue du ranch (sur une zone ou sur des choses à choisir).
        bool vueCadree;
        Vector3 vueAvantCadrage;
        // Là où la caméra va en douceur (null : elle reste où elle est).
        Vector3? cibleVue;

        void CadrerSur(Component zone)
        {
            if (!zone) return;
            Vector2 taille = zone is Paturage p ? p.Taille : zone is Poulailler q ? q.Taille : new Vector2(10f, 10f);
            CadrerSurPoint(zone.transform.position, Mathf.Max(taille.x, taille.y));
            zoneCadree = zone;
            salaries.ZoneCadree = zone;
        }

        // La caméra au-dessus de ce point, assez haut pour voir « taille » mètres.
        void CadrerSurPoint(Vector3 centre, float taille)
        {
            frameClicUI = Time.frameCount;
            if (!vueCadree) vueAvantCadrage = cameraJoueur.position;
            vueCadree = true;
            float hauteur = Mathf.Clamp(taille * 1.5f, 6f, limitesHauteur.y);
            cibleVue = new Vector3(centre.x, 0f, centre.z) + Vector3.up * hauteur;
        }

        void QuitterCadrage()
        {
            if (!vueCadree) return;
            frameClicUI = Time.frameCount;
            vueCadree = false;
            zoneCadree = null;
            if (salaries) salaries.ZoneCadree = null;
            cibleVue = vueAvantCadrage;
        }

        void AfficherPage()
        {
            if (panneauInventaire) panneauInventaire.SetActive(!surSalaries);
            salaries.Montrer(surSalaries, mains);
            ongletStock.image.color = surSalaries ? CouleurOnglet : CouleurChoisie;
            ongletSalaries.image.color = surSalaries ? CouleurChoisie : CouleurOnglet;
            contour.enabled = false;
        }

        // Page des salariés, sur la vue :
        // - un choix de matériel : un clic sur une des choses entourées la lui donne ;
        // - le choix de ce qu'il entretient : soigneur, sur tout le ranch un clic sur une zone y amène la caméra, et la
        //   caméra sur une zone un clic sur un de ses stocks le coche ou le décoche ; ramasseur, un clic sur un
        //   poulailler le coche ou le décoche ;
        // - sinon, la vue ne fait que nommer ce qu'on survole.
        void GererSalaries(Vector3 sol, bool clic, bool surUI, Ray rayon)
        {
            contour.enabled = false;
            mains.Consigne = $"Clic molette + glisser : vue    Molette : zoom    [{toucheQuitter}] ou Échap : quitter";
            var employe = salaries.Choisi;
            Collider vise = null;
            if (!surUI && Physics.Raycast(rayon, out RaycastHit impact, 500f, ~0, QueryTriggerInteraction.Ignore)) vise = impact.collider;
            // Un choix de matériel : un clic sur une des choses entourées la lui donne.
            if (employe && salaries.EnChoix)
            {
                var chose = salaries.PossibleSous(vise);
                if (clic && chose) salaries.Donner(chose);
                nomAffiche = chose ? $"Donner {PageSalaries.NomDeChose(chose)} à {employe.Nom}" : null;
                salaries.Rafraichir(chose);
                return;
            }
            bool choixEntretien = employe && salaries.EnChoixEntretien;
            if (choixEntretien && employe.Role == RoleEmploye.Soigneur)
            {
                if (zoneCadree)
                {
                    var stock = vise ? StockVise(vise, zoneCadree) : null;
                    if (clic && stock) employe.BasculerStock(stock);
                    nomAffiche = !stock ? null
                        : employe.SOccupeDuStock(stock) ? $"Retirer {Employe.NomDeStock(stock)} à {employe.Nom}"
                        : employe.StocksPleins ? $"{employe.Nom} a déjà {employe.StocksMax} stocks (le maximum)"
                        : $"Confier {Employe.NomDeStock(stock)} à {employe.Nom}";
                    salaries.Rafraichir(stock);
                    return;
                }
                var zone = surUI ? null : Employe.ZoneDe(sol);
                if (clic && zone) CadrerSur(zone);
                nomAffiche = zone ? $"Voir {Employe.NomDeZone(zone)}" : null;
                salaries.Rafraichir(zone);
                return;
            }
            var survolee = surUI ? null : Employe.ZoneDe(sol);
            bool ramasse = choixEntretien && employe.Role == RoleEmploye.Ramasseur;
            if (clic && ramasse && survolee) employe.BasculerZone(survolee);
            nomAffiche = !survolee ? null : !ramasse ? Employe.NomDeZone(survolee)
                : employe.SOccupeDe(survolee) ? $"Retirer {Employe.NomDeZone(survolee)} à {employe.Nom}"
                : !employe.ZoneUtile(survolee) ? $"Pas d'œufs ici pour {employe.Nom}"
                : employe.ZonesPleines ? $"{employe.Nom} a déjà {employe.ZonesMax} poulaillers (le maximum)"
                : $"Confier {Employe.NomDeZone(survolee)} à {employe.Nom}";
            salaries.Rafraichir(survolee);
        }

        // Le stock (abreuvoir, râtelier, mangeoire) de cette zone auquel appartient ce collider (null : aucun).
        static Component StockVise(Collider collider, Component zone)
        {
            Component stock = collider.GetComponentInParent<Abreuvoir>();
            if (!stock) stock = collider.GetComponentInParent<Ratelier>();
            if (!stock) stock = collider.GetComponentInParent<Mangeoire>();
            return stock && Employe.StocksDe(zone).Contains(stock) ? stock : null;
        }

        // ───── Le panneau : le stock (acheté ou rangé, pas encore posé) ─────

        // Un clic sur une ligne : ce qu'elle contient suit la souris pour être installé.
        void Choisir(int index)
        {
            frameClicUI = Time.frameCount;
            if (index >= entrees.Count) return;
            var entree = entrees[index];
            Annuler();
            ligneChoisie = index;
            if (entree.poulailler > 0)
            {
                var modelePoulailler = propriete ? propriete.ModelePoulailler(entree.poulailler) : null;
                var emprisePoulailler = modelePoulailler ? modelePoulailler.GetComponent<Deplacable>() : null;
                if (!emprisePoulailler) return;
                poulaillerAPoser = entree.poulailler;
                rotationFantome = AngleAligne(0f);
                centreFantome = emprisePoulailler.CentreEmprise;
                tailleFantome = emprisePoulailler.Emprise;
            }
            else if (entree.terrain > 0)
            {
                if (!propriete) return;
                terrainAPoser = entree.terrain;
                var modele = propriete.ModeleTerrain(terrainAPoser).GetComponent<Deplacable>();
                rotationFantome = AngleAligne(0f);
                centreFantome = modele.CentreEmprise;
                tailleFantome = modele.Emprise;
            }
            else if (entree.element)
            {
                selection = entree.element;
                selectionDuStock = true;
                rotationFantome = AngleAligne(selection.transform.eulerAngles.y);
                centreFantome = selection.CentreEmprise;
                tailleFantome = selection.Emprise;
            }
        }

        // Le bouton « Ranger un élément » : si on tient déjà un élément posé, il va dans le stock ; sinon
        // l'option s'active (le prochain clic sur la vue range l'élément visé), et un second clic l'annule.
        void Ranger()
        {
            frameClicUI = Time.frameCount;
            if (selection && !selectionDuStock)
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

        void RafraichirInventaire()
        {
            if (!panneauInventaire || !panneauInventaire.activeSelf || !listeElements) return;
            entrees.Clear();
            foreach (int niveau in zone.TerrainsEnAttente) entrees.Add(new Entree { terrain = niveau });
            foreach (int rangPoulailler in zone.PoulaillersEnAttente) entrees.Add(new Entree { poulailler = rangPoulailler });
            foreach (var element in zone.ElementsEnStock) entrees.Add(new Entree { element = element });

            titreInventaire.text = entrees.Count == 0 ? "Ton stock est vide" : $"Ton stock ({entrees.Count})";
            if (texteVide) texteVide.gameObject.SetActive(entrees.Count == 0);
            string forme = entrees.Count.ToString();
            if (forme != formeListe)
            {
                formeListe = forme;
                ReconstruireListe();
            }
            for (int i = 0; i < entrees.Count; i++) RemplirLigne(lignes[i], entrees[i], i == ligneChoisie);
            RafraichirZoneRanger();
        }

        // Le bouton, toujours visible : bleu « Ranger un élément » ; ambré tant que l'option est active ;
        // avec un élément posé en main, il le range directement (rouge avec la raison si c'est impossible).
        void RafraichirZoneRanger()
        {
            if (!boutonRanger) return;
            bool tient = selection && !selectionDuStock;
            string refus = tient ? ZoneRanch.RefusStock(selection) : null;
            boutonRanger.interactable = !tient || refus == null;
            boutonRanger.targetGraphic.color = modeRanger ? CouleurModeRanger : tient && refus != null ? CouleurRefus : CouleurRanger;
            if (tient)
            {
                titreRanger.text = $"Ranger {selection.Nom} dans le stock";
                detailRanger.text = refus == null ? "Clique ici : il quitte la vue et attend dans ton stock." : $"Impossible : {refus}.";
            }
            else if (modeRanger)
            {
                titreRanger.text = "Clique l'élément à ranger sur la vue";
                detailRanger.text = "Bleu : possible · Rouge : impossible · Clic droit : annuler";
            }
            else
            {
                titreRanger.text = "Ranger un élément dans le stock";
                detailRanger.text = "Clique ici, puis clique l'élément posé à reprendre.";
            }
        }

        void RemplirLigne(Ligne ligne, Entree entree, bool choisie)
        {
            ligne.fond.color = choisie ? CouleurChoisie : CouleurLigne;
            Sprite image;
            if (entree.poulailler > 0)
            {
                var modelePoulailler = propriete ? propriete.ModelePoulailler(entree.poulailler) : null;
                var emprisePoulailler = modelePoulailler ? modelePoulailler.GetComponent<Deplacable>() : null;
                image = emprisePoulailler ? emprisePoulailler.Image : null;
                string nomPoulailler = NomPoulailler(entree.poulailler);
                ligne.nom.text = char.ToUpper(nomPoulailler[0]) + nomPoulailler.Substring(1);
                ligne.description.text = (modelePoulailler ? $"{modelePoulailler.MaxPoules} poules au plus · {modelePoulailler.NombreDeNids} nids" : "") + "\nClique pour l'installer.";
            }
            else if (entree.terrain > 0)
            {
                var niveau = reglages.Niveau(entree.terrain);
                image = propriete ? propriete.ModeleTerrain(entree.terrain).GetComponent<Deplacable>().Image : null;
                ligne.nom.text = $"Pâturage niveau {entree.terrain}";
                ligne.description.text = $"{niveau.taille.x:0} × {niveau.taille.y:0} m · {niveau.maxBetes} bêtes max\nClique pour l'installer.";
            }
            else
            {
                var element = entree.element;
                image = element.Image;
                ligne.nom.text = char.ToUpper(element.Nom[0]) + element.Nom.Substring(1);
                var paturage = element.GetComponent<Paturage>();
                ligne.description.text = (paturage
                    ? $"{paturage.Taille.x:0} × {paturage.Taille.y:0} m · {paturage.CapaciteBetes} bêtes max"
                    : element.Description) + "\nClique pour l'installer.";
            }
            ligne.image.sprite = image;
            ligne.image.enabled = image;
        }

        // Une ligne par entrée du stock (créées à partir du modèle caché).
        void ReconstruireListe()
        {
            foreach (var objet in objetsListe) Destroy(objet);
            objetsListe.Clear();
            lignes.Clear();
            for (int i = 0; i < entrees.Count; i++)
            {
                var bouton = Instantiate(modeleLigne, listeElements);
                bouton.gameObject.SetActive(true);
                int index = i;
                bouton.onClick.AddListener(() => Choisir(index));
                objetsListe.Add(bouton.gameObject);
                var t = bouton.transform;
                lignes.Add(new Ligne
                {
                    fond = bouton.GetComponent<Image>(),
                    image = t.Find("Image").GetComponent<Image>(),
                    nom = t.Find("Nom").GetComponent<TMP_Text>(),
                    description = t.Find("Description").GetComponent<TMP_Text>(),
                });
            }
        }

        // Clic molette maintenu : on « attrape » le sol et la vue suit la souris. La molette zoome
        // (sauf au-dessus du panneau, où elle fait défiler la liste).
        void DeplacerVue(Mouse souris)
        {
            if (souris == null) return;
            Vector3 position = cameraJoueur.position;
            // En route vers une zone (ou de retour) : la caméra glisse en douceur ; la saisir à la molette l'arrête.
            if (cibleVue.HasValue)
            {
                hauteurVoulue = null;
                if (souris.middleButton.isPressed) cibleVue = null;
                else
                {
                    position = Vector3.Lerp(position, cibleVue.Value, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
                    if ((position - cibleVue.Value).sqrMagnitude < 0.0025f)
                    {
                        position = cibleVue.Value;
                        cibleVue = null;
                    }
                    cameraJoueur.position = position;
                    return;
                }
            }
            if (souris.middleButton.isPressed)
            {
                // Mètres de sol par pixel d'écran, à la hauteur de la caméra (vue de dessus).
                var camera = cameraJoueur.GetComponent<Camera>();
                float metresParPixel = 2f * position.y * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / Screen.height;
                Vector2 glisse = souris.delta.ReadValue();
                position -= new Vector3(glisse.x, 0f, glisse.y) * metresParPixel;
            }
            bool surUI = EventSystem.current && EventSystem.current.IsPointerOverGameObject();
            float minimum = vueCadree ? 5f : limitesHauteur.x, maximum = Mathf.Max(minimum, HauteurMax);
            if (!surUI)
            {
                // Un cran de molette = un pas (la valeur brute varie selon la souris : 1 ou 120 par cran), et le pas est proportionnel à la
                // hauteur : quelques crans suffisent pour passer de très haut à très près.
                float brut = souris.scroll.ReadValue().y;
                float crans = Mathf.Abs(brut) >= 60f ? brut / 120f : brut;
                if (Mathf.Abs(crans) > 0.001f)
                    hauteurVoulue = Mathf.Clamp((hauteurVoulue ?? position.y) * Mathf.Pow(facteurZoom, crans), minimum, maximum);
            }
            if (hauteurVoulue.HasValue)
            {
                var camera = cameraJoueur.GetComponent<Camera>();
                // Le point du sol sous la souris reste sous la souris pendant le zoom (on zoome là où on regarde).
                Vector2 ecran = souris.position.ReadValue();
                bool point = PointDuSolSous(camera, position, ecran, out Vector3 avantZoom);
                float cible = hauteurVoulue.Value;
                position.y = Mathf.Abs(cible - position.y) < 0.02f ? cible : Mathf.Lerp(position.y, cible, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                if (point && PointDuSolSous(camera, position, ecran, out Vector3 apresZoom))
                {
                    position.x += avantZoom.x - apresZoom.x;
                    position.z += avantZoom.z - apresZoom.z;
                }
                if (Mathf.Approximately(position.y, cible)) hauteurVoulue = null;
            }
            cameraJoueur.position = position;
        }

        // La hauteur la plus haute où la caméra monte : celle qui cadre toute la propriété (avec un peu de marge), pas plus que « limitesHauteur ».
        float HauteurMax
        {
            get
            {
                var camera = cameraJoueur ? cameraJoueur.GetComponent<Camera>() : null;
                if (!zone || !camera) return limitesHauteur.y;
                float demi = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
                float cadre = Mathf.Max(zone.Taille.y * 0.5f / demi, zone.Taille.x * 0.5f / (demi * Mathf.Max(0.1f, camera.aspect)));
                return Mathf.Clamp(cadre * margeDezoom, limitesHauteur.x, limitesHauteur.y);
            }
        }

        // La hauteur où la molette amène la caméra (null : pas de zoom en cours).
        float? hauteurVoulue;

        // Le point du sol (y = 0) sous ce point de l'écran, pour une caméra à cette position (vue de dessus : sa rotation ne change pas).
        bool PointDuSolSous(Camera camera, Vector3 positionCamera, Vector2 ecran, out Vector3 point)
        {
            Vector3 ancienne = cameraJoueur.position;
            cameraJoueur.position = positionCamera;
            Ray rayon = camera.ScreenPointToRay(ecran);
            cameraJoueur.position = ancienne;
            point = default;
            if (Mathf.Abs(rayon.direction.y) < 0.0001f) return false;
            float t = -rayon.origin.y / rayon.direction.y;
            if (t <= 0f) return false;
            point = rayon.origin + rayon.direction * t;
            return true;
        }
    }
}
