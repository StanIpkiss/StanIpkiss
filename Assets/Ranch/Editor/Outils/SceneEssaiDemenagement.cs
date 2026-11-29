using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Ranch > Essais > TOUT LANCER : le déménagement » (2026-11-28, Benjamin : « tu pourrais créer une scène pour que je puisse tester
    // rapidement ? une fois validé, tu le mets dans la carte principale »). Assets/Ranch/Scenes/Essais/Demenagement.unity (créée la 1re fois ;
    // « Refaire… » la reconstruit) : un sol, l'heure, John et son interface, le PICK-UP 4x4 (le coffre de sa benne : 6 cases, CoffreVehicule),
    // l'ancien logement du locataire avec ses affaires devant (6 cartons, un fauteuil, une commode : 8, il faut deux voyages), le locataire (un vrai
    // personnage, Gus Whitaker, son dialogue) et la NOUVELLE MAISON à ~65 m, au bout d'un virage (sans toit, porte de 2 m ; la pièce en vert).
    // La mission (DemenagementFox, sur la nouvelle maison) commence au Play ; état dans son inspecteur ; journal Logs/Tests/demenagement.txt.
    // Les cartons, le fauteuil et la commode sont des prefabs provisoires (Prefabs/Objets), à remplacer par les vrais assets.
    public static partial class ConstructeurScene
    {
        const string CheminEssaiDemenagement = "Assets/Ranch/Scenes/Essais/Demenagement.unity";

        [OutilRanch("Ranch/Essais/TOUT LANCER : le déménagement")]
        static void ToutLancerDemenagement()
        {
            if (ApresLePlay(ToutLancerDemenagement)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(CheminEssaiDemenagement)) ConstruireEssaiDemenagement();
            else EditorSceneManager.OpenScene(CheminEssaiDemenagement);
            if (!File.Exists(CheminEssaiDemenagement)) return;
            ImagesDesAffaires();   // (des affaires faites avant le coffre n'avaient pas d'image)
            var mission = Object.FindAnyObjectByType<DemenagementFox>();
            if (mission) Selection.activeGameObject = mission.gameObject;
            Debug.Log("Ranch : essai du déménagement : Play. Porte les affaires ([E]), range-les dans la benne du pick-up ([E] en la visant), conduis jusqu'à la maison au bout du champ, porte tout dedans. État dans l'inspecteur de « Nouvelle maison » ; journal Logs/Tests/demenagement.txt.");
            EditorApplication.EnterPlaymode();
        }

        [OutilRanch("Ranch/Essais/Refaire la scène d'essai du déménagement")]
        static void RefaireEssaiDemenagement()
        {
            if (ApresLePlay(RefaireEssaiDemenagement)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConstruireEssaiDemenagement();
        }

        static void ConstruireEssaiDemenagement()
        {
            // les assets se chargent APRÈS NewScene (elle les décharge)
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            ConstruireEnvironnement(m, m.prairie);

            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);

            ConstruireJoueur(m, reglages, new Vector3(0f, 0.05f, -6f), out _, out var mains, out var interaction);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);
            ConstruireAffichageHeure(temps);
            BrancherClicsInterface();

            // le pick-up, à côté de John
            var prefabPickUp = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Vehicules/PickUp4x4.prefab");
            if (prefabPickUp)
            {
                var v = (GameObject)PrefabUtility.InstantiatePrefab(prefabPickUp, scene);
                v.transform.SetPositionAndRotation(new Vector3(5f, 0.05f, -2f), Quaternion.LookRotation(Vector3.forward));
            }
            else Debug.LogWarning("Essai du déménagement : pas de prefab PickUp4x4.");

            // l'ancien logement (décor provisoire) et les affaires devant
            var bois = MateriauExistant("DemenagementBois", new Color(0.55f, 0.42f, 0.3f));
            var ancien = new GameObject("Ancien logement").transform;
            ancien.position = new Vector3(-8f, 0f, 7f);
            Bloc(PrimitiveType.Cube, "Murs", ancien, new Vector3(0f, 1.5f, 0f), new Vector3(5f, 3f, 4f), bois);
            Bloc(PrimitiveType.Cube, "Toit", ancien, new Vector3(0f, 3.1f, 0f), new Vector3(5.4f, 0.2f, 4.4f), MateriauExistant("DemenagementToit", new Color(0.3f, 0.3f, 0.32f)));

            var carton = PrefabCarton();
            var fauteuil = PrefabFauteuil();
            var commode = PrefabCommode();
            ImagesDesAffaires();
            var affaires = new System.Collections.Generic.List<ObjetTransportable>();
            void Poser(GameObject prefab, Vector3 ou, float angle)
            {
                if (!prefab) return;
                var o = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                o.transform.SetPositionAndRotation(ou, Quaternion.Euler(0f, angle, 0f));
                affaires.Add(o.GetComponent<ObjetTransportable>());
            }
            for (int i = 0; i < 6; i++) Poser(carton, new Vector3(-6.5f + (i % 3) * 0.8f, 0.01f, 3.5f - (i / 3) * 0.8f), Random.Range(-15f, 15f));
            Poser(fauteuil, new Vector3(-9.5f, 0.01f, 3.6f), 160f);
            Poser(commode, new Vector3(-9.5f, 0.01f, 2f), 180f);

            // le locataire : un vrai personnage (sa fiche, son corps, son dialogue)
            var locataire = PrefabLocataire();
            if (locataire)
            {
                var l = (GameObject)PrefabUtility.InstantiatePrefab(locataire, scene);
                l.transform.SetPositionAndRotation(new Vector3(-3.5f, 0f, 4.5f), Quaternion.LookRotation(Vector3.back));
            }

            // la nouvelle maison : au bout du champ, après un virage (sans toit pour voir dedans ; porte de 2 m vers le sud)
            var maison = new GameObject("Nouvelle maison").transform;
            maison.SetPositionAndRotation(new Vector3(35f, 0f, 55f), Quaternion.identity);
            var murs = MateriauExistant("DemenagementMurs", new Color(0.85f, 0.82f, 0.74f));
            Bloc(PrimitiveType.Cube, "Plancher", maison, new Vector3(0f, 0.05f, 0f), new Vector3(6.4f, 0.1f, 6.4f), bois);
            Bloc(PrimitiveType.Cube, "Mur nord", maison, new Vector3(0f, 1.35f, 3.1f), new Vector3(6.4f, 2.7f, 0.2f), murs);
            Bloc(PrimitiveType.Cube, "Mur est", maison, new Vector3(3.1f, 1.35f, 0f), new Vector3(0.2f, 2.7f, 6.4f), murs);
            Bloc(PrimitiveType.Cube, "Mur ouest", maison, new Vector3(-3.1f, 1.35f, 0f), new Vector3(0.2f, 2.7f, 6.4f), murs);
            Bloc(PrimitiveType.Cube, "Mur sud gauche", maison, new Vector3(-2.1f, 1.35f, -3.1f), new Vector3(2.2f, 2.7f, 0.2f), murs);
            Bloc(PrimitiveType.Cube, "Mur sud droit", maison, new Vector3(2.1f, 1.35f, -3.1f), new Vector3(2.2f, 2.7f, 0.2f), murs);
            Bloc(PrimitiveType.Cube, "Linteau", maison, new Vector3(0f, 2.45f, -3.1f), new Vector3(2f, 0.5f, 0.2f), murs);
            // un mur de champ à contourner : on arrive à la maison par un virage
            Bloc(PrimitiveType.Cube, "Clôture du champ", null, new Vector3(18f, 0.6f, 30f), new Vector3(30f, 1.2f, 0.3f), bois);

            var mission = maison.gameObject.AddComponent<DemenagementFox>();
            Regler(mission, "centre", p => p.vector3Value = new Vector3(0f, 1.3f, 0f));
            Regler(mission, "taille", p => p.vector3Value = new Vector3(6f, 2.6f, 6f));
            Regler(mission, "commencerSeule", p => p.boolValue = true);
            var so = new SerializedObject(mission);
            var liste = so.FindProperty("affaires");
            liste.arraySize = affaires.Count;
            for (int i = 0; i < affaires.Count; i++) liste.GetArrayElementAtIndex(i).objectReferenceValue = affaires[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(CheminEssaiDemenagement));
            EditorSceneManager.SaveScene(scene, CheminEssaiDemenagement);
            Selection.activeGameObject = mission.gameObject;
            Debug.Log($"Scène d'essai du déménagement : {CheminEssaiDemenagement} ({affaires.Count} affaires).");
        }

        // ───── Les affaires (prefabs provisoires, Prefabs/Objets ; créés une fois, jamais écrasés) ─────

        static GameObject PrefabCarton() => PrefabModele("Carton", () =>
        {
            var t = new GameObject("Carton").transform;
            var brun = MateriauExistant("Carton", new Color(0.72f, 0.55f, 0.36f));
            Bloc(PrimitiveType.Cube, "Boite", t, new Vector3(0f, 0.2f, 0f), new Vector3(0.5f, 0.4f, 0.45f), brun);
            Bloc(PrimitiveType.Cube, "Scotch", t, new Vector3(0f, 0.405f, 0f), new Vector3(0.08f, 0.01f, 0.46f), MateriauExistant("Scotch", new Color(0.85f, 0.78f, 0.6f)), false);
            Transportable(t, "le carton", 1, 0.85f, 1f, 8f, new Vector3(0f, -0.55f, 0.6f));
            return t;
        }, DossierObjets);

        static GameObject PrefabFauteuil() => PrefabModele("Fauteuil", () =>
        {
            var t = new GameObject("Fauteuil").transform;
            var tissu = MateriauExistant("FauteuilTissu", new Color(0.5f, 0.2f, 0.18f));
            Bloc(PrimitiveType.Cube, "Assise", t, new Vector3(0f, 0.22f, 0f), new Vector3(0.8f, 0.44f, 0.8f), tissu);
            Bloc(PrimitiveType.Cube, "Dossier", t, new Vector3(0f, 0.7f, -0.32f), new Vector3(0.8f, 0.55f, 0.16f), tissu);
            Bloc(PrimitiveType.Cube, "Accoudoir gauche", t, new Vector3(-0.34f, 0.56f, 0.04f), new Vector3(0.12f, 0.24f, 0.72f), tissu);
            Bloc(PrimitiveType.Cube, "Accoudoir droit", t, new Vector3(0.34f, 0.56f, 0.04f), new Vector3(0.12f, 0.24f, 0.72f), tissu);
            Transportable(t, "le fauteuil", 2, 0.65f, 1.4f, 25f, new Vector3(0f, -0.8f, 0.85f));
            return t;
        }, DossierObjets);

        static GameObject PrefabCommode() => PrefabModele("Commode", () =>
        {
            var t = new GameObject("Commode").transform;
            var bois = MateriauExistant("CommodeBois", new Color(0.42f, 0.28f, 0.17f));
            Bloc(PrimitiveType.Cube, "Corps", t, new Vector3(0f, 0.4f, 0f), new Vector3(1f, 0.8f, 0.5f), bois);
            var poignee = MateriauExistant("CommodePoignees", new Color(0.8f, 0.7f, 0.4f));
            for (int i = 0; i < 3; i++)
                Bloc(PrimitiveType.Cube, $"Poignee {i + 1}", t, new Vector3(0f, 0.17f + i * 0.24f, 0.255f), new Vector3(0.2f, 0.03f, 0.02f), poignee, false);
            Transportable(t, "la commode", 2, 0.6f, 1.7f, 35f, new Vector3(0f, -0.75f, 0.85f));
            return t;
        }, DossierObjets);

        // ───── Les objets des Reed (2026-11-29 : leurs services ; prefabs provisoires, Prefabs/Objets ; créés une fois, jamais écrasés) ─────

        static GameObject PrefabCaisseArmes() => PrefabModele("CaisseArmes", () =>
        {
            var t = new GameObject("CaisseArmes").transform;
            var bois = MateriauExistant("CaisseArmesBois", new Color(0.32f, 0.36f, 0.24f));
            var fer = MateriauExistant("CaisseArmesFer", new Color(0.2f, 0.2f, 0.22f));
            Bloc(PrimitiveType.Cube, "Caisse", t, new Vector3(0f, 0.25f, 0f), new Vector3(0.95f, 0.5f, 0.5f), bois);
            Bloc(PrimitiveType.Cube, "Cerclage gauche", t, new Vector3(-0.3f, 0.25f, 0f), new Vector3(0.05f, 0.52f, 0.52f), fer, false);
            Bloc(PrimitiveType.Cube, "Cerclage droit", t, new Vector3(0.3f, 0.25f, 0f), new Vector3(0.05f, 0.52f, 0.52f), fer, false);
            Transportable(t, "la caisse d'armes", 1, 0.75f, 1f, 20f, new Vector3(0f, -0.6f, 0.7f));
            return t;
        }, DossierObjets);

        static GameObject PrefabMoteur() => PrefabModele("MoteurCasse", () =>
        {
            var t = new GameObject("MoteurCasse").transform;
            var metal = MateriauExistant("CasseTole", new Color(0.42f, 0.45f, 0.48f));
            var rouille = MateriauExistant("CasseRouille", new Color(0.5f, 0.3f, 0.2f));
            Bloc(PrimitiveType.Cube, "Bloc", t, new Vector3(0f, 0.28f, 0f), new Vector3(0.7f, 0.56f, 0.55f), metal);
            Bloc(PrimitiveType.Cube, "Culasse", t, new Vector3(0f, 0.6f, 0f), new Vector3(0.55f, 0.12f, 0.4f), rouille, false);
            Transportable(t, "le moteur", 1, 0.6f, 1f, 40f, new Vector3(0f, -0.65f, 0.7f));
            return t;
        }, DossierObjets);

        static GameObject PrefabRoue() => PrefabModele("RoueCasse", () =>
        {
            var t = new GameObject("RoueCasse").transform;
            var pneu = MateriauExistant("CassePneu", new Color(0.1f, 0.1f, 0.1f));
            var jante = MateriauExistant("CasseTole", new Color(0.42f, 0.45f, 0.48f));
            // couchée à plat (on la porte ainsi)
            Bloc(PrimitiveType.Cylinder, "Pneu", t, new Vector3(0f, 0.14f, 0f), new Vector3(0.75f, 0.14f, 0.75f), pneu);
            Bloc(PrimitiveType.Cylinder, "Jante", t, new Vector3(0f, 0.15f, 0f), new Vector3(0.42f, 0.15f, 0.42f), jante, false);
            Transportable(t, "la roue", 1, 0.85f, 1f, 15f, new Vector3(0f, -0.55f, 0.65f));
            CollidersConvexes(t.gameObject);
            return t;
        }, DossierObjets);

        // (2026-11-29, Benjamin : « il n'y a que 2 pièces sur 4 » : les roues traversaient le sol — un MeshCollider pas convexe ne tombe pas
        // avec un Rigidbody, Unity l'ignore) : tout MeshCollider d'un objet qu'on transporte est convexe. Vrai si quelque chose a changé.
        static bool CollidersConvexes(GameObject o)
        {
            bool change = false;
            foreach (var c in o.GetComponentsInChildren<MeshCollider>(true))
                if (!c.convex) { c.convex = true; change = true; }
            return change;
        }

        // Les prefabs d'objets transportables déjà faits : leurs MeshCollider rendus convexes (une fois ; rien d'autre n'est touché).
        static void ReparerCollidersTransportables()
        {
            foreach (var nom in new[] { "RoueCasse", "MoteurCasse", "PortiereCasse", "CaisseArmes", "Carton", "Fauteuil", "Commode" })
            {
                var prefab = TrouverPrefab(nom);
                if (!prefab || prefab.GetComponentsInChildren<MeshCollider>(true).Length == 0) continue;
                string chemin = AssetDatabase.GetAssetPath(prefab);
                var contenu = PrefabUtility.LoadPrefabContents(chemin);
                try
                {
                    if (CollidersConvexes(contenu))
                    {
                        PrefabUtility.SaveAsPrefabAsset(contenu, chemin);
                        Debug.Log($"Ranch : {nom} : collider rendu convexe (il traversait le sol).", prefab);
                    }
                }
                finally { PrefabUtility.UnloadPrefabContents(contenu); }
            }
        }

        static GameObject PrefabPortiere() => PrefabModele("PortiereCasse", () =>
        {
            var t = new GameObject("PortiereCasse").transform;
            var rouille = MateriauExistant("CasseRouille", new Color(0.5f, 0.3f, 0.2f));
            Bloc(PrimitiveType.Cube, "Portiere", t, new Vector3(0f, 0.06f, 0f), new Vector3(1.1f, 0.12f, 0.85f), rouille);
            Transportable(t, "la portière", 1, 0.8f, 1f, 18f, new Vector3(0f, -0.6f, 0.75f));
            return t;
        }, DossierObjets);

        // L'acheteur des armes : un vrai personnage (sa fiche, son corps, son dialogue de base) ; créé une fois.
        static GameObject PrefabAcheteurArmes()
        {
            CreerPnjQuiParle("AcheteurArmesReed", "TenueAcheteur", new Color(0.3f, 0.3f, 0.34f), "rien : le contrat des Reed le pose devant une maison au hasard");
            var prefab = TrouverPrefab("AcheteurArmesReed");
            if (!prefab) return null;
            var fiche = FichePersonnage("Assets/Ranch/CreatorPersonnages/AcheteurArmesReed.asset", "Russ Calloway", 21, prefab);
            if (!fiche) return prefab;
            if (!fiche.dialogue) { fiche.dialogue = DialogueAcheteurArmes(fiche); EditorUtility.SetDirty(fiche); }
            if (fiche.porteur != prefab) { fiche.porteur = prefab; EditorUtility.SetDirty(fiche); }
            AssetDatabase.SaveAssetIfDirty(fiche);
            HabillagePrefab.Appliquer(fiche);
            return TrouverPrefab("AcheteurArmesReed");
        }

        static GrapheDialogue DialogueAcheteurArmes(ProfilPnj fiche)
        {
            const string chemin = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/AcheteurArmesReed.asset";
            var g = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(chemin);
            if (g) return g;
            g = ScriptableObject.CreateInstance<GrapheDialogue>();
            g.titre = "AcheteurArmesReed";
            g.personnage = fiche;
            var debut = g.Debut;
            var si = g.Ajouter(GrapheDialogue.TypeCarte.Si, Vector2.zero);
            si.lignes.Add(new GrapheDialogue.Ligne { fonction = "armes_reed_livrees" });
            var merci = g.Ajouter(GrapheDialogue.TypeCarte.Replique, Vector2.zero);
            merci.texte = "Tout est là. Dites aux Reed que je suis content.";
            var attente = g.Ajouter(GrapheDialogue.TypeCarte.Replique, Vector2.zero);
            attente.texte = "Vous venez de la part des Reed ? Posez les caisses là, sur la pelouse.";
            var fin = g.Ajouter(GrapheDialogue.TypeCarte.Fin, Vector2.zero);
            debut.suivante = si.id;
            si.suivante = merci.id;
            si.sinon = attente.id;
            merci.suivante = fin.id;
            attente.suivante = fin.id;
            Directory.CreateDirectory(Path.GetDirectoryName(chemin));
            AssetDatabase.CreateAsset(g, chemin);
            RangementCartes.Ranger(g, null, RangementCartes.TailleEstimee);
            EditorUtility.SetDirty(g);
            AssetDatabase.SaveAssetIfDirty(g);
            ExportYarn.Ecrire(g);
            return g;
        }

        // Les objets et l'acheteur des Reed : créés s'ils manquent, leur image de case, et les réglages remplis s'ils sont vides.
        static void PreparerReed()
        {
            var caisse = PrefabCaisseArmes();
            var moteur = PrefabMoteur();
            var roue = PrefabRoue();
            var portiere = PrefabPortiere();
            var acheteur = PrefabAcheteurArmes();
            ReparerCollidersTransportables();
            foreach (var p in new[] { caisse, moteur, roue, portiere }) ImageAffaire(p);
            var reglages = ReglagesRanch.Charges;
            if (!reglages) return;
            var so = new SerializedObject(reglages);
            bool change = false;
            void Liste(string champ, GameObject[] modeles)
            {
                var l = so.FindProperty(champ);
                if (l.arraySize > 0 || System.Array.Exists(modeles, m => !m)) return;
                l.arraySize = modeles.Length;
                for (int i = 0; i < modeles.Length; i++) l.GetArrayElementAtIndex(i).objectReferenceValue = modeles[i];
                change = true;
            }
            Liste("caissesArmesReed", new[] { caisse, caisse, caisse, caisse });
            Liste("piecesCasseReed", new[] { moteur, roue, roue, portiere });
            var a = so.FindProperty("acheteurArmesReed");
            if (!a.objectReferenceValue && acheteur) { a.objectReferenceValue = acheteur; change = true; }
            if (!change) return;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(reglages);
            AssetDatabase.SaveAssetIfDirty(reglages);
            Debug.Log("Ranch : ReglagesRanch > Les Reed : 4 caisses d'armes, l'acheteur (Russ Calloway), 4 pièces de la casse (moteur, 2 roues, portière).", reglages);
        }

        static void Transportable(Transform t, string nom, int places, float vitesse, float tenue, float masse, Vector3 porte)
        {
            var o = t.gameObject.AddComponent<ObjetTransportable>();   // (son Rigidbody vient avec)
            t.GetComponent<Rigidbody>().mass = masse;
            Regler(o, "nom", p => p.stringValue = nom);
            Regler(o, "facteurVitesse", p => p.floatValue = vitesse);
            Regler(o, "positionPorte", p => p.vector3Value = porte);
        }

        // Son image pour les cases du coffre : une photo du prefab, faite seulement s'il n'en a pas (rien d'autre n'est touché). Vrai si faite.
        static bool ImageAffaire(GameObject prefab)
        {
            var o = prefab ? prefab.GetComponent<ObjetTransportable>() : null;
            if (!o || o.Image) return false;
            var photo = Photographier(prefab, "Affaire " + prefab.name);
            if (!photo) return false;
            var so = new SerializedObject(o);
            so.FindProperty("image").objectReferenceValue = photo;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(prefab);
            AssetDatabase.SaveAssetIfDirty(prefab);
            Debug.Log($"Essai du déménagement : image de {prefab.name} faite (cases du coffre).", prefab);
            return true;
        }

        static void ImagesDesAffaires()
        {
            foreach (var nom in new[] { "Carton", "Fauteuil", "Commode" }) ImageAffaire(TrouverPrefab(nom));
        }

        // ───── L'essai du déménagement DU CONTRAT (2026-11-28, Benjamin : « fais le bouton TOUT LANCER ») : jamais sur la carte principale
        // (elle a figé Unity, règle du 2026-11-25) : une petite scène avec le même système — un quartier de 8 maisons au bord d'une rue
        // (« Quartier résidentiel », des « Lot » comme ceux de la carte : façade vers +Z, porte en (−2, 0, 4), trottoir vers z 10,3), la
        // dette, le contrat des Fox. EssaiDemenagementContrat rachète la dette, donne les services et amène John devant l'ancienne maison. ─────
        const string CheminEssaiDemenagementContrat = "Assets/Ranch/Scenes/Essais/DemenagementContrat.unity";

        [OutilRanch("Ranch/Essais/TOUT LANCER : le déménagement du contrat des Fox (quartier)")]
        static void ToutLancerDemenagementContrat()
        {
            if (ApresLePlay(ToutLancerDemenagementContrat)) return;
            if (!PreparerQuartierDuContrat(EssaiDemenagementContrat.Mission.Demenagement)) return;
            Debug.Log("Ranch : essai du déménagement du contrat : Play. John arrive devant l'ancienne maison du locataire ; la nouvelle est tirée au hasard (zone jaune, boussole). État dans l'inspecteur de « Essai du déménagement (contrat) ».");
            EditorApplication.EnterPlaymode();
        }

        // (2026-11-29, Benjamin : la mission « Faire payer des habitants » rendue jouable) : le même quartier, John amené devant la maison d'un
        // habitant qui doit de l'argent ; l'argent se remet au PATRON des Fox, au bout de la rue.
        [OutilRanch("Ranch/Essais/TOUT LANCER : faire payer les habitants (contrat des Fox, quartier)")]
        static void ToutLancerFairePayer()
        {
            if (ApresLePlay(ToutLancerFairePayer)) return;
            if (!PreparerQuartierDuContrat(EssaiDemenagementContrat.Mission.FairePayer)) return;
            Debug.Log("Ranch : essai « faire payer les habitants » : Play. John arrive devant la maison d'un habitant qui doit de l'argent (l'autre : boussole) ; l'argent se remet au patron des Fox, au bout de la rue. État dans l'inspecteur de « Essai du déménagement (contrat) ».");
            EditorApplication.EnterPlaymode();
        }

        // (2026-11-29, Benjamin : « refaisons les missions des Reed ») : le même quartier, la dette aux Hill, John devant le chef des Reed (au
        // bout ouest de la rue) ; le pick-up de la mission est posé devant une maison au hasard quand le chef la confie.
        [OutilRanch("Ranch/Essais/TOUT LANCER : ramener la voiture aux Reed (quartier)")]
        static void ToutLancerReed()
        {
            if (ApresLePlay(ToutLancerReed)) return;
            if (!PreparerQuartierDuContrat(EssaiDemenagementContrat.Mission.Reed)) return;
            Debug.Log("Ranch : essai des Reed : Play. John arrive devant le chef des Reed : parle-lui de ta dette, récupère le pick-up (boussole), ramène-le dans l'anneau jaune devant lui. Étapes aussi dans [F8] > Missions.");
            EditorApplication.EnterPlaymode();
        }

        // (2026-11-29, Benjamin : essayer la fin du contrat sans tout faire) : en Play, toutes les missions du contrat sauf « faire payer » sont
        // marquées faites ; il ne reste que les habitants, puis « Voir la secrétaire pour les missions ».
        [OutilRanch("Ranch/Essais/Contrat des Fox : finir toutes les missions sauf faire payer (en Play)")]
        static void FinirMissionsSaufFairePayer()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("Contrat des Fox : à utiliser en Play (lance d'abord « TOUT LANCER : faire payer les habitants »)."); return; }
            if (!ContratFox.EnCours) { Debug.LogWarning("Contrat des Fox : pas de contrat en cours dans cette scène."); return; }
            ContratFox.EssaiFaireToutSauf(GenreServiceFox.Habitant);
        }

        // Ouvre (ou fait) le quartier d'essai, le complète (patron, habitants à faire payer), règle la mission de l'essai, enregistre. Faux : annulé.
        static bool PreparerQuartierDuContrat(EssaiDemenagementContrat.Mission mission)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            // les habitants à faire payer : leurs prefabs (vrais personnages) et la liste des réglages, s'ils manquent
            var reglages = ReglagesRanch.Charges;
            if (reglages && (reglages.habitantsDebiteursFox == null || reglages.habitantsDebiteursFox.Length < HabitantsDebiteurs.Length)) CreerHabitantDebiteurFox();
            if (!File.Exists(CheminEssaiDemenagementContrat)) ConstruireEssaiDemenagementContrat();
            else EditorSceneManager.OpenScene(CheminEssaiDemenagementContrat);
            if (!File.Exists(CheminEssaiDemenagementContrat)) return false;
            // la scène faite avant le 2026-11-28 (maisons hors du sol, on tombait) : refaite (elle est entièrement faite par le code)
            var groupe = GameObject.Find(QuartierResidentiel.NomGroupe);
            if (groupe && !VerifierSolDuQuartier(groupe.transform))
            {
                Debug.Log("Essai du contrat (quartier) : la scène avait des maisons hors du sol : elle est refaite.");
                ConstruireEssaiDemenagementContrat();
            }
            AjouterPatronAuQuartier();
            PreparerReed();   // (dans la scène d'essai : les prefabs se fabriquent ici, pas dans la carte)
            var essai = Object.FindAnyObjectByType<EssaiDemenagementContrat>();
            if (essai)
            {
                Regler(essai, "amener", p => p.enumValueIndex = (int)mission);
                Selection.activeGameObject = essai.gameObject;
            }
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            return true;
        }

        // Le patron des Fox (son prefab, son dialogue : ceux de Benjamin) au bout de la rue, pour lui remettre l'argent des habitants. Ajouté
        // une fois.
        static void AjouterPatronAuQuartier()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!GameObject.Find("Patron des Fox (essai)"))
            {
                var prefab = TrouverPrefab("PatronFox");
                if (!prefab) Debug.LogWarning("Essai du contrat (quartier) : pas de prefab PatronFox : l'argent des habitants ne pourra pas être remis.");
                else
                {
                    var patron = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    patron.name = "Patron des Fox (essai)";
                    patron.transform.SetPositionAndRotation(new Vector3(36f, 0f, 4.5f), Quaternion.LookRotation(Vector3.left));
                    Debug.Log("Essai du contrat (quartier) : le patron des Fox est au bout de la rue (x 36), pour lui remettre l'argent.", patron);
                }
            }
            // (2026-11-29) la secrétaire à côté (« Voir la secrétaire pour les missions ») et le repère « FOX REALTY » que vise la boussole
            // (sur la carte : l'agence). Sans bureau du patron ici, elle ne peut pas l'y emmener : on parle au patron, juste à côté.
            if (!GameObject.Find("Secrétaire des Fox (essai)"))
            {
                var prefab = TrouverPrefab("SecretaireFox");
                if (!prefab) Debug.LogWarning("Essai du contrat (quartier) : pas de prefab SecretaireFox.");
                else
                {
                    var secretaire = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    secretaire.name = "Secrétaire des Fox (essai)";
                    secretaire.transform.SetPositionAndRotation(new Vector3(33f, 0f, 4.5f), Quaternion.LookRotation(Vector3.left));
                }
            }
            if (!GameObject.Find(ContratFox.NomAgence))
            {
                var repere = new GameObject(ContratFox.NomAgence);
                repere.transform.position = new Vector3(34.5f, 0f, 4.5f);
            }
            // (2026-11-29) le chef des Reed (son prefab, son dialogue « ChefDesReed ») au bout ouest de la rue, face à elle (l'anneau jaune
            // à 7 m devant lui, sur la rue), et la mission des Reed (sur la carte, elle se pose seule)
            AjouterDesertAuQuartier(scene);
            // le chef des Reed : devant leur grange, au domaine (l'anneau jaune à 7 m devant lui, vers la rue)
            var chefReed = GameObject.Find("Chef des Reed (essai)");
            if (!chefReed)
            {
                var prefab = TrouverPrefab("ChefReed");
                if (!prefab) Debug.LogWarning("Essai (quartier) : pas de prefab ChefReed : pas de mission des Reed.");
                else
                {
                    chefReed = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    chefReed.name = "Chef des Reed (essai)";
                }
            }
            if (chefReed) chefReed.transform.SetPositionAndRotation(DomaineReed + new Vector3(0f, 0f, 3f), Quaternion.LookRotation(Vector3.forward));
            if (!Object.FindAnyObjectByType<VolReed>()) new GameObject("Vol pour les Reed").AddComponent<VolReed>();
            if (!Object.FindAnyObjectByType<ContratReed>()) new GameObject("Contrat des Reed").AddComponent<ContratReed>();
        }

        // ───── Le désert des Reed dans le quartier d'essai (2026-11-29, Benjamin : « commence par la scène d'essai » ; les missions des Reed :
        // la voiture, les caisses d'armes, les pièces de la casse) : le DOMAINE DES REED au sud-ouest (leur grange ; le chef devant) et la
        // CASSE AUTO au sud-est (des carcasses), aux mêmes noms que sur la carte (« Domaine des Reed », « Casse auto ») ; décor provisoire,
        // tout à moins de 45 m du centre (le sol des essais : 100 × 100 m). Ajoutés une fois. ─────
        static readonly Vector3 DomaineReed = new Vector3(-26f, 0f, -34f), CasseAuto = new Vector3(26f, 0f, -34f);

        static void AjouterDesertAuQuartier(UnityEngine.SceneManagement.Scene scene)
        {
            if (!GameObject.Find("Domaine des Reed"))
            {
                var domaine = new GameObject("Domaine des Reed").transform;
                domaine.position = DomaineReed;
                var sable = MateriauExistant("DesertSable", new Color(0.78f, 0.66f, 0.45f));
                var planches = MateriauExistant("GrangeReed", new Color(0.45f, 0.28f, 0.2f));
                var toit = MateriauExistant("DemenagementToit", new Color(0.3f, 0.3f, 0.32f));
                Bloc(PrimitiveType.Cube, "Sol du domaine", domaine, new Vector3(0f, 0.01f, 0f), new Vector3(22f, 0.02f, 18f), sable, false);
                Bloc(PrimitiveType.Cube, "Grange des Reed", domaine, new Vector3(0f, 2.2f, -5f), new Vector3(12f, 4.4f, 7f), planches);
                Bloc(PrimitiveType.Cube, "Toit de la grange", domaine, new Vector3(0f, 4.55f, -5f), new Vector3(12.6f, 0.3f, 7.6f), toit, false);
                // un vieil enclos de piquets autour
                for (int i = 0; i < 12; i++)
                {
                    float x = -10f + i * (20f / 11f);
                    Bloc(PrimitiveType.Cube, $"Piquet {i + 1}", domaine, new Vector3(x, 0.6f, -8.8f), new Vector3(0.15f, 1.2f, 0.15f), planches);
                }
                Debug.Log("Essai (quartier) : le domaine des Reed est au sud-ouest (x −26, z −34).");
            }
            if (!GameObject.Find("Casse auto"))
            {
                var casse = new GameObject("Casse auto").transform;
                casse.position = CasseAuto;
                var sable = MateriauExistant("DesertSable", new Color(0.78f, 0.66f, 0.45f));
                var rouille = MateriauExistant("CasseRouille", new Color(0.5f, 0.3f, 0.2f));
                var tole = MateriauExistant("CasseTole", new Color(0.42f, 0.45f, 0.48f));
                Bloc(PrimitiveType.Cube, "Sol de la casse", casse, new Vector3(0f, 0.01f, 0f), new Vector3(22f, 0.02f, 18f), sable, false);
                // des carcasses de voitures (empilées par endroits)
                var carcasses = new (Vector3 p, float angle, Material m)[]
                {
                    (new Vector3(-6f, 0.7f, -5f), 10f, rouille), (new Vector3(-6f, 2.0f, -5f), -8f, tole),
                    (new Vector3(-1f, 0.7f, -6f), 85f, tole), (new Vector3(5f, 0.7f, -5f), 30f, rouille),
                    (new Vector3(7f, 0.7f, 1f), -60f, tole), (new Vector3(-8f, 0.7f, 2f), 100f, rouille),
                };
                int n = 0;
                foreach (var (p, angle, m) in carcasses)
                {
                    var c = Bloc(PrimitiveType.Cube, $"Carcasse {++n}", casse, p, new Vector3(1.9f, 1.3f, 4.4f), m);
                    c.transform.localRotation = Quaternion.Euler(0f, angle, 0f);
                }
                Debug.Log("Essai (quartier) : la casse auto est au sud-est (x 26, z −34).");
            }
        }

        [OutilRanch("Ranch/Essais/Refaire la scène d'essai du déménagement du contrat")]
        static void RefaireEssaiDemenagementContrat()
        {
            if (ApresLePlay(RefaireEssaiDemenagementContrat)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConstruireEssaiDemenagementContrat();
        }

        static void ConstruireEssaiDemenagementContrat()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            ConstruireEnvironnement(m, m.prairie);

            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);

            ConstruireJoueur(m, reglages, new Vector3(0f, 0.05f, 0f), out _, out var mains, out var interaction);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);
            ConstruireAffichageHeure(temps);
            BrancherClicsInterface();

            // la dette et le contrat des Fox (sur la carte, ils se posent seuls ; ici, posés à la main)
            new GameObject("Dette envers les Hill").AddComponent<Dette>();
            new GameObject("Contrat des Fox").AddComponent<ContratFox>();

            // la rue (le long de X, en z 0) et 8 maisons, 4 de chaque côté, façade vers la rue. TOUT SUR LE SOL (2026-11-28, Benjamin : « la
            // map n'a aucune collision, je tombe » : le sol des essais fait 100 × 100 m, murs invisibles à 48 m ; les 8 maisons en ligne allaient
            // jusqu'à x 112) : maisons de x −24 à 24, pelouses et trottoirs à moins de 15 m de la rue.
            var bitume = MateriauExistant("DemenagementRue", new Color(0.25f, 0.25f, 0.27f));
            Bloc(PrimitiveType.Cube, "Rue", null, new Vector3(0f, 0.01f, 0f), new Vector3(90f, 0.02f, 6f), bitume, false);
            var quartier = new GameObject(QuartierResidentiel.NomGroupe).transform;
            var murs = MateriauExistant("DemenagementMurs", new Color(0.85f, 0.82f, 0.74f));
            var toit = MateriauExistant("DemenagementToit", new Color(0.3f, 0.3f, 0.32f));
            var bois = MateriauExistant("DemenagementBois", new Color(0.55f, 0.42f, 0.3f));
            for (int i = 0; i < 8; i++)
            {
                var lot = new GameObject($"Lot {i + 1}").transform;
                lot.SetParent(quartier, false);
                bool nord = i < 4;
                float x = -24f + (i % 4) * 16f;
                // +Z du lot vers la rue : au nord, il regarde vers −Z ; au sud, vers +Z
                lot.SetPositionAndRotation(new Vector3(x, 0f, nord ? 14f : -14f), Quaternion.Euler(0f, nord ? 180f : 0f, 0f));
                Bloc(PrimitiveType.Cube, "Maison", lot, new Vector3(0f, 1.6f, -0.5f), new Vector3(8f, 3.2f, 7f), murs);
                Bloc(PrimitiveType.Cube, "Toit", lot, new Vector3(0f, 3.3f, -0.5f), new Vector3(8.6f, 0.2f, 7.6f), toit, false);
                Bloc(PrimitiveType.Cube, "Porte", lot, new Vector3(-2f, 1.05f, 3.02f), new Vector3(1f, 2.1f, 0.06f), bois, false);
            }

            // le pick-up (l'essai le gare devant l'ancienne maison)
            Vehicule pickUp = null;
            var prefabPickUp = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Vehicules/PickUp4x4.prefab");
            if (prefabPickUp)
            {
                var v = (GameObject)PrefabUtility.InstantiatePrefab(prefabPickUp, scene);
                v.transform.SetPositionAndRotation(new Vector3(6f, 0.05f, 0f), Quaternion.LookRotation(Vector3.right));
                pickUp = v.GetComponent<Vehicule>();
            }
            else Debug.LogWarning("Essai du déménagement du contrat : pas de prefab PickUp4x4.");

            var essai = new GameObject("Essai du déménagement (contrat)").AddComponent<EssaiDemenagementContrat>();
            if (pickUp) Lier(essai, "pickUp", pickUp);
            VerifierSolDuQuartier(quartier);

            Directory.CreateDirectory(Path.GetDirectoryName(CheminEssaiDemenagementContrat));
            EditorSceneManager.SaveScene(scene, CheminEssaiDemenagementContrat);
            Selection.activeGameObject = essai.gameObject;
            Debug.Log($"Scène d'essai du déménagement du contrat : {CheminEssaiDemenagementContrat} (8 maisons, dette, contrat des Fox).");
        }

        // Du sol sous chaque endroit où l'essai pose quelque chose (trottoir de John, pelouse des affaires et de la zone, place du pick-up),
        // pour chaque maison (2026-11-28, Benjamin : « je tombe, fais attention ») : la console dit ce qui manque. Vrai si tout a du sol.
        static bool VerifierSolDuQuartier(Transform quartier)
        {
            Physics.SyncTransforms();   // (objets tout juste créés, hors Play : la physique doit les voir)
            var manques = new System.Collections.Generic.List<string>();
            int points = 0;
            foreach (Transform lot in quartier)
            {
                var endroits = new (string, Vector3)[]
                {
                    ("trottoir", lot.TransformPoint(new Vector3(0f, 0f, 10.3f))),
                    ("pelouse, affaires", lot.TransformPoint(new Vector3(-0.6f, 0f, 6f))),
                    ("pelouse, coin de la zone", lot.TransformPoint(new Vector3(3.3f, 0f, 9.45f))),
                    ("pick-up", lot.TransformPoint(new Vector3(4f, 0f, 14f))),
                };
                foreach (var (nom, p) in endroits)
                {
                    points++;
                    if (!Physics.Raycast(p + Vector3.up * 5f, Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore)) manques.Add($"{lot.name} : {nom} en {p}");
                }
            }
            // le désert des Reed (2026-11-29) : le domaine, la place de la voiture devant le chef, la casse (centre et coins)
            foreach (var (nom, p) in new (string, Vector3)[]
            {
                ("domaine des Reed", DomaineReed), ("anneau devant le chef des Reed", DomaineReed + new Vector3(0f, 0f, 10f)),
                ("domaine, coin", DomaineReed + new Vector3(-10f, 0f, -8f)), ("casse auto", CasseAuto),
                ("casse, coin", CasseAuto + new Vector3(10f, 0f, -8f)), ("casse, coin opposé", CasseAuto + new Vector3(-10f, 0f, 8f)),
            })
            {
                points++;
                if (!Physics.Raycast(p + Vector3.up * 5f, Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore)) manques.Add($"{nom} en {p}");
            }
            if (manques.Count == 0)
            {
                Debug.Log($"Essai du déménagement du contrat : du sol partout ({points} endroits vérifiés).");
                return true;
            }
            Debug.LogError("Essai du déménagement du contrat : PAS DE SOL sous :\n  " + string.Join("\n  ", manques));
            return false;
        }

        // ───── La carte principale (2026-11-28, Benjamin : « push sur la carte principale ») : le contrat des Fox pose le locataire et ses
        // affaires lui-même ; il lui faut leurs prefabs dans ReglagesRanch. Remplis une fois, tout seuls, SEULEMENT s'ils sont vides (rien
        // d'autre n'est touché) ; les prefabs doivent exister (la scène d'essai les a créés). ─────
        [InitializeOnLoadMethod]
        static void RemplirReglagesDemenagement()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                var reglages = ReglagesRanch.Charges;
                if (!reglages) return;
                bool sansLocataire = !reglages.locataireDemenagement;
                bool sansAffaires = reglages.affairesDemenagement == null || reglages.affairesDemenagement.Length == 0;
                bool sansVoitureReed = !reglages.voitureMissionReed;
                if (!sansLocataire && !sansAffaires && !sansVoitureReed) return;
                var so = new SerializedObject(reglages);
                var faits = new System.Collections.Generic.List<string>();
                // (2026-11-29) la voiture de la mission des Reed : le pick-up 4x4, en attendant les vrais assets
                var pickUp = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Vehicules/PickUp4x4.prefab");
                if (sansVoitureReed && pickUp)
                {
                    so.FindProperty("voitureMissionReed").objectReferenceValue = pickUp;
                    faits.Add("la voiture des Reed (pick-up 4x4)");
                }
                if (sansLocataire && TrouverPrefab("LocataireDemenagement"))
                {
                    so.FindProperty("locataireDemenagement").objectReferenceValue = TrouverPrefab("LocataireDemenagement");
                    faits.Add("le locataire");
                }
                var carton = TrouverPrefab("Carton");
                var fauteuil = TrouverPrefab("Fauteuil");
                var commode = TrouverPrefab("Commode");
                if (sansAffaires && carton && fauteuil && commode)
                {
                    var liste = so.FindProperty("affairesDemenagement");
                    var modeles = new[] { carton, carton, carton, carton, carton, carton, fauteuil, commode };
                    liste.arraySize = modeles.Length;
                    for (int i = 0; i < modeles.Length; i++) liste.GetArrayElementAtIndex(i).objectReferenceValue = modeles[i];
                    faits.Add("6 cartons, un fauteuil, une commode");
                }
                if (faits.Count == 0) return;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(reglages);
                AssetDatabase.SaveAssetIfDirty(reglages);
                Debug.Log($"Ranch : ReglagesRanch rempli (missions des Fox et des Reed : {string.Join(" ; ", faits)}).", reglages);
            };
        }

        // ───── Le locataire (un vrai personnage, CLAUDE.md : jamais de blockout) ─────

        const string FicheLocataire = "Assets/Ranch/CreatorPersonnages/LocataireDemenagement.asset";

        static GameObject PrefabLocataire()
        {
            CreerPnjQuiParle("LocataireDemenagement", "TenueLocataire", new Color(0.4f, 0.45f, 0.55f), "rien : l'essai du déménagement le pose devant l'ancien logement");
            var prefab = TrouverPrefab("LocataireDemenagement");
            if (!prefab) return null;
            var fiche = FichePersonnage(FicheLocataire, "Gus Whitaker", 3, prefab);
            if (!fiche) return prefab;
            if (!fiche.dialogue) { fiche.dialogue = DialogueLocataire(fiche); EditorUtility.SetDirty(fiche); }
            if (fiche.porteur != prefab) { fiche.porteur = prefab; EditorUtility.SetDirty(fiche); }
            AssetDatabase.SaveAssetIfDirty(fiche);
            HabillagePrefab.Appliquer(fiche);
            return TrouverPrefab("LocataireDemenagement");
        }

        // Son dialogue de base (créé seulement s'il n'existe pas ; Benjamin le réécrit) : fini → merci ; sinon → où vont ses affaires.
        static GrapheDialogue DialogueLocataire(ProfilPnj fiche)
        {
            const string chemin = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/LocataireDemenagement.asset";
            var g = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(chemin);
            if (g) return g;
            g = ScriptableObject.CreateInstance<GrapheDialogue>();
            g.titre = "LocataireDemenagement";
            g.personnage = fiche;
            var debut = g.Debut;
            var si = g.Ajouter(GrapheDialogue.TypeCarte.Si, Vector2.zero);
            si.lignes.Add(new GrapheDialogue.Ligne { fonction = "demenagement_fini" });
            var merci = g.Ajouter(GrapheDialogue.TypeCarte.Replique, Vector2.zero);
            merci.texte = "Tout est là ! Merci, vraiment.";
            var affaires = g.Ajouter(GrapheDialogue.TypeCarte.Replique, Vector2.zero);
            affaires.texte = "Mes affaires sont là. Tout va dans ma nouvelle maison, au bout du champ.";
            var fin = g.Ajouter(GrapheDialogue.TypeCarte.Fin, Vector2.zero);
            debut.suivante = si.id;
            si.suivante = merci.id;
            si.sinon = affaires.id;
            merci.suivante = fin.id;
            affaires.suivante = fin.id;
            Directory.CreateDirectory(Path.GetDirectoryName(chemin));
            AssetDatabase.CreateAsset(g, chemin);
            RangementCartes.Ranger(g, null, RangementCartes.TailleEstimee);
            EditorUtility.SetDirty(g);
            AssetDatabase.SaveAssetIfDirty(g);
            ExportYarn.Ecrire(g);
            return g;
        }
    }
}
