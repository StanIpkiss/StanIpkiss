using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le créateur de personnages de Benjamin (2026-11-09) :
    //  - « Ranch > PNJ > Nouveau personnage » : une fiche (ProfilPnj) dans Ranch/NPC, partie d'une base au hasard,
    //    ouverte dans la scène du créateur ;
    //  - « Ranch > PNJ > Ouvrir le créateur avec ce personnage » : la fiche sélectionnée dans le projet, dans la scène du créateur.
    // La scène (CreateurPersonnages.unity) est refaite à chaque fois (rien n'y est réglé à la main) : un personnage (PnjModulaire avec la
    // fiche), sol, lumière, la caméra qui tourne autour. En Play, retoucher la fiche dans l'inspecteur : il change en direct ; la fiche
    // est un asset, ce qui est réglé reste après le Play.
    public static class CreateurPersonnages
    {
        const string Racine = "Assets/_Sandbox/VieDesPnj";
        const string DossierFiches = ProfilPnj.Dossier;
        const string CheminScene = "Assets/Ranch/Scenes/Essais/CreateurPersonnages.unity";
        const string CheminPrefab = Racine + "/Prefabs/PnjModulaire.prefab";
        const string CheminCatalogue = Racine + "/CataloguePiecesPnj.asset";

        [OutilRanch("Ranch/PNJ/Nouveau personnage")]
        public static void NouveauPersonnage()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<CataloguePiecesPnj>(CheminCatalogue);
            if (!catalogue) { Debug.LogError("PNJ : catalogue introuvable (« Ranch > PNJ > Préparer l'essai des apparences »)."); return; }
            Directory.CreateDirectory(DossierFiches);
            AssetDatabase.Refresh();
            string chemin = AssetDatabase.GenerateUniqueAssetPath($"{DossierFiches}/Personnage.asset");
            var fiche = ScriptableObject.CreateInstance<ProfilPnj>();
            fiche.catalogue = catalogue;
            fiche.nom = Path.GetFileNameWithoutExtension(chemin);
            fiche.TirerAuHasard(Random.Range(1, int.MaxValue));
            AssetDatabase.CreateAsset(fiche, chemin);
            AssetDatabase.SaveAssets();
            Ouvrir(fiche);
        }

        // La fiche sélectionnée, sinon la dernière modifiée du dossier des personnages (clic droit sur une fiche ; le menu Ranch a été
        // retiré à la demande de Benjamin : ouvrir la scène CreateurPersonnages et Play suffit).
        public static void OuvrirSelection()
        {
            var fiche = Selection.activeObject as ProfilPnj;
            if (!fiche)
            {
                string plusRecent = null;
                System.DateTime date = System.DateTime.MinValue;
                foreach (var guid in AssetDatabase.FindAssets("t:ProfilPnj", new[] { DossierFiches }))
                {
                    string chemin = AssetDatabase.GUIDToAssetPath(guid);
                    var d = File.GetLastWriteTime(chemin);
                    if (d > date) { date = d; plusRecent = chemin; }
                }
                if (plusRecent != null) fiche = AssetDatabase.LoadAssetAtPath<ProfilPnj>(plusRecent);
            }
            if (fiche) Ouvrir(fiche);
            else Debug.LogError("PNJ : aucune fiche de personnage (« Ranch > PNJ > Nouveau personnage »).");
        }

        // Clic droit sur une fiche dans le projet.
        [MenuItem("Assets/Ouvrir dans le créateur de personnages")]
        static void OuvrirDepuisLeProjet() => OuvrirSelection();

        [MenuItem("Assets/Ouvrir dans le créateur de personnages", true)]
        static bool OuvrirDepuisLeProjetPossible() => Selection.activeObject is ProfilPnj;

        public static void Ouvrir(ProfilPnj fiche)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("PNJ : sortir du mode Play d'abord."); return; }
            string cheminFiche = AssetDatabase.GetAssetPath(fiche);
            if (string.IsNullOrEmpty(cheminFiche)) { Debug.LogError("PNJ : la fiche n'est pas enregistrée dans le projet."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;   // sa scène en cours : il choisit d'enregistrer

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Rechargés APRÈS NewScene : elle décharge les assets (la fiche toute neuve était perdue, le menu n'avait « pas de fiche »).
            fiche = AssetDatabase.LoadAssetAtPath<ProfilPnj>(cheminFiche);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefab);
            if (!fiche || !prefab) { Debug.LogError($"PNJ : fiche ({cheminFiche}) ou {CheminPrefab} introuvable."); return; }
            var sol = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            sol.name = "Socle";
            sol.transform.localScale = new Vector3(3f, 0.05f, 3f);
            sol.transform.position = new Vector3(0f, -0.05f, 0f);
            sol.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                { name = "Socle créateur", color = new Color(0.36f, 0.34f, 0.3f) };

            var soleil = new GameObject("Soleil").AddComponent<Light>();
            soleil.type = LightType.Directional;
            soleil.intensity = 1.2f;
            soleil.color = new Color(1f, 0.96f, 0.88f);
            soleil.shadows = LightShadows.Soft;
            soleil.transform.rotation = Quaternion.Euler(40f, 200f, 0f);
            var ambiance = new GameObject("Ambiance du jeu").AddComponent<UnityEngine.Rendering.Volume>();
            ambiance.isGlobal = true;
            ambiance.sharedProfile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>("Assets/Ranch/Genere/Ambiance.asset");
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.42f, 0.4f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.18f, 0.15f);

            var pnj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            pnj.name = fiche.nom;
            pnj.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var so = new SerializedObject(pnj.GetComponent<ApparencePnj>());
            so.FindProperty("profil").objectReferenceValue = fiche;
            so.ApplyModifiedPropertiesWithoutUndo();

            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(camera).renderPostProcessing = true;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 1.5f, 3.2f), Quaternion.LookRotation(new Vector3(0f, -0.1f, -1f)));
            var orbite = camera.gameObject.AddComponent<CameraCreateur>();
            var sc = new SerializedObject(orbite);
            sc.FindProperty("cible").objectReferenceValue = pnj.transform;
            sc.FindProperty("decalageEcran").floatValue = 0.75f;   // le personnage à gauche, le menu à droite
            sc.ApplyModifiedPropertiesWithoutUndo();

            // le menu de création (comme dans les Sims) : il modifie la fiche, le personnage suit
            var menu = new GameObject("Menu de création").AddComponent<MenuCreationPersonnage>();
            var sm = new SerializedObject(menu);
            sm.FindProperty("fiche").objectReferenceValue = fiche;
            sm.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(CheminScene));
            EditorSceneManager.SaveScene(scene, CheminScene);
            Selection.activeObject = fiche;   // l'inspecteur montre la fiche : Play, puis on règle
            EditorGUIUtility.PingObject(fiche);
            Debug.Log($"PNJ : créateur ouvert avec « {fiche.nom} » ({AssetDatabase.GetAssetPath(fiche)}). Lance Play et règle la fiche dans l'inspecteur.");
        }
    }
}
