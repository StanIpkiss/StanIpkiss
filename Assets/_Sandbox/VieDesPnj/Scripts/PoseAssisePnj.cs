using UnityEngine;

namespace Ranch
{
    // ASSIS, en animation procédurale (2026-11-16, Benjamin : « aucun PNJ dans le pick-up » ; la base de l'animation procédurale : une
    // pose obtenue en orientant les os après l'animation, pas un clip par situation). D'abord au volant ; resservira au banc, à la
    // chaise, au fauteuil (seulement les repères changent).
    // Chaque image, après l'animation (pose de repos debout, l'Animator à l'arrêt) :
    //  - le BASSIN est posé sur `assise` et tourné pour que le corps regarde `assise.forward` (l'avant réel du corps : OrientationPnj) ;
    //  - les CUISSES vers l'avant (un peu écartées), les JAMBES vers le bas, les PIEDS à plat vers l'avant ;
    //  - les MAINS (facultatives) sur `mainGauche` / `mainDroite` (deux segments, GestePnj.PoserBras), coudes vers le bas et le dehors.
    // Les os sont orientés « au plus court vers une direction » (ce qui marche quels que soient les axes du squelette).
    [DefaultExecutionOrder(1000)]
    public class PoseAssisePnj : MonoBehaviour
    {
        [Tooltip("Le point où va le bassin (os Hips), son avant = où regarde le corps.")]
        public Transform assise;
        [Tooltip("Où poser les mains (vide : les bras restent le long du corps).")]
        public Transform mainGauche, mainDroite;

        [Header("La pose")]
        [Tooltip("Pente des cuisses vers le bas (0 = à plat, 0,3 = genoux plus bas que le bassin).")]
        [SerializeField, Range(-0.3f, 0.6f)] float penteCuisses = 0.12f;
        [Tooltip("Écart des genoux (part de la direction vers le côté).")]
        [SerializeField, Range(0f, 0.4f)] float ecartGenoux = 0.12f;
        [Tooltip("Les jambes vers l'avant (0 = tout droit vers le bas).")]
        [SerializeField, Range(-0.3f, 0.8f)] float avanceJambes = 0.35f;
        [Tooltip("Le buste penché en arrière (degrés) : on est calé contre le dossier.")]
        [SerializeField, Range(-15f, 25f)] float dossier = 8f;

        Animator animator;
        Transform hanches, colonne, cuisseG, cuisseD, jambeG, jambeD, piedG, piedD, orteilG, orteilD;
        Transform epauleG, coudeG, mainG, epauleD, coudeD, mainD;

        public bool Pret => animator && hanches;

        // ───── Calé dans un vrai siège (2026-12-27, Benjamin : « il est dans le fauteuil […] il faut qu'il soit bien installé ») ─────
        // L'assise a un enfant « Plancher » (PassagerVehicule) : les pieds y sont posés, à cette distance l'un de l'autre, le corps suit la pente
        // de la voiture, les mains vont sur les cuisses. Sans lui : la pose d'avant, jambes à angles fixes.
        public const string NomPlancher = "Plancher";
        const float DossierCale = 10f, EcartPieds = 0.15f, Cheville = 0.0957f;   // Cheville : sa hauteur, en part de la longueur de la jambe
        Transform plancher, assiseLue;

        // ───── Une balle à travers la vitre (2026-12-27, Pistolet, CombattantPnj) ─────
        // Où étaient dessinés sa tête et son buste (monde) : avant la fin de l'image, ses os sont encore ceux de l'animation debout.
        Transform tete, poitrine;
        Vector3 teteLocale, busteLocal;
        public bool Mesuree { get; private set; }
        public Vector3 Tete => assise.TransformPoint(teteLocale);
        public Vector3 Buste => assise.TransformPoint(busteLocal);

        const float DureeSursaut = 0.4f, DureeChute = 0.45f;   // s
        Vector3 pousse;
        float sursautDepuis = -10f, tombe, penche;
        bool mort;

        // Touché : le buste part avec la balle, puis revient.
        public void Sursauter(Vector3 depuis)
        {
            pousse = Vector3.ProjectOnPlane(transform.position - depuis, Vector3.up).normalized;
            sursautDepuis = Time.time;
        }

        // Mort sur son siège : il lâche tout et s'affaisse vers sa portière.
        public void Seffondrer()
        {
            mort = true;
            penche = assise && transform.parent && transform.parent.InverseTransformPoint(assise.position).x > 0f ? -1f : 1f;
        }

        // Il se baisse (0 : bien assis ; 1 : plié en avant). Souffre : blessé gravement, il respire fort. Dans les deux, la tête reste levée : il regarde devant
        // lui (2026-12-27, Benjamin : « pourquoi il regarde vers le bas »). Choc : de combien une balle le secoue (1 : comme les autres).
        public float Plie { get; set; }
        public float Souffre { get; set; }
        public float Choc { get; set; } = 1f;
        public const float Souffle = 5.5f;   // rad/s
        float plie, souffre;

        void OnEnable()
        {
            animator = GetComponentInChildren<Animator>();
            if (!animator || !animator.isHuman) { animator = null; return; }
            mort = Mesuree = false;
            tombe = plie = Plie = souffre = Souffre = 0f;
            sursautDepuis = -10f;
            Transform O(HumanBodyBones b) => animator.GetBoneTransform(b);
            tete = O(HumanBodyBones.Head);
            poitrine = O(HumanBodyBones.UpperChest) ? O(HumanBodyBones.UpperChest) : O(HumanBodyBones.Chest);
            hanches = O(HumanBodyBones.Hips);
            colonne = O(HumanBodyBones.Spine);
            cuisseG = O(HumanBodyBones.LeftUpperLeg); cuisseD = O(HumanBodyBones.RightUpperLeg);
            jambeG = O(HumanBodyBones.LeftLowerLeg); jambeD = O(HumanBodyBones.RightLowerLeg);
            piedG = O(HumanBodyBones.LeftFoot); piedD = O(HumanBodyBones.RightFoot);
            orteilG = O(HumanBodyBones.LeftToes); orteilD = O(HumanBodyBones.RightToes);
            epauleG = O(HumanBodyBones.LeftUpperArm); coudeG = O(HumanBodyBones.LeftLowerArm); mainG = O(HumanBodyBones.LeftHand);
            epauleD = O(HumanBodyBones.RightUpperArm); coudeD = O(HumanBodyBones.RightLowerArm); mainD = O(HumanBodyBones.RightHand);
        }

        void LateUpdate()
        {
            if (!Pret || !assise) return;
            MarchePnj.Regler(animator, 0f);
            if (assiseLue != assise) { assiseLue = assise; plancher = assise.Find(NomPlancher); }
            Vector3 haut = plancher ? assise.up : Vector3.up;
            Vector3 avant = Vector3.ProjectOnPlane(assise.forward, haut).normalized, droite = Vector3.Cross(haut, avant);

            // le bassin : tourné face à l'avant de l'assise, posé dessus
            Vector3 corps = OrientationPnj.Avant(animator, transform);
            if (plancher)
            {
                Quaternion pente = Quaternion.FromToRotation(transform.up, haut);
                hanches.rotation = pente * hanches.rotation;
                corps = pente * corps;
            }
            corps = Vector3.ProjectOnPlane(corps, haut);
            if (corps.sqrMagnitude > 1e-4f) hanches.rotation = Quaternion.FromToRotation(corps.normalized, avant) * hanches.rotation;
            hanches.position = assise.position;
            // le buste calé contre le dossier
            float incline = plancher ? DossierCale : dossier;
            if (colonne && Mathf.Abs(incline) > 0.01f) colonne.rotation = Quaternion.AngleAxis(-incline, droite) * colonne.rotation;

            // une balle : le sursaut ; mort : le buste tombe vers le volant et la portière, la tête pend
            tombe = Mathf.MoveTowards(tombe, mort ? 1f : 0f, Time.deltaTime / DureeChute);
            float chute = tombe * tombe, sursaut = Mathf.Clamp01(1f - (Time.time - sursautDepuis) / (DureeSursaut * Choc)) * Choc;
            if (colonne && sursaut > 0f && pousse.sqrMagnitude > 0.5f) colonne.rotation = Quaternion.AngleAxis(16f * sursaut, Vector3.Cross(haut, pousse)) * colonne.rotation;
            if (tete && sursaut > 0f && Choc > 1f && pousse.sqrMagnitude > 0.5f) tete.rotation = Quaternion.AngleAxis(12f * sursaut, Vector3.Cross(haut, pousse)) * tete.rotation;
            if (colonne && chute > 0f) colonne.rotation = Quaternion.AngleAxis(24f * chute, droite) * Quaternion.AngleAxis(16f * chute * penche, avant) * colonne.rotation;
            if (tete && chute > 0f) tete.rotation = Quaternion.AngleAxis(38f * chute, droite) * tete.rotation;

            plie = Mathf.MoveTowards(plie, mort ? 0f : Plie, Time.deltaTime * 3f);
            if (plie > 0f)
            {
                if (colonne) colonne.rotation = Quaternion.AngleAxis(14f * plie, droite) * colonne.rotation;
                if (tete) tete.rotation = Quaternion.AngleAxis(-12f * plie, droite) * tete.rotation;
            }
            souffre = Mathf.MoveTowards(souffre, mort ? 0f : Souffre, Time.deltaTime * 2f);
            if (souffre > 0f)
            {
                float s = Mathf.Sin(Time.time * Souffle);
                if (colonne) colonne.rotation = Quaternion.AngleAxis((5f + 2.5f * s) * souffre, droite) * colonne.rotation;
                if (tete) tete.rotation = Quaternion.AngleAxis((-9f + 1.5f * s) * souffre, droite) * tete.rotation;
            }

            // les jambes
            if (plancher) Caler(1f - chute, 1f - chute);
            else
            {
                Jambe(cuisseG, jambeG, piedG, orteilG, avant, droite, -1f);
                Jambe(cuisseD, jambeD, piedD, orteilD, avant, droite, 1f);
            }

            // les mains
            if (mainGauche) GestePnj.PoserBras(epauleG, coudeG, mainG, mainGauche.position, -haut - droite * 0.6f, 1f - chute);
            if (mainDroite) GestePnj.PoserBras(epauleD, coudeD, mainD, mainDroite.position, -haut + droite * 0.6f, 1f - chute);

            Mesurer();
        }

        // Où sont dessinés sa tête et son buste (TirPassager le redemande : il s'est penché par la fenêtre).
        public void Mesurer()
        {
            Vector3 haut = Vector3.up;
            if (tete) teteLocale = assise.InverseTransformPoint(tete.position + haut * 0.06f);
            if (poitrine) busteLocal = assise.InverseTransformPoint(poitrine.position);
            Mesuree = tete && poitrine;
        }

        // Les pieds au plancher, les mains sur les cuisses (poids 0 : ce bras est laissé). TirPassager le redemande : il a déplacé le bassin.
        public void Caler(float brasGauche, float brasDroit)
        {
            if (!plancher) return;
            Vector3 haut = assise.up, avant = assise.forward, droite = assise.right;
            Cote(cuisseG, jambeG, piedG, orteilG, epauleG, coudeG, mainG, -droite, mainGauche ? 0f : brasGauche);
            Cote(cuisseD, jambeD, piedD, orteilD, epauleD, coudeD, mainD, droite, mainDroite ? 0f : brasDroit);

            void Cote(Transform cuisse, Transform jambe, Transform pied, Transform orteil, Transform epaule, Transform coude, Transform main, Vector3 dehors, float poids)
            {
                if (!cuisse || !jambe || !pied) return;
                float longueur = (jambe.position - cuisse.position).magnitude + (pied.position - jambe.position).magnitude;
                GestePnj.PoserBras(cuisse, jambe, pied, plancher.position + dehors * EcartPieds + haut * (Cheville * longueur), haut + avant * 0.3f + dehors * 0.25f, 1f);
                if (orteil) Viser(pied, orteil, avant - haut * 0.45f);
                if (poids <= 0f) return;
                Vector3 surCuisse = Vector3.Lerp(jambe.position, cuisse.position, 0.38f) + haut * 0.115f - avant * 0.05f;
                GestePnj.PoserBras(epaule, coude, main, surCuisse, dehors * 0.7f - haut * 0.5f - avant * 0.6f, poids);
            }
        }

        void Jambe(Transform cuisse, Transform jambe, Transform pied, Transform orteil, Vector3 avant, Vector3 droite, float cote)
        {
            if (!cuisse || !jambe || !pied) return;
            Viser(cuisse, jambe, avant - Vector3.up * penteCuisses + droite * cote * ecartGenoux);
            Viser(jambe, pied, -Vector3.up + avant * avanceJambes);
            if (orteil) Viser(pied, orteil, avant - Vector3.up * 0.15f);
        }

        // Tourne l'os pour que la direction vers son enfant devienne « direction » (au plus court).
        static void Viser(Transform os, Transform enfant, Vector3 direction)
        {
            Vector3 actuelle = enfant.position - os.position;
            if (actuelle.sqrMagnitude < 1e-6f || direction.sqrMagnitude < 1e-6f) return;
            os.rotation = Quaternion.FromToRotation(actuelle, direction.normalized) * os.rotation;
        }
    }
}
