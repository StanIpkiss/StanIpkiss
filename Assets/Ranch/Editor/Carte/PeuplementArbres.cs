using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les arbres en vrais peuplements (lot 3 de la carte pour la production, 2026-11-08 ; choix de Benjamin après l'audit chiffré des arbres :
    // « planter en vrais peuplements sur le relief final », « boiser les montagnes jusqu'à ~150 m »).
    // Avant : la vallée de l'ouest plantée en pointillé (~20 arbres/ha, les « plaques » de ValleeDecor), une couronne d'arbres autour de chaque étang,
    // des montagnes presque nues (2 à 6 arbres/ha, plantées sur l'ancien relief), 521 arbres sur des pentes de plus de 60 %, 681 sur la roche,
    // 47 dans des prés, une rangée de troncs à 6 m des routes, 764 troncs doublés.
    // Ici, sur le terrain du jeu tel qu'il est (« Relief », après toutes les passes) :
    // 1. Les arbres existants qui ne vont pas sont cachés (SetActive(false) + SuffixeCachePeuplement, réversible), partout sur la carte ; dans la vallée
    //    de l'ouest (zone jouable et flanc, plus BordValleeOuest m), tous : la passe les remplace.
    // 2. Des peuplements sont plantés dans la vallée (plateau, collines, flanc, prairie) et sur les montagnes jusqu'à DistanceMaxMontagnes m de la zone
    //    jouable : un masque de bruit à deux échelles dit où sont les bois (lisière fondue), une note d'aptitude par point (pente, roche, versant, creux ou
    //    crête, altitude) décide de leur part du sol ; pas d'arbre seul (bosquets de ArbresMinBosquet arbres au moins) ; des arcs (jamais une couronne)
    //    autour des étangs ; un brise-vent au nord-ouest de chaque cour.
    // Rejouable : le groupe « Peuplement » (à la racine de la scène) est détruit et refait, les arbres cachés par elle sont remis avant. Le hasard est
    // tiré de la position : même résultat à chaque fois. Appelée par « Refaire les montagnes » et « Tout refaire », juste avant PoserArbresAuSol.
    // Pour l'annuler : supprimer le groupe « Peuplement » et relancer « Ranch > Carte > Remettre les arbres cachés par le peuplement ».
    public static partial class ConstructeurScene
    {
        const string NomPeuplement = "Peuplement", SuffixeCachePeuplement = " (peuplement)";
        const string DossierSapins = "Assets/Ranch/Prefabs/Exterieur/Arbres/";
        // Les sapins qui suivent la saison (sans suffixe). L'ordre compte : il sert d'indice ci-dessous.
        static readonly string[] SapinsPeuplement = { "Sapin_Dense_Grand", "Sapin_Ouvert_Grand", "Sapin_Dense_Petit", "Sapin_Ouvert_Petit" };
        const int DenseGrand = 0, OuvertGrand = 1, DensePetit = 2, OuvertPetit = 3;

        // ── Combien ──
        const float DensiteCoeur = 200f;            // arbres par hectare au cœur d'un peuplement (un candidat par case de 7,1 m)
        const int MaxArbresPeuplement = 9000;       // plafond, pour les performances : au-delà, la densité baisse partout (rien n'est coupé)
        const float EcartMinArbre = 2.5f;           // écart minimal entre deux troncs (m), multiplié par l'échelle moyenne des deux arbres
        const float EchelleCoeurMin = 1.1f, EchelleCoeurMax = 1.6f;      // au cœur : les grands modèles « Dense » (et quelques « Ouvert »)
        const float EchelleLisiereMin = 0.8f, EchelleLisiereMax = 1.1f;  // en lisière et en limite des arbres : « Ouvert » ou « Petit »
        const float PartDenseAuCoeur = 0.7f;

        // ── Où ──
        const float DistanceMaxMontagnes = 350f;    // les montagnes ne sont boisées que jusqu'à cette distance de la zone jouable (m)
        const float FonduMontagnes = 60f;           // la forêt s'éclaircit sur ces derniers mètres (pas de bord net)
        const float FonduBordTerrain = 80f;         // et avant le bord du terrain du jeu (les terrains de décor « Fond » n'ont pas d'arbres)
        const float BordValleeOuest = 30f;          // la vallée de l'ouest, élargie de tant (m), où tous les anciens arbres sont remplacés
        // La part du sol en peuplement visée par région (avant la note d'aptitude, qui la monte sur les versants nord et dans les creux, et la baisse ailleurs).
        const float CouverturePlateau = 0.30f, CouvertureCollines = 0.40f, CouvertureFlanc = 0.35f, CouverturePrairie = 0.12f, CouvertureMontagnes = 0.65f;
        const float HauteurMinColline = 3f;         // au-dessus de tant (m) de colline (CollinesOuestIci), le point est « collines »

        // ── Le masque des peuplements ──
        // Un bruit à deux échelles : de grands bois (EchelleGrandsPeuplements m) découpés de bosquets et de trouées (EchellePetitsPeuplements m).
        // Le seuil est pris dans la répartition du bruit sur le sol libre de chaque région : une couverture de 30 % y veut dire 30 % du sol au-dessus du seuil.
        const float EchelleGrandsPeuplements = 150f, EchellePetitsPeuplements = 40f, PartPetitsPeuplements = 0.35f;
        const float LargeurLisiere = 0.05f;         // la lisière, en unités de bruit : la chance d'un arbre y monte de 0 à 1 (fondue)

        // ── La note d'aptitude (produit de facteurs) ──
        // pente (en part, 0,35 = 35 %) : 1 jusqu'à PenteLibre, FacteurPenteGenante à PenteGenante, 0 à PenteInterdite
        const float PenteLibre = 0.35f, PenteGenante = 0.60f, FacteurPenteGenante = 0.4f, PenteInterdite = 0.70f;
        // roche : pas d'arbre si la couche Roche + RocheRouge pèse plus de RocheMaxArbre... là où la roche est nue (pente > PenteRocheNue). La peinture
        // des montagnes (PeindreMontagnes) met de la roche partout au-dessus de 50 à 110 m, même à plat : sans cette condition, aucune forêt au-dessus.
        const float RocheMaxArbre = 0.4f, PenteRocheNue = 0.40f;
        const float SolDesertMax = 0.3f;            // ni sur le sable ni sur la roche rouge du désert (poids des couches Sable + RocheRouge)
        // versant (nord = +z dans la scène) : x FacteurVersantNord face au nord, x FacteurVersantSud face au sud ; pleinement à partir de PenteOrientation
        const float FacteurVersantNord = 1.5f, FacteurVersantSud = 0.5f, PenteOrientation = 0.15f;
        // forme, par différence au relief lissé (~50 m) : x FacteurCreux dans un creux de EcartFormeArbres m, x FacteurCrete sur une crête
        const float FacteurCreux = 1.5f, FacteurCrete = 0.6f, EcartFormeArbres = 3f;
        // altitude (m) : forêt jusqu'à AltitudeForet, petits arbres épars jusqu'à AltitudeLimiteArbres, rien au-dessus
        const float AltitudeForet = 150f, AltitudeLimiteArbres = 165f, FacteurAltitudeEpars = 0.35f;

        // ── Les distances (m) ──
        const float MargeRouteArbres = 4f, MargeRouteArbresFin = 10f;    // depuis le bord de la chaussée : rien, puis la chance monte jusqu'à la fin
        const float MargeCheminArbres = 4f, MargeCheminArbresFin = 8f;   // depuis le bord d'un chemin ou d'une piste
        const float MargeLieuxArbres = 4f;          // autour des prés, cours, lieux, grands terrains et étangs
        const float MargeFleuveArbres = 6f;         // depuis le bord du fleuve

        // ── Les étangs : des arcs, jamais une couronne ──
        const float RiveEtangArbres = 4f, LargeurBandeEtang = 20f, CouvertureEtang = 0.8f;
        const float ArcEtangMin = 90f, ArcEtangMax = 180f, ArcDoubleMax = 120f;   // un arc de 90 à 180°, ou deux de 90 à 120° face à face

        // ── Les brise-vent : côté nord-ouest de chaque cour (CoursVallee) ──
        const int BriseVentMin = 8, BriseVentMax = 20;
        const float EcartBriseVent = 4.5f, BriseVentPres = 6f, BriseVentLoin = 10f, PartBriseVent = 0.65f;   // part des côtés nord et ouest couverte

        // ── Pas d'arbre seul ──
        const int ArbresMinBosquet = 5;             // un groupe de moins de tant d'arbres (anciens compris) est retiré
        const float LienBosquet = 1.6f;             // deux arbres sont du même groupe à moins de tant de cases (agrandie si le plafond a joué)

        // ── Les anciens arbres à cacher ──
        const float PenteCacherArbre = 0.60f, MargeVoieCacher = 3f, DoublonArbre = 1.2f, RiveCacherArbre = 2f;

        enum RegionArbres { Plateau, Collines, Flanc, Prairie, Montagnes, Etangs, BriseVent }
        static readonly string[] NomsRegionsArbres = { "Plateau", "Collines", "Flanc", "Prairie", "Montagnes", "Étangs", "Brise-vent" };
        static readonly string[] RaisonsCacherArbre = { "vallée de l'ouest", "pente", "roche", "pré", "cour", "lieu", "étang", "route ou chemin", "doublon" };

        struct ArbrePrevu
        {
            public float x, z, echelle, angle, rang;
            public int modele;
            public RegionArbres region;
        }

        // Le sol du jeu, lu une fois : hauteurs, relief lissé, poids de la roche et du désert.
        class SolArbres
        {
            public Vector3 origine;
            public float taille;
            float pas, hMax, pasAdouci;
            int n, nAdouci, a;
            float[,] hauteurs, adouci;
            byte[] roche, desert;

            public SolArbres(Terrain terrain)
            {
                var donnees = terrain.terrainData;
                origine = terrain.transform.position;
                taille = donnees.size.x;
                hMax = donnees.size.y;
                n = donnees.heightmapResolution;
                pas = taille / (n - 1);
                hauteurs = donnees.GetHeights(0, 0, n, n);

                // Le relief lissé : un point tous les 8 pas (~8 m), moyenné deux fois sur ± 3 points (une fenêtre d'environ 50 m).
                const int saut = 8, rayon = 3;
                nAdouci = (n - 1) / saut + 1;
                pasAdouci = pas * saut;
                adouci = new float[nAdouci, nAdouci];
                for (int j = 0; j < nAdouci; j++)
                    for (int i = 0; i < nAdouci; i++) adouci[j, i] = hauteurs[Mathf.Min(j * saut, n - 1), Mathf.Min(i * saut, n - 1)] * hMax + origine.y;
                for (int passe = 0; passe < 2; passe++)
                {
                    adouci = Moyenner(adouci, rayon, true);
                    adouci = Moyenner(adouci, rayon, false);
                }

                // Les couches de sol, par bandes (la carte entière en flottants pèserait ~150 Mo).
                a = donnees.alphamapResolution;
                int couches = donnees.alphamapLayers, iRoche = -1, iRouge = -1, iSable = -1;
                var noms = donnees.terrainLayers;
                for (int l = 0; l < noms.Length && l < couches; l++)
                {
                    if (!noms[l]) continue;
                    if (noms[l].name == "Roche") iRoche = l;
                    else if (noms[l].name == "RocheRouge") iRouge = l;
                    else if (noms[l].name == "Sable") iSable = l;
                }
                if (iRoche < 0) Debug.LogWarning("Ranch : couche « Roche » introuvable sur le terrain : la roche ne compte pas pour les arbres.");
                roche = new byte[a * a];
                desert = new byte[a * a];
                const int bande = 128;
                for (int j0 = 0; j0 < a; j0 += bande)
                {
                    int lignes = Mathf.Min(bande, a - j0);
                    var cartes = donnees.GetAlphamaps(0, j0, a, lignes);
                    for (int j = 0; j < lignes; j++)
                        for (int i = 0; i < a; i++)
                        {
                            float r = (iRoche >= 0 ? cartes[j, i, iRoche] : 0f) + (iRouge >= 0 ? cartes[j, i, iRouge] : 0f);
                            float d = (iSable >= 0 ? cartes[j, i, iSable] : 0f) + (iRouge >= 0 ? cartes[j, i, iRouge] : 0f);
                            roche[(j0 + j) * a + i] = (byte)Mathf.RoundToInt(Mathf.Clamp01(r) * 255f);
                            desert[(j0 + j) * a + i] = (byte)Mathf.RoundToInt(Mathf.Clamp01(d) * 255f);
                        }
                }
            }

            static float[,] Moyenner(float[,] g, int rayon, bool enX)
            {
                int ny = g.GetLength(0), nx = g.GetLength(1);
                var r = new float[ny, nx];
                for (int j = 0; j < ny; j++)
                    for (int i = 0; i < nx; i++)
                    {
                        float somme = 0f;
                        for (int k = -rayon; k <= rayon; k++)
                            somme += enX ? g[j, Mathf.Clamp(i + k, 0, nx - 1)] : g[Mathf.Clamp(j + k, 0, ny - 1), i];
                        r[j, i] = somme / (2 * rayon + 1);
                    }
                return r;
            }

            public bool Dedans(float x, float z, float marge) =>
                x >= origine.x + marge && z >= origine.z + marge && x <= origine.x + taille - marge && z <= origine.z + taille - marge;

            // La distance au bord du terrain (m), négative dehors.
            public float DistanceAuBord(float x, float z) =>
                Mathf.Min(Mathf.Min(x - origine.x, origine.x + taille - x), Mathf.Min(z - origine.z, origine.z + taille - z));

            // La hauteur du sol dans la scène (m), interpolée.
            public float Hauteur(float x, float z) => Lire(hauteurs, (x - origine.x) / pas, (z - origine.z) / pas) * hMax + origine.y;

            public float HauteurAdoucie(float x, float z) => Lire(adouci, (x - origine.x) / pasAdouci, (z - origine.z) / pasAdouci);

            static float Lire(float[,] g, float u, float v)
            {
                int ny = g.GetLength(0), nx = g.GetLength(1);
                u = Mathf.Clamp(u, 0f, nx - 1.001f);
                v = Mathf.Clamp(v, 0f, ny - 1.001f);
                int i = (int)u, j = (int)v;
                float fu = u - i, fv = v - j;
                return Mathf.Lerp(Mathf.Lerp(g[j, i], g[j, i + 1], fu), Mathf.Lerp(g[j + 1, i], g[j + 1, i + 1], fu), fv);
            }

            // La pente (dh/dx, dh/dz), sur ± 2 m. Sa longueur est la pente en part (0,6 = 60 %).
            public Vector2 Gradient(float x, float z)
            {
                const float d = 2f;
                return new Vector2((Hauteur(x + d, z) - Hauteur(x - d, z)) / (2f * d), (Hauteur(x, z + d) - Hauteur(x, z - d)) / (2f * d));
            }

            int Case(float x, float z)
            {
                int i = Mathf.Clamp((int)((x - origine.x) / taille * a), 0, a - 1), j = Mathf.Clamp((int)((z - origine.z) / taille * a), 0, a - 1);
                return j * a + i;
            }

            public float Roche(float x, float z) => roche[Case(x, z)] / 255f;
            public float Desert(float x, float z) => desert[Case(x, z)] / 255f;
        }

        // Des segments (scène) rangés par cases, pour trouver vite la voie la plus proche.
        class GrilleTraces
        {
            const float Cote = 16f;
            readonly Dictionary<long, List<int>> cases = new Dictionary<long, List<int>>();
            readonly List<Vector2> debuts = new List<Vector2>(), fins = new List<Vector2>();

            static long Cle(int i, int j) => ((long)i << 32) | (uint)j;

            public void AjouterLigne(IList<Vector2> plan)
            {
                for (int k = 0; k + 1 < plan.Count; k++) Ajouter(PlanVersScene(plan[k]), PlanVersScene(plan[k + 1]));
            }

            void Ajouter(Vector2 p, Vector2 q)
            {
                int indice = debuts.Count;
                debuts.Add(p);
                fins.Add(q);
                int i0 = Mathf.FloorToInt(Mathf.Min(p.x, q.x) / Cote), i1 = Mathf.FloorToInt(Mathf.Max(p.x, q.x) / Cote);
                int j0 = Mathf.FloorToInt(Mathf.Min(p.y, q.y) / Cote), j1 = Mathf.FloorToInt(Mathf.Max(p.y, q.y) / Cote);
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                    {
                        long cle = Cle(i, j);
                        if (!cases.TryGetValue(cle, out var liste)) cases[cle] = liste = new List<int>();
                        liste.Add(indice);
                    }
            }

            // La distance (m) au segment le plus proche, cherché jusqu'à « portee » m ; float.MaxValue si aucun.
            public float Distance(Vector2 p, float portee)
            {
                float d = float.MaxValue;
                int i0 = Mathf.FloorToInt((p.x - portee) / Cote), i1 = Mathf.FloorToInt((p.x + portee) / Cote);
                int j0 = Mathf.FloorToInt((p.y - portee) / Cote), j1 = Mathf.FloorToInt((p.y + portee) / Cote);
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                        if (cases.TryGetValue(Cle(i, j), out var liste))
                            foreach (int k in liste) d = Mathf.Min(d, DistanceSegment(p, debuts[k], fins[k]));
                return d;
            }
        }

        // Des disques (scène : x, z, rayon) rangés par cases : la place prise par les troncs et les rochers.
        class GrilleDisques
        {
            const float Cote = 4f;
            readonly Dictionary<long, List<int>> cases = new Dictionary<long, List<int>>();
            public readonly List<Vector3> disques = new List<Vector3>();
            float rayonMax;

            static long Cle(int i, int j) => ((long)i << 32) | (uint)j;

            public int Ajouter(float x, float z, float rayon)
            {
                int indice = disques.Count;
                disques.Add(new Vector3(x, z, rayon));
                rayonMax = Mathf.Max(rayonMax, rayon);
                long cle = Cle(Mathf.FloorToInt(x / Cote), Mathf.FloorToInt(z / Cote));
                if (!cases.TryGetValue(cle, out var liste)) cases[cle] = liste = new List<int>();
                liste.Add(indice);
                return indice;
            }

            // Les disques qui touchent le disque (x, z, rayon), ajoutés à « trouves » (vidée d'abord).
            public void Touches(float x, float z, float rayon, List<int> trouves)
            {
                trouves.Clear();
                int portee = Mathf.CeilToInt((rayon + rayonMax) / Cote);
                int ci = Mathf.FloorToInt(x / Cote), cj = Mathf.FloorToInt(z / Cote);
                for (int j = cj - portee; j <= cj + portee; j++)
                    for (int i = ci - portee; i <= ci + portee; i++)
                        if (cases.TryGetValue(Cle(i, j), out var liste))
                            foreach (int k in liste)
                            {
                                Vector3 d = disques[k];
                                float dx = d.x - x, dz = d.y - z, somme = d.z + rayon;
                                if (dx * dx + dz * dz < somme * somme) trouves.Add(k);
                            }
            }

            readonly List<int> tampon = new List<int>();
            public bool Libre(float x, float z, float rayon)
            {
                Touches(x, z, rayon, tampon);
                return tampon.Count == 0;
            }
        }

        // Un nombre de 0 à 1 tiré de trois entiers (une case, un numéro) : le même à chaque passe.
        static float HasardArbre(int i, int j, int graine)
        {
            unchecked
            {
                uint h = (uint)i * 73856093u ^ (uint)j * 19349663u ^ (uint)graine * 83492791u;
                h ^= h >> 13;
                h *= 0x5bd1e995u;
                h ^= h >> 15;
                return (h & 0xFFFFFFu) / 16777216f;
            }
        }

        static float BruitPeuplement(float x, float z) =>
            (1f - PartPetitsPeuplements) * Mathf.PerlinNoise(x / EchelleGrandsPeuplements + 17.3f, z / EchelleGrandsPeuplements + 4.1f)
            + PartPetitsPeuplements * Mathf.PerlinNoise(x / EchellePetitsPeuplements + 91.7f, z / EchellePetitsPeuplements + 33.2f);

        // La vallée de l'ouest (sa zone jouable, flanc compris, et sa suite au nord des Fox), élargie de BordValleeOuest m.
        static bool DansValleeOuestElargie(float x, float z) =>
            HorsRectangle(x, z, CentreZoneOuest.x, CentreZoneOuest.y, DemiZoneOuest.x, DemiZoneOuest.y) < BordValleeOuest
            || HorsRectangle(x, z, CentreZoneFox.x, CentreZoneFox.y, DemiZoneFox.x, DemiZoneFox.y) < BordValleeOuest;

        // Là où la vallée est plantée : la vallée de l'ouest élargie, et la prairie jusqu'aux collines de la ville (là où ValleeDecor plantait ses plaques).
        static bool DansValleeArbres(float x, float z, float hors)
        {
            if (DansValleeOuestElargie(x, z)) return true;
            float px = x + DemiPlan, py = DemiPlan - z;
            return hors <= 0f && px >= VallonX0 && px <= 285f && py >= VallonY0 && py <= 520f;
        }

        static RegionArbres RegionArbresDe(float x, float z, float hors)
        {
            if (hors > 0f) return RegionArbres.Montagnes;
            if (HorsRectangle(x, z, CentreZoneOuest.x, CentreZoneOuest.y, DemiZoneOuest.x, DemiZoneOuest.y) <= 0f)
            {
                if (CollinesOuestIci(x, z) > HauteurMinColline) return RegionArbres.Collines;
                float monte = MonteePlateauOuest(x, z);
                if (monte >= 0.95f) return RegionArbres.Plateau;
                if (monte > 0.05f) return RegionArbres.Flanc;
            }
            return RegionArbres.Prairie;
        }

        static float CouvertureDe(RegionArbres region)
        {
            switch (region)
            {
                case RegionArbres.Plateau: return CouverturePlateau;
                case RegionArbres.Collines: return CouvertureCollines;
                case RegionArbres.Flanc: return CouvertureFlanc;
                case RegionArbres.Montagnes: return CouvertureMontagnes;
                default: return CouverturePrairie;
            }
        }

        // La distance d'un point à la rive d'un étang (m, à peu près), négative dans l'eau.
        static float RiveEtangMetres(float px, float py, (float x, float y, float rx, float ry) e)
        {
            float ex = (px - e.x) / e.rx, ey = (py - e.y) / e.ry;
            return (Mathf.Sqrt(ex * ex + ey * ey) - 1f) * Mathf.Min(e.rx, e.ry);
        }

        // Ce point est-il dans un des arcs boisés de l'étang k ? (angles dans la scène ; un ou deux arcs, tirés du numéro de l'étang)
        static bool DansArcEtang(int k, float x, float z)
        {
            var e = EtangsOuest[k];
            Vector2 centre = PlanVersScene(new Vector2(e.x, e.y));
            float angle = Mathf.Atan2(z - centre.y, x - centre.x) * Mathf.Rad2Deg;
            bool deux = HasardArbre(k, 0, 21) < 0.5f;
            float milieu = HasardArbre(k, 0, 22) * 360f;
            if (!deux)
                return Mathf.Abs(Mathf.DeltaAngle(angle, milieu)) < Mathf.Lerp(ArcEtangMin, ArcEtangMax, HasardArbre(k, 0, 23)) / 2f;
            // deux arcs face à face (± 30°) : il reste toujours au moins 30° de trouée entre eux
            float arc1 = Mathf.Lerp(ArcEtangMin, ArcDoubleMax, HasardArbre(k, 0, 24)), arc2 = Mathf.Lerp(ArcEtangMin, ArcDoubleMax, HasardArbre(k, 0, 25));
            float autre = milieu + 180f + (HasardArbre(k, 0, 26) - 0.5f) * 60f;
            return Mathf.Abs(Mathf.DeltaAngle(angle, milieu)) < arc1 / 2f || Mathf.Abs(Mathf.DeltaAngle(angle, autre)) < arc2 / 2f;
        }

        // De la roche nue sous ce point ?
        static bool SurLaRoche(SolArbres sol, float x, float z, float pente) => pente > PenteRocheNue && sol.Roche(x, z) > RocheMaxArbre;

        // La note d'aptitude du sol (0 : pas d'arbre).
        static float AptitudeArbre(SolArbres sol, float x, float z, out float altitude)
        {
            altitude = sol.Hauteur(x, z);
            if (altitude > AltitudeLimiteArbres) return 0f;
            Vector2 g = sol.Gradient(x, z);
            float pente = g.magnitude;
            float fPente = pente <= PenteLibre ? 1f
                : pente <= PenteGenante ? Mathf.Lerp(1f, FacteurPenteGenante, (pente - PenteLibre) / (PenteGenante - PenteLibre))
                : Mathf.Lerp(FacteurPenteGenante, 0f, (pente - PenteGenante) / (PenteInterdite - PenteGenante));
            if (fPente <= 0f || SurLaRoche(sol, x, z, pente) || sol.Desert(x, z) > SolDesertMax) return 0f;
            // Le versant : +1 si le sol descend vers le nord (+z), -1 vers le sud ; compte pleinement à partir de PenteOrientation.
            float versant = pente > 1e-4f ? -g.y / pente : 0f;
            float fVersant = 1f + (versant > 0f ? (FacteurVersantNord - 1f) * versant : (1f - FacteurVersantSud) * versant) * Lisse(pente / PenteOrientation);
            // La forme : plus bas que le relief lissé = un creux (abrité, plus humide), plus haut = une crête (ventée).
            float creux = Mathf.Clamp((sol.HauteurAdoucie(x, z) - altitude) / EcartFormeArbres, -1f, 1f);
            float fForme = creux > 0f ? Mathf.Lerp(1f, FacteurCreux, creux) : Mathf.Lerp(1f, FacteurCrete, -creux);
            float fAltitude = altitude <= AltitudeForet ? 1f : FacteurAltitudeEpars;
            return fPente * fVersant * fForme * fAltitude;
        }

        // Ce qui gêne un arbre : 0 interdit, sinon la chance qui reste près des routes et des chemins.
        static float GeneArbre(float x, float z, GrilleTraces routes, GrilleTraces chemins, GrilleTraces fleuve, List<(Rect boite, Vector2[] contour)> pres)
        {
            var p = new Vector2(x, z);
            float dRoute = routes.Distance(p, DemiLargeurRoute + MargeRouteArbresFin + 1f) - DemiLargeurRoute;
            if (dRoute < MargeRouteArbres) return 0f;
            float dChemin = chemins.Distance(p, DemiLargeurPiste + MargeCheminArbresFin + 1f) - DemiLargeurPiste;
            if (dChemin < MargeCheminArbres) return 0f;
            if (fleuve.Distance(p, DemiLargeurFleuve + MargeFleuveArbres + 1f) < DemiLargeurFleuve + MargeFleuveArbres) return 0f;
            float px = x + DemiPlan, py = DemiPlan - z;
            var plan = new Vector2(px, py);
            foreach (var lieu in TousLesLieux)
                if (lieu.nom != "Terrain G" && lieu.Distance(x, z) < MargeLieuxArbres) return 0f;     // le terrain G est caché (ValleeDecor)
            if (DistanceTerrainOuest(px, py) < MargeLieuxArbres) return 0f;                        // cours et grands terrains
            foreach (var (boite, contour) in pres)
            {
                if (!boite.Contains(plan)) continue;
                if (DansContour(plan, contour)) return 0f;
                for (int k = 0; k + 1 < contour.Length; k++)
                    if (DistanceSegment(plan, contour[k], contour[k + 1]) < MargeLieuxArbres) return 0f;
            }
            foreach (var e in EtangsOuest)
                if (RiveEtangMetres(px, py, e) < MargeLieuxArbres) return 0f;
            if (DansUneClairiere(x, z)) return 0f;
            return Lisse((dRoute - MargeRouteArbres) / (MargeRouteArbresFin - MargeRouteArbres))
                * Lisse((dChemin - MargeCheminArbres) / (MargeCheminArbresFin - MargeCheminArbres));
        }

        [OutilRanch("Ranch/Carte/Peupler les arbres (vallée de l'ouest et montagnes)")]
        static void MenuPeuplerArbres()
        {
            if (RefuserSiArbresZoneEnSerie("Peupler les arbres")) return;
            PeuplerArbres();
        }

        [OutilRanch("Ranch/Carte/Remettre les arbres cachés par le peuplement")]
        static void MenuRemettreArbresPeuplement()
        {
            if (RefuserSiArbresZoneEnSerie("Remettre les arbres cachés")) return;
            var scene = EditorSceneManager.GetActiveScene();
            int remis = RemettreArbresPeuplement(scene);
            if (remis > 0) EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"Ranch : {remis} arbres cachés par le peuplement remis. Le groupe « {NomPeuplement} » n'est pas touché : supprime-le à la main si tu veux revenir en arrière. Enregistre la scène.");
        }

        // Les arbres de la scène (anciens), dans l'ordre de la hiérarchie, hors du groupe du peuplement.
        static List<Transform> ArbresHorsPeuplement(UnityEngine.SceneManagement.Scene scene)
        {
            var arbres = new List<Transform>();
            foreach (var racine in scene.GetRootGameObjects())
            {
                if (racine.name == NomPeuplement) continue;
                foreach (var t in racine.GetComponentsInChildren<Transform>(true))
                    if (EstUnArbre(t.gameObject)) arbres.Add(t);
            }
            return arbres;
        }

        static int RemettreArbresPeuplement(UnityEngine.SceneManagement.Scene scene)
        {
            int remis = 0;
            foreach (var t in ArbresHorsPeuplement(scene))
            {
                if (!t.name.EndsWith(SuffixeCachePeuplement)) continue;
                t.name = t.name.Substring(0, t.name.Length - SuffixeCachePeuplement.Length);
                t.gameObject.SetActive(true);
                remis++;
            }
            return remis;
        }

        internal static string PeuplerArbres()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var terrain = TerrainJeu.Principal;
            if (!terrain || terrain.name != "Relief" || !terrain.terrainData) return "Pas de terrain « Relief » dans la scène ouverte : ouvre CartePrincipale.";
            var prefabs = new GameObject[SapinsPeuplement.Length];
            for (int m = 0; m < prefabs.Length; m++)
            {
                prefabs[m] = AssetDatabase.LoadAssetAtPath<GameObject>(DossierSapins + SapinsPeuplement[m] + ".prefab");
                if (!prefabs[m])
                {
                    string message = $"Peuplement : prefab {DossierSapins}{SapinsPeuplement[m]}.prefab introuvable, rien n'est fait.";
                    Debug.LogWarning("Ranch : " + message);
                    return message;
                }
            }

            // 1. Le groupe d'avant est retiré, les arbres cachés par la passe d'avant sont remis.
            foreach (var racine in scene.GetRootGameObjects())
                if (racine.name == NomPeuplement) Object.DestroyImmediate(racine);
            int remis = RemettreArbresPeuplement(scene);

            var sol = new SolArbres(terrain);
            Vector3 origine = terrain.transform.position;
            var (routes, chemins, fleuve, pres) = TracesPourArbres();

            // 2. Les anciens arbres qui ne vont pas sont cachés.
            var caches = new int[RaisonsCacherArbre.Length];
            var gardes = new List<Transform>();
            var doublons = new GrilleDisques();
            foreach (var t in ArbresHorsPeuplement(scene))
            {
                if (!t.gameObject.activeInHierarchy) continue;
                float x = t.position.x, z = t.position.z;
                int raison = RaisonDeCacherArbre(t, x, z, sol, routes, chemins);
                if (raison < 0)
                {
                    if (doublons.Libre(x, z, DoublonArbre)) doublons.Ajouter(x, z, 0f);
                    else raison = RaisonsCacherArbre.Length - 1;
                }
                if (raison < 0) { gardes.Add(t); continue; }
                t.name += SuffixeCachePeuplement;
                t.gameObject.SetActive(false);
                caches[raison]++;
            }

            // La place déjà prise : les troncs gardés et les rochers.
            var place = new GrilleDisques();
            foreach (var t in gardes) place.Ajouter(t.position.x, t.position.z, EcartMinArbre * 0.5f * Mathf.Clamp(t.lossyScale.y, 0.5f, 2f));
            int rochers = AjouterRochers(scene, place);

            // 3. Les brise-vent, d'abord : ils passent avant la forêt.
            var prevus = new List<ArbrePrevu>();
            int nBriseVent = 0;
            for (int c = 0; c < CoursVallee.Length; c++)
            {
                var (cx, cy, largeur, profondeur) = CoursVallee[c];
                float ouest = profondeur * PartBriseVent, nord = largeur * PartBriseVent, longueur = ouest + nord;
                int nombre = Mathf.Clamp(Mathf.RoundToInt(longueur / EcartBriseVent), BriseVentMin, BriseVentMax);
                float pasRangee = longueur / nombre;
                for (int k = 0; k < nombre; k++)
                {
                    // le long du côté ouest (du sud vers le coin nord-ouest), puis du côté nord (vers l'est) ; recul de 6 à 10 m
                    float s = (k + 0.5f) * pasRangee + (HasardArbre(k, c, 11) - 0.5f) * pasRangee * 0.4f;
                    float recul = Mathf.Lerp(BriseVentPres, BriseVentLoin, HasardArbre(k, c, 12));
                    Vector2 plan = s < ouest ? new Vector2(cx - recul, cy + ouest - s) : new Vector2(cx + (s - ouest), cy - recul);
                    Vector2 p = PlanVersScene(plan);
                    if (!sol.Dedans(p.x, p.y, 2f) || GeneArbre(p.x, p.y, routes, chemins, fleuve, pres) <= 0f) continue;
                    if (AptitudeArbre(sol, p.x, p.y, out _) <= 0f) continue;
                    float echelle = Mathf.Lerp(0.9f, 1.3f, HasardArbre(k, c, 13));
                    if (!place.Libre(p.x, p.y, EcartMinArbre * 0.5f * echelle)) continue;
                    place.Ajouter(p.x, p.y, EcartMinArbre * 0.5f * echelle);
                    prevus.Add(new ArbrePrevu
                    {
                        x = p.x, z = p.y, echelle = echelle, angle = HasardArbre(k, c, 14) * 360f, rang = -1f,
                        modele = HasardArbre(k, c, 15) < 0.6f ? DenseGrand : DensePetit, region = RegionArbres.BriseVent,
                    });
                    nBriseVent++;
                }
            }

            // 4. Les peuplements, en deux temps : chaque case libre est notée, puis le seuil du masque est pris dans la répartition du bruit sur le sol
            //    libre de SA région (le bruit, à 150 m, varie trop d'un endroit à l'autre : un seuil pris sur toute la carte donnait 9 % de bois sur le
            //    plateau pour 30 % voulus) ; une couverture de 30 % veut alors dire 30 % du sol libre de la région au-dessus du seuil.
            float cote = Mathf.Sqrt(10000f / DensiteCoeur), aireCase = cote * cote / 10000f;   // ha
            var surface = new float[NomsRegionsArbres.Length];
            var surfacePeuplee = new float[NomsRegionsArbres.Length];
            var candidats = new List<(int ci, int cj, float x, float z, float gene, float voulue, float altitude, float bruit, RegionArbres region, RegionArbres repartition)>();
            var bruits = new List<float>[NomsRegionsArbres.Length];
            for (int r = 0; r < bruits.Length; r++) bruits[r] = new List<float>();
            int nCases = Mathf.FloorToInt((sol.taille - 4f) / cote);
            for (int cj = 0; cj < nCases; cj++)
                for (int ci = 0; ci < nCases; ci++)
                {
                    float x = origine.x + 2f + (ci + HasardArbre(ci, cj, 1)) * cote, z = origine.z + 2f + (cj + HasardArbre(ci, cj, 2)) * cote;
                    float hors = HorsZoneFinale(x, z);
                    bool montagne = hors > 0f && hors < DistanceMaxMontagnes;
                    if (!montagne && !DansValleeArbres(x, z, hors)) continue;
                    var region = RegionArbresDe(x, z, hors);
                    surface[(int)region] += aireCase;
                    float gene = GeneArbre(x, z, routes, chemins, fleuve, pres);
                    if (gene <= 0f) continue;
                    float aptitude = AptitudeArbre(sol, x, z, out float altitude);
                    if (aptitude <= 0f) continue;
                    float bruit = BruitPeuplement(x, z);
                    var repartitionDe = region;
                    bruits[(int)region].Add(bruit);
                    float couverture = CouvertureDe(region);
                    if (region == RegionArbres.Montagnes)
                        couverture *= Lisse((DistanceMaxMontagnes - hors) / FonduMontagnes) * Lisse(sol.DistanceAuBord(x, z) / FonduBordTerrain);
                    // Autour des étangs : des arcs boisés, et des trouées entre eux.
                    float px = x + DemiPlan, py = DemiPlan - z;
                    for (int e = 0; e < EtangsOuest.Length; e++)
                    {
                        if (RiveEtangMetres(px, py, EtangsOuest[e]) > RiveEtangArbres + LargeurBandeEtang) continue;
                        if (DansArcEtang(e, x, z)) { couverture = Mathf.Max(couverture, CouvertureEtang); region = RegionArbres.Etangs; }
                        else couverture = 0f;
                        break;
                    }
                    float voulue = Mathf.Clamp(couverture * aptitude, 0f, 0.95f);
                    if (voulue > 0f) candidats.Add((ci, cj, x, z, gene, voulue, altitude, bruit, region, repartitionDe));
                }
            // La répartition du bruit par région (sur toute la carte s'il y a trop peu de cases).
            const int echantillons = 200;
            var repartitionCarte = new float[echantillons * echantillons];
            for (int j = 0; j < echantillons; j++)
                for (int i = 0; i < echantillons; i++)
                    repartitionCarte[j * echantillons + i] = BruitPeuplement(origine.x + (i + 0.5f) * sol.taille / echantillons, origine.z + (j + 0.5f) * sol.taille / echantillons);
            System.Array.Sort(repartitionCarte);
            var repartitions = new float[NomsRegionsArbres.Length][];
            for (int r = 0; r < repartitions.Length; r++)
            {
                repartitions[r] = bruits[r].Count >= 50 ? bruits[r].ToArray() : repartitionCarte;
                System.Array.Sort(repartitions[r]);
            }
            float Seuil(RegionArbres r, float couverture)
            {
                var valeurs = repartitions[(int)r];
                return valeurs[Mathf.Clamp(Mathf.RoundToInt((1f - couverture) * (valeurs.Length - 1)), 0, valeurs.Length - 1)];
            }

            foreach (var (ci, cj, x, z, gene, voulue, altitude, bruit, region, repartitionDe) in candidats)
            {
                float seuil = Seuil(repartitionDe, voulue);
                float chance = Lisse((bruit - seuil) / LargeurLisiere + 0.5f) * gene;
                surfacePeuplee[(int)region] += chance * aireCase;
                if (HasardArbre(ci, cj, 3) >= chance) continue;
                // Au cœur : les grands « Dense » ; en lisière : « Ouvert » ou « Petit » ; en limite des arbres : « Petit ».
                bool epars = altitude > AltitudeForet, coeur = !epars && bruit - seuil > LargeurLisiere;
                float tirage = HasardArbre(ci, cj, 4), echelle;
                int modele;
                if (coeur)
                {
                    modele = tirage < PartDenseAuCoeur ? DenseGrand : OuvertGrand;
                    echelle = Mathf.Lerp(EchelleCoeurMin, EchelleCoeurMax, HasardArbre(ci, cj, 5));
                }
                else
                {
                    modele = epars ? (tirage < 0.5f ? DensePetit : OuvertPetit) : tirage < 0.4f ? OuvertGrand : tirage < 0.7f ? OuvertPetit : DensePetit;
                    echelle = Mathf.Lerp(EchelleLisiereMin, EchelleLisiereMax, HasardArbre(ci, cj, 5));
                }
                if (!place.Libre(x, z, EcartMinArbre * 0.5f * echelle)) continue;
                place.Ajouter(x, z, EcartMinArbre * 0.5f * echelle);
                prevus.Add(new ArbrePrevu { x = x, z = z, echelle = echelle, angle = HasardArbre(ci, cj, 6) * 360f, rang = HasardArbre(ci, cj, 7), modele = modele, region = region });
            }

            // 5. Le plafond : au-delà, on garde une part égale partout (les rangs les plus bas), brise-vent compris dans le compte mais toujours gardés.
            int avantPlafond = prevus.Count;
            float facteur = 1f;
            if (prevus.Count > MaxArbresPeuplement)
            {
                int garder = Mathf.Max(0, MaxArbresPeuplement - nBriseVent);
                var foret = prevus.FindAll(a => a.region != RegionArbres.BriseVent);
                foret.Sort((a, b) => a.rang.CompareTo(b.rang));
                facteur = garder / (float)foret.Count;
                prevus = prevus.FindAll(a => a.region == RegionArbres.BriseVent);
                prevus.AddRange(foret.GetRange(0, Mathf.Min(garder, foret.Count)));
                Debug.LogWarning($"Ranch : peuplement : plafond de {MaxArbresPeuplement} arbres atteint ({avantPlafond} prévus) : densité x {facteur:0.00} partout. "
                    + "Pour plus d'arbres : monter MaxArbresPeuplement ; pour moins de surface : baisser DistanceMaxMontagnes (PeuplementArbres.cs).");
            }

            // 6. Pas d'arbre seul : les groupes de moins de ArbresMinBosquet arbres (anciens gardés compris) sont retirés ; les brise-vent restent.
            float lien = LienBosquet * cote / Mathf.Sqrt(Mathf.Max(facteur, 0.05f));
            int nGardes = gardes.Count, total = nGardes + prevus.Count;
            var parent = new int[total];
            for (int k = 0; k < total; k++) parent[k] = k;
            int Racine(int k)
            {
                while (parent[k] != k) { parent[k] = parent[parent[k]]; k = parent[k]; }
                return k;
            }
            var liens = new GrilleDisques();
            for (int k = 0; k < total; k++)
            {
                Vector2 p = k < nGardes ? new Vector2(gardes[k].position.x, gardes[k].position.z) : new Vector2(prevus[k - nGardes].x, prevus[k - nGardes].z);
                liens.Ajouter(p.x, p.y, lien * 0.5f);
            }
            var voisins = new List<int>();
            for (int k = 0; k < total; k++)
            {
                Vector3 d = liens.disques[k];
                liens.Touches(d.x, d.y, lien * 0.5f, voisins);
                foreach (int v in voisins)
                {
                    int a = Racine(k), b = Racine(v);
                    if (a != b) parent[a] = b;
                }
            }
            var taille = new int[total];
            for (int k = 0; k < total; k++) taille[Racine(k)]++;
            int seuls = 0;
            var plantes = new List<ArbrePrevu>();
            for (int k = 0; k < prevus.Count; k++)
            {
                if (prevus[k].region != RegionArbres.BriseVent && taille[Racine(nGardes + k)] < ArbresMinBosquet) { seuls++; continue; }
                plantes.Add(prevus[k]);
            }

            // 7. La pose.
            var groupePeuplement = new GameObject(NomPeuplement);
            var groupes = new Transform[NomsRegionsArbres.Length];
            for (int r = 0; r < groupes.Length; r++)
            {
                groupes[r] = new GameObject(NomsRegionsArbres[r]).transform;
                groupes[r].SetParent(groupePeuplement.transform, false);
            }
            var parRegion = new int[NomsRegionsArbres.Length];
            try
            {
                for (int k = 0; k < plantes.Count; k++)
                {
                    if (k % 250 == 0) EditorUtility.DisplayProgressBar("Peuplement", $"Arbres posés : {k} sur {plantes.Count}", k / (float)plantes.Count);
                    var a = plantes[k];
                    var objet = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[a.modele], groupes[(int)a.region]);
                    var position = new Vector3(a.x, 0f, a.z);
                    position.y = terrain.SampleHeight(position) + origine.y - EnfoncementArbre;
                    objet.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, a.angle, 0f));
                    objet.transform.localScale *= a.echelle;
                    parRegion[(int)a.region]++;
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            for (int r = 0; r < groupes.Length; r++)
                if (groupes[r].childCount == 0) Object.DestroyImmediate(groupes[r].gameObject);
            RendreStatique(groupePeuplement.transform);
            EditorSceneManager.MarkSceneDirty(scene);

            // 8. Le bilan.
            float surfaceTotale = 0f, peupleeTotale = 0f;
            var details = new List<string>();
            for (int r = 0; r < NomsRegionsArbres.Length; r++)
            {
                surfaceTotale += surface[r];
                peupleeTotale += surfacePeuplee[r];
                if (r == (int)RegionArbres.Etangs || r == (int)RegionArbres.BriseVent) details.Add($"{NomsRegionsArbres[r].ToLower()} {parRegion[r]}");
                else details.Add($"{NomsRegionsArbres[r].ToLower()} {parRegion[r]} ({surface[r]:0.0} ha, {(surface[r] > 0f ? surfacePeuplee[r] / surface[r] * 100f : 0f):0} % en peuplement)");
            }
            int cachesTotal = 0;
            var raisons = new List<string>();
            for (int r = 0; r < caches.Length; r++)
            {
                cachesTotal += caches[r];
                if (caches[r] > 0) raisons.Add($"{RaisonsCacherArbre[r]} {caches[r]}");
            }
            string bilan = $"peuplement : {plantes.Count} arbres plantés ({string.Join(", ", details)}) ; "
                + $"densité moyenne {(surfaceTotale > 0f ? plantes.Count / surfaceTotale : 0f):0.0} arbres/ha sur {surfaceTotale:0} ha, "
                + $"{(peupleeTotale > 0f ? plantes.Count / peupleeTotale : 0f):0} arbres/ha dans les peuplements ; {seuls} arbres seuls retirés ; "
                + (facteur < 1f ? $"PLAFOND atteint ({avantPlafond} prévus, densité x {facteur:0.00} partout) ; " : $"plafond non atteint ({avantPlafond} sur {MaxArbresPeuplement}) ; ")
                + $"anciens arbres : {cachesTotal} cachés ({(raisons.Count > 0 ? string.Join(", ", raisons) : "aucun")}), {gardes.Count} gardés, {remis} remis avant la passe ; "
                + $"{rochers} rochers évités. Enregistre la scène.";
            Debug.Log("Ranch : " + bilan);
            return bilan;
        }

        // Les voies, le fleuve et les prés, là où un arbre gêne (GeneArbre). Aussi pour la forêt des collines (ForetCollinesCarte.cs).
        static (GrilleTraces routes, GrilleTraces chemins, GrilleTraces fleuve, List<(Rect boite, Vector2[] contour)> pres) TracesPourArbres()
        {
            var routes = new GrilleTraces();
            foreach (var trace in RoutesCarte) routes.AjouterLigne(AxeRouteKit(trace));   // la courbe où le pack pose la chaussée
            routes.AjouterLigne(AxeRouteSud());
            var chemins = new GrilleTraces();
            foreach (var groupe in new[] { CheminsOuest, PistesCarte, PistesDesert })
                foreach (var trace in groupe) chemins.AjouterLigne(AxeVoieSud(trace));
            var fleuve = new GrilleTraces();
            fleuve.AjouterLigne(FleuveCarte);
            var pres = new List<(Rect boite, Vector2[] contour)>();
            foreach (var (_, contour) in PresVallee)
            {
                float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
                foreach (var q in contour) { x0 = Mathf.Min(x0, q.x); x1 = Mathf.Max(x1, q.x); y0 = Mathf.Min(y0, q.y); y1 = Mathf.Max(y1, q.y); }
                pres.Add((Rect.MinMaxRect(x0 - MargeLieuxArbres, y0 - MargeLieuxArbres, x1 + MargeLieuxArbres, y1 + MargeLieuxArbres), contour));
            }
            return (routes, chemins, fleuve, pres);
        }

        // La place prise par les rochers de la scène (pierres d'extérieur, rochers du décor), ajoutée à « place » ; rend leur nombre.
        static int AjouterRochers(UnityEngine.SceneManagement.Scene scene, GrilleDisques place)
        {
            int rochers = 0;
            if (!scene.IsValid() || !scene.isLoaded) return 0;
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
                    place.Ajouter(boite.center.x, boite.center.z, Mathf.Max(boite.extents.x, boite.extents.z));
                    rochers++;
                }
            return rochers;
        }

        // Pourquoi cacher cet ancien arbre (indice dans RaisonsCacherArbre), ou -1. Les arbres posés par les lieux (jardins, rues, parcs : sous « Lieux »,
        // hors du décor de la vallée) ne sont pas jugés sur les lieux, les cours ni les routes : ils y sont exprès.
        static int RaisonDeCacherArbre(Transform t, float x, float z, SolArbres sol, GrilleTraces routes, GrilleTraces chemins)
        {
            if (DansValleeOuestElargie(x, z)) return 0;
            if (sol.Dedans(x, z, 2f))
            {
                float pente = sol.Gradient(x, z).magnitude;
                if (pente > PenteCacherArbre) return 1;
                if (SurLaRoche(sol, x, z, pente)) return 2;
            }
            float px = x + DemiPlan, py = DemiPlan - z;
            var plan = new Vector2(px, py);
            foreach (var (_, contour) in PresVallee)
                if (DansContour(plan, contour)) return 3;
            bool deLieu = false;
            for (var p = t.parent; p; p = p.parent)
            {
                if (p.name == NomDecorVallee) break;
                if (p.name == "Lieux" && !p.parent) { deLieu = true; break; }
            }
            if (!deLieu)
            {
                foreach (var (cx, cy, l, pr) in CoursVallee)
                    if (px > cx && px < cx + l && py > cy && py < cy + pr) return 4;
                foreach (var lieu in TousLesLieux)
                    if (lieu.nom != "Terrain G" && lieu.Distance(x, z) <= 0f) return 5;
            }
            foreach (var e in EtangsOuest)
                if (RiveEtangMetres(px, py, e) < RiveCacherArbre) return 6;
            if (!deLieu)
            {
                var s = new Vector2(x, z);
                if (routes.Distance(s, DemiLargeurRoute + MargeVoieCacher + 1f) < DemiLargeurRoute + MargeVoieCacher) return 7;
                if (chemins.Distance(s, DemiLargeurPiste + MargeVoieCacher + 1f) < DemiLargeurPiste + MargeVoieCacher) return 7;
            }
            return -1;
        }
    }
}
