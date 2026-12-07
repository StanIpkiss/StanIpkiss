using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les routes de la carte principale faites avec le pack RoadKit (Assets/Ranch/Modeles/RoadKit_Pack : chaussée de 5 m,
    // trottoirs de 1,5 m, tuiles de 8 m) au lieu des bandes d'asphalte de ConstructeurRoutes.
    //
    // Le tracé reste celui de RoutesCarte (plus les rues de Beckwood). Il est lu comme un réseau de routes et de nœuds :
    // - les bouts de routes qui frôlent une autre route (à moins de 6 m) la rejoignent ; les croisements et les bouts qui
    //   se touchent deviennent des nœuds ;
    // - un nœud à 3 branches (deux presque en ligne) devient un T, un nœud à 4 branches un carrefour : une tuile du pack
    //   (Road_T, Road_Cross) dont la chaussée est élargie à la largeur des routes qui y arrivent, sans toucher aux bordures,
    //   aux trottoirs ni aux angles arrondis (ConstructeurRoutesKitRuban : AplatirKit) ;
    // - deux routes qui se suivent (bout à bout, virage, route qui passe devant une branche) ne font qu'une ;
    // - chaque route est un seul ruban de mesh, le profil du Road_Straight déformé le long de son tracé.
    // Pas de collider (comme l'ancien asphalte : les véhicules ne butent pas contre les trottoirs, qui font 21 cm). Les
    // prefabs (Prefabs/Ville/RouteDroite, RouteT, RouteCarrefour) enrobent les modèles du pack avec leurs matériaux
    // (Modeles/RoadKit_Pack/Materiaux, créés une fois, jamais écrasés) ; ils servent de modèle et de matériaux aux meshes.
    public static partial class ConstructeurScene
    {
        const string DossierKitRoutes = "Assets/Ranch/Modeles/RoadKit_Pack";
        const float RaccordLargeurKit = 30f;
        const float LongueurTuileKit = 8f, RayonVirageKit = 14f, PorteeRattrapageKit = 6f, RayonNoeudKit = 3f;
        // La chaussée est à 0,15 m dans le modèle ; elle doit être à 6 cm au-dessus du sol (comme l'ancien asphalte).
        const float SurfaceModeleKit = 0.15f, SurfaceSurSolKit = 0.06f;
        // Dans le modèle : la chaussée fait 2,5 m de demi-largeur ; au-delà, la bordure (jusqu'à 2,77), les dalles (jusqu'à 3,97)
        // et le biseau (4). Les bras des jonctions partent à 8 m du centre.
        const float DemiChausseeModeleKit = 2.5f, BrasModeleKit = 8f;

        class VoieKit
        {
            public List<Vector2> points;
            public int numero;
            public float ha = DemiChausseeModeleKit;    // demi-largeur de la chaussée (m), loin des nœuds
            public float q = 1f;                        // largeur des dalles du trottoir, en fois celle du modèle (1,2 m)
            public NoeudKit debut, fin;
            public BrasKit brasDebut, brasFin;
            public float longueur;
            public List<(float t, float v)> controlesHa, controlesQ;   // largeur le long de la route (t : distance sur « points »)
        }

        class BrasKit
        {
            public VoieKit voie;
            public Vector2 direction;       // du nœud vers l'intérieur de la route
            public Vector2? axe;            // direction du bras de la tuile de jonction (la route s'y raccorde)
            public float retrait;           // distance du nœud où la route commence
            public float haNoeud, qNoeud;   // demi-largeur de chaussée et largeur des dalles à l'endroit où la route touche le nœud
            public string fleche;           // flèche peinte sur la route qui arrive à la jonction : "L", "R", "LR" (virages possibles) ou null
            public float deviation;         // sans jonction : de combien (degrés) la route se coude, au nœud, par rapport à sa voisine
        }

        class NoeudKit
        {
            public Vector2 position;
            public readonly List<BrasKit> bras = new List<BrasKit>();
            public string genre;            // null, "T" ou "Croix"
            public float lacet;
            public float haX, haZ;          // demi-largeur de chaussée des routes qui suivent l'axe z et l'axe x de la tuile
            public float qX = 1f, qZ = 1f;  // largeur des dalles de leurs trottoirs
            public float hauteur;           // la hauteur du sol au nœud : toutes les routes et la jonction qui s'y rejoignent s'y calent
        }

        // Un tracé échantillonné avec ses distances cumulées.
        class CheminKit
        {
            public readonly List<Vector2> points = new List<Vector2>();
            readonly List<float> cumul = new List<float>();
            public float Total => cumul.Count > 0 ? cumul[cumul.Count - 1] : 0f;

            public void Ajouter(Vector2 p)
            {
                if (points.Count == 0) { points.Add(p); cumul.Add(0f); return; }
                float d = Vector2.Distance(points[points.Count - 1], p);
                if (d < 1e-4f) return;
                points.Add(p);
                cumul.Add(cumul[cumul.Count - 1] + d);
            }

            public Vector2 Au(float s)
            {
                if (points.Count == 0) return Vector2.zero;
                s = Mathf.Clamp(s, 0f, Total);
                int i = cumul.BinarySearch(s);
                if (i >= 0) return points[i];
                i = ~i;
                if (i <= 0) return points[0];
                if (i >= points.Count) return points[points.Count - 1];
                return Vector2.Lerp(points[i - 1], points[i], (s - cumul[i - 1]) / (cumul[i] - cumul[i - 1]));
            }

            public int Nombre => points.Count;
            public float Abscisse(int i) => cumul[i];

            // La valeur interpolée à l'abscisse s d'un tableau de valeurs (une par point du chemin).
            public float Interpole(float[] valeurs, float s)
            {
                s = Mathf.Clamp(s, 0f, Total);
                int i = cumul.BinarySearch(s);
                if (i >= 0) return valeurs[i];
                i = ~i;
                if (i <= 0) return valeurs[0];
                if (i >= points.Count) return valeurs[points.Count - 1];
                return Mathf.Lerp(valeurs[i - 1], valeurs[i], (s - cumul[i - 1]) / (cumul[i] - cumul[i - 1]));
            }

            public Vector2 Tangente(float s)
            {
                var d = Au(s + 0.75f) - Au(s - 0.75f);
                return d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.right;
            }

            public CheminKit Reechantillonne(float pas)
            {
                var neuf = new CheminKit();
                for (float s = 0f; s < Total; s += pas) neuf.Ajouter(Au(s));
                neuf.Ajouter(Au(Total));
                return neuf;
            }
        }

        // Ce que la pose a besoin de savoir, rempli une fois.
        class ContexteKit
        {
            public Terrain terrain;
            public Transform groupe;
            public GameObject droite, te, croix;
            public float coteT = 1f;
            public int rubans, jonctions, rattrapees;
            public BaseKit baseRuban, baseT, baseCroix;     // les profils des modèles, découpés
            public Material[] materiauxRuban, materiauxT, materiauxCroix;
            public readonly List<SurfaceKit> surfaces = new List<SurfaceKit>();   // l'emprise de chaque morceau, pour aplanir le terrain dessous
        }

        static bool KitRoutesDisponible() =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{DossierKitRoutes}/Models/Road_Straight.fbx") != null;

        // ───── Prefabs et matériaux ─────

        static GameObject PrefabTuileKit(string nom, string modele) =>
            PrefabModele(nom, () => ConstruireTuileKit(nom, modele), DossierVille);

        static Transform ConstruireTuileKit(string nom, string modele)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{DossierKitRoutes}/Models/{modele}.fbx");
            if (!fbx) throw new System.Exception($"{DossierKitRoutes}/Models/{modele}.fbx est introuvable.");
            var racine = new GameObject(nom).transform;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(fbx, racine);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            foreach (var rendu in instance.GetComponentsInChildren<MeshRenderer>())
            {
                // Chaque emplacement du modèle garde son nom (M_Road_Concrete…) : on lui donne son matériau texturé.
                var anciens = rendu.sharedMaterials;
                var nouveaux = new Material[anciens.Length];
                for (int i = 0; i < anciens.Length; i++)
                    nouveaux[i] = MateriauKit(anciens[i] ? anciens[i].name : null) ?? anciens[i];
                rendu.sharedMaterials = nouveaux;
            }
            return racine;
        }

        // Le matériau du pack « nom » (M_Road_Concrete…) : sa texture est T_<nom>.png (road_palette.png pour la palette).
        // Créé une fois, puis laissé tel quel.
        static Material MateriauKit(string nom)
        {
            if (string.IsNullOrEmpty(nom)) return null;
            nom = nom.Replace(" (Instance)", "");
            CreerDossier(DossierKitRoutes, "Materiaux");
            string chemin = $"{DossierKitRoutes}/Materiaux/{nom}.mat";
            var existant = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (existant) return existant;

            string fichier = nom == "M_Road_Palette" ? "road_palette" : "T_" + nom;
            string cheminTexture = null;
            foreach (var guid in AssetDatabase.FindAssets(fichier + " t:Texture2D", new[] { DossierKitRoutes + "/Textures" }))
            {
                string candidat = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(candidat) == fichier) { cheminTexture = candidat; break; }
            }
            if (cheminTexture == null)
            {
                Debug.LogWarning($"Ranch : texture « {fichier} » introuvable dans {DossierKitRoutes}/Textures (matériau {nom} laissé tel quel).");
                return null;
            }
            // Le pack demande : surface en Clamp, le reste en Repeat ; filtrage anisotrope pour les routes vues de loin.
            if (AssetImporter.GetAtPath(cheminTexture) is TextureImporter importateur)
            {
                var clamp = cheminTexture.Contains("/Surface/") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                if (importateur.wrapMode != clamp || importateur.anisoLevel < 4 || !importateur.mipmapEnabled)
                {
                    importateur.wrapMode = clamp;
                    importateur.anisoLevel = 8;
                    importateur.mipmapEnabled = true;
                    importateur.SaveAndReimport();
                }
            }
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            var materiau = new Material(shader);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(cheminTexture);
            if (materiau.HasProperty("_BaseMap")) materiau.SetTexture("_BaseMap", texture);
            materiau.mainTexture = texture;
            materiau.color = Color.white;
            if (materiau.HasProperty("_Smoothness")) materiau.SetFloat("_Smoothness", 0.1f);
            if (materiau.HasProperty("_Metallic")) materiau.SetFloat("_Metallic", 0f);
            AssetDatabase.CreateAsset(materiau, chemin);
            return materiau;
        }

        // L'emprise d'un prefab de tuile dans son repère (l'origine du prefab est à l'origine du monde).
        static Bounds BoiteTuileKit(GameObject prefab)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Bounds boite = default;
            bool premier = true;
            foreach (var rendu in instance.GetComponentsInChildren<Renderer>())
            {
                if (premier) boite = rendu.bounds;
                else boite.Encapsulate(rendu.bounds);
                premier = false;
            }
            Object.DestroyImmediate(instance);
            return boite;
        }

        // La largeur de la route « r » de RoutesCarte (le morceau dont le milieu est « milieu », en plan), loin des nœuds :
        // demi-largeur de chaussée (m) et largeur des dalles du trottoir (en fois celle du modèle). Une rue garde la même
        // largeur de part et d'autre de ses carrefours (sinon un côté évasé, l'autre non) : les prolongements de Main Street
        // (R1 et R12) et de 2nd Street (R9 et R10) ont la largeur de ces rues, ceux des avenues (R14 et R16 au sud) aussi. Les rues Oak, Elm et Pine, les avenues au nord de la ville, la route des Hill font 8 m de
        // chaussée entre deux trottoirs de 1,5 m (11 m en tout : les clôtures des jardins sont au bord du trottoir) ; les
        // autres routes (le tour de la carte, la route de Stanley, les routes du désert) gardent la largeur du pack.
        static (float ha, float q) LargeurRouteKit(int r, Vector2[] trace, Vector2 milieuPlan)
        {
            if (EstRueResidentielle(trace)) return (4f, 1f);
            switch (r)
            {
                case 1: case 12: return (ChausseeBeckwoodKit(DemiMainStreet, TrottoirMain), 1f);
                case 9: case 10: return (ChausseeBeckwoodKit(DemiSecondStreet, TrottoirEtroit), 1f);
                case 14: case 16: return (ChausseeBeckwoodKit(DemiAvenue, TrottoirEtroit), 1f);
                default: return (4f, 1f);                 // toutes les autres routes : 8 m de chaussée (même gabarit partout)
            }
        }

        // La largeur des dalles qui donne, avec la bordure (0,27 m) et le biseau (0,03 m), un trottoir de « trottoir » m.
        static float DallesPourTrottoirKit(float trottoir) => Mathf.Max(1f, (trottoir - 0.3f) / 1.2f);

        // Les trottoirs sont ceux du pack (1,5 m) partout : un trottoir plus large étirait les dalles et les angles (joints en
        // éventail, largeur différente d'un côté à l'autre d'un coin). Pour que les façades de Beckwood restent au bord du
        // trottoir, c'est la chaussée qui prend la différence : demi-largeur de chaussée d'une rue de Beckwood.
        static float ChausseeBeckwoodKit(float demiChaussee, float trottoir) => demiChaussee + Mathf.Max(0f, trottoir - 1.5f);

        // Les rues de Beckwood (axe de début, axe de fin dans la scène, demi-largeur de chaussée, largeur des dalles) : la
        // chaussée et le trottoir de ConstructeurBeckwood (les façades sont posées au bord de ces trottoirs).
        static List<(Vector2 debut, Vector2 fin, float ha, float q)> RuesBeckwoodKit()
        {
            var rues = new List<(Vector2, Vector2, float, float)>
            {
                (new Vector2(XOuestVille - 8f, ZMainStreet), new Vector2(XEstVille + 10f, ZMainStreet), ChausseeBeckwoodKit(DemiMainStreet, TrottoirMain), 1f),
                (new Vector2(XOuestVille, ZSecondStreet), new Vector2(XEstVille, ZSecondStreet), ChausseeBeckwoodKit(DemiSecondStreet, TrottoirEtroit), 1f),
            };
            foreach (float x in new[] { XPremiereAvenue, XDeuxiemeAvenue })
                rues.Add((new Vector2(x, ZNordVille), new Vector2(x, ZSudVille), ChausseeBeckwoodKit(DemiAvenue, TrottoirEtroit), 1f));
            return rues;
        }

        // ───── La pose ─────

        static Transform PoserRoutesKit(Terrain terrain)
        {
            var k = new ContexteKit
            {
                terrain = terrain,
                droite = PrefabTuileKit("RouteDroite", "Road_Straight"),
                te = PrefabTuileKit("RouteT", "Road_T"),
                croix = PrefabTuileKit("RouteCarrefour", "Road_Cross"),
            };
            // De quel côté part le bras du T : lu sur le modèle.
            var boiteT = BoiteTuileKit(k.te);
            k.coteT = Mathf.Sign(boiteT.center.z);
            if (boiteT.size.x < boiteT.size.z) Debug.LogWarning("Ranch : le Road_T n'est pas orienté comme prévu (axe principal selon X) : vérifie ses jonctions.");

            k.baseRuban = ConstruireBaseKit(DonneesDuModeleKit(k.droite, out int sousDroite), sousDroite, PlansRubanKit);
            k.baseT = ConstruireBaseKit(DonneesDuModeleKit(k.te, out int sousT), sousT, PlansJonctionKit);
            k.baseCroix = ConstruireBaseKit(DonneesDuModeleKit(k.croix, out int sousCroix), sousCroix, PlansJonctionKit);
            Debug.Log($"Ranch : modèles du pack lus : droite {k.baseRuban.p.Count} sommets / {k.baseRuban.tris.Count} triangles ({k.baseRuban.sousMaillages} sous-maillages), " +
                      $"T {k.baseT.p.Count} / {k.baseT.tris.Count}, carrefour {k.baseCroix.p.Count} / {k.baseCroix.tris.Count} ; triangles à cheval sur deux zones " +
                      $"(0 attendu) : droite {TrianglesACheval(k.baseRuban, false)}, T {TrianglesACheval(k.baseT, false) + TrianglesACheval(k.baseT, true)}, carrefour {TrianglesACheval(k.baseCroix, false) + TrianglesACheval(k.baseCroix, true)}.");
            k.materiauxRuban = k.droite.GetComponentInChildren<MeshRenderer>().sharedMaterials;
            k.materiauxT = k.te.GetComponentInChildren<MeshRenderer>().sharedMaterials;
            k.materiauxCroix = k.croix.GetComponentInChildren<MeshRenderer>().sharedMaterials;
            k.groupe = new GameObject("Routes").transform;
            var voies = ReseauKit(k, out var noeuds);
            foreach (var noeud in noeuds) ClasserNoeudKit(k, noeud);
            FusionnerVoiesKit(voies, noeuds);
            foreach (var noeud in noeuds) noeud.hauteur = HauteurNoeudKit(p => SolKit(k, p), noeud.position);
            foreach (var noeud in noeuds) PoserJonctionKit(k, noeud);
            foreach (var voie in voies) PoserVoieKit(k, voie);
            AplanirTerrainKit(terrain, k.surfaces);
            EffacerHerbeKit(terrain, k.surfaces);
            EnregistrerSurfacesKit(k.surfaces);   // pour que l'herbe resemée plus tard évite exactement les routes (HerbeCarte, 2026-11-08)
            RepeindreSolKit(terrain, k.surfaces);
            int arbres = RetirerPaysageKit(k.surfaces);
            // Les meshes sont écrits sur le disque tout de suite (sinon ils ne le sont qu'à la fermeture d'Unity) : on peut ainsi les
            // relire et les rendre hors d'Unity pour vérifier ce qui a vraiment été produit.
            AssetDatabase.SaveAssets();
            Debug.Log($"Ranch : routes du pack RoadKit posées : {k.rubans} rubans de route, {k.jonctions} jonctions (T et carrefours), " +
                      $"{k.rattrapees} bout(s) de route prolongé(s) jusqu'à la route voisine, {arbres} arbre(s) et rocher(s) retiré(s) du paysage ; terrain aplani et herbe enlevée sous les routes.");
            return k.groupe;
        }

        // Le réseau : les routes de RoutesCarte coupées à chaque nœud.
        static List<VoieKit> ReseauKit(ContexteKit k, out List<NoeudKit> noeuds)
        {
            var voies = new List<VoieKit>();
            for (int r = 0; r < RoutesCarte.Length; r++)
            {
                var points = new List<Vector2>();
                foreach (var p in RoutesCarte[r])
                {
                    // Le coude de la route de Stanley (449, 280) et Elm Street (449, 295) sont à 15 m : leurs deux T (de 16 m) se
                    // recouvraient (un trottoir en marche). Le coude est ramené à Elm Street : un seul carrefour à quatre branches.
                    var plan = p;
                    if (Mathf.Abs(plan.x - 449f) < 0.1f && Mathf.Abs(plan.y - 280f) < 0.1f) plan = new Vector2(449f, 295f);
                    points.Add(PlanVersScene(plan));
                }
                voies.Add(new VoieKit { numero = r, points = points });
            }
            // Les rues de Beckwood : plus larges que le pack, elles ne sont pas dans RoutesCarte mais prolongent exactement ses
            // routes (R1 et R12 pour Main Street, R9 et R10 pour 2nd Street, R4/R14 et R5/R16 pour les avenues).
            foreach (var (debut, fin, ha, q) in RuesBeckwoodKit())
                voies.Add(new VoieKit { numero = voies.Count, points = new List<Vector2> { debut, fin }, ha = ha, q = q });
            // Les routes des lieux posés dans la scène ouverte (2026-12-07 : l'entrée du parc de vente des bêtes, ConstructeurParcVente).
            foreach (var (debut, fin, ha) in RoutesDesLieuxKit())
                voies.Add(new VoieKit { numero = voies.Count, points = new List<Vector2> { debut, fin }, ha = ha, q = 1f });

            // Un bout de route qui frôle une autre route (entre 2,5 et 6 m) la rejoint.
            foreach (var voie in voies)
                foreach (int index in new[] { 0, voie.points.Count - 1 })
                {
                    float meilleure = PorteeRattrapageKit;
                    Vector2? cible = null;
                    foreach (var autre in voies)
                    {
                        if (autre == voie) continue;
                        float d = DistanceVoieKit(autre.points, voie.points[index], out _, out Vector2 projection);
                        if (d < meilleure) { meilleure = d; cible = projection; }
                    }
                    if (cible.HasValue && meilleure > RayonNoeudKit - 0.5f) { voie.points[index] = cible.Value; k.rattrapees++; }
                }

            // Les nœuds : bouts de routes et croisements, regroupés à moins de 3 m.
            var candidats = new List<Vector2>();
            foreach (var voie in voies) { candidats.Add(voie.points[0]); candidats.Add(voie.points[voie.points.Count - 1]); }
            for (int i = 0; i < voies.Count; i++)
                for (int j = i + 1; j < voies.Count; j++)
                    for (int a = 0; a + 1 < voies[i].points.Count; a++)
                        for (int b = 0; b + 1 < voies[j].points.Count; b++)
                            if (CroisementKit(voies[i].points[a], voies[i].points[a + 1], voies[j].points[b], voies[j].points[b + 1], out var croisement))
                                candidats.Add(croisement);
            var groupes = new List<List<Vector2>>();
            foreach (var candidat in candidats)
            {
                List<Vector2> trouve = null;
                foreach (var groupe in groupes) if (Vector2.Distance(MoyenneKit(groupe), candidat) < RayonNoeudKit) { trouve = groupe; break; }
                if (trouve == null) groupes.Add(trouve = new List<Vector2>());
                trouve.Add(candidat);
            }
            noeuds = new List<NoeudKit>();
            foreach (var groupe in groupes) noeuds.Add(new NoeudKit { position = MoyenneKit(groupe) });

            // Chaque route est coupée à ses nœuds ; chaque morceau devient une voie avec un bras à chaque bout.
            var morceaux = new List<VoieKit>();
            foreach (var voie in voies)
            {
                float total = LongueurKit(voie.points);
                var debut = NoeudLePlusProcheKit(noeuds, voie.points[0]);
                var fin = NoeudLePlusProcheKit(noeuds, voie.points[voie.points.Count - 1]);
                var arrets = new List<(float s, NoeudKit noeud)> { (0f, debut) };
                foreach (var noeud in noeuds)
                {
                    if (noeud == debut || noeud == fin) continue;
                    float d = DistanceVoieKit(voie.points, noeud.position, out float s, out _);
                    if (d <= RayonNoeudKit + 0.2f && s > 2f && s < total - 2f) arrets.Add((s, noeud));
                }
                arrets.Add((total, fin));
                arrets.Sort((x, y) => x.s.CompareTo(y.s));
                for (int h = 0; h + 1 < arrets.Count; h++)
                {
                    var (s0, n0) = arrets[h];
                    var (s1, n1) = arrets[h + 1];
                    if (n0 == n1 || s1 - s0 < 1f) continue;
                    var points = new List<Vector2> { n0.position };
                    float parcouru = 0f;
                    for (int p = 0; p < voie.points.Count; p++)
                    {
                        if (p > 0) parcouru += Vector2.Distance(voie.points[p - 1], voie.points[p]);
                        if (parcouru > s0 + 0.5f && parcouru < s1 - 0.5f) points.Add(voie.points[p]);
                    }
                    points.Add(n1.position);
                    var morceau = new VoieKit { numero = voie.numero, ha = voie.ha, q = voie.q, points = points, debut = n0, fin = n1, longueur = LongueurKit(points) };
                    if (voie.numero < RoutesCarte.Length)
                    {
                        // Les routes de RoutesCarte : leur largeur selon l'endroit (le milieu du morceau, en coordonnées du plan).
                        Vector2 milieu = new Vector2(points[points.Count / 2].x + 400f, 400f - points[points.Count / 2].y);
                        (morceau.ha, morceau.q) = LargeurRouteKit(voie.numero, RoutesCarte[voie.numero], milieu);
                    }
                    morceau.brasDebut = new BrasKit { voie = morceau, direction = DirectionBrasKit(points, true) };
                    morceau.brasFin = new BrasKit { voie = morceau, direction = DirectionBrasKit(points, false) };
                    n0.bras.Add(morceau.brasDebut);
                    n1.bras.Add(morceau.brasFin);
                    morceaux.Add(morceau);
                }
            }
            return morceaux;
        }

        // Décide ce que devient un nœud : T, carrefour, ou rien (les routes se suivent ou se rejoignent).
        static void ClasserNoeudKit(ContexteKit k, NoeudKit n)
        {
            ClasserJonctionKit(k, n);
            if (n.genre == null) RaccorderSansJonctionKit(n);
            else CalculerFlechesKit(n);
        }

        // Les flèches de virage d'une jonction : sur chaque route qui y arrive, la flèche de chaque virage possible (à gauche
        // s'il y a une route à gauche de celui qui arrive, à droite s'il y en a une à droite). Rien si on ne peut que tout droit.
        static void CalculerFlechesKit(NoeudKit n)
        {
            // Seulement dans le centre-ville (le plan de Beckwood et sa lisière) : pas de flèches aux petits carrefours.
            Vector2 plan = new Vector2(n.position.x + 400f, 400f - n.position.y);
            if (plan.x < 440f || plan.x > 622f || plan.y < 385f || plan.y > 520f) return;
            // Et seulement sur les grandes rues (Main Street, 2nd Street, les avenues) : pas sur les routes de 8 m.
            foreach (var arrivee in n.bras)
            {
                if (arrivee.voie.ha < 4.5f) continue;
                Vector2 cap = -(arrivee.axe ?? arrivee.direction);
                bool gauche = false, droite = false;
                foreach (var sortie in n.bras)
                {
                    if (sortie == arrivee) continue;
                    Vector2 d = sortie.axe ?? sortie.direction;
                    float angle = Vector2.Angle(cap, d);
                    if (angle < 30f || angle > 150f) continue;
                    // Vu du dessus (x vers la droite, z vers le haut) : un produit positif, c'est à gauche.
                    if (Produit2Kit(cap, d) > 0f) gauche = true; else droite = true;
                }
                arrivee.fleche = gauche && droite ? "LR" : gauche ? "L" : droite ? "R" : null;
            }
        }

        // Deux routes qui se suivent à un nœud sans tuile de jonction (bout à bout, virage, ou route qui passe devant une
        // branche) ne font plus qu'une : le tracé arrondi passe par le nœud, sans coude, recouvrement ni changement brusque de
        // largeur (la largeur passe de l'une à l'autre en douceur, voir ControlesDeVoieKit).
        static void FusionnerVoiesKit(List<VoieKit> voies, List<NoeudKit> noeuds)
        {
            foreach (var n in noeuds)
            {
                if (n.genre != null || n.bras.Count < 2) continue;
                int p = 0, q = 1;
                float meilleur = -1f;
                for (int x = 0; x < n.bras.Count; x++)
                    for (int y = x + 1; y < n.bras.Count; y++)
                    {
                        float angle = Vector2.Angle(n.bras[x].direction, n.bras[y].direction);
                        if (angle > meilleur) { meilleur = angle; p = x; q = y; }
                    }
                var a = n.bras[p];
                var b = n.bras[q];
                var va = a.voie;
                var vb = b.voie;
                if (meilleur < 60f || va == vb) continue;
                // va arrive au nœud, vb en repart.
                bool inverseA = va.brasDebut == a, inverseB = vb.brasFin == b;
                var pointsA = new List<Vector2>(va.points);
                var controlesHaA = ControlesDeVoieKit(va, true);
                var controlesQA = ControlesDeVoieKit(va, false);
                if (inverseA) { pointsA.Reverse(); controlesHaA = InverserControlesKit(controlesHaA, va.longueur); controlesQA = InverserControlesKit(controlesQA, va.longueur); }
                var pointsB = new List<Vector2>(vb.points);
                var controlesHaB = ControlesDeVoieKit(vb, true);
                var controlesQB = ControlesDeVoieKit(vb, false);
                if (inverseB) { pointsB.Reverse(); controlesHaB = InverserControlesKit(controlesHaB, vb.longueur); controlesQB = InverserControlesKit(controlesQB, vb.longueur); }
                float longueurA = LongueurKit(pointsA);
                pointsA.AddRange(pointsB.GetRange(1, pointsB.Count - 1));
                var loinA = inverseA ? va.brasFin : va.brasDebut;
                var loinB = inverseB ? vb.brasDebut : vb.brasFin;
                var noeudA = inverseA ? va.fin : va.debut;
                var noeudB = inverseB ? vb.debut : vb.fin;
                var fusion = new VoieKit
                {
                    numero = va.numero, ha = va.ha, q = va.q, points = pointsA, debut = noeudA, fin = noeudB,
                    brasDebut = loinA, brasFin = loinB, longueur = LongueurKit(pointsA),
                    controlesHa = Concatener(controlesHaA, controlesHaB, longueurA),
                    controlesQ = Concatener(controlesQA, controlesQB, longueurA),
                };
                loinA.voie = fusion;
                loinB.voie = fusion;
                n.bras.Remove(a);
                n.bras.Remove(b);
                voies.Remove(va);
                voies.Remove(vb);
                voies.Add(fusion);
            }

            List<(float t, float v)> Concatener(List<(float t, float v)> a, List<(float t, float v)> b, float decalage)
            {
                var liste = new List<(float, float)>(a);
                foreach (var (t, v) in b) liste.Add((t + decalage, v));
                return liste;
            }
        }

        // Comment la largeur d'une route varie le long de son tracé : (t, valeur) à chaque point de contrôle, t étant la
        // distance sur ses points. Demi-largeur de chaussée (ha vrai) ou largeur des dalles du trottoir : celle de la jonction
        // au bout de la route, qui rejoint celle du corps de la route sur 15 m ; sauf les dalles contre une jonction, qui
        // s'élargissent en 6 m (le trottoir de la jonction est celui du modèle, plus étroit).
        static List<(float t, float v)> ControlesDeVoieKit(VoieKit voie, bool ha)
        {
            var deja = ha ? voie.controlesHa : voie.controlesQ;
            if (deja != null) return new List<(float, float)>(deja);
            float longueur = voie.longueur > 0f ? voie.longueur : LongueurKit(voie.points);
            float corps = ha ? voie.ha : voie.q;
            float raccordDebut = Mathf.Min(!ha && voie.brasDebut.axe.HasValue ? 6f : RaccordLargeurKit, longueur * 0.5f);
            float raccordFin = Mathf.Min(!ha && voie.brasFin.axe.HasValue ? 6f : RaccordLargeurKit, longueur * 0.5f);
            return new List<(float, float)>
            {
                (0f, ha ? voie.brasDebut.haNoeud : voie.brasDebut.qNoeud), (raccordDebut, corps),
                (longueur - raccordFin, corps), (longueur, ha ? voie.brasFin.haNoeud : voie.brasFin.qNoeud),
            };
        }

        static List<(float t, float v)> InverserControlesKit(List<(float t, float v)> liste, float longueur)
        {
            var inverse = new List<(float, float)>();
            for (int i = liste.Count - 1; i >= 0; i--) inverse.Add((longueur - liste[i].t, liste[i].v));
            return inverse;
        }

        // La valeur d'une liste de points de contrôle en t (adoucie entre deux points consécutifs).
        static float ValeurDeControlesKit(List<(float t, float v)> controles, float t)
        {
            if (t <= controles[0].t) return controles[0].v;
            for (int i = 1; i < controles.Count; i++)
                if (t <= controles[i].t)
                {
                    float ecart = controles[i].t - controles[i - 1].t;
                    return ecart < 1e-4f ? controles[i].v : Mathf.Lerp(controles[i - 1].v, controles[i].v, Mathf.SmoothStep(0f, 1f, (t - controles[i - 1].t) / ecart));
                }
            return controles[controles.Count - 1].v;
        }

        // Un nœud sans tuile de jonction (deux routes bout à bout, une fourche en Y) : chaque route se rallonge de ce qu'il
        // faut pour que le coude entre elles ne laisse pas de fente, et une branche qui rejoint les deux autres s'arrête au
        // bord de leur chaussée (sinon elle la traverse et ses lignes courent sur la leur).
        static void RaccorderSansJonctionKit(NoeudKit n)
        {
            var bras = n.bras;
            if (bras.Count < 2) return;
            int p = 0, q = 1;
            float meilleur = -1f;
            for (int x = 0; x < bras.Count; x++)
                for (int y = x + 1; y < bras.Count; y++)
                {
                    float angle = Vector2.Angle(bras[x].direction, bras[y].direction);
                    if (angle > meilleur) { meilleur = angle; p = x; q = y; }
                }
            for (int x = 0; x < bras.Count; x++)
            {
                if (x == p || x == q)
                {
                    int autre = x == p ? q : p;
                    float angle = Vector2.Angle(bras[x].direction, bras[autre].direction);
                    bras[x].deviation = angle > 120f ? 180f - angle : 0f;
                    continue;
                }
                float proche = Mathf.Min(Vector2.Angle(bras[x].direction, bras[p].direction), Vector2.Angle(bras[x].direction, bras[q].direction));
                float demiLargeur = Mathf.Max(bras[p].haNoeud + 0.3f + 1.2f * bras[p].qNoeud, bras[q].haNoeud + 0.3f + 1.2f * bras[q].qNoeud);
                bras[x].retrait = Mathf.Min(20f, demiLargeur / Mathf.Max(0.3f, Mathf.Sin(proche * Mathf.Deg2Rad)));
            }
        }

        // La longueur (m) sur laquelle la route de ce bras reste droite en partant du nœud (à 0,6 m près de son axe) : une
        // longue route droite ne doit pas être pliée pour s'aligner sur les autres bras du nœud.
        static float LongueurDroiteKit(BrasKit bras)
        {
            var points = new List<Vector2>(bras.voie.points);
            if (bras.voie.brasFin == bras) points.Reverse();
            Vector2 origine = points[0], direction = bras.direction;
            float parcouru = 0f;
            for (int i = 1; i < points.Count; i++)
            {
                Vector2 d = points[i] - origine;
                if (Mathf.Abs(Produit2Kit(direction, d)) > 0.6f) return parcouru;
                parcouru = Vector2.Dot(d, direction);
            }
            return parcouru;
        }

        // L'axe principal d'un T : celui des quatre (la bissectrice des deux routes en ligne, la direction de l'une d'elles, la
        // perpendiculaire de la branche) qui plie le moins les trois routes pour les ramener sur les axes de la tuile ; une
        // longue route droite compte huit fois plus qu'une route qui tourne (elle ne doit pas serpenter).
        static Vector2 AxeDuTKit(BrasKit bi, BrasKit bj, BrasKit bm)
        {
            Vector2 di = bi.direction, dj = bj.direction, dm = bm.direction;
            float wi = LongueurDroiteKit(bi) >= 30f ? 8f : 1f, wj = LongueurDroiteKit(bj) >= 30f ? 8f : 1f, wm = LongueurDroiteKit(bm) >= 30f ? 8f : 1f;
            var candidats = new[] { (di - dj).normalized, di, -dj, new Vector2(-dm.y, dm.x) };
            Vector2 meilleur = candidats[0];
            float coutMini = float.MaxValue;
            foreach (var axe in candidats)
            {
                Vector2 perpendiculaire = new Vector2(-axe.y, axe.x);
                if (Vector2.Dot(perpendiculaire, dm) < 0f) perpendiculaire = -perpendiculaire;
                float a = Vector2.Angle(di, axe), b = Vector2.Angle(dj, -axe), c = Vector2.Angle(dm, perpendiculaire);
                float cout = wi * a * a + wj * b * b + wm * c * c;
                if (cout < coutMini) { coutMini = cout; meilleur = axe; }
            }
            return meilleur;
        }

        static void ClasserJonctionKit(ContexteKit k, NoeudKit n)
        {
            var bras = n.bras;
            // Sans jonction : chaque route garde sa largeur, sauf deux routes qui se suivent : elles prennent la plus large
            // des deux au nœud (la largeur varie ensuite en douceur sur chaque route).
            foreach (var b in bras) { b.haNoeud = b.voie.ha; b.qNoeud = b.voie.q; }
            if (bras.Count == 1) return;     // un bout de route garde sa largeur
            if (bras.Count == 2)
            {
                bras[0].haNoeud = bras[1].haNoeud = Mathf.Max(bras[0].voie.ha, bras[1].voie.ha);
                bras[0].qNoeud = bras[1].qNoeud = Mathf.Max(bras[0].voie.q, bras[1].voie.q);
                return;
            }
            if (bras.Count == 3)
            {
                int i = 0, j = 1;
                float meilleur = -1f;
                for (int x = 0; x < 3; x++)
                    for (int y = x + 1; y < 3; y++)
                    {
                        float angle = Vector2.Angle(bras[x].direction, bras[y].direction);
                        if (angle > meilleur) { meilleur = angle; i = x; j = y; }
                    }
                if (meilleur < 130f) return;
                int m = 3 - i - j;
                Vector2 principal = (bras[i].direction - bras[j].direction).normalized;
                // La branche n'a pas besoin d'être perpendiculaire : elle part de la jonction à angle droit puis se coude
                // (courbe d'Hermite, voir ProfilDeVoieKit). Elle ne doit pas être presque parallèle à la route (moins de 20°).
                if (Mathf.Abs(Vector2.Dot(principal, bras[m].direction)) > 0.94f) return;
                principal = AxeDuTKit(bras[i], bras[j], bras[m]);
                Vector2 perpendiculaire = new Vector2(-principal.y, principal.x);
                if (Vector2.Dot(perpendiculaire, bras[m].direction) < 0f) perpendiculaire = -perpendiculaire;
                // L'axe est celui de la route la moins coudée : la bras i (ou j) part dans le sens de l'axe.
                if (Vector2.Dot(principal, bras[i].direction) < 0f) principal = -principal;
                bras[i].axe = principal;
                bras[j].axe = -principal;
                bras[m].axe = perpendiculaire;
                n.lacet = LacetKit(new Vector2(0f, k.coteT), perpendiculaire);
                // La route principale (le long de x) donne la largeur de la chaussée et des trottoirs en z, la route du côté
                // en x : les trottoirs de la jonction ont la largeur de ceux des routes qui y arrivent (pas de ressaut) ;
                // chaque bras part à l'endroit où finit le modèle (8 m) une fois la chaussée de l'autre route élargie.
                n.haZ = Mathf.Max(bras[i].voie.ha, bras[j].voie.ha);
                n.qZ = Mathf.Max(bras[i].voie.q, bras[j].voie.q);
                n.haX = bras[m].voie.ha;
                n.qX = bras[m].voie.q;
                bras[i].haNoeud = bras[j].haNoeud = n.haZ;
                bras[i].qNoeud = bras[j].qNoeud = n.qZ;
                bras[m].haNoeud = n.haX;
                bras[m].qNoeud = n.qX;
                bras[i].retrait = bras[j].retrait = AplatirKit(BrasModeleKit, n.haX, n.qX, 2, 0, 1);
                bras[m].retrait = AplatirKit(BrasModeleKit, n.haZ, n.qZ, 2, 0, 1);
                n.genre = "T";
            }
            else if (bras.Count == 4)
            {
                int j = 1;
                float meilleur = -1f;
                for (int y = 1; y < 4; y++)
                {
                    float angle = Vector2.Angle(bras[0].direction, bras[y].direction);
                    if (angle > meilleur) { meilleur = angle; j = y; }
                }
                var autres = new List<int>();
                for (int y = 1; y < 4; y++) if (y != j) autres.Add(y);
                if (meilleur < 150f || Vector2.Angle(bras[autres[0]].direction, bras[autres[1]].direction) < 150f) return;
                Vector2 principal = (bras[0].direction - bras[j].direction).normalized;
                Vector2 travers = (bras[autres[0]].direction - bras[autres[1]].direction).normalized;
                if (Mathf.Abs(Vector2.Dot(principal, travers)) > 0.35f) return;
                Vector2 perpendiculaire = new Vector2(-principal.y, principal.x);
                if (Vector2.Dot(perpendiculaire, bras[autres[0]].direction) < 0f) perpendiculaire = -perpendiculaire;
                bras[0].axe = principal;
                bras[j].axe = -principal;
                bras[autres[0]].axe = perpendiculaire;
                bras[autres[1]].axe = -perpendiculaire;
                n.lacet = LacetKit(Vector2.right, principal);
                n.haZ = Mathf.Max(bras[0].voie.ha, bras[j].voie.ha);
                n.qZ = Mathf.Max(bras[0].voie.q, bras[j].voie.q);
                n.haX = Mathf.Max(bras[autres[0]].voie.ha, bras[autres[1]].voie.ha);
                n.qX = Mathf.Max(bras[autres[0]].voie.q, bras[autres[1]].voie.q);
                bras[0].haNoeud = bras[j].haNoeud = n.haZ;
                bras[0].qNoeud = bras[j].qNoeud = n.qZ;
                bras[autres[0]].haNoeud = bras[autres[1]].haNoeud = n.haX;
                bras[autres[0]].qNoeud = bras[autres[1]].qNoeud = n.qX;
                bras[0].retrait = bras[j].retrait = AplatirKit(BrasModeleKit, n.haX, n.qX, 2, 0, 1);
                bras[autres[0]].retrait = bras[autres[1]].retrait = AplatirKit(BrasModeleKit, n.haZ, n.qZ, 2, 0, 1);
                n.genre = "Croix";
            }
        }

        // Le mesh d'une jonction : le modèle du pack dont la chaussée est élargie à la largeur des routes qui y arrivent.
        static void PoserJonctionKit(ContexteKit k, NoeudKit n)
        {
            if (n.genre == null) return;
            var modele = n.genre == "T" ? k.baseT : k.baseCroix;
            var donnees = ConstruireJonctionKit(modele, n);
            var mesh = EnregistrerMeshKit($"Jonction{k.jonctions + 1}", donnees);
            var objet = new GameObject($"Jonction{k.jonctions + 1}", typeof(MeshFilter), typeof(MeshRenderer));
            objet.transform.SetParent(k.groupe, false);
            objet.GetComponent<MeshFilter>().sharedMesh = mesh;
            var rendu = objet.GetComponent<MeshRenderer>();
            // Le marquage de la jonction : le même que celui des routes (tirets blancs : le jaune du pack y est passé en blanc).
            var materiauxJonction = MateriauxPourMeshKit(n.genre == "T" ? k.materiauxT : k.materiauxCroix, mesh.subMeshCount);
            materiauxJonction[0] = MateriauKit(n.genre == "T" ? "M_Ranch_Jonction_T" : "M_Ranch_Jonction_X") ?? materiauxJonction[0];
            rendu.sharedMaterials = materiauxJonction;
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(objet, StaticEditorFlags.BatchingStatic);
            CollisionRouteKit(objet);
            k.surfaces.Add(SurfaceDeJonctionKit(k, n));
            k.jonctions++;
        }

        // Autant de matériaux que de sous-maillages : un matériau en trop repeindrait le dernier sous-maillage.
        static Material[] MateriauxPourMeshKit(Material[] materiaux, int sousMaillages)
        {
            if (materiaux.Length != sousMaillages)
            {
                var noms = new List<string>();
                foreach (var m in materiaux) noms.Add(m ? m.name : "?");
                Debug.LogWarning($"Ranch : le modèle a {sousMaillages} sous-maillages et {materiaux.Length} matériaux ({string.Join(", ", noms)}) : vérifie qu'ils se correspondent.");
            }
            var resultat = new Material[sousMaillages];
            for (int i = 0; i < resultat.Length; i++) resultat[i] = i < materiaux.Length ? materiaux[i] : materiaux[materiaux.Length - 1];
            return resultat;
        }

        // Une route : un seul ruban de mesh le long de son tracé (ConstructeurRoutesKitRuban.cs).
        static void PoserVoieKit(ContexteKit k, VoieKit voie)
        {
            var profil = ProfilDeVoieKit(voie, p => SolKit(k, p));
            if (profil == null) return;
            var donnees = ConstruireRubanKit(k.baseRuban, profil);
            if (donnees == null) return;
            var mesh = EnregistrerMeshKit($"Ruban{k.rubans + 1}", donnees);
            var objet = new GameObject($"Ruban{k.rubans + 1}", typeof(MeshFilter), typeof(MeshRenderer));
            objet.transform.SetParent(k.groupe, false);
            objet.GetComponent<MeshFilter>().sharedMesh = mesh;
            var rendu = objet.GetComponent<MeshRenderer>();
            // La chaussée : deux bandes jaunes sur les grandes routes, de petits tirets blancs sur les petites (la largeur du pack) ;
            // un sous-maillage de plus par sorte de flèche peinte (ConstruireRubanKit).
            var materiaux = new List<Material>(MateriauxPourMeshKit(k.materiauxRuban, donnees.tris.Length - donnees.supplements.Count));
            if (profil.surface == "Blanc") materiaux[0] = MateriauKit("M_Road_Broken_White") ?? materiaux[0];
            else if (profil.surface == "Plein") materiaux[0] = MateriauKit("M_Road_Solid_White") ?? materiaux[0];
            foreach (var variante in donnees.supplements) materiaux.Add(MateriauKit("M_Ranch_" + variante) ?? materiaux[0]);
            rendu.sharedMaterials = materiaux.ToArray();
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(objet, StaticEditorFlags.BatchingStatic);
            CollisionRouteKit(objet);
            k.surfaces.AddRange(SurfacesDeProfilKit(profil));
            k.rubans++;
        }

        // Les collisions d'un ruban ou d'une jonction (2026-11-16, Benjamin : « les PNJ traversent les routes, les trottoirs ») : son
        // maillage en MeshCollider (les pieds et les roues se posent sur la chaussée et montent sur le trottoir de 21 cm) et SolMarchable
        // (le chemin à pied ne le prend pas pour un obstacle). Avant : aucun collider, on marchait sur le terrain, sous la route.
        static bool CollisionRouteKit(GameObject objet)
        {
            var mesh = objet.GetComponent<MeshFilter>() ? objet.GetComponent<MeshFilter>().sharedMesh : null;
            if (!mesh) return false;
            bool ajoute = false;
            var collider = objet.GetComponent<MeshCollider>();
            if (!collider) { collider = objet.AddComponent<MeshCollider>(); ajoute = true; }
            collider.sharedMesh = mesh;
            if (!objet.GetComponent<SolMarchable>()) { objet.AddComponent<SolMarchable>(); ajoute = true; }
            return ajoute;
        }

        [OutilRanch("Ranch/Migrations/Routes : ajouter les collisions")]
        public static void AjouterCollisionsRoutes()
        {
            var groupe = GameObject.Find("Routes");
            if (!groupe) { Debug.LogError("Ranch : pas de groupe « Routes » dans la scène ouverte."); return; }
            int n = 0, total = 0;
            foreach (Transform enfant in groupe.transform)
            {
                if (!enfant.name.StartsWith("Ruban") && !enfant.name.StartsWith("Jonction")) continue;
                total++;
                Undo.RegisterFullObjectHierarchyUndo(enfant.gameObject, "Collisions des routes");
                if (CollisionRouteKit(enfant.gameObject)) n++;
            }
            EditorSceneManager.MarkSceneDirty(groupe.scene);
            Debug.Log($"Ranch : collisions ajoutées à {n} morceau(x) de route sur {total} (rubans et jonctions). Enregistrer la scène (Ctrl+S).");
        }

        // Le groupe « Routes » de la scène est-il fait avec le pack (rubans et jonctions) ?
        static bool GroupeKitEnPlace(GameObject groupe)
        {
            if (!groupe) return false;
            foreach (Transform enfant in groupe.transform)
                if (enfant.name.StartsWith("Ruban") || enfant.name.StartsWith("Jonction") || PrefabUtility.IsPartOfPrefabInstance(enfant.gameObject)) return true;
            return false;
        }

        // ───── Géométrie ─────

        // La hauteur d'un nœud : la moyenne du sol au nœud et à 3 m autour (une jonction est plate).
        static float HauteurNoeudKit(System.Func<Vector2, float> sol, Vector2 p)
        {
            float somme = sol(p);
            foreach (var d in new[] { Vector2.left, Vector2.right, Vector2.up, Vector2.down }) somme += sol(p + d * 3f);
            return somme / 5f;
        }

        static float SolKit(ContexteKit k, Vector2 p) =>
            k.terrain.SampleHeight(new Vector3(p.x, 0f, p.y)) + k.terrain.transform.position.y;

        // Angle (degrés, autour de Y) qui tourne « depuis » en « vers » ; les vecteurs sont (x, z) dans la scène.
        static float LacetKit(Vector2 depuis, Vector2 vers) =>
            Vector3.SignedAngle(new Vector3(depuis.x, 0f, depuis.y), new Vector3(vers.x, 0f, vers.y), Vector3.up);

        static float Produit2Kit(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        static Vector2 TournerKit(Vector2 v, float degres)
        {
            float c = Mathf.Cos(degres * Mathf.Deg2Rad), s = Mathf.Sin(degres * Mathf.Deg2Rad);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        static Vector2 MoyenneKit(List<Vector2> points)
        {
            var somme = Vector2.zero;
            foreach (var p in points) somme += p;
            return somme / points.Count;
        }

        static float LongueurKit(List<Vector2> points)
        {
            float total = 0f;
            for (int i = 1; i < points.Count; i++) total += Vector2.Distance(points[i - 1], points[i]);
            return total;
        }

        static NoeudKit NoeudLePlusProcheKit(List<NoeudKit> noeuds, Vector2 p)
        {
            NoeudKit meilleur = null;
            float distance = float.MaxValue;
            foreach (var noeud in noeuds)
            {
                float d = Vector2.Distance(noeud.position, p);
                if (d < distance) { distance = d; meilleur = noeud; }
            }
            return meilleur;
        }

        // Distance de p à la ligne brisée ; « abscisse » : la distance parcourue sur la ligne jusqu'au point le plus proche.
        static float DistanceVoieKit(List<Vector2> points, Vector2 p, out float abscisse, out Vector2 projection)
        {
            float meilleure = float.MaxValue, parcouru = 0f;
            abscisse = 0f;
            projection = points[0];
            for (int i = 0; i + 1 < points.Count; i++)
            {
                Vector2 a = points[i], ab = points[i + 1] - a;
                float l2 = ab.sqrMagnitude, longueur = Mathf.Sqrt(l2);
                float t = l2 > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2) : 0f;
                Vector2 q = a + ab * t;
                float d = Vector2.Distance(p, q);
                if (d < meilleure) { meilleure = d; abscisse = parcouru + longueur * t; projection = q; }
                parcouru += longueur;
            }
            return meilleure;
        }

        // Le croisement de deux segments, s'il est à l'intérieur des deux.
        static bool CroisementKit(Vector2 a, Vector2 b, Vector2 c, Vector2 d, out Vector2 point)
        {
            point = default;
            Vector2 r = b - a, s = d - c;
            float denominateur = Produit2Kit(r, s);
            if (Mathf.Abs(denominateur) < 1e-6f) return false;
            Vector2 ac = c - a;
            float t = Produit2Kit(ac, s) / denominateur, u = Produit2Kit(ac, r) / denominateur;
            if (t <= 0.001f || t >= 0.999f || u <= 0.001f || u >= 0.999f) return false;
            point = a + r * t;
            return true;
        }

        // La direction d'une route au départ de son bout (sur 6 m).
        static Vector2 DirectionBrasKit(List<Vector2> points, bool auDebut)
        {
            var chemin = new CheminKit();
            if (auDebut) foreach (var p in points) chemin.Ajouter(p);
            else for (int i = points.Count - 1; i >= 0; i--) chemin.Ajouter(points[i]);
            Vector2 d = chemin.Au(Mathf.Min(6f, chemin.Total)) - chemin.points[0];
            return d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.right;
        }

        // Le tracé dont les angles sont arrondis (courbe de Bézier d'un rayon de virage d'environ 14 m, jamais plus que
        // 45 % de la distance au point voisin) : l'écart au tracé aplani du terrain reste d'un mètre ou deux.
        static CheminKit CheminArrondiKit(List<Vector2> points)
        {
            var chemin = new CheminKit();
            chemin.Ajouter(points[0]);
            for (int i = 1; i + 1 < points.Count; i++)
            {
                Vector2 v = points[i];
                Vector2 u1 = (v - points[i - 1]).normalized, u2 = (points[i + 1] - v).normalized;
                float virage = Vector2.Angle(u1, u2);
                if (virage < 1f) { chemin.Ajouter(v); continue; }
                float l1 = Vector2.Distance(v, points[i - 1]), l2 = Vector2.Distance(v, points[i + 1]);
                float t = Mathf.Min(RayonVirageKit * Mathf.Tan(Mathf.Min(virage, 170f) * 0.5f * Mathf.Deg2Rad), 0.45f * Mathf.Min(l1, l2));
                Vector2 q1 = v - u1 * t, q2 = v + u2 * t;
                int pas = Mathf.Max(3, Mathf.CeilToInt(virage / 6f));
                for (int p = 0; p <= pas; p++)
                {
                    float x = p / (float)pas;
                    chemin.Ajouter((1f - x) * (1f - x) * q1 + 2f * (1f - x) * x * v + x * x * q2);
                }
            }
            chemin.Ajouter(points[points.Count - 1]);
            return chemin;
        }

        // ───── Migration ─────

        // Remplace les routes d'asphalte de la carte principale ouverte par celles du pack RoadKit. L'ancien groupe
        // « Routes » n'est pas détruit : il est caché et renommé « (ancienne version) » (à supprimer quand le résultat
        // plaît). Rien d'autre n'est touché. Relancée sur une carte qui a déjà ses tuiles, elle ne fait rien.
        public static void RemplacerRoutesParKit()
        {
            var terrain = TerrainJeu.Principal;
            var ancien = GameObject.Find("Routes");
            if (!terrain || !ancien)
            {
                Debug.LogWarning("Ranch : ouvre la carte principale (son terrain et son groupe « Routes ») avant cette migration.");
                return;
            }
            if (!KitRoutesDisponible())
            {
                Debug.LogWarning($"Ranch : le pack de routes est introuvable ({DossierKitRoutes}/Models/Road_Straight.fbx).");
                return;
            }
            if (GroupeKitEnPlace(ancien))
            {
                Debug.Log("Ranch : les routes de cette carte sont déjà celles du pack RoadKit, rien n'est touché.");
                return;
            }
            PoserRoutesKit(terrain);
            MettreDeCote(ancien);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("Ranch : routes remplacées (l'ancien groupe est caché sous « Routes (ancienne version) »). Enregistre la scène.");
        }

        // Défait puis refait toutes les tuiles du pack de la carte ouverte (après un changement du tracé ou de la façon de
        // poser : rues du quartier résidentiel et de Beckwood, par exemple). Les tuiles sont recalculées, rien d'autre
        // n'est touché ; ce qui aurait été déplacé à la main dans le groupe « Routes » est perdu. Annulable (Ctrl+Z).
        [OutilRanch("Ranch/Carte/Routes : refaire toutes les tuiles du pack")]
        public static void RefaireRoutesKit()
        {
            var terrain = TerrainJeu.Principal;
            var groupe = GameObject.Find("Routes");
            bool tuilesEnPlace = GroupeKitEnPlace(groupe);
            if (!terrain || !tuilesEnPlace)
            {
                Debug.LogWarning("Ranch : ouvre la carte principale avec les routes du pack (migration « Routes : pack RoadKit ») avant celle-ci.");
                return;
            }
            Undo.DestroyObjectImmediate(groupe);
            PoserRoutesKit(terrain);
            RaccourcirAlleesKit();
            RetirerPiquetsSurRoutes();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Ranch : routes du pack refaites. Enregistre la scène (ou Ctrl+Z pour revenir aux précédentes).");
        }

        // Les allées et les chemins de porte des maisons du quartier résidentiel s'arrêtaient à 3,5 m de l'axe de la rue : ils
        // traversaient le trottoir. Ils s'arrêtent maintenant à son bord (9,5 m du milieu du lot). Rien d'autre n'est touché ;
        // sans effet sur ceux qui sont déjà courts.
        static void RaccourcirAlleesKit()
        {
            int faits = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (t.name != "Allee" && t.name != "Chemin") continue;
                if (!t.parent || t.parent.name != "Lot") continue;
                float fin = t.localPosition.z + t.localScale.z / 2f;
                if (fin < 10f) continue;
                float debut = t.localPosition.z - t.localScale.z / 2f, nouvelleFin = 9.5f;
                if (nouvelleFin - debut < 0.5f) continue;
                Undo.RecordObject(t, "Raccourcir l'allée");
                t.localScale = new Vector3(t.localScale.x, t.localScale.y, nouvelleFin - debut);
                t.localPosition = new Vector3(t.localPosition.x, t.localPosition.y, (debut + nouvelleFin) / 2f);
                faits++;
            }
            if (faits > 0) Debug.Log($"Ranch : {faits} allées et chemins de maisons raccourcis au bord du trottoir.");
        }

        // Ce point (x, z de la scène) est-il sur une route ou son trottoir (à moins de 7 m d'un axe de RoutesCarte) ?
        static bool SurUneRouteKit(Vector3 point)
        {
            var p = new Vector2(point.x, point.z);
            foreach (var trace in RoutesCarte)
            {
                var axe = new List<Vector2>();
                foreach (var q in trace) axe.Add(PlanVersScene(q));
                if (DistanceVoieKit(axe, p, out _, out _) < 7f) return true;
            }
            return false;
        }

        // Retire les piquets des terrains (et à vendre) qui sont sur une route. Annulable (Ctrl+Z).
        public static void RetirerPiquetsSurRoutes()
        {
            int retires = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!t || t.name != "Piquet" || !t.parent || !t.parent.name.StartsWith("Piquets ")) continue;
                if (!SurUneRouteKit(t.position)) continue;
                Undo.DestroyObjectImmediate(t.gameObject);
                retires++;
            }
            if (retires > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"Ranch : {retires} piquet(s) de terrain retiré(s) des routes. Enregistre la scène.");
        }

        // Supprime l'ancien groupe d'asphalte caché par la migration, une fois les nouvelles routes en place (refuse sinon :
        // la carte n'aurait plus de route). Les meshes de Genere/Carte/Routes restent : l'ancien générateur les réutilise.
        public static void SupprimerAncienAsphalte()
        {
            var nouveau = GameObject.Find("Routes");
            bool tuilesEnPlace = GroupeKitEnPlace(nouveau);
            if (!tuilesEnPlace)
            {
                Debug.LogWarning("Ranch : les routes du pack ne sont pas dans la scène ouverte : lance d'abord « Routes : pack RoadKit », rien n'est supprimé.");
                return;
            }
            int supprimes = 0;
            foreach (var objet in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (objet && objet.parent == null && objet.name == "Routes (ancienne version)") { Object.DestroyImmediate(objet.gameObject); supprimes++; }
            if (supprimes > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log(supprimes > 0 ? "Ranch : ancien asphalte supprimé de la scène. Enregistre la scène." : "Ranch : pas d'ancien asphalte dans la scène ouverte, rien n'est touché.");
        }

        static readonly HashSet<string> ElementsBlockoutRues = new HashSet<string>
        {
            "Main Street", "2nd Street", "Avenue", "Rue", "LigneJaune", "Passage", "Trottoir", "Ruelle",
        };

        // Supprime tout le blockout des routes de la scène ouverte : l'ancien groupe d'asphalte caché, et dans les groupes
        // « Rues » de Beckwood et du quartier résidentiel l'asphalte, les lignes jaunes, les passages piétons, les trottoirs
        // et la ruelle. Les tuiles du pack, les bâtiments, le reste du décor ne sont pas touchés. Annulable (Ctrl+Z) tant
        // que la scène n'est pas fermée ; ne l'enregistre pas.
        public static void SupprimerBlockoutRoutes()
        {
            int ancien = 0, elements = 0;
            var nouveau = GameObject.Find("Routes");
            bool tuilesEnPlace = GroupeKitEnPlace(nouveau);
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!t) continue;
                if (t.parent == null && t.name == "Routes (ancienne version)")
                {
                    if (tuilesEnPlace) { Undo.DestroyObjectImmediate(t.gameObject); ancien++; }
                    continue;
                }
                if (t.name != "Rues" || t.parent == null) continue;
                var aSupprimer = new List<GameObject>();
                foreach (Transform enfant in t) if (ElementsBlockoutRues.Contains(enfant.name)) aSupprimer.Add(enfant.gameObject);
                foreach (var objet in aSupprimer) { Undo.DestroyObjectImmediate(objet); elements++; }
                if (t.childCount == 0) Undo.DestroyObjectImmediate(t.gameObject);
            }
            if (ancien + elements > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"Ranch : blockout des routes supprimé ({elements} dalles et lignes des rues de Beckwood et du quartier" +
                      (ancien > 0 ? ", l'ancien asphalte des routes" : tuilesEnPlace ? "" : " ; l'ancien asphalte est gardé : les tuiles du pack ne sont pas dans la scène") +
                      "). Enregistre la scène (ou Ctrl+Z pour annuler).");
        }
    }
}
