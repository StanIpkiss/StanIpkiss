using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ranch.Editeur
{
    // La vitrine de l'extérieur (Docs/Exterieur.md) : une scène à part, Assets/Ranch/Scenes/Vitrines/VitrineExterieur.unity, pour juger les couleurs et les formes des
    // assets avec l'ambiance du jeu. Une parcelle par saison (les 3 stades d'herbe, les 4 sapins, des pierres), et une zone de désert (toutes les
    // pierres, les cactus, et d'autres cactus au loin pour voir les LOD).
    // Construite À CÔTÉ de la scène ouverte (ajoutée puis refermée) ; refaite à chaque fois : rien n'y est réglé à la main.
    // « Ranch > Construire la vitrine de l'extérieur », ou tout seul si le fichier Logs/Vitrine/exterieur.txt existe (posé par Claude).
    [InitializeOnLoad]
    public static class ConstructeurVitrineExterieur
    {
        public const string CheminScene = "Assets/Ranch/Scenes/Vitrines/VitrineExterieur.unity";
        const string Demande = "Logs/Vitrine/exterieur.txt";
        const string DemandeSols = "Logs/Vitrine/exterieur_sols.txt";   // lue seulement par ce code : l'ancien, encore chargé, ne la consomme pas
        const string Prefabs = "Assets/Ranch/Prefabs/Exterieur/";

        const float LargeurParcelle = 40f, EcartParcelles = 44f;
        const float CoteHerbe = 6f, PasHerbe = 0.68f;

        static readonly (string nom, Color sol)[] Saisons =
        {
            ("Printemps", new Color(0.27f, 0.37f, 0.15f)), ("Ete", new Color(0.46f, 0.42f, 0.2f)),
            ("Automne", new Color(0.3f, 0.35f, 0.16f)), ("Hiver", new Color(0.8f, 0.83f, 0.86f)),
        };
        static readonly string[] Stades = { "Rase", "Moyenne", "Pleine" };
        static readonly string[] Arbres = { "Sapin_Dense_Grand", "Sapin_Ouvert_Grand", "Sapin_Dense_Petit", "Sapin_Ouvert_Petit" };
        static readonly float[] HauteursArbres = { 8.2f, 6.1f, 5.2f, 4.2f };
        static readonly string[] Pierres =
        {
            "Rocher_Rond", "Rocher_Pointu", "Rocher_Strates", "Rocher_GrosRond", "Rocher_Amas",
            "Rocher_GrandBanc", "Rocher_DesertPile", "Rocher_DesertPlateau", "Rocher_GrisDalles", "Rocher_GrisBloc",
        };

        static double prochainCoup;
        static int manquants;

        static ConstructeurVitrineExterieur() => EditorApplication.update += Surveiller;

        static void Surveiller()
        {
            if (EditorApplication.timeSinceStartup < prochainCoup) return;
            prochainCoup = EditorApplication.timeSinceStartup + 2.0;
            if ((!File.Exists(Demande) && !File.Exists(DemandeSols)) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            File.Delete(Demande);
            File.Delete(DemandeSols);
            Construire();
        }

        [OutilRanch("Ranch/Construire la vitrine de l'extérieur")]
        public static void Construire()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Vitrine de l'extérieur : à construire hors du mode Play.");
                return;
            }
            // La vitrine ouverte avec des changements pas enregistrés : refus (elle serait écrasée puis rechargée, changements perdus).
            var vitrineOuverte = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(CheminScene);
            if (vitrineOuverte.isLoaded && vitrineOuverte.isDirty)
            {
                string refus = $"{CheminScene} est ouverte avec des changements pas enregistrés : enregistre-les ou annule-les, puis relance. Rien n'a été fait.";
                Debug.LogWarning("Vitrine de l'extérieur : " + refus);
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("Vitrine de l'extérieur", refus, "OK");
                return;
            }
            manquants = 0;
            compte = 0;
            ImportAssetsExterieur.RefairePrefabs();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            // Unity refuse d'enregistrer sur une scène ouverte (et ne le dit pas) : on passe par une copie, et la vitrine ouverte est rechargée.
            string temporaire = CheminScene.Replace(".unity", "_Tmp.unity");
            bool enregistree;
            try
            {
                PoserLaVitrine(scene);
                enregistree = EditorSceneManager.SaveScene(scene, temporaire);
            }
            finally
            {
                // même en cas d'erreur, la scène ajoutée à côté est refermée (sinon elle reste ouverte, sans nom, avec la scène de Benjamin)
                if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
            }
            if (!enregistree)
            {
                Debug.LogError("Vitrine de l'extérieur : la scène n'a pas pu être enregistrée.");
                return;
            }
            bool ouverte = vitrineOuverte.isLoaded;
            File.Copy(temporaire, CheminScene, true);
            AssetDatabase.DeleteAsset(temporaire);
            AssetDatabase.ImportAsset(CheminScene, ImportAssetOptions.ForceUpdate);
            if (ouverte) EditorSceneManager.OpenScene(CheminScene);
            Debug.Log($"Vitrine de l'extérieur : {compte} objets posés, {manquants} prefab(s) manquant(s) -> {CheminScene}" + (ouverte ? " (rechargée)" : ""));
        }

        // Tout ce que la vitrine contient, posé dans la scène ajoutée.
        static void PoserLaVitrine(UnityEngine.SceneManagement.Scene scene)
        {
            var aleatoire = new System.Random(7);

            AssetDatabase.Refresh();   // les textures des sols viennent d'être copiées
            // Chaque sol sur ce qui lui correspond (2026-11-08) : de la terre entre les parcelles, de l'herbe sous l'herbe, de la neige en hiver...
            TerrainSol(scene, "Sol", new[] { "Terre" }, "VitrineSolFond", new Vector3(0f, -0.02f, 5f), new Vector2(240f, 200f), null, (x, z, p) => p[0] = 1f);
            HerbeSur(TerrainDesSols(scene, "Les quatre sols", NomsSols, "VitrineSols", CentreSols), scene, null);
            TerrainDesSols(scene, "Les sols de montagne", NomsSolsMontagne, "VitrineSolsMontagne", CentreSols + new Vector3(CoteSols + 4f, 0f, 0f));

            // la lumière et l'ambiance du jeu
            var soleil = new GameObject("Soleil").AddComponent<Light>();
            Deplacer(soleil.gameObject, scene);
            soleil.type = LightType.Directional;
            soleil.intensity = 1.2f;
            soleil.color = new Color(1f, 0.96f, 0.88f);
            soleil.shadows = LightShadows.Soft;
            soleil.transform.rotation = Quaternion.Euler(42f, -30f, 0f);   // dans le dos de qui entre dans la vitrine : à contre-jour, on ne voyait que le côté à l'ombre

            var lune = new GameObject("Lune").AddComponent<Light>();
            Deplacer(lune.gameObject, scene);
            lune.type = LightType.Directional;
            lune.color = new Color(0.6f, 0.7f, 1f);
            lune.intensity = 0.25f;
            lune.shadows = LightShadows.None;
            lune.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            lune.enabled = false;

            var ambiance = new GameObject("Ambiance du jeu");
            Deplacer(ambiance, scene);
            var volume = ambiance.AddComponent<UnityEngine.Rendering.Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>("Assets/Ranch/Genere/Ambiance.asset");
            EditorSceneManager.SetActiveScene(scene);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.42f, 0.4f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.18f, 0.15f);

            // une parcelle par saison, côte à côte
            for (int s = 0; s < Saisons.Length; s++)
            {
                float x = (s - 1.5f) * EcartParcelles;
                var parcelle = Groupe(Saisons[s].nom, scene, new Vector3(x, 0f, 0f));
                // Le sol de la parcelle est figé sur sa saison (Ranch/Terrain, _SaisonFixe) : herbe, de la roche qui perce autour des deux pierres et des
                // éboulis au pied ; en hiver, c'est le shader qui pose la neige dessus.
                var fixe = Vector4.zero;
                fixe[s] = 1f;
                var solParcelle = TerrainSol(scene, "Sol", new[] { "Herbe", "Roche", "Eboulis" }, $"VitrineSol{Saisons[s].nom}", new Vector3(x, 0f, 0f), Vector2.one * LargeurParcelle, parcelle,
                    (px, pz, p) => AutourDesPierres(px, pz, p, new Vector2(-13f, -2f), new Vector2(13f, -2f)), MateriauSols(Saisons[s].nom, fixe));
                // tout le sol d'herbe couvert de l'herbe de la saison (HerbeDessinee, avec ses LOD ; en Play seulement)
                HerbeSur(solParcelle, scene, parcelle, Saisons[s].nom, fixe);
                for (int a = 0; a < Arbres.Length; a++)
                    Poser($"Arbres/{Arbres[a]}_{Saisons[s].nom}", parcelle, new Vector3((a - 1.5f) * 8f, 0f, 9f), aleatoire);
                Poser("Pierres/Rocher_Rond", parcelle, new Vector3(-13f, 0f, -2f), aleatoire);
                Poser("Pierres/Rocher_GrisBloc", parcelle, new Vector3(13f, 0f, -2f), aleatoire);
            }

            // la parcelle qui suit la saison, devant les autres : les mêmes assets, sans suffixe de saison (touche B en Play)
            Deplacer(new GameObject("Saison", typeof(Saison)), scene);
            Deplacer(new GameObject("Vent", typeof(Vent)), scene);
            var suivie = Groupe("Suit la saison", scene, new Vector3(0f, 0f, -46f));
            // son sol suit la saison du script Saison : herbe, une piste (Chemin) qui la traverse, roche et éboulis autour des pierres
            var solSuivi = TerrainSol(scene, "Sol", new[] { "Herbe", "Roche", "Eboulis", "Chemin" }, "VitrineSolSuivi", new Vector3(0f, 0f, -46f), Vector2.one * LargeurParcelle, suivie,
                (px, pz, p) =>
                {
                    AutourDesPierres(px, pz, p, new Vector2(-14f, -2f), new Vector2(14f, -2f));
                    float piste = (1f - Mathf.SmoothStep(0f, 1f, (Mathf.Abs(pz - 3f + (Mathf.PerlinNoise(px * 0.1f, 3f) - 0.5f) * 3f) - 1.4f) / 0.8f)) * p[0];
                    p[3] = piste;
                    p[0] -= piste;
                });
            HerbeSur(solSuivi, scene, suivie);
            var feuilles = ImportAssetsExterieur.PrefabFeuilles();
            for (int a = 0; a < Arbres.Length; a++)
            {
                var arbre = Poser($"Arbres/{Arbres[a]}", suivie, new Vector3((a - 1.5f) * 8f, 0f, 9f), aleatoire);
                if (!arbre || !feuilles) continue;
                var f = (GameObject)PrefabUtility.InstantiatePrefab(feuilles, arbre.transform);
                f.transform.localScale = Vector3.one * (HauteursArbres[a] / 8f);
            }
            Poser("Pierres/Rocher_Amas", suivie, new Vector3(-14f, 0f, -2f), aleatoire);
            Poser("Pierres/Rocher_GrosRond", suivie, new Vector3(14f, 0f, -2f), aleatoire);

            // une lampe sur la parcelle d'été, pour voir l'herbe et les arbres près d'une lumière, la nuit
            var lampe = new GameObject("Lampe").AddComponent<Light>();
            Deplacer(lampe.gameObject, scene);
            lampe.type = LightType.Point;
            lampe.color = new Color(1f, 0.74f, 0.45f);
            lampe.intensity = 3f;
            lampe.range = 12f;
            lampe.transform.position = new Vector3(-EcartParcelles * 0.5f, 2.5f, -11f);

            // le désert : toutes les pierres, puis les cactus
            var desert = Groupe("Désert", scene, new Vector3(0f, 0f, 62f));
            // du sable, des éboulis sous la rangée de pierres, une piste (le chemin) qui traverse entre les cactus
            TerrainSol(scene, "Sol", new[] { "Sable", "Eboulis", "Chemin" }, "VitrineSolDesert", new Vector3(0f, 0f, 62f), new Vector2(170f, 60f), desert,
                (px, pz, p) =>
                {
                    float bruit = (Mathf.PerlinNoise(px * 0.12f + 2f, pz * 0.12f + 7f) - 0.5f) * 4f;
                    float eboulis = 1f - Mathf.SmoothStep(0f, 1f, (Mathf.Abs(pz + 14f + bruit) - 3.5f) / 1.5f);
                    float piste = 1f - Mathf.SmoothStep(0f, 1f, (Mathf.Abs(pz - 2f + bruit * 0.3f) - 1.6f) / 0.8f);
                    p[1] = eboulis;
                    p[2] = piste * (1f - eboulis);
                    p[0] = 1f - p[1] - p[2];
                });
            for (int i = 0; i < Pierres.Length; i++)
                Poser($"Pierres/{Pierres[i]}", desert, new Vector3((i - 4.5f) * 11f, 0f, -14f), aleatoire);
            for (int i = 0; i < 3; i++)
                Poser("Cactus/Cactus_Saguaro", desert, new Vector3((i - 1f) * 6f, 0f, -4f), aleatoire);
            for (int i = 0; i < 12; i++)
                Poser("Cactus/Cactus_Saguaro", desert, new Vector3((i - 5.5f) * 12f, 0f, 8f + 7f * (i % 3)), aleatoire);

            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            Deplacer(camera.gameObject, scene);
            camera.transform.SetPositionAndRotation(new Vector3(0f, 1.7f, CentreSols.z - CoteSols / 2f + 3f), Quaternion.LookRotation(new Vector3(0f, -0.08f, 1f)));   // sur le terrain des sols
            camera.nearClipPlane = 0.05f;                // comme le joueur : à 0,3 m, l'herbe et les branches proches étaient coupées
            camera.farClipPlane = 800f;
            camera.fieldOfView = 70f;                    // comme le joueur
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var vol = camera.gameObject.AddComponent<CameraVitrine>();
            var so = new SerializedObject(vol);
            so.FindProperty("soleil").objectReferenceValue = soleil;
            so.FindProperty("lune").objectReferenceValue = lune;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static int compte;

        // Un vrai terrain d'Unity avec les 4 sols en bandes (herbe, terre, chemin, sable) : leurs frontières se mélangent par la hauteur (les pierres de l'un dépassent de
        // l'autre), réglage du shader de terrain d'Unity, limité à 4 couches : la carte, qui en a 9, aura besoin d'un shader à elle.
        const float CoteSols = 60f;
        static readonly Vector3 CentreSols = new Vector3(0f, 0f, -110f);
        static readonly string[] NomsSols = { "Herbe", "Terre", "Chemin", "Sable" };
        // Le deuxième terrain, à droite du premier (2026-11-08) : les sols de montagne, dans l'ordre où on les croise en montant. Pas d'asphalte :
        // les routes ont celui du pack de routes, la couche Asphalte du terrain ne se voit presque pas.
        static readonly string[] NomsSolsMontagne = { "Eboulis", "Roche", "Neige" };

        // Des bandes aux bords irréguliers, de gauche à droite.
        static Terrain TerrainDesSols(UnityEngine.SceneManagement.Scene scene, string nomObjet, string[] noms, string nomDonnees, Vector3 centre) =>
            TerrainSol(scene, nomObjet, noms, nomDonnees, centre, Vector2.one * CoteSols, null, (x, z, p) =>
            {
                x += CoteSols / 2f;
                z += CoteSols / 2f;
                float place = (x + (Mathf.PerlinNoise(x * 0.09f + 3f, z * 0.09f + 8f) - 0.5f) * 9f) / CoteSols * noms.Length - 0.5f;
                int a = Mathf.Clamp(Mathf.FloorToInt(place), 0, noms.Length - 1), b = Mathf.Min(a + 1, noms.Length - 1);
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((place - a - 0.32f) / 0.36f));
                p[a] += 1f - t;
                p[b] += t;
            });

        // Couches dans l'ordre (sol, roche, éboulis) : la roche qui perce autour des pierres a et b, des éboulis au pied, le sol ailleurs.
        static void AutourDesPierres(float x, float z, float[] p, Vector2 a, Vector2 b)
        {
            float d = Mathf.Min(Vector2.Distance(new Vector2(x, z), a), Vector2.Distance(new Vector2(x, z), b));
            d += (Mathf.PerlinNoise(x * 0.25f + 4f, z * 0.25f + 9f) - 0.5f) * 2.5f;
            float roche = 1f - Mathf.SmoothStep(0f, 1f, (d - 3f) / 1.2f), eboulis = 1f - Mathf.SmoothStep(0f, 1f, (d - 5.5f) / 1.5f);
            p[1] = roche;
            p[2] = eboulis - roche;
            p[0] = 1f - eboulis;
        }

        // Le matériau des sols de la vitrine : Ranch/Terrain (les saisons du sol, Docs/Exterieur.md). M_SolVitrine suit le script Saison (touche B) et porte
        // les réglages ; M_SolVitrine_<Saison> (les parcelles figées) en sont des copies refaites à chaque construction : on règle seulement M_SolVitrine.
        static Material MateriauSols(string saison = null, Vector4 fixe = default)
        {
            const string dossier = "Assets/Ranch/Genere/Materiaux/Exterieur/", textures = "Assets/Ranch/Genere/Textures/Exterieur/";
            var shader = Shader.Find("Ranch/Terrain");
            if (!shader) Debug.LogError("Vitrine de l'extérieur : shader Ranch/Terrain introuvable (Assets/Ranch/Shaders/Terrain).");
            string chemin = $"{dossier}M_SolVitrine.mat";
            var modele = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (!modele)
            {
                modele = new Material(shader);
                AssetDatabase.CreateAsset(modele, chemin);
            }
            if (shader && modele.shader != shader) modele.shader = shader;   // les réglages communs (hauteur) sont gardés
            modele.SetFloat("_EnableHeightBlend", 1f);
            if (modele.GetFloat("_HeightTransition") <= 0f) modele.SetFloat("_HeightTransition", 0.08f);
            modele.EnableKeyword("_TERRAIN_BLEND_HEIGHT");
            modele.EnableKeyword("_MASKMAP");
            modele.EnableKeyword("_NORMALMAP");
            if (!modele.GetTexture("_NeigeSol")) modele.SetTexture("_NeigeSol", AssetDatabase.LoadAssetAtPath<Texture2D>($"{textures}SolNeige.png"));
            if (!modele.GetTexture("_NeigeSolRelief")) modele.SetTexture("_NeigeSolRelief", AssetDatabase.LoadAssetAtPath<Texture2D>($"{textures}SolNeigeRelief.png"));
            modele.SetVector("_SaisonFixe", Vector4.zero);
            ConstructeurScene.MettreAJourTeinteEte(modele);   // l'été doré au lieu d'orange (2026-11-08)
            EditorUtility.SetDirty(modele);
            if (saison == null) return modele;

            string cheminFige = $"{dossier}M_SolVitrine_{saison}.mat";
            var fige = AssetDatabase.LoadAssetAtPath<Material>(cheminFige);
            if (!fige)
            {
                fige = new Material(modele);
                AssetDatabase.CreateAsset(fige, cheminFige);
            }
            fige.shader = modele.shader;
            fige.CopyPropertiesFromMaterial(modele);
            fige.SetVector("_SaisonFixe", fixe);
            EditorUtility.SetDirty(fige);
            return fige;
        }

        // Un terrain d'Unity plat, centré sur « centre », peint par « peindre » (x, z depuis le centre ; poids des couches dans l'ordre de « noms », de somme 1).
        // Les couches (Sol_<nom>.terrainlayer) sont partagées, le matériau aussi (M_SolVitrine par défaut) ; chaque terrain a ses données (<nomDonnees>.asset).
        static Terrain TerrainSol(UnityEngine.SceneManagement.Scene scene, string nomObjet, string[] noms, string nomDonnees, Vector3 centre, Vector2 taille,
            Transform parent, System.Action<float, float, float[]> peindre, Material materiau = null)
        {
            const string textures = "Assets/Ranch/Genere/Textures/Exterieur/", dossier = "Assets/Ranch/Genere/Materiaux/Exterieur/";
            var couches = new TerrainLayer[noms.Length];
            for (int i = 0; i < couches.Length; i++)
            {
                string chemin = $"{dossier}Sol_{noms[i]}.terrainlayer";
                var c = AssetDatabase.LoadAssetAtPath<TerrainLayer>(chemin);
                bool neuve = !c;
                if (neuve) c = new TerrainLayer();
                c.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{textures}Sol{noms[i]}.png");
                c.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{textures}Sol{noms[i]}Relief.png");
                c.maskMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{textures}Sol{noms[i]}Masque.png");
                if (!c.diffuseTexture || !c.normalMapTexture || !c.maskMapTexture) Debug.LogError($"Vitrine de l'extérieur : textures du sol {noms[i]} manquantes.");
                c.tileSize = new Vector2(6f, 6f);
                c.maskMapRemapMin = Vector4.zero;
                c.maskMapRemapMax = new Vector4(0f, 1f, 1f, 0f);   // ni métal ni brillance : seulement la hauteur
                c.normalScale = 1f;
                if (neuve) AssetDatabase.CreateAsset(c, chemin);
                else EditorUtility.SetDirty(c);
                couches[i] = c;
            }

            if (!materiau) materiau = MateriauSols();

            string cheminDonnees = $"{dossier}{nomDonnees}.asset";
            var donnees = AssetDatabase.LoadAssetAtPath<TerrainData>(cheminDonnees);
            if (!donnees)
            {
                donnees = new TerrainData { heightmapResolution = 33 };
                AssetDatabase.CreateAsset(donnees, cheminDonnees);
            }
            donnees.size = new Vector3(taille.x, 1f, taille.y);
            donnees.terrainLayers = couches;
            const int n = 512;
            donnees.alphamapResolution = n;
            var poids = new float[n, n, couches.Length];
            var p = new float[couches.Length];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    System.Array.Clear(p, 0, p.Length);
                    peindre(((i + 0.5f) / n - 0.5f) * taille.x, ((j + 0.5f) / n - 0.5f) * taille.y, p);
                    for (int k = 0; k < p.Length; k++) poids[j, i, k] = Mathf.Max(0f, p[k]);
                }
            donnees.SetAlphamaps(0, 0, poids);
            EditorUtility.SetDirty(donnees);

            var objet = Terrain.CreateTerrainGameObject(donnees);
            objet.name = nomObjet;
            Deplacer(objet, scene);
            objet.transform.position = centre + new Vector3(-taille.x / 2f, 0.02f, -taille.y / 2f);
            if (parent) objet.transform.SetParent(parent, true);
            var terrain = objet.GetComponent<Terrain>();
            terrain.materialTemplate = materiau;
            terrain.basemapDistance = 500f;
            return terrain;
        }

        // L'herbe 3D sur le sol d'herbe d'un terrain (couche Sol_Herbe) : une instance du prefab HerbeDessinee qui vise ce terrain. Avec une saison,
        // un matériau figé (M_Herbe_Saisons_<Saison> : copie de celui du prefab, refaite à chaque construction ; on règle celui du prefab).
        static void HerbeSur(Terrain terrain, UnityEngine.SceneManagement.Scene scene, Transform parent, string saison = null, Vector4 fixe = default)
        {
            var modele = AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}Herbe/HerbeDessinee.prefab");
            if (!modele || !terrain)
            {
                Debug.LogWarning("Vitrine de l'extérieur : prefab absent Herbe/HerbeDessinee");
                manquants++;
                return;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(modele, scene);
            go.name = "Herbe";
            if (parent) go.transform.SetParent(parent, true);
            var so = new SerializedObject(go.GetComponent<HerbeDessinee>());
            so.FindProperty("terrainVise").objectReferenceValue = terrain;
            so.FindProperty("coucheHerbe").stringValue = "Sol_Herbe";
            var proprieteMateriau = so.FindProperty("materiau");
            var source = proprieteMateriau.objectReferenceValue as Material;
            if (saison != null && source)
            {
                string chemin = $"Assets/Ranch/Genere/Materiaux/Exterieur/M_Herbe_Saisons_{saison}.mat";
                var fige = AssetDatabase.LoadAssetAtPath<Material>(chemin);
                if (!fige)
                {
                    fige = new Material(source);
                    AssetDatabase.CreateAsset(fige, chemin);
                }
                fige.shader = source.shader;
                fige.CopyPropertiesFromMaterial(source);
                fige.SetVector("_SaisonFixe", fixe);
                EditorUtility.SetDirty(fige);
                proprieteMateriau.objectReferenceValue = fige;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            compte++;
        }

        // Un carré d'herbe en quinconce : comme le carré d'essai de Blender, les plaques se touchent toutes.
        static void Prairie(string prefab, Transform parent, Vector3 centre, System.Random aleatoire)
        {
            var groupe = new GameObject(Path.GetFileName(prefab)).transform;
            groupe.SetParent(parent, false);
            groupe.localPosition = centre;
            int rangs = Mathf.RoundToInt(CoteHerbe / (PasHerbe * 0.866f)), colonnes = Mathf.RoundToInt(CoteHerbe / PasHerbe);
            for (int j = 0; j < rangs; j++)
                for (int i = 0; i < colonnes; i++)
                {
                    float x = (i + (j % 2 == 0 ? 0f : 0.5f) + Hasard(aleatoire, -0.12f, 0.12f)) * PasHerbe - CoteHerbe / 2f;
                    float z = (j + Hasard(aleatoire, -0.12f, 0.12f)) * PasHerbe * 0.866f - CoteHerbe / 2f;
                    Poser(prefab, groupe, new Vector3(x, 0f, z), aleatoire, Hasard(aleatoire, 0.95f, 1.2f));
                }
        }

        static float Hasard(System.Random aleatoire, float mini, float maxi) => mini + (float)aleatoire.NextDouble() * (maxi - mini);

        static GameObject Poser(string prefab, Transform parent, Vector3 position, System.Random aleatoire, float echelle = 1f)
        {
            var modele = AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}{prefab}.prefab");
            if (!modele)
            {
                Debug.LogWarning($"Vitrine de l'extérieur : prefab absent {prefab}");
                manquants++;
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(modele, parent);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, Hasard(aleatoire, 0f, 360f), 0f);
            go.transform.localScale = Vector3.one * echelle;
            compte++;
            return go;
        }

        static Transform Groupe(string nom, UnityEngine.SceneManagement.Scene scene, Vector3 position)
        {
            var g = new GameObject(nom);
            Deplacer(g, scene);
            g.transform.position = position;
            return g.transform;
        }

        static Renderer Sol(string nom, UnityEngine.SceneManagement.Scene scene, Vector3 position, Vector3 taille, Color couleur, Transform parent = null)
        {
            var sol = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sol.name = nom;
            Deplacer(sol, scene);
            sol.transform.position = position;
            sol.transform.localScale = new Vector3(taille.x / 10f, 1f, taille.z / 10f);
            if (parent) sol.transform.SetParent(parent, true);
            var rendu = sol.GetComponent<Renderer>();
            rendu.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Sol vitrine", color = couleur };
            return rendu;
        }

        static void Deplacer(GameObject go, UnityEngine.SceneManagement.Scene scene) =>
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
    }
}
