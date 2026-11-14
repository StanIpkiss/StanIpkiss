using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (scène ouverte : la carte principale) : l'ambiance, le sol et l'herbe d'aujourd'hui, sans reconstruire
    // la carte. Les hauteurs du relief ne bougent pas (rien ne flotte) ; aucun objet de la scène n'est déplacé.
    // - Ambiance : l'objet « Ambiance » (post-traitement, brume qui suit le soleil), s'il n'y est pas déjà.
    // - Sol : textures plus fines avec leur relief (normal maps) ; sur les montagnes, la neige descend plus bas et des
    //   bancs de roche affleurent (repeint seulement hors de la zone jouable : les routes et les lieux ne changent pas).
    // - Herbe : de nouvelles touffes (plus fines, avec des épis), plus denses là où il y en a déjà (rien ne repousse sous
    //   les bâtiments), qui ondulent davantage. On peut la relancer : l'herbe n'est épaissie qu'une fois.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Ambiance de la carte (ciel, brume, sol, herbe)")]
        public static void AmeliorerAmbianceCarte()
        {
            var terrain = Object.FindAnyObjectByType<Terrain>();
            if (!terrain || terrain.terrainData.terrainLayers.Length != 7)
            {
                Debug.LogWarning("Ranch : ouvre la carte principale (son terrain « Relief » à 7 couches) avant cette migration.");
                return;
            }
            var faits = new System.Collections.Generic.List<string>();
            if (AjouterAmbiance()) faits.Add("ambiance (post-traitement et brume)");

            // Les textures d'abord : importées pendant que le terrain est modifié, elles le feraient relire du disque.
            CouchesRelief();
            var herbes = ModelesHerbe();
            MateriauRelief();
            faits.Add("textures du sol avec leur relief");

            var donnees = terrain.terrainData;
            EpaissirHerbe(donnees, herbes, faits);
            RepeindreMontagnes(terrain);
            faits.Add("neige et roche des montagnes");

            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"Ranch : ambiance de la carte mise à jour ({string.Join(", ", faits)}). Enregistre la scène.");
        }

        // Les nouvelles touffes et le vent ; la première fois (touffes d'avant, moins larges), l'herbe déjà semée est
        // épaissie. Les cases vides (routes, bâtiments) le restent.
        static void EpaissirHerbe(TerrainData donnees, GameObject[] herbes, System.Collections.Generic.List<string> faits)
        {
            int n = donnees.detailWidth, nombre = donnees.detailPrototypes.Length;
            if (n == 0 || nombre != 2) return;
            bool premiereFois = donnees.detailPrototypes[0].maxWidth < 1f;
            var couches = new int[nombre][,];
            for (int l = 0; l < nombre; l++) couches[l] = donnees.GetDetailLayer(0, 0, n, n, l);
            donnees.detailPrototypes = PrototypesHerbe(herbes);
            ReglerVentHerbe(donnees);
            for (int l = 0; l < nombre; l++)
            {
                if (premiereFois)
                    for (int j = 0; j < n; j++)
                        for (int i = 0; i < n; i++)
                            couches[l][j, i] = Mathf.Min(255, Mathf.RoundToInt(couches[l][j, i] * DensiteHerbe));
                donnees.SetDetailLayer(0, 0, l, couches[l]);
            }
            faits.Add(premiereFois ? "herbe nouvelle et plus dense" : "herbe nouvelle (déjà épaissie)");
        }

        // Le sol naturel repeint hors de la zone jouable (les montagnes et la pente du bord) ou, « partout », sur tout le
        // terrain, avec les règles d'aujourd'hui. Ce qui est route ou piste reste.
        static void RepeindreMontagnes(Terrain terrain, bool partout = false)
        {
            var donnees = terrain.terrainData;
            int a = donnees.alphamapResolution;
            var poids = donnees.GetAlphamaps(0, 0, a, a);
            Vector3 origine = terrain.transform.position;
            Vector3 taille = donnees.size;
            for (int j = 0; j < a; j++)
                for (int i = 0; i < a; i++)
                {
                    float u = (i + 0.5f) / a, v = (j + 0.5f) / a;
                    float x = origine.x + u * taille.x, z = origine.z + v * taille.z;
                    if (!partout && HorsZone(x, z) < LargeurBord * 0.5f) continue;
                    float hauteur = donnees.GetInterpolatedHeight(u, v) + origine.y;
                    float reste = Mathf.Clamp01(1f - poids[j, i, 2] - poids[j, i, 3]);
                    PeindreSolNaturel(poids, j, i, x, z, hauteur, donnees.GetSteepness(u, v), reste);
                }
            donnees.SetAlphamaps(0, 0, poids);
        }
    }
}
