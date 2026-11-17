using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le relief de la carte principale : un terrain Unity de 2 km de côté, dont seul le carré du milieu (800 m) est
    // jouable. Dedans : un replat à hauteur fixe sous chaque lieu, des collines entre eux, des routes en pente douce.
    // Autour : une pente raide (le bord, infranchissable), puis des montagnes, enneigées en haut, pour la vue.
    // Les hauteurs sont en mètres au-dessus du fond de la vallée, qui est à y = 0 dans la scène.
    // Le terrain (Genere/Carte/Relief.asset) est recalculé à chaque construction de la carte, après une copie (voir
    // ConstruireCartePrincipale) ; ses couches (herbe, roche…) sont créées une fois, puis gardées telles quelles.
    public static partial class ConstructeurScene
    {
        const float TailleRelief = 2000f, HauteurMaxRelief = 320f, ProfondeurSousVallee = 20f;
        // Environ 1 m par point de relief et par point de peinture : les routes restent nettes.
        const int ResolutionRelief = 2049, ResolutionPeinture = 2048;
        // La zone jouable : un carré aux coins arrondis (demi-côté, rayon des coins), puis la pente du bord.
        const float DemiZoneJouable = 360f, RayonAngleZone = 70f, LargeurBord = 40f;
        // Le sol du bord monte jusqu'aux montagnes sur à peu près cette largeur : assez pour qu'il n'y ait pas de falaise
        // grise, assez peu pour que les montagnes commencent juste derrière la route du tour (on ne sort pas grâce aux
        // murs invisibles, ConstruireLimitesCarte).
        const float LargeurPenteBord = 70f;
        const float DemiLargeurRoute = 3.5f, DemiLargeurPiste = 1.6f;
        const string DossierCarte = DossierGenere + "/Carte";

        static float PasRelief => TailleRelief / (ResolutionRelief - 1);

        // Ce que le calcul du relief laisse pour placer le reste : les hauteurs (m, [z, x]) et, pour chaque point de
        // la grille, la distance à la route et à la piste les plus proches.
        class ReliefCarte
        {
            public float[,] hauteurs, distanceRoute, distancePiste, distanceFleuve, niveauFleuve, rocheMassifs;

            public float DistanceRoute(float x, float z) => Lire(distanceRoute, x, z);
            public float DistancePiste(float x, float z) => Lire(distancePiste, x, z);
            public float DistanceFleuve(float x, float z) => Lire(distanceFleuve, x, z);
            // La part de roche nue des massifs en ce point (leurs chaos de granit), de 0 à 1 ; 0 sur les lieux.
            public float RocheMassifs(float x, float z) => Lire(rocheMassifs, x, z);

            static float Lire(float[,] grille, float x, float z)
            {
                int i = Mathf.Clamp(Mathf.RoundToInt((x + TailleRelief / 2f) / PasRelief), 0, ResolutionRelief - 1);
                int j = Mathf.Clamp(Mathf.RoundToInt((z + TailleRelief / 2f) / PasRelief), 0, ResolutionRelief - 1);
                return grille[j, i];
            }
        }

        static Terrain ConstruireRelief(out ReliefCarte relief)
        {
            CreerDossier(DossierGenere, "Carte");
            int n = ResolutionRelief;
            float pas = PasRelief, debut = -TailleRelief / 2f;
            var hauteurs = new float[n, n];
            var roche = new float[n, n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                    hauteurs[j, i] = HauteurNaturelle(debut + i * pas, debut + j * pas, out roche[j, i]);
            relief = new ReliefCarte { hauteurs = hauteurs, rocheMassifs = roche };

            // Les routes, puis les pistes (tracées sur les routes déjà aplanies).
            relief.distanceRoute = TracerVoies(hauteurs, RoutesCarte, DemiLargeurRoute, 5f, 1f);
            relief.distancePiste = TracerVoies(hauteurs, PistesCarte, DemiLargeurPiste, 3f, 0.8f);
            // Le fleuve en dernier : son lit ne doit pas être comblé par le profil d'une route (le pont l'enjambe).
            CreuserFleuve(hauteurs, out relief.distanceFleuve, out relief.niveauFleuve);

            // Les couches du sol d'abord : leurs textures sont (ré)importées ici, avant de toucher au terrain. Une
            // importation pendant que le terrain est modifié mais pas encore enregistré peut le faire relire depuis le
            // disque, et il perdrait son relief.
            var couches = CouchesRelief();
            var herbes = ModelesHerbe();

            // Le terrain existant est réécrit (pas supprimé puis recréé au même endroit), puis enregistré tout de suite. Ses sculptures, passes,
            // sol et herbe peints partent : ConstruireCartePrincipale le copie d'abord (Sauvegardes/Avant-reconstruction-carte_<date>/), garde les
            // sculptures et les remet à la fin (2026-11-17, audit). Ne pas appeler ConstruireRelief d'ailleurs sans la même copie.
            const string chemin = DossierCarte + "/Relief.asset";
            var donnees = AssetDatabase.LoadAssetAtPath<TerrainData>(chemin);
            if (!donnees)
            {
                donnees = new TerrainData();
                AssetDatabase.CreateAsset(donnees, chemin);
            }
            donnees.heightmapResolution = n;
            donnees.size = new Vector3(TailleRelief, HauteurMaxRelief, TailleRelief);
            var normalisees = new float[n, n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                    normalisees[j, i] = Mathf.Clamp01((hauteurs[j, i] + ProfondeurSousVallee) / HauteurMaxRelief);
            donnees.SetHeights(0, 0, normalisees);
            Peindre(donnees, relief, couches);
            SemerHerbe(donnees, relief, herbes);
            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);

            var objet = Terrain.CreateTerrainGameObject(donnees);
            objet.name = "Relief";
            objet.transform.position = new Vector3(debut, -ProfondeurSousVallee, debut);
            var terrain = objet.GetComponent<Terrain>();
            var materiau = MateriauRelief();
            if (materiau) terrain.materialTemplate = materiau;
            terrain.heightmapPixelError = 3f;
            terrain.basemapDistance = 600f;
            // L'herbe (en 3D, plus lourde à dessiner) se voit jusqu'à 100 m ; plus loin, la brume et la couleur du sol prennent le relais.
            terrain.detailObjectDistance = DistanceHerbe;
            terrain.detailObjectDensity = 1f;

            // Vérification : le sol des lieux doit être à leur hauteur (sinon les bâtiments flotteraient).
            foreach (var lieu in TousLesLieux)
            {
                Vector3 centre = lieu.Centre;
                float sol = terrain.SampleHeight(centre) + objet.transform.position.y;
                if (Mathf.Abs(sol - lieu.hauteur) > 0.5f)
                    Debug.LogError($"Ranch : le relief n'est pas à la bonne hauteur sous « {lieu.nom} » (sol à {sol:0.0} m au lieu de {lieu.hauteur:0.0} m). Reconstruis la carte.");
            }
            return terrain;
        }

        // ───── Les hauteurs ─────

        // Le sol sans les routes : le bord et les montagnes, les collines et les massifs, une légère ondulation, et les
        // replats ; « roche » : la part de roche nue des massifs (0 sur les lieux et leur raccord).
        static float HauteurNaturelle(float x, float z) => HauteurNaturelle(x, z, out _);

        static float HauteurNaturelle(float x, float z, out float roche)
        {
            float dehors = HorsZone(x, z);
            // Le bord n'est pas un mur régulier : sa hauteur et sa largeur varient le long de la carte.
            float varieteBord = Mathf.PerlinNoise(x * 0.008f + 41f, z * 0.008f + 17f);
            float h;
            if (dehors > 0f)
            {
                // La pente du bord, qui monte doucement, puis les montagnes (des crêtes, plus ou moins hautes).
                h = (34f + 22f * varieteBord) * Lisse(dehors / (LargeurPenteBord * (0.7f + 0.6f * varieteBord)));
                h += HauteurMontagnes(x, z, Cretes);
                h += 5f * (Mathf.PerlinNoise(x * 0.025f + 31f, z * 0.025f + 7f) - 0.5f) * Lisse(dehors / 15f);
                // Côté désert : la pente monte par endroits en gradins de roche rouge (des falaises en marches, par plaques :
                // pas un escalier continu), jusqu'à mi-hauteur.
                float plaques = Lisse((Mathf.PerlinNoise(x * 0.012f + 7f, z * 0.012f + 91f) - 0.42f) / 0.2f);
                float gradins = PartDesert(x, z) * plaques * Lisse(dehors / 25f) * (1f - Lisse((h - 90f) / 40f));
                if (gradins > 0f) h = Mathf.Lerp(h, Gradins(h, x, z), gradins);
            }
            else
            {
                // Des vallonnements doux sur toute la vallée (deux échelles), et des contreforts qui montent vers le bord.
                h = 7f * (Mathf.PerlinNoise(x * 0.006f + 100f, z * 0.006f + 50f) - 0.5f)
                    + 2.5f * (Mathf.PerlinNoise(x * 0.02f + 13f, z * 0.02f + 77f) - 0.5f);
                h += 10f * varieteBord * Lisse((dehors + 70f) / 70f);
                // La prairie de l'ouest (à l'ouest de la ligne de collines, au nord du fleuve) ondule plus, comme sur le
                // plan de Benjamin.
                float prairie = Lisse((-x - 60f) / 60f) * (1f - Lisse((-z - 140f) / 60f));
                if (prairie > 0f) h += 6f * (Mathf.PerlinNoise(x * 0.011f + 19f, z * 0.011f + 3f) - 0.4f) * prairie;
            }

            foreach (var (px, py, rx, ry, hauteur) in CollinesCarte)
            {
                Vector2 c = PlanVersScene(new Vector2(px, py));
                // Des contours irréguliers (le point est déplacé par un bruit avant le calcul), et un flanc plus raide
                // que l'autre.
                float wx = x + 36f * (Mathf.PerlinNoise(x * 0.015f + 31f, z * 0.015f + 5f) - 0.5f);
                float wz = z + 36f * (Mathf.PerlinNoise(x * 0.015f + 71f, z * 0.015f + 19f) - 0.5f);
                float dx = (wx - c.x) / rx, dz = (wz - c.y) / ry;
                dx *= dx > 0f ? 1.25f : 0.85f;
                float t = dx * dx + dz * dz;
                if (t >= 1f) continue;
                float u = 1f - Mathf.Sqrt(t);
                float forme = u * u * (3f - 2f * u);
                // Des arêtes et des ravines sur les flancs, et des bosses de rocher (des chaos de granit).
                float aretes = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(x * 0.035f + px, z * 0.035f + py) - 1f);
                float rocs = Mathf.PerlinNoise(x * 0.06f + px * 0.1f, z * 0.06f + py * 0.1f);
                h += hauteur * forme * (0.7f + 0.45f * aretes + 0.35f * rocs * rocs * rocs);
            }
            h += HauteurMassifs(x, z, out roche);
            // Les mesas : un sommet plat, des flancs raides (le quart extérieur), un peu irréguliers.
            foreach (var (px, py, rx, ry, hauteur) in MesasCarte)
            {
                Vector2 c = PlanVersScene(new Vector2(px, py));
                float dx = (x - c.x) / rx, dz = (z - c.y) / ry;
                float t = dx * dx + dz * dz;
                if (t >= 1f) continue;
                float flanc = 0.25f * (0.8f + 0.4f * Mathf.PerlinNoise(x * 0.08f + 3f, z * 0.08f + 7f));
                h += hauteur * Lisse((1f - Mathf.Sqrt(t)) / flanc);
            }

            // Sous chaque lieu, le sol est plat à sa hauteur, et rejoint le relief sur « raccord » mètres (une vingtaine en
            // général) ; pas de roche nue dessus.
            foreach (var lieu in TousLesLieux)
            {
                float poids = 1f - Lisse((lieu.Distance(x, z) - 4f) / lieu.raccord);
                if (poids <= 0f) continue;
                h = Mathf.Lerp(h, lieu.hauteur, poids);
                roche *= 1f - poids;
            }
            return h;
        }

        // La part des massifs (MassifsCarte) dans la hauteur d'un point (m), et celle de la roche nue de leurs chaos de
        // granit (0 à 1). Chaque tronçon d'une crête fait une colline allongée (sa demi-largeur et sa hauteur interpolées
        // le long, son flanc raide raccourci) ; la plus haute l'emporte, ce qui joint les tronçons sans bosse ni marche là
        // où la crête tourne. Sur les hauts : des dômes (la crête monte et redescend) et des chaos (des bosses de roche
        // nue aux flancs raides, par plaques, jusqu'à 30 % de la hauteur de la crête en plus).
        static float HauteurMassifs(float x, float z, out float roche)
        {
            roche = 0f;
            if (!EmpriseMassifs().Contains(new Vector2(x, z))) return 0f;
            float h = 0f;
            // Le contour irrégulier : le point est déplacé par un bruit avant le calcul.
            var p = new Vector2(x + 30f * (Mathf.PerlinNoise(x * 0.012f + 7f, z * 0.012f + 41f) - 0.5f),
                                z + 30f * (Mathf.PerlinNoise(x * 0.012f + 59f, z * 0.012f + 13f) - 0.5f));
            float domes = 0.7f + 0.45f * Mathf.PerlinNoise(x * 0.02f + 3f, z * 0.02f + 29f);
            float rocs = Lisse((Mathf.PerlinNoise(x * 0.045f + 11f, z * 0.045f + 47f) - 0.5f) / 0.16f);
            foreach (var (cote, raide, crete) in MassifsCarte)
            {
                // Le côté raide dans la scène (le y du plan va vers le sud, le z de la scène vers le nord).
                float angle = cote * Mathf.Deg2Rad;
                var versRaide = new Vector2(Mathf.Cos(angle), -Mathf.Sin(angle));
                for (int k = 0; k < crete.Length - 1; k++)
                {
                    var (ax, ay, la, ha) = crete[k];
                    var (bx, by, lb, hb) = crete[k + 1];
                    Vector2 a = PlanVersScene(new Vector2(ax, ay)), ab = PlanVersScene(new Vector2(bx, by)) - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                    Vector2 ecart = p - (a + ab * t);
                    // L'écart compte plus du côté raide, un peu moins de l'autre.
                    float vers = Vector2.Dot(ecart, versRaide);
                    ecart += versRaide * (vers * (vers > 0f ? raide - 1f : -0.15f));
                    float r = ecart.magnitude / Mathf.Lerp(la, lb, t);
                    if (r >= 1f) continue;
                    float forme = Lisse(1f - r), hauteur = Mathf.Lerp(ha, hb, t);
                    float chaos = rocs * Lisse((forme - 0.3f) / 0.4f);
                    h = Mathf.Max(h, hauteur * forme * domes + 0.3f * hauteur * chaos);
                    roche = Mathf.Max(roche, chaos);
                }
            }
            return h;
        }

        // Le rectangle de la scène (x, z) qui contient tous les massifs, avec leur contour irrégulier (gardé une fois fait).
        static Rect? empriseMassifs;
        static Rect EmpriseMassifs()
        {
            if (empriseMassifs.HasValue) return empriseMassifs.Value;
            float xMin = float.MaxValue, xMax = float.MinValue, zMin = float.MaxValue, zMax = float.MinValue;
            foreach (var (_, _, crete) in MassifsCarte)
                foreach (var (px, py, demiLargeur, _) in crete)
                {
                    Vector2 c = PlanVersScene(new Vector2(px, py));
                    // Le flanc doux est allongé (1 / 0,85), le contour déplacé de 15 m au plus.
                    float marge = demiLargeur / 0.85f + 16f;
                    xMin = Mathf.Min(xMin, c.x - marge);
                    xMax = Mathf.Max(xMax, c.x + marge);
                    zMin = Mathf.Min(zMin, c.y - marge);
                    zMax = Mathf.Max(zMax, c.y + marge);
                }
            empriseMassifs = Rect.MinMaxRect(xMin, zMin, xMax, zMax);
            return empriseMassifs.Value;
        }

        // Une hauteur mise en marches : des replats (70 % de chaque marche) et des ressauts raides, de 8 à 14 m selon
        // l'endroit — les falaises en gradins du désert.
        static float Gradins(float h, float x, float z)
        {
            float marche = 8f + 6f * Mathf.PerlinNoise(x * 0.004f + 61f, z * 0.004f + 23f);
            float n = h / marche, palier = Mathf.Floor(n);
            return (palier + Lisse((n - palier - 0.7f) / 0.3f)) * marche;
        }

        // Distance (m) hors de la zone jouable : positive dehors, négative dedans. La zone : le carré du milieu, le coin du
        // sud-est et la bande du sud-ouest (la vallée du fleuve, ConstructeurFleuve), réunis.
        static float HorsZone(float x, float z) => Mathf.Min(Mathf.Min(
            HorsRectangle(x, z, 0f, 0f, DemiZoneJouable, DemiZoneJouable),
            HorsRectangle(x, z, CentreCoinSudEst.x, CentreCoinSudEst.y, DemiCoinSudEst.x, DemiCoinSudEst.y)),
            HorsRectangle(x, z, CentreCoinSudOuest.x, CentreCoinSudOuest.y, DemiCoinSudOuest.x, DemiCoinSudOuest.y));

        // Distance (m) hors d'un rectangle aux coins arrondis (centre, demi-côtés).
        static float HorsRectangle(float x, float z, float cx, float cz, float demiX, float demiZ)
        {
            float qx = Mathf.Abs(x - cx) - (demiX - RayonAngleZone), qz = Mathf.Abs(z - cz) - (demiZ - RayonAngleZone);
            float ox = Mathf.Max(qx, 0f), oz = Mathf.Max(qz, 0f);
            return Mathf.Sqrt(ox * ox + oz * oz) + Mathf.Min(Mathf.Max(qx, qz), 0f) - RayonAngleZone;
        }

        // Des crêtes de montagne (0 à 1) : les grandes arêtes (un bruit « en arêtes » à deux échelles), puis des arêtes
        // et des ravines de plus en plus fines, plus marquées en haut (l'érosion découpe les sommets, pas les pieds).
        static float Cretes(float x, float z)
        {
            float Arete(float frequence, float decalage)
            {
                float r = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(x * frequence + decalage, z * frequence + decalage * 1.7f) - 1f);
                return r * r;
            }
            float grandes = 0.6f * Arete(0.0045f, 11f) + 0.25f * Arete(0.012f, 5f);
            float fines = 0.08f * Arete(0.03f, 23f) + 0.045f * Arete(0.06f, 37f) + 0.025f * Arete(0.12f, 53f);
            return Mathf.Clamp01(grandes + fines * (0.3f + 0.7f * grandes / 0.85f));
        }

        // Les crêtes d'avant (lisses) : pour que Migrations/AmeliorationMontagnes retrouve la part des montagnes à refaire.
        static float CretesLisses(float x, float z)
        {
            float a = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(x * 0.0045f + 11f, z * 0.0045f + 3f) - 1f);
            float b = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(x * 0.012f + 5f, z * 0.012f + 19f) - 1f);
            return Mathf.Clamp01(0.65f * a * a + 0.35f * b * b);
        }

        // La part des montagnes dans la hauteur d'un point (m) : 0 dans la zone jouable et sur la pente du bord. Elles se
        // dressent vite (235 m en 200 m, depuis le 2026-10-16 : avant, 380 m) : des montagnes raides et rocheuses juste
        // derrière la route du tour, comme sur le plan de Benjamin. Avec la pente du bord, le sommet reste sous les 300 m
        // que le terrain peut tenir.
        static float HauteurMontagnes(float x, float z, System.Func<float, float, float> cretes)
        {
            float loin = HorsZone(x, z) - LargeurBord;
            return loin > 0f ? 235f * Lisse(loin / 200f) * (0.4f + 0.6f * cretes(x, z)) : 0f;
        }

        static float Lisse(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        // ───── Les routes ─────

        // Trace des voies (routes ou pistes) : le long de chacune, le profil du sol est lissé (pentes douces), puis
        // le sol est mis à cette hauteur sur sa largeur et raccordé en douceur sur « raccord » mètres de chaque
        // côté (« force » < 1 : seulement en partie). Retourne la distance de chaque point de la grille à la voie
        // la plus proche (pour peindre les voies et ne rien poser dessus).
        static float[,] TracerVoies(float[,] hauteurs, Vector2[][] traces, float demiLargeur, float raccord, float force)
        {
            int n = ResolutionRelief;
            var distances = new float[n, n];
            var hauteursAxe = new float[n, n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                    distances[j, i] = float.MaxValue;
            foreach (var trace in traces) Accumuler(hauteurs, trace, demiLargeur + raccord, distances, hauteursAxe);

            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float d = distances[j, i];
                    if (d >= demiLargeur + raccord) continue;
                    float poids = force * (1f - Lisse((d - demiLargeur) / raccord));
                    hauteurs[j, i] = Mathf.Lerp(hauteurs[j, i], hauteursAxe[j, i], poids);
                }
            return distances;
        }

        // Pour une voie : son axe (un point tous les 2 m), le profil du sol lissé le long de l'axe, et pour chaque
        // point de la grille à moins de « portee », la distance à l'axe et la hauteur de l'axe en face (la voie la
        // plus proche l'emporte).
        static void Accumuler(float[,] hauteurs, Vector2[] trace, float portee, float[,] distances, float[,] hauteursAxe)
        {
            var axe = new List<Vector2>();
            for (int k = 0; k < trace.Length - 1; k++)
            {
                Vector2 a = PlanVersScene(trace[k]), b = PlanVersScene(trace[k + 1]);
                int morceaux = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 2f));
                for (int s = 0; s < morceaux; s++) axe.Add(Vector2.Lerp(a, b, s / (float)morceaux));
            }
            axe.Add(PlanVersScene(trace[trace.Length - 1]));
            var sol = new float[axe.Count];
            for (int k = 0; k < axe.Count; k++) sol[k] = Echantillon(hauteurs, axe[k]);
            var profil = sol;
            for (int passe = 0; passe < 4; passe++) profil = Lisser(profil, 10);
            // Aux deux bouts, la voie rejoint exactement le sol (souvent le replat d'un lieu), sur une vingtaine de mètres.
            for (int k = 0; k < Mathf.Min(10, profil.Length); k++)
            {
                float t = k / 10f;
                int fin = profil.Length - 1 - k;
                profil[k] = Mathf.Lerp(sol[k], profil[k], t);
                profil[fin] = Mathf.Lerp(sol[fin], profil[fin], t);
            }

            int n = ResolutionRelief;
            float pas = PasRelief, debut = -TailleRelief / 2f;
            for (int k = 0; k < axe.Count - 1; k++)
            {
                Vector2 a = axe[k], b = axe[k + 1], ab = b - a;
                float l2 = Mathf.Max(ab.sqrMagnitude, 1e-6f);
                int i0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - portee - debut) / pas));
                int i1 = Mathf.Min(n - 1, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + portee - debut) / pas));
                int j0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - portee - debut) / pas));
                int j1 = Mathf.Min(n - 1, Mathf.CeilToInt((Mathf.Max(a.y, b.y) + portee - debut) / pas));
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                    {
                        var p = new Vector2(debut + i * pas, debut + j * pas);
                        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
                        float d = (a + ab * t - p).magnitude;
                        if (d >= distances[j, i]) continue;
                        distances[j, i] = d;
                        hauteursAxe[j, i] = Mathf.Lerp(profil[k], profil[k + 1], t);
                    }
            }
        }

        static float[] Lisser(float[] valeurs, int rayon)
        {
            var lisses = new float[valeurs.Length];
            for (int k = 0; k < valeurs.Length; k++)
            {
                int a = Mathf.Max(0, k - rayon), b = Mathf.Min(valeurs.Length - 1, k + rayon);
                float somme = 0f;
                for (int s = a; s <= b; s++) somme += valeurs[s];
                lisses[k] = somme / (b - a + 1);
            }
            return lisses;
        }

        // La hauteur de la grille en un point de la scène (x, z), entre les quatre points voisins.
        static float Echantillon(float[,] hauteurs, Vector2 p)
        {
            int n = ResolutionRelief;
            float fx = Mathf.Clamp((p.x + TailleRelief / 2f) / PasRelief, 0f, n - 1.001f);
            float fz = Mathf.Clamp((p.y + TailleRelief / 2f) / PasRelief, 0f, n - 1.001f);
            int i = (int)fx, j = (int)fz;
            float tx = fx - i, tz = fz - j;
            return Mathf.Lerp(Mathf.Lerp(hauteurs[j, i], hauteurs[j, i + 1], tx), Mathf.Lerp(hauteurs[j + 1, i], hauteurs[j + 1, i + 1], tx), tz);
        }

        // ───── La peinture du sol ─────

        // Les couches : herbe (verte, surtout sous la forêt du nord), herbe sèche (dorée : la prairie du Montana, partout
        // ailleurs), terre (les pistes), asphalte (les routes), roche (les pentes raides), neige (les sommets), sable
        // (le désert du sud).
        // Le dernier nombre : la force du relief de la texture (sa normal map), pour accrocher la lumière rasante.
        static TerrainLayer[] CouchesRelief() => new[]
        {
            CoucheRelief("Herbe", new Color(0.40f, 0.52f, 0.24f), 0.25f, 5f, 2f),
            CoucheRelief("HerbeSeche", new Color(0.6f, 0.5f, 0.28f), 0.25f, 6f, 2.5f),
            CoucheRelief("Terre", new Color(0.47f, 0.38f, 0.27f), 0.3f, 3f, 3f),
            CoucheRelief("Asphalte", new Color(0.21f, 0.21f, 0.22f), 0.12f, 4f, 0.8f),
            CoucheRelief("Roche", new Color(0.52f, 0.46f, 0.39f), 0.35f, 8f, 3.5f),
            CoucheRelief("Neige", new Color(0.92f, 0.93f, 0.96f), 0.08f, 8f, 1.2f),
            // Le sable ocre du désert (la poussière se lève sur cette couche : PoussiereSable la trouve par son nom).
            CoucheRelief("Sable", new Color(0.8f, 0.6f, 0.35f), 0.2f, 6f, 1.5f),
            // Les éboulis clairs des flancs (avant, la couche sable), et la roche ocre-rouge des falaises du désert.
            CoucheRelief("Eboulis", new Color(0.66f, 0.6f, 0.5f), 0.2f, 6f, 1.5f),
            CoucheRelief("RocheRouge", new Color(0.62f, 0.38f, 0.24f), 0.35f, 8f, 3.5f),
        };

        static void Peindre(TerrainData donnees, ReliefCarte relief, TerrainLayer[] couches)
        {
            donnees.terrainLayers = couches;
            int a = ResolutionPeinture;
            donnees.alphamapResolution = a;
            var poids = new float[a, a, couches.Length];
            for (int j = 0; j < a; j++)
                for (int i = 0; i < a; i++)
                {
                    float u = (i + 0.5f) / a, v = (j + 0.5f) / a;
                    float x = -TailleRelief / 2f + u * TailleRelief, z = -TailleRelief / 2f + v * TailleRelief;
                    float hauteur = Echantillon(relief.hauteurs, new Vector2(x, z));
                    float pente = donnees.GetSteepness(u, v);
                    // Les bords des voies sont fondus sur 1,5 m : un bord net ferait des marches.
                    float route = 1f - Lisse((relief.DistanceRoute(x, z) - (DemiLargeurRoute - 0.75f)) / 1.5f);
                    float piste = 1f - Lisse((relief.DistancePiste(x, z) - (DemiLargeurPiste - 0.6f)) / 1.4f);

                    // Le lit et les rives du fleuve : terre et roche.
                    float rive = 1f - Lisse((relief.DistanceFleuve(x, z) - (DemiLargeurFleuve + 1.5f)) / 3f);

                    float reste = 1f;
                    float pA = route * reste; reste -= pA;
                    float pT = piste * reste; reste -= pT;
                    float pG = rive * 0.5f * reste, pC = rive * 0.5f * reste; reste -= pG + pC;
                    poids[j, i, 2] = pT;
                    poids[j, i, 3] = pA;
                    PeindreSolNaturel(poids, j, i, x, z, hauteur, pente, reste, relief.RocheMassifs(x, z));
                    // Terre et roche (pas de sable : la poussière du désert se lève sur le sable).
                    poids[j, i, 4] += pC;
                    poids[j, i, 2] += pG;
                    // Dans le désert, les pistes sont claires (la couche des éboulis) : de la terre brune ne se verrait
                    // pas sur le sable ocre.
                    float pisteClaire = pT * PartDesert(x, z);
                    if (pisteClaire > 0f)
                    {
                        poids[j, i, 2] -= pisteClaire;
                        poids[j, i, 7] += pisteClaire;
                    }
                }
            donnees.SetAlphamaps(0, 0, poids);
        }

        // Le sol hors des voies, sur la part « reste » du point : neige, roche (grise, ou rouge côté désert), éboulis,
        // sable, herbe sèche, herbe verte (les couches 5, 4/8, 7, 6, 1 et 0). « hauteur » : au-dessus du fond de la
        // vallée (m) ; « pente » en degrés ; « rocheMassif » : la roche nue des chaos de granit des massifs (0 à 1).
        static void PeindreSolNaturel(float[,,] poids, int j, int i, float x, float z, float hauteur, float pente, float reste, float rocheMassif = 0f)
        {
            // La neige sur les sommets, sous une limite irrégulière, sauf sur les falaises trop raides pour la garder.
            float limiteNeige = 170f + 40f * (Mathf.PerlinNoise(x * 0.01f + 3f, z * 0.01f + 8f) - 0.5f);
            float neige = Lisse((hauteur - limiteNeige) / 25f) * (1f - Lisse((pente - 40f) / 10f));
            // La roche sur les pentes vraiment raides, en affleurements irréguliers (pas une nappe grise uniforme), et des
            // bancs rocheux sur les flancs des montagnes.
            float affleurements = 0.75f + 0.5f * Mathf.PerlinNoise(x * 0.08f + 17f, z * 0.08f + 4f);
            float bancs = Lisse((hauteur - 60f) / 60f) * Lisse((Mathf.PerlinNoise(x * 0.03f, z * 0.03f + 50f) - 0.45f) * 4f);
            float roche = Mathf.Max(Lisse((pente - 36f * affleurements) / 10f), 0.8f * bancs * Lisse((pente - 12f) / 10f));
            // Des affleurements de granit gris, par plaques, sur les flancs des collines et au pied des montagnes (comme sur
            // le plan de Benjamin) ; pas dans le désert (sa roche est rouge, plus bas).
            float granite = Lisse((Mathf.PerlinNoise(x * 0.045f + 3f, z * 0.045f + 77f) - 0.52f) / 0.15f)
                            * Lisse((pente - 15f) / 8f) * Lisse((hauteur - 6f) / 8f);
            roche = Mathf.Max(roche, 0.85f * granite * (1f - PartDesert(x, z)), 0.9f * rocheMassif);
            // Sur les flancs moyens, des éboulis clairs entre les touffes : un coteau sec et raviné.
            float eboulis = 0.55f * Lisse((pente - 24f) / 12f) * Mathf.PerlinNoise(x * 0.06f + 8f, z * 0.06f + 61f);
            // Le Montana sec : de l'herbe dorée presque partout, le sable rouge du désert, du vert sous la forêt. Côté
            // désert, la roche est rouge, et le sable monte sur les flancs des montagnes (sous la neige).
            float desert = PartDesert(x, z), foret = PartForet(x, z);
            float sable = desert * (0.55f + 0.45f * Mathf.PerlinNoise(x * 0.02f + 5f, z * 0.02f + 9f));
            float seche = Mathf.Clamp01(0.5f + 0.9f * (Mathf.PerlinNoise(x * 0.012f + 70f, z * 0.012f + 40f) - 0.4f) + hauteur / 30f + desert)
                          * (1f - 0.85f * foret);
            if (desert > 0f) roche = Mathf.Max(roche, desert * Lisse((pente - 26f) / 8f));

            float pN = neige * reste; reste -= pN;
            float pR = roche * reste; reste -= pR;
            float pD = sable * reste; reste -= pD;
            float pE = eboulis * (1f - desert) * reste; reste -= pE;
            float pS = seche * reste; reste -= pS;
            poids[j, i, 0] = reste;
            poids[j, i, 1] = pS;
            poids[j, i, 5] = pN;
            poids[j, i, 6] = pD;
            if (poids.GetLength(2) > 8)
            {
                poids[j, i, 4] = pR * (1f - desert);
                poids[j, i, 7] = pE;
                poids[j, i, 8] = pR * desert;
            }
            else
            {
                // Un ancien terrain à 7 couches (les vieilles migrations) : la roche reste grise, les éboulis sur le sable.
                poids[j, i, 4] = pR;
                poids[j, i, 6] += pE;
            }
        }

        // Une couche de sol (Genere/Carte/<nom>.terrainlayer) : une texture au grain irrégulier, qui se répète tous les
        // « taille » mètres, et sa normal map (<nom>Relief.png : de petites bosses, « bosses » = leur force) pour que la
        // lumière rasante accroche le sol. La couche est créée une fois puis gardée telle quelle (sa taille de
        // répétition est la tienne ; une normal map n'y est mise que si elle n'en a pas) ; ses textures générées sont
        // refaites à chaque construction.
        // Les sols dessinés dans Blender (City\Scripts\texture_sol.py, Docs/Exterieur.md « Les sols ») : une couche qui en a un le prend à la place de
        // sa texture faite ici. RocheRouge n'en a pas encore (HerbeSeche, la prairie dorée, depuis le 2026-11-08).
        const string DossierSolsDessines = "Assets/Ranch/Genere/Textures/Exterieur/";
        static readonly string[] SolsDessines = { "Herbe", "HerbeSeche", "Terre", "Asphalte", "Roche", "Neige", "Sable", "Eboulis" };
        const float TailleSolDessine = 6f;   // les images sont dessinées pour 6 m

        static TerrainLayer CoucheRelief(string nom, Color couleur, float variation, float taille, float bosses)
        {
            if (System.Array.IndexOf(SolsDessines, nom) >= 0)
            {
                var couleurs = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DossierSolsDessines}Sol{nom}.png");
                var reliefs = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DossierSolsDessines}Sol{nom}Relief.png");
                if (couleurs && reliefs)
                {
                    string cheminCouche = $"{DossierCarte}/{nom}.terrainlayer";
                    var dessinee = AssetDatabase.LoadAssetAtPath<TerrainLayer>(cheminCouche);
                    bool neuve = !dessinee;
                    if (neuve) dessinee = new TerrainLayer();
                    // La taille de la tuile n'est remise à 6 m qu'au passage au sol dessiné : un réglage fait ensuite sur la couche reste.
                    if (dessinee.diffuseTexture != couleurs) dessinee.tileSize = new Vector2(TailleSolDessine, TailleSolDessine);
                    dessinee.diffuseTexture = couleurs;
                    dessinee.normalMapTexture = reliefs;
                    // Le masque (bleu : la hauteur des sols) : retiré un temps pour gagner ~19 Mo, il revient le 2026-11-08 avec le sol des saisons
                    // (Ranch/Terrain : la neige se pose d'abord entre les cailloux, d'après cette hauteur), en 1024 px (ImportAssetsExterieur) : ~5 Mo.
                    dessinee.maskMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DossierSolsDessines}Sol{nom}Masque.png");
                    dessinee.maskMapRemapMin = Vector4.zero;
                    dessinee.maskMapRemapMax = new Vector4(0f, 1f, 1f, 0f);   // ni métal ni brillance
                    dessinee.normalScale = 1f;
                    // La prairie dorée est marquée pour le sol des saisons (SolSaisons.hlsl, PoidsHerbeSeche : 4e composante à 0,5), les autres non.
                    var remap = dessinee.diffuseRemapMax;
                    dessinee.diffuseRemapMax = new Vector4(remap.x, remap.y, remap.z, nom == "HerbeSeche" ? 0.5f : 1f);
                    if (neuve) AssetDatabase.CreateAsset(dessinee, cheminCouche);
                    else EditorUtility.SetDirty(dessinee);
                    return dessinee;
                }
                Debug.LogWarning($"Ranch : sol dessiné « {nom} » introuvable dans {DossierSolsDessines}, la couche garde sa texture faite ici.");
            }
            const int cote = 256;
            // Le relief du grain : des bosses douces à deux échelles et un grain fin, qui se raccordent d'un bord à l'autre.
            var relief = new float[cote, cote];
            for (int y = 0; y < cote; y++)
                for (int x = 0; x < cote; x++)
                    relief[y, x] = 0.55f * BruitDoux(x, y, cote, 32) + 0.3f * BruitDoux(x, y, cote, 8) + 0.15f * Bruit(x, y);

            var texture = new Texture2D(cote, cote, TextureFormat.RGB24, false);
            var normales = new Texture2D(cote, cote, TextureFormat.RGB24, false);
            for (int y = 0; y < cote; y++)
                for (int x = 0; x < cote; x++)
                {
                    // Les creux un peu plus sombres que les bosses, des taches douces, un grain fin.
                    float grain = Bruit(x, y) - 0.5f;
                    float taches = BruitDoux(x + 57, y + 23, cote, 16) - 0.5f;
                    float b = 1f + variation * (0.5f * grain + 0.9f * taches + 0.6f * (relief[y, x] - 0.5f));
                    texture.SetPixel(x, y, new Color(couleur.r * b, couleur.g * b, couleur.b * b));

                    float dx = relief[y, (x + 1) % cote] - relief[y, (x + cote - 1) % cote];
                    float dy = relief[(y + 1) % cote, x] - relief[(y + cote - 1) % cote, x];
                    var n = new Vector3(-dx * bosses, -dy * bosses, 1f).normalized;
                    normales.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f));
                }
            string cheminTexture = $"{DossierCarte}/{nom}.png", cheminNormales = $"{DossierCarte}/{nom}Relief.png";
            File.WriteAllBytes(cheminTexture, texture.EncodeToPNG());
            File.WriteAllBytes(cheminNormales, normales.EncodeToPNG());
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(normales);
            AssetDatabase.ImportAsset(cheminTexture);
            AssetDatabase.ImportAsset(cheminNormales);
            var importeur = (TextureImporter)AssetImporter.GetAtPath(cheminNormales);
            if (importeur && importeur.textureType != TextureImporterType.NormalMap)
            {
                importeur.textureType = TextureImporterType.NormalMap;
                importeur.SaveAndReimport();
            }
            var normalMap = AssetDatabase.LoadAssetAtPath<Texture2D>(cheminNormales);

            string chemin = $"{DossierCarte}/{nom}.terrainlayer";
            var couche = AssetDatabase.LoadAssetAtPath<TerrainLayer>(chemin);
            if (couche)
            {
                if (!couche.normalMapTexture)
                {
                    couche.normalMapTexture = normalMap;
                    couche.normalScale = 1f;
                    EditorUtility.SetDirty(couche);
                }
                return couche;
            }
            couche = new TerrainLayer
            {
                diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(cheminTexture),
                normalMapTexture = normalMap,
                tileSize = new Vector2(taille, taille),
            };
            AssetDatabase.CreateAsset(couche, chemin);
            return couche;
        }

        // ───── L'herbe ─────
        // Des touffes d'herbe (le système d'herbe du terrain : des milliers de touffes sans peser sur la scène) : de
        // l'herbe sèche dorée dans la prairie, de l'herbe verte sous la forêt, quelques touffes rares dans le désert.
        // Jamais sur une route, une piste ou une pente raide ; une fois la carte construite, DegagerHerbe l'enlève sous
        // tout ce qui est posé au sol (bâtiments, dalles, trottoirs : elle les traverserait). Les jardins la gardent.

        // Des cases d'environ 1 m : l'herbe s'arrête au plus près des objets (avec 2 m, il restait une bande nue autour).
        const int ResolutionHerbe = 2048;
        const float DistanceHerbe = 100f;

        // Les quatre sortes d'herbe en 3D (prefabs Decor/<nom>, créés une fois ; leurs meshes Genere/Carte/<nom>.asset sont
        // refaits à chaque construction), avant de toucher au terrain. Dans l'ordre des couches d'herbe du terrain :
        // 0 les touffes sèches de la prairie, 1 l'herbe verte (forêt), 2 le gazon ras qui couvre le sol entre les touffes,
        // 3 les grandes herbes à épis, en plaques.
        static GameObject[] ModelesHerbe() => new[]
        {
            ModeleTouffe("TouffeSeche", new Color(0.42f, 0.32f, 0.14f), new Color(0.84f, 0.64f, 0.28f), epis: 0.3f, brins: 13, etages: 4, rayon: 0.16f),
            ModeleTouffe("TouffeVerte", new Color(0.18f, 0.28f, 0.09f), new Color(0.42f, 0.58f, 0.22f), epis: 0f, brins: 12, etages: 4, rayon: 0.16f),
            ModeleTouffe("GazonRas", new Color(0.3f, 0.3f, 0.12f), new Color(0.62f, 0.58f, 0.27f), epis: 0.05f, brins: 14, etages: 2, rayon: 0.32f),
            ModeleTouffe("HerbeHaute", new Color(0.46f, 0.36f, 0.16f), new Color(0.86f, 0.7f, 0.36f), epis: 0.65f, brins: 10, etages: 5, rayon: 0.1f),
        };

        static GameObject ModeleTouffe(string nom, Color pied, Color pointe, float epis, int brins, int etages, float rayon)
        {
            var mesh = MeshTouffe(nom, pied, pointe, epis, brins, etages, rayon);
            return PrefabModele(nom, () =>
            {
                var touffe = new GameObject(nom);
                touffe.AddComponent<MeshFilter>().sharedMesh = mesh;
                var rendu = touffe.AddComponent<MeshRenderer>();
                rendu.sharedMaterial = MateriauHerbe();
                rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return touffe.transform;
            }, "Decor");
        }

        // Une touffe en 3D, d'environ 1 m de haut (le terrain la met à l'échelle) : « brins » brins effilés et courbés,
        // plantés en rond, qui penchent vers l'extérieur, tournés au hasard (de face, de profil : elle a du volume sous
        // tous les angles). Les brins du milieu sont plus hauts ; une part d'entre eux porte un épi (un renflement clair
        // près de la pointe). Couleur des sommets : la teinte du brin (du pied à la pointe) et, en alpha, la hauteur (pour
        // le vent du shader Ranch/Herbe). Normales presque verticales : éclairée comme un tapis d'herbe, sans faces noires.
        // « etages » : segments par brin (plus, il se courbe plus joliment) ; « rayon » : la touffe au sol (m, à l'échelle 1).
        static Mesh MeshTouffe(string nom, Color pied, Color pointe, float epis, int brins, int etages, float rayon)
        {
            int Etages = etages;
            float Rayon = rayon;
            var sommets = new List<Vector3>();
            var normales = new List<Vector3>();
            var couleurs = new List<Color>();
            var triangles = new List<int>();
            int graine = 13;
            foreach (char c in nom) graine = graine * 31 + c;
            var hasard = new System.Random(graine);
            float Hasard() => (float)hasard.NextDouble();
            for (int b = 0; b < brins; b++)
            {
                float angle = Hasard() * Mathf.PI * 2f, distance = Mathf.Sqrt(Hasard()) * Rayon;
                var base3 = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
                float lacet = angle + (Hasard() - 0.5f) * 1.2f;
                var penche = new Vector3(Mathf.Cos(lacet), 0f, Mathf.Sin(lacet)) * (0.08f + 0.3f * Hasard()) * (0.5f + distance / Rayon);
                float orientation = Hasard() * Mathf.PI;
                var cote = new Vector3(Mathf.Cos(orientation), 0f, Mathf.Sin(orientation));
                var normale = Vector3.Lerp(Vector3.Cross(cote, Vector3.up), Vector3.up, 0.65f).normalized;
                float hauteur = (0.4f + 0.6f * Hasard()) * (1f - 0.3f * distance / Rayon);
                float largeur = 0.016f + 0.01f * Hasard();
                bool epi = Hasard() < epis;
                float teinte = 0.8f + 0.35f * Hasard();
                var pointeBrin = epi ? Color.Lerp(pointe, new Color(0.95f, 0.88f, 0.66f), 0.3f) : pointe;
                int premier = sommets.Count;
                for (int e = 0; e <= Etages; e++)
                {
                    float t = e / (float)Etages;
                    // Le brin se couche en montant : sa pointe va moins haut qu'un brin droit.
                    var axe = base3 + penche * t * t + Vector3.up * hauteur * (t - 0.15f * t * t * penche.magnitude / 0.38f);
                    float demi = largeur * (1f - 0.9f * t) + (epi ? 0.012f * Mathf.Exp(-Mathf.Pow((t - 0.8f) / 0.12f, 2f)) : 0f);
                    var couleur = Color.Lerp(pied, pointeBrin, Mathf.Pow(t, 0.8f)) * teinte;
                    couleur.a = Mathf.Clamp01(axe.y);
                    sommets.Add(axe - cote * demi);
                    sommets.Add(axe + cote * demi);
                    normales.Add(normale);
                    normales.Add(normale);
                    couleurs.Add(couleur);
                    couleurs.Add(couleur);
                }
                for (int e = 0; e < Etages; e++)
                {
                    int a = premier + e * 2;
                    triangles.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
                }
            }

            string chemin = $"{DossierCarte}/{nom}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
            bool nouveau = !mesh;
            if (nouveau) mesh = new Mesh { name = nom };
            else mesh.Clear();
            mesh.SetVertices(sommets);
            mesh.SetNormals(normales);
            mesh.SetColors(couleurs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            if (nouveau) AssetDatabase.CreateAsset(mesh, chemin);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        // Le matériau de l'herbe (shader Ranch/Herbe), créé une fois ; le terrain le dessine en instances.
        static Material MateriauHerbe()
        {
            string chemin = $"{DossierMateriaux}/Herbe3D.mat";
            var materiau = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (materiau) return materiau;
            var shader = Shader.Find("Ranch/Herbe");
            if (!shader) Debug.LogError("Ranch : shader « Ranch/Herbe » introuvable (Assets/Ranch/Shaders/Herbe.shader).");
            materiau = new Material(shader ? shader : Shader.Find("Universal Render Pipeline/Unlit")) { enableInstancing = true };
            AssetDatabase.CreateAsset(materiau, chemin);
            return materiau;
        }

        // Touffes par case de la carte d'herbe, en plus du semis de départ (une prairie qui couvre le sol).
        const float DensiteHerbe = 1.8f;

        // Les quatre sortes d'herbe (ModelesHerbe) : des meshes en 3D dessinés en instances. Chaque touffe a sa taille entre
        // un minimum et un maximum très écartés ; le bruit de taille (« noiseSpread » bas) fait des zones d'herbe plus haute
        // et d'autres plus rase, comme une vraie prairie.
        static DetailPrototype[] PrototypesHerbe(GameObject[] modeles)
        {
            DetailPrototype Touffe(GameObject modele, float largeurMin, float largeurMax, float hauteurMin, float hauteurMax, float bruit) => new DetailPrototype
            {
                prototype = modele,
                usePrototypeMesh = true,
                useInstancing = true,
                renderMode = DetailRenderMode.VertexLit,
                healthyColor = Color.white,
                dryColor = Color.white,
                minWidth = largeurMin, maxWidth = largeurMax,
                minHeight = hauteurMin, maxHeight = hauteurMax,
                noiseSpread = bruit,
                // Sur une pente, la touffe penche un peu avec le sol (pas tout à fait : l'herbe pousse vers le ciel).
                alignToGround = 0.4f,
            };
            return new[]
            {
                Touffe(modeles[0], 0.5f, 1.6f, 0.2f, 1.3f, 0.06f),
                Touffe(modeles[1], 0.6f, 1.3f, 0.25f, 0.85f, 0.1f),
                Touffe(modeles[2], 0.8f, 1.7f, 0.3f, 0.7f, 0.2f),
                Touffe(modeles[3], 0.7f, 1.2f, 0.9f, 1.7f, 0.05f),
            };
        }

        // Le vent dans l'herbe : de lentes vagues qui la couchent un peu et l'éclaircissent.
        static void ReglerVentHerbe(TerrainData donnees)
        {
            donnees.wavingGrassStrength = 0.45f;
            donnees.wavingGrassSpeed = 0.5f;
            donnees.wavingGrassAmount = 0.45f;
            donnees.wavingGrassTint = new Color(0.95f, 0.9f, 0.75f);
        }

        static void SemerHerbe(TerrainData donnees, ReliefCarte relief, GameObject[] modeles)
        {
            donnees.detailPrototypes = PrototypesHerbe(modeles);
            donnees.SetDetailResolution(ResolutionHerbe, 32);
            // Les valeurs ci-dessous sont des nombres de touffes par case (et non une « couverture » de 0 à 255, le mode
            // par défaut d'un nouveau terrain, où elles ne donneraient presque rien).
            donnees.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            ReglerVentHerbe(donnees);

            int n = ResolutionHerbe;
            var couches = new int[modeles.Length][,];
            for (int l = 0; l < couches.Length; l++) couches[l] = new int[n, n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float u = (i + 0.5f) / n, v = (j + 0.5f) / n;
                    float x = -TailleRelief / 2f + u * TailleRelief, z = -TailleRelief / 2f + v * TailleRelief;
                    // Seulement dans la zone jouable et sur la pente du bord (plus loin, on ne la verrait pas).
                    if (HorsZone(x, z) > LargeurPenteBord) continue;
                    if (relief.DistanceRoute(x, z) < DemiLargeurRoute + 1.5f || relief.DistancePiste(x, z) < DemiLargeurPiste + 0.8f) continue;
                    if (relief.DistanceFleuve(x, z) < DemiLargeurFleuve + 2.5f) continue;
                    var touffes = TouffesNaturelles(x, z, donnees.GetSteepness(u, v), SurfaceCaseHerbe, i, j, relief.RocheMassifs(x, z));
                    for (int l = 0; l < couches.Length; l++) couches[l][j, i] = touffes[l];
                }
            for (int l = 0; l < couches.Length; l++) donnees.SetDetailLayer(0, 0, l, couches[l]);
        }

        // Surface (m²) d'une case de la carte d'herbe.
        const float SurfaceCaseHerbe = (TailleRelief / ResolutionHerbe) * (TailleRelief / ResolutionHerbe);

        // Pente (degrés) au-delà de laquelle l'herbe ne pousse plus ; elle s'éclaircit sur les 10° d'avant.
        const float PenteMaxHerbe = 44f;

        // Surface (m²) pour laquelle TouffesNaturelles compte ses touffes (une case de l'ancienne carte d'herbe, 1024 cases
        // sur 2 km) ; une case plus petite en reçoit d'autant moins.
        const float SurfaceReferenceHerbe = (TailleRelief / 1024f) * (TailleRelief / 1024f);

        // Les touffes de la case (i, j) hors des voies et des bâtiments, pour chacune des quatre sortes d'herbe
        // (ModelesHerbe) : en plaques, plus serrées ici, plus clairsemées là ; dorées dans la prairie, vertes vers la
        // forêt, rares dans le désert et sur les pentes fortes. Le gazon ras couvre le sol partout où il y a de l'herbe ;
        // les grandes herbes poussent en plaques dans la prairie. Le nombre moyen est ramené à la surface de la case, puis
        // arrondi au hasard (toujours le même pour une case) : 0,3 touffe donne une touffe dans 3 cases sur 10. Rien sur la
        // roche nue des massifs (« rocheMassif », 0 à 1).
        static int[] TouffesNaturelles(float x, float z, float pente, float surfaceCase, int i, int j, float rocheMassif = 0f)
        {
            var touffes = new int[4];
            if (pente > PenteMaxHerbe) return touffes;
            float desert = PartDesert(x, z), foret = PartForet(x, z);
            float plaques = Mathf.PerlinNoise(x * 0.05f + 21f, z * 0.05f + 3f);
            float raideur = 1f - 0.6f * Lisse((pente - (PenteMaxHerbe - 10f)) / 10f);
            float densite = (1.5f + 3f * plaques) * (1f - 0.85f * desert) * raideur;
            float hautes = Lisse((Mathf.PerlinNoise(x * 0.03f + 55f, z * 0.03f + 12f) - 0.4f) / 0.25f);
            var moyennes = new[]
            {
                DensiteHerbe * densite * (1f - foret),
                DensiteHerbe * (densite * foret + 0.6f * plaques * (1f - desert)),
                (5f + 6f * Mathf.PerlinNoise(x * 0.11f + 7f, z * 0.11f + 91f)) * (1f - 0.8f * desert) * raideur,
                3f * hautes * (1f - desert) * (1f - foret) * raideur,
            };
            float echelle = surfaceCase / SurfaceReferenceHerbe * (1f - rocheMassif);
            for (int l = 0; l < touffes.Length; l++)
            {
                float m = moyennes[l] * echelle;
                touffes[l] = Mathf.FloorToInt(m) + (Bruit(i * 7 + l * 131, j * 13 + l * 17) < m - Mathf.Floor(m) ? 1 : 0);
            }
            return touffes;
        }

        // Enlève l'herbe là où elle traverserait ce qui est posé au sol, au plus juste (avant, toute la boîte englobante
        // des objets était vidée : une clôture en biais vidait un grand rectangle) :
        // - les dalles, allées, trottoirs (plats, au ras du sol, souvent sans collider) : leur emprise ;
        // - le reste (bâtiments, porches, clôtures, rochers) : les cases où un rayon tiré du ciel touche un objet avant le
        //   sol (au centre et aux quatre coins de la case : pas d'herbe dans les murs).
        // Ce qui est sous « garder » (le paysage, les routes, déjà sans herbe le long de leur tracé) ne compte pas comme
        // dalle ; le joueur et les bêtes (CharacterController) n'enlèvent rien.
        static void DegagerHerbe(Terrain terrain, params Transform[] garder)
        {
            Vector3 origine = terrain.transform.position, taille = terrain.terrainData.size;
            DegagerHerbeDans(terrain, new Rect(origine.x, origine.z, taille.x, taille.z), garder);
        }

        // Pareil, seulement dans « zone » (x, z de la scène).
        static void DegagerHerbeDans(Terrain terrain, Rect zone, params Transform[] garder)
        {
            var donnees = terrain.terrainData;
            int n = donnees.detailWidth, nombre = donnees.detailPrototypes.Length;
            if (n == 0 || nombre == 0) return;
            var couches = new int[nombre][,];
            for (int l = 0; l < nombre; l++) couches[l] = donnees.GetDetailLayer(0, 0, n, n, l);
            Vector3 origine = terrain.transform.position;
            float taille = donnees.size.x, cote = taille / n;
            int Case(float coordonnee) => Mathf.Clamp(Mathf.FloorToInt(coordonnee / taille * n), 0, n - 1);
            int zi0 = Case(zone.xMin - origine.x), zi1 = Case(zone.xMax - origine.x);
            int zj0 = Case(zone.yMin - origine.z), zj1 = Case(zone.yMax - origine.z);
            void Vider(int j, int i)
            {
                for (int l = 0; l < nombre; l++) couches[l][j, i] = 0;
            }

            foreach (var rendu in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                bool garde = false;
                foreach (var g in garder) if (g && rendu.transform.IsChildOf(g)) garde = true;
                if (garde) continue;
                var b = rendu.bounds;
                if (b.size.y > 0.4f || b.size.x * b.size.z > 30000f) continue;
                if (b.min.y > terrain.SampleHeight(b.center) + origine.y + 0.5f) continue;
                int i0 = Mathf.Max(zi0, Case(b.min.x - 0.2f - origine.x)), i1 = Mathf.Min(zi1, Case(b.max.x + 0.2f - origine.x));
                int j0 = Mathf.Max(zj0, Case(b.min.z - 0.2f - origine.z)), j1 = Mathf.Min(zj1, Case(b.max.z + 0.2f - origine.z));
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                        Vider(j, i);
            }

            Physics.SyncTransforms();
            float coin = cote * 0.3f;
            var decalages = new[] { Vector2.zero, new Vector2(-coin, -coin), new Vector2(coin, -coin), new Vector2(-coin, coin), new Vector2(coin, coin) };
            var impacts = new RaycastHit[16];
            for (int j = zj0; j <= zj1; j++)
                for (int i = zi0; i <= zi1; i++)
                {
                    bool herbe = false;
                    for (int l = 0; l < nombre && !herbe; l++) herbe = couches[l][j, i] > 0;
                    if (!herbe) continue;
                    float x = origine.x + (i + 0.5f) * cote, z = origine.z + (j + 0.5f) * cote;
                    // Seul ce qui descend jusqu'au sol compte (un plancher, un mur, un poteau, touchés par le dessus) : pas un
                    // toit ou une avancée de porche en l'air, sous lesquels l'herbe pousse.
                    bool occupee = false;
                    foreach (var d in decalages)
                    {
                        var point = new Vector3(x + d.x, 0f, z + d.y);
                        float sol = terrain.SampleHeight(point) + origine.y;
                        point.y = sol + 40f;
                        int nombreImpacts = Physics.RaycastNonAlloc(point, Vector3.down, impacts, 45f, ~0, QueryTriggerInteraction.Ignore);
                        for (int k = 0; k < nombreImpacts && !occupee; k++)
                        {
                            var c = impacts[k].collider;
                            occupee = !(c is TerrainCollider) && !(c is CharacterController) && c.bounds.min.y < sol + 1.2f;
                        }
                        if (occupee) break;
                    }
                    if (occupee) Vider(j, i);
                }
            for (int l = 0; l < nombre; l++) donnees.SetDetailLayer(0, 0, l, couches[l]);
            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);
        }

        static float Bruit(int x, int y)
        {
            float s = Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f;
            return s - Mathf.Floor(s);
        }

        // Un bruit doux qui se répète tous les « cote » pixels : des valeurs au hasard sur une grille de « cellule »
        // pixels, lissées entre elles.
        static float BruitDoux(int x, int y, int cote, int cellule)
        {
            int n = cote / cellule;
            float fx = (float)x / cellule, fy = (float)y / cellule;
            int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
            float tx = Lisse(fx - x0), ty = Lisse(fy - y0);
            float V(int i, int j) => Bruit(((i % n) + n) % n + 101, ((j % n) + n) % n + 37);
            return Mathf.Lerp(Mathf.Lerp(V(x0, y0), V(x0 + 1, y0), tx), Mathf.Lerp(V(x0, y0 + 1), V(x0 + 1, y0 + 1), tx), ty);
        }

        // La teinte d'été du sol d'herbe (2026-11-08) : (3,5 ; 0,97 ; 0,96) au départ rendait le sol orange vif ; (2,8 ; 1,25 ; 1) donne le doré de
        // l'herbe 3D d'été, un peu plus sombre. Changée seulement si le matériau a encore l'ancienne valeur (un réglage fait à la main reste).
        internal static void MettreAJourTeinteEte(Material materiau)
        {
            if (!materiau || !materiau.HasProperty("_TeinteEte")) return;
            if (Vector4.Distance(materiau.GetVector("_TeinteEte"), new Vector4(3.5f, 0.97f, 0.96f, 0f)) < 0.001f)
            {
                materiau.SetVector("_TeinteEte", new Vector4(2.8f, 1.25f, 1f, 0f));
                EditorUtility.SetDirty(materiau);
            }
        }

        // Le matériau du terrain, créé une fois. Depuis le 2026-11-08 : Ranch/Terrain, le sol des saisons (Docs/Exterieur.md « Sol des saisons » :
        // l'herbe du sol suit l'herbe 3D, la neige se pose en hiver), au lieu du shader de terrain d'URP ; ses réglages (teintes, neige) se font sur
        // ce matériau, ils sont gardés (seuls le shader, les mots-clés et les textures de neige manquantes sont posés ici).
        static Material MateriauRelief()
        {
            const string chemin = DossierMateriaux + "/Relief.mat";
            var shader = Shader.Find("Ranch/Terrain") ?? Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (!shader) return null;
            var materiau = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (!materiau)
            {
                materiau = new Material(shader);
                AssetDatabase.CreateAsset(materiau, chemin);
            }
            if (materiau.shader != shader) materiau.shader = shader;
            // Les normal maps et les masques des couches ne sont lus qu'avec ces mots-clés (pas de mélange par la hauteur : 9 couches).
            materiau.EnableKeyword("_NORMALMAP");
            materiau.EnableKeyword("_MASKMAP");
            MettreAJourTeinteEte(materiau);
            if (materiau.HasProperty("_NeigeSol") && !materiau.GetTexture("_NeigeSol"))
                materiau.SetTexture("_NeigeSol", AssetDatabase.LoadAssetAtPath<Texture2D>($"{DossierSolsDessines}SolNeige.png"));
            if (materiau.HasProperty("_NeigeSolRelief") && !materiau.GetTexture("_NeigeSolRelief"))
                materiau.SetTexture("_NeigeSolRelief", AssetDatabase.LoadAssetAtPath<Texture2D>($"{DossierSolsDessines}SolNeigeRelief.png"));
            EditorUtility.SetDirty(materiau);
            return materiau;
        }
    }
}
