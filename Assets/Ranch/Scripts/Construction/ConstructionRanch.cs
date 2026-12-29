using UnityEngine;

namespace Ranch
{
    // UNE CHOSE À CONSTRUIRE au PC (essai du ranch dans la forêt, 2026-12-29) : ce qu'elle coûte, ce qu'elle apporte, son bâtiment.
    // Assets/Ranch/Constructions/, une fiche par bâtiment ; en ajouter une = une fiche de plus dans ReglagesForet.
    [CreateAssetMenu(menuName = "Ranch/Construction du ranch")]
    public class ConstructionRanch : ScriptableObject
    {
        [Tooltip("Son nom sur la carte du PC (« Logement »).")]
        public string titre = "Logement";
        [Tooltip("Son nom dans une phrase, avec l'article (« le logement »).")]
        public string nom = "le logement";
        [Tooltip("Ce qu'elle apporte, en quelques mots.")]
        public string description = "2 lits, 2 hommes de plus";
        public Sprite image;
        [Tooltip("Le bâtiment fini.")]
        public GameObject modele;
        [Tooltip("Son prix, en troncs.")]
        [Min(0)] public int troncs = 6;
        [Tooltip("Son prix en dollars, en plus du bois.")]
        [Min(0)] public int prix;
        [Tooltip("Coups de marteau pour la monter (à deux, deux fois plus vite) ; 1 : là tout de suite (un champ).")]
        [Min(1)] public int coups = 60;
        [Tooltip("Hommes qui peuvent la monter en même temps.")]
        [Min(1)] public int hommesMax = 4;
        [Tooltip("Lits qu'elle ajoute (un lit libre fait venir un homme).")]
        [Min(0)] public int lits = 2;
        [Tooltip("Un poulailler : les poules qui y sont déjà quand il est fini.")]
        [Min(0)] public int poules;
        [Tooltip("Demi-tour : la façade du modèle est de l'autre côté.")]
        public bool demiTour;
    }
}
