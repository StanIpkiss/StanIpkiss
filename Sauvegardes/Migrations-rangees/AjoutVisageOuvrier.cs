using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer : un ouvrier qui a déjà son visage est laissé tel quel) : photographie la tête de
    // l'ouvrier (prefab Employes/Ouvrier) et la lui donne comme visage, montré au PC au-dessus de ses zones.
    // Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        public static void AjouterVisageOuvrier()
        {
            var prefab = TrouverPrefab(PrefabOuvrier);
            if (!prefab)
            {
                Debug.LogWarning("Ranch : pas de prefab Ouvrier : lance d'abord « Ajouter un ouvrier à embaucher ».");
                return;
            }
            bool fait = false;
            ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
            {
                var employe = contenu.GetComponent<Employe>();
                if (!employe || employe.Visage) return false;
                Lier(employe, "visage", PhotographierVisage(contenu, PrefabOuvrier));
                fait = true;
                return true;
            });
            AssetDatabase.SaveAssets();
            Debug.Log(fait ? "Ranch : visage de l'ouvrier photographié." : "Ranch : l'ouvrier a déjà son visage, rien n'est touché.");
        }
    }
}
