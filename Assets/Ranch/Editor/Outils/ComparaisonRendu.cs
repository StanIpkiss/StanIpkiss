using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ranch.Editeur
{
    // « Comparer les réglages de rendu » (2026-12-08, Benjamin : « commence par les réglages de rendu, l'ombre, la distance ; je veux pas
    // qu'on dégrade l'aspect visuel ») : au MÊME endroit, le joueur bloqué, essaie chaque réglage quelques secondes (ombres plus courtes,
    // ombres douces moyennes, sans ombres, SSAO en demi-résolution, sans SSAO, sans lissage, arbres plus courts, sans arbres, sans herbe,
    // vue plus courte) et chiffre chacun : temps d'image, processeur (jeu, rendu), CARTE GRAPHIQUE, batches, triangles. Écrit
    // Logs/Tests/comparaison_rendu.txt, avec les arbres du terrain comptés par distance. Sert à choisir ce qu'on règle à partir des chiffres.
    //  - 2e série (même jour) : les arbres des COLLINES (hors zone jouable) cachés — le terrain montre une copie de ses données, l'asset
    //    n'est jamais touché —, les tranches d'ombre à 150/200 m, et les arbres comptés dans la zone / dans les collines.
    //  - RIEN N'EST GARDÉ : le pipeline URP et le SSAO sont copiés avant et remis à l'identique après chaque réglage (et au démarrage de
    //    l'éditeur si une comparaison a été coupée en route) ; terrains, caméra et herbe sont remis aussi (et le Play les oublie de toute façon).
    //  - Hors Play : lance le Play, attend 8 s, puis compare. ~50 s en tout. Fenêtre Game visible, [F8] fermé.
    [InitializeOnLoad]
    static class ComparaisonRendu
    {
        const string CleAttente = "Ranch.ComparaisonRendu.Attente";
        const string CleCopie = "Ranch.ComparaisonRendu.Copie";   // copie du pipeline et du SSAO tant qu'un réglage est posé
        const float Chauffe = 8f, Repos = 1.2f, Duree = 3f;
        const string Journal = "Logs/Tests/comparaison_rendu.txt";

        class Variante
        {
            public string nom;
            public System.Action poser;
            public float repos = Repos;
            public readonly List<float> image = new List<float>(), cpuJeu = new List<float>(), cpuRendu = new List<float>(), gpu = new List<float>();
            public readonly List<int> batches = new List<int>(), triangles = new List<int>();
        }

        enum Etat { Rien, Chauffe, Repos, Mesure }
        static Etat etat;
        static double finEtape;
        static int indice, derniereImage;
        static List<Variante> variantes;
        static readonly FrameTiming[] temps = new FrameTiming[1];

        // ce qui est remis après chaque réglage
        static UniversalRenderPipelineAsset pipeline;
        static ScriptableRendererFeature ssao;
        static string copiePipeline, copieSsao;
        static readonly List<(Terrain t, float distance, bool dessine)> terrains = new List<(Terrain, float, bool)>();
        static readonly List<(Behaviour b, bool actif)> herbes = new List<(Behaviour, bool)>();
        static readonly List<ForetDesCollines> series = new List<ForetDesCollines>();
        // terrains dont on montre une COPIE sans les arbres hors zone (l'asset du terrain n'est jamais touché)
        static readonly List<(Terrain t, TerrainData origine, TerrainData copie)> copiesTerrain = new List<(Terrain, TerrainData, TerrainData)>();
        // au-delà de tant de mètres hors de la zone jouable, un arbre est « dans les collines » (les murs invisibles sont à 18 m)
        const float MargeHorsZone = 20f;
        static Camera camera;
        static float distanceVue;
        static bool ombresCamera;
        static AntialiasingMode lissage;
        static bool regardAvant, miniJeuAvant;

        static ComparaisonRendu()
        {
            // une comparaison coupée en route (éditeur fermé, scripts rechargés) : le pipeline est remis tout de suite
            EditorApplication.delayCall += RemettreCopieOubliee;
            EditorApplication.playModeStateChanged += changement =>
            {
                if (changement == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(CleAttente, false))
                {
                    SessionState.SetBool(CleAttente, false);
                    Demarrer(Chauffe);
                }
                if (changement == PlayModeStateChange.ExitingPlayMode && etat != Etat.Rien)
                {
                    Arreter();
                    Debug.LogWarning("Ranch : comparaison du rendu interrompue (sortie du Play) ; tout est remis comme avant.");
                }
            };
        }

        [OutilRanch("Ranch/Débogage/Comparer les réglages de rendu (50 s en Play)")]
        static void Lancer()
        {
            if (etat != Etat.Rien) { Debug.Log("Ranch : une comparaison du rendu est déjà en cours."); return; }
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
            {
                Debug.LogWarning("Ranch : comparaison du rendu impossible : le projet n'utilise pas un pipeline URP.");
                return;
            }
            if (!Application.isPlaying)
            {
                SessionState.SetBool(CleAttente, true);
                EditorApplication.isPlaying = true;
                Debug.Log($"Ranch : Play lancé ; la comparaison du rendu commence dans {Chauffe:0} s (ne bouge pas, fenêtre Game visible).");
                return;
            }
            Demarrer(0f);
        }

        static void Demarrer(float attente)
        {
            etat = Etat.Chauffe;
            finEtape = EditorApplication.timeSinceStartup + attente;
            EditorApplication.update -= Tic;
            EditorApplication.update += Tic;
        }

        // ───── Préparer : copier ce qu'on va changer, bloquer le joueur ─────

        static bool Preparer()
        {
            pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            camera = Camera.main;
            if (!pipeline || !camera) { Debug.LogWarning("Ranch : comparaison du rendu : pas de pipeline URP ou pas de caméra principale."); return false; }
            ssao = TrouverSsao(pipeline);
            copiePipeline = EditorJsonUtility.ToJson(pipeline);
            copieSsao = ssao ? EditorJsonUtility.ToJson(ssao) : null;
            SessionState.SetString(CleCopie, copiePipeline + "\n§§§\n" + (copieSsao ?? ""));

            terrains.Clear();
            foreach (var t in Terrain.activeTerrains) if (t) terrains.Add((t, t.treeDistance, t.drawTreesAndFoliage));
            herbes.Clear();
            series.Clear();
            foreach (var h in Object.FindObjectsByType<HerbeDessinee>(FindObjectsSortMode.None)) herbes.Add((h, h.enabled));
            // (3e série) les arbres dessinés en série (forêt des collines, arbres de la zone) : remis comme avant par la même liste
            foreach (var f in Object.FindObjectsByType<ForetDesCollines>(FindObjectsSortMode.None)) { herbes.Add((f, f.enabled)); series.Add(f); }
            distanceVue = camera.farClipPlane;
            var donnees = camera.GetUniversalAdditionalCameraData();
            ombresCamera = donnees.renderShadows;
            lissage = donnees.antialiasing;

            var joueur = Joueur.Actuel;
            var mains = joueur ? joueur.GetComponent<Mains>() : null;
            if (joueur) { regardAvant = joueur.RegardBloque; joueur.RegardBloque = true; }
            if (mains) { miniJeuAvant = mains.MiniJeuEnCours; mains.MiniJeuEnCours = true; }

            // 2e série (2026-12-08, après la 1re au ranch et en ville) : SSAO, SMAA, ombres douces et distance de vue ne coûtaient rien ;
            // « arbres à 400 m » ne changeait rien ; « sans arbres » gagnait 4 à 10 ms. Reste à savoir : combien coûtent les arbres des
            // COLLINES (hors zone, là où iront les faux arbres), et combien de tranches d'ombre garder à 150 m.
            // (1re série, gardée pour la relancer : ombres 250 m, ombres douces moyennes, SSAO demi-résolution ou coupé, sans SMAA, arbres
            // à 400 m, sans herbe, vue à 1000 m ; voir Docs/Performances.md.)
            variantes = new List<Variante>
            {
                // 3e série (2026-12-08, arbres de la zone dessinés en série) : ce que coûtent encore les arbres (du terrain s'il en reste, en série),
                // l'herbe, les ombres. (2e série, gardée dans l'historique git : collines sans arbres, ombres 150/200 m en 2 à 4 tranches.)
                new Variante { nom = "Tel quel (référence)", poser = () => { } },
                new Variante { nom = "Sans arbres du terrain", poser = () => { foreach (var (t, _, _) in terrains) t.drawTreesAndFoliage = false; } },
                new Variante { nom = "Sans les arbres en série (zone et collines)", poser = () => { foreach (var f in series) if (f) f.enabled = false; } },
                new Variante { nom = "Sans aucun arbre", poser = () => { foreach (var (t, _, _) in terrains) t.drawTreesAndFoliage = false; foreach (var f in series) if (f) f.enabled = false; } },
                new Variante { nom = "Sans herbe", poser = () => { foreach (var (h, _) in herbes) if (h is HerbeDessinee) h.enabled = false; } },
                new Variante { nom = "Sans ombres du soleil", poser = () => camera.GetUniversalAdditionalCameraData().renderShadows = false },
                new Variante { nom = "Tel quel (encore, pour voir l'écart)", poser = () => { } },
            };
            return true;
        }

        // Le terrain montre une copie de ses données sans les arbres à plus de MargeHorsZone m hors de la zone jouable.
        static void SansArbresHorsZone()
        {
            foreach (var (t, _, _) in terrains)
            {
                if (!t || !t.terrainData) continue;
                var donnees = t.terrainData;
                var arbres = donnees.treeInstances;
                var gardes = arbres.Where(a => HorsZone(t, a) <= MargeHorsZone).ToArray();
                if (gardes.Length == arbres.Length) continue;
                var copie = Object.Instantiate(donnees);
                copie.name = donnees.name + " (copie de la comparaison)";
                copie.SetTreeInstances(gardes, false);
                copiesTerrain.Add((t, donnees, copie));
                t.terrainData = copie;
            }
        }

        static float HorsZone(Terrain t, TreeInstance a)
        {
            var p = t.transform.position + Vector3.Scale(a.position, t.terrainData.size);
            return ConstructeurScene.DistanceHorsZoneJouable(p.x, p.z);
        }

        static ScriptableRendererFeature TrouverSsao(UniversalRenderPipelineAsset p)
        {
            var so = new SerializedObject(p);
            var liste = so.FindProperty("m_RendererDataList");
            if (liste == null) return null;
            for (int i = 0; i < liste.arraySize; i++)
                if (liste.GetArrayElementAtIndex(i).objectReferenceValue is ScriptableRendererData donnees)
                    foreach (var f in donnees.rendererFeatures)
                        if (f && f.GetType().Name == "ScreenSpaceAmbientOcclusion") return f;
            return null;
        }

        static void Pipeline(string champ, System.Action<SerializedProperty> changer)
        {
            var so = new SerializedObject(pipeline);
            var p = so.FindProperty(champ);
            if (p == null) { Debug.LogWarning($"Ranch : comparaison du rendu : champ « {champ} » introuvable dans le pipeline."); return; }
            changer(p);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // tranches : 2 → x seul (m_Cascade2Split) ; 3 → x, y (m_Cascade3Split) ; 4 → x, y, z (m_Cascade4Split)
        static void Ombres(float distance, int nombre, Vector3 tranches)
        {
            var so = new SerializedObject(pipeline);
            so.FindProperty("m_ShadowDistance").floatValue = distance;
            so.FindProperty("m_ShadowCascadeCount").intValue = nombre;
            if (nombre == 2) { var c = so.FindProperty("m_Cascade2Split"); if (c != null) c.floatValue = tranches.x; }
            else if (nombre == 3) { var c = so.FindProperty("m_Cascade3Split"); if (c != null) c.vector2Value = new Vector2(tranches.x, tranches.y); }
            else { var c = so.FindProperty("m_Cascade4Split"); if (c != null) c.vector3Value = tranches; }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Ssao(System.Action<SerializedObject> changer)
        {
            if (!ssao) return;
            var so = new SerializedObject(ssao);
            changer(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ───── Remettre : tout comme avant ─────

        static void Remettre()
        {
            if (pipeline && copiePipeline != null) { EditorJsonUtility.FromJsonOverwrite(copiePipeline, pipeline); EditorUtility.ClearDirty(pipeline); }
            if (ssao && copieSsao != null) { EditorJsonUtility.FromJsonOverwrite(copieSsao, ssao); EditorUtility.ClearDirty(ssao); }
            foreach (var (t, origine, copie) in copiesTerrain)
            {
                if (t) t.terrainData = origine;
                if (copie) { if (Application.isPlaying) Object.Destroy(copie); else Object.DestroyImmediate(copie); }
            }
            copiesTerrain.Clear();
            foreach (var (t, d, dessine) in terrains) if (t) { t.treeDistance = d; t.drawTreesAndFoliage = dessine; }
            foreach (var (h, actif) in herbes) if (h) h.enabled = actif;
            if (camera)
            {
                camera.farClipPlane = distanceVue;
                var donnees = camera.GetUniversalAdditionalCameraData();
                donnees.renderShadows = ombresCamera;
                donnees.antialiasing = lissage;
            }
        }

        static void RemettreCopieOubliee()
        {
            string copie = SessionState.GetString(CleCopie, "");
            if (string.IsNullOrEmpty(copie) || etat != Etat.Rien) return;
            var p = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            var morceaux = copie.Split(new[] { "\n§§§\n" }, System.StringSplitOptions.None);
            if (p) { EditorJsonUtility.FromJsonOverwrite(morceaux[0], p); EditorUtility.ClearDirty(p); }
            var s = p ? TrouverSsao(p) : null;
            if (s && morceaux.Length > 1 && morceaux[1].Length > 0) { EditorJsonUtility.FromJsonOverwrite(morceaux[1], s); EditorUtility.ClearDirty(s); }
            SessionState.EraseString(CleCopie);
            Debug.Log("Ranch : comparaison du rendu coupée en route : le pipeline URP et le SSAO sont remis comme avant.");
        }

        static void Arreter()
        {
            EditorApplication.update -= Tic;
            if (etat != Etat.Rien && etat != Etat.Chauffe) Remettre();
            SessionState.EraseString(CleCopie);
            var joueur = Joueur.Actuel;
            var mains = joueur ? joueur.GetComponent<Mains>() : null;
            if (etat != Etat.Rien && etat != Etat.Chauffe)
            {
                if (joueur) joueur.RegardBloque = regardAvant;
                if (mains) mains.MiniJeuEnCours = miniJeuAvant;
            }
            etat = Etat.Rien;
            EditorUtility.ClearProgressBar();
        }

        // ───── Chaque tour de l'éditeur ─────

        static void Tic()
        {
            if (!Application.isPlaying) { Arreter(); return; }
            double maintenant = EditorApplication.timeSinceStartup;
            if (etat == Etat.Chauffe)
            {
                if (maintenant < finEtape) return;
                if (!Preparer()) { Arreter(); return; }
                indice = 0;
                Commencer(maintenant);
                return;
            }

            if (etat == Etat.Repos)
            {
                if (maintenant < finEtape) return;
                etat = Etat.Mesure;
                finEtape = maintenant + Duree;
                derniereImage = Time.frameCount;
                return;
            }

            // une mesure par image du jeu (l'éditeur peut tourner plus souvent)
            if (Time.frameCount != derniereImage)
            {
                derniereImage = Time.frameCount;
                var v = variantes[indice];
                v.image.Add(Time.unscaledDeltaTime * 1000f);
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, temps) > 0)
                {
                    v.cpuJeu.Add((float)temps[0].cpuMainThreadFrameTime);
                    v.cpuRendu.Add((float)temps[0].cpuRenderThreadFrameTime);
                    v.gpu.Add((float)temps[0].gpuFrameTime);
                }
                v.batches.Add(UnityStats.batches);
                v.triangles.Add(UnityStats.triangles);
            }
            if (maintenant < finEtape) return;

            Remettre();
            indice++;
            if (indice < variantes.Count) { Commencer(maintenant); return; }

            try { Ecrire(); }
            catch (System.Exception e) { Debug.LogError("Ranch : comparaison du rendu : " + e); }
            finally { Arreter(); }
        }

        static void Commencer(double maintenant)
        {
            var v = variantes[indice];
            try { v.poser(); }
            catch (System.Exception e) { Debug.LogWarning($"Ranch : comparaison du rendu : « {v.nom} » n'a pas pu être posé : {e.Message}"); }
            etat = Etat.Repos;
            finEtape = maintenant + v.repos;
            EditorUtility.DisplayProgressBar("Comparer les réglages de rendu", $"{indice + 1} / {variantes.Count} : {v.nom}", indice / (float)variantes.Count);
            Debug.Log($"Ranch : comparaison du rendu {indice + 1}/{variantes.Count} : {v.nom}");
        }

        // ───── Le journal ─────

        static float Mediane(List<float> l)
        {
            if (l.Count == 0) return 0f;
            var tri = l.OrderBy(x => x).ToList();
            return tri[tri.Count / 2];
        }

        static void Ecrire()
        {
            var t = new StringBuilder();
            t.AppendLine($"Comparaison des réglages de rendu : {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            t.AppendLine($"Scène : {UnityEngine.SceneManagement.SceneManager.GetActiveScene().path}");
            if (camera) t.AppendLine($"Caméra : position {camera.transform.position:F0}, regarde {camera.transform.forward:F1}, distance de vue {distanceVue:0} m");
            t.AppendLine($"Pipeline : {pipeline.name} ; ombres {pipeline.shadowDistance:0} m, {pipeline.shadowCascadeCount} tranches, carte {pipeline.mainLightShadowmapResolution} ; " +
                         $"SSAO {(ssao ? (ssao.isActive ? "actif" : "coupé") : "absent")} ; écran {Screen.width} × {Screen.height}");
            t.AppendLine($"Chaque réglage : {Repos:0.0} s pour se poser, puis {Duree:0} s mesurées, joueur bloqué ; tout est remis après. Valeurs = médianes par image.");
            t.AppendLine("(Dans l'éditeur : un peu plus lent que le vrai jeu. « Carte graphique » = temps du GPU ; 0 = pas fourni par le pilote.)");
            t.AppendLine();

            var reference = variantes[0];
            float refImage = Mediane(reference.image), refGpu = Mediane(reference.gpu), refCpu = Mediane(reference.cpuJeu);
            t.AppendLine($"  {"Réglage",-38} {"image",7} {"i/s",5} {"CPU jeu",8} {"CPU rendu",10} {"carte gr.",10} {"batches",8} {"triangles",10}   gain sur l'image");
            foreach (var v in variantes)
            {
                float image = Mediane(v.image), gpu = Mediane(v.gpu);
                string gain = v == reference ? "" : $"{refImage - image,6:+0.0;-0.0;0.0} ms" + (refGpu > 0f ? $"   (carte gr. {refGpu - gpu:+0.0;-0.0;0.0} ms)" : "");
                t.AppendLine($"  {v.nom,-38} {image,7:0.0} {(image > 0f ? 1000f / image : 0f),5:0} {Mediane(v.cpuJeu),8:0.0} {Mediane(v.cpuRendu),10:0.0} {gpu,10:0.0} " +
                             $"{(v.batches.Count > 0 ? v.batches.OrderBy(x => x).ElementAt(v.batches.Count / 2) : 0),8} " +
                             $"{(v.triangles.Count > 0 ? v.triangles.OrderBy(x => x).ElementAt(v.triangles.Count / 2) / 1000 : 0),9}k   {gain}");
            }
            t.AppendLine();
            string limite = refGpu <= 0f ? "inconnu (temps GPU pas fourni)" : refGpu > refCpu ? "la CARTE GRAPHIQUE (elle met plus de temps que le jeu)" : "le PROCESSEUR (le jeu met plus de temps que la carte graphique)";
            t.AppendLine($"Ce qui limite les images/s ici : {limite}.");
            t.AppendLine();

            // les arbres du terrain, par distance à la caméra
            t.AppendLine("== Arbres du terrain (par terrain, et par distance à la caméra) ==");
            Vector3 oeil = camera ? camera.transform.position : Vector3.zero;
            int total = 0;
            foreach (var (terrain, d, _) in terrains)
            {
                if (!terrain || !terrain.terrainData) continue;
                var donnees = terrain.terrainData;
                var arbres = donnees.treeInstances;
                if (arbres.Length == 0) continue;
                int pres = 0, moyen = 0, loin = 0;
                foreach (var a in arbres)
                {
                    var p = terrain.transform.position + Vector3.Scale(a.position, donnees.size);
                    float dist = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(oeil.x, oeil.z));
                    if (dist < 400f) pres++; else if (dist < 1000f) moyen++; else loin++;
                }
                total += arbres.Length;
                t.AppendLine($"  {terrain.name} : {arbres.Length} arbres (moins de 400 m : {pres}, 400-1000 m : {moyen}, plus loin : {loin}) ; " +
                             $"distance d'affichage {d:0} m, 3D jusqu'à {terrain.treeBillboardDistance:0} m, sortes : {donnees.treePrototypes.Length}");
                // dans la zone jouable, ou dans les collines (et à quelle distance du bord : ceux du bord se voient de près)
                int dedans = 0, bord = 0, colline = 0, fond = 0;
                foreach (var a in arbres)
                {
                    float hors = HorsZone(terrain, a);
                    if (hors <= MargeHorsZone) dedans++; else if (hors < 60f) bord++; else if (hors < 150f) colline++; else fond++;
                }
                t.AppendLine($"    dans la zone jouable (ou à moins de {MargeHorsZone:0} m du bord) : {dedans} ; dans les collines : {bord + colline + fond} " +
                             $"(à {MargeHorsZone:0}-60 m du bord : {bord}, 60-150 m : {colline}, plus loin : {fond})");
            }
            t.AppendLine($"  Total : {total} arbres");

            Directory.CreateDirectory(Path.GetDirectoryName(Journal));
            // la comparaison d'avant est gardée (au ranch, puis en ville : les deux restent lisibles)
            if (File.Exists(Journal)) File.Copy(Journal, Journal.Replace(".txt", "_precedente.txt"), true);
            File.WriteAllText(Journal, t.ToString(), Encoding.UTF8);
            Debug.Log($"Ranch : comparaison du rendu finie : {Journal}");
        }
    }
}
