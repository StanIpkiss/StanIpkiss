using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Essai du 2026-11-06 : le sud de la carte en vraie vallée, sans toucher à la ville. La zone jouable s'agrandit (au sud
    // et à l'est) : le sol monte du fleuve par une longue pente, jusqu'à un grand ranch sur le haut, presque plat. Une route
    // traverse : elle part de la route du pont, monte, passe devant le ranch et redescend rejoindre les pistes du désert.
    // Règle : pas de mur. La pente de ce qui est ajouté est limitée partout, c'est la route qui suit le sol (jamais l'inverse),
    // et les montagnes du fond partent d'une pente douce. Rien ne bouge sous les routes, les lieux et le lit du fleuve.
    // Les arbres, rochers et bêtes de la scène ouverte suivent le sol. Fenêtre : FenetreReliefSud.
    public static partial class ConstructeurScene
    {
        // Le rectangle touché, en coordonnées du plan, et le pas de la grille des hauteurs ajoutées (m).
        const float SudX0 = 300f, SudX1 = 1200f, SudY0 = 600f, SudY1 = 1380f, PasSud = 4f;
        // La pente la plus forte du relief ajouté (0,30 = 30 %), celle du ranch, et celle du pied des montagnes (de ... à ...).
        const float PenteMaxSud = 0.3f, PenteRanchSud = 0.07f, PenteFondMin = 0.28f, PenteFondMax = 0.5f;
        const float DemiLargeurRouteSud = 3.5f;
        const string BaseReliefSud = "Relief-sud-base2.bin", AncienneBaseSud = "Relief-sud-base.bin", CopieReliefSud = "Relief-avant-sud.asset";
        const string SuffixeCacheSud = " (terrain sud)", NomTraceSud = "Tracé route du sud";

        // La zone agrandie, dans la scène : de x 30 à 460, de z -240 à -760 (plan : x 430 à 860, y 640 à 1160). Elle s'arrête
        // avant x 930, où le fleuve sort de sa gorge.
        static readonly Vector2 CentreZoneSud = new Vector2(245f, -500f), DemiZoneSud = new Vector2(215f, 260f);

        static float HorsZoneSud(float x, float z) =>
            Mathf.Min(HorsZone(x, z), HorsRectangle(x, z, CentreZoneSud.x, CentreZoneSud.y, DemiZoneSud.x, DemiZoneSud.y));

        // Les crêtes larges du sud (plan : x, y, demi-largeur, hauteur en m).
        static readonly (float x, float y, float demiLargeur, float hauteur)[][] CretesSud =
        {
            new[] { (585f, 882f, 100f, 10f), (670f, 888f, 120f, 16f), (748f, 905f, 115f, 14f) },
            new[] { (442f, 925f, 100f, 10f), (462f, 1005f, 110f, 15f), (505f, 1085f, 110f, 13f) },
            new[] { (650f, 1045f, 120f, 12f), (745f, 1065f, 120f, 16f) },
        };

        // Le grand ranch (plan : x, y, largeur, profondeur) : sur le haut, la façade tournée vers la ville, la route devant.
        const float RanchX = 540f, RanchY = 1005f, RanchLargeur = 290f, RanchProfondeur = 140f;
        static readonly string[] AnciensTerrainsSud = { "Terrain H", "Terrain I", "Terrain J", "Terrain K", "Grand ranch" };

        // La route (plan) : de la route du pont, elle file vers l'est en montant, tourne, passe devant le ranch d'est en ouest,
        // redescend et rejoint les pistes du désert (345, 800). Elle n'est pour l'instant qu'un tracé.
        static readonly Vector2[] RouteSudNoeuds =
        {
            new Vector2(498, 771), new Vector2(540, 786), new Vector2(600, 800), new Vector2(680, 845), new Vector2(760, 905),
            new Vector2(815, 965), new Vector2(800, 992), new Vector2(740, 992), new Vector2(640, 990), new Vector2(545, 985),
            new Vector2(480, 950), new Vector2(445, 900), new Vector2(425, 868), new Vector2(382, 852), new Vector2(345, 800),
        };

        // Le petit lac du ranch (plan : centre, demi-axes), côté bas du terrain, à l'intérieur de ses piquets (le ranch va
        // jusqu'à x 830 : la rive ne dépasse pas x 820).
        const float LacX = 765f, LacY = 1062f, LacRayonX = 44f, LacRayonY = 30f, ProfondeurLac = 1.6f;
        const string NomEauRanch = "Eau du ranch";

        // L'axe arrondi de la route (plan), un point tous les 2 m environ.
        static List<Vector2> AxeRouteSud() => AxeVoieSud(RouteSudNoeuds);

        static List<Vector2> AxeVoieSud(Vector2[] RouteSudNoeuds)
        {
            var points = new List<Vector2>();
            int n = RouteSudNoeuds.Length;
            for (int k = 0; k < n - 1; k++)
            {
                Vector2 a = RouteSudNoeuds[Mathf.Max(0, k - 1)], b = RouteSudNoeuds[k], c = RouteSudNoeuds[k + 1], d = RouteSudNoeuds[Mathf.Min(n - 1, k + 2)];
                int morceaux = Mathf.Max(2, Mathf.CeilToInt(Vector2.Distance(b, c) / 2f));
                for (int i = 0; i < morceaux; i++)
                {
                    float t = i / (float)morceaux, t2 = t * t, t3 = t2 * t;
                    points.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3));
                }
            }
            points.Add(RouteSudNoeuds[n - 1]);
            return points;
        }

        // Le sol de départ : les montagnes de la partie gagnée sont retirées (le fond de la vallée), elles reprennent derrière
        // la nouvelle limite. Le lit du fleuve, plus bas, reste.
        static float SolSansMontagnes(float h, float x, float z)
        {
            float part = Lisse((HorsZone(x, z) + 60f) / 60f) * (1f - Lisse(HorsZoneSud(x, z) / 120f));
            return Mathf.Min(h, Mathf.Lerp(h, 0.5f, part));
        }

        static float DistanceSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return Vector2.Distance(p, a + ab * t);
        }

        static float DistanceTraces(Vector2 p, List<(Vector2 a, Vector2 b)> segments)
        {
            float d = float.MaxValue;
            foreach (var (a, b) in segments) d = Mathf.Min(d, DistanceSegment(p, a, b));
            return d;
        }

        // La forme du relief voulu en un point (m, pour un facteur de 1).
        static float FormeSud(Vector2 p, float x, float z, float dFleuve)
        {
            float vallee = 20f * Lisse((dFleuve - 25f) / 300f);
            float ondes = 12f * Lisse((Mathf.PerlinNoise(x * 0.0028f + 12f, z * 0.0028f + 33f) - 0.3f) / 0.4f)
                + 3f * (Mathf.PerlinNoise(x * 0.009f + 5f, z * 0.009f + 61f) - 0.5f);
            float coteaux = 14f * Lisse((p.y - 930f) / 260f);
            float cretes = 0f;
            foreach (var crete in CretesSud)
                for (int k = 0; k < crete.Length - 1; k++)
                {
                    var (ax, ay, la, ha) = crete[k];
                    var (bx, by, lb, hb) = crete[k + 1];
                    Vector2 u = new Vector2(ax, ay), ab = new Vector2(bx, by) - u;
                    float t = Mathf.Clamp01(Vector2.Dot(p - u, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                    float r = Vector2.Distance(p, u + ab * t) / Mathf.Lerp(la, lb, t);
                    if (r < 1f) cretes = Mathf.Max(cretes, Mathf.Lerp(ha, hb, t) * Lisse(1f - r));
                }
            return vallee + ondes + coteaux + cretes;
        }

        // Des passes dans les deux sens : aucune case ne dépasse sa voisine de plus de sa pente (le relief trop raide est
        // raboté en haut, comblé en bas) ; les cases fixes ne bougent pas.
        static void LimiterPenteSud(float[,] d, bool[,] fixe, float[,] pentes, bool combler = true)
        {
            int ny = d.GetLength(0), nx = d.GetLength(1);
            void Balayer(bool abaisser, bool endroit)
            {
                int pasS = endroit ? 1 : -1;
                for (int b = endroit ? 1 : ny - 2; b >= 1 && b < ny - 1; b += pasS)
                    for (int a = endroit ? 1 : nx - 2; a >= 1 && a < nx - 1; a += pasS)
                    {
                        if (fixe[b, a]) continue;
                        float v = d[b, a], droit = pentes[b, a] * PasSud, biais = droit * 1.414f;
                        void Voisin(int bn, int an, float cout) => v = abaisser ? Mathf.Min(v, d[bn, an] + cout) : Mathf.Max(v, d[bn, an] - cout);
                        Voisin(b - pasS, a, droit);
                        Voisin(b, a - pasS, droit);
                        Voisin(b - pasS, a - pasS, biais);
                        Voisin(b - pasS, a + pasS, biais);
                        d[b, a] = v;
                    }
            }
            for (int k = 0; k < 3; k++) { Balayer(true, true); Balayer(true, false); }
            if (!combler) return;
            for (int k = 0; k < 3; k++) { Balayer(false, true); Balayer(false, false); }
        }

        // Arrondit les arêtes laissées par la limite de pente ; les cases fixes ne bougent pas.
        static void AdoucirSud(float[,] d, bool[,] fixe, int passes)
        {
            int ny = d.GetLength(0), nx = d.GetLength(1);
            var suivant = new float[ny, nx];
            for (int k = 0; k < passes; k++)
            {
                for (int b = 0; b < ny; b++)
                    for (int a = 0; a < nx; a++)
                        suivant[b, a] = fixe[b, a] || b == 0 || a == 0 || b == ny - 1 || a == nx - 1
                            ? d[b, a]
                            : (d[b, a] * 2f + d[b - 1, a] + d[b + 1, a] + d[b, a - 1] + d[b, a + 1]) / 6f;
                System.Array.Copy(suivant, d, suivant.Length);
            }
        }

        // Les hauteurs à ajouter (m), le plafond des montagnes (m, hauteur absolue) et les cases où rien n'est ajouté.
        // « sol » : la hauteur de départ (m) en un point du plan.
        static float[,] CalculerAjoutSud(float facteur, System.Func<float, float, float> sol, out float[,] plafond, out bool[,] fixe)
        {
            var voies = new List<(Vector2, Vector2)>();
            void Ajouter(Vector2[] trace)
            {
                for (int k = 0; k < trace.Length - 1; k++)
                {
                    Vector2 a = trace[k], b = trace[k + 1];
                    if (Mathf.Max(a.x, b.x) < SudX0 - 20f || Mathf.Min(a.x, b.x) > SudX1 + 20f) continue;
                    if (Mathf.Max(a.y, b.y) < SudY0 - 20f || Mathf.Min(a.y, b.y) > SudY1 + 20f) continue;
                    voies.Add((a, b));
                }
            }
            foreach (var trace in RoutesCarte) Ajouter(trace);
            foreach (var trace in PistesCarte) Ajouter(trace);
            var fleuve = new List<(Vector2, Vector2)>();
            for (int k = 0; k < FleuveCarte.Length - 1; k++) fleuve.Add((FleuveCarte[k], FleuveCarte[k + 1]));

            int nx = Mathf.CeilToInt((SudX1 - SudX0) / PasSud) + 1, ny = Mathf.CeilToInt((SudY1 - SudY0) / PasSud) + 1;
            var ajout = new float[ny, nx];
            var distanceFleuve = new float[ny, nx];
            var sol0 = new float[ny, nx];
            var pentes = new float[ny, nx];
            fixe = new bool[ny, nx];
            for (int b = 0; b < ny; b++)
                for (int a = 0; a < nx; a++)
                {
                    float px = SudX0 + a * PasSud, py = SudY0 + b * PasSud;
                    Vector2 scene = PlanVersScene(new Vector2(px, py));
                    var p = new Vector2(px, py);
                    float dFleuve = DistanceTraces(p, fleuve);
                    distanceFleuve[b, a] = dFleuve;
                    sol0[b, a] = sol(px, py);

                    // Le ranch : presque plat, et l'on y entre doucement (40 m autour de lui).
                    float dRanch = new Vector2(Mathf.Max(Mathf.Abs(px - (RanchX + RanchLargeur / 2f)) - RanchLargeur / 2f, 0f),
                        Mathf.Max(Mathf.Abs(py - (RanchY + RanchProfondeur / 2f)) - RanchProfondeur / 2f, 0f)).magnitude;
                    pentes[b, a] = Mathf.Lerp(PenteRanchSud, PenteMaxSud, Lisse(dRanch / 40f));

                    bool bord = a == 0 || b == 0 || a == nx - 1 || b == ny - 1 || py <= 612f || dFleuve < 18f;
                    if (!bord)
                    {
                        float dLieu = float.MaxValue;
                        foreach (var lieu in TousLesLieux) dLieu = Mathf.Min(dLieu, lieu.Distance(scene.x, scene.y));
                        bord = dLieu < 4f || DistanceTraces(p, voies) < 8f;
                    }
                    fixe[b, a] = bord;
                    if (bord) continue;
                    // Le bord du rectangle est loin dans les montagnes : la forme s'y efface sans se voir.
                    float effacement = Lisse(Mathf.Min(Mathf.Min(px - SudX0, SudX1 - px), SudY1 - py) / 150f);
                    ajout[b, a] = FormeSud(p, scene.x, scene.y, dFleuve) * effacement * facteur;
                }
            LimiterPenteSud(ajout, fixe, pentes);
            AdoucirSud(ajout, fixe, 40);

            // Le plafond : depuis la zone jouable et la vallée du fleuve, le sol ne monte que par une pente douce (elle varie
            // selon l'endroit). Les sommets, plus loin, restent intacts.
            plafond = new float[ny, nx];
            var cout = new float[ny, nx];
            var sources = new bool[ny, nx];
            for (int b = 0; b < ny; b++)
                for (int a = 0; a < nx; a++)
                {
                    Vector2 scene = PlanVersScene(new Vector2(SudX0 + a * PasSud, SudY0 + b * PasSud));
                    bool source = HorsZoneSud(scene.x, scene.y) <= 0f || distanceFleuve[b, a] <= 30f;
                    sources[b, a] = source;
                    plafond[b, a] = source ? sol0[b, a] + ajout[b, a] : float.MaxValue / 2f;
                    cout[b, a] = PasSud * Mathf.Lerp(PenteFondMin, PenteFondMax, Mathf.PerlinNoise(scene.x * 0.01f + 3f, scene.y * 0.01f + 71f));
                }
            for (int k = 0; k < 3; k++)
                foreach (int sens in new[] { 1, -1 })
                    for (int b = sens > 0 ? 1 : ny - 2; b >= 1 && b < ny - 1; b += sens)
                        for (int a = sens > 0 ? 1 : nx - 2; a >= 1 && a < nx - 1; a += sens)
                        {
                            // La zone jouable et la vallée gardent leur sol : le plafond ne vaut que derrière.
                            if (sources[b, a]) continue;
                            float v = plafond[b, a], c = cout[b, a];
                            v = Mathf.Min(v, plafond[b - sens, a] + c);
                            v = Mathf.Min(v, plafond[b, a - sens] + c);
                            v = Mathf.Min(v, plafond[b - sens, a - sens] + c * 1.414f);
                            v = Mathf.Min(v, plafond[b - sens, a + sens] + c * 1.414f);
                            plafond[b, a] = v;
                        }
            return ajout;
        }

        static float LireGrilleSud(float[,] grille, float px, float py)
        {
            int ny = grille.GetLength(0), nx = grille.GetLength(1);
            float u = Mathf.Clamp((px - SudX0) / PasSud, 0f, nx - 1.001f), v = Mathf.Clamp((py - SudY0) / PasSud, 0f, ny - 1.001f);
            int a = Mathf.FloorToInt(u), b = Mathf.FloorToInt(v);
            float fa = u - a, fb = v - b;
            return Mathf.Lerp(Mathf.Lerp(grille[b, a], grille[b, a + 1], fa), Mathf.Lerp(grille[b + 1, a], grille[b + 1, a + 1], fa), fb);
        }

        // La route suit le sol : son profil est le sol lissé le long de l'axe, et le sol se cale dessus sur quelques mètres.
        // Rend l'axe et la hauteur (m) de chaque point. « hauteurs » : normalisées, modifiées ici.
        static List<(Vector2 p, float h)> PoserRouteSud(float[,] hauteurs, int i0, int j0, float pas, Vector3 origine, float hauteurMax) =>
            PoserVoieSud(hauteurs, AxeRouteSud(), i0, j0, pas, origine, hauteurMax);

        static List<(Vector2 p, float h)> PoserVoieSud(float[,] hauteurs, List<Vector2> axe, int i0, int j0, float pas, Vector3 origine, float hauteurMax, float? hauteurFixe = null)
        {
            int ny = hauteurs.GetLength(0), nx = hauteurs.GetLength(1);
            var profil = new float[axe.Count];
            int I(float px) => Mathf.RoundToInt((px - DemiPlan - origine.x) / pas) - i0;
            int J(float py) => Mathf.RoundToInt((DemiPlan - py - origine.z) / pas) - j0;
            for (int k = 0; k < axe.Count; k++)
                profil[k] = hauteurs[Mathf.Clamp(J(axe[k].y), 0, ny - 1), Mathf.Clamp(I(axe[k].x), 0, nx - 1)] * hauteurMax;
            var lisse = new float[axe.Count];
            const int fenetre = 12;
            for (int passe = 0; passe < 4; passe++)
            {
                for (int k = 0; k < axe.Count; k++)
                {
                    float somme = 0f;
                    int compte = 0;
                    for (int m = Mathf.Max(0, k - fenetre); m <= Mathf.Min(axe.Count - 1, k + fenetre); m++) { somme += profil[m]; compte++; }
                    lisse[k] = somme / compte;
                }
                System.Array.Copy(lisse, profil, profil.Length);
            }

            // Une voie ferrée reste de niveau, quel que soit le sol.
            if (hauteurFixe.HasValue)
                for (int k = 0; k < axe.Count; k++) profil[k] = hauteurFixe.Value - origine.y;

            const float plat = DemiLargeurRouteSud + 1f, raccord = 10f;
            var poids = new float[ny, nx];
            var cible = new float[ny, nx];
            int rayon = Mathf.CeilToInt((plat + raccord) / pas);
            for (int k = 0; k < axe.Count; k++)
            {
                int ci = I(axe[k].x), cj = J(axe[k].y);
                for (int j = Mathf.Max(0, cj - rayon); j <= Mathf.Min(ny - 1, cj + rayon); j++)
                    for (int i = Mathf.Max(0, ci - rayon); i <= Mathf.Min(nx - 1, ci + rayon); i++)
                    {
                        float d = new Vector2((i - ci) * pas, (j - cj) * pas).magnitude;
                        float w = 1f - Lisse((d - plat) / raccord);
                        if (w <= poids[j, i]) continue;
                        poids[j, i] = w;
                        cible[j, i] = profil[k] / hauteurMax;
                    }
            }
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                    if (poids[j, i] > 0f) hauteurs[j, i] = Mathf.Lerp(hauteurs[j, i], cible[j, i], poids[j, i]);

            var courbe = new List<(Vector2, float)>(axe.Count);
            for (int k = 0; k < axe.Count; k++) courbe.Add((axe[k], profil[k] + origine.y));
            return courbe;
        }

        // Creuse le lac dans le sol : un fond arrondi, et des rives qui rejoignent doucement le terrain. Rend le niveau de l'eau (m).
        static float CreuserLacSud(float[,] hauteurs, int i0, int j0, float pas, Vector3 origine, float hauteurMax)
        {
            int ny = hauteurs.GetLength(0), nx = hauteurs.GetLength(1);
            int ci = Mathf.RoundToInt((LacX - DemiPlan - origine.x) / pas) - i0, cj = Mathf.RoundToInt((DemiPlan - LacY - origine.z) / pas) - j0;
            float sol = hauteurs[cj, ci] * hauteurMax, niveau = sol - 0.6f;
            int rx = Mathf.CeilToInt(LacRayonX * 2.3f / pas), ry = Mathf.CeilToInt(LacRayonY * 2.3f / pas);
            for (int j = Mathf.Max(0, cj - ry); j <= Mathf.Min(ny - 1, cj + ry); j++)
                for (int i = Mathf.Max(0, ci - rx); i <= Mathf.Min(nx - 1, ci + rx); i++)
                {
                    float d = DistanceLacSud(origine.x + (i0 + i) * pas, origine.z + (j0 + j) * pas);
                    if (d < 1f) hauteurs[j, i] = (niveau - 0.05f - ProfondeurLac * (1f - d * d)) / hauteurMax;
                    else hauteurs[j, i] = Mathf.Lerp((niveau + 0.25f) / hauteurMax, hauteurs[j, i], Lisse((d - 1f) / 1f));
                }
            return niveau + origine.y;
        }

        // Le contour du lac : 1 sur la rive, un peu irrégulier. x et z dans la scène.
        static float DistanceLacSud(float x, float z)
        {
            float dx = (x + DemiPlan - LacX) / LacRayonX, dy = (DemiPlan - z - LacY) / LacRayonY;
            return Mathf.Sqrt(dx * dx + dy * dy) / (1f + 0.18f * (Mathf.PerlinNoise(x * 0.03f + 8f, z * 0.03f + 2f) - 0.5f));
        }

        // L'eau du lac, avec le matériau du fleuve.
        static void PoserEauSud(float niveauLac, bool poser)
        {
            var lieux = GameObject.Find("Lieux");
            if (!lieux) return;
            var ancien = lieux.transform.Find(NomEauRanch);
            if (ancien) Object.DestroyImmediate(ancien.gameObject);
            if (!poser) return;

            Vector2 milieu = PlanVersScene(new Vector2(LacX, LacY));
            var sommets = new List<Vector3>();
            var triangles = new List<int>();
            int centre = sommets.Count;
            sommets.Add(new Vector3(milieu.x, niveauLac, milieu.y));
            const int cotes = 48;
            for (int k = 0; k < cotes; k++)
            {
                float angle = k * Mathf.PI * 2f / cotes;
                sommets.Add(new Vector3(milieu.x + Mathf.Cos(angle) * LacRayonX * 1.15f, niveauLac, milieu.y + Mathf.Sin(angle) * LacRayonY * 1.15f));
                triangles.AddRange(new[] { centre, centre + 1 + (k + 1) % cotes, centre + 1 + k });
            }
            var maillage = new Mesh { name = NomEauRanch };
            maillage.SetVertices(sommets);
            maillage.SetTriangles(triangles, 0);
            maillage.RecalculateNormals();
            maillage.RecalculateBounds();
            var objet = new GameObject(NomEauRanch);
            objet.transform.SetParent(lieux.transform, true);
            objet.AddComponent<MeshFilter>().sharedMesh = maillage;
            var rendu = objet.AddComponent<MeshRenderer>();
            rendu.sharedMaterial = MateriauEauFleuve();
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static bool DansRectangleSud(Vector3 position)
        {
            float px = position.x + DemiPlan, py = DemiPlan - position.z;
            return px >= SudX0 && px <= SudX1 && py >= SudY0 && py <= SudY1;
        }

        // Ce qui repose sur le sol dans la scène ouverte : le paysage et les bêtes de la faune, dans le rectangle.
        static List<Transform> ObjetsSurLeSolSud()
        {
            var objets = new HashSet<Transform>();
            var paysage = GameObject.Find("Paysage");
            if (paysage) foreach (Transform objet in paysage.transform) objets.Add(objet);
            var faune = GameObject.Find("Faune");
            if (faune)
            {
                foreach (var bete in faune.GetComponentsInChildren<Cervide>(true)) objets.Add(bete.transform);
                foreach (var bete in faune.GetComponentsInChildren<Animal>(true)) objets.Add(bete.transform);
            }
            var dedans = new List<Transform>();
            foreach (var objet in objets)
                if (DansRectangleSud(objet.position)) dedans.Add(objet);
            return dedans;
        }

        // Les arbres et rochers du ranch et de la route sont cachés (pas détruits : « Revenir au sol d'avant » les remet).
        static int DegagerSud(List<(Vector2 p, float h)> courbe)
        {
            var paysage = GameObject.Find("Paysage");
            if (!paysage) return 0;
            int caches = 0;
            foreach (Transform objet in paysage.transform)
            {
                if (objet.name.EndsWith(SuffixeCacheSud))
                {
                    objet.name = objet.name.Substring(0, objet.name.Length - SuffixeCacheSud.Length);
                    objet.gameObject.SetActive(true);
                }
                if (courbe == null) continue;
                float px = objet.position.x + DemiPlan, py = DemiPlan - objet.position.z;
                bool cacher = px > RanchX - 3f && px < RanchX + RanchLargeur + 3f && py > RanchY - 3f && py < RanchY + RanchProfondeur + 3f;
                for (int k = 0; k < courbe.Count && !cacher; k += 2)
                    cacher = Vector2.Distance(courbe[k].p, new Vector2(px, py)) < 6f;
                cacher |= DistanceLacSud(objet.position.x, objet.position.z) < 1.35f;
                if (!cacher) continue;
                objet.name += SuffixeCacheSud;
                objet.gameObject.SetActive(false);
                caches++;
            }
            return caches;
        }

        // Retire les anciens piquets et pancartes, puis marque le grand ranch.
        static void MarquerRanchSud(Terrain terrain, bool poser)
        {
            var lieux = GameObject.Find("Lieux");
            if (!lieux) { Debug.LogWarning("Ranch : pas de groupe « Lieux » dans la scène ouverte, ranch du sud non marqué."); return; }
            foreach (string nom in AnciensTerrainsSud)
                foreach (string ancien in new[] { "Piquets " + nom, "À vendre " + nom })
                {
                    var objet = lieux.transform.Find(ancien);
                    if (objet) Object.DestroyImmediate(objet.gameObject);
                }
            if (!poser) return;
            Physics.SyncTransforms();
            float yTerrain = terrain.transform.position.y;
            float Sol(Vector3 p) => terrain.SampleHeight(p) + yTerrain;
            var ranch = new LieuCarte("Grand ranch", RanchX, RanchY, RanchLargeur, RanchProfondeur);
            ranch = new LieuCarte("Grand ranch", RanchX, RanchY, RanchLargeur, RanchProfondeur, Sol(ranch.Centre));
            Piquets(lieux.transform, ranch, MateriauExistant("PiquetBlanc", new Color(0.95f, 0.95f, 0.93f)));
            // La pancarte, côté route, au milieu de la façade.
            Vector3 position = Plan(RanchX + RanchLargeur / 2f, RanchY + 1.5f);
            position.y = Sol(position);
            var panneau = ConstruirePanneauTexte(CreerMateriaux(), "AVendre", position, Vector3.forward, "À VENDRE");
            panneau.name = "À vendre Grand ranch";
            panneau.transform.SetParent(lieux.transform, true);
        }

        // Les murs invisibles, sur la zone agrandie ou d'origine (mêmes murs que ConstruireLimitesCarte).
        static void PoserLimitesSud(bool agrandie)
        {
            var groupe = GameObject.Find("Limites");
            if (!groupe) return;
            var limites = groupe.transform;
            for (int k = limites.childCount - 1; k >= 0; k--) Object.DestroyImmediate(limites.GetChild(k).gameObject);
            const float bord = DemiZoneJouable + 18f, hauteur = 140f;
            float ouestCoin = CentreCoinSudEst.x - DemiCoinSudEst.x - 18f, sudCoin = CentreCoinSudEst.y - DemiCoinSudEst.y - 18f;
            float sudBande = CentreCoinSudOuest.y - DemiCoinSudOuest.y - 18f;
            void Mur(float x0, float z0, float x1, float z1) =>
                MurInvisible(limites, new Vector3((x0 + x1) / 2f, 40f, (z0 + z1) / 2f), new Vector3(Mathf.Max(1f, x1 - x0), hauteur, Mathf.Max(1f, z1 - z0)));
            Mur(-bord, bord, bord, bord);
            Mur(-bord, sudBande, -bord, bord);
            Mur(-bord, sudBande, ouestCoin, sudBande);
            if (!agrandie)
            {
                Mur(bord, sudCoin, bord, bord);
                Mur(ouestCoin, sudCoin, ouestCoin, sudBande);
                Mur(ouestCoin, sudCoin, bord, sudCoin);
                return;
            }
            float est = CentreZoneSud.x + DemiZoneSud.x + 18f, nord = CentreZoneSud.y + DemiZoneSud.y + 18f, sud = CentreZoneSud.y - DemiZoneSud.y - 18f;
            Mur(bord, nord, bord, bord);
            Mur(bord, nord, est, nord);
            Mur(est, sud, est, nord);
            Mur(ouestCoin, sud, est, sud);
            Mur(ouestCoin, sud, ouestCoin, sudBande);
        }

        // Le tracé de la route : une bande colorée posée sur le sol, sans collider, à remplacer par une vraie route ensuite.
        static void TracerRouteSud(Terrain terrain, List<(Vector2 p, float h)> courbe)
        {
            var lieux = GameObject.Find("Lieux");
            if (!lieux) return;
            var ancien = lieux.transform.Find(NomTraceSud);
            if (ancien) Object.DestroyImmediate(ancien.gameObject);
            if (courbe == null) return;

            float yTerrain = terrain.transform.position.y;
            var sommets = new List<Vector3>();
            var triangles = new List<int>();
            for (int k = 0; k < courbe.Count; k++)
            {
                Vector2 avant = PlanVersScene(courbe[Mathf.Min(k + 1, courbe.Count - 1)].p) - PlanVersScene(courbe[Mathf.Max(k - 1, 0)].p);
                Vector2 cote = new Vector2(-avant.y, avant.x).normalized, centre = PlanVersScene(courbe[k].p);
                foreach (float signe in new[] { 1f, -1f })
                {
                    Vector2 point = centre + cote * (signe * DemiLargeurRouteSud);
                    var p = new Vector3(point.x, 0f, point.y);
                    p.y = terrain.SampleHeight(p) + yTerrain + 0.15f;
                    sommets.Add(p);
                }
                if (k == 0) continue;
                int i = sommets.Count - 4;
                triangles.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
            }
            var maillage = new Mesh { name = NomTraceSud };
            maillage.SetVertices(sommets);
            maillage.SetTriangles(triangles, 0);
            maillage.RecalculateNormals();
            maillage.RecalculateBounds();
            var objet = new GameObject(NomTraceSud);
            objet.transform.SetParent(lieux.transform, true);
            objet.AddComponent<MeshFilter>().sharedMesh = maillage;
            var rendu = objet.AddComponent<MeshRenderer>();
            rendu.sharedMaterial = MateriauExistant("TraceRoute", new Color(0.9f, 0.62f, 0.22f));
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static string CheminSauvegardeSud(string fichier) => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Sauvegardes", fichier);

        // La première fois : une copie du fichier du relief et les hauteurs d'origine du rectangle. Elles restent : chaque essai
        // repart d'elles, on peut donc rejouer autant qu'on veut. Le premier essai couvrait un rectangle plus petit : sa
        // sauvegarde remet l'origine sous cette partie.
        static float[,] BaseDuSud(TerrainData donnees, int i0, int j0, int largeur, int hauteur)
        {
            string chemin = CheminSauvegardeSud(BaseReliefSud);
            Directory.CreateDirectory(Path.GetDirectoryName(chemin));
            float[,] valeurs;
            if (File.Exists(chemin))
            {
                valeurs = new float[hauteur, largeur];
                using var lecteur = new BinaryReader(File.OpenRead(chemin));
                if (lecteur.ReadInt32() != i0 || lecteur.ReadInt32() != j0 || lecteur.ReadInt32() != largeur || lecteur.ReadInt32() != hauteur)
                    throw new IOException("La sauvegarde du relief du sud n'a pas la taille attendue : " + chemin);
                for (int j = 0; j < hauteur; j++)
                    for (int i = 0; i < largeur; i++)
                        valeurs[j, i] = lecteur.ReadSingle();
                return valeurs;
            }

            string copie = CheminSauvegardeSud(CopieReliefSud);
            if (!File.Exists(copie)) File.Copy(Path.Combine(Path.GetDirectoryName(Application.dataPath), AssetDatabase.GetAssetPath(donnees)), copie);
            valeurs = donnees.GetHeights(i0, j0, largeur, hauteur);
            string ancienne = CheminSauvegardeSud(AncienneBaseSud);
            if (File.Exists(ancienne))
            {
                using var lecteur = new BinaryReader(File.OpenRead(ancienne));
                int ai = lecteur.ReadInt32(), aj = lecteur.ReadInt32(), al = lecteur.ReadInt32(), ah = lecteur.ReadInt32();
                for (int j = 0; j < ah; j++)
                    for (int i = 0; i < al; i++)
                    {
                        float v = lecteur.ReadSingle();
                        int y = aj + j - j0, x = ai + i - i0;
                        if (y >= 0 && y < hauteur && x >= 0 && x < largeur) valeurs[y, x] = v;
                    }
            }
            using var ecrivain = new BinaryWriter(File.Create(chemin));
            ecrivain.Write(i0);
            ecrivain.Write(j0);
            ecrivain.Write(largeur);
            ecrivain.Write(hauteur);
            for (int j = 0; j < hauteur; j++)
                for (int i = 0; i < largeur; i++)
                    ecrivain.Write(valeurs[j, i]);
            return valeurs;
        }

        // Pose le sud avec ce facteur de hauteur (0 : le sol et les limites d'origine, sans ranch ni route). Rend le bilan chiffré.
        internal static string AppliquerReliefSud(float facteur)
        {
            var objet = GameObject.Find("Relief");
            var terrain = objet ? objet.GetComponent<Terrain>() : null;
            if (!terrain) return "Pas de terrain « Relief » dans la scène ouverte : ouvre CartePrincipale.";
            // Le désert repart du sol du sud : ils se recouvrent, on ne refait pas le sud sous un désert posé.
            if (File.Exists(CheminSauvegardeSud(BaseReliefDesert))) return "Le désert est posé : clique d'abord sur « Retirer le désert ».";

            var donnees = terrain.terrainData;
            int n = donnees.heightmapResolution;
            float pas = donnees.size.x / (n - 1), hauteurMax = donnees.size.y;
            Vector3 origine = terrain.transform.position;
            int i0 = Mathf.Clamp(Mathf.FloorToInt((SudX0 - DemiPlan - origine.x) / pas), 0, n - 1);
            int i1 = Mathf.Clamp(Mathf.CeilToInt((SudX1 - DemiPlan - origine.x) / pas), 0, n - 1);
            int j0 = Mathf.Clamp(Mathf.FloorToInt((DemiPlan - SudY1 - origine.z) / pas), 0, n - 1);
            int j1 = Mathf.Clamp(Mathf.CeilToInt((DemiPlan - SudY0 - origine.z) / pas), 0, n - 1);
            int largeur = i1 - i0 + 1, hauteur = j1 - j0 + 1;

            var base_ = BaseDuSud(donnees, i0, j0, largeur, hauteur);
            float SolDeDepart(float px, float py)
            {
                int i = Mathf.Clamp(Mathf.RoundToInt((px - DemiPlan - origine.x) / pas) - i0, 0, largeur - 1);
                int j = Mathf.Clamp(Mathf.RoundToInt((DemiPlan - py - origine.z) / pas) - j0, 0, hauteur - 1);
                return SolSansMontagnes(base_[j, i] * hauteurMax + origine.y, px - DemiPlan, DemiPlan - py);
            }

            float[,] nouvelles;
            bool[,] fixe = null;
            List<(Vector2 p, float h)> courbe = null;
            float niveauLac = 0f;
            if (facteur <= 0f) nouvelles = base_;
            else
            {
                var ajout = CalculerAjoutSud(facteur, SolDeDepart, out var plafond, out fixe);
                nouvelles = new float[hauteur, largeur];
                for (int j = 0; j < hauteur; j++)
                    for (int i = 0; i < largeur; i++)
                    {
                        float x = origine.x + (i0 + i) * pas, z = origine.z + (j0 + j) * pas;
                        float px = x + DemiPlan, py = DemiPlan - z;
                        float dOrigine = base_[j, i] * hauteurMax + origine.y;
                        float h = Mathf.Min(SolSansMontagnes(dOrigine, x, z) + LireGrilleSud(ajout, px, py), LireGrilleSud(plafond, px, py));
                        // Tout au bord du rectangle, le sol rejoint celui d'origine.
                        float bord = Lisse(Mathf.Min(Mathf.Min(Mathf.Min(px - SudX0, SudX1 - px), SudY1 - py), py - SudY0) / 100f);
                        nouvelles[j, i] = Mathf.Clamp01((Mathf.Lerp(dOrigine, h, bord) - origine.y) / hauteurMax);
                    }
                niveauLac = CreuserLacSud(nouvelles, i0, j0, pas, origine, hauteurMax);
                courbe = PoserRouteSud(nouvelles, i0, j0, pas, origine, hauteurMax);
            }

            // Les objets gardent leur écart au sol.
            var objets = ObjetsSurLeSolSud();
            var ancienSol = new float[objets.Count];
            for (int k = 0; k < objets.Count; k++) ancienSol[k] = terrain.SampleHeight(objets[k].position);
            donnees.SetHeights(i0, j0, nouvelles);
            terrain.Flush();
            for (int k = 0; k < objets.Count; k++)
            {
                Vector3 position = objets[k].position;
                position.y += terrain.SampleHeight(position) - ancienSol[k];
                objets[k].position = position;
            }
            int caches = DegagerSud(courbe);
            PoserEauSud(niveauLac, courbe != null);
            MarquerRanchSud(terrain, courbe != null);
            TracerRouteSud(terrain, courbe);
            PoserLimitesSud(courbe != null);
            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);

            string bilan = BilanReliefSud(nouvelles, fixe, i0, j0, pas, origine, hauteurMax, facteur, objets.Count, caches, courbe, terrain);
            Debug.Log("Ranch : " + bilan);
            return bilan;
        }

        // Les pentes (en %) dans la zone jouable (hors routes, lieux et fleuve) et au fond (les 150 m derrière la limite), la
        // hauteur du ranch et la pente de la route.
        static string BilanReliefSud(float[,] hauteurs, bool[,] fixe, int i0, int j0, float pas, Vector3 origine, float hauteurMax, float facteur, int objets, int caches,
            List<(Vector2 p, float h)> courbe, Terrain terrain)
        {
            if (fixe == null) return $"Relief du sud : sol et limites d'origine remis, {objets} objets recalés.";
            int ny = hauteurs.GetLength(0), nx = hauteurs.GetLength(1), saut = Mathf.Max(1, Mathf.RoundToInt(PasSud / pas));
            var pentes = new List<float>();
            var fond = new List<float>();
            float sommet = float.MinValue;
            for (int j = 0; j < ny - saut; j += saut)
                for (int i = 0; i < nx - saut; i += saut)
                {
                    float x = origine.x + (i0 + i) * pas, z = origine.z + (j0 + j) * pas, hors = HorsZoneSud(x, z);
                    if (hors > 150f) continue;
                    float h = hauteurs[j, i] * hauteurMax;
                    float dx = (hauteurs[j, i + saut] * hauteurMax - h) / (saut * pas), dz = (hauteurs[j + saut, i] * hauteurMax - h) / (saut * pas);
                    float pente = 100f * Mathf.Sqrt(dx * dx + dz * dz);
                    if (hors > 0f) { fond.Add(pente); continue; }
                    int a = Mathf.Clamp(Mathf.RoundToInt((x + DemiPlan - SudX0) / PasSud), 0, fixe.GetLength(1) - 1);
                    int b = Mathf.Clamp(Mathf.RoundToInt((DemiPlan - z - SudY0) / PasSud), 0, fixe.GetLength(0) - 1);
                    if (fixe[b, a]) continue;
                    pentes.Add(pente);
                    sommet = Mathf.Max(sommet, h + origine.y);
                }
            pentes.Sort();
            fond.Sort();
            float Rang(List<float> liste, float q) => liste.Count == 0 ? 0f : liste[Mathf.Min(liste.Count - 1, Mathf.RoundToInt(q * (liste.Count - 1)))];

            float longueur = 0f, penteRoute = 0f;
            for (int k = 1; k < courbe.Count; k++) longueur += Vector2.Distance(courbe[k - 1].p, courbe[k].p);
            const int pasRoute = 10;
            for (int k = pasRoute; k < courbe.Count; k++)
            {
                float d = Vector2.Distance(courbe[k - pasRoute].p, courbe[k].p);
                if (d > 1f) penteRoute = Mathf.Max(penteRoute, 100f * Mathf.Abs(courbe[k].h - courbe[k - pasRoute].h) / d);
            }
            Vector3 devant = Plan(RanchX + RanchLargeur / 2f, RanchY), fond2 = Plan(RanchX + RanchLargeur / 2f, RanchY + RanchProfondeur);
            float yT = terrain.transform.position.y;
            return $"Relief du sud : facteur {facteur:0.00}, pente médiane {Rang(pentes, 0.5f):0} %, 95 % sous {Rang(pentes, 0.95f):0} %, maximum {Rang(pentes, 1f):0} %, "
                + $"point le plus haut {sommet:0} m ; fond : médiane {Rang(fond, 0.5f):0} %, 95 % sous {Rang(fond, 0.95f):0} % ; "
                + $"ranch de {terrain.SampleHeight(devant) + yT:0} à {terrain.SampleHeight(fond2) + yT:0} m ; route {longueur:0} m, pente maximum {penteRoute:0} % ; "
                + $"{objets} objets recalés, {caches} cachés.";
        }
    }
}
