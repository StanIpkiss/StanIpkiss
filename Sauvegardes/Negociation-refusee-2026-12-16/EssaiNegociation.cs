using UnityEngine;

namespace Ranch
{
    // L'ESSAI DE LA NÉGOCIATION (2026-12-16, Docs/NegociationBoucherie.md) : dans sa scène seulement. L'argent de départ de John et la vitesse du
    // temps, pour la fenêtre de debug (« Négocier avec la boucherie, en direct »).
    [DefaultExecutionOrder(-50)]
    public class EssaiNegociation : MonoBehaviour
    {
        [Tooltip("L'argent de John au début de l'essai ($, fictif).")]
        [Min(0)] [SerializeField] int argentDepart = 1500;

        public static EssaiNegociation Instance { get; private set; }
        public float Vitesse { get; private set; } = 1f;

        void Awake() { Instance = this; Argent.Restaurer(argentDepart); }
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        public void ChangerVitesse(float v)
        {
            Vitesse = Mathf.Clamp(v, 0.25f, 8f);
            Time.timeScale = Vitesse;
            NegociationBoucherie.Noter($"essai : vitesse ×{Vitesse:0.#}");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => Instance = null;
    }
}
