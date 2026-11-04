using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (scène ouverte : la carte principale ou le tutoriel ; on peut la relancer) : le terrain E collait à la
    // clôture ouest du domaine des Hill (7 m) ; son replat, au fond de la vallée, creusait le plateau du domaine (14 m)
    // jusqu'au pâturage. Le terrain E est déplacé de 30 m vers l'ouest (ConstructeurCartePrincipale). Ici :
    // - le relief est recalculé autour du domaine et des deux places du terrain E (ailleurs, rien ne bouge), le sol
    //   repeint et l'herbe ressemée sur cette zone ;
    // - les piquets et le panneau « À VENDRE » du terrain E vont à sa nouvelle place ;
    // - les arbres, buissons et rochers de la zone sont remis sur le sol ; ceux qui sont maintenant sur le terrain E
    //   sont enlevés.
    // Le relief (Genere/Carte/Relief.asset) est commun à la carte principale et au tutoriel : la migration le corrige
    // pour les deux, mais les piquets et le panneau sont à déplacer dans chacune (la lancer dans les deux scènes).
    public static partial class ConstructeurScene
    {
        // La zone recalculée, sur le plan : l'ancien et le nouveau terrain E, le flanc ouest du domaine des Hill.
        static readonly Vector2 ZoneTerrainEMin = new Vector2(485f, 98f), ZoneTerrainEMax = new Vector2(640f, 218f);
        // Sur ses bords, le nouveau relief rejoint l'ancien sur cette largeur (m).
        const float RaccordZoneTerrainE = 12f;

        [MenuItem("Ranch/Migrations/Colline des Hill (terrain E déplacé)")]
        public static void DeplacerTerrainE()
        {
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var domaine = TrouverDansScene(t => t.name == DomaineHillCarte.nom);
            if (!terrain || terrain.terrainData.terrainLayers.Length != 7 || terrain.terrainData.heightmapResolution != ResolutionRelief || !domaine)
            {
                Debug.LogWarning("Ranch : ouvre la carte principale ou le tutoriel (le terrain « Relief » et le « Domaine des Hill ») avant cette migration.");
                return;
            }
            LieuCarte terrainE = null;
            foreach (var lieu in TerrainsAVendreCarte)
                if (lieu.nom == "Terrain E") terrainE = lieu;

            Vector2 a = PlanVersScene(new Vector2(ZoneTerrainEMin.x, ZoneTerrainEMax.y)), b = PlanVersScene(new Vector2(ZoneTerrainEMax.x, ZoneTerrainEMin.y));
            var zone = Rect.MinMaxRect(a.x, a.y, b.x, b.y);
            var faits = new List<string>();

            RecalculerReliefDans(terrain, zone);
            faits.Add("relief recalculé autour du domaine des Hill");
            RepeindreSolDans(terrain, zone);
            ResemerHerbeDans(terrain, zone);
            faits.Add("sol repeint et herbe ressemée");

            // Les piquets et le panneau du terrain E.
            var piquets = TrouverDansScene(t => t.name == "Piquets " + terrainE.nom);
            if (piquets)
            {
                Undo.RecordObject(piquets, "Terrain E déplacé");
                piquets.position = terrainE.Centre;
                faits.Add("piquets du terrain E déplacés");
            }
            var panneau = TrouverDansScene(t => t.name == "À vendre " + terrainE.nom);
            if (panneau)
            {
                Vector3 route = PointDeVoieLePlusProche(terrainE.Centre);
                Vector3 bord = PointDuBord(terrainE, route, 1.5f);
                Vector3 face = route - bord;
                face.y = 0f;
                Undo.RecordObject(panneau, "Terrain E déplacé");
                panneau.SetPositionAndRotation(bord, Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face.normalized : Vector3.back));
                faits.Add("panneau « À VENDRE » déplacé");
            }

            // Le paysage de la zone : remis sur le sol, ou enlevé s'il est sur le terrain E (rien n'est planté sur un lieu).
            var paysage = GameObject.Find("Paysage");
            int reposes = 0, enleves = 0;
            if (paysage)
            {
                float origineY = terrain.transform.position.y;
                var objets = new List<Transform>();
                foreach (Transform objet in paysage.transform) objets.Add(objet);
                foreach (var objet in objets)
                {
                    Vector3 position = objet.position;
                    if (!zone.Contains(new Vector2(position.x, position.z))) continue;
                    if (terrainE.Distance(position.x, position.z) < 4f)
                    {
                        Undo.DestroyObjectImmediate(objet.gameObject);
                        enleves++;
                        continue;
                    }
                    Undo.RecordObject(objet, "Terrain E déplacé");
                    position.y = terrain.SampleHeight(position) + origineY - 0.1f;
                    objet.position = position;
                    reposes++;
                }
            }
            faits.Add($"{reposes} arbre(s), buisson(s) ou rocher(s) remis sur le sol, {enleves} enlevé(s) du terrain E");

            // En dernier : l'herbe ne doit pas traverser ce qui est posé dans la zone.
            DegagerHerbeDans(terrain, zone, paysage ? paysage.transform : null, GameObject.Find("Routes")?.transform);

            var donnees = terrain.terrainData;
            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"Ranch : colline des Hill : {string.Join(", ", faits)}. Enregistre la scène, puis lance la migration dans " +
                      "l'autre scène (carte principale ou tutoriel) pour y déplacer aussi les piquets et le panneau.");
        }

        // Le relief de « zone » (x, z de la scène) recalculé comme à la construction de la carte (sol naturel, replats des
        // lieux, routes et pistes), raccordé à l'ancien sur ses bords.
        static void RecalculerReliefDans(Terrain terrain, Rect zone)
        {
            var donnees = terrain.terrainData;
            int n = donnees.heightmapResolution;
            float pas = PasRelief, debut = -TailleRelief / 2f, hauteurMax = donnees.size.y;
            var normalisees = donnees.GetHeights(0, 0, n, n);
            var anciennes = new float[n, n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                    anciennes[j, i] = normalisees[j, i] * hauteurMax - ProfondeurSousVallee;

            int Indice(float coordonnee) => Mathf.Clamp(Mathf.RoundToInt((coordonnee - debut) / pas), 0, n - 1);
            int i0 = Indice(zone.xMin), i1 = Indice(zone.xMax), j0 = Indice(zone.yMin), j1 = Indice(zone.yMax);
            // Les routes et pistes qui passent dans la zone sont retracées sur le sol d'à côté (déjà avec ses routes).
            var hauteurs = (float[,])anciennes.Clone();
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                    hauteurs[j, i] = HauteurNaturelle(debut + i * pas, debut + j * pas);
            TracerVoies(hauteurs, RoutesCarte, DemiLargeurRoute, 5f, 1f);
            TracerVoies(hauteurs, PistesCarte, DemiLargeurPiste, 3f, 0.8f);

            var morceau = new float[j1 - j0 + 1, i1 - i0 + 1];
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    float bord = Mathf.Min(Mathf.Min(i - i0, i1 - i), Mathf.Min(j - j0, j1 - j)) * pas;
                    float h = Mathf.Lerp(anciennes[j, i], hauteurs[j, i], Lisse(bord / RaccordZoneTerrainE));
                    morceau[j - j0, i - i0] = Mathf.Clamp01((h + ProfondeurSousVallee) / hauteurMax);
                }
            donnees.SetHeights(i0, j0, morceau);
        }

        // Le sol naturel de « zone » repeint (routes et pistes gardées), avec les règles de la construction.
        static void RepeindreSolDans(Terrain terrain, Rect zone)
        {
            var donnees = terrain.terrainData;
            int a = donnees.alphamapResolution;
            Vector3 origine = terrain.transform.position, taille = donnees.size;
            int Case(float coordonnee, float depart) => Mathf.Clamp(Mathf.FloorToInt((coordonnee - depart) / taille.x * a), 0, a - 1);
            int i0 = Case(zone.xMin, origine.x), i1 = Case(zone.xMax, origine.x), j0 = Case(zone.yMin, origine.z), j1 = Case(zone.yMax, origine.z);
            var poids = donnees.GetAlphamaps(i0, j0, i1 - i0 + 1, j1 - j0 + 1);
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    float u = (i + 0.5f) / a, v = (j + 0.5f) / a;
                    float x = origine.x + u * taille.x, z = origine.z + v * taille.z;
                    float hauteur = donnees.GetInterpolatedHeight(u, v) + origine.y;
                    int jj = j - j0, ii = i - i0;
                    float reste = Mathf.Clamp01(1f - poids[jj, ii, 2] - poids[jj, ii, 3]);
                    PeindreSolNaturel(poids, jj, ii, x, z, hauteur, donnees.GetSteepness(u, v), reste);
                }
            donnees.SetAlphamaps(i0, j0, poids);
        }

        // L'herbe de « zone » semée à nouveau (comme à la construction de la carte), loin des routes et des pistes.
        static void ResemerHerbeDans(Terrain terrain, Rect zone)
        {
            var donnees = terrain.terrainData;
            int n = donnees.detailWidth, nombre = donnees.detailPrototypes.Length;
            if (n == 0 || nombre != 4) return;
            Vector3 origine = terrain.transform.position, taille = donnees.size;
            float surfaceCase = (taille.x / n) * (taille.z / n);
            int Case(float coordonnee, float depart) => Mathf.Clamp(Mathf.FloorToInt((coordonnee - depart) / taille.x * n), 0, n - 1);
            int i0 = Case(zone.xMin, origine.x), i1 = Case(zone.xMax, origine.x), j0 = Case(zone.yMin, origine.z), j1 = Case(zone.yMax, origine.z);
            var couches = new int[nombre][,];
            for (int l = 0; l < nombre; l++) couches[l] = new int[j1 - j0 + 1, i1 - i0 + 1];
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    float u = (i + 0.5f) / n, v = (j + 0.5f) / n;
                    float x = origine.x + u * taille.x, z = origine.z + v * taille.z;
                    if (DistanceAuxVoies(x, z, RoutesCarte) < DemiLargeurRoute + 1.5f || DistanceAuxVoies(x, z, PistesCarte) < DemiLargeurPiste + 0.8f) continue;
                    var touffes = TouffesNaturelles(x, z, donnees.GetSteepness(u, v), surfaceCase, i, j);
                    for (int l = 0; l < nombre; l++) couches[l][j - j0, i - i0] = touffes[l];
                }
            for (int l = 0; l < nombre; l++) donnees.SetDetailLayer(i0, j0, l, couches[l]);
        }
    }
}
