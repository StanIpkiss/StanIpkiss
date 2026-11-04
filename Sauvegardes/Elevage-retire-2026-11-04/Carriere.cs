using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La carrière (prefab Chevaux/Carriere : un rectangle de sable clos par une lice, un cavaletti et un vertical) : son emprise, et la séance de SAUT qui s'y
    // joue (SeanceSaut : sauter le vertical sans toucher la barre). L'objet est centré sur la carrière, sa longueur le long de X.
    public class Carriere : MonoBehaviour, IEnclos
    {
        [Tooltip("Longueur (le long de X) et largeur (m) de la carrière, lice comprise.")]
        [SerializeField] Vector2 taille = new Vector2(36f, 20f);
        [Tooltip("La séance de Saut qui s'y joue (SeanceSaut).")]
        [SerializeField] SeanceSaut.Reglages saut = new SeanceSaut.Reglages();
        public SeanceSaut.Reglages Saut => saut;

        static readonly List<Carriere> tous = new List<Carriere>();
        public static IReadOnlyList<Carriere> Tous => tous;

        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        public Vector3 Centre => transform.position;

        public bool Contient(Vector3 point)
        {
            Vector3 local = transform.InverseTransformPoint(point);
            return Mathf.Abs(local.x) <= taille.x / 2f && Mathf.Abs(local.z) <= taille.y / 2f;
        }

        public static Carriere Contenant(Vector3 point)
        {
            foreach (var c in tous)
                if (c.Contient(point)) return c;
            return null;
        }

        // L'obstacle de la séance : le plus haut de la carrière (le vertical).
        public ObstacleSaut Obstacle
        {
            get
            {
                ObstacleSaut haut = null;
                float h = float.MinValue;
                foreach (var o in GetComponentsInChildren<ObstacleSaut>())
                {
                    float y = o.HauteurBarre;
                    if (y > h) { h = y; haut = o; }
                }
                return haut;
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.3f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.up * 0.1f, new Vector3(taille.x, 0.2f, taille.y));
        }
    }
}
