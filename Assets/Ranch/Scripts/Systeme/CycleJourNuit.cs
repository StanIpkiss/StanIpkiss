using UnityEngine;

namespace Ranch
{
    // Le soleil suit l'heure de Temps : il se lève à l'est, passe au sud et se couche à l'ouest.
    // La nuit, il s'éteint et la lune (une lumière bleutée, sans ombres) prend le relais ; la lumière
    // ambiante et le ciel s'assombrissent. Posé sur l'objet Soleil (la lumière directionnelle).
    [RequireComponent(typeof(Light))]
    public class CycleJourNuit : MonoBehaviour
    {
        [SerializeField] ReglagesRanch reglages;
        [SerializeField] Temps temps;
        [Tooltip("Lumière de nuit, facultative.")]
        [SerializeField] Light lune;

        [Header("Soleil")]
        [Tooltip("Inclinaison de sa course vers le sud (0 = il passe juste au-dessus de la tête).")]
        [Range(0f, 80f)] [SerializeField] float inclinaison = 30f;
        [Tooltip("Couleur du soleil près de l'horizon (lever, coucher). En plein jour : la couleur de la lumière au lancement.")]
        [SerializeField] Color couleurHorizon = new Color(1f, 0.55f, 0.3f);

        [Header("Nuit")]
        [SerializeField] float intensiteLune = 0.25f;
        [Tooltip("Lumière ambiante la nuit (ciel, horizon, sol). En plein jour : celle de la scène.")]
        [SerializeField] Color ambianceCielNuit = new Color(0.1f, 0.12f, 0.2f);
        [SerializeField] Color ambianceHorizonNuit = new Color(0.07f, 0.08f, 0.12f);
        [SerializeField] Color ambianceSolNuit = new Color(0.04f, 0.04f, 0.05f);
        [Tooltip("Luminosité du ciel la nuit (1 = comme le jour).")]
        [Range(0f, 1f)] [SerializeField] float cielNuit = 0.15f;

        Light soleil;
        float intensiteJour;
        Color couleurJour, ambianceCiel, ambianceHorizon, ambianceSol;
        float intensiteAmbiance;
        Material ciel;
        float expositionCiel;

        void Awake()
        {
            if (!temps) temps = FindAnyObjectByType<Temps>();
            if (!reglages || !temps)
            {
                Debug.LogError($"Ranch : le cycle jour/nuit n'a pas {(!reglages ? "ses réglages" : "d'horloge (Temps)")} : le soleil reste fixe.", this);
                enabled = false;
                return;
            }
            soleil = GetComponent<Light>();
            intensiteJour = soleil.intensity;
            couleurJour = soleil.color;
            ambianceCiel = RenderSettings.ambientSkyColor;
            ambianceHorizon = RenderSettings.ambientEquatorColor;
            ambianceSol = RenderSettings.ambientGroundColor;
            intensiteAmbiance = RenderSettings.ambientIntensity;
            // Une copie du ciel : on l'assombrit sans toucher à l'asset.
            if (RenderSettings.skybox && RenderSettings.skybox.HasProperty("_Exposure"))
            {
                ciel = RenderSettings.skybox = new Material(RenderSettings.skybox);
                expositionCiel = ciel.GetFloat("_Exposure");
            }
        }

        void OnDestroy()
        {
            if (ciel) Destroy(ciel);
        }

        void Update()
        {
            transform.rotation = Quaternion.AngleAxis(-inclinaison, Vector3.right)
                                 * Quaternion.Euler(0f, -90f, 0f) * Quaternion.Euler(AngleSoleil(temps.Heure), 0f, 0f);

            // Hauteur du soleil : 1 au zénith, 0 à l'horizon, négative la nuit.
            float hauteur = -transform.forward.y;
            float jour = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.05f, 0.25f, hauteur));
            soleil.intensity = intensiteJour * jour;
            soleil.color = Color.Lerp(couleurHorizon, couleurJour, Mathf.InverseLerp(0.05f, 0.4f, hauteur));
            if (lune) lune.intensity = intensiteLune * (1f - jour);

            AssombrirAmbiance(jour);
            if (ciel) ciel.SetFloat("_Exposure", expositionCiel * Mathf.Lerp(cielNuit, 1f, jour));
        }

        // Dégradé (Trilight) : les trois couleurs ; couleur unie (Flat) : celle du ciel ; venue du ciel (Skybox) : son intensité.
        void AssombrirAmbiance(float jour)
        {
            switch (RenderSettings.ambientMode)
            {
                case UnityEngine.Rendering.AmbientMode.Trilight:
                    RenderSettings.ambientEquatorColor = Color.Lerp(ambianceHorizonNuit, ambianceHorizon, jour);
                    RenderSettings.ambientGroundColor = Color.Lerp(ambianceSolNuit, ambianceSol, jour);
                    RenderSettings.ambientSkyColor = Color.Lerp(ambianceCielNuit, ambianceCiel, jour);
                    break;
                case UnityEngine.Rendering.AmbientMode.Flat:
                    RenderSettings.ambientSkyColor = Color.Lerp(ambianceCielNuit, ambianceCiel, jour);
                    break;
                default:
                    RenderSettings.ambientIntensity = intensiteAmbiance * Mathf.Lerp(cielNuit, 1f, jour);
                    break;
            }
        }

        // 0° au lever (horizon est), 90° au zénith, 180° au coucher (horizon ouest), puis sous l'horizon la nuit.
        float AngleSoleil(float heure)
        {
            float lever = reglages.heureLeverSoleil, coucher = reglages.heureCoucherSoleil;
            // Lever et coucher à la même heure : un jour de 12 h plutôt qu'une division par zéro.
            float dureeJour = Mathf.Repeat(coucher - lever, 24f);
            if (dureeJour < 0.01f) dureeJour = 12f;
            float depuisLever = Mathf.Repeat(heure - lever, 24f);
            if (depuisLever <= dureeJour) return depuisLever / dureeJour * 180f;
            return 180f + (depuisLever - dureeJour) / (24f - dureeJour) * 180f;
        }
    }
}
