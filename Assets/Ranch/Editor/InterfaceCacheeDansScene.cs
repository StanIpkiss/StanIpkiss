using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // L'interface du jeu (canvas « plein écran ») est dessinée par Unity comme un immense panneau dans la vue
    // Scene, au milieu de la carte (sa place est imposée par Unity : on ne peut pas la déplacer). On la masque dans la
    // vue Scene seulement (le jeu l'affiche toujours) : à l'ouverture d'une scène, après une construction, et dès
    // qu'une interface apparaît (un menu créé en jeu). Menu « Ranch > Interface dans la vue Scene » pour la montrer ou
    // la cacher à nouveau.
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

        static int canvasVus = -1;

        static InterfaceCacheeDansScene()
        {
            EditorSceneManager.sceneOpened += (_, _) => Appliquer();
            EditorSceneManager.sceneSaved += _ => Appliquer();
            EditorApplication.delayCall += Appliquer;
            // Une interface de plus (créée par une construction ou un menu en jeu) : on la cache aussi.
            EditorApplication.hierarchyChanged += () =>
            {
                int nombre = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
                if (nombre == canvasVus) return;
                canvasVus = nombre;
                Appliquer();
            };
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
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace) continue;
                if (Visible) SceneVisibilityManager.instance.Show(canvas.gameObject, true);
                else SceneVisibilityManager.instance.Hide(canvas.gameObject, true);
            }
        }
    }
}
