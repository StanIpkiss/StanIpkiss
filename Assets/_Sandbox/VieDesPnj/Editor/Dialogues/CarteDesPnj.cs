using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // La carte des PNJ de l'éditeur de dialogues (2026-11-09, idée de Benjamin : « un onglet de la carte avec toutes les zones et les
    // PNJ dessus, je clique sur un PNJ et j'ouvre ses dialogues »). Gardée dans un asset (Dialogues/CarteDesPnj.asset) :
    //  - la photo vue du ciel de la carte principale (prise par « Photographier la carte », CartePrincipale ouverte) et le rectangle
    //    qu'elle couvre (x, z de la scène) ;
    //  - les zones (nom, rectangle) du générateur de la carte ;
    //  - les PNJ (fiche, nom, position), relus dans la scène quand la carte principale est ouverte, gardés sinon.
    public class CarteDesPnj : ScriptableObject
    {
        public const string Chemin = "Assets/_Sandbox/VieDesPnj/Dialogues/CarteDesPnj.asset";
        const string CheminPhoto = "Assets/_Sandbox/VieDesPnj/Dialogues/CarteVueDuCiel.jpg";
        const string SceneCarte = "CartePrincipale";

        [System.Serializable]
        public class Zone { public string nom; public Rect rect; }

        [System.Serializable]
        public class Pnj { public ProfilPnj fiche; public string nom; public Vector2 position; public string objet; }

        public Texture2D photo;
        public Rect couverture = new Rect(-400f, -400f, 800f, 800f);
        public List<Zone> zones = new List<Zone>();
        public List<Pnj> pnj = new List<Pnj>();

        public static CarteDesPnj Obtenir()
        {
            var c = AssetDatabase.LoadAssetAtPath<CarteDesPnj>(Chemin);
            if (c) return c;
            Directory.CreateDirectory(Path.GetDirectoryName(Chemin));
            c = CreateInstance<CarteDesPnj>();
            AssetDatabase.CreateAsset(c, Chemin);
            c.RelireZones();
            AssetDatabase.SaveAssets();
            return c;
        }

        public static bool CarteOuverte => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == SceneCarte;

        public void RelireZones()
        {
            zones.Clear();
            foreach (var (nom, rect) in ConstructeurScene.ZonesDeLaCarte()) zones.Add(new Zone { nom = nom, rect = rect });
            EditorUtility.SetDirty(this);
        }

        // Les PNJ de la carte principale ouverte (rien si une autre scène est ouverte : on garde la dernière liste).
        public bool RelirePnj()
        {
            if (!CarteOuverte || EditorApplication.isPlayingOrWillChangePlaymode) return false;
            var neufs = new List<Pnj>();
            foreach (var a in Object.FindObjectsByType<ApparencePnj>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var p = a.transform.position;
                neufs.Add(new Pnj { fiche = a.Profil, nom = a.Profil ? a.Profil.nom : a.name, position = new Vector2(p.x, p.z), objet = a.name });
            }
            bool change = neufs.Count != pnj.Count;
            for (int i = 0; !change && i < neufs.Count; i++)
                change = neufs[i].fiche != pnj[i].fiche || neufs[i].nom != pnj[i].nom || (neufs[i].position - pnj[i].position).sqrMagnitude > 0.25f;
            if (!change) return false;
            pnj = neufs;
            EditorUtility.SetDirty(this);
            return true;
        }

        // ───── Le plan dessiné (2026-11-09, demande de Benjamin : « lisible, en 2D, dans ce style » : fond bleu nuit, routes bleu clair,
        // bâtiments en blocs cerclés, forêts vert sombre, eau marine) ─────
        // Une vue du ciel par sorte d'objet (seulement l'eau, seulement les arbres, seulement les routes, seulement les bâtiments) : les
        // autres sont masqués le temps d'une image (Renderer.forceRenderingOff, jamais enregistré : la scène n'est pas modifiée) ; chaque vue
        // donne une silhouette, recolorée dans le style du plan. Les nuages, l'herbe, la poussière ne sont d'aucune sorte : ils disparaissent.
        enum Sorte { Rien, Eau, Arbre, Route, Batiment }

        static readonly Color32 Fond = new Color32(0x1E, 0x2B, 0x38, 255), Foret = new Color32(0x22, 0x45, 0x37, 255),
            Eau = new Color32(0x17, 0x27, 0x4E, 255), BordEau = new Color32(0x2C, 0x48, 0x7C, 255), Route = new Color32(0x5D, 0xA8, 0xCC, 255),
            Batiment = new Color32(0x33, 0x4F, 0x69, 255), BordBatiment = new Color32(0x6F, 0xB3, 0xD2, 255);

        static bool Contient(string texte, params string[] mots)
        {
            foreach (var m in mots) if (texte.IndexOf(m, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        static string CheminDe(Transform t)
        {
            var sb = new System.Text.StringBuilder(t.name);
            for (var p = t.parent; p; p = p.parent) sb.Insert(0, p.name + "/");
            return sb.ToString();
        }

        static Sorte SorteDe(Renderer r)
        {
            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) return Sorte.Rien;
            string chemin = CheminDe(r.transform);
            var mat = r.sharedMaterial;
            string matiere = mat ? mat.name + " " + (mat.shader ? mat.shader.name : "") : "";
            if (Contient(chemin, "Nuage", "Ciel", "Brume", "Poussi", "Herbe", "Affleurement", "Pierre", "Roche", "Montagne", "Clôture", "Cloture"))
                return Sorte.Rien;
            if (Contient(chemin + " " + matiere, "Eau", "Fleuve", "Étang", "Etang", "Lac", "Mare", "Water")) return Sorte.Eau;
            if (Contient(matiere, "Sapin") || Contient(chemin, "Sapin", "Arbre", "Tree", "Peuplement")) return Sorte.Arbre;
            if (Contient(chemin + " " + matiere, "Trottoir", "Sidewalk")) return Sorte.Rien;   // les trottoirs faisaient de gros pâtés bleus en ville
            if (Contient(chemin + " " + matiere, "Route", "Rue", "Chemin", "Allée", "Allee", "Jonction", "Asphalte", "Road")) return Sorte.Route;
            var b = r.bounds;
            if (b.size.y >= 2.5f && b.size.x >= 2f && b.size.z >= 2f && b.size.x < 150f && b.size.z < 150f && b.size.y < 60f) return Sorte.Batiment;
            return Sorte.Rien;
        }

        // Le plan dessiné de la carte principale ouverte (remplace la photo).
        public bool DessinerPlan()
        {
            if (!CarteOuverte) { Debug.LogError("Carte des PNJ : ouvre d'abord la scène CartePrincipale."); return false; }
            const int Taille = 2048;
            // toute la carte : le carré qui couvre tous les terrains (pas seulement les 800 m de la zone jouable)
            if (Terrain.activeTerrains.Length > 0)
            {
                Bounds tout = default;
                bool premier = true;
                foreach (var t in Terrain.activeTerrains)
                {
                    var b = new Bounds(t.transform.position + t.terrainData.size / 2f, t.terrainData.size);
                    if (premier) { tout = b; premier = false; } else tout.Encapsulate(b);
                }
                float cote = Mathf.Max(tout.size.x, tout.size.z);
                couverture = new Rect(tout.center.x - cote / 2f, tout.center.z - cote / 2f, cote, cote);
            }
            var rendus = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            var sortes = new Sorte[rendus.Length];
            var avant = new bool[rendus.Length];
            for (int i = 0; i < rendus.Length; i++) { sortes[i] = SorteDe(rendus[i]); avant[i] = rendus[i].forceRenderingOff; }
            var terrains = Terrain.activeTerrains;
            var terrainsAvant = new (bool sol, bool arbres, float details)[terrains.Length];
            for (int i = 0; i < terrains.Length; i++) terrainsAvant[i] = (terrains[i].drawHeightmap, terrains[i].drawTreesAndFoliage, terrains[i].detailObjectDistance);
            var herbes = Object.FindObjectsByType<HerbeDessinee>(FindObjectsSortMode.None);
            var herbesAvant = new bool[herbes.Length];
            for (int i = 0; i < herbes.Length; i++) { herbesAvant[i] = herbes[i].enabled; herbes[i].enabled = false; }
            // vus de 900 m, les objets à niveaux de détail (les arbres) disparaissaient : le plus détaillé, forcé le temps du dessin
            var lods = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None);
            foreach (var l in lods) l.ForceLOD(0);
            float biaisAvant = QualitySettings.lodBias;
            QualitySettings.lodBias = 1000f;
            var terrainsArbres = new (float distance, float panneaux)[terrains.Length];
            for (int i = 0; i < terrains.Length; i++)
            {
                terrainsArbres[i] = (terrains[i].treeDistance, terrains[i].treeBillboardDistance);
                terrains[i].treeDistance = 5000f;
                terrains[i].treeBillboardDistance = 5000f;
            }

            var go = new GameObject("Plan de la carte (temporaire)") { hideFlags = HideFlags.HideAndDontSave };
            var rt = new RenderTexture(Taille, Taille, 24, RenderTextureFormat.ARGB32);
            var masques = new Dictionary<Sorte, bool[]>();
            try
            {
                var cam = go.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = couverture.height / 2f;
                cam.aspect = couverture.width / couverture.height;
                cam.transform.SetPositionAndRotation(new Vector3(couverture.center.x, 900f, couverture.center.y), Quaternion.Euler(90f, 0f, 0f));
                cam.nearClipPlane = 1f;
                cam.farClipPlane = 2000f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(1f, 0f, 1f, 1f);   // magenta : « rien ici »
                cam.targetTexture = rt;
                var lecture = new Texture2D(Taille, Taille, TextureFormat.RGB24, false);
                foreach (var sorte in new[] { Sorte.Route })
                {
                    for (int i = 0; i < rendus.Length; i++) if (rendus[i]) rendus[i].forceRenderingOff = sortes[i] != sorte;
                    foreach (var t in terrains) { t.drawHeightmap = false; t.drawTreesAndFoliage = sorte == Sorte.Arbre; t.detailObjectDistance = 0f; }   // les arbres du terrain, pas son herbe
                    cam.Render();
                    var actif = RenderTexture.active;
                    RenderTexture.active = rt;
                    lecture.ReadPixels(new Rect(0, 0, Taille, Taille), 0, 0);
                    RenderTexture.active = actif;
                    var px = lecture.GetPixels32();
                    var m = new bool[px.Length];
                    for (int i = 0; i < px.Length; i++) m[i] = !(px[i].r > 200 && px[i].g < 60 && px[i].b > 200);
                    masques[sorte] = m;
                }
                Object.DestroyImmediate(lecture);
            }
            finally
            {
                for (int i = 0; i < rendus.Length; i++) if (rendus[i]) rendus[i].forceRenderingOff = avant[i];
                for (int i = 0; i < terrains.Length; i++)
                {
                    terrains[i].drawHeightmap = terrainsAvant[i].sol;
                    terrains[i].drawTreesAndFoliage = terrainsAvant[i].arbres;
                    terrains[i].detailObjectDistance = terrainsAvant[i].details;
                    terrains[i].treeDistance = terrainsArbres[i].distance;
                    terrains[i].treeBillboardDistance = terrainsArbres[i].panneaux;
                }
                for (int i = 0; i < herbes.Length; i++) if (herbes[i]) herbes[i].enabled = herbesAvant[i];
                foreach (var l in lods) if (l) l.ForceLOD(-1);
                QualitySettings.lodBias = biaisAvant;
                if (go) Object.DestroyImmediate(go);
                rt.Release();
                Object.DestroyImmediate(rt);
            }

            // la composition (Benjamin, 2026-11-09 : « juste les noms des espaces et les routes détaillées, que ce soit lisible ») :
            // le fond et les routes seulement, élargies d'un pixel pour bien se lire ; ni arbres, ni bâtiments, ni eau.
            var plan = new Color32[Taille * Taille];
            bool Dans(Sorte s, int x, int y) => x >= 0 && y >= 0 && x < Taille && y < Taille && masques[s][y * Taille + x];
            for (int y = 0; y < Taille; y++)
                for (int x = 0; x < Taille; x++)
                {
                    bool route = Dans(Sorte.Route, x, y) || Dans(Sorte.Route, x + 1, y) || Dans(Sorte.Route, x - 1, y)
                                 || Dans(Sorte.Route, x, y + 1) || Dans(Sorte.Route, x, y - 1);
                    plan[y * Taille + x] = route ? Route : Fond;
                }
            var image = new Texture2D(Taille, Taille, TextureFormat.RGB24, false);
            image.SetPixels32(plan);
            image.Apply();
            File.WriteAllBytes(CheminPlan, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            AssetDatabase.ImportAsset(CheminPlan);
            if (AssetImporter.GetAtPath(CheminPlan) is TextureImporter imp && (imp.mipmapEnabled || imp.maxTextureSize < Taille))
            {
                imp.mipmapEnabled = false;
                imp.maxTextureSize = Taille;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
            photo = AssetDatabase.LoadAssetAtPath<Texture2D>(CheminPlan);
            RelireZones();
            RelirePnj();
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
            int compte(Sorte s) { int n = 0; foreach (var r in sortes) if (r == s) n++; return n; }
            Debug.Log($"Carte des PNJ : plan dessiné ({compte(Sorte.Route)} routes, {compte(Sorte.Batiment)} bâtiments, {compte(Sorte.Arbre)} arbres, {compte(Sorte.Eau)} eaux) -> {CheminPlan}");
            return true;
        }

        const string CheminPlan = "Assets/_Sandbox/VieDesPnj/Dialogues/PlanDeLaCarte.png";

        // Le plan dessiné est là (l'ancienne photo, avec ses nuages, ne compte pas).
        public bool PlanPret => photo && AssetDatabase.GetAssetPath(photo) == CheminPlan;

        // La photo vue du ciel : une caméra orthographique au-dessus du rectangle, rendue dans une image (rien n'est laissé dans la scène).
        public bool Photographier()
        {
            if (!CarteOuverte) { Debug.LogError("Carte des PNJ : ouvre d'abord la scène CartePrincipale."); return false; }
            const int Taille = 2048;
            var go = new GameObject("Photo de la carte (temporaire)") { hideFlags = HideFlags.HideAndDontSave };
            var rt = new RenderTexture(Taille, Taille, 24, RenderTextureFormat.ARGB32);
            try
            {
                var cam = go.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = couverture.height / 2f;
                cam.aspect = couverture.width / couverture.height;
                cam.transform.SetPositionAndRotation(new Vector3(couverture.center.x, 900f, couverture.center.y), Quaternion.Euler(90f, 0f, 0f));
                cam.nearClipPlane = 1f;
                cam.farClipPlane = 2000f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.25f, 0.3f, 0.2f);
                cam.targetTexture = rt;
                cam.Render();
                var avant = RenderTexture.active;
                RenderTexture.active = rt;
                var image = new Texture2D(Taille, Taille, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, Taille, Taille), 0, 0);
                image.Apply();
                RenderTexture.active = avant;
                File.WriteAllBytes(CheminPhoto, image.EncodeToJPG(85));
                Object.DestroyImmediate(image);
                AssetDatabase.ImportAsset(CheminPhoto);
                photo = AssetDatabase.LoadAssetAtPath<Texture2D>(CheminPhoto);
                RelireZones();
                RelirePnj();
                EditorUtility.SetDirty(this);
                AssetDatabase.SaveAssets();
                return true;
            }
            finally
            {
                if (go) Object.DestroyImmediate(go);
                rt.Release();
                Object.DestroyImmediate(rt);
            }
        }
    }
}
