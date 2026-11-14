using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (scène ouverte : la carte principale ; on peut la relancer) :
    // - les nuages (prefab Meteo/Nuages), s'ils n'y sont pas déjà ;
    // - l'herbe ressemée en 3D, en quatre sortes (touffes sèches, herbe verte, gazon qui couvre le sol, grandes herbes à
    //   épis en plaques), de tailles très variées, sur des cases d'environ 1 m, jusque sur les flancs des collines (44° de pente) ; puis enlevée au
    //   plus juste sous ce qui est posé au sol (DegagerHerbe) : elle revient au pied des porches et des clôtures ;
    // - le sol repeint partout avec les règles d'aujourd'hui : sur les collines, la roche seulement en affleurements sur
    //   les pentes les plus raides, des éboulis clairs sur les flancs ; une roche plus chaude (routes et pistes gardées).
    // Le relief ne bouge pas.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Nuages, collines et herbe")]
        public static void AmeliorerNuagesCollines()
        {
            var terrain = Object.FindAnyObjectByType<Terrain>();
            if (!terrain || terrain.terrainData.terrainLayers.Length != 7)
            {
                Debug.LogWarning("Ranch : ouvre la carte principale (son terrain « Relief » à 7 couches) avant cette migration.");
                return;
            }
            var faits = new List<string>();
            if (AjouterNuages()) faits.Add("nuages");

            // Les textures et modèles d'abord : importés pendant que le terrain est modifié, ils le feraient relire du disque.
            CouchesRelief();
            var herbes = ModelesHerbe();
            MateriauRelief();

            var donnees = terrain.terrainData;
            RepeindreMontagnes(terrain, partout: true);
            faits.Add("sol repeint (collines)");
            ResemerHerbe(terrain, herbes);
            DegagerHerbe(terrain, GameObject.Find("Paysage")?.transform, GameObject.Find("Routes")?.transform);
            faits.Add("herbe ressemée (4 sortes, tailles variées, cases de 1 m)");
            // Les fleurs (essayées puis retirées) : leur prefab et leur mesh ne servent plus.
            foreach (var chemin in new[] { $"{DossierPrefabs}/Decor/Fleurs.prefab", $"{DossierCarte}/Fleurs.asset" })
                if (AssetDatabase.LoadMainAssetAtPath(chemin)) AssetDatabase.DeleteAsset(chemin);

            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"Ranch : {string.Join(", ", faits)}. Enregistre la scène.");
        }

        // Toute l'herbe semée à nouveau (comme à la construction de la carte), dans la zone jouable, loin des routes et
        // des pistes ; dessinée jusqu'à DistanceHerbe.
        static void ResemerHerbe(Terrain terrain, GameObject[] herbes)
        {
            var donnees = terrain.terrainData;
            donnees.detailPrototypes = PrototypesHerbe(herbes);
            if (donnees.detailWidth != ResolutionHerbe) donnees.SetDetailResolution(ResolutionHerbe, 32);
            donnees.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            terrain.detailObjectDistance = DistanceHerbe;

            int n = donnees.detailWidth;
            var couches = new int[herbes.Length][,];
            for (int l = 0; l < couches.Length; l++) couches[l] = new int[n, n];
            Vector3 origine = terrain.transform.position, taille = donnees.size;
            float surfaceCase = (taille.x / n) * (taille.z / n);
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float u = (i + 0.5f) / n, v = (j + 0.5f) / n;
                    float x = origine.x + u * taille.x, z = origine.z + v * taille.z;
                    if (HorsZone(x, z) > LargeurBord) continue;
                    if (DistanceAuxVoies(x, z, RoutesCarte) < DemiLargeurRoute + 1.5f || DistanceAuxVoies(x, z, PistesCarte) < DemiLargeurPiste + 0.8f) continue;
                    var touffes = TouffesNaturelles(x, z, donnees.GetSteepness(u, v), surfaceCase, i, j);
                    for (int l = 0; l < couches.Length; l++) couches[l][j, i] = touffes[l];
                }
            for (int l = 0; l < couches.Length; l++) donnees.SetDetailLayer(0, 0, l, couches[l]);
        }

        // Distance (m) du point (x, z) de la scène à la voie la plus proche de ces tracés.
        static float DistanceAuxVoies(float x, float z, Vector2[][] traces)
        {
            var p = new Vector2(x, z);
            float meilleure = float.MaxValue;
            foreach (var trace in traces)
                for (int k = 0; k < trace.Length - 1; k++)
                {
                    Vector2 a = PlanVersScene(trace[k]), ab = PlanVersScene(trace[k + 1]) - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                    meilleure = Mathf.Min(meilleure, (a + ab * t - p).magnitude);
                }
            return meilleure;
        }
    }
}
