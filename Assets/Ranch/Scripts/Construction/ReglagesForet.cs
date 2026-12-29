using UnityEngine;

namespace Ranch
{
    // LES RÉGLAGES DU RANCH DANS LA FORÊT (essai du 2026-12-29, Docs/RanchForet.md) : Assets/Ranch/Constructions/ReglagesForet.asset, créé une fois, jamais écrasé.
    [CreateAssetMenu(menuName = "Ranch/Réglages du ranch dans la forêt")]
    public class ReglagesForet : ScriptableObject
    {
        [Header("Couper")]
        [Tooltip("Coups de hache pour abattre un grand sapin (celui qui donne un tronc).")]
        [Min(1)] public int coupsGrandSapin = 12;
        [Tooltip("Coups de hache pour un petit sapin (il ne donne rien).")]
        [Min(1)] public int coupsPetitSapin = 6;
        [Tooltip("Durée d'un coup de hache ou de marteau (s) : plus petit = tout avance plus vite.")]
        [Min(0.2f)] public float dureeCoup = 1.15f;
        [Tooltip("Durée de la chute d'un arbre (s).")]
        [Min(0.2f)] public float dureeChute = 1.5f;

        [Header("Ramener le bois (lasso)")]
        [Tooltip("À pied : longueur de corde entre toi et le tronc (m).")]
        [Min(1f)] public float cordeAPied = 3.5f;
        [Tooltip("À cheval : longueur de corde entre le cheval et le tronc (m).")]
        [Min(2f)] public float cordeACheval = 5.5f;
        [Tooltip("À pied, tirer un tronc ralentit : 1 = pas du tout, 0,5 = deux fois moins vite. À cheval : jamais ralenti.")]
        [Range(0.2f, 1f)] public float vitesseAPied = 0.6f;
        [Tooltip("Un tronc amené à cette distance du tas (m) y va tout seul.")]
        [Min(1f)] public float distanceDuTas = 3f;

        [Header("Les hommes")]
        [Tooltip("Lits déjà là au départ (la cabane).")]
        [Min(0)] public int litsDeDepart = 2;
        [Tooltip("Œufs que mange un homme par jour. Rien à manger : il ne travaille pas ce jour-là.")]
        [Min(0)] public int oeufsParRepas = 3;
        [Tooltip("Œufs dans le garde-manger au départ.")]
        [Min(0)] public int oeufsDeDepart = 6;
        [Tooltip("Un lit libre : un homme de plus arrive au bout de ce temps (s).")]
        [Min(0f)] public float delaiArrivee = 8f;
        [Tooltip("Jamais plus d'hommes que cela, même avec des lits libres.")]
        [Min(1)] public int hommesMax = 10;
        [Tooltip("Un homme n'a rien à manger depuis ce temps (s) : une assiette au-dessus de sa tête, et un message au téléphone.")]
        [Min(0f)] public float delaiSigneFaim = 4f;
        [Tooltip("Un homme n'a rien à faire depuis ce temps (s) : trois points au-dessus de sa tête.")]
        [Min(0f)] public float delaiSigneLibre = 12f;

        [Header("John commence seul (essai « Le ranch qui grandit »)")]
        [Tooltip("Coché : ce sont les hommes du voisin qui ouvrent la forêt, contre du foin. Les siens ne coupent pas.")]
        public bool foretAuVoisin;
        [Tooltip("Coché : personne n'arrive tout seul ; on recrute en ville, et il faut un lit libre.")]
        public bool hommesRecrutes;
        [Tooltip("Coché : ses hommes se paient chaque jour, en plus de manger.")]
        public bool hommesPayes;
        [Tooltip("Bottes de foin que demande le voisin pour ouvrir un morceau : le 1er, le 2e, le 3e…")]
        public int[] bottesParMorceau = { 2, 3, 4, 5, 6, 7, 8 };
        [Tooltip("Foin d'une botte (kg), comme celle du support d'un pâturage.")]
        [Min(10f)] public float poidsBotte = 240f;
        [Tooltip("Longueur de corde entre un homme et le tronc ou la botte qu'il tire (m).")]
        [Min(1f)] public float cordeDesHommes = 2.2f;
        [Tooltip("Coups qu'un homme donne pour faucher une touffe du champ de foin.")]
        [Min(1)] public int coupsParTouffe = 2;
        [Tooltip("Un coup de marteau de John compte comme ce nombre de coups d'un homme.")]
        [Min(1)] public int coupsDeJohn = 3;

        [Header("Construire")]
        [Tooltip("Ce qu'on peut construire, dans l'ordre du PC.")]
        public ConstructionRanch[] constructions;
    }
}
