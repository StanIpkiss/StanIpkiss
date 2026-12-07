using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LE PARC DE VENTE DES BÊTES sur la carte principale (2026-12-07, Benjamin : « pour poser l'enclos, mettre les bêtes, il n'y a pas
    // beaucoup de place ; il faut un terrain où il y a de la place, et qu'on puisse se garer ; là c'est en pleine rue ») : le pré au sud de
    // Beckwood, à l'est de la route du pont, entre la route du tour de la ville et la rivière ; LES DEUX acheteurs y vont.
    // Le parc lui-même : ConstructeurParcVente (refait « proprement » le même jour : « rien ne va, ce n'est pas un prototype »).
    // « Ranch > Migrations > Parc de vente des bêtes au sud de la ville (carte ouverte) », sur CartePrincipale, hors Play :
    //  - une copie de la scène ET du terrain d'abord ;
    //  - le bord sud du trottoir de la route du tour est mesuré (repris du premier parc s'il y en a un) ; l'entrée est mise dans l'axe du
    //    carrefour en T le plus proche (réseau routier) ;
    //  - ce qui occupe la place est DÉSACTIVÉ, pas supprimé, et listé ; une bête, un PNJ, un véhicule ou un grand morceau de paysage dans
    //    la place : rien n'est fait, la console dit quoi ;
    //  - le premier parc (le prototype) est retiré et l'herbe revient là où il l'avait enlevée (copiée de la copie de sécurité d'avant) ;
    //    arbres et herbe retirés sous le nouveau ;
    //  - le boucher et l'abattoir derrière le comptoir de leur commerce ; leurs enclos de vente (les leurs) contre la cour, barrière vers elle.
    // Relancée sur le parc propre : rien n'est touché. Ctrl+Z défait les objets (pas le terrain : il est dans la copie).
    public static partial class ConstructeurScene
    {
        // Le premier parc (le prototype du matin), dans le plan : pour lui rendre son herbe.
        static readonly Rect[] EmprisesPremierParc =
        {
            Rect.MinMaxRect(-62f, -20.5f, 62f, 0f), Rect.MinMaxRect(-59f, -29.5f, -47f, -20.5f), Rect.MinMaxRect(34f, -34.5f, 52f, -20.5f),
            Rect.MinMaxRect(-43.5f, -27.5f, -34.5f, -20.5f), Rect.MinMaxRect(20.5f, -27.5f, 29.5f, -20.5f),
        };

        [OutilRanch("Ranch/Migrations/Parc de vente des bêtes au sud de la ville (carte ouverte)")]
        public static void PoserParcVenteBetes() => PoserParcVente();

        // Rend vrai si le parc propre est là (déjà posé, ou posé maintenant).
        internal static bool PoserParcVente()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Parc de vente : sortir du mode Play d'abord."); return false; }
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "CartePrincipale") { Debug.LogError("Parc de vente : ouvrir la scène CartePrincipale d'abord."); return false; }
            var ancien = GameObject.Find(EssaiParcVente.NomParc);
            if (ancien && ancien.transform.Find($"{NomCourParc}/{NomDebutRouteParc}")) { Debug.Log("Parc de vente : déjà posé, rien n'est touché.", ancien); return true; }
            bool ancienPrototype = ancien && !ancien.transform.Find(NomCourParc);   // le tout premier (blocs) : son herbe est à rendre
            var terrain = TerrainJeu.Principal;
            if (!terrain) { Debug.LogError("Parc de vente : pas de terrain principal (TerrainJeu.Principal) dans la scène."); return false; }
            var boucher = PlusProcheDeLaVilleParc(Object.FindObjectsByType<Boucher>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            var abattoir = PlusProcheDeLaVilleParc(Object.FindObjectsByType<Abattoir>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            if (!boucher || !abattoir) { Debug.LogError($"Parc de vente : il manque {(boucher ? "" : "le boucher ")}{(abattoir ? "" : "l'abattoir")} dans la scène : rien n'est touché."); return false; }
            var pnjBoucher = RacineDuPnjParc(boucher);
            var pnjAbattoir = RacineDuPnjParc(abattoir);
            // leurs enclos de vente (à moins de 50 m d'eux), trouvés AVANT de les déplacer
            var enclosBoucher = EnclosPresParc(boucher.transform.position);
            var enclosAbattoir = EnclosPresParc(abattoir.transform.position);
            if (enclosAbattoir == enclosBoucher) enclosAbattoir = null;

            // le repère : le bord du trottoir de la route du tour (celui du premier parc s'il y en a un) ; l'entrée en face du carrefour
            Physics.SyncTransforms();
            var routes = GameObject.Find("Routes");
            string mesureBord;
            float bord;
            if (ancien) { bord = ancien.transform.position.z; mesureBord = $"bord du trottoir repris du premier parc (z {bord:0.0})"; }
            else bord = BordSudDeLaRouteParc(routes ? routes.transform : null, out mesureBord);
            var origine = new Vector3(XParcVente, 0f, bord);
            EntreeParc(origine, out float xEntree, out Vector2 debutRoute, out string mesureEntree);
            var emprises = EmprisesParc().Append((quoi: "la route de l'entrée", r: RectPlan(xEntree - DemiEntreeParc, xEntree + DemiEntreeParc, 0f, ZPelouseParc))).Select(e => (e.quoi, Rect.MinMaxRect(e.r.xMin + origine.x, e.r.yMin + origine.z, e.r.xMax + origine.x, e.r.yMax + origine.z))).ToList();

            // ce qui occupe la place
            var garder = new List<Transform> { pnjBoucher.transform, pnjAbattoir.transform };
            if (routes) garder.Add(routes.transform);
            if (ancien) garder.Add(ancien.transform);
            if (enclosBoucher) garder.Add(enclosBoucher.transform);
            if (enclosAbattoir) garder.Add(enclosAbattoir.transform);
            var occupants = new Dictionary<GameObject, string>();
            var bloquants = new List<string>();
            foreach (var rendu in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (rendu is ParticleSystemRenderer || rendu is TrailRenderer || rendu is LineRenderer) continue;
                if (garder.Any(g => rendu.transform.IsChildOf(g))) continue;
                var b = rendu.bounds;
                var r = new Rect(b.min.x, b.min.z, b.size.x, b.size.z);
                string ou = emprises.FirstOrDefault(e => e.Item2.Overlaps(r)).quoi;
                if (ou == null) continue;
                if (b.min.y > TerrainJeu.Sol(b.center, b.center.y) + 4f) continue;   // en l'air (un fil, un nuage)
                if (b.size.x > 40f || b.size.z > 40f)
                {
                    // un grand morceau de paysage (la rivière, une route, un champ) : sa boîte recouvre le pré sans qu'il y soit ; on regarde
                    // ses vrais sommets. Dans la place : on ne le cache pas (rien n'est fait) ; à côté : il ne gêne pas.
                    string dedans = SommetDansParc(rendu, emprises);
                    if (dedans != null) bloquants.Add($"« {CheminParc(rendu.transform)} » ({b.size.x:0} × {b.size.z:0} m, trop grand pour le cacher) passe dans {dedans}");
                    continue;
                }
                var objet = ObjetAEnleverParc(rendu.gameObject, garder);
                if (occupants.ContainsKey(objet)) continue;
                if (objet.GetComponentInChildren<Animal>(true) || objet.GetComponentInChildren<Vehicule>(true) || objet.GetComponentInChildren<Joueur>(true)
                    || objet.GetComponentInChildren<Acheteur>(true) || objet.GetComponentInChildren<VendeurMenu>(true)
                    || objet.GetComponentsInChildren<MonoBehaviour>(true).Any(m => m && m.GetType().Name.Contains("Pnj")))
                    bloquants.Add($"« {CheminParc(objet.transform)} » (une bête, un PNJ ou un véhicule) dans {ou}");
                else occupants[objet] = ou;
            }
            if (bloquants.Count > 0)
            {
                Debug.LogError($"Parc de vente : rien n'est touché, la place est prise par : {string.Join(" ; ", bloquants)}. Dis-moi quoi en faire.");
                return false;
            }

            if (scene.isDirty && !EditorUtility.DisplayDialog("Parc de vente des bêtes",
                    "La scène a des changements pas enregistrés. La copie de sécurité prend le fichier enregistré : continuer quand même ?", "Continuer", "Annuler")) return false;
            string copie = SauvegardeAvant.Faire("parc-vente-propre", scene.path, AssetDatabase.GetAssetPath(terrain.terrainData));
            if (copie == null) { Debug.LogError("Parc de vente : la copie de sécurité a échoué : rien n'est touché."); return false; }

            Undo.SetCurrentGroupName("Parc de vente des bêtes");
            int groupe = Undo.GetCurrentGroup();
            var bilan = new List<string> { mesureBord, mesureEntree };

            // 1. le premier parc retiré, son herbe rendue ; ce qui occupait la place désactivé ; herbe et arbres retirés sous le nouveau
            if (ancien)
            {
                Undo.DestroyObjectImmediate(ancien);
                if (ancienPrototype)
                {
                    int rendues = RendreHerbeParc(terrain, EmprisesPremierParc.Select(e => Rect.MinMaxRect(e.xMin + origine.x, e.yMin + origine.z, e.xMax + origine.x, e.yMax + origine.z)), out string source);
                    bilan.Add(rendues >= 0 ? $"premier parc retiré, son herbe rendue ({rendues} cases, depuis {source})" : "premier parc retiré ; son herbe n'a PAS pu être rendue (copie d'avant introuvable)");
                }
                else bilan.Add("parc précédent retiré (refait avec la route et les textures du pack)");
            }
            foreach (var o in occupants)
            {
                Undo.RecordObject(o.Key, "Parc de vente");
                o.Key.SetActive(false);
            }
            if (occupants.Count > 0) bilan.Add($"désactivés (pas supprimés) : {string.Join(", ", occupants.Select(o => $"« {CheminParc(o.Key.transform)} » ({o.Value})"))}");
            int arbres = RetirerArbresParc(terrain, emprises.Select(e => e.Item2));
            int herbe = RetirerHerbeParc(terrain, emprises.Select(e => e.Item2));
            bilan.Add($"{arbres} arbre(s) du terrain et {herbe} case(s) d'herbe retirés sous le parc");

            // 2. le parc
            var racine = new GameObject(EssaiParcVente.NomParc).transform;
            racine.position = new Vector3(origine.x, TerrainJeu.Sol(origine, 0f), origine.z);
            var (placeBoucher, placeAbattoir) = ConstruireParcVente(racine, origine, xEntree, debutRoute);
            Undo.RegisterCreatedObjectUndo(racine.gameObject, "Parc de vente");

            // 3. les acheteurs derrière leur comptoir
            foreach (var (pnj, place, nom) in new[] { (pnjBoucher, placeBoucher, "le boucher"), (pnjAbattoir, placeAbattoir, "l'abattoir") })
            {
                if (!place) { bilan.Add($"{nom} : PAS de comptoir trouvé dans son commerce, laissé où il était"); continue; }
                Vector3 avant = pnj.transform.position;
                Undo.RecordObject(pnj.transform, "Parc de vente");
                pnj.transform.SetPositionAndRotation(place.position, place.rotation);
                bilan.Add($"{nom} ({pnj.name}) derrière son comptoir, de ({avant.x:0}, {avant.z:0}) à ({place.position.x:0}, {place.position.z:0})");
            }

            // 4. leurs enclos de vente, contre la cour, la barrière (côté -Z de l'enclos) vers elle
            var prefabEnclos = TrouverPrefab(PrefabEnclosVente);
            foreach (var (enclos, x, nom) in new[] { (enclosBoucher, XEnclosBoucherParc, "du boucher"), (enclosAbattoir, XEnclosAbattoirParc, "de l'abattoir") })
            {
                var p = PointPlanParc(origine, new Vector2(x, ZCourParc - ProfondeurEnclosParc / 2f));
                Transform t;
                if (enclos)
                {
                    t = enclos.transform;
                    Undo.RecordObject(t, "Parc de vente");
                    bilan.Add($"enclos {nom} déplacé");
                }
                else
                {
                    if (!prefabEnclos) { bilan.Add($"PAS d'enclos {nom} (prefab {PrefabEnclosVente} introuvable)"); continue; }
                    t = ((GameObject)PrefabUtility.InstantiatePrefab(prefabEnclos, scene)).transform;
                    t.name = $"Enclos de vente {nom}";
                    t.SetParent(racine, true);
                    Undo.RegisterCreatedObjectUndo(t.gameObject, "Parc de vente");
                    bilan.Add($"enclos {nom} neuf (il n'en avait pas)");
                }
                t.SetPositionAndRotation(p, Quaternion.Euler(0f, 180f, 0f));
            }
            // chaque acheteur voit bien SON enclos (le plus proche, à moins de 50 m)
            Physics.SyncTransforms();
            foreach (var (a, nom) in new (Acheteur, string)[] { (boucher, "boucher"), (abattoir, "abattoir") })
            {
                var e = EnclosPresParc(a.transform.position);
                bilan.Add(e ? $"{nom} : son enclos à {Vector3.Distance(e.transform.position, a.transform.position):0} m" : $"{nom} : AUCUN enclos à moins de 50 m !");
            }

            // 5. la route de l'entrée : posée par le générateur des routes du pack (il lit ses deux bouts dans la cour), comme toutes les
            // autres ; puis le réseau routier des PNJ refait (le carrefour a une branche de plus)
            RefaireRoutesKit();
            var routesRefaites = GameObject.Find("Routes");
            bilan.Add(routesRefaites ? "routes du pack refaites, avec l'entrée du parc" : "les routes n'ont PAS pu être refaites (voir la console) : l'entrée du parc manque");
            GenererReseauRoutier();
            bilan.Add("réseau routier des PNJ regénéré");

            Undo.CollapseUndoOperations(groupe);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = racine.gameObject;
            if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.Frame(new Bounds(racine.position + new Vector3(0f, 0f, -22f), new Vector3(110f, 20f, 50f)), false);
            Debug.Log($"Ranch : parc de vente des bêtes posé au sud de la ville : {string.Join(" ; ", bilan)}. Copie d'avant (scène et terrain) : {copie}. " +
                      "Ctrl+Z défait les objets (le terrain : dans la copie) ; enregistre la scène (Ctrl+S) pour garder.", racine);
            return true;
        }

        // 2026-12-07 : refaire les routes avait remis le vieux bout en impasse de 2nd Avenue ((570, 598) → (640, 640) du plan), qui
        // n'était plus dans la scène : il traversait le parc en diagonale. Retiré du tracé (RoutesCarte) ; ici : les routes et le réseau
        // des PNJ refaits, et l'herbe que la diagonale avait effacée rendue, hors du parc et des routes.
        [OutilRanch("Ranch/Migrations/Parc de vente : réparer la route (la diagonale retirée)")]
        static void ReparerRouteParcVente()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Route du parc : sortir du mode Play d'abord."); return; }
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "CartePrincipale") { Debug.LogError("Route du parc : ouvrir la scène CartePrincipale d'abord."); return; }
            var parc = GameObject.Find(EssaiParcVente.NomParc);
            var fin = parc ? parc.transform.Find($"{NomCourParc}/{NomFinRouteParc}") : null;
            if (!fin) { Debug.LogError("Route du parc : le parc de vente (avec sa route d'entrée) n'est pas dans la scène : lance d'abord le TOUT LANCER du parc."); return; }
            var terrain = TerrainJeu.Principal;
            if (!terrain) { Debug.LogError("Route du parc : pas de terrain principal dans la scène."); return; }
            if (scene.isDirty && !EditorUtility.DisplayDialog("Réparer la route du parc",
                    "La scène a des changements pas enregistrés. La copie de sécurité prend le fichier enregistré : continuer quand même ?", "Continuer", "Annuler")) return;
            string copie = SauvegardeAvant.Faire("route-parc-vente", scene.path, AssetDatabase.GetAssetPath(terrain.terrainData));
            if (copie == null) { Debug.LogError("Route du parc : la copie de sécurité a échoué : rien n'est touché."); return; }

            RefaireRoutesKit();
            if (!GameObject.Find("Routes")) { Debug.LogError($"Route du parc : les routes n'ont pas pu être refaites (voir la console). Copie d'avant : {copie}."); return; }
            GenererReseauRoutier();

            // l'herbe : dans un couloir de 10 m autour de l'ancienne diagonale (prolongée de 8 m après son bout), sauf sous le parc, sous la
            // route du tour (au nord du bord du trottoir) et sous la route de l'entrée
            var origine = new Vector3(XParcVente, 0f, parc.transform.position.z);
            float xEntree = fin.position.x - origine.x;
            var a = PlanVersScene(new Vector2(570f, 598f));
            var b = PlanVersScene(new Vector2(640f, 640f));
            b += (b - a).normalized * 8f;
            const float Couloir = 10f;
            var gardees = EmprisesParc().Select(e => e.r)
                .Append(RectPlan(xEntree - DemiEntreeParc - 1.5f, xEntree + DemiEntreeParc + 1.5f, 0f, ZPelouseParc - 1f))
                .Select(r => Rect.MinMaxRect(r.xMin + origine.x - 0.5f, r.yMin + origine.z - 0.5f, r.xMax + origine.x + 0.5f, r.yMax + origine.z + 0.5f)).ToList();
            var zone = Rect.MinMaxRect(Mathf.Min(a.x, b.x) - Couloir, Mathf.Min(a.y, b.y) - Couloir, Mathf.Max(a.x, b.x) + Couloir, Mathf.Max(a.y, b.y) + Couloir);
            int cases = RendreHerbeParc(terrain, new[] { zone }, out string source, p =>
            {
                if (p.y > origine.z - 0.5f) return false;
                if (gardees.Any(r => r.Contains(p))) return false;
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                return Vector2.Distance(p, a + t * ab) <= Couloir;
            });

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"Ranch : route du parc de vente réparée : la diagonale (vieux bout de 2nd Avenue) retirée, routes du pack et réseau des PNJ refaits ; " +
                      (cases >= 0 ? $"herbe rendue le long de l'ancienne diagonale ({cases} cases, depuis {source})" : "herbe PAS rendue (copie d'avant le parc introuvable)") +
                      $". Copie d'avant (scène et terrain) : {copie}. Enregistre la scène (Ctrl+S).", parc);
        }

        // L'entrée : dans l'axe du carrefour en T de la route du tour le plus proche (réseau routier), sinon au milieu ; la route de
        // l'entrée part du milieu de ce carrefour (il devient un carrefour à quatre branches), sinon de l'axe de la route en face.
        static void EntreeParc(Vector3 origine, out float xEntree, out Vector2 debutRoute, out string mesure)
        {
            xEntree = 0f;
            debutRoute = new Vector2(origine.x, origine.z + 4f);
            var reseau = ReseauRoutier.Charge;
            if (!reseau) { mesure = "pas de réseau routier : entrée au milieu, route depuis 4 m au nord du bord"; return; }
            var noeud = reseau.noeuds.Where(n => n.troncons.Count >= 3 && Mathf.Abs(n.position.x - origine.x) < 40f && n.position.z > origine.z && n.position.z < origine.z + 20f)
                                     .OrderBy(n => Mathf.Abs(n.position.x - origine.x)).FirstOrDefault();
            if (noeud != null)
            {
                xEntree = Mathf.Round((noeud.position.x - origine.x) * 2f) / 2f;
                debutRoute = new Vector2(noeud.position.x, noeud.position.z);
            }
            else if (reseau.PlusProche(origine + new Vector3(xEntree, 0f, 1f), out _, out _, out _, out Vector3 axe))
                debutRoute = new Vector2(origine.x + xEntree, axe.z);
            mesure = $"entrée {(noeud != null ? "en face du carrefour" : "au milieu (pas de carrefour trouvé)")} à x {origine.x + xEntree:0.0}, route depuis ({debutRoute.x:0.0}, {debutRoute.y:0.0})";
        }

        // Comme EnclosVente.Pres, hors Play (la liste des enclos ne se remplit qu'en jeu) : l'enclos actif le plus proche, à portée de l'acheteur.
        static EnclosVente EnclosPresParc(Vector3 position) =>
            Object.FindObjectsByType<EnclosVente>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(e => Vector3.Distance(e.transform.position, position) <= EnclosVente.PorteeAcheteur)
                .OrderBy(e => (e.transform.position - position).sqrMagnitude).FirstOrDefault();

        // L'acheteur de la ville (s'il y en a plusieurs : le plus près du centre de Beckwood).
        static T PlusProcheDeLaVilleParc<T>(T[] tous) where T : Component =>
            tous.Where(t => t).OrderBy(t => (t.transform.position - new Vector3(130f, 0f, -46f)).sqrMagnitude).FirstOrDefault();

        static GameObject RacineDuPnjParc(Component c)
        {
            // (jamais un groupe : si l'instance la plus haute est grande, une rue entière par exemple, la plus proche ; sinon l'objet lui-même)
            foreach (var r in new[] { PrefabUtility.GetOutermostPrefabInstanceRoot(c.gameObject), PrefabUtility.GetNearestPrefabInstanceRoot(c.gameObject) })
            {
                if (!r) continue;
                var b = BornesParc(r.transform);
                if (b.size.x < 6f && b.size.z < 6f) return r;
            }
            return c.gameObject;
        }

        // L'objet à cacher pour un rendu dans la place : son instance de prefab la plus haute, sinon l'objet lui-même (jamais un groupe).
        // Si cette instance est grande (plus de 40 m) ou contient un objet gardé : seulement l'objet du rendu.
        static GameObject ObjetAEnleverParc(GameObject o, List<Transform> garder)
        {
            var r = PrefabUtility.GetOutermostPrefabInstanceRoot(o);
            if (!r || r == o) return o;
            var tout = BornesParc(r.transform);
            if (tout.size.x > 40f || tout.size.z > 40f || garder.Any(g => g.IsChildOf(r.transform))) return o;
            return r;
        }

        // Un sommet de ce rendu (au sol, pas en l'air) tombe-t-il dans une emprise ? Rend laquelle, sinon null.
        // Un rendu sans maillage : compté dedans (prudence : rien n'est fait).
        static string SommetDansParc(Renderer rendu, List<(string quoi, Rect r)> emprises)
        {
            var filtre = rendu.GetComponent<MeshFilter>();
            var mesh = rendu is SkinnedMeshRenderer peau ? peau.sharedMesh : filtre ? filtre.sharedMesh : null;
            if (!mesh) return emprises[0].quoi;
            var monde = rendu.transform.localToWorldMatrix;
            foreach (var s in mesh.vertices)
            {
                var p = monde.MultiplyPoint3x4(s);
                var p2 = new Vector2(p.x, p.z);
                foreach (var e in emprises)
                    if (e.r.Contains(p2) && p.y < TerrainJeu.Sol(p, p.y) + 4f) return e.quoi;
            }
            return null;
        }

        static Bounds BornesParc(Transform t)
        {
            var rendus = t.GetComponentsInChildren<Renderer>();
            if (rendus.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = rendus[0].bounds;
            foreach (var r in rendus) b.Encapsulate(r.bounds);
            return b;
        }

        static string CheminParc(Transform t) => t.parent ? $"{CheminParc(t.parent)}/{t.name}" : t.name;

        // Le bord sud du trottoir de la route du tour, au milieu du pré : le rayon le plus au sud (de z -170 à -215) qui touche le groupe « Routes ».
        static float BordSudDeLaRouteParc(Transform routes, out string mesure)
        {
            const float ParDefaut = -197f;
            if (!routes) { mesure = $"pas de groupe « Routes » : bord de la route pris à z {ParDefaut}"; return ParDefaut; }
            float bord = float.NaN;
            foreach (float x in new[] { XParcVente - 40f, XParcVente, XParcVente + 40f })
                for (float z = -170f; z >= -215f; z -= 0.25f)
                    if (Physics.Raycast(new Vector3(x, 300f, z), Vector3.down, out var touche, 600f, ~0, QueryTriggerInteraction.Ignore)
                        && touche.collider.transform.IsChildOf(routes) && (float.IsNaN(bord) || z < bord))
                        bord = z;
            if (float.IsNaN(bord) || bord < -210f || bord > -185f)
            {
                mesure = $"bord de la route pas trouvé (rayons sur « Routes » : {(float.IsNaN(bord) ? "rien" : $"z {bord:0.0}")}) : pris à z {ParDefaut}";
                return ParDefaut;
            }
            mesure = $"bord sud de la route mesuré à z {bord:0.0}";
            return bord - 0.5f;
        }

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
    }
}
