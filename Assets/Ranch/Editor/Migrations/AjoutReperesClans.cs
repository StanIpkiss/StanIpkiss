using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer : un domaine qui a déjà son repère est laissé tel quel) : pose le repère de la vue
    // Scene (RepereCarte) sur les domaines des clans de la scène ouverte (Domaine des Hill, des Reed, des Fox), sans
    // reconstruire la carte. Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        public static void AjouterReperesClans()
        {
            int poses = 0;
            foreach (var (nomDomaine, _, _) in ReperesClans)
            {
                var domaine = GameObject.Find(nomDomaine);
                if (domaine && AjouterRepereClan(domaine.transform)) poses++;
            }
            if (poses > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log(poses > 0 ? $"Ranch : {poses} repère(s) de clan ajouté(s) (enregistre la scène)." : "Ranch : aucun domaine de clan sans repère dans la scène ouverte, rien n'est touché.");
        }
    }
}
