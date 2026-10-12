using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Déplacement à la première personne : marcher, sprinter, s'accroupir, sauter. Lit le clavier/souris
    // directement (nouveau Input System) : un prototype n'a pas besoin d'un asset d'actions.
    // Tout se règle sur le prefab Joueur.
    [RequireComponent(typeof(CharacterController))]
    public class Joueur : MonoBehaviour
    {
        [SerializeField] Transform cameraJoueur;
        [SerializeField] float vitesseMarche = 5f;
        [Tooltip("Degrés par pixel de mouvement de souris.")]
        [SerializeField] float sensibiliteSouris = 0.12f;
        [SerializeField] float gravite = -20f;
        [Tooltip("Accélération au sol (m/s²) : plus bas, on démarre et on s'arrête plus en douceur.")]
        [SerializeField, Min(1f)] float accelerationSol = 40f;
        [Tooltip("Accélération en l'air (m/s²) : on garde un peu de contrôle pendant un saut.")]
        [SerializeField, Min(0f)] float accelerationAir = 8f;

        [Header("Sprint")]
        [SerializeField] Key toucheSprint = Key.LeftShift;
        [Tooltip("Vitesse en sprintant (m/s), seulement en avançant.")]
        [SerializeField] float vitesseSprint = 8f;

        [Header("Accroupi")]
        [SerializeField] Key toucheAccroupi = Key.LeftCtrl;
        [Tooltip("Coché : accroupi tant que la touche est enfoncée. Décoché : la touche bascule debout / accroupi.")]
        [SerializeField] bool accroupiMaintenu = true;
        [Tooltip("Hauteur du corps accroupi (m) ; debout, c'est celle du CharacterController.")]
        [SerializeField, Min(0.5f)] float hauteurAccroupi = 1.1f;
        [Tooltip("Vitesse accroupi (m/s).")]
        [SerializeField] float vitesseAccroupi = 2.2f;
        [Tooltip("Secondes pour s'accroupir ou se relever.")]
        [SerializeField, Min(0.01f)] float dureeAccroupi = 0.15f;

        [Header("Saut")]
        [SerializeField] Key toucheSaut = Key.Space;
        [Tooltip("Hauteur du saut (m).")]
        [SerializeField, Min(0f)] float hauteurSaut = 1.1f;
        [Tooltip("On peut encore sauter pendant ce temps (s) après avoir quitté le sol (au bord d'un talus) : le saut " +
                 "ne rate pas d'un rien.")]
        [SerializeField, Min(0f)] float tempsGraceSaut = 0.12f;

        CharacterController controleur;
        float inclinaisonCamera;
        float vitesseVerticale;
        Vector3 vitesseHorizontale;
        float dernierSol = float.NegativeInfinity;
        // Debout : la hauteur du corps et de la caméra au départ ; « hauteur » est celle du moment.
        float hauteurDebout, cameraDebout, hauteur;
        bool veutAccroupi;

        // Pendant un geste (puiser, verser) on peut regarder mais pas marcher.
        public bool DeplacementBloque { get; set; }

        // Pendant un mini-jeu, la souris sert au geste et la caméra est cadrée ailleurs.
        public bool RegardBloque { get; set; }

        public bool Accroupi => hauteur < hauteurDebout - 0.01f;

        void Awake()
        {
            controleur = GetComponent<CharacterController>();
            hauteurDebout = hauteur = controleur.height;
            cameraDebout = cameraJoueur.localPosition.y;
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

            bool libre = !DeplacementBloque && clavier != null && controleur.enabled;
            Vector2 direction = Vector2.zero;
            if (libre)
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

            Accroupir(libre && AccroupiVoulu(clavier));

            bool auSol = controleur.isGrounded;
            if (auSol) dernierSol = Time.time;

            // Vitesse voulue : accroupi, sprint (en avançant, debout, au sol), ou marche.
            bool sprint = libre && !Accroupi && auSol && direction.y > 0f && clavier[toucheSprint].isPressed;
            float vitesse = Accroupi ? vitesseAccroupi : sprint ? vitesseSprint : vitesseMarche;
            Vector3 voulue = Vector3.ClampMagnitude(transform.forward * direction.y + transform.right * direction.x, 1f) * vitesse;
            vitesseHorizontale = Vector3.MoveTowards(vitesseHorizontale, voulue, (auSol ? accelerationSol : accelerationAir) * Time.deltaTime);

            // Saut : au sol (ou juste après l'avoir quitté), debout.
            if (libre && clavier[toucheSaut].wasPressedThisFrame && !Accroupi && Time.time - dernierSol <= tempsGraceSaut && vitesseVerticale <= 0f)
            {
                vitesseVerticale = Mathf.Sqrt(2f * -gravite * hauteurSaut);
                dernierSol = float.NegativeInfinity;
            }
            else if (auSol && vitesseVerticale < 0f) vitesseVerticale = -2f;
            vitesseVerticale += gravite * Time.deltaTime;

            Vector3 deplacement = vitesseHorizontale;
            deplacement.y = vitesseVerticale;
            if (controleur.enabled)
            {
                var contacts = controleur.Move(deplacement * Time.deltaTime);
                // La tête touche un plafond : le saut s'arrête là.
                if ((contacts & CollisionFlags.Above) != 0 && vitesseVerticale > 0f) vitesseVerticale = 0f;
            }
            else vitesseHorizontale = Vector3.zero;
        }

        // Maintenu : enfoncée = accroupi. Bascule : chaque appui change d'état.
        bool AccroupiVoulu(Keyboard clavier)
        {
            if (accroupiMaintenu) return clavier[toucheAccroupi].isPressed;
            if (clavier[toucheAccroupi].wasPressedThisFrame) veutAccroupi = !veutAccroupi;
            return veutAccroupi;
        }

        // Le corps rapetisse (pieds au sol), la caméra descend d'autant. On ne se relève pas sous un obstacle.
        void Accroupir(bool voulu)
        {
            if (!controleur.enabled) voulu = false;
            float cible = voulu ? hauteurAccroupi : hauteurDebout;
            if (cible > hauteur && !PlaceAuDessus(hauteurDebout - hauteur)) cible = hauteur;
            hauteur = Mathf.MoveTowards(hauteur, cible, (hauteurDebout - hauteurAccroupi) / dureeAccroupi * Time.deltaTime);
            controleur.height = hauteur;
            controleur.center = new Vector3(controleur.center.x, hauteur / 2f, controleur.center.z);
            // La caméra suit, sauf quand un mini-jeu ou le PC la tient ailleurs.
            if (!RegardBloque && cameraJoueur.parent == transform)
            {
                var position = cameraJoueur.localPosition;
                cameraJoueur.localPosition = new Vector3(position.x, cameraDebout - (hauteurDebout - hauteur), position.z);
            }
        }

        // Y a-t-il la place de grandir de « montee » au-dessus de la tête ?
        bool PlaceAuDessus(float montee)
        {
            if (montee <= 0.001f) return true;
            float rayon = controleur.radius * 0.95f;
            Vector3 tete = transform.position + Vector3.up * (hauteur - controleur.radius);
            return !Physics.SphereCast(tete, rayon, Vector3.up, out _, montee, ~0, QueryTriggerInteraction.Ignore);
        }
    }
}
