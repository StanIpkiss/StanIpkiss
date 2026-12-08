using UnityEngine;

namespace Ranch
{
    // LES DONNÉES DE LA FORÊT DES COLLINES (2026-12-08, Docs/Exterieur.md « Forêt des collines ») : faites par l'éditeur (Editor/Carte/ForetCollines.cs,
    // jamais à la main), dessinées par ForetDesCollines. Les sapins des collines (hors de la zone jouable) ne sont plus des arbres du terrain :
    //  - au pied des collines, de vrais sapins (mêmes prefabs, mêmes niveaux de détail), dessinés en série ;
    //  - plus loin, la canopée : la pointe des sapins (cônes en série) et une nappe à grandes facettes.
    public class ForetDesCollinesDonnees : ScriptableObject
    {
        [System.Serializable]
        public struct Arbre
        {
            public Vector3 pied;
            public float rotation;      // radians, autour de Y (comme TreeInstance)
            public float largeur, hauteur;
            public int sorte;           // sapins : index dans « sortes » ; pointes : index dans « cones »
        }

        [Tooltip("Les sortes de sapins : les prefabs « arbre du terrain » (avec leurs niveaux de détail).")]
        public GameObject[] sortes;
        [Tooltip("Les sapins du pied des collines, dessinés comme les vrais.")]
        public Arbre[] sapins;
        [Tooltip("Les pointes des sapins de la canopée : un des cônes, à la taille du sapin.")]
        public Arbre[] pointes;
        public Mesh[] cones;
        [Tooltip("La nappe de la canopée, en morceaux (sommets dans le monde).")]
        public Mesh[] nappe;
        public Material materiauCanopee;
        [Tooltip("Ce qu'a fait la construction (nombre de sapins, d'où ils viennent).")]
        [TextArea] public string bilan;
    }
}
