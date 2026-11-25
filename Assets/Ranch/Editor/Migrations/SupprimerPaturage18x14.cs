using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // 2026-11-25, Benjamin : « le pâturage 18 × 14 m, on peut le supprimer », puis « ok, on part sur ça » pour les prix 300 / 1 200 / 2 000 /
    // 2 600 $. Le niveau 2 (18 × 14 m, 6 bêtes) disparaît ; les niveaux 3, 4 et 5 deviennent 2, 3 et 4. À lancer UNE fois, hors Play :
    //  - ReglagesRanch : le niveau retiré, les quatre prix ;
    //  - bac à sable, Niveau 1, RanchTest : la liste des modèles et des images, et le niveau des pâturages posés (ceux de départ de 18 × 14 m,
    //    du Niveau 1, ne bougent pas) ;
    //  - scène d'essai du recrutement : le 18 × 14 m remplacé par le nouveau niveau 2 (20 × 16 m), avec ses 3 vaches ;
    //  - prefabs : TerrainNiveau2 supprimé, 3, 4 et 5 renommés 2, 3 et 4 (mêmes fichiers : les scènes les suivent) ;
    //  - la vitrine des améliorations est refaite.
    // Une copie de tout ce qui change va d'abord dans Sauvegardes/Paturage-18x14/. Les parties sauvées : Sauvegarde.Lire convertit les niveaux.
    public static partial class ConstructeurScene
    {
        const string DossierPrefabsTerrain = "Assets/Ranch/Prefabs/Paturage", CopiesPaturage18x14 = "Sauvegardes/Paturage-18x14";
        static readonly Vector2 TailleSupprimee = new Vector2(18f, 14f);
        static readonly int[] PrixPaturages = { 300, 1200, 2000, 2600 };

        [OutilRanch("Ranch/Migrations/Pâturages : supprimer le 18 × 14 m et mettre les nouveaux prix")]
        static void SupprimerPaturage18x14()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Ranch : sortir du mode Play d'abord."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var reglages = ChargerOuCreerReglages();
            if (reglages.niveauxTerrain.Length != 5 || reglages.niveauxTerrain[1].taille != TailleSupprimee)
            {
                Debug.Log($"Ranch : pâturages : rien à faire ({reglages.niveauxTerrain.Length} niveaux, le 2e fait {reglages.niveauxTerrain[Mathf.Min(1, reglages.niveauxTerrain.Length - 1)].taille}).");
                return;
            }
            string ancien = $"{DossierPrefabsTerrain}/TerrainNiveau2.prefab";
            for (int n = 2; n <= 5; n++)
                if (!AssetDatabase.LoadAssetAtPath<GameObject>($"{DossierPrefabsTerrain}/TerrainNiveau{n}.prefab"))
                {
                    Debug.LogError($"Ranch : pâturages : il manque {DossierPrefabsTerrain}/TerrainNiveau{n}.prefab : rien n'a été changé.");
                    return;
                }

            // 1. les copies
            var scenes = new[] { "Assets/Ranch/Scenes/BacASable.unity", "Assets/Ranch/Scenes/Niveau1.unity", "Assets/Ranch/Scenes/RanchTest.unity", CheminEssaiRecrutement };
            Directory.CreateDirectory(CopiesPaturage18x14);
            void Copier(string chemin)
            {
                if (!File.Exists(chemin)) return;
                string copie = $"{CopiesPaturage18x14}/{Path.GetFileName(chemin)}";
                if (!File.Exists(copie)) File.Copy(chemin, copie);
            }
            foreach (var s in scenes) Copier(s);
            Copier(CheminReglages);
            for (int n = 1; n <= 5; n++)
            {
                Copier($"{DossierPrefabsTerrain}/TerrainNiveau{n}.prefab");
                Copier($"{DossierPrefabsTerrain}/TerrainNiveau{n}.prefab.meta");
            }

            // 2. les scènes (avant de toucher aux prefabs : leurs listes pointent encore dessus)
            var faits = new List<string>();
            foreach (var chemin in scenes)
            {
                if (!File.Exists(chemin)) continue;
                var scene = EditorSceneManager.OpenScene(chemin);
                int change = 0;
                foreach (var propriete in Object.FindObjectsByType<Propriete>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (RetirerDeLaListe(propriete, "modelesTerrain", 5)) change++;
                foreach (var menu in Object.FindObjectsByType<MenuTerrains>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (RetirerDeLaListe(menu, "images", 5)) change++;
                foreach (var p in Object.FindObjectsByType<Paturage>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (!p) continue;
                    string source = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(p.gameObject);
                    if (source == ancien)
                    {
                        foreach (var b in Object.FindObjectsByType<Bovin>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                            if (b.Paturage == p) Object.DestroyImmediate(b.gameObject);
                        Object.DestroyImmediate(p.gameObject);
                        change++;
                    }
                    // un pâturage propre à la scène ; celui d'un prefab TerrainNiveau suit son prefab
                    else if (!source.StartsWith($"{DossierPrefabsTerrain}/TerrainNiveau") && p.Niveau >= 3)
                    {
                        int niveau = p.Niveau - 1;
                        Regler(p, "niveau", v => v.intValue = niveau);
                        change++;
                    }
                }
                if (change == 0) continue;
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                faits.Add($"{scene.name} ({change})");
            }

            // 3. les réglages
            reglages = ChargerOuCreerReglages();
            var so = new SerializedObject(reglages);
            var niveaux = so.FindProperty("niveauxTerrain");
            niveaux.DeleteArrayElementAtIndex(1);
            for (int i = 0; i < niveaux.arraySize; i++)
            {
                niveaux.GetArrayElementAtIndex(i).FindPropertyRelative("nom").stringValue = $"Niveau {i + 1}";
                niveaux.GetArrayElementAtIndex(i).FindPropertyRelative("prix").intValue = PrixPaturages[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(reglages);

            // 4. les prefabs
            AssetDatabase.DeleteAsset(ancien);
            for (int n = 3; n <= 5; n++)
            {
                int nouveau = n - 1;
                string erreur = AssetDatabase.RenameAsset($"{DossierPrefabsTerrain}/TerrainNiveau{n}.prefab", $"TerrainNiveau{nouveau}");
                if (!string.IsNullOrEmpty(erreur)) { Debug.LogError($"Ranch : TerrainNiveau{n} pas renommé : {erreur}"); continue; }
                string avant = $"le terrain niveau {n}", apres = $"le terrain niveau {nouveau}";
                ModifierPrefab($"{DossierPrefabsTerrain}/TerrainNiveau{nouveau}.prefab", contenu =>
                {
                    var paturage = contenu.GetComponent<Paturage>();
                    var deplacable = contenu.GetComponent<Deplacable>();
                    Regler(paturage, "niveau", v => v.intValue = nouveau);
                    Regler(paturage, "nomAffiche", v => { if (v.stringValue == avant) v.stringValue = apres; });
                    if (deplacable) Regler(deplacable, "nom", v => { if (v.stringValue == avant) v.stringValue = apres; });
                    return true;
                });
            }
            AssetDatabase.SaveAssets();

            // 5. la scène d'essai du recrutement : le nouveau niveau 2 à la place du 18 × 14 m
            if (File.Exists(CheminEssaiRecrutement))
            {
                var scene = EditorSceneManager.OpenScene(CheminEssaiRecrutement);
                PoserPaturageEssai(scene, 2, PlaceNiveau2Essai, 180f);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            // 6. la vitrine
            ConstruireVitrineAmeliorations();
            Debug.Log($"Ranch : pâturages : le 18 × 14 m est supprimé, 4 niveaux aux prix {string.Join(" / ", PrixPaturages)} $ ; scènes mises à jour : " +
                      $"{string.Join(", ", faits)} ; copies d'avant dans {CopiesPaturage18x14}/.");
        }

        // Retire le 2e élément d'une liste de cette longueur (une par niveau de pâturage).
        static bool RetirerDeLaListe(Object cible, string champ, int longueur)
        {
            var so = new SerializedObject(cible);
            var liste = so.FindProperty(champ);
            if (liste == null || !liste.isArray || liste.arraySize != longueur) return false;
            liste.GetArrayElementAtIndex(1).objectReferenceValue = null;
            liste.DeleteArrayElementAtIndex(1);
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }
    }
}
