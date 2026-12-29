using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA CARTE D'ESSAI DE LA LIVRAISON À PROTÉGER (Docs/LivraisonProtegee.md ; 2026-12-27, Benjamin : « une map avec des petites routes très simples, avec
    // quelques carrefours où je peux éviter des hommes de main ; pas énorme ; deux groupes des Hill ; destination l'abattoir »).
    // Assets/Ranch/Scenes/Essais/LivraisonProtegee.unity (générée : rien de Benjamin dedans) : 610 × 610 m, 16 carrefours tous les 150 m environ, quatre routes en moins
    // (100 m jusqu'au 10e essai : le trajet durait 50 s, les Hill n'avaient pas le temps de l'arrêter) ; le ranch en bas à gauche, l'abattoir en haut à droite. Des haies cachent les routes d'à côté ; un trou d'un côté de chacune :
    // on peut couper par les champs (ça secoue). Les Hill peuvent se poster à trois angles de chaque carrefour, ou s'embusquer
    // dans un trou de haie, au milieu d'une route ; une poubelle à chaque carrefour.
    // LA BOUCLE COMPLÈTE (« boucle ») : la même carte, avec un vrai pâturage au ranch, Sam et le vrai abattoir en ville (SceneEssaiBoucle.cs) ; sa scène à elle.
    // LE RANCH QUI GRANDIT (« grandir ») : la boucle, avec le ranch dans la forêt et le voisin à la place du pâturage (SceneEssaiRanchQuiGrandit.cs) ; sa scène aussi.
    public static partial class ConstructeurScene
    {
        const string CheminEssaiLivraison = "Assets/Ranch/Scenes/Essais/LivraisonProtegee.unity";
        const string CheminReglagesLivraison = "Assets/Ranch/ReglagesLivraison.asset";
        const int VersionLivraison = 3;   // à monter quand la scène générée change
        const float EcartCarrefours = 150f, DemiSolLivraison = EcartCarrefours * 1.5f + 80f, LargeurRouteLivraison = 9f;

        // Avec quoi John part : retenu d'un lancement à l'autre.
        public static void Choisir(bool arme, bool homme, int escorte, bool devant = false)
        {
            LivraisonProtegee.ArmeVoulue = arme;
            LivraisonProtegee.HommeVoulu = homme;
            LivraisonProtegee.EscorteVoulue = escorte;
            LivraisonProtegee.DevantVoulu = devant;
        }

        static void LancerLivraison(bool boucle)
        {
            string chemin = boucle ? CheminEssaiBoucle : CheminEssaiLivraison;
            if (Application.isPlaying && LivraisonProtegee.Actuelle && LivraisonProtegee.Actuelle.Boucle == boucle && !EssaiRanchQuiGrandit.Instance)
            {
                FenetreLivraison.Ouvrir();
                LivraisonProtegee.Actuelle.Recommencer();
                return;
            }
            if (ApresLePlay(() => LancerLivraison(boucle))) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(chemin)) EditorSceneManager.OpenScene(chemin);
            var dedans = Object.FindAnyObjectByType<LivraisonProtegee>();
            if ((!dedans || dedans.version != (boucle ? VersionBoucle : VersionLivraison) || !File.Exists(chemin)) && !ConstruireEssaiLivraison(boucle)) return;
            FenetreLivraison.Ouvrir();
            if (boucle) Debug.Log("Ranch : la boucle complète : Play. Va négocier avec Sam (en ville, au bout de la carte), reviens charger tes bêtes, amène-les à l'abattoir, puis retourne voir Sam. État : fenêtre « Livraison à protéger » ; journal Logs/Tests/livraison_protegee.txt.");
            else Debug.Log("Ranch : la livraison à protéger : Play. Tu es au volant, 4 bêtes dans la remorque : amène-les à l'abattoir. État : fenêtre « Livraison à protéger » ; journal Logs/Tests/livraison_protegee.txt.");
            EditorApplication.EnterPlaymode();
        }

        // Play appuyé directement dans une carte d'une version d'avant : elle se reconstruit, puis le Play repart.
        [InitializeOnLoadMethod]
        static void RefaireLivraisonAvantLePlay() => EditorApplication.playModeStateChanged += etat =>
        {
            if (etat != PlayModeStateChange.ExitingEditMode && etat != PlayModeStateChange.EnteredPlayMode) return;
            var dedans = Object.FindAnyObjectByType<LivraisonProtegee>();
            if (!dedans) return;
            string ici = dedans.gameObject.scene.path;
            bool boucle = ici == CheminEssaiBoucle, grandir = ici == CheminGrandir;
            if (dedans.version == (grandir ? VersionGrandir : boucle ? VersionBoucle : VersionLivraison) || (!boucle && !grandir && ici != CheminEssaiLivraison)) return;
            void Relancer() { if (grandir) LancerGrandir(0); else LancerLivraison(boucle); }
            Debug.Log("Ranch : cette carte d'essai date d'avant les derniers changements : elle se reconstruit, puis le Play repart.");
            if (etat == PlayModeStateChange.EnteredPlayMode) { ApresLePlay(Relancer); return; }
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += Relancer;
        };

        // Les réglages : un fichier créé une seule fois, jamais écrasé.
        public static ReglagesLivraison ReglagesDeLivraison()
        {
            var r = AssetDatabase.LoadAssetAtPath<ReglagesLivraison>(CheminReglagesLivraison);
            if (r) { VisagesDesHill(r); return r; }
            r = ScriptableObject.CreateInstance<ReglagesLivraison>();
            AssetDatabase.CreateAsset(r, CheminReglagesLivraison);
            VisagesDesHill(r);
            AssetDatabase.SaveAssets();
            return r;
        }

        // Qui sont les Hill de la livraison : les mêmes que ceux de la ville (HillAPied). Tout seul à la compilation, seulement si la liste est vide.
        static void VisagesDesHill(ReglagesLivraison r)
        {
            if (r.visagesHill != null && r.visagesHill.Length > 0) return;
            var fiches = new List<ProfilPnj>();
            foreach (var (_, nom) in HillAPied)
            {
                var f = AssetDatabase.LoadAssetAtPath<ProfilPnj>($"{ProfilPnj.Dossier}/{nom}.asset");
                if (f && f.tenueDeClan) fiches.Add(f);
            }
            if (fiches.Count == 0) { Debug.LogWarning("Livraison à protéger : aucune fiche des Hill avec sa tenue (CreatorPersonnages)."); return; }
            r.visagesHill = fiches.ToArray();
            EditorUtility.SetDirty(r);
            AssetDatabase.SaveAssetIfDirty(r);
        }

        [InitializeOnLoadMethod]
        static void VisagesDesHillSiVides() => EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var r = AssetDatabase.LoadAssetAtPath<ReglagesLivraison>(CheminReglagesLivraison);
            if (r) VisagesDesHill(r);
        };

        static bool ConstruireEssaiLivraison(bool boucle = false, bool grandir = false)
        {
            if (grandir ? !PreparerPrefabsGrandir() : boucle && !PreparerPrefabsBoucle()) return false;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // chargés APRÈS NewScene (elle décharge les assets)
            var reglages = ChargerOuCreerReglages();
            var livraison = ReglagesDeLivraison();
            var m = CreerMateriaux();
            var van = PrefabGrandVan(m);
            var pickUpPrefab = TrouverPrefab("PickUp4x4");
            var vache = TrouverPrefab("Vache");
            var taureau = TrouverPrefab("Taureau");
            var corpsPnj = AssetDatabase.LoadAssetAtPath<GameObject>(CheminCorpsPnj);
            var imageVache = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Ranch/Genere/Icones/Vache.png");
            var imageTaureau = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Ranch/Genere/Icones/Taureau.png");
            if (!van || !pickUpPrefab || !vache || !taureau || !corpsPnj || !imageVache || !imageTaureau)
            {
                Debug.LogError("Livraison à protéger : il manque un prefab ou une image (GrandVan, PickUp4x4, Vache, Taureau, PnjModulaire).");
                return false;
            }

            ConstruireEnvironnement(m, m.prairie, false);
            // (la boucle : plus long à l'ouest pour le pâturage et la maison, à l'est pour la ville)
            var sol = boucle ? SolBoucle : Rect.MinMaxRect(-DemiSolLivraison, -DemiSolLivraison, DemiSolLivraison, DemiSolLivraison);
            Vector3 centre = new Vector3(sol.center.x, 0f, sol.center.y);
            Bloc(PrimitiveType.Plane, "Sol", null, centre, new Vector3(sol.width / 10f, 1f, sol.height / 10f), m.prairie);
            var limites = new GameObject("Limites").transform;
            float bordX = sol.width / 2f - 3f, bordZ = sol.height / 2f - 3f;
            foreach (float cote in new[] { 1f, -1f })
            {
                MurInvisible(limites, centre + new Vector3(0f, 3f, cote * bordZ), new Vector3(2f * bordX, 6f, 1f));
                MurInvisible(limites, centre + new Vector3(cote * bordX, 3f, 0f), new Vector3(1f, 6f, 2f * bordZ));
            }
            // (avant la carte : ils se construisent autour de zéro, puis vont à leur place)
            var lieux = boucle && !grandir ? ConstruireLieuxBoucle(m, reglages, scene) : null;
            var lieuxGrandir = grandir ? ConstruireLieuxGrandir(m, reglages, scene) : null;
            if (grandir && lieuxGrandir == null) return false;

            // ───── les routes ─────
            var carte = new GameObject("Carte").AddComponent<CarteLivraison>();
            var noeuds = CarrefoursLivraison();
            var routes = RoutesLivraison();
            var asphalte = MateriauExistant("RouteEssai", new Color(0.27f, 0.26f, 0.26f));
            var ligne = MateriauExistant("LigneRouteEssai", new Color(0.86f, 0.74f, 0.36f));
            var gravier = MateriauExistant("GravierEssai", new Color(0.58f, 0.53f, 0.45f));
            var carrefours = Vide("Carrefours", carte.transform, Vector3.zero);
            var points = new Transform[noeuds.Length];
            for (int i = 0; i < noeuds.Length; i++)
            {
                points[i] = Vide(i == DepartLivraison ? "Le ranch" : i == AbattoirLivraison ? "L'abattoir" : $"Carrefour {i}", carrefours, noeuds[i]);
                if (boucle && i == AbattoirLivraison) continue;   // (la rue de la ville commence là)
                bool cour = i >= DepartLivraison;
                float large = grandir ? 22f : boucle ? 40f : 44f;   // (grandir : la cour s'arrête à la clôture du ranch)
                Bloc(PrimitiveType.Cylinder, cour ? "Cour" : "Rond", points[i], new Vector3(0f, cour ? 0.004f : 0.022f, 0f), cour ? new Vector3(large, 0.012f, large) : new Vector3(17f, 0.012f, 17f), cour ? gravier : asphalte, false);
            }
            var chaussees = Vide("Routes", carte.transform, Vector3.zero);
            foreach (var r in routes)
            {
                Vector3 a = noeuds[r.x], b = noeuds[r.y], milieu = (a + b) / 2f, sens = b - a;
                var route = Vide($"Route {r.x}-{r.y}", chaussees, milieu);
                route.rotation = Quaternion.LookRotation(sens);
                Bloc(PrimitiveType.Cube, "Chaussée", route, new Vector3(0f, 0.012f, 0f), new Vector3(LargeurRouteLivraison, 0.04f, sens.magnitude), asphalte, false);
                for (float z = -sens.magnitude / 2f + 12f; z < sens.magnitude / 2f - 12f; z += 6f)
                    Bloc(PrimitiveType.Cube, "Ligne", route, new Vector3(0f, 0.03f, z + 1.5f), new Vector3(0.16f, 0.04f, 3f), ligne, false);
            }

            PlanterHaiesLivraison(m, noeuds, routes);
            PlanterDecorLivraison(noeuds, routes, boucle, grandir);

            // ───── les places des Hill et les poubelles, à chaque carrefour ─────
            var racinePostes = Vide("Places des Hill", carte.transform, Vector3.zero);
            var racinePoubelles = Vide("Poubelles", carte.transform, Vector3.zero);
            var postes = new List<(Transform place, int carrefour, int route, string nom)>();
            var poubelles = new List<PoubelleHill>();
            for (int i = 0; i < DepartLivraison; i++)
            {
                poubelles.Add(ConstruirePoubelle(m, racinePoubelles, noeuds[i] + new Vector3(-10.5f, 0f, 10.5f), Quaternion.LookRotation(new Vector3(1f, 0f, -1f))));
                // (pas aux deux carrefours où l'on passe forcément)
                if (i == 0 || i == 15) continue;
                // trois angles (la poubelle est dans le quatrième) : jamais la même vue, même au même carrefour
                foreach (var (x, z, ou) in new[] { (1f, 1f, "nord-est"), (1f, -1f, "sud-est"), (-1f, -1f, "sud-ouest") })
                {
                    var place = Vide($"Place {i} {ou}", racinePostes, noeuds[i] + new Vector3(x * 9.5f, 0f, z * 9.5f));
                    place.rotation = Quaternion.LookRotation(new Vector3(-x, 0f, -z));
                    postes.Add((place, i, -1, $"au carrefour {i}, angle {ou}"));
                }
            }
            // embusqués au milieu d'une route, dans le trou de la haie, le nez dehors
            for (int k = 0; k < routes.Count; k++)
            {
                var r = routes[k];
                if (r.x == 0 || r.y == 15 || r.x >= DepartLivraison || r.y >= DepartLivraison) continue;
                Vector3 sens = (noeuds[r.y] - noeuds[r.x]).normalized, cote = Vector3.Cross(Vector3.up, sens) * CoteDuTrou(k);
                var place = Vide($"Place route {r.x}-{r.y}", racinePostes, noeuds[r.x] + sens * MilieuDuTrou((noeuds[r.y] - noeuds[r.x]).magnitude) + cote * 9f);
                place.rotation = Quaternion.LookRotation(-cote);
                postes.Add((place, -1, k, $"embusqué au milieu de la route {r.x}-{r.y}"));
            }
            LierListe(carte, "carrefours", points);
            Regler(carte, "routes", p => { p.arraySize = routes.Count; for (int i = 0; i < routes.Count; i++) p.GetArrayElementAtIndex(i).vector2IntValue = routes[i]; });
            Regler(carte, "depart", p => p.intValue = DepartLivraison);
            Regler(carte, "abattoir", p => p.intValue = AbattoirLivraison);
            Regler(carte, "poubelles", p => { p.arraySize = poubelles.Count; for (int i = 0; i < poubelles.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = poubelles[i]; });
            Regler(carte, "postes", p =>
            {
                p.arraySize = postes.Count;
                for (int i = 0; i < postes.Count; i++)
                {
                    var e = p.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("place").objectReferenceValue = postes[i].place;
                    e.FindPropertyRelative("carrefour").intValue = postes[i].carrefour;
                    e.FindPropertyRelative("route").intValue = postes[i].route;
                    e.FindPropertyRelative("nom").stringValue = postes[i].nom;
                }
            });

            // ───── le ranch et l'abattoir ─────
            var depart = Vide("Départ", null, noeuds[DepartLivraison] + new Vector3(14f, 0f, 0f));
            depart.rotation = Quaternion.LookRotation(Vector3.right);
            var arrivee = Vide("Arrivée", null, noeuds[AbattoirLivraison] + new Vector3(-3f, 0f, 0f));
            arrivee.rotation = Quaternion.LookRotation(Vector3.right);
            if (!boucle) ConstruireLocalBoucherie(m, noeuds[AbattoirLivraison] + new Vector3(0f, 0f, 13f), out _, out _, "Abattoir", 16f, 9f);
            var grange = boucle ? null : TrouverPrefab("GrangeRouge");
            if (grange) ((GameObject)PrefabUtility.InstantiatePrefab(grange, scene)).transform.SetPositionAndRotation(noeuds[DepartLivraison] + new Vector3(-6f, 0f, 24f), Quaternion.LookRotation(Vector3.back));

            // ───── le jeu ─────
            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);
            ConstruireJoueur(m, reglages, depart.position + new Vector3(0f, 0.05f, -4f), out _, out var mains, out var interaction);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);
            BrancherClicsInterface();

            var pickUp = (GameObject)PrefabUtility.InstantiatePrefab(pickUpPrefab, scene);
            pickUp.name = "Pick-up de John";
            pickUp.transform.SetPositionAndRotation(depart.position + Vector3.up * 0.03f, depart.rotation);
            var remorque = (GameObject)PrefabUtility.InstantiatePrefab(van, scene);
            remorque.name = "Remorque de John";
            remorque.transform.SetPositionAndRotation(depart.position - depart.forward * 8f, depart.rotation);

            if (grandir) FinirGrandir(lieuxGrandir, reglages, scene, temps, canvas, pickUp, remorque);
            else if (boucle) FinirLaBoucle(lieux, reglages, scene, temps, canvas, pickUp, remorque);

            var modele = ConstruireGuetHill(pickUpPrefab, corpsPnj, scene);

            var mission = new GameObject("Livraison à protéger").AddComponent<LivraisonProtegee>();
            mission.version = grandir ? VersionGrandir : boucle ? VersionBoucle : VersionLivraison;
            Regler(mission, "boucle", p => p.boolValue = boucle);
            Lier(mission, "pickUp", pickUp.GetComponent<VehiculeAMoteur>());
            Lier(mission, "remorque", remorque.GetComponent<Remorque>());
            Lier(mission, "vache", vache.GetComponent<Bovin>());
            Lier(mission, "taureau", taureau.GetComponent<Bovin>());
            Lier(mission, "imageVache", imageVache);
            Lier(mission, "imageTaureau", imageTaureau);
            Lier(mission, "carte", carte);
            Lier(mission, "depart", depart);
            Lier(mission, "arrivee", arrivee);
            Lier(mission, "modeleGuet", modele);
            Lier(mission, "reglages", livraison);
            if (grandir)
            {
                Lier(mission, "placeJohn", lieuxGrandir.john);
                Regler(mission, "rayonRanch", p => p.floatValue = 75f);
                Regler(mission, "premiereTranquille", p => p.boolValue = true);
            }
            else if (boucle) Regler(mission, "salariesDeLEssai", p => { p.arraySize = lieux.salaries.Length; for (int i = 0; i < lieux.salaries.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = lieux.salaries[i]; });
            EditorUtility.SetDirty(mission);

            VerifierSolLivraison(points, postes, poubelles, depart, arrivee);
            string chemin = grandir ? CheminGrandir : boucle ? CheminEssaiBoucle : CheminEssaiLivraison;
            Directory.CreateDirectory(Path.GetDirectoryName(chemin));
            EditorSceneManager.SaveScene(scene, chemin);
            Selection.activeGameObject = mission.gameObject;
            Debug.Log($"Carte d'essai de la livraison à protéger : {chemin}.");
            return true;
        }

        // ───── Le plan ─────

        const int DepartLivraison = 16, AbattoirLivraison = 17;

        // 4 × 4 carrefours (ligne × 4 + colonne, du sud-ouest au nord-est), un peu décalés ; puis le ranch et l'abattoir.
        static Vector3[] CarrefoursLivraison()
        {
            var points = new Vector3[18];
            var hasard = new System.Random(27);
            for (int i = 0; i < 16; i++)
            {
                bool fixe = i == 0 || i == 15;
                float dx = fixe ? 0f : (float)hasard.NextDouble() * 14f - 7f, dz = fixe ? 0f : (float)hasard.NextDouble() * 14f - 7f;
                points[i] = new Vector3(EcartCarrefours * (i % 4 - 1.5f) + dx, 0f, EcartCarrefours * (i / 4 - 1.5f) + dz);
            }
            points[DepartLivraison] = new Vector3(-EcartCarrefours * 1.5f - 47f, 0f, -EcartCarrefours * 1.5f);
            points[AbattoirLivraison] = new Vector3(EcartCarrefours * 1.5f + 47f, 0f, EcartCarrefours * 1.5f);
            return points;
        }

        // Tout est relié à ses voisins, sauf quatre routes : des détours, jamais une impasse.
        static List<Vector2Int> RoutesLivraison()
        {
            var sans = new HashSet<Vector2Int> { new Vector2Int(1, 5), new Vector2Int(6, 7), new Vector2Int(8, 9), new Vector2Int(10, 14) };
            var routes = new List<Vector2Int> { new Vector2Int(DepartLivraison, 0) };
            for (int i = 0; i < 16; i++)
            {
                if (i % 4 < 3 && !sans.Contains(new Vector2Int(i, i + 1))) routes.Add(new Vector2Int(i, i + 1));
                if (i / 4 < 3 && !sans.Contains(new Vector2Int(i, i + 4))) routes.Add(new Vector2Int(i, i + 4));
            }
            routes.Add(new Vector2Int(15, AbattoirLivraison));
            return routes;
        }

        static float DistanceAuxRoutes(Vector3 p, Vector3[] noeuds, List<Vector2Int> routes)
        {
            float mieux = float.MaxValue;
            foreach (var r in routes) mieux = Mathf.Min(mieux, HandleUtility.DistancePointLine(p, noeuds[r.x], noeuds[r.y]));
            return mieux;
        }

        // Le trou dans les haies d'une route : de quel côté (1 : à droite, du premier carrefour vers le second), et à combien de mètres du premier.
        static float CoteDuTrou(int route) => route % 2 == 0 ? 1f : -1f;
        static bool DansLeTrou(float z, float longueur) => Mathf.Abs(z + 3.5f - longueur / 2f) < 8f;
        static float MilieuDuTrou(float longueur)
        {
            float de = float.MaxValue, a = 0f;
            for (float z = 18f; z + 7f <= longueur - 18f; z += 7.2f)
                if (DansLeTrou(z, longueur)) { de = Mathf.Min(de, z); a = z + 7f; }
            return a > 0f ? (de + a) / 2f : longueur / 2f;
        }

        // Des haies au bord des routes : elles cachent la route d'à côté, pas le prochain carrefour. Elles s'arrêtent avant les carrefours ; un trou au
        // milieu, d'un côté, pour couper par les champs.
        static void PlanterHaiesLivraison(Materiaux m, Vector3[] noeuds, List<Vector2Int> routes)
        {
            var racine = new GameObject("Haies").transform;
            var feuilles = MateriauExistant("HaieEssai", new Color(0.27f, 0.42f, 0.2f));
            var hasard = new System.Random(5);
            for (int k = 0; k < routes.Count; k++)
            {
                var r = routes[k];
                if (r.x >= DepartLivraison || r.y >= DepartLivraison) continue;
                Vector3 a = noeuds[r.x], sens = noeuds[r.y] - a;
                float longueur = sens.magnitude;
                var route = Vide($"Haies {r.x}-{r.y}", racine, a);
                route.rotation = Quaternion.LookRotation(sens);
                for (int c = -1; c <= 1; c += 2)
                    for (float z = 18f; z + 7f <= longueur - 18f; z += 7.2f)
                    {
                        if (c == (int)CoteDuTrou(k) && DansLeTrou(z, longueur)) continue;   // (le trou)
                        float haut = 2.2f + (float)hasard.NextDouble() * 0.6f;
                        var haie = Bloc(PrimitiveType.Cube, "Haie", route, new Vector3(c * (8.2f + (float)hasard.NextDouble() * 0.4f), haut / 2f, z + 3.5f), new Vector3(1.4f, haut, 7.3f), feuilles);
                        haie.transform.localRotation = Quaternion.Euler(0f, (float)hasard.NextDouble() * 5f - 2.5f, 0f);
                        haie.isStatic = true;
                    }
            }
        }

        // Des sapins et trois granges dans les champs, loin des routes : des repères, et de quoi slalomer si on coupe.
        static void PlanterDecorLivraison(Vector3[] noeuds, List<Vector2Int> routes, bool boucle, bool grandir)
        {
            var racine = new GameObject("Champs").transform;
            var arbres = new List<GameObject>();
            foreach (string nom in new[] { "Sapin_Dense_Petit_Ete", "Sapin_Ouvert_Grand_Ete", "Sapin_Dense_Grand_Ete" }) { var p = TrouverPrefab(nom); if (p) arbres.Add(p); }
            var pris = new List<Vector3>();
            var grange = TrouverPrefab("GrangeRouge");
            if (grange)
                foreach (var ou in new[] { new Vector3(-EcartCarrefours, 0f, EcartCarrefours - 4f), new Vector3(0f, 0f, 4f), new Vector3(EcartCarrefours, 0f, -EcartCarrefours) })
                {
                    var g = (GameObject)PrefabUtility.InstantiatePrefab(grange, racine);
                    g.transform.SetPositionAndRotation(ou, Quaternion.Euler(0f, 30f, 0f));
                    pris.Add(ou);
                }
            if (arbres.Count == 0) return;
            var hasard = new System.Random(11);
            int plantes = 0;
            for (int essai = 0; essai < 2600 && plantes < 200; essai++)
            {
                var p = new Vector3(((float)hasard.NextDouble() * 2f - 1f) * (DemiSolLivraison - 10f), 0f, ((float)hasard.NextDouble() * 2f - 1f) * (DemiSolLivraison - 10f));
                if (DistanceAuxRoutes(p, noeuds, routes) < 14f || Vector3.Distance(p, noeuds[DepartLivraison]) < 42f || Vector3.Distance(p, noeuds[AbattoirLivraison]) < 34f) continue;
                if (boucle && ((grandir ? DansLeRanchForet(p) : DansLeRanchBoucle(p)) || DansLaVilleBoucle(p))) continue;
                if (pris.Exists(q => Vector3.Distance(p, q) < (pris.IndexOf(q) < 3 ? 20f : 9f))) continue;
                pris.Add(p);
                plantes++;
                var arbre = (GameObject)PrefabUtility.InstantiatePrefab(arbres[hasard.Next(arbres.Count)], racine);
                arbre.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, (float)hasard.NextDouble() * 360f, 0f));
                arbre.transform.localScale *= 0.85f + (float)hasard.NextDouble() * 0.3f;
            }
        }

        // La benne à ordures : son avant (+Z) est le côté par où on jette. Le couvercle pivote à l'arrière, en haut.
        static PoubelleHill ConstruirePoubelle(Materiaux m, Transform parent, Vector3 position, Quaternion rotation)
        {
            const float L = 2.1f, P = 1.35f, H = 1.25f, E = 0.07f;
            var tole = MateriauExistant("BenneVerte", new Color(0.16f, 0.33f, 0.24f));
            var sombre = MateriauExistant("BenneCouvercle", new Color(0.13f, 0.14f, 0.15f));
            var racine = new GameObject("Poubelle").transform;
            racine.SetParent(parent, false);
            racine.SetPositionAndRotation(position, rotation);
            var cuve = Vide("Cuve", racine, Vector3.zero);
            Bloc(PrimitiveType.Cube, "Fond", cuve, new Vector3(0f, 0.16f, 0f), new Vector3(L, E, P), sombre, false);
            Bloc(PrimitiveType.Cube, "Devant", cuve, new Vector3(0f, H / 2f + 0.07f, P / 2f), new Vector3(L, H - 0.14f, E), tole, false);
            Bloc(PrimitiveType.Cube, "Derrière", cuve, new Vector3(0f, H / 2f + 0.12f, -P / 2f), new Vector3(L, H - 0.04f, E), tole, false);
            foreach (float c in new[] { -1f, 1f })
            {
                Bloc(PrimitiveType.Cube, "Côté", cuve, new Vector3(c * L / 2f, H / 2f + 0.08f, 0f), new Vector3(E, H - 0.12f, P + E), tole, false);
                Bloc(PrimitiveType.Cube, "Fourreau", cuve, new Vector3(c * (L / 2f + 0.09f), 0.85f, 0f), new Vector3(0.14f, 0.16f, P * 0.8f), sombre, false);
                foreach (float z in new[] { -1f, 1f }) Bloc(PrimitiveType.Cylinder, "Roue", cuve, new Vector3(c * (L / 2f - 0.18f), 0.08f, z * (P / 2f - 0.18f)), new Vector3(0.16f, 0.04f, 0.16f), sombre, false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            foreach (float x in new[] { -0.55f, 0f, 0.55f }) Bloc(PrimitiveType.Cube, "Nervure", cuve, new Vector3(x, H / 2f + 0.07f, P / 2f + 0.05f), new Vector3(0.09f, H - 0.3f, 0.05f), tole, false);
            var couvercle = Vide("Couvercle", cuve, new Vector3(0f, H + 0.12f, -P / 2f));
            Bloc(PrimitiveType.Cube, "Plaque", couvercle, new Vector3(0f, 0.03f, P / 2f), new Vector3(L + 0.1f, 0.06f, P + 0.12f), sombre, false);
            foreach (float x in new[] { -0.5f, 0.5f }) Bloc(PrimitiveType.Cube, "Poignée", couvercle, new Vector3(x, 0.08f, P + 0.02f), new Vector3(0.3f, 0.05f, 0.05f), tole, false);
            var fond = Vide("Dedans", racine, new Vector3(0f, 0.55f, 0f));
            // (un seul collider, à lui : la cuve et le couvercle bougent sans pousser personne)
            var boite = racine.gameObject.AddComponent<BoxCollider>();
            boite.center = new Vector3(0f, H / 2f + 0.1f, 0f);
            boite.size = new Vector3(L + 0.1f, H + 0.1f, P + 0.1f);
            var poubelle = racine.gameObject.AddComponent<PoubelleHill>();
            Lier(poubelle, "couvercle", couvercle);
            Lier(poubelle, "cuve", cuve);
            Lier(poubelle, "fond", fond);
            return poubelle;
        }

        // Un groupe des Hill, éteint : la mission en pose une copie à chaque poste. Ses hommes se battent, ils ne parlent pas (pas encore de répliques).
        static GuetHill ConstruireGuetHill(GameObject pickUpPrefab, GameObject corpsPnj, UnityEngine.SceneManagement.Scene scene)
        {
            var racine = new GameObject("Groupe des Hill (modèle, éteint)").transform;
            var pickUp = (GameObject)PrefabUtility.InstantiatePrefab(pickUpPrefab, racine);
            pickUp.name = "Pick-up des Hill";
            pickUp.transform.localPosition = Vector3.zero;
            pickUp.transform.localRotation = Quaternion.identity;
            pickUp.AddComponent<VehiculeEnVitrine>();   // le joueur ne monte pas dedans
            var hommes = new HommeDeMain[2];
            for (int i = 0; i < 2; i++)
            {
                hommes[i] = HommeDesHill($"Homme des Hill {i + 1}", racine, new Vector3(i == 0 ? -1.1f : 1.2f, 0f, 3.5f), corpsPnj, null, "");
                Object.DestroyImmediate(hommes[i].GetComponent<DialoguePnj>());
            }
            var guet = racine.gameObject.AddComponent<GuetHill>();
            Lier(guet, "pickUp", pickUp.GetComponent<VehiculeAMoteur>());
            Regler(guet, "hommes", p => { p.arraySize = 2; for (int i = 0; i < 2; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = hommes[i]; });
            racine.gameObject.SetActive(false);
            return guet;
        }

        // Y a-t-il bien du sol, et rien de planté dessus, là où ça se passe ?
        static void VerifierSolLivraison(Transform[] points, List<(Transform place, int carrefour, int route, string nom)> postes, List<PoubelleHill> poubelles, Transform depart, Transform arrivee)
        {
            Physics.SyncTransforms();
            int mauvais = 0;
            void Sol(string quoi, Vector3 p, float rayon)
            {
                bool sol = Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out var touche, 60f, ~0, QueryTriggerInteraction.Ignore);
                bool libre = rayon <= 0f || !Physics.CheckSphere(p + Vector3.up * (rayon + 0.3f), rayon, ~0, QueryTriggerInteraction.Ignore);
                if (sol && libre) return;
                mauvais++;
                Debug.LogError($"Livraison à protéger : {quoi} : {(sol ? $"la place est prise (« {touche.collider.name} »)" : "pas de sol dessous")}.");
            }
            for (int i = 0; i < points.Length; i++) Sol(points[i].name, points[i].position, i < DepartLivraison ? 3f : 0f);
            foreach (var p in postes) Sol(p.place.name, p.place.position, 2.4f);
            foreach (var b in poubelles) Sol($"devant la poubelle ({b.transform.position})", b.transform.position + b.transform.forward * 2.6f, 1f);
            Sol("le départ", depart.position, 0f);
            Sol("l'arrivée", arrivee.position, 3f);
            if (mauvais == 0) Debug.Log("Livraison à protéger : du sol et de la place partout (carrefours, places des Hill, poubelles, départ, arrivée).");
        }
    }
}
