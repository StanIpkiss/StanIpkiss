using UnityEngine;

namespace Ranch.Editeur
{
    // Le désert des Reed, lu sur le sol de la carte : le nom de sa zone (TerritoireClan) et le test « ce point est-il du désert ? ».
    // Servent à Carte/ArbresHorsDuDesert.cs et aux migrations des territoires (AjoutTerritoiresClans, DeplacementRanchReed). Sortis de
    // Migrations/AjoutTerritoiresClans.cs le 2026-11-17 (audit : un outil de la carte ne dépend pas de Migrations/) ; mêmes noms.
    public static partial class ConstructeurScene
    {
        const string NomZoneDesertReed = "Territoire des Reed — désert";

        // Sable + roche rouge ≥ 50 % du sol à ce point (terrains de la scène).
        static bool EstDuDesert(Vector3 p)
        {
            foreach (var terrain in Terrain.activeTerrains)
            {
                var d = terrain ? terrain.terrainData : null;
                if (!d) continue;
                Vector3 o = terrain.GetPosition();
                float u = (p.x - o.x) / d.size.x, v = (p.z - o.z) / d.size.z;
                if (u < 0f || u > 1f || v < 0f || v > 1f) continue;
                var couches = d.terrainLayers;
                int ax = Mathf.Clamp(Mathf.FloorToInt(u * d.alphamapWidth), 0, d.alphamapWidth - 1);
                int ay = Mathf.Clamp(Mathf.FloorToInt(v * d.alphamapHeight), 0, d.alphamapHeight - 1);
                var poids = d.GetAlphamaps(ax, ay, 1, 1);
                float somme = 0f;
                for (int l = 0; l < couches.Length && l < poids.GetLength(2); l++)
                    if (couches[l] && (couches[l].name.Contains("Sable") || couches[l].name.Contains("RocheRouge"))) somme += poids[0, 0, l];
                return somme >= 0.5f;
            }
            return false;
        }
    }
}
