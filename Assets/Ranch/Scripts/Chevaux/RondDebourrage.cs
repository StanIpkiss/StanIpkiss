using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Le rond de débourrage : un petit enclos rond clos (voir Docs/Elevage.md) où le cheval ne peut pas s'enfuir et où le joueur s'approche de lui à pied.
    // Le cheval qui n'est pas débourré (un composant Debourrage) y réagit au joueur ; hors du rond, il reste tranquille. L'objet est centré sur le rond.
    public class RondDebourrage : MonoBehaviour
    {
        [Tooltip("Rayon (m) du rond, du centre à la clôture.")]
        [SerializeField, Min(2f)] float rayon = 7.7f;

        static readonly List<RondDebourrage> tous = new List<RondDebourrage>();
        public static IReadOnlyList<RondDebourrage> Tous => tous;

        public float Rayon => rayon;
        public Vector3 Centre => transform.position;

        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        // Ce point (au sol) est dans le rond.
        public bool Contient(Vector3 point)
        {
            Vector3 ecart = point - transform.position;
            ecart.y = 0f;
            return ecart.sqrMagnitude <= rayon * rayon;
        }

        // Le rond qui contient ce point (null : aucun).
        public static RondDebourrage Contenant(Vector3 point)
        {
            foreach (var rond in tous)
                if (rond.Contient(point)) return rond;
            return null;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.3f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.1f, rayon);
        }
    }
}
