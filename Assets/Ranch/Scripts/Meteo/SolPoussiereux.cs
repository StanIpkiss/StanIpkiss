using UnityEngine;

namespace Ranch
{
    // Un sol qui fait lever la poussière sous les sabots (le sable de la carrière…) : sa couleur et sa quantité.
    // Posé sur l'objet du sol (avec son collider).
    public class SolPoussiereux : MonoBehaviour
    {
        [Tooltip("Couleur de la poussière (l'alpha règle sa transparence).")]
        [SerializeField] Color couleur = new Color(0.82f, 0.72f, 0.55f, 0.45f);
        [Tooltip("Multiplie la poussière soulevée (1 : normale, 0 : aucune).")]
        [SerializeField, Min(0f)] float quantite = 1f;

        public Color Couleur => couleur;
        public float Quantite => quantite;
    }
}
