using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les terrains (pâturages) de chaque taille : un prefab par niveau de ReglagesRanch, TerrainNiveau1, 2…
    // dans Prefabs/Paturage. Créés une seule fois, ils ne sont jamais écrasés : on les règle dans leur prefab.
    // (Les anciens, dans Genere : rangés par « Ranch > Mettre à jour les prefabs et les scènes ».)
    public static partial class ConstructeurScene
    {
        const string DossierPaturages = "Paturage";

        // Un modèle de terrain par niveau (créé s'il n'existe pas).
        static Paturage[] ModelesTerrain(Materiaux m, ReglagesRanch reglages, Nourritures n)
        {
            if (AssetDatabase.FindAssets("TerrainNiveau t:Prefab", new[] { DossierGenere }).Length > 0)
                Debug.LogWarning("Ranch : d'anciens terrains sont encore dans Genere. Menu « Ranch > Migrations > Ranger les " +
                                 "terrains dans Prefabs/Paturage » pour garder les tiens au lieu d'en créer de nouveaux.");
            var niveaux = reglages.niveauxTerrain;
            var modeles = new Paturage[niveaux.Length];
            for (int i = 0; i < niveaux.Length; i++)
            {
                int niveau = i + 1;
                var taille = niveaux[i].taille;
                modeles[i] = PrefabModele(NomPrefabTerrain(niveau), () => ConstruireModelePaturage(m, reglages, n.herbe, "Terrain", taille,
                    sud: true, ouest: false, est: false, porteTroupeau: new Vector3(0f, 0f, -taille.y / 2f), versInterieur: Vector3.forward,
                    nomAffiche: $"le terrain niveau {niveau}").transform, DossierPaturages).GetComponent<Paturage>();
            }
            return modeles;
        }

        static string NomPrefabTerrain(int niveau) => $"TerrainNiveau{niveau}";
    }
}
