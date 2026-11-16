using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les pièces de personnalisation du cheval (crinières, queues, corps : voir Docs/Outils.md et CLAUDE.md « plusieurs variantes »),
    // exportées par Tools/Blender/export_pieces_cheval.py dans Modeles/Cheval/Pieces/. À chaque import :
    //  - la première fois seulement (les réglages que Benjamin change ensuite sont gardés) : pas d'animation (les clips sont dans
    //    Cheval.fbx), normales importées (facettes plates), ni caméra ni lumière, os en Transform ;
    //  - les matériaux du FBX sont remplacés par ChevalPelage ou ChevalCrins (couleurs dans les sommets), sauf un remplacement posé à la main ;
    //  - contrôle : la pièce ne doit utiliser que des os du squelette de Cheval.fbx (même squelette pour toutes les variantes) et avoir ses
    //    couleurs de sommets. Un défaut = une erreur dans la console.
    // Rien n'est branché dans le jeu : comment les pièces sont assemblées et proposées reste à décider avec Benjamin.
    public class ImportPiecesCheval : AssetPostprocessor
    {
        const string Dossier = "Assets/Ranch/Modeles/Cheval/Pieces/";
        const string CheminCheval = "Assets/Ranch/Modeles/Cheval/Cheval.fbx";
        const string DossierMateriaux = "Assets/Ranch/Genere/Materiaux/";

        static bool EstPiece(string chemin) => chemin.StartsWith(Dossier) && chemin.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase);

        void OnPreprocessModel()
        {
            if (!EstPiece(assetPath) || !assetImporter.importSettingsMissing) return;
            var importeur = (ModelImporter)assetImporter;
            importeur.animationType = ModelImporterAnimationType.Generic;
            importeur.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importeur.importAnimation = false;
            importeur.importNormals = ModelImporterNormals.Import;
            importeur.importBlendShapes = true;     // chaque pièce porte les morphologies du cheval (Athletique, Robuste)
            importeur.importCameras = false;
            importeur.importLights = false;
            importeur.optimizeGameObjects = false;
        }

        void OnPostprocessModel(GameObject racine)
        {
            if (!EstPiece(assetPath)) return;
            var pelage = AssetDatabase.LoadAssetAtPath<Material>(DossierMateriaux + "ChevalPelage.mat");
            var crins = AssetDatabase.LoadAssetAtPath<Material>(DossierMateriaux + "ChevalCrins.mat");
            if (!pelage || !crins) return;
            foreach (var rendu in racine.GetComponentsInChildren<Renderer>(true))
            {
                var mats = rendu.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    // Un matériau du projet posé à la main (remplacement dans l'importeur) est gardé.
                    if (mats[i] && !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mats[i])) && AssetDatabase.GetAssetPath(mats[i]) != assetPath) continue;
                    string nom = (mats[i] ? mats[i].name : rendu.name).ToLowerInvariant();
                    mats[i] = nom.Contains("crin") || nom.Contains("queue") || nom.Contains("criniere") ? crins : pelage;
                }
                rendu.sharedMaterials = mats;
            }
        }

        static void OnPostprocessAllAssets(string[] importes, string[] supprimes, string[] deplaces, string[] anciens)
        {
            var pieces = importes.Where(EstPiece).ToList();
            if (pieces.Count == 0) return;
            // Le contrôle lit Cheval.fbx : attendre la fin de l'import en cours.
            EditorApplication.delayCall += () => { foreach (var p in pieces) Controler(p); };
        }

        [OutilRanch("Ranch/Outils/Contrôler les pièces du cheval")]
        static void ControlerTout()
        {
            var chemins = AssetDatabase.FindAssets("t:Model", new[] { Dossier.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath).Where(EstPiece).ToList();
            foreach (var p in chemins) Controler(p);
            Debug.Log($"Pièces du cheval : {chemins.Count} contrôlée(s).");
        }

        static void Controler(string chemin)
        {
            var piece = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            var cheval = AssetDatabase.LoadAssetAtPath<GameObject>(CheminCheval);
            if (!piece) return;
            var os = cheval ? new HashSet<string>(cheval.GetComponentsInChildren<Transform>(true).Select(t => t.name)) : null;
            foreach (var peau in piece.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (os != null)
                {
                    var inconnus = peau.bones.Where(b => b && !os.Contains(b.name)).Select(b => b.name).ToList();
                    if (inconnus.Count > 0)
                        Debug.LogError($"Pièce {chemin} : {inconnus.Count} os absent(s) du squelette du cheval ({string.Join(", ", inconnus.Take(8))}) : " +
                                       "la pièce ne suivra pas les animations. Même squelette, mêmes noms que Cheval_RigPack.", piece);
                }
                var maillage = peau.sharedMesh;
                if (maillage && !maillage.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color))
                    Debug.LogError($"Pièce {chemin} : « {maillage.name} » n'a pas de couleurs de sommets (couche « Col ») : elle sera grise.", piece);
            }
            if (piece.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length == 0)
                Debug.LogError($"Pièce {chemin} : aucun maillage pondéré (modificateur Armature sur Cheval_RigPack manquant ?).", piece);
        }
    }
}
