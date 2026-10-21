using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer : une maison qui a déjà son armoire est laissée telle quelle) : crée le prefab
    // Stockage/Armoire s'il n'existe pas et en pose une dans le prefab de la maison (MaisonRanch), dehors contre la
    // façade, à droite de la porte. Toutes les scènes qui ont la maison la reçoivent. Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        public static void AjouterArmoireMaison()
        {
            var maison = TrouverPrefab("MaisonRanch");
            if (!maison)
            {
                Debug.LogWarning("Ranch : pas de prefab MaisonRanch dans Assets/Ranch/Prefabs, rien à faire.");
                return;
            }
            bool ajoutee = false;
            ModifierPrefab(AssetDatabase.GetAssetPath(maison), contenu =>
            {
                if (contenu.GetComponentInChildren<Armoire>(true)) return false;
                AjouterArmoire(contenu.transform);
                ajoutee = true;
                return true;
            });
            AssetDatabase.SaveAssets();
            Debug.Log(ajoutee ? "Ranch : armoire ajoutée contre la maison (prefab MaisonRanch)." : "Ranch : la maison a déjà son armoire, rien n'est touché.");
        }
    }
}
