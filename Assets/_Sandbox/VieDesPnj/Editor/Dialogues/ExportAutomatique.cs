using System.Collections.Generic;
using UnityEditor;

namespace Ranch.Editeur
{
    // Un graphe de dialogue changé sur le disque (écrit par Claude, récupéré d'une sauvegarde, copié…) : son .yarn est réécrit tout seul
    // (2026-11-14 : le graphe du chef des Reed avait changé mais le jeu lisait encore l'ancien .yarn, tant que la fenêtre des dialogues ne
    // l'avait pas rouvert ; Benjamin : « il me dit Encore toi alors que je lui dois un service »). ExportYarn n'écrit rien si rien n'a changé.
    public class ExportAutomatique : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] importes, string[] supprimes, string[] deplaces, string[] anciens)
        {
            var graphes = new List<string>();
            foreach (var chemin in importes)
                if (chemin.EndsWith(".asset") && AssetDatabase.GetMainAssetTypeAtPath(chemin) == typeof(GrapheDialogue)) graphes.Add(chemin);
            if (graphes.Count == 0) return;
            // après l'import en cours (écrire un .yarn relance un import)
            EditorApplication.delayCall += () =>
            {
                foreach (var chemin in graphes)
                {
                    var g = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(chemin);
                    if (g) ExportYarn.Ecrire(g);
                }
            };
        }

        // Les règles de l'export ont changé (ExportYarn.Version) : tous les dialogues sont réécrits une fois, au prochain chargement des
        // scripts (2026-11-14 : l'écran du PNJ, #ecran / #mission / #aurevoir).
        const string CleVersion = "Ranch.Dialogues.VersionExport";

        [UnityEditor.Callbacks.DidReloadScripts]
        static void ApresCompilation()
        {
            if (EditorPrefs.GetInt(CleVersion, 0) == ExportYarn.Version) return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;   // au prochain chargement hors Play
                int n = 0;
                foreach (var guid in AssetDatabase.FindAssets("t:GrapheDialogue"))
                {
                    var g = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(AssetDatabase.GUIDToAssetPath(guid));
                    if (!g) continue;
                    ExportYarn.Ecrire(g);
                    n++;
                }
                EditorPrefs.SetInt(CleVersion, ExportYarn.Version);
                UnityEngine.Debug.Log($"Dialogues : {n} dialogue(s) réécrit(s) (règles de l'export, version {ExportYarn.Version}).");
            };
        }
    }
}
