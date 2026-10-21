using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ranch
{
    // L'ambiance de la carte : le post-traitement (le Volume du même objet : couleurs, lueur, vignette) et la brume, qui
    // estompe les montagnes au loin. Sa couleur suit le soleil : bleutée en plein jour, dorée au lever et au coucher,
    // sombre la nuit. Au lancement, la caméra du joueur se met à dessiner le post-traitement, avec un lissage des bords.
    [RequireComponent(typeof(Volume))]
    public class Ambiance : MonoBehaviour
    {
        [Header("Brume")]
        [SerializeField] bool brume = true;
        [Tooltip("Distance (m) où la brume commence.")]
        [SerializeField, Min(0f)] float debutBrume = 120f;
        [Tooltip("Distance (m) où elle cache tout (les montagnes sont vers 500 à 1000 m).")]
        [SerializeField, Min(1f)] float finBrume = 2600f;
        [SerializeField] Color brumeJour = new Color(0.72f, 0.79f, 0.87f);
        [SerializeField] Color brumeAube = new Color(0.93f, 0.68f, 0.5f);
        [SerializeField] Color brumeNuit = new Color(0.05f, 0.06f, 0.1f);

        [Header("Caméra")]
        [Tooltip("Lissage des bords (SMAA) sur la caméra du joueur : moins d'escaliers sur les clôtures et l'herbe.")]
        [SerializeField] bool lissageBords = true;
        [Tooltip("Distance de vue minimale de la caméra (m) : les montagnes et les nuages ne sont pas coupés.")]
        [SerializeField, Min(100f)] float distanceVue = 2200f;

        void Start()
        {
            foreach (var camera in FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                // Seulement les caméras qui dessinent à l'écran (pas celles des icônes ou des miroirs).
                if (camera.targetTexture) continue;
                camera.farClipPlane = Mathf.Max(camera.farClipPlane, distanceVue);
                var donnees = camera.GetUniversalAdditionalCameraData();
                donnees.renderPostProcessing = true;
                if (!lissageBords) continue;
                donnees.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                donnees.antialiasingQuality = AntialiasingQuality.High;
            }
        }

        void Update()
        {
            RenderSettings.fog = brume;
            if (!brume) return;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = debutBrume;
            RenderSettings.fogEndDistance = Mathf.Max(finBrume, debutBrume + 1f);
            // Hauteur du soleil : 1 au zénith, 0 à l'horizon, négative la nuit.
            var soleil = RenderSettings.sun;
            float hauteur = soleil ? -soleil.transform.forward.y : 1f;
            float jour = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.1f, 0.15f, hauteur));
            float doree = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.35f, hauteur));
            RenderSettings.fogColor = Color.Lerp(brumeNuit, Color.Lerp(brumeJour, brumeAube, doree), jour);
        }
    }
}
