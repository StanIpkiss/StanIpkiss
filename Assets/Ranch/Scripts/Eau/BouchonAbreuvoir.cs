using UnityEngine;

namespace Ranch
{
    // Le bouchon de la cuve d'un abreuvoir siphoïde, posé sur sa charnière (il pivote autour de son axe X). Il faut qu'il
    // soit ouvert pour verser : dans le mini-jeu du versement, le joueur clique d'abord dessus pour l'ouvrir ; il se
    // referme quand on repart (voir Versement). Un employé l'ouvre pour verser et le referme après.
    public class BouchonAbreuvoir : MonoBehaviour
    {
        [Tooltip("Angle du bouchon grand ouvert (degrés).")]
        [SerializeField] float angleOuvert = 110f;
        [Tooltip("Secondes pour l'ouvrir ou le fermer.")]
        [SerializeField, Min(0.01f)] float dureeOuverture = 0.25f;
        [Tooltip("Coché : le bouchon est ouvert au lancement.")]
        [SerializeField] bool ouvertAuDepart;
        [Tooltip("Le contour blanc léger autour du bouchon, montré quand on peut cliquer dessus (caché sinon).")]
        [SerializeField] GameObject contour;

        float ouverture;
        Collider prise;

        public bool Ouvert { get; private set; }

        // Le contour qui montre qu'on peut cliquer sur le bouchon.
        public void Souligner(bool oui)
        {
            if (contour && contour.activeSelf != oui) contour.SetActive(oui);
        }

        // Le milieu du bouchon, là où l'on clique.
        public Vector3 Centre => prise ? prise.bounds.center : transform.position;

        void Awake()
        {
            prise = GetComponentInChildren<Collider>();
            Ouvert = ouvertAuDepart;
            ouverture = Ouvert ? 1f : 0f;
            Placer();
            Souligner(false);
        }

        public void Ouvrir() => Ouvert = true;
        public void Fermer() => Ouvert = false;

        void Update()
        {
            ouverture = Mathf.MoveTowards(ouverture, Ouvert ? 1f : 0f, Time.deltaTime / dureeOuverture);
            Placer();
        }

        void Placer() => transform.localRotation = Quaternion.Euler(Mathf.SmoothStep(0f, angleOuvert, ouverture), 0f, 0f);
    }
}
