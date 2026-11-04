using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (scène ouverte : le bac à sable ; on peut la relancer) : « sauvage » est une case à cocher.
    // - Les prefabs Bovin, Cheval et TaureauNoir reçoivent le composant BeteSauvage, case « Sauvage » décochée (une
    //   bête à quelqu'un, qui se laisse attraper) : rien ne change pour ton troupeau ni ton cheval de la carrière.
    // - Les essais précédents sont nettoyés : l'ancien taureau sauvage (animal à part) est retiré de la scène et son
    //   prefab gardé pour son look (Animaux/TaureauNoir) ; le prefab BoeufSauvage et ses bêtes sont retirés ; un
    //   composant BeteSauvage ajouté à la main sur une bête qui l'a maintenant par son prefab est fusionné avec lui.
    // - Au nord-est, un taureau, une vache, un cheval et le taureau noir, case « Sauvage » cochée.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Bêtes sauvages : case à cocher (bac à sable)")]
        public static void AjouterBetesSauvages()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != CheminBacASable)
            {
                Debug.LogWarning($"Ranch : ouvre le bac à sable ({CheminBacASable}) avant cette migration.");
                return;
            }
            var faits = new System.Collections.Generic.List<string>();

            // L'ancien taureau sauvage (pas un bœuf, script supprimé), et les bêtes de l'essai BoeufSauvage.
            string cheminBoeufSauvage = $"{DossierPrefabs}/{DossierAnimaux}/BoeufSauvage.prefab";
            foreach (var racine in scene.GetRootGameObjects())
            {
                bool ancienTaureau = racine.name == "TaureauSauvage" && !racine.GetComponent<Bovin>();
                bool essai = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(racine) == cheminBoeufSauvage;
                if (!ancienTaureau && !essai) continue;
                faits.Add($"« {racine.name} » retiré");
                Undo.DestroyObjectImmediate(racine);
            }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(cheminBoeufSauvage))
            {
                AssetDatabase.DeleteAsset(cheminBoeufSauvage);
                faits.Add("prefab BoeufSauvage supprimé");
            }

            // Le prefab de l'ancien taureau sauvage, gardé pour son look.
            string ancien = $"{DossierPrefabs}/{DossierAnimaux}/TaureauSauvage.prefab";
            var prefabAncien = AssetDatabase.LoadAssetAtPath<GameObject>(ancien);
            if (prefabAncien && !prefabAncien.GetComponent<Bovin>())
            {
                ModifierPrefab(ancien, contenu =>
                {
                    foreach (var t in contenu.GetComponentsInChildren<Transform>(true))
                        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                    contenu.name = PrefabTaureauNoir;
                    return true;
                });
                string erreur = AssetDatabase.RenameAsset(ancien, PrefabTaureauNoir);
                faits.Add(string.IsNullOrEmpty(erreur) ? $"look de l'ancien taureau gardé : prefab Animaux/{PrefabTaureauNoir}" : $"prefab non renommé ({erreur})");
                AssetDatabase.SaveAssets();
            }

            // Le composant (case décochée) sur les prefabs des bêtes qui peuvent être sauvages.
            foreach (var nom in new[] { "Bovin", PrefabCheval, PrefabTaureauNoir })
            {
                var prefab = TrouverPrefab(nom);
                if (!prefab || prefab.GetComponent<BeteSauvage>()) continue;
                ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
                {
                    contenu.AddComponent<BeteSauvage>();
                    return true;
                });
                faits.Add($"composant BeteSauvage (décoché) sur le prefab {nom}");
            }

            // Une bête qui avait reçu le composant à la main et l'a maintenant aussi par son prefab : on garde les
            // réglages de celui ajouté à la main, dans celui du prefab.
            foreach (var bete in Object.FindObjectsByType<BeteSauvage>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!bete || !PrefabUtility.IsAddedComponentOverride(bete)) continue;
                foreach (var autre in bete.GetComponents<BeteSauvage>())
                {
                    if (autre == bete || PrefabUtility.IsAddedComponentOverride(autre)) continue;
                    Undo.RecordObject(autre, "Bêtes sauvages");
                    EditorUtility.CopySerialized(bete, autre);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(autre);
                    Undo.DestroyObjectImmediate(bete);
                    faits.Add("composant en double fusionné");
                    break;
                }
            }

            // Les bêtes sauvages du nord-est : posées si elles manquent, et cochées.
            var posees = new System.Collections.Generic.List<string>();
            PoserBetesSauvages(posees);
            if (posees.Count > 0) faits.Add($"posés au nord-est : {string.Join(", ", posees)}");
            foreach (var nom in NomsBetesSauvages)
            {
                var bete = TrouverDansScene(t => t.name == nom);
                var sauvage = bete ? bete.GetComponent<BeteSauvage>() : null;
                if (sauvage && !sauvage.Sauvage)
                {
                    RendreSauvage(bete.gameObject);
                    faits.Add($"{nom.ToLowerInvariant()} : case « Sauvage » cochée");
                }
            }

            if (faits.Count == 0)
            {
                Debug.Log("Ranch : les bêtes sauvages sont déjà là, rien n'est touché.");
                return;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"Ranch : bêtes sauvages : {string.Join(", ", faits)}. Enregistre la scène.");
        }
    }
}
