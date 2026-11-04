using UnityEngine;

namespace Ranch
{
    // La peinture du terrain sous un point : le poids de chaque couche (Herbe, Terre, Sable…), lu sur sa carte de couches. Sert à la saleté du
    // cheval (ZoneSalissante) et au bruit des pas (SolSonore).
    public static class CoucheTerrain
    {
        // Le terrain actif qui couvre ce point (en X, Z), ou null.
        public static Terrain Sous(Vector3 position)
        {
            foreach (var t in Terrain.activeTerrains)
            {
                // Un terrain sans données (vide dans l'inspecteur) : ignoré. Avant (2026-11-02), il faisait planter la lecture du sol à chaque pas
                // (NullReferenceException dans tous les essais du banc) et les terrains suivants n'étaient jamais lus.
                if (!t || !t.terrainData) continue;
                var p = t.transform.position;
                var taille = t.terrainData.size;
                if (position.x >= p.x && position.x <= p.x + taille.x && position.z >= p.z && position.z <= p.z + taille.z) return t;
            }
            return null;
        }

        // Les couches du terrain sous ce point et leur poids (poids[0, 0, i] pour couches[i]) ; false s'il n'y a pas de terrain peint.
        public static bool Poids(Vector3 position, out TerrainLayer[] couches, out float[,,] poids)
        {
            couches = null;
            poids = null;
            var terrain = Sous(position);
            if (!terrain) return false;
            var donnees = terrain.terrainData;
            couches = donnees.terrainLayers;
            if (couches == null || couches.Length == 0 || donnees.alphamapResolution <= 0) return false;
            var origine = terrain.transform.position;
            int x = Mathf.Clamp(Mathf.RoundToInt((position.x - origine.x) / donnees.size.x * (donnees.alphamapWidth - 1)), 0, donnees.alphamapWidth - 1);
            int y = Mathf.Clamp(Mathf.RoundToInt((position.z - origine.z) / donnees.size.z * (donnees.alphamapHeight - 1)), 0, donnees.alphamapHeight - 1);
            poids = donnees.GetAlphamaps(x, y, 1, 1);
            return true;
        }
    }
}
