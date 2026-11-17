using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le sol des saisons et l'herbe 3D sur la carte principale (2026-11-08, Benjamin, après la vitrine : « sol des saisons + herbe 3D »).
    // - Le sol : le matériau du terrain passe sur Ranch/Terrain (MateriauRelief) et les couches dessinées retrouvent leur masque (CouchesRelief),
    //   réimporté en 1024 px : l'herbe du sol suit la saison, la neige se pose en hiver (Docs/Exterieur.md « Sol des saisons »).
    // - L'herbe : la carte d'herbe (couches de détails du terrain, que HerbeDessinee dessine) avait été semée à la construction, sur l'ancienne
    //   zone jouable : le haut plateau de l'ouest n'en avait presque pas, et les flancs refaits ne correspondaient plus. SemerHerbeCarte la resème
    //   sur toute la zone jouable finale (et LargeurPenteBord m au-delà), avec les règles de la construction (TouffesNaturelles), sauf : routes et
    //   chemins, étangs, fleuve, désert (Sable, RocheRouge), roche (moins d'herbe), pentes trop fortes ; puis l'enlève sous ce qui est posé au sol
    //   (DegagerHerbe : bâtiments, clôtures, routes du pack). Le broutage et la repousse repartent de zéro (c'est la donnée de HerbeTerrain).
    // Appelé à la fin de « Refaire les montagnes » et de « Tout refaire » ; menu pour l'appliquer seul.
    public static partial class ConstructeurScene
    {
        const float MargeVoieHerbe = 2.5f;   // pas d'herbe à moins de ça du bord d'un chemin (m)
        const float MargeRouteHerbe = 1f;    // ni à moins de ça d'un maillage de route posé (chaussée, trottoir, carrefour)

        [OutilRanch("Ranch/Carte/Sol des saisons et herbe 3D")]
        static void MenuSolSaisonsHerbe()
        {
            foreach (var nom in SolsDessines)
                AssetDatabase.ImportAsset($"{DossierSolsDessines}Sol{nom}Masque.png", ImportAssetOptions.ForceUpdate);
            CouchesRelief();
            var materiau = MateriauRelief();
            AssetDatabase.SaveAssets();
            Debug.Log($"Ranch : sol des saisons : matériau du terrain sur {(materiau ? materiau.shader.name : "?")}, masques des sols remis (1024 px).");
            CarteFeuillesAutomne();
            SemerHerbeCarte();
        }

        // La carte des feuilles mortes (2026-11-08, Benjamin : « des feuilles d'automne par terre aux alentours des arbres ») : une image du terrain
        // (ResolutionCarteFeuilles px de côté) avec une tache autour de chaque arbre actif de la scène (rayon RayonFeuilles m x son échelle, plus dense
        // au pied) ; le shader du sol (SolSaisons.hlsl) y pose le tapis de feuilles en automne. Écrite dans Genere/Carte/FeuillesAutomne.png et
        // posée sur le matériau du terrain avec la texture des feuilles. Refaite par le menu du sol des saisons et à la fin des passes.
        const int ResolutionCarteFeuilles = 1024;
        const float RayonFeuilles = 6f;
        const string CheminCarteFeuilles = "Assets/Ranch/Genere/Carte/FeuillesAutomne.png";

        internal static string CarteFeuillesAutomne()
        {
            var terrain = TerrainJeu.Principal;
            if (!terrain || !terrain.materialTemplate) return "Pas de terrain « Relief » avec son matériau.";
            Vector3 origine = terrain.transform.position, taille = terrain.terrainData.size;
            int n = ResolutionCarteFeuilles;
            float cote = taille.x / n;
            var carte = new float[n, n];
            int arbres = 0;
            void Tache(Vector3 pied, float echelle)
            {
                arbres++;
                float rayon = RayonFeuilles * Mathf.Max(0.5f, echelle);
                int ci = Mathf.FloorToInt((pied.x - origine.x) / cote), cj = Mathf.FloorToInt((pied.z - origine.z) / cote), r = Mathf.CeilToInt(rayon / cote);
                for (int j = Mathf.Max(0, cj - r); j <= Mathf.Min(n - 1, cj + r); j++)
                    for (int i = Mathf.Max(0, ci - r); i <= Mathf.Min(n - 1, ci + r); i++)
                    {
                        float d = new Vector2((i + 0.5f) * cote + origine.x - pied.x, (j + 0.5f) * cote + origine.z - pied.z).magnitude / rayon;
                        if (d >= 1f) continue;
                        carte[j, i] = Mathf.Min(1f, carte[j, i] + (1f - d) * (1f - d));
                    }
            }
            foreach (var racine in terrain.gameObject.scene.GetRootGameObjects())
                foreach (var t in racine.GetComponentsInChildren<Transform>(false))
                    if (EstUnArbre(t.gameObject)) Tache(t.position, t.lossyScale.y);
            // les arbres du terrain (sapins passés en arbres du terrain, 2026-11-10 : SapinsEnArbresTerrain), sur tous les terrains de la scène
            foreach (var autre in Terrain.activeTerrains)
            {
                if (!autre || autre.gameObject.scene != terrain.gameObject.scene || !autre.terrainData) continue;
                Vector3 o = autre.transform.position, s = autre.terrainData.size;
                foreach (var a in autre.terrainData.treeInstances)
                    Tache(o + Vector3.Scale(a.position, s), a.heightScale);
            }
            var image = new Texture2D(n, n, TextureFormat.RGB24, false, true);
            var pixels = new Color32[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    byte v = (byte)Mathf.RoundToInt(carte[j, i] * 255f);
                    pixels[j * n + i] = new Color32(v, v, v, 255);
                }
            image.SetPixels32(pixels);
            System.IO.File.WriteAllBytes(CheminCarteFeuilles, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            AssetDatabase.ImportAsset(CheminCarteFeuilles, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(CheminCarteFeuilles) is TextureImporter importeur)
            {
                importeur.sRGBTexture = false;
                importeur.wrapMode = TextureWrapMode.Clamp;
                importeur.mipmapEnabled = false;
                importeur.maxTextureSize = ResolutionCarteFeuilles;
                importeur.textureCompression = TextureImporterCompression.Uncompressed;
                importeur.SaveAndReimport();
            }
            var materiau = terrain.materialTemplate;
            if (materiau.HasProperty("_FeuillesCarte"))
            {
                materiau.SetTexture("_FeuillesCarte", AssetDatabase.LoadAssetAtPath<Texture2D>(CheminCarteFeuilles));
                if (!materiau.GetTexture("_FeuillesSol")) materiau.SetTexture("_FeuillesSol", AssetDatabase.LoadAssetAtPath<Texture2D>($"{DossierSolsDessines}SolFeuilles.png"));
                materiau.SetVector("_FeuillesZone", new Vector4(origine.x, origine.z, 1f / taille.x, 1f / taille.z));
                // l'automne vert au lieu de doré-brun (2026-11-08), si le matériau a encore l'ancienne valeur
                if (Vector4.Distance(materiau.GetVector("_TeinteSecheAutomne"), new Vector4(1f, 0.85f, 0.8f, 0f)) < 0.001f)
                    materiau.SetVector("_TeinteSecheAutomne", new Vector4(0.5f, 0.95f, 0.7f, 0f));
                EditorUtility.SetDirty(materiau);
            }
            string bilan = $"feuilles d'automne : carte faite autour de {arbres} arbres ({n} x {n} px) et posée sur le matériau du terrain.";
            Debug.Log("Ranch : " + bilan);
            return bilan;
        }

        // Les retouches d'herbe à la main (2026-11-09, Benjamin : « je peux peindre moi-même ? ») : comme pour le relief (RetouchesTerrain.cs), chaque
        // semis garde ce qu'il a calculé (Sauvegardes/Herbe-sans-retouches.bin, un octet par case et par sorte d'herbe) ; au semis suivant, ce qui en
        // diffère, c'est la peinture de Benjamin, remise par-dessus le nouveau semis. « Carte : oublier mes retouches d'herbe » efface la référence.
        const string FichierHerbeSansRetouches = "Herbe-sans-retouches.bin";

        static int[][,] LireRetouchesHerbe(TerrainData donnees, int n, int nombre, out int cases)
        {
            cases = 0;
            string chemin = CheminSauvegardeSud(FichierHerbeSansRetouches);
            if (!System.IO.File.Exists(chemin) || new System.IO.FileInfo(chemin).Length != (long)nombre * n * n) return null;
            var octets = System.IO.File.ReadAllBytes(chemin);
            var retouches = new int[nombre][,];
            var touchees = new bool[n, n];
            for (int l = 0; l < nombre; l++)
            {
                retouches[l] = new int[n, n];
                var actuel = donnees.GetDetailLayer(0, 0, n, n, l);
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                    {
                        int d = actuel[j, i] - octets[(l * n + j) * n + i];
                        if (d == 0) continue;
                        retouches[l][j, i] = d;
                        touchees[j, i] = true;
                    }
            }
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                    if (touchees[j, i]) cases++;
            return cases > 0 ? retouches : null;
        }

        static void EcrireReferenceHerbe(TerrainData donnees, int n, int nombre)
        {
            var octets = new byte[nombre * n * n];
            for (int l = 0; l < nombre; l++)
            {
                var couche = donnees.GetDetailLayer(0, 0, n, n, l);
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++) octets[(l * n + j) * n + i] = (byte)Mathf.Clamp(couche[j, i], 0, 255);
            }
            System.IO.File.WriteAllBytes(CheminSauvegardeSud(FichierHerbeSansRetouches), octets);
        }

        // Relevées au tout début d'une passe de la carte (avant routes, désert…, qui touchent aussi l'herbe), remises par SemerHerbeCarte à la fin.
        static int[][,] retouchesHerbeGardees;
        static int casesHerbeGardees;

        internal static void GarderRetouchesHerbe()
        {
            var terrain = TerrainJeu.Principal;
            retouchesHerbeGardees = null;
            if (!terrain || terrain.terrainData.detailWidth == 0) return;
            var donnees = terrain.terrainData;
            retouchesHerbeGardees = LireRetouchesHerbe(donnees, donnees.detailWidth, donnees.detailPrototypes.Length, out casesHerbeGardees);
            if (retouchesHerbeGardees != null) Debug.Log($"Ranch : retouches d'herbe à la main gardées ({casesHerbeGardees} cases).");
        }

        // À la fin d'une chaîne de passes, réussie ou non (2026-11-17, relecture) : si elle s'est arrêtée avant SemerHerbeCarte, les retouches
        // relevées restaient en mémoire, et le semis suivant (lancé seul, bien plus tard) les aurait remises à la place de celles du moment.
        internal static void OublierRetouchesHerbeGardees()
        {
            retouchesHerbeGardees = null;
            casesHerbeGardees = 0;
        }

        [OutilRanch("Ranch/Carte/Oublier mes retouches d'herbe")]
        static void OublierRetouchesHerbe()
        {
            string chemin = CheminSauvegardeSud(FichierHerbeSansRetouches);
            if (System.IO.File.Exists(chemin)) System.IO.File.Delete(chemin);
            Debug.Log("Ranch : retouches d'herbe oubliées : le prochain semis ne les remettra pas (l'herbe actuelle ne change pas d'ici là).");
        }

        internal static string SemerHerbeCarte()
        {
            var terrain = TerrainJeu.Principal;
            if (!terrain) return "Pas de terrain « Relief » : ouvre la carte principale.";
            var donnees = terrain.terrainData;
            int nombre = donnees.detailPrototypes.Length;
            if (nombre != 4 || donnees.detailWidth == 0)
            {
                Debug.LogWarning($"Ranch : herbe non semée : le terrain a {nombre} sortes d'herbe (4 attendues) et une carte d'herbe de {donnees.detailWidth} cases.");
                return "Herbe non semée.";
            }
            int n = donnees.detailWidth;
            Vector3 origine = terrain.transform.position, taille = donnees.size;
            float cote = taille.x / n, surfaceCase = cote * (taille.z / n);
            // Les retouches à la main (peinte avec « Paint Details ») : ce qui diffère du dernier semis calculé, remis par-dessus le nouveau.
            // (relevées au début de la passe si elle les a gardées : ses étapes d'avant ont pu effacer de l'herbe peinte)
            int casesRetouchees = casesHerbeGardees;
            var retouches = retouchesHerbeGardees ?? LireRetouchesHerbe(donnees, n, nombre, out casesRetouchees);
            OublierRetouchesHerbeGardees();

            // Ce qui interdit l'herbe, marqué d'un coup sur la grille : chemins, routes, étangs, fleuve.
            var interdit = new bool[n, n];
            void Tampon(Vector2 plan, float rayon)
            {
                Vector2 s = PlanVersScene(plan);
                int ci = Mathf.FloorToInt((s.x - origine.x) / cote), cj = Mathf.FloorToInt((s.y - origine.z) / cote), r = Mathf.CeilToInt(rayon / cote);
                for (int j = Mathf.Max(0, cj - r); j <= Mathf.Min(n - 1, cj + r); j++)
                    for (int i = Mathf.Max(0, ci - r); i <= Mathf.Min(n - 1, ci + r); i++)
                    {
                        float dx = (i + 0.5f) * cote + origine.x - s.x, dz = (j + 0.5f) * cote + origine.z - s.y;
                        if (dx * dx + dz * dz <= rayon * rayon) interdit[j, i] = true;
                    }
            }
            void Axe(List<Vector2> axe, float rayon)
            {
                for (int k = 0; k < axe.Count; k++)
                {
                    Tampon(axe[k], rayon);
                    if (k + 1 < axe.Count)
                    {
                        float d = Vector2.Distance(axe[k], axe[k + 1]);
                        for (float t = cote; t < d; t += cote) Tampon(Vector2.Lerp(axe[k], axe[k + 1], t / d), rayon);
                    }
                }
            }
            foreach (var trace in RoutesCarte) Axe(AxeRouteKit(trace), DemiLargeurRoute + 1.5f);
            foreach (var groupe in new[] { PistesCarte, CheminsOuest, PistesDesert })
                foreach (var trace in groupe) Axe(AxeVoieSud(trace), DemiLargeurPiste + MargeVoieHerbe);
            Axe(AxeVoieSud(RouteSudNoeuds), DemiLargeurRouteSud + 1.5f);
            Axe(new List<Vector2>(FleuveCarte), DemiLargeurFleuve + 2.5f);
            foreach (var e in EtangsOuest)
                for (float tour = 0f; tour < 1f; tour += 0.02f)
                    for (float part = 0f; part <= 1.25f; part += 0.1f)
                        Tampon(new Vector2(e.x + Mathf.Cos(tour * 2f * Mathf.PI) * e.rx * part, e.y + Mathf.Sin(tour * 2f * Mathf.PI) * e.ry * part), cote);

            // Les couches de sol, pour le désert et la roche.
            var couchesSol = donnees.terrainLayers;
            int sable = -1, rouge = -1, roche = -1;
            for (int l = 0; l < couchesSol.Length; l++)
            {
                if (!couchesSol[l]) continue;
                if (couchesSol[l].name == "Sable") sable = l;
                else if (couchesSol[l].name == "RocheRouge") rouge = l;
                else if (couchesSol[l].name == "Roche") roche = l;
            }
            int a = donnees.alphamapResolution;
            var sol = donnees.GetAlphamaps(0, 0, a, a);

            var couches = new int[nombre][,];
            for (int l = 0; l < nombre; l++) couches[l] = new int[n, n];
            int cases = 0, seches = 0;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    if (interdit[j, i]) continue;
                    float u = (i + 0.5f) / n, v = (j + 0.5f) / n;
                    float x = origine.x + u * taille.x, z = origine.z + v * taille.z;
                    if (HorsZoneFinale(x, z) > LargeurPenteBord) continue;
                    int ai = Mathf.Clamp(Mathf.FloorToInt(u * a), 0, a - 1), aj = Mathf.Clamp(Mathf.FloorToInt(v * a), 0, a - 1);
                    float desert = (sable >= 0 ? sol[aj, ai, sable] : 0f) + (rouge >= 0 ? sol[aj, ai, rouge] : 0f);
                    if (desert > 0.4f) { seches++; continue; }
                    float pierre = roche >= 0 ? Mathf.Clamp01((sol[aj, ai, roche] - 0.2f) / 0.6f) : 0f;
                    var touffes = TouffesNaturelles(x, z, donnees.GetSteepness(u, v), surfaceCase, i, j, pierre);
                    bool une = false;
                    for (int l = 0; l < nombre; l++) { couches[l][j, i] = touffes[l]; une |= touffes[l] > 0; }
                    if (une) cases++;
                }
            for (int l = 0; l < nombre; l++) donnees.SetDetailLayer(0, 0, l, couches[l]);
            // Puis rien sous ce qui est posé au sol (le paysage et les peuplements ne comptent pas : l'herbe pousse sous les arbres).
            DegagerHerbe(terrain, GameObject.Find("Paysage")?.transform, GameObject.Find("Peuplement")?.transform);
            // Et sous les routes, exactement là où le pack les a posées (ses surfaces, gardées à la pose ; 2026-11-08 : la courbe d'une route s'écarte
            // de celle du pack près des carrefours, d'où de l'herbe sur la chaussée), à MargeRouteHerbe m autour.
            var surfacesRoutes = LireSurfacesKit();
            if (surfacesRoutes != null) EffacerHerbeKit(terrain, surfacesRoutes, MargeRouteHerbe);
            else Debug.LogWarning("Ranch : les surfaces des routes ne sont pas encore enregistrées : refais les tuiles du pack (« Routes : refaire toutes les tuiles du pack » ou « Refaire les montagnes »), puis ressème l'herbe.");
            // Le semis calculé devient la référence ; les retouches à la main sont remises par-dessus (puis rien sur les routes).
            EcrireReferenceHerbe(donnees, n, nombre);
            if (retouches != null)
            {
                for (int l = 0; l < nombre; l++)
                {
                    var couche = donnees.GetDetailLayer(0, 0, n, n, l);
                    for (int j = 0; j < n; j++)
                        for (int i = 0; i < n; i++)
                            if (retouches[l][j, i] != 0) couche[j, i] = Mathf.Clamp(couche[j, i] + retouches[l][j, i], 0, 255);
                    donnees.SetDetailLayer(0, 0, l, couche);
                }
                if (surfacesRoutes != null) EffacerHerbeKit(terrain, surfacesRoutes, MargeRouteHerbe);
                Debug.Log($"Ranch : herbe : tes retouches à la main remises ({casesRetouchees} cases).");
            }
            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            // l'herbe dessinée oublie ses plaques gardées en mémoire, sinon l'ancienne reste affichée (routes comprises)
            foreach (var dessin in Object.FindObjectsByType<HerbeDessinee>(FindObjectsInactive.Include, FindObjectsSortMode.None)) dessin.Rafraichir();
            UnityEditor.SceneView.RepaintAll();
            string bilan = $"herbe 3D resemée sur la zone jouable finale : {cases} cases d'herbe sur {n * n} ({100f * cases / (n * n):0.0} %), "
                + $"{seches} cases de désert sans herbe ; broutage et repousse remis à zéro. Enregistre la scène.";
            Debug.Log("Ranch : " + bilan);
            return bilan;
        }
    }
}
