using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Menu « Ranch > Migrations > Ton terrain : refaire la petite propriété (carte ouverte) » (annulable avec Ctrl+Z, on peut le
    // relancer : tout est recalculé depuis le repère « DepartApresTutoriel ») : dessine la petite propriété de « Ton terrain »
    // juste devant ce repère, ALIGNÉE SUR LA ROUTE (et non sur les axes de la carte : une route qui tourne ne serait plus
    // parallèle à la propriété), de LargeurPetiteProprio × ProfondeurPetiteProprio mètres :
    // - les piquets (têtes jaunes) tous les 4 m, posés sur le sol, jamais sur une route, avec une ouverture devant le chemin ;
    // - un chemin de terre qui part de la route et mène à l'entrée du poulailler (la route sert d'entrée) ;
    // - s'ils existent (suite du tutoriel), le poulailler (entrée vers le chemin), la source, la pancarte « À VENDRE »
    //   ne sont remis à leur place que s'ils n'ont pas été déplacés par toi.
    // Les tailles se règlent dans le code (on les verra ensuite). Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        const float LargeurPetiteProprio = 24f, ProfondeurPetiteProprio = 20f, RetraitPetiteProprio = 3f, EspacePiquets = 4f;
        const string NomCheminTonTerrain = "Chemin d'entrée du terrain", NomPoulaillerTonTerrain = "Poulailler du terrain",
            NomPanneauTonTerrain = "À vendre : ton terrain", NomMarchandBoutique = "MarchandBoutique";
        // Du bord de la route (sous le trottoir) à l'entrée du poulailler : largeur du chemin de terre, et distance entre la
        // route et le premier mètre de chemin visible (le trottoir fait environ 7 m de demi-largeur depuis l'axe).
        const float LargeurCheminTonTerrain = 2.6f, DemiLargeurRouteEtTrottoir = 6.5f, RetraitPoulailler = 4f;
        // Aucun point du contour de la propriété n'est à moins de DegagementRoute mètres de la SURFACE de la route (chaussée, trottoir et
        // évasement des carrefours, lus dans les maillages « Routes » de la scène) : tout est sur l'herbe, même quand la route tourne ou
        // s'évase. La propriété est éloignée de la route, mètre par mètre, jusqu'à ce que ce soit vrai.
        const float DegagementRoute = 5f, RayonLectureRoutes = 90f;

        // Où tout se place, calculé depuis le repère et la route la plus proche.
        class GeometrieTonTerrain
        {
            // Du côté de la route vers le fond de la propriété, et le côté droit en regardant vers le fond.
            public Vector3 avant, cote;
            // Le milieu du bord côté route, et le centre de la propriété.
            public Vector3 devant, centre;
            // L'axe de la route le plus proche.
            public Vector3 route;
            // Le poulailler : son centre, et le milieu de son entrée.
            public Vector3 poulailler, entreePoulailler;
            // Les triangles de la vraie chaussée et des trottoirs (plan XZ) autour de la propriété : sa surface exacte, pas l'axe.
            public System.Collections.Generic.List<(Vector2 a, Vector2 b, Vector2 c)> chaussee = new System.Collections.Generic.List<(Vector2, Vector2, Vector2)>();
            // Où la route (surface) commence en venant de la propriété : le chemin d'entrée en part.
            public Vector3 bordDeRoute;
        }

        // Lit la surface réelle de la route (les maillages « Ruban… » et « Jonction… » du groupe « Routes » de la scène) autour de
        // « centre » : ses triangles, à plat (XZ). Sans eux (pas de routes dans la scène), on retombe sur l'axe de la route.
        static void LireChausseeAutour(GeometrieTonTerrain g, Vector3 centre)
        {
            g.chaussee.Clear();
            var routes = GameObject.Find("Routes");
            if (!routes) return;
            var c = new Vector2(centre.x, centre.z);
            foreach (var filtre in routes.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filtre.sharedMesh;
                var rendu = filtre.GetComponent<Renderer>();
                if (!mesh) continue;
                if (rendu)
                {
                    var plusProche = rendu.bounds.ClosestPoint(centre);
                    if (new Vector2(plusProche.x - c.x, plusProche.z - c.y).magnitude > RayonLectureRoutes) continue;
                }
                var sommets = mesh.vertices;
                var t = filtre.transform;
                for (int sous = 0; sous < mesh.subMeshCount; sous++)
                {
                    var indices = mesh.GetIndices(sous);
                    for (int i = 0; i + 2 < indices.Length; i += 3)
                    {
                        Vector3 a = t.TransformPoint(sommets[indices[i]]), b = t.TransformPoint(sommets[indices[i + 1]]), d = t.TransformPoint(sommets[indices[i + 2]]);
                        var pa = new Vector2(a.x, a.z);
                        if ((pa - c).magnitude > RayonLectureRoutes) continue;
                        g.chaussee.Add((pa, new Vector2(b.x, b.z), new Vector2(d.x, d.z)));
                    }
                }
            }
        }

        // La distance (m, à plat) de ce point à la surface de la route : 0 dessus. Sans maillages lus : l'axe de la route moins 6 m.
        static float DistanceALaChaussee(GeometrieTonTerrain g, Vector3 point)
        {
            var p = new Vector2(point.x, point.z);
            if (g.chaussee.Count == 0)
            {
                Vector3 axe = PointDeVoieLePlusProche(point);
                return Mathf.Max(0f, new Vector2(point.x - axe.x, point.z - axe.z).magnitude - 6f);
            }
            float meilleure = float.MaxValue;
            foreach (var (a, b, d) in g.chaussee)
            {
                float distance = DistancePointTriangle(p, a, b, d);
                if (distance < meilleure)
                {
                    meilleure = distance;
                    if (meilleure <= 0f) return 0f;
                }
            }
            return meilleure;
        }

        // La distance d'un point à un triangle, à plat (0 dedans).
        static float DistancePointTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cote2D(p, a, b), d2 = Cote2D(p, b, c), d3 = Cote2D(p, c, a);
            bool negatif = d1 < 0f || d2 < 0f || d3 < 0f, positif = d1 > 0f || d2 > 0f || d3 > 0f;
            if (!(negatif && positif)) return 0f;
            return Mathf.Min(DistancePointSegment(p, a, b), DistancePointSegment(p, b, c), DistancePointSegment(p, c, a));
        }

        static float Cote2D(Vector2 p, Vector2 a, Vector2 b) => (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);

        static float DistancePointSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return (p - (a + ab * t)).magnitude;
        }

        // Un point du contour de la propriété (ou son centre) est à moins de DegagementRoute de la route.
        static bool TropProcheDeLaRoute(GeometrieTonTerrain g)
        {
            float x = LargeurPetiteProprio / 2f, z = ProfondeurPetiteProprio / 2f;
            for (float lx = -x; lx <= x + 0.01f; lx += 2f)
                for (float lz = -z; lz <= z + 0.01f; lz += 2f)
                    if (DistanceALaChaussee(g, g.centre + g.cote * lx + g.avant * lz) < DegagementRoute) return true;
            return false;
        }

        static GeometrieTonTerrain CalculerTonTerrain(Transform repere, Vector2 taillePoulailler)
        {
            var g = new GeometrieTonTerrain();
            Vector3 marque = repere.position;
            g.route = PointDeVoieLePlusProche(marque);
            // La propriété s'éloigne de la route : de l'axe de la route vers le repère (sinon, là où il regarde).
            Vector3 versRepere = marque - g.route;
            versRepere.y = 0f;
            g.avant = versRepere.sqrMagnitude > 1f ? versRepere.normalized : Horizontal(repere.forward).normalized;
            g.cote = Vector3.Cross(Vector3.up, g.avant);
            // La surface réelle de la route autour, puis la façade éloignée de la route mètre par mètre jusqu'à ce que tout le contour
            // soit sur l'herbe, à DegagementRoute au moins de la chaussée et du trottoir.
            LireChausseeAutour(g, marque);
            // Les emplacements que tu as gardés (« garder mes emplacements ») : le centre et le sens de la propriété sont ceux que tu as mis.
            if (!remettreTout && LireGeometrieGardee(out Vector3 centreGarde, out Vector3 avantGarde))
            {
                g.avant = avantGarde;
                g.cote = Vector3.Cross(Vector3.up, g.avant);
                g.centre = centreGarde;
                g.devant = centreGarde - g.avant * (ProfondeurPetiteProprio / 2f);
            }
            else
            {
                float decalage = 2f;
                for (int essai = 0; essai < 80; essai++)
                {
                    g.devant = g.route + g.avant * decalage;
                    g.devant.y = marque.y;
                    g.centre = g.devant + g.avant * (ProfondeurPetiteProprio / 2f);
                    if (!TropProcheDeLaRoute(g)) break;
                    decalage += 1f;
                }
            }
            // Le bord de la route (surface) en venant de la façade : le chemin d'entrée en part.
            g.bordDeRoute = g.route + g.avant * DemiLargeurRouteEtTrottoir;
            for (int pas = 0; pas < 60; pas++)
            {
                Vector3 p = g.devant - g.avant * (pas * 0.5f);
                if (DistanceALaChaussee(g, p) <= 0.3f)
                {
                    g.bordDeRoute = p;
                    break;
                }
            }
            // Le poulailler près du bord côté route, l'entrée (son côté -Z) tournée vers la route.
            g.poulailler = g.devant + g.avant * (RetraitPoulailler + taillePoulailler.y / 2f);
            g.entreePoulailler = g.poulailler - g.avant * (taillePoulailler.y / 2f);
            return g;
        }

        // Le chemin de terre : de la route à l'entrée du poulailler, en tronçons de 2 m posés sur le sol (une bande droite
        // flotterait ou s'enterrerait sur une pente).
        static Transform PoserCheminTonTerrain(Materiaux m, GeometrieTonTerrain g, Transform parent, Vector3 fin)
        {
            var anciens = GameObject.Find(NomCheminTonTerrain);
            if (anciens) Undo.DestroyObjectImmediate(anciens);
            var chemin = new GameObject(NomCheminTonTerrain).transform;
            if (parent) chemin.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(chemin.gameObject, "Ton terrain : chemin d'entrée");
            Vector3 debut = g.bordDeRoute;
            Vector3 sens = Horizontal(fin - debut).normalized;
            float longueur = Vector3.Distance(Horizontal(debut), Horizontal(fin));
            int troncons = Mathf.Max(1, Mathf.CeilToInt(longueur / 2f));
            float pas = longueur / troncons;
            for (int i = 0; i < troncons; i++)
            {
                Vector3 milieu = Vector3.Lerp(debut, fin, (i + 0.5f) / troncons);
                milieu.y = TrajetVoiture.HauteurSol(milieu, milieu.y);
                var bande = Bloc(PrimitiveType.Cube, "Chemin", chemin, chemin.InverseTransformPoint(milieu), new Vector3(LargeurCheminTonTerrain, 0.06f, pas + 0.15f), m.terre, false);
                bande.transform.rotation = Quaternion.LookRotation(sens);
            }
            return chemin;
        }

        // La clôture du terrain : seulement son composant (ClotureTerrain), lié aux piquets et au matériau blanc. Les poteaux et les lisses
        // sont construits à l'achat du terrain, à la place exacte de chaque piquet (voir ClotureTerrain), avec ses réglages de forme.
        static ClotureTerrain PoserClotureTonTerrain(Transform racinePiquets, Transform parent)
        {
            var anciens = GameObject.Find("Cloture du terrain");
            if (anciens) Undo.DestroyObjectImmediate(anciens);
            var groupe = new GameObject("Cloture du terrain").transform;
            if (parent) groupe.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(groupe.gameObject, "Ton terrain : clôture");
            var cloture = groupe.gameObject.AddComponent<ClotureTerrain>();
            Lier(cloture, "piquets", racinePiquets.gameObject);
            Lier(cloture, "materiau", MateriauExistant("ClotureBlanche", new Color(0.95f, 0.95f, 0.93f)));
            return cloture;
        }

        // Le PORTAIL de Ton terrain (2026-11-17, Benjamin : « ajoute les clôtures du terrain au joueur avec une barrière ») : dans l'ouverture
        // du chemin d'entrée (milieu du côté route, repère des piquets), deux grands poteaux sombres et la barrière de pâturage (prefab
        // Barriere, comme chez Stanley), caché jusqu'à ce que le terrain soit donné (ClotureTerrain le montre et relie ses poteaux aux
        // piquets voisins). Remplacé s'il existe (rien d'autre ne bouge).
        const string NomPortailTonTerrain = "Portail du terrain";

        static GameObject PoserPortailTonTerrain(Transform racinePiquets, ClotureTerrain cloture)
        {
            var ancien = GameObject.Find(NomPortailTonTerrain);
            if (ancien) Undo.DestroyObjectImmediate(ancien);
            var portail = new GameObject(NomPortailTonTerrain).transform;
            if (cloture && cloture.transform.parent) portail.SetParent(cloture.transform.parent, false);
            // Dans l'OUVERTURE de la clôture, d'après les piquets tels qu'on les VOIT (2026-11-17, Benjamin, capture : le portail était au
            // milieu du terrain : le bois des piquets est décalé de leur repère dans la scène) : le trou entre deux piquets voisins (dans
            // l'ordre du tour) trop éloignés pour être reliés, le plus proche du chemin d'entrée ; le portail au milieu, dans l'alignement.
            Vector3 milieu, sens;
            if (!OuvertureDesPiquets(racinePiquets, out milieu, out sens))
            {
                milieu = racinePiquets.TransformPoint(new Vector3(0f, 0f, -ProfondeurPetiteProprio / 2f));
                sens = racinePiquets.right;
                Debug.LogWarning("Ranch : portail de Ton terrain : pas d'ouverture trouvée entre les piquets : posé au milieu du côté route du repère (à vérifier).");
            }
            milieu.y = TerrainJeu.Principal ? TerrainJeu.Principal.SampleHeight(milieu) + TerrainJeu.Principal.transform.position.y : milieu.y;
            // l'axe X du portail le long de la clôture
            portail.SetPositionAndRotation(milieu, Quaternion.LookRotation(Vector3.Cross(sens, Vector3.up)));
            Undo.RegisterCreatedObjectUndo(portail.gameObject, "Ton terrain : portail");
            var bois = MateriauExistant("BoisSombre", new Color(0.33f, 0.21f, 0.12f));
            float demi = LargeurPortail / 2f;
            foreach (float x in new[] { -demi, demi })
                Bloc(PrimitiveType.Cube, "PoteauPortail", portail, new Vector3(x, 1.1f, 0f), new Vector3(0.25f, 2.2f, 0.25f), bois);
            // gonds sur le poteau de droite, battant vers la gauche (comme le portail de Stanley)
            AjouterBarriereOuverture(portail, new Vector3(demi, 0f, 0f), Vector3.right);
            if (cloture) Lier(cloture, "portail", portail.gameObject);
            return portail.gameObject;
        }

        // Le pied visible d'un piquet (son bois), comme ClotureTerrain.
        static Vector3 PiedVisible(Transform piquet)
        {
            var bois = piquet.Find("Bois");
            return bois ? bois.position - Vector3.up * (bois.lossyScale.y * 0.5f) : piquet.position;
        }

        // L'ouverture de la clôture : parmi les paires de piquets voisins (ordre du tour, comme la clôture) écartés de plus de 6 m (pas
        // reliés), celle dont le milieu est le plus proche du chemin d'entrée (sinon la plus large). « sens » : de l'un à l'autre, à plat.
        static bool OuvertureDesPiquets(Transform racinePiquets, out Vector3 milieu, out Vector3 sens)
        {
            milieu = Vector3.zero;
            sens = Vector3.right;
            var pieds = new System.Collections.Generic.List<Vector3>();
            foreach (Transform p in racinePiquets)
                if (p.name == "Piquet") pieds.Add(PiedVisible(p));
            if (pieds.Count < 3) return false;
            var chemin = GameObject.Find(NomCheminTonTerrain);
            float meilleur = float.MaxValue;
            bool trouve = false;
            for (int k = 0; k < pieds.Count; k++)
            {
                Vector3 a = pieds[k], b = pieds[(k + 1) % pieds.Count];
                Vector3 ab = Vector3.ProjectOnPlane(b - a, Vector3.up);
                if (ab.magnitude <= 6f) continue;
                Vector3 m = (a + b) / 2f;
                float note = chemin ? Vector3.ProjectOnPlane(PlusProcheDuChemin(chemin.transform, m) - m, Vector3.up).magnitude : -ab.magnitude;
                if (note < meilleur) { meilleur = note; milieu = m; sens = ab.normalized; trouve = true; }
            }
            return trouve;
        }

        // Le point du chemin d'entrée (ses tronçons) le plus proche de « point ».
        static Vector3 PlusProcheDuChemin(Transform chemin, Vector3 point)
        {
            Vector3 meilleur = chemin.position;
            float d = float.MaxValue;
            foreach (var r in chemin.GetComponentsInChildren<Renderer>())
            {
                Vector3 q = r.bounds.ClosestPoint(point);
                float e = Vector3.ProjectOnPlane(q - point, Vector3.up).sqrMagnitude;
                if (e < d) { d = e; meilleur = q; }
            }
            return meilleur;
        }

        // Pose (ou refait) le portail de Ton terrain sur la carte ouverte, sans toucher au reste de la propriété.
        [OutilRanch("Ranch/Carte/Ton terrain : portail de la clôture (carte ouverte)")]
        static void PortailTonTerrain()
        {
            var piquets = GameObject.Find("Piquets " + TonTerrainCarte.nom);
            var cloture = Object.FindAnyObjectByType<ClotureTerrain>(FindObjectsInactive.Include);
            if (!piquets || !cloture)
            {
                Debug.LogWarning("Ranch : pas de « Piquets Ton terrain » ou de clôture du terrain dans la scène ouverte : rien n'est posé.");
                return;
            }
            var portail = PoserPortailTonTerrain(piquets.transform, cloture);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = portail;
            Debug.Log("Ranch : portail de Ton terrain posé dans l'ouverture du chemin (caché jusqu'à ce que Stanley donne le terrain ; déplaçable dans " +
                      "la vue Scene). Enregistre la scène (Ctrl+S), puis « Construire le tutoriel ».", portail);
        }

        // La clôture de Ton terrain POSÉE SUR LA CARTE (2026-11-17, Benjamin : « mets les clôtures du terrain ») : poteaux et lisses sur les
        // piquets tels qu'ils sont, le portail (posé s'il manque), les piquets cachés (terrain clôturé = plus de piquets). En jeu, elle est
        // déjà là. Relançable (sur des piquets déplacés : elle suit). Ctrl+Z annule.
        [OutilRanch("Ranch/Carte/Ton terrain : la clôture sur la carte (carte ouverte)")]
        static void ClotureTonTerrainSurLaCarte()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Ranch : quitte le Play d'abord."); return; }
            var piquets = GameObject.Find("Piquets " + TonTerrainCarte.nom);
            var cloture = Object.FindAnyObjectByType<ClotureTerrain>(FindObjectsInactive.Include);
            if (!piquets || !cloture)
            {
                Debug.LogWarning("Ranch : pas de « Piquets Ton terrain » ou de clôture du terrain dans la scène ouverte : rien n'est posé.");
                return;
            }
            // le portail est toujours reposé dans l'ouverture des piquets visibles (un ancien, mal placé, est remplacé)
            PoserPortailTonTerrain(piquets.transform, cloture);
            var portail = new SerializedObject(cloture).FindProperty("portail").objectReferenceValue as GameObject;
            Undo.RegisterFullObjectHierarchyUndo(piquets, "Ton terrain : clôture sur la carte");
            if (portail) Undo.RegisterFullObjectHierarchyUndo(portail, "Ton terrain : clôture sur la carte");
            Undo.RecordObject(cloture, "Ton terrain : clôture sur la carte");
            var crees = cloture.ConstruireDansLaCarte();
            foreach (var objet in crees) Undo.RegisterCreatedObjectUndo(objet, "Ton terrain : clôture sur la carte");
            EditorUtility.SetDirty(cloture);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = portail ? portail : cloture.gameObject;
            Debug.Log($"Ranch : clôture de Ton terrain posée sur la carte ({crees.Count} sections, portail, piquets cachés). Enregistre la scène (Ctrl+S), " +
                      "puis « Construire le tutoriel ».", cloture);
        }

        // Menu « Ton terrain : clôture sur les piquets » : ne refait QUE la clôture, sur les piquets tels qu'ils sont maintenant (rien d'autre ne bouge).
        public static void CloturerSurLesPiquets()
        {
            var piquets = GameObject.Find("Piquets " + TonTerrainCarte.nom);
            if (!piquets)
            {
                Debug.LogWarning("Ranch : pas de « Piquets Ton terrain » dans la scène : lance d'abord « Ranch > Mettre à jour la carte ouverte ».");
                return;
            }
            var ancienne = GameObject.Find("Cloture du terrain");
            Transform parent = ancienne ? ancienne.transform.parent : piquets.transform.parent;
            var cloture = PoserClotureTonTerrain(piquets.transform, parent);
            var pancarte = Object.FindAnyObjectByType<PanneauTerrain>(FindObjectsInactive.Include);
            if (pancarte) Lier(pancarte, "cloture", cloture);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"Ranch : clôture liée aux {piquets.transform.childCount} piquets (elle se construit sur eux à l'achat du terrain). (Enregistre la scène.)", cloture);
        }

        // Pour les autres commandes (la suite du tutoriel…) : une propriété déjà posée n'est PAS redessinée (elle ne change pas à chaque
        // migration) ; on ne fait que relier la clôture à la pancarte. Si elle n'a jamais été posée, on la pose.
        static void CompleterTonTerrain()
        {
            var piquets = GameObject.Find("Piquets " + TonTerrainCarte.nom);
            var cloture = GameObject.Find("Cloture du terrain");
            if (!piquets || !cloture || !GameObject.Find(NomCheminTonTerrain))
            {
                RefaireTonTerrain();
                return;
            }
            var pancarte = Object.FindAnyObjectByType<PanneauTerrain>(FindObjectsInactive.Include);
            var composant = cloture.GetComponent<ClotureTerrain>();
            if (pancarte && composant) Lier(pancarte, "cloture", composant);
            if (composant) Lier(composant, "piquets", piquets);
            Debug.Log("Ranch : la petite propriété est déjà posée, elle n'est pas redessinée (pour la refaire : « Ranch > Carte > Ton terrain : tout remettre à la place calculée »).");
        }

        // Menu « Ton terrain : tout remettre à la place calculée » : comme « refaire la petite propriété », mais le poulailler, la source, la pancarte et
        // le marchand reviennent aussi à leur place calculée, même si tu les avais déplacés (annulable avec Ctrl+Z).
        [OutilRanch("Ranch/Carte/Ton terrain : tout remettre à la place calculée (écrase mes déplacements)")]
        public static void ToutRemettreTonTerrain()
        {
            remettreTout = true;
            OublierEmplacementsGardes();
            try { RefaireTonTerrain(); }
            finally { remettreTout = false; }
        }

        public static void RefaireTonTerrain()
        {
            var repere = GameObject.Find(ArriveeApresTutoriel.NomRepere);
            if (!repere)
            {
                Debug.LogWarning($"Ranch : pas de repère « {ArriveeApresTutoriel.NomRepere} » : ouvre la carte principale et lance d'abord « Ranch > Mettre à jour la carte ouverte ».");
                return;
            }
            var m = CreerMateriaux();
            var anciens = GameObject.Find("Piquets " + TonTerrainCarte.nom);
            Transform parent = anciens ? anciens.transform.parent : null;
            var g = CalculerTonTerrain(repere.transform, Poulaillers[0].taille);

            // Les piquets : le rectangle aligné sur la route, une ouverture devant le chemin d'entrée.
            if (anciens) Undo.DestroyObjectImmediate(anciens);
            var racine = new GameObject("Piquets " + TonTerrainCarte.nom).transform;
            if (parent) racine.SetParent(parent, false);
            racine.SetPositionAndRotation(g.centre, Quaternion.LookRotation(g.avant));
            Undo.RegisterCreatedObjectUndo(racine.gameObject, "Ton terrain : petite propriété");
            var bois = MateriauExistant("BoisRatelier", new Color(0.55f, 0.38f, 0.22f));
            var tete = MateriauExistant("PiquetJaune", new Color(0.95f, 0.75f, 0.12f));
            float x = LargeurPetiteProprio / 2f, z = ProfondeurPetiteProprio / 2f;
            var coins = new[] { new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z), new Vector3(x, 0f, z), new Vector3(-x, 0f, z) };
            int poses = 0;
            for (int c = 0; c < 4; c++)
            {
                Vector3 a = coins[c], b = coins[(c + 1) % 4];
                int nombre = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, b) / EspacePiquets));
                for (int i = 0; i < nombre; i++)
                {
                    Vector3 local = Vector3.Lerp(a, b, i / (float)nombre), monde = racine.TransformPoint(local);
                    // Pas de piquet sur une route (ni sur son trottoir), ni dans l'ouverture du chemin d'entrée.
                    if (SurUneRouteKit(monde)) continue;
                    if (c == 0 && Mathf.Abs(local.x) < LargeurCheminTonTerrain / 2f + 1.2f) continue;
                    PoserPiquet(racine, monde, bois, tete, true);
                    poses++;
                }
            }

            // La clôture, cachée : elle se forme quand le terrain est acheté (PanneauTerrain), à la place des piquets.
            var cloture = PoserClotureTonTerrain(racine, parent);
            PoserPortailTonTerrain(racine, cloture);
            // posée sur la carte (2026-11-17, Benjamin : « mets les clôtures du terrain ») : Stanley donne le terrain dès le début
            foreach (var objet in cloture.ConstruireDansLaCarte()) Undo.RegisterCreatedObjectUndo(objet, "Ton terrain : clôture");
            var pancarteTerrain = Object.FindAnyObjectByType<PanneauTerrain>(FindObjectsInactive.Include);
            if (pancarteTerrain) Lier(pancarteTerrain, "cloture", cloture);
            string remis = ReplacerObjetsDeLaSuite(g);
            // Le chemin mène à l'entrée du poulailler là où il est vraiment (peut-être déplacé à la main).
            var poulaillerPose = GameObject.Find(NomPoulaillerTonTerrain);
            Vector3 entree = poulaillerPose ? poulaillerPose.transform.TransformPoint(new Vector3(0f, 0f, -Poulaillers[0].taille.y / 2f)) : g.entreePoulailler;
            PoserCheminTonTerrain(m, g, parent, entree);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"Ranch : petite propriété de {LargeurPetiteProprio:0} × {ProfondeurPetiteProprio:0} m alignée sur la route, {poses} piquets sur le sol " +
                      $"et un chemin d'entrée jusqu'au poulailler.{remis} (Enregistre la scène.)", racine);
        }

        // ───── Garder les emplacements que tu as mis ─────
        // « Ton terrain : garder mes emplacements » mémorise (EditorPrefs, par scène) le centre et le sens de la propriété (là où sont les piquets
        // maintenant) et fige le poulailler, la source et la pancarte : aucune commande ne les déplacera plus. « refaire la petite propriété »
        // redessine alors les piquets, la clôture et le chemin à CET endroit. Pour tout recalculer : « tout remettre à la place calculée ».

        // (les scènes sont dans Assets/Ranch/Scenes depuis le 2026-11-25 : les places mémorisées avant gardent leur clé)
        static string CheminPourCle => EditorSceneManager.GetActiveScene().path.Replace("Assets/Ranch/Scenes/", "Assets/Ranch/");
        static string CleGeometrieGardee => "Ranch.TonTerrain.Geometrie." + CheminPourCle;
        static string CleFige(string nom) => "Ranch.PlaceFigee." + CheminPourCle + "." + nom;

        static bool LireGeometrieGardee(out Vector3 centre, out Vector3 avant)
        {
            centre = avant = Vector3.zero;
            var morceaux = EditorPrefs.GetString(CleGeometrieGardee, "").Split(';');
            if (morceaux.Length != 6) return false;
            var invariant = System.Globalization.CultureInfo.InvariantCulture;
            var v = new float[6];
            for (int i = 0; i < 6; i++)
                if (!float.TryParse(morceaux[i], System.Globalization.NumberStyles.Float, invariant, out v[i])) return false;
            centre = new Vector3(v[0], v[1], v[2]);
            avant = new Vector3(v[3], 0f, v[5]);
            if (avant.sqrMagnitude < 0.01f) return false;
            avant.Normalize();
            return true;
        }

        static void OublierEmplacementsGardes()
        {
            EditorPrefs.DeleteKey(CleGeometrieGardee);
            foreach (var nom in new[] { "poulailler", "source", "pancarte" }) EditorPrefs.DeleteKey(CleFige(nom));
        }

        // La source de la propriété (le dessus de ses objets) : la plus proche du poulailler, à moins de 60 m de « centre ».
        static GameObject TrouverSourceDeLaPropriete(GameObject poulailler, Vector3 centre)
        {
            if (!poulailler) return null;
            Source source = null;
            foreach (var s in Object.FindObjectsByType<Source>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!source || Vector3.Distance(s.transform.position, poulailler.transform.position) < Vector3.Distance(source.transform.position, poulailler.transform.position))
                    source = s;
            if (!source || Vector3.Distance(source.transform.position, centre) >= 60f) return null;
            return RacineDeSource(source.transform).gameObject;
        }

        [OutilRanch("Ranch/Carte/Ton terrain : garder mes emplacements")]
        public static void GarderEmplacementsTonTerrain()
        {
            var piquets = GameObject.Find("Piquets " + TonTerrainCarte.nom);
            if (!piquets)
            {
                Debug.LogWarning("Ranch : pas de « Piquets Ton terrain » dans la scène : lance d'abord « Ranch > Mettre à jour la carte ouverte ».");
                return;
            }
            // Le centre et le sens de la propriété : ceux des piquets tels que tu les as mis (le devant de la propriété = -Z des piquets).
            Vector3 centre = piquets.transform.position, avant = Horizontal(piquets.transform.forward).normalized;
            var invariant = System.Globalization.CultureInfo.InvariantCulture;
            EditorPrefs.SetString(CleGeometrieGardee, string.Join(";",
                centre.x.ToString("R", invariant), centre.y.ToString("R", invariant), centre.z.ToString("R", invariant),
                avant.x.ToString("R", invariant), "0", avant.z.ToString("R", invariant)));
            var poulailler = GameObject.Find(NomPoulaillerTonTerrain);
            var gardes = new System.Collections.Generic.List<string>();
            void Figer(GameObject objet, string nom)
            {
                if (!objet) return;
                EditorPrefs.SetInt(CleFige(nom), 1);
                NoterPlaceCalculee(nom, objet.transform.position);
                gardes.Add(nom);
            }
            Figer(poulailler, "poulailler");
            Figer(TrouverSourceDeLaPropriete(poulailler, centre), "source");
            Figer(GameObject.Find(NomPanneauTonTerrain), "pancarte");
            Debug.Log($"Ranch : emplacements gardés : la propriété (centre et sens des piquets){(gardes.Count > 0 ? ", " + string.Join(", ", gardes) : "")}. " +
                      "Aucune migration ne les déplacera plus (« Mettre à jour la carte ouverte » redessine à cet endroit). Pour tout recalculer : « tout remettre à la place calculée ».");
        }

        // ───── Ne jamais défaire ce que tu as déplacé à la main ─────
        // Chaque objet posé par ces commandes garde en mémoire (EditorPrefs, par scène) l'endroit où il a été posé. À la commande
        // suivante, un objet qui est toujours là est remis à sa place calculée ; un objet que tu as déplacé n'est pas touché.
        static string ClePlaceCalculee(string nom) => "Ranch.PlaceCalculee." + CheminPourCle + "." + nom;

        static void NoterPlaceCalculee(string nom, Vector3 position) =>
            EditorPrefs.SetString(ClePlaceCalculee(nom), string.Join(";",
                position.x.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
                position.y.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
                position.z.ToString("R", System.Globalization.CultureInfo.InvariantCulture)));

        // Vrai si on a noté une place pour cet objet (« connu ») ; « inchange » dit s'il y est toujours.
        static bool PlaceCalculeeConnue(string nom, Vector3 actuelle, out bool inchange)
        {
            inchange = false;
            string texte = EditorPrefs.GetString(ClePlaceCalculee(nom), "");
            var morceaux = texte.Split(';');
            if (morceaux.Length != 3) return false;
            var invariant = System.Globalization.CultureInfo.InvariantCulture;
            if (!float.TryParse(morceaux[0], System.Globalization.NumberStyles.Float, invariant, out float x)
                || !float.TryParse(morceaux[1], System.Globalization.NumberStyles.Float, invariant, out float y)
                || !float.TryParse(morceaux[2], System.Globalization.NumberStyles.Float, invariant, out float z)) return false;
            inchange = Vector3.Distance(actuelle, new Vector3(x, y, z)) < 0.05f;
            return true;
        }

        // Le poulailler, la source et la pancarte de la suite du tutoriel (s'ils existent) à leur place calculée,
        // SAUF ceux que tu as déplacés (ou posés avant que cette règle existe : on ne sait pas, on n'y touche pas).
        // Vrai : même ce que tu as déplacé est remis à sa place (commande « tout remettre à la place calculée »).
        static bool remettreTout;

        static string ReplacerObjetsDeLaSuite(GeometrieTonTerrain g)
        {
            var deplaces = new System.Collections.Generic.List<string>();
            var gardes = new System.Collections.Generic.List<string>();
            void Poser(GameObject objet, Vector3 position, Quaternion rotation, string nom)
            {
                if (!objet) return;
                // Gardé par « garder mes emplacements » : jamais déplacé (sauf « tout remettre à la place calculée »).
                if (!remettreTout && EditorPrefs.GetInt(CleFige(nom), 0) == 1)
                {
                    gardes.Add(nom);
                    return;
                }
                bool connue = PlaceCalculeeConnue(nom, objet.transform.position, out bool inchange);
                // Déplacé à la main, ou posé avant la mémoire des places : on n'y touche pas.
                if (!remettreTout && (!connue || !inchange))
                {
                    gardes.Add(nom);
                    return;
                }
                Undo.RecordObject(objet.transform, "Ton terrain : " + nom);
                position.y = TrajetVoiture.HauteurSol(position, position.y);
                objet.transform.SetPositionAndRotation(position, rotation);
                NoterPlaceCalculee(nom, objet.transform.position);
                deplaces.Add(nom);
            }

            // Le poulailler : l'entrée (son côté -Z) vers la route, c'est-à-dire +Z vers le fond de la propriété.
            var poulailler = GameObject.Find(NomPoulaillerTonTerrain);
            Poser(poulailler, g.poulailler, Quaternion.LookRotation(g.avant), "poulailler");
            // La source : dans le coin avant gauche, dedans.
            var racineSource = TrouverSourceDeLaPropriete(poulailler, g.centre);
            if (racineSource)
                Poser(racineSource, g.centre + g.cote * (-LargeurPetiteProprio / 2f + 2.5f) - g.avant * (ProfondeurPetiteProprio / 2f - 2.5f),
                    racineSource.transform.rotation, "source");
            // La pancarte, au bord côté route, côté droit, face à la route.
            Poser(GameObject.Find(NomPanneauTonTerrain), g.devant + g.cote * (LargeurPetiteProprio / 2f - 2f), Quaternion.LookRotation(-g.avant), "pancarte");
            string texte = deplaces.Count > 0 ? $" Remis à leur place : {string.Join(", ", deplaces)}." : "";
            if (gardes.Count > 0) texte += $" Pas touchés (déplacés par toi) : {string.Join(", ", gardes)}.";
            return texte;
        }

        // Toute la source : son décor est dans des objets au-dessus de celui qui porte le composant Source (on remonte tant que le parent
        // a « source » dans son nom).
        static Transform RacineDeSource(Transform source)
        {
            while (source.parent && source.parent.name.ToLowerInvariant().Contains("source")) source = source.parent;
            return source;
        }
    }
}
