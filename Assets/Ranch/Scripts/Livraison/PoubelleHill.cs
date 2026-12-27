using UnityEngine;

namespace Ranch
{
    // LA POUBELLE (2026-12-27, Benjamin : « ils nous jettent dans une poubelle à côté ») : une benne à ordures au bord d'un carrefour, avec son couvercle.
    // Son avant (Z) : là d'où on jette. Le couvercle s'ouvre, claque, et saute quand John tape dedans (ScenePoubelle).
    public class PoubelleHill : MonoBehaviour
    {
        [Tooltip("Le couvercle : son pivot est à l'arrière, en haut.")]
        [SerializeField] Transform couvercle;
        [Tooltip("La cuve et le couvercle : ce qui tremble.")]
        [SerializeField] Transform cuve;
        [Tooltip("Où finit celui qu'on jette.")]
        [SerializeField] Transform fond;
        [SerializeField] float angleOuvert = -105f;

        float ouverture, voulue, vitesse = 3f, secousse, saut;

        public Vector3 Fond => fond ? fond.position : transform.position + Vector3.up * 0.6f;

        public void Ouvrir() { voulue = 1f; vitesse = 2.2f; }
        public void Claquer() { voulue = 0f; vitesse = 7f; }
        public void Fermer() { voulue = ouverture = secousse = saut = 0f; Poser(); }
        public void Trembler(float force) => secousse = Mathf.Max(secousse, force);
        // De l'intérieur, il tape : le couvercle saute un peu.
        public void Taper() { saut = 1f; Trembler(0.35f); }

        void Update()
        {
            float dt = Time.deltaTime;
            bool bouge = ouverture != voulue || secousse > 0f || saut > 0f;
            if (!bouge) return;
            ouverture = Mathf.MoveTowards(ouverture, voulue, vitesse * dt);
            secousse = Mathf.MoveTowards(secousse, 0f, dt * 1.8f);
            saut = Mathf.MoveTowards(saut, 0f, dt * 4f);
            Poser();
        }

        void Poser()
        {
            if (couvercle) couvercle.localRotation = Quaternion.Euler(angleOuvert * ouverture - 14f * Mathf.Sin(saut * Mathf.PI), 0f, 0f);
            if (cuve) cuve.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 45f) * 3f * secousse);
        }
    }
}
