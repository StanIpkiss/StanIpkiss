using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le projet de dialogues Yarn des PNJ (Docs/Pnj.md, « Architecture des dialogues ») : « Ranch > PNJ > Préparer les dialogues (Yarn) ».
    // Crée une fois Assets/_Sandbox/VieDesPnj/Dialogues/Dialogues.yarnproject (par l'API de Yarn : le format dépend de sa version), qui
    // prend tous les fichiers .yarn du dossier, langue de base : français. Les dialogues s'écrivent dans les .yarn (VS Code + extension
    // Yarn Spinner pour le graphe). Rien n'est écrasé.
    public static class PreparerDialogues
    {
        public const string Dossier = "Assets/_Sandbox/VieDesPnj/Dialogues";
        public const string CheminProjet = Dossier + "/Dialogues.yarnproject";

        [OutilRanch("Ranch/PNJ/Préparer les dialogues (Yarn)")]
        public static Yarn.Unity.YarnProject Preparer()
        {
            Directory.CreateDirectory(Dossier);
            if (!File.Exists(CheminProjet))
            {
                var projet = new Yarn.Compiler.Project();
                projet.SourceFilePatterns = new[] { "**/*.yarn" };
                projet.BaseLanguage = "fr";
                projet.SaveToFile(CheminProjet);
                AssetDatabase.ImportAsset(CheminProjet);
                Debug.Log($"PNJ : projet de dialogues créé -> {CheminProjet}");
            }
            AssetDatabase.Refresh();
            var asset = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(CheminProjet);
            if (!asset) Debug.LogError($"PNJ : {CheminProjet} ne s'importe pas comme projet Yarn (voir la console).");
            return asset;
        }
    }
}
