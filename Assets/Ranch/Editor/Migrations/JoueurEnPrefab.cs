using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ranch.Editeur
{
    // Migration (à lancer une fois) : le joueur, construit directement dans chaque scène générée, devient une
    // instance du prefab Prefabs/Joueur/Joueur. Le prefab est fait à partir du joueur de la première scène
    // traitée ; dans les autres, le joueur est relié à ce prefab sans être reconstruit : ce qui diffère (réglages
    // faits à la main, liens vers la scène, objets en plus) reste sur l'instance. Les autres objets qui pointent
    // vers le joueur (interface, inventaire, sauvegarde…) gardent leurs liens.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Mettre le joueur en prefab")]
        public static void MettreJoueurEnPrefab() =>
            ModifierScenesGenerees("joueur en prefab (Prefabs/Joueur/Joueur)", _ =>
            {
                var faits = new List<string>();
                var scene = SceneManager.GetActiveScene();
                var joueur = scene.GetRootGameObjects().Select(r => r.GetComponent<Joueur>()).FirstOrDefault(j => j);
                if (!joueur || PrefabUtility.IsPartOfPrefabInstance(joueur.gameObject)) return faits;

                var prefab = TrouverPrefab(PrefabJoueur);
                if (!prefab)
                {
                    CreerDossier(DossierRanch, "Prefabs");
                    CreerDossier(DossierPrefabs, DossierJoueur);
                    string chemin = $"{DossierPrefabs}/{DossierJoueur}/{PrefabJoueur}.prefab";
                    PrefabUtility.SaveAsPrefabAssetAndConnect(joueur.gameObject, chemin, InteractionMode.AutomatedAction);
                    faits.Add($"prefab créé à partir de ce joueur ({chemin})");
                    return faits;
                }
                PrefabUtility.ConvertToPrefabInstance(joueur.gameObject, prefab, new ConvertToPrefabInstanceSettings
                {
                    // Ce que le prefab n'a pas (objets, composants en plus dans cette scène) reste sur l'instance.
                    componentsNotMatchedBecomesOverride = true,
                    gameObjectsNotMatchedBecomesOverride = true,
                }, InteractionMode.AutomatedAction);
                faits.Add("joueur relié au prefab");
                return faits;
            });
    }
}
