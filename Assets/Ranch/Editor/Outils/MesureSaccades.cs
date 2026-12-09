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
    // « Mesurer les saccades » (2026-12-08, Benjamin : « on attaque les saccades », Docs/Performances.md) : pendant le Play, garde le temps de
    // CHAQUE image pendant Duree s (le Profiler, lu au fil de l'eau : son tampon ne garde que 300 images) ; pour chaque image de plus de Seuil ms,
    // note ce qui y a pris le temps (temps propre) et QUI l'a appelé (la chaîne des appelants : « Physics.OverlapCapsule ← Chemin.Trouver ←
    // CerveauPnj.Update »). Écrit Logs/Tests/saccades.txt : combien de saccades, les coupables qui reviennent, le détail des pires images.
    // Hors Play : lance le Play et mesure après Chauffe s. On joue normalement pendant la mesure (là où ça saccade).
    [InitializeOnLoad]
    static class MesureSaccades
    {
        const string CleAttente = "Ranch.MesureSaccades.Attente";
        const float Chauffe = 8f, Duree = 60f, Seuil = 40f;
        const int CoupablesParImage = 4, ImagesDetaillees = 25;
        const string Journal = "Logs/Tests/saccades.txt";

        enum Etat { Rien, Chauffe, Mesure }
        static Etat etat;
        static double debutMesure, finEtape;
        static int dernierLu;
        static readonly List<float> temps = new List<float>();
        static readonly List<(int index, float ms, double quand, string detail)> lentes = new List<(int, float, double, string)>();
        static readonly Dictionary<string, (int fois, float ms)> coupables = new Dictionary<string, (int, float)>();
        // Le détail d'une image coûte dans l'éditeur (donc dans l'image suivante) : les images lentes attendent et sont détaillées ensemble,
        // au plus une fois par seconde (ou avant que le Profiler ne les oublie). Une image dont le plus gros temps est l'éditeur (EditorLoop,
        // la mesure elle-même) est notée à part, pas comptée dans les coupables.
        static readonly List<(int index, float ms, double quand)> aDetailler = new List<(int, float, double)>();
        static double derniereAnalyse;
        static int imagesEditeur;

        // (2026-12-09, Benjamin : « je vais pas faire des tests à chaque fois ») Ce fichier posé par Claude : la mesure se lance seule au
        // prochain Play (une seule fois, le fichier est effacé) ; Benjamin joue comme d'habitude, rien à cliquer.
        const string FichierAuto = "Logs/Tests/mesurer_au_prochain_play.txt";

        // Ce que coûte une image ORDINAIRE (pas seulement les saccades) : une image sur PasMoyenne est détaillée, jeu ET éditeur.
        const int PasMoyenne = 10;
        static readonly List<int> aMoyenner = new List<int>();
        static readonly Dictionary<string, float> parImage = new Dictionary<string, float>();
        static int imagesMoyennees;
        static float totalJeu, totalEditeur;

        static MesureSaccades()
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
                    if (etat == Etat.Rien) Demarrer(Chauffe);
                }
                if (changement == PlayModeStateChange.ExitingPlayMode && etat == Etat.Mesure)
                {
                    // sortie du Play pendant la mesure : on écrit ce qu'on a
                    try { Ecrire(true); } catch (System.Exception e) { Debug.LogError("Ranch : mesure des saccades : " + e); }
                    Arreter();
                }
                else if (changement == PlayModeStateChange.ExitingPlayMode) Arreter();
            };
        }

        [OutilRanch("Ranch/Débogage/Mesurer les saccades (60 s en Play)")]
        static void Lancer()
        {
            if (etat != Etat.Rien) { Debug.Log("Ranch : une mesure des saccades est déjà en cours."); return; }
            if (!Application.isPlaying)
            {
                SessionState.SetBool(CleAttente, true);
                EditorApplication.isPlaying = true;
                Debug.Log($"Ranch : Play lancé ; la mesure des saccades commence dans {Chauffe:0} s et dure {Duree:0} s : joue normalement.");
                return;
            }
            Demarrer(0f);
        }

        static void Demarrer(float attente)
        {
            etat = attente > 0f ? Etat.Chauffe : Etat.Mesure;
            finEtape = EditorApplication.timeSinceStartup + attente;
            if (etat == Etat.Mesure) Commencer();
            EditorApplication.update -= Tic;
            EditorApplication.update += Tic;
        }

        static void Commencer()
        {
            ProfilerDriver.ClearAllFrames();
            // (2026-12-09) l'éditeur aussi : sinon tout son travail n'est qu'un « EditorLoop » sans détail (61 à 94 saccades sur la carte de debug)
            ProfilerDriver.profileEditor = true;
            ProfilerDriver.deepProfiling = false;
            ProfilerDriver.enabled = true;
            dernierLu = -1;
            temps.Clear();
            lentes.Clear();
            coupables.Clear();
            aDetailler.Clear();
            aMoyenner.Clear();
            parImage.Clear();
            imagesMoyennees = 0;
            totalJeu = totalEditeur = 0f;
            imagesEditeur = 0;
            derniereAnalyse = EditorApplication.timeSinceStartup;
            debutMesure = EditorApplication.timeSinceStartup;
            finEtape = debutMesure + Duree;
            etat = Etat.Mesure;
            Debug.Log($"Ranch : mesure des saccades en cours ({Duree:0} s) : joue normalement, là où ça saccade.");
        }

        static void Tic()
        {
            if (!Application.isPlaying) { Arreter(); return; }
            if (etat == Etat.Chauffe)
            {
                // (2026-12-09) sur le compteur FPS du jeu : on voit que la mesure va commencer, puis où elle en est
                CompteurFps.Note = $"mesure dans {finEtape - EditorApplication.timeSinceStartup:0} s";
                CompteurFps.NoteJusqua = -1f;
                if (EditorApplication.timeSinceStartup >= finEtape) Commencer();
                return;
            }
            if (etat != Etat.Mesure) return;
            CompteurFps.Note = $"mesure {EditorApplication.timeSinceStartup - debutMesure:0} / {Duree:0} s";
            CompteurFps.NoteJusqua = -1f;
            LireNouvelles();
            if (EditorApplication.timeSinceStartup < finEtape) return;
            ProfilerDriver.enabled = false;
            try { Ecrire(false); }
            catch (System.Exception e) { Debug.LogError("Ranch : mesure des saccades : " + e); }
            finally { Arreter(); CompteurFps.Note = "mesure finie"; CompteurFps.NoteJusqua = Time.unscaledTime + 5f; }
        }

        static void Arreter()
        {
            EditorApplication.update -= Tic;
            if (etat == Etat.Mesure) ProfilerDriver.enabled = false;
            etat = Etat.Rien;
            CompteurFps.Note = null;
        }

        // Les images arrivées depuis la dernière lecture : leur temps ; le détail des lentes.
        static void LireNouvelles()
        {
            int premiere = Mathf.Max(ProfilerDriver.firstFrameIndex, dernierLu + 1), derniere = ProfilerDriver.lastFrameIndex;
            if (derniere < 0) return;
            for (int i = premiere; i <= derniere; i++)
            {
                float ms;
                using (var brute = ProfilerDriver.GetRawFrameDataView(i, 0))
                {
                    if (brute == null || !brute.valid) continue;
                    ms = brute.frameTimeMs;
                }
                temps.Add(ms);
                if (ms > Seuil) aDetailler.Add((i, ms, EditorApplication.timeSinceStartup - debutMesure));
                else if (temps.Count % PasMoyenne == 0) aMoyenner.Add(i);
            }
            dernierLu = Mathf.Max(dernierLu, derniere);
            DetaillerEnAttente(false);
        }

        static void DetaillerEnAttente(bool tout)
        {
            // les images ordinaires : ce que coûte chaque partie, en moyenne
            if (aMoyenner.Count > 0 && (tout || aMoyenner[0] < ProfilerDriver.lastFrameIndex - 150 || EditorApplication.timeSinceStartup - derniereAnalyse >= 1.0))
            {
                foreach (int index in aMoyenner)
                    if (index >= ProfilerDriver.firstFrameIndex) Moyenner(index);
                aMoyenner.Clear();
                if (aDetailler.Count == 0) derniereAnalyse = EditorApplication.timeSinceStartup;
            }
            if (aDetailler.Count == 0) return;
            bool presOubli = aDetailler[0].index < ProfilerDriver.lastFrameIndex - 150;
            if (!tout && !presOubli && EditorApplication.timeSinceStartup - derniereAnalyse < 1.0) return;
            foreach (var (index, ms, quand) in aDetailler)
                if (index >= ProfilerDriver.firstFrameIndex) lentes.Add((index, ms, quand, Detailler(index)));
            aDetailler.Clear();
            derniereAnalyse = EditorApplication.timeSinceStartup;
        }

        // Une image ordinaire : le temps propre de chaque marqueur (avec ses 3 premiers appelants), ajouté au total.
        static void Moyenner(int index)
        {
            using (var vue = ProfilerDriver.GetHierarchyFrameDataView(index, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                       HierarchyFrameDataView.columnSelfTime, false))
            {
                if (vue == null || !vue.valid) return;
                imagesMoyennees++;
                var pile = new Stack<int>();
                var enfants = new List<int>();
                var ancetres = new List<int>();
                pile.Push(vue.GetRootItemID());
                while (pile.Count > 0)
                {
                    int id = pile.Pop();
                    vue.GetItemChildren(id, enfants);
                    foreach (int e in enfants) pile.Push(e);
                    float propre = vue.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnSelfTime);
                    if (propre < 0.05f) continue;
                    vue.GetItemAncestors(id, ancetres);
                    string nomIci = vue.GetItemName(id);
                    var chaine = new List<string> { nomIci };
                    bool dansEditeur = nomIci == "EditorLoop";
                    foreach (int a in ancetres)
                    {
                        string nom = vue.GetItemName(a);
                        if (nom == "EditorLoop") dansEditeur = true;
                        if (nom.StartsWith("PlayerLoop") || nom == "Main Thread" || nom.Length == 0 || chaine.Count >= 4) continue;
                        chaine.Add(nom);
                    }
                    if (dansEditeur) totalEditeur += propre; else totalJeu += propre;
                    string cle = (dansEditeur ? "[éditeur] " : "") + string.Join(" ← ", chaine);
                    parImage.TryGetValue(cle, out float total);
                    parImage[cle] = total + propre;
                }
            }
        }

        // Ce qui a pris le temps dans une image lente : les plus gros temps propres, chacun avec la chaîne de ses appelants.
        static string Detailler(int index)
        {
            var t = new StringBuilder();
            using (var vue = ProfilerDriver.GetHierarchyFrameDataView(index, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                       HierarchyFrameDataView.columnSelfTime, false))
            {
                if (vue == null || !vue.valid) return "  (image illisible)";
                var lignes = new List<(int id, float propre)>();
                var pile = new Stack<int>();
                var enfants = new List<int>();
                pile.Push(vue.GetRootItemID());
                while (pile.Count > 0)
                {
                    int id = pile.Pop();
                    lignes.Add((id, vue.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnSelfTime)));
                    vue.GetItemChildren(id, enfants);
                    foreach (int e in enfants) pile.Push(e);
                }
                var ancetres = new List<int>();
                int rang = 0;
                // (2026-12-09) l'éditeur est mesuré aussi : ce qui est sous « EditorLoop » est marqué [éditeur] ; une saccade dont le plus
                // gros temps est l'éditeur est comptée à part (pas un coupable du jeu, mais son détail est là)
                bool SousEditeur(int id)
                {
                    if (vue.GetItemName(id) == "EditorLoop") return true;
                    vue.GetItemAncestors(id, ancetres);
                    foreach (int a in ancetres) if (vue.GetItemName(a) == "EditorLoop") return true;
                    return false;
                }
                bool editeur = lignes.Count > 0 && SousEditeur(lignes.OrderByDescending(x => x.propre).First().id);
                if (editeur) { imagesEditeur++; t.AppendLine("      (surtout l'éditeur de Unity, pas le jeu : son détail ci-dessous, marqué [éditeur])"); }
                foreach (var (id, propre) in lignes.OrderByDescending(x => x.propre).Take(8))
                {
                    bool ligneEditeur = SousEditeur(id);
                    vue.GetItemAncestors(id, ancetres);
                    // la chaîne : le marqueur, puis ses appelants (sans les grandes boucles de Unity, qui n'apprennent rien)
                    var chaine = new List<string> { vue.GetItemName(id) };
                    foreach (int a in ancetres)
                    {
                        string nom = vue.GetItemName(a);
                        if (nom.StartsWith("PlayerLoop") || nom == "Main Thread" || nom.Length == 0) continue;
                        chaine.Add(nom);
                        if (chaine.Count >= 5) break;
                    }
                    string cle = (ligneEditeur ? "[éditeur] " : "") + string.Join(" ← ", chaine);
                    float appels = vue.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnCalls);
                    t.AppendLine($"      {propre,7:0.0} ms propre, {appels,5:0} appels  {cle}");
                    if (rang++ < CoupablesParImage && propre > 1f)
                    {
                        coupables.TryGetValue(cle, out var c);
                        coupables[cle] = (c.fois + 1, c.ms + propre);
                    }
                }
            }
            return t.ToString();
        }

        static void Ecrire(bool interrompue)
        {
            LireNouvelles();
            DetaillerEnAttente(true);
            var t = new StringBuilder();
            t.AppendLine($"Mesure des saccades : {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}{(interrompue ? " (interrompue : sortie du Play)" : "")}");
            t.AppendLine($"Scène : {UnityEngine.SceneManagement.SceneManager.GetActiveScene().path}");
            var cam = Camera.main;
            if (cam) t.AppendLine($"Caméra à la fin : {cam.transform.position:F0}");
            if (temps.Count == 0)
            {
                t.AppendLine("Aucune image lue (ouvre Window > Analysis > Profiler une fois, puis relance).");
            }
            else
            {
                var tri = temps.OrderBy(x => x).ToList();
                float moyenne = temps.Average();
                t.AppendLine($"Images : {temps.Count} en {EditorApplication.timeSinceStartup - debutMesure:0} s ; moyenne {moyenne:0.0} ms ({1000f / moyenne:0} images/s), " +
                             $"médiane {tri[tri.Count / 2]:0.0} ms, 99 % sous {tri[(int)(tri.Count * 0.99f)]:0.0} ms, pire {tri[tri.Count - 1]:0.0} ms");
                t.AppendLine($"Saccades : {temps.Count(x => x > Seuil)} images de plus de {Seuil:0} ms, {temps.Count(x => x > 100f)} de plus de 100 ms, " +
                             $"{temps.Count(x => x > 250f)} de plus de 250 ms.");
                t.AppendLine($"Dont {imagesEditeur} saccades surtout dues à l'éditeur (leurs coupables marqués [éditeur]).");
                t.AppendLine("(Mesuré dans l'éditeur, Profiler allumé : un peu plus lent que le vrai jeu.)");
            }
            t.AppendLine();
            t.AppendLine($"== Ce que coûte une image ordinaire, en moyenne ({imagesMoyennees} images détaillées, jeu et éditeur ; temps propre) ==");
            if (imagesMoyennees > 0)
            {
                t.AppendLine($"  (en gros : jeu et rendu {totalJeu / imagesMoyennees:0.0} ms, éditeur {totalEditeur / imagesMoyennees:0.0} ms par image)");
                foreach (var kv in parImage.OrderByDescending(k => k.Value).Take(40))
                    t.AppendLine($"  {kv.Value / imagesMoyennees,7:0.00} ms  {kv.Key}");
            }
            t.AppendLine();
            t.AppendLine($"== Les coupables qui reviennent (les {CoupablesParImage} plus gros de chaque saccade, temps propre cumulé) ==");
            foreach (var kv in coupables.OrderByDescending(k => k.Value.ms).Take(25))
                t.AppendLine($"  {kv.Value.ms,8:0.0} ms en {kv.Value.fois,3} saccades  {kv.Key}");
            t.AppendLine();
            t.AppendLine($"== Les {ImagesDetaillees} pires images (à quel moment de la mesure, ce qui y a pris le temps) ==");
            foreach (var (index, ms, quand, detail) in lentes.OrderByDescending(x => x.ms).Take(ImagesDetaillees))
            {
                t.AppendLine($"  Image {index} : {ms:0.0} ms, à {quand:0.0} s");
                t.Append(detail);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(Journal));
            File.WriteAllText(Journal, t.ToString(), Encoding.UTF8);
            Debug.Log($"Ranch : mesure des saccades finie : {lentes.Count} images de plus de {Seuil:0} ms ; {Journal}");
        }
    }
}
