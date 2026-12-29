using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // LE PARC DE VENTE DES BÊTES (2026-12-07, Benjamin : « rien ne va, ce n'est pas un prototype, fais-moi ça proprement », puis
    // « pourquoi tu n'utilises pas le pack de routes ? »). Construit avec les modèles de la ville et le PACK DE ROUTES, dans le pré au sud de
    // Beckwood (posé par la migration ParcVenteBetes) :
    //  - l'ENTRÉE est une vraie route du pack : elle part du carrefour en T de la route du tour (qui devient un carrefour à quatre
    //    branches) et descend jusqu'à la cour ; elle est posée par le générateur des routes (RoutesDesLieuxKit : ses deux bouts sont les
    //    repères « RouteEntreeDebut » et « RouteEntreeFin » de la cour), avec ses trottoirs, ses bordures, son marquage ;
    //  - la COUR : le goudron du pack (texture de la chaussée, sans ses bords), cernée des bordures en béton du pack ; une rangée de places
    //    pour les clients le long de la pelouse, l'allée, et devant chaque enclos une AIRE DE CHARGEMENT hachurée en jaune qui touche sa
    //    barrière (on y recule le van) ; la peinture est celle des lignes du pack ;
    //  - au fond, d'ouest en est : la BOUCHERIE (le bâtiment de MILLER'S BUTCHER de la ville : sa pièce, son comptoir, son auvent ; le
    //    boucher derrière son comptoir), son enclos, une pelouse, l'enclos de l'abattoir, le BUREAU de l'abattoir (un commerce de la ville :
    //    l'abattoir derrière son comptoir) et le HANGAR de l'abattoir (prefab HangarAbattoir) ; un perron en dalles du pack devant chaque
    //    façade, une fondation en béton du pack sous chaque bâtiment (le pré n'est pas plat) ;
    //  - une clôture de ranch tout autour (ouverte à l'entrée), la place du camion des Hill devant le hangar. (Pas de réverbères : « on peut
    //    s'en passer ».)
    // Repère du plan : origine au bord sud du trottoir de la route du tour, x = XParcVente ; x vers l'est, z vers le nord (négatif : le pré).
    public static partial class ConstructeurScene
    {
        const string NomParcVente = "Parc de vente des bêtes";   // (son objet dans la carte)

        const float XParcVente = 166f;
        const float DemiCourParc = 49f;
        const float ZPelouseParc = -6f, ZPlacesParc = -11.5f, ZCourParc = -25f, ZFacadesParc = -27f;
        // la route de l'entrée : 8 m de chaussée comme toutes les routes de la carte, et les trottoirs du pack (1,5 m)
        const float DemiChausseeEntreeParc = 4f, DemiEntreeParc = 5.5f, LargeurPlaceParc = 2.7f;
        const float XBoucherieParc = -41.75f, XEnclosBoucherParc = -31f, XEnclosAbattoirParc = 17f, XBureauAbattoirParc = 26f, XHangarParc = 38.5f;
        const float LargeurHangarParc = 18f, ProfondeurHangarParc = 14f, HauteurHangarParc = 7f;
        const float LargeurEnclosParc = 8f, ProfondeurEnclosParc = 6f, LongueurAireParc = 12f;
        const float DemiClotureParc = 53f, ZClotureFondParc = -45f, ZClotureAvantParc = -1.5f;
        const float HauteurAsphalteParc = 0.05f, HauteurTraitParc = 0.075f, HauteurBordureParc = 0.17f, LargeurBordureParc = 0.25f;
        const float PasDalleParc = 0.5f;
        const string NomHangarAbattoir = "HangarAbattoir", NomCourParc = "Cour", NomPlaceCamionHill = "PlaceCamionAbattoir";
        const string NomDebutRouteParc = "RouteEntreeDebut", NomFinRouteParc = "RouteEntreeFin";

        // Dans les textures du pack (1536 × 960 : 8 m de route sur 5 m de chaussée) : la bande de goudron sans les bords sombres de la
        // chaussée, et la bande de la ligne du milieu (blanche dans Solid_White, jaune dans Solid_Yellow).
        const float GoudronV0 = 0.07f, GoudronV1 = 0.93f, LigneV0 = 0.492f, LigneV1 = 0.509f;
        const float TuileGoudronX = 8f, TuileGoudronZ = 4f;

        static readonly (string enseigne, int travees, int etages, StyleFacade style, string auvent, string drapeau)
            BoucherieParc = ("MILLER'S BUTCHER", 3, 2, StyleFacade.BriqueRouge, "Bordeaux", null),
            BureauAbattoirParc = ("OFFICE", 2, 1, StyleFacade.BoisGris, null, null);

        // ───── Les emprises (dans le plan) ─────

        static Rect RectPlan(float x0, float x1, float z0, float z1) => Rect.MinMaxRect(Mathf.Min(x0, x1), Mathf.Min(z0, z1), Mathf.Max(x0, x1), Mathf.Max(z0, z1));

        static Rect EmpriseCommerceParc(float x, int travees) => RectPlan(x - travees * Travee / 2f, x + travees * Travee / 2f, ZFacadesParc, ZFacadesParc - ProfondeurCommerce);
        static Rect EmpriseHangarParc => RectPlan(XHangarParc - LargeurHangarParc / 2f, XHangarParc + LargeurHangarParc / 2f, ZFacadesParc, ZFacadesParc - ProfondeurHangarParc);
        static Rect EmpriseEnclosParc(float x) => RectPlan(x - LargeurEnclosParc / 2f, x + LargeurEnclosParc / 2f, ZCourParc, ZCourParc - ProfondeurEnclosParc);
        static Rect AireChargementParc(float x) => RectPlan(x - LargeurEnclosParc / 2f, x + LargeurEnclosParc / 2f, ZCourParc, ZCourParc + LongueurAireParc);

        // Tout ce que le parc occupe (pour dégager la place : herbe, arbres, objets). (La route de l'entrée : le générateur des routes.)
        static List<(string quoi, Rect r)> EmprisesParc()
        {
            var boucherie = EmpriseCommerceParc(XBoucherieParc, BoucherieParc.travees);
            var bureau = EmpriseCommerceParc(XBureauAbattoirParc, BureauAbattoirParc.travees);
            return new List<(string, Rect)>
            {
                ("la cour", RectPlan(-DemiCourParc - 0.5f, DemiCourParc + 0.5f, ZPelouseParc + 0.5f, ZCourParc - 0.5f)),
                ("la boucherie", Elargir(RectPlan(boucherie.xMin, boucherie.xMax, ZCourParc, boucherie.yMin), 0.5f)),
                ("l'abattoir", Elargir(RectPlan(bureau.xMin, EmpriseHangarParc.xMax, ZCourParc, Mathf.Min(bureau.yMin, EmpriseHangarParc.yMin)), 1.5f)),
                ("l'enclos du boucher", Elargir(EmpriseEnclosParc(XEnclosBoucherParc), 0.5f)),
                ("l'enclos de l'abattoir", Elargir(EmpriseEnclosParc(XEnclosAbattoirParc), 0.5f)),
            };
        }

        static Rect Elargir(Rect r, float m) => new Rect(r.xMin - m, r.yMin - m, r.width + 2f * m, r.height + 2f * m);

        // La route de l'entrée du parc pour le générateur des routes (ReseauKit) : ses deux bouts dans la scène et sa demi-chaussée,
        // si le parc est dans la scène ouverte.
        static IEnumerable<(Vector2 debut, Vector2 fin, float ha)> RoutesDesLieuxKit()
        {
            var parc = GameObject.Find(NomParcVente);
            var debut = parc ? parc.transform.Find($"{NomCourParc}/{NomDebutRouteParc}") : null;
            var fin = parc ? parc.transform.Find($"{NomCourParc}/{NomFinRouteParc}") : null;
            if (debut && fin)
                yield return (new Vector2(debut.position.x, debut.position.z), new Vector2(fin.position.x, fin.position.z), DemiChausseeEntreeParc);
        }

        // ───── La construction ─────

        // Le parc entier sous « racine » (posée sur l'origine du plan). « debutRoute » : le carrefour d'où part la route de l'entrée (dans
        // la scène). Rend les deux places des commerçants (dans les commerces).
        static (Transform boucher, Transform abattoir) ConstruireParcVente(Transform racine, Vector3 origine, float xEntree, Vector2 debutRoute)
        {
            var cour = new GameObject(NomCourParc).transform;
            cour.SetParent(racine, false);
            cour.position = racine.position;

            // 1. la route de l'entrée : ses deux bouts (le générateur des routes la pose)
            var debut = new GameObject(NomDebutRouteParc).transform;
            debut.SetParent(cour, false);
            debut.position = new Vector3(debutRoute.x, TerrainJeu.Sol(new Vector3(debutRoute.x, 0f, debutRoute.y), 0f), debutRoute.y);
            var fin = new GameObject(NomFinRouteParc).transform;
            fin.SetParent(cour, false);
            fin.position = PointPlanParc(origine, new Vector2(xEntree, ZPelouseParc));

            // 2. le goudron de la cour, ses bordures (pas là où arrive la route, ni devant les perrons et les barrières des enclos)
            var bornes = RectPlan(-DemiCourParc, DemiCourParc, ZPelouseParc, ZCourParc);
            var masque = MasqueParc(bornes, new List<Rect> { bornes });
            DalleMasqueParc(cour, "Goudron", origine, bornes, masque, MateriauKit("M_Road_Plain") ?? MatAsphalte);

            var porches = new List<Rect>
            {
                RectPlan(EmpriseCommerceParc(XBoucherieParc, BoucherieParc.travees).xMin - 0.5f, EmpriseCommerceParc(XBoucherieParc, BoucherieParc.travees).xMax + 0.5f, ZCourParc, ZFacadesParc),
                RectPlan(EmpriseCommerceParc(XBureauAbattoirParc, BureauAbattoirParc.travees).xMin - 0.5f, EmpriseHangarParc.xMax + 0.5f, ZCourParc, ZFacadesParc),
            };
            var sansBordure = new List<Rect> { RectPlan(xEntree - DemiEntreeParc, xEntree + DemiEntreeParc, ZPelouseParc + 0.3f, ZPelouseParc - 0.3f) };
            foreach (var p in porches) sansBordure.Add(RectPlan(p.xMin + 0.01f, p.xMax - 0.01f, ZCourParc + 0.3f, ZCourParc - 0.3f));
            foreach (float x in new[] { XEnclosBoucherParc, XEnclosAbattoirParc })
                sansBordure.Add(RectPlan(x - LargeurEnclosParc / 2f, x + LargeurEnclosParc / 2f, ZCourParc + 0.3f, ZCourParc - 0.3f));
            var beton = MateriauKit("M_Road_Concrete") ?? MatBeton;
            BorduresParc(cour, "Bordures", origine, bornes, masque, sansBordure, beton);

            // 3. les marquages, à la peinture du pack : les places des clients (en blanc), les aires de chargement (en jaune, hachurées)
            var traitsBlancs = new AssembleurParc();
            foreach (float sens in new[] { -1f, 1f })
                for (float x = xEntree + sens * (DemiEntreeParc + 1f); Mathf.Abs(x) <= DemiCourParc - 2f; x += sens * LargeurPlaceParc)
                    traitsBlancs.Trait(origine, cour, new Vector2(x, ZPelouseParc - 0.3f), new Vector2(x, ZPlacesParc), 0.12f);
            traitsBlancs.Creer(cour, "Places", MateriauKit("M_Road_Solid_White") ?? MateriauExistant("LigneParking", new Color(0.92f, 0.92f, 0.9f)));
            var traitsJaunes = new AssembleurParc();
            foreach (float x in new[] { XEnclosBoucherParc, XEnclosAbattoirParc })
            {
                var cadre = Elargir(AireChargementParc(x), -0.15f);
                traitsJaunes.Trait(origine, cour, new Vector2(cadre.xMin, cadre.yMin), new Vector2(cadre.xMin, cadre.yMax), 0.15f);
                traitsJaunes.Trait(origine, cour, new Vector2(cadre.xMax, cadre.yMin), new Vector2(cadre.xMax, cadre.yMax), 0.15f);
                traitsJaunes.Trait(origine, cour, new Vector2(cadre.xMin, cadre.yMax), new Vector2(cadre.xMax, cadre.yMax), 0.15f);
                // les hachures à 45°, coupées au cadre
                for (float d = -cadre.width; d < cadre.height + cadre.width; d += 1.6f)
                {
                    var a = new Vector2(cadre.xMin, cadre.yMin + d);
                    var b = a + new Vector2(1f, 1f) * (cadre.width + cadre.height);
                    if (CouperAuRectParc(cadre, ref a, ref b)) traitsJaunes.Trait(origine, cour, a, b, 0.12f);
                }
            }
            traitsJaunes.Creer(cour, "AiresDeChargement", MateriauKit("M_Road_Solid_Yellow") ?? MateriauExistant("LigneJaune", new Color(0.95f, 0.75f, 0.1f)));

            // 4. les bâtiments, sur leur fondation, avec leur perron
            var batiments = new GameObject("Batiments").transform;
            batiments.SetParent(racine, false);
            batiments.position = racine.position;
            var fondations = new AssembleurParc();
            var boucherie = PoserBatimentParc(batiments, origine, BoucherieParc, XBoucherieParc, fondations);
            var bureau = PoserBatimentParc(batiments, origine, BureauAbattoirParc, XBureauAbattoirParc, fondations);
            var hangar = InstancierPrefab(NomHangarAbattoir, ConstruireModeleHangarAbattoir, Vector3.zero, Quaternion.identity, DossierCommerces);
            hangar.name = "Hangar de l'abattoir";
            hangar.SetParent(batiments, true);
            float solHangar = PoserSurFondationParc(batiments, origine, hangar, EmpriseHangarParc, fondations);
            fondations.Creer(batiments, "Fondations", beton, true);
            // les perrons à la hauteur des planchers (un seul devant le bureau et le hangar)
            var perrons = new AssembleurParc(2.13f, 1.2f);
            PerronParc(batiments, origine, porches[0], boucherie.position.y + 0.1f, perrons);
            PerronParc(batiments, origine, porches[1], Mathf.Max(bureau.position.y + 0.1f, solHangar), perrons);
            perrons.Creer(batiments, "Perrons", MateriauKit("M_Road_Slab") ?? MatBeton, true);

            // 5. la clôture, la place du camion des Hill
            var mobilier = new GameObject("Mobilier").transform;
            mobilier.SetParent(racine, false);
            mobilier.position = racine.position;
            ClotureParc(mobilier, origine, xEntree, MateriauExistant("BoisSombre", new Color(0.3f, 0.22f, 0.16f)));
            var camion = new GameObject(NomPlaceCamionHill).transform;
            camion.SetParent(mobilier, false);
            camion.SetPositionAndRotation(PointPlanParc(origine, new Vector2(XHangarParc, ZCourParc + 6f)), Quaternion.LookRotation(Vector3.left));

            return (PlaceCommercantParc(boucherie), PlaceCommercantParc(bureau));
        }

        // La hauteur du sol sous les pièces du parc. « solFixeParc » : tout se construit à plat, à cette hauteur (AbattoirCarte construit dans le sens du plan,
        // puis tourne l'ensemble : le sol lu là où il construit ne serait pas le bon).
        static float? solFixeParc;
        static float SolParc(Vector3 p, float defaut) => solFixeParc ?? TerrainJeu.Sol(p, defaut);

        static Vector3 PointPlanParc(Vector3 origine, Vector2 p)
        {
            var w = origine + new Vector3(p.x, 0f, p.y);
            w.y = SolParc(w, 0f);
            return w;
        }

        static Transform PlaceCommercantParc(Transform commerce) =>
            commerce.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "PlaceCommercant");

        // Un commerce de la ville (façade vers le nord, sur la ligne des façades), sur sa fondation.
        static Transform PoserBatimentParc(Transform parent, Vector3 origine, (string enseigne, int travees, int etages, StyleFacade style, string auvent, string drapeau) c,
                                           float x, AssembleurParc fondations)
        {
            PoserCommerce(parent, c, Vector3.zero, Quaternion.identity, CouleursEnseignes[1]);
            var batiment = parent.GetChild(parent.childCount - 1);
            PoserSurFondationParc(parent, origine, batiment, EmpriseCommerceParc(x, c.travees), fondations);
            return batiment;
        }

        // Pose le bâtiment (origine au sol, au milieu de son emprise) au plus haut du sol de son emprise et de son perron, et coule une
        // fondation de béton dessous jusqu'au plus bas : rien ne flotte, rien ne s'enfonce. Rend la hauteur de son sol (plancher).
        static float PoserSurFondationParc(Transform parent, Vector3 origine, Transform batiment, Rect emprise, AssembleurParc fondations)
        {
            var avecPerron = RectPlan(emprise.xMin, emprise.xMax, emprise.yMin, ZCourParc);
            HautEtBasParc(origine, avecPerron, out float bas, out float haut);
            var centre = origine + new Vector3(emprise.center.x, 0f, emprise.center.y);
            batiment.SetPositionAndRotation(new Vector3(centre.x, haut + 0.07f, centre.z), Quaternion.identity);
            float dessus = haut + 0.09f, dessous = bas - 0.4f;
            fondations.Boite(parent, new Vector3(centre.x, (dessus + dessous) / 2f, centre.z), Quaternion.identity,
                             new Vector3(emprise.width + 0.24f, dessus - dessous, emprise.height + 0.24f));
            return haut + 0.17f;
        }

        static void HautEtBasParc(Vector3 origine, Rect r, out float bas, out float haut)
        {
            bas = float.MaxValue;
            haut = float.MinValue;
            for (float x = r.xMin; x <= r.xMax + 0.01f; x += Mathf.Max(0.5f, r.width / 12f))
                for (float z = r.yMin; z <= r.yMax + 0.01f; z += Mathf.Max(0.5f, r.height / 12f))
                {
                    float h = SolParc(origine + new Vector3(x, 0f, z), 0f);
                    bas = Mathf.Min(bas, h);
                    haut = Mathf.Max(haut, h);
                }
        }

        // Le perron : un bloc plat (dalles du pack), du goudron à la façade, à la hauteur du plancher.
        static void PerronParc(Transform parent, Vector3 origine, Rect r, float dessus, AssembleurParc perrons)
        {
            HautEtBasParc(origine, r, out float bas, out _);
            float dessous = bas - 0.3f;
            var c = origine + new Vector3(r.center.x, 0f, r.center.y);
            perrons.Boite(parent, new Vector3(c.x, (dessus + dessous) / 2f, c.z), Quaternion.identity, new Vector3(r.width, dessus - dessous, r.height));
        }

        // ───── La dalle et ses bordures ─────

        static bool[,] MasqueParc(Rect bornes, List<Rect> zones)
        {
            int nx = Mathf.RoundToInt(bornes.width / PasDalleParc), nz = Mathf.RoundToInt(bornes.height / PasDalleParc);
            var m = new bool[nx, nz];
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    var c = new Vector2(bornes.xMin + (i + 0.5f) * PasDalleParc, bornes.yMin + (j + 0.5f) * PasDalleParc);
                    m[i, j] = zones.Any(z => z.Contains(c));
                }
            return m;
        }

        // Le goudron : une dalle qui suit le sol (cases de 50 cm, 5 cm au-dessus du relief), seulement sur les cases du masque, sans
        // collider (on roule sur le terrain, comme sur les routes de la ville). Texture : la chaussée du pack, sans ses bords, en tuiles
        // de 8 × 4 m calées sur la scène (une rangée sur deux en miroir : pas de raccord visible).
        static void DalleMasqueParc(Transform parent, string nom, Vector3 origine, Rect bornes, bool[,] masque, Material materiau)
        {
            int nx = masque.GetLength(0), nz = masque.GetLength(1);
            var o = new GameObject(nom);
            o.transform.SetParent(parent, false);
            // les hauteurs et les normales du sol aux coins des cases
            var hauteurs = new float[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j <= nz; j++)
                    hauteurs[i, j] = SolParc(origine + new Vector3(bornes.xMin + i * PasDalleParc, 0f, bornes.yMin + j * PasDalleParc), 0f) + HauteurAsphalteParc;
            Vector3 Normale(int i, int j)
            {
                float gx = hauteurs[Mathf.Min(i + 1, nx), j] - hauteurs[Mathf.Max(i - 1, 0), j];
                float gz = hauteurs[i, Mathf.Min(j + 1, nz)] - hauteurs[i, Mathf.Max(j - 1, 0)];
                return new Vector3(-gx, 4f * PasDalleParc, -gz).normalized;
            }
            var sommets = new List<Vector3>();
            var normales = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    if (!masque[i, j]) continue;
                    // la tuile de la case (calée sur la scène)
                    float cx = origine.x + bornes.xMin + (i + 0.5f) * PasDalleParc, cz = origine.z + bornes.yMin + (j + 0.5f) * PasDalleParc;
                    int tx = Mathf.FloorToInt(cx / TuileGoudronX), tz = Mathf.FloorToInt(cz / TuileGoudronZ);
                    int k = sommets.Count;
                    foreach (var (di, dj) in new[] { (0, 0), (1, 0), (0, 1), (1, 1) })
                    {
                        float wx = origine.x + bornes.xMin + (i + di) * PasDalleParc, wz = origine.z + bornes.yMin + (j + dj) * PasDalleParc;
                        var p = new Vector3(wx, hauteurs[i + di, j + dj], wz);
                        sommets.Add(o.transform.InverseTransformPoint(p));
                        normales.Add(o.transform.InverseTransformDirection(Normale(i + di, j + dj)));
                        float u = Mathf.Clamp01((wx - tx * TuileGoudronX) / TuileGoudronX);
                        float l = Mathf.Clamp01((wz - tz * TuileGoudronZ) / TuileGoudronZ);
                        float v = (tz & 1) == 0 ? Mathf.Lerp(GoudronV0, GoudronV1, l) : Mathf.Lerp(GoudronV1, GoudronV0, l);
                        uvs.Add(new Vector2(u, v));
                    }
                    triangles.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
                }
            var mesh = new Mesh { name = nom, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(sommets);
            mesh.SetNormals(normales);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            o.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rendu = o.AddComponent<MeshRenderer>();
            rendu.sharedMaterial = materiau;
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Les bordures de béton tout autour du masque (sauf là où « sansBordure » les coupe : l'arrivée de la route, les perrons, les
        // barrières des enclos), juste à l'extérieur du goudron, 17 cm au-dessus du sol.
        static void BorduresParc(Transform parent, string nom, Vector3 origine, Rect bornes, bool[,] masque, List<Rect> sansBordure, Material materiau)
        {
            int nx = masque.GetLength(0), nz = masque.GetLength(1);
            bool Dedans(int i, int j) => i >= 0 && j >= 0 && i < nx && j < nz && masque[i, j];
            var bords = new List<(Vector2 a, Vector2 b, Vector2 dehors)>();
            // bords parallèles à X (entre les rangées j-1 et j), fusionnés le long d'une ligne
            for (int j = 0; j <= nz; j++)
                foreach (int sens in new[] { 1, -1 })
                {
                    int debut = -1;
                    for (int i = 0; i <= nx; i++)
                    {
                        bool bord = i < nx && (sens > 0 ? Dedans(i, j - 1) && !Dedans(i, j) : Dedans(i, j) && !Dedans(i, j - 1));
                        if (bord && debut < 0) debut = i;
                        if (!bord && debut >= 0)
                        {
                            float z = bornes.yMin + j * PasDalleParc;
                            bords.Add((new Vector2(bornes.xMin + debut * PasDalleParc, z), new Vector2(bornes.xMin + i * PasDalleParc, z), new Vector2(0f, sens)));
                            debut = -1;
                        }
                    }
                }
            for (int i = 0; i <= nx; i++)
                foreach (int sens in new[] { 1, -1 })
                {
                    int debut = -1;
                    for (int j = 0; j <= nz; j++)
                    {
                        bool bord = j < nz && (sens > 0 ? Dedans(i - 1, j) && !Dedans(i, j) : Dedans(i, j) && !Dedans(i - 1, j));
                        if (bord && debut < 0) debut = j;
                        if (!bord && debut >= 0)
                        {
                            float x = bornes.xMin + i * PasDalleParc;
                            bords.Add((new Vector2(x, bornes.yMin + debut * PasDalleParc), new Vector2(x, bornes.yMin + j * PasDalleParc), new Vector2(sens, 0f)));
                            debut = -1;
                        }
                    }
                }

            var assembleur = new AssembleurParc(1f, 1f);
            foreach (var (a, b, dehors) in bords)
            {
                // découpé là où il ne faut pas de bordure
                var morceaux = new List<(Vector2, Vector2)> { (a, b) };
                foreach (var coupe in sansBordure)
                {
                    var suite = new List<(Vector2, Vector2)>();
                    foreach (var (m0, m1) in morceaux) suite.AddRange(RetirerDuSegmentParc(m0, m1, coupe));
                    morceaux = suite;
                }
                foreach (var (m0, m1) in morceaux)
                    if ((m1 - m0).sqrMagnitude > 0.01f)
                        assembleur.Bordure(origine, parent, m0 + dehors * (LargeurBordureParc / 2f), m1 + dehors * (LargeurBordureParc / 2f), LargeurBordureParc, HauteurBordureParc);
            }
            assembleur.Creer(parent, nom, materiau);
        }

        // Le segment (axé sur X ou Z) moins le rectangle : 0, 1 ou 2 morceaux.
        static IEnumerable<(Vector2, Vector2)> RetirerDuSegmentParc(Vector2 a, Vector2 b, Rect coupe)
        {
            bool selonX = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.y - a.y);
            float fixe = selonX ? a.y : a.x;
            float bas = selonX ? coupe.yMin : coupe.xMin, haut = selonX ? coupe.yMax : coupe.xMax;
            if (fixe < bas || fixe > haut) { yield return (a, b); yield break; }
            float s0 = selonX ? Mathf.Min(a.x, b.x) : Mathf.Min(a.y, b.y), s1 = selonX ? Mathf.Max(a.x, b.x) : Mathf.Max(a.y, b.y);
            float c0 = selonX ? coupe.xMin : coupe.yMin, c1 = selonX ? coupe.xMax : coupe.yMax;
            Vector2 P(float s) => selonX ? new Vector2(s, fixe) : new Vector2(fixe, s);
            if (c0 > s0) yield return (P(s0), P(Mathf.Min(c0, s1)));
            if (c1 < s1) yield return (P(Mathf.Max(c1, s0)), P(s1));
        }

        // Coupe le segment a-b au rectangle (Liang-Barsky). Faux s'il n'y entre pas.
        static bool CouperAuRectParc(Rect r, ref Vector2 a, ref Vector2 b)
        {
            float t0 = 0f, t1 = 1f;
            Vector2 d = b - a;
            float[] p = { -d.x, d.x, -d.y, d.y };
            float[] q = { a.x - r.xMin, r.xMax - a.x, a.y - r.yMin, r.yMax - a.y };
            for (int k = 0; k < 4; k++)
            {
                if (Mathf.Approximately(p[k], 0f)) { if (q[k] < 0f) return false; continue; }
                float t = q[k] / p[k];
                if (p[k] < 0f) t0 = Mathf.Max(t0, t);
                else t1 = Mathf.Min(t1, t);
                if (t0 > t1) return false;
            }
            var a0 = a;
            a = a0 + d * t0;
            b = a0 + d * t1;
            return (b - a).sqrMagnitude > 0.04f;
        }

        // La clôture de ranch : des poteaux tous les 2,5 m qui suivent le sol, trois lisses ; tout autour, ouverte à l'entrée. « tour » : ce qu'elle
        // entoure, dans le plan (l'abattoir de la carte a sa taille à lui : AbattoirCarte).
        static void ClotureParc(Transform parent, Vector3 origine, float xEntree, Material bois) =>
            ClotureParc(parent, origine, xEntree, bois, RectPlan(-DemiClotureParc, DemiClotureParc, ZClotureAvantParc, ZClotureFondParc));

        static void ClotureParc(Transform parent, Vector3 origine, float xEntree, Material bois, Rect tour)
        {
            var assembleur = new AssembleurParc();
            float g = xEntree - DemiEntreeParc - 1.5f, d = xEntree + DemiEntreeParc + 1.5f;
            var lignes = new List<(Vector2, Vector2)>
            {
                (new Vector2(tour.xMin, tour.yMax), new Vector2(g, tour.yMax)),
                (new Vector2(d, tour.yMax), new Vector2(tour.xMax, tour.yMax)),
                (new Vector2(tour.xMax, tour.yMax), new Vector2(tour.xMax, tour.yMin)),
                (new Vector2(tour.xMax, tour.yMin), new Vector2(tour.xMin, tour.yMin)),
                (new Vector2(tour.xMin, tour.yMin), new Vector2(tour.xMin, tour.yMax)),
            };
            foreach (var (a, b) in lignes)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(a, b) / 2.5f));
                Vector3 precedent = default;
                for (int i = 0; i <= n; i++)
                {
                    var p = PointPlanParc(origine, Vector2.Lerp(a, b, i / (float)n));
                    assembleur.Boite(parent, p + Vector3.up * 0.5f, Quaternion.identity, new Vector3(0.16f, 1.6f, 0.16f));
                    if (i > 0)
                        foreach (float h in new[] { 0.45f, 0.8f, 1.15f })
                        {
                            Vector3 u = precedent + Vector3.up * h, v = p + Vector3.up * h;
                            assembleur.Boite(parent, (u + v) / 2f, Quaternion.LookRotation(v - u), new Vector3(0.07f, 0.14f, Vector3.Distance(u, v) + 0.1f));
                        }
                    precedent = p;
                }
            }
            assembleur.Creer(parent, "Cloture", bois, true);
        }

        // ───── Le hangar de l'abattoir (prefab, créé une fois, jamais écrasé) ─────

        // Un hangar de tôle grise nervurée sous un toit à faible pente, sur un soubassement de béton ; deux portes roulantes (bornes
        // jaunes), une porte de service sous un auvent, l'enseigne « SLAUGHTERHOUSE », des ventilations sur le faîte, un groupe froid sur
        // le côté est. Façade vers +Z, origine au sol au milieu.
        static Transform ConstruireModeleHangarAbattoir()
        {
            var racine = new GameObject(NomHangarAbattoir).transform;
            var tole = MatGrisMetal;
            var beton = MateriauExistant("BetonClair", new Color(0.85f, 0.85f, 0.83f));
            var toit = MateriauExistant("ToitGrangeSombre", new Color(0.25f, 0.22f, 0.2f));
            var jaune = MateriauExistant("JauneBus", new Color(0.95f, 0.72f, 0.1f));
            float l = LargeurHangarParc, p = ProfondeurHangarParc, h = HauteurHangarParc, avant = p / 2f;
            Boite(racine, "Murs", 0f, h / 2f, 0f, l, h, p, tole, true);
            Boite(racine, "Soubassement", 0f, 0.5f, 0f, l + 0.1f, 1f, p + 0.1f, beton);
            for (float x = -l / 2f + 0.6f; x < l / 2f - 0.3f; x += 0.9f)
                Boite(racine, "Nervure", x, (h + 1f) / 2f, avant + 0.03f, 0.07f, h - 1f, 0.06f, tole);
            foreach (float cote in new[] { -1f, 1f })
                for (float z = -p / 2f + 0.6f; z < p / 2f - 0.3f; z += 0.9f)
                    Boite(racine, "Nervure", cote * (l / 2f + 0.03f), (h + 1f) / 2f, z, 0.06f, h - 1f, 0.07f, tole);
            ToitDeuxPans(racine, 0f, h, 0f, l, p, 12f, toit, tole);
            Boite(racine, "Gouttiere", 0f, h - 0.05f, avant + 0.32f, l + 0.6f, 0.14f, 0.16f, MatNoir);

            foreach (float x in new[] { -4.5f, 2.5f })
            {
                Boite(racine, "PorteRoulante", x, 2.3f, avant + 0.07f, 4f, 4.6f, 0.06f, MatBlanc);
                for (int k = 0; k < 9; k++)
                    Boite(racine, "Lame", x, 0.3f + k * 0.5f, avant + 0.105f, 3.9f, 0.04f, 0.02f, MatSombre);
                Boite(racine, "Linteau", x, 4.75f, avant + 0.1f, 4.4f, 0.3f, 0.12f, MatNoir);
                foreach (float c in new[] { -1f, 1f })
                {
                    Boite(racine, "Montant", x + c * 2.1f, 2.3f, avant + 0.1f, 0.2f, 4.6f, 0.12f, MatNoir);
                    Bloc(PrimitiveType.Cylinder, "Borne", racine, new Vector3(x + c * 2.5f, 0.55f, avant + 0.45f), new Vector3(0.22f, 0.55f, 0.22f), jaune);
                }
            }
            Boite(racine, "Porte", 7.2f, 1.1f, avant + 0.07f, 1f, 2.2f, 0.06f, MatSombre);
            Boite(racine, "Auvent", 7.2f, 2.55f, avant + 0.5f, 1.8f, 0.1f, 1f, MatNoir);
            Boite(racine, "Lampe", 7.2f, 2.85f, avant + 0.08f, 0.35f, 0.2f, 0.12f, MateriauExistant("GlobeLampe", new Color(1f, 0.96f, 0.85f)));
            PanneauEcrit(racine, "Enseigne", new Vector3(-1f, h - 1.15f, avant + 0.13f), new Vector2(11f, 1.3f), "SLAUGHTERHOUSE", MatRouge, Color.white, 0.95f);

            float faite = h + p / 2f * Mathf.Tan(12f * Mathf.Deg2Rad);
            foreach (float x in new[] { -5.5f, 0f, 5.5f })
            {
                Bloc(PrimitiveType.Cylinder, "Ventilation", racine, new Vector3(x, faite + 0.35f, 0f), new Vector3(0.7f, 0.45f, 0.7f), tole, false);
                Bloc(PrimitiveType.Cylinder, "Chapeau", racine, new Vector3(x, faite + 0.85f, 0f), new Vector3(0.95f, 0.05f, 0.95f), MatNoir, false);
            }
            Boite(racine, "GroupeFroid", l / 2f + 0.8f, 0.9f, -2.5f, 1.3f, 1.8f, 3.2f, MatBlanc, true);
            foreach (float z in new[] { -3.5f, -1.5f })
                Bloc(PrimitiveType.Cylinder, "Ventilateur", racine, new Vector3(l / 2f + 1.46f, 0.95f, z), new Vector3(1.1f, 0.02f, 1.1f), MatNoir, false)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Boite(racine, "Tuyaux", l / 2f + 0.15f, 2.2f, -2.5f, 0.3f, 0.15f, 2.4f, MatGrisMetal);
            return racine;
        }

        // ───── Les arbres et l'herbe ─────

        // Les arbres du terrain dans ces rectangles : retirés. Rend combien.
        static int RetirerArbresParc(Terrain terrain, IEnumerable<Rect> zones)
        {
            var donnees = terrain.terrainData;
            Vector3 o = terrain.transform.position, taille = donnees.size;
            var garde = new List<TreeInstance>();
            int retires = 0;
            foreach (var arbre in donnees.treeInstances)
            {
                var p = new Vector2(o.x + arbre.position.x * taille.x, o.z + arbre.position.z * taille.z);
                if (zones.Any(z => z.Contains(p))) retires++;
                else garde.Add(arbre);
            }
            if (retires > 0) donnees.SetTreeInstances(garde.ToArray(), true);
            return retires;
        }

        // L'herbe du terrain dans ces rectangles : retirée. Rend combien de cases avaient de l'herbe.
        static int RetirerHerbeParc(Terrain terrain, IEnumerable<Rect> zones)
        {
            var donnees = terrain.terrainData;
            int n = donnees.detailWidth, couches = donnees.detailPrototypes.Length, cases = 0;
            if (n == 0 || couches == 0) return 0;
            Vector3 o = terrain.transform.position;
            float cote = donnees.size.x / n;
            foreach (var z in zones)
            {
                int i0 = Mathf.Clamp(Mathf.FloorToInt((z.xMin - o.x) / cote), 0, n - 1), i1 = Mathf.Clamp(Mathf.CeilToInt((z.xMax - o.x) / cote), 0, n - 1);
                int j0 = Mathf.Clamp(Mathf.FloorToInt((z.yMin - o.z) / cote), 0, n - 1), j1 = Mathf.Clamp(Mathf.CeilToInt((z.yMax - o.z) / cote), 0, n - 1);
                int l = i1 - i0 + 1, h = j1 - j0 + 1;
                var vide = new bool[h, l];
                for (int c = 0; c < couches; c++)
                {
                    var couche = donnees.GetDetailLayer(i0, j0, l, h, c);
                    bool change = false;
                    for (int j = 0; j < h; j++)
                        for (int i = 0; i < l; i++)
                            if (couche[j, i] > 0) { couche[j, i] = 0; change = true; vide[j, i] = true; }
                    if (change) donnees.SetDetailLayer(i0, j0, c, couche);
                }
                foreach (bool v in vide) if (v) cases++;
            }
            return cases;
        }

        // L'herbe du terrain revient (copiée de la copie de sécurité d'avant le premier parc) dans ces rectangles du monde ; avec
        // « seulement » : seulement dans les cases dont le milieu (x, z du monde) le vérifie, les autres gardent leur herbe d'aujourd'hui.
        static int RendreHerbeParc(Terrain terrain, IEnumerable<Rect> zones, out string source, System.Func<Vector2, bool> seulement = null)
        {
            source = null;
            var donnees = terrain.terrainData;
            string nomFichier = Path.GetFileName(AssetDatabase.GetAssetPath(donnees));
            var dossier = Directory.Exists("Sauvegardes")
                ? Directory.GetDirectories("Sauvegardes", "Avant-parc-vente-betes_*").OrderBy(d => d).FirstOrDefault(d => File.Exists(Path.Combine(d, nomFichier)))
                : null;
            if (dossier == null) return -1;
            const string Temporaire = "Assets/Ranch/Genere/_HerbeAvantParc.asset";
            File.Copy(Path.Combine(dossier, nomFichier), Temporaire, true);
            int cases = 0;
            try
            {
                AssetDatabase.ImportAsset(Temporaire, ImportAssetOptions.ForceSynchronousImport);
                var avant = AssetDatabase.LoadAssetAtPath<TerrainData>(Temporaire);
                if (!avant || avant.detailWidth != donnees.detailWidth || avant.detailPrototypes.Length != donnees.detailPrototypes.Length) return -1;
                int n = donnees.detailWidth, couches = donnees.detailPrototypes.Length;
                Vector3 o = terrain.transform.position;
                float cote = donnees.size.x / n;
                foreach (var z in zones)
                {
                    int i0 = Mathf.Clamp(Mathf.FloorToInt((z.xMin - o.x) / cote), 0, n - 1), i1 = Mathf.Clamp(Mathf.CeilToInt((z.xMax - o.x) / cote), 0, n - 1);
                    int j0 = Mathf.Clamp(Mathf.FloorToInt((z.yMin - o.z) / cote), 0, n - 1), j1 = Mathf.Clamp(Mathf.CeilToInt((z.yMax - o.z) / cote), 0, n - 1);
                    int l = i1 - i0 + 1, h = j1 - j0 + 1;
                    if (seulement == null)
                    {
                        for (int c = 0; c < couches; c++)
                            donnees.SetDetailLayer(i0, j0, c, avant.GetDetailLayer(i0, j0, l, h, c));
                        cases += l * h;
                        continue;
                    }
                    var choisies = new bool[h, l];   // [z, x] comme les couches de détail
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < l; x++)
                            if (choisies[y, x] = seulement(new Vector2(o.x + (i0 + x + 0.5f) * cote, o.z + (j0 + y + 0.5f) * cote))) cases++;
                    for (int c = 0; c < couches; c++)
                    {
                        var ancienne = avant.GetDetailLayer(i0, j0, l, h, c);
                        var actuelle = donnees.GetDetailLayer(i0, j0, l, h, c);
                        for (int y = 0; y < h; y++)
                            for (int x = 0; x < l; x++)
                                if (choisies[y, x]) actuelle[y, x] = ancienne[y, x];
                        donnees.SetDetailLayer(i0, j0, c, actuelle);
                    }
                }
                source = dossier;
            }
            finally
            {
                AssetDatabase.DeleteAsset(Temporaire);
            }
            return cases;
        }

        // ───── Un mesh fait de morceaux (bordures, traits, clôture, fondations, perrons) : un seul objet par matériau ─────

        class AssembleurParc
        {
            readonly List<Vector3> sommets = new List<Vector3>();
            readonly List<Vector3> normales = new List<Vector3>();
            readonly List<Vector2> uvs = new List<Vector2>();
            readonly List<int> triangles = new List<int>();
            readonly float tuileU, tuileV;   // la texture se répète tous les « tuile » mètres (projection selon la face)
            Transform repere;

            public AssembleurParc(float tuileU = 2f, float tuileV = 2f) { this.tuileU = tuileU; this.tuileV = tuileV; }

            void Repere(Transform parent) { if (!repere) repere = parent; }

            Vector2 Projection(Vector3 p, Vector3 n)
            {
                float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
                if (ay >= ax && ay >= az) return new Vector2(p.x / tuileU, p.z / tuileV);
                if (ax >= az) return new Vector2(p.z / tuileU, p.y / tuileV);
                return new Vector2(p.x / tuileU, p.y / tuileV);
            }

            // a b c d dans le sens des aiguilles d'une montre vus de dehors (le sens de Unity) ; sans uv : projetées selon la face.
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2[] uv = null)
            {
                var n = Vector3.Cross(b - a, c - a).normalized;
                int k = sommets.Count;
                var coins = new[] { a, b, c, d };
                for (int i = 0; i < 4; i++)
                {
                    sommets.Add(repere.InverseTransformPoint(coins[i]));
                    normales.Add(repere.InverseTransformDirection(n));
                    uvs.Add(uv != null ? uv[i] : Projection(coins[i], n));
                }
                triangles.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }

            // Une boîte (dans le monde).
            public void Boite(Transform parent, Vector3 centre, Quaternion rotation, Vector3 taille)
            {
                Repere(parent);
                Vector3 X = rotation * Vector3.right * taille.x / 2f, Y = rotation * Vector3.up * taille.y / 2f, Z = rotation * Vector3.forward * taille.z / 2f;
                Vector3 P(float x, float y, float z) => centre + X * x + Y * y + Z * z;
                Face(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1));     // dessus
                Face(P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1)); // dessous
                Face(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1)); // -Z
                Face(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1));     // +Z
                Face(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1)); // -X
                Face(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1));     // +X
            }

            // Un trait peint (dans le plan, au sol) : un morceau par mètre, 2,5 cm au-dessus du goudron, avec la peinture de la ligne du
            // milieu des textures du pack (le long du trait : 8 m de texture).
            public void Trait(Vector3 origine, Transform parent, Vector2 a, Vector2 b, float largeur)
            {
                Repere(parent);
                Vector3 pa = origine + new Vector3(a.x, 0f, a.y), pb = origine + new Vector3(b.x, 0f, b.y);
                Vector3 cote = Vector3.Cross(Vector3.up, (pb - pa).normalized) * (largeur / 2f);
                float longueur = Vector3.Distance(pa, pb);
                int n = Mathf.Max(1, Mathf.CeilToInt(longueur));
                for (int i = 0; i < n; i++)
                {
                    float s0 = longueur * i / n, s1 = longueur * (i + 1) / n;
                    Vector3 p0 = Vector3.Lerp(pa, pb, i / (float)n), p1 = Vector3.Lerp(pa, pb, (i + 1) / (float)n);
                    p0.y = SolParc(p0, 0f) + HauteurTraitParc;
                    p1.y = SolParc(p1, 0f) + HauteurTraitParc;
                    float u0 = (s0 % TuileGoudronX) / TuileGoudronX, u1 = Mathf.Min(1f, u0 + (s1 - s0) / TuileGoudronX);
                    Face(p0 + cote, p1 + cote, p1 - cote, p0 - cote,
                         new[] { new Vector2(u0, LigneV1), new Vector2(u1, LigneV1), new Vector2(u1, LigneV0), new Vector2(u0, LigneV0) });
                    // (vu d'en haut, le sens dépend de la direction du trait : le dessus doit regarder vers le haut)
                    int k = sommets.Count - 4;
                    if (normales[k].y < 0f)
                    {
                        for (int s = 0; s < 4; s++) normales[k + s] = -normales[k + s];
                        int t = triangles.Count - 6;
                        (triangles[t + 1], triangles[t + 2]) = (triangles[t + 2], triangles[t + 1]);
                        (triangles[t + 4], triangles[t + 5]) = (triangles[t + 5], triangles[t + 4]);
                    }
                }
            }

            // Une bordure de béton le long d'un segment du plan : un morceau par mètre qui suit le sol, « hauteur » au-dessus du relief.
            public void Bordure(Vector3 origine, Transform parent, Vector2 a, Vector2 b, float largeur, float hauteur)
            {
                Repere(parent);
                Vector3 pa = origine + new Vector3(a.x, 0f, a.y), pb = origine + new Vector3(b.x, 0f, b.y);
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(pa, pb)));
                for (int i = 0; i < n; i++)
                {
                    Vector3 p0 = Vector3.Lerp(pa, pb, i / (float)n), p1 = Vector3.Lerp(pa, pb, (i + 1) / (float)n);
                    float h0 = SolParc(p0, 0f), h1 = SolParc(p1, 0f);
                    var milieu = (p0 + p1) / 2f;
                    float haut = (h0 + h1) / 2f + hauteur, bas = Mathf.Min(h0, h1) - 0.15f;
                    milieu.y = (haut + bas) / 2f;
                    var dir = p1 - p0;
                    var rotation = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z));
                    Boite(parent, milieu, rotation, new Vector3(largeur, haut - bas, dir.magnitude + 0.02f));
                }
            }

            public GameObject Creer(Transform parent, string nom, Material materiau, bool collider = false)
            {
                var o = new GameObject(nom);
                o.transform.SetParent(parent, false);
                if (sommets.Count == 0) return o;
                // les sommets ont été calculés dans le repère de « repere » : le nouvel objet le prend tel quel
                o.transform.SetPositionAndRotation(repere.position, repere.rotation);
                o.transform.localScale = Vector3.one;
                var mesh = new Mesh { name = nom, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(sommets);
                mesh.SetNormals(normales);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                o.AddComponent<MeshFilter>().sharedMesh = mesh;
                var rendu = o.AddComponent<MeshRenderer>();
                rendu.sharedMaterial = materiau;
                if (collider) o.AddComponent<MeshCollider>().sharedMesh = mesh;
                return o;
            }
        }
    }
}
