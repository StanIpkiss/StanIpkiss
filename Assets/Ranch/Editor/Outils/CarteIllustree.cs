using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LA CARTE ILLUSTRÉE de toute la vallée (2026-12-02, maquette validée par Benjamin, style de sa référence « Hampshire College » :
    // https://claude.ai/artifact/3dXkExXvEZ4Q1Vz6MxxkXb ; Docs/BoucleJouable.md, Telephone.md). Dessinée UNE FOIS dans l'éditeur (« Ranch >
    // Carte > Dessiner la carte illustrée (carte ouverte) »), d'après le VRAI monde, puis gardée en image (ReglagesRanch.carteIllustree) :
    //  - le sol d'après la peinture du terrain, en couleurs douces (un peu moins vives : « un tout petit peu moins vif, moins clair »), un
    //    léger relief de lumière, SANS courbes de niveau ;
    //  - les sous-bois : plus sombres là où les arbres sont serrés ;
    //  - l'eau, les routes grises (bord un peu plus foncé), le béton, la terre des chemins (classés comme la carte de l'agence : CarteDessinee) ;
    //  - chaque bâtiment en léger relief : son toit (la couleur de son matériau), son mur de face au sud, son ombre ;
    //  - sur chaque arbre planté (arbres du terrain, sapins posés en objets) un DESSIN : feuillu (tronc, feuillage en deux tons, branche, ombre),
    //    sapin (trois étages, une face à l'ombre), cactus (tronc, deux bras) ; un par case de `caseArbre` m au plus ;
    //  - des montagnes dessinées (face claire, face à l'ombre, neige au sommet des plus hautes) sur les hauteurs.
    // Tout est trié du nord au sud : ce qui est plus bas sur la carte passe devant.
    // (audit 2026-12-02 : dans Editor/, il n'est jamais appelé en jeu ; le jeu lit seulement l'image enregistrée)
    public static class CarteIllustree
    {
        public static Texture2D Texture { get; private set; }
        public static Rect Zone { get; private set; }
        public static bool Prete { get; private set; }

        // la palette (la maquette, un peu moins vive)
        static readonly Color Herbe = new Color(0.53f, 0.74f, 0.34f), HerbeSeche = new Color(0.66f, 0.72f, 0.40f), Terre = new Color(0.80f, 0.74f, 0.58f),
            Asphalte = new Color(0.79f, 0.80f, 0.80f), BordRoute = new Color(0.66f, 0.67f, 0.67f), Roche = new Color(0.68f, 0.66f, 0.58f),
            Neige = new Color(0.95f, 0.95f, 0.94f), Sable = new Color(0.90f, 0.82f, 0.63f), Eboulis = new Color(0.70f, 0.67f, 0.60f),
            RocheRouge = new Color(0.84f, 0.63f, 0.45f), Inconnu = new Color(0.60f, 0.72f, 0.42f), Eau = new Color(0.36f, 0.64f, 0.83f),
            EauClaire = new Color(0.55f, 0.77f, 0.90f), Beton = new Color(0.85f, 0.84f, 0.81f), SousBois = new Color(0.33f, 0.55f, 0.24f),
            HorsCarte = new Color(0.62f, 0.72f, 0.50f);

        const float HauteurBatiment = 2.6f;
        public const float CaseArbre = 8f;          // un dessin d'arbre par case de 8 m au plus
        const float TailleFeuillu = 11f, TailleSapin = 10f, TailleCactus = 6f;   // largeur des dessins (m)

        enum Genre { Feuillu, Sapin, Cactus, Montagne, MontagneNeige }

        // Dessine la carte de cette zone (carrée), en « cote » pixels de côté. En coroutine (l'éditeur la déroule) ; Texture se remplit à la fin.
        public static IEnumerator Dessiner(Rect zone, int cote)
        {
            Prete = false;
            Zone = zone;
            int n = cote;
            float pas = zone.width / n;
            Vector3 X(int i, int j) => new Vector3(zone.xMin + (i + 0.5f) * pas, 0f, zone.yMin + (j + 0.5f) * pas);
            var px = new Color[n * n];
            var hauteurs = new float[n * n];
            var sol = new bool[n * n];
            var classes = new byte[n * n];          // 0 rien, 1 route, 2 béton, 3 terre, 4 eau, 5 bâtiment
            var toits = new Color[n * n];

            // ───── 1. le sol : la peinture du terrain, un léger relief ─────
            var terrains = new List<(Terrain t, Vector3 o, Vector3 taille, Color[] palette)>();
            foreach (var t in Terrain.activeTerrains)
            {
                var d = t ? t.terrainData : null;
                if (!d) continue;
                var couches = d.terrainLayers;
                var palette = new Color[couches.Length];
                for (int l = 0; l < couches.Length; l++) palette[l] = Couche(couches[l] ? couches[l].name : "");
                terrains.Add((t, t.GetPosition(), d.size, palette));
            }
            var lumiere = new Vector3(-0.5f, 0.8f, 0.5f).normalized;
            float hMin = float.MaxValue, hMax = float.MinValue;
            for (int j = 0; j < n; j++)
            {
                for (int i = 0; i < n; i++)
                {
                    int k = j * n + i;
                    var p = X(i, j);
                    int it = -1;
                    for (int q = 0; q < terrains.Count; q++)
                    {
                        var (_, o, s, _) = terrains[q];
                        if (p.x >= o.x && p.x <= o.x + s.x && p.z >= o.z && p.z <= o.z + s.z) { it = q; break; }
                    }
                    if (it < 0) { px[k] = HorsCarte; continue; }
                    var (terrain, origine, dim, pal) = terrains[it];
                    sol[k] = true;
                    float u = (p.x - origine.x) / dim.x, v = (p.z - origine.z) / dim.z;
                    float h = terrain.SampleHeight(p) + origine.y;
                    hauteurs[k] = h;
                    hMin = Mathf.Min(hMin, h); hMax = Mathf.Max(hMax, h);
                    var data = terrain.terrainData;
                    int ax = Mathf.Clamp(Mathf.FloorToInt(u * data.alphamapWidth), 0, data.alphamapWidth - 1);
                    int ay = Mathf.Clamp(Mathf.FloorToInt(v * data.alphamapHeight), 0, data.alphamapHeight - 1);
                    var a = data.GetAlphamaps(ax, ay, 1, 1);
                    Color c = Color.black;
                    float total = 0f;
                    for (int l = 0; l < pal.Length && l < a.GetLength(2); l++) { float w = a[0, 0, l]; if (w > 0.001f) { c += pal[l] * w; total += w; } }
                    c = total > 0.001f ? c / total : Inconnu;
                    float ombre = 0.9f + 0.14f * Mathf.Clamp01(Vector3.Dot(data.GetInterpolatedNormal(u, v), lumiere));
                    px[k] = new Color(c.r * ombre, c.g * ombre, c.b * ombre, 1f);
                }
                if (j % 32 == 31) yield return null;
            }
            if (hMax <= hMin) { hMin = 0f; hMax = 1f; }

            // ───── 2. les arbres (relevés), les sous-bois ─────
            var dessins = new List<(float x, float z, float taille, Genre genre, int variante)>();
            var densite = new float[n * n];
            var cases = new HashSet<long>();
            var alea = new System.Random(1234);
            void Arbre(Vector3 p, Genre genre)
            {
                int i = Mathf.FloorToInt((p.x - zone.xMin) / pas), j = Mathf.FloorToInt((p.z - zone.yMin) / pas);
                if (i < 0 || j < 0 || i >= n || j >= n) return;
                densite[j * n + i] += 1f;
                long c = ((long)Mathf.FloorToInt(p.x / CaseArbre) << 32) ^ (uint)Mathf.FloorToInt(p.z / CaseArbre);
                if (!cases.Add(c)) return;
                float t = genre == Genre.Sapin ? TailleSapin : genre == Genre.Cactus ? TailleCactus : TailleFeuillu;
                dessins.Add((p.x, p.z, t * (0.85f + (float)alea.NextDouble() * 0.35f), genre, alea.Next(4)));
            }
            foreach (var (t, o, s, _) in terrains)
            {
                var d = t.terrainData;
                var protos = d.treePrototypes;
                var instances = d.treeInstances;
                for (int a = 0; a < instances.Length; a++)
                {
                    var inst = instances[a];
                    string nom = inst.prototypeIndex < protos.Length && protos[inst.prototypeIndex].prefab ? protos[inst.prototypeIndex].prefab.name : "";
                    Arbre(o + Vector3.Scale(inst.position, s), GenreArbre(nom));
                    if (a % 6000 == 5999) yield return null;
                }
            }
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!r || r is ParticleSystemRenderer) continue;
                var mat = r.sharedMaterial;
                bool sapin = mat && mat.shader && mat.shader.name.Contains("Sapin");
                bool cactus = !sapin && r.name.StartsWith("Cactus");
                if (sapin || cactus) Arbre(r.bounds.center, sapin ? Genre.Sapin : Genre.Cactus);
            }
            // les sous-bois : la densité d'arbres, adoucie, assombrit le sol
            var flou = Flouter(densite, n, Mathf.Max(2, Mathf.RoundToInt(10f / pas)));
            for (int k = 0; k < n * n; k++)
            {
                if (!sol[k]) continue;
                float f = Mathf.Clamp01(flou[k] * pas * pas / 25f) * 0.45f;
                if (f > 0.01f) px[k] = Color.Lerp(px[k], SousBois, f);
            }
            yield return null;

            // ───── 3. les montagnes dessinées : sur les hauteurs (au-dessus de la médiane + 60 m), une tous les 55 m environ ─────
            var triees = new List<float>();
            for (int k = 0; k < n * n; k += 7) if (sol[k]) triees.Add(hauteurs[k]);
            triees.Sort();
            float mediane = triees.Count > 0 ? triees[triees.Count / 2] : hMin;
            float seuil = mediane + 60f, neige = hMax - (hMax - hMin) * 0.3f;
            for (float z = zone.yMin; z < zone.yMax; z += 55f)
                for (float x = zone.xMin; x < zone.xMax; x += 55f)
                {
                    float jx = x + (float)alea.NextDouble() * 40f, jz = z + (float)alea.NextDouble() * 40f;
                    int i = Mathf.FloorToInt((jx - zone.xMin) / pas), j = Mathf.FloorToInt((jz - zone.yMin) / pas);
                    if (i < 0 || j < 0 || i >= n || j >= n || !sol[j * n + i]) continue;
                    float h = hauteurs[j * n + i];
                    if (h < seuil) continue;
                    dessins.Add((jx, jz, 55f + (float)alea.NextDouble() * 35f, h > neige ? Genre.MontagneNeige : Genre.Montagne, 0));
                }
            yield return null;

            // ───── 4. l'eau, les routes, le béton, la terre, les bâtiments (un rayon vers le bas par pixel) ─────
            var memo = new Dictionary<Collider, byte>();
            var couleurs = new Dictionary<Collider, Color>();
            var dessus = new float[n * n];
            for (int j = 0; j < n; j++)
            {
                for (int i = 0; i < n; i++)
                {
                    int k = j * n + i;
                    if (!sol[k]) continue;
                    var p = X(i, j);
                    if (!Physics.Raycast(new Vector3(p.x, 1200f, p.z), Vector3.down, out var touche, 2400f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    var col = touche.collider;
                    if (col is TerrainCollider) continue;
                    if (!memo.TryGetValue(col, out byte classe))
                    {
                        classe = CarteDessinee.Classer(col);
                        memo[col] = classe;
                        var rendu = col.GetComponent<Renderer>() ?? col.GetComponentInParent<Renderer>() ?? col.GetComponentInChildren<Renderer>();
                        couleurs[col] = rendu ? CarteDessinee.CouleurDe(rendu.sharedMaterial) : new Color(0.6f, 0.45f, 0.35f);
                    }
                    if (classe == 0) continue;
                    float auDessus = touche.point.y - hauteurs[k];
                    if (classe == 5 && auDessus < HauteurBatiment) continue;
                    if (classe != 5 && auDessus > HauteurBatiment) classe = 5;
                    classes[k] = classe;
                    if (classe == 5) { toits[k] = couleurs[col]; dessus[k] = auDessus; }
                }
                if (j % 24 == 23) yield return null;
            }
            // l'eau (et ses vaguelettes), la terre, le béton, les routes (bord plus foncé)
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int k = j * n + i;
                    switch (classes[k])
                    {
                        case 4:
                            px[k] = ((i * 7 + j * 13) % 61 == 0) ? EauClaire : Eau;
                            break;
                        case 3: px[k] = Terre; break;
                        case 2: px[k] = Beton; break;
                        case 1:
                            bool bord = i == 0 || j == 0 || i == n - 1 || j == n - 1 || classes[k - 1] != 1 || classes[k + 1] != 1 || classes[k - n] != 1 || classes[k + n] != 1;
                            px[k] = bord ? BordRoute : Asphalte;
                            break;
                    }
                }
            // les bâtiments : l'ombre au sud-est, le mur de face au sud, le toit (bordé)
            int ombrePx = Mathf.Max(1, Mathf.RoundToInt(1.5f / pas));
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int k = j * n + i;
                    if (classes[k] != 5) continue;
                    int si = i + ombrePx, sj = j - ombrePx;
                    if (si < n && sj >= 0 && classes[sj * n + si] != 5) px[sj * n + si] = px[sj * n + si] * 0.72f;
                }
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int k = j * n + i;
                    if (classes[k] != 5) continue;
                    var toit = Adoucir(toits[k]);
                    int mur = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(dessus[k], 8f) * 0.45f / pas), 1, 8);
                    for (int m = 1; m <= mur; m++)
                    {
                        int jm = j - m;
                        if (jm < 0 || classes[jm * n + i] == 5) break;
                        px[jm * n + i] = toit * 0.68f;
                    }
                }
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int k = j * n + i;
                    if (classes[k] != 5) continue;
                    bool bord = i == 0 || j == 0 || i == n - 1 || j == n - 1 || classes[k - 1] != 5 || classes[k + 1] != 5 || classes[k - n] != 5 || classes[k + n] != 5;
                    var toit = Adoucir(toits[k]);
                    px[k] = bord ? toit * 0.62f : toit;
                }
            yield return null;

            // ───── 5. les dessins (arbres, sapins, cactus, montagnes), du nord au sud ─────
            dessins.Sort((a, b) => b.z.CompareTo(a.z));
            int fait = 0;
            foreach (var (x, z, taille, genre, variante) in dessins)
            {
                int ci = Mathf.FloorToInt((x - zone.xMin) / pas), cj = Mathf.FloorToInt((z - zone.yMin) / pas);
                if (ci < 0 || cj < 0 || ci >= n || cj >= n) continue;
                // pas d'arbre sur une route, l'eau ou un bâtiment
                byte sous = classes[cj * n + ci];
                if (genre != Genre.Montagne && genre != Genre.MontagneNeige && (sous == 1 || sous == 4 || sous == 5)) continue;
                Poser(px, n, Dessin(genre, variante), ci, cj, Mathf.Max(5, Mathf.RoundToInt(taille / pas)));
                if (++fait % 3000 == 0) yield return null;
            }

            // ───── la texture ─────
            if (!Texture || Texture.width != n)
                Texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Carte illustrée", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            Texture.SetPixels(px);
            Texture.Apply(false);
            Prete = true;
            Debug.Log($"Ranch : carte illustrée : {n} px, zone x {zone.xMin:0}…{zone.xMax:0}, z {zone.yMin:0}…{zone.yMax:0} ; {dessins.Count} dessins (arbres, sapins, cactus, montagnes), {memo.Count} objets classés.");
        }

        static Genre GenreArbre(string nomPrefab)
        {
            string n = nomPrefab.ToLowerInvariant();
            if (n.Contains("cactus") || n.Contains("saguaro")) return Genre.Cactus;
            if (n.Contains("sapin") || n.Contains("pine") || n.Contains("fir") || n.Contains("spruce") || n.Contains("conifer")) return Genre.Sapin;
            return Genre.Feuillu;
        }

        static Color Couche(string nom)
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

        // la couleur d'un toit : celle de son matériau, un peu adoucie (ni trop vive ni trop sombre)
        static Color Adoucir(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            return Color.HSVToRGB(h, s * 0.8f, Mathf.Clamp(v, 0.35f, 0.92f));
        }

        static float[] Flouter(float[] src, int n, int rayon)
        {
            var a = (float[])src.Clone();
            var b = new float[n * n];
            for (int passe = 0; passe < 2; passe++)
            {
                for (int j = 0; j < n; j++)
                {
                    float somme = 0f;
                    for (int i = -rayon; i <= rayon; i++) somme += a[j * n + Mathf.Clamp(i, 0, n - 1)];
                    for (int i = 0; i < n; i++)
                    {
                        b[j * n + i] = somme / (2 * rayon + 1);
                        somme += a[j * n + Mathf.Min(n - 1, i + rayon + 1)] - a[j * n + Mathf.Max(0, i - rayon)];
                    }
                }
                for (int i = 0; i < n; i++)
                {
                    float somme = 0f;
                    for (int j = -rayon; j <= rayon; j++) somme += b[Mathf.Clamp(j, 0, n - 1) * n + i];
                    for (int j = 0; j < n; j++)
                    {
                        a[j * n + i] = somme / (2 * rayon + 1);
                        somme += b[Mathf.Min(n - 1, j + rayon + 1) * n + i] - b[Mathf.Max(0, j - rayon) * n + i];
                    }
                }
            }
            return a;
        }

        // ───── les dessins : 64 × 64, le pied en bas au milieu (y vers le haut), faits une fois ─────
        const int D = 64;
        static readonly Dictionary<(Genre, int), Color[]> dessinsFaits = new Dictionary<(Genre, int), Color[]>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() { dessinsFaits.Clear(); Texture = null; Prete = false; }

        static readonly Color[][] VertsFeuillus =
        {
            new[] { new Color(0.20f, 0.50f, 0.24f), new Color(0.30f, 0.60f, 0.30f), new Color(0.15f, 0.40f, 0.19f) },
            new[] { new Color(0.24f, 0.52f, 0.21f), new Color(0.34f, 0.62f, 0.28f), new Color(0.17f, 0.41f, 0.16f) },
            new[] { new Color(0.18f, 0.46f, 0.23f), new Color(0.28f, 0.56f, 0.29f), new Color(0.13f, 0.37f, 0.17f) },
            new[] { new Color(0.27f, 0.56f, 0.24f), new Color(0.38f, 0.66f, 0.32f), new Color(0.19f, 0.45f, 0.18f) },
        };

        static Color[] Dessin(Genre genre, int variante)
        {
            var cle = (genre, genre == Genre.Feuillu ? variante % 4 : 0);
            if (dessinsFaits.TryGetValue(cle, out var deja)) return deja;
            var px = new Color[D * D];
            // chaque couche : (distance au bord, couleur) ; la dernière qui couvre le point gagne ; 2 × 2 échantillons par pixel
            for (int y = 0; y < D; y++)
                for (int x = 0; x < D; x++)
                {
                    Color somme = Color.clear;
                    for (int sy = 0; sy < 2; sy++)
                        for (int sx = 0; sx < 2; sx++)
                        {
                            var p = new Vector2(x + 0.25f + sx * 0.5f, y + 0.25f + sy * 0.5f);
                            somme += Couleur(genre, cle.Item2, p);
                        }
                    px[y * D + x] = somme / 4f;
                }
            dessinsFaits[cle] = px;
            return px;
        }

        // La couleur (prémultipliée par sa couverture) d'un point du dessin.
        static Color Couleur(Genre genre, int variante, Vector2 p)
        {
            Color c = Color.clear;
            void Peindre(float distance, Color couleur) { if (distance <= 0f) c = couleur; }
            switch (genre)
            {
                case Genre.Feuillu:
                {
                    var v = VertsFeuillus[variante];
                    Peindre(IconesBoucher.Ellipse(p, new Vector2(37f, 6f), new Vector2(20f, 5f)), new Color(0.1f, 0.25f, 0.05f, 0.3f));
                    Peindre(IconesBoucher.Boite(p, new Vector2(32f, 14f), new Vector2(2.6f, 9f), 1f), new Color(0.48f, 0.29f, 0.16f));
                    Peindre(IconesBoucher.Cercle(p, new Vector2(32f, 38f), 21f), v[0]);
                    Peindre(IconesBoucher.Cercle(p, new Vector2(27.5f, 42.5f), 14f), v[1]);
                    float branche = Mathf.Min(IconesBoucher.Segment(p, new Vector2(32f, 24f), new Vector2(32f, 44f), 1.1f),
                        Mathf.Min(IconesBoucher.Segment(p, new Vector2(32f, 33f), new Vector2(25f, 40f), 1f), IconesBoucher.Segment(p, new Vector2(32f, 37f), new Vector2(39f, 46f), 1f)));
                    if (IconesBoucher.Cercle(p, new Vector2(32f, 38f), 20f) <= 0f) Peindre(branche, v[2]);
                    break;
                }
                case Genre.Sapin:
                {
                    Peindre(IconesBoucher.Ellipse(p, new Vector2(37f, 6f), new Vector2(17f, 4.5f)), new Color(0.1f, 0.25f, 0.05f, 0.3f));
                    Peindre(IconesBoucher.Boite(p, new Vector2(32f, 10f), new Vector2(2.2f, 5f), 0.5f), new Color(0.42f, 0.25f, 0.14f));
                    for (int e = 0; e < 3; e++)
                    {
                        float bas = 13f + e * 13f, haut = bas + 26f - e * 3f, demi = 19f - e * 4f;
                        var a = new Vector2(32f - demi, bas); var b = new Vector2(32f + demi, bas); var s = new Vector2(32f, haut);
                        Peindre(IconesBoucher.Polygone(p, a, s, b), new Color(0.12f, 0.42f, 0.23f));
                        Peindre(IconesBoucher.Polygone(p, a, s, new Vector2(32f, bas)), new Color(0.18f, 0.54f, 0.29f));
                    }
                    break;
                }
                case Genre.Cactus:
                {
                    Peindre(IconesBoucher.Ellipse(p, new Vector2(36f, 5f), new Vector2(14f, 3.5f)), new Color(0.45f, 0.30f, 0.08f, 0.3f));
                    var vert = new Color(0.25f, 0.54f, 0.28f);
                    Peindre(Mathf.Min(IconesBoucher.Segment(p, new Vector2(21f, 26f), new Vector2(21f, 40f), 3.4f), IconesBoucher.Segment(p, new Vector2(21f, 26f), new Vector2(30f, 26f), 3.4f)), vert);
                    Peindre(Mathf.Min(IconesBoucher.Segment(p, new Vector2(43f, 32f), new Vector2(43f, 47f), 3.4f), IconesBoucher.Segment(p, new Vector2(43f, 32f), new Vector2(34f, 32f), 3.4f)), vert);
                    Peindre(IconesBoucher.Segment(p, new Vector2(32f, 7f), new Vector2(32f, 54f), 4.6f), vert);
                    Peindre(IconesBoucher.Segment(p, new Vector2(30.5f, 9f), new Vector2(30.5f, 52f), 1.2f), new Color(0.40f, 0.68f, 0.38f));
                    break;
                }
                case Genre.Montagne:
                case Genre.MontagneNeige:
                {
                    Peindre(IconesBoucher.Ellipse(p, new Vector2(36f, 4f), new Vector2(30f, 4f)), new Color(0.15f, 0.15f, 0.1f, 0.22f));
                    var g = new Vector2(2f, 4f); var d = new Vector2(62f, 4f); var s = new Vector2(29f, 58f); var m = new Vector2(33f, 4f);
                    Peindre(IconesBoucher.Polygone(p, g, s, m), new Color(0.80f, 0.79f, 0.73f));
                    Peindre(IconesBoucher.Polygone(p, s, d, m), new Color(0.58f, 0.57f, 0.50f));
                    if (genre == Genre.MontagneNeige)
                        Peindre(IconesBoucher.Polygone(p, new Vector2(21f, 42f), s, new Vector2(38f, 41f), new Vector2(33f, 38f), new Vector2(28f, 43f), new Vector2(24f, 38f)), new Color(0.97f, 0.97f, 0.96f));
                    break;
                }
            }
            return new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a);   // prémultipliée
        }

        // Pose un dessin (64 × 64, prémultiplié) : son pied en (ci, cj), « taille » pixels de large ; échantillonné, mélangé par sa couverture.
        static void Poser(Color[] px, int n, Color[] dessin, int ci, int cj, int taille)
        {
            float echelle = (float)D / taille;
            int x0 = ci - taille / 2, y0 = cj - Mathf.RoundToInt(taille * 4f / D);
            for (int y = 0; y < taille; y++)
            {
                int j = y0 + y;
                if (j < 0 || j >= n) continue;
                for (int x = 0; x < taille; x++)
                {
                    int i = x0 + x;
                    if (i < 0 || i >= n) continue;
                    var c = Echantillon(dessin, (x + 0.5f) * echelle, (y + 0.5f) * echelle);
                    if (c.a <= 0.003f) continue;
                    int k = j * n + i;
                    var f = px[k];
                    px[k] = new Color(c.r + f.r * (1f - c.a), c.g + f.g * (1f - c.a), c.b + f.b * (1f - c.a), 1f);
                }
            }
        }

        static Color Echantillon(Color[] d, float u, float v)
        {
            u = Mathf.Clamp(u - 0.5f, 0f, D - 1.001f); v = Mathf.Clamp(v - 0.5f, 0f, D - 1.001f);
            int x = (int)u, y = (int)v;
            float fx = u - x, fy = v - y;
            var a = Color.Lerp(d[y * D + x], d[y * D + x + 1], fx);
            var b = Color.Lerp(d[(y + 1) * D + x], d[(y + 1) * D + x + 1], fx);
            return Color.Lerp(a, b, fy);
        }
    }
}
