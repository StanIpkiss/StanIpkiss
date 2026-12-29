using UnityEngine;

namespace Ranch
{
    // ACCROUPI DERRIÈRE SON ABRI (2026-12-28, Benjamin : « qu'ils se mettent à couvert », « qu'on sente qu'ils sont intelligents ») : le bassin descend, les
    // pieds restent où ils sont, le buste penché, la tête relevée. Par-dessus l'animation, arrêté seulement. TireurHill le demande tant qu'il est caché ; il
    // se relève pour tirer. Ce qu'on voit est ce qu'on touche : la balle de John passe par ses os (Pistolet.DansLeCorps).
    [DefaultExecutionOrder(950)]
    public class AccroupiPnj : MonoBehaviour
    {
        const float Duree = 0.3f, Descend = 0.48f, Buste = 22f, Tete = -16f;   // s ; part de la hauteur du bassin ; degrés

        // Le demander, ou non.
        public bool Baisse { get; set; }

        Animator anim;
        CorpsPnj corps;
        Vie vie;
        float poids;
        Transform hanches, colonne, tete;
        readonly Transform[] cuisse = new Transform[2], jambe = new Transform[2], pied = new Transform[2];

        public static AccroupiPnj De(HommeDeMain h)
        {
            if (h.TryGetComponent(out AccroupiPnj a)) return a;
            a = h.gameObject.AddComponent<AccroupiPnj>();
            a.corps = h.Corps;
            a.vie = Vie.De(h);
            var an = h.GetComponentInChildren<Animator>();
            if (!an || !an.isHuman) return a;
            a.anim = an;
            a.hanches = an.GetBoneTransform(HumanBodyBones.Hips);
            a.colonne = an.GetBoneTransform(HumanBodyBones.Spine);
            a.tete = an.GetBoneTransform(HumanBodyBones.Head);
            for (int i = 0; i < 2; i++)
            {
                a.cuisse[i] = an.GetBoneTransform(i == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                a.jambe[i] = an.GetBoneTransform(i == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                a.pied[i] = an.GetBoneTransform(i == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
            }
            return a;
        }

        void LateUpdate()
        {
            if (!anim || !anim.enabled || (vie && (vie.EstKO || vie.Mort)) || TryGetComponent(out PoseAssisePnj assis) && assis.enabled) { poids = 0f; return; }
            poids = Mathf.MoveTowards(poids, Baisse && corps.Vitesse < 0.5f ? 1f : 0f, Time.deltaTime / Duree);
            if (poids <= 0f || !hanches || !colonne || !cuisse[0] || !cuisse[1] || !jambe[0] || !jambe[1] || !pied[0] || !pied[1]) return;
            float p = Mathf.SmoothStep(0f, 1f, poids);
            Vector3 avant = Vector3.ProjectOnPlane(corps.Avant, Vector3.up).normalized, droite = Vector3.Cross(Vector3.up, avant);
            Vector3 g = pied[0].position, d = pied[1].position;
            Quaternion tourneG = pied[0].rotation, tourneD = pied[1].rotation;
            hanches.position -= Vector3.up * ((hanches.position.y - Mathf.Min(g.y, d.y)) * Descend * p);
            // (le pied gauche devant, l'autre derrière)
            Plier(0, g + (avant * 0.16f - droite * 0.05f) * p, tourneG, avant - droite * 0.35f);
            Plier(1, d + (avant * -0.14f + droite * 0.05f) * p, tourneD, avant + droite * 0.35f);
            colonne.rotation = Quaternion.AngleAxis(Buste * p, droite) * colonne.rotation;
            if (tete) tete.rotation = Quaternion.AngleAxis(Tete * p, droite) * tete.rotation;
        }

        void Plier(int i, Vector3 ou, Quaternion tourne, Vector3 genou)
        {
            GestePnj.PoserBras(cuisse[i], jambe[i], pied[i], ou, genou, 1f);
            pied[i].rotation = tourne;
        }
    }
}
