using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Essai du 2026-11-06 : la vallée de l'ouest et toutes les montagnes, en une passe posée après le sud, le désert et le tunnel.
    // - La zone jouable s'agrandit à l'ouest, derrière la route du tour : la route se retrouve au milieu de la vallée.
    // - La prairie ondule pour de bon (pente limitée, pas de mur), avec de grands terrains, des chemins en terre reliés aux routes et
    //   deux étangs.
    // - Les montagnes de toute la carte montent progressivement jusqu'au bord du terrain (pente limitée partout : aucun mur), avec
    //   ravines et arêtes pour le détail ; leur neige et leur roche suivent l'altitude. Derrière le terrain, les très grandes
    //   montagnes sont huit terrains de décor (voir TerrainJeu) : mêmes matériaux, moins précis, sans collision.
    // Fenêtre : FenetreReliefSud. « Retirer » remet tout le relief d'avant.
    public static partial class ConstructeurScene
    {
        const float PasGrille = 4f, PenteMaxOuest = 0.24f, PenteRanchOuest = 0.06f, PenteMontagneMin = 0.28f, PenteMontagneMax = 0.38f;
        const float VallonX0 = -600f, VallonX1 = 310f, VallonY0 = -320f, VallonY1 = 560f;
        const string BaseReliefFinition = "Relief-finition-base.bin", BaseSolFinition = "Relief-finition-sol.bin", NomGroupeOuest = "Vallée de l'ouest";
        const string SuffixeCacheOuest = " (ouest)", BaseSolMontagnes = "Relief-finition-montagnes.bin", NomFondMontagnes = "Montagnes du fond";
        // Au-dessus de cette hauteur (m), les sommets sont tassés : ils restent sous le plafond du terrain, sans se couper à plat.
        const float DebutTassement = 225f, TassementSommets = 0.45f;

        // La zone gagnée, dans la scène : de x -960 à -330, de z 100 à 660 (plan : x -560 à 70, y -260 à 300), et sa suite au nord du
        // domaine des Fox : de x -360 à -150, de z 340 à 660 (plan : x 40 à 250, y -260 à 60). Le terrain finit à x -1000 : les
        // montagnes continuent sur les terrains de décor, c'est ce qui laisse toute cette place.
        static readonly Vector2 CentreZoneOuest = new Vector2(-645f, 380f), DemiZoneOuest = new Vector2(315f, 280f);
        static readonly Vector2 CentreZoneFox = new Vector2(-255f, 500f), DemiZoneFox = new Vector2(105f, 160f);

        static float HorsZoneFinale(float x, float z) => Mathf.Min(HorsZoneDesert(x, z), Mathf.Min(
            HorsRectangle(x, z, CentreZoneOuest.x, CentreZoneOuest.y, DemiZoneOuest.x, DemiZoneOuest.y),
            HorsRectangle(x, z, CentreZoneFox.x, CentreZoneFox.y, DemiZoneFox.x, DemiZoneFox.y)));

        // Les grands terrains à vendre (plan : nom, x, y, largeur, profondeur). Le reste de la vallée est aux voisins (ValleeDecor).
        static readonly (string nom, float x, float y, float largeur, float profondeur)[] GrandsTerrainsOuest =
        {
            // (lot 2 du 2026-11-08 : le Ranch du col descendait jusqu'à y -60 et chevauchait la cour du Ranch de la vallée sur 50 x 20 m ; ramené à 77 m)
            ("Ranch de l'ouest", -505f, 50f, 85f, 165f), ("Ranch du col", -240f, -195f, 80f, 77f), ("Ranch de la prairie", 150f, 270f, 135f, 130f),
        };
        // Les étangs (plan : centre, demi-axes).
        static readonly (float x, float y, float rx, float ry)[] EtangsOuest =
        {
            // (75, 195) : l'étang des Fox, déplacé le 2026-11-07 pour laisser la place à leur colline (il était en (95, 178), à 13 m du muret ; en (84, 192),
            // il restait sur la pente de la colline et relevait un coin du parking de l'agence). Ici, il est sur le plat, entre le chemin et l'agence.
            // (2026-11-08, haut plateau : l'étang du Ranch de la vallée monte avec lui, de (-30, 192) au milieu de son nouveau pré ; celui du petit ranch du
            // nord-est, en (15, -85), est retiré avec lui : tous deux étaient sur le flanc.)
            // (même jour, plus tard : le Ranch de la vallée et son étang reculent de 20 m, l'étang du grand pré du sud de (-165, 190) à (-200, 215), hors du flanc)
            (-210f, 0f, 24f, 14f), (262f, 240f, 18f, 14f), (75f, 195f, 16f, 11f), (-200f, 215f, 28f, 18f), (-428f, -118f, 22f, 14f),
        };
        // Des collines de roche dans la prairie (plan : x, y, demi-largeur, hauteur).
        static readonly (float x, float y, float demiLargeur, float hauteur)[][] CretesOuest =
        {
            // (2026-11-08 : retirées, elles étaient sur le flanc du haut plateau, des bosses de 6 m : (-150, 245) et (-60, 250) ; (60, 170) et (40, 100) ;
            // (-30, 40) et (60, 30).)
            new[] { (240f, 110f, 60f, 24f), (290f, 200f, 50f, 20f) },
            new[] { (120f, 395f, 50f, 18f), (190f, 395f, 55f, 24f), (240f, 490f, 50f, 22f) },
            new[] { (-470f, 0f, 60f, 26f), (-400f, -30f, 55f, 22f) },
            new[] { (-300f, 20f, 50f, 18f) },   // (-160, 20) retirée le 2026-11-08 : la place du Ranch de la vallée monté sur le plateau
            new[] { (-520f, -160f, 50f, 24f), (-430f, -225f, 60f, 26f) },
            new[] { (90f, -120f, 60f, 26f), (130f, -40f, 50f, 22f) },
        };
        // Les chemins (plan), qui serpentent et se rejoignent : le tour du ranch de l'ouest, l'allée du ranch de la vallée, le chemin des
        // maisons de la prairie, ses branches, le nord vers la route du tour, et le sud, devant le terrain de la prairie, vers le col.
        // L'allée des Fox : de la route du tour, elle monte en biais à leur villa, jusqu'au portail (au milieu du côté nord du domaine, plan
        // (165, 95)), où elle arrive de face. 2026-11-08 : d'abord une route du pack (asphalte, dans RoutesCarte) ; sa fin coupait le muret, puis le
        // sol perçait la chaussée ; Benjamin : « enlève la route, fais juste un chemin de terre » : c'est un chemin, qui entre dans le domaine.
        // Déclarée juste avant CheminsOuest, qui s'en sert (l'ordre d'initialisation n'est garanti que dans un même fichier).
        static readonly Vector2[] AlleeFoxCarte =
        {
            // (lot 2 du 2026-11-08 : le dernier virage avait 5,3 m de rayon ; 12 m maintenant)
            new Vector2(232, 31), new Vector2(218, 58), new Vector2(198, 75), new Vector2(178, 82), new Vector2(168, 90), new Vector2(165, 104),
        };

        static readonly Vector2[][] CheminsOuest =
        {
            // (Lot 2 du 2026-11-08, d'après l'audit chiffré des chemins : chaque chemin va d'une voie à une porte ou à une autre voie, contourne prés,
            // cours et étangs, sans virage de moins de 12 m. Les anciens tracés sont dans l'historique.)
            // Le chemin du nord au sud, sur l'ancienne route (de la route du tour à la route du tour). (Lot 2 : à 12 m de l'étang des Fox au lieu de 3 m,
            // et un point de plus en (63, 108) : il passait à 25 %.)
            new[]
            {
                new Vector2(45, 262), new Vector2(55, 240), new Vector2(47, 192), new Vector2(57, 130), new Vector2(63, 108), new Vector2(72, 88),
                new Vector2(118, 62), new Vector2(165, 50), new Vector2(205, 10),
            },
            // La grande traversée d'ouest en est. (2026-11-08 : elle passe au sud du pré du Ranch de la vallée monté sur le plateau, puis, au lieu de
            // descendre le flanc tout droit (50 %), elle longe le haut du plateau vers le nord et rejoint la route du tour dans sa montée. Lot 2 : son
            // virage du coin du pré, de 7 m de rayon, est élargi.)
            new[]
            {
                new Vector2(-547, 40), new Vector2(-440, 25), new Vector2(-340, -8), new Vector2(-250, 40), new Vector2(-190, 48), new Vector2(-158, 38),
                new Vector2(-146, 10), new Vector2(-145, -40), new Vector2(-142, -110), new Vector2(-134, -160), new Vector2(-120, -170),
            },
            // L'allée de la cour du nord-ouest. (Lot 2 : elle marchait sur la clôture du pré à chevaux du Ranch de la vallée sur 26 m, puis traversait
            // 84 m du pré à vaches ; elle passe à 15 m à l'ouest de la clôture, et le pré à vaches ne contient plus la cour.)
            new[] { new Vector2(-250, 40), new Vector2(-270, 25), new Vector2(-274, -20), new Vector2(-288, -58), new Vector2(-308, -82), new Vector2(-330, -105) },
            // L'entrée sud de la cour du grand pré, depuis la route du tour. (Lot 2 : elle doublait la route à 4-9 m sur 211 m.)
            new[] { new Vector2(-250, 280), new Vector2(-250, 248), new Vector2(-250, 215) },
            new[] { new Vector2(-250, 40), new Vector2(-245, 70), new Vector2(-250, 130) },
            // L'entrée de la cour du Ranch de la vallée, côté est (lot 2 : la cour est redessinée autour de ses 5 bâtiments).
            new[] { new Vector2(-144, -80), new Vector2(-160, -80) },
            // Les maisons de la prairie. (Lot 2 : son début, qui descendait 17 m en 30 m, est retiré : la prairie est desservie par le bas.)
            new[]
            {
                new Vector2(92, 286), new Vector2(116, 288), new Vector2(133, 284), new Vector2(150, 262),
                new Vector2(170, 244), new Vector2(190, 243), new Vector2(208, 232),
            },
            new[] { new Vector2(135, 248), new Vector2(127, 268), new Vector2(133, 284) },
            // (Lot 2 : il faisait 67 m vers l'est puis revenait, avec des virages de 8,5 et 11 m.)
            new[] { new Vector2(75, 355), new Vector2(100, 358), new Vector2(128, 350), new Vector2(138, 322), new Vector2(133, 284) },
            new[] { new Vector2(208, 232), new Vector2(199, 205), new Vector2(198, 165), new Vector2(202, 128), new Vector2(218, 58) },
            // l'allée des Fox, en terre (2026-11-08)
            AlleeFoxCarte,
            new[] { new Vector2(128, 350), new Vector2(140, 375), new Vector2(150, 408), new Vector2(200, 412), new Vector2(240, 418), new Vector2(280, 455), new Vector2(288, 470) },
            // Les entrées qui manquaient (lot 2) : la ferme de l'est (sa cour était enfermée dans le pré à vaches, sans porte ni chemin), le Ranch du col
            // (par l'est : sa porte sud ouvrait dans la cour du Ranch de la vallée), le Ranch de l'ouest et le Ranch de la prairie (portes à 34 et 13 m
            // de toute voie). Une clôture s'ouvre là où un chemin la traverse.
            new[] { new Vector2(199, 162), new Vector2(222, 162) },
            new[] { new Vector2(-137, -156), new Vector2(-160, -156), new Vector2(-175, -156) },
            new[] { new Vector2(-480, 244), new Vector2(-462, 230), new Vector2(-462, 205) },
            new[] { new Vector2(217, 413), new Vector2(217, 392) },
        };

        // Tout le plateau du grand ranch (lac compris) est monté, pour voir la ville : la hausse (m) arrive sur une longue rampe, depuis
        // le fleuve jusqu'au fond du ranch, ce qui le penche un peu vers la ville (son bord avant ne cache plus la vue). Le ranch
        // du fleuve, plus bas, ne bouge pas. Côté ouest, elle s'efface sur 190 m : la route redescend doucement vers le désert.
        const float HaussePlateau = 46f, RampePlateauY0 = 820f, RampePlateauY1 = 1130f, HauteurArbreVue = 11f;

        static float HaussePlateauRanch(float px, float py)
        {
            // Autour du lac, la hausse est la même partout : son eau est plate, ses rives doivent le rester.
            float lac = Lisse((DistanceLacSud(px - DemiPlan, DemiPlan - py) - 1.2f) / 1.3f);
            return lac >= 1f ? HausseBruteRanch(px, py) : Mathf.Lerp(HausseBruteRanch(LacX, LacY), HausseBruteRanch(px, py), lac);
        }

        static float HausseBruteRanch(float px, float py)
        {
            if (py <= RampePlateauY0 || px <= 360f || px >= 920f) return 0f;
            return HaussePlateau * Lisse((py - RampePlateauY0) / (RampePlateauY1 - RampePlateauY0)) * Lisse((px - 360f) / 190f) * Lisse((920f - px) / 90f)
                * Lisse((1330f - py) / 170f) * Lisse((RanchFleuveCarte.Distance(px - DemiPlan, DemiPlan - py) - 8f) / 70f);
        }

        // Un arbre sur la rampe qui dépasse de la vue vers la ville, depuis le plateau juste derrière lui ?
        static bool BoucheLaVue(Terrain terrain, Vector3 arbre, float px, float py)
        {
            if (px < 440f || px > 860f || py < 780f || py > 1040f) return false;
            float oeil = terrain.SampleHeight(Plan(px, 1050f)) + terrain.transform.position.y + 1.7f;
            return arbre.y + HauteurArbreVue > Mathf.Lerp(oeil, 6f, (1050f - py) / (1050f - 560f));
        }

        // Les piquets et la pancarte du grand ranch, reposés sur le sol.
        static void RecalerRanchSud(Terrain terrain)
        {
            var lieux = GameObject.Find("Lieux");
            if (!lieux) return;
            float y = terrain.transform.position.y;
            var piquets = lieux.transform.Find("Piquets Grand ranch");
            if (piquets)
                foreach (Transform piquet in piquets)
                {
                    Vector3 p = piquet.position;
                    p.y = terrain.SampleHeight(p) + y;
                    piquet.position = p;
                }
            var panneau = lieux.transform.Find("À vendre Grand ranch");
            if (panneau)
            {
                Vector3 p = panneau.position;
                p.y = terrain.SampleHeight(p) + y;
                panneau.position = p;
            }
        }

        static float LireGrille(float[,] g, float x, float z, Vector3 origine)
        {
            int ny = g.GetLength(0), nx = g.GetLength(1);
            float u = Mathf.Clamp((x - origine.x) / PasGrille, 0f, nx - 1.001f), v = Mathf.Clamp((z - origine.z) / PasGrille, 0f, ny - 1.001f);
            int a = Mathf.FloorToInt(u), b = Mathf.FloorToInt(v);
            float fa = u - a, fb = v - b;
            return Mathf.Lerp(Mathf.Lerp(g[b, a], g[b, a + 1], fa), Mathf.Lerp(g[b + 1, a], g[b + 1, a + 1], fa), fb);
        }

        // Le sol gagné : les montagnes de la partie gagnée sont retirées.
        static float SolVallon(float h, float x, float z)
        {
            float px = x + DemiPlan, py = DemiPlan - z;
            if (px > 340f || py > 480f) return h;
            // Tout ce qui est dans la zone descend, jusqu'à son bord : une montagne gardée dans la zone resterait un mur, car la limite
            // de pente part de là. Dehors, elle reprend peu à peu. Au sud de la prairie (x > 50), le sol ne change pas.
            float est = Mathf.Lerp(1f, Lisse((50f - px) / 10f), Lisse((py - 40f) / 30f)) * Lisse((340f - px) / 40f);
            float part = Lisse((HorsZoneDesert(x, z) + 60f) / 60f) * (1f - Lisse(HorsZoneFinale(x, z) / 120f)) * est;
            return Mathf.Min(h, Mathf.Lerp(h, 2f, part));
        }

        static float Arete(float x, float z, float f, float d)
        {
            float r = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(x * f + d, z * f + d * 1.3f) - 1f);
            return r * r;
        }

        // Le détail des montagnes (m) : de grandes ravines, des arêtes plus fines, un peu de grain.
        static float DetailMontagne(float x, float z) =>
            16f * (Arete(x, z, 0.011f, 7f) - 0.45f) + 6f * (Arete(x, z, 0.03f, 23f) - 0.45f) + 2f * (Arete(x, z, 0.08f, 41f) - 0.45f);

        // Ce que les étages ajoutent (m) : une chaîne moyenne derrière les contreforts, et les plus hautes tout au fond, le long du
        // bord de la carte (elles cachent la fin du terrain). « hors » : la distance à la zone jouable.
        static float EtagesMontagne(float x, float z, float hors)
        {
            float auBord = 1000f - Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            float moyenne = 55f * Lisse((hors - 110f) / 170f) * (0.6f + 0.4f * Cretes(x, z));
            float fond = Mathf.Max(Lisse((hors - 280f) / 170f), Lisse((220f - auBord) / 220f));
            return moyenne + 60f * fond * (0.6f + 0.4f * Cretes(x + 311f, z - 127f));
        }

        static float FormeOuest(Vector2 p, float x, float z)
        {
            float ondes = 11f * Lisse((Mathf.PerlinNoise(x * 0.0035f + 21f, z * 0.0035f + 8f) - 0.28f) / 0.44f)
                + 5f * Mathf.PerlinNoise(x * 0.011f + 3f, z * 0.011f + 52f);
            float cretes = 0f;
            foreach (var crete in CretesOuest)
                for (int k = 0; k < crete.Length - 1; k++)
                {
                    var (ax, ay, la, ha) = crete[k];
                    var (bx, by, lb, hb) = crete[k + 1];
                    Vector2 u = new Vector2(ax, ay), ab = new Vector2(bx, by) - u;
                    float t = Mathf.Clamp01(Vector2.Dot(p - u, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                    float r = Vector2.Distance(p, u + ab * t) / Mathf.Lerp(la, lb, t);
                    if (r < 1f) cretes = Mathf.Max(cretes, Mathf.Lerp(ha, hb, t) * Lisse(1f - r));
                }
            // Les prés clôturés, les cours et les terrains (ValleeDecor, GrandsTerrainsOuest) restent presque plats : les collines de roche y passaient
            // (2026-11-07, Benjamin : « des enclos sur des montagnes » ; pré des vaches de l'est : 29 m d'écart, un mur de 298 % là où sa crête s'arrêtait net).
            float loin = LoinDesPres(p);
            return ondes * Mathf.Lerp(0.5f, 1f, loin) + cretes * loin;
        }

        // Rien ne monte dans un pré, une cour ou un terrain ; la colline reprend sur MargePres m autour.
        const float MargePres = 30f;
        static List<(Vector2, Vector2)>[] bordsPres;

        // 0 dans un pré, une cour ou un terrain, 1 à MargePres m et au-delà.
        static float LoinDesPres(Vector2 p)
        {
            if (bordsPres == null)
            {
                bordsPres = new List<(Vector2, Vector2)>[PresVallee.Length];
                for (int k = 0; k < PresVallee.Length; k++)
                {
                    var c = PresVallee[k].contour;
                    bordsPres[k] = new List<(Vector2, Vector2)>();
                    for (int s = 0; s < c.Length - 1; s++) bordsPres[k].Add((c[s], c[s + 1]));
                }
            }
            float d = DistanceTerrainOuest(p.x, p.y);
            for (int k = 0; k < PresVallee.Length && d > 0f; k++)
                d = DansContour(p, PresVallee[k].contour) ? 0f : Mathf.Min(d, DistanceTraces(p, bordsPres[k]));
            return Lisse(d / MargePres);
        }

        static float DistanceTerrainOuest(float px, float py)
        {
            float d = float.MaxValue;
            foreach (var (_, x, y, l, p) in GrandsTerrainsOuest)
                d = Mathf.Min(d, new Vector2(Mathf.Max(Mathf.Abs(px - (x + l / 2f)) - l / 2f, 0f), Mathf.Max(Mathf.Abs(py - (y + p / 2f)) - p / 2f, 0f)).magnitude);
            foreach (var (x, y, l, p) in CoursVallee)
                d = Mathf.Min(d, new Vector2(Mathf.Max(Mathf.Abs(px - (x + l / 2f)) - l / 2f, 0f), Mathf.Max(Mathf.Abs(py - (y + p / 2f)) - p / 2f, 0f)).magnitude);
            return d;
        }

        static float DistanceEtang(float px, float py, float x, float z, (float x, float y, float rx, float ry) e)
        {
            float dx = (px - e.x) / e.rx, dy = (py - e.y) / e.ry;
            return Mathf.Sqrt(dx * dx + dy * dy) / (1f + 0.18f * (Mathf.PerlinNoise(x * 0.03f + 8f, z * 0.03f + 2f) - 0.5f));
        }

        // Les chemins existants de la prairie, repeints avec les nouveaux.
        static List<Vector2[]> PistesPrairie()
        {
            var liste = new List<Vector2[]>();
            foreach (var trace in PistesCarte)
                if (trace[0].x < 310f && trace[0].y < 560f && trace[0].y > 430f) liste.Add(trace);
            return liste;
        }

        static void PoserLimitesFinales(bool agrandie)
        {
            if (!agrandie) { PoserLimitesDesert(); return; }
            var groupe = GameObject.Find("Limites");
            if (!groupe) return;
            var limites = groupe.transform;
            for (int k = limites.childCount - 1; k >= 0; k--) Object.DestroyImmediate(limites.GetChild(k).gameObject);
            // (2026-11-08 : de -40 à 220 m, le haut plateau de l'ouest est à 100 m ; avant, de -30 à 110 m)
            const float bord = DemiZoneJouable + 18f, hauteur = 260f;
            void Mur(float x0, float z0, float x1, float z1) =>
                MurInvisible(limites, new Vector3((x0 + x1) / 2f, 90f, (z0 + z1) / 2f), new Vector3(Mathf.Max(1f, x1 - x0), hauteur, Mathf.Max(1f, z1 - z0)));
            float est = CentreZoneSud.x + DemiZoneSud.x + 18f, nordSud = CentreZoneSud.y + DemiZoneSud.y + 18f, sud = CentreZoneSud.y - DemiZoneSud.y - 18f;
            float ouest = CentreZoneDesert.x - DemiZoneDesert.x - 18f, nordDesert = CentreZoneDesert.y + DemiZoneDesert.y + 18f;
            float ouestV = CentreZoneOuest.x - DemiZoneOuest.x - 18f, sudV = CentreZoneOuest.y - DemiZoneOuest.y - 18f;
            float nordV = CentreZoneOuest.y + DemiZoneOuest.y + 18f, estFox = CentreZoneFox.x + DemiZoneFox.x + 18f;
            Mur(estFox, bord, bord, bord);
            Mur(estFox, bord, estFox, nordV);
            Mur(ouestV, nordV, estFox, nordV);
            if (MontagneOuestPosee)
            {
                // À l'ouest, plus de mur au bord de la vallée : la montagne (2026-11-07). Ses murs, plus hauts (elle monte à près de 180 m), en font le tour.
                float alpageX = MontagneRouteX - MontagneLongueur;
                void MurAlpage(float x0, float z0, float x1, float z1) =>
                    MurInvisible(limites, new Vector3((x0 + x1) / 2f, 130f, (z0 + z1) / 2f), new Vector3(Mathf.Max(1f, x1 - x0), 320f, Mathf.Max(1f, z1 - z0)));
                MurAlpage(alpageX, sudV, ouestV, sudV);
                MurAlpage(alpageX, nordV, ouestV, nordV);
                MurAlpage(alpageX, sudV, alpageX, nordV);
            }
            else Mur(ouestV, sudV, ouestV, nordV);   // le mur de l'ouest, le long de la route du tour (2026-11-08 : montagne retirée)
            Mur(ouestV, sudV, -bord, sudV);
            Mur(-bord, nordDesert, -bord, sudV);
            Mur(ouest, nordDesert, -bord, nordDesert);
            Mur(ouest, sud, ouest, nordDesert);
            Mur(ouest, sud, est, sud);
            Mur(est, sud, est, nordSud);
            Mur(bord, nordSud, est, nordSud);
            Mur(bord, nordSud, bord, bord);
        }

        // La neige et la roche des montagnes selon leur altitude et leur pente ; de l'herbe sèche au pied ; la roche rouge côté désert.
        static void PeindreMontagnes(TerrainData donnees, Vector3 origine, float[,] hauteurs)
        {
            var noms = donnees.terrainLayers;
            int couches = donnees.alphamapLayers, a = donnees.alphamapResolution, n = hauteurs.GetLength(0);
            int neige = -1, roche = -1, rouge = -1, seche = -1;
            for (int l = 0; l < noms.Length; l++)
            {
                if (!noms[l]) continue;
                if (noms[l].name == "Neige") neige = l;
                else if (noms[l].name == "Roche") roche = l;
                else if (noms[l].name == "RocheRouge") rouge = l;
                else if (noms[l].name == "HerbeSeche") seche = l;
            }
            if (neige < 0 || roche < 0 || rouge < 0 || seche < 0) { Debug.LogWarning("Ranch : couches des montagnes introuvables."); return; }

            var cartes = donnees.GetAlphamaps(0, 0, a, a);
            string chemin = CheminSauvegardeSud(BaseSolMontagnes);
            if (!File.Exists(chemin))
            {
                var octets = new byte[a * a * couches];
                int o = 0;
                for (int j = 0; j < a; j++)
                    for (int i = 0; i < a; i++)
                        for (int l = 0; l < couches; l++) octets[o++] = (byte)Mathf.RoundToInt(cartes[j, i, l] * 255f);
                File.WriteAllBytes(chemin, octets);
            }
            float pasA = donnees.size.x / a, pas = donnees.size.x / (n - 1), hMax = donnees.size.y;
            for (int j = 0; j < a; j++)
                for (int i = 0; i < a; i++)
                {
                    float x = origine.x + (i + 0.5f) * pasA, z = origine.z + (j + 0.5f) * pasA;
                    float part = Lisse((HorsZoneFinale(x, z) - 30f) / 60f);
                    if (part <= 0f) continue;
                    int hi = Mathf.Clamp(Mathf.RoundToInt((x - origine.x) / pas), 1, n - 2), hj = Mathf.Clamp(Mathf.RoundToInt((z - origine.z) / pas), 1, n - 2);
                    float h = hauteurs[hj, hi] * hMax + origine.y;
                    float dx = (hauteurs[hj, hi + 1] - hauteurs[hj, hi - 1]) * hMax / (2f * pas), dz = (hauteurs[hj + 1, hi] - hauteurs[hj - 1, hi]) * hMax / (2f * pas);
                    float pente = Mathf.Sqrt(dx * dx + dz * dz), bruit = Mathf.PerlinNoise(x * 0.02f + 5f, z * 0.02f + 77f);
                    float blanc = Lisse((h - (160f + 40f * bruit)) / 30f) * (1f - Lisse((pente - 0.8f) / 0.5f));
                    float pied = (1f - blanc) * (1f - Lisse((h - (50f + 30f * bruit)) / 35f)) * (1f - Lisse((pente - 0.35f) / 0.3f));
                    float pierre = 1f - blanc - pied, desert = PartDesert(x, z);
                    for (int l = 0; l < couches; l++)
                    {
                        float voulu = l == neige ? blanc : l == seche ? pied : l == roche ? pierre * (1f - desert) : l == rouge ? pierre * desert : 0f;
                        cartes[j, i, l] = Mathf.Lerp(cartes[j, i, l], voulu, part);
                    }
                }
            donnees.SetAlphamaps(0, 0, cartes);
        }

        static void RendreSolMontagnes(TerrainData donnees)
        {
            string chemin = CheminSauvegardeSud(BaseSolMontagnes);
            if (!File.Exists(chemin)) return;
            int a = donnees.alphamapResolution, couches = donnees.alphamapLayers, o = 0;
            var octets = File.ReadAllBytes(chemin);
            var cartes = new float[a, a, couches];
            for (int j = 0; j < a; j++)
                for (int i = 0; i < a; i++)
                    for (int l = 0; l < couches; l++) cartes[j, i, l] = octets[o++] / 255f;
            donnees.SetAlphamaps(0, 0, cartes);
            File.Delete(chemin);
        }

        // Les très grandes montagnes, derrière le terrain : de vrais terrains autour de la carte, avec les mêmes couches de sol et le
        // même détail que les montagnes proches, en bien moins précis (4 m par point), sans collision, ni herbe, ni ombre.
        // Ils partent de la hauteur du bord du terrain de jeu, sans marche.
        static void PoserFondMontagnes(bool poser, Terrain jeu, float[,] hauteurs)
        {
            var ancien = GameObject.Find(NomFondMontagnes);
            if (ancien) Object.DestroyImmediate(ancien);
            for (int k = 0; k < 8; k++) AssetDatabase.DeleteAsset($"{DossierCarte}/Fond{k}.asset");
            AssetDatabase.DeleteAsset(DossierCarte + "/MontagnesFond.png");
            AssetDatabase.DeleteAsset(DossierMateriaux + "/MontagnesFond.mat");
            if (!poser) return;

            var source = jeu.terrainData;
            Vector3 origine = jeu.transform.position;
            int n = hauteurs.GetLength(0);
            float pasJeu = source.size.x / (n - 1), hMaxJeu = source.size.y;
            float SolAuBord(float x, float z)
            {
                int i = Mathf.Clamp(Mathf.RoundToInt((x - origine.x) / pasJeu), 0, n - 1), j = Mathf.Clamp(Mathf.RoundToInt((z - origine.z) / pasJeu), 0, n - 1);
                return hauteurs[j, i] * hMaxJeu + origine.y;
            }

            const int resolution = 513, resolutionSol = 512;
            const float cote = 2008f, hauteurTerrain = 640f;
            float pas = cote / (resolution - 1);
            var groupe = new GameObject(NomFondMontagnes);
            int numero = 0;
            var departs = new[] { -3000f, -1004f, 992f };
            for (int cz = 0; cz < 3; cz++)
                for (int cx = 0; cx < 3; cx++)
                {
                    if (cx == 1 && cz == 1) continue;
                    float x0 = departs[cx], z0 = departs[cz];
                    bool alpage = MontagneOuestPosee && cx == 0 && cz == 1;      // « Fond 3 » : l'alpage de l'ouest, où l'on montait
                    var hauts = new float[resolution, resolution];
                    var metres = new float[resolution, resolution];
                    for (int j = 0; j < resolution; j++)
                    {
                        float zLigne = z0 + j * pas;
                        float solBord = alpage ? SolBordAlpage(hauteurs, n, pasJeu, hMaxJeu, origine, zLigne) : 0f;
                        for (int i = 0; i < resolution; i++)
                        {
                            float x = x0 + i * pas, z = z0 + j * pas;
                            float dehors = new Vector2(Mathf.Max(Mathf.Abs(x) - 1000f, 0f), Mathf.Max(Mathf.Abs(z) - 1000f, 0f)).magnitude;
                            float h = SolAuBord(x, z) - 3f * (1f - Lisse(dehors / 6f))
                                + 300f * Lisse(dehors / 650f) * (0.45f + 0.55f * Cretes(x * 0.45f + 90f, z * 0.45f - 40f))
                                + 1.5f * DetailMontagne(x, z) * Lisse(dehors / 80f);
                            float wAlpage = alpage ? PoidsAlpage(x, z) : 0f;
                            // (le fond reste 3 m sous le terrain principal là où ils se recouvrent, comme ailleurs)
                            if (wAlpage > 0f) h = Mathf.Lerp(h, HauteurAlpage(x, z, solBord) - 3f * (1f - Lisse(dehors / 6f)), wAlpage);
                            metres[j, i] = h;
                            hauts[j, i] = Mathf.Clamp01((h - origine.y) / hauteurTerrain);
                        }
                    }
                    // Le fichier d'abord, comme pour le terrain principal : la peinture posée avant n'y serait pas gardée.
                    var donnees = new TerrainData();
                    AssetDatabase.CreateAsset(donnees, $"{DossierCarte}/Fond{numero}.asset");
                    donnees.heightmapResolution = resolution;
                    donnees.size = new Vector3(cote, hauteurTerrain, cote);
                    donnees.alphamapResolution = resolutionSol;
                    donnees.baseMapResolution = resolutionSol;
                    donnees.terrainLayers = source.terrainLayers;
                    donnees.SetHeights(0, 0, hauts);
                    PeindreFond(donnees, metres, x0, z0, pas);
                    donnees.SetBaseMapDirty();
                    EditorUtility.SetDirty(donnees);
                    AssetDatabase.SaveAssetIfDirty(donnees);
                    ControlerPeintureFond(donnees, numero);

                    var objet = Terrain.CreateTerrainGameObject(donnees);
                    objet.name = "Fond " + numero;
                    objet.transform.SetParent(groupe.transform, true);
                    objet.transform.position = new Vector3(x0, origine.y, z0);
                    // Le décor n'a pas de collision, sauf l'alpage : on y marche. Il est aussi dessiné plus finement (on le voit de près).
                    var collision = objet.GetComponent<TerrainCollider>();
                    if (collision && !alpage) Object.DestroyImmediate(collision);
                    var terrain = objet.GetComponent<Terrain>();
                    terrain.materialTemplate = jeu.materialTemplate;
                    terrain.heightmapPixelError = alpage ? 3f : 10f;
                    terrain.basemapDistance = jeu.basemapDistance;
                    terrain.drawTreesAndFoliage = false;
                    terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    terrain.allowAutoConnect = false;
                    numero++;
                }
        }

        // ───── La montagne de l'ouest (2026-11-07, Benjamin : « pouvoir monter dans les montagnes », grands terrains en hauteur) ─────
        // (Premier essai : un alpage de deux grands plateaux plats à 107 m, à 500-850 m derrière la route. Benjamin : « c'est beaucoup trop loin ! il faudrait
        // que tu fasses la montagne ici avec des reliefs ». Choix : la montagne commence dès l'intérieur de la vallée, en crêtes et combes.)
        // - Le pied, DANS la vallée (coin nord-ouest, de x -650 à la route x -960, à partir de z 220) : le sol monte jusqu'à PiedMontagneHaut m au bord de la
        //   route ; la route du tour monte avec (15 % au plus à l'ouest, 12 % au nord). Les prés le suivent, la ferme du nord-ouest et son étang sont mis en
        //   terrasse par AplanirPres et le creusement des étangs.
        // - Derrière la route (bande du terrain principal x -1000 à -960, et terrain de décor « Fond 3 », qui garde sa collision) : MontagneMontee m de plus
        //   sur MontagneLongueur m, avec des crêtes qui descendent vers la vallée et des combes entre elles (tous les EcartCretes m, ± AmplitudeCretes m) :
        //   simulé : combes 28 % en moyenne (95 % sous 48 %), crêtes 30 % (56 % au plus), le haut de 130 à 179 m (la neige commence vers 160 m).
        //   Au-delà, les montagnes reprennent ; les murs invisibles sont à MontagneLongueur m de la route.
        // RETIRÉE le 2026-11-08 (Benjamin : « une énorme pente, une montagne, tu avais agrandi la map, alors que je voulais simplement de la hauteur dans
        // cette partie-là ») : ni pied dans la vallée, ni montagne derrière la route, Fond 3 redevient un décor sans collision, le mur revient le long de la
        // route. La hauteur est maintenant dans les collines de la vallée (CollinesDeLOuest, 55 m). Le code reste : true la remet.
        const bool MontagneOuestPosee = false;
        const float MontagneFrontX = -650f, MontagneRouteX = -960f, MontagneFrontZ = 220f, PiedMontagneHaut = 30f, PiedFonduZ = 400f;
        const float MontagneMontee = 140f, MontagneLongueur = 600f, MontagneFonduFin = 200f, EcartCretes = 180f, AmplitudeCretes = 22f, AmplitudeCretesPied = 6f;
        const float MontagneZ0 = 110f, MontagneZ1 = 650f, MontagneFonduCotes = 150f;

        // ───── Le haut plateau de l'ouest (2026-11-08, Benjamin : « tout surélever », « une montagne sur un plateau », « un relief qui se lève ») ─────
        // Toute la vallée de l'ouest (scène x -960 à -330, z 100 à 660) monte de HauteurPlateauOuest m. Le flanc se lève côté Fox (à l'est) sur
        // LargeurFlancOuest m, à partir de x = FlancOuestBas (le bord de la vallée), un peu tordu (± 10 m) : environ 50 %, grimpable à cheval.
        // Les montagnes autour montent avec le plateau près de lui (sinon un mur au bord), de moins en moins au loin (FonduPlateauHors m, au-delà de
        // 100 m de la zone) : leurs sommets restent sous le plafond du terrain. Au sud de la vallée, la hausse s'efface sur FonduPlateauSud m (vers le
        // désert) ; près du bout du fleuve, sur FonduPlateauFleuve m (son lit reste sous son eau : il sort du pied du plateau).
        // Ajoutée en tout dernier au relief calculé (CalculerFinition) : la vallée aplanie, son relief, les montagnes, puis le plateau ; les collines,
        // les prés, les cours et les étangs se posent ensuite dessus. Le Ranch de la vallée (qui était sur le flanc) est monté au milieu du plateau,
        // le petit ranch du nord-est est retiré (ValleeDecor). Étape 2 : la route du tour en lacets sur le flanc.
        const float HauteurPlateauOuest = 100f, FlancOuestBas = -330f, LargeurFlancOuest = 200f;
        // (FonduPlateauFleuve : 180 m sur tout le fleuve jusqu'au 2026-11-08 après-midi ; mesuré : le coin sud-est du plateau tombait à 25 m au départ de
        // la montée du sud, et la clôture du pré du sud descendait une paroi de 626 %. Seule l'eau visible est protégée (plan x > FinVisibleFleuve :
        // au-delà, elle passe sous le sol), sur 100 m.)
        const float FonduPlateauSud = 200f, FonduPlateauHors = 400f, FonduPlateauFleuve = 100f, FinVisibleFleuve = -25f;
        static List<(Vector2, Vector2)> fleuvePlateau;

        // La part du flanc montée en ce point, sans les fondus : 0 au pied (à l'est), 1 sur le plateau. Sert aussi aux arbres (PeuplementArbres).
        static float MonteePlateauOuest(float x, float z)
        {
            float xTordu = x + 20f * (Mathf.PerlinNoise(z * 0.009f + 5f, 3.7f) - 0.5f);
            return Lisse((FlancOuestBas - xTordu) / LargeurFlancOuest);
        }

        static float PlateauOuest(float x, float z)
        {
            float monte = MonteePlateauOuest(x, z);
            if (monte <= 0f) return 0f;
            float sud = Lisse((z - (100f - FonduPlateauSud)) / FonduPlateauSud);
            float hors = 1f - Lisse((HorsZoneFinale(x, z) - 100f) / FonduPlateauHors);
            if (fleuvePlateau == null)
            {
                fleuvePlateau = new List<(Vector2, Vector2)>();
                for (int k = 0; k < FleuveCarte.Length - 1; k++)
                {
                    Vector2 a = FleuveCarte[k], b = FleuveCarte[k + 1];
                    if (a.x <= FinVisibleFleuve) break;
                    if (b.x < FinVisibleFleuve) b = Vector2.Lerp(a, b, (a.x - FinVisibleFleuve) / (a.x - b.x));
                    fleuvePlateau.Add((a, b));
                }
            }
            float fleuve = Lisse((DistanceTraces(new Vector2(x + DemiPlan, DemiPlan - z), fleuvePlateau) - 25f) / FonduPlateauFleuve);
            return HauteurPlateauOuest * monte * sud * hors * fleuve;
        }

        // Les deux montées de la route du tour sur le flanc (étape 2, 2026-11-08, choix de Benjamin : deux branches et un virage en épingle de chaque
        // côté, la boucle reste entière), tracées dans RoutesCarte ; toute la route du tour de la vallée est taillée ainsi (RouteDuTourOuest). La route suit le sol lissé et n'en est écartée que
        // là où sa pente dépasserait PenteMaxMontee (dans les virages, qui coupent le flanc) ; le sol se cale sur elle, à plat sur PlatMontee m de chaque
        // côté de l'axe, puis un talus d'autant plus large que l'écart est grand (TalusMonteePente au plus, entre TalusMontee et TalusMonteeMax m).
        // Entre deux branches proches, le sol prend la moyenne des deux (pondérée) au lieu de la plus proche : pas d'arête.
        // (Premier essai, vu par Benjamin : une pente parfaitement régulière du haut au bas, sans regarder le sol : jusqu'à 20 m de tranchée à parois
        // presque verticales (talus fixe de 20 m), « une montagne qui se sépare en deux », et des bosses là où la route passait au-dessus du sol.)
        // (PlatMontee : DemiLargeurRoute + 2 jusqu'au 2026-11-08 soir : le tracé arrondi du pack de routes s'écarte un peu de celui-ci, et le sol perçait
        // la chaussée dans les virages ; maintenant la chaussée, les bordures et une marge.)
        const float PlatMontee = DemiLargeurRoute + 4f, TalusMontee = 15f, TalusMonteeMax = 70f, TalusMonteePente = 0.6f, PenteMaxMontee = 0.21f;
        const float RemblaiMonteePente = 0.35f, RemblaiMonteeMax = 110f;

        // Les deux moitiés de la route du tour (RoutesCarte, celles qui partent de (-545, 110)) dans la vallée de l'ouest : leurs points jusqu'à la sortie
        // de la vallée (plan x 260 à l'est, y 420 au sud). [0] : par le nord (montée nord), [1] : par le sud (montée sud).
        static List<Vector2[]> RouteDuTourOuest()
        {
            var moities = new List<Vector2[]>();
            foreach (var trace in RoutesCarte)
            {
                if (trace.Length == 0 || trace[0] != new Vector2(-545, 110)) continue;
                var points = new List<Vector2>();
                foreach (var p in trace)
                {
                    if (p.x > 260f || p.y > 420f) break;
                    points.Add(p);
                }
                moities.Add(points.ToArray());
            }
            moities.Sort((a, b) => a[1].y.CompareTo(b[1].y));   // le nord (y plus petit) d'abord
            return moities;
        }

        // Les raccords des chemins sur la route du tour (lot 1 du 2026-11-08) : la route est taillée après les chemins, parfois plusieurs mètres plus
        // bas ou plus haut que leur bout (4,8 m, 41 à 47 % sur 5 m, au bout de la grande traversée). Chaque bout de chemin à moins de DistanceRaccord m
        // de la route est reposé en rampe régulière sur ses RampeRaccord derniers mètres, de la hauteur de la route à celle du sol plus loin.
        // Rend le nombre de raccords et le plus grand écart rattrapé (m).
        const float DistanceRaccord = 10f, RampeRaccord = 30f, PlatRaccord = 3f, TalusRaccord = 6f;

        static (int raccords, float plusGrand) RaccorderChemins(float[,] h, int n, float pas, float hMax, Vector3 origine, List<Vector2[]> chemins, List<Vector2[]> routes)
        {
            int I(float px) => Mathf.Clamp(Mathf.RoundToInt((px - DemiPlan - origine.x) / pas), 0, n - 1);
            int J(float py) => Mathf.Clamp(Mathf.RoundToInt((DemiPlan - py - origine.z) / pas), 0, n - 1);
            float Sol(Vector2 p) => h[J(p.y), I(p.x)] * hMax;
            var axesRoutes = new List<List<Vector2>>();
            foreach (var r in routes) axesRoutes.Add(AxeRouteKit(r));
            int raccords = 0;
            float plusGrand = 0f;
            foreach (var noeuds in chemins)
            {
                var axe = AxeVoieSud(noeuds);
                if (axe.Count < 4) continue;
                for (int bout = 0; bout < 2; bout++)
                {
                    // l'axe parcouru depuis ce bout
                    var depuis = new List<Vector2>(axe);
                    if (bout == 1) depuis.Reverse();
                    Vector2 fin = depuis[0], surRoute = fin;
                    float dMin = float.MaxValue;
                    foreach (var axeRoute in axesRoutes)
                        foreach (var q in axeRoute)
                        {
                            float d = Vector2.Distance(q, fin);
                            if (d < dMin) { dMin = d; surRoute = q; }
                        }
                    if (dMin > DistanceRaccord) continue;
                    float hRoute = Sol(surRoute);
                    // jusqu'où va la rampe, et la hauteur du sol là-bas
                    float s = 0f;
                    int kFin = depuis.Count - 1;
                    for (int k = 1; k < depuis.Count; k++)
                    {
                        s += Vector2.Distance(depuis[k - 1], depuis[k]);
                        if (s >= RampeRaccord) { kFin = k; break; }
                    }
                    float longueur = Mathf.Max(s, 1f), hLoin = Sol(depuis[kFin]);
                    plusGrand = Mathf.Max(plusGrand, Mathf.Abs(Sol(fin) - hRoute));
                    raccords++;
                    int rayon = Mathf.CeilToInt((PlatRaccord + TalusRaccord) / pas);
                    var poids = new Dictionary<(int, int), (float w, float cible)>();
                    float abscisse = 0f;
                    for (int k = 0; k <= kFin; k++)
                    {
                        if (k > 0) abscisse += Vector2.Distance(depuis[k - 1], depuis[k]);
                        float voulu = Mathf.Lerp(hRoute, hLoin, abscisse / longueur);
                        // vers le bout lointain, la rampe se fond dans le chemin tel qu'il est
                        float fondu = 1f - Lisse((abscisse - (longueur - 8f)) / 8f);
                        int ci = I(depuis[k].x), cj = J(depuis[k].y);
                        for (int j = Mathf.Max(0, cj - rayon); j <= Mathf.Min(n - 1, cj + rayon); j++)
                            for (int i = Mathf.Max(0, ci - rayon); i <= Mathf.Min(n - 1, ci + rayon); i++)
                            {
                                float d = new Vector2((i - ci) * pas, (j - cj) * pas).magnitude;
                                float w = (1f - Lisse((d - PlatRaccord) / TalusRaccord)) * fondu;
                                if (w <= 0f) continue;
                                if (poids.TryGetValue((j, i), out var avant) && avant.w >= w) continue;
                                poids[(j, i)] = (w, voulu);
                            }
                    }
                    foreach (var kv in poids)
                    {
                        var (j, i) = kv.Key;
                        h[j, i] = Mathf.Lerp(h[j, i], kv.Value.cible / hMax, kv.Value.w);
                    }
                }
            }
            return (raccords, plusGrand);
        }

        // Rend la pente moyenne et la pente la plus forte de la montée (%), et le plus grand écart route-sol (m).
        // La courbe d'une route telle que le pack la pose (angles arrondis, CheminArrondiKit), un point tous les 2 m, en coordonnées du plan.
        // (Lot 1 du 2026-11-08, audit des chemins : le sol était taillé le long de AxeVoieSud, une autre courbe, jusqu'à 15,7 m de la chaussée :
        // d'où des bosses sur le plateau et une plongée de 47 % au coin (81, -215), que le relevé des bosses, sur la même mauvaise courbe, ne voyait pas.)
        static List<Vector2> AxeRouteKit(Vector2[] noeuds) => CheminArrondiKit(new List<Vector2>(noeuds)).Reechantillonne(2f).points;

        static (float moyenne, float plusForte, float ecart) TaillerMontee(float[,] h, int n, float pas, float hMax, Vector3 origine, Vector2[] noeuds)
        {
            var axe = AxeRouteKit(noeuds);
            int c = axe.Count;
            int I(float px) => Mathf.Clamp(Mathf.RoundToInt((px - DemiPlan - origine.x) / pas), 0, n - 1);
            int J(float py) => Mathf.Clamp(Mathf.RoundToInt((DemiPlan - py - origine.z) / pas), 0, n - 1);
            var ds = new float[c];
            for (int k = 1; k < c; k++) ds[k] = Vector2.Distance(axe[k - 1], axe[k]);

            // le sol sous l'axe, lissé (± 10 points, environ 20 m, trois fois)
            var sol = new float[c];
            for (int k = 0; k < c; k++) sol[k] = h[J(axe[k].y), I(axe[k].x)] * hMax;
            var profil = (float[])sol.Clone();
            var tampon = new float[c];
            for (int passe = 0; passe < 3; passe++)
            {
                for (int k = 0; k < c; k++)
                {
                    float somme = 0f;
                    int compte = 0;
                    for (int m = Mathf.Max(0, k - 10); m <= Mathf.Min(c - 1, k + 10); m++) { somme += profil[m]; compte++; }
                    tampon[k] = somme / compte;
                }
                System.Array.Copy(tampon, profil, c);
            }
            // les deux bouts restent sur le sol ; la pente est limitée dans les deux sens jusqu'à ce que tout tienne
            profil[0] = sol[0];
            profil[c - 1] = sol[c - 1];
            for (int tour = 0; tour < 60; tour++)
            {
                for (int k = 1; k < c - 1; k++) profil[k] = Mathf.Clamp(profil[k], profil[k - 1] - PenteMaxMontee * ds[k], profil[k - 1] + PenteMaxMontee * ds[k]);
                for (int k = c - 2; k > 0; k--) profil[k] = Mathf.Clamp(profil[k], profil[k + 1] - PenteMaxMontee * ds[k + 1], profil[k + 1] + PenteMaxMontee * ds[k + 1]);
            }

            // le sol se cale sur la route : sous la chaussée (PlatMontee de l'axe), exactement à sa hauteur, plat en travers (le point d'axe le plus
            // proche) ; au-delà, talus selon l'écart, cibles moyennées (poids au cube) entre branches proches
            var somme3 = new float[n, n];
            var poids3 = new float[n, n];
            var poidsMax = new float[n, n];
            var plusPres = new float[n, n];
            var sousRoute = new float[n, n];
            int jMin = n, jMax = 0, iMin = n, iMax = 0;
            float ecartMax = 0f;
            for (int k = 0; k < c; k++)
            {
                float ecart = Mathf.Abs(sol[k] - profil[k]);
                ecartMax = Mathf.Max(ecartMax, ecart);
                // route au-dessus du sol : le terrain monte jusqu'à elle par un large remblai (Benjamin : « surélève cette petite montée, c'est encore trop bas »)
                float talus = profil[k] > sol[k] ? Mathf.Clamp(ecart / RemblaiMonteePente, TalusMontee, RemblaiMonteeMax)
                                                 : Mathf.Clamp(ecart / TalusMonteePente, TalusMontee, TalusMonteeMax);
                int rayon = Mathf.CeilToInt((PlatMontee + talus) / pas);
                int ci = I(axe[k].x), cj = J(axe[k].y);
                for (int j = Mathf.Max(0, cj - rayon); j <= Mathf.Min(n - 1, cj + rayon); j++)
                    for (int i = Mathf.Max(0, ci - rayon); i <= Mathf.Min(n - 1, ci + rayon); i++)
                    {
                        float d = new Vector2((i - ci) * pas, (j - cj) * pas).magnitude;
                        float w = 1f - Lisse((d - PlatMontee) / talus);
                        if (w <= 0f) continue;
                        if (d < PlatMontee && (plusPres[j, i] == 0f || d + 0.001f < plusPres[j, i]))
                        {
                            plusPres[j, i] = d + 0.001f;
                            sousRoute[j, i] = profil[k];
                        }
                        float w3 = w * w * w;
                        somme3[j, i] += w3 * profil[k];
                        poids3[j, i] += w3;
                        if (w > poidsMax[j, i]) poidsMax[j, i] = w;
                        jMin = Mathf.Min(jMin, j); jMax = Mathf.Max(jMax, j); iMin = Mathf.Min(iMin, i); iMax = Mathf.Max(iMax, i);
                    }
            }
            for (int j = jMin; j <= jMax; j++)
                for (int i = iMin; i <= iMax; i++)
                    if (plusPres[j, i] > 0f) h[j, i] = sousRoute[j, i] / hMax;
                    else if (poidsMax[j, i] > 0f) h[j, i] = Mathf.Lerp(h[j, i], somme3[j, i] / poids3[j, i] / hMax, poidsMax[j, i]);

            float total = 0f, plusForte = 0f;
            for (int k = 1; k < c; k++)
            {
                total += ds[k];
                if (ds[k] > 0.01f) plusForte = Mathf.Max(plusForte, Mathf.Abs(profil[k] - profil[k - 1]) / ds[k]);
            }
            return (100f * (profil[0] - profil[c - 1]) / Mathf.Max(total, 1f), 100f * plusForte, ecartMax);
        }

        // De la terre peinte (le relief ne change pas) au bout de l'allée des Fox et devant l'entrée de leur domaine (2026-11-08, Benjamin : « sur la fin
        // de la route, des petites poussières, de la terre », « devant l'entrée du clan des Fox, de la terre, pour faire plus réel » : l'asphalte finissait
        // net sur l'herbe). Des plaques aux bords irréguliers, et de la poussière éparse le long des derniers mètres de l'allée.
        // (Le portail est au milieu du côté nord du domaine, plan (165, 95) : le domaine va de (105, 95) à (195, 150). Premier essai : la plaque
        // « devant l'entrée » en (120, 58), pris pour le portail, tombait à côté.) La plaque du bout : devant le portail, côté allée ; celle de
        // l'entrée : juste derrière, dans le domaine.
        // (Depuis que l'allée est un chemin de terre, il ne reste que les deux plaques, plus petites : elles élargissent la terre au portail.)
        static readonly Vector2 BoutAlleeFox = new Vector2(166, 88), AvantBoutAlleeFox = new Vector2(198, 75), EntreeFox = new Vector2(165, 101);
        const float RayonTerreBoutFox = 8f, RayonTerreEntreeFox = 6f, LongueurPoussiereFox = 0f;

        static void PeindreTerreFox(TerrainData donnees, Vector3 origine)
        {
            var noms = donnees.terrainLayers;
            int terre = -1;
            for (int l = 0; l < noms.Length; l++)
                if (noms[l] && noms[l].name == "Terre") terre = l;
            if (terre < 0) return;
            int a = donnees.alphamapResolution, couches = donnees.alphamapLayers;
            float pasA = donnees.size.x / a;
            // la zone : de l'entrée au début de la poussière, avec une marge
            float xMin = Mathf.Min(EntreeFox.x, BoutAlleeFox.x) - 25f, xMax = AvantBoutAlleeFox.x + 25f;
            float yMin = Mathf.Min(EntreeFox.y, AvantBoutAlleeFox.y) - 25f, yMax = BoutAlleeFox.y + 25f;
            int ax0 = Mathf.Clamp(Mathf.FloorToInt((xMin - DemiPlan - origine.x) / pasA), 0, a - 1), ax1 = Mathf.Clamp(Mathf.CeilToInt((xMax - DemiPlan - origine.x) / pasA), 0, a - 1);
            int ay0 = Mathf.Clamp(Mathf.FloorToInt((DemiPlan - yMax - origine.z) / pasA), 0, a - 1), ay1 = Mathf.Clamp(Mathf.CeilToInt((DemiPlan - yMin - origine.z) / pasA), 0, a - 1);
            int largeur = ax1 - ax0 + 1, hauteur = ay1 - ay0 + 1;
            var cartes = donnees.GetAlphamaps(ax0, ay0, largeur, hauteur);
            Vector2 dirAllee = (BoutAlleeFox - AvantBoutAlleeFox).normalized;
            for (int j = 0; j < hauteur; j++)
                for (int i = 0; i < largeur; i++)
                {
                    float x = origine.x + (ax0 + i + 0.5f) * pasA, z = origine.z + (ay0 + j + 0.5f) * pasA;
                    var p = new Vector2(x + DemiPlan, DemiPlan - z);
                    float bord = (Mathf.PerlinNoise(x * 0.18f + 7f, z * 0.18f + 3f) - 0.5f) * 6f;          // le contour irrégulier
                    float grain = Mathf.PerlinNoise(x * 0.55f + 41f, z * 0.55f + 13f);                     // la poussière éparse
                    float bout = 1f - Lisse((Vector2.Distance(p, BoutAlleeFox) + bord - RayonTerreBoutFox) / 5f);
                    float entree = 1f - Lisse((Vector2.Distance(p, EntreeFox) + bord - RayonTerreEntreeFox) / 4f);
                    // le long des derniers mètres de l'allée, sur ses bords : de plus en plus vers le bout, par taches
                    float le = Vector2.Dot(p - AvantBoutAlleeFox, dirAllee), travers = Mathf.Abs(Vector2.Dot(p - AvantBoutAlleeFox, new Vector2(-dirAllee.y, dirAllee.x)));
                    float versBout = Lisse((le - (Vector2.Distance(AvantBoutAlleeFox, BoutAlleeFox) - LongueurPoussiereFox)) / LongueurPoussiereFox) * (le < Vector2.Distance(AvantBoutAlleeFox, BoutAlleeFox) + 2f ? 1f : 0f);
                    float poussiere = LongueurPoussiereFox <= 0f ? 0f : versBout * (1f - Lisse((travers - 6f) / 4f)) * Lisse((grain - 0.42f) / 0.16f) * 0.75f;
                    float w = Mathf.Clamp01(Mathf.Max(Mathf.Max(bout, entree) * 0.92f, poussiere));
                    if (w <= 0.01f) continue;
                    for (int l = 0; l < couches; l++) cartes[j, i, l] = Mathf.Lerp(cartes[j, i, l], l == terre ? 1f : 0f, w);
                }
            donnees.SetAlphamaps(ax0, ay0, cartes);
        }

        // Le relevé des bosses (2026-11-08, Benjamin : « il ne faut pas qu'il y ait des petites bosses comme ça random, revérifie tout ») : le long de la
        // route du tour dans la vallée de l'ouest et de chaque chemin, l'écart entre le sol et sa moyenne sur ± 16 m ; les pires dans la console.
        // Au-delà de SeuilBosse m, c'est une bosse qui se voit en roulant.
        const float SeuilBosse = 0.8f;

        static void ReleverBosses(float[,] h, int n, float pas, float hMax, Vector3 origine, List<Vector2[]> chemins)
        {
            var voies = new List<(string nom, Vector2[] noeuds, bool route)>();
            foreach (var trace in RoutesCarte)
                if (trace.Length > 0 && trace[0] == new Vector2(-545, 110)) voies.Add(("route du tour", trace, true));
            for (int k = 0; k < chemins.Count; k++) voies.Add(($"chemin {k}", chemins[k], false));
            var bosses = new List<(float ecart, string nom, Vector2 p)>();
            int compte = 0;
            foreach (var (nom, noeuds, route) in voies)
            {
                // chaque voie sur la courbe où elle est vraiment posée : celle du pack pour une route, AxeVoieSud pour un chemin
                var axe = route ? AxeRouteKit(noeuds) : AxeVoieSud(noeuds);
                var sol = new float[axe.Count];
                for (int k = 0; k < axe.Count; k++)
                {
                    int i = Mathf.Clamp(Mathf.RoundToInt((axe[k].x - DemiPlan - origine.x) / pas), 0, n - 1), j = Mathf.Clamp(Mathf.RoundToInt((DemiPlan - axe[k].y - origine.z) / pas), 0, n - 1);
                    sol[k] = h[j, i] * hMax;
                }
                for (int k = 8; k < axe.Count - 8; k++)
                {
                    if (axe[k].x > 260f) continue;   // la vallée de l'ouest et le pied du plateau seulement
                    float somme = 0f;
                    for (int m = k - 8; m <= k + 8; m++) somme += sol[m];
                    float ecart = sol[k] - somme / 17f;
                    if (Mathf.Abs(ecart) <= SeuilBosse) continue;
                    compte++;
                    bosses.Add((ecart, nom, axe[k]));
                }
            }
            bosses.Sort((a, b) => Mathf.Abs(b.ecart).CompareTo(Mathf.Abs(a.ecart)));
            var pires = new List<string>();
            var dejaVues = new List<Vector2>();
            foreach (var b in bosses)
            {
                if (dejaVues.Exists(v => Vector2.Distance(v, b.p) < 30f)) continue;
                dejaVues.Add(b.p);
                pires.Add($"{b.nom} ({b.p.x:0}, {b.p.y:0}) {(b.ecart > 0 ? "bosse" : "creux")} {Mathf.Abs(b.ecart):0.0} m");
                if (pires.Count == 8) break;
            }
            Debug.Log(compte == 0 ? $"Ranch : bosses le long des routes et chemins de l'ouest : aucune au-delà de {SeuilBosse} m."
                : $"Ranch : bosses le long des routes et chemins de l'ouest : {compte} points au-delà de {SeuilBosse} m ; les pires : {string.Join(" ; ", pires)}.");
        }

        static float PiedMontagne(float x, float z) =>
            PiedMontagneHaut * Lisse((MontagneFrontX - x) / (MontagneFrontX - MontagneRouteX)) * Lisse((z - MontagneFrontZ) / PiedFonduZ);

        // 1 sur une crête, 0 au fond d'une combe (scène x, z) ; les crêtes descendent vers la vallée, un peu tordues.
        static float CreteMontagne(float x, float z)
        {
            float gauchi = 30f * Mathf.Sin(x * 0.011f + z * 0.004f) + 15f * Mathf.Sin(x * 0.004f - z * 0.013f + 1f);
            return Mathf.Pow(0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * (z + gauchi) / EcartCretes), 1.3f);
        }

        // Ce que le pied ajoute au sol de la vallée (avant la route).
        static float AjoutPiedMontagne(float x, float z)
        {
            if (!MontagneOuestPosee || x <= MontagneRouteX) return 0f;
            float pied = PiedMontagne(x, z);
            return pied <= 0f ? 0f : pied + AmplitudeCretesPied * pied / PiedMontagneHaut * (CreteMontagne(x, z) - 0.6f);
        }

        // Derrière la route : 0 hors de la montagne où l'on monte, 1 dessus.
        static float PoidsAlpage(float x, float z)
        {
            float d = MontagneRouteX - x;
            if (!MontagneOuestPosee || d <= 0f) return 0f;
            return (1f - Lisse((d - MontagneLongueur) / MontagneFonduFin))
                * Lisse((z - (MontagneZ0 - MontagneFonduCotes)) / MontagneFonduCotes) * Lisse((MontagneZ1 + MontagneFonduCotes - z) / MontagneFonduCotes);
        }

        // La hauteur voulue derrière la route (m) : le sol au bord de la route (sans le pied), le pied, la montée, les crêtes et les combes.
        static float HauteurAlpage(float x, float z, float solBord)
        {
            float d = Mathf.Max(0f, MontagneRouteX - x), piedRoute = PiedMontagne(MontagneRouteX, z);
            float a0 = AmplitudeCretesPied * piedRoute / PiedMontagneHaut, amplitude = a0 + (AmplitudeCretes - a0) * Lisse(d / 250f);
            return solBord + piedRoute + amplitude * (CreteMontagne(x, z) - 0.6f) + MontagneMontee * Lisse(d / MontagneLongueur);
        }

        // Le sol de la vallée au bord de la route en face de z (moyenne sur ± 25 m), sans le pied de la montagne (lu sur le terrain final).
        static float SolBordAlpage(float[,] h, int n, float pas, float hMax, Vector3 origine, float z)
        {
            float somme = 0f;
            int compte = 0, i = Mathf.Clamp(Mathf.RoundToInt((MontagneRouteX + 5f - origine.x) / pas), 0, n - 1);
            float x = origine.x + i * pas;
            for (float dz = -25f; dz <= 25f; dz += 5f)
            {
                int j = Mathf.Clamp(Mathf.RoundToInt((z + dz - origine.z) / pas), 0, n - 1);
                somme += h[j, i] * hMax + origine.y - AjoutPiedMontagne(x, origine.z + j * pas);
                compte++;
            }
            return somme / compte;
        }

        // Sur le terrain principal, AVANT les prés et les étangs : le pied dans la vallée, puis la bande derrière la route.
        static void PoserMontagneOuest(float[,] h, int n, float pas, float hMax, Vector3 origine)
        {
            if (!MontagneOuestPosee) return;
            int i1 = Mathf.Clamp(Mathf.CeilToInt((MontagneFrontX - origine.x) / pas), 0, n - 1);
            int j0 = Mathf.Clamp(Mathf.FloorToInt((MontagneZ0 - MontagneFonduCotes - origine.z) / pas), 0, n - 1);
            int iRoute = Mathf.Clamp(Mathf.RoundToInt((MontagneRouteX + 5f - origine.x) / pas), 0, n - 1);
            // le sol au bord de la route, lu AVANT d'y ajouter le pied (moyenne sur ± 25 m)
            var solBord = new float[n];
            for (int j = j0; j < n; j++)
            {
                float somme = 0f;
                int compte = 0;
                for (int dj = -25; dj <= 25; dj += 5)
                {
                    int jj = Mathf.Clamp(j + Mathf.RoundToInt(dj / pas), 0, n - 1);
                    somme += h[jj, iRoute] * hMax + origine.y;
                    compte++;
                }
                solBord[j] = somme / compte;
            }
            float plusHaut = 0f;
            for (int j = j0; j < n; j++)
            {
                float z = origine.z + j * pas;
                for (int i = 0; i <= i1; i++)
                {
                    float x = origine.x + i * pas, actuel = h[j, i] * hMax + origine.y, voulu = actuel;
                    if (x > MontagneRouteX) voulu = actuel + AjoutPiedMontagne(x, z);
                    else
                    {
                        float w = PoidsAlpage(x, z);
                        if (w > 0f) voulu = Mathf.Lerp(actuel, HauteurAlpage(x, z, solBord[j]), w);
                    }
                    if (voulu == actuel) continue;
                    h[j, i] = Mathf.Clamp01((voulu - origine.y) / hMax);
                    plusHaut = Mathf.Max(plusHaut, voulu);
                }
            }
            Debug.Log($"Ranch : montagne de l'ouest posée (pied dans la vallée, bande derrière la route), jusqu'à {plusHaut:0} m sur le terrain principal.");
        }

        // Relit ce qui est enregistré : la première couche (l'herbe) ne doit pas dominer un terrain de roche et de neige.
        static void ControlerPeintureFond(TerrainData donnees, int numero)
        {
            int a = donnees.alphamapResolution, couches = donnees.alphamapLayers;
            var cartes = donnees.GetAlphamaps(0, 0, a, a);
            var parts = new float[couches];
            for (int j = 0; j < a; j += 8)
                for (int i = 0; i < a; i += 8)
                    for (int l = 0; l < couches; l++) parts[l] += cartes[j, i, l];
            float total = 0f;
            foreach (float p in parts) total += p;
            var texte = new List<string>();
            for (int l = 0; l < couches; l++)
                if (parts[l] / total > 0.01f) texte.Add($"{donnees.terrainLayers[l].name} {100f * parts[l] / total:0} %");
            Debug.Log($"Ranch : terrain de fond {numero} : {string.Join(", ", texte)}.");
        }

        // Les mêmes règles que les montagnes proches : la neige avec l'altitude, par plaques ; la roche ailleurs, rouge côté désert.
        static void PeindreFond(TerrainData donnees, float[,] metres, float x0, float z0, float pas)
        {
            var noms = donnees.terrainLayers;
            int couches = donnees.alphamapLayers, a = donnees.alphamapResolution, n = metres.GetLength(0);
            int neige = -1, roche = -1, rouge = -1, herbe = -1, seche = -1;
            for (int l = 0; l < noms.Length; l++)
            {
                if (!noms[l]) continue;
                if (noms[l].name == "Neige") neige = l;
                else if (noms[l].name == "Roche") roche = l;
                else if (noms[l].name == "RocheRouge") rouge = l;
                else if (noms[l].name == "Herbe") herbe = l;
                else if (noms[l].name == "HerbeSeche") seche = l;
            }
            if (neige < 0 || roche < 0 || rouge < 0) return;
            var cartes = new float[a, a, couches];
            float pasA = donnees.size.x / a;
            for (int j = 0; j < a; j++)
                for (int i = 0; i < a; i++)
                {
                    float x = x0 + (i + 0.5f) * pasA, z = z0 + (j + 0.5f) * pasA;
                    int hi = Mathf.Clamp(Mathf.RoundToInt((x - x0) / pas), 1, n - 2), hj = Mathf.Clamp(Mathf.RoundToInt((z - z0) / pas), 1, n - 2);
                    float h = metres[hj, hi], dx = (metres[hj, hi + 1] - metres[hj, hi - 1]) / (2f * pas), dz = (metres[hj + 1, hi] - metres[hj - 1, hi]) / (2f * pas);
                    float pente = Mathf.Sqrt(dx * dx + dz * dz), bruit = Mathf.PerlinNoise(x * 0.02f + 5f, z * 0.02f + 77f);
                    float plaques = Mathf.PerlinNoise(x * 0.012f + 31f, z * 0.012f + 9f) + (h - 330f) / 260f;
                    float blanc = Lisse((h - (160f + 40f * bruit)) / 30f) * (1f - Lisse((pente - 0.6f) / 0.4f)) * Lisse((plaques - 0.42f) / 0.14f);
                    float pierre = 1f - blanc, desert = PartDesert(Mathf.Clamp(x, -1000f, 1000f), Mathf.Clamp(z, -1000f, 1000f));
                    // L'alpage : de l'herbe, sèche ou verte par plaques, là où la pente le permet (la roche reste sur les pentes fortes).
                    float pre = herbe >= 0 && seche >= 0 ? PoidsAlpage(x, z) * (1f - Lisse((pente - 0.4f) / 0.25f)) : 0f;
                    cartes[j, i, neige] = blanc * (1f - pre);
                    cartes[j, i, roche] = pierre * (1f - desert) * (1f - pre);
                    cartes[j, i, rouge] = pierre * desert * (1f - pre);
                    if (pre > 0f)
                    {
                        float vert = Lisse((Mathf.PerlinNoise(x * 0.01f + 41f, z * 0.01f + 3f) - 0.35f) / 0.3f);
                        cartes[j, i, herbe] += pre * vert;
                        cartes[j, i, seche] += pre * (1f - vert);
                    }
                }
            donnees.SetAlphamaps(0, 0, cartes);
        }

        // Le décor ajouté ne bouge jamais : statique, Unity regroupe ses dessins.
        static void RendreStatique(Transform racine)
        {
            if (!racine) return;
            foreach (var t in racine.GetComponentsInChildren<Transform>(true))
            {
                var drapeaux = GameObjectUtility.GetStaticEditorFlags(t.gameObject) | StaticEditorFlags.OccludeeStatic;
                // Jamais un arbre (2026-11-08) : fusionné par le regroupement statique, son vent part à des kilomètres (Sapin.shader, DisableBatching).
                var racineModele = PrefabUtility.GetOutermostPrefabInstanceRoot(t.gameObject);
                if (racineModele && EstUnArbre(racineModele)) drapeaux &= ~StaticEditorFlags.BatchingStatic;
                else drapeaux |= StaticEditorFlags.BatchingStatic;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, drapeaux);
            }
        }

        internal static string AppliquerFinition(bool poser)
        {
            var objet = GameObject.Find("Relief");
            var terrain = objet ? objet.GetComponent<Terrain>() : null;
            if (!terrain) return "Pas de terrain « Relief » dans la scène ouverte : ouvre CartePrincipale.";
            string chemin = CheminSauvegardeSud(BaseReliefFinition), cheminSol = CheminSauvegardeSud(BaseSolFinition);
            if (!poser && !File.Exists(chemin)) return "La vallée de l'ouest n'est pas posée.";

            var donnees = terrain.terrainData;
            int n = donnees.heightmapResolution;
            float pas = donnees.size.x / (n - 1), hMax = donnees.size.y;
            Vector3 origine = terrain.transform.position;

            // La peinture est gardée en entier par PeindreMontagnes (BaseSolMontagnes).
            if (File.Exists(cheminSol)) File.Delete(cheminSol);
            float[,] base_;
            if (File.Exists(chemin))
            {
                base_ = new float[n, n];
                using (var lecteur = new BinaryReader(new BufferedStream(File.OpenRead(chemin))))
                    for (int j = 0; j < n; j++)
                        for (int i = 0; i < n; i++) base_[j, i] = lecteur.ReadSingle();
            }
            else
            {
                base_ = donnees.GetHeights(0, 0, n, n);
                using (var ecrivain = new BinaryWriter(new BufferedStream(File.Create(chemin))))
                    for (int j = 0; j < n; j++)
                        for (int i = 0; i < n; i++) ecrivain.Write(base_[j, i]);
            }

            float[,] nouvelles = base_;
            var voies = new List<List<Vector2>>();
            var niveaux = new float[EtangsOuest.Length];
            string chiffres = "";
            if (poser)
            {
                nouvelles = CalculerFinition(base_, n, pas, hMax, origine, voies, niveaux, out chiffres);
            }

            var objets = ObjetsSurLeSolDe(-1000f, 1500f, -700f, 1500f);
            var ancienSol = new float[objets.Count];
            for (int k = 0; k < objets.Count; k++) ancienSol[k] = terrain.SampleHeight(objets[k].position);
            donnees.SetHeights(0, 0, nouvelles);
            terrain.Flush();
            RecalerRanchSud(terrain);
            // L'eau du lac monte avec le plateau.
            var lieuxEau = GameObject.Find("Lieux");
            var eauRanch = lieuxEau ? lieuxEau.transform.Find(NomEauRanch) : null;
            if (eauRanch)
            {
                GameObjectUtility.SetStaticEditorFlags(eauRanch.gameObject, 0);
                eauRanch.position = new Vector3(eauRanch.position.x, poser ? HaussePlateauRanch(LacX, LacY) : 0f, eauRanch.position.z);
            }
            int caches = 0;
            for (int k = 0; k < objets.Count; k++)
            {
                var t = objets[k];
                Vector3 position = t.position;
                position.y += terrain.SampleHeight(position) - ancienSol[k];
                t.position = position;
                if (t.name.EndsWith(SuffixeCacheOuest))
                {
                    t.name = t.name.Substring(0, t.name.Length - SuffixeCacheOuest.Length);
                    t.gameObject.SetActive(true);
                }
                if (!poser || !t.gameObject.activeSelf) continue;
                float px = position.x + DemiPlan, py = DemiPlan - position.z;
                if (BoucheLaVue(terrain, position, px, py))
                {
                    t.name += SuffixeCacheOuest;
                    t.gameObject.SetActive(false);
                    caches++;
                    continue;
                }
                if (px > VallonX1 || py > VallonY1) continue;
                bool gene = DistanceTerrainOuest(px, py) < 3f;
                foreach (var e in EtangsOuest) gene |= DistanceEtang(px, py, position.x, position.z, e) < 1.4f;
                var plan = new Vector2(px, py);
                foreach (var axe in voies)
                    for (int m = 0; m < axe.Count && !gene; m += 2) gene = Vector2.Distance(axe[m], plan) < 6f;
                if (!gene) continue;
                t.name += SuffixeCacheOuest;
                t.gameObject.SetActive(false);
                caches++;
            }

            var lieux = GameObject.Find("Lieux");
            if (lieux)
            {
                var ancien = lieux.transform.Find(NomGroupeOuest);
                if (ancien) Object.DestroyImmediate(ancien.gameObject);
            }
            if (poser)
            {
                PeindreMontagnes(donnees, origine, nouvelles);
                PeindrePrairie(donnees, origine, nouvelles);
                PeindreVoiesDesert(donnees, origine, voies);
                PeindreTerreFox(donnees, origine);
                if (lieux)
                {
                    PoserEquipementsOuest(terrain, lieux.transform, niveaux);
                    PoserDecorVallee(terrain, lieux.transform, voies);
                    CacherTerrainG(lieux.transform, true);
                }
                var decor = GameObject.Find(NomDecorDesert);
                if (decor) RendreStatique(decor.transform);
                if (lieux)
                    foreach (string nom in new[] { NomGroupeOuest, NomHameau, NomEauRanch })
                        RendreStatique(lieux.transform.Find(nom));
            }
            else
            {
                RendreSolMontagnes(donnees);
                OublierSolPrairie();
                if (lieux)
                {
                    PoserDecorVallee(terrain, lieux.transform, null);
                    CacherTerrainG(lieux.transform, false);
                }
                File.Delete(chemin);
            }
            PoserLimitesFinales(poser);
            PoserFondMontagnes(poser, terrain, nouvelles);
            // La route du tour a changé de tracé : ses tuiles sont refaites sur le sol final.
            if (poser) RefaireRoutesKit();
            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            float yT = origine.y;
            string plateau = $" Grand ranch : {terrain.SampleHeight(Plan(685f, 1010f)) + yT:0} à {terrain.SampleHeight(Plan(685f, 1130f)) + yT:0} m ; lac à {terrain.SampleHeight(Plan(700f, 1062f)) + yT:0} m.";
            string bilan = poser ? chiffres + plateau + $" {objets.Count} objets recalés, {caches} cachés." : "Vallée de l'ouest retirée : le relief d'avant est remis.";
            Debug.Log("Ranch : " + bilan);
            return bilan;
        }

        // La copie complète avant chaque bouton de la fenêtre « Relief de la carte » (2026-11-17, audit : ils écrasaient le relief sans copie) :
        // Relief.asset (hauteurs, peinture du sol, herbe peinte) et le fichier de la scène tel qu'il est enregistré, dans
        // Sauvegardes/Avant-passe-relief_<date>/ (les 5 dernières gardées). La peinture du sol n'a pas de « retouches » remises comme le
        // relief : cette copie est sa seule protection. Rend null (et le refus) si la copie n'a pas pu se faire : la passe ne se fait pas.
        static string CopieAvantPasse(out string refus)
        {
            refus = null;
            var terrain = TerrainDeLaCarte();
            if (!terrain)
            {
                refus = "Pas de terrain « Relief » dans la scène ouverte : ouvre CartePrincipale. Rien n'est fait.";
                return null;
            }
            // La copie prend le fichier de la scène tel qu'il est enregistré (2026-11-17, relecture) : des changements non enregistrés n'y
            // seraient pas. On le dit, et on propose d'enregistrer d'abord (en batch : on continue, avec un avertissement).
            var scene = terrain.gameObject.scene;
            if (string.IsNullOrEmpty(scene.path) || scene.isDirty)
            {
                string message = string.IsNullOrEmpty(scene.path)
                    ? "La scène n'a jamais été enregistrée : la copie ne la contiendra pas (seulement le relief)."
                    : "La scène a des changements non enregistrés : la copie ne les contiendra pas.";
                if (Application.isBatchMode) Debug.LogWarning("Ranch : " + message);
                else
                {
                    int choix = EditorUtility.DisplayDialogComplex("Copie avant la passe", message + " Enregistrer d'abord ?",
                                                                  "Enregistrer", "Annuler", "Continuer");
                    if (choix == 1)
                    {
                        refus = "Annulé : rien n'est fait.";
                        return null;
                    }
                    if (choix == 0 && !EditorSceneManager.SaveScene(scene))
                    {
                        refus = "La scène n'a pas été enregistrée : rien n'est fait.";
                        return null;
                    }
                }
            }
            string relief = AssetDatabase.GetAssetPath(terrain.terrainData), dossier = null;
            try { dossier = SauvegardeAvant.Faire("passe-relief", relief, scene.path); }
            catch (System.Exception e) { Debug.LogException(e); }
            if (dossier == null || !File.Exists(Path.Combine(dossier, Path.GetFileName(relief))))
            {
                refus = "La copie du relief n'a pas pu se faire (voir la console) : rien n'est fait.";
                Debug.LogError("Ranch : " + refus);
                return null;
            }
            return dossier;
        }

        // Tout en un clic : retire ce qui est posé (vallée, puis gorge et tunnel), repose la gorge, puis la vallée et les montagnes.
        internal static string RefaireGorgeEtMontagnes()
        {
            string copie = CopieAvantPasse(out string refus);
            if (copie == null) return refus;
            string bilan;
            try
            {
                bilan = AvecRetouches(() =>
                {
                    if (File.Exists(CheminSauvegardeSud(BaseReliefFinition))) AppliquerFinition(false);
                    if (File.Exists(CheminSauvegardeSud(BaseReliefTunnel))) AppliquerTunnel(false);
                    AppliquerTunnel(true);
                    return AppliquerFinition(true);
                }, herbe: true);
                PasserALaNature(UnityEngine.SceneManagement.SceneManager.GetActiveScene());   // ces passes replantent de l'ancien décor
                Debug.Log("Ranch : " + PoserAgenceFox(UnityEngine.SceneManagement.SceneManager.GetActiveScene()));
                PeuplerArbres();           // les peuplements, sur le relief final (lot 3 du 2026-11-08)
                PoserAffleurements();      // les pierres en relief et le sol des montagnes, après les arbres qu'elles évitent (2026-11-08)
                SemerHerbeCarte();         // l'herbe 3D sur la zone jouable finale (2026-11-08)
                PoserArbresAuSol(false);   // en dernier : le sol ne bouge plus (2026-11-08)
                CarteFeuillesAutomne();     // les feuilles mortes autour des arbres, en automne (2026-11-08)
            }
            finally { OublierRetouchesHerbeGardees(); }   // une erreur avant SemerHerbeCarte ne laisse pas d'herbe relevée en mémoire
            return bilan + $"\nCopie d'avant : {copie}";
        }

        // La hauteur du relief du sud, retenue par Benjamin le 2026-11-06. Elle ne touche que le sud, pas les montagnes.
        const float HauteurReliefSud = 2f;

        // Retire tout ce qui est posé, dans l'ordre inverse de la pose.
        static void RetirerEtapesCarte()
        {
            if (File.Exists(CheminSauvegardeSud(BaseReliefFinition))) AppliquerFinition(false);
            if (File.Exists(CheminSauvegardeSud(BaseReliefTunnel))) AppliquerTunnel(false);
            if (File.Exists(CheminSauvegardeSud(BaseReliefDesert))) AppliquerDesert(false);
        }

        internal static string ToutRefaireLaCarte()
        {
            string copie = CopieAvantPasse(out string refus);
            if (copie == null) return refus;
            string bilan;
            try
            {
                bilan = AvecRetouches(() =>
                {
                    RetirerEtapesCarte();
                    AppliquerReliefSud(HauteurReliefSud);
                    AppliquerDesert(true);
                    AppliquerTunnel(true);
                    return AppliquerFinition(true);
                }, herbe: true);
                PasserALaNature(UnityEngine.SceneManagement.SceneManager.GetActiveScene());   // ces passes replantent de l'ancien décor
                Debug.Log("Ranch : " + PoserAgenceFox(UnityEngine.SceneManagement.SceneManager.GetActiveScene()));
                PeuplerArbres();           // les peuplements, sur le relief final (lot 3 du 2026-11-08)
                PoserAffleurements();      // les pierres en relief et le sol des montagnes, après les arbres qu'elles évitent (2026-11-08)
                SemerHerbeCarte();         // l'herbe 3D sur la zone jouable finale (2026-11-08)
                PoserArbresAuSol(false);   // en dernier : le sol ne bouge plus (2026-11-08)
                CarteFeuillesAutomne();     // les feuilles mortes autour des arbres, en automne (2026-11-08)
            }
            finally { OublierRetouchesHerbeGardees(); }   // une erreur avant SemerHerbeCarte ne laisse pas d'herbe relevée en mémoire
            return bilan + $"\nCopie d'avant : {copie}";
        }

        // La carte d'origine : ni sud, ni désert agrandi, ni vallée de l'ouest. Les sculptures faites depuis la dernière passe sont gardées et
        // remises sur la carte d'origine (2026-11-17, audit : elles étaient perdues), comme pour les autres boutons.
        internal static string ToutRetirerDeLaCarte()
        {
            string copie = CopieAvantPasse(out string refus);
            if (copie == null) return refus;
            string bilan = AvecRetouches(() =>
            {
                RetirerEtapesCarte();
                return AppliquerReliefSud(0f);
            }, herbe: false);
            return bilan + $"\nCopie d'avant : {copie}";
        }

        // Le coin où le désert rejoint la vallée (2026-11-07, Benjamin : « répare cette colline ») : les cases du désert ne bougent pas pendant le rabotage
        // des montagnes, alors que juste à côté tout est raboté depuis le fond du désert. Il restait un morceau de l'ancienne montagne (scène x -562, z -121) :
        // 104 m de haut pour 47 m de large à mi-hauteur, des murs de 57 m sur trois côtés. Ici, rien ne monte plus vite que PenteCoinDesert depuis ses
        // voisins : on rabote, on ne comble pas. Les mesas du désert et le bord du rectangle ne bougent pas ; les arêtes rabotées sont adoucies.
        static readonly Rect CoinDesertOuest = Rect.MinMaxRect(-680f, -260f, -440f, -20f);   // scène : x, z
        const float PenteCoinDesert = 0.45f;

        static void RaboterCoinDesert(float[,] h, int n, float pas, float hMax, Vector3 origine)
        {
            int i0 = Mathf.Clamp(Mathf.FloorToInt((CoinDesertOuest.xMin - origine.x) / pas), 0, n - 1), i1 = Mathf.Clamp(Mathf.CeilToInt((CoinDesertOuest.xMax - origine.x) / pas), 0, n - 1);
            int j0 = Mathf.Clamp(Mathf.FloorToInt((CoinDesertOuest.yMin - origine.z) / pas), 0, n - 1), j1 = Mathf.Clamp(Mathf.CeilToInt((CoinDesertOuest.yMax - origine.z) / pas), 0, n - 1);
            int l = i1 - i0 + 1, p = j1 - j0 + 1;
            var d = new float[p, l];
            var fixe = new bool[p, l];
            var pentes = new float[p, l];
            for (int j = 0; j < p; j++)
                for (int i = 0; i < l; i++)
                {
                    float x = origine.x + (i0 + i) * pas, z = origine.z + (j0 + j) * pas;
                    d[j, i] = h[j0 + j, i0 + i] * hMax;
                    bool mesa = HauteurGrandesMesas(x + DemiPlan, DemiPlan - z, x, z, 1000f) > 0.5f;
                    fixe[j, i] = mesa || i == 0 || j == 0 || i == l - 1 || j == p - 1;
                    pentes[j, i] = PenteCoinDesert * pas / PasSud;      // LimiterPenteSud compte en cases de PasSud mètres
                }
            var avant = (float[,])d.Clone();
            LimiterPenteSud(d, fixe, pentes, false);
            var garde = new bool[p, l];
            int rabotees = 0;
            float plusHaut = 0f;
            for (int j = 0; j < p; j++)
                for (int i = 0; i < l; i++)
                {
                    garde[j, i] = avant[j, i] - d[j, i] < 0.05f;
                    if (!garde[j, i]) rabotees++;
                    plusHaut = Mathf.Max(plusHaut, avant[j, i] - d[j, i]);
                }
            AdoucirSud(d, garde, 6);
            for (int j = 0; j < p; j++)
                for (int i = 0; i < l; i++)
                    h[j0 + j, i0 + i] = Mathf.Clamp01(Mathf.Min(d[j, i], avant[j, i]) / hMax);
            Debug.Log($"Ranch : coin désert-vallée raboté : {rabotees} cases abaissées, jusqu'à {plusHaut:0} m.");
        }

        // Les prés clôturés, les cours et les terrains à vendre, en dernier (2026-11-07, Benjamin : « des enclos sur des montagnes ») : plusieurs débordent
        // de la zone de la vallée, sur le flanc des montagnes (le pré des vaches de l'est : 29 m d'écart, un mur de 298 %), où les collines de la prairie
        // (FormeOuest) ne jouent pas. Chacun est ramené vers le plan qui suit le mieux son sol, penché de PenteMaxPre au plus, plus une ondulation douce
        // (± OndulationPre m sur une soixantaine de mètres : pente de 12 % au plus ; garder une part du relief d'origine gardait aussi une part de ses murs),
        // et raccordé sur MargePres m autour.
        const float PenteMaxPre = 0.08f, OndulationPre = 1.2f;

        // Les collines de la moitié ouest de la vallée (2026-11-07, Benjamin : « des collines dans cette partie », les enclos suivent ; puis « réellement
        // des collines et non des bosses » : les trois ondes régulières de ± 4,5 m faisaient une tôle ondulée). Cinq collines, chacune à part : un sommet
        // rond, de longs flancs qui se fondent dans la prairie, un contour irrégulier et un peu allongé, des creux entre elles. Placées entre les cours et
        // les terrains à vendre (qui restent plats). Zone : entre la route du tour et le chemin nord-sud (plan x -560 à -110, y -260 à 300, fondu sur
        // BordCollinesOuest m). Formule fixe : elle se refait à l'identique et se vérifie hors d'Unity. Dans un pré de la zone, le sol suit les collines
        // (PartCollinesDansPre) sur un plan penché de PenteMaxPreCollines au plus.
        static readonly Rect RegionCollinesOuest = Rect.MinMaxRect(-560f, -260f, -110f, 300f);   // plan
        const float EchelleCollinesOuest = 1f, BordCollinesOuest = 40f, PenteMaxPreCollines = 0.04f, PartCollinesDansPre = 0.7f;

        // (plan : centre, rayon, hauteur, allongement, angle en degrés)
        // (Premier jet du même jour, refusé par la simulation avant la passe : rayons de 90 à 140 m, trop allongés, trop découpés : pente moyenne 28 %,
        // jusqu'à 71 %, et une colline sur l'étang du sud-ouest.)
        // (Deuxième jet, passé dans le relief de la prairie avant son rabotage : 16,6 m sur une seule colline, 3,7 m sur une autre (pentes limitées à 6 %
        // près des cours), rien sur les deux qui touchaient le pied des montagnes. Benjamin : « ça reste encore plat », et pour modèle la grande colline du
        // sud, 30 à 35 m de haut pour 500 à 600 m de large. Elles sont maintenant posées sur le terrain final (AjouterCollinesOuest).)
        // (Troisième jet, écarté à la simulation : les collines s'effaçaient autour des cours et des terrains, ce qui faisait des cratères. Choix de Benjamin,
        // le même jour : « le point 1 », des fermes en terrasse à flanc de colline : les cours et les terrains ne bloquent plus les collines, AplanirPres
        // les taille en replat dans la pente, avec un talus autour.)
        // (Quatrième jet, 2026-11-08, essayé une fois : une colline de 55 m au milieu (-330, -30, rayon 320), raccords 100 et 110 m. Benjamin : « tu as
        // fait un truc au milieu », il voulait tout surélever : remplacé par le haut plateau.)
        // (Même jour, Benjamin : « je veux que tu surélèves tout » : la hauteur vient du haut plateau (PlateauOuest), les collines du dessus
        // reprennent leur jet d'avant, 28 et 20 m.)
        static readonly (float x, float y, float rayon, float hauteur, float allonge, float angle)[] CollinesDeLOuest =
        {
            // (2026-11-08 : la seconde, entre le pré à vaches et le ranch d'en face, ramenée de 20 à 12 m : Benjamin, « une petite butte qui sépare,
            // il faudrait un tout petit peu plus l'adoucir »)
            (-340f, 40f, 230f, 28f, 0.72f, 60f), (-210f, -150f, 170f, 12f, 0.7f, 0f),
        };
        const float FonduCollinesOuest = 45f;   // au bord de la zone jouable
        const float FonduEtangsCollines = 60f;  // autour des étangs : ils restent au pied des collines (à 30 m, leur rive faisait 82 % de pente)
        // le talus autour d'une cour ou d'un terrain taillé dans la pente (à 30 m : 41 % pour 7,6 m de taille ; 50 m jusqu'au 2026-11-08, élargi avec la butte)
        const float TalusTerrasse = 70f;

        static float PartCollinesOuest(float px, float py) =>
            Lisse((px - RegionCollinesOuest.xMin) / BordCollinesOuest) * Lisse((RegionCollinesOuest.xMax - px) / BordCollinesOuest)
            * Lisse((py - RegionCollinesOuest.yMin) / BordCollinesOuest) * Lisse((RegionCollinesOuest.yMax - py) / BordCollinesOuest);

        // La hauteur des collines en un point du plan. Là où deux se rejoignent, elles se fondent (racine de la somme des carrés : pas d'arête).
        static float CollinesOuest(float px, float py)
        {
            float carres = 0f;
            for (int k = 0; k < CollinesDeLOuest.Length; k++)
            {
                var (cx, cy, rayon, hauteur, allonge, angle) = CollinesDeLOuest[k];
                float a = angle * Mathf.Deg2Rad, dx = px - cx, dy = py - cy;
                float u = dx * Mathf.Cos(a) + dy * Mathf.Sin(a), v = (-dx * Mathf.Sin(a) + dy * Mathf.Cos(a)) / allonge;
                float theta = Mathf.Atan2(v, u);
                float bord = rayon * (1f + 0.1f * Mathf.Sin(3f * theta + k * 1.7f) + 0.05f * Mathf.Sin(5f * theta + k * 2.9f));
                float r = Mathf.Sqrt(u * u + v * v) / bord;
                if (r < 1f) carres += Mathf.Pow(hauteur * Lisse(1f - r), 2f);
            }
            return Mathf.Sqrt(carres) * EchelleCollinesOuest;
        }

        // Les collines là où elles sont (scène x, z) : elles s'effacent à l'approche du bord de la zone jouable (les montagnes prennent le relais) et
        // autour des étangs. Pas autour des cours ni des terrains : AplanirPres les taille ensuite en terrasse.
        static float CollinesOuestIci(float x, float z)
        {
            float px = x + DemiPlan, py = DemiPlan - z;
            float h = CollinesOuest(px, py);
            if (h <= 0f) return 0f;
            float masque = Lisse(-HorsZoneFinale(x, z) / FonduCollinesOuest);
            foreach (var e in EtangsOuest)
            {
                float ex = (px - e.x) / e.rx, ey = (py - e.y) / e.ry;
                float d = (Mathf.Sqrt(ex * ex + ey * ey) - 1f) * Mathf.Min(e.rx, e.ry);   // à peu près en mètres, depuis la rive
                masque *= Lisse((d - 10f) / FonduEtangsCollines);
            }
            return h * masque;
        }

        // Le deuxième jet, celui du terrain actuel (2026-11-07, 11 h 53), gardé tel quel en attendant la décision de Benjamin : quatre collines de 12 à 18 m
        // passées dans le relief de la prairie (16,6 m mesurés sur celle du milieu, 3,7 m sur celle de l'est, rien sur les deux autres).
        static readonly (float x, float y, float rayon, float hauteur, float allonge, float angle)[] CollinesDeuxieme =
        {
            (-510f, -215f, 130f, 15f, 0.85f, 30f), (-290f, 10f, 170f, 18f, 0.8f, 65f), (-190f, -195f, 120f, 13f, 0.85f, -20f), (-150f, 70f, 100f, 12f, 0.9f, 10f),
        };

        static float CollinesDeuxiemeJet(float x, float z)
        {
            float px = x + DemiPlan, py = DemiPlan - z, carres = 0f;
            for (int k = 0; k < CollinesDeuxieme.Length; k++)
            {
                var (cx, cy, rayon, hauteur, allonge, angle) = CollinesDeuxieme[k];
                float a = angle * Mathf.Deg2Rad, dx = px - cx, dy = py - cy;
                float u = dx * Mathf.Cos(a) + dy * Mathf.Sin(a), v = (-dx * Mathf.Sin(a) + dy * Mathf.Cos(a)) / allonge;
                float theta = Mathf.Atan2(v, u);
                float bord = rayon * (1f + 0.1f * Mathf.Sin(3f * theta + k * 1.7f) + 0.05f * Mathf.Sin(5f * theta + k * 2.9f));
                float r = Mathf.Sqrt(u * u + v * v) / bord;
                if (r < 1f) carres += Mathf.Pow(hauteur * Lisse(1f - r), 2f);
            }
            return Mathf.Sqrt(carres);
        }

        // Sur le terrain final, avant les prés : rien ne les rabote plus (le relief de la prairie limitait ses pentes à 6 % près des cours).
        static void AjouterCollinesOuest(float[,] h, int n, float pas, float hMax, Vector3 origine)
        {
            var zone = Rect.MinMaxRect(-700f, -420f, 60f, 420f);   // plan : les collines et leur bord
            int i0 = Mathf.Clamp(Mathf.FloorToInt((zone.xMin - DemiPlan - origine.x) / pas), 0, n - 1), i1 = Mathf.Clamp(Mathf.CeilToInt((zone.xMax - DemiPlan - origine.x) / pas), 0, n - 1);
            int j0 = Mathf.Clamp(Mathf.FloorToInt((DemiPlan - zone.yMax - origine.z) / pas), 0, n - 1), j1 = Mathf.Clamp(Mathf.CeilToInt((DemiPlan - zone.yMin - origine.z) / pas), 0, n - 1);
            float plus = 0f;
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    float ajout = CollinesOuestIci(origine.x + i * pas, origine.z + j * pas);
                    if (ajout <= 0f) continue;
                    h[j, i] = Mathf.Clamp01(h[j, i] + ajout / hMax);
                    plus = Mathf.Max(plus, ajout);
                }
            Debug.Log($"Ranch : collines de l'ouest posées, jusqu'à {plus:0.0} m.");
        }

        static void AplanirPres(float[,] h, int n, float pas, float hMax, Vector3 origine)
        {
            var zones = new List<(Rect boite, System.Func<Vector2, bool> dedans, System.Func<Vector2, float> distance, bool collines, float raccord)>();
            for (int k = 0; k < PresVallee.Length; k++)
            {
                var contour = PresVallee[k].contour;
                var bords = new List<(Vector2, Vector2)>();
                for (int s = 0; s < contour.Length - 1; s++) bords.Add((contour[s], contour[s + 1]));
                float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
                foreach (var c in contour) { x0 = Mathf.Min(x0, c.x); y0 = Mathf.Min(y0, c.y); x1 = Mathf.Max(x1, c.x); y1 = Mathf.Max(y1, c.y); }
                var boite = Rect.MinMaxRect(x0, y0, x1, y1);
                zones.Add((boite, p => DansContour(p, contour), p => DansContour(p, contour) ? 0f : DistanceTraces(p, bords), PartCollinesOuest(boite.center.x, boite.center.y) > 0.5f, MargePres));
            }
            void Rectangle(float x, float y, float l, float pr)
            {
                var r = new Rect(x, y, l, pr);
                zones.Add((r, p => r.Contains(p), p => new Vector2(Mathf.Max(Mathf.Abs(p.x - r.center.x) - l / 2f, 0f), Mathf.Max(Mathf.Abs(p.y - r.center.y) - pr / 2f, 0f)).magnitude, false, TalusTerrasse));
            }
            foreach (var (x, y, l, p) in CoursVallee) Rectangle(x, y, l, p);
            foreach (var (_, x, y, l, p) in GrandsTerrainsOuest) Rectangle(x, y, l, p);

            int Indice(float scene, float o) => Mathf.Clamp(Mathf.RoundToInt((scene - o) / pas), 0, n - 1);
            int retouchees = 0;
            foreach (var (boite, dedans, distance, collines, raccord) in zones)
            {
                // un pré des collines : le plan est cherché sous les collines, qui sont remises par-dessus
                // (le pied de la montagne compte comme une colline : les prés le suivent au lieu d'être aplanis en travers de la pente)
                float Collines(float x, float z) => collines ? CollinesOuestIci(x, z) + AjoutPiedMontagne(x, z) : 0f;
                // le plan qui suit le mieux le sol de la zone (moindres carrés), en coordonnées de la scène autour de son centre
                int i0 = Indice(boite.xMin - DemiPlan, origine.x), i1 = Indice(boite.xMax - DemiPlan, origine.x);
                int j0 = Indice(DemiPlan - boite.yMax, origine.z), j1 = Indice(DemiPlan - boite.yMin, origine.z);
                double s1 = 0, sx = 0, sz = 0, sh = 0, sxx = 0, szz = 0, sxz = 0, sxh = 0, szh = 0;
                float cx = boite.center.x - DemiPlan, cz = DemiPlan - boite.center.y;
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                    {
                        float x = origine.x + i * pas, z = origine.z + j * pas;
                        if (!dedans(new Vector2(x + DemiPlan, DemiPlan - z))) continue;
                        double dx = x - cx, dz = z - cz, hh = h[j, i] * hMax - Collines(x, z);
                        s1++; sx += dx; sz += dz; sh += hh; sxx += dx * dx; szz += dz * dz; sxz += dx * dz; sxh += dx * hh; szh += dz * hh;
                    }
                if (s1 < 10) continue;
                // centré : h = moyenne + b (x - mx) + c (z - mz)
                double mx = sx / s1, mz = sz / s1, moyenne = sh / s1;
                double vxx = sxx / s1 - mx * mx, vzz = szz / s1 - mz * mz, vxz = sxz / s1 - mx * mz, vxh = sxh / s1 - mx * moyenne, vzh = szh / s1 - mz * moyenne;
                double det = vxx * vzz - vxz * vxz;
                float b = det > 1e-6 ? (float)((vxh * vzz - vzh * vxz) / det) : 0f, c = det > 1e-6 ? (float)((vzh * vxx - vxh * vxz) / det) : 0f;
                var penteVoulue = new Vector2(b, c);
                float penteMax = collines ? PenteMaxPreCollines : PenteMaxPre;
                if (penteVoulue.magnitude > penteMax) penteVoulue = penteVoulue.normalized * penteMax;

                int marge = Mathf.CeilToInt(raccord / pas) + 1;
                for (int j = Mathf.Max(0, j0 - marge); j <= Mathf.Min(n - 1, j1 + marge); j++)
                    for (int i = Mathf.Max(0, i0 - marge); i <= Mathf.Min(n - 1, i1 + marge); i++)
                    {
                        float x = origine.x + i * pas, z = origine.z + j * pas;
                        float poids = 1f - Lisse(distance(new Vector2(x + DemiPlan, DemiPlan - z)) / raccord);
                        if (poids <= 0f) continue;
                        float dx = x - cx - (float)mx, dz = z - cz - (float)mz, hh = h[j, i] * hMax;
                        float ondulation = collines ? PartCollinesDansPre * Collines(x, z)
                            : OndulationPre * 2f * (Mathf.PerlinNoise(x * 0.017f + 61f, z * 0.017f + 17f) - 0.5f);
                        float voulu = (float)moyenne + penteVoulue.x * dx + penteVoulue.y * dz + ondulation;
                        h[j, i] = Mathf.Clamp01(Mathf.Lerp(hh, voulu, poids) / hMax);
                        retouchees++;
                    }
            }
            Debug.Log($"Ranch : {zones.Count} prés, cours et terrains aplanis ({retouchees} cases).");
        }

        // La colline des Fox (2026-11-07, Benjamin : « le terrain de la villa ne va pas du tout ») : cette passe abaissait une partie de leur domaine (un
        // coin à 6,3 m au lieu de 14) et le laissait sur un socle raccordé en 12 m (118 % au sud, 160 % au nord, des bosses à 18 m derrière le muret).
        // Le replat est remis à sa hauteur ; autour, le sol descend en douceur jusqu'à celui de la vallée sur RayonColineFox m (± 20 %, bord irrégulier :
        // 45 % de pente au plus). L'agence voisine (AgenceFoxCarte) est remise à plat ensuite : la colline ne passe pas sous son parking.
        const float RayonColineFox = 45f, RaccordAgenceFox = 8f;

        // Les cases autour d'un rectangle du plan (« marge » m de plus) : faire(j, i, px, py, distance au rectangle, 0 dedans).
        static void ParcourirRect(int n, float pas, Vector3 origine, Vector2 centre, Vector2 taille, float marge, System.Action<int, int, float, float, float> faire)
        {
            int i0 = Mathf.Clamp(Mathf.FloorToInt((centre.x - taille.x / 2f - marge - DemiPlan - origine.x) / pas), 0, n - 1);
            int i1 = Mathf.Clamp(Mathf.CeilToInt((centre.x + taille.x / 2f + marge - DemiPlan - origine.x) / pas), 0, n - 1);
            int j0 = Mathf.Clamp(Mathf.FloorToInt((DemiPlan - centre.y - taille.y / 2f - marge - origine.z) / pas), 0, n - 1);
            int j1 = Mathf.Clamp(Mathf.CeilToInt((DemiPlan - centre.y + taille.y / 2f + marge - origine.z) / pas), 0, n - 1);
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    float x = origine.x + i * pas, z = origine.z + j * pas, px = x + DemiPlan, py = DemiPlan - z;
                    float d = new Vector2(Mathf.Max(Mathf.Abs(px - centre.x) - taille.x / 2f, 0f), Mathf.Max(Mathf.Abs(py - centre.y) - taille.y / 2f, 0f)).magnitude;
                    faire(j, i, px, py, d);
                }
        }

        static void ArrondirColineFox(float[,] h, int n, float pas, float hMax, Vector3 origine)
        {
            void Parcourir(Vector2 centre, Vector2 taille, float marge, System.Action<int, int, float, float, float> faire) =>
                ParcourirRect(n, pas, origine, centre, taille, marge, faire);

            var fox = DomaineFoxCarte;
            float haut = fox.Centre.y;
            int retouchees = 0;
            Parcourir(fox.CentrePlan, fox.Taille, RayonColineFox * 1.25f, (j, i, px, py, d) =>
            {
                float rayon = RayonColineFox * (0.8f + 0.4f * Mathf.PerlinNoise(px * 0.03f + 7f, py * 0.03f + 31f));
                if (d >= rayon) return;
                float actuel = h[j, i] * hMax + origine.y;
                h[j, i] = Mathf.Clamp01((Mathf.Lerp(haut, actuel, Lisse(d / rayon)) - origine.y) / hMax);
                retouchees++;
            });

            Debug.Log($"Ranch : colline des Fox arrondie ({retouchees} cases), replat à {haut:0.0} m.");
        }

        // L'agence des Fox : son sol à plat, à sa hauteur moyenne, raccordé sur RaccordAgenceFox m. APRÈS les étangs : le creusement de l'étang voisin
        // relevait un coin de son parking (3,2 m au lieu de 0, le 2026-11-07).
        static void AplatirAgenceFox(float[,] h, int n, float pas, float hMax, Vector3 origine)
        {
            var agence = AgenceFoxCarte;
            double somme = 0;
            int nombre = 0;
            ParcourirRect(n, pas, origine, agence.CentrePlan, agence.Taille, 0f, (j, i, px, py, d) => { if (d <= 0f) { somme += h[j, i]; nombre++; } });
            if (nombre == 0) return;
            float plat = (float)(somme / nombre);
            ParcourirRect(n, pas, origine, agence.CentrePlan, agence.Taille, RaccordAgenceFox,
                (j, i, px, py, d) => h[j, i] = Mathf.Lerp(plat, h[j, i], Lisse(d / RaccordAgenceFox)));
            Debug.Log($"Ranch : agence des Fox remise à plat à {plat * hMax + origine.y:0.0} m.");
        }

        // Tout le calcul des hauteurs : ajoute les chemins dans « voies » et le niveau des étangs dans « niveaux ».
        static float[,] CalculerFinition(float[,] base_, int n, float pas, float hMax, Vector3 origine, List<List<Vector2>> voies, float[] niveaux, out string chiffres)
        {
            int taille = Mathf.CeilToInt(2000f / PasGrille) + 1;
            var horsG = new float[taille, taille];
            var solG = new float[taille, taille];
            for (int b = 0; b < taille; b++)
                for (int a = 0; a < taille; a++)
                {
                    float x = origine.x + a * PasGrille, z = origine.z + b * PasGrille;
                    horsG[b, a] = HorsZoneFinale(x, z);
                    int i = Mathf.Min(n - 1, Mathf.RoundToInt(a * PasGrille / pas)), j = Mathf.Min(n - 1, Mathf.RoundToInt(b * PasGrille / pas));
                    solG[b, a] = SolVallon(base_[j, i] * hMax + origine.y, x, z);
                }

            // Le relief de la prairie.
            var existantes = new List<(Vector2, Vector2)>();
            void Ajouter(Vector2[] trace)
            {
                for (int k = 0; k < trace.Length - 1; k++)
                {
                    Vector2 u = trace[k], v = trace[k + 1];
                    if (Mathf.Max(u.x, v.x) < VallonX0 - 40f || Mathf.Min(u.x, v.x) > VallonX1 + 40f || Mathf.Max(u.y, v.y) < VallonY0 - 40f || Mathf.Min(u.y, v.y) > VallonY1 + 40f) continue;
                    existantes.Add((u, v));
                }
            }
            // Les routes seulement : les anciens petits chemins de la prairie sont remplacés, ils ne bloquent plus le relief.
            foreach (var trace in RoutesCarte) Ajouter(trace);
            var fleuve = new List<(Vector2, Vector2)>();
            for (int k = 0; k < FleuveCarte.Length - 1; k++) fleuve.Add((FleuveCarte[k], FleuveCarte[k + 1]));

            var ajoutG = new float[taille, taille];
            var fixeG = new bool[taille, taille];
            var pentesG = new float[taille, taille];
            var gardeG = new float[taille, taille];
            for (int b = 0; b < taille; b++)
                for (int a = 0; a < taille; a++)
                {
                    float x = origine.x + a * PasGrille, z = origine.z + b * PasGrille, px = x + DemiPlan, py = DemiPlan - z;
                    pentesG[b, a] = PenteMaxOuest;
                    gardeG[b, a] = 1f;
                    bool dedans = px >= VallonX0 && px <= VallonX1 && py >= VallonY0 && py <= VallonY1;
                    if (!dedans) { fixeG[b, a] = true; continue; }
                    var p = new Vector2(px, py);
                    float dFleuve = DistanceTraces(p, fleuve), dVoie = DistanceTraces(p, existantes);
                    float dLieu = float.MaxValue;
                    foreach (var lieu in TousLesLieux) dLieu = Mathf.Min(dLieu, lieu.Distance(x, z));
                    // Le fleuve garde son lit, sauf son dernier bout : il sort de la montagne à x -25 (son eau passe sous le sol).
                    gardeG[b, a] = Mathf.Max(Lisse((dFleuve - 16f) / 24f), Lisse((-25f - px) / 30f)) * Lisse((dVoie - 8f) / 16f);
                    // La prairie finit au massif de la ville et au fleuve : pas de relief au-delà.
                    bool fixe = dFleuve < 18f || dVoie < 8f || dLieu < 4f || horsG[b, a] > 0f || px > 285f;
                    fixeG[b, a] = fixe;
                    pentesG[b, a] = Mathf.Lerp(PenteRanchOuest, PenteMaxOuest, Lisse(DistanceTerrainOuest(px, py) / 40f));
                    if (!fixe) ajoutG[b, a] = FormeOuest(p, x, z) * 3.2f;
                }
            LimiterPenteSud(ajoutG, fixeG, pentesG);
            AdoucirSud(ajoutG, fixeG, 40);

            // Les sommets arrondis (le relief flouté), plus les étages.
            var flou = (float[,])solG.Clone();
            AdoucirSud(flou, new bool[taille, taille], 10);

            // Les montagnes : la surface voulue, puis la pente limitée depuis la zone jouable jusqu'au bord. C'est ce qui garantit
            // qu'il n'y a pas de mur, quelle que soit la hauteur demandée : la montée se fait sur toute la profondeur.
            var surface = new float[taille, taille];
            var sources = new bool[taille, taille];
            var pentes = new float[taille, taille];
            for (int b = 0; b < taille; b++)
                for (int a = 0; a < taille; a++)
                {
                    float x = origine.x + a * PasGrille, z = origine.z + b * PasGrille, hors = horsG[b, a];
                    sources[b, a] = hors <= 0f;
                    surface[b, a] = hors <= 0f ? solG[b, a] + ajoutG[b, a] : flou[b, a] + (hors > 100f ? EtagesMontagne(x, z, hors) : 0f);
                    pentes[b, a] = Mathf.Lerp(PenteMontagneMin, PenteMontagneMax, Lisse((hors - 150f) / 250f) * (0.6f + 0.8f * Mathf.PerlinNoise(x * 0.007f + 13f, z * 0.007f + 27f)));
                }
            // Rabotage seulement : combler ferait redescendre l'altitude du bord de la carte jusqu'à la zone jouable (des murs).
            LimiterPenteSud(surface, sources, pentes, false);
            // Les bords de la grille ne sont pas parcourus : ils reprennent la valeur de leur voisine, AVANT le lissage (sinon il
            // étale leur altitude brute : un mur dans les derniers mètres de la carte). Deux tours, pour les quatre coins (sinon
            // une aiguille à chaque coin).
            for (int tour = 0; tour < 2; tour++)
                for (int k = 0; k < taille; k++)
                {
                    surface[k, 0] = surface[k, 1];
                    surface[k, taille - 1] = surface[k, taille - 2];
                    surface[0, k] = surface[1, k];
                    surface[taille - 1, k] = surface[taille - 2, k];
                }
            AdoucirSud(surface, sources, 14);

            var nouvelles = new float[n, n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = origine.x + i * pas, z = origine.z + j * pas, px = x + DemiPlan, py = DemiPlan - z;
                    float h0 = base_[j, i] * hMax + origine.y, s = SolVallon(h0, x, z) + LireGrille(ajoutG, x, z, origine);
                    float hors = LireGrille(horsG, x, z, origine);
                    if (hors > 0f)
                    {
                        float t = Lisse(hors / 10f), detail = DetailMontagne(x, z) * Lisse(hors / 60f) * (1f + Mathf.Min(hors, 400f) / 800f);
                        float m = Mathf.Lerp(s, LireGrille(surface, x, z, origine) + detail, t);
                        if (m > DebutTassement) m = DebutTassement + (m - DebutTassement) * TassementSommets;
                        s = Mathf.Lerp(s, m, LireGrille(gardeG, x, z, origine));
                    }
                    s += HaussePlateauRanch(px, py) + PlateauOuest(x, z);
                    nouvelles[j, i] = Mathf.Clamp01((s - origine.y) / hMax);
                }
            AjouterCollinesOuest(nouvelles, n, pas, hMax, origine);
            PoserMontagneOuest(nouvelles, n, pas, hMax, origine);
            RaboterCoinDesert(nouvelles, n, pas, hMax, origine);
            AplanirPres(nouvelles, n, pas, hMax, origine);
            ArrondirColineFox(nouvelles, n, pas, hMax, origine);

            // Les étangs.
            for (int e = 0; e < EtangsOuest.Length; e++)
            {
                var etang = EtangsOuest[e];
                int ci = Mathf.RoundToInt((etang.x - DemiPlan - origine.x) / pas), cj = Mathf.RoundToInt((DemiPlan - etang.y - origine.z) / pas);
                float niveau = nouvelles[cj, ci] * hMax - 0.6f;
                niveaux[e] = niveau + origine.y;
                int rx = Mathf.CeilToInt(etang.rx * 2.3f / pas), ry = Mathf.CeilToInt(etang.ry * 2.3f / pas);
                for (int j = cj - ry; j <= cj + ry; j++)
                    for (int i = ci - rx; i <= ci + rx; i++)
                    {
                        float x = origine.x + i * pas, z = origine.z + j * pas;
                        float d = DistanceEtang(x + DemiPlan, DemiPlan - z, x, z, etang);
                        if (d < 1f) nouvelles[j, i] = (niveau - 0.05f - 1.5f * (1f - d * d)) / hMax;
                        else nouvelles[j, i] = Mathf.Lerp((niveau + 0.25f) / hMax, nouvelles[j, i], Lisse(d - 1f));
                    }
            }

            AplatirAgenceFox(nouvelles, n, pas, hMax, origine);

            // La route du ranch suit le plateau monté : son profil est refait, lissé, après la hausse.
            PoserVoieSud(nouvelles, AxeRouteSud(), 0, 0, pas, origine, hMax);

            // Les chemins suivent le sol, les anciens et les nouveaux.
            var pistes = new List<Vector2[]>(CheminsOuest);
            foreach (var trace in PistesPrairie()) voies.Add(AxeVoieSud(trace));
            foreach (var noeuds in pistes)
            {
                var axe = AxeVoieSud(noeuds);
                PoserVoieSud(nouvelles, axe, 0, 0, pas, origine, hMax);
                voies.Add(axe);
            }

            // La route du tour dans la vallée de l'ouest (ses deux moitiés, montées comprises), après les chemins : un croisement ne lui ajoute plus de
            // bosse. (Jusqu'au 2026-11-08 soir, seulement les montées : il restait des bosses de 1,5 à 2 m aux croisements, en (-550, 36) et (205, 10).)
            var moities = RouteDuTourOuest();
            var nord = TaillerMontee(nouvelles, n, pas, hMax, origine, moities[0]);
            var sud = TaillerMontee(nouvelles, n, pas, hMax, origine, moities[1]);
            Debug.Log($"Ranch : route du tour de la vallée de l'ouest (montées du haut plateau comprises) : par le nord {nord.plusForte:0.0} % au plus, écart au sol {nord.ecart:0.0} m ; "
                + $"par le sud {sud.plusForte:0.0} % au plus, écart {sud.ecart:0.0} m.");
            var raccords = RaccorderChemins(nouvelles, n, pas, hMax, origine, pistes, moities);
            Debug.Log($"Ranch : {raccords.raccords} bouts de chemin raccordés en rampe sur la route du tour (le plus grand écart rattrapé : {raccords.plusGrand:0.0} m).");
            ReleverBosses(nouvelles, n, pas, hMax, origine, pistes);

            // Le bilan.
            var prairie = new List<float>();
            var fond = new List<float>();
            float haut = float.MinValue;
            for (int j = 0; j < n - 4; j += 4)
                for (int i = 0; i < n - 4; i += 4)
                {
                    float x = origine.x + i * pas, z = origine.z + j * pas, px = x + DemiPlan, py = DemiPlan - z, hors = LireGrille(horsG, x, z, origine);
                    float h = nouvelles[j, i] * hMax, dx = (nouvelles[j, i + 4] * hMax - h) / (4f * pas), dz = (nouvelles[j + 4, i] * hMax - h) / (4f * pas);
                    float pente = 100f * Mathf.Sqrt(dx * dx + dz * dz);
                    if (hors > 0f && hors < 200f) fond.Add(pente);
                    else if (hors <= 0f && px > VallonX0 && px < 285f && py < 500f) { prairie.Add(pente); haut = Mathf.Max(haut, h + origine.y); }
                }
            prairie.Sort();
            fond.Sort();
            float Rang(List<float> l, float q) => l.Count == 0 ? 0f : l[Mathf.Min(l.Count - 1, Mathf.RoundToInt(q * (l.Count - 1)))];
            chiffres = $"Vallée de l'ouest : pente médiane {Rang(prairie, 0.5f):0} %, 95 % sous {Rang(prairie, 0.95f):0} %, point le plus haut {haut:0} m ; montagnes : médiane {Rang(fond, 0.5f):0} %, 95 % sous {Rang(fond, 0.95f):0} %.";
            return nouvelles;
        }

        // Les piquets et pancartes des grands terrains, et l'eau des étangs.
        static void PoserEquipementsOuest(Terrain terrain, Transform lieux, float[] niveaux)
        {
            var groupe = new GameObject(NomGroupeOuest).transform;
            groupe.SetParent(lieux, true);
            Physics.SyncTransforms();
            float yTerrain = terrain.transform.position.y;
            var m = CreerMateriaux();
            foreach (var (nom, x, y, l, p) in GrandsTerrainsOuest)
            {
                var lieu = new LieuCarte(nom, x, y, l, p);
                lieu = new LieuCarte(nom, x, y, l, p, terrain.SampleHeight(lieu.Centre) + yTerrain);
                // La clôture du terrain est avec les autres (ConstruireClotures) : pas de piquets.
                Vector3 position = Plan(x + l / 2f, y + p - 1.5f);
                position.y = terrain.SampleHeight(position) + yTerrain;
                var panneau = ConstruirePanneauTexte(m, "AVendre", position, Vector3.back, "À VENDRE");
                panneau.name = "À vendre " + nom;
                panneau.transform.SetParent(groupe, true);
            }
            var sommets = new List<Vector3>();
            var triangles = new List<int>();
            for (int e = 0; e < EtangsOuest.Length; e++)
            {
                var etang = EtangsOuest[e];
                Vector2 milieu = PlanVersScene(new Vector2(etang.x, etang.y));
                int centre = sommets.Count;
                sommets.Add(new Vector3(milieu.x, niveaux[e], milieu.y));
                const int cotes = 40;
                for (int k = 0; k < cotes; k++)
                {
                    float angle = k * Mathf.PI * 2f / cotes;
                    sommets.Add(new Vector3(milieu.x + Mathf.Cos(angle) * etang.rx * 1.15f, niveaux[e], milieu.y + Mathf.Sin(angle) * etang.ry * 1.15f));
                    triangles.AddRange(new[] { centre, centre + 1 + (k + 1) % cotes, centre + 1 + k });
                }
            }
            var maillage = new Mesh { name = "Étangs de l'ouest" };
            maillage.SetVertices(sommets);
            maillage.SetTriangles(triangles, 0);
            maillage.RecalculateNormals();
            maillage.RecalculateBounds();
            var eau = new GameObject("Étangs de l'ouest");
            eau.transform.SetParent(groupe, true);
            eau.AddComponent<MeshFilter>().sharedMesh = maillage;
            var rendu = eau.AddComponent<MeshRenderer>();
            rendu.sharedMaterial = MateriauEauFleuve();
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
