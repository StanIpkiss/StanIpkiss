using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Mesurer les performances » (2026-12-04) : pendant le Play, enregistre 8 s du Profiler (sans profondeur, sans rien ouvrir)
    // et écrit dans Logs/Tests/performances.txt ce qui prend le temps de chaque image : les grandes parties (jeu, éditeur,
    // rendu, physique), chaque script (Update, FixedUpdate…), le temps propre de chaque marqueur, la mémoire allouée par image,
    // les images les plus lentes, le rendu (batches, triangles, ombres) et ce qui est actif dans la scène.
    // Hors Play : lance le Play et mesure après 8 s de chauffe. Sert à corriger à partir des chiffres, pas d'hypothèses.
    [InitializeOnLoad]
    static class MesurePerformances
    {
        const string CleAttente = "Ranch.MesurePerf.Attente";
        const float Chauffe = 8f;
        const float Duree = 8f;
        const string Journal = "Logs/Tests/performances.txt";

        enum Etat { Rien, Chauffe, Mesure }
        static Etat etat;
        static double finEtape;
        static int premiereImage;
        static readonly List<(int batches, int setPass, int triangles, int ombres)> rendus = new List<(int, int, int, int)>();

        // (2026-12-09, comme MesureSaccades) ce fichier posé par Claude : la mesure part seule au prochain Play (une fois), rien à cliquer
        const string FichierAuto = "Logs/Tests/mesurer_perf_au_prochain_play.txt";

        static MesurePerformances()
        {
            EditorApplication.playModeStateChanged += changement =>
            {
                if (changement == PlayModeStateChange.EnteredPlayMode && File.Exists(FichierAuto))
                {
                    try { File.Delete(FichierAuto); } catch { }
                    if (etat == Etat.Rien) Demarrer(Chauffe);
                }
                if (changement == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(CleAttente, false))
                {
                    SessionState.SetBool(CleAttente, false);
                    Demarrer(Chauffe);
                }
                if (changement == PlayModeStateChange.ExitingPlayMode && etat != Etat.Rien)
                {
                    Arreter();
                    Debug.LogWarning("Ranch : mesure des performances interrompue (sortie du Play).");
                }
            };
        }

        [OutilRanch("Ranch/Débogage/Mesurer les performances (8 s en Play)")]
        static void Lancer()
        {
            if (etat != Etat.Rien) { Debug.Log("Ranch : une mesure des performances est déjà en cours."); return; }
            if (!Application.isPlaying)
            {
                SessionState.SetBool(CleAttente, true);
                EditorApplication.isPlaying = true;
                Debug.Log($"Ranch : Play lancé ; la mesure des performances commence dans {Chauffe:0} s et dure {Duree:0} s.");
                return;
            }
            Demarrer(0f);
        }

        static void Demarrer(float attente)
        {
            etat = attente > 0f ? Etat.Chauffe : Etat.Mesure;
            finEtape = EditorApplication.timeSinceStartup + attente;
            if (etat == Etat.Mesure) CommencerEnregistrement();
            EditorApplication.update -= Tic;
            EditorApplication.update += Tic;
        }

        static void CommencerEnregistrement()
        {
            ProfilerDriver.ClearAllFrames();
            ProfilerDriver.profileEditor = false;
            ProfilerDriver.deepProfiling = false;
            ProfilerDriver.enabled = true;
            premiereImage = -1;
            rendus.Clear();
            finEtape = EditorApplication.timeSinceStartup + Duree;
            etat = Etat.Mesure;
            Debug.Log($"Ranch : mesure des performances en cours ({Duree:0} s) : joue normalement là où ça rame.");
        }

        static void Tic()
        {
            if (!Application.isPlaying) { Arreter(); return; }
            if (etat == Etat.Chauffe)
            {
                CompteurFps.Note = $"mesure dans {finEtape - EditorApplication.timeSinceStartup:0} s";
                CompteurFps.NoteJusqua = -1f;
                if (EditorApplication.timeSinceStartup >= finEtape) CommencerEnregistrement();
                return;
            }
            if (etat != Etat.Mesure) return;
            CompteurFps.Note = $"mesure {Duree - (finEtape - EditorApplication.timeSinceStartup):0} / {Duree:0} s";
            CompteurFps.NoteJusqua = -1f;
            if (premiereImage < 0 && ProfilerDriver.lastFrameIndex >= 0) premiereImage = ProfilerDriver.firstFrameIndex;
            rendus.Add((UnityStats.batches, UnityStats.setPassCalls, UnityStats.triangles, UnityStats.shadowCasters));
            if (EditorApplication.timeSinceStartup < finEtape) return;

            ProfilerDriver.enabled = false;
            try { Ecrire(); }
            catch (System.Exception e) { Debug.LogError("Ranch : mesure des performances : " + e); }
            finally { EditorUtility.ClearProgressBar(); Arreter(); CompteurFps.Note = "mesure finie"; CompteurFps.NoteJusqua = Time.unscaledTime + 5f; }
        }

        static void Arreter()
        {
            EditorApplication.update -= Tic;
            if (etat == Etat.Mesure) ProfilerDriver.enabled = false;
            etat = Etat.Rien;
            CompteurFps.Note = null;
        }

        class Cumul { public double total, propre, appels, memoire; public int images; }

        static void Ecrire()
        {
            int debut = Mathf.Max(ProfilerDriver.firstFrameIndex, premiereImage);
            int fin = ProfilerDriver.lastFrameIndex;
            var parNom = new Dictionary<string, Cumul>();
            var parties = new Dictionary<string, Cumul>();
            var images = new List<(int index, float ms)>();
            var enfants = new List<int>();
            int lues = 0;

            for (int i = debut; i <= fin; i++)
            {
                EditorUtility.DisplayProgressBar("Mesure des performances", $"Image {i - debut + 1} / {fin - debut + 1}", (i - debut) / Mathf.Max(1f, fin - debut));
                using (var vue = ProfilerDriver.GetHierarchyFrameDataView(i, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                           HierarchyFrameDataView.columnTotalTime, false))
                {
                    if (vue == null || !vue.valid) continue;
                    lues++;
                    images.Add((i, vue.frameTimeMs));
                    int racine = vue.GetRootItemID();
                    vue.GetItemChildren(racine, enfants);
                    foreach (int id in enfants) Ajouter(parties, vue.GetItemName(id), vue, id);

                    // tout l'arbre : un nom compte une seule fois en « total » par branche (pas de double compte s'il s'emboîte en lui-même)
                    Parcourir(vue, racine, parNom, new HashSet<string>());
                }
            }
            EditorUtility.ClearProgressBar();
            if (lues == 0) { Debug.LogWarning("Ranch : le Profiler n'a enregistré aucune image (essaie d'ouvrir Window > Analysis > Profiler une fois)."); return; }

            var t = new StringBuilder();
            var ms = images.Select(x => x.ms).OrderBy(x => x).ToList();
            float moyenne = ms.Average();
            t.AppendLine($"Mesure des performances : {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            t.AppendLine($"Scène : {UnityEngine.SceneManagement.SceneManager.GetActiveScene().path}");
            var cam = Camera.main;
            if (cam) t.AppendLine($"Caméra : position {cam.transform.position:F0}, regarde {cam.transform.forward:F1}, distance de vue {cam.farClipPlane:0} m");
            t.AppendLine($"Images lues : {lues} ; temps d'image moyen {moyenne:0.0} ms ({1000f / moyenne:0} images/s), médiane {ms[ms.Count / 2]:0.0} ms, " +
                         $"95 % sous {ms[(int)(ms.Count * 0.95f)]:0.0} ms, pire {ms[ms.Count - 1]:0.0} ms ; images > 33 ms : {ms.Count(x => x > 33f)}");
            t.AppendLine("(Mesuré dans l'éditeur, Profiler allumé : un peu plus lent que le vrai jeu. Les temps sont par image, en moyenne.)");
            t.AppendLine();

            t.AppendLine("== Les grandes parties de l'image (thread principal) ==");
            foreach (var kv in parties.OrderByDescending(k => k.Value.total))
                t.AppendLine($"  {kv.Value.total / lues,7:0.00} ms  {kv.Key}");
            t.AppendLine();

            t.AppendLine("== Scripts (temps total, ce qu'ils appellent compris) ==");
            foreach (var kv in parNom.Where(k => k.Key.Contains("()") || k.Key.Contains("[Invoke]") || k.Key.Contains("[Coroutine")).OrderByDescending(k => k.Value.total).Take(40))
                t.AppendLine($"  {kv.Value.total / lues,7:0.000} ms  {kv.Value.appels / lues,6:0.#} appels/image  {kv.Value.memoire / lues / 1024f,8:0.0} Ko/image  {kv.Key}");
            t.AppendLine();

            t.AppendLine("== Marqueurs par temps PROPRE (le travail fait là, sans les enfants) ==");
            foreach (var kv in parNom.OrderByDescending(k => k.Value.propre).Take(40))
                t.AppendLine($"  {kv.Value.propre / lues,7:0.000} ms  {kv.Value.appels / lues,7:0.#} appels/image  {kv.Key}");
            t.AppendLine();

            t.AppendLine("== Mémoire allouée par image (GC, ramasse-miettes) ==");
            double memTotale = parNom.TryGetValue("GC.Alloc", out var gc) ? gc.memoire : 0;
            t.AppendLine($"  GC.Alloc : {memTotale / lues / 1024f:0.0} Ko par image");
            foreach (var kv in parNom.Where(k => k.Key != "GC.Alloc").OrderByDescending(k => k.Value.memoire).Take(20))
                if (kv.Value.memoire > 0) t.AppendLine($"  {kv.Value.memoire / lues / 1024f,8:0.0} Ko/image  {kv.Key}");
            t.AppendLine();

            t.AppendLine("== Les 3 images les plus lentes (ce qui y a pris le plus de temps propre) ==");
            foreach (var (index, tms) in images.OrderByDescending(x => x.ms).Take(3))
            {
                t.AppendLine($"  Image {index} : {tms:0.0} ms");
                using (var vue = ProfilerDriver.GetHierarchyFrameDataView(index, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                           HierarchyFrameDataView.columnSelfTime, false))
                {
                    var lignes = new List<(string nom, float propre, float total)>();
                    var p = new Stack<int>();
                    p.Push(vue.GetRootItemID());
                    while (p.Count > 0)
                    {
                        int id = p.Pop();
                        lignes.Add((vue.GetItemName(id), vue.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnSelfTime),
                                    vue.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnTotalTime)));
                        var l = new List<int>();
                        vue.GetItemChildren(id, l);
                        foreach (int e in l) p.Push(e);
                    }
                    foreach (var (nom, propre, total) in lignes.OrderByDescending(x => x.propre).Take(8))
                        t.AppendLine($"      {propre,7:0.00} ms propre ({total:0.00} total)  {nom}");
                }
            }
            t.AppendLine();

            if (rendus.Count > 0)
            {
                t.AppendLine("== Rendu (vue Game, moyenne) ==");
                t.AppendLine($"  batches {rendus.Average(r => r.batches):0}, SetPass {rendus.Average(r => r.setPass):0}, " +
                             $"triangles {rendus.Average(r => r.triangles) / 1000f:0} k, objets qui projettent une ombre {rendus.Average(r => r.ombres):0}");
                t.AppendLine();
            }

            EcrireScene(t, cam ? cam.transform.position : Vector3.zero);

            Directory.CreateDirectory(Path.GetDirectoryName(Journal));
            File.WriteAllText(Journal, t.ToString(), Encoding.UTF8);
            Debug.Log($"Ranch : mesure des performances finie ({1000f / moyenne:0} images/s en moyenne) : {Journal}");
        }

        static void Parcourir(HierarchyFrameDataView vue, int id, Dictionary<string, Cumul> parNom, HashSet<string> auDessus)
        {
            var enfants = new List<int>();
            vue.GetItemChildren(id, enfants);
            foreach (int e in enfants)
            {
                string nom = vue.GetItemName(e);
                if (!parNom.TryGetValue(nom, out var c)) parNom[nom] = c = new Cumul();
                bool nouveau = auDessus.Add(nom);
                if (nouveau) c.total += vue.GetItemColumnDataAsFloat(e, HierarchyFrameDataView.columnTotalTime);
                c.propre += vue.GetItemColumnDataAsFloat(e, HierarchyFrameDataView.columnSelfTime);
                c.appels += vue.GetItemColumnDataAsFloat(e, HierarchyFrameDataView.columnCalls);
                c.memoire += vue.GetItemColumnDataAsFloat(e, HierarchyFrameDataView.columnGcMemory);
                Parcourir(vue, e, parNom, auDessus);
                if (nouveau) auDessus.Remove(nom);
            }
        }

        static void Ajouter(Dictionary<string, Cumul> d, string nom, HierarchyFrameDataView vue, int id)
        {
            if (!d.TryGetValue(nom, out var c)) d[nom] = c = new Cumul();
            c.total += vue.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnTotalTime);
        }

        // Ce qui est actif dans la scène : combien, et à quelle distance de la caméra (ce qui tourne loin du joueur coûte pour rien).
        static void EcrireScene(StringBuilder t, Vector3 oeil)
        {
            t.AppendLine("== Ce qui est actif dans la scène ==");
            string Distances<T>(IEnumerable<T> objets) where T : Component
            {
                var liste = objets.ToList();
                int pres = liste.Count(o => Vector3.Distance(o.transform.position, oeil) < 50f);
                int moyen = liste.Count(o => { float d = Vector3.Distance(o.transform.position, oeil); return d >= 50f && d < 200f; });
                return $"{liste.Count} (moins de 50 m : {pres}, 50-200 m : {moyen}, plus loin : {liste.Count - pres - moyen})";
            }
            var animators = Object.FindObjectsByType<Animator>(FindObjectsSortMode.None).Where(a => a.isActiveAndEnabled).ToList();
            t.AppendLine($"  Animator actifs : {Distances(animators)} ; dont « toujours animer » (même invisibles) : {animators.Count(a => a.cullingMode == AnimatorCullingMode.AlwaysAnimate)}");
            var peaux = Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None).Where(s => s.enabled && s.gameObject.activeInHierarchy).ToList();
            t.AppendLine($"  Maillages animés (SkinnedMeshRenderer) : {Distances(peaux)} ; dont mis à jour même hors de l'écran : {peaux.Count(s => s.updateWhenOffscreen)}");
            var lumieres = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.isActiveAndEnabled).ToList();
            t.AppendLine($"  Lumières : {lumieres.Count} (avec ombres : {lumieres.Count(l => l.shadows != LightShadows.None)}, points/spots : {lumieres.Count(l => l.type != LightType.Directional)})");
            var corps = Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).ToList();
            t.AppendLine($"  Rigidbody : {corps.Count} (éveillés : {corps.Count(r => !r.IsSleeping() && !r.isKinematic)}, cinématiques : {corps.Count(r => r.isKinematic)})");
            t.AppendLine($"  Colliders : {Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Length}");
            var agents = Object.FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsSortMode.None).Where(a => a.isActiveAndEnabled).ToList();
            t.AppendLine($"  NavMeshAgent actifs : {Distances(agents)}");
            var sons = Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Where(a => a.isActiveAndEnabled).ToList();
            t.AppendLine($"  Sources de son actives : {sons.Count} (qui jouent : {sons.Count(s => s.isPlaying)})");
            t.AppendLine($"  Caméras actives : {Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Count(c => c.isActiveAndEnabled)} ; Canvas actifs : {Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Count(c => c.isActiveAndEnabled)}");
            t.AppendLine($"  Systèmes de particules qui tournent : {Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Count(p => p.isPlaying)}");
            t.AppendLine();
            t.AppendLine("  Scripts du jeu actifs, par type (nombre, et combien à moins de 50 m / plus de 200 m de la caméra) :");
            var scripts = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(m => m && m.isActiveAndEnabled && m.GetType().Namespace != null && m.GetType().Namespace.StartsWith("Ranch"));
            foreach (var g in scripts.GroupBy(m => m.GetType().Name).OrderByDescending(g => g.Count()).Take(40))
            {
                int pres = g.Count(m => Vector3.Distance(m.transform.position, oeil) < 50f);
                int loin = g.Count(m => Vector3.Distance(m.transform.position, oeil) > 200f);
                t.AppendLine($"    {g.Count(),5}  {g.Key}  (près {pres}, loin {loin})");
            }
        }
    }
}
