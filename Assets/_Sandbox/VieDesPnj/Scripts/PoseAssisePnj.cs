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

        void OnEnable()
        {
            animator = GetComponentInChildren<Animator>();
            if (!animator || !animator.isHuman) { animator = null; return; }
            Transform O(HumanBodyBones b) => animator.GetBoneTransform(b);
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
            Vector3 avant = Vector3.ProjectOnPlane(assise.forward, Vector3.up).normalized;
            Vector3 haut = Vector3.up, droite = Vector3.Cross(haut, avant);

            // le bassin : tourné face à l'avant de l'assise, posé dessus
            Vector3 corps = Vector3.ProjectOnPlane(OrientationPnj.Avant(animator, transform), Vector3.up);
            if (corps.sqrMagnitude > 1e-4f) hanches.rotation = Quaternion.FromToRotation(corps.normalized, avant) * hanches.rotation;
            hanches.position = assise.position;
            // le buste calé contre le dossier
            if (colonne && Mathf.Abs(dossier) > 0.01f) colonne.rotation = Quaternion.AngleAxis(-dossier, droite) * colonne.rotation;

            // les jambes
            Jambe(cuisseG, jambeG, piedG, orteilG, avant, droite, -1f);
            Jambe(cuisseD, jambeD, piedD, orteilD, avant, droite, 1f);

            // les mains
            if (mainGauche) GestePnj.PoserBras(epauleG, coudeG, mainG, mainGauche.position, -haut - droite * 0.6f, 1f);
            if (mainDroite) GestePnj.PoserBras(epauleD, coudeD, mainD, mainDroite.position, -haut + droite * 0.6f, 1f);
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
