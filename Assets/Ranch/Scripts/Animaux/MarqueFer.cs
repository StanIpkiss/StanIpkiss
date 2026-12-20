using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La marque du ranch sur la hanche d'une bête (2026-12-18, FerAMarquer) : posée au fer, elle est rouge orangé puis refroidit et reste
    // sombre pour toujours. Elle se pose du côté de la bête qui faisait face au joueur (Bovin.Marque : 1 droite, −1 gauche) et elle est
    // sauvegardée avec la bête. Le dessin (un rond barré) est PROVISOIRE : la vraie marque du ranch se dessinera avec Benjamin.
    public class MarqueFer : MonoBehaviour
    {
        const float Taille = 0.2f;             // m
        const float Refroidit = 4f;            // s
        static readonly Color Chaude = new Color(1f, 0.55f, 0.15f);
        static readonly Color Froide = new Color(0.17f, 0.11f, 0.07f);

        MeshRenderer rendu;
        MaterialPropertyBlock bloc;
        static Material materiau;
        static readonly int IdCouleur = Shader.PropertyToID("_BaseColor"), IdEmission = Shader.PropertyToID("_EmissionColor");
        float debut = -100f;
        Bovin bete;
        float finSursaut = -1f;

        // La pose sur cette bête (chaude : on vient de la faire ; sinon, une marque déjà refroidie, au chargement).
        public static MarqueFer Poser(Bovin b, int cote, bool chaude)
        {
            var objet = new GameObject("Marque du ranch");
            objet.transform.SetParent(b.transform, false);
            HancheLocale(b, cote, out Vector3 point, out Vector3 normale);
            objet.transform.localPosition = point + normale * 0.006f;
            // le carré regarde vers l'extérieur (sa face visible est vers −Z de son repère)
            objet.transform.localRotation = Quaternion.LookRotation(-normale, Vector3.up);
            var marque = objet.AddComponent<MarqueFer>();
            marque.bete = b;
            objet.AddComponent<MeshFilter>().sharedMesh = Carre();
            marque.rendu = objet.AddComponent<MeshRenderer>();
            marque.rendu.sharedMaterial = Materiau();
            marque.rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // (la bête grandit avec son échelle : la marque garde sa taille réelle d'aujourd'hui, elle grandira avec elle)
            float echelle = Mathf.Max(0.01f, b.transform.lossyScale.x);
            objet.transform.localScale = Vector3.one * (Taille / echelle);
            if (b.CorpsVivant) objet.transform.SetParent(b.CorpsVivant.Os("Bassin"), true);   // sur sa peau : elle suit ses pas
            Noter($"marque posée sur {b.Nom} : local {objet.transform.localPosition}, échelle de la bête {echelle:0.00}");
            if (chaude)
            {
                marque.debut = Time.time;
                marque.finSursaut = Time.time + 0.45f;
                AudioSource.PlayClipAtPoint(SonsBetes.Meuglement, b.transform.position + Vector3.up, 0.9f);
            }
            marque.Colorer();
            return marque;
        }

        void Update() => Colorer();

        void Colorer()
        {
            if (!rendu) return;
            float t = Mathf.Clamp01((Time.time - debut) / Refroidit);
            float lisse = t * t * (3f - 2f * t);
            bloc ??= new MaterialPropertyBlock();
            bloc.SetColor(IdCouleur, Color.Lerp(Chaude, Froide, lisse));
            bloc.SetColor(IdEmission, Chaude * (2.5f * (1f - lisse)));
            rendu.SetPropertyBlock(bloc);
            if (t >= 1f && finSursaut < 0f) enabled = false;
        }

        // Le sursaut : elle tressaille deux fois (comme Detresse, sans le flash ni la tête basse), seulement libre (sans parent).
        void LateUpdate()
        {
            if (finSursaut < 0f || !bete) return;
            float reste = (finSursaut - Time.time) / 0.45f;
            var b = bete.transform;
            if (reste <= 0f)
            {
                finSursaut = -1f;
                if (!b.parent) b.rotation = Quaternion.Euler(0f, b.eulerAngles.y, 0f);
                return;
            }
            if (b.parent) return;
            float u = 1f - reste;
            b.rotation = Quaternion.Euler(0f, b.eulerAngles.y, 0f) * Quaternion.Euler(-3f * Mathf.Sin(Mathf.PI * u), 0f, 5f * Mathf.Sin(u * Mathf.PI * 4f) * reste);
        }

        // ───── Où est la hanche : mesurée une fois par modèle (les sommets du corps, sinon sa boîte), dans le repère de la bête ─────

        struct Mesure { public Vector3 point; public float largeur; }
        static readonly Dictionary<Mesh, Mesure> mesures = new Dictionary<Mesh, Mesure>();
        static readonly Dictionary<Bovin, Mesh> corpsDe = new Dictionary<Bovin, Mesh>();

        // Côté droit (1) ou gauche (−1) : le point sur la peau et la direction vers l'extérieur, dans le repère de la bête.
        public static void HancheLocale(Bovin b, int cote, out Vector3 point, out Vector3 normale)
        {
            if (b.CorpsVivant && b.CorpsVivant.Hanche(cote, out Vector3 surLaPeau, out Vector3 dehors))
            {
                point = b.transform.InverseTransformPoint(surLaPeau);
                normale = b.transform.InverseTransformDirection(dehors);
                return;
            }
            var m = Mesurer(b);
            point = new Vector3(m.largeur * (cote >= 0 ? 1f : -1f), m.point.y, m.point.z);
            normale = new Vector3(cote >= 0 ? 1f : -1f, 0f, 0f);
        }

        // La même chose dans le monde (le fer la suit pendant le geste, même si la bête bouge).
        public static void Hanche(Bovin b, int cote, out Vector3 point, out Vector3 normale)
        {
            HancheLocale(b, cote, out Vector3 p, out Vector3 n);
            point = b.transform.TransformPoint(p);
            normale = b.transform.TransformDirection(n).normalized;
        }

        static Mesure Mesurer(Bovin b)
        {
            corpsDe.TryGetValue(b, out Mesh cle);
            if (cle && mesures.TryGetValue(cle, out Mesure deja)) return deja;

            // chaque bloc du modèle (la vache est faite de blocs) : sa boîte dans le repère de la bête ; le corps = le plus gros
            var versLocal = b.transform.worldToLocalMatrix;
            var boites = new List<Bounds>();
            Bounds corps = default;
            Mesh formeCorps = null;
            float plusGrand = -1f;
            foreach (var r in b.GetComponentsInChildren<Renderer>())
            {
                if (r.GetComponent<MarqueFer>()) continue;
                Mesh forme = r is SkinnedMeshRenderer peau ? peau.sharedMesh : r is MeshRenderer ? r.GetComponent<MeshFilter>()?.sharedMesh : null;
                if (!forme) continue;
                var mat = versLocal * r.transform.localToWorldMatrix;
                var lb = r.localBounds;
                var boite = new Bounds(mat.MultiplyPoint3x4(lb.center), Vector3.zero);
                for (int i = 0; i < 8; i++)
                    boite.Encapsulate(mat.MultiplyPoint3x4(lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
                boites.Add(boite);
                float volume = boite.size.x * boite.size.y * boite.size.z;
                if (volume > plusGrand) { plusGrand = volume; corps = boite; formeCorps = forme; }
            }
            // la hanche : au quart arrière du corps, un peu au-dessus de sa mi-hauteur
            var point = new Vector3(0f, Mathf.Lerp(corps.min.y, corps.max.y, 0.6f), Mathf.Lerp(corps.min.z, corps.max.z, 0.22f));
            // la peau : le bord le plus écarté des blocs qui passent à cette hauteur et à cette place
            float largeur = 0f;
            foreach (var boite in boites)
                if (point.y >= boite.min.y && point.y <= boite.max.y && point.z >= boite.min.z && point.z <= boite.max.z)
                    largeur = Mathf.Max(largeur, Mathf.Abs(boite.max.x), Mathf.Abs(boite.min.x));
            if (largeur <= 0f) largeur = corps.extents.x;
            var mesure = new Mesure { point = point, largeur = largeur };
            Noter($"hanche mesurée ({b.name}) : {boites.Count} blocs, corps {corps.min} → {corps.max}, point {point}, peau à ±{largeur:0.000} m");
            cle = formeCorps ? formeCorps : new Mesh();
            corpsDe[b] = cle;
            mesures[cle] = mesure;
            return mesure;
        }

        // Le carré de la marque (1 × 1, face vers −Z) et son matériau : éclairé, découpé sur le dessin, émissif (la marque chaude).
        static Mesh carre;
        static Mesh Carre()
        {
            if (carre) return carre;
            carre = new Mesh { name = "Marque" };
            carre.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
            carre.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            carre.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            carre.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            carre.RecalculateBounds();
            return carre;
        }

        static Material Materiau()
        {
            if (materiau) return materiau;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            materiau = new Material(shader) { name = "Marque du ranch" };
            materiau.SetTexture("_BaseMap", Dessin().texture);
            materiau.SetFloat("_AlphaClip", 1f);
            materiau.SetFloat("_Cutoff", 0.5f);
            materiau.EnableKeyword("_ALPHATEST_ON");
            materiau.SetFloat("_Smoothness", 0.1f);
            materiau.EnableKeyword("_EMISSION");
            materiau.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            materiau.SetFloat("_Cull", 0f);
            return materiau;
        }

        // ───── Le dessin provisoire : un rond barré ─────
        static Sprite dessin;

        static Sprite Dessin()
        {
            if (dessin) return dessin;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Marque du ranch" };
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f, r = Mathf.Sqrt(u * u + v * v);
                    float anneau = 1f - Mathf.Clamp01(Mathf.Abs(r - 0.66f) / 0.1f - 0.6f);
                    float barre = Mathf.Abs(v) < 0.09f && Mathf.Abs(u) < 0.96f ? 1f : 0f;
                    // les bords un peu rongés : une marque au fer n'est jamais nette
                    float a = Mathf.Max(anneau, barre) * (0.75f + 0.25f * Mathf.PerlinNoise(x * 0.35f, y * 0.35f));
                    pixels[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            tex.SetPixels32(pixels);
            tex.Apply();
            return dessin = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n / Taille);
        }

        // Le journal de l'essai (Logs/Tests/marquage.txt) et la console.
        public static void Noter(string quoi)
        {
            Debug.Log($"Marquage : {quoi}");
#if UNITY_EDITOR
            try
            {
                string dossier = System.IO.Path.Combine(Application.dataPath, "..", "Logs", "Tests");
                System.IO.Directory.CreateDirectory(dossier);
                System.IO.File.AppendAllText(System.IO.Path.Combine(dossier, "marquage.txt"), $"[{System.DateTime.Now:HH:mm:ss}] {quoi}\n");
            }
            catch (System.Exception) { }
#endif
        }
    }
}
