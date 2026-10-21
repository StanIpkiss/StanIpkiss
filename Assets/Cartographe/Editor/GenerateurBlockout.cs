using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Cartographe.Editeur
{
    // Ce que peut représenter une couleur du plan en aplats.
    public enum ClasseBlockout { Rien, RoutePrincipale, Rue, Piste, Eau, CentreVille, Residentiel, Commercial, Entree, Ranch, Foret, Parc }

    // Fabrique un blockout complet à partir d'un plan en couleurs plates : chaque couleur de la légende est une classe
    // (route, eau, quartier…). Les surfaces deviennent des masques (un mesh plat par classe, exactement la forme
    // peinte), les quartiers sont remplis de bâtiments de maquette, les ranchs reçoivent grange et maison, la forêt des
    // arbres. Le résultat est un carte.json ordinaire : la fenêtre l'applique, Claude peut ensuite le reprendre
    // élément par élément (les identifiants ne dépendent que du plan).
    public static class GenerateurBlockout
    {
        public class Classe
        {
            public ClasseBlockout classe;
            public string slug, nom, aPeindre, couleurParDefaut;
            public string couleurSol;                   // le masque au sol (null : rien, le terrain reste visible)
            public float levee;                         // hauteur du masque au-dessus des autres (eau > sols)
            public float largeurRoute;                  // route : largeur de la bande (m) posée sur l'axe du trait peint
            public string couleurRoute;
            public bool ligne;                          // route : ligne jaune discontinue au milieu
            public float largeur, hauteur, profondeur;  // bâtiments de maquette (largeur 0 : aucun)
            public float pasX, pasZ;                    // espacement des bâtiments (m)
            public string couleurBatiment;
            public float densiteArbres;                 // arbres pour 100 m² (0 : aucun)
        }

        public static readonly Classe[] Classes =
        {
            new Classe { classe = ClasseBlockout.Rien, slug = "rien", nom = "Rien (le terrain)", aPeindre = "Fond blanc ou toute autre couleur", couleurParDefaut = "#FFFFFF" },
            new Classe { classe = ClasseBlockout.RoutePrincipale, slug = "route", nom = "Route principale", aPeindre = "Trait noir, 8 m de large environ", couleurParDefaut = "#000000", largeurRoute = 8f, couleurRoute = "#4a4a4e", ligne = true },
            new Classe { classe = ClasseBlockout.Rue, slug = "rue", nom = "Rue", aPeindre = "Trait gris, 6 m", couleurParDefaut = "#808080", largeurRoute = 6f, couleurRoute = "#55534f" },
            new Classe { classe = ClasseBlockout.Piste, slug = "piste", nom = "Piste de terre", aPeindre = "Trait brun, 4 m", couleurParDefaut = "#8B5A2B", largeurRoute = 4f, couleurRoute = "#9b7b52" },
            new Classe { classe = ClasseBlockout.Eau, slug = "eau", nom = "Eau (rivière, lac)", aPeindre = "Bleu", couleurParDefaut = "#0000FF", couleurSol = "#3f86a8", levee = 0.01f },
            new Classe { classe = ClasseBlockout.CentreVille, slug = "centre", nom = "Centre-ville", aPeindre = "Rouge : commerces collés sur deux étages", couleurParDefaut = "#FF0000", couleurSol = "#8d8880",
                largeur = 12f, hauteur = 9f, profondeur = 14f, pasX = 13f, pasZ = 20f, couleurBatiment = "#a0522d" },
            new Classe { classe = ClasseBlockout.Residentiel, slug = "maison", nom = "Résidentiel", aPeindre = "Vert clair : des maisons", couleurParDefaut = "#00FF00", couleurSol = "#8f9c5e",
                largeur = 11f, hauteur = 6f, profondeur = 9f, pasX = 18f, pasZ = 22f, couleurBatiment = "#d9c9a3" },
            new Classe { classe = ClasseBlockout.Commercial, slug = "commerce", nom = "Zone commerciale", aPeindre = "Magenta : grands bâtiments et parkings", couleurParDefaut = "#FF00FF", couleurSol = "#6e6c6a",
                largeur = 40f, hauteur = 8f, profondeur = 25f, pasX = 52f, pasZ = 40f, couleurBatiment = "#9a9a9a" },
            new Classe { classe = ClasseBlockout.Entree, slug = "entree", nom = "Entrée de ville / services", aPeindre = "Orange : station-service, motel, diner", couleurParDefaut = "#FF8000", couleurSol = "#9a9284",
                largeur = 18f, hauteur = 6f, profondeur = 12f, pasX = 26f, pasZ = 24f, couleurBatiment = "#c08a5a" },
            new Classe { classe = ClasseBlockout.Ranch, slug = "ranch", nom = "Ranch", aPeindre = "Jaune : une grange, une maison, le pâturage", couleurParDefaut = "#FFFF00", couleurSol = "#a4a86a" },
            new Classe { classe = ClasseBlockout.Foret, slug = "foret", nom = "Forêt", aPeindre = "Vert foncé : des arbres", couleurParDefaut = "#006400", densiteArbres = 1.2f },
            new Classe { classe = ClasseBlockout.Parc, slug = "parc", nom = "Parc / pelouse", aPeindre = "Cyan : pelouse, quelques arbres", couleurParDefaut = "#00FFFF", couleurSol = "#6f9a45", densiteArbres = 0.3f },
        };

        public static Classe Infos(ClasseBlockout classe) => Array.Find(Classes, c => c.classe == classe) ?? Classes[0];

        public static LegendeJson[] LegendeParDefaut()
        {
            var legende = new List<LegendeJson>();
            foreach (var c in Classes)
                if (c.classe != ClasseBlockout.Rien) legende.Add(new LegendeJson { couleur = c.couleurParDefaut, classe = c.classe.ToString() });
            return legende.ToArray();
        }

        // Le plan doit se lire pixel par pixel, sans compression ni lissage (les aplats restent des aplats).
        public static Texture2D ChargerLisible(string chemin)
        {
            // Un fichier que Claude vient d'écrire n'est pas encore importé.
            if (AssetImporter.GetAtPath(chemin) == null && File.Exists(chemin)) AssetDatabase.ImportAsset(chemin, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(chemin) is TextureImporter importeur)
            {
                bool changer = !importeur.isReadable || importeur.textureCompression != TextureImporterCompression.Uncompressed
                               || importeur.npotScale != TextureImporterNPOTScale.None || importeur.mipmapEnabled || importeur.maxTextureSize < 8192;
                if (changer)
                {
                    importeur.isReadable = true;
                    importeur.textureCompression = TextureImporterCompression.Uncompressed;
                    importeur.npotScale = TextureImporterNPOTScale.None;
                    importeur.mipmapEnabled = false;
                    importeur.filterMode = FilterMode.Point;
                    importeur.maxTextureSize = 8192;
                    importeur.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
        }

        public class RouteGeneree
        {
            public ClasseBlockout classe;
            public List<Vector2> points;   // en mètres (x, z)
        }

        // Génère la carte depuis un plan en couleurs. « largeurCarte » : la largeur du plan en mètres ; « cellule » : le
        // côté d'une case d'analyse.
        public static CarteJson Generer(Texture2D image, string cheminImage, LegendeJson[] legende, float largeurCarte, float toleranceCouleur,
            float cellule, string nomCarte, out string bilan)
        {
            float profondeurCarte = largeurCarte * image.height / image.width;
            cellule = Mathf.Clamp(cellule, 0.25f, 10f);
            int nx = Mathf.Max(1, Mathf.RoundToInt(largeurCarte / cellule)), nz = Mathf.Max(1, Mathf.RoundToInt(profondeurCarte / cellule));
            var grille = Classer(image, legende, toleranceCouleur, nx, nz, out int couleursValides);
            // Les petites taches (anticrénelage, bruit) disparaissent ; une image qui n'est pas en aplats est signalée.
            float fragmentation = Nettoyer(grille, nx, nz, Mathf.CeilToInt(6f / (cellule * cellule)));

            // Les routes : l'axe de chaque trait peint (squelette du masque), sur une grille d'un mètre : assez fin, et vite fait.
            float celluleRoute = Mathf.Max(cellule, 1f);
            int nxR = Mathf.Max(1, Mathf.RoundToInt(largeurCarte / celluleRoute)), nzR = Mathf.Max(1, Mathf.RoundToInt(profondeurCarte / celluleRoute));
            var grilleRoute = grille;
            if (nxR != nx || nzR != nz)
            {
                grilleRoute = Classer(image, legende, toleranceCouleur, nxR, nzR, out _);
                Nettoyer(grilleRoute, nxR, nzR, Mathf.CeilToInt(6f / (celluleRoute * celluleRoute)));
            }
            float x0 = -largeurCarte / 2f, z1 = profondeurCarte / 2f;
            var routes = new List<RouteGeneree>();
            foreach (var c in Classes)
            {
                if (c.largeurRoute <= 0f) continue;
                foreach (var trace in Squelettes(grilleRoute, nxR, nzR, c.classe, celluleRoute))
                {
                    var pts = new List<Vector2>(trace.Count);
                    foreach (var p in trace) pts.Add(new Vector2(x0 + p.x * celluleRoute, z1 - p.y * celluleRoute));
                    routes.Add(new RouteGeneree { classe = c.classe, points = pts });
                }
            }

            var carte = Construire(grille, nx, nz, cellule, largeurCarte, profondeurCarte, routes, nomCarte, cheminImage, "le plan en couleurs", out bilan);
            if (couleursValides == 0) bilan += " Aucune couleur de légende valide !";
            else if (carte.elements.Length == 0) bilan += " Aucune couleur de la légende n'a été reconnue sur l'image : vérifie les couleurs peintes, ou augmente la tolérance.";
            if (fragmentation > 0.35f)
                bilan += $" ATTENTION : {fragmentation:P0} des cases reconnues sont de petites taches : cette image n'est pas un plan en aplats " +
                         "(une photo ou une carte dessinée ne convient pas), le résultat est du bruit.";
            carte.message = $"Blockout généré automatiquement depuis le plan en couleurs ({DateTime.Now:yyyy-MM-dd HH:mm}). {bilan}";
            return carte;
        }

        // Construit la carte depuis une grille de classes (j = 0 au nord) et des routes déjà tracées : surfaces,
        // bâtiments de maquette, ranchs, arbres, routes. Sert au plan en couleurs comme au générateur de ville.
        public static CarteJson Construire(ClasseBlockout[] grille, int nx, int nz, float cellule, float largeurCarte, float profondeurCarte,
            List<RouteGeneree> routes, string nomCarte, string imagePlan, string origine, out string bilan)
        {
            float x0 = -largeurCarte / 2f, z1 = profondeurCarte / 2f;   // le coin nord-ouest de la case (0, 0)
            var elements = new List<ElementJson>();
            var compte = new Dictionary<string, int>();
            var rng = new System.Random(7);
            bool sapin = PrefabExiste("Sapin"), arbre = PrefabExiste("Arbre");
            int arbres = 0;

            foreach (var c in Classes)
            {
                if (c.classe == ClasseBlockout.Rien) continue;
                int cases = 0;
                foreach (var g in grille) if (g == c.classe) cases++;
                if (cases == 0) continue;
                compte[c.nom] = 0;

                // La surface peinte, telle quelle.
                if (c.couleurSol != null)
                    elements.Add(new ElementJson
                    {
                        id = "sol-" + c.slug, type = "masque", groupe = "Surfaces", etiquette = c.nom + " (surface)", couleur = c.couleurSol,
                        y = c.levee, cellule = cellule, origineX = x0, origineZ = z1, lignes = Lignes(grille, nx, nz, c.classe),
                    });

                // Les bâtiments de maquette, en rangées, là où ils tiennent entièrement dans la surface.
                if (c.largeur > 0f) compte[c.nom] += RemplirBatiments(elements, grille, nx, nz, c, cellule, x0, z1);
                if (c.classe == ClasseBlockout.Ranch) compte[c.nom] += Ranchs(elements, grille, nx, nz, c, cellule, x0, z1);

                // Les arbres, au hasard sur les cases de la classe.
                if (c.densiteArbres > 0f)
                {
                    double proba = c.densiteArbres / 100.0 * cellule * cellule;
                    int n = 0;
                    for (int j = 0; j < nz && arbres < 2500; j++)
                        for (int i = 0; i < nx && arbres < 2500; i++)
                        {
                            if (grille[i + j * nx] != c.classe || rng.NextDouble() >= proba) continue;
                            n++;
                            arbres++;
                            float x = x0 + (i + 0.5f) * cellule + (float)(rng.NextDouble() - 0.5) * cellule;
                            float z = z1 - (j + 0.5f) * cellule + (float)(rng.NextDouble() - 0.5) * cellule;
                            bool pin = rng.NextDouble() < 0.7;
                            string prefab = pin ? (sapin ? "Sapin" : arbre ? "Arbre" : null) : (arbre ? "Arbre" : sapin ? "Sapin" : null);
                            var e = prefab != null
                                ? new ElementJson { type = "prefab", prefab = prefab }
                                : new ElementJson { type = "bloc", forme = "cylindre", largeur = 3f, hauteur = pin ? 9f : 6f, profondeur = 3f, couleur = "#2f5e2f" };
                            e.id = $"{c.slug}-arbre-{n:0000}";
                            e.groupe = c.nom;
                            e.etiquette = "Arbre";
                            e.x = x;
                            e.z = z;
                            e.angle = (float)(rng.NextDouble() * 360);
                            elements.Add(e);
                        }
                    compte[c.nom] += n;
                }
            }

            // Les routes, en bandes lisses qui suivent le terrain, avec une ligne jaune pour les routes principales.
            int numero = 0;
            foreach (var r in routes ?? new List<RouteGeneree>())
            {
                if (r.points == null || r.points.Count < 2) continue;
                var c = Infos(r.classe);
                numero++;
                var pts = new PointJson[r.points.Count];
                for (int k = 0; k < pts.Length; k++) pts[k] = new PointJson { x = r.points[k].x, z = r.points[k].y };
                elements.Add(new ElementJson
                {
                    id = $"{c.slug}-{numero:000}", type = "route", groupe = "Routes", etiquette = c.nom, largeur = c.largeurRoute > 0f ? c.largeurRoute : 6f,
                    couleur = c.couleurRoute ?? "#4a4a4e", ligne = c.ligne, points = pts,
                });
                compte[c.nom] = compte.TryGetValue(c.nom, out int deja) ? deja + 1 : 1;
            }

            var lignesBilan = new List<string>();
            foreach (var paire in compte) lignesBilan.Add($"{paire.Key} : {paire.Value}");
            bilan = $"Blockout généré depuis {origine} : {elements.Count} éléments sur {nx} × {nz} cases de {cellule} m ({string.Join(", ", lignesBilan)}).";
            return new CarteJson
            {
                nom = nomCarte,
                message = $"Blockout généré depuis {origine} ({DateTime.Now:yyyy-MM-dd HH:mm}). {bilan}",
                retoursTraites = new string[0],
                plan = new PlanJson { image = imagePlan ?? "", centreX = 0f, centreZ = 0f, largeur = largeurCarte, profondeur = profondeurCarte },
                sol = new SolJson { taille = 0f, couleur = "#8f9a5a" },
                elements = elements.ToArray(),
            };
        }

        // Chaque case (j = 0 au nord) prend la classe de la couleur de légende la plus proche du pixel sous son centre,
        // ou « rien » si aucune n'est à moins de la tolérance.
        public static ClasseBlockout[] Classer(Texture2D image, LegendeJson[] legende, float toleranceCouleur, int nx, int nz, out int couleursValides)
        {
            var couleurs = new List<(Color32 couleur, ClasseBlockout classe)>();
            foreach (var entree in legende ?? new LegendeJson[0])
            {
                if (!ColorUtility.TryParseHtmlString(entree.couleur ?? "", out var couleur)) continue;
                if (!Enum.TryParse(entree.classe ?? "", out ClasseBlockout classe) || classe == ClasseBlockout.Rien) continue;
                couleurs.Add((couleur, classe));
            }
            couleursValides = couleurs.Count;
            int largeurPx = image.width, hauteurPx = image.height;
            var pixels = image.GetPixels32();
            var grille = new ClasseBlockout[nx * nz];
            float tolerance2 = toleranceCouleur * toleranceCouleur;
            for (int j = 0; j < nz; j++)
            {
                int py = Mathf.Clamp((int)((j + 0.5f) / nz * hauteurPx), 0, hauteurPx - 1);
                int rangee = (hauteurPx - 1 - py) * largeurPx;   // les pixels de Unity partent du bas
                for (int i = 0; i < nx; i++)
                {
                    int px = Mathf.Clamp((int)((i + 0.5f) / nx * largeurPx), 0, largeurPx - 1);
                    var p = pixels[rangee + px];
                    float meilleure = tolerance2;
                    var classe = ClasseBlockout.Rien;
                    foreach (var (couleur, c) in couleurs)
                    {
                        float dr = p.r - couleur.r, dg = p.g - couleur.g, db = p.b - couleur.b;
                        float d = dr * dr + dg * dg + db * db;
                        if (d < meilleure) { meilleure = d; classe = c; }
                    }
                    grille[i + j * nx] = classe;
                }
            }
            return grille;
        }

        // Les taches de moins de « minimum » cases redeviennent « rien ». Rend la part des cases reconnues qui étaient
        // dans des taches de moins de 60 cases : élevée, l'image n'est pas en aplats.
        public static float Nettoyer(ClasseBlockout[] grille, int nx, int nz, int minimum)
        {
            var vu = new bool[grille.Length];
            long reconnues = 0, petites = 0;
            var file = new Queue<int>();
            var cellules = new List<int>();
            for (int depart = 0; depart < grille.Length; depart++)
            {
                if (grille[depart] == ClasseBlockout.Rien || vu[depart]) continue;
                var classe = grille[depart];
                cellules.Clear();
                file.Enqueue(depart);
                vu[depart] = true;
                while (file.Count > 0)
                {
                    int k = file.Dequeue();
                    cellules.Add(k);
                    int i = k % nx, j = k / nx;
                    foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int ni = i + di, nj = j + dj;
                        if (ni < 0 || nj < 0 || ni >= nx || nj >= nz) continue;
                        int nk = ni + nj * nx;
                        if (grille[nk] == classe && !vu[nk]) { vu[nk] = true; file.Enqueue(nk); }
                    }
                }
                reconnues += cellules.Count;
                if (cellules.Count < 60) petites += cellules.Count;
                if (cellules.Count < minimum) foreach (int k in cellules) grille[k] = ClasseBlockout.Rien;
            }
            return reconnues == 0 ? 0f : (float)petites / reconnues;
        }

        // L'échelle du plan, déduite de l'épaisseur des traits de route : une route principale fait 8 m, une rue 6 m, une
        // piste 4 m. Rend les mètres par pixel, ou 0 s'il n'y a pas de route (l'explication le dit).
        public static float MetresParPixel(Texture2D image, LegendeJson[] legende, float toleranceCouleur, out string explication)
        {
            int nx = Mathf.Min(image.width, 1024), nz = Mathf.Max(1, Mathf.RoundToInt(nx * image.height / (float)image.width));
            var grille = Classer(image, legende, toleranceCouleur, nx, nz, out _);
            Nettoyer(grille, nx, nz, 3);
            float cellulePx = image.width / (float)nx;
            double somme = 0, poids = 0;
            var details = new List<string>();
            foreach (var (classe, largeurM, nom) in new[] { (ClasseBlockout.RoutePrincipale, 8f, "routes principales"), (ClasseBlockout.Rue, 6f, "rues"), (ClasseBlockout.Piste, 4f, "pistes") })
            {
                float epaisseur = EpaisseurMoyenne(grille, nx, nz, classe, out int cases);
                if (cases < 20 || epaisseur <= 0f) continue;
                float epaisseurPx = epaisseur * cellulePx;
                somme += largeurM / epaisseurPx * cases;
                poids += cases;
                details.Add($"{nom} : {epaisseurPx:0.#} px de large pour {largeurM} m");
            }
            if (poids == 0)
            {
                explication = "pas de route sur le plan, impossible de déduire l'échelle";
                return 0f;
            }
            float resultat = (float)(somme / poids);
            explication = string.Join(", ", details) + $" → {resultat:0.###} m par pixel";
            return resultat;
        }

        // L'épaisseur moyenne (en cases) des traits d'une classe : quatre fois la distance moyenne au bord (transformée de
        // distance « chamfer » 3-4, qui marche dans toutes les directions).
        static float EpaisseurMoyenne(ClasseBlockout[] grille, int nx, int nz, ClasseBlockout classe, out int cases)
        {
            const int Infini = 1 << 28;
            var d = new int[grille.Length];
            cases = 0;
            for (int k = 0; k < d.Length; k++)
            {
                bool dedans = grille[k] == classe;
                d[k] = dedans ? Infini : 0;
                if (dedans) cases++;
            }
            if (cases == 0) return 0f;
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int k = i + j * nx;
                    if (d[k] == 0) continue;
                    int m = i == 0 || j == 0 ? 3 : d[k];   // le bord de l'image compte comme l'extérieur
                    if (i > 0) m = Math.Min(m, d[k - 1] + 3);
                    if (j > 0)
                    {
                        m = Math.Min(m, d[k - nx] + 3);
                        if (i > 0) m = Math.Min(m, d[k - nx - 1] + 4);
                        if (i < nx - 1) m = Math.Min(m, d[k - nx + 1] + 4);
                    }
                    d[k] = m;
                }
            for (int j = nz - 1; j >= 0; j--)
                for (int i = nx - 1; i >= 0; i--)
                {
                    int k = i + j * nx;
                    if (d[k] == 0) continue;
                    int m = i == nx - 1 || j == nz - 1 ? Math.Min(d[k], 3) : d[k];
                    if (i < nx - 1) m = Math.Min(m, d[k + 1] + 3);
                    if (j < nz - 1)
                    {
                        m = Math.Min(m, d[k + nx] + 3);
                        if (i < nx - 1) m = Math.Min(m, d[k + nx + 1] + 4);
                        if (i > 0) m = Math.Min(m, d[k + nx - 1] + 4);
                    }
                    d[k] = m;
                }
            double somme = 0;
            for (int k = 0; k < d.Length; k++) if (grille[k] == classe) somme += d[k] / 3.0;
            // Sur une bande de t cases, les distances vont de 1 (au bord) à t/2 : leur moyenne vaut t/4 + 0,5.
            return (float)(4.0 * (somme / cases - 0.5));
        }

        // Une image des classes reconnues (une couleur de légende par case, blanc pour rien) : l'aperçu de la fenêtre.
        public static Texture2D ImageDesClasses(ClasseBlockout[] grille, int nx, int nz)
        {
            var texture = new Texture2D(nx, nz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[nx * nz];
            var couleurs = new Dictionary<ClasseBlockout, Color32>();
            foreach (var c in Classes)
                couleurs[c.classe] = ColorUtility.TryParseHtmlString(c.couleurParDefaut, out var couleur) ? (Color32)couleur : new Color32(255, 255, 255, 255);
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                    pixels[i + (nz - 1 - j) * nx] = couleurs[grille[i + j * nx]];
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        // ───────────────────────── Les routes : du trait peint à l'axe ─────────────────────────

        // Les axes des traits d'une classe, en coordonnées de cases (centre de case) : le masque est aminci jusqu'à une
        // ligne d'une case, découpée aux carrefours et aux bouts, débarrassée des petites branches, puis simplifiée.
        static List<List<Vector2>> Squelettes(ClasseBlockout[] grille, int nx, int nz, ClasseBlockout classe, float cellule)
        {
            var resultat = new List<List<Vector2>>();
            var s = new bool[nx * nz];
            int total = 0;
            for (int k = 0; k < s.Length; k++)
            {
                s[k] = grille[k] == classe;
                if (s[k]) total++;
            }
            if (total == 0) return resultat;
            Amincir(s, nx, nz);

            var degre = new int[nx * nz];
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int k = i + j * nx;
                    if (!s[k]) continue;
                    int d = 0;
                    for (int dj = -1; dj <= 1; dj++)
                        for (int di = -1; di <= 1; di++)
                        {
                            if (di == 0 && dj == 0) continue;
                            int ni = i + di, nj = j + dj;
                            if (ni >= 0 && nj >= 0 && ni < nx && nj < nz && s[ni + nj * nx]) d++;
                        }
                    degre[k] = d;
                }

            // Les nœuds (bouts et carrefours) voisins forment des amas : un amas est un seul carrefour du graphe (le
            // squelette d'un croisement fait souvent plusieurs cases de degré 3 côte à côte).
            var amas = new int[nx * nz];
            for (int k = 0; k < amas.Length; k++) amas[k] = -1;
            var centres = new List<Vector2>();
            var file = new Queue<int>();
            for (int k = 0; k < s.Length; k++)
            {
                if (!s[k] || degre[k] == 2 || amas[k] >= 0) continue;
                int id = centres.Count;
                float sx = 0f, sz = 0f;
                int n = 0;
                amas[k] = id;
                file.Enqueue(k);
                while (file.Count > 0)
                {
                    int c = file.Dequeue();
                    int ci = c % nx, cj = c / nx;
                    sx += ci + 0.5f;
                    sz += cj + 0.5f;
                    n++;
                    for (int dj = -1; dj <= 1; dj++)
                        for (int di = -1; di <= 1; di++)
                        {
                            if (di == 0 && dj == 0) continue;
                            int ni = ci + di, nj = cj + dj;
                            if (ni < 0 || nj < 0 || ni >= nx || nj >= nz) continue;
                            int nk = ni + nj * nx;
                            if (s[nk] && degre[nk] != 2 && amas[nk] < 0) { amas[nk] = id; file.Enqueue(nk); }
                        }
                }
                centres.Add(new Vector2(sx / n, sz / n));
            }

            // Les tronçons, d'amas en amas le long des cases de degré 2 (leurs bouts sont les centres des amas).
            var troncons = new List<Troncon>();
            var consomme = new bool[nx * nz];
            for (int k = 0; k < s.Length; k++)
            {
                if (!s[k] || degre[k] == 2) continue;
                int i = k % nx, j = k / nx;
                for (int dj = -1; dj <= 1; dj++)
                    for (int di = -1; di <= 1; di++)
                    {
                        if (di == 0 && dj == 0) continue;
                        int ni = i + di, nj = j + dj;
                        if (ni < 0 || nj < 0 || ni >= nx || nj >= nz || !s[ni + nj * nx]) continue;
                        int nk = ni + nj * nx;
                        if (degre[nk] != 2)
                        {
                            if (amas[nk] != amas[k] && nk > k) troncons.Add(new Troncon { a = amas[k], b = amas[nk], pts = new List<Vector2> { centres[amas[k]], centres[amas[nk]] } });
                            continue;
                        }
                        if (consomme[nk]) continue;
                        var pts = new List<Vector2> { centres[amas[k]] };
                        int ci = ni, cj = nj, li = i, lj = j;
                        consomme[nk] = true;
                        pts.Add(new Vector2(ci + 0.5f, cj + 0.5f));
                        int bout = -1;
                        while (bout < 0)
                        {
                            // Un nœud voisin termine le tronçon ; sinon on avance sur la case de degré 2 pas encore vue.
                            int suivant = -1;
                            for (int ej = -1; ej <= 1 && bout < 0; ej++)
                                for (int ei = -1; ei <= 1; ei++)
                                {
                                    if (ei == 0 && ej == 0) continue;
                                    int ti = ci + ei, tj = cj + ej;
                                    if (ti < 0 || tj < 0 || ti >= nx || tj >= nz || (ti == li && tj == lj)) continue;
                                    int tk = ti + tj * nx;
                                    if (!s[tk]) continue;
                                    if (degre[tk] != 2) { bout = tk; break; }
                                    if (!consomme[tk] && suivant < 0) suivant = tk;
                                }
                            if (bout >= 0 || suivant < 0) break;
                            li = ci;
                            lj = cj;
                            ci = suivant % nx;
                            cj = suivant / nx;
                            consomme[suivant] = true;
                            pts.Add(new Vector2(ci + 0.5f, cj + 0.5f));
                        }
                        if (bout < 0) continue;   // une bavure sans issue
                        pts.Add(centres[amas[bout]]);
                        troncons.Add(new Troncon { a = amas[k], b = amas[bout], pts = pts });
                    }
            }
            // Les boucles sans aucun nœud (une piste qui tourne en rond).
            for (int k = 0; k < s.Length; k++)
            {
                if (!s[k] || degre[k] != 2 || consomme[k]) continue;
                var pts = new List<Vector2>();
                int ci = k % nx, cj = k / nx, li = -1, lj = -1;
                while (true)
                {
                    consomme[ci + cj * nx] = true;
                    pts.Add(new Vector2(ci + 0.5f, cj + 0.5f));
                    int si = -1, sj = -1;
                    for (int ej = -1; ej <= 1 && si < 0; ej++)
                        for (int ei = -1; ei <= 1; ei++)
                        {
                            if (ei == 0 && ej == 0) continue;
                            int ti = ci + ei, tj = cj + ej;
                            if (ti < 0 || tj < 0 || ti >= nx || tj >= nz || (ti == li && tj == lj)) continue;
                            if (s[ti + tj * nx] && !consomme[ti + tj * nx]) { si = ti; sj = tj; break; }
                        }
                    if (si < 0) break;
                    li = ci;
                    lj = cj;
                    ci = si;
                    cj = sj;
                }
                if (pts.Count >= 3)
                {
                    pts.Add(pts[0]);
                    troncons.Add(new Troncon { a = -1, b = -1, pts = pts });
                }
            }

            // Élagage : une impasse (amas où n'arrive qu'un tronçon) de moins de 15 m est une bavure de l'amincissement,
            // comme une petite boucle qui part d'un amas et y revient.
            float minimum = 15f / cellule;
            troncons.RemoveAll(tr => tr.a >= 0 && tr.a == tr.b && Longueur(tr.pts) < minimum);
            bool change = true;
            while (change)
            {
                change = false;
                var incidence = Incidences(troncons, centres.Count);
                for (int t = troncons.Count - 1; t >= 0; t--)
                {
                    var tr = troncons[t];
                    if (tr.a < 0) continue;
                    bool impasse = incidence[tr.a] == 1 || incidence[tr.b] == 1;
                    if (impasse && Longueur(tr.pts) < minimum) { troncons.RemoveAt(t); change = true; }
                }
            }

            // Recollage par amas : deux tronçons → une seule route ; trois ou plus → la paire la plus alignée continue
            // tout droit, les branches restent des routes à part.
            change = true;
            while (change)
            {
                change = false;
                var parAmas = new List<(int t, bool debut)>[centres.Count];
                for (int t = 0; t < troncons.Count; t++)
                {
                    var tr = troncons[t];
                    if (tr.a < 0) continue;
                    (parAmas[tr.a] ??= new List<(int, bool)>()).Add((t, true));
                    (parAmas[tr.b] ??= new List<(int, bool)>()).Add((t, false));
                }
                for (int x = 0; x < centres.Count && !change; x++)
                {
                    var liste = parAmas[x];
                    if (liste == null || liste.Count < 2) continue;
                    int p = -1, q = -1;
                    if (liste.Count == 2 && liste[0].t != liste[1].t) { p = 0; q = 1; }
                    else
                    {
                        float meilleur = -0.6f;
                        for (int u = 0; u < liste.Count; u++)
                            for (int v = u + 1; v < liste.Count; v++)
                            {
                                if (liste[u].t == liste[v].t) continue;
                                float d = Vector2.Dot(DirectionDepuis(troncons[liste[u].t], liste[u].debut), DirectionDepuis(troncons[liste[v].t], liste[v].debut));
                                if (d < meilleur) { meilleur = d; p = u; q = v; }
                            }
                    }
                    if (p < 0) continue;
                    var t1 = troncons[liste[p].t];
                    var t2 = troncons[liste[q].t];
                    // t1 orienté pour finir en x, t2 pour y commencer ; le centre de x n'est gardé qu'une fois.
                    var pts = new List<Vector2>(t1.pts);
                    if (liste[p].debut) pts.Reverse();
                    int depart1 = liste[p].debut ? t1.b : t1.a;
                    var suite = new List<Vector2>(t2.pts);
                    int arrivee2 = t2.b;
                    if (!liste[q].debut) { suite.Reverse(); arrivee2 = t2.a; }
                    for (int m = 1; m < suite.Count; m++) pts.Add(suite[m]);
                    var fusionne = new Troncon { a = depart1, b = arrivee2, pts = pts };
                    int i1 = liste[p].t, i2 = liste[q].t;
                    troncons[i1] = fusionne;
                    troncons.RemoveAt(i2);
                    change = true;
                }
            }

            foreach (var tr in troncons)
                if (tr.pts.Count >= 2 && Longueur(tr.pts) >= 1f) resultat.Add(Simplifier(tr.pts, 1.2f / cellule));
            return resultat;
        }

        class Troncon
        {
            public int a, b;              // les amas aux deux bouts (-1 : une boucle fermée)
            public List<Vector2> pts;     // en cases, du centre de « a » au centre de « b »
        }

        static int[] Incidences(List<Troncon> troncons, int nombreAmas)
        {
            var incidence = new int[nombreAmas];
            foreach (var tr in troncons)
            {
                if (tr.a < 0) continue;
                incidence[tr.a]++;
                incidence[tr.b]++;
            }
            return incidence;
        }

        // La direction du tronçon en partant de l'un de ses bouts (sur ses 6 premières cases).
        static Vector2 DirectionDepuis(Troncon tr, bool depuisDebut)
        {
            var p = tr.pts;
            int n = p.Count, k = Mathf.Min(6, n - 1);
            Vector2 d = depuisDebut ? p[k] - p[0] : p[n - 1 - k] - p[n - 1];
            return d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.zero;
        }

        static float Longueur(List<Vector2> t)
        {
            float l = 0f;
            for (int i = 1; i < t.Count; i++) l += Vector2.Distance(t[i - 1], t[i]);
            return l;
        }

        // Amincissement de Zhang-Suen : le masque fond jusqu'à une ligne d'une case au milieu de chaque trait.
        static void Amincir(bool[] s, int nx, int nz)
        {
            var aEffacer = new List<int>();
            bool change = true;
            while (change)
            {
                change = false;
                for (int etape = 0; etape < 2; etape++)
                {
                    aEffacer.Clear();
                    for (int j = 1; j < nz - 1; j++)
                        for (int i = 1; i < nx - 1; i++)
                        {
                            int k = i + j * nx;
                            if (!s[k]) continue;
                            bool p2 = s[k - nx], p3 = s[k - nx + 1], p4 = s[k + 1], p5 = s[k + nx + 1], p6 = s[k + nx], p7 = s[k + nx - 1], p8 = s[k - 1], p9 = s[k - nx - 1];
                            int b = (p2 ? 1 : 0) + (p3 ? 1 : 0) + (p4 ? 1 : 0) + (p5 ? 1 : 0) + (p6 ? 1 : 0) + (p7 ? 1 : 0) + (p8 ? 1 : 0) + (p9 ? 1 : 0);
                            if (b < 2 || b > 6) continue;
                            int a = (!p2 && p3 ? 1 : 0) + (!p3 && p4 ? 1 : 0) + (!p4 && p5 ? 1 : 0) + (!p5 && p6 ? 1 : 0)
                                    + (!p6 && p7 ? 1 : 0) + (!p7 && p8 ? 1 : 0) + (!p8 && p9 ? 1 : 0) + (!p9 && p2 ? 1 : 0);
                            if (a != 1) continue;
                            bool ok = etape == 0 ? !(p2 && p4 && p6) && !(p4 && p6 && p8) : !(p2 && p4 && p8) && !(p2 && p6 && p8);
                            if (ok) aEffacer.Add(k);
                        }
                    foreach (int k in aEffacer) s[k] = false;
                    if (aEffacer.Count > 0) change = true;
                }
            }
        }

        // Douglas-Peucker : garde les points qui s'écartent de plus de « tolerance » de la corde.
        static List<Vector2> Simplifier(List<Vector2> pts, float tolerance)
        {
            if (pts.Count < 3) return pts;
            var garder = new bool[pts.Count];
            garder[0] = garder[pts.Count - 1] = true;
            var pile = new Stack<(int, int)>();
            pile.Push((0, pts.Count - 1));
            while (pile.Count > 0)
            {
                var (a, b) = pile.Pop();
                float max = 0f;
                int indice = -1;
                for (int i = a + 1; i < b; i++)
                {
                    float d = DistanceAuSegment(pts[i], pts[a], pts[b]);
                    if (d > max) { max = d; indice = i; }
                }
                if (indice < 0 || max <= tolerance) continue;
                garder[indice] = true;
                pile.Push((a, indice));
                pile.Push((indice, b));
            }
            var resultat = new List<Vector2>();
            for (int i = 0; i < pts.Count; i++) if (garder[i]) resultat.Add(pts[i]);
            return resultat;
        }

        static float DistanceAuSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float l2 = ab.sqrMagnitude;
            if (l2 < 1e-6f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
            return Vector2.Distance(p, a + ab * t);
        }

        static bool PrefabExiste(string nom)
        {
            foreach (var guid in AssetDatabase.FindAssets($"{nom} t:Prefab"))
                if (Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid)) == nom) return true;
            return false;
        }

        // Les cases pleines d'une classe, rangée par rangée, en suites contiguës.
        static LigneJson[] Lignes(ClasseBlockout[] grille, int nx, int nz, ClasseBlockout classe)
        {
            var lignes = new List<LigneJson>();
            for (int j = 0; j < nz; j++)
            {
                int i = 0;
                while (i < nx)
                {
                    if (grille[i + j * nx] != classe) { i++; continue; }
                    int debut = i;
                    while (i < nx && grille[i + j * nx] == classe) i++;
                    lignes.Add(new LigneJson { j = j, i0 = debut, i1 = i - 1 });
                }
            }
            return lignes.ToArray();
        }

        static bool Plein(ClasseBlockout[] grille, int nx, int nz, ClasseBlockout classe, int i0, int j0, int largeur, int profondeur)
        {
            if (i0 < 0 || j0 < 0 || i0 + largeur > nx || j0 + profondeur > nz) return false;
            for (int j = j0; j < j0 + profondeur; j++)
                for (int i = i0; i < i0 + largeur; i++)
                    if (grille[i + j * nx] != classe) return false;
            return true;
        }

        static ElementJson Bloc(string id, float x, float z, float largeur, float hauteur, float profondeur, string couleur, string groupe, string etiquette, float angle = 0f) =>
            new ElementJson { id = id, type = "bloc", forme = "cube", x = x, z = z, angle = angle, largeur = largeur, hauteur = hauteur, profondeur = profondeur,
                              couleur = couleur, groupe = groupe, etiquette = etiquette };

        // Des bâtiments en rangées régulières, chacun entièrement dans la surface (une case de marge).
        static int RemplirBatiments(List<ElementJson> elements, ClasseBlockout[] grille, int nx, int nz, Classe c, float cellule, float x0, float z1)
        {
            int wi = Mathf.CeilToInt(c.largeur / cellule), dj = Mathf.CeilToInt(c.profondeur / cellule);
            int pasI = Mathf.Max(wi + 1, Mathf.RoundToInt(c.pasX / cellule)), pasJ = Mathf.Max(dj + 1, Mathf.RoundToInt(c.pasZ / cellule));
            int n = 0;
            for (int j = 1; j + dj + 1 <= nz; j += pasJ)
                for (int i = 1; i + wi + 1 <= nx; i += pasI)
                {
                    if (!Plein(grille, nx, nz, c.classe, i - 1, j - 1, wi + 2, dj + 2)) continue;
                    n++;
                    float x = x0 + (i + wi / 2f) * cellule, z = z1 - (j + dj / 2f) * cellule;
                    elements.Add(Bloc($"{c.slug}-{n:000}", x, z, c.largeur, c.hauteur, c.profondeur, c.couleurBatiment, c.nom, $"{c.nom} (maquette) {n}"));
                }
            return n;
        }

        // Chaque tache jaune est un ranch : une grange, une maison et un silo près du milieu, là où il y a la place.
        static int Ranchs(List<ElementJson> elements, ClasseBlockout[] grille, int nx, int nz, Classe c, float cellule, float x0, float z1)
        {
            var vu = new bool[nx * nz];
            int ranchs = 0, poses = 0;
            for (int depart = 0; depart < grille.Length; depart++)
            {
                if (grille[depart] != c.classe || vu[depart]) continue;
                // La composante connexe.
                var cellules = new List<int>();
                var file = new Queue<int>();
                file.Enqueue(depart);
                vu[depart] = true;
                while (file.Count > 0)
                {
                    int k = file.Dequeue();
                    cellules.Add(k);
                    int i = k % nx, j = k / nx;
                    foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int ni = i + di, nj = j + dj;
                        if (ni < 0 || nj < 0 || ni >= nx || nj >= nz) continue;
                        int nk = ni + nj * nx;
                        if (grille[nk] == c.classe && !vu[nk]) { vu[nk] = true; file.Enqueue(nk); }
                    }
                }
                if (cellules.Count * cellule * cellule < 400f) continue;   // moins de 400 m² : juste de l'herbe
                ranchs++;
                double sx = 0, sz = 0;
                foreach (int k in cellules) { sx += k % nx; sz += k / nx; }
                int ci = (int)(sx / cellules.Count), cj = (int)(sz / cellules.Count);
                // Les bâtiments : (nom, largeur, hauteur, profondeur, couleur, décalage en cases depuis le milieu).
                var batiments = new (string nom, float l, float h, float p, string couleur, int di, int dj)[]
                {
                    ("grange", 14f, 10f, 24f, "#9b2f2f", 0, 0), ("maison", 12f, 6f, 10f, "#e8e4da", -22, 4), ("silo", 4f, 12f, 4f, "#c8c8c8", 11, -6),
                };
                foreach (var b in batiments)
                {
                    int wi = Mathf.CeilToInt(b.l / cellule) + 2, dj = Mathf.CeilToInt(b.p / cellule) + 2;
                    int i = ci + Mathf.RoundToInt(b.di / cellule) - wi / 2, j = cj + Mathf.RoundToInt(b.dj / cellule) - dj / 2;
                    // Si ça ne tient pas là, on cherche un peu autour.
                    bool trouve = false;
                    for (int rayon = 0; rayon <= 12 && !trouve; rayon += 2)
                        for (int dj2 = -rayon; dj2 <= rayon && !trouve; dj2 += 2)
                            for (int di2 = -rayon; di2 <= rayon && !trouve; di2 += 2)
                                if (Plein(grille, nx, nz, c.classe, i + di2, j + dj2, wi, dj))
                                {
                                    i += di2;
                                    j += dj2;
                                    trouve = true;
                                }
                    if (!trouve) continue;
                    poses++;
                    float x = x0 + (i + wi / 2f) * cellule, z = z1 - (j + dj / 2f) * cellule;
                    var e = Bloc($"{c.slug}-{ranchs:00}-{b.nom}", x, z, b.l, b.h, b.p, b.couleur, c.nom, $"Ranch {ranchs} : {b.nom} (maquette)");
                    if (b.nom == "silo") e.forme = "cylindre";
                    elements.Add(e);
                }
            }
            return poses;
        }

        // Une image de la légende (une bande par couleur), à ouvrir dans Paint pour y piper les couleurs.
        public static string ExporterPalette(LegendeJson[] legende, string chemin)
        {
            var entrees = new List<(Color couleur, string nom)>();
            foreach (var entree in legende)
                if (ColorUtility.TryParseHtmlString(entree.couleur ?? "", out var couleur) && Enum.TryParse(entree.classe ?? "", out ClasseBlockout classe))
                    entrees.Add((couleur, Infos(classe).nom));
            const int largeur = 160, hauteur = 60;
            var texture = new Texture2D(largeur, hauteur * Mathf.Max(1, entrees.Count), TextureFormat.RGBA32, false);
            var pixels = new Color[texture.width * texture.height];
            for (int y = 0; y < texture.height; y++)
            {
                int bande = entrees.Count - 1 - y / hauteur;   // la première entrée en haut
                var couleur = entrees.Count > 0 ? entrees[Mathf.Clamp(bande, 0, entrees.Count - 1)].couleur : Color.white;
                for (int x = 0; x < largeur; x++) pixels[x + y * largeur] = couleur;
            }
            texture.SetPixels(pixels);
            texture.Apply();
            Dossiers.Creer(Path.GetDirectoryName(chemin)?.Replace('\\', '/'));
            File.WriteAllBytes(chemin, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(chemin);
            return chemin;
        }
    }
}
