using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un box à cheval : une pièce ouverte sur le devant (+Z local) avec sa mangeoire à foin (un Ratelier : on y vide la brouette) et son bac
    // d'eau (un Abreuvoir : on y verse le seau). Un cheval qu'on a laissé dans son box (personne en selle) y va manger et boire quand il a
    // faim ou soif (voir Cheval). Les deux points « place » disent où il se tient pour manger et pour boire, le museau vers le meuble.
    public class BoxCheval : MonoBehaviour
    {
        [Tooltip("La mangeoire à foin du box.")]
        [SerializeField] Ratelier manger;
        [Tooltip("Le bac d'eau du box.")]
        [SerializeField] Abreuvoir bac;
        [Tooltip("Où le cheval se tient pour manger (au sol, devant la mangeoire).")]
        [SerializeField] Transform placeManger;
        [Tooltip("Où le cheval se tient pour boire (au sol, devant le bac).")]
        [SerializeField] Transform placeBac;
        [Tooltip("Largeur (X) et profondeur (Z) du box, centrés sur cet objet : un cheval dedans est « au box ».")]
        [SerializeField] Vector2 taille = new Vector2(3.6f, 4.6f);

        static readonly List<BoxCheval> tous = new List<BoxCheval>();
        public static IReadOnlyList<BoxCheval> Tous => tous;

        public Ratelier Manger => manger;
        public Abreuvoir Bac => bac;
        public Vector3 PlaceManger => placeManger ? placeManger.position : transform.position;
        public Vector3 PlaceBac => placeBac ? placeBac.position : transform.position;

        public Vector2 Taille => taille;

        // Sa porte, et les points juste devant (dedans) et juste derrière (dans l'allée) : par là passe un employé.
        PorteBox porte;
        public PorteBox Porte => porte ? porte : porte = GetComponentInChildren<PorteBox>(true);
        public Vector3 DevantLaPorte => transform.TransformPoint(new Vector3(0f, 0f, taille.y * 0.5f - 1f));
        public Vector3 DerriereLaPorte => transform.TransformPoint(new Vector3(0f, 0f, taille.y * 0.5f + 1.2f));

        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        public bool Contient(Vector3 position)
        {
            Vector3 local = transform.InverseTransformPoint(position);
            return Mathf.Abs(local.x) <= taille.x * 0.5f && Mathf.Abs(local.z) <= taille.y * 0.5f;
        }

        // Un point au hasard dans le box, à `marge` des cloisons (où le cheval peut flâner sans se coincer).
        public Vector3 PointAuHasard(float marge)
        {
            float x = Random.Range(-1f, 1f) * Mathf.Max(0f, taille.x * 0.5f - marge);
            float z = Random.Range(-1f, 1f) * Mathf.Max(0f, taille.y * 0.5f - marge);
            return transform.TransformPoint(new Vector3(x, 0f, z));
        }

        // Le box où se trouve ce point (null : dehors).
        public static BoxCheval Contenant(Vector3 position)
        {
            foreach (var box in tous)
                if (box.Contient(position)) return box;
            return null;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0f, 1f, 0f), new Vector3(taille.x, 2f, taille.y));
        }
    }
}
