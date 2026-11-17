using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le menu « Ranch > Migrations » s'allonge à chaque migration. Cette fenêtre range celles qui sont déjà jouées : leur fichier (et son .meta)
    // part dans `Sauvegardes/Migrations-rangees/` (hors de Assets : plus compilé, plus dans le menu), rien n'est détruit ; « Remettre » le
    // ramène. Une migration dont on voit qu'un nom sert ailleurs est grisée ; comme ce repérage par le texte n'est pas sûr (premier essai :
    // compilation cassée), `GardeCompilation` remet après coup celles dont la compilation a besoin. Voir Docs/Outils.md.
    public class RangementMigrations : EditorWindow
    {
        const string DossierMigrations = "Assets/Ranch/Editor/Migrations";
        const string DossierRange = "Sauvegardes/Migrations-rangees";

        class Migration
        {
            public string chemin, nom;
            public List<string> menus = new List<string>();
            public string utiliseePar;   // null : peut être rangée
            public bool coche;
        }

        List<Migration> migrations = new List<Migration>();
        List<string> rangees = new List<string>();
        Vector2 defilement;

        [OutilRanch("Ranch/Outils/Ranger les migrations jouées")]
        static void Ouvrir() => GetWindow<RangementMigrations>("Migrations").Analyser();

        void OnEnable() => Analyser();

        void Analyser()
        {
            migrations.Clear();
            var autres = Directory.GetFiles("Assets", "*.cs", SearchOption.AllDirectories).Select(f => f.Replace('\\', '/')).ToList();
            var textes = autres.ToDictionary(f => f, File.ReadAllText);
            foreach (var chemin in Directory.GetFiles(DossierMigrations, "*.cs").Select(f => f.Replace('\\', '/')).OrderBy(f => f))
            {
                string texte = textes[chemin];
                var m = new Migration { chemin = chemin, nom = Path.GetFileNameWithoutExtension(chemin) };
                // les outils sont des [OutilRanch("Ranch/…")] depuis le 2026-11-16 (plus des MenuItem : la liste des menus restait vide)
                foreach (Match x in Regex.Matches(texte, "OutilRanch\\(\\s*\"(Ranch/[^\"]+)\""))
                    m.menus.Add(x.Groups[1].Value.Replace("Ranch/Migrations/", ""));
                m.utiliseePar = Utilisation(chemin, texte, textes);
                migrations.Add(m);
            }
            rangees = Directory.Exists(DossierRange)
                ? Directory.GetFiles(DossierRange, "*.cs").Select(f => f.Replace('\\', '/')).OrderBy(f => f).ToList()
                : new List<string>();
        }

        // Un autre fichier utilise-t-il ce qu'elle déclare ? N'importe quel type à elle (classe, struct, enum : appelé OU utilisé comme type,
        // « new GeometrieTonTerrain » — oublié la première fois, la compilation a cassé), et, dans une classe partagée (« partial class
        // ConstructeurScene »), toute méthode, constante ou champ, même privés (les autres morceaux de la classe les voient). Un nom aussi
        // déclaré dans le fichier qui l'utilise ne compte pas. Rend le premier fichier qui l'utilise, ou null.
        static string Utilisation(string chemin, string texte, Dictionary<string, string> textes)
        {
            var noms = new List<string>();
            foreach (Match c in Regex.Matches(texte, "(?<!partial\\s)(?:class|struct|enum|interface)\\s+(\\w+)")) noms.Add(c.Groups[1].Value);
            if (Regex.IsMatch(texte, "partial\\s+class\\s+\\w+"))
            {
                foreach (Match f in Regex.Matches(texte, "static\\s+[\\w<>\\[\\],\\.]+\\s+(\\w+)\\s*\\(")) noms.Add(f.Groups[1].Value);
                foreach (Match f in Regex.Matches(texte, "(?:const|static)\\s+[\\w<>\\[\\],\\.]+\\s+(\\w+)\\s*[=;]")) noms.Add(f.Groups[1].Value);
            }
            noms = noms.Distinct().ToList();
            foreach (var kv in textes)
            {
                if (kv.Key == chemin) continue;
                foreach (var n in noms)
                {
                    if (!Regex.IsMatch(kv.Value, "\\b" + Regex.Escape(n) + "\\b")) continue;
                    // déclaré aussi dans cet autre fichier (une méthode « Regler » à lui) : ce n'est pas le même
                    if (Regex.IsMatch(kv.Value, "(?:class|struct|enum|interface)\\s+" + Regex.Escape(n) + "\\b") ||
                        Regex.IsMatch(kv.Value, "[\\w>\\]]\\s+" + Regex.Escape(n) + "\\s*(?:\\(|=|;)")) continue;
                    return $"{Path.GetFileName(kv.Key)} ({n})";
                }
            }
            return null;
        }

        void OnGUI()
        {
            EditorGUILayout.HelpBox("Coche les migrations déjà jouées (dans toutes tes scènes et prefabs), puis « Ranger ». Leur fichier va dans " +
                                    DossierRange + " : elles quittent le menu, rien n'est détruit (« Remettre » les ramène).", MessageType.Info);
            defilement = EditorGUILayout.BeginScrollView(defilement);
            EditorGUILayout.LabelField("Dans le projet", EditorStyles.boldLabel);
            foreach (var m in migrations)
            {
                using (new EditorGUI.DisabledScope(m.utiliseePar != null))
                {
                    m.coche = EditorGUILayout.ToggleLeft($"{m.nom}  —  {string.Join(" ; ", m.menus.DefaultIfEmpty("(pas de menu)"))}", m.coche && m.utiliseePar == null);
                }
                if (m.utiliseePar != null) EditorGUILayout.LabelField("      utilisée par " + m.utiliseePar + " : ne peut pas être rangée", EditorStyles.miniLabel);
            }
            if (rangees.Count > 0)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Rangées", EditorStyles.boldLabel);
                foreach (var r in rangees.ToList())
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField(Path.GetFileNameWithoutExtension(r));
                        if (GUILayout.Button("Remettre", GUILayout.Width(90))) Remettre(r);
                    }
            }
            EditorGUILayout.EndScrollView();
            using (new EditorGUILayout.HorizontalScope())
            {
                var cochees = migrations.Where(m => m.coche).ToList();
                using (new EditorGUI.DisabledScope(cochees.Count == 0))
                    if (GUILayout.Button($"Ranger les {cochees.Count} cochées")) Ranger(cochees);
                if (GUILayout.Button("Tout cocher (rangeables)", GUILayout.Width(170)))
                    foreach (var m in migrations) m.coche = m.utiliseePar == null;
                if (GUILayout.Button("Actualiser", GUILayout.Width(90))) Analyser();
            }
        }

        void Ranger(List<Migration> cochees)
        {
            string liste = string.Join("\n", cochees.Select(m => "• " + m.nom));
            if (!EditorUtility.DisplayDialog("Ranger les migrations", $"Sortir ces {cochees.Count} migrations du projet (vers {DossierRange}) ?\n\n{liste}", "Ranger", "Annuler"))
                return;
            Directory.CreateDirectory(DossierRange);
            var ranges = new List<string>();
            foreach (var m in cochees)
            {
                string cible = $"{DossierRange}/{Path.GetFileName(m.chemin)}";
                // Une version du même nom déjà rangée n'est plus supprimée (2026-11-17) : la nouvelle prend la date dans son nom
                // (Nom~2026-11-17_10-00-00.cs) ; « Remettre » la ramène sous son vrai nom.
                if (File.Exists(cible) || File.Exists(cible + ".meta"))
                    cible = $"{DossierRange}/{Path.GetFileNameWithoutExtension(m.chemin)}~{System.DateTime.Now:yyyy-MM-dd_HH-mm-ss}{Path.GetExtension(m.chemin)}";
                if (File.Exists(cible)) { Debug.LogWarning($"Ranch : {cible} existe déjà : {m.nom} n'est pas rangée (relance dans une seconde)."); continue; }
                File.Move(m.chemin, cible);
                if (File.Exists(m.chemin + ".meta")) File.Move(m.chemin + ".meta", cible + ".meta");
                ranges.Add(Path.GetFileName(cible));
            }
            Debug.Log($"Ranch : {ranges.Count} migrations rangées dans {DossierRange} : {string.Join(", ", ranges)}. " +
                      "Unity recompile : si une autre partie du code en a besoin, elles reviennent toutes seules.");
            GardeCompilation.Surveiller(ranges);
            AssetDatabase.Refresh();
            Analyser();
        }

        // Le filet de sécurité (2026-10-27 : un premier rangement a cassé la compilation, des types et méthodes privées d'une migration
        // servaient ailleurs) : après un rangement, Unity recompile ; s'il y a des erreurs, les migrations rangées qui déclarent un nom cité
        // dans une erreur reviennent (ou toutes, si aucun nom n'est reconnu), et on recompile, jusqu'à ce que ça passe.
        [InitializeOnLoad]
        static class GardeCompilation
        {
            const string Cle = "Ranch.RangementMigrations.lot";

            static GardeCompilation()
            {
                // Un rechargement après rangement = la compilation est passée : le rangement est définitif.
                string lot = SessionState.GetString(Cle, "");
                if (lot.Length > 0)
                {
                    SessionState.EraseString(Cle);
                    Debug.Log("Ranch : rangement des migrations terminé, le projet compile.");
                }
                UnityEditor.Compilation.CompilationPipeline.assemblyCompilationFinished += Fini;
            }

            public static void Surveiller(IEnumerable<string> fichiers) =>
                SessionState.SetString(Cle, string.Join("|", fichiers));

            static void Fini(string assemblage, UnityEditor.Compilation.CompilerMessage[] messages)
            {
                string lot = SessionState.GetString(Cle, "");
                if (lot.Length == 0) return;
                var erreurs = messages.Where(m => m.type == UnityEditor.Compilation.CompilerMessageType.Error).Select(m => m.message).ToList();
                if (erreurs.Count == 0) return;
                var noms = new HashSet<string>();
                foreach (var e in erreurs)
                    foreach (Match x in Regex.Matches(e, "'(\\w+)'")) noms.Add(x.Groups[1].Value);
                var fichiers = lot.Split('|').Where(f => File.Exists($"{DossierRange}/{f}")).ToList();
                var aRemettre = fichiers.Where(f =>
                {
                    string t = File.ReadAllText($"{DossierRange}/{f}");
                    return noms.Any(n => Regex.IsMatch(t, "(?:class|struct|enum|interface)\\s+" + n + "\\b") ||
                                         Regex.IsMatch(t, "[\\w>\\]]\\s+" + n + "\\s*(?:\\(|=|;|<)"));
                }).ToList();
                if (aRemettre.Count == 0) aRemettre = fichiers;
                var remises = new List<string>();
                foreach (var f in aRemettre)
                {
                    string cible = $"{DossierMigrations}/{NomDOrigine(f)}";
                    if (File.Exists(cible))
                    {
                        // 2026-11-17 (relecture) : un fichier du même nom est déjà dans le projet : celui-ci reste rangé, et on le dit
                        // (avant, il était compté « remis » sans l'être, et l'erreur de compilation restait sans explication).
                        Debug.LogWarning($"Ranch : la migration rangée {DossierRange}/{f} devait revenir (la compilation en a besoin), mais {cible} existe déjà : " +
                                         "elle reste rangée. Comparer les deux fichiers et garder le bon à la main.");
                        continue;
                    }
                    File.Move($"{DossierRange}/{f}", cible);
                    if (File.Exists($"{DossierRange}/{f}.meta")) File.Move($"{DossierRange}/{f}.meta", cible + ".meta");
                    remises.Add(f);
                }
                var restent = fichiers.Except(aRemettre).ToList();
                if (restent.Count == 0) SessionState.EraseString(Cle); else SessionState.SetString(Cle, string.Join("|", restent));
                if (remises.Count > 0)
                    Debug.LogWarning($"Ranch : ces migrations servent encore ailleurs, remises dans le projet : {string.Join(", ", remises.Select(Path.GetFileNameWithoutExtension))}.");
                EditorApplication.delayCall += AssetDatabase.Refresh;
            }
        }

        // Le vrai nom d'un fichier rangé : sans la date ajoutée quand une version du même nom était déjà rangée (Nom~<date>.cs → Nom.cs).
        static string NomDOrigine(string fichier) =>
            Regex.Replace(Path.GetFileName(fichier), "~\\d{4}-\\d{2}-\\d{2}_\\d{2}-\\d{2}-\\d{2}(?=\\.cs$)", "");

        void Remettre(string chemin)
        {
            string cible = $"{DossierMigrations}/{NomDOrigine(chemin)}";
            if (File.Exists(cible)) { Debug.LogWarning($"Ranch : {cible} existe déjà : rien remis."); return; }
            File.Move(chemin, cible);
            if (File.Exists(chemin + ".meta")) File.Move(chemin + ".meta", cible + ".meta");
            Debug.Log($"Ranch : migration remise : {cible}.");
            AssetDatabase.Refresh();
            Analyser();
        }
    }
}
