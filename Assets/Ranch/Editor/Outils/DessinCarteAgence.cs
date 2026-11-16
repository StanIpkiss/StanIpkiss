using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Ranch > Carte > Dessiner la carte de l'agence (carte ouverte) » (2026-11-12, Benjamin : « optimise, quand on l'ouvre tout charge ») :
    // la carte dessinée de l'agence des Fox (CarteDessinee : relief, courbes, forêts, eau, routes, bâtiments) est faite ICI, une fois, en
    // 2 048 px, sur toute la zone de navigation (MenuAgenceFox.ZoneComplete : la carte jouable + la marge), enregistrée dans
    // Assets/Ranch/Genere/Carte/CarteAgence.png et reliée à l'accueil de l'agence : en jeu, l'ouvrir est instantané.
    // À relancer quand la carte change (routes, bâtiments, relief). L'ancienne image est remplacée (c'est une image générée, pas un travail
    // à la main). Enregistrer la scène ensuite.
    public static class DessinCarteAgence
    {
        const string Chemin = "Assets/Ranch/Genere/Carte/CarteAgence.png";
        const int Taille = 2048;

        [OutilRanch("Ranch/Carte/Dessiner la carte de l'agence (carte ouverte)")]
        static void Dessiner()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Carte de l'agence : sortir du mode Play d'abord."); return; }
            var agence = Object.FindAnyObjectByType<MenuAgenceFox>(FindObjectsInactive.Include);
            if (!agence) { Debug.LogError("Carte de l'agence : pas d'agence des Fox dans la scène ouverte (lancer « Agence des Fox : terrains à vendre »)."); return; }
            // les terrains à vendre sont relevés en jeu (Awake) : dans l'éditeur, on les cherche dans la scène
            TerrainAVendre.Tous.Clear();
            TerrainAVendre.Tous.AddRange(Object.FindObjectsByType<TerrainAVendre>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            Physics.SyncTransforms();
            var zone = agence.ZoneComplete();

            var etapes = CarteDessinee.Dessiner(zone, Taille);
            int n = 0;
            try
            {
                while (etapes.MoveNext())
                    if (++n % 4 == 0 && EditorUtility.DisplayCancelableProgressBar("Carte de l'agence", "Dessin de la carte…", Mathf.Min(0.99f, n / 220f)))
                    {
                        Debug.LogWarning("Carte de l'agence : annulé, rien n'a été enregistré.");
                        return;
                    }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                TerrainAVendre.Tous.Clear();
            }
            var texture = CarteDessinee.Texture;
            if (!texture || !CarteDessinee.Prete) { Debug.LogError("Carte de l'agence : le dessin n'a pas abouti."); return; }

            Directory.CreateDirectory(Path.GetDirectoryName(Chemin));
            File.WriteAllBytes(Chemin, texture.EncodeToPNG());
            AssetDatabase.ImportAsset(Chemin, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(Chemin) is TextureImporter import)
            {
                import.textureType = TextureImporterType.Default;
                import.npotScale = TextureImporterNPOTScale.None;
                import.mipmapEnabled = true;          // dézoomée : douce, sans scintiller
                import.maxTextureSize = Taille;
                import.textureCompression = TextureImporterCompression.CompressedHQ;
                import.wrapMode = TextureWrapMode.Clamp;
                import.filterMode = FilterMode.Trilinear;
                import.sRGBTexture = true;
                import.SaveAndReimport();
            }
            var asset = AssetDatabase.LoadAssetAtPath<Texture2D>(Chemin);
            Undo.RecordObject(agence, "Carte de l'agence");
            agence.Relier(asset, zone);
            EditorUtility.SetDirty(agence);
            EditorSceneManager.MarkSceneDirty(agence.gameObject.scene);
            int photos = Photographier();
            Debug.Log($"Carte de l'agence : dessinée ({Taille} px, zone {zone.xMin:0}…{zone.xMax:0} × {zone.yMin:0}…{zone.yMax:0} m) dans {Chemin}, reliée à l'accueil de l'agence ; {photos} photo(s) de terrain. Enregistre la scène.");
        }

        // ───── Les photos des terrains à vendre (2026-11-12, Benjamin : « des photos des terrains pour avoir un aperçu de ce qu'on achète ;
        // prises en une fois, pas à chaque fois ») ─────

        const string DossierPhotos = "Assets/Ranch/Genere/Carte/Terrains";
        const int LargeurPhoto = 768, HauteurPhoto = 480;

        [OutilRanch("Ranch/Carte/Photographier les terrains à vendre (carte ouverte)")]
        static void PhotographierMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Photos des terrains : sortir du mode Play d'abord."); return; }
            int n = Photographier();
            Debug.Log($"Photos des terrains : {n} photo(s) prise(s) dans {DossierPhotos}. Enregistre la scène.");
        }

        // Une photo par terrain à vendre (même cachés) : vue de trois quarts, de haut, depuis le sud-est, le terrain cadré avec ses abords ; ses
        // limites tracées en orange sur le sol le temps de la photo. PNG dans Genere/Carte/Terrains, relié au terrain (TerrainAVendre.photo).
        static int Photographier()
        {
            var terrains = Object.FindObjectsByType<TerrainAVendre>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (terrains.Length == 0) return 0;
            Directory.CreateDirectory(DossierPhotos);
            Physics.SyncTransforms();
            var rt = new RenderTexture(LargeurPhoto, HauteurPhoto, 24) { antiAliasing = 4 };
            var objetCamera = new GameObject("Photo du terrain (temporaire)") { hideFlags = HideFlags.HideAndDontSave };
            var cam = objetCamera.AddComponent<Camera>();
            cam.targetTexture = rt;
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 3000f;
            cam.clearFlags = CameraClearFlags.Skybox;
            var lecture = new Texture2D(LargeurPhoto, HauteurPhoto, TextureFormat.RGB24, false);
            var materiauTrait = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
            int faites = 0;
            // les NUAGES cachés le temps des photos (2026-11-12, Benjamin : « sur le Grand ranch on voit les nuages, enlève-les ») : tout ce que
            // dessine le dôme des nuages (Nuages) ; remis tel quel après
            var nuagesCaches = new System.Collections.Generic.List<Renderer>();
            foreach (var nuages in Object.FindObjectsByType<Nuages>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                foreach (var r in nuages.GetComponentsInChildren<Renderer>())
                    if (r.enabled) { r.enabled = false; nuagesCaches.Add(r); }
            try
            {
                for (int i = 0; i < terrains.Length; i++)
                {
                    var t = terrains[i];
                    EditorUtility.DisplayProgressBar("Photos des terrains", t.nomTerrain, i / (float)terrains.Length);
                    Vector3 c = t.Centre;
                    c.y = TerritoireClan.Sol(c, c.y);
                    float taille = Mathf.Max(t.taille.x, t.taille.y);
                    // le cadre : le terrain et ~40 % d'abords ; de trois quarts (35° au-dessus de l'horizon), depuis le sud-est
                    float distance = taille * 0.75f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) + 20f;
                    var direction = Quaternion.Euler(0f, -35f, 0f) * new Vector3(0f, 0f, -1f);
                    var position = c + direction * (distance * Mathf.Cos(35f * Mathf.Deg2Rad)) + Vector3.up * (distance * Mathf.Sin(35f * Mathf.Deg2Rad));
                    position.y = Mathf.Max(position.y, TerritoireClan.Sol(position, position.y) + 15f);
                    objetCamera.transform.position = position;
                    objetCamera.transform.LookAt(c + Vector3.up * 2f);

                    var trait = TracerLimites(t, c.y, materiauTrait);
                    cam.Render();
                    Object.DestroyImmediate(trait);

                    var avant = RenderTexture.active;
                    RenderTexture.active = rt;
                    lecture.ReadPixels(new Rect(0, 0, LargeurPhoto, HauteurPhoto), 0, 0);
                    lecture.Apply();
                    RenderTexture.active = avant;
                    string chemin = $"{DossierPhotos}/{NomFichier(t.nomTerrain)}.png";
                    File.WriteAllBytes(chemin, lecture.EncodeToPNG());
                    AssetDatabase.ImportAsset(chemin, ImportAssetOptions.ForceUpdate);
                    if (AssetImporter.GetAtPath(chemin) is TextureImporter import)
                    {
                        import.textureType = TextureImporterType.Default;
                        import.npotScale = TextureImporterNPOTScale.None;
                        import.mipmapEnabled = false;
                        import.textureCompression = TextureImporterCompression.CompressedHQ;
                        import.wrapMode = TextureWrapMode.Clamp;
                        import.SaveAndReimport();
                    }
                    Undo.RecordObject(t, "Photo du terrain");
                    t.photo = AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
                    EditorUtility.SetDirty(t);
                    faites++;
                }
            }
            finally
            {
                foreach (var r in nuagesCaches) if (r) r.enabled = true;
                EditorUtility.ClearProgressBar();
                cam.targetTexture = null;
                Object.DestroyImmediate(objetCamera);
                Object.DestroyImmediate(lecture);
                Object.DestroyImmediate(materiauTrait);
                rt.Release();
                Object.DestroyImmediate(rt);
            }
            if (faites > 0) EditorSceneManager.MarkSceneDirty(terrains[0].gameObject.scene);
            return faites;
        }

        // Les limites du terrain : un trait orange qui suit le sol (un LineRenderer temporaire).
        static GameObject TracerLimites(TerrainAVendre t, float y, Material materiau)
        {
            var objet = new GameObject("Limites (photo)") { hideFlags = HideFlags.HideAndDontSave };
            var ligne = objet.AddComponent<LineRenderer>();
            ligne.sharedMaterial = materiau;
            ligne.startColor = ligne.endColor = new Color(1f, 0.5f, 0.15f, 0.95f);
            float largeur = Mathf.Clamp(Mathf.Max(t.taille.x, t.taille.y) / 70f, 0.8f, 3f);
            ligne.startWidth = ligne.endWidth = largeur;
            ligne.loop = true;
            ligne.alignment = LineAlignment.TransformZ;
            objet.transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // à plat sur le sol
            ligne.numCornerVertices = 2;
            var c = t.Centre;
            Vector3 demi = new Vector3(t.taille.x, 0f, t.taille.y) / 2f;
            var coins = new[] { c + new Vector3(-demi.x, 0f, -demi.z), c + new Vector3(demi.x, 0f, -demi.z), c + new Vector3(demi.x, 0f, demi.z), c + new Vector3(-demi.x, 0f, demi.z) };
            var points = new System.Collections.Generic.List<Vector3>();
            for (int k = 0; k < 4; k++)
            {
                Vector3 a = coins[k], b = coins[(k + 1) % 4];
                int morceaux = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 3f));
                for (int s = 0; s < morceaux; s++)
                {
                    var p = Vector3.Lerp(a, b, s / (float)morceaux);
                    p.y = TerritoireClan.Sol(p, y) + 0.4f;
                    points.Add(p);
                }
            }
            ligne.positionCount = points.Count;
            ligne.SetPositions(points.ToArray());
            return objet;
        }

        static string NomFichier(string nom)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char ch in nom) sb.Append(char.IsLetterOrDigit(ch) ? ch : '_');
            return sb.ToString();
        }
    }
}
