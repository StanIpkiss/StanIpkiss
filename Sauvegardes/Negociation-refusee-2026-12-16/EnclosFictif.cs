using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UN ENCLOS DE BÊTES FICTIVES (2026-12-16, prototype « négocier avec la boucherie », Docs/NegociationBoucherie.md) : un rectangle `taille`
    // centré sur l'objet, tourné avec lui ; une seule ouverture, au milieu du côté -Z. Les bêtes (BeteFictive) y flânent et n'en sortent ou
    // n'y entrent que par l'ouverture (BeteFictive.Viser). Un abri facultatif : d'où arrivent les nouvelles bêtes.
    public class EnclosFictif : MonoBehaviour
    {
        [Tooltip("La taille (m) : X en largeur, Y = la profondeur (Z local).")]
        public Vector2 taille = new Vector2(18f, 14f);
        [Tooltip("La largeur de l'ouverture (m), au milieu du côté -Z.")]
        public float ouverture = 3.4f;
        [Tooltip("La porte de l'abri (dans l'enclos) : les nouvelles bêtes en sortent. Vide : elles naissent dans l'enclos.")]
        public Transform abri;

        static readonly List<EnclosFictif> tous = new List<EnclosFictif>();
        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        public Vector3 PorteDedans => transform.TransformPoint(new Vector3(0f, 0f, -taille.y / 2f + 1.4f));
        public Vector3 PorteDehors => transform.TransformPoint(new Vector3(0f, 0f, -taille.y / 2f - 1.4f));

        public bool Contient(Vector3 p)
        {
            var l = transform.InverseTransformPoint(p);
            return Mathf.Abs(l.x) <= taille.x / 2f && Mathf.Abs(l.z) <= taille.y / 2f;
        }

        // Dans l'axe de l'ouverture, tout près d'elle (dedans ou dehors) : la bête peut la franchir tout droit.
        public bool DansLePassage(Vector3 p)
        {
            var l = transform.InverseTransformPoint(p);
            return Mathf.Abs(l.x) <= ouverture / 2f - 0.5f && Mathf.Abs(l.z + taille.y / 2f) <= 1.9f;
        }

        public static EnclosFictif Contenant(Vector3 p)
        {
            foreach (var e in tous) if (e && e.Contient(p)) return e;
            return null;
        }

        // Un point au hasard dedans, loin de la clôture.
        public Vector3 PointInterieur()
        {
            const float Marge = 1.6f;
            float x = Mathf.Max(0f, taille.x / 2f - Marge), z = Mathf.Max(0f, taille.y / 2f - Marge);
            return transform.TransformPoint(new Vector3(Random.Range(-x, x), 0f, Random.Range(-z, z)));
        }

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.9f, 0.6f, 0.2f, 0.8f);
            Gizmos.DrawWireCube(new Vector3(0f, 0.5f, 0f), new Vector3(taille.x, 1f, taille.y));
        }
    }
}
