using UnityEngine;

namespace Ranch
{
    // L'ESSAI DU PROTOTYPE ÉCONOMIQUE (2026-12-11, Docs/EconomieBoucherie.md) : dans la scène d'essai seulement. Donne au joueur de quoi
    // acheter la boucherie, et la vitesse du temps pour la fenêtre de debug (« Économie : la boucherie, en direct »).
    public class EssaiBoucherie : MonoBehaviour
    {
        [Tooltip("L'argent du joueur au début de l'essai ($) : de quoi acheter la boucherie.")]
        [Min(0)] [SerializeField] int argentDepart = 4000;

        public static EssaiBoucherie Instance { get; private set; }
        public float Vitesse { get; private set; } = 1f;

        void Awake() => Instance = this;
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        void Start()
        {
            int ecart = argentDepart - Argent.Solde;
            if (ecart > 0) Argent.Ajouter(ecart);
            BoucherieIndependante.Noter($"essai : le joueur a {Argent.Solde} $");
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
