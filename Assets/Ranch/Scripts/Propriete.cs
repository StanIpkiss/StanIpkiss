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

        public Paturage ModeleTerrain(int niveau) => modelesTerrain[Mathf.Clamp(niveau, 1, modelesTerrain.Length) - 1];

        // Raison pour laquelle on ne peut plus acheter de terrain (null : on peut).
        public string Refus() => Terrains >= TerrainsMax ? $"Maximum de terrains atteint ({TerrainsMax})" : null;
    }
}
