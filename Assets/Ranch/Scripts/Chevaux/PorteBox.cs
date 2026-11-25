using UnityEngine;

namespace Ranch
{
    // La porte d'un box : deux vantaux (bois en bas, barreaux en haut) qui coulissent chacun vers son côté, sur la façade, pour ouvrir
    // le passage. [E] l'ouvre ou la ferme ; elle ne se ferme pas sur quelqu'un (joueur, cheval, bête) qui est dans l'embrasure.
    // Repère : celui du box, la porte au milieu de la façade (côté +Z). Les vantaux ont chacun un collider qui bloque quand ils sont fermés.
    // Un employé l'ouvre et la referme aussi (IPassage) : s'il y a quelqu'un dans l'embrasure, elle se ferme dès que c'est libre.
    public class PorteBox : MonoBehaviour, IInteractif, IPassage
    {
        [Tooltip("Les deux vantaux : ils coulissent chacun vers son côté (le gauche vers -X, le droit vers +X).")]
        [SerializeField] Transform vantailGauche, vantailDroit;
        [Tooltip("De combien (m) chaque vantail coulisse : la moitié du passage.")]
        [SerializeField, Min(0.1f)] float course = 0.9f;
        [Tooltip("Secondes pour ouvrir ou fermer.")]
        [SerializeField, Min(0.1f)] float duree = 0.8f;
        [Tooltip("Largeur et hauteur (m) du passage, pour savoir si quelqu'un s'y trouve avant de fermer.")]
        [SerializeField] Vector2 passage = new Vector2(1.6f, 1.8f);
        [Tooltip("Coché : la porte est ouverte au lancement.")]
        [SerializeField] bool ouverteAuDepart;

        public bool Ouverte { get; private set; }

        Vector3 gaucheFermee, droiteFermee;
        float ouverture;

        void Awake()
        {
            gaucheFermee = vantailGauche.localPosition;
            droiteFermee = vantailDroit.localPosition;
            Ouverte = ouverteAuDepart;
            ouverture = Ouverte ? 1f : 0f;
            Placer();
        }

        void Update()
        {
            if (aFermer && !Bloquee()) { aFermer = false; Ouverte = false; }
            float but = Ouverte ? 1f : 0f;
            if (Mathf.Approximately(ouverture, but)) return;
            ouverture = Mathf.MoveTowards(ouverture, but, Time.deltaTime / duree);
            Placer();
        }

        void Placer()
        {
            float decalage = course * Mathf.SmoothStep(0f, 1f, ouverture);
            vantailGauche.localPosition = gaucheFermee + Vector3.left * decalage;
            vantailDroit.localPosition = droiteFermee + Vector3.right * decalage;
        }

        // Quelqu'un dans l'embrasure : on ne ferme pas.
        bool Bloquee()
        {
            Vector3 centre = (gaucheFermee + droiteFermee) / 2f + Vector3.up * passage.y / 2f;
            foreach (var c in Physics.OverlapBox(transform.TransformPoint(centre), new Vector3(passage.x / 2f, passage.y / 2f, 0.4f),
                         transform.rotation, ~0, QueryTriggerInteraction.Ignore))
                if (c.attachedRigidbody || c.GetComponentInParent<CharacterController>()) return true;
            return false;
        }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            if (Ouverte && Bloquee())
            {
                peutAgir = false;
                return "Quelqu'un est dans le passage";
            }
            peutAgir = true;
            return Ouverte ? "Fermer le box" : "Ouvrir le box";
        }

        public void Interagir(Mains mains)
        {
            if (Ouverte && Bloquee()) return;
            aFermer = false;
            Ouverte = !Ouverte;
        }

        // ───── Un employé (Employe.Traverser) ─────

        bool aFermer;
        public void Ouvrir() { aFermer = false; Ouverte = true; }
        public void Fermer() => aFermer = Ouverte;
    }
}
