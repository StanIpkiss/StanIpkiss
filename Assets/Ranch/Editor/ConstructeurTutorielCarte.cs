using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le tutoriel (Tutoriel.unity) : une copie de la carte principale (CartePrincipale.unity), sur laquelle on pose ce
    // qui n'appartient qu'au tutoriel (étapes, dialogues de Stanley, limites). John y commence chez son père, Stanley.
    // Relancer la commande après avoir changé la carte principale la recopie : le tutoriel suit toujours la carte.
    public static partial class ConstructeurScene
    {
        const string CheminTutoriel = "Assets/Ranch/Scenes/Tutoriel.unity";

        [OutilRanch("Ranch/Construire le tutoriel")]
        public static void ConstruireTutoriel()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant de construire le tutoriel.");
                return;
            }
            if (!File.Exists(CheminCartePrincipale))
            {
                Debug.LogWarning($"Ranch : {CheminCartePrincipale} n'existe pas encore : construis d'abord la carte principale (Ranch > Construire la carte principale).");
                return;
            }
            if (File.Exists(CheminTutoriel) && !Application.isBatchMode && !EditorUtility.DisplayDialog("Reconstruire le tutoriel ?",
                    "La carte du tutoriel est recopiée depuis la carte principale.\n\nTout ce qui est sous l'objet « Tutoriel » est gardé : " +
                    "les répliques, les réglages de la cinématique et les points que tu as déplacés.\n\nCe que tu as changé ailleurs dans " +
                    "Tutoriel.unity (la carte elle-même) est remplacé : fais-le plutôt dans CartePrincipale.unity.", "Reconstruire", "Annuler"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Tes réglages du tutoriel (répliques, distances, vitesses, points déplacés…) sont relevés dans l'ancien
            // Tutoriel.unity avant de le remplacer, puis remis dans le nouveau.
            var gardes = File.Exists(CheminTutoriel) ? ReleverReglagesTutoriel() : null;

            // Copie de l'ancien Tutoriel.unity AVANT de l'écraser (les réglages relevés ne sont qu'en mémoire) : en cas
            // d'erreur pendant la construction, il est remis tel quel. Pas de copie possible : on n'écrase rien.
            string copie = null;
            if (File.Exists(CheminTutoriel))
            {
                copie = SauvegardeAvant.Faire("tutoriel", CheminTutoriel);
                if (copie == null)
                {
                    Debug.LogError($"Ranch : copie de sécurité de {CheminTutoriel} impossible : tutoriel NON reconstruit (rien n'a été écrasé).");
                    return;
                }
            }

            try
            {
                ConstruireTutorielSurLaCarte(gardes);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                if (copie == null)
                {
                    Debug.LogError($"Ranch : la construction du tutoriel a échoué (voir l'erreur au-dessus). Premier tutoriel : pas d'ancienne version à remettre.");
                    return;
                }
                // L'ancien tutoriel revient (le .meta n'est pas touché : même identifiant, la liste du build ne bouge pas).
                // 2026-11-17 (relecture) : Tutoriel.unity est peut-être la scène ouverte (à moitié construite) : on la ferme d'abord (scène vide),
                // sinon Unity garde l'ancienne en mémoire par-dessus le fichier remis, et un « Enregistrer » la réécrirait.
                try { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
                catch (System.Exception eScene) { Debug.LogException(eScene); }
                try
                {
                    File.Copy(Path.Combine(copie, Path.GetFileName(CheminTutoriel)), CheminTutoriel, true);
                }
                catch (System.Exception eCopie)
                {
                    Debug.LogException(eCopie);
                    Debug.LogError($"Ranch : la construction du tutoriel a échoué (voir la première erreur), et l'ancien {CheminTutoriel} n'a pas pu être remis " +
                                   $"(erreur juste au-dessus). Il est dans la copie {copie} : le remettre à la main (Tutoriel.unity seulement, pas le .meta).");
                    return;
                }
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
                EditorSceneManager.OpenScene(CheminTutoriel, OpenSceneMode.Single);
                Debug.LogError($"Ranch : la construction du tutoriel a échoué (voir l'erreur au-dessus). L'ancien {CheminTutoriel} " +
                               $"a été REMIS depuis la copie {copie} et rouvert : rien n'est perdu.");
            }
        }

        // La suite de ConstruireTutoriel, une fois l'ancien tutoriel copié : une erreur ici fait remettre la copie.
        static void ConstruireTutorielSurLaCarte(ReglagesGardes gardes)
        {
            // La carte principale, enregistrée sous le nom du tutoriel (le fichier Tutoriel.unity garde son identifiant :
            // la liste des scènes du build ne bouge pas). La carte principale elle-même n'est pas modifiée.
            var scene = EditorSceneManager.OpenScene(CheminCartePrincipale, OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(scene, CheminTutoriel))
                throw new IOException($"impossible d'enregistrer {CheminTutoriel}.");
            scene = EditorSceneManager.OpenScene(CheminTutoriel, OpenSceneMode.Single);

            // Ce qui n'appartient qu'au tutoriel, étape par étape.
            // Une carte construite avant que les menus aient leur EventSystem : on l'ajoute (clics dans les coffres…).
            var interfaceJeu = Object.FindAnyObjectByType<InterfaceJeu>(FindObjectsInactive.Include);
            if (interfaceJeu) FabriqueUI.AssurerClics(interfaceJeu.GetComponentInParent<Canvas>(true)?.rootCanvas);
            // Pareil pour la boussole (une carte construite avant elle).
            var boussole = Object.FindAnyObjectByType<Boussole>(FindObjectsInactive.Include);
            if (interfaceJeu && !boussole) ConstruireBoussole(interfaceJeu.GetComponentInParent<Canvas>(true).rootCanvas.transform);
            else if (boussole && !boussole.AUneMission) AjouterTexteMission(boussole);
            // (Le dialogue « Stanley donne Ton terrain » reste sur Stanley : tout le tutoriel se fait ici depuis le 2026-11-17.)
            // Le pick-up de John (carte principale) n'existe pas encore dans le tutoriel : John conduit celui de Stanley.
            var pickUpJoueur = TrouverDansScene(t => t.name == "Pick-up du joueur");
            if (pickUpJoueur) pickUpJoueur.gameObject.SetActive(false);
            var tutoriel = new GameObject("Tutoriel").transform;
            var arrivee = PoserCinematiqueArrivee(tutoriel);
            if (arrivee) PoserTutorielChezStanley(tutoriel, arrivee);
            string remis = gardes != null ? RemettreReglagesTutoriel(tutoriel, gardes) : null;

            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException($"impossible d'enregistrer le tutoriel construit ({CheminTutoriel}).");
            AssetDatabase.SaveAssets();
            Debug.Log($"Ranch : tutoriel construit ({CheminTutoriel}) à partir de la carte principale. " +
                      (remis ?? "Premier tutoriel : réglages de départ.") + " Appuie sur Play : l'arrivée commence ([F9] passe).");
        }

        // ───── Garder les réglages du tutoriel d'une construction à l'autre ─────

        class ReglagesGardes
        {
            // Les valeurs de chaque script (sauf ses liens vers la scène), par chemin sous « Tutoriel » et par type.
            public readonly System.Collections.Generic.Dictionary<string, string> scripts = new System.Collections.Generic.Dictionary<string, string>();
            // La place de chaque objet (points, chaise, voiture), par chemin sous « Tutoriel ».
            public readonly System.Collections.Generic.Dictionary<string, (Vector3 position, Quaternion rotation)> places =
                new System.Collections.Generic.Dictionary<string, (Vector3, Quaternion)>();
            // La maison de Stanley dans l'ancien tutoriel : si la ferme a bougé depuis, les places la suivent.
            public Vector3 placeMaison;
            public bool maisonConnue;
        }

        // Si la ferme a été déplacée (sur le plan) entre deux constructions : ce qui était dans la ferme la suit, ce qui
        // était sur la route juste autour reprend la place calculée (la route a changé), le reste ne bouge pas.
        const float RayonFermeDeplacee = 30f, RayonAbordsFerme = 80f;

        // Ouvre l'ancien Tutoriel.unity et y relève tout ce qui est sous l'objet « Tutoriel ».
        static ReglagesGardes ReleverReglagesTutoriel()
        {
            var ancienne = EditorSceneManager.OpenScene(CheminTutoriel, OpenSceneMode.Single);
            Transform racine = null;
            foreach (var objet in ancienne.GetRootGameObjects())
                if (objet.name == "Tutoriel") racine = objet.transform;
            if (!racine) return null;
            var gardes = new ReglagesGardes();
            var maison = TrouverDansScene(t => t.name.Contains("MaisonStanley"));
            if (maison)
            {
                gardes.placeMaison = maison.position;
                gardes.maisonConnue = true;
            }
            foreach (var t in racine.GetComponentsInChildren<Transform>(true))
            {
                if (t == racine || EstDansUnPrefab(t)) continue;
                string chemin = CheminSous(racine, t);
                if (!(t is RectTransform)) gardes.places[chemin] = (t.position, t.rotation);
                foreach (var script in t.GetComponents<MonoBehaviour>())
                    if (script && !(script is UnityEngine.EventSystems.UIBehaviour))
                        gardes.scripts[chemin + "|" + script.GetType().FullName] = EditorJsonUtility.ToJson(script);
            }
            return gardes;
        }

        // Remet les réglages relevés sur les objets du nouveau tutoriel qui ont le même chemin. Les liens vers la scène
        // (joueur, Stanley, points…) restent ceux du nouveau : seules les valeurs reviennent.
        static string RemettreReglagesTutoriel(Transform racine, ReglagesGardes gardes)
        {
            int scripts = 0, places = 0, suivies = 0, recalculees = 0;
            var maison = TrouverDansScene(t => t.name.Contains("MaisonStanley"));
            Vector3 decalage = gardes.maisonConnue && maison ? maison.position - gardes.placeMaison : Vector3.zero;
            bool fermeDeplacee = new Vector2(decalage.x, decalage.z).magnitude > 1f;
            foreach (var t in racine.GetComponentsInChildren<Transform>(true))
            {
                if (t == racine || EstDansUnPrefab(t)) continue;
                string chemin = CheminSous(racine, t);
                bool prefab = PrefabUtility.IsPartOfPrefabInstance(t);
                if (gardes.places.TryGetValue(chemin, out var place) && !(t is RectTransform))
                {
                    var position = place.position;
                    bool garder = true;
                    if (fermeDeplacee)
                    {
                        float distance = DistanceAPlatEditeur(place.position, gardes.placeMaison);
                        if (distance < RayonFermeDeplacee)
                        {
                            position += decalage;
                            suivies++;
                        }
                        else if (distance < RayonAbordsFerme)
                        {
                            garder = false;
                            recalculees++;
                        }
                    }
                    if (garder)
                    {
                        t.SetPositionAndRotation(position, place.rotation);
                        if (prefab) PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                        places++;
                    }
                }
                foreach (var script in t.GetComponents<MonoBehaviour>())
                {
                    if (!script || !gardes.scripts.TryGetValue(chemin + "|" + script.GetType().FullName, out var json)) continue;
                    RemettreValeurs(script, json);
                    if (prefab) PrefabUtility.RecordPrefabInstancePropertyModifications(script);
                    scripts++;
                }
            }
            string ferme = fermeDeplacee
                ? $" La ferme a bougé de {new Vector2(decalage.x, decalage.z).magnitude:0} m : {suivies} point(s) de la ferme l'ont suivie, " +
                  $"{recalculees} point(s) de la route autour sont à leur nouvelle place calculée."
                : "";
            return $"Tes réglages sont gardés ({scripts} script(s), {places} objet(s) à leur place).{ferme}";
        }

        // Les valeurs de « json » sur « script », sans toucher à ses liens (références et listes de références).
        static void RemettreValeurs(MonoBehaviour script, string json)
        {
            var liens = new System.Collections.Generic.List<(string chemin, Object valeur)>();
            var tailles = new System.Collections.Generic.List<(string chemin, int taille)>();
            var avant = new SerializedObject(script);
            var p = avant.GetIterator();
            while (p.Next(true))
            {
                if (p.propertyType == SerializedPropertyType.ObjectReference) liens.Add((p.propertyPath, p.objectReferenceValue));
                else if (p.isArray && p.propertyType == SerializedPropertyType.Generic && p.arrayElementType.StartsWith("PPtr"))
                    tailles.Add((p.propertyPath, p.arraySize));
            }
            EditorJsonUtility.FromJsonOverwrite(json, script);
            var apres = new SerializedObject(script);
            foreach (var (chemin, taille) in tailles)
            {
                var liste = apres.FindProperty(chemin);
                if (liste != null) liste.arraySize = taille;
            }
            foreach (var (chemin, valeur) in liens)
            {
                var lien = apres.FindProperty(chemin);
                if (lien != null) lien.objectReferenceValue = valeur;
            }
            apres.ApplyModifiedPropertiesWithoutUndo();
        }

        // Dans un prefab posé (la voiture, la chaise) mais pas sa racine : ses pièces ne se déplacent pas une à une.
        static bool EstDansUnPrefab(Transform t) =>
            PrefabUtility.IsPartOfPrefabInstance(t) && PrefabUtility.GetOutermostPrefabInstanceRoot(t) != t.gameObject;

        static string CheminSous(Transform racine, Transform t)
        {
            string chemin = t.name;
            for (var parent = t.parent; parent && parent != racine; parent = parent.parent) chemin = parent.name + "/" + chemin;
            return chemin;
        }

        // ───── La cinématique d'arrivée ─────
        // Une voiture dépose John sur la route, devant la barrière de la ferme ; Stanley se balance sur sa chaise, sous
        // le porche. Tous les points sont des objets de la scène (sous Tutoriel/CinematiqueArrivee) qu'on peut déplacer.

        // Le chemin de la voiture, en coordonnées du plan : elle vient de Main Street par la route de Stanley et s'arrête
        // juste avant la barrière, tournée vers le nord. Elle repart en faisant demi-tour par la gauche (côté chauffeur).
        // (Des propriétés : les chemins communs sont dans ConstructeurCartePrincipale, un autre fichier.)
        static Vector2[] ArriveeVoiture => Joindre(new[] { new Vector2(449, 340) }, ArriveeFermeCarte);
        static Vector2[] DepartVoiture => Joindre(DemiTourFermeCarte, new[] { new Vector2(449, 340) });

        // Dans le repère de la maison de Stanley (la façade vers +Z, le porche devant, la porte au milieu) : la chaise,
        // et Stanley sur le porche (debout devant sa chaise, puis devant la porte, en haut des marches).
        static readonly Vector3 ChaiseDansMaison = new Vector3(2.4f, HauteurPorche, ProfondeurMaisonStanley / 2f + 1.1f);
        static readonly Vector3[] MarcheStanleyDansMaison =
        {
            new Vector3(2.4f, HauteurPorche, ProfondeurMaisonStanley / 2f + 1.7f), new Vector3(0f, HauteurPorche, ProfondeurMaisonStanley / 2f + 1.1f),
        };
        // Devant le poulailler (son repère : l'entrée au sud, vers -Z), à gauche de la barrière pour ne pas la gêner.
        static Vector3 DevantPoulaillerLocal(Vector2 taille) => new Vector3(-(LargeurEntreePoulailler / 2f + 0.9f), 0f, -taille.y / 2f - 1.2f);
        // Le bas des marches du porche, dans la cour (la marche fait 0,5 m devant le porche).
        static readonly Vector3 PiedDesMarchesDansMaison = new Vector3(0f, 0f, ProfondeurMaisonStanley / 2f + ProfondeurPorche + 0.8f);

        static CinematiqueArrivee PoserCinematiqueArrivee(Transform tutoriel)
        {
            var joueur = Object.FindAnyObjectByType<Joueur>(FindObjectsInactive.Include);
            if (!joueur)
            {
                Debug.LogError("Ranch : la carte principale n'a pas de joueur (composant Joueur) : la cinématique d'arrivée n'est pas posée.");
                return null;
            }
            int nombreJoueurs = Object.FindObjectsByType<Joueur>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            if (nombreJoueurs > 1)
                Debug.LogWarning($"Ranch : la carte principale a {nombreJoueurs} composants Joueur (un seul attendu) : la cinématique les bloque tous, " +
                                 "mais lance « Ranch > Mettre à jour les prefabs et les scènes » pour réparer les doublons.");
            var racine = Vide("CinematiqueArrivee", tutoriel, Vector3.zero);
            Vector3 centre = FermeStanleyCarte.Centre;

            // La maison de Stanley (même renommée ou désactivée) ; sinon, un repère à sa place dans la ferme.
            var m = TrouverDansScene(t => t.name.Contains("MaisonStanley"));
            if (!m)
            {
                m = Vide("RepereMaisonStanley", racine, Vector3.zero);
                m.SetPositionAndRotation(AuSol(centre + MaisonDansFerme), Quaternion.LookRotation(Vector3.back));
                Debug.LogWarning("Ranch : pas de maison de Stanley dans la carte principale : la cinématique se cale sur sa place prévue (RepereMaisonStanley).");
            }
            // Stanley (le PNJ, même renommé) ; sinon, il est ajouté devant chez lui.
            var stanleyTrouve = TrouverDansScene(t => t.name == "Stanley" || t.name == "PnjStanley")
                                ?? TrouverDansScene(t => t.name.Contains("Stanley") && !t.name.Contains("Maison") && !t.name.Contains("Ferme")
                                                         && (!t.parent || !t.parent.name.Contains("Stanley")));
            GameObject stanley = stanleyTrouve ? stanleyTrouve.gameObject : null;
            if (!stanley)
            {
                stanley = ConstruirePnj(CreerMateriaux(), "Stanley", AuSol(centre + StanleyDansFerme), DepartJohn(centre), MateriauExistant("Toile", new Color(0.3f, 0.4f, 0.6f)));
                Debug.LogWarning("Ranch : pas de Stanley dans la carte principale : il est ajouté pour la cinématique.");
            }
            stanley.SetActive(true);

            // La chaise à bascule de Stanley, sous le porche, tournée vers la cour.
            var chaise = (GameObject)PrefabUtility.InstantiatePrefab(PrefabModele(PrefabChaiseABascule, ConstruireModeleChaiseABascule, DossierFerme), tutoriel);
            chaise.name = "ChaiseStanley";
            chaise.transform.SetPositionAndRotation(m.TransformPoint(ChaiseDansMaison), m.rotation);

            // La voiture qui dépose John (prefab VoitureDepot), au début de son chemin.
            var arrivee = PointsDuPlan(racine, "Arrivee", ArriveeVoiture);
            var depart = PointsDuPlan(racine, "Depart", DepartVoiture);
            var voiture = InstancierPrefab(PrefabVoitureDepot, ConstruireModeleVoitureDepot, arrivee[0].position,
                Quaternion.LookRotation(arrivee[1].position - arrivee[0].position), DossierVehicules);
            voiture.name = PrefabVoitureDepot;
            voiture.SetParent(racine, true);

            // John descend côté passager (à droite de la voiture arrêtée) ; ensuite, il est libre.
            Vector3 arret = arrivee[arrivee.Length - 1].position, avantArret = arrivee[arrivee.Length - 2].position;
            Vector3 cap = arret - avantArret;
            cap.y = 0f;
            Vector3 droite = Vector3.Cross(Vector3.up, cap.normalized);
            var descente = Point(racine, "Descente", AuSol(arret + droite * 1.7f));

            // Stanley sur le porche, puis devant le poulailler (le plus proche de la ferme), tourné vers la maison.
            var marcheStanley = new Transform[MarcheStanleyDansMaison.Length];
            for (int i = 0; i < marcheStanley.Length; i++)
                marcheStanley[i] = Point(racine, $"Stanley{i + 1}", m.TransformPoint(MarcheStanleyDansMaison[i]));
            var piedDesMarches = Point(racine, "PiedDesMarches", m.TransformPoint(PiedDesMarchesDansMaison));
            var poulailler = PoulaillerDeStanley();
            Vector3 devant = poulailler
                ? poulailler.transform.TransformPoint(DevantPoulaillerLocal(new SerializedObject(poulailler).FindProperty("taille").vector2Value))
                : AuSol(centre + PoulaillerDansFerme + new Vector3(-1.4f, 0f, -3f));
            if (!poulailler) Debug.LogWarning("Ranch : pas de poulailler à la ferme de Stanley : le point « DevantPoulailler » est posé à sa place prévue.");
            var devantPoulailler = Point(racine, "DevantPoulailler", devant);
            devantPoulailler.rotation = Quaternion.LookRotation(Horizontal(piedDesMarches.position - devant));

            var cinematique = racine.gameObject.AddComponent<CinematiqueArrivee>();
            Lier(cinematique, "joueur", joueur);
            Lier(cinematique, "mains", joueur.GetComponent<Mains>());
            Lier(cinematique, "ui", ConstruireInterfaceCinematique(tutoriel));
            var temps = Object.FindAnyObjectByType<Temps>();
            if (temps) Lier(cinematique, "temps", temps);
            Lier(cinematique, "stanley", stanley.transform);
            Lier(cinematique, "chaise", chaise.GetComponent<ChaiseABascule>());
            var cloture = TrouverDansScene(t => t.name.Contains("ClotureFerme"));
            var barriere = cloture ? cloture.GetComponentInChildren<Barriere>(true) : null;
            if (barriere) Lier(cinematique, "barriere", barriere);
            else Debug.LogWarning("Ranch : pas de barrière à la ferme de Stanley : la conversation commencera près de Stanley.");
            Lier(cinematique, "voiture", voiture);
            Lier(cinematique, "siegePassager", voiture.Find("SiegePassager"));
            Lier(cinematique, "descente", descente);
            LierListe(cinematique, "arrivee", arrivee);
            LierListe(cinematique, "depart", depart);
            LierListe(cinematique, "marcheStanley", marcheStanley);
            Lier(cinematique, "devantPoulailler", devantPoulailler);
            Lier(cinematique, "piedDesMarches", piedDesMarches);
            // Le joueur commence dans la voiture.
            joueur.transform.position = arrivee[0].position;
            Selection.activeGameObject = racine.gameObject;
            Debug.Log($"Ranch : cinématique d'arrivée posée (Tutoriel > CinematiqueArrivee) : maison « {m.name} », Stanley « {stanley.name} ».");
            return cinematique;
        }

        // Le poulailler de la ferme de Stanley : le plus proche de la ferme (null s'il n'y en a pas).
        static Poulailler PoulaillerDeStanley()
        {
            Vector3 centre = FermeStanleyCarte.Centre;
            Poulailler poulailler = null;
            foreach (var p in Object.FindObjectsByType<Poulailler>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!poulailler || Vector3.Distance(p.transform.position, centre) < Vector3.Distance(poulailler.transform.position, centre)) poulailler = p;
            return poulailler;
        }

        // ───── L'étape du coffre ─────
        // Devant le poulailler, Stanley dit à John de prendre ce qu'il y a dans son coffre (panier, seau, sac de graines).

        // Le tutoriel chez Stanley RACCOURCI (2026-11-17, Benjamin : « le tutoriel fait la même chose deux fois ; les poules, à manger et
        // tout, ça se fait chez le joueur, sur son nouveau terrain ») : l'arrivée (et sa conversation), puis directement les Hill (leur
        // conversation sous le porche, l'enlèvement, la visite, le titre). Plus de coffre, mangeoire, eau, œufs ni marché chez Stanley :
        // tout cela se fait une fois, dans la carte principale, sur Ton terrain. Le pick-up de Stanley reste garé dans sa cour (les Hill
        // en prennent une copie).
        // TOUT LE TUTORIEL DANS SA SCÈNE (2026-11-17, Benjamin : « on fait tout dans le tutoriel ; une fois fini, on continue dans la carte
        // principale » ; les Hill « à la fin ») : l'arrivée → les étapes de Ton terrain (« TutorielSuite », copiées de la carte : Stanley
        // donne le terrain, le PC, les achats, les poules, la vente des œufs ; activées ici, la 1re reliée à l'arrivée, sans le message de
        // fin) → les Hill (conversation, enlèvement, visite, titre) → la carte principale reprend la partie (Sauvegarde.TransmettreA).
        // L'ORDRE DU TUTORIEL (2026-11-17, Benjamin) : déposé devant chez Stanley → la conversation → « prends le pick-up, on va en ville »
        // (110 €, John conduit, Stanley à côté) → les achats (seau, panier, sac, poule : la poule est livrée au poulailler de Ton terrain) →
        // retour à la ferme → Stanley donne les clés de Ton terrain (son dialogue) → le PC → les poules (eau, mangeoire, œufs, couvaison, le
        // reste des œufs) → les Hill (conversation, enlèvement, visite, titre) → la carte principale. Les étapes de Ton terrain viennent de
        // « TutorielSuite » (copiée de la carte principale, activée ici) ; la vente des œufs et le message de fin sont retirés.
        static void PoserTutorielChezStanley(Transform tutoriel, CinematiqueArrivee arrivee)
        {
            var camionnette = PoserCamionnetteStanley(tutoriel);
            var groupe = TrouverDansScene(t => t.name == EtapeAvecStanley.NomGroupeSuite && !t.parent);
            if (!groupe)
            {
                Debug.LogWarning("Ranch : tutoriel : pas de « TutorielSuite » dans la carte principale copiée : les Hill suivent l'arrivée.");
                PoserEtapesHill(tutoriel, arrivee, arrivee);
                return;
            }
            groupe.gameObject.SetActive(true);
            T Etape<T>(string nom) where T : MomentTutoriel
            {
                var t = TrouverSous(groupe, nom);
                var e = t ? t.GetComponent<T>() : null;
                if (!e) Debug.LogWarning($"Ranch : tutoriel : pas d'étape « {nom} » dans « TutorielSuite ».");
                return e;
            }
            var terrain = Etape<EtapeTerrain>("EtapeTerrain");
            var pc = Etape<EtapeRegarderPC>("EtapeRegarderPC");
            var seau = Etape<EtapeAchat>("EtapeAchatSeau");
            var poule = Etape<EtapeAchat>("EtapeAchatPoule");
            var eau = Etape<EtapeAvecStanley>("EtapeEau");
            var reste = Etape<EtapeAvecStanley>("EtapeOeufsReste");

            // En ville avec Stanley, pour les achats : le trajet finit devant le magasin du PREMIER achat (le seau, à la quincaillerie ;
            // 2026-11-17, Benjamin : « il va d'abord chez les Reed au lieu d'acheter les objets »).
            var premierAchat = seau ? seau : poule;
            var boutiqueReed = premierAchat ? new SerializedObject(premierAchat).FindProperty("boutique").objectReferenceValue as MenuBoutiqueTutoriel : null;
            VendeurMenu vendeurReed = null;
            foreach (var v in Object.FindObjectsByType<VendeurMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (boutiqueReed && new SerializedObject(v).FindProperty("menu").objectReferenceValue == boutiqueReed) vendeurReed = v;
            var enVille = PoserEnVille(tutoriel, arrivee, arrivee, camionnette, vendeurReed);
            int argent = terrain ? new SerializedObject(terrain).FindProperty("argentRecu").intValue : 110;
            Regler(enVille, "argentRecu", p => p.intValue = argent > 0 ? argent : 110);
            if (terrain)
            {
                Regler(terrain, "argentRecu", p => p.intValue = 0);
                Regler(terrain, "viderInventaire", p => p.boolValue = false);
            }
            if (seau) Lier(seau, "precedent", enVille);
            // La poule en deux temps (2026-11-17, Benjamin : « quand je prends la poule, elle disparaît » : la livraison au poulailler
            // est retirée) : en ville, ACHETER (elle arrive dans les bras : dans la benne du pick-up pour la ramener) ; après les clés,
            // la mettre dans le POULAILLER de Ton terrain (une copie de l'étape, « EtapePoserPoule »).
            EtapeAchat poserPoule = null;
            if (poule)
            {
                Regler(poule, "livrerAuPoulailler", p => p.boolValue = false);
                Regler(poule, "partie", p => p.enumValueIndex = (int)EtapeAchat.Partie.Acheter);
                var copie = Object.Instantiate(poule.gameObject, poule.transform.parent);
                copie.name = "EtapePoserPoule";
                poserPoule = copie.GetComponent<EtapeAchat>();
                Regler(poserPoule, "partie", p => p.enumValueIndex = (int)EtapeAchat.Partie.Poser);
                Regler(poserPoule, "argentRecu", p => p.intValue = 0);
            }

            // Retour à la ferme avec Stanley (il est resté dans le pick-up), puis il donne les clés ; le PC ; la poule au poulailler ; les poules.
            var retour = PoserEtapeRetour(tutoriel, arrivee, enVille);
            if (poule) Lier(retour, "precedent", poule);
            RetourVersTonTerrain(retour);
            if (terrain) Lier(terrain, "precedent", retour);
            if (poserPoule && pc) Lier(poserPoule, "precedent", pc);
            if (eau) Lier(eau, "precedent", poserPoule ? poserPoule : (MomentTutoriel)pc);
            foreach (var nom in new[] { "EtapeVendreOeufs", "EtapeFinSuite" })
            {
                var t = TrouverSous(groupe, nom);
                if (t) Object.DestroyImmediate(t.gameObject);
            }
            MomentTutoriel avantLesHill = reste ? reste : (MomentTutoriel)retour;
            PoserEtapesHill(tutoriel, arrivee, avantLesHill);
            Debug.Log($"Ranch : tutoriel : arrivée → en ville avec Stanley ({(vendeurReed ? $"jusqu'à « {vendeurReed.name} »" : "PAS de marchand trouvé")}) → achats " +
                      $"(Stanley attend dans le pick-up) → retour → Stanley donne le terrain → PC → la poule au poulailler → poules → « {avantLesHill.name} » → les Hill.");
        }

        // Le trajet en ville avec Stanley pour les achats (EtapeMarche, mode « achats ») : la zone de la route (suivie par le réseau routier)
        // et la place de [F9] devant le magasin des Reed. Pas de marchand à part ni de vente : les achats sont les étapes d'après.
        static EtapeMarche PoserEnVille(Transform tutoriel, CinematiqueArrivee arrivee, MomentTutoriel precedent, Vehicule camionnette, VendeurMenu marchand)
        {
            var magasin = TrouverDansScene(t => t.name == "REED FEED & SUPPLY");
            Vector3 devant = marchand ? marchand.transform.position
                : magasin ? magasin.TransformPoint(new Vector3(1.5f, 0f, ProfondeurCommerce / 2f + 1.3f)) : Plan(508, 468);
            // la rue : devant le marchand, vers où il regarde (il fait face à la rue) ; sans marchand, devant le magasin des Reed
            Vector3 rue = marchand ? devant + Horizontal(marchand.transform.forward).normalized * 5f
                : magasin ? magasin.TransformPoint(new Vector3(1.5f, 0f, ProfondeurCommerce / 2f + 6f)) : devant + Vector3.forward * 5f;

            var zone = new GameObject("ZoneMarche").AddComponent<ZoneTutoriel>();
            zone.transform.SetParent(tutoriel, false);
            zone.enabled = false;
            var depuisArrivee = new SerializedObject(arrivee);
            Lier(zone, "mains", depuisArrivee.FindProperty("mains").objectReferenceValue);
            Lier(zone, "ui", depuisArrivee.FindProperty("ui").objectReferenceValue);
            var cour = PointsDuPlan(zone.transform, "Cour", CourZone);
            var fin = Point(zone.transform, "DevantLeMagasin", AuSol(devant));
            Regler(zone, "troncons", p =>
            {
                p.arraySize = 2;
                var a = p.GetArrayElementAtIndex(0);
                a.FindPropertyRelative("a").objectReferenceValue = cour[0];
                a.FindPropertyRelative("b").objectReferenceValue = cour[1];
                a.FindPropertyRelative("rayon").floatValue = 20f;
                var b = p.GetArrayElementAtIndex(1);
                b.FindPropertyRelative("a").objectReferenceValue = fin;
                b.FindPropertyRelative("b").objectReferenceValue = fin;
                b.FindPropertyRelative("rayon").floatValue = 15f;
            });

            // (nouveau nom : les répliques de l'ancien marché, gardées sous « EtapeMarche », ne reviennent pas ici)
            var etape = PoserEtape<EtapeMarche>(tutoriel, "EtapeEnVille", arrivee, precedent);
            Lier(etape, "camionnette", camionnette);
            if (marchand) Lier(etape, "marchand", marchand);
            Lier(etape, "zone", zone);
            Lier(etape, "reglagesPrix", ChargerOuCreerReglages());
            Regler(etape, "achats", p => p.boolValue = true);
            ReglerRepliques(etape, "explication", ("Stanley", "Prends le pick-up, on va en ville. Il te faut de quoi démarrer : un seau, un panier, des graines et une poule."));
            ReglerRepliques(etape, "enRoute", ("Stanley", "Suis la route jusqu'en ville. Le magasin des Reed est sur 2nd Street, la quincaillerie juste à côté."));
            ReglerRepliques(etape, "arrivee", ("Stanley", "On y est. Achète ce qu'il faut, je t'attends."));
            ReglerRepliques(etape, "rappels", ("Stanley", "La ville, c'est par la route, fiston."));
            ReglerRepliques(etape, "fin");
            Vector3 versRue = Horizontal(rue - devant);
            var parking = Point(zone.transform, "Parking", AuSol(rue + versRue.normalized * 1.5f));
            parking.rotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, versRue.normalized));
            Lier(etape, "parking", parking);
            return etape;
        }

        // Le retour des courses finit DEVANT TON TERRAIN, pas dans la cour de Stanley (2026-11-17, Benjamin : il va au terrain, l'étape
        // attendait la cour de Stanley et ne finissait jamais) : là, Stanley descend et donne les clés (EtapeTerrain), sans porche.
        static void RetourVersTonTerrain(EtapeRetour retour)
        {
            var cloture = Object.FindAnyObjectByType<ClotureTerrain>(FindObjectsInactive.Include);
            var maison = Object.FindAnyObjectByType<MaisonDuTerrain>(FindObjectsInactive.Include);
            var portail = cloture ? new SerializedObject(cloture).FindProperty("portail").objectReferenceValue as GameObject : null;
            if (!portail && !maison) { Debug.LogWarning("Ranch : tutoriel : ni portail ni maison de Ton terrain : le retour reste chez Stanley."); return; }
            Vector3 entree = portail ? portail.transform.position : maison.transform.position;
            Vector3 dedans = maison ? maison.transform.position : entree;
            Vector3 dehors = Horizontal(entree - dedans);
            if (dehors.sqrMagnitude < 0.01f) dehors = Vector3.forward;
            dehors.Normalize();
            var racine = retour.transform.Find("PointsRetour") ?? Vide("PointsRetour", retour.transform, Vector3.zero);
            var cour = Point(racine, "DevantTonTerrain", AuSol(entree + dehors * 4f));
            var parking = Point(racine, "ParkingTonTerrain", AuSol(entree + dehors * 7f));
            parking.rotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, dehors));
            Lier(retour, "cour", cour);
            Lier(retour, "parking", parking);
            Regler(retour, "piedDesMarches", p => p.objectReferenceValue = null);
            Regler(retour, "devantLaPorte", p => p.objectReferenceValue = null);
            Regler(retour, "destination", p => p.stringValue = "Aller à ton terrain");
            ReglerRepliques(retour, "arrivee", ("Stanley", "Voilà, on y est. Gare-toi devant ton terrain."));
            ReglerRepliques(retour, "rappels", ("Stanley", "Ton terrain, c'est par la route, John."), ("Stanley", "On va à ton terrain, fiston."));
            ReglerRepliques(retour, "rappelsPorche", ("Stanley", "Viens par là, John."));
            Debug.Log($"Ranch : tutoriel : le retour des courses finit devant Ton terrain ({cour.position:F0}).");
        }

        static void ReglerRepliques(Object cible, string champ, params (string qui, string texte)[] repliques) => Regler(cible, champ, p =>
        {
            p.arraySize = repliques.Length;
            for (int i = 0; i < repliques.Length; i++)
            {
                p.GetArrayElementAtIndex(i).FindPropertyRelative("qui").stringValue = repliques[i].qui;
                p.GetArrayElementAtIndex(i).FindPropertyRelative("texte").stringValue = repliques[i].texte;
            }
        });

        // (L'ANCIEN tutoriel chez Stanley, plus appelé depuis le 2026-11-17 : le coffre, la mangeoire, l'eau, les œufs, le marché, le retour.)
        static void PoserEtapesPoulailler(Transform tutoriel, CinematiqueArrivee arrivee)
        {
            var poulailler = PoulaillerDeStanley();
            var coffre = poulailler ? poulailler.GetComponentInChildren<Stockage>(true) : null;
            if (!coffre)
            {
                Debug.LogError("Ranch : le poulailler de Stanley n'a pas de coffre : les étapes du poulailler ne sont pas posées " +
                               "(lance « Ranch > Mettre à jour les prefabs et les scènes », puis reconstruis le tutoriel).");
                return;
            }

            var etapeCoffre = PoserEtape<EtapeCoffre>(tutoriel, "EtapeCoffre", arrivee, arrivee);
            Lier(etapeCoffre, "coffre", coffre);
            var panier = TrouverPrefab("Panier");
            if (panier && panier.GetComponent<Panier>()) Lier(etapeCoffre, "modelePanier", panier.GetComponent<Panier>());
            else Debug.LogWarning("Ranch : pas de prefab Panier (Prefabs/Objets) : le coffre de l'étape n'aura pas de panier.");

            var etapeMangeoire = PoserEtape<EtapeMangeoire>(tutoriel, "EtapeMangeoire", arrivee, etapeCoffre);
            Lier(etapeMangeoire, "poulailler", poulailler);

            var etapeEau = PoserEtape<EtapeEauPoules>(tutoriel, "EtapeEau", arrivee, etapeMangeoire);
            Lier(etapeEau, "poulailler", poulailler);
            // La source de la ferme : la plus proche de sa place prévue.
            Vector3 placeSource = FermeStanleyCarte.Centre + SourceDansFerme;
            Source source = null;
            foreach (var s in Object.FindObjectsByType<Source>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!source || DistanceAPlatEditeur(s.transform.position, placeSource) < DistanceAPlatEditeur(source.transform.position, placeSource)) source = s;
            if (source) Lier(etapeEau, "source", source);
            else Debug.LogWarning("Ranch : pas de source à la ferme de Stanley : l'étape de l'eau n'aura pas de source.");

            var etapeOeufs = PoserEtape<EtapeOeufs>(tutoriel, "EtapeOeufs", arrivee, etapeEau);
            Lier(etapeOeufs, "poulailler", poulailler);

            var etapeMarche = PoserEtapeMarche(tutoriel, arrivee, etapeOeufs);
            var etapeRetour = PoserEtapeRetour(tutoriel, arrivee, etapeMarche);
            PoserEtapesHill(tutoriel, arrivee, etapeRetour);
        }

        // ───── Au marché : vendre les œufs chez Reed ─────

        // La camionnette de Stanley, dans la cour (repère de la ferme), tournée vers la barrière.
        static readonly Vector3 CamionnetteDansFerme = new Vector3(-10f, 0f, -8f);
        // La zone autorisée, en coordonnées du plan : la cour de la ferme (deux points, 20 m autour), puis la route
        // jusqu'au magasin des Reed (9 m de part et d'autre) : la route de Stanley, Main Street, la 1re avenue, 2nd Street.
        static Vector2[] CourZone => new[] { FermeStanleyCarte.CentrePlan + new Vector2(-13f, 0f), FermeStanleyCarte.CentrePlan + new Vector2(13f, 0f) };
        static Vector2[] RouteZone => Joindre(RouteStanleyCarte,
            new[] { new Vector2(492, 420), new Vector2(492, 474.5f), new Vector2(512, 474.5f) });

        static EtapeMarche PoserEtapeMarche(Transform tutoriel, CinematiqueArrivee arrivee, MomentTutoriel precedent)
        {
            var m = CreerMateriaux();
            var camionnette = PoserCamionnetteStanley(tutoriel);
            return PoserEtapeMarcheAvec(tutoriel, arrivee, precedent, m, camionnette);
        }

        // Le véhicule de Stanley, dans la cour, le nez vers la barrière : le pick-up 4x4 (2026-11-16, Benjamin : « on a implémenté une
        // nouvelle voiture » : portières, roues sur la route, caméra dans la cabine) ; sans son prefab, l'ancienne camionnette.
        // Toujours nommé « CamionnetteStanley » : sa place réglée à la main est reprise à la reconstruction. Les Hill en prennent une copie.
        static Vehicule PoserCamionnetteStanley(Transform tutoriel)
        {
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            Vector3 centre = FermeStanleyCarte.Centre;
            Vector3 place = AuSol(centre + CamionnetteDansFerme);
            Vector3 versBarriere = Horizontal(centre + new Vector3(0f, 0f, -ClotureFermeStanley.y / 2f) - place);
            Vehicule camionnette;
            var prefabPickUp = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Vehicules/PickUp4x4.prefab");
            if (prefabPickUp && prefabPickUp.GetComponent<Vehicule>())
            {
                var pickUp = (GameObject)PrefabUtility.InstantiatePrefab(prefabPickUp, tutoriel);
                pickUp.transform.SetPositionAndRotation(place + Vector3.up * 0.05f, Quaternion.LookRotation(versBarriere));
                camionnette = pickUp.GetComponent<Vehicule>();
            }
            else
            {
                Debug.LogWarning("Ranch : pas de prefab PickUp4x4 (Prefabs/Vehicules) : Stanley a l'ancienne camionnette.");
                camionnette = InstancierPrefab("Camionnette", () => ConstruireModeleCamionnette(m, reglages), place,
                    Quaternion.LookRotation(versBarriere), DossierVehicules).GetComponent<Camionnette>();
                camionnette.transform.SetParent(tutoriel, true);
            }
            camionnette.name = "CamionnetteStanley";
            return camionnette;
        }

        static EtapeMarche PoserEtapeMarcheAvec(Transform tutoriel, CinematiqueArrivee arrivee, MomentTutoriel precedent, Materiaux m, Vehicule camionnette)
        {
            var reglages = ChargerOuCreerReglages();
            Vector3 centre = FermeStanleyCarte.Centre;
            // Le marchand, devant le magasin des Reed (sa façade vers +Z), tourné vers la rue.
            var magasin = TrouverDansScene(t => t.name == "REED FEED & SUPPLY");
            Vector3 devant, rue;
            if (magasin)
            {
                devant = magasin.TransformPoint(new Vector3(1.5f, 0f, ProfondeurCommerce / 2f + 1.3f));
                rue = magasin.TransformPoint(new Vector3(1.5f, 0f, ProfondeurCommerce / 2f + 6f));
            }
            else
            {
                devant = Plan(508, 468);
                rue = Plan(508, 474);
                Debug.LogWarning("Ranch : pas de magasin « REED FEED & SUPPLY » dans la carte : le marchand est posé à sa place prévue.");
            }
            var pnj = ConstruirePnj(m, "MarchandReed", AuSol(devant), rue, m.boisRatelier);
            pnj.transform.SetParent(tutoriel, true);
            var marchand = RoleDuPnj<MarchandFoin>(pnj, f => Lier(f, "reglages", reglages));
            var interfaceJeu = Object.FindAnyObjectByType<InterfaceJeu>(FindObjectsInactive.Include);
            var canvas = interfaceJeu ? interfaceJeu.GetComponentInParent<Canvas>(true).rootCanvas.transform : null;
            if (canvas) ConstruireMagasin(canvas, marchand, "MenuReed");
            var vendeur = RoleDuPnj<VendeurMenu>(pnj, v => Regler(v, "invite", p => p.stringValue = "Parler à Reed"));
            Lier(vendeur, "menu", marchand);

            // La zone : la cour et la route jusqu'au magasin (désactivée : l'étape l'active).
            var zone = new GameObject("ZoneMarche").AddComponent<ZoneTutoriel>();
            zone.transform.SetParent(tutoriel, false);
            zone.enabled = false;
            var depuisArrivee = new SerializedObject(arrivee);
            Lier(zone, "mains", depuisArrivee.FindProperty("mains").objectReferenceValue);
            Lier(zone, "ui", depuisArrivee.FindProperty("ui").objectReferenceValue);
            // la route suit le vrai réseau routier (les points du plan d'avant la refonte des routes ne collent plus à la chaussée)
            Regler(zone, "suivreLesRoutes", p => p.boolValue = true);
            var cour = PointsDuPlan(zone.transform, "Cour", CourZone);
            var route = PointsDuPlan(zone.transform, "Route", RouteZone);
            var troncons = new System.Collections.Generic.List<(Transform a, Transform b, float rayon)> { (cour[0], cour[1], 20f) };
            for (int i = 1; i < route.Length; i++) troncons.Add((route[i - 1], route[i], 9f));
            troncons.Add((route[route.Length - 1], Point(zone.transform, "DevantLeMagasin", AuSol(devant)), 12f));
            Regler(zone, "troncons", p =>
            {
                p.arraySize = troncons.Count;
                for (int i = 0; i < troncons.Count; i++)
                {
                    var element = p.GetArrayElementAtIndex(i);
                    element.FindPropertyRelative("a").objectReferenceValue = troncons[i].a;
                    element.FindPropertyRelative("b").objectReferenceValue = troncons[i].b;
                    element.FindPropertyRelative("rayon").floatValue = troncons[i].rayon;
                }
            });

            var etape = PoserEtape<EtapeMarche>(tutoriel, "EtapeMarche", arrivee, precedent);
            Lier(etape, "camionnette", camionnette);
            Lier(etape, "marchand", vendeur);
            Lier(etape, "zone", zone);
            Lier(etape, "reglagesPrix", reglages);
            // La place de la camionnette devant le magasin (pour [F9]) : dans la rue, le long du trottoir.
            Vector3 versRue = Horizontal(rue - devant);
            var parking = Point(zone.transform, "Parking", AuSol(rue + versRue.normalized * 1.5f));
            parking.rotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, versRue.normalized));
            Lier(etape, "parking", parking);
            return etape;
        }

        // Une étape (ses acteurs repris de l'arrivée), qui commence quand « precedent » est fini.
        static T PoserEtape<T>(Transform tutoriel, string nom, CinematiqueArrivee arrivee, MomentTutoriel precedent) where T : MomentTutoriel
        {
            var etape = new GameObject(nom).AddComponent<T>();
            etape.transform.SetParent(tutoriel, false);
            var depuisArrivee = new SerializedObject(arrivee);
            foreach (var champ in new[] { "joueur", "mains", "ui", "stanley" })
                Lier(etape, champ, depuisArrivee.FindProperty(champ).objectReferenceValue);
            Lier(etape, "precedent", precedent);
            return etape;
        }

        static float DistanceAPlatEditeur(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0f;
            return Vector3.Distance(a, b);
        }

        // Le premier objet de la scène ouverte (actif ou non) qui répond à « condition ».
        static Transform TrouverDansScene(System.Func<Transform, bool> condition)
        {
            foreach (var racine in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var t in racine.GetComponentsInChildren<Transform>(true))
                    if (condition(t)) return t;
            return null;
        }

        static Vector3 Horizontal(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v : Vector3.forward;
        }

        static Transform Point(Transform parent, string nom, Vector3 position)
        {
            var point = new GameObject(nom).transform;
            point.SetParent(parent, false);
            point.position = position;
            return point;
        }

        // Des points du plan, posés sur le terrain, sous un objet « nom ».
        static Transform[] PointsDuPlan(Transform parent, string nom, Vector2[] plan)
        {
            var groupe = Vide(nom, parent, Vector3.zero);
            var points = new Transform[plan.Length];
            for (int i = 0; i < plan.Length; i++) points[i] = Point(groupe, $"{nom}{i + 1}", AuSol(Plan(plan[i].x, plan[i].y)));
            return points;
        }

        // Le point posé sur le terrain (s'il y en a un).
        static Vector3 AuSol(Vector3 point)
        {
            var terrain = TerrainJeu.Principal;
            if (terrain) point.y = terrain.SampleHeight(point) + terrain.transform.position.y;
            return point;
        }

        static void LierListe(Object cible, string champ, Transform[] liste) => Regler(cible, champ, p =>
        {
            p.arraySize = liste.Length;
            for (int i = 0; i < liste.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = liste[i];
        });

        // L'affichage de la cinématique : son propre canvas, au-dessus de l'interface du jeu.
        static InterfaceCinematique ConstruireInterfaceCinematique(Transform parent)
        {
            var objetCanvas = new GameObject("InterfaceCinematique", typeof(RectTransform));
            objetCanvas.transform.SetParent(parent, false);
            objetCanvas.layer = LayerMask.NameToLayer("UI");
            var canvas = objetCanvas.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var echelle = objetCanvas.AddComponent<UnityEngine.UI.CanvasScaler>();
            echelle.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            echelle.referenceResolution = new Vector2(1600f, 900f);
            echelle.matchWidthOrHeight = 0.5f;
            var t = objetCanvas.transform;

            // Les bandes noires, en haut et en bas, sur toute la largeur.
            RectTransform Bande(string nom, float y)
            {
                var bande = FabriqueUI.Panneau(t, nom, Color.black).rectTransform;
                bande.anchorMin = new Vector2(0f, y);
                bande.anchorMax = new Vector2(1f, y);
                bande.pivot = new Vector2(0.5f, y);
                bande.anchoredPosition = Vector2.zero;
                bande.sizeDelta = new Vector2(0f, 90f);
                return bande;
            }
            var haut = Bande("BandeHaut", 1f);
            var bas = Bande("BandeBas", 0f);

            // La réplique, juste au-dessus de la bande du bas : le nom en doré, le texte en blanc.
            var panneau = FabriqueUI.Panneau(t, "Replique", new Color(0.06f, 0.05f, 0.04f, 0.82f));
            FabriqueUI.Placer(panneau.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(900f, 120f));
            var nom = FabriqueUI.Texte(panneau.transform, "Nom", "", 22, TextAnchor.UpperLeft, new Color(1f, 0.82f, 0.4f));
            nom.fontStyle = TMPro.FontStyles.Bold;
            FabriqueUI.Placer(nom.rectTransform, new Vector2(0f, 1f), new Vector2(22f, -12f), new Vector2(856f, 30f));
            var texte = FabriqueUI.Texte(panneau.transform, "Texte", "", 22, TextAnchor.UpperLeft, Color.white);
            FabriqueUI.Placer(texte.rectTransform, new Vector2(0f, 1f), new Vector2(22f, -44f), new Vector2(856f, 70f));
            var suite = FabriqueUI.Texte(panneau.transform, "Suite", "▼", 18, TextAnchor.LowerRight, new Color(1f, 0.82f, 0.4f));
            FabriqueUI.Placer(suite.rectTransform, new Vector2(1f, 0f), new Vector2(-14f, 8f), new Vector2(30f, 24f));

            // L'écran noir des fondus, par-dessus tout.
            var noir = FabriqueUI.Panneau(t, "EcranNoir", Color.black);
            FabriqueUI.Etirer(noir.rectTransform);
            var groupe = noir.gameObject.AddComponent<CanvasGroup>();
            groupe.blocksRaycasts = false;

            // Le titre (le nom du jeu), par-dessus l'écran noir : grand, doré, et une ligne plus petite en dessous.
            var objetTitre = FabriqueUI.Rect("Titre", t);
            FabriqueUI.Etirer(objetTitre);
            var groupeTitre = objetTitre.gameObject.AddComponent<CanvasGroup>();
            groupeTitre.blocksRaycasts = false;
            var titre = FabriqueUI.Texte(objetTitre, "Nom", "", 84, TextAnchor.MiddleCenter, new Color(0.96f, 0.82f, 0.45f));
            titre.fontStyle = TMPro.FontStyles.Bold;
            titre.characterSpacing = 12f;
            FabriqueUI.Placer(titre.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(1400f, 120f));
            var sousTitre = FabriqueUI.Texte(objetTitre, "SousTitre", "", 26, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.75f));
            sousTitre.characterSpacing = 6f;
            FabriqueUI.Placer(sousTitre.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(1200f, 40f));

            var ui = objetCanvas.AddComponent<InterfaceCinematique>();
            Lier(ui, "bandeHaut", haut);
            Lier(ui, "bandeBas", bas);
            Lier(ui, "panneauReplique", panneau.gameObject);
            Lier(ui, "nom", nom);
            Lier(ui, "texte", texte);
            Lier(ui, "suite", suite.gameObject);
            Lier(ui, "ecranNoir", groupe);
            Lier(ui, "groupeTitre", groupeTitre);
            Lier(ui, "titre", titre);
            Lier(ui, "sousTitre", sousTitre);
            return ui;
        }

        // ───── La voiture qui dépose John ─────

        const string PrefabVoitureDepot = "VoitureDepot";

        // Un vieux pick-up vu de l'intérieur : une cabine ouverte (toit, montants, portières basses, tableau de bord,
        // volant, deux sièges) pour qu'on voie la route depuis le siège passager, le chauffeur à gauche, un plateau
        // derrière. Pivot au sol, l'avant vers +Z. Pas de collider : il ne sert qu'aux cinématiques.
        static Transform ConstruireModeleVoitureDepot() => ConstruireModeleVoitureCinematique(PrefabVoitureDepot,
            MateriauExistant("CarrosserieDepot", new Color(0.36f, 0.46f, 0.52f)), MateriauExistant("HabitChauffeur", new Color(0.55f, 0.35f, 0.25f)));

        // La même voiture, à la peinture et au chauffeur donnés (la voiture des Hill : noire, un garde au volant).
        static Transform ConstruireModeleVoitureCinematique(string nom, Material peinture, Material habit)
        {
            var sombre = MateriauExistant("InterieurVoiture", new Color(0.12f, 0.11f, 0.1f));
            var pneu = MateriauExistant("ToitGrange", new Color(0.25f, 0.22f, 0.22f));
            var t = new GameObject(nom).transform;

            Bloc(PrimitiveType.Cube, "Caisse", t, new Vector3(0f, 0.75f, 0f), new Vector3(1.9f, 0.6f, 4.6f), peinture, false);
            foreach (var (x, z) in new[] { (-0.95f, 1.45f), (0.95f, 1.45f), (-0.95f, -1.45f), (0.95f, -1.45f) })
                Bloc(PrimitiveType.Cylinder, "Roue", t, new Vector3(x, 0.38f, z), new Vector3(0.76f, 0.12f, 0.76f), pneu, false)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // La cabine, de z -0.3 à 1.3, ouverte au-dessus des portières.
            Bloc(PrimitiveType.Cube, "Toit", t, new Vector3(0f, 2f, 0.5f), new Vector3(1.9f, 0.07f, 1.7f), peinture, false);
            foreach (float x in new[] { -0.92f, 0.92f })
            {
                Bloc(PrimitiveType.Cube, "MontantAvant", t, new Vector3(x, 1.52f, 1.3f), new Vector3(0.07f, 0.94f, 0.07f), peinture, false)
                    .transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
                Bloc(PrimitiveType.Cube, "MontantArriere", t, new Vector3(x, 1.52f, -0.3f), new Vector3(0.08f, 0.94f, 0.12f), peinture, false);
                Bloc(PrimitiveType.Cube, "Portiere", t, new Vector3(x, 1.24f, 0.5f), new Vector3(0.06f, 0.38f, 1.6f), peinture, false);
            }
            Bloc(PrimitiveType.Cube, "Arriere", t, new Vector3(0f, 1.5f, -0.33f), new Vector3(1.9f, 0.9f, 0.06f), peinture, false);
            Bloc(PrimitiveType.Cube, "TableauDeBord", t, new Vector3(0f, 1.2f, 1.2f), new Vector3(1.8f, 0.22f, 0.3f), sombre, false);
            Bloc(PrimitiveType.Cylinder, "Volant", t, new Vector3(-0.45f, 1.38f, 0.95f), new Vector3(0.36f, 0.015f, 0.36f), sombre, false)
                .transform.localRotation = Quaternion.Euler(60f, 0f, 0f);
            foreach (float x in new[] { -0.45f, 0.45f })
            {
                Bloc(PrimitiveType.Cube, "Assise", t, new Vector3(x, 1.12f, 0.25f), new Vector3(0.6f, 0.12f, 0.55f), sombre, false);
                Bloc(PrimitiveType.Cube, "Dossier", t, new Vector3(x, 1.45f, -0.05f), new Vector3(0.6f, 0.6f, 0.1f), sombre, false);
            }

            // Le plateau derrière la cabine.
            foreach (float x in new[] { -0.92f, 0.92f })
                Bloc(PrimitiveType.Cube, "Ridelle", t, new Vector3(x, 1.25f, -1.45f), new Vector3(0.06f, 0.4f, 2.2f), peinture, false);
            Bloc(PrimitiveType.Cube, "Hayon", t, new Vector3(0f, 1.25f, -2.55f), new Vector3(1.9f, 0.4f, 0.06f), peinture, false);

            // Le chauffeur, assis à gauche.
            var chauffeur = Vide("Chauffeur", t, new Vector3(-0.45f, 1.18f, 0.25f));
            Bloc(PrimitiveType.Capsule, "Corps", chauffeur, new Vector3(0f, 0.3f, 0f), new Vector3(0.5f, 0.3f, 0.45f), habit, false);
            Bloc(PrimitiveType.Sphere, "Tete", chauffeur, new Vector3(0f, 0.68f, 0f), new Vector3(0.26f, 0.28f, 0.26f), habit, false);

            // Les yeux du passager (John).
            Vide("SiegePassager", t, new Vector3(0.45f, 1.78f, 0.3f));
            return t;
        }
    }
}
