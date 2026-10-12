using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ranch.Editeur
{
    // Migration (à lancer une fois) : le script de l'abattoir passe de l'instance dans chaque scène à son prefab.
    // Le prefab PnjAcheteur est renommé PnjAbattoir (même identifiant : les scènes le gardent) et reçoit le script.
    // Dans chaque scène générée, le script qui avait été ajouté sur l'instance est retiré : ses liens (argent,
    // remorque, menu) et ses valeurs réglées passent sur celui du prefab. Rien d'autre n'est reconstruit.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Mettre l'abattoir sur son prefab")]
        public static void MigrerAbattoir()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant la migration.");
                return;
            }
            var prefab = TrouverPrefab(PrefabAbattoir);
            if (!prefab)
            {
                var ancien = TrouverPrefab("PnjAcheteur");
                if (!ancien)
                {
                    Debug.LogError("Ranch : ni PnjAbattoir ni PnjAcheteur dans Assets/Ranch/Prefabs, rien à migrer.");
                    return;
                }
                string erreur = AssetDatabase.RenameAsset(AssetDatabase.GetAssetPath(ancien), PrefabAbattoir);
                if (!string.IsNullOrEmpty(erreur))
                {
                    Debug.LogError($"Ranch : impossible de renommer PnjAcheteur en {PrefabAbattoir} ({erreur}).");
                    return;
                }
                prefab = TrouverPrefab(PrefabAbattoir);
            }

            string cheminPrefab = AssetDatabase.GetAssetPath(prefab);
            ModifierPrefab(cheminPrefab, contenu =>
            {
                if (contenu.GetComponent<Abattoir>()) return false;
                Lier(contenu.AddComponent<Abattoir>(), "reglages", ChargerOuCreerReglages());
                return true;
            });

            ModifierScenesGenerees($"abattoir mis sur son prefab ({cheminPrefab}), ses prix se règlent sur le prefab", _ =>
            {
                var faits = new List<string>();
                var scene = SceneManager.GetActiveScene();
                foreach (var go in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject))
                {
                    var abattoirs = go.GetComponents<Abattoir>();
                    var ajoute = abattoirs.FirstOrDefault(a => PrefabUtility.IsAddedComponentOverride(a));
                    var duPrefab = abattoirs.FirstOrDefault(a => !PrefabUtility.IsAddedComponentOverride(a));
                    if (!ajoute || !duPrefab) continue;
                    CopierValeursReglees(ajoute, duPrefab);
                    Rediriger(ajoute, duPrefab);
                    Object.DestroyImmediate(ajoute);
                    if (go.name == "Acheteur") go.name = "Abattoir";
                    faits.Add($"{go.name} migré");
                }
                return faits;
            });
        }
    }
}
