using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (2026-11-08) : les sols dessinés dans Blender (Docs/Exterieur.md « Les sols ») sur les couches du terrain de la carte principale.
    // Elle ne touche que les couches (Genere/Carte/<nom>.terrainlayer), pas la scène : le terrain les lit telles quelles, celui du Tutoriel aussi
    // (il partage Relief.asset). Rejouable. Les couches d'avant : Sauvegardes/Avant-sols-dessines/.
    // Les prochaines constructions de la carte font pareil d'elles-mêmes (CoucheRelief).
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Sols dessinés sur la carte")]
        public static void PoserSolsDessines()
        {
            // Neige et asphalte en 1024 px (réglage d'ImportAssetsExterieur) : réimportées pour que le réglage s'applique.
            foreach (var sol in new[] { "SolNeige", "SolAsphalte" })
                foreach (var fin in new[] { "", "Relief", "Masque" })
                    AssetDatabase.ImportAsset($"Assets/Ranch/Genere/Textures/Exterieur/{sol}{fin}.png", ImportAssetOptions.ForceUpdate);
            var couches = CouchesRelief();
            AssetDatabase.SaveAssets();
            int dessinees = 0;
            foreach (var c in couches)
                if (c && c.diffuseTexture && c.diffuseTexture.name.StartsWith("Sol")) dessinees++;
            Debug.Log($"Ranch : sols dessinés sur la carte : {dessinees} couche(s) sur {couches.Length} (HerbeSeche et RocheRouge gardent l'ancienne texture).");
        }
    }
}
