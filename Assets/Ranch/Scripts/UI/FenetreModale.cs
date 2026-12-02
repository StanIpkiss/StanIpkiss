using UnityEngine;

namespace Ranch
{
    // UNE FENÊTRE QUI PREND LA MAIN (audit 2026-12-02 : chaque fenêtre refaisait à la main la même mise en place, et rien ne la défaisait si
    // elle était détruite autrement, par un changement de scène : le HUD restait caché, InterfaceJeu.Masquer étant un compteur) : à
    // l'ouverture, la souris libre, le regard arrêté, le joueur « en mini-jeu » et « menu ouvert », le HUD caché ; à la fermeture, l'inverse,
    // UNE fois, même si la fenêtre est détruite sans être fermée (OnDestroy).
    public abstract class FenetreModale : MonoBehaviour
    {
        protected Mains mains;
        bool prise;

        // La fenêtre s'ouvre : elle prend la main du joueur (avec le son d'ouverture).
        protected void PrendreLaMain(Mains joueur)
        {
            mains = joueur;
            if (prise) return;
            prise = true;
            if (mains)
            {
                mains.MiniJeuEnCours = true;
                mains.MenuOuvert = true;
                if (mains.Joueur) mains.Joueur.RegardBloque = true;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            InterfaceJeu.Masquer(true);
            SonsInterface.Ouverture();
        }

        // La fenêtre se ferme : tout est rendu (son de fermeture si demandé). Sans effet la 2e fois.
        protected void RendreLaMain(bool sonFermeture)
        {
            if (!prise) return;
            prise = false;
            if (mains)
            {
                mains.MiniJeuEnCours = false;
                mains.MenuOuvert = false;
                if (mains.Joueur) mains.Joueur.RegardBloque = false;
            }
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            InterfaceJeu.Masquer(false);
            if (sonFermeture) SonsInterface.Fermeture();
        }

        protected virtual void OnDestroy() => RendreLaMain(false);
    }
}
