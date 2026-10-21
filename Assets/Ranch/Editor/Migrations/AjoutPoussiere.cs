using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer : une scène qui a déjà sa poussière est laissée telle quelle) : pose la poussière du
    // désert (prefab Meteo/PoussiereSable, créé s'il n'existe pas) dans la scène ouverte, branchée sur son terrain, sans
    // reconstruire la scène. Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        public static void AjouterPoussiereSceneOuverte()
        {
            if (Object.FindAnyObjectByType<PoussiereSable>(FindObjectsInactive.Include))
            {
                Debug.Log("Ranch : la scène a déjà sa poussière du désert, rien n'est touché.");
                return;
            }
            var terrain = Object.FindAnyObjectByType<Terrain>();
            if (!terrain) Debug.LogWarning("Ranch : pas de terrain dans la scène : la poussière ne se lèvera nulle part (elle lit la couche « Sable » du terrain).");
            AjouterPoussiere(AssetDatabase.LoadAssetAtPath<Material>(CheminMateriauParticules), terrain);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Ranch : poussière du désert ajoutée à la scène ouverte (enregistre la scène).");
        }
    }
}
