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
            // (2026-12-09, saccades de l'éditeur sur la carte de debug) En Play, la hiérarchie change sans arrêt (objets créés, détruits,
            // déplacés) : à chaque fois, toute la scène était parcourue pour compter les interfaces, et chaque interface en plus les
            // faisait toutes recacher (avec tous leurs enfants). En Play : au plus une fois toutes les 2 s.
            EditorApplication.hierarchyChanged += () =>
            {
                if (EditorApplication.isPlaying) { aVoir = true; return; }
                Compter();
            };
            EditorApplication.update += () =>
            {
                if (!aVoir || !EditorApplication.isPlaying || EditorApplication.timeSinceStartup < prochainCompte) return;
                aVoir = false;
                prochainCompte = EditorApplication.timeSinceStartup + 2.0;
                Compter();
            };
        }

        static bool aVoir;
        static double prochainCompte;

        static void Compter()
        {
            int nombre = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            if (nombre == canvasVus) return;
            canvasVus = nombre;
            Appliquer();
        }

        [OutilRanch(CheminMenu, Coche = nameof(Visible))]
        static void Basculer()
        {
            Visible = !Visible;
            Appliquer();
        }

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
