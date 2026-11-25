using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // La vitrine des maisons (Docs/Maisons.md) : une scène à part, Assets/Ranch/Scenes/Vitrines/VitrineMaisons.unity, avec les deux maisons montées comme
    // dans Blender, le mobilier de la maison du joueur et des luminaires, pour juger l'éclairage (jour : soleil ; nuit : essai VitrineMaisons).
    // Les placements viennent de Blender (Commun/Scripts/exporter_vitrine.py -> Genere/Maisons/vitrine.json).
    // La scène est construite À CÔTÉ de celle qui est ouverte (ajoutée puis refermée) : la scène de Benjamin n'est pas touchée.
    // « Ranch > Construire la vitrine des maisons », ou tout seul au chargement des scripts si le fichier Logs/Vitrine/construire.txt existe
    // (posé par Claude) ; la vitrine est refaite à chaque fois (c'est une scène d'essai, rien n'y est réglé à la main).
    [InitializeOnLoad]
    public static class ConstructeurVitrineMaisons
    {
        const string CheminJson = "Assets/Ranch/Genere/Maisons/vitrine.json";
        public const string CheminScene = "Assets/Ranch/Scenes/Vitrines/VitrineMaisons.unity";
        const string Demande = "Logs/Vitrine/construire.txt";

        const string DossierMaisons = "Assets/Ranch/Prefabs/Maisons/Montees/";

        [Serializable] class Objet { public string prefab; public float[] position, avant, haut; public string palette, maison; }
        [Serializable] class Maison { public string nom; public float[] origine; }
        [Serializable] class Liste { public Maison[] maisons; public Objet[] objets; }

        // la petite maison est faite dans le bois d'origine du kit (pas une essence de la palette)
        static readonly Color[] MursPetite = { C(0.64f, 0.55f, 0.45f), C(0.60f, 0.51f, 0.41f), C(0.57f, 0.45f, 0.33f), C(0.52f, 0.42f, 0.33f), C(0.45f, 0.36f, 0.27f) };
        static readonly Color[] EncadrementsPetite = { C(0.62f, 0.50f, 0.38f), C(0.60f, 0.48f, 0.36f), C(0.58f, 0.46f, 0.34f), C(0.56f, 0.44f, 0.33f), C(0.42f, 0.33f, 0.26f) };
        static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

        static double prochainCoup;

        // surveillance légère (une fois toutes les 2 s) : avec le Play rapide, les scripts ne sont pas rechargés à chaque Play
        static ConstructeurVitrineMaisons() => EditorApplication.update += Surveiller;

        static void Surveiller()
        {
            if (EditorApplication.timeSinceStartup < prochainCoup) return;
            prochainCoup = EditorApplication.timeSinceStartup + 2.0;
            if (!File.Exists(Demande) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            File.Delete(Demande);
            Construire();
        }

        [OutilRanch("Ranch/Construire la vitrine des maisons")]
        public static void Construire()
        {
            if (!File.Exists(CheminJson)) { Debug.LogError($"Vitrine : {CheminJson} absent (exporter_vitrine.py dans Blender)."); return; }
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Vitrine des maisons : à construire hors du mode Play."); return; }
            // La vitrine ouverte avec des changements pas enregistrés : refus (2026-11-17), elle n'est pas écrasée.
            var vitrineOuverte = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(CheminScene);
            if (vitrineOuverte.isLoaded && vitrineOuverte.isDirty)
            {
                string refus = $"{CheminScene} est ouverte avec des changements pas enregistrés : enregistre-les ou annule-les, puis relance. Rien n'a été fait.";
                Debug.LogWarning("Vitrine des maisons : " + refus);
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("Vitrine des maisons", refus, "OK");
                return;
            }
            var liste = JsonUtility.FromJson<Liste>(File.ReadAllText(CheminJson));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            bool enregistree;
            int poses = 0, manquants = 0;
            try
            {
                PoserLaVitrine(scene, liste, ref poses, ref manquants);
                enregistree = EditorSceneManager.SaveScene(scene, CheminScene);
            }
            finally
            {
                // même en cas d'erreur, la scène ajoutée à côté est refermée
                if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
            }
            AssetDatabase.Refresh();
            if (!enregistree)
                Debug.LogError($"Vitrine des maisons : {CheminScene} n'a pas pu être enregistrée" +
                               (vitrineOuverte.isLoaded ? " (elle est ouverte : Unity refuse d'écrire dessus ; ferme-la puis relance)." : "."));
            else Debug.Log($"Vitrine des maisons : {poses} objets posés ({manquants} manquants) -> {CheminScene}");
        }

        // Tout ce que la vitrine contient, posé dans la scène ajoutée.
        static void PoserLaVitrine(UnityEngine.SceneManagement.Scene scene, Liste liste, ref int poses, ref int manquants)
        {
            var sol = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sol.name = "Sol";
            SceneManager_Deplacer(sol, scene);
            sol.transform.localScale = Vector3.one * 30f;
            sol.transform.position = new Vector3(-28f, 0f, -8f);
            sol.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                { name = "Sol vitrine", color = new Color(0.42f, 0.45f, 0.33f) };

            var soleil = new GameObject("Soleil").AddComponent<Light>();
            SceneManager_Deplacer(soleil.gameObject, scene);
            soleil.type = LightType.Directional;
            soleil.intensity = 1.2f;
            soleil.color = new Color(1f, 0.96f, 0.88f);
            soleil.shadows = LightShadows.Soft;
            soleil.transform.rotation = Quaternion.Euler(42f, 150f, 0f);

            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            SceneManager_Deplacer(camera.gameObject, scene);
            camera.transform.SetPositionAndRotation(new Vector3(-26f, 7f, 8f), Quaternion.LookRotation(new Vector3(0f, -0.35f, -1f)));
            UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(camera).renderPostProcessing = true;

            // l'ambiance du jeu (comme la carte principale) : profil Genere/Ambiance.asset (ACES, couleurs), lumière ambiante contrastée
            var ambiance = new GameObject("Ambiance du jeu");
            SceneManager_Deplacer(ambiance, scene);
            var volume = ambiance.AddComponent<UnityEngine.Rendering.Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>("Assets/Ranch/Genere/Ambiance.asset");
            EditorSceneManager.SetActiveScene(scene);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.42f, 0.4f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.18f, 0.15f);

            var racine = new GameObject("Maisons").transform;
            SceneManager_Deplacer(racine.gameObject, scene);
            var extras = new GameObject("Luminaires et meubles en plus").transform;
            extras.SetParent(racine, false);
            // les maisons entières : un prefab par maison (pièces du kit en prefabs imbriqués), créé s'il manque, jamais écrasé
            foreach (var m in liste.maisons ?? new Maison[0])
            {
                string chemin = DossierMaisons + m.nom + ".prefab";
                var existant = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                if (existant)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(existant, scene);
                    inst.transform.SetParent(racine, false);
                    inst.transform.position = V(m.origine);
                    poses += liste.objets.Count(o => o.maison == m.nom);
                    continue;
                }
                var maison = new GameObject(m.nom).transform;
                SceneManager_Deplacer(maison.gameObject, scene);
                maison.SetParent(racine, false);
                maison.position = V(m.origine);
                foreach (var o in liste.objets.Where(o => o.maison == m.nom))
                    if (Poser(o, scene, maison)) poses++; else manquants++;
                CreerDossiers(DossierMaisons.TrimEnd('/'));
                PrefabUtility.SaveAsPrefabAssetAndConnect(maison.gameObject, chemin, InteractionMode.AutomatedAction);
                Debug.Log($"Vitrine : maison entière enregistrée -> {chemin}");
            }
            foreach (var o in liste.objets.Where(o => string.IsNullOrEmpty(o.maison)))
                if (Poser(o, scene, extras)) poses++; else manquants++;
        }

        static bool Poser(Objet o, UnityEngine.SceneManagement.Scene scene, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(o.prefab);
            if (!prefab) { Debug.LogWarning("Vitrine : prefab absent " + o.prefab); return false; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(V(o.position), Quaternion.LookRotation(V(o.avant), V(o.haut)));
            if (o.palette == "petite_maison" && go.TryGetComponent(out CouleursPersonnalisables couleurs))
            {
                couleurs.Choisir(CouleursPersonnalisables.Zone.Murs, MursPetite);
                couleurs.Choisir(CouleursPersonnalisables.Zone.Encadrements, EncadrementsPetite);
                PrefabUtility.RecordPrefabInstancePropertyModifications(couleurs);
            }
            return true;
        }

        static void CreerDossiers(string dossier)
        {
            if (AssetDatabase.IsValidFolder(dossier)) return;
            string parent = Path.GetDirectoryName(dossier).Replace('\\', '/');
            CreerDossiers(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(dossier));
        }

        static Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]);

        static void SceneManager_Deplacer(GameObject go, UnityEngine.SceneManagement.Scene scene) =>
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
    }
}
