using UnityEngine;

namespace Ranch
{
    // Les nuages : un grand dôme au-dessus du joueur (prefab Meteo/Nuages), qui le suit pour qu'il soit toujours sous
    // le ciel ; la texture, elle, reste fixe dans le monde et dérive avec le vent. Sa couleur suit le soleil : blancs en
    // plein jour, orangés au lever et au coucher, sombres la nuit. Le dôme s'efface vers l'horizon (vers ses bords).
    public class Nuages : MonoBehaviour
    {
        [SerializeField] Renderer rendu;
        [Tooltip("Taille (m) d'un motif de nuages : plus grand, les nuages sont plus gros et plus espacés.")]
        [SerializeField, Min(10f)] float tailleMotif = 1400f;
        [Tooltip("Vent (m/s) vers l'est (X) et le nord (Y).")]
        [SerializeField] Vector2 vent = new Vector2(5f, 1.5f);

        [Header("Couleurs (l'alpha règle leur opacité)")]
        [SerializeField] Color couleurJour = new Color(1f, 1f, 1f, 0.95f);
        [SerializeField] Color couleurAube = new Color(1f, 0.7f, 0.55f, 0.95f);
        [SerializeField] Color couleurNuit = new Color(0.1f, 0.11f, 0.16f, 0.8f);

        // Les UV du dôme sont en kilomètres (posés par le générateur).
        const float UniteUV = 1000f;

        Material materiau;
        Camera suivie;
        Vector2 derive;
        // Rayon du dôme à l'échelle 1 (m), lu sur son mesh.
        float rayon;

        void Awake()
        {
            if (!rendu) rendu = GetComponent<Renderer>();
            if (rendu) materiau = rendu.material;
            var filtre = GetComponent<MeshFilter>();
            rayon = filtre && filtre.sharedMesh ? filtre.sharedMesh.bounds.extents.x : 1650f;
        }

        void OnDestroy()
        {
            if (materiau) Destroy(materiau);
        }

        void LateUpdate()
        {
            if (!materiau) return;
            if (!suivie) suivie = CameraSuivie();
            float echelle = 1f;
            if (suivie)
            {
                var p = suivie.transform.position;
                transform.position = new Vector3(p.x, transform.position.y, p.z);
                // Le bord du dôme reste en deçà de la distance de vue (sinon on verrait le cercle où il est coupé).
                echelle = Mathf.Min(1f, suivie.farClipPlane * 0.92f / Mathf.Max(rayon, 1f));
                transform.localScale = new Vector3(echelle, 1f, echelle);
            }

            // La texture reste au même endroit du monde (le dôme bouge sous elle), décalée par le vent.
            derive += vent * Time.deltaTime;
            Vector2 monde = new Vector2(transform.position.x, transform.position.z) - derive;
            materiau.SetTextureScale("_BaseMap", Vector2.one * (UniteUV * echelle / tailleMotif));
            materiau.SetTextureOffset("_BaseMap", monde / tailleMotif);

            var soleil = RenderSettings.sun;
            float hauteur = soleil ? -soleil.transform.forward.y : 1f;
            float jour = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.12f, 0.12f, hauteur));
            float doree = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f, 0.3f, hauteur));
            materiau.SetColor("_BaseColor", Color.Lerp(couleurNuit, Color.Lerp(couleurJour, couleurAube, doree), jour));
        }

        // La caméra qui dessine à l'écran (celle du joueur).
        static Camera CameraSuivie()
        {
            if (Camera.main) return Camera.main;
            foreach (var camera in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (!camera.targetTexture && camera.isActiveAndEnabled) return camera;
            return null;
        }
    }
}
