using UnityEngine;

namespace Ranch
{
    // Pilote l'Animator du modèle animé de la poule (Assets/Ranch/Modeles/Poule, contrôleur Poule.controller) d'après ce
    // que fait le script Poule : `Vitesse` = vitesse réelle au sol (m/s) ; `Mange` = elle picore (mangeoire, abreuvoir,
    // ou une pause de flânerie où elle picore) ; `HauteurRepas` = hauteur (m, ramenée à une poule adulte) du point qu'elle
    // picore : 0 au sol, ~0,15 dans un bac ; le contrôleur mélange le geste du sol et celui du bac là-dessus.
    // Dans les bras du joueur : immobile.
    // Quand elle va plus vite que la marche de l'animation, l'animation est jouée plus vite (au plus `accelerationMax`)
    // pour que les pieds glissent moins sur le sol.
    [RequireComponent(typeof(Poule))]
    public class PouleAnimation : MonoBehaviour
    {
        [SerializeField] Animator animator;
        [Tooltip("Vitesse au sol (m/s) que fait la marche de l'animation à vitesse 1 et à l'échelle 1.")]
        [SerializeField, Min(0.01f)] float vitesseDeMarche = 0.19f;
        [Tooltip("Vitesse de lecture maximale de la marche (1 = celle de l'animation).")]
        [SerializeField, Min(1f)] float accelerationMax = 2.2f;

        static readonly int ParamVitesse = Animator.StringToHash("Vitesse");
        static readonly int ParamMange = Animator.StringToHash("Mange");
        static readonly int ParamHauteurRepas = Animator.StringToHash("HauteurRepas");

        Poule poule;
        Vector3 dernierePosition;
        float vitesseLissee;

        void Awake()
        {
            poule = GetComponent<Poule>();
            if (!animator) animator = GetComponentInChildren<Animator>();
            dernierePosition = transform.position;
        }

        void Update()
        {
            if (!animator || !animator.isActiveAndEnabled) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // La vitesse se mesure sur la position : la vitesse du CharacterController reste figée quand on n'appelle plus Move.
            Vector3 delta = transform.position - dernierePosition;
            dernierePosition = transform.position;
            delta.y = 0f;
            float vitesse = delta.magnitude / dt;
            if (poule.EstTenue || poule.EstTransportee || vitesse > 4f) vitesse = 0f;   // dans les bras, ou téléportée : pas une marche
            vitesseLissee = Mathf.Lerp(vitesseLissee, vitesse, 1f - Mathf.Exp(-12f * dt));

            animator.SetFloat(ParamVitesse, vitesseLissee);
            animator.SetBool(ParamMange, poule.EnTrainDeManger && !poule.EstTenue && vitesseLissee < 0.05f);
            // Hauteur du point picoré, ramenée à une poule adulte (échelle 1) : le geste du sol (0) se mélange à celui du bac.
            animator.SetFloat(ParamHauteurRepas, poule.HauteurRepas / Mathf.Max(0.05f, transform.localScale.x), 0.15f, dt);

            float reference = vitesseDeMarche * Mathf.Max(0.05f, transform.localScale.x);
            animator.speed = vitesseLissee > 0.1f ? Mathf.Clamp(vitesseLissee / reference, 0.7f, accelerationMax) : 1f;
        }
    }
}
