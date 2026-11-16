using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les sons du cheval (Assets/Ranch/Sons/Cheval/…) sont joués en 3D, chacun depuis son sabot (SabotsCheval) : importés en MONO (un fichier stéréo
    // garde son image gauche-droite autour de l'oreille et le coup semble venir de partout, pas du sabot ; Grass1/Grass2 étaient en stéréo),
    // préchargés et décompressés au chargement (sons courts : pas d'attente au premier coup). À chaque import d'un fichier de ce dossier.
    public class ImportSonsCheval : AssetPostprocessor
    {
        const string Dossier = "Assets/Ranch/Sons/Cheval/";

        // Seulement à la première importation d'un fichier (ou par le menu ci-dessous) : un réglage changé ensuite à la main sur un son est gardé.
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Dossier) || !(assetImporter.importSettingsMissing || forcer)) return;
            var import = (AudioImporter)assetImporter;
            import.forceToMono = true;
            var reglage = import.defaultSampleSettings;
            reglage.loadType = AudioClipLoadType.DecompressOnLoad;
            reglage.preloadAudioData = true;
            import.defaultSampleSettings = reglage;
        }

        // Pour les fichiers déjà là : les réimporter (une fois, et depuis le menu).
        static bool forcer;

        [OutilRanch("Ranch/Outils/Sons du cheval : réimporter en mono")]
        public static void Reimporter()
        {
            if (!AssetDatabase.IsValidFolder(Dossier.TrimEnd('/'))) return;   // pas encore de sons (projet tout neuf)
            int n = 0;
            forcer = true;
            try
            {
                foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Dossier.TrimEnd('/') }))
                {
                    AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
                    n++;
                }
            }
            finally { forcer = false; }
            Debug.Log($"Ranch : sons du cheval : {n} fichier(s) réimporté(s) en mono, préchargés.");
        }

        static string Cle => "Ranch.SonsChevalMono1." + Application.dataPath.GetHashCode();

        [InitializeOnLoadMethod]
        static void UneFois()
        {
            EditorApplication.delayCall += QuandPret;
        }

        static void QuandPret()
        {
            if (Application.isBatchMode || EditorPrefs.GetBool(Cle, false)) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += QuandPret;
                return;
            }
            EditorPrefs.SetBool(Cle, true);
            Reimporter();
        }
    }
}
