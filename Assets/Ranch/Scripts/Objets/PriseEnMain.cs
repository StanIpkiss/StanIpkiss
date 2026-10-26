using UnityEngine;

namespace Ranch
{
    // Où la main du joueur tient cet objet (voir CLAUDE.md « Les objets tenus sont dans la main du joueur » et Docs/Objets.md « Prise en main »).
    // Posé sur le prefab de l'objet. Quand l'objet est tenu (enfant de la caméra du joueur), CorpsJoueur amène le poignet de la main droite
    // (et de la gauche pour un objet à deux mains) sur ces points, par cinématique inverse du bras : l'objet garde ses propres mouvements
    // (balancement, lancer, versement), la main le suit.
    public class PriseEnMain : MonoBehaviour
    {
        [Tooltip("Le repère des points de prise (vide : cet objet). Un repère qui tourne sur lui-même (le rouleau du lasso) ferait tourner la main avec lui.")]
        [SerializeField] Transform repere;
        [Tooltip("Où va le poignet droit, dans le repère (m).")]
        [SerializeField] Vector3 poignetDroit = Vector3.zero;
        [Tooltip("Coché : les doigts de la main droite pointent vers « doigts droits » (la main se referme sur l'objet). Décoché : la main garde l'orientation de l'animation.")]
        [SerializeField] bool orienterDoigts;
        [Tooltip("Vers où pointent les doigts de la main droite, dans le repère (m).")]
        [SerializeField] Vector3 doigtsDroits = Vector3.zero;
        [SerializeField] bool deuxMains;
        [Tooltip("Où va le poignet gauche, dans le repère (m), pour un objet à deux mains.")]
        [SerializeField] Vector3 poignetGauche = Vector3.zero;

        Transform Repere => repere ? repere : transform;

        public bool DeuxMains => deuxMains;
        public Vector3 PoignetDroit => Repere.TransformPoint(poignetDroit);
        public Vector3 PoignetGauche => Repere.TransformPoint(poignetGauche);
        public bool OrienteDoigtsDroits => orienterDoigts;
        public Vector3 DoigtsDroits => Repere.TransformPoint(doigtsDroits);
        // La main gauche, en miroir de la droite (de part et d'autre de l'axe X du repère) : ses doigts pointent comme les droits, retournés.
        public Vector3 DoigtsGauches
        {
            get
            {
                Vector3 sens = doigtsDroits - poignetDroit;
                sens.x = -sens.x;
                return Repere.TransformPoint(poignetGauche + sens);
            }
        }

        // Réglage par l'éditeur (migration) : le repère et les points de prise.
        public void Regler(Transform nouveauRepere, Vector3 droit, Vector3 doigts, bool aDeuxMains, Vector3 gauche)
        {
            repere = nouveauRepere;
            poignetDroit = droit;
            orienterDoigts = true;
            doigtsDroits = doigts;
            deuxMains = aDeuxMains;
            poignetGauche = gauche;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(PoignetDroit, 0.03f);
            if (deuxMains)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(PoignetGauche, 0.03f);
            }
        }
    }
}
