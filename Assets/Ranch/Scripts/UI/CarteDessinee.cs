using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La CARTE DESSINÉE de la carte principale (2026-11-12, Benjamin : « une vraie map en 2D avec tous les reliefs, les routes, les terrains,
    // comme une carte ») : une image faite À PARTIR DES DONNÉES DU MONDE, pas une photo ni une caméra :
    //  - le SOL d'après les terrains : la couleur de chaque type de sol peint (herbe, herbe sèche, terre des chemins, asphalte des routes,
    //    roche, neige, sable, éboulis, roche rouge), teintée par l'altitude, ombrée par la pente (lumière du nord-ouest), avec des COURBES
    //    DE NIVEAU tous les 10 m (plus marquées tous les 50 m) ;
    //  - les FORÊTS : un point vert par arbre du terrain ;
    //  - l'EAU : les maillages d'eau (fleuve, mares, piscines) dessinés en bleu ;
    //  - les CONSTRUCTIONS : un rayon vers le bas par pixel ; ce qui dépasse de 2,6 m du sol est un bâtiment (brun, bordé) ; au ras du sol, le
    //    béton et les trottoirs en gris clair, la terre en brun clair, l'asphalte en gris sombre ; les bêtes, véhicules et personnages
    //    (corps physiques) sont ignorés.
    // Dessinée une fois par partie (en quelques images, la carte apparaît au fur et à mesure), pour une zone carrée ; CarteAgenceFox l'affiche
    // et dessine par-dessus les terrains à vendre, les noms des lieux et le joueur.
    public static class CarteDessinee
    {
        public static Texture2D Texture { get; private set; }
        public static Rect Zone { get; private set; }
        public static bool Prete { get; private set; }
        public static bool EnCours { get; private set; }

        const int Taille = 1280;   // (1 300 m → 1 m par pixel : net même zoomé ×5)
        const float HauteurBatiment = 2.6f;

        // la palette (une carte imprimée : couleurs douces, sol clair)
        static readonly Color32 Herbe = C(0.74f, 0.81f, 0.60f), HerbeSeche = C(0.82f, 0.79f, 0.57f), Terre = C(0.74f, 0.61f, 0.45f),
            Asphalte = C(0.34f, 0.33f, 0.32f), Roche = C(0.68f, 0.64f, 0.58f), Neige = C(0.96f, 0.96f, 0.95f), Sable = C(0.89f, 0.81f, 0.61f),
            Eboulis = C(0.74f, 0.70f, 0.62f), RocheRouge = C(0.78f, 0.56f, 0.41f), Inconnu = C(0.76f, 0.76f, 0.70f),
            Foret = C(0.40f, 0.57f, 0.34f), Eau = C(0.45f, 0.67f, 0.81f), Batiment = C(0.44f, 0.31f, 0.25f), BordBatiment = C(0.25f, 0.17f, 0.13f),
            Beton = C(0.82f, 0.80f, 0.76f), HorsCarte = C(0.90f, 0.86f, 0.78f);

        static Color32 C(float r, float g, float b) => new Color32((byte)(r * 255f), (byte)(g * 255f), (byte)(b * 255f), 255);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier()
        {
            Texture = null;
            Prete = false;
            EnCours = false;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= ApresChargement;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += ApresChargement;
        }

        // Le dessin en route : sa coroutine vit sur un menu de la scène. Une scène chargée (une partie, le retour au menu) détruit ce menu et
        // arrête la coroutine sans la finir : EnCours restait vrai pour toujours, et la carte ne se dessinait plus (audit 2026-11-17).
        static int dessin;

        static void ApresChargement(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (mode != UnityEngine.SceneManagement.LoadSceneMode.Single || !EnCours) return;
            dessin++;   // l'ancien dessin, s'il revenait, ne touche plus à EnCours
            EnCours = false;
        }

        // Dessine la carte de cette zone (carrée), en « taille » pixels de côté (0 : la taille du jeu). À lancer en coroutine (en jeu), ou à
        // dérouler d'un coup (l'éditeur : « Ranch > Carte > Dessiner la carte de l'agence ») ; Texture se remplit au fur et à mesure.
        // EnCours redevient faux quoi qu'il arrive : fin du dessin, coroutine arrêtée (finally), scène changée (ApresChargement).
        public static IEnumerator Dessiner(Rect zone, int cotePixels = 0)
        {
            if (EnCours) yield break;
            EnCours = true;
            int mien = ++dessin;
            try
            {
                var etapes = Etapes(zone, cotePixels);
                while (etapes.MoveNext()) yield return etapes.Current;
            }
            finally
            {
                if (mien == dessin) EnCours = false;
            }
        }

        static IEnumerator Etapes(Rect zone, int cotePixels)
        {
            Prete = false;
            Zone = zone;
            int n = cotePixels > 0 ? cotePixels : Taille;
            if (!Texture || Texture.width != n)
            {
                Texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Carte dessinée", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            }
            var px = new Color32[n * n];
            var hauteurs = new float[n * n];
            var sol = new bool[n * n];        // un terrain sous ce pixel
            var classes = new byte[n * n];    // 0 rien, 1 route, 2 béton, 3 terre, 4 eau, 5 bâtiment, 6 forêt
            float pas = zone.width / n;
            Vector3 X(int i, int j) => new Vector3(zone.xMin + (i + 0.5f) * pas, 0f, zone.yMin + (j + 0.5f) * pas);

            // ───── 1. le sol : type de sol, altitude, ombrage ─────
            var terrains = new List<(Terrain t, Vector3 origine, Vector3 taille, Texture2D[] alphas, Color32[] palette, bool lisibles)>();
            foreach (var t in Terrain.activeTerrains)
            {
                var d = t ? t.terrainData : null;
                if (!d) continue;
                var couches = d.terrainLayers;
                var palette = new Color32[couches.Length];
                for (int l = 0; l < couches.Length; l++) palette[l] = CouleurDeCouche(couches[l] ? couches[l].name : "");
                var alphas = d.alphamapTextures;
                bool lisibles = true;
                try { if (alphas.Length > 0) alphas[0].GetPixelBilinear(0.5f, 0.5f); } catch (System.Exception) { lisibles = false; }
                terrains.Add((t, t.GetPosition(), d.size, alphas, palette, lisibles));
            }
            float hMin = float.MaxValue, hMax = float.MinValue;
            var normales = new Vector3[n * n];
            var couleurSol = new Color32[n * n];
            var poids = new float[16];
            for (int j = 0; j < n; j++)
            {
                for (int i = 0; i < n; i++)
                {
                    int k = j * n + i;
                    var p = X(i, j);
                    int it = -1;
                    for (int q = 0; q < terrains.Count; q++)
                    {
                        var (t, o, taille, _, _, _) = terrains[q];
                        if (p.x >= o.x && p.x <= o.x + taille.x && p.z >= o.z && p.z <= o.z + taille.z) { it = q; break; }
                    }
                    if (it < 0) { px[k] = HorsCarte; continue; }
                    var (terrain, origine, dim, alphas, palette, lisibles) = terrains[it];
                    sol[k] = true;
                    float u = (p.x - origine.x) / dim.x, v = (p.z - origine.z) / dim.z;
                    float h = terrain.SampleHeight(p) + origine.y;
                    hauteurs[k] = h;
                    if (h < hMin) hMin = h;
                    if (h > hMax) hMax = h;
                    normales[k] = terrain.terrainData.GetInterpolatedNormal(u, v);
                    // la couleur du sol : le mélange des couches peintes
                    float r = 0f, g = 0f, b = 0f, total = 0f;
                    int nc = palette.Length;
                    if (lisibles)
                    {
                        // une lecture par texture (4 couches dedans), pas une par couche
                        for (int ti = 0; ti * 4 < nc && ti < alphas.Length; ti++)
                        {
                            var c = alphas[ti].GetPixelBilinear(u, v);
                            for (int canal = 0; canal < 4; canal++)
                            {
                                int l = ti * 4 + canal;
                                if (l >= nc) break;
                                float w = canal == 0 ? c.r : canal == 1 ? c.g : canal == 2 ? c.b : c.a;
                                if (w <= 0.001f) continue;
                                r += palette[l].r * w; g += palette[l].g * w; b += palette[l].b * w; total += w;
                            }
                        }
                    }
                    else
                    {
                        var d = terrain.terrainData;
                        int ax = Mathf.Clamp(Mathf.FloorToInt(u * d.alphamapWidth), 0, d.alphamapWidth - 1);
                        int ay = Mathf.Clamp(Mathf.FloorToInt(v * d.alphamapHeight), 0, d.alphamapHeight - 1);
                        var a = d.GetAlphamaps(ax, ay, 1, 1);
                        for (int l = 0; l < nc && l < a.GetLength(2); l++)
                        {
                            float w = a[0, 0, l];
                            if (w <= 0.001f) continue;
                            r += palette[l].r * w; g += palette[l].g * w; b += palette[l].b * w; total += w;
                        }
                    }
                    couleurSol[k] = total > 0.001f ? new Color32((byte)(r / total), (byte)(g / total), (byte)(b / total), 255) : Inconnu;
                }
                if (j % 48 == 47) yield return null;
            }
            if (hMax <= hMin) { hMin = 0f; hMax = 1f; }

            // ombrage par la pente (lumière du nord-ouest) et teinte d'altitude ; les routes gardent leur gris
            Vector3 lumiere = new Vector3(-0.5f, 0.8f, 0.5f).normalized;
            for (int k = 0; k < n * n; k++)
            {
                if (!sol[k]) continue;
                var c = couleurSol[k];
                float ombre = 0.72f + 0.5f * Mathf.Clamp01(Vector3.Dot(normales[k], lumiere));
                float alt = Mathf.InverseLerp(hMin, hMax, hauteurs[k]);
                // plus c'est haut, plus le sol tire vers le brun clair de la roche (les sommets restent neige si peints)
                float brun = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.8f, alt)) * 0.35f;
                float r = Mathf.Lerp(c.r, Roche.r, brun) * ombre, g = Mathf.Lerp(c.g, Roche.g, brun) * ombre, b = Mathf.Lerp(c.b, Roche.b, brun) * ombre;
                px[k] = new Color32((byte)Mathf.Clamp(r, 0f, 255f), (byte)Mathf.Clamp(g, 0f, 255f), (byte)Mathf.Clamp(b, 0f, 255f), 255);
            }
            // courbes de niveau : tous les 10 m, plus fortes tous les 50 m
            for (int j = 0; j < n - 1; j++)
                for (int i = 0; i < n - 1; i++)
                {
                    int k = j * n + i;
                    if (!sol[k] || !sol[k + 1] || !sol[k + n]) continue;
                    int n0 = Mathf.FloorToInt(hauteurs[k] / 10f), n1 = Mathf.FloorToInt(hauteurs[k + 1] / 10f), n2 = Mathf.FloorToInt(hauteurs[k + n] / 10f);
                    if (n0 == n1 && n0 == n2) continue;
                    int niveau = Mathf.Max(n0, n1, n2);
                    float f = niveau % 5 == 0 ? 0.68f : 0.84f;
                    var c = px[k];
                    px[k] = new Color32((byte)(c.r * f), (byte)(c.g * f), (byte)(c.b * f), 255);
                }
            Texture.SetPixels32(px);
            Texture.Apply(false);
            yield return null;

            // ───── 2. les forêts : un point par arbre du terrain ─────
            foreach (var (t, o, taille, _, _, _) in terrains)
            {
                var arbres = t.terrainData.treeInstances;
                for (int a = 0; a < arbres.Length; a++)
                {
                    var p = arbres[a].position;
                    int i = Mathf.FloorToInt((o.x + p.x * taille.x - zone.xMin) / pas), j = Mathf.FloorToInt((o.z + p.z * taille.z - zone.yMin) / pas);
                    if (i < 0 || j < 0 || i >= n || j >= n) continue;
                    int k = j * n + i;
                    classes[k] = 6;
                    px[k] = Melanger(px[k], Foret, 0.85f);
                    if (i + 1 < n && classes[k + 1] == 0) px[k + 1] = Melanger(px[k + 1], Foret, 0.45f);
                    if (j + 1 < n && classes[k + n] == 0) px[k + n] = Melanger(px[k + n], Foret, 0.45f);
                    if (a % 4000 == 3999) yield return null;
                }
            }
            // (2026-12-08) les arbres dessinés en série (sortis du terrain : collines, zone de jeu)
            int enSerie = 0;
            foreach (var p in ForetDesCollines.Pieds())
            {
                int i = Mathf.FloorToInt((p.x - zone.xMin) / pas), j = Mathf.FloorToInt((p.z - zone.yMin) / pas);
                if (++enSerie % 4000 == 0) yield return null;
                if (i < 0 || j < 0 || i >= n || j >= n) continue;
                int k = j * n + i;
                classes[k] = 6;
                px[k] = Melanger(px[k], Foret, 0.85f);
                if (i + 1 < n && classes[k + 1] == 0) px[k + 1] = Melanger(px[k + 1], Foret, 0.45f);
                if (j + 1 < n && classes[k + n] == 0) px[k + n] = Melanger(px[k + n], Foret, 0.45f);
            }
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                // les sapins restés en objets (shader Ranch/Sapin)
                if (!r.sharedMaterial || !r.sharedMaterial.shader || !r.sharedMaterial.shader.name.Contains("Sapin")) continue;
                var c = r.bounds.center;
                int i = Mathf.FloorToInt((c.x - zone.xMin) / pas), j = Mathf.FloorToInt((c.z - zone.yMin) / pas);
                if (i < 0 || j < 0 || i >= n || j >= n) continue;
                classes[j * n + i] = 6;
                px[j * n + i] = Melanger(px[j * n + i], Foret, 0.85f);
            }
            Texture.SetPixels32(px);
            Texture.Apply(false);
            yield return null;

            // ───── 3. l'eau : les maillages d'eau, triangle par triangle ─────
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!EstDeLEau(r)) continue;
                var filtre = r.GetComponent<MeshFilter>();
                var mesh = filtre ? filtre.sharedMesh : null;
                if (!mesh) continue;
                Vector3[] sommets = null;
                int[] tris = null;
                try { sommets = mesh.vertices; tris = mesh.triangles; }   // (un maillage non lisible : on ne dessine rien, jamais son emprise)
                catch (System.Exception) { }
                if (sommets == null || tris == null || sommets.Length == 0) continue;
                var m = r.transform.localToWorldMatrix;
                for (int t = 0; t < tris.Length; t += 3)
                    Triangle(px, classes, n, zone, pas, m.MultiplyPoint3x4(sommets[tris[t]]), m.MultiplyPoint3x4(sommets[tris[t + 1]]), m.MultiplyPoint3x4(sommets[tris[t + 2]]));
            }
            Texture.SetPixels32(px);
            Texture.Apply(false);
            yield return null;

            // ───── 4. les constructions : un rayon vers le bas par pixel ─────
            var memo = new Dictionary<Collider, byte>();
            int fait = 0;
            for (int j = 0; j < n; j++)
            {
                for (int i = 0; i < n; i++)
                {
                    int k = j * n + i;
                    if (!sol[k] || classes[k] == 4) continue;
                    var p = X(i, j);
                    if (!Physics.Raycast(new Vector3(p.x, 1200f, p.z), Vector3.down, out var touche, 2400f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    var col = touche.collider;
                    if (col is TerrainCollider) continue;
                    if (!memo.TryGetValue(col, out byte classe))
                    {
                        classe = Classer(col);
                        memo[col] = classe;
                    }
                    if (classe == 0) continue;
                    float auDessus = touche.point.y - hauteurs[k];
                    if (classe == 5 && auDessus < HauteurBatiment) continue;   // un muret, une clôture, une voiture : pas un bâtiment
                    if (classe != 5 && auDessus > HauteurBatiment) classe = 5;   // un sol trouvé en hauteur : un toit plat (terrasse) → bâtiment
                    classes[k] = classe;
                }
                fait += n;
                if (j % 24 == 23)
                {
                    PeindreConstructions(px, classes, n);
                    Texture.SetPixels32(px);
                    Texture.Apply(false);
                    yield return null;
                }
            }
            PeindreConstructions(px, classes, n);
            Texture.SetPixels32(px);
            Texture.Apply(false);
            Prete = true;
        }

        // Ce qu'est ce collider sur la carte : 1 route, 2 béton, 3 terre, 5 bâtiment, 0 rien (bêtes, véhicules, personnages, arbres, décor).
        public static byte Classer(Collider col)
        {
            if (col.attachedRigidbody) return 0;   // ce qui bouge (bêtes, véhicules, joueur)
            var t = col.transform;
            for (var a = t; a; a = a.parent)
            {
                string nom = a.name;
                if (nom.StartsWith("Arbres du terrain") || nom.StartsWith("Sapin") || nom.StartsWith("Cactus") || nom.StartsWith("Armoise")
                    || nom.StartsWith("Pierre") || nom.StartsWith("Rocher") || nom.StartsWith("Herbe") || nom.StartsWith("Joueur") || nom.Contains("Piquet")
                    || nom.StartsWith("Cloture") || nom.StartsWith("Clôture") || nom.StartsWith("Troncon") || nom.StartsWith("Tronçon"))
                    return 0;
            }
            var rendu = col.GetComponent<Renderer>() ?? col.GetComponentInParent<Renderer>() ?? col.GetComponentInChildren<Renderer>();
            if (!rendu) return 5;
            var mat = rendu.sharedMaterial;
            if (mat && mat.shader && (mat.shader.name.Contains("Sapin") || mat.shader.name.Contains("Pierre"))) return 0;
            if (EstDeLEau(rendu)) return 4;
            Color c = CouleurDe(mat);
            float lum = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
            float max = Mathf.Max(c.r, c.g, c.b), min = Mathf.Min(c.r, c.g, c.b), sat = max <= 0.001f ? 0f : (max - min) / max;
            string nomMat = mat ? mat.name : "";
            if (nomMat.Contains("Asphalte") || nomMat.Contains("Road") || nomMat.Contains("Route")) return 1;
            if (nomMat.Contains("Beton") || nomMat.Contains("Trottoir") || nomMat.Contains("Gravier") || nomMat.Contains("Parking")) return 2;
            if (nomMat.Contains("Terre") || nomMat.Contains("Chemin")) return 3;
            // un sol gris ou brun : route, béton, terre ; le reste (toits, murs) : bâtiment (décidé ensuite par sa hauteur)
            if (sat < 0.12f && lum < 0.42f) return 1;
            if (sat < 0.12f && lum >= 0.42f) return 2;
            if (c.r > c.g && c.g > c.b && sat < 0.5f && lum > 0.4f) return 3;
            return 5;
        }

        // De l'eau : nommée ou à matériau d'eau ; sinon une surface PLATE (moins de 1,5 m d'épaisseur) et bleue. (Jamais une vitre, une enseigne,
        // un drapeau : debout, ils ne sont pas plats — le gros bloc bleu du premier essai.)
        internal static bool EstDeLEau(Renderer r)
        {
            string nom = r.name, mat = r.sharedMaterial ? r.sharedMaterial.name : "";
            if (nom.StartsWith("Eau") || nom.StartsWith("Fleuve") || nom.StartsWith("Mare") || nom.StartsWith("Etang") || nom.StartsWith("Étang") || nom.StartsWith("Lac") || nom.StartsWith("Piscine")) return true;
            if (mat.StartsWith("Eau") || mat.Contains("Water")) return true;
            if (r.bounds.size.y > 1.5f) return false;
            var c = CouleurDe(r.sharedMaterial);
            return c.b > c.r * 1.3f && c.b > c.g * 1.05f && c.b > 0.3f;
        }

        public static Color CouleurDe(Material mat)
        {
            if (!mat) return Color.gray;
            if (mat.HasProperty("_BaseColor")) return mat.GetColor("_BaseColor");
            if (mat.HasProperty("_Color")) return mat.color;
            return Color.gray;
        }

        // Les pixels classés route, béton, terre, bâtiment prennent leur couleur ; les bâtiments ont un bord sombre.
        static void PeindreConstructions(Color32[] px, byte[] classes, int n)
        {
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int k = j * n + i;
                    switch (classes[k])
                    {
                        case 1: px[k] = Asphalte; break;
                        case 2: px[k] = Beton; break;
                        case 3: px[k] = Terre; break;
                        case 5:
                            bool bord = i == 0 || j == 0 || i == n - 1 || j == n - 1
                                || classes[k - 1] != 5 || classes[k + 1] != 5 || classes[k - n] != 5 || classes[k + n] != 5;
                            px[k] = bord ? BordBatiment : Batiment;
                            break;
                    }
                }
        }

        static void Triangle(Color32[] px, byte[] classes, int n, Rect zone, float pas, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector2 A = new Vector2((a.x - zone.xMin) / pas, (a.z - zone.yMin) / pas), B = new Vector2((b.x - zone.xMin) / pas, (b.z - zone.yMin) / pas), Cc = new Vector2((c.x - zone.xMin) / pas, (c.z - zone.yMin) / pas);
            int i0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.x, B.x, Cc.x))), i1 = Mathf.Min(n - 1, Mathf.CeilToInt(Mathf.Max(A.x, B.x, Cc.x)));
            int j0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.y, B.y, Cc.y))), j1 = Mathf.Min(n - 1, Mathf.CeilToInt(Mathf.Max(A.y, B.y, Cc.y)));
            float aire = (B.x - A.x) * (Cc.y - A.y) - (Cc.x - A.x) * (B.y - A.y);
            if (Mathf.Abs(aire) < 1e-6f) return;
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    Vector2 p = new Vector2(i + 0.5f, j + 0.5f);
                    float w0 = ((B.x - p.x) * (Cc.y - p.y) - (Cc.x - p.x) * (B.y - p.y)) / aire;
                    float w1 = ((Cc.x - p.x) * (A.y - p.y) - (A.x - p.x) * (Cc.y - p.y)) / aire;
                    float w2 = 1f - w0 - w1;
                    if (w0 < -0.02f || w1 < -0.02f || w2 < -0.02f) continue;
                    classes[j * n + i] = 4;
                    px[j * n + i] = Eau;
                }
        }

        static Color32 CouleurDeCouche(string nom)
        {
            if (nom.Contains("HerbeSeche")) return HerbeSeche;
            if (nom.Contains("Herbe")) return Herbe;
            if (nom.Contains("RocheRouge")) return RocheRouge;
            if (nom.Contains("Roche")) return Roche;
            if (nom.Contains("Asphalte")) return Asphalte;
            if (nom.Contains("Terre")) return Terre;
            if (nom.Contains("Neige")) return Neige;
            if (nom.Contains("Sable")) return Sable;
            if (nom.Contains("Eboulis")) return Eboulis;
            return Inconnu;
        }

        static Color32 Melanger(Color32 a, Color32 b, float t) =>
            new Color32((byte)Mathf.Lerp(a.r, b.r, t), (byte)Mathf.Lerp(a.g, b.g, t), (byte)Mathf.Lerp(a.b, b.b, t), 255);
    }
}
