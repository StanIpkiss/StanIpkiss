using UnityEngine;

namespace Ranch
{
    // Le terrain où l'on joue. La carte a aussi des terrains de décor autour (les montagnes du fond) : Terrain.activeTerrain peut
    // tomber sur l'un d'eux, il ne faut donc pas s'en servir pour lire le sol.
    public static class TerrainJeu
    {
        const string Nom = "Relief";
        // Tant que « Relief » est introuvable, la recherche (qui alloue la liste des terrains) n'est refaite que toutes les 2 s en jeu.
        const float IntervalleRecherche = 2f;
        static Terrain principal;
        static float dernierEssai = float.NegativeInfinity;      // temps (unscaledTime) de la dernière recherche ; remis à zéro par PlayRapide

        public static Terrain Principal
        {
            get
            {
                if (principal) return principal;
                float maintenant = Time.unscaledTime;
                // Hors Play (outils de l'éditeur) ou si le temps est reparti de zéro (nouveau Play) : on cherche toujours.
                if (!Application.isPlaying || maintenant < dernierEssai || maintenant - dernierEssai >= IntervalleRecherche)
                {
                    dernierEssai = maintenant;
                    foreach (var terrain in Terrain.activeTerrains)
                        if (terrain && terrain.name == Nom) return principal = terrain;
                }
                return Terrain.activeTerrain;
            }
        }
    }
}
