using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (à lancer une fois) : le prefab Mangeoire reçoit le mini-jeu du remplissage (couper le sac,
    // verser) et son repère. Ajout seulement : ses réglages ne bougent pas. Les mangeoires des poulaillers
    // (instances du prefab) l'ont aussitôt.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Ajouter le remplissage de la mangeoire")]
        public static void AjouterRemplissageMangeoire()
        {
            var prefab = TrouverPrefab(PrefabMangeoire);
            if (!prefab)
            {
                Debug.LogWarning("Ranch : pas de prefab Mangeoire : lance d'abord « Ajouter les graines et les mangeoires des poules ».");
                return;
            }
            bool fait = false;
            var reglages = ChargerOuCreerReglages();
            ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
            {
                var mangeoire = contenu.GetComponent<Mangeoire>();
                if (!mangeoire || contenu.GetComponent<RemplissageMangeoire>()) return false;
                AjouterRemplissage(mangeoire, reglages);
                return fait = true;
            });
            AssetDatabase.SaveAssets();
            Debug.Log(fait ? "Ranch : remplissage ajouté au prefab Mangeoire." : "Ranch : la mangeoire a déjà son remplissage, rien n'est touché.");
        }
    }
}
