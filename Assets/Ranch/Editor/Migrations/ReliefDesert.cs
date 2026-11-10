using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Essai du 2026-11-06 : le désert agrandi (au sud et à l'ouest). Des mesas de roche (strates, bords découpés, fissures,
    // éboulis au pied), des pitons isolés, un réseau de pistes en terre toutes reliées (à l'asphalte du désert, à la route du
    // ranch), et un hameau habité au bout de l'asphalte : maisons, supérette, station-service. Le sud (ReliefSud) doit être
    // posé avant : le désert repart du sol qu'il trouve. Pose aussi le sol (sable, roche rouge, terre des pistes) et le
    // décor des parties gagnées. « Retirer le désert » remet tout. Fenêtre : FenetreReliefSud.
    public static partial class ConstructeurScene
    {
        const float DesertX0 = -420f, DesertX1 = 480f, DesertY0 = 470f, DesertY1 = 1380f;
        const float PenteFondDesertMin = 0.3f, PenteFondDesertMax = 0.55f;
        const string BaseReliefDesert = "Relief-desert-base.bin", BaseSolDesert = "Relief-desert-sol.bin", BaseSolEstDesert = "Relief-desert-sol-est.bin", BaseHerbeDesert = "Relief-desert-herbe.bin";
        const string SuffixeCacheDesert = " (désert)", NomDecorDesert = "Désert agrandi";

        // La zone du désert dans la scène : de x -620 à 70, de z -120 à -760 (plan : x -220 à 470, y 520 à 1160).
        static readonly Vector2 CentreZoneDesert = new Vector2(-275f, -440f), DemiZoneDesert = new Vector2(345f, 320f);

        static float HorsZoneDesert(float x, float z) =>
            Mathf.Min(HorsZoneSud(x, z), HorsRectangle(x, z, CentreZoneDesert.x, CentreZoneDesert.y, DemiZoneDesert.x, DemiZoneDesert.y));

        // Les mesas et, à la fin, les pitons isolés (plan : centre, demi-axes, hauteur en m).
        static readonly (float x, float y, float rx, float ry, float hauteur)[] GrandesMesas =
        {
            (230f, 960f, 95f, 60f, 48f), (30f, 950f, 80f, 55f, 40f), (-70f, 880f, 70f, 90f, 55f), (-60f, 1090f, 110f, 60f, 60f),
            (150f, 1090f, 90f, 50f, 42f), (320f, 1100f, 70f, 45f, 36f), (-150f, 640f, 70f, 60f, 50f), (-40f, 610f, 60f, 45f, 34f),
            (85f, 815f, 22f, 18f, 30f), (170f, 860f, 26f, 18f, 26f), (250f, 860f, 18f, 16f, 28f), (-120f, 980f, 20f, 18f, 34f),
            (-200f, 800f, 24f, 20f, 30f), (-20f, 760f, 22f, 20f, 28f), (250f, 1120f, 18f, 16f, 30f), (400f, 1100f, 20f, 16f, 26f),
            (-170f, 1090f, 26f, 22f, 38f),
        };

        // Les strates d'une mesa : la hauteur de chaque banc de roche (part de la mesa) et son retrait depuis le bord (m).
        static readonly (float niveau, float retrait)[] StratesMesa = { (0.3f, 0f), (0.55f, 9f), (0.78f, 20f), (1f, 34f) };

        // Les nouvelles pistes (plan), reliées au reste : la grande boucle autour des mesas, sa suite jusqu'à la route du ranch,
        // une branche vers l'ouest, et le raccord de la rue du hameau au bout de l'asphalte.
        static readonly Vector2[][] PistesDesert =
        {
            new[]
            {
                new Vector2(110, 900), new Vector2(140, 985), new Vector2(40, 1040), new Vector2(-90, 1010), new Vector2(-160, 900),
                new Vector2(-155, 800), new Vector2(-150, 760), new Vector2(-60, 700), new Vector2(55, 690),
            },
            new[] { new Vector2(140, 985), new Vector2(250, 1040), new Vector2(360, 1000), new Vector2(410, 950), new Vector2(480, 950) },
            new[] { new Vector2(32, 770), new Vector2(-60, 800), new Vector2(-155, 800) },
            // (Lot 2b du 2026-11-08 : le raccord du bout de l'asphalte à la rue du hameau est retiré : trois jonctions en 30 m ; le bout de l'asphalte
            // dessert le terrain F. Ajouté : le raccord jusqu'à l'entrée du terrain B, à 32 m de toute voie. Celui du grand ranch, hors de la grille
            // du désert (plan x -220 à 470), ira avec la route du sud.)
            new[] { new Vector2(286, 791), new Vector2(292, 770), new Vector2(292, 756) },
        };

        // Le hameau (plan : x, y, largeur, profondeur) et ses bâtiments, le long de la piste du bout de l'asphalte. Un seul
        // niveau de sol, la porte vers la rue.
        const float HameauX = 45f, HameauY = 640f, HameauLargeur = 165f, HameauProfondeur = 100f, HauteurHameau = 0.6f;
        const string NomHameau = "Hameau du désert";
        static readonly (string modele, float x, float y)[] BatimentsHameau =
        {
            ("BatimentGeneralStore", 108f, 712f), ("StationEssence", 167f, 652f), ("MaisonBlanche", 62f, 716f), ("MaisonJaune", 84f, 720f),
            ("MaisonBleue", 138f, 712f), ("MaisonVerte", 162f, 704f), ("MaisonGrise", 176f, 690f), ("MaisonHabitant", 82f, 662f), ("MaisonBlanche", 108f, 664f),
        };

        static float BruitMesa(float x, float z, float f, float d) =>
            0.57f * Mathf.PerlinNoise(x * f + d, z * f + d * 1.7f) + 0.29f * Mathf.PerlinNoise(x * f * 2f + d * 3f, z * f * 2f + d) + 0.14f * Mathf.PerlinNoise(x * f * 4f + d, z * f * 4f + d * 2.3f);

        // Les mesas : des bancs de roche empilés, chacun en retrait du précédent, au bord découpé par son propre bruit, coupés
        // par des fissures, avec un talus d'éboulis au pied. Elles s'arrêtent à « marge » m de tout ce qu'il faut garder.
        static float HauteurGrandesMesas(float px, float py, float x, float z, float marge)
        {
            float h = 0f;
            // Les fissures : là où le bruit passe par le milieu, un couloir entre dans la roche.
            float fissure = Mathf.Abs(2f * Mathf.PerlinNoise(x * 0.017f + 9f, z * 0.017f + 41f) - 1f);
            float couloir = 1f - Lisse(fissure / 0.09f);
            for (int m = 0; m < GrandesMesas.Length; m++)
            {
                var (cx, cy, rx, ry, hauteur) = GrandesMesas[m];
                float dx = (px - cx) / rx, dy = (py - cy) / ry, r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > 1.7f) continue;
                float rayon = Mathf.Min(rx, ry);
                float decoupe = (BruitMesa(x, z, 0.012f, 7f + m) - 0.5f) * 2.4f, fin = BruitMesa(x, z, 0.09f, 31f + m) - 0.5f;
                float d = (1f - r) * rayon + decoupe * 0.5f * rayon + fin * 5f - couloir * 16f;
                d = Mathf.Min(d, marge - 14f);
                float v = 0.16f * hauteur * Lisse((d + 26f) / 26f);
                for (int t = 0; t < StratesMesa.Length; t++)
                {
                    var (niveau, retrait) = StratesMesa[t];
                    // Sur un piton, les retraits sont à sa taille.
                    float recul = retrait * Mathf.Min(1f, rayon / 60f);
                    float jeu = 10f * (Mathf.PerlinNoise(x * 0.05f + t * 13f + m, z * 0.05f + t * 5f) - 0.5f);
                    v = Mathf.Max(v, hauteur * niveau * Lisse((d - recul - jeu) / 2.5f));
                }
                h = Mathf.Max(h, v);
            }
            return h;
        }

        // Ce que les anciennes petites mesas de la carte ajoutaient au sol (MesasCarte, même formule) : elles sont retirées.
        static float AnciennesMesas(float x, float z)
        {
            float h = 0f;
            foreach (var (mx, my, rx, ry, hauteur) in MesasCarte)
            {
                Vector2 c = PlanVersScene(new Vector2(mx, my));
                float dx = (x - c.x) / rx, dz = (z - c.y) / ry, t = dx * dx + dz * dz;
                if (t >= 1f) continue;
                float flanc = 0.25f * (0.8f + 0.4f * Mathf.PerlinNoise(x * 0.08f + 3f, z * 0.08f + 7f));
                h += hauteur * Lisse((1f - Mathf.Sqrt(t)) / flanc);
            }
            return h;
        }

        // Le sol de départ du désert : les montagnes et les vieux gradins de la partie gagnée sont retirés. Vers l'est (le
        // côté du ranch), ils restent : les collines descendent peu à peu vers le désert.
        static float SolDesert(float h, float x, float z)
        {
            float px = x + DemiPlan;
            h = Mathf.Max(h - AnciennesMesas(x, z), Mathf.Min(h, 0.5f));
            float part = Lisse((HorsZoneSud(x, z) + 60f) / 60f) * (1f - Lisse(HorsZoneDesert(x, z) / 120f)) * Lisse((420f - px) / 160f);
            return Mathf.Min(h, Mathf.Lerp(h, 0.5f, part));
        }

        // Ce qui s'ajoute (grille de PasSud m), le plafond des montagnes, la marge des mesas et leur part libre.
        static float[,] CalculerDesert(System.Func<float, float, float> sol, out float[,] plafond, out float[,] marges, out float[,] libres)
        {
            var voies = new List<(Vector2, Vector2)>();
            void Ajouter(Vector2[] trace)
            {
                for (int k = 0; k < trace.Length - 1; k++) voies.Add((trace[k], trace[k + 1]));
            }
            foreach (var trace in RoutesCarte) Ajouter(trace);
            foreach (var trace in PistesCarte) Ajouter(trace);
            Ajouter(RouteSudNoeuds);
            var nouvelles = new List<(Vector2, Vector2)>();
            foreach (var trace in PistesDesert)
                for (int k = 0; k < trace.Length - 1; k++) nouvelles.Add((trace[k], trace[k + 1]));
            var hameau = new LieuCarte(NomHameau, HameauX, HameauY, HameauLargeur, HameauProfondeur);
            var fleuve = new List<(Vector2, Vector2)>();
            for (int k = 0; k < FleuveCarte.Length - 1; k++) fleuve.Add((FleuveCarte[k], FleuveCarte[k + 1]));

            int nx = Mathf.CeilToInt((DesertX1 - DesertX0) / PasSud) + 1, ny = Mathf.CeilToInt((DesertY1 - DesertY0) / PasSud) + 1;
            var ajout = new float[ny, nx];
            plafond = new float[ny, nx];
            marges = new float[ny, nx];
            libres = new float[ny, nx];
            var sources = new bool[ny, nx];
            var cout = new float[ny, nx];
            for (int b = 0; b < ny; b++)
                for (int a = 0; a < nx; a++)
                {
                    float px = DesertX0 + a * PasSud, py = DesertY0 + b * PasSud;
                    Vector2 scene = PlanVersScene(new Vector2(px, py));
                    var p = new Vector2(px, py);
                    float dFleuve = DistanceTraces(p, fleuve), dVoie = DistanceTraces(p, voies);
                    float dLieu = float.MaxValue;
                    foreach (var lieu in TousLesLieux) dLieu = Mathf.Min(dLieu, lieu.Distance(scene.x, scene.y));
                    dLieu = Mathf.Min(dLieu, hameau.Distance(scene.x, scene.y));
                    marges[b, a] = Mathf.Min(Mathf.Min(Mathf.Min(dVoie, DistanceTraces(p, nouvelles)), dLieu), dFleuve - 12f);
                    float libre = Lisse((dFleuve - 18f) / 60f) * Lisse((dVoie - 8f) / 40f) * Lisse((dLieu - 4f) / 50f)
                        * Lisse((DesertX1 - 30f - px) / 80f) * Lisse((px - DesertX0) / 120f) * Lisse((DesertY1 - py) / 120f) * Lisse((py - DesertY0) / 80f);
                    float ondes = 6f * Mathf.PerlinNoise(scene.x * 0.006f + 2f, scene.y * 0.006f + 15f) + 3f * (Mathf.PerlinNoise(scene.x * 0.02f + 44f, scene.y * 0.02f + 6f) - 0.5f);
                    float montee = 16f * Lisse((py - 860f) / 260f) + 10f * Lisse((40f - px) / 240f);
                    ajout[b, a] = (ondes + montee) * libre;
                    libres[b, a] = Lisse((DesertX1 - 30f - px) / 80f) * Lisse((px - DesertX0) / 120f) * Lisse((DesertY1 - py) / 120f) * Lisse((py - DesertY0) / 80f);

                    bool source = HorsZoneDesert(scene.x, scene.y) <= 0f || dFleuve <= 30f;
                    sources[b, a] = source;
                    plafond[b, a] = source ? sol(px, py) + ajout[b, a] : float.MaxValue / 2f;
                    cout[b, a] = PasSud * Mathf.Lerp(PenteFondDesertMin, PenteFondDesertMax, Mathf.PerlinNoise(scene.x * 0.01f + 19f, scene.y * 0.01f + 33f));
                }
            for (int k = 0; k < 3; k++)
                foreach (int sens in new[] { 1, -1 })
                    for (int b = sens > 0 ? 1 : ny - 2; b >= 1 && b < ny - 1; b += sens)
                        for (int a = sens > 0 ? 1 : nx - 2; a >= 1 && a < nx - 1; a += sens)
                        {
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

        static float LireGrilleDesert(float[,] grille, float px, float py)
        {
            int ny = grille.GetLength(0), nx = grille.GetLength(1);
            float u = Mathf.Clamp((px - DesertX0) / PasSud, 0f, nx - 1.001f), v = Mathf.Clamp((py - DesertY0) / PasSud, 0f, ny - 1.001f);
            int a = Mathf.FloorToInt(u), b = Mathf.FloorToInt(v);
            float fa = u - a, fb = v - b;
            return Mathf.Lerp(Mathf.Lerp(grille[b, a], grille[b, a + 1], fa), Mathf.Lerp(grille[b + 1, a], grille[b + 1, a + 1], fa), fb);
        }

        static bool DansRectangleDesert(Vector3 p)
        {
            float px = p.x + DemiPlan, py = DemiPlan - p.z;
            return px >= DesertX0 && px <= DesertX1 && py >= DesertY0 && py <= DesertY1;
        }

        // Le sol peint : sable, roche rouge dans les pentes, éboulis sur les pistes, là où c'est le désert.
        static void PeindreDesert(TerrainData donnees, float[,,] sol0, int ax0, int ay0, float[,] hauteurs, int i0, int j0, float pas, Vector3 origine, float hauteurMax)
        {
            int largeur = sol0.GetLength(1), hauteur = sol0.GetLength(0), couches = sol0.GetLength(2);
            var noms = donnees.terrainLayers;
            int sable = -1, roche = -1;
            for (int l = 0; l < noms.Length; l++)
            {
                if (!noms[l]) continue;
                if (noms[l].name.Contains("RocheRouge")) roche = l;
                else if (noms[l].name.Contains("Sable")) sable = l;
            }
            if (sable < 0 || roche < 0) { Debug.LogWarning("Ranch : couches Sable ou RocheRouge introuvables, sol du désert non peint."); return; }

            float pasA = donnees.size.x / donnees.alphamapResolution;
            int ny = hauteurs.GetLength(0), nx = hauteurs.GetLength(1);
            var cartes = new float[hauteur, largeur, couches];
            for (int j = 0; j < hauteur; j++)
                for (int i = 0; i < largeur; i++)
                {
                    float x = origine.x + (ax0 + i + 0.5f) * pasA, z = origine.z + (ay0 + j + 0.5f) * pasA;
                    float part = PartDesert(x, z) * (1f - Lisse((HorsZoneDesert(x, z) - 60f) / 120f));
                    int hi = Mathf.Clamp(Mathf.RoundToInt((x - origine.x) / pas) - i0, 1, nx - 2), hj = Mathf.Clamp(Mathf.RoundToInt((z - origine.z) / pas) - j0, 1, ny - 2);
                    float dx = (hauteurs[hj, hi + 1] - hauteurs[hj, hi - 1]) * hauteurMax / (2f * pas), dz = (hauteurs[hj + 1, hi] - hauteurs[hj - 1, hi]) * hauteurMax / (2f * pas);
                    float rocheNue = Lisse((Mathf.Sqrt(dx * dx + dz * dz) - 0.45f) / 0.3f);
                    for (int l = 0; l < couches; l++)
                    {
                        float voulu = l == sable ? 1f - rocheNue : l == roche ? rocheNue : 0f;
                        cartes[j, i, l] = Mathf.Lerp(sol0[j, i, l], voulu, part);
                    }
                }
            donnees.SetAlphamaps(ax0, ay0, cartes);
        }

        // Toutes les pistes et la route du ranch en terre, de la même largeur, sur toute leur longueur (ranch compris) :
        // elles se voient jusqu'au bout et se rejoignent.
        static void PeindreVoiesDesert(TerrainData donnees, Vector3 origine, List<List<Vector2>> voies)
        {
            var noms = donnees.terrainLayers;
            int terre = -1;
            for (int l = 0; l < noms.Length; l++)
                if (noms[l] && noms[l].name == "Terre") terre = l;
            if (terre < 0) { Debug.LogWarning("Ranch : couche Terre introuvable, pistes non peintes."); return; }

            float pasA = donnees.size.x / donnees.alphamapResolution;
            float xMin = float.MaxValue, xMax = float.MinValue, yMin = float.MaxValue, yMax = float.MinValue;
            foreach (var axe in voies)
                foreach (var p in axe)
                {
                    xMin = Mathf.Min(xMin, p.x); xMax = Mathf.Max(xMax, p.x);
                    yMin = Mathf.Min(yMin, p.y); yMax = Mathf.Max(yMax, p.y);
                }
            int a = donnees.alphamapResolution;
            int ax0 = Mathf.Clamp(Mathf.FloorToInt((xMin - 8f - DemiPlan - origine.x) / pasA), 0, a - 1), ax1 = Mathf.Clamp(Mathf.CeilToInt((xMax + 8f - DemiPlan - origine.x) / pasA), 0, a - 1);
            int ay0 = Mathf.Clamp(Mathf.FloorToInt((DemiPlan - yMax - 8f - origine.z) / pasA), 0, a - 1), ay1 = Mathf.Clamp(Mathf.CeilToInt((DemiPlan - yMin + 8f - origine.z) / pasA), 0, a - 1);
            int largeur = ax1 - ax0 + 1, hauteur = ay1 - ay0 + 1, couches = donnees.alphamapLayers;
            var cartes = donnees.GetAlphamaps(ax0, ay0, largeur, hauteur);
            var poids = new float[hauteur, largeur];
            int r = Mathf.CeilToInt(5.5f / pasA);
            foreach (var axe in voies)
                foreach (var p in axe)
                {
                    int ci = Mathf.RoundToInt((p.x - DemiPlan - origine.x) / pasA) - ax0, cj = Mathf.RoundToInt((DemiPlan - p.y - origine.z) / pasA) - ay0;
                    for (int j = Mathf.Max(0, cj - r); j <= Mathf.Min(hauteur - 1, cj + r); j++)
                        for (int i = Mathf.Max(0, ci - r); i <= Mathf.Min(largeur - 1, ci + r); i++)
                        {
                            float d = new Vector2((i - ci) * pasA, (j - cj) * pasA).magnitude;
                            poids[j, i] = Mathf.Max(poids[j, i], 1f - Lisse((d - 3.2f) / 2f));
                        }
                }
            for (int j = 0; j < hauteur; j++)
                for (int i = 0; i < largeur; i++)
                {
                    if (poids[j, i] <= 0f) continue;
                    for (int l = 0; l < couches; l++) cartes[j, i, l] = Mathf.Lerp(cartes[j, i, l], l == terre ? 1f : 0f, poids[j, i]);
                }
            donnees.SetAlphamaps(ax0, ay0, cartes);
        }

        // La station-service : la boutique, l'auvent sur ses poteaux, deux pompes et le grand panneau.
        static Transform ConstruireModeleStationEssence()
        {
            var racine = new GameObject("StationEssence").transform;
            var mur = MateriauExistant("MurStation", new Color(0.86f, 0.84f, 0.78f));
            var toit = MateriauExistant("AuventStation", new Color(0.72f, 0.16f, 0.12f));
            var poteau = MateriauExistant("PoteauStation", new Color(0.8f, 0.8f, 0.8f));
            var vitre = MateriauExistant("Vitrine", new Color(0.15f, 0.18f, 0.22f));
            Bloc(PrimitiveType.Cube, "Boutique", racine, new Vector3(0f, 1.6f, -7f), new Vector3(12f, 3.2f, 7f), mur);
            Bloc(PrimitiveType.Cube, "Toit", racine, new Vector3(0f, 3.3f, -7f), new Vector3(12.6f, 0.25f, 7.6f), toit, false);
            Bloc(PrimitiveType.Cube, "Vitrine", racine, new Vector3(-2.5f, 1.5f, -3.46f), new Vector3(5f, 1.8f, 0.05f), vitre, false);
            Bloc(PrimitiveType.Cube, "Porte", racine, new Vector3(2.5f, 1.05f, -3.46f), new Vector3(1.2f, 2.1f, 0.05f), vitre, false);
            Bloc(PrimitiveType.Cube, "Auvent", racine, new Vector3(0f, 4.5f, 4f), new Vector3(12f, 0.5f, 7f), toit, false);
            foreach (float x in new[] { -4.5f, 4.5f })
            {
                Bloc(PrimitiveType.Cylinder, "Poteau", racine, new Vector3(x, 2.1f, 4f), new Vector3(0.3f, 2.1f, 0.3f), poteau);
                Bloc(PrimitiveType.Cube, "Pompe", racine, new Vector3(x * 0.45f, 0.8f, 4f), new Vector3(0.7f, 1.6f, 0.5f), toit);
            }
            Bloc(PrimitiveType.Cylinder, "Mat", racine, new Vector3(9f, 3f, 6f), new Vector3(0.25f, 3f, 0.25f), poteau);
            var panneau = Vide("Panneau", racine, new Vector3(9f, 6.2f, 6f));
            Bloc(PrimitiveType.Cube, "Planche", panneau, Vector3.zero, new Vector3(3f, 1.4f, 0.1f), toit, false);
            Ecrire(panneau, "GAS", new Vector2(2.8f, 1.2f), 0.7f, Color.white);
            return racine;
        }

        // Le hameau : retiré, puis reposé (s'il le faut). Chaque bâtiment regarde la rue la plus proche.
        static int PoserHameau(Terrain terrain, List<List<Vector2>> voies)
        {
            var lieux = GameObject.Find("Lieux");
            if (!lieux) return 0;
            var ancien = lieux.transform.Find(NomHameau);
            if (ancien) Object.DestroyImmediate(ancien.gameObject);
            if (voies == null) return 0;

            var groupe = new GameObject(NomHameau).transform;
            groupe.SetParent(lieux.transform, true);
            float yTerrain = terrain.transform.position.y;
            int poses = 0;
            foreach (var (modele, x, y) in BatimentsHameau)
            {
                var plan = new Vector2(x, y);
                Vector2 rue = plan;
                float meilleure = float.MaxValue;
                foreach (var axe in voies)
                    foreach (var p in axe)
                    {
                        float d = Vector2.Distance(p, plan);
                        if (d < meilleure) { meilleure = d; rue = p; }
                    }
                Vector3 position = Plan(x, y);
                position.y = terrain.SampleHeight(position) + yTerrain;
                Vector3 face = Plan(rue.x, rue.y) - Plan(x, y);
                face.y = 0f;
                var rotation = Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face.normalized : Vector3.back);
                Transform batiment;
                if (modele == "StationEssence") batiment = InstancierPrefab(modele, ConstruireModeleStationEssence, position, rotation, DossierVille);
                else
                {
                    var prefab = TrouverPrefab(modele);
                    if (!prefab) { Debug.LogWarning($"Ranch : prefab {modele} introuvable pour le hameau."); continue; }
                    batiment = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
                    batiment.SetPositionAndRotation(position, rotation);
                }
                batiment.SetParent(groupe, true);
                poses++;
            }
            return poses;
        }

        // Retire l'herbe (les brins du terrain) du désert, ou remet celle d'avant. Gardée à part la première fois.
        static void HerbeDuDesert(TerrainData donnees, Vector3 origine, bool retirer)
        {
            int couches = donnees.detailPrototypes.Length, r = donnees.detailResolution;
            if (couches == 0) return;
            float pasD = donnees.size.x / r;
            int x0 = Mathf.Clamp(Mathf.FloorToInt((DesertX0 - DemiPlan - origine.x) / pasD), 0, r - 1), x1 = Mathf.Clamp(Mathf.CeilToInt((DesertX1 - DemiPlan - origine.x) / pasD), 0, r - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt((DemiPlan - DesertY1 - origine.z) / pasD), 0, r - 1), y1 = Mathf.Clamp(Mathf.CeilToInt((DemiPlan - DesertY0 - origine.z) / pasD), 0, r - 1);
            int largeur = x1 - x0 + 1, hauteur = y1 - y0 + 1;
            string chemin = CheminSauvegardeSud(BaseHerbeDesert);
            if (!retirer)
            {
                if (!File.Exists(chemin)) return;
                using (var lecteur = new BinaryReader(File.OpenRead(chemin)))
                    for (int l = 0; l < couches; l++)
                    {
                        var carte = new int[hauteur, largeur];
                        for (int j = 0; j < hauteur; j++)
                            for (int i = 0; i < largeur; i++) carte[j, i] = lecteur.ReadUInt16();
                        donnees.SetDetailLayer(x0, y0, l, carte);
                    }
                File.Delete(chemin);
                return;
            }
            if (!File.Exists(chemin))
                using (var ecrivain = new BinaryWriter(File.Create(chemin)))
                    for (int l = 0; l < couches; l++)
                    {
                        var carte = donnees.GetDetailLayer(x0, y0, largeur, hauteur, l);
                        for (int j = 0; j < hauteur; j++)
                            for (int i = 0; i < largeur; i++) ecrivain.Write((ushort)carte[j, i]);
                    }
            for (int l = 0; l < couches; l++)
            {
                var carte = donnees.GetDetailLayer(x0, y0, largeur, hauteur, l);
                for (int j = 0; j < hauteur; j++)
                    for (int i = 0; i < largeur; i++)
                        if (PartDesert(origine.x + (x0 + i + 0.5f) * pasD, origine.z + (y0 + j + 0.5f) * pasD) > 0.15f) carte[j, i] = 0;
                donnees.SetDetailLayer(x0, y0, l, carte);
            }
        }

        // Cache ce qui n'a rien à faire dans le désert gagné (les pins des anciennes montagnes), ou remet tout.
        static int DegagerDesert(bool cacher, List<List<Vector2>> voies)
        {
            var hameau = new LieuCarte(NomHameau, HameauX, HameauY, HameauLargeur, HameauProfondeur);
            var paysage = GameObject.Find("Paysage");
            if (!paysage) return 0;
            int caches = 0;
            foreach (Transform objet in paysage.transform)
            {
                if (objet.name.EndsWith(SuffixeCacheDesert))
                {
                    objet.name = objet.name.Substring(0, objet.name.Length - SuffixeCacheDesert.Length);
                    objet.gameObject.SetActive(true);
                }
                if (!cacher || !objet.gameObject.activeSelf) continue;
                Vector3 p = objet.position;
                bool gene = hameau.Distance(p.x, p.z) < 2f || (objet.name.StartsWith("Armoise") && PartDesert(p.x, p.z) > 0.2f);
                var plan = new Vector2(p.x + DemiPlan, DemiPlan - p.z);
                if (plan.x < DesertX1 && plan.y > DesertY0)
                    foreach (var axe in voies)
                    {
                        for (int k = 0; k < axe.Count && !gene; k += 2) gene = Vector2.Distance(axe[k], plan) < 5f;
                        if (gene) break;
                    }
                bool decorDuDesert = objet.name.StartsWith("Cactus") || objet.name.StartsWith("Armoise") || objet.name.StartsWith("RocherRouge");
                if (!gene && (decorDuDesert || PartDesert(p.x, p.z) < 0.3f || HorsZoneSud(p.x, p.z) <= 0f || HorsZoneDesert(p.x, p.z) > 60f)) continue;
                objet.name += SuffixeCacheDesert;
                objet.gameObject.SetActive(false);
                caches++;
            }
            return caches;
        }

        // Des cactus, de l'armoise et des rochers rouges dans la partie gagnée.
        static int PoserDecorDesert(Terrain terrain, List<List<Vector2>> pistes)
        {
            var ancien = GameObject.Find(NomDecorDesert);
            if (ancien) Object.DestroyImmediate(ancien);
            if (pistes == null) return 0;
            var cactus = PrefabModele("Cactus", ConstruireModeleCactus, "Decor");
            var rocher = PrefabModele("RocherRouge", ConstruireModeleRocherRouge, "Decor");
            var groupe = new GameObject(NomDecorDesert).transform;
            var hasard = new System.Random(11);
            float Hasard() => (float)hasard.NextDouble();
            var donnees = terrain.terrainData;
            Vector3 origine = terrain.transform.position;
            int poses = 0;
            for (int k = 0; k < 3000; k++)
            {
                float x = DesertX0 - DemiPlan + Hasard() * (DesertX1 - DesertX0), z = DemiPlan - DesertY0 - Hasard() * (DesertY1 - DesertY0);
                if (HorsZoneDesert(x, z) > -2f || HorsZoneSud(x, z) <= 0f || PartDesert(x, z) < 0.5f) continue;
                if (x + DemiPlan > HameauX - 5f && x + DemiPlan < HameauX + HameauLargeur + 5f && DemiPlan - z > HameauY - 5f && DemiPlan - z < HameauY + HameauProfondeur + 5f) continue;
                float tirage = Hasard();
                GameObject modele = tirage < 0.06f ? cactus : tirage < 0.1f ? rocher : null;
                if (!modele) continue;
                if (donnees.GetSteepness((x - origine.x) / donnees.size.x, (z - origine.z) / donnees.size.z) > 28f) continue;
                var plan = new Vector2(x + DemiPlan, DemiPlan - z);
                bool surPiste = false;
                foreach (var axe in pistes)
                    for (int m = 0; m < axe.Count && !surPiste; m += 3) surPiste = Vector2.Distance(axe[m], plan) < 7f;
                if (surPiste) continue;
                var objet = (GameObject)PrefabUtility.InstantiatePrefab(modele, groupe);
                var position = new Vector3(x, 0f, z);
                position.y = terrain.SampleHeight(position) + origine.y - 0.1f;
                objet.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, Hasard() * 360f, 0f));
                objet.transform.localScale *= 0.7f + Hasard() * 0.7f;
                poses++;
            }
            // Des blocs tombés au pied des mesas.
            for (int k = 0; k < 900; k++)
            {
                var (cx, cy, rx, ry, _) = GrandesMesas[hasard.Next(GrandesMesas.Length)];
                float angle = Hasard() * Mathf.PI * 2f, r = 1f + Hasard() * 0.5f;
                float px = cx + Mathf.Cos(angle) * rx * r, py = cy + Mathf.Sin(angle) * ry * r;
                Vector2 scene = PlanVersScene(new Vector2(px, py));
                if (HorsZoneDesert(scene.x, scene.y) > -2f) continue;
                if (donnees.GetSteepness((scene.x - origine.x) / donnees.size.x, (scene.y - origine.z) / donnees.size.z) > 32f) continue;
                bool surPiste = false;
                foreach (var axe in pistes)
                    for (int m = 0; m < axe.Count && !surPiste; m += 3) surPiste = Vector2.Distance(axe[m], new Vector2(px, py)) < 8f;
                if (surPiste) continue;
                var objet = (GameObject)PrefabUtility.InstantiatePrefab(rocher, groupe);
                var position = new Vector3(scene.x, 0f, scene.y);
                position.y = terrain.SampleHeight(position) + origine.y - 0.2f;
                objet.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, Hasard() * 360f, 0f));
                objet.transform.localScale *= 1.2f + Hasard() * Hasard() * 3.5f;
                poses++;
            }
            return poses;
        }

        // Les murs invisibles autour du sud et du désert réunis.
        static void PoserLimitesDesert()
        {
            var groupe = GameObject.Find("Limites");
            if (!groupe) return;
            var limites = groupe.transform;
            for (int k = limites.childCount - 1; k >= 0; k--) Object.DestroyImmediate(limites.GetChild(k).gameObject);
            const float bord = DemiZoneJouable + 18f, hauteur = 140f;
            void Mur(float x0, float z0, float x1, float z1) =>
                MurInvisible(limites, new Vector3((x0 + x1) / 2f, 40f, (z0 + z1) / 2f), new Vector3(Mathf.Max(1f, x1 - x0), hauteur, Mathf.Max(1f, z1 - z0)));
            float est = CentreZoneSud.x + DemiZoneSud.x + 18f, nordSud = CentreZoneSud.y + DemiZoneSud.y + 18f, sud = CentreZoneSud.y - DemiZoneSud.y - 18f;
            float ouest = CentreZoneDesert.x - DemiZoneDesert.x - 18f, nordDesert = CentreZoneDesert.y + DemiZoneDesert.y + 18f;
            Mur(-bord, bord, bord, bord);
            Mur(-bord, nordDesert, -bord, bord);
            Mur(ouest, nordDesert, -bord, nordDesert);
            Mur(ouest, sud, ouest, nordDesert);
            Mur(ouest, sud, est, sud);
            Mur(est, sud, est, nordSud);
            Mur(bord, nordSud, est, nordSud);
            Mur(bord, nordSud, bord, bord);
        }

        // Le sol à l'est du rectangle du désert, là où passe la route du ranch : gardé la première fois.
        static float[,,] LireSolEstDesert(TerrainData donnees, int x, int y, int largeur, int hauteur, int couches)
        {
            string chemin = CheminSauvegardeSud(BaseSolEstDesert);
            if (File.Exists(chemin))
            {
                var octets = File.ReadAllBytes(chemin);
                var sol = new float[hauteur, largeur, couches];
                int o = 0;
                for (int j = 0; j < hauteur; j++)
                    for (int i = 0; i < largeur; i++)
                        for (int l = 0; l < couches; l++)
                            sol[j, i, l] = octets[o++] / 255f;
                return sol;
            }
            var cartes = donnees.GetAlphamaps(x, y, largeur, hauteur);
            var ecrits = new byte[largeur * hauteur * couches];
            int e = 0;
            for (int j = 0; j < hauteur; j++)
                for (int i = 0; i < largeur; i++)
                    for (int l = 0; l < couches; l++)
                        ecrits[e++] = (byte)Mathf.RoundToInt(cartes[j, i, l] * 255f);
            File.WriteAllBytes(chemin, ecrits);
            return cartes;
        }

        internal static string AppliquerDesert(bool poser)
        {
            var objet = GameObject.Find("Relief");
            var terrain = objet ? objet.GetComponent<Terrain>() : null;
            if (!terrain) return "Pas de terrain « Relief » dans la scène ouverte : ouvre CartePrincipale.";
            // Le tunnel repart du sol du désert : ils se recouvrent, on ne refait pas le désert sous un tunnel posé.
            if (File.Exists(CheminSauvegardeSud(BaseReliefTunnel))) return "La gorge et les montagnes sont posées : le désert ne se refait plus par-dessus.";
            string cheminBase = CheminSauvegardeSud(BaseReliefDesert), cheminSol = CheminSauvegardeSud(BaseSolDesert);
            if (!poser && !File.Exists(cheminBase)) return "Le désert n'est pas posé.";

            var donnees = terrain.terrainData;
            int n = donnees.heightmapResolution;
            float pas = donnees.size.x / (n - 1), hauteurMax = donnees.size.y;
            Vector3 origine = terrain.transform.position;
            int i0 = Mathf.Clamp(Mathf.FloorToInt((DesertX0 - DemiPlan - origine.x) / pas), 0, n - 1);
            int i1 = Mathf.Clamp(Mathf.CeilToInt((DesertX1 - DemiPlan - origine.x) / pas), 0, n - 1);
            int j0 = Mathf.Clamp(Mathf.FloorToInt((DemiPlan - DesertY1 - origine.z) / pas), 0, n - 1);
            int j1 = Mathf.Clamp(Mathf.CeilToInt((DemiPlan - DesertY0 - origine.z) / pas), 0, n - 1);
            int largeur = i1 - i0 + 1, hauteur = j1 - j0 + 1;
            int a = donnees.alphamapResolution;
            float pasA = donnees.size.x / a;
            int ax0 = Mathf.Clamp(Mathf.FloorToInt((DesertX0 - DemiPlan - origine.x) / pasA), 0, a - 1), ax1 = Mathf.Clamp(Mathf.CeilToInt((DesertX1 - DemiPlan - origine.x) / pasA), 0, a - 1);
            int ay0 = Mathf.Clamp(Mathf.FloorToInt((DemiPlan - DesertY1 - origine.z) / pasA), 0, a - 1), ay1 = Mathf.Clamp(Mathf.CeilToInt((DemiPlan - DesertY0 - origine.z) / pasA), 0, a - 1);
            int solLargeur = ax1 - ax0 + 1, solHauteur = ay1 - ay0 + 1, couches = donnees.alphamapLayers;

            // Le sol de départ : gardé la première fois, relu ensuite.
            float[,] base_;
            float[,,] sol0;
            if (File.Exists(cheminBase))
            {
                base_ = new float[hauteur, largeur];
                using (var lecteur = new BinaryReader(File.OpenRead(cheminBase)))
                    for (int j = 0; j < hauteur; j++)
                        for (int i = 0; i < largeur; i++)
                            base_[j, i] = lecteur.ReadSingle();
                sol0 = new float[solHauteur, solLargeur, couches];
                var octets = File.ReadAllBytes(cheminSol);
                int o = 0;
                for (int j = 0; j < solHauteur; j++)
                    for (int i = 0; i < solLargeur; i++)
                        for (int l = 0; l < couches; l++)
                            sol0[j, i, l] = octets[o++] / 255f;
            }
            else
            {
                base_ = donnees.GetHeights(i0, j0, largeur, hauteur);
                sol0 = donnees.GetAlphamaps(ax0, ay0, solLargeur, solHauteur);
                using (var ecrivain = new BinaryWriter(File.Create(cheminBase)))
                    for (int j = 0; j < hauteur; j++)
                        for (int i = 0; i < largeur; i++)
                            ecrivain.Write(base_[j, i]);
                var octets = new byte[solLargeur * solHauteur * couches];
                int o = 0;
                for (int j = 0; j < solHauteur; j++)
                    for (int i = 0; i < solLargeur; i++)
                        for (int l = 0; l < couches; l++)
                            octets[o++] = (byte)Mathf.RoundToInt(sol0[j, i, l] * 255f);
                File.WriteAllBytes(cheminSol, octets);
            }

            float[,] nouvelles = base_;
            List<List<Vector2>> pistes = null;
            if (poser)
            {
                float SolDeDepart(float px, float py)
                {
                    int i = Mathf.Clamp(Mathf.RoundToInt((px - DemiPlan - origine.x) / pas) - i0, 0, largeur - 1);
                    int j = Mathf.Clamp(Mathf.RoundToInt((DemiPlan - py - origine.z) / pas) - j0, 0, hauteur - 1);
                    return SolDesert(base_[j, i] * hauteurMax + origine.y, px - DemiPlan, DemiPlan - py);
                }
                var ajout = CalculerDesert(SolDeDepart, out var plafond, out var marges, out var libres);
                var hameau = new LieuCarte(NomHameau, HameauX, HameauY, HameauLargeur, HameauProfondeur);
                nouvelles = new float[hauteur, largeur];
                for (int j = 0; j < hauteur; j++)
                    for (int i = 0; i < largeur; i++)
                    {
                        float x = origine.x + (i0 + i) * pas, z = origine.z + (j0 + j) * pas;
                        float px = x + DemiPlan, py = DemiPlan - z;
                        float dOrigine = base_[j, i] * hauteurMax + origine.y;
                        float mesa = HauteurGrandesMesas(px, py, x, z, LireGrilleDesert(marges, px, py)) * LireGrilleDesert(libres, px, py);
                        float h = Mathf.Min(SolDesert(dOrigine, x, z) + LireGrilleDesert(ajout, px, py) + mesa, LireGrilleDesert(plafond, px, py) + mesa);
                        h = Mathf.Lerp(HauteurHameau, h, Lisse((hameau.Distance(x, z) - 3f) / 16f));
                        float bord = Lisse(Mathf.Min(Mathf.Min(Mathf.Min(px - DesertX0, DesertX1 - px), DesertY1 - py), py - DesertY0) / 100f);
                        nouvelles[j, i] = Mathf.Clamp01((Mathf.Lerp(dOrigine, h, bord) - origine.y) / hauteurMax);
                    }
                pistes = new List<List<Vector2>>();
                foreach (var noeuds in PistesDesert)
                {
                    var axe = AxeVoieSud(noeuds);
                    PoserVoieSud(nouvelles, axe, i0, j0, pas, origine, hauteurMax);
                    pistes.Add(axe);
                }
                // Les anciennes pistes du désert, et la partie de la route du ranch dont le sol vient de changer.
                foreach (var trace in PistesCarte)
                    if (trace[0].x < 420f && trace[0].y >= 600f)
                    {
                        var axe = AxeVoieSud(trace);
                        PoserVoieSud(nouvelles, axe, i0, j0, pas, origine, hauteurMax);
                        pistes.Add(axe);
                    }
                var routeRanch = AxeRouteSud().FindAll(p => p.x < DesertX1 - 15f);
                PoserVoieSud(nouvelles, routeRanch, i0, j0, pas, origine, hauteurMax);
            }

            // Les objets gardent leur écart au sol.
            var objets = new HashSet<Transform>();
            var paysage = GameObject.Find("Paysage");
            if (paysage) foreach (Transform enfant in paysage.transform) objets.Add(enfant);
            var faune = GameObject.Find("Faune");
            if (faune)
            {
                foreach (var bete in faune.GetComponentsInChildren<Cervide>(true)) objets.Add(bete.transform);
                foreach (var bete in faune.GetComponentsInChildren<Animal>(true)) objets.Add(bete.transform);
            }
            var liste = new List<Transform>();
            foreach (var t in objets) if (DansRectangleDesert(t.position)) liste.Add(t);
            var ancienSol = new float[liste.Count];
            for (int k = 0; k < liste.Count; k++) ancienSol[k] = terrain.SampleHeight(liste[k].position);
            donnees.SetHeights(i0, j0, nouvelles);
            terrain.Flush();
            for (int k = 0; k < liste.Count; k++)
            {
                Vector3 position = liste[k].position;
                position.y += terrain.SampleHeight(position) - ancienSol[k];
                liste[k].position = position;
            }

            int caches = DegagerDesert(poser, pistes);
            int decor, batiments;
            // La bande orange de la route du ranch laisse place à la terre peinte. Sa partie à l'est du désert a son sol gardé à part.
            int ex0 = ax1 + 1, ex1 = Mathf.Clamp(Mathf.CeilToInt((840f - DemiPlan - origine.x) / pasA), 0, a - 1);
            int ey0 = Mathf.Clamp(Mathf.FloorToInt((DemiPlan - 1010f - origine.z) / pasA), 0, a - 1), ey1 = Mathf.Clamp(Mathf.CeilToInt((DemiPlan - 760f - origine.z) / pasA), 0, a - 1);
            float[,,] solEst = LireSolEstDesert(donnees, ex0, ey0, ex1 - ex0 + 1, ey1 - ey0 + 1, couches);
            donnees.SetAlphamaps(ex0, ey0, solEst);
            if (poser)
            {
                PeindreDesert(donnees, sol0, ax0, ay0, nouvelles, i0, j0, pas, origine, hauteurMax);
                var voies = new List<List<Vector2>>(pistes) { AxeRouteSud() };
                PeindreVoiesDesert(donnees, origine, voies);
                HerbeDuDesert(donnees, origine, true);
                decor = PoserDecorDesert(terrain, pistes);
                batiments = PoserHameau(terrain, pistes);
                TracerRouteSud(terrain, null);
                PoserLimitesDesert();
            }
            else
            {
                donnees.SetAlphamaps(ax0, ay0, sol0);
                HerbeDuDesert(donnees, origine, false);
                decor = PoserDecorDesert(terrain, null);
                batiments = PoserHameau(terrain, null);
                var axeRoute = new List<(Vector2 p, float h)>();
                foreach (var p in AxeRouteSud()) axeRoute.Add((p, 0f));
                TracerRouteSud(terrain, axeRoute);
                PoserLimitesSud(true);
                File.Delete(cheminBase);
                File.Delete(cheminSol);
                File.Delete(CheminSauvegardeSud(BaseSolEstDesert));
            }
            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);

            string bilan = poser
                ? $"Désert : {GrandesMesas.Length} mesas et pitons, {pistes.Count} pistes reliées, {batiments} bâtiments au hameau, {decor} éléments de décor posés, {caches} objets cachés, {liste.Count} objets recalés."
                : "Désert retiré : le sol, les couleurs, le décor et les limites d'avant sont remis.";
            Debug.Log("Ranch : " + bilan);
            return bilan;
        }
    }
}
