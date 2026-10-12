using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration : un PNJ qui tient un commerce a son rôle, ses horaires et son étal sur SON prefab. Avant, le
    // générateur les ajoutait sur l'objet de chaque scène : ce menu les remonte sur les prefabs, sans rien perdre.
    // Les liens vers la scène (menu, argent, tas…) restent sur l'objet de la scène (un prefab ne peut pas pointer
    // vers une scène), et une valeur réglée différemment dans une scène y reste aussi.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Mettre les commerces sur les prefabs des PNJ")]
        public static void MettreCommercesSurPrefabs() =>
            ModifierScenesGenerees("commerces sur les prefabs des PNJ (Prefabs/NPC)", chemin =>
            {
                // 1. Les prefabs reçoivent les rôles et l'étal qui leur manquent (la scène n'est pas modifiée).
                var faits = CompleterPrefabsDesPnj();
                // 2. Scène rouverte : ses PNJ ont maintenant ce qui vient de leur prefab. Le doublon ajouté dans la scène
                //    lui passe ses liens et ses valeurs réglées, puis il est retiré.
                EditorSceneManager.OpenScene(chemin, OpenSceneMode.Single);
                faits.AddRange(RetirerDoublonsDesPnj());
                faits.AddRange(DonnerHorairesAuxCommercants());
                return faits;
            });

        // Les rôles de commerce ajoutés dans la scène sur la racine d'un PNJ (instance de son prefab).
        static List<(Component role, GameObject pnj)> RolesAjoutesDansLaScene()
        {
            var roles = new List<(Component, GameObject)>();
            foreach (var type in RolesCommerce)
                foreach (var objet in Object.FindObjectsByType(type, FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    var role = (Component)objet;
                    if (!role || !PrefabUtility.IsAddedComponentOverride(role)) continue;
                    if (PrefabUtility.GetNearestPrefabInstanceRoot(role.gameObject) != role.gameObject) continue;
                    roles.Add((role, role.gameObject));
                }
            return roles;
        }

        // Les PNJ commerçants de la scène dont l'étal a été ajouté sur l'instance (pas dans leur prefab).
        static List<(Transform etal, GameObject pnj)> EtalsAjoutesDansLaScene()
        {
            var etals = new List<(Transform, GameObject)>();
            var vus = new HashSet<GameObject>();
            foreach (var type in RolesCommerce)
                foreach (var objet in Object.FindObjectsByType(type, FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    var pnj = PrefabUtility.GetNearestPrefabInstanceRoot(((Component)objet).gameObject);
                    if (!pnj || !vus.Add(pnj)) continue;
                    foreach (Transform enfant in pnj.transform)
                        if (enfant.name == "Etal" && PrefabUtility.IsAddedGameObjectOverride(enfant.gameObject))
                            etals.Add((enfant, pnj));
                }
            return etals;
        }

        static List<string> CompleterPrefabsDesPnj()
        {
            var faits = new List<string>();
            foreach (var (role, pnj) in RolesAjoutesDansLaScene())
            {
                string cheminPrefab = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(pnj);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(cheminPrefab).GetComponent(role.GetType())) continue;
                AjouterAuPrefab(cheminPrefab, role.GetType(), role);
                faits.Add($"{role.GetType().Name} ajouté au prefab {Path.GetFileNameWithoutExtension(cheminPrefab)}");
            }
            foreach (var (etal, pnj) in EtalsAjoutesDansLaScene())
            {
                string cheminPrefab = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(pnj);
                ModifierPrefab(cheminPrefab, contenu =>
                {
                    if (contenu.transform.Find("Etal")) return false;
                    // Une copie de l'étal de la scène (tel qu'il est), à la même place dans le prefab.
                    var copie = Object.Instantiate(etal.gameObject, contenu.transform);
                    copie.name = "Etal";
                    copie.transform.localPosition = etal.localPosition;
                    copie.transform.localRotation = etal.localRotation;
                    copie.transform.localScale = etal.localScale;
                    faits.Add($"étal ajouté au prefab {Path.GetFileNameWithoutExtension(cheminPrefab)}");
                    return true;
                });
            }
            return faits;
        }

        static List<string> RetirerDoublonsDesPnj()
        {
            var faits = new List<string>();
            foreach (var (role, pnj) in RolesAjoutesDansLaScene())
            {
                Component duPrefab = null;
                foreach (var c in pnj.GetComponents(role.GetType()))
                    if (c != role && !PrefabUtility.IsAddedComponentOverride(c)) duPrefab = c;
                if (!duPrefab)
                {
                    Debug.LogWarning($"Ranch : {pnj.name} n'a pas reçu le {role.GetType().Name} de son prefab, laissé tel quel.", pnj);
                    continue;
                }
                CopierValeursReglees(role, duPrefab);
                Rediriger(role, duPrefab);
                Object.DestroyImmediate(role);
                faits.Add($"{pnj.name} : {duPrefab.GetType().Name} du prefab");
            }
            foreach (var (etal, pnj) in EtalsAjoutesDansLaScene())
            {
                // Retiré seulement si le prefab a maintenant le sien (sinon le PNJ resterait sans étal).
                bool etalDuPrefab = false;
                foreach (Transform enfant in pnj.transform)
                    if (enfant != etal && enfant.name == "Etal" && !PrefabUtility.IsAddedGameObjectOverride(enfant.gameObject)) etalDuPrefab = true;
                if (!etalDuPrefab) continue;
                Object.DestroyImmediate(etal.gameObject);
                faits.Add($"{pnj.name} : étal du prefab");
            }
            return faits;
        }
    }
}
