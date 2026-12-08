using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ranch.Editeur
{
    // L'ESSAI DE LA FORÊT DES COLLINES (2026-12-08, Docs/Exterieur.md « Forêt des collines ») :
    //  - « TOUT LANCER : la forêt des collines » : la scène Essais/ForetCollines (faite la 1re fois, puis rouverte), Play. La caméra vole au bord
    //    de la zone jouable, face aux collines ; [1] vrais sapins (le terrain), [2] la forêt des collines (ForetDesCollines : sapins en série au
    //    pied, canopée au loin, sapins plantés en plus), [3] sans arbres ; [C] point de vue suivant ; [M] mesure (Logs/Tests/foret_collines.txt).
    //  - « Refaire la scène de la forêt des collines » : la reconstruit (après une retouche des sapins, de la carte ou du générateur).
    // La scène copie un carré de CoteEssaiForet m de la CARTE PRINCIPALE (relief, sols, sapins du terrain : Genere/Carte/Relief.asset, jamais
    // modifié), choisi là où il y a le plus de sapins dans les collines tout en gardant de la zone jouable pour regarder depuis le bord. Elle
    // garde les vraies coordonnées de la carte (la zone jouable est la même). Aucun autre décor (ni ville, ni montagnes du fond).
    public static partial class ConstructeurScene
    {
        const string CheminEssaiForet = "Assets/Ranch/Scenes/Essais/ForetCollines.unity";
        const string DossierEssaiForet = DossierGenere + "/Essais/ForetCollines";
        const float CoteEssaiForet = 1024f;
        const int ResolutionEssaiForet = 1025;
        // À monter à chaque changement du générateur (ForetCollines) : « TOUT LANCER » refait alors la scène tout seul.
        // 2 (2026-12-08) : faux sapins au pied + canopée au-delà de 150 m ; canopée : lisière et couleurs.
        // 3 (2026-12-08) : la forêt dessinée en série (ForetDesCollines) avec les sapins plantés en plus ; plus de maillages fusionnés.
        const int VersionEssaiForet = 3;
        const string CleVersionEssaiForet = "Ranch.EssaiForetCollines.Version";

        [OutilRanch("Ranch/Essais/TOUT LANCER : la forêt des collines")]
        static void ToutLancerForetCollines()
        {
            if (ArreterLePlayPuis(ToutLancerForetCollines)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            // la scène est refaite toute seule quand le générateur a changé (VersionEssaiForet)
            if (File.Exists(CheminEssaiForet) && EditorPrefs.GetInt(CleVersionEssaiForet, 0) == VersionEssaiForet) EditorSceneManager.OpenScene(CheminEssaiForet);
            else if (!ConstruireEssaiForetCollines()) return;
            Debug.Log("Ranch : essai de la forêt des collines : Play. [1] vrais sapins, [2] la forêt des collines, [3] sans arbres ; " +
                      "[C] point de vue suivant ; [M] mesurer (Logs/Tests/foret_collines.txt) ; B saison, V vent, N nuit.");
            EditorApplication.EnterPlaymode();
        }

        [OutilRanch("Ranch/Essais/Refaire la scène de la forêt des collines")]
        static void RefaireEssaiForetCollines()
        {
            if (ArreterLePlayPuis(RefaireEssaiForetCollines)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConstruireEssaiForetCollines();
        }

        // En Play : arrête le Play, puis refait l'action.
        static bool ArreterLePlayPuis(System.Action action)
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) return false;
            void Retour(PlayModeStateChange etat)
            {
                if (etat != PlayModeStateChange.EnteredEditMode) return;
                EditorApplication.playModeStateChanged -= Retour;
                EditorApplication.delayCall += () => action();
            }
            EditorApplication.playModeStateChanged += Retour;
            EditorApplication.isPlaying = false;
            Debug.Log("Ranch : le Play s'arrête ; l'outil se lance ensuite.");
            return true;
        }

        static bool ConstruireEssaiForetCollines()
        {
            var relief = AssetDatabase.LoadAssetAtPath<TerrainData>(DossierCarte + "/Relief.asset");
            if (!relief) { Debug.LogError($"Forêt des collines : pas de relief de la carte ({DossierCarte}/Relief.asset)."); return false; }
            var origine = new Vector3(-TailleRelief / 2f, -ProfondeurSousVallee, -TailleRelief / 2f);
            if (Mathf.Abs(relief.size.x - TailleRelief) > 1f)
                Debug.LogWarning($"Forêt des collines : le relief mesure {relief.size.x:0} m (attendu {TailleRelief:0}) : la copie peut être décalée.");

            try
            {
                EditorUtility.DisplayProgressBar("Forêt des collines", "Les sapins de la carte", 0.05f);
                var tous = relief.treeInstances;
                var arbres = tous.Select(a => ForetCollines.DuTerrain(relief, origine, a)).ToArray();
                var hors = arbres.Select(ForetCollines.HorsZone).ToArray();

                // 1. le carré copié : le plus de sapins dans les collines, avec au moins un cinquième de zone jouable (pour regarder depuis le bord)
                float meilleur = -1f;
                Vector2 coin = Vector2.zero;
                for (float x0 = origine.x; x0 <= origine.x + TailleRelief - CoteEssaiForet + 1f; x0 += 64f)
                    for (float z0 = origine.z; z0 <= origine.z + TailleRelief - CoteEssaiForet + 1f; z0 += 64f)
                    {
                        int dedans = 0;
                        for (int i = 0; i < 10; i++)
                            for (int j = 0; j < 10; j++)
                                if (DistanceHorsZoneJouable(x0 + (i + 0.5f) * CoteEssaiForet / 10f, z0 + (j + 0.5f) * CoteEssaiForet / 10f) < -60f) dedans++;
                        if (dedans < 20) continue;
                        int collines = 0;
                        for (int k = 0; k < arbres.Length; k++)
                        {
                            var p = arbres[k].pied;
                            if (hors[k] > ForetCollines.MargeHorsZone && p.x >= x0 && p.x < x0 + CoteEssaiForet && p.z >= z0 && p.z < z0 + CoteEssaiForet) collines++;
                        }
                        if (collines > meilleur) { meilleur = collines; coin = new Vector2(x0, z0); }
                    }
                if (meilleur <= 0f) { Debug.LogError("Forêt des collines : aucun sapin dans les collines de la carte."); return false; }

                // 2. le terrain : relief et sols copiés (mêmes couches, même matériau), les sapins du carré
                EditorUtility.DisplayProgressBar("Forêt des collines", "Le relief", 0.15f);
                var donnees = new TerrainData { heightmapResolution = ResolutionEssaiForet };
                donnees.size = new Vector3(CoteEssaiForet, relief.size.y, CoteEssaiForet);
                int n = ResolutionEssaiForet;
                var hauteurs = new float[n, n];
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                    {
                        float wx = coin.x + i * CoteEssaiForet / (n - 1), wz = coin.y + j * CoteEssaiForet / (n - 1);
                        hauteurs[j, i] = relief.GetInterpolatedHeight((wx - origine.x) / relief.size.x, (wz - origine.z) / relief.size.z) / relief.size.y;
                    }
                donnees.SetHeights(0, 0, hauteurs);

                EditorUtility.DisplayProgressBar("Forêt des collines", "Les sols", 0.3f);
                donnees.terrainLayers = relief.terrainLayers;
                const int resolutionSols = 1024;
                donnees.alphamapResolution = resolutionSols;
                int ar = relief.alphamapResolution, couches = relief.alphamapLayers;
                if (couches > 0)
                {
                    float parMetre = ar / relief.size.x;
                    int ax0 = Mathf.Clamp(Mathf.FloorToInt((coin.x - origine.x) * parMetre), 0, ar - 1);
                    int az0 = Mathf.Clamp(Mathf.FloorToInt((coin.y - origine.z) * parMetre), 0, ar - 1);
                    int aw = Mathf.Min(ar - ax0, Mathf.CeilToInt(CoteEssaiForet * parMetre) + 2);
                    int ah = Mathf.Min(ar - az0, Mathf.CeilToInt(CoteEssaiForet * parMetre) + 2);
                    var source = relief.GetAlphamaps(ax0, az0, aw, ah);
                    var sols = new float[resolutionSols, resolutionSols, couches];
                    for (int j = 0; j < resolutionSols; j++)
                        for (int i = 0; i < resolutionSols; i++)
                        {
                            float wx = coin.x + (i + 0.5f) * CoteEssaiForet / resolutionSols, wz = coin.y + (j + 0.5f) * CoteEssaiForet / resolutionSols;
                            int si = Mathf.Clamp(Mathf.FloorToInt((wx - origine.x) * parMetre) - ax0, 0, aw - 1);
                            int sj = Mathf.Clamp(Mathf.FloorToInt((wz - origine.z) * parMetre) - az0, 0, ah - 1);
                            for (int c = 0; c < couches; c++) sols[j, i, c] = source[sj, si, c];
                        }
                    donnees.SetAlphamaps(0, 0, sols);
                }

                EditorUtility.DisplayProgressBar("Forêt des collines", "Les sapins", 0.45f);
                donnees.treePrototypes = relief.treePrototypes;
                var gardes = new List<TreeInstance>();
                var indicesCollines = new List<int>();
                var arbresCollines = new List<ForetDesCollinesDonnees.Arbre>();
                var arbresFenetre = new List<ForetDesCollinesDonnees.Arbre>();
                for (int k = 0; k < arbres.Length; k++)
                {
                    var p = arbres[k].pied;
                    if (p.x < coin.x || p.x >= coin.x + CoteEssaiForet || p.z < coin.y || p.z >= coin.y + CoteEssaiForet) continue;
                    var a = tous[k];
                    a.position = new Vector3((p.x - coin.x) / CoteEssaiForet, a.position.y, (p.z - coin.y) / CoteEssaiForet);   // même hauteur : même origine, même taille en y
                    if (hors[k] > ForetCollines.MargeHorsZone) { indicesCollines.Add(gardes.Count); arbresCollines.Add(arbres[k]); }
                    arbresFenetre.Add(arbres[k]);
                    gardes.Add(a);
                }
                donnees.SetTreeInstances(gardes.ToArray(), false);

                Directory.CreateDirectory(DossierEssaiForet);
                string cheminTerrain = DossierEssaiForet + "/Terrain.asset";
                if (AssetDatabase.LoadAssetAtPath<Object>(cheminTerrain)) AssetDatabase.DeleteAsset(cheminTerrain);
                AssetDatabase.CreateAsset(donnees, cheminTerrain);

                // 3. la scène : le terrain, la lumière et l'ambiance du jeu, les saisons et le vent
                EditorUtility.DisplayProgressBar("Forêt des collines", "La scène", 0.55f);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var objetTerrain = Terrain.CreateTerrainGameObject(donnees);
                objetTerrain.name = "Collines (copie de la carte principale)";
                objetTerrain.transform.position = new Vector3(coin.x, origine.y, coin.y);
                var terrain = objetTerrain.GetComponent<Terrain>();
                var materiau = MateriauRelief();
                if (materiau) terrain.materialTemplate = materiau;
                terrain.heightmapPixelError = 3f;
                terrain.basemapDistance = 600f;
                terrain.treeDistance = 5000f;
                terrain.treeBillboardDistance = 5000f;
                terrain.detailObjectDistance = 0f;

                var soleil = new GameObject("Soleil").AddComponent<Light>();
                soleil.type = LightType.Directional;
                soleil.intensity = 1.2f;
                soleil.color = new Color(1f, 0.96f, 0.88f);
                soleil.shadows = LightShadows.Soft;
                soleil.transform.rotation = Quaternion.Euler(42f, -30f, 0f);
                var lune = new GameObject("Lune").AddComponent<Light>();
                lune.type = LightType.Directional;
                lune.color = new Color(0.6f, 0.7f, 1f);
                lune.intensity = 0.25f;
                lune.shadows = LightShadows.None;
                lune.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
                lune.enabled = false;
                RenderSettings.sun = soleil;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.76f);
                RenderSettings.ambientEquatorColor = new Color(0.42f, 0.42f, 0.4f);
                RenderSettings.ambientGroundColor = new Color(0.2f, 0.18f, 0.15f);
                // l'ambiance du jeu : post-traitement et brume (comme sur la carte)
                var ambiance = new GameObject("Ambiance du jeu", typeof(UnityEngine.Rendering.Volume));
                var volume = ambiance.GetComponent<UnityEngine.Rendering.Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(DossierGenere + "/Ambiance.asset");
                ambiance.AddComponent<Ambiance>();
                new GameObject("Saison", typeof(Saison));
                new GameObject("Vent", typeof(Vent));

                // 4. la forêt des collines (cachée au lancement : l'essai la montre à la place des sapins des collines du terrain), avec les sapins
                //    plantés en plus, comme sur la carte (ForetCollinesCarte.cs)
                EditorUtility.DisplayProgressBar("Forêt des collines", "Les sapins plantés en plus", 0.65f);
                foreach (var ancien in new[] { "FauxSapins.asset", "FauxSapinsLoin.asset", "Canopee.asset" })      // l'essai d'avant (maillages fusionnés : 350 Mo)
                    if (AssetDatabase.LoadAssetAtPath<Object>(DossierEssaiForet + "/" + ancien)) AssetDatabase.DeleteAsset(DossierEssaiForet + "/" + ancien);
                float Sol(float x, float z) => relief.GetInterpolatedHeight((x - origine.x) / relief.size.x, (z - origine.z) / relief.size.z) + origine.y;
                var plantes = PlanterForetCollines(terrain, scene, arbresFenetre, out string bilanPlantes);
                EditorUtility.DisplayProgressBar("Forêt des collines", "La forêt", 0.8f);
                var donneesForet = ForetCollines.ConstruireDonnees(arbresCollines.Concat(plantes).ToList(), relief.treePrototypes, Sol, DossierEssaiForet + "/Foret.asset",
                    $"{arbresCollines.Count} du terrain + {plantes.Count} plantés", out string bilanForet);
                var objetForet = new GameObject("Forêt des collines (essai)");
                var composantForet = objetForet.AddComponent<ForetDesCollines>();
                var soForet = new SerializedObject(composantForet);
                soForet.FindProperty("donnees").objectReferenceValue = donneesForet;
                soForet.ApplyModifiedPropertiesWithoutUndo();
                objetForet.SetActive(false);

                // 5. les points de vue : au bord de la zone jouable face au plus de sapins des collines, puis en reculant, puis en l'air
                EditorUtility.DisplayProgressBar("Forêt des collines", "Les points de vue", 0.9f);
                var points = PointsDeVueForet(coin, arbresCollines, Sol);
                var groupePoints = new GameObject("Points de vue").transform;
                var transforms = new List<Transform>();
                foreach (var (nom, position, regard) in points)
                {
                    var t = new GameObject(nom).transform;
                    t.SetParent(groupePoints, false);
                    t.SetPositionAndRotation(position, Quaternion.LookRotation(regard));
                    transforms.Add(t);
                }

                var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
                camera.nearClipPlane = 0.05f;
                camera.farClipPlane = 2200f;
                camera.fieldOfView = 70f;
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                if (transforms.Count > 0) camera.transform.SetPositionAndRotation(transforms[0].position, transforms[0].rotation);
                var vol = camera.gameObject.AddComponent<CameraVitrine>();
                var soVol = new SerializedObject(vol);
                soVol.FindProperty("soleil").objectReferenceValue = soleil;
                soVol.FindProperty("lune").objectReferenceValue = lune;
                soVol.FindProperty("vitesseRapide").floatValue = 60f;   // les collines sont grandes
                soVol.ApplyModifiedPropertiesWithoutUndo();

                var essai = new GameObject("Essai de la forêt des collines").AddComponent<EssaiForetCollines>();
                var so = new SerializedObject(essai);
                so.FindProperty("terrain").objectReferenceValue = terrain;
                so.FindProperty("foret").objectReferenceValue = objetForet;
                so.FindProperty("cameraVol").objectReferenceValue = vol;
                var liste = so.FindProperty("arbresDesCollines");
                liste.arraySize = indicesCollines.Count;
                for (int i = 0; i < indicesCollines.Count; i++) liste.GetArrayElementAtIndex(i).intValue = indicesCollines[i];
                var vues = so.FindProperty("pointsDeVue");
                vues.arraySize = transforms.Count;
                for (int i = 0; i < transforms.Count; i++) vues.GetArrayElementAtIndex(i).objectReferenceValue = transforms[i];
                so.ApplyModifiedPropertiesWithoutUndo();

                AssetDatabase.SaveAssets();
                Directory.CreateDirectory(Path.GetDirectoryName(CheminEssaiForet));
                EditorSceneManager.SaveScene(scene, CheminEssaiForet);
                EditorPrefs.SetInt(CleVersionEssaiForet, VersionEssaiForet);
                Selection.activeGameObject = essai.gameObject;
                string bilan = $"carré copié x {coin.x:0}..{coin.x + CoteEssaiForet:0}, z {coin.y:0}..{coin.y + CoteEssaiForet:0} ; {gardes.Count} sapins, " +
                               $"dont {indicesCollines.Count} dans les collines.\n  {bilanPlantes}\n  {bilanForet}";
                Debug.Log($"Forêt des collines : scène d'essai {CheminEssaiForet} : {bilan}");
                Directory.CreateDirectory("Logs/Tests");
                File.WriteAllText("Logs/Tests/foret_collines_construction.txt", $"Construction de la scène de la forêt des collines ({System.DateTime.Now:yyyy-MM-dd HH:mm:ss})\n  {bilan}\n" +
                    string.Join("\n", points.Select(p => $"  Point de vue « {p.nom} » : {p.position:F0}")) + "\n", System.Text.Encoding.UTF8);
                return true;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        // Au bord de la zone jouable (à 12 m en dedans), là où on voit le plus de sapins des collines devant soi ; puis 150 m et 400 m en
        // reculant ; puis en l'air, 120 m au-dessus du point à 200 m.
        static List<(string nom, Vector3 position, Vector3 regard)> PointsDeVueForet(Vector2 coin, List<ForetDesCollinesDonnees.Arbre> collines, System.Func<float, float, float> sol)
        {
            var points = new List<(string, Vector3, Vector3)>();
            float meilleur = -1f;
            Vector2 bord = Vector2.zero, direction = Vector2.up;
            for (float x = coin.x + 40f; x < coin.x + CoteEssaiForet - 40f; x += 16f)
                for (float z = coin.y + 40f; z < coin.y + CoteEssaiForet - 40f; z += 16f)
                {
                    float h = DistanceHorsZoneJouable(x, z);
                    if (h < -20f || h > -8f) continue;
                    // vers où sont les sapins des collines proches (moins de 350 m)
                    var vers = Vector2.zero;
                    foreach (var a in collines)
                    {
                        var d = new Vector2(a.pied.x - x, a.pied.z - z);
                        if (d.sqrMagnitude < 350f * 350f) vers += d.normalized;
                    }
                    if (vers.sqrMagnitude < 1e-4f) continue;
                    vers.Normalize();
                    int devant = 0;
                    foreach (var a in collines)
                    {
                        var d = new Vector2(a.pied.x - x, a.pied.z - z);
                        float l = d.magnitude;
                        if (l < 350f && l > 1f && Vector2.Dot(d / l, vers) > 0.6f) devant++;
                    }
                    if (devant > meilleur) { meilleur = devant; bord = new Vector2(x, z); direction = vers; }
                }
            if (meilleur < 0f) { bord = coin + Vector2.one * CoteEssaiForet / 2f; direction = Vector2.up; }

            Vector3 AuSol(Vector2 p) => new Vector3(p.x, sol(p.x, p.y) + 1.7f, p.y);
            Vector2 Borne(Vector2 p) => new Vector2(Mathf.Clamp(p.x, coin.x + 20f, coin.x + CoteEssaiForet - 20f), Mathf.Clamp(p.y, coin.y + 20f, coin.y + CoteEssaiForet - 20f));
            var regard = new Vector3(direction.x, -0.04f, direction.y);
            points.Add(("au bord de la zone", AuSol(bord), regard));
            points.Add(("à 150 m du bord", AuSol(Borne(bord - direction * 140f)), regard));
            points.Add(("à 400 m du bord", AuSol(Borne(bord - direction * 390f)), regard));
            var enLAir = Borne(bord - direction * 200f);
            points.Add(("en l'air", AuSol(enLAir) + Vector3.up * 120f, new Vector3(direction.x, -0.35f, direction.y)));
            return points;
        }
    }
}
