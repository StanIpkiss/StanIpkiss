using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les affleurements rocheux (2026-11-08, Benjamin, devant le flanc du haut plateau : « rendre les montagnes plus jolies, avec des pierres en relief
    // par exemple »). Avant : de grandes pentes lisses d'un gris uniforme (la couche Roche peinte partout par PeindreMontagnes), sans aucun relief.
    // Ici, sur le terrain du jeu tel qu'il est (« Relief », après toutes les passes et le peuplement des arbres) :
    // 1. Des groupes de 3 à 9 pierres (les prefabs Rocher_* de l'extérieur, agrandis, enfoncés dans la pente, un peu inclinés avec elle) sur le flanc du
    //    haut plateau de l'ouest et les montagnes jusqu'à DistanceMaxAffleurements m de la zone jouable : sur les pentes de 30 à 80 % et les crêtes,
    //    plus rares sur les replats, espacés de 40 à 90 m selon un bruit ; loin des routes, chemins, prés, cours, lieux, étangs, du fleuve et des arbres
    //    du peuplement. Pierres grises, ou celles du désert sur la roche rouge.
    // 2. La peinture : une coulée d'éboulis sous chaque groupe, vers l'aval ; et sur les pentes de la même région, la roche uniforme cassée par des
    //    plaques d'herbe sèche (pentes douces, replats) et d'éboulis (creux, pied des pentes raides, plaques au hasard) ; roche nue au-dessus de 55 %.
    //    Seule la couche Roche est changée par la règle (la coulée prend aussi l'herbe) : jamais la terre, l'asphalte, le sable, la neige, la roche rouge.
    // Rejouable : le groupe « Affleurements » (racine de la scène) est détruit et refait ; le sol d'avant la passe est gardé
    // (Sauvegardes/Relief-affleurements-sol.bin) et remis avant de repeindre, tant que personne d'autre n'a repeint le terrain entre-temps (empreinte).
    // Le hasard est tiré de la position : même résultat à chaque fois. Appelée par « Refaire les montagnes » et « Tout refaire », juste après PeuplerArbres.
    public static partial class ConstructeurScene
    {
        const string NomAffleurements = "Affleurements", BaseSolAffleurements = "Relief-affleurements-sol.bin";
        static readonly string[] NomsRegionsAffleurements = { "Flanc du plateau", "Montagnes" };
        const int RegionFlancAffleurement = 0, RegionMontagnesAffleurement = 1;

        // ── Les pierres (Prefabs/Exterieur/Pierres) ──
        // Grises (palettes grises de pierres.py) pour la montagne ; « du désert » (palette ocre des strates) sur la roche rouge.
        static readonly string[] PierresGrisesPrincipales = { "Rocher_GrisBloc", "Rocher_GrisDalles", "Rocher_Pointu", "Rocher_Amas", "Rocher_GrosRond" };
        static readonly string[] PierresGrisesAutour = { "Rocher_Rond", "Rocher_Pointu", "Rocher_GrisBloc", "Rocher_GrisDalles", "Rocher_GrosRond" };
        static readonly string[] PierresDesertPrincipales = { "Rocher_DesertPile", "Rocher_DesertPlateau", "Rocher_GrandBanc", "Rocher_Strates" };
        static readonly string[] PierresDesertAutour = { "Rocher_DesertPile", "Rocher_DesertPlateau", "Rocher_Strates" };
        const float RougeDesertAffleurement = 0.4f;     // poids de la couche RocheRouge au centre du groupe au-delà duquel il prend les pierres du désert

        // ── Combien, et quelle taille ──
        const int MaxPierresAffleurements = 1500;       // plafond, pour les performances : au-delà, les groupes s'espacent partout (avertissement)
        const int PierresParGroupeMin = 3, PierresParGroupeMax = 9;
        // La taille se compte en « pierres ordinaires » de LargeurPierreOrdinaire m (les rochers de la vallée) : la plus grosse du groupe en fait
        // EchellePrincipaleMin à EchellePrincipaleMax (de 4 à 12 m de large, plus souvent petite) ; les autres, une part d'elle.
        // (Une échelle de 2 à 6 prise sur le modèle lui-même donnerait un Rocher_GrandBanc, déjà de 6,2 m, de 37 m.)
        const float LargeurPierreOrdinaire = 2f, EchellePrincipaleMin = 2f, EchellePrincipaleMax = 6f;
        const float PartPierresAutourMin = 0.2f, PartPierresAutourMax = 0.55f;
        const float PartPierresAval = 0.6f;             // part des pierres autour qui roulent vers l'aval (les autres : tout autour)
        const float RecouvrementPierres = 0.75f;        // deux pierres peuvent se toucher et s'emboîter un peu (part de la somme des rayons)
        // Enfoncées de 30 à 55 % de leur hauteur, et assez pour que le bord aval ne flotte pas (jamais plus de 85 %).
        const float EnfoncementAffleurementMin = 0.30f, EnfoncementAffleurementMax = 0.55f, EnfoncementAffleurementPlafond = 0.85f;
        // Part de la pente que la pierre suit (0 : droite, 1 : couchée sur la pente).
        const float InclinaisonAffleurementMin = 0.35f, InclinaisonAffleurementMax = 0.7f;

        // ── Où ──
        const float DistanceMaxAffleurements = 450f, FonduAffleurements = 40f;   // les montagnes jusqu'à tant de la zone jouable, fondues sur la fin
        const float BordTerrainAffleurements = 15f, FonduBordAffleurements = 60f; // rien sur les terrains de décor « Fond » : arrêt avant le bord du terrain
        // Pente (en part, 0,3 = 30 %) : pleine chance de 30 à 80 %, baisse jusqu'à 85 % ; ChanceReplatAffleurement sous 25 %, rien sous 10 % (sauf crête).
        const float PenteAffleurementMin = 0.30f, PenteAffleurementMax = 0.80f, PenteAffleurementFin = 0.85f;
        const float PenteReplatAffleurement = 0.25f, PenteNulleAffleurement = 0.10f, ChanceReplatAffleurement = 0.2f;
        const float PentePierreMax = 1.0f;              // aucune pierre là où le sol dépasse 100 % sous elle
        // Crête : le sol au-dessus du relief lissé (~50 m) de plus de tant (m).
        const float EcartCreteAffleurement = 3f, ChanceCreteAffleurement = 0.9f;
        // Espacement des groupes : de 40 à 90 m selon un bruit (EchelleBruitEcartGroupes m), divisé par la racine de la chance (replats : plus espacés).
        const float EcartGroupesMin = 40f, EcartGroupesMax = 90f, EchelleBruitEcartGroupes = 250f, CaseCandidatsAffleurement = 15f;

        // ── Les distances (m) ──
        const float MargeVoieAffleurement = 8f;         // depuis le bord de la chaussée ou du chemin
        const float MargeLieuxAffleurement = 10f;       // autour des prés, cours, lieux, grands terrains et étangs
        const float MargeFleuveAffleurement = 12f;      // depuis le bord du fleuve
        const float MargeArbreAffleurement = 4f;        // depuis le tronc d'un arbre du peuplement
        const float BoitePresAffleurement = 40f;        // (les prés ne sont regardés qu'à moins de tant)

        // ── La peinture ──
        // La règle (sur la couche Roche seulement) : herbe sèche sous 45 % de pente (de plus en plus avec un replat, par plaques), éboulis dans les creux
        // au pied des pentes et par plaques au hasard ; roche nue au-dessus de PenteRocheNueAffleurement.
        const float PenteHerbeSecheAffleurement = 0.45f, PenteRocheNueAffleurement = 0.55f;
        const float EchelleGrandesPlaquesSol = 70f, EchellePetitesPlaquesSol = 18f, EchellePlaquesEboulis = 35f;
        const float EcartCreuxSol = 4f;                 // un creux de tant (m) sous le relief lissé : plein d'éboulis
        const float AltitudeMaxPeinture = 160f, FonduAltitudePeinture = 10f;      // la neige du haut n'est jamais repeinte
        const float HorsMinPeinture = 20f, FonduHorsPeinture = 30f;  // la règle commence là où PeindreMontagnes a mis sa roche (la coulée, non)
        const float MargeVoiePeinture = 1.5f, MargeLieuxPeinture = 3f, MargeFleuvePeinture = 4f, FonduLibrePeinture = 3f;
        // La coulée d'éboulis de chaque groupe : 2 à 3 fois sa taille (son diamètre), vers l'aval, contour irrégulier ; arrêtée avant une voie.
        const float CouleeMin = 2f, CouleeMax = 3f;

        class ObstaclesAffleurements
        {
            public readonly GrilleTraces routes = new GrilleTraces(), chemins = new GrilleTraces(), fleuve = new GrilleTraces();
            public readonly List<(Rect boite, Vector2[] contour)> pres = new List<(Rect boite, Vector2[] contour)>();
        }

        struct CandidatAffleurement
        {
            public int ci, cj, region;
            public float x, z, ecart, rang;
        }

        struct PierreAffleurement
        {
            public string modele;
            public float x, z, largeur, angle, inclinaison, enfoncement;
        }

        class GroupeAffleurement
        {
            public int ci, cj, region;
            public float x, z, rayon;
            public bool desert;
            public Vector2 aval;
            public readonly List<PierreAffleurement> pierres = new List<PierreAffleurement>();
        }

        [MenuItem("Ranch/Migrations/Carte : affleurements rocheux (montagnes et flanc du plateau)")]
        static void MenuPoserAffleurements() => PoserAffleurements();

        static ObstaclesAffleurements ObstaclesDesAffleurements()
        {
            var o = new ObstaclesAffleurements();
            foreach (var trace in RoutesCarte) o.routes.AjouterLigne(AxeRouteKit(trace));   // la courbe où le pack pose la chaussée
            o.routes.AjouterLigne(AxeRouteSud());
            foreach (var groupe in new[] { CheminsOuest, PistesCarte, PistesDesert })
                foreach (var trace in groupe) o.chemins.AjouterLigne(AxeVoieSud(trace));
            o.fleuve.AjouterLigne(FleuveCarte);
            foreach (var (_, contour) in PresVallee)
            {
                float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
                foreach (var q in contour) { x0 = Mathf.Min(x0, q.x); x1 = Mathf.Max(x1, q.x); y0 = Mathf.Min(y0, q.y); y1 = Mathf.Max(y1, q.y); }
                o.pres.Add((Rect.MinMaxRect(x0 - BoitePresAffleurement, y0 - BoitePresAffleurement, x1 + BoitePresAffleurement, y1 + BoitePresAffleurement), contour));
            }
            return o;
        }

        // La place libre (m) autour de ce point avant ce qu'il faut éviter, marges comprises : négative = interdit. Regardée jusqu'à « portee » m
        // (au-delà, « portee » est rendue). Mêmes listes que les arbres (GeneArbre).
        static float PlaceAffleurement(ObstaclesAffleurements o, float x, float z, float portee, float margeVoie, float margeLieux, float margeFleuve)
        {
            var p = new Vector2(x, z);
            float place = portee;
            place = Mathf.Min(place, o.routes.Distance(p, portee + DemiLargeurRoute + margeVoie + 1f) - DemiLargeurRoute - margeVoie);
            place = Mathf.Min(place, o.chemins.Distance(p, portee + DemiLargeurPiste + margeVoie + 1f) - DemiLargeurPiste - margeVoie);
            place = Mathf.Min(place, o.fleuve.Distance(p, portee + DemiLargeurFleuve + margeFleuve + 1f) - DemiLargeurFleuve - margeFleuve);
            if (place < 0f) return place;
            if (DansUneClairiere(x, z)) return -1f;
            float px = x + DemiPlan, py = DemiPlan - z;
            var plan = new Vector2(px, py);
            foreach (var lieu in TousLesLieux)
                if (lieu.nom != "Terrain G") place = Mathf.Min(place, lieu.Distance(x, z) - margeLieux);   // le terrain G est caché (ValleeDecor)
            place = Mathf.Min(place, DistanceTerrainOuest(px, py) - margeLieux);                       // cours et grands terrains
            foreach (var (boite, contour) in o.pres)
            {
                if (!boite.Contains(plan)) continue;
                if (DansContour(plan, contour)) return -1f;
                for (int k = 0; k + 1 < contour.Length; k++) place = Mathf.Min(place, DistanceSegment(plan, contour[k], contour[k + 1]) - margeLieux);
            }
            foreach (var e in EtangsOuest) place = Mathf.Min(place, RiveEtangMetres(px, py, e) - margeLieux);
            return place;
        }

        // La région de la passe en ce point (-1 : aucune) et sa force (0 à 1 : les bords sont fondus). « hors » : la distance à la zone jouable.
        static int RegionAffleurement(SolArbres sol, float x, float z, out float force, out float hors)
        {
            force = 0f;
            hors = HorsZoneFinale(x, z);
            if (hors > 0f)
            {
                if (hors >= DistanceMaxAffleurements || !sol.Dedans(x, z, BordTerrainAffleurements)) return -1;
                force = Lisse((DistanceMaxAffleurements - hors) / FonduAffleurements) * Lisse((sol.DistanceAuBord(x, z) - BordTerrainAffleurements) / FonduBordAffleurements);
                return force > 0f ? RegionMontagnesAffleurement : -1;
            }
            // Dans la zone jouable : seulement le flanc du haut plateau de l'ouest (ni le plateau, ni le pied, ni le reste de la zone).
            if (HorsRectangle(x, z, CentreZoneOuest.x, CentreZoneOuest.y, DemiZoneOuest.x, DemiZoneOuest.y) > 0f) return -1;
            float monte = MonteePlateauOuest(x, z);
            force = Lisse((monte - 0.03f) / 0.07f) * Lisse((0.97f - monte) / 0.07f);
            return force > 0f ? RegionFlancAffleurement : -1;
        }

        // La pente (dh/dx, dh/dz) mesurée sur ± d m.
        static Vector2 PenteAffleurement(SolArbres sol, float x, float z, float d) =>
            new Vector2((sol.Hauteur(x + d, z) - sol.Hauteur(x - d, z)) / (2f * d), (sol.Hauteur(x, z + d) - sol.Hauteur(x, z - d)) / (2f * d));

        static float ChancePenteAffleurement(float pente)
        {
            if (pente < PenteNulleAffleurement || pente >= PenteAffleurementFin) return 0f;
            if (pente < PenteReplatAffleurement) return ChanceReplatAffleurement;
            if (pente < PenteAffleurementMin)
                return Mathf.Lerp(ChanceReplatAffleurement, 1f, (pente - PenteReplatAffleurement) / (PenteAffleurementMin - PenteReplatAffleurement));
            if (pente <= PenteAffleurementMax) return 1f;
            return Mathf.Lerp(1f, 0f, (pente - PenteAffleurementMax) / (PenteAffleurementFin - PenteAffleurementMax));
        }

        // Le poids d'une couche de sol (0 à 255) sur tout le terrain, lu par bandes ; null si elle n'existe pas.
        static byte[] LireCoucheSol(TerrainData donnees, string nom)
        {
            int indice = -1;
            var noms = donnees.terrainLayers;
            for (int l = 0; l < noms.Length && l < donnees.alphamapLayers; l++)
                if (noms[l] && noms[l].name == nom) indice = l;
            if (indice < 0) return null;
            int a = donnees.alphamapResolution;
            var poids = new byte[a * a];
            const int bande = 128;
            for (int j0 = 0; j0 < a; j0 += bande)
            {
                int lignes = Mathf.Min(bande, a - j0);
                var cartes = donnees.GetAlphamaps(0, j0, a, lignes);
                for (int j = 0; j < lignes; j++)
                    for (int i = 0; i < a; i++) poids[(j0 + j) * a + i] = (byte)Mathf.RoundToInt(Mathf.Clamp01(cartes[j, i, indice]) * 255f);
            }
            return poids;
        }

        internal static string PoserAffleurements()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var terrain = TerrainJeu.Principal;
            if (!terrain || terrain.name != "Relief" || !terrain.terrainData) return "Pas de terrain « Relief » dans la scène ouverte : ouvre CartePrincipale.";
            var modeles = new Dictionary<string, GameObject>();
            var tailles = new Dictionary<string, Vector3>();
            foreach (var liste in new[] { PierresGrisesPrincipales, PierresGrisesAutour, PierresDesertPrincipales, PierresDesertAutour })
                foreach (var nom in liste)
                {
                    if (modeles.ContainsKey(nom)) continue;
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsExterieur}Pierres/{nom}.prefab");
                    var taille = prefab ? TailleModele(prefab) : Vector3.zero;
                    if (!prefab || Mathf.Max(taille.x, taille.z) < 0.05f || taille.y < 0.05f)
                    {
                        string message = $"Affleurements : prefab {PrefabsExterieur}Pierres/{nom}.prefab introuvable ou sans maillage, rien n'est fait.";
                        Debug.LogWarning("Ranch : " + message);
                        return message;
                    }
                    modeles[nom] = prefab;
                    tailles[nom] = taille;
                }

            // 1. Le groupe d'avant est retiré.
            foreach (var racine in scene.GetRootGameObjects())
                if (racine.name == NomAffleurements) Object.DestroyImmediate(racine);

            var donnees = terrain.terrainData;
            var sol = new SolArbres(terrain);
            Vector3 origine = terrain.transform.position;
            int a = donnees.alphamapResolution;
            var obstacles = ObstaclesDesAffleurements();
            var rouge = LireCoucheSol(donnees, "RocheRouge");
            float Rouge(float x, float z)
            {
                if (rouge == null) return 0f;
                int i = Mathf.Clamp((int)((x - origine.x) / sol.taille * a), 0, a - 1), j = Mathf.Clamp((int)((z - origine.z) / sol.taille * a), 0, a - 1);
                return rouge[j * a + i] / 255f;
            }

            // Les arbres du peuplement (à éviter) et les rochers déjà posés (place prise).
            var arbres = new GrilleDisques();
            int nArbres = 0;
            foreach (var racine in scene.GetRootGameObjects())
            {
                if (racine.name != NomPeuplement) continue;
                foreach (var t in racine.GetComponentsInChildren<Transform>(false))
                    if (EstUnArbre(t.gameObject)) { arbres.Ajouter(t.position.x, t.position.z, 0f); nArbres++; }
            }
            var rochersScene = new List<Vector3>();
            foreach (var racine in scene.GetRootGameObjects())
                foreach (var t in racine.GetComponentsInChildren<Transform>(false))
                {
                    if (!PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) continue;
                    string chemin = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
                    if (string.IsNullOrEmpty(chemin) || !(chemin.Contains("/Exterieur/Pierres/") || chemin.EndsWith("/Decor/Rocher.prefab") || chemin.EndsWith("/Decor/RocherRouge.prefab"))) continue;
                    var rendus = t.GetComponentsInChildren<Renderer>();
                    if (rendus.Length == 0) continue;
                    var boite = rendus[0].bounds;
                    foreach (var r in rendus) boite.Encapsulate(r.bounds);
                    rochersScene.Add(new Vector3(boite.center.x, boite.center.z, Mathf.Max(boite.extents.x, boite.extents.z)));
                }

            // 2. Les candidats : un par case de CaseCandidatsAffleurement m (placé au hasard dans sa case), tiré selon la pente et les crêtes.
            var candidats = new List<CandidatAffleurement>();
            float cote = CaseCandidatsAffleurement;
            int nCases = Mathf.FloorToInt((sol.taille - 2f * BordTerrainAffleurements) / cote);
            for (int cj = 0; cj < nCases; cj++)
                for (int ci = 0; ci < nCases; ci++)
                {
                    float x = origine.x + BordTerrainAffleurements + (ci + HasardArbre(ci, cj, 101)) * cote;
                    float z = origine.z + BordTerrainAffleurements + (cj + HasardArbre(ci, cj, 102)) * cote;
                    int region = RegionAffleurement(sol, x, z, out float force, out _);
                    if (region < 0) continue;
                    float pente = PenteAffleurement(sol, x, z, 6f).magnitude;
                    bool crete = sol.HauteurAdoucie(x, z) - sol.Hauteur(x, z) < -EcartCreteAffleurement;
                    float chance = ChancePenteAffleurement(pente);
                    if (crete && pente >= PenteNulleAffleurement) chance = Mathf.Max(chance, ChanceCreteAffleurement);
                    chance *= force;
                    if (chance <= 0f || HasardArbre(ci, cj, 103) >= chance) continue;
                    if (PlaceAffleurement(obstacles, x, z, 4f, MargeVoieAffleurement, MargeLieuxAffleurement, MargeFleuveAffleurement) < 2f) continue;
                    float bruit = Mathf.PerlinNoise(x / EchelleBruitEcartGroupes + 41.3f, z / EchelleBruitEcartGroupes + 7.9f);
                    float ecart = Mathf.Lerp(EcartGroupesMin, EcartGroupesMax, Mathf.Clamp01((bruit - 0.25f) / 0.5f)) / Mathf.Sqrt(Mathf.Max(chance, 0.05f));
                    candidats.Add(new CandidatAffleurement { ci = ci, cj = cj, region = region, x = x, z = z, ecart = ecart, rang = HasardArbre(ci, cj, 104) });
                }
            candidats.Sort((p, q) => p.rang.CompareTo(q.rang));

            // 3. Les groupes, candidat après candidat (dans l'ordre de leur rang) ; « facteur » écarte les groupes si le plafond est dépassé.
            var place = new GrilleDisques();
            var groupe = new List<PierreAffleurement>();
            bool PierreLibre(float x, float z, float largeur)
            {
                float r = largeur * 0.5f;
                if (!sol.Dedans(x, z, r + 2f)) return false;
                if (RegionAffleurement(sol, x, z, out float force, out _) < 0 || force <= 0f) return false;
                if (PenteAffleurement(sol, x, z, Mathf.Max(2f, r)).magnitude > PentePierreMax) return false;
                if (!arbres.Libre(x, z, r + MargeArbreAffleurement)) return false;
                if (!place.Libre(x, z, r * RecouvrementPierres)) return false;
                foreach (var p in groupe)
                {
                    float dx = p.x - x, dz = p.z - z, somme = (p.largeur * 0.5f + r) * RecouvrementPierres;
                    if (dx * dx + dz * dz < somme * somme) return false;
                }
                return PlaceAffleurement(obstacles, x, z, r + 1f, MargeVoieAffleurement, MargeLieuxAffleurement, MargeFleuveAffleurement) >= r;
            }
            PierreAffleurement Pierre(string modele, float x, float z, float largeur, int ci, int cj, int graine) => new PierreAffleurement
            {
                modele = modele, x = x, z = z, largeur = largeur,
                angle = HasardArbre(ci, cj, graine) * 360f,
                inclinaison = Mathf.Lerp(InclinaisonAffleurementMin, InclinaisonAffleurementMax, HasardArbre(ci, cj, graine + 1)),
                enfoncement = Mathf.Lerp(EnfoncementAffleurementMin, EnfoncementAffleurementMax, HasardArbre(ci, cj, graine + 2)),
            };
            GroupeAffleurement Construire(CandidatAffleurement c)
            {
                groupe.Clear();
                bool desert = Rouge(c.x, c.z) > RougeDesertAffleurement;
                var principales = desert ? PierresDesertPrincipales : PierresGrisesPrincipales;
                var autour = desert ? PierresDesertAutour : PierresGrisesAutour;
                int nombre = PierresParGroupeMin + Mathf.Min(PierresParGroupeMax - PierresParGroupeMin,
                    (int)(HasardArbre(c.ci, c.cj, 110) * (PierresParGroupeMax - PierresParGroupeMin + 1)));
                Vector2 g = PenteAffleurement(sol, c.x, c.z, 8f);
                float angleAval = g.sqrMagnitude > 1e-4f ? Mathf.Atan2(-g.y, -g.x) : HasardArbre(c.ci, c.cj, 111) * 2f * Mathf.PI;
                // la plus grosse, au centre
                float t = HasardArbre(c.ci, c.cj, 112);
                float largeurPrincipale = LargeurPierreOrdinaire * Mathf.Lerp(EchellePrincipaleMin, EchellePrincipaleMax, t * t);
                if (!PierreLibre(c.x, c.z, largeurPrincipale)) return null;
                groupe.Add(Pierre(principales[(int)(HasardArbre(c.ci, c.cj, 113) * principales.Length) % principales.Length], c.x, c.z, largeurPrincipale, c.ci, c.cj, 114));
                // les autres, contre une pierre déjà posée du groupe, surtout vers l'aval
                for (int k = 1; k < nombre; k++)
                    for (int essai = 0; essai < 5; essai++)
                    {
                        int s = 120 + k * 40 + essai * 6;   // (graines 120 à 469 : chaque essai a les siennes)
                        var appui = groupe[(int)(HasardArbre(c.ci, c.cj, s) * groupe.Count) % groupe.Count];
                        float largeur = largeurPrincipale * Mathf.Lerp(PartPierresAutourMin, PartPierresAutourMax, HasardArbre(c.ci, c.cj, s + 1));
                        float angle = HasardArbre(c.ci, c.cj, s + 2) < PartPierresAval
                            ? angleAval + (HasardArbre(c.ci, c.cj, s + 3) - 0.5f) * 2.4f      // ± 70° autour de l'aval
                            : HasardArbre(c.ci, c.cj, s + 3) * 2f * Mathf.PI;
                        float distance = (appui.largeur + largeur) * 0.5f * Mathf.Lerp(0.7f, 1.5f, HasardArbre(c.ci, c.cj, s + 4));
                        float x = appui.x + Mathf.Cos(angle) * distance, z = appui.z + Mathf.Sin(angle) * distance;
                        if (!PierreLibre(x, z, largeur)) continue;
                        groupe.Add(Pierre(autour[(int)(HasardArbre(c.ci, c.cj, s + 5) * autour.Length) % autour.Length], x, z, largeur, c.ci, c.cj, 500 + k * 4));
                        break;
                    }
                if (groupe.Count < PierresParGroupeMin) return null;
                var resultat = new GroupeAffleurement
                {
                    ci = c.ci, cj = c.cj, region = c.region, x = c.x, z = c.z, desert = desert,
                    aval = new Vector2(Mathf.Cos(angleAval), Mathf.Sin(angleAval)),
                };
                foreach (var p in groupe)
                {
                    resultat.pierres.Add(p);
                    resultat.rayon = Mathf.Max(resultat.rayon, new Vector2(p.x - c.x, p.z - c.z).magnitude + p.largeur * 0.5f);
                }
                return resultat;
            }
            List<GroupeAffleurement> Planifier(float facteur)
            {
                place = new GrilleDisques();
                foreach (var d in rochersScene) place.Ajouter(d.x, d.y, d.z);
                var centres = new List<Vector3>();   // x, z, écart voulu
                var groupes = new List<GroupeAffleurement>();
                foreach (var c in candidats)
                {
                    bool trop = false;
                    foreach (var d in centres)
                    {
                        float dx = d.x - c.x, dz = d.y - c.z, e = (d.z + c.ecart) * 0.5f * facteur;
                        if (dx * dx + dz * dz < e * e) { trop = true; break; }
                    }
                    if (trop) continue;
                    var g = Construire(c);
                    if (g == null) continue;
                    centres.Add(new Vector3(c.x, c.z, c.ecart));
                    groupes.Add(g);
                    foreach (var p in g.pierres) place.Ajouter(p.x, p.z, p.largeur * 0.5f * RecouvrementPierres);
                }
                return groupes;
            }
            int CompterPierres(List<GroupeAffleurement> liste)
            {
                int n = 0;
                foreach (var g in liste) n += g.pierres.Count;
                return n;
            }

            float facteurEcart = 1f;
            var prevus = Planifier(facteurEcart);
            int avantPlafond = CompterPierres(prevus), pierres = avantPlafond;
            for (int essai = 0; essai < 8 && pierres > MaxPierresAffleurements; essai++)
            {
                facteurEcart *= Mathf.Sqrt(pierres / (float)MaxPierresAffleurements) * 1.03f;
                prevus = Planifier(facteurEcart);
                pierres = CompterPierres(prevus);
            }
            if (pierres > MaxPierresAffleurements)
            {
                // encore trop : les derniers groupes (rang le plus haut, répartis partout) sont laissés
                var gardes = new List<GroupeAffleurement>();
                int compte = 0;
                foreach (var g in prevus)
                {
                    if (compte + g.pierres.Count > MaxPierresAffleurements) break;
                    gardes.Add(g);
                    compte += g.pierres.Count;
                }
                prevus = gardes;
                pierres = compte;
            }
            if (facteurEcart > 1f)
                Debug.LogWarning($"Ranch : affleurements : plafond de {MaxPierresAffleurements} pierres atteint ({avantPlafond} prévues) : groupes écartés x {facteurEcart:0.00} partout. "
                    + "Pour plus de pierres : monter MaxPierresAffleurements ; pour moins de surface : baisser DistanceMaxAffleurements (AffleurementsRocheux.cs).");

            // 4. La pose.
            var groupeRacine = new GameObject(NomAffleurements);
            var dossiers = new Transform[NomsRegionsAffleurements.Length];
            for (int r = 0; r < dossiers.Length; r++)
            {
                dossiers[r] = new GameObject(NomsRegionsAffleurements[r]).transform;
                dossiers[r].SetParent(groupeRacine.transform, false);
            }
            var groupesParRegion = new int[dossiers.Length];
            var pierresParRegion = new int[dossiers.Length];
            int desertiques = 0;
            float plusGrande = 0f;
            try
            {
                for (int n = 0; n < prevus.Count; n++)
                {
                    if (n % 20 == 0) EditorUtility.DisplayProgressBar("Affleurements", $"Groupes posés : {n} sur {prevus.Count}", n / (float)prevus.Count);
                    var g = prevus[n];
                    var conteneur = new GameObject($"Affleurement {n + 1}").transform;
                    conteneur.SetParent(dossiers[g.region], false);
                    conteneur.position = new Vector3(g.x, sol.Hauteur(g.x, g.z), g.z);
                    groupesParRegion[g.region]++;
                    if (g.desert) desertiques++;
                    foreach (var p in g.pierres)
                    {
                        var prefab = modeles[p.modele];
                        Vector3 taille = tailles[p.modele];
                        float echelle = p.largeur / Mathf.Max(taille.x, taille.z), hauteur = taille.y * echelle, rayon = p.largeur * 0.4f;
                        // Penchée vers la pente (une part de sa normale), tournée au hasard autour d'elle.
                        Vector2 pente = PenteAffleurement(sol, p.x, p.z, Mathf.Max(2f, rayon));
                        Vector3 normale = new Vector3(-pente.x, 1f, -pente.y).normalized;
                        Vector3 haut = Vector3.Slerp(Vector3.up, normale, p.inclinaison).normalized;
                        Quaternion rotation = Quaternion.FromToRotation(Vector3.up, haut) * Quaternion.Euler(0f, p.angle, 0f);
                        // Enfoncée de sa part de hauteur, et assez pour que le plan de sa base reste sous le sol tout autour (le bord aval ne flotte pas).
                        float solCentre = sol.Hauteur(p.x, p.z), y = solCentre - p.enfoncement * hauteur;
                        for (int k = 0; k < 8; k++)
                        {
                            float angle = k * Mathf.PI / 4f, dx = Mathf.Cos(angle) * rayon, dz = Mathf.Sin(angle) * rayon;
                            float decalageBase = -(haut.x * dx + haut.z * dz) / haut.y;   // hauteur du plan de la base à cet endroit, depuis le pivot
                            y = Mathf.Min(y, sol.Hauteur(p.x + dx, p.z + dz) - decalageBase - 0.05f * hauteur);
                        }
                        y = Mathf.Max(y, solCentre - EnfoncementAffleurementPlafond * hauteur);
                        var objet = (GameObject)PrefabUtility.InstantiatePrefab(prefab, conteneur);
                        objet.transform.SetPositionAndRotation(new Vector3(p.x, y, p.z), rotation);
                        objet.transform.localScale = prefab.transform.localScale * echelle;
                        pierresParRegion[g.region]++;
                        plusGrande = Mathf.Max(plusGrande, p.largeur);
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            for (int r = 0; r < dossiers.Length; r++)
                if (dossiers[r].childCount == 0) Object.DestroyImmediate(dossiers[r].gameObject);
            RendreStatique(groupeRacine.transform);
            EditorSceneManager.MarkSceneDirty(scene);

            // 5. La peinture.
            var surfaces = new float[NomsRegionsAffleurements.Length];
            string peinture = PeindreAffleurements(terrain, sol, obstacles, prevus, surfaces, out float surfaceCoulees);

            // 6. Le bilan.
            var details = new List<string>();
            for (int r = 0; r < NomsRegionsAffleurements.Length; r++)
                details.Add($"{NomsRegionsAffleurements[r].ToLower()} {groupesParRegion[r]} groupes, {pierresParRegion[r]} pierres, {surfaces[r]:0.0} ha repeints");
            string bilan = $"affleurements : {prevus.Count} groupes, {pierres} pierres ({string.Join(" ; ", details)}) ; {desertiques} groupes du désert ; "
                + $"plus grande pierre {plusGrande:0.0} m ; coulées d'éboulis {surfaceCoulees:0.0} ha ; "
                + (facteurEcart > 1f ? $"PLAFOND atteint ({avantPlafond} prévues, groupes écartés x {facteurEcart:0.00}) ; " : $"plafond non atteint ({avantPlafond} sur {MaxPierresAffleurements}) ; ")
                + $"{nArbres} arbres et {rochersScene.Count} rochers évités ; {peinture} Enregistre la scène.";
            Debug.Log("Ranch : " + bilan);
            return bilan;
        }

        // La part de la roche qui devient éboulis et herbe sèche en ce point (règle de la peinture, sans la coulée).
        static void PartsSolAffleurement(float x, float z, float pente, float creux, out float versEboulis, out float versSeche)
        {
            float bruit = 0.65f * Mathf.PerlinNoise(x / EchelleGrandesPlaquesSol + 13.7f, z / EchelleGrandesPlaquesSol + 51.2f)
                        + 0.35f * Mathf.PerlinNoise(x / EchellePetitesPlaquesSol + 87.1f, z / EchellePetitesPlaquesSol + 23.9f);
            float nue = Lisse((pente - (PenteRocheNueAffleurement - 0.05f)) / 0.10f);                   // 0 à 50 %, 1 à 60 %
            // Herbe sèche : sur les replats presque partout, de moins en moins (par plaques) jusqu'à 45 %.
            float seuil = Mathf.Lerp(0.22f, 0.62f, Lisse(pente / PenteHerbeSecheAffleurement));
            versSeche = (1f - Lisse((pente - (PenteHerbeSecheAffleurement - 0.07f)) / 0.07f)) * Lisse((bruit - seuil) / 0.08f + 0.5f);
            // Éboulis : dans les creux qui ont de la pente (le pied des pentes raides), et par plaques.
            float pied = Mathf.Clamp01(creux / EcartCreuxSol) * Lisse((pente - 0.15f) / 0.15f);
            float plaques = 0.85f * Lisse((Mathf.PerlinNoise(x / EchellePlaquesEboulis + 3.3f, z / EchellePlaquesEboulis + 67.4f) - 0.6f) / 0.06f);
            versEboulis = Mathf.Max(pied * Lisse((bruit - 0.3f) / 0.2f), plaques) * (1f - nue);
            versSeche *= 1f - nue;
            versSeche = Mathf.Min(versSeche, 1f - versEboulis);
        }

        // La peinture des affleurements (voir l'en-tête). Rend une phrase pour le bilan ; « surfaces » reçoit les hectares repeints par la règle, par région.
        static string PeindreAffleurements(Terrain terrain, SolArbres sol, ObstaclesAffleurements obstacles, List<GroupeAffleurement> groupes, float[] surfaces, out float surfaceCoulees)
        {
            surfaceCoulees = 0f;
            var donnees = terrain.terrainData;
            var noms = donnees.terrainLayers;
            int couches = donnees.alphamapLayers, a = donnees.alphamapResolution;
            int iRoche = -1, iEboulis = -1, iSeche = -1, iHerbe = -1, iTerre = -1, iAsphalte = -1, iSable = -1, iNeige = -1, iRouge = -1;
            for (int l = 0; l < noms.Length && l < couches; l++)
            {
                if (!noms[l]) continue;
                switch (noms[l].name)
                {
                    case "Roche": iRoche = l; break;
                    case "Eboulis": iEboulis = l; break;
                    case "HerbeSeche": iSeche = l; break;
                    case "Herbe": iHerbe = l; break;
                    case "Terre": iTerre = l; break;
                    case "Asphalte": iAsphalte = l; break;
                    case "Sable": iSable = l; break;
                    case "Neige": iNeige = l; break;
                    case "RocheRouge": iRouge = l; break;
                }
            }
            if (iRoche < 0 || iEboulis < 0 || iSeche < 0)
            {
                Debug.LogWarning("Ranch : affleurements : couches Roche, Eboulis ou HerbeSeche introuvables sur le terrain : le sol n'est pas repeint.");
                return "sol NON repeint (couches introuvables).";
            }
            Vector3 origine = terrain.transform.position;
            float pasA = donnees.size.x / a, aire = pasA * pasA / 10000f;   // ha par case
            const int bande = 128;

            // 1. Le sol d'avant la passe. Le fichier garde ce sol et l'empreinte du terrain juste après la passe : si le terrain n'a pas changé depuis
            //    (on rejoue la passe seule), on repart de ce sol ; sinon (« Refaire les montagnes » a tout repeint, ou une retouche à la main),
            //    le sol actuel devient le sol d'avant.
            int taille = a * a * couches;
            var actuel = new byte[8 + taille];
            ulong empreinte = EmpreinteSol(donnees, actuel);
            string chemin = CheminSauvegardeSud(BaseSolAffleurements);
            byte[] avant = actuel;
            bool restaurer = false;
            if (File.Exists(chemin))
            {
                var garde = File.ReadAllBytes(chemin);
                if (garde.Length == 8 + taille && System.BitConverter.ToUInt64(garde, 0) == empreinte)
                {
                    avant = garde;
                    restaurer = true;
                }
            }

            // 2. Les coulées d'éboulis, tracées une fois sur la grille du sol (poids 0 à 1).
            var coulee = new float[a * a];
            foreach (var g in groupes)
            {
                float rayon = Mathf.Max(g.rayon, 2f);
                float haut = -0.8f * rayon, longueur = 2f * rayon * Mathf.Lerp(CouleeMin, CouleeMax, HasardArbre(g.ci, g.cj, 600)), bas = haut + longueur;
                // arrêtée avant une voie, un lieu ou le fleuve qui la croiserait en aval
                for (float u = 0f; u < bas; u += 2f)
                    if (PlaceAffleurement(obstacles, g.x + g.aval.x * u, g.z + g.aval.y * u, 1f, MargeVoiePeinture + 1f, MargeLieuxPeinture, MargeFleuvePeinture) < 0f)
                    {
                        bas = Mathf.Max(u - 2f, rayon);
                        break;
                    }
                Vector2 travers = new Vector2(-g.aval.y, g.aval.x);
                float graineX = HasardArbre(g.ci, g.cj, 601) * 500f, graineZ = HasardArbre(g.ci, g.cj, 602) * 500f;
                float portee = Mathf.Max(bas, -haut) + 1.6f * rayon;
                int i0 = Mathf.Max(0, (int)((g.x - portee - origine.x) / pasA)), i1 = Mathf.Min(a - 1, (int)((g.x + portee - origine.x) / pasA));
                int j0 = Mathf.Max(0, (int)((g.z - portee - origine.z) / pasA)), j1 = Mathf.Min(a - 1, (int)((g.z + portee - origine.z) / pasA));
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                    {
                        float x = origine.x + (i + 0.5f) * pasA, z = origine.z + (j + 0.5f) * pasA;
                        var rel = new Vector2(x - g.x, z - g.z);
                        float u = Vector2.Dot(rel, g.aval), v = Vector2.Dot(rel, travers);
                        float t = Mathf.Clamp01((u - haut) / (bas - haut));
                        float largeur = rayon * (0.85f + 0.6f * t);   // s'élargit vers le bas
                        float bord = Mathf.Min(largeur - Mathf.Abs(v), Mathf.Min(u - haut, bas - u))
                                   + (Mathf.PerlinNoise(x / 6f + graineX, z / 6f + graineZ) - 0.5f) * 0.9f * rayon;   // contour irrégulier
                        float poids = Lisse(bord / (0.4f * rayon)) * (1f - 0.4f * t);
                        int k = j * a + i;
                        if (poids > coulee[k]) coulee[k] = poids;
                    }
            }

            // 3. Ce qui est libre pour la peinture (prés, cours, lieux, étangs, voies, fleuve), sur une grille de 4 m.
            const float caseLibre = 4f;
            int nL = Mathf.CeilToInt(sol.taille / caseLibre) + 1;
            var libre = new float[nL * nL];
            for (int j = 0; j < nL; j++)
                for (int i = 0; i < nL; i++)
                {
                    float x = origine.x + i * caseLibre, z = origine.z + j * caseLibre;
                    libre[j * nL + i] = Lisse(PlaceAffleurement(obstacles, x, z, FonduLibrePeinture + 1f, MargeVoiePeinture, MargeLieuxPeinture, MargeFleuvePeinture) / FonduLibrePeinture);
                }
            float Libre(float x, float z)
            {
                float u = Mathf.Clamp((x - origine.x) / caseLibre, 0f, nL - 1.001f), v = Mathf.Clamp((z - origine.z) / caseLibre, 0f, nL - 1.001f);
                int i = (int)u, j = (int)v;
                float fu = u - i, fv = v - j;
                return Mathf.Lerp(Mathf.Lerp(libre[j * nL + i], libre[j * nL + i + 1], fu), Mathf.Lerp(libre[(j + 1) * nL + i], libre[(j + 1) * nL + i + 1], fu), fv);
            }

            // 4. La peinture, par bandes.
            int cases = 0;
            for (int j0 = 0; j0 < a; j0 += bande)
            {
                int lignes = Mathf.Min(bande, a - j0);
                var cartes = donnees.GetAlphamaps(0, j0, a, lignes);
                for (int j = 0; j < lignes; j++)
                    for (int i = 0; i < a; i++)
                    {
                        int o = ((j0 + j) * a + i) * couches;
                        // le sol d'avant la passe d'avant, là où elle l'avait changé
                        if (restaurer)
                        {
                            bool change = false;
                            for (int l = 0; l < couches && !change; l++) change = actuel[8 + o + l] != avant[8 + o + l];
                            if (change)
                                for (int l = 0; l < couches; l++) cartes[j, i, l] = avant[8 + o + l] / 255f;
                        }
                        float x = origine.x + (i + 0.5f) * pasA, z = origine.z + (j0 + j + 0.5f) * pasA;
                        int region = RegionAffleurement(sol, x, z, out float force, out float hors);
                        if (region < 0) continue;
                        float regle = force * (region == RegionMontagnesAffleurement ? Lisse((hors - HorsMinPeinture) / FonduHorsPeinture) : 1f);
                        float versCoulee = force * coulee[(j0 + j) * a + i];
                        if (regle <= 0.001f && versCoulee <= 0.001f) continue;
                        // jamais sur la terre (chemins), l'asphalte, le sable, la neige, la roche rouge ; rien au-dessus d'AltitudeMaxPeinture
                        float interdit = (iTerre >= 0 ? cartes[j, i, iTerre] : 0f) + (iAsphalte >= 0 ? cartes[j, i, iAsphalte] : 0f) + (iSable >= 0 ? cartes[j, i, iSable] : 0f);
                        float garde = (1f - Lisse(interdit / 0.15f))
                            * (1f - Lisse(((iNeige >= 0 ? cartes[j, i, iNeige] : 0f) - 0.02f) / 0.1f))
                            * (1f - Lisse(((iRouge >= 0 ? cartes[j, i, iRouge] : 0f) - 0.3f) / 0.3f));
                        if (garde <= 0f) continue;
                        float h = sol.Hauteur(x, z);
                        garde *= 1f - Lisse((h - (AltitudeMaxPeinture - FonduAltitudePeinture)) / FonduAltitudePeinture);
                        if (garde <= 0f) continue;
                        garde *= Libre(x, z);
                        if (garde <= 0f) continue;
                        float pente = sol.Gradient(x, z).magnitude;
                        if (region == RegionFlancAffleurement)
                        {
                            float penteFlanc = Lisse((pente - 0.10f) / 0.08f);   // ni le haut du plateau, ni le pied (zone jouable plate)
                            regle *= penteFlanc;
                            versCoulee *= penteFlanc;
                        }
                        regle *= garde;
                        versCoulee *= garde;
                        bool repeinte = false;
                        float roche = cartes[j, i, iRoche];
                        if (regle > 0.001f && roche > 0.001f)
                        {
                            PartsSolAffleurement(x, z, pente, sol.HauteurAdoucie(x, z) - h, out float versEboulis, out float versSeche);
                            float e = roche * versEboulis * regle, s = roche * versSeche * regle;
                            cartes[j, i, iRoche] = roche - e - s;
                            cartes[j, i, iEboulis] += e;
                            cartes[j, i, iSeche] += s;
                            if (e + s > 0.05f) { surfaces[region] += aire; repeinte = true; }
                        }
                        if (versCoulee > 0.001f)
                        {
                            // la coulée prend la roche, l'herbe sèche et l'herbe
                            float pris = cartes[j, i, iRoche] * versCoulee + cartes[j, i, iSeche] * versCoulee;
                            cartes[j, i, iRoche] *= 1f - versCoulee;
                            cartes[j, i, iSeche] *= 1f - versCoulee;
                            if (iHerbe >= 0)
                            {
                                pris += cartes[j, i, iHerbe] * versCoulee;
                                cartes[j, i, iHerbe] *= 1f - versCoulee;
                            }
                            cartes[j, i, iEboulis] += pris;
                            if (versCoulee > 0.3f) { surfaceCoulees += aire; repeinte = true; }
                        }
                        if (repeinte) cases++;
                    }
                donnees.SetAlphamaps(0, j0, cartes);
            }

            // 5. Le sol d'avant et l'empreinte du terrain repeint (relu tel qu'Unity l'a gardé), pour la prochaine fois.
            ulong apres = EmpreinteSol(donnees, null);
            System.BitConverter.GetBytes(apres).CopyTo(avant, 0);
            Directory.CreateDirectory(Path.GetDirectoryName(chemin));
            File.WriteAllBytes(chemin, avant);
            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);
            return $"sol repeint sur {cases * aire:0.0} ha ({(restaurer ? "repart du sol d'avant la passe précédente" : "le sol actuel est gardé comme sol d'avant")}).";
        }

        // L'empreinte du sol (couches arrondies à 1/255), et ces octets dans « copie » (à partir de l'octet 8) si elle est donnée.
        static ulong EmpreinteSol(TerrainData donnees, byte[] copie)
        {
            int a = donnees.alphamapResolution, couches = donnees.alphamapLayers, o = 8;
            ulong h = 14695981039346656037UL;
            const int bande = 128;
            for (int j0 = 0; j0 < a; j0 += bande)
            {
                int lignes = Mathf.Min(bande, a - j0);
                var cartes = donnees.GetAlphamaps(0, j0, a, lignes);
                for (int j = 0; j < lignes; j++)
                    for (int i = 0; i < a; i++)
                        for (int l = 0; l < couches; l++)
                        {
                            byte b = (byte)Mathf.RoundToInt(Mathf.Clamp01(cartes[j, i, l]) * 255f);
                            if (copie != null) copie[o] = b;
                            o++;
                            unchecked
                            {
                                h ^= b;
                                h *= 1099511628211UL;
                            }
                        }
            }
            return h;
        }
    }
}
