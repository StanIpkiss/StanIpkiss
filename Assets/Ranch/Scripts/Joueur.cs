using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Déplacement à la première personne. Lit le clavier/souris directement
    // (nouveau Input System) : un prototype n'a pas besoin d'un asset d'actions.
    [RequireComponent(typeof(CharacterController))]
    public class Joueur : MonoBehaviour
    {
        [SerializeField] Transform cameraJoueur;
        [SerializeField] float vitesseMarche = 5f;
        [Tooltip("Degrés par pixel de mouvement de souris.")]
        [SerializeField] float sensibiliteSouris = 0.12f;
        [SerializeField] float gravite = -20f;

        CharacterController controleur;
        float inclinaisonCamera;
        float vitesseVerticale;

        // Pendant un geste (puiser, verser) on peut regarder mais pas marcher.
        public bool DeplacementBloque { get; set; }

        // Pendant un mini-jeu, la souris sert au geste et la caméra est cadrée ailleurs.
        public bool RegardBloque { get; set; }

        void Awake()
        {
            controleur = GetComponent<CharacterController>();
        }

        void Start()
        {
            VerrouillerCurseur();
        }

        static void VerrouillerCurseur()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void Update()
        {
            var clavier = Keyboard.current;
            var souris = Mouse.current;

            // Dans l'éditeur, Échap libère le curseur : un clic dans la vue Game le recapture.
            // Pas pendant un menu : le clic sert alors aux boutons.
            if (!RegardBloque && souris != null && souris.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
                VerrouillerCurseur();

            Vector2 direction = Vector2.zero;
            if (!DeplacementBloque && clavier != null)
            {
                // Touches PHYSIQUES : wKey = la touche en haut à gauche, donc Z sur AZERTY
                // et W sur QWERTY. ZQSD et WASD marchent sans rien configurer.
                if (clavier.wKey.isPressed) direction.y += 1f;
                if (clavier.sKey.isPressed) direction.y -= 1f;
                if (clavier.dKey.isPressed) direction.x += 1f;
                if (clavier.aKey.isPressed) direction.x -= 1f;
            }

            if (!RegardBloque)
            {
                if (souris != null)
                {
                    // Le delta souris est déjà par frame : pas de Time.deltaTime ici.
                    Vector2 delta = souris.delta.ReadValue() * sensibiliteSouris;
                    transform.Rotate(0f, delta.x, 0f);
                    inclinaisonCamera = Mathf.Clamp(inclinaisonCamera - delta.y, -85f, 85f);
                }
                cameraJoueur.localEulerAngles = new Vector3(inclinaisonCamera, 0f, 0f);
            }

            Vector3 deplacement = transform.forward * direction.y + transform.right * direction.x;
            deplacement = Vector3.ClampMagnitude(deplacement, 1f) * vitesseMarche;

            if (controleur.isGrounded && vitesseVerticale < 0f) vitesseVerticale = -2f;
            vitesseVerticale += gravite * Time.deltaTime;
            deplacement.y = vitesseVerticale;

            if (controleur.enabled) controleur.Move(deplacement * Time.deltaTime);
        }
    }
}
