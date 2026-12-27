using UnityEngine;

namespace Ranch
{
    // BLESSÉ GRAVEMENT, IL SE TIENT LE VENTRE (2026-12-27, 19e essai de Benjamin : « comme s'il était touché, il se tenait le ventre ») : les deux mains sur
    // la blessure, plié en avant ; debout, en marchant, ou assis dans une voiture (assis, c'est PoseAssisePnj.Plie qui plie le buste).
    // Par-dessus l'animation, après PoseAssisePnj et TirPassager. Mort, il lâche.
    [DefaultExecutionOrder(1020)]
    public class TenirLeVentre : MonoBehaviour
    {
        const float Duree = 0.35f;                 // s : le temps d'y porter les mains
        const float Buste = 24f, Tete = -13f;      // degrés, debout ; la tête se relève : il regarde devant lui (Benjamin : « pourquoi il regarde vers le bas »)
        const float Hauteur = 0.36f;               // du bassin (0) au cou (1)

        Animator anim;
        Vie vie;
        float poids;
        Transform hanches, colonne, cou, tete, cuisseG, cuisseD;

        public static TenirLeVentre De(Transform homme)
        {
            if (homme.TryGetComponent(out TenirLeVentre t)) return t;
            return homme.gameObject.AddComponent<TenirLeVentre>();
        }

        Transform Os(HumanBodyBones b) => anim.GetBoneTransform(b);

        void Awake()
        {
            vie = Vie.De(this);
            anim = GetComponentInChildren<Animator>();
            if (!anim || !anim.isHuman) { anim = null; return; }
            hanches = Os(HumanBodyBones.Hips);
            colonne = Os(HumanBodyBones.Spine);
            tete = Os(HumanBodyBones.Head);
            cou = Os(HumanBodyBones.Neck) ? Os(HumanBodyBones.Neck) : tete;   // (l'os « Chest » de ce squelette est au nombril : pas un repère)
            cuisseG = Os(HumanBodyBones.LeftUpperLeg);
            cuisseD = Os(HumanBodyBones.RightUpperLeg);
        }

        void LateUpdate()
        {
            if (!anim || !anim.enabled || !hanches || !colonne || !cou || !cuisseG || !cuisseD) return;
            poids = Mathf.MoveTowards(poids, vie && vie.EstKO ? 0f : 1f, Time.deltaTime / Duree);
            if (poids <= 0f) return;
            float p = Mathf.SmoothStep(0f, 1f, poids);
            Vector3 droite = (cuisseD.position - cuisseG.position).normalized;
            if (!(TryGetComponent(out PoseAssisePnj pose) && pose.enabled))
            {
                colonne.rotation = Quaternion.AngleAxis((Buste + 2.5f * Mathf.Sin(Time.time * PoseAssisePnj.Souffle)) * p, droite) * colonne.rotation;
                if (tete) tete.rotation = Quaternion.AngleAxis(Tete * p, droite) * tete.rotation;
            }
            Vector3 haut = Vector3.ProjectOnPlane(cou.position - hanches.position, droite).normalized, devant = Vector3.Cross(droite, haut);
            Vector3 ventre = Vector3.Lerp(hanches.position, cou.position, Hauteur) + devant * 0.155f;
            // (le coude gauche en arrière : du volant, on voit ses mains et la blessure)
            // (le poignet s'arrête sur le côté : la main, au bout, est sur la blessure ; la droite par-dessus la gauche)
            Main(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, ventre - droite * 0.11f, -droite * 0.55f - haut * 0.4f - devant * 0.9f, p);
            Main(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, ventre + droite * 0.07f + devant * 0.035f + haut * 0.03f, droite * 0.8f - haut * 0.5f - devant * 0.35f, p);
        }

        void Main(HumanBodyBones a, HumanBodyBones b, HumanBodyBones c, Vector3 ou, Vector3 pole, float p) =>
            GestePnj.PoserBras(Os(a), Os(b), Os(c), ou, pole, p);
    }
}
