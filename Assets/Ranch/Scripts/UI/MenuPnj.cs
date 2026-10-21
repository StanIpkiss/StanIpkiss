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
            panneau.SetActive(false);
        }

        // Les horaires du commerçant qui l'ouvre (facultatif) : le menu se referme à la fermeture.
        HorairesOuverture horaires;

        public void Ouvrir(Mains mainsDuJoueur, HorairesOuverture horairesDuCommerce = null)
        {
            mains = mainsDuJoueur;
            horaires = horairesDuCommerce;
            frameOuverture = Time.frameCount;
            panneau.SetActive(true);
            // Une scène sans EventSystem (la carte principale…) : les clics n'arriveraient pas au menu.
            var canvas = panneau.GetComponentInParent<Canvas>();
            if (canvas) FabriqueUI.AssurerClics(canvas.rootCanvas);
            mains.MiniJeuEnCours = true;
            mains.MenuOuvert = true;
            mains.Joueur.RegardBloque = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        protected void Fermer()
        {
            panneau.SetActive(false);
            mains.MiniJeuEnCours = false;
            mains.MenuOuvert = false;
            mains.Joueur.RegardBloque = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        void Update()
        {
            if (!panneau.activeSelf) return;
            var clavier = Keyboard.current;
            bool fermer = FermeAuClavier && Time.frameCount != frameOuverture && clavier != null
                && (clavier[toucheFermer].wasPressedThisFrame || clavier.escapeKey.wasPressedThisFrame);
            if (fermer || (horaires && !horaires.Ouvert) || !Rafraichir()) Fermer();
        }

        // Faux : [E] et Échap ne referment pas, seul un bouton du menu le fait.
        protected virtual bool FermeAuClavier => true;

        // Met le contenu à jour chaque frame ; faux pour fermer (plus rien à montrer).
        protected abstract bool Rafraichir();
    }
}
