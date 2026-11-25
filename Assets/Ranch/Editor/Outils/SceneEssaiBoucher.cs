using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Ranch > Essais > Scène d'essai du menu du boucher » (2026-11-10, Benjamin : « c'est long de lancer le jeu pour tester l'interface »).
    // Ouvre Assets/Ranch/Scenes/Essais/MenuBoucher.unity (la crée la première fois : un sol, une lumière, une caméra, le boucher — prefab PnjBoucher —
    // et l'aperçu ApercuMenuBoucher). Play : le menu s'ouvre tout seul sur trois bêtes d'essai ; [Espace] le rouvre après fermeture.
    // Rien du jeu n'est touché ; la scène d'avant est proposée à l'enregistrement.
    public static class SceneEssaiBoucher
    {
        const string Chemin = "Assets/Ranch/Scenes/Essais/MenuBoucher.unity";
        const string PrefabBoucher = "Assets/Ranch/Prefabs/NPC/PnjBoucher.prefab";
        const string PrefabVache = "Assets/Ranch/Prefabs/Animaux/Vache.prefab", PrefabTaureau = "Assets/Ranch/Prefabs/Animaux/Taureau.prefab";

        [OutilRanch("Ranch/Essais/Scène d'essai du menu du boucher")]
        static void Ouvrir()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Sortir du mode Play d'abord."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(Chemin)) { EditorSceneManager.OpenScene(Chemin); return; }
            Construire();
        }

        [OutilRanch("Ranch/Essais/Refaire la scène d'essai du menu du boucher")]
        static void Refaire()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Sortir du mode Play d'abord."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Construire();
        }

        static void Construire()
        {
            var boucherPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabBoucher);
            var vache = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabVache);
            var taureau = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabTaureau);
            if (!boucherPrefab || !vache || !taureau) { Debug.LogError("Scène d'essai du boucher : PnjBoucher, Vache ou Taureau introuvable."); return; }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // rechargés après NewScene (elle décharge les assets)
            boucherPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabBoucher);
            vache = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabVache);
            taureau = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabTaureau);

            var soleil = new GameObject("Soleil").AddComponent<Light>();
            soleil.type = LightType.Directional;
            soleil.intensity = 1.2f;
            soleil.shadows = LightShadows.Soft;
            soleil.transform.rotation = Quaternion.Euler(45f, 200f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.42f, 0.4f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.18f, 0.15f);

            var sol = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sol.name = "Sol";
            sol.transform.position = new Vector3(0f, -0.1f, 0f);
            sol.transform.localScale = new Vector3(60f, 0.2f, 60f);
            sol.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Sol d'essai", color = new Color(0.4f, 0.47f, 0.3f) };

            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.gameObject.AddComponent<AudioListener>();   // l'oreille : sans elle, aucun son
            camera.transform.SetPositionAndRotation(new Vector3(0f, 3.5f, -10f), Quaternion.Euler(12f, 0f, 0f));

            var boucher = (GameObject)PrefabUtility.InstantiatePrefab(boucherPrefab, scene);
            boucher.name = "Boucher";
            boucher.transform.SetPositionAndRotation(new Vector3(0f, 0f, 6f), Quaternion.Euler(0f, 180f, 0f));

            var apercu = new GameObject("Aperçu du menu du boucher").AddComponent<ApercuMenuBoucher>();
            var so = new SerializedObject(apercu);
            so.FindProperty("boucher").objectReferenceValue = boucher.GetComponent<Boucher>();
            so.FindProperty("prefabVache").objectReferenceValue = vache;
            so.FindProperty("prefabTaureau").objectReferenceValue = taureau;
            so.FindProperty("cameraScene").objectReferenceValue = camera;
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(Chemin));
            EditorSceneManager.SaveScene(scene, Chemin);
            Debug.Log($"Scène d'essai du menu du boucher : {Chemin}. Lance Play : le menu s'ouvre tout seul ; [Espace] le rouvre.");
        }
    }
}
