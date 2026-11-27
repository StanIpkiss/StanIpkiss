using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ranch.Editeur
{
    // LA VITRINE DES PERSONNAGES (2026-11-27, Benjamin : « fais-moi une scène avec tous les personnages, pour qu'on voie ») : chaque fiche
    // de personnage (ProfilPnj : Assets/Ranch/CreatorPersonnages…) portée par un PNJ modulable, en rangées, de face, son nom au-dessus de
    // la tête. Caméra libre (CameraVitrine : ZQSD, souris, Maj, Espace / Ctrl, N : nuit). Hors Play : les habits ; la morphologie (taille,
    // corpulence…) s'applique au Play. La scène est refaite à chaque fois (rien d'autre n'y est posé à la main).
    public static class ConstructeurVitrinePersonnages
    {
        public const string CheminScene = "Assets/Ranch/Scenes/Vitrines/VitrinePersonnages.unity";
        const string CheminPnj = "Assets/_Sandbox/VieDesPnj/Prefabs/PnjModulaire.prefab";
        const int ParRangee = 5;
        const float EcartX = 2.6f, EcartZ = 4f;

        [OutilRanch("Ranch/Construire la vitrine des personnages")]
        public static void Construire()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Vitrine des personnages : à construire hors du mode Play.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CheminPnj);
            if (!prefab) { Debug.LogError($"Vitrine des personnages : pas de PNJ modulable ({CheminPnj})."); return; }

            // toutes les fiches, par nom
            var fiches = new List<ProfilPnj>();
            foreach (var guid in AssetDatabase.FindAssets("t:ProfilPnj"))
            {
                var f = AssetDatabase.LoadAssetAtPath<ProfilPnj>(AssetDatabase.GUIDToAssetPath(guid));
                if (f) fiches.Add(f);
            }
            fiches.Sort((a, b) => string.Compare(a.nom, b.nom, System.StringComparison.CurrentCultureIgnoreCase));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // la lumière et le sol
            var soleil = new GameObject("Soleil").AddComponent<Light>();
            soleil.type = LightType.Directional;
            soleil.intensity = 1.3f;
            soleil.shadows = LightShadows.Soft;
            soleil.transform.rotation = Quaternion.Euler(45f, 150f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.68f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.5f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.27f, 0.22f);

            int rangees = Mathf.Max(1, Mathf.CeilToInt(fiches.Count / (float)ParRangee));
            float largeur = (ParRangee - 1) * EcartX, profondeur = (rangees - 1) * EcartZ;
            var sol = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sol.name = "Sol";
            sol.transform.position = new Vector3(0f, 0f, profondeur / 2f);
            sol.transform.localScale = new Vector3(Mathf.Max(4f, largeur / 10f + 2f), 1f, Mathf.Max(4f, profondeur / 10f + 3f));

            // les personnages : 5 par rangée, de face (tournés vers la caméra, au sud)
            var personnages = new GameObject("Personnages").transform;
            for (int i = 0; i < fiches.Count; i++)
            {
                var fiche = fiches[i];
                int colonne = i % ParRangee, rangee = i / ParRangee;
                var position = new Vector3(colonne * EcartX - largeur / 2f, 0f, rangee * EcartZ);
                var pnj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                pnj.name = fiche.nom;
                pnj.transform.SetParent(personnages, false);
                pnj.transform.SetPositionAndRotation(position, Quaternion.LookRotation(Vector3.back));
                var apparence = pnj.GetComponentInChildren<ApparencePnj>(true);
                if (apparence)
                {
                    var so = new SerializedObject(apparence);
                    so.FindProperty("profil").objectReferenceValue = fiche;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    apparence.Profil = fiche;   // habillé tout de suite (hors Play : les habits)
                }
                Etiquette(pnj.transform, fiche);
            }

            // la caméra libre, devant la première rangée
            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.transform.SetPositionAndRotation(new Vector3(0f, 1.7f, -5.5f), Quaternion.LookRotation(new Vector3(0f, -0.08f, 1f)));
            camera.nearClipPlane = 0.05f;
            camera.fieldOfView = 70f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var vol = camera.gameObject.AddComponent<CameraVitrine>();
            var sov = new SerializedObject(vol);
            sov.FindProperty("soleil").objectReferenceValue = soleil;
            sov.ApplyModifiedPropertiesWithoutUndo();

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(CheminScene));
            if (!EditorSceneManager.SaveScene(scene, CheminScene))
            {
                Debug.LogError("Vitrine des personnages : la scène n'a pas pu être enregistrée.");
                return;
            }
            Debug.Log($"Vitrine des personnages : {fiches.Count} personnage(s) -> {CheminScene}. Play pour leur morphologie ; ZQSD + souris pour se déplacer.");
        }

        // Son nom au-dessus de sa tête (et son clan), tourné vers la caméra.
        static void Etiquette(Transform pnj, ProfilPnj fiche)
        {
            var go = new GameObject("Nom");
            go.transform.SetParent(pnj, false);
            go.transform.localPosition = new Vector3(0f, 2.15f, 0f);
            go.transform.localRotation = Quaternion.identity;   // le PNJ regarde la caméra : son avant est le sens de lecture
            var texte = go.AddComponent<TextMeshPro>();
            if (StyleRanch.Grasse) texte.font = StyleRanch.Grasse;   // Source Sans 3, la police du projet
            string clan = fiche.clan != Clan.Aucun ? $"\n<size=70%>{fiche.clan}</size>" : "";
            texte.text = fiche.nom + clan;
            texte.fontSize = 2.2f;
            texte.alignment = TextAlignmentOptions.Center;
            texte.color = Color.white;
            texte.outlineWidth = 0.2f;
            texte.outlineColor = new Color32(0, 0, 0, 255);
            texte.rectTransform.sizeDelta = new Vector2(3f, 1f);
            // TextMeshPro se lit de face quand son avant (+Z) s'éloigne du lecteur : on le retourne
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }
    }
}
