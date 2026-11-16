using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Outil de débogage : prend des captures de la carte ouverte aux endroits où il y a des routes (carrefours, virages,
    // bouts de route) et les écrit dans le dossier « Captures » à côté d'Assets. Ce qu'on y voit est le rendu réel d'Unity
    // (éclairage, façades, terrain), à relire sans avoir à chercher les bons angles. Ranch > Débogage > Captures des routes.
    public static class CapturesRoutes
    {
        // Les endroits, en coordonnées du plan (x vers l'est, y vers le sud) : nom, x, y.
        static readonly (string nom, float x, float y)[] Endroits =
        {
            ("ouest-main", 449, 420), ("beckwood-1", 492, 420), ("beckwood-2", 570, 420), ("beckwood-3", 492, 474), ("beckwood-4", 570, 474),
            ("limite-nord-1", 492, 392), ("limite-nord-2", 570, 392), ("ouest-2nd", 449, 474), ("coin-sud-ouest", 449, 512),
            ("sud-1", 492, 512), ("sud-2", 570, 512), ("tour-1", 492, 590), ("tour-2", 570, 590), ("equipements-oak", 645, 245),
            ("equipements-main", 645, 420), ("quartier-574", 574, 200), ("quartier-coin", 449, 245), ("quartier-elm", 492, 295),
            ("quartier-grille", 520, 300), ("fox", 235, 60), ("fourche-ouest", 250, 530), ("bout-sud-est", 640, 640), ("bout-ouest", 338, 420),
            ("tour-nord", 600, 58), ("route-stanley", 395, 272),
        };

        [OutilRanch("Ranch/Débogage/Captures des routes")]
        public static void Prendre()
        {
            var terrain = Terrain.activeTerrain ? Terrain.activeTerrain : Object.FindAnyObjectByType<Terrain>();
            if (!terrain)
            {
                Debug.LogWarning("Ranch : ouvre la carte principale avant de prendre des captures.");
                return;
            }
            string dossier = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Captures");
            Directory.CreateDirectory(dossier);
            foreach (var ancien in Directory.GetFiles(dossier, "*.png")) File.Delete(ancien);

            var objet = new GameObject("CameraCaptures") { hideFlags = HideFlags.HideAndDontSave };
            var camera = objet.AddComponent<Camera>();
            camera.fieldOfView = 55f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 1500f;
            camera.clearFlags = CameraClearFlags.Skybox;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = rt;
            var ecran = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            int nombre = 0;
            try
            {
                foreach (var (nom, px, py) in Endroits)
                    foreach (var (vue, azimut, distance, hauteur) in new[] { ("sud", 200f, 55f, 40f), ("nord", 20f, 55f, 40f), ("pres-sud", 200f, 22f, 9f), ("pres-nord", 20f, 22f, 9f), ("pres-est", 110f, 22f, 9f), ("pres-ouest", 290f, 22f, 9f) })
                    {
                        Vector3 cible = new Vector3(px - 400f, 0f, 400f - py);
                        cible.y = terrain.SampleHeight(cible) + terrain.transform.position.y;
                        float a = azimut * Mathf.Deg2Rad;
                        Vector3 position = cible + new Vector3(Mathf.Sin(a) * distance, hauteur, Mathf.Cos(a) * distance);
                        objet.transform.SetPositionAndRotation(position, Quaternion.LookRotation(cible - position));
                        camera.Render();
                        var actif = RenderTexture.active;
                        RenderTexture.active = rt;
                        ecran.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                        ecran.Apply();
                        RenderTexture.active = actif;
                        File.WriteAllBytes(Path.Combine(dossier, $"{nom}-{vue}.png"), ecran.EncodeToPNG());
                        nombre++;
                    }
            }
            finally
            {
                camera.targetTexture = null;
                Object.DestroyImmediate(objet);
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(ecran);
            }
            Debug.Log($"Ranch : {nombre} captures des routes écrites dans {dossier}.");
        }
    }
}
