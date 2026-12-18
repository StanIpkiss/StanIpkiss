using UnityEngine;

namespace Ranch
{
    // L'ESSAI DU PROTOTYPE ÉCONOMIQUE (2026-12-11, Docs/EconomieBoucherie.md) : dans la scène d'essai seulement. La vitesse
    // du temps, pour la fenêtre de debug (« Économie : la boucherie, en direct »).
    public class EssaiBoucherie : MonoBehaviour
    {
        public static EssaiBoucherie Instance { get; private set; }
        public float Vitesse { get; private set; } = 1f;

        void Awake() => Instance = this;
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        public void ChangerVitesse(float v)
        {
            Vitesse = Mathf.Clamp(v, 0.25f, 8f);
            Time.timeScale = Vitesse;
            BoucherieIndependante.Noter($"essai : vitesse ×{Vitesse:0.#}");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => Instance = null;
    }
}
