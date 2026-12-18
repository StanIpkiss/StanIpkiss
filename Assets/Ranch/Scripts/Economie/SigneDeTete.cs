using UnityEngine;

namespace Ranch
{
    // UN PNJ DIT OUI OU NON DE LA TÊTE (2026-12-16, Docs/NegociationBoucherie.md), en animation procédurale : posé tout seul (SigneDeTete.De) sur
    // l'objet de son Animator, ajouté après son regard (RegardConversation). Son humeur : plus il est agacé, plus il baisse le front.
    [DefaultExecutionOrder(100)]
    public class SigneDeTete : MonoBehaviour
    {
        [Tooltip("Durée d'un signe (s).")]
        [SerializeField] float duree = 1.1f;
        [Tooltip("Combien de fois la tête va et vient.")]
        [SerializeField] float allersRetours = 2.5f;
        [Tooltip("L'angle du « non » (degrés de chaque côté).")]
        [SerializeField] float angleNon = 16f;
        [Tooltip("L'angle du « oui » (degrés vers le bas).")]
        [SerializeField] float angleOui = 13f;
        [Tooltip("Très agacé, il baisse le front de cet angle (degrés).")]
        [SerializeField] float angleAgace = 12f;

        Animator animator;
        Transform tete;
        float debut = -10f, agacement, agacementVoulu;
        bool oui;

        public static SigneDeTete De(Transform pnj)
        {
            var a = pnj ? pnj.GetComponentInChildren<Animator>() : null;
            if (!a) return null;
            var s = a.GetComponent<SigneDeTete>();
            return s ? s : a.gameObject.AddComponent<SigneDeTete>();
        }

        void Awake()
        {
            animator = GetComponent<Animator>();
            if (animator && animator.isHuman) tete = animator.GetBoneTransform(HumanBodyBones.Head);
        }

        public void Oui() { oui = true; debut = Time.time; }
        public void Non() { oui = false; debut = Time.time; }
        // 0 : calme ; 1 : il en a assez.
        public void Agacement(float combien) => agacementVoulu = Mathf.Clamp01(combien);

        void LateUpdate()
        {
            agacement = Mathf.MoveTowards(agacement, agacementVoulu, Time.deltaTime * 2f);
            float t = (Time.time - debut) / Mathf.Max(0.01f, duree);
            bool signe = t < 1f;
            if (!tete || (!signe && agacement <= 0f)) return;
            Vector3 avant = OrientationPnj.Avant(animator, transform), droite = Vector3.Cross(Vector3.up, avant);
            float bas = agacement * angleAgace, cote = 0f;
            if (signe)
            {
                float force = Mathf.Sin(t * Mathf.PI), va = Mathf.Sin(t * allersRetours * 2f * Mathf.PI);
                if (oui) bas += Mathf.Abs(va) * force * angleOui;
                else cote = va * force * angleNon;
            }
            tete.rotation = Quaternion.AngleAxis(cote, Vector3.up) * Quaternion.AngleAxis(bas, droite) * tete.rotation;
        }
    }
}
