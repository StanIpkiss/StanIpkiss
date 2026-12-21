using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Base des menus de PNJ (acheteur de bêtes, vendeur de terrains) : un panneau
    // ouvert avec la souris libre ; [E] ou Échap le referme.
    // Après l'Interaction : la touche qui ouvre ne referme pas dans la même frame.
    [DefaultExecutionOrder(10)]
    public abstract class MenuPnj : MonoBehaviour
    {
        [SerializeField] protected ReglagesRanch reglages;
        [SerializeField] GameObject panneau;
        [SerializeField] Key toucheFermer = Key.E;

        protected Mains mains;
        protected GameObject Panneau => panneau;
        int frameOuverture;

        protected virtual void Awake()
        {
            // une boutique réglable (Boutique, 2026-11-11) n'a pas de panneau : elle s'ouvre dans l'interface des commerces
            if (panneau) panneau.SetActive(false);
            // Règle « aucun texte d'aide à l'écran » (2026-12-21) : l'ancienne ligne d'aide des panneaux de magasin et de vente
            // (« Clic : voir un produit · Molette : défiler · [E] ou Échap : fermer », objet « Aide » posé par ConstructeurMagasin) reste dans
            // les scènes déjà construites : on la cache ici, sans toucher aux scènes. Le générateur ne la crée plus.
            var aide = panneau ? panneau.transform.Find("Aide") : null;
            if (aide) aide.gameObject.SetActive(false);
        }

        // Un panneau de menu resté dans le Canvas sans son commerçant (supprimé avec son bâtiment) : plus personne ne le cachait, il s'affichait vide au
        // lancement (2026-11-02 : « MenuFoin » dans le bac à sable, le marchand de foin supprimé). À chaque scène chargée (après les Awake : les menus
        // présents ont déjà caché le leur), un panneau « Menu… » à la racine d'un Canvas, affiché, qu'aucun menu ne gère, est caché.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Brancher()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= ApresChargement;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += ApresChargement;
        }

        static void ApresChargement(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            var geres = new System.Collections.Generic.HashSet<GameObject>();
            foreach (var m in FindObjectsByType<MenuPnj>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (m.panneau) geres.Add(m.panneau);
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas) continue;
                foreach (Transform enfant in canvas.transform)
                {
                    if (!enfant.gameObject.activeSelf || !enfant.name.StartsWith("Menu") || geres.Contains(enfant.gameObject)) continue;
                    enfant.gameObject.SetActive(false);
                    Debug.Log($"Ranch : panneau « {enfant.name} » caché : aucun menu ne le gère (son commerçant a été supprimé ?). On peut le supprimer de la scène.", enfant);
                }
            }
        }

        // Les horaires du commerçant qui l'ouvre (facultatif) : le menu se referme à la fermeture.
        HorairesOuverture horaires;

        public void Ouvrir(Mains mainsDuJoueur, HorairesOuverture horairesDuCommerce = null)
        {
            mains = mainsDuJoueur;
            horaires = horairesDuCommerce;
            // un autre menu prend sa place (MenuMagasin « Menu Commerce » : l'interface des commerces, 2026-11-11) : son panneau reste caché
            ouvertAilleurs = OuvrirAilleurs(horairesDuCommerce);
            if (ouvertAilleurs) return;
            frameOuverture = Time.frameCount;
            if (!panneau) { Debug.LogWarning($"Ranch : {name} n'a pas de panneau de menu.", this); return; }
            panneau.SetActive(true);
            // Une scène sans EventSystem (la carte principale…) : les clics n'arriveraient pas au menu.
            var canvas = panneau.GetComponentInParent<Canvas>();
            if (canvas) FabriqueUI.AssurerClics(canvas.rootCanvas);
            mains.MiniJeuEnCours = true;
            mains.MenuOuvert = true;
            mains.Joueur.RegardBloque = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            imagesAReverrouiller = 0;
            SonsInterface.Ouverture();   // le son d'ouverture des menus (pancarte prise) ; ouvert ailleurs, c'est l'autre interface qui le joue
        }

        // Après la fermeture : dans l'éditeur, Échap libère le curseur juste après qu'on l'a verrouillé (souris invisible, caméra figée) ;
        // on le reverrouille encore quelques images (comme MenuFlottant).
        int imagesAReverrouiller;

        protected void Fermer()
        {
            // ouvert dans une autre interface (MenuCommerce) : c'est elle qui se ferme (son panneau à lui n'a jamais été montré)
            if (ouvertAilleurs)
            {
                ouvertAilleurs = false;
                FermerAilleurs();
                return;
            }
            if (panneau && panneau.activeSelf) SonsInterface.Fermeture();   // seulement s'il était ouvert : pas de son pour un menu déjà fermé
            if (panneau) panneau.SetActive(false);
            if (!mains) return;
            mains.MiniJeuEnCours = false;
            mains.MenuOuvert = false;
            mains.Joueur.RegardBloque = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            imagesAReverrouiller = 3;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        void Update()
        {
            if (!panneau || !panneau.activeSelf)
            {
                if (imagesAReverrouiller > 0 && mains && !mains.MenuOuvert)
                {
                    imagesAReverrouiller--;
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                return;
            }
            var clavier = Keyboard.current;
            bool fermer = FermeAuClavier && Time.frameCount != frameOuverture && clavier != null
                && (clavier[toucheFermer].wasPressedThisFrame || clavier.escapeKey.wasPressedThisFrame);
            if (fermer || (horaires && !horaires.Ouvert) || !Rafraichir()) Fermer();
        }

        // Vrai : le menu s'est ouvert ailleurs (une autre interface) ; « mains » est déjà posé.
        protected virtual bool OuvrirAilleurs(HorairesOuverture horairesDuCommerce) => false;
        protected virtual void FermerAilleurs() { }
        bool ouvertAilleurs;

        // Faux : [E] et Échap ne referment pas, seul un bouton du menu le fait.
        protected virtual bool FermeAuClavier => true;

        // Met le contenu à jour chaque frame ; faux pour fermer (plus rien à montrer).
        protected abstract bool Rafraichir();
    }
}
