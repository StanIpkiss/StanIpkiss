using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // La cabine d'essayage d'une boutique (2026-11-09, choix de Benjamin : « cabine d'essayage d'abord ») : le joueur dit « Oui, je veux
    // tester » au commerçant → son personnage apparaît au milieu de la boutique, vu à la 3e personne (la caméra tourne autour : clic
    // droit, molette ; M : il marche), l'interface du jeu est cachée, le menu des habits s'ouvre en mode essayage (Chapeau, Haut,
    // Pantalon, Chaussures, Lunettes). « Terminer » ou Échap referme tout, le joueur reprend la main là où il était.
    // La tenue essayée est gardée pour la partie (Tenue) ; son vrai corps (Joueur.fbx, tenue fixe) ne change pas encore : étape suivante.
    // Le joueur est bloqué comme par un menu (Mains.MiniJeuEnCours, MenuOuvert, RegardBloque ; curseur libre) : son corps est caché.
    public class CabineEssayage : MonoBehaviour
    {
        // La tenue essayée par le joueur pendant cette partie (une fiche en mémoire, pas un asset).
        public static ProfilPnj Tenue { get; private set; }

        static CabineEssayage ouverte;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RemettreAZero() { Tenue = null; ouverte = null; }

        Mains mains;
        Camera cameraJoueur;
        GameObject mannequin, cameraCabine;
        MenuCreationPersonnage menu;
        int imageOuverture;

        public static void Ouvrir(Mains mains, Transform commerce, CataloguePiecesPnj catalogue)
        {
            if (ouverte || !mains) return;
            if (!catalogue || !catalogue.prefabPersonnage)
            {
                Debug.LogWarning("Cabine d'essayage : pas de catalogue ou pas de personnage modulable (prefabPersonnage du catalogue).");
                return;
            }
            ouverte = new GameObject("Cabine d'essayage").AddComponent<CabineEssayage>();
            ouverte.Preparer(mains, commerce, catalogue);
        }

        void Preparer(Mains m, Transform commerce, CataloguePiecesPnj catalogue)
        {
            mains = m;
            imageOuverture = Time.frameCount;
            if (!Tenue)
            {
                Tenue = catalogue.ficheJoueur ? Instantiate(catalogue.ficheJoueur) : ScriptableObject.CreateInstance<ProfilPnj>();
                Tenue.name = "Tenue du joueur";
                Tenue.catalogue = catalogue;
                if (!catalogue.ficheJoueur) Tenue.TirerAuHasard(Random.Range(1, int.MaxValue));
            }

            // le personnage du joueur, au milieu de la pièce, face à la porte (sinon devant le joueur)
            Vector3 place = mains.transform.position + mains.transform.forward * 2f;
            Quaternion regard = Quaternion.LookRotation(-Vector3.ProjectOnPlane(mains.transform.forward, Vector3.up));
            var sol = commerce ? commerce.Find("PieceRdc/Sol") : null;
            var porte = commerce ? commerce.Find("PieceRdc/PorteDedans") : null;
            if (sol)
            {
                place = sol.position + Vector3.up * 0.05f;
                if (porte) regard = Quaternion.LookRotation(Vector3.ProjectOnPlane(porte.position - place, Vector3.up).normalized);
                place = Vector3.Lerp(place, porte ? porte.position : place, 0.35f);   // un peu vers la porte : de la place pour la caméra
                if (porte) place.y = porte.position.y;
            }
            mannequin = Instantiate(catalogue.prefabPersonnage, place, regard);
            mannequin.name = "Le joueur (essayage)";
            var apparence = mannequin.GetComponent<ApparencePnj>();
            if (apparence) apparence.Profil = Tenue;

            // la caméra de la cabine ; celle du joueur s'éteint
            cameraJoueur = mains.CameraJoueur ? mains.CameraJoueur.GetComponent<Camera>() : null;
            cameraCabine = new GameObject("Caméra de la cabine");
            var camera = cameraCabine.AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            if (cameraJoueur)
            {
                camera.fieldOfView = cameraJoueur.fieldOfView;
                camera.cullingMask = cameraJoueur.cullingMask | (1 << Mathf.Max(0, LayerMask.NameToLayer(CorpsJoueur.CalqueTete)));
                cameraJoueur.enabled = false;
            }
            UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(camera).renderPostProcessing = true;
            var orbite = cameraCabine.AddComponent<CameraCreateur>();
            orbite.Viser(mannequin.transform, 0.75f, 2.6f);

            // bloqué comme par un menu ; l'interface du jeu cachée
            mains.MiniJeuEnCours = true;
            mains.MenuOuvert = true;
            if (mains.Joueur) mains.Joueur.RegardBloque = true;
            InterfaceJeu.Masquer(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            menu = gameObject.AddComponent<MenuCreationPersonnage>();
            menu.essayage = true;
            menu.Personnage = apparence;
            menu.Fiche = Tenue;
            menu.quandTermine = Fermer;
        }

        void Update()
        {
            var clavier = Keyboard.current;
            if (clavier != null && Time.frameCount > imageOuverture + 1 && clavier.escapeKey.wasPressedThisFrame) Fermer();
        }

        void Fermer()
        {
            if (ouverte != this) return;
            ouverte = null;
            if (mannequin) Destroy(mannequin);
            if (cameraCabine) Destroy(cameraCabine);
            if (cameraJoueur) cameraJoueur.enabled = true;
            if (mains)
            {
                mains.MiniJeuEnCours = false;
                mains.MenuOuvert = false;
                if (mains.Joueur) mains.Joueur.RegardBloque = false;
            }
            InterfaceJeu.Masquer(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            Destroy(gameObject);   // le menu (et sa feuille) avec
        }
    }
}
