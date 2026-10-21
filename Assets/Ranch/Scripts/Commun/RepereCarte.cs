using UnityEngine;

namespace Ranch
{
    // Un repère dans la vue Scene de l'éditeur (pas en jeu) : un nom en couleur au-dessus d'un lieu de la carte, et une
    // colonne qui se voit de loin. Il est dessiné par l'éditeur (Editor/RepereCarteEditeur) ; ce composant ne fait rien
    // en jeu. Posé sur la racine des domaines des clans.
    public class RepereCarte : MonoBehaviour
    {
        [Tooltip("Le nom affiché au-dessus du lieu.")]
        public string nom = "Repère";
        public Color couleur = new Color(1f, 0.8f, 0.2f);
        [Tooltip("Hauteur de la colonne (m) ; le nom est en haut.")]
        [Min(1f)] public float hauteur = 40f;
    }
}
