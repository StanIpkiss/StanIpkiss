using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ranch.Editeur
{
    // L'interface du jeu (canvas « plein écran ») est dessinée par Unity comme un immense panneau dans la vue
    // Scene : elle cache le ranch. On la masque dans la vue Scene seulement (le jeu l'affiche toujours) à chaque
    // ouverture de scène. Menu « Ranch > Interface dans la vue Scene » pour la montrer ou la cacher à nouveau.
    [InitializeOnLoad]
    static class InterfaceCacheeDansScene
    {
        const string Cle = "Ranch.InterfaceVisibleDansScene";
        const string CheminMenu = "Ranch/Interface dans la vue Scene";

        static bool Visible
        {
            get => EditorPrefs.GetBool(Cle, false);
            set => EditorPrefs.SetBool(Cle, value);
        }

        static InterfaceCacheeDansScene()
        {
            EditorSceneManager.sceneOpened += (_, _) => Appliquer();
            EditorApplication.delayCall += Appliquer;
        }

        [MenuItem(CheminMenu)]
        static void Basculer()
        {
            Visible = !Visible;
            Appliquer();
        }

        [MenuItem(CheminMenu, true)]
        static bool Coche()
        {
            Menu.SetChecked(CheminMenu, Visible);
            return true;
        }

        static void Appliquer()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                foreach (var racine in scene.GetRootGameObjects())
                    foreach (var canvas in racine.GetComponentsInChildren<Canvas>(true))
                    {
                        if (!canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace) continue;
                        if (Visible) SceneVisibilityManager.instance.Show(canvas.gameObject, true);
                        else SceneVisibilityManager.instance.Hide(canvas.gameObject, true);
                    }
            }
        }
    }
}
