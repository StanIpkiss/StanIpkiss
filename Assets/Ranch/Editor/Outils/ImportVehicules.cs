using UnityEditor;
using UnityEngine;

namespace Ranch
{
    // Import des véhicules du kit Blender (DonttouchmyranchVehicules.blend → Assets/Ranch/Modeles/Vehicules, 2026-11-15) :
    // corrige deux défauts de l'export FBX de Blender, à chaque import (donc aussi après un nouvel export).
    // - La palette (M_Ranch_Palette) pointe vers une image emballée dans le .blend, sans extension : Unity ne la trouve
    //   pas et le véhicule sort gris. AssurerPalette le relie à un vrai matériau avec ranch_palette.png.
    // - Les roues avant (Wheel_* sous SteerPivot_*) sortent décalées sous leur pivot : dans Blender elles sont pile sur
    //   le pivot, sans rotation (comme les roues arrière). On les y remet.
    class ImportVehicules : AssetPostprocessor
    {
        const string Dossier = "Assets/Ranch/Modeles/Vehicules/", MateriauPalette = "M_Ranch_Palette", Palette = "ranch_palette";

        bool EstVehicule => assetPath.Replace('\\', '/').StartsWith(Dossier);

        void OnPreprocessTexture()
        {
            // Une palette : des cases de couleur unie, sans mélange entre voisines.
            if (!EstVehicule || System.IO.Path.GetFileNameWithoutExtension(assetPath) != Palette) return;
            var importeur = (TextureImporter)assetImporter;
            importeur.filterMode = FilterMode.Point;
            importeur.mipmapEnabled = false;
            // Sans compression : la compression de Unity mélange les cases d'une petite palette et fausse les couleurs.
            importeur.textureCompression = TextureImporterCompression.Uncompressed;
        }

        // Le matériau de la palette : un vrai matériau du projet (M_Ranch_Palette.mat, à côté du modèle, URP Lit avec
        // ranch_palette.png), relié au FBX par l'importeur (remap) ; il tient aux réexports et Benjamin peut le régler.
        // Créé une fois par le menu de réparation (pas pendant un import : on ne crée pas d'asset en important).
        public static bool AssurerPalette(string cheminModele)
        {
            var importeur = AssetImporter.GetAtPath(cheminModele) as ModelImporter;
            if (!importeur) return false;
            string dossier = System.IO.Path.GetDirectoryName(cheminModele).Replace('\\', '/');
            string cheminMat = $"{dossier}/{MateriauPalette}.mat";
            var materiau = AssetDatabase.LoadAssetAtPath<Material>(cheminMat);
            if (!materiau)
            {
                var image = TrouverPalette(dossier);
                if (!image) { Debug.LogWarning($"[ImportVehicules] {Palette}.png introuvable : le véhicule restera gris."); return false; }
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) { Debug.LogWarning("[ImportVehicules] Shader URP Lit introuvable."); return false; }
                materiau = new Material(shader) { name = MateriauPalette };
                materiau.SetTexture("_BaseMap", image);
                materiau.SetColor("_BaseColor", Color.white);
                materiau.SetFloat("_Smoothness", 0.1f);
                materiau.SetFloat("_Metallic", 0f);
                AssetDatabase.CreateAsset(materiau, cheminMat);
                Debug.Log($"[ImportVehicules] Matériau créé : {cheminMat}");
            }
            var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), MateriauPalette);
            if (importeur.GetExternalObjectMap().TryGetValue(id, out var deja) && deja == materiau) return false;
            importeur.AddRemap(id, materiau);
            importeur.SaveAndReimport();
            return true;
        }

        static Texture2D TrouverPalette(string dossier)
        {
            var voisine = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dossier}/{Palette}.png");
            if (voisine) return voisine;
            foreach (var guid in AssetDatabase.FindAssets(Palette + " t:Texture2D"))
            {
                var chemin = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(chemin) == Palette) return AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
            }
            return null;
        }

        void OnPostprocessModel(GameObject racine)
        {
            if (!EstVehicule) return;
            foreach (var t in racine.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("Wheel_") || !t.parent || !t.parent.name.StartsWith("SteerPivot_")) continue;
                t.localPosition = Vector3.zero;
                t.localRotation = Quaternion.identity;
            }
        }
    }
}
