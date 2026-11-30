using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // Base des menus ouverts en jeu par un objet du monde (rangement, employé…) : un panneau au milieu de l'écran, la
    // scène floutée derrière, la souris libre ; [E] ou Échap le referme. Ils ne sont pas dans la scène : chacun se crée
    // tout seul sur l'interface du jeu, à sa première ouverture (voir Obtenir).
    [DefaultExecutionOrder(10)]
    public abstract class MenuFlottant : MonoBehaviour
    {
        protected static readonly Color FondPanneau = new Color(0.1f, 0.08f, 0.06f, 0.96f);

        protected RectTransform Panneau { get; private set; }
        protected Mains Mains { get; private set; }
        public bool EstOuvert => Panneau && Panneau.gameObject.activeSelf;

        int frameOuverture;
        // Après la fermeture : dans l'éditeur, Échap libère le curseur juste après qu'on l'a verrouillé (souris
        // invisible, caméra figée) ; on le reverrouille encore quelques images.
        int imagesAReverrouiller;

        // Le menu de ce type (créé à la première demande, dans le canvas des menus ; null s'il n'y en a pas).
        protected static T Obtenir<T>(ref T instance) where T : MenuFlottant
        {
            if (instance) return instance;
            var canvas = CanvasDesMenus();
            // Une scène sans EventSystem (la carte principale…) : les clics n'arriveraient pas au menu.
            FabriqueUI.AssurerClics(canvas);
            var racine = FabriqueUI.Rect(typeof(T).Name, canvas.transform);
            FabriqueUI.Etirer(racine);
            instance = racine.gameObject.AddComponent<T>();
            var fond = FabriqueUI.Panneau(racine, "Panneau", FondPanneau);
            fond.raycastTarget = true;
            instance.Panneau = fond.rectTransform;
            instance.Construire(racine);
            instance.Panneau.gameObject.SetActive(false);
            return instance;
        }

        // Les menus ont leur canvas à eux, juste au-dessus de celui du HUD (2026-11-17, audit) : quand le jeu cache l'interface
        // (InterfaceJeu.Masquer, [F1]), il coupe tout le canvas du HUD ; un menu ouvert dedans restait actif mais invisible. Un seul
        // canvas pour tous les menus de la scène (même mise à l'échelle que le HUD) ; MenuDialogue repasse encore au-dessus (le sien).
        static Canvas canvasMenus;

        static Canvas CanvasDesMenus()
        {
            if (canvasMenus) return canvasMenus;
            var interfaceJeu = FindAnyObjectByType<InterfaceJeu>();
            var hud = interfaceJeu ? interfaceJeu.GetComponentInParent<Canvas>() : null;
            if (hud) hud = hud.rootCanvas;
            var objet = new GameObject(hud ? "Menus (canvas)" : "Interface d'essai", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
            canvasMenus = objet.GetComponent<Canvas>();
            canvasMenus.renderMode = RenderMode.ScreenSpaceOverlay;
            var mise = objet.GetComponent<UnityEngine.UI.CanvasScaler>();
            var miseHud = hud ? hud.GetComponent<UnityEngine.UI.CanvasScaler>() : null;
            if (miseHud)
            {
                mise.uiScaleMode = miseHud.uiScaleMode;
                mise.referenceResolution = miseHud.referenceResolution;
                mise.screenMatchMode = miseHud.screenMatchMode;
                mise.matchWidthOrHeight = miseHud.matchWidthOrHeight;
                mise.scaleFactor = miseHud.scaleFactor;
            }
            else
            {
                // une scène d'essai sans interface de jeu (l'aperçu d'un menu, 2026-11-10)
                mise.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                mise.referenceResolution = new Vector2(1920f, 1080f);
                mise.matchWidthOrHeight = 0.5f;
            }
            canvasMenus.sortingOrder = hud ? hud.sortingOrder + 5 : 0;
            return canvasMenus;
        }

        // Crée le contenu du menu (dans Panneau, ou dans « racine » pour ce qui doit passer par-dessus).
        protected abstract void Construire(RectTransform racine);

        // Met le contenu à jour chaque image pendant qu'il est ouvert ; faux pour le fermer.
        protected abstract bool Rafraichir();

        // Faux : la scène reste nette derrière le menu.
        protected virtual bool Flouter => true;

        protected void OuvrirPour(Mains mains)
        {
            Mains = mains;
            Panneau.gameObject.SetActive(true);
            transform.SetAsLastSibling();
            frameOuverture = Time.frameCount;
            if (Flouter) FlouDeFond.Activer(true, mains.CameraJoueur ? mains.CameraJoueur.GetComponent<Camera>() : null);
            mains.MiniJeuEnCours = true;
            mains.MenuOuvert = true;
            mains.Joueur.RegardBloque = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // À l'écran SANS bloquer le jeu (le dialogue sans choix, 2026-11-30) : ni souris, ni regard arrêté, ni flou ; [E] et Échap ne le
        // ferment pas (ToucheFerme).
        protected void AfficherSansBloquer(Mains mains)
        {
            Mains = mains;
            Panneau.gameObject.SetActive(true);
            transform.SetAsLastSibling();
            frameOuverture = Time.frameCount;
        }

        // Rend le jeu au joueur (souris prise, regard, mains libres) sans fermer le panneau : il reste affiché, sans bloquer.
        protected void Relacher()
        {
            FlouDeFond.Activer(false, null);
            if (!Mains) return;
            Mains.MiniJeuEnCours = false;
            Mains.MenuOuvert = false;
            Mains.Joueur.RegardBloque = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            imagesAReverrouiller = 3;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        // [E] et Échap le ferment-ils ? (faux : un panneau affiché sans bloquer, [E] sert au jeu)
        protected virtual bool ToucheFerme => true;

        // Sans joueur (l'aperçu d'un menu dans une scène d'essai) : le panneau, la souris libre, rien d'autre.
        protected void OuvrirSansJoueur()
        {
            Mains = null;
            Panneau.gameObject.SetActive(true);
            transform.SetAsLastSibling();
            frameOuverture = Time.frameCount;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // L'image où un menu s'est fermé : le [E] qui l'a fermé ne doit rien faire d'autre ce jour-là (Interaction l'ignore).
        public static int ImageFermeture { get; private set; } = -1;

        protected virtual void Fermer()
        {
            ImageFermeture = Time.frameCount;
            Panneau.gameObject.SetActive(false);
            FlouDeFond.Activer(false, null);
            if (!Mains) return;   // aperçu sans joueur
            Mains.MiniJeuEnCours = false;
            Mains.MenuOuvert = false;
            Mains.Joueur.RegardBloque = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            imagesAReverrouiller = 3;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        protected virtual void Update()
        {
            if (!EstOuvert)
            {
                if (imagesAReverrouiller > 0 && Mains && !Mains.MenuOuvert)
                {
                    imagesAReverrouiller--;
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                return;
            }
            var clavier = Keyboard.current;
            bool fermer = ToucheFerme && Time.frameCount != frameOuverture && clavier != null
                && (clavier.eKey.wasPressedThisFrame || clavier.escapeKey.wasPressedThisFrame);
            if (fermer || !Rafraichir()) Fermer();
        }

        // ───── Briques communes ─────

        // Un texte du panneau, ancré en haut au centre, à « y » sous le haut.
        protected TMPro.TextMeshProUGUI Texte(string nom, float y, float hauteur, int taille, Color couleur, bool gras = false)
        {
            var texte = FabriqueUI.Texte(Panneau, nom, "", taille, TextAnchor.MiddleCenter, couleur);
            if (gras) texte.fontStyle = TMPro.FontStyles.Bold;
            FabriqueUI.Placer(texte.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -y), new Vector2(Panneau.sizeDelta.x - 40f, hauteur));
            return texte;
        }

        // Un bouton dont on peut changer le texte et la couleur.
        protected static (Button bouton, TMPro.TMP_Text libelle) Bouton(Transform parent, string nom, int taille, Color couleur)
        {
            var bouton = FabriqueUI.Bouton(parent, nom, "", taille, couleur);
            return (bouton, bouton.GetComponentInChildren<TMPro.TMP_Text>());
        }
    }
}
