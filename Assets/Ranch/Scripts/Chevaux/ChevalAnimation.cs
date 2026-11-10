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
    // Après Cheval (ordre 50) : les paramètres suivent la vitesse de CETTE image, pas celle d'avant.
    [RequireComponent(typeof(Cheval))]
    [DefaultExecutionOrder(50)]
    public class ChevalAnimation : MonoBehaviour
    {
        [SerializeField] Animator animator;
        [SerializeField] RegardCheval regard;
        [Header("Allures du contrôleur")]
        [Tooltip("La vitesse (m/s) que le contrôleur voit quand le cheval tient le pas, le trot, le galop de son script `Cheval` : les clips ont leur " +
                 "propre rythme (marche vers 1,8 m/s, trot vers 4, galop vers 9), alors que les allures du prefab Cheval sont réglées à part " +
                 "(à 4 m/s, le pas du prefab ferait jouer le trot). Entre deux allures, la vitesse se mélange.")]
        [SerializeField] Vector3 vitessesDesAllures = new Vector3(1.8f, 4f, 9f);
        [Tooltip("Le clip du galop ne joue que si le cheval va vraiment vite : au-delà de tant (0 : la vitesse du trot ; 1 : celle du galop) entre les deux. " +
                 "En dessous, même galop demandé, l'animation suit la vitesse (trot, pas).")]
        [SerializeField, Range(0f, 1f)] float partVitesseGalop = 0.35f;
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
        [Tooltip("Partie du clip idle_eating (0 à 1) où la tête est en bas : il ne mange et ne boit que là. Mesuré (banc ChevalBoxMange, os « head ») : " +
                 "tête haute jusqu'à 0,10, descend jusqu'à 0,21, en bas (~0,77 m) jusqu'à 0,90, remonte ensuite.")]
        [SerializeField] Vector2 tempsTeteEnBas = new Vector2(0.21f, 0.9f);

        // Les seuils de l'état du contrôleur (les mêmes que dans AjoutModeleCheval) : ils donnent l'allure en cours, donc la vitesse de lecture.
        const float SeuilMarche = 0.3f, SeuilTrot = 3f, SeuilCanter = 6f, SeuilGalop = 8f;

        static readonly int ParamVitesse = Animator.StringToHash("Vitesse");
        static readonly int ParamTourne = Animator.StringToHash("Tourne");
        static readonly int ParamMange = Animator.StringToHash("Mange");
        static readonly int ParamGalop = Animator.StringToHash("Galop");
        static readonly int ParamRecule = Animator.StringToHash("Recule");
        static readonly int ParamCabre = Animator.StringToHash("Cabre");
        static readonly int ParamSaute = Animator.StringToHash("Saute");
        static readonly int EtatManger = Animator.StringToHash("Manger");

        // La tête est vraiment en bas pour manger : l'état « Manger » (idle_eating) joue, fondu fini, ET le clip est dans sa partie tête en bas
        // (`tempsTeteEnBas`). Le cheval ne mange que là (2026-10-28, Benjamin : « ça doit se jouer pendant l'animation, pas avant » : sa faim
        // montait pendant qu'il marchait, puis pendant que le clip levait et baissait la tête).
        static readonly int EtatRepos = Animator.StringToHash("Repos");
        // Au repos (idle_main), fondu fini : la pose tête haute que relève le cou procédural.
        public bool EnRepos => animator && animator.isActiveAndEnabled && !animator.IsInTransition(0)
                               && animator.GetCurrentAnimatorStateInfo(0).shortNameHash == EtatRepos;

        // Pour les essais (animation procédurale) : la pose de repas, sans que le cheval ait faim.
        public bool ForcerManger { get; set; }
        // Où le clip de repas commence quand il baisse la tête sur demande (Cheval.TeteBasse) : juste avant que la tête descende (0 à 1 du clip).
        [Tooltip("Tête basse sur demande (mini-jeu de l'approche) : le clip de repas commence ici (0 à 1), là où la tête descend, pour qu'elle soit en bas vite.")]
        [SerializeField, Range(0f, 0.5f)] float debutDescenteTete = 0.15f;
        bool teteBasseAvant;

        [Header("Ruade (pas de clip : le modèle bascule)")]
        [Tooltip("Degrés dont le modèle bascule en avant au plus fort d'une ruade (Cheval.Ruade) : l'arrière monte, le nez plonge.")]
        [SerializeField, Range(0f, 40f)] float basculeRuade = 18f;
        [Tooltip("Où il pivote (m devant son milieu, repère du cheval) : ses antérieurs.")]
        [SerializeField] float pivotRuade = 0.9f;
        [Header("Arrêt glissé (pas de clip : il plante ses sabots et s'assoit)")]
        [Tooltip("Degrés dont le modèle bascule en arrière pendant la glisse, sans éducation.")]
        [SerializeField, Range(0f, 30f)] float basculeGlisseNovice = 6f;
        [Tooltip("Degrés dont le modèle bascule en arrière pendant la glisse, compétence acquise : il s'assoit vraiment.")]
        [SerializeField, Range(0f, 30f)] float basculeGlisseAcquise = 13f;
        [Tooltip("Où il pivote (m devant son milieu, repère du cheval) : derrière, ses postérieurs.")]
        [SerializeField] float pivotGlisse = -1f;
        [Tooltip("Secondes pour quitter le galop, planter les sabots et s'asseoir.")]
        [SerializeField, Min(0.02f)] float fonduGlisse = 0.2f;
        [Tooltip("Secondes pour se relever après la glisse.")]
        [SerializeField, Min(0.02f)] float releveGlisse = 0.45f;
        // Au rodéo, le modèle bascule plus encore que ce que dit RodeoCheval : ça doit se voir.
        const float AmpleurRodeo = 1.25f;
        // Assis dans sa glisse : 0 (debout) à 1.
        float assise;
        bool glissaitDeja;
        Vector3 positionBase;
        Quaternion rotationBase;
        bool baseLue, basculeAppliquee;

        // Manger à hauteur (2026-10-28, Docs/Procedural.md) : l'état « Manger » mélange idle_eating (0) et idle_main (1) selon le paramètre
        // `HauteurRepas` du contrôleur (migration « Cheval : régler le contrôleur »). CouProcedural dit quel mélange il veut ; il est suivi en douceur.
        static readonly int ParamHauteurRepas = Animator.StringToHash("HauteurRepas");
        public float HauteurRepasVoulue { get; set; }
        public bool AHauteurRepas { get; private set; }
        float hauteurRepasLissee;
        public float HauteurRepasLissee => hauteurRepasLissee;

        // Où en est le clip de repas : 0 tête haute, 1 tête en bas (montée et descente progressives : `tempsTeteEnBas`, et 0,10 / 0,97 pour les rampes).
        public float PhaseTeteEnBas
        {
            get
            {
                if (!animator || !animator.isActiveAndEnabled) return 0f;
                var etat = animator.GetCurrentAnimatorStateInfo(0);
                if (etat.shortNameHash != EtatManger) return 0f;
                float t = etat.normalizedTime % 1f, a = 0.10f, b = tempsTeteEnBas.x, c = tempsTeteEnBas.y, d = 0.97f;
                if (t <= a || t >= d) return 0f;
                if (t < b) return Mathf.SmoothStep(0f, 1f, (t - a) / (b - a));
                if (t <= c) return 1f;
                return Mathf.SmoothStep(1f, 0f, (t - c) / (d - c));
            }
        }

        public bool TeteBaissee
        {
            get
            {
                if (!animator || !animator.isActiveAndEnabled || animator.IsInTransition(0)) return false;
                var etat = animator.GetCurrentAnimatorStateInfo(0);
                if (etat.shortNameHash != EtatManger) return false;
                float t = etat.normalizedTime % 1f;
                return t >= tempsTeteEnBas.x && t <= tempsTeteEnBas.y;
            }
        }

        // Le cabrage : il se cabre en ce moment (le clip du cabrage joue, ou on y va), et la durée de ce clip. Un cheval qui se cabre ne court pas (Benjamin,
        // 2026-10-29) : BeteSauvage attend la fin du cabrage avant de charger, et ne le déplace pas pendant.
        public bool SeCabre
        {
            get
            {
                if (!animator || !animator.isActiveAndEnabled) return false;
                if (cheval && cheval.Cabrage > 0.5f) return true;
                return ClipDeCabrage(animator.GetCurrentAnimatorClipInfo(0)) || (animator.IsInTransition(0) && ClipDeCabrage(animator.GetNextAnimatorClipInfo(0)));
            }
        }

        public float DureeCabrage
        {
            get
            {
                if (dureeCabrage < 0f)
                {
                    dureeCabrage = 0f;
                    var controleur = animator ? animator.runtimeAnimatorController : null;
                    if (controleur)
                        foreach (var clip in controleur.animationClips)
                            if (clip && EstCabrage(clip.name)) dureeCabrage = Mathf.Max(dureeCabrage, clip.length);
                }
                return dureeCabrage;
            }
        }
        float dureeCabrage = -1f;

        static bool EstCabrage(string nom)
        {
            nom = nom.ToLowerInvariant();
            return nom.Contains("rear") || nom.Contains("cabr");
        }

        static bool ClipDeCabrage(AnimatorClipInfo[] clips)
        {
            foreach (var c in clips)
                if (c.clip && c.weight > 0.1f && EstCabrage(c.clip.name)) return true;
            return false;
        }

        Cheval cheval;
        float vitesseLissee, tourneLisse;
        bool etaitAuSol = true, cabraitDeja, enSaut;
        float vitesseSautAvant = 1f, vitesseSautFin = 1f, tempsEnLAir, debutSaut;

        void Awake()
        {
            cheval = GetComponent<Cheval>();
            if (!animator) animator = GetComponentInChildren<Animator>();
            if (!regard) regard = GetComponentInChildren<RegardCheval>();
            if (animator && animator.runtimeAnimatorController)
                foreach (var p in animator.parameters) if (p.nameHash == ParamHauteurRepas) AHauteurRepas = true;
            // Il râle (oreilles couchées, tête qui secoue) : sur le modèle animé, après tout le reste.
            if (animator && !animator.GetComponent<RaleCheval>()) animator.gameObject.AddComponent<RaleCheval>();
        }

        void Update()
        {
            if (!animator || !animator.isActiveAndEnabled) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float v = cheval.Vitesse;
            float k = 1f - Mathf.Exp(-12f * dt);
            // La glisse : il quitte le galop pour la pose debout, d'un fondu, et les sabots plantés il file sur son élan (LateUpdate l'assoit).
            bool glisse = cheval.Glisse;
            if (glisse && !glissaitDeja) animator.CrossFade(EtatRepos, fonduGlisse);
            glissaitDeja = glisse;
            assise = Mathf.MoveTowards(assise, glisse ? 1f : 0f, dt / (glisse ? fonduGlisse : releveGlisse));
            bool plante = assise > 0.05f;
            vitesseLissee = plante ? 0f : Mathf.Lerp(vitesseLissee, VuParLeControleur(Mathf.Abs(v)), k);
            tourneLisse = plante ? 0f : Mathf.Lerp(tourneLisse, Mathf.Clamp(cheval.VitesseLacet / rotationMax, -1f, 1f), 1f - Mathf.Exp(-8f * dt));
            bool recule = v < -SeuilMarche;
            animator.SetFloat(ParamVitesse, recule ? 0f : vitesseLissee);
            animator.SetBool(ParamRecule, recule);
            // Le galop : demandé ET vraiment assez vite (il freine devant un obstacle : le galop demandé restait vrai à petite vitesse).
            float seuilGalop = Mathf.Lerp(cheval.VitesseAllure(1), cheval.VitesseAllure(cheval.NombreAllures - 1), partVitesseGalop);
            animator.SetBool(ParamGalop, !plante && cheval.GalopDemande && !recule && Mathf.Abs(v) >= seuilGalop);
            animator.SetFloat(ParamTourne, tourneLisse);
            animator.SetBool(ParamMange, (cheval.EnTrainDeManger || ForcerManger || cheval.TeteBasse) && vitesseLissee < SeuilMarche);
            // Tête basse demandée (le calme du mini-jeu de l'approche) : le clip de repas part de l'endroit où la tête descend, pas de son début (la tête
            // n'y bouge presque pas pendant 1,4 s, mesuré au banc DebourrageApproche) : la tête est en bas en une demi-seconde, le signal se voit.
            bool teteBasse = cheval.TeteBasse && !cheval.EnTrainDeManger && vitesseLissee < SeuilMarche;
            if (teteBasse && !teteBasseAvant && animator.GetCurrentAnimatorStateInfo(0).shortNameHash != EtatManger)
                animator.CrossFade(EtatManger, 0.08f, 0, debutDescenteTete);
            teteBasseAvant = teteBasse;
            if (AHauteurRepas)
            {
                hauteurRepasLissee = Mathf.MoveTowards(hauteurRepasLissee, HauteurRepasVoulue, 1.5f * dt);
                animator.SetFloat(ParamHauteurRepas, hauteurRepasLissee);
            }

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

        // La ruade, après l'animation : le modèle (l'objet de l'Animator, enfant du cheval ; jamais la racine, qui porte le corps) bascule autour de ses
        // antérieurs (l'arrière en l'air, le nez vers le sol). La glisse : l'inverse, autour de ses postérieurs (il s'assoit, le nez monte), d'autant plus
        // qu'il sait la faire. Hors des deux, sa pose de base est relue.
        void LateUpdate()
        {
            if (!animator || animator.transform == transform) return;
            var modele = animator.transform;
            float r = cheval ? Mathf.Clamp01(cheval.Ruade) : 0f;
            float s = Mathf.SmoothStep(0f, 1f, assise);
            // Le rodéo : une bascule en degrés, en avant (il rue) ou en arrière (il se cabre).
            float rodeo = cheval ? cheval.Rodeo.Bascule * AmpleurRodeo : 0f;
            if (r <= 0f && s <= 0f && rodeo == 0f)
            {
                if (basculeAppliquee)
                {
                    modele.localPosition = positionBase;
                    modele.localRotation = rotationBase;
                    basculeAppliquee = false;
                }
                positionBase = modele.localPosition;
                rotationBase = modele.localRotation;
                baseLue = true;
                return;
            }
            if (!baseLue) return;
            // Le pivot et la bascule dans le repère du cheval, ramenés dans celui du parent du modèle.
            var parent = modele.parent;
            float angle = basculeRuade * r - Mathf.Lerp(basculeGlisseNovice, basculeGlisseAcquise, cheval.QualiteGlisse) * s + rodeo;
            var bascule = Quaternion.AngleAxis(angle, parent.InverseTransformDirection(transform.right));
            Vector3 pivot = parent.InverseTransformPoint(transform.position + transform.forward * (r > 0f || rodeo > 0f ? pivotRuade : pivotGlisse));
            modele.localRotation = bascule * rotationBase;
            modele.localPosition = pivot + bascule * (positionBase - pivot);
            basculeAppliquee = true;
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

        // Monté : il regarde devant lui (le cavalier guide). Tête basse (il broute) : il ne regarde personne. Sinon : le joueur qui passe près de lui.
        void Regarder()
        {
            if (!regard) return;
            // Un bruit vient de lui faire peur : il regarde par là, même monté.
            if (cheval.Peur.Regarde(out Vector3 bruit)) { regard.Viser(bruit); return; }
            var joueur = Joueur.Actuel;
            if (cheval.EnSelle || cheval.TeteBasse || !joueur) { regard.Relacher(); return; }
            Vector3 tete = joueur.transform.position + Vector3.up * joueur.HauteurYeux;
            Vector3 versLui = tete - transform.position;
            versLui.y = 0f;
            if (versLui.magnitude < distanceRegard) regard.Viser(tete);
            else regard.Relacher();
        }
    }
}
