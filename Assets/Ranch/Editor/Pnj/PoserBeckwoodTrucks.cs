using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le vendeur de VÉHICULES DE TRAVAIL : Beckwood Trucks (2026-11-14, Benjamin : « un grand espace pour le vendeur de véhicules avec un
    // parking et les voitures garées ; avec le bâtiment Beckwood Trucks » ; il vend la voiture citerne, le quad avec remorque, la remorque à
    // bétail ; des pick-ups en décor ; pas de condition d'achat).
    // « Ranch > PNJ > Poser Beckwood Trucks (vendeur et parking, carte principale) » : sur le concessionnaire de la carte (son enseigne
    // « BECKWOOD TRUCKS » ; prefab Ville/Concessionnaire : salle d'exposition, parking d'exposition de 40 × 14 m devant) :
    //  - le vendeur (prefab Prefabs/NPC/PnjConcessionnaire, créé une fois : copie du quincaillier, Boutique « Beckwood Trucks » sans
    //    articles, trois véhicules à vendre) devant la vitrine, tourné vers le parking ; sa fiche et son dialogue de base ;
    //  - sur le parking, en rang, nez vers la rue : les trois véhicules à vendre, VISIBLES mais en vitrine (VehiculeEnVitrine : rien ne
    //    s'en sert avant l'achat ; acheté, il est au joueur là où il est garé), et des pick-ups en décor dans les places libres (une place
    //    déjà occupée par un véhicule de la scène compte comme décor) ; sous « Parking de Beckwood Trucks » ;
    //  - copie de la scène avant (Sauvegardes/CartePrincipale-avant-beckwood-trucks.unity). Déjà posé : le vendeur est seulement sélectionné.
    public static partial class ConstructeurScene
    {
        const string PrefabConcessionnaire = "Assets/Ranch/Prefabs/NPC/PnjConcessionnaire.prefab";
        const string FicheConcessionnaire = "Assets/Ranch/CreatorPersonnages/VendeurBeckwoodTrucks.asset";
        const string GrapheConcessionnaire = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/VendeurBeckwoodTrucks.asset";
        const string SauvegardeAvantConcessionnaire = "Sauvegardes/CartePrincipale-avant-beckwood-trucks.unity";
        const string DossierVehiculesPrefabs = "Assets/Ranch/Prefabs/Vehicules";

        // Le parking du prefab Concessionnaire (ConstruireModeleConcessionnaire), dans son repère : 40 × 14 m centré en (0, 7), dessus à 0,04 m ;
        // la vitrine de la salle d'exposition en z = 0, centrée en x = 6.
        const float HautParking = 0.04f, RangeeZ = 8f;
        static readonly float[] PlacesX = { -16f, -9.5f, -3f, 3.5f, 10f, 16.5f };
        static readonly Vector3 PlaceVendeur = new Vector3(6f, HautParking, 1.8f);
        // La place de retrait : devant la porte de l'atelier (x = -13), entre la vitrine (z = 0) et la rangée (z ≈ 5,5).
        static readonly Vector3 PlaceRetrait = new Vector3(-14f, HautParking, 2.8f);
        [OutilRanch("Ranch/PNJ/Poser ou refaire Beckwood Trucks (vendeur et parking propre, carte principale)")]
        public static void PoserBeckwoodTrucks()
        {
            const string Quoi = "Beckwood Trucks";
            if (!SceneCartePrincipale(Quoi, out var scene)) return;
            GameObject dejaPose = null;
            foreach (var v in Object.FindObjectsByType<VendeurMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (v.gameObject.scene == scene && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(v.gameObject) == PrefabConcessionnaire)
                    dejaPose = v.gameObject;
            var enseigne = TrouverEnseigne("BECKWOOD TRUCKS", "");
            if (!enseigne) { Debug.LogError($"{Quoi} : aucune enseigne « BECKWOOD TRUCKS » dans la scène."); return; }
            var instance = PrefabUtility.GetOutermostPrefabInstanceRoot(enseigne.gameObject);
            Transform concession = instance ? instance.transform : enseigne.parent;
            for (var t = enseigne; t && !instance; t = t.parent)
                if (t.name.StartsWith("Concessionnaire")) { concession = t; break; }
            if (!concession) { Debug.LogError($"{Quoi} : le bâtiment de l'enseigne est introuvable."); return; }

            var prefab = PrefabDuConcessionnaire();
            if (!prefab) return;

            if (!string.IsNullOrEmpty(scene.path) && File.Exists(scene.path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SauvegardeAvantConcessionnaire));
                File.Copy(scene.path, SauvegardeAvantConcessionnaire, true);
            }
            var faits = new List<string>();

            // le vendeur, devant la vitrine, tourné vers le parking (déjà posé : il reste où Benjamin l'a mis)
            var vendeur = dejaPose;
            if (!vendeur)
            {
                vendeur = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                vendeur.transform.SetPositionAndRotation(concession.TransformPoint(PlaceVendeur), concession.rotation);
                vendeur.name = "Vendeur de Beckwood Trucks";
                Undo.RegisterCreatedObjectUndo(vendeur, Quoi);
                var pnj = GameObject.Find("PNJ de Beckwood");
                if (!pnj)
                {
                    pnj = new GameObject("PNJ de Beckwood");
                    Undo.RegisterCreatedObjectUndo(pnj, "PNJ de Beckwood");
                }
                vendeur.transform.SetParent(pnj.transform, true);
                faits.Add("vendeur devant la vitrine");
                faits.AddRange(DonnerHorairesAuxCommercants());
            }
            else faits.Add("vendeur gardé à sa place");

            // le PARKING NETTOYÉ (Benjamin, 2026-11-14 : « attention, il y a l'ancien concessionnaire, refais-le propre ») : les 8 pick-ups
            // de l'ancien concessionnaire (posés par le constructeur des quartiers, enfants du bâtiment), et les véhicules d'un premier
            // passage de cet outil ; jamais le pick-up du joueur (Camionnette)
            int retires = 0;
            foreach (var vieux in VehiculesDuParking(scene, concession))
            {
                Undo.DestroyObjectImmediate(vieux);
                retires++;
            }
            foreach (var racine in scene.GetRootGameObjects())
                if (racine && racine.name == "Parking de Beckwood Trucks") Undo.DestroyObjectImmediate(racine);
            if (retires > 0) faits.Add($"{retires} ancien(s) véhicule(s) retiré(s) du parking");

            var parking = new GameObject("Parking de Beckwood Trucks");
            Undo.RegisterCreatedObjectUndo(parking, Quoi);
            var boutique = vendeur.GetComponent<Boutique>();
            var so = boutique ? new SerializedObject(boutique) : null;
            var liste = so?.FindProperty("vehicules");

            // une rangée de places, nez vers la rue : les véhicules à vendre (les pick-ups de décor autour : retirés le 2026-11-16,
            // Benjamin : « supprime tous les faux véhicules »)
            var aPoser = new List<(string prefab, int vente)>();
            for (int i = 0; liste != null && i < liste.arraySize; i++) aPoser.Add((NomPrefabVente(liste.GetArrayElementAtIndex(i).FindPropertyRelative("nom").stringValue), i));

            int place = 0;
            var vendus = new List<string>();
            int decors = 0;
            foreach (var (nomPrefab, vente) in aPoser)
            {
                if (place >= PlacesX.Length) { Debug.LogWarning($"{Quoi} : plus de place sur le parking pour « {nomPrefab} »."); continue; }
                var modele = AssetDatabase.LoadAssetAtPath<GameObject>($"{DossierVehiculesPrefabs}/{nomPrefab}.prefab");
                if (!modele) { Debug.LogWarning($"{Quoi} : prefab {DossierVehiculesPrefabs}/{nomPrefab} introuvable."); continue; }
                var vehicule = (GameObject)PrefabUtility.InstantiatePrefab(modele, scene);
                vehicule.transform.SetPositionAndRotation(concession.TransformPoint(new Vector3(PlacesX[place++], HautParking, RangeeZ)), concession.rotation);
                vehicule.transform.SetParent(parking.transform, true);
                Undo.RegisterCreatedObjectUndo(vehicule, Quoi);
                if (vente >= 0)
                {
                    Undo.AddComponent<VehiculeEnVitrine>(vehicule);
                    liste.GetArrayElementAtIndex(vente).FindPropertyRelative("vehicule").objectReferenceValue = vehicule;
                    vendus.Add(vehicule.name);
                }
                else decors++;
            }
            // la PLACE DE RETRAIT (Benjamin, 2026-11-14 : « le véhicule choisi au magasin doit être sur une place dédiée ; s'il y a déjà un
            // véhicule, il se met à côté ») : devant l'atelier, nez vers la rue, marquée au sol de blanc ; les suivants se garent à côté
            var retrait = new GameObject("Place de retrait").transform;
            retrait.SetParent(parking.transform, false);
            retrait.SetPositionAndRotation(concession.TransformPoint(PlaceRetrait), concession.rotation);
            var blanc = MateriauExistant("MarquageBlanc", new Color(0.95f, 0.95f, 0.92f));
            const float lx = 3.2f, lz = 5.8f, e = 0.14f;
            foreach (var (x, z, sx, sz) in new[] { (0f, -lz / 2f, lx, e), (0f, lz / 2f, lx, e), (-lx / 2f, 0f, e, lz), (lx / 2f, 0f, e, lz) })
            {
                var trait = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(trait.GetComponent<Collider>());
                trait.name = "Marquage";
                trait.transform.SetParent(retrait, false);
                trait.transform.localPosition = new Vector3(x, 0.012f, z);
                trait.transform.localScale = new Vector3(sx, 0.02f, sz);
                trait.GetComponent<Renderer>().sharedMaterial = blanc;
            }
            var champPlace = so?.FindProperty("placeRetrait");
            if (champPlace != null) champPlace.objectReferenceValue = retrait;
            so?.ApplyModifiedProperties();
            faits.Add("place de retrait devant l'atelier");
            faits.Add($"à vendre sur le parking : {string.Join(", ", vendus)}");
            faits.Add($"pick-ups en décor : {decors}");

            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = vendeur;
            EditorGUIUtility.PingObject(vendeur);
            if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.Frame(new Bounds(concession.TransformPoint(new Vector3(0f, 2f, 6f)), new Vector3(44f, 10f, 22f)), false);
            Debug.Log($"{Quoi} : {string.Join(" ; ", faits)}. Copie de la scène d'avant : {SauvegardeAvantConcessionnaire}. " +
                      "Les véhicules se déplacent à la main. Enregistrer la scène (Ctrl+S).", vendeur);
        }

        // Les véhicules garés sur le parking du concessionnaire (rectangle de 40 × 14 m devant la vitrine, un peu élargi) : les modèles de
        // Prefabs/Vehicules (pick-ups, berlines, citerne, quad, remorque) ou un objet nommé comme eux, enfants du bâtiment ou ailleurs dans
        // la scène ; jamais le pick-up du joueur (Camionnette) ni ce qui roule déjà pour lui.
        static List<GameObject> VehiculesDuParking(UnityEngine.SceneManagement.Scene scene, Transform concession)
        {
            var trouves = new List<GameObject>();
            bool SurLeParking(Vector3 monde)
            {
                var l = concession.InverseTransformPoint(monde);
                return l.x > -21.5f && l.x < 21.5f && l.z > -0.5f && l.z < 15f && Mathf.Abs(l.y) < 4f;
            }
            bool EstVehicule(GameObject go)
            {
                string chemin = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
                if (!string.IsNullOrEmpty(chemin) && chemin.StartsWith(DossierVehiculesPrefabs + "/")) return true;
                string n = go.name;
                return n.StartsWith("PickUp") || n.StartsWith("Berline") || n.StartsWith("VoitureCiterne") || n.StartsWith("Quad") || n.StartsWith("Remorque");
            }
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var go = t.gameObject;
                if (go.scene != scene || !EstVehicule(go) || !SurLeParking(t.position)) continue;
                // la racine du véhicule (pas chacune de ses pièces)
                var racine = PrefabUtility.GetNearestPrefabInstanceRoot(go);
                if (!racine || !EstVehicule(racine)) racine = go;
                if (racine.GetComponentInChildren<Camionnette>(true)) continue;
                if (!trouves.Contains(racine)) trouves.Add(racine);
            }
            // une pièce dont le parent est déjà retenu : seulement le parent
            trouves.RemoveAll(g => trouves.Exists(autre => autre != g && g.transform.IsChildOf(autre.transform)));
            return trouves;
        }

        // « Ramener un véhicule perdu » dans le dialogue du vendeur (2026-11-14, Benjamin : « l'option se trouve dans les dialogues quand le
        // joueur parle au vendeur ») : un choix « J'ai perdu un de mes véhicules. » (avant l'au revoir) sur ses répliques à choix, relié à une
        // carte Faire… « Ramener un de ses véhicules au magasin ». Ajouté une fois, tout seul après la compilation (rien si déjà là) ; il se
        // retouche ensuite dans Ranch > Dialogues comme le reste.
        // UNE SEULE FOIS (audit du 2026-11-17) : le drapeau « fait » (EditorPrefs) est posé dès que le choix est là (ajouté ou déjà présent) ;
        // si Benjamin retire ensuite la carte, elle ne revient plus à la compilation suivante.
        const string CleRappelVehiculeFait = "Ranch.RappelVehiculeBeckwood.Fait";

        [InitializeOnLoadMethod]
        static void RappelDansLeDialogueDuVendeur() => EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorPrefs.GetBool(CleRappelVehiculeFait, false)) return;
            var g = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(GrapheConcessionnaire);
            if (g && AjouterRappelVehicule(g)) EditorPrefs.SetBool(CleRappelVehiculeFait, true);
        };

        // Vrai quand le choix est dans le dialogue (ajouté maintenant ou déjà là).
        static bool AjouterRappelVehicule(GrapheDialogue g)
        {
            if (g.cartes.Exists(c => c.type == GrapheDialogue.TypeCarte.Faire && c.lignes.Exists(l => l.fonction == "ramener_vehicule"))) return true;
            var repliques = g.cartes.FindAll(c => c.type == GrapheDialogue.TypeCarte.Replique && c.choix.Count > 0 && GrapheDialogue.Dans(c, ""));
            if (repliques.Count == 0) return false;
            float x = 0f, y = float.MinValue;
            foreach (var r in repliques) { x = Mathf.Max(x, r.position.x); y = Mathf.Max(y, r.position.y); }
            var faire = g.Ajouter(GrapheDialogue.TypeCarte.Faire, new Vector2(x + 450f, y + 260f));
            faire.lignes.Add(new GrapheDialogue.Ligne { fonction = "ramener_vehicule" });
            foreach (var r in repliques)
                r.choix.Insert(Mathf.Max(0, r.choix.Count - 1), new GrapheDialogue.Choix { texte = "J'ai perdu un de mes véhicules.", suivante = faire.id });
            EditorUtility.SetDirty(g);
            AssetDatabase.SaveAssetIfDirty(g);
            ExportYarn.Ecrire(g);
            Debug.Log($"Beckwood Trucks : « J'ai perdu un de mes véhicules. » ajouté au dialogue du vendeur ({repliques.Count} réplique(s)), relié à « Ramener un de ses véhicules au magasin ».", g);
            return true;
        }

        static string NomPrefabVente(string nom) =>
            nom.Contains("citerne") ? "VoitureCiterne" : nom.Contains("Quad") ? "Quad" : "Remorque";

        internal static GameObject PrefabDuConcessionnaire()
        {
            var deja = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabConcessionnaire);
            if (deja) return deja;
            var fiche = FicheDeMarchand(FicheConcessionnaire, "Vendeur de Beckwood Trucks", GrapheConcessionnaire, "VendeurBeckwoodTrucks", new[]
            {
                ("Bonjour @NomJoueur, bienvenue chez Beckwood Trucks. Tout ce qui roule pour le ranch est sur le parking.", new[] { "Voir les véhicules", "Non, au revoir." }),
                ("Ah, @NomJoueur ! Vous revenez voir le parking ?", new[] { "Voir les véhicules", "Pas aujourd'hui." }),
            });
            var remorque = AssetDatabase.LoadAssetAtPath<GameObject>($"{DossierVehiculesPrefabs}/Remorque.prefab");
            var imageRemorque = remorque ? Photographier(remorque, "RemorqueBetail") : null;
            return PrefabDeMarchand(PrefabConcessionnaire, "PnjConcessionnaire", fiche, "Beckwood Trucks", contenu =>
            {
                var boutique = contenu.AddComponent<Boutique>();
                boutique.Regler("Beckwood Trucks", ChargerOuCreerReglages(), new List<Boutique.Article>());
                boutique.Vehicules.Clear();
                // les véhicules : décrits ici ; celui du parking (dans la scène) est relié quand on pose le concessionnaire
                boutique.Vehicules.Add(new Boutique.VehiculeEnVente
                {
                    nom = "Voiture citerne",
                    categorie = "Véhicules de fonction",
                    description = "Une voiture avec une grosse cuve. Remplis-la à la source avec son tuyau et sa pompe, puis vide-la dans les abreuvoirs.",
                    image = AssetDatabase.LoadAssetAtPath<Sprite>($"{DossierGenere}/Icones/VoitureCiterne.png"),
                });
                boutique.Vehicules.Add(new Boutique.VehiculeEnVente
                {
                    nom = "Quad avec remorque",
                    categorie = "Véhicules de fonction",
                    description = "Sa remorque se charge toute seule au stock de la grange et se vide dans un râtelier.",
                    image = AssetDatabase.LoadAssetAtPath<Sprite>($"{DossierGenere}/Icones/Quad.png"),
                });
                boutique.Vehicules.Add(new Boutique.VehiculeEnVente
                {
                    nom = "Remorque à bétail",
                    categorie = "Support véhicule",
                    description = "S'attelle au pick-up : les bêtes y montent au licol, pour les mener au ranch ou à la vente.",
                    image = imageRemorque,
                });
                return boutique;
            });
        }
    }
}
