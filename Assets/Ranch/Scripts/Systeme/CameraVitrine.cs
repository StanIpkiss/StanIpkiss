using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Une caméra libre pour les scènes d'essai des assets (VitrineExterieur) : on vole dans la scène, sans joueur, et on passe du jour à la nuit.
    // Déplacement : les touches du joueur (position physique : ZQSD sur un clavier français), Maj : plus vite, Espace / Ctrl : monter, descendre,
    // N : jour ou nuit, B : saison suivante, V : niveau de vent suivant, Échap : rend la souris. La nuit reprend les valeurs de CycleJourNuit.
    public class CameraVitrine : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] float vitesse = 5f;
        [SerializeField, Min(0.1f)] float vitesseRapide = 16f;
        [SerializeField, Min(0.01f)] float sensibilite = 0.12f;
        [SerializeField] Light soleil;
        [SerializeField] Light lune;
        [SerializeField] Color cielNuit = new Color(0.1f, 0.12f, 0.2f);
        [SerializeField] Color horizonNuit = new Color(0.07f, 0.08f, 0.12f);
        [SerializeField] Color solNuit = new Color(0.04f, 0.04f, 0.05f);
        [Tooltip("Le sol de la parcelle qui suit la saison.")]
        [SerializeField] Renderer solSaison;
        [Tooltip("Sa couleur : printemps, été, automne, hiver.")]
        [SerializeField] Color[] couleursSol = { new Color(0.27f, 0.37f, 0.15f), new Color(0.46f, 0.42f, 0.2f), new Color(0.3f, 0.35f, 0.16f), new Color(0.8f, 0.83f, 0.86f) };

        Color cielJour, horizonJour, solJour;
        float lacet, tangage;
        bool nuit;
        Material matSol;            // l'instance du matériau du sol (créée une fois par .material)
        Color derniereCouleurSol;

        void Start()
        {
            cielJour = RenderSettings.ambientSkyColor;
            horizonJour = RenderSettings.ambientEquatorColor;
            solJour = RenderSettings.ambientGroundColor;
            Vector3 angles = transform.eulerAngles;
            lacet = angles.y;
            tangage = angles.x > 180f ? angles.x - 360f : angles.x;
            if (lune) lune.enabled = false;
            DynamicGI.UpdateEnvironment();     // sans cela, la lumière ambiante d'une scène construite par code reste à zéro : les ombres sortent noires
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // Pose la caméra à un endroit, dans une direction (points de vue d'une scène d'essai) : la souris repart de là.
        public void Placer(Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
            Vector3 angles = rotation.eulerAngles;
            lacet = angles.y;
            tangage = angles.x > 180f ? angles.x - 360f : angles.x;
        }

        void OnDestroy()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Update()
        {
            var clavier = Keyboard.current;
            var souris = Mouse.current;
            if (clavier == null || souris == null) return;
            if (clavier.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            if (souris.leftButton.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            if (clavier.nKey.wasPressedThisFrame) ChangerHeure();
            if (clavier.bKey.wasPressedThisFrame) Saison.Suivante();
            if (clavier.vKey.wasPressedThisFrame) Vent.Suivant();
            if (solSaison)
            {
                Vector4 p = Saison.Poids;
                var voulue = couleursSol[0] * p.x + couleursSol[1] * p.y + couleursSol[2] * p.z + couleursSol[3] * p.w;
                // une seule instance du matériau (gardée), et on n'écrit que si la couleur change
                if (!matSol) { matSol = solSaison.material; derniereCouleurSol = voulue; matSol.color = voulue; }
                else if (voulue != derniereCouleurSol) { derniereCouleurSol = voulue; matSol.color = voulue; }
            }

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = souris.delta.ReadValue() * sensibilite;
                lacet += delta.x;
                tangage = Mathf.Clamp(tangage - delta.y, -89f, 89f);
                transform.rotation = Quaternion.Euler(tangage, lacet, 0f);
            }
            Vector3 direction = Vector3.zero;
            if (clavier.wKey.isPressed) direction += transform.forward;
            if (clavier.sKey.isPressed) direction -= transform.forward;
            if (clavier.dKey.isPressed) direction += transform.right;
            if (clavier.aKey.isPressed) direction -= transform.right;
            if (clavier.spaceKey.isPressed) direction += Vector3.up;
            if (clavier.leftCtrlKey.isPressed) direction -= Vector3.up;
            float v = clavier.leftShiftKey.isPressed ? vitesseRapide : vitesse;
            transform.position += direction.normalized * (v * Time.unscaledDeltaTime);
        }

        void ChangerHeure()
        {
            nuit = !nuit;
            if (soleil) soleil.enabled = !nuit;
            if (lune) lune.enabled = nuit;
            RenderSettings.ambientSkyColor = nuit ? cielNuit : cielJour;
            RenderSettings.ambientEquatorColor = nuit ? horizonNuit : horizonJour;
            RenderSettings.ambientGroundColor = nuit ? solNuit : solJour;
            DynamicGI.UpdateEnvironment();
        }
    }
}
