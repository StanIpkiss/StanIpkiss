using UnityEngine;

namespace Ranch
{
    // Les propriétés du joueur côté achats : un nombre max de terrains (pâturages posés + terrains achetés
    // qui attendent dans une propriété d'être installés depuis son PC). Un modèle de terrain par niveau.
    public class Propriete : MonoBehaviour
    {
        [SerializeField] ReglagesRanch reglages;
        [Tooltip("Un modèle (prefab) de terrain par niveau, dans l'ordre de ReglagesRanch.")]
        [SerializeField] Paturage[] modelesTerrain;
        [Tooltip("Un modèle (prefab) de poulailler par taille : petit, moyen, grand (vendus à l'agence foncière).")]
        [SerializeField] Poulailler[] modelesPoulailler;
        [Tooltip("Si plus que 0 : remplace le nombre max de terrains des réglages pour cette scène (bac à sable).")]
        [SerializeField] int terrainsMaxScene;

        public int Terrains
        {
            get
            {
                int n = Paturage.Tous.Count;
                foreach (var zone in ZoneRanch.Toutes)
                {
                    n += zone.TerrainsEnAttente.Count;
                    foreach (var element in zone.ElementsEnStock) if (element.GetComponent<Paturage>()) n++;
                }
                return n;
            }
        }
        public int TerrainsMax => terrainsMaxScene > 0 ? terrainsMaxScene : reglages.terrainsMaxNiveau1;

        public Poulailler ModelePoulailler(int rang) => modelesPoulailler != null && modelesPoulailler.Length > 0 ? modelesPoulailler[Mathf.Clamp(rang, 1, modelesPoulailler.Length) - 1] : null;
        public int ModelesPoulailler => modelesPoulailler != null ? modelesPoulailler.Length : 0;

        // Le modèle d'un poulailler acheté (petit 1, moyen 2, grand 3), où qu'il soit réglé : la Propriete de la scène (Niveau1, bac à
        // sable), sinon ReglagesRanch.modelesPoulailler (2026-11-18 : la carte principale n'a pas de Propriete ; les poulaillers s'achètent
        // chez Reed, MenuBoutiqueTutoriel). Null : aucun modèle. Utilisé par le PC, la sauvegarde et les boutiques.
        public static Poulailler ModeleDePoulailler(int rang, Propriete propriete = null)
        {
            if (!propriete) propriete = FindAnyObjectByType<Propriete>();
            var modele = propriete ? propriete.ModelePoulailler(rang) : null;
            if (modele) return modele;
            var r = ReglagesRanch.Charges;
            var modeles = r ? r.modelesPoulailler : null;
            return modeles != null && modeles.Length > 0 ? modeles[Mathf.Clamp(rang, 1, modeles.Length) - 1] : null;
        }

        public Paturage ModeleTerrain(int niveau) => modelesTerrain != null && modelesTerrain.Length > 0 ? modelesTerrain[Mathf.Clamp(niveau, 1, modelesTerrain.Length) - 1] : null;

        // Le modèle d'un pâturage acheté (niveau 1 à 4), où qu'il soit réglé : la Propriete de la scène, sinon ReglagesRanch.modelesTerrain
        // (2026-11-29 : la carte principale n'a pas de Propriete ; les pâturages s'achètent au vendeur de pâturages). Null : aucun modèle.
        public static Paturage ModeleDeTerrain(int niveau, Propriete propriete = null)
        {
            if (!propriete) propriete = FindAnyObjectByType<Propriete>();
            var modele = propriete ? propriete.ModeleTerrain(niveau) : null;
            if (modele) return modele;
            var r = ReglagesRanch.Charges;
            var modeles = r ? r.modelesTerrain : null;
            return modeles != null && modeles.Length > 0 ? modeles[Mathf.Clamp(niveau, 1, modeles.Length) - 1] : null;
        }

        // Raison pour laquelle on ne peut plus acheter de terrain (null : on peut).
        public string Refus() => Terrains >= TerrainsMax ? $"Maximum de pâturages atteint ({TerrainsMax})" : null;
    }
}
