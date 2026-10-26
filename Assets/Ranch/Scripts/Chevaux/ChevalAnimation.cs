using UnityEngine;

namespace Ranch
{
    // Pilote l'Animator du modèle animé du cheval (Modeles/Cheval, contrôleur Cheval.controller) d'après ce que fait le script Cheval, comme
    // PouleAnimation pour la poule. Posé sur la racine du prefab Chevaux/Cheval, à côté de Cheval et d'AnimationCheval (celui-ci continue de
    // calculer, caché, le tangage et le roulis que ressent le cavalier).
    //  - `Vitesse` : vitesse au sol (m/s, toujours positive) ; `Recule` : il va en arrière ; `Tourne` : -1 gauche, +1 droite (il pivote sur
    //    place : ne compte que presque à l'arrêt) ; `Mange` : à son râtelier ou son bac ; `Saute` : il quitte le sol en sautant ;
    //    `Cabre` : la peur le fait se cabrer.
    //  - La vitesse de lecture suit la vitesse au sol pour que les sabots glissent peu (`vitesseDeMarche`... : la vitesse au sol que fait chaque
    //    allure de l'animation à vitesse 1 ; mesurées sur les clips, à l'échelle du prefab).
    //  - Le regard (RegardCheval) : libre (devant lui) quand il est monté ; sinon il suit des yeux le joueur à moins de `distanceRegard`.
    [RequireComponent(typeof(Cheval))]
    public class ChevalAnimation : MonoBehaviour
    {
        [SerializeField] Animator animator;
        [SerializeField] RegardCheval regard;
        [Header("Allures du contrôleur")]
        [Tooltip("La vitesse (m/s) que le contrôleur voit quand le cheval tient le pas, le trot, le galop de son script `Cheval` : les clips ont leur " +
                 "propre rythme (marche vers 1,8 m/s, trot vers 4, galop vers 9), alors que les allures du prefab Cheval sont réglées à part " +
                 "(à 4 m/s, le pas du prefab ferait jouer le trot). Entre deux allures, la vitesse se mélange.")]
        [SerializeField] Vector3 vitessesDesAllures = new Vector3(1.8f, 4f, 9f);
        [Header("Vitesse au sol (m/s) d'une allure jouée à vitesse 1")]
        [SerializeField, Min(0.1f)] float vitesseDeMarche = 1.15f;
        [SerializeField, Min(0.1f)] float vitesseDeTrot = 2.7f;
        [SerializeField, Min(0.1f)] float vitesseDeCanter = 5f;
        [SerializeField, Min(0.1f)] float vitesseDeGalop = 9.5f;
        [Tooltip("Bornes de la vitesse de lecture d'une allure.")]
        [SerializeField, Min(0.1f)] float lectureMin = 0.6f;
        [SerializeField, Min(1f)] float lectureMax = 1.6f;
        [Header("Saut (clip jump_full, 1,1 s)")]
        [Tooltip("Instant du clip (s) où le saut commence à l'écran : le clip démarre accroupi, les postérieurs ne poussent qu'à 0,47 s. Le clip est " +
                 "lancé à cet instant (réglé dans le contrôleur), pour que le cheval se lève avec l'animation.")]
        [SerializeField, Min(0f)] float departDuClipSaut = 0.39f;
        [Tooltip("Instant du clip (s) où les antérieurs redescendent en position de contact avec le sol.")]
        [SerializeField, Min(0.1f)] float contactAvantDuClipSaut = 0.70f;
        [Tooltip("Instant du clip (s) où les postérieurs retouchent le sol.")]
        [SerializeField, Min(0.1f)] float atterrissageDuClipSaut = 0.93f;
        [Tooltip("Quand les antérieurs se préparent à toucher le sol, en part du temps passé en l'air (1 = à l'atterrissage : ils se préparent trop tôt si le " +
                 "saut est haut).")]
        [SerializeField, Range(0.5f, 1f)] float partContactAvant = 0.85f;
        [Header("Divers")]
        [Tooltip("Vitesse de rotation (degrés/s) pour tourner à fond sur place.")]
        [SerializeField, Min(1f)] float rotationMax = 50f;
        [Tooltip("Il regarde le joueur qui passe à moins de cette distance (m), quand il n'est pas monté.")]
        [SerializeField, Min(0f)] float distanceRegard = 9f;

        // Les seuils de l'état du contrôleur (les mêmes que dans AjoutModeleCheval) : ils donnent l'allure en cours, donc la vitesse de lecture.
        const float SeuilMarche = 0.3f, SeuilTrot = 3f, SeuilCanter = 6f, SeuilGalop = 8f;

        static readonly int ParamVitesse = Animator.StringToHash("Vitesse");
        static readonly int ParamTourne = Animator.StringToHash("Tourne");
        static readonly int ParamMange = Animator.StringToHash("Mange");
        static readonly int ParamGalop = Animator.StringToHash("Galop");
        static readonly int ParamRecule = Animator.StringToHash("Recule");
        static readonly int ParamCabre = Animator.StringToHash("Cabre");
        static readonly int ParamSaute = Animator.StringToHash("Saute");

        Cheval cheval;
        float vitesseLissee, tourneLisse;
        bool etaitAuSol = true, cabraitDeja, enSaut;
        float vitesseSautAvant = 1f, vitesseSautFin = 1f, tempsEnLAir, debutSaut;

        void Awake()
        {
            cheval = GetComponent<Cheval>();
            if (!animator) animator = GetComponentInChildren<Animator>();
            if (!regard) regard = GetComponentInChildren<RegardCheval>();
        }

        void Update()
        {
            if (!animator || !animator.isActiveAndEnabled) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float v = cheval.Vitesse;
            float k = 1f - Mathf.Exp(-12f * dt);
            vitesseLissee = Mathf.Lerp(vitesseLissee, VuParLeControleur(Mathf.Abs(v)), k);
            tourneLisse = Mathf.Lerp(tourneLisse, Mathf.Clamp(cheval.VitesseLacet / rotationMax, -1f, 1f), 1f - Mathf.Exp(-8f * dt));
            bool recule = v < -SeuilMarche;
            animator.SetFloat(ParamVitesse, recule ? 0f : vitesseLissee);
            animator.SetBool(ParamRecule, recule);
            animator.SetBool(ParamGalop, cheval.GalopDemande && !recule);
            animator.SetFloat(ParamTourne, tourneLisse);
            animator.SetBool(ParamMange, cheval.EnTrainDeManger && vitesseLissee < SeuilMarche);

            // Un saut : il quitte le sol en montant. Un cabrage : la peur passe un seuil.
            bool auSol = cheval.AuSol;
            if (etaitAuSol && !auSol && cheval.VitesseVerticale > 1.5f)
            {
                animator.SetTrigger(ParamSaute);
                // Le clip est joué à la vitesse qui le fait retomber quand le cheval retombe (temps en l'air = 2 v / g).
                float enLAir = 2f * cheval.VitesseVerticale / Mathf.Max(1f, cheval.GravitePositive);
                // Deux vitesses : jusqu'au moment où les antérieurs redescendent (`partContactAvant` du temps en l'air), puis jusqu'à l'atterrissage :
                // les pattes ne se mettent en position de contact qu'une fois le cheval près du sol, même quand le saut est haut.
                float tAvant = Mathf.Max(0.05f, enLAir * partContactAvant);
                vitesseSautAvant = Mathf.Clamp((contactAvantDuClipSaut - departDuClipSaut) / tAvant, 0.3f, 2f);
                vitesseSautFin = Mathf.Clamp((atterrissageDuClipSaut - contactAvantDuClipSaut) / Mathf.Max(0.05f, enLAir - tAvant), 0.3f, 3f);
                tempsEnLAir = tAvant;
                debutSaut = Time.time;
                enSaut = true;
            }
            if (enSaut && auSol && !etaitAuSol) enSaut = false;
            etaitAuSol = auSol;
            bool cabre = cheval.Cabrage > 0.5f;
            if (cabre && !cabraitDeja) animator.SetTrigger(ParamCabre);
            cabraitDeja = cabre;

            animator.speed = enSaut ? (Time.time - debutSaut < tempsEnLAir ? vitesseSautAvant : vitesseSautFin) : VitesseDeLecture();
            Regarder();
        }

        // La vitesse du jeu ramenée à celle des clips : 0 -> 0, pas du prefab -> marche, trot du prefab -> trot, galop du prefab -> galop.
        float VuParLeControleur(float v)
        {
            int n = cheval.NombreAllures;
            if (n < 3) return v;
            float pas = cheval.VitesseAllure(0), trot = cheval.VitesseAllure(1), galop = cheval.VitesseAllure(n - 1);
            if (v <= pas) return v / Mathf.Max(0.01f, pas) * vitessesDesAllures.x;
            if (v <= trot) return Mathf.Lerp(vitessesDesAllures.x, vitessesDesAllures.y, Mathf.InverseLerp(pas, trot, v));
            return Mathf.Lerp(vitessesDesAllures.y, vitessesDesAllures.z, Mathf.InverseLerp(trot, galop, v));
        }

        // 1 pour tout ce qui n'est pas une allure ; sinon la vitesse au sol rapportée à celle de l'animation.
        float VitesseDeLecture()
        {
            float v = vitesseLissee;
            if (v < SeuilMarche) return 1f;
            float reference = v >= SeuilGalop ? vitesseDeGalop : v >= SeuilCanter ? vitesseDeCanter : v >= SeuilTrot ? vitesseDeTrot : vitesseDeMarche;
            return Mathf.Clamp(v / reference, lectureMin, lectureMax);
        }

        // Monté : il regarde devant lui (le cavalier guide). Sinon : le joueur qui passe près de lui.
        void Regarder()
        {
            if (!regard) return;
            var joueur = Joueur.Actuel;
            if (cheval.EnSelle || !joueur) { regard.Relacher(); return; }
            Vector3 tete = joueur.transform.position + Vector3.up * joueur.HauteurYeux;
            Vector3 versLui = tete - transform.position;
            versLui.y = 0f;
            if (versLui.magnitude < distanceRegard) regard.Viser(tete);
            else regard.Relacher();
        }
    }
}
