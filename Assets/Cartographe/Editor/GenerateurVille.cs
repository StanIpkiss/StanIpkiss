using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cartographe.Editeur
{
    // Génère une ville entière depuis un croquis : une grille grossière de rôles (centre-ville, résidentiel, commerces,
    // ranch, forêt, parc, lac, rivière, entrées de route). Le générateur trace la rivière (sinueuse, dans les cases
    // dites), les routes depuis les entrées jusqu'à la ville, le quadrillage du centre, les rues du résidentiel, les
    // pistes des ranchs, puis GenerateurBlockout.Construire fait les surfaces, les bâtiments et les arbres. Une graine
    // donne des variantes dans le même croquis. Aucune image, aucune IA.
    public static class GenerateurVille
    {
        public class Role
        {
            public char lettre;
            public string nom;
            public Color couleur;
            public ClasseBlockout classe;   // la classe de surface (Rien pour la rivière et les entrées)
        }

        public static readonly Role[] Roles =
        {
            new Role { lettre = '.', nom = "Rien", couleur = new Color(0.93f, 0.93f, 0.9f), classe = ClasseBlockout.Rien },
            new Role { lettre = 'D', nom = "Centre-ville", couleur = new Color(0.9f, 0.25f, 0.2f), classe = ClasseBlockout.CentreVille },
            new Role { lettre = 'H', nom = "Résidentiel", couleur = new Color(0.45f, 0.85f, 0.4f), classe = ClasseBlockout.Residentiel },
            new Role { lettre = 'C', nom = "Commerces", couleur = new Color(0.85f, 0.35f, 0.85f), classe = ClasseBlockout.Commercial },
            new Role { lettre = 'S', nom = "Entrée / services", couleur = new Color(0.95f, 0.6f, 0.2f), classe = ClasseBlockout.Entree },
            new Role { lettre = 'R', nom = "Ranch", couleur = new Color(0.95f, 0.9f, 0.3f), classe = ClasseBlockout.Ranch },
            new Role { lettre = 'F', nom = "Forêt", couleur = new Color(0.15f, 0.45f, 0.2f), classe = ClasseBlockout.Foret },
            new Role { lettre = 'P', nom = "Parc", couleur = new Color(0.4f, 0.9f, 0.85f), classe = ClasseBlockout.Parc },
            new Role { lettre = 'L', nom = "Lac", couleur = new Color(0.2f, 0.4f, 0.9f), classe = ClasseBlockout.Eau },
            new Role { lettre = '~', nom = "Rivière (cases traversées)", couleur = new Color(0.45f, 0.7f, 0.95f), classe = ClasseBlockout.Rien },
            new Role { lettre = 'X', nom = "Entrée de route (sur un bord)", couleur = new Color(0.15f, 0.15f, 0.15f), classe = ClasseBlockout.Rien },
        };

        public static Role RoleDe(char lettre) => Array.Find(Roles, r => r.lettre == lettre) ?? Roles[0];

        public static CroquisJson Vide(int colonnes, int lignes)
        {
            var croquis = new CroquisJson { colonnes = colonnes, lignes = lignes, rangees = new string[lignes] };
            for (int j = 0; j < lignes; j++) croquis.rangees[j] = new string('.', colonnes);
            return croquis;
        }

        // Le croquis « Silver Creek », d'après la carte de référence : la ville sur la rivière, les ranchs autour.
        public static CroquisJson SilverCreek() => new CroquisJson
        {
            colonnes = 10, lignes = 7, graine = 1, taille = 400,
            rangees = new[]
            {
                "FFRRXFFXFX",
                "FHHHCCCFRR",
                "XHHHDDDSRR",
                ".HHHDDDSSF",
                "~~~~DDD~~~",
                "FFSS~~~RRR",
                "FFXFFFFFRX",
            },
        };

        public static CroquisJson VillageAuLac() => new CroquisJson
        {
            colonnes = 10, lignes = 7, graine = 3, taille = 400,
            rangees = new[]
            {
                "FFFFXFFFFF",
                "FFHHHFFLLF",
                "XHHDDCSLLF",
                ".HHDDPFLLF",
                "RRFFFFFFFF",
                "RRFFF~~~~~",
                "FFXFF~FFFF",
            },
        };

        public static CroquisJson VilleRue() => new CroquisJson
        {
            colonnes = 10, lignes = 7, graine = 5, taille = 400,
            rangees = new[]
            {
                "FFFFFFFFFF",
                "FRRFFFFFRR",
                "XSSDDDDCCX",
                "FHHHHPHHFF",
                "FFHHHHHFFF",
                "FFFFXFFRRF",
                "FFFFFFFFFF",
            },
        };

        public static readonly (string nom, Func<CroquisJson> croquis)[] Modeles =
        {
            ("Silver Creek (la référence)", SilverCreek), ("Village au bord d'un lac", VillageAuLac), ("Ville-rue le long de la nationale", VilleRue),
        };

        public static char Case(CroquisJson c, int i, int j) => j >= 0 && j < c.rangees.Length && i >= 0 && i < c.rangees[j].Length ? c.rangees[j][i] : '.';

        public static void Poser(CroquisJson c, int i, int j, char lettre)
        {
            if (j < 0 || j >= c.rangees.Length || i < 0 || i >= c.colonnes) return;
            var chars = c.rangees[j].PadRight(c.colonnes, '.').ToCharArray();
            chars[i] = lettre;
            c.rangees[j] = new string(chars);
        }

        // ───────────────────────── La génération ─────────────────────────

        public static CarteJson Generer(CroquisJson croquis, string nomCarte, out string bilan)
        {
            int cols = Mathf.Max(2, croquis.colonnes), rows = Mathf.Max(2, croquis.lignes);
            float largeur = Mathf.Clamp(croquis.taille, 100, 3000);
            float caseM = largeur / cols, profondeur = caseM * rows;
            const float cellule = 1f;
            int nx = Mathf.RoundToInt(largeur / cellule), nz = Mathf.RoundToInt(profondeur / cellule);
            float x0 = -largeur / 2f, z1 = profondeur / 2f;
            var rng = new System.Random(croquis.graine);
            var grille = new ClasseBlockout[nx * nz];

            Vector2 Centre(int i, int j) => new Vector2(x0 + (i + 0.5f) * caseM, z1 - (j + 0.5f) * caseM);
            void Remplir(float xa, float za, float xb, float zb, ClasseBlockout classe)
            {
                int i0 = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(xa, xb) - x0) / cellule), 0, nx), i1 = Mathf.Clamp(Mathf.CeilToInt((Mathf.Max(xa, xb) - x0) / cellule), 0, nx);
                int j0 = Mathf.Clamp(Mathf.FloorToInt((z1 - Mathf.Max(za, zb)) / cellule), 0, nz), j1 = Mathf.Clamp(Mathf.CeilToInt((z1 - Mathf.Min(za, zb)) / cellule), 0, nz);
                for (int j = j0; j < j1; j++) for (int i = i0; i < i1; i++) grille[i + j * nx] = classe;
            }
            void Disque(Vector2 c, float rayon, ClasseBlockout classe)
            {
                int i0 = Mathf.Clamp(Mathf.FloorToInt((c.x - rayon - x0) / cellule), 0, nx), i1 = Mathf.Clamp(Mathf.CeilToInt((c.x + rayon - x0) / cellule), 0, nx);
                int j0 = Mathf.Clamp(Mathf.FloorToInt((z1 - c.y - rayon) / cellule), 0, nz), j1 = Mathf.Clamp(Mathf.CeilToInt((z1 - c.y + rayon) / cellule), 0, nz);
                for (int j = j0; j < j1; j++)
                    for (int i = i0; i < i1; i++)
                    {
                        float dx = x0 + (i + 0.5f) * cellule - c.x, dz = z1 - (j + 0.5f) * cellule - c.y;
                        if (dx * dx + dz * dz <= rayon * rayon) grille[i + j * nx] = classe;
                    }
            }
            void Bande(List<Vector2> axe, float largeurBande, ClasseBlockout classe)
            {
                for (int k = 0; k + 1 < axe.Count; k++)
                {
                    int pas = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(axe[k], axe[k + 1]) / (cellule * 0.7f)));
                    for (int s = 0; s <= pas; s++) Disque(Vector2.Lerp(axe[k], axe[k + 1], s / (float)pas), largeurBande / 2f, classe);
                }
            }

            // 1. Les surfaces : chaque case prend sa classe ; une marge seulement du côté où la case voisine est différente
            // (deux cases d'un même quartier se touchent sans couture).
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    char lettre = Case(croquis, i, j);
                    var role = RoleDe(lettre);
                    if (role.classe == ClasseBlockout.Rien || role.lettre == 'L') continue;
                    var c = Centre(i, j);
                    float marge = role.classe == ClasseBlockout.Foret ? 0f : 4f;
                    float ouest = Case(croquis, i - 1, j) == lettre ? 0f : marge, est = Case(croquis, i + 1, j) == lettre ? 0f : marge;
                    float nord = Case(croquis, i, j - 1) == lettre ? 0f : marge, sud = Case(croquis, i, j + 1) == lettre ? 0f : marge;
                    Remplir(c.x - caseM / 2f + ouest, c.y - caseM / 2f + sud, c.x + caseM / 2f - est, c.y + caseM / 2f - nord, role.classe);
                }
            // Les lacs : une tache ronde, un peu déformée.
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                    if (Case(croquis, i, j) == 'L')
                    {
                        var c = Centre(i, j);
                        Disque(c, caseM * 0.5f, ClasseBlockout.Eau);
                        for (int k = 0; k < 4; k++)
                            Disque(c + new Vector2((float)(rng.NextDouble() - 0.5) * caseM * 0.6f, (float)(rng.NextDouble() - 0.5) * caseM * 0.6f), caseM * (0.25f + 0.15f * (float)rng.NextDouble()), ClasseBlockout.Eau);
                    }

            // 2. La rivière : les cases « ~ » enchaînées de proche en proche, un axe lissé et un peu ondulé, prolongé jusqu'aux bords.
            var casesRiviere = new List<(int i, int j)>();
            for (int j = 0; j < rows; j++) for (int i = 0; i < cols; i++) if (Case(croquis, i, j) == '~') casesRiviere.Add((i, j));
            var riviere = new List<Vector2>();
            if (casesRiviere.Count > 0)
            {
                var ordre = Enchainer(casesRiviere, cols, rows);
                foreach (var (i, j) in ordre)
                {
                    // L'axe s'écarte des quartiers voisins : la rivière les longe au lieu de les mordre.
                    var fuite = Vector2.zero;
                    foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        var classeVoisine = RoleDe(Case(croquis, i + di, j + dj)).classe;
                        if (classeVoisine != ClasseBlockout.Rien && classeVoisine != ClasseBlockout.Foret && classeVoisine != ClasseBlockout.Eau) fuite -= new Vector2(di, -dj);
                    }
                    var hasard = new Vector2((float)(rng.NextDouble() - 0.5) * caseM * 0.3f, (float)(rng.NextDouble() - 0.5) * caseM * 0.3f);
                    riviere.Add(Centre(i, j) + fuite.normalized * caseM * 0.28f + hasard);
                }
                if (riviere.Count == 1) riviere.Add(riviere[0] + Vector2.right * caseM);
                // Jusqu'aux bords de la carte, dans la direction des bouts.
                riviere.Insert(0, Prolonger(riviere[0], riviere[1], largeur, profondeur));
                riviere.Add(Prolonger(riviere[riviere.Count - 1], riviere[riviere.Count - 2], largeur, profondeur));
                riviere = Lisser(riviere, 6);
                float largeurRiviere = 22f + 10f * (float)rng.NextDouble();
                Bande(riviere, largeurRiviere, ClasseBlockout.Eau);
            }

            // 3. Les routes.
            var routes = new List<GenerateurBlockout.RouteGeneree>();
            void Route(ClasseBlockout classe, List<Vector2> pts)
            {
                if (pts.Count < 2) return;
                routes.Add(new GenerateurBlockout.RouteGeneree { classe = classe, points = pts });
                Bande(pts, GenerateurBlockout.Infos(classe).largeurRoute, classe);
            }
            Rect? boite(char lettre)
            {
                int i0 = cols, i1 = -1, j0 = rows, j1 = -1;
                for (int j = 0; j < rows; j++) for (int i = 0; i < cols; i++) if (Case(croquis, i, j) == lettre) { i0 = Mathf.Min(i0, i); i1 = Mathf.Max(i1, i); j0 = Mathf.Min(j0, j); j1 = Mathf.Max(j1, j); }
                if (i1 < 0) return null;
                // En mètres : x de gauche à droite, z du bas (sud) au haut (nord).
                return new Rect(x0 + i0 * caseM, z1 - (j1 + 1) * caseM, (i1 - i0 + 1) * caseM, (j1 - j0 + 1) * caseM);
            }

            // Le centre-ville : un quadrillage, Main Street au milieu.
            var centre = boite('D');
            if (centre.HasValue)
            {
                var b = centre.Value;
                int rues = Mathf.Max(2, Mathf.RoundToInt(b.height / 70f)), avenues = Mathf.Max(2, Mathf.RoundToInt(b.width / 80f));
                for (int k = 0; k < rues; k++)
                {
                    float z = b.yMax - (k + 0.5f) * b.height / rues;
                    Route(k == rues / 2 ? ClasseBlockout.RoutePrincipale : ClasseBlockout.Rue, new List<Vector2> { new Vector2(b.xMin - 12f, z), new Vector2(b.xMax + 12f, z) });
                }
                for (int k = 0; k < avenues; k++)
                {
                    float x = b.xMin + (k + 0.5f) * b.width / avenues;
                    Route(ClasseBlockout.Rue, new List<Vector2> { new Vector2(x, b.yMax + 12f), new Vector2(x, b.yMin - 12f) });
                }
            }
            // Le résidentiel : des rues plus espacées.
            foreach (var lettre in new[] { 'H', 'C', 'S' })
            {
                var zone = boite(lettre);
                if (!zone.HasValue) continue;
                var b = zone.Value;
                float pasZ = lettre == 'H' ? 95f : 140f, pasX = lettre == 'H' ? 110f : 160f;
                int rues = Mathf.Max(1, Mathf.RoundToInt(b.height / pasZ)), avenues = lettre == 'H' ? Mathf.Max(1, Mathf.RoundToInt(b.width / pasX)) : 0;
                for (int k = 0; k < rues; k++)
                {
                    float z = b.yMax - (k + 0.5f) * b.height / rues;
                    Route(ClasseBlockout.Rue, new List<Vector2> { new Vector2(b.xMin - 10f, z), new Vector2(b.xMax + 10f, z) });
                }
                for (int k = 0; k < avenues; k++)
                {
                    float x = b.xMin + (k + 0.5f) * b.width / avenues;
                    Route(ClasseBlockout.Rue, new List<Vector2> { new Vector2(x, b.yMax + 10f), new Vector2(x, b.yMin - 10f) });
                }
            }

            // Les routes principales : de chaque entrée jusqu'à la rue la plus proche du bord de la ville (le centre-ville,
            // sinon le milieu) — elles se raccordent au réseau —, avec un coude pour ne pas être toutes droites.
            var ville = centre ?? boite('C') ?? boite('H') ?? new Rect(-40f, -40f, 80f, 80f);
            var reseau = new List<List<Vector2>>();
            foreach (var r in routes) reseau.Add(r.points);
            var principales = new List<List<Vector2>>();
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    if (Case(croquis, i, j) != 'X') continue;
                    bool nord = j == 0, sud = j == rows - 1, ouest = i == 0, est = i == cols - 1;
                    if (!nord && !sud && !ouest && !est) continue;
                    var c = Centre(i, j);
                    var entree = new Vector2(ouest ? x0 - 5f : est ? x0 + largeur + 5f : c.x, nord ? z1 + 5f : sud ? z1 - profondeur - 5f : c.y);
                    var bord = PointLePlusProche(ville, entree);
                    // Puis le point du réseau de rues le plus proche de ce bord : la route y aboutit vraiment.
                    var cible = bord;
                    float meilleureRue = float.MaxValue;
                    foreach (var rue in reseau)
                        for (int k = 0; k + 1 < rue.Count; k++)
                        {
                            var p = PointSurSegment(bord, rue[k], rue[k + 1]);
                            float d = Vector2.Distance(bord, p);
                            if (d < meilleureRue) { meilleureRue = d; cible = p; }
                        }
                    var direction = (cible - entree);
                    var coude = Vector2.Lerp(entree, cible, 0.45f) + new Vector2(-direction.y, direction.x).normalized * (float)(rng.NextDouble() - 0.5) * 0.3f * direction.magnitude;
                    var trace = Lisser(new List<Vector2> { entree, Vector2.Lerp(entree, cible, 0.15f), coude, cible }, 4);
                    principales.Add(trace);
                    Route(ClasseBlockout.RoutePrincipale, trace);
                }
            // Les ranchs : une piste jusqu'à la route la plus proche.
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    if (Case(croquis, i, j) != 'R') continue;
                    // Une piste par tache de ranch : seulement depuis sa case la plus au nord-ouest.
                    if (Case(croquis, i - 1, j) == 'R' || Case(croquis, i, j - 1) == 'R') continue;
                    var c = Centre(i, j) + new Vector2(caseM * 0.3f, -caseM * 0.3f);
                    Vector2? proche = null;
                    float meilleure = float.MaxValue;
                    foreach (var trace in principales)
                        for (int k = 0; k + 1 < trace.Count; k++)
                        {
                            var p = PointSurSegment(c, trace[k], trace[k + 1]);
                            float d = Vector2.Distance(c, p);
                            if (d < meilleure) { meilleure = d; proche = p; }
                        }
                    if (!proche.HasValue) continue;
                    Route(ClasseBlockout.Piste, Lisser(new List<Vector2> { proche.Value, Vector2.Lerp(proche.Value, c, 0.5f) + new Vector2((float)(rng.NextDouble() - 0.5) * 30f, (float)(rng.NextDouble() - 0.5) * 30f), c }, 3));
                }

            var carte = GenerateurBlockout.Construire(grille, nx, nz, cellule, largeur, profondeur, routes, nomCarte, "", "le croquis", out bilan);
            bilan = $"Ville générée (graine {croquis.graine}, {largeur:0} × {profondeur:0} m). " + bilan;
            carte.message = $"Ville générée depuis le croquis ({DateTime.Now:yyyy-MM-dd HH:mm}, graine {croquis.graine}). {bilan}";
            return carte;
        }

        // Enchaîne des cases de proche en proche, en partant d'une case au bord (ou de la première).
        static List<(int i, int j)> Enchainer(List<(int i, int j)> cases, int cols, int rows)
        {
            var restantes = new List<(int i, int j)>(cases);
            int depart = restantes.FindIndex(c => c.i == 0 || c.j == 0 || c.i == cols - 1 || c.j == rows - 1);
            if (depart < 0) depart = 0;
            var ordre = new List<(int i, int j)> { restantes[depart] };
            restantes.RemoveAt(depart);
            while (restantes.Count > 0)
            {
                var dernier = ordre[ordre.Count - 1];
                int meilleur = 0;
                float meilleure = float.MaxValue;
                for (int k = 0; k < restantes.Count; k++)
                {
                    float d = (restantes[k].i - dernier.i) * (restantes[k].i - dernier.i) + (restantes[k].j - dernier.j) * (restantes[k].j - dernier.j);
                    if (d < meilleure) { meilleure = d; meilleur = k; }
                }
                ordre.Add(restantes[meilleur]);
                restantes.RemoveAt(meilleur);
            }
            return ordre;
        }

        // Le point hors de la carte dans la direction de « depuis » vers « bout ».
        static Vector2 Prolonger(Vector2 bout, Vector2 depuis, float largeur, float profondeur)
        {
            var d = (bout - depuis).normalized;
            if (d.sqrMagnitude < 1e-6f) d = Vector2.right;
            return bout + d * (largeur + profondeur);
        }

        // Une courbe douce par les points (Catmull-Rom), « subdivisions » morceaux par segment.
        static List<Vector2> Lisser(List<Vector2> pts, int subdivisions)
        {
            if (pts.Count < 3) return pts;
            var r = new List<Vector2>();
            for (int k = 0; k + 1 < pts.Count; k++)
            {
                Vector2 p0 = pts[Mathf.Max(0, k - 1)], p1 = pts[k], p2 = pts[k + 1], p3 = pts[Mathf.Min(pts.Count - 1, k + 2)];
                for (int s = 0; s < subdivisions; s++)
                {
                    float t = s / (float)subdivisions, t2 = t * t, t3 = t2 * t;
                    r.Add(0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            r.Add(pts[pts.Count - 1]);
            return r;
        }

        static Vector2 PointLePlusProche(Rect r, Vector2 p) => new Vector2(Mathf.Clamp(p.x, r.xMin, r.xMax), Mathf.Clamp(p.y, r.yMin, r.yMax));

        static Vector2 PointSurSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float l2 = ab.sqrMagnitude;
            if (l2 < 1e-6f) return a;
            return a + ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
        }
    }
}
