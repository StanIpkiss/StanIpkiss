using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Ranch > Essais > Scène d'essai du choix des actions » (2026-11-14, Benjamin : « une interface avec la touche E et, à côté, en colonne,
    // chaque interaction ; la molette choisit » ; « une scène d'essai à part », « pour voir comment ça rend »). Ouvre
    // Assets/Ranch/Scenes/Essais/ChoixActions.unity (la crée la première fois : un sol, une lumière, une caméra, un bloc en face du viseur, et
    // l'essai EssaiChoixActions). Play : la colonne est là ; molette, [E], [1] [2] [3] (listes), [Espace] (regarder ailleurs).
    public static class SceneEssaiChoixActions
    {
        const string Chemin = "Assets/Ranch/Scenes/Essais/ChoixActions.unity";

        [OutilRanch("Ranch/Essais/Scène d'essai du choix des actions")]
        static void Ouvrir()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Sortir du mode Play d'abord."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(Chemin)) { EditorSceneManager.OpenScene(Chemin); return; }
            Construire();
        }

        static void Construire()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var soleil = new GameObject("Soleil").AddComponent<Light>();
            soleil.type = LightType.Directional;
            soleil.intensity = 1.2f;
            soleil.shadows = LightShadows.Soft;
            soleil.transform.rotation = Quaternion.Euler(45f, 200f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.42f, 0.4f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.18f, 0.15f);

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var sol = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sol.name = "Sol";
            sol.transform.position = new Vector3(0f, -0.1f, 0f);
            sol.transform.localScale = new Vector3(60f, 0.2f, 60f);
            sol.GetComponent<Renderer>().sharedMaterial = new Material(lit) { name = "Sol d'essai", color = new Color(0.4f, 0.47f, 0.3f) };

            // un bloc en face du viseur (on « vise » quelque chose), clair puis sombre : on voit si la colonne se lit sur les deux
            var bloc = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bloc.name = "Objet visé (essai)";
            bloc.transform.position = new Vector3(0f, 1.2f, 4f);
            bloc.transform.localScale = new Vector3(2.4f, 2.4f, 2.4f);
            bloc.GetComponent<Renderer>().sharedMaterial = new Material(lit) { name = "Bloc d'essai", color = new Color(0.82f, 0.8f, 0.74f) };
            var fond = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fond.name = "Mur sombre (essai)";
            fond.transform.position = new Vector3(4f, 2f, 7f);
            fond.transform.localScale = new Vector3(6f, 4f, 0.4f);
            fond.GetComponent<Renderer>().sharedMaterial = new Material(lit) { name = "Mur d'essai", color = new Color(0.18f, 0.16f, 0.15f) };

            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.gameObject.AddComponent<AudioListener>();
            camera.transform.SetPositionAndRotation(new Vector3(0f, 1.7f, 0f), Quaternion.Euler(6f, 0f, 0f));

            var essai = new GameObject("Essai du choix des actions").AddComponent<EssaiChoixActions>();
            // les réglages du jeu (les sons de l'interface)
            var guids = AssetDatabase.FindAssets("t:ReglagesRanch");
            if (guids.Length > 0)
            {
                var so = new SerializedObject(essai);
                so.FindProperty("reglages").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ReglagesRanch>(AssetDatabase.GUIDToAssetPath(guids[0]));
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Chemin));
            EditorSceneManager.SaveScene(scene, Chemin);
            Debug.Log($"Scène d'essai du choix des actions : {Chemin}. Play : molette pour choisir, [E] pour valider, [1] [2] [3] pour changer de liste, [Espace] pour regarder ailleurs.");
        }
    }
}
