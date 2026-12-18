using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA PHOTO DE LA CARTE VUE DU CIEL (2026-12-01, Benjamin : « je ne comprends rien à ta carte, ça n'a rien à voir avec la mienne » ;
    // choisi : « une photo de dessus de ta carte » pour découper les quartiers). Dans la scène ouverte (la carte principale), sans rien y
    // changer : deux photos prises d'en haut (caméra orthographique, le nord en haut) et un fichier de leurs repères, dans
    // Logs/Tests/CarteVueDuCiel/ :
    //  - ensemble.jpg : toute la carte (les terrains) ;
    //  - ville.jpg : Beckwood et ses quartiers (les territoires du centre-ville, des résidences, de la route commerciale, du rodéo) ;
    //  - carte.json : pour chaque photo, les limites (x et z de la scène) et sa taille en pixels ; les repères des lieux (RepereCarte),
    //    les enseignes des commerces, les territoires des clans (leurs coins) : Claude dessine les quartiers par-dessus, au bon endroit.
    public static partial class ConstructeurScene
    {
        const string DossierVueDuCiel = "Logs/Tests/CarteVueDuCiel";

        [Serializable] class PhotoCiel { public string fichier; public float minX, maxX, minZ, maxZ; public int largeur, hauteur; }
        [Serializable] class PointNomme { public string nom; public float x, z; }
        [Serializable] class ZoneNommee { public string nom, clan; public List<float> xs = new List<float>(), zs = new List<float>(); }
        // (2026-12-02) un rectangle nommé : un terrain à vendre (acheté ou non), une propriété du joueur, un commerce achetable
        [Serializable] class RectNomme { public string nom, etat; public float x, z, largeur, profondeur; }
        [Serializable] class CarteCiel
        {
            public string scene, date;
            public List<PhotoCiel> photos = new List<PhotoCiel>();
            public List<PointNomme> reperes = new List<PointNomme>(), enseignes = new List<PointNomme>();
            public List<ZoneNommee> territoires = new List<ZoneNommee>();
            public List<RectNomme> terrains = new List<RectNomme>(), proprietes = new List<RectNomme>(), commercesAchetables = new List<RectNomme>();
        }

        [OutilRanch("Ranch/Carte/Photo de la carte vue du ciel (carte ouverte)")]
        public static void PhotoCarteVueDuCiel()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Photo vue du ciel : sortir du mode Play d'abord."); return; }
            var scene = EditorSceneManager.GetActiveScene();
            Directory.CreateDirectory(DossierVueDuCiel);
            var carte = new CarteCiel { scene = scene.name, date = DateTime.Now.ToString("yyyy-MM-dd HH:mm") };

            // toute la carte JOUÉE : ses lieux (repères) et les territoires, avec une marge (1er essai : les terrains entiers, 6 km de
            // montagnes, la vallée y était minuscule) ; sinon les terrains, sinon tout ce qui se dessine
            // (2026-12-02, Benjamin : « la carte, c'est TOUT, la colline en haut à gauche » : les repères et territoires s'arrêtaient à x −750 et
            // z 420, la vallée de l'ouest va jusqu'à x −960 et z 660, avec ses terrains à vendre) : aussi chaque terrain à vendre, chaque
            // propriété et la zone de l'agence des Fox ; 100 m autour des repères. Le calcul est commun avec la carte du téléphone et la
            // carte illustrée (ZoneDuMonde, audit 2026-12-02).
            Bounds tout;
            var terrains = Terrain.activeTerrains;
            if (ZoneDuMonde.Calculer(100f, true, out var zoneJouee))
                tout = new Bounds(new Vector3(zoneJouee.center.x, 0f, zoneJouee.center.y), new Vector3(zoneJouee.width, 0f, zoneJouee.height));
            else if (terrains.Length > 0)
            {
                tout = new Bounds(terrains[0].GetPosition() + terrains[0].terrainData.size / 2f, terrains[0].terrainData.size);
                foreach (var t in terrains) tout.Encapsulate(new Bounds(t.GetPosition() + t.terrainData.size / 2f, t.terrainData.size));
            }
            else tout = BornesDeTout();

            // la ville : les territoires du centre-ville, des résidences, de la route commerciale, du rodéo, du shérif
            var territoires = UnityEngine.Object.FindObjectsByType<TerritoireClan>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Bounds? ville = null;
            string[] motsVille = { "centre-ville", "résidences", "route commerciale", "rodéo", "shérif", "FOX REALTY", "REED FEED" };
            foreach (var t in territoires)
            {
                if (!motsVille.Any(m => t.name.Contains(m))) continue;
                for (int i = 0; i < t.points.Count; i++)
                {
                    var p = t.Monde(i);
                    if (ville == null) ville = new Bounds(p, Vector3.zero);
                    else { var b = ville.Value; b.Encapsulate(p); ville = b; }
                }
            }
            if (ville == null)
            {
                var beckwood = UnityEngine.Object.FindObjectsByType<RepereCarte>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(r => r.nom == "Beckwood");
                ville = new Bounds(beckwood ? beckwood.transform.position : tout.center, new Vector3(400f, 0f, 400f));
            }
            var bornesVille = ville.Value;
            bornesVille.Expand(new Vector3(60f, 0f, 60f));

            // (1er essai, 2026-12-01 : les nuages cachaient la moitié de la ville) : les nuages et les particules (poussière) masqués le temps
            // des photos, puis remis comme avant (rien n'est enregistré dans la scène)
            var caches = new List<Renderer>();
            foreach (var n in UnityEngine.Object.FindObjectsByType<Nuages>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                foreach (var r in n.GetComponentsInChildren<Renderer>()) if (r.enabled) caches.Add(r);
            foreach (var r in UnityEngine.Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (r.enabled) caches.Add(r);
            foreach (var r in caches) r.enabled = false;
            try
            {
                carte.photos.Add(Photographier("ensemble.jpg", tout));
                carte.photos.Add(Photographier("ville.jpg", bornesVille));
            }
            finally
            {
                foreach (var r in caches) if (r) r.enabled = true;
            }

            // les noms : repères des lieux, enseignes des commerces, territoires
            foreach (var r in UnityEngine.Object.FindObjectsByType<RepereCarte>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                carte.reperes.Add(new PointNomme { nom = r.nom, x = r.transform.position.x, z = r.transform.position.z });
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.name != "PieceRdc" || !t.parent) continue;
                var enseigne = t.parent.GetComponentsInChildren<TMP_Text>(true).Where(x => !string.IsNullOrWhiteSpace(x.text) && !x.text.Contains("\n"))
                    .OrderByDescending(x => x.text.Length).FirstOrDefault();
                var place = t.Find("PorteDehors") ? t.Find("PorteDehors").position : t.position;
                carte.enseignes.Add(new PointNomme { nom = enseigne ? enseigne.text.Trim() : t.parent.name, x = place.x, z = place.z });
            }
            foreach (var t in territoires)
            {
                var z = new ZoneNommee { nom = t.name, clan = t.clan.ToString() };
                for (int i = 0; i < t.points.Count; i++) { var p = t.Monde(i); z.xs.Add(p.x); z.zs.Add(p.z); }
                carte.territoires.Add(z);
            }
            // (2026-12-02) les terrains à vendre de l'agence, les propriétés, les commerces achetables : leurs vraies places et tailles
            foreach (var t in UnityEngine.Object.FindObjectsByType<TerrainAVendre>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                carte.terrains.Add(new RectNomme { nom = t.nomTerrain, etat = t.gameObject.activeInHierarchy ? "à vendre" : "caché (acheté ?)", x = t.Centre.x, z = t.Centre.z, largeur = t.taille.x, profondeur = t.taille.y });
            foreach (var z in UnityEngine.Object.FindObjectsByType<ZoneRanch>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                carte.proprietes.Add(new RectNomme { nom = $"{z.Nom} ({z.name})", etat = z.gameObject.activeInHierarchy ? "active" : "cachée", x = z.transform.position.x, z = z.transform.position.z, largeur = z.Taille.x, profondeur = z.Taille.y });
            foreach (var c in UnityEngine.Object.FindObjectsByType<CommerceAVendre>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                carte.commercesAchetables.Add(new RectNomme { nom = c.nomCommerce, etat = c.localVide ? "local vide" : "commerce", x = c.transform.position.x, z = c.transform.position.z });
            File.WriteAllText(Path.Combine(DossierVueDuCiel, "carte.json"), JsonUtility.ToJson(carte, true));
            EditorUtility.RevealInFinder(Path.Combine(DossierVueDuCiel, "ville.jpg"));
            Debug.Log($"Ranch : photo de la carte vue du ciel : {DossierVueDuCiel}/ (ensemble.jpg, ville.jpg, carte.json : {carte.reperes.Count} repères, " +
                      $"{carte.enseignes.Count} commerces, {carte.territoires.Count} territoires). Dis à Claude « c'est fait ».");
        }

        // Une photo prise d'en haut (le nord en haut), au plus 4096 pixels de côté, en JPG.
        static PhotoCiel Photographier(string fichier, Bounds b)
        {
            float lx = Mathf.Max(10f, b.size.x), lz = Mathf.Max(10f, b.size.z);
            int largeur, hauteur;
            if (lx >= lz) { largeur = 4096; hauteur = Mathf.Max(64, Mathf.RoundToInt(4096 * lz / lx)); }
            else { hauteur = 4096; largeur = Mathf.Max(64, Mathf.RoundToInt(4096 * lx / lz)); }

            var objet = new GameObject("Caméra vue du ciel (temporaire)") { hideFlags = HideFlags.HideAndDontSave };
            var cam = objet.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = lz / 2f;
            cam.aspect = lx / lz;
            cam.transform.SetPositionAndRotation(new Vector3(b.center.x, 1500f, b.center.z), Quaternion.Euler(90f, 0f, 0f));
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 3000f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.6f, 0.65f);
            bool brouillard = RenderSettings.fog;
            RenderSettings.fog = false;
            var rt = new RenderTexture(largeur, hauteur, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            try
            {
                cam.Render();
                var avant = RenderTexture.active;
                RenderTexture.active = rt;
                var image = new Texture2D(largeur, hauteur, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, largeur, hauteur), 0, 0);
                image.Apply();
                RenderTexture.active = avant;
                File.WriteAllBytes(Path.Combine(DossierVueDuCiel, fichier), image.EncodeToJPG(85));
                UnityEngine.Object.DestroyImmediate(image);
            }
            finally
            {
                RenderSettings.fog = brouillard;
                cam.targetTexture = null;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(objet);
            }
            return new PhotoCiel { fichier = fichier, minX = b.min.x, maxX = b.max.x, minZ = b.min.z, maxZ = b.max.z, largeur = largeur, hauteur = hauteur };
        }

        static Bounds BornesDeTout()
        {
            var rendus = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            var b = rendus.Length > 0 ? rendus[0].bounds : new Bounds(Vector3.zero, Vector3.one * 800f);
            foreach (var r in rendus) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
