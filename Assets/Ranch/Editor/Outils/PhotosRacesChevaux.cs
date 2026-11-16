using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ranch.Editeur
{
    // Une photo de fiche par race de cheval (Benjamin, 2026-11-08) : pour chaque race, le premier prefab de Prefabs/ (sous-dossiers compris, ordre des chemins) dont la racine
    // porte un Cheval de cette race est posé dans une scène de prévisualisation (la scène ouverte n'est pas touchée), photographié avec les réglages de PortraitCheval (même cible,
    // même caméra, même pose, même détourage) et écrit dans Resources/Fiche/Portraits/<Race>.png. En jeu, la fiche affiche cette photo au lieu d'en prendre une.
    // La lumière : celle du soleil de la scène ouverte (couleur, force ; sa direction est fixe par rapport au cheval, `DirectionLumiere`), l'ambiance de la scène active.
    public static class PhotosRacesChevaux
    {
        const string DossierPrefabs = "Assets/Ranch/Prefabs";
        const string DossierResources = "Assets/Ranch/Resources/";
        // La lumière vient du côté de la caméra, plus de côté qu'elle, et d'en haut (le cheval regarde vers +Z) : des facettes lisibles.
        static readonly Vector3 DirectionLumiere = new Vector3(45f, 233f, 0f);
        // Sans soleil dans la scène ouverte : la lumière directionnelle par défaut d'Unity.
        static readonly Color CouleurLumiere = new Color(1f, 0.957f, 0.839f);
        const float ForceLumiere = 1f;

        [OutilRanch("Ranch/Outils/Photographier les races de chevaux")]
        static void Photographier()
        {
            var prefabs = PrefabsParRace();
            var faites = new List<string>();
            var ignorees = new List<string>();
            var soleil = SoleilDeLaScene();
            foreach (RaceCheval race in System.Enum.GetValues(typeof(RaceCheval)))
            {
                if (!prefabs.TryGetValue(race, out var prefab))
                {
                    Debug.Log($"Ranch : photos des races : {race} ignorée, aucun prefab de cheval de cette race dans {DossierPrefabs}.");
                    ignorees.Add(race.ToString());
                    continue;
                }
                string chemin = DossierResources + PortraitCheval.CheminPhotoDeRace(race) + ".png";
                if (Photographier(prefab, chemin, soleil)) faites.Add($"{race} ({prefab.name})");
                else ignorees.Add(race + " (erreur, voir plus haut)");
            }
            Debug.Log($"Ranch : photos des races de chevaux : {faites.Count} faite(s) : {(faites.Count > 0 ? string.Join(", ", faites) : "aucune")} ; " +
                      $"ignorée(s) : {(ignorees.Count > 0 ? string.Join(", ", ignorees) : "aucune")}. Dossier : {DossierResources}{PortraitCheval.DossierPhotosDeRace}.");
        }

        // Les prefabs dont la racine porte un Cheval, rangés par race : le premier trouvé (ordre des chemins) pour chaque race.
        static Dictionary<RaceCheval, GameObject> PrefabsParRace()
        {
            var parRace = new Dictionary<RaceCheval, GameObject>();
            var chemins = AssetDatabase.FindAssets("t:Prefab", new[] { DossierPrefabs }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(c => c, System.StringComparer.Ordinal);
            foreach (var chemin in chemins)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                var cheval = prefab ? prefab.GetComponent<Cheval>() : null;
                if (!cheval) continue;
                if (parRace.TryGetValue(cheval.Race, out var deja))
                    Debug.Log($"Ranch : photos des races : {cheval.Race} : {chemin} ignoré, {deja.name} est déjà pris.");
                else parRace[cheval.Race] = prefab;
            }
            return parRace;
        }

        static Light SoleilDeLaScene()
        {
            if (RenderSettings.sun) return RenderSettings.sun;
            return Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional && l.isActiveAndEnabled);
        }

        static bool Photographier(GameObject prefab, string chemin, Light soleil)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var cible = PortraitCheval.NouvelleCible();
            var brute = PortraitCheval.NouvelleBrute();
            var photo = PortraitCheval.NouvellePhoto();
            Camera camera = null;
            try
            {
                var cheval = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                cheval.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                foreach (var rendu in cheval.GetComponentsInChildren<Renderer>(true)) rendu.gameObject.layer = PortraitCheval.Couche;

                var lumiere = new GameObject("Soleil de la photo").AddComponent<Light>();
                SceneManager.MoveGameObjectToScene(lumiere.gameObject, scene);
                lumiere.type = LightType.Directional;
                lumiere.transform.rotation = Quaternion.Euler(DirectionLumiere);
                lumiere.shadows = LightShadows.Soft;
                if (soleil)
                {
                    lumiere.color = soleil.color;
                    lumiere.intensity = soleil.intensity;
                    lumiere.useColorTemperature = soleil.useColorTemperature;
                    lumiere.colorTemperature = soleil.colorTemperature;
                    lumiere.shadows = soleil.shadows;
                    lumiere.shadowStrength = soleil.shadowStrength;
                }
                else
                {
                    lumiere.color = CouleurLumiere;
                    lumiere.intensity = ForceLumiere;
                }

                camera = new GameObject("Camera de la photo").AddComponent<Camera>();
                SceneManager.MoveGameObjectToScene(camera.gameObject, scene);
                camera.enabled = false;
                camera.scene = scene;
                PortraitCheval.ReglerCamera(camera, cible);

                var animateur = cheval.GetComponentInChildren<Animator>();
                var pose = PortraitCheval.ClipDePoseDe(animateur);
                if (!pose) Debug.LogWarning($"Ranch : photos des races : clip « {PortraitCheval.ClipDePose} » introuvable sur {prefab.name} : la photo garde la pose du prefab.", prefab);
                // Comme en jeu : la pose reprise à chaque image, la dernière est lue.
                for (int i = 0; i < PortraitCheval.ImagesDePrise; i++)
                {
                    PortraitCheval.Poser(cheval.transform, animateur, pose, camera);
                    camera.Render();
                }
                var prise = PortraitCheval.NouvellePrise();
                var resultat = PortraitCheval.NouveauResultat();
                PortraitCheval.LireCible(cible, brute, prise);
                PortraitCheval.Reduire(prise, resultat);
                photo.SetPixels32(resultat);
                photo.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(chemin));
                File.WriteAllBytes(chemin, photo.EncodeToPNG());
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Ranch : photos des races : {prefab.name} : {e.Message}\n{e.StackTrace}", prefab);
                return false;
            }
            finally
            {
                if (camera) camera.targetTexture = null;
                cible.Release();
                Object.DestroyImmediate(cible);
                Object.DestroyImmediate(brute);
                Object.DestroyImmediate(photo);
                EditorSceneManager.ClosePreviewScene(scene);
            }
            Importer(chemin);
            return true;
        }

        // Réglages pour l'interface : taille gardée (pas de mise à une puissance de 2, qui déformerait la photo : Docs/UI.md « Taille des images »), alpha du fichier,
        // sans compression (elle abîmerait le bord détouré), sans mipmaps, bords bloqués. Les couleurs des pixels transparents restent celles du détourage, comme en jeu.
        static void Importer(string chemin)
        {
            AssetDatabase.ImportAsset(chemin, ImportAssetOptions.ForceUpdate);
            var importeur = (TextureImporter)AssetImporter.GetAtPath(chemin);
            importeur.textureType = TextureImporterType.Default;
            importeur.textureShape = TextureImporterShape.Texture2D;
            importeur.npotScale = TextureImporterNPOTScale.None;
            importeur.sRGBTexture = true;
            importeur.alphaSource = TextureImporterAlphaSource.FromInput;
            importeur.alphaIsTransparency = false;
            importeur.mipmapEnabled = false;
            importeur.isReadable = false;
            importeur.wrapMode = TextureWrapMode.Clamp;
            importeur.filterMode = FilterMode.Bilinear;
            importeur.textureCompression = TextureImporterCompression.Uncompressed;
            importeur.maxTextureSize = 2048;
            importeur.SaveAndReimport();
        }
    }
}
