using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ranch.Editeur
{
    // Réparation : le prefab Joueur, fait à partir d'un joueur complet, contient déjà l'inventaire et la pose
    // d'objets ; reconstruire une scène en ajoutait un second exemplaire sur l'instance (l'un relié à l'interface,
    // l'autre à rien : erreurs « barre has not been assigned », objets invisibles dans l'inventaire).
    // Dans chaque scène générée, un composant en double sur le joueur est fusionné dans celui du prefab : ses
    // réglages et liens y passent, tout ce qui pointait vers lui pointe vers celui du prefab, puis il est retiré.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Réparer les composants en double du joueur")]
        public static void ReparerDoublonsJoueur() =>
            ModifierScenesGenerees("composants en double du joueur", _ =>
            {
                var faits = new List<string>();
                var joueur = SceneManager.GetActiveScene().GetRootGameObjects()
                    .Select(r => r.GetComponent<Joueur>()).FirstOrDefault(j => j);
                if (!joueur) return faits;
                foreach (var groupe in joueur.GetComponents<MonoBehaviour>().Where(c => c).GroupBy(c => c.GetType()))
                {
                    var composants = groupe.ToList();
                    if (composants.Count < 2) continue;
                    var duPrefab = composants.FirstOrDefault(c => !PrefabUtility.IsAddedComponentOverride(c));
                    if (!duPrefab) continue;
                    foreach (var ajoute in composants.Where(c => c != duPrefab && PrefabUtility.IsAddedComponentOverride(c)))
                    {
                        CopierValeursReglees(ajoute, duPrefab);
                        Rediriger(ajoute, duPrefab);
                        Object.DestroyImmediate(ajoute);
                        faits.Add($"{groupe.Key.Name} fusionné");
                    }
                }
                return faits;
            });
    }
}
