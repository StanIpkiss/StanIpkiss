using UnityEngine;

namespace Ranch
{
    // Une pièce d'un véhicule qui s'ouvre et se ferme (portière, hayon… ; 2026-11-15) : posée sur la pièce, dont le pivot est
    // la charnière. Le véhicule la propose dans la colonne des actions (Vehicule.ActionsColonne) : « Ouvrir / Fermer {nom} »,
    // grisée si le joueur est trop loin de la pièce. Elle tourne autour d'un axe du VÉHICULE (vertical pour une portière,
    // de côté pour un hayon), quelle que soit l'orientation de l'export.
    public class PieceOuvrante : MonoBehaviour
    {
        public enum Axe { Vertical, DeCote }

        [Tooltip("Son nom dans la colonne : « Ouvrir {nom} ».")]
        [SerializeField] string nom = "la portière";
        [SerializeField] Axe axe = Axe.Vertical;
        [Tooltip("Angle ouvert (degrés) ; le signe donne le sens d'ouverture.")]
        [SerializeField, Range(-180f, 180f)] float angleOuvert = 70f;
        [Tooltip("Temps pour s'ouvrir ou se fermer (s).")]
        [SerializeField, Min(0.05f)] float duree = 0.6f;
        [Tooltip("Distance au sol entre le joueur et la pièce au-delà de laquelle l'action est grisée (m).")]
        [SerializeField, Min(0.5f)] float portee = 1.8f;
        [Tooltip("On monte par cette pièce (la portière conducteur) : visée, elle propose « Monter » puis « Ouvrir / Fermer ».")]
        [SerializeField] bool entree;

        [Tooltip("C'est la porte du coffre (le hayon) : visée, elle propose aussi d'ouvrir le coffre ou d'y ranger ce qu'on tient. Une pièce qui " +
                 "tourne de côté (un hayon) l'est d'office.")]
        [SerializeField] bool porteDuCoffre;

        public bool Entree => entree;
        public bool PorteDuCoffre => porteDuCoffre || axe == Axe.DeCote;

        // Le regard tombe sur la pièce (sa boîte) : à quelle distance.
        public bool Visee(Ray rayon, out float distance)
        {
            Preparer();
            distance = 0f;
            return rendu && rendu.bounds.IntersectRay(rayon, out distance);
        }

        Quaternion depart;
        Vector3 axeLocal;
        Renderer rendu;
        float ouverture, cible;
        bool pret;

        public bool Ouverte => cible > 0.5f;

        void Awake() => Preparer();

        void Preparer()
        {
            if (pret) return;
            pret = true;
            var vehicule = GetComponentInParent<Vehicule>();
            var reference = vehicule ? vehicule.transform : transform.root;
            Vector3 monde = axe == Axe.Vertical ? reference.up : reference.right;
            depart = transform.localRotation;
            axeLocal = (transform.parent ? transform.parent.InverseTransformDirection(monde) : monde).normalized;
            rendu = GetComponent<Renderer>();
        }

        public ActionColonne Action(Mains mains)
        {
            Preparer();
            string raison = AssezPres(mains) ? null : "Trop loin";
            return new ActionColonne
            {
                nom = (Ouverte ? "Fermer " : "Ouvrir ") + nom,
                possible = raison == null,
                raison = raison,
                agir = Basculer,
            };
        }

        bool AssezPres(Mains mains)
        {
            if (!mains || !mains.Joueur) return false;
            Vector3 joueur = mains.Joueur.transform.position;
            Vector3 proche = rendu ? rendu.bounds.ClosestPoint(joueur) : transform.position;
            return Vector3.ProjectOnPlane(proche - joueur, Vector3.up).magnitude <= portee;
        }

        public void Basculer() => cible = Ouverte ? 0f : 1f;
        public void Ouvrir() { Preparer(); cible = 1f; }
        // Fermée en tournant (pas d'un coup).
        public void FermerDoucement() { Preparer(); cible = 0f; }
        public float Duree => duree;

        // Fermée d'un coup (le véhicule est rangé, restauré…).
        public void Fermer()
        {
            Preparer();
            cible = ouverture = 0f;
            transform.localRotation = depart;
        }

        void Update()
        {
            if (Mathf.Approximately(ouverture, cible)) return;
            ouverture = Mathf.MoveTowards(ouverture, cible, Time.deltaTime / duree);
            transform.localRotation = Quaternion.AngleAxis(angleOuvert * Mathf.SmoothStep(0f, 1f, ouverture), axeLocal) * depart;
        }
    }
}
