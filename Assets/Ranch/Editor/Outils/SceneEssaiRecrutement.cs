using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Ranch > Essais > Scène d'essai du recrutement » (2026-11-18, Benjamin : « tu peux créer une scène où on a besoin de tout, pour qu'on
    // puisse tester ? »). Assets/Ranch/Scenes/Essais/Recrutement.unity (créée la première fois ; « Refaire… » la reconstruit) : un sol, l'heure,
    // John et son interface, la maison avec le PC (page Salariés) et sa propriété, un petit poulailler (des œufs, des paniers dans son
    // coffre), et TROIS CANDIDATS (prefab Ouvrier) de loyautés différentes (Earl 85, Dale 50, Ray 20) qu'on embauche PAR LE DIALOGUE
    // (graphe « CandidatEmploye », Dialogues/Graphes, prototype : « Est-ce que ça vous intéresserait de travailler pour moi ? », prime).
    // Le panneau « Essai du recrutement » (EssaiRecrutement) : en Play, dans l'inspecteur, l'état de chaque employé et les boutons ; journal
    // Logs/Tests/recrutement.txt. « TOUT LANCER : le recrutement » ouvre la scène et lance le Play.
    public static partial class ConstructeurScene
    {
        const string CheminEssaiRecrutement = "Assets/Ranch/Scenes/Essais/Recrutement.unity";
        const string CheminDialogueCandidat = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/CandidatEmploye.asset";

        [OutilRanch("Ranch/Essais/TOUT LANCER : le recrutement")]
        static void ToutLancerRecrutement()
        {
            if (ApresLePlay(ToutLancerRecrutement)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(CheminEssaiRecrutement)) ConstruireEssaiRecrutement();
            else EditorSceneManager.OpenScene(CheminEssaiRecrutement);
            if (!File.Exists(CheminEssaiRecrutement)) return;
            // une scène construite avant la correction du 2026-11-21 : on lui ajoute de quoi cliquer dans les menus
            bool change = BrancherClicsInterface();
            change |= BrancherObjetsDuCoffre();
            change |= HabillerCandidats();
            change |= AjouterPaturagesEssai();
            change |= AjouterHabitantEssai();
            change |= AjouterVoitureEssai();
            // (le dialogue des candidats n'est PLUS JAMAIS retouché ici : 2026-11-23, Benjamin : « attention, j'avais changé les dialogues ;
            // au prochain changement, garde-les ». Un ajout à son dialogue se fait avec lui, dans Ranch > Dialogues.)
            if (change) EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            var essai = Object.FindAnyObjectByType<EssaiRecrutement>();
            if (essai) Selection.activeGameObject = essai.gameObject;
            Debug.Log("Ranch : essai du recrutement : Play. Parle aux candidats ([E]) ; l'état et les boutons sont dans l'inspecteur de « Essai du recrutement ».");
            EditorApplication.EnterPlaymode();
        }

        [OutilRanch("Ranch/Essais/Refaire la scène d'essai du recrutement")]
        static void RefaireEssaiRecrutement()
        {
            if (ApresLePlay(RefaireEssaiRecrutement)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConstruireEssaiRecrutement();
        }

        static void ConstruireEssaiRecrutement()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // chargés APRÈS NewScene (elle décharge les assets)
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            ConstruireEnvironnement(m, m.prairie);

            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);

            // John et son interface (l'heure et l'écran du bilan de la nuit vont DESSUS : construits après elle)
            ConstruireJoueur(m, reglages, new Vector3(0f, 0.05f, -12f), out _, out var mains, out var interaction);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);
            ConstruireAffichageHeure(temps);
            BrancherClicsInterface();

            // LA MÊME MAISON ET LE MÊME PC QUE LE JEU (2026-11-18, Benjamin : « le PC doit être le même qu'en jeu avec les employés ») : le
            // prefab MaisonDepart (la maison de Ton terrain), sa propriété « Ton terrain » (24 × 20 m) et le panneau du stock de son PC,
            // branchés comme par PoserMaisonDuTerrain.
            var centreTonTerrain = new Vector3(4f, 0f, 4f);
            var maison = (GameObject)PrefabUtility.InstantiatePrefab(PrefabModele("MaisonDepart", () => ConstruireModeleMaisonDepart(m, reglages), DossierFerme), scene);
            maison.name = "Maison de ton terrain";
            maison.transform.SetPositionAndRotation(centreTonTerrain + new Vector3(-6f, 0f, 5f), Quaternion.LookRotation(Vector3.back));
            var poste = maison.GetComponentInChildren<PosteDeGestion>(true);
            var tonTerrain = ConstruireZoneRanch(m, centreTonTerrain, new Vector2(24f, 20f), true, "Zone de ton terrain");
            Regler(tonTerrain, "nom", p => p.stringValue = "Ton terrain");
            if (poste)
            {
                Lier(poste, "zone", tonTerrain);
                ConstruireInventairePC(new Carte { canvas = canvas.transform.root, poste = poste });
            }
            else Debug.LogWarning("Essai du recrutement : la maison MaisonDepart n'a pas de PC.");
            // son lit : branché sur l'horloge et l'écran du bilan de la nuit (sans lui, on ne peut pas y dormir)
            var lit = maison.GetComponentInChildren<Lit>(true);
            if (lit) BrancherLit(lit, temps, ConstruireMenuBilan(reglages));

            // UN DEUXIÈME TERRAIN (sans maison), pour essayer « Lui dire sur quel terrain travailler »
            var nord = ConstruireZoneRanch(m, new Vector3(4f, 0f, 34f), new Vector2(24f, 20f), true, "Zone du terrain du nord");
            Regler(nord, "nom", p => p.stringValue = "Terrain du nord");

            // un petit poulailler sur Ton terrain
            Poulailler poulailler = null;
            var prefabPoulailler = TrouverPrefab("PoulaillerPetit");
            if (prefabPoulailler)
            {
                var p = (GameObject)PrefabUtility.InstantiatePrefab(prefabPoulailler, scene);
                p.transform.SetPositionAndRotation(centreTonTerrain + new Vector3(6f, 0f, 3f), Quaternion.LookRotation(Vector3.back));
                poulailler = p.GetComponent<Poulailler>();
            }
            else Debug.LogWarning("Essai du recrutement : pas de prefab PoulaillerPetit.");

            // le dialogue des candidats (créé une fois : tes textes ne sont jamais écrasés)
            // le dialogue des candidats : créé SEULEMENT s'il n'existe pas ; un dialogue déjà là (que Benjamin a retouché) n'est jamais modifié
            var graphe = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminDialogueCandidat);
            if (!graphe)
            {
                graphe = NouveauDialogueCandidat();
                AssetDatabase.CreateAsset(graphe, CheminDialogueCandidat);
                AjouterChoixDuTerrain(graphe);
                AjouterNegociation(graphe);
                AjouterEmmener(graphe);
                RangerDialogue(graphe);
            }
            var projet = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(CheminProjetDialogues);
            if (projet && graphe.projet != projet) { graphe.projet = projet; EditorUtility.SetDirty(graphe); }
            AssetDatabase.SaveAssets();
            ExportYarn.Ecrire(graphe);

            // trois candidats, chacun sa loyauté
            Candidat(reglages, graphe, projet, "Earl", new Vector3(-4f, 0f, -6f), 85);
            Candidat(reglages, graphe, projet, "Dale", new Vector3(0f, 0f, -5f), 50);
            Candidat(reglages, graphe, projet, "Ray", new Vector3(4f, 0f, -6f), 20);
            HabillerCandidats();

            var essai = new GameObject("Essai du recrutement").AddComponent<EssaiRecrutement>();
            if (poulailler) Lier(essai, "poulailler", poulailler);
            var panier = AssetDatabase.LoadAssetAtPath<Panier>("Assets/Ranch/Prefabs/Objets/Panier.prefab");
            if (panier) Lier(essai, "modelePanier", panier);
            BrancherObjetsDuCoffre();
            AjouterPaturagesEssai();

            Directory.CreateDirectory(Path.GetDirectoryName(CheminEssaiRecrutement));
            EditorSceneManager.SaveScene(scene, CheminEssaiRecrutement);
            Selection.activeGameObject = essai.gameObject;
            Debug.Log($"Scène d'essai du recrutement : {CheminEssaiRecrutement}. Dialogue des candidats : {CheminDialogueCandidat} (à réécrire dans Ranch > Dialogues).");
        }

        // UN HABITANT (2026-11-26, Benjamin : « on peut recruter n'importe quel PNJ ; recruté, il ne fait plus ce qu'il faisait avant ») : un PNJ
        // qui vit sa vie (CerveauPnj, sans maison : il flâne), comme ceux de la carte ; au Play, RecrutementPnj en fait un candidat. Ajouté une
        // fois. Vrai si la scène a changé.
        static bool AjouterHabitantEssai()
        {
            if (Object.FindAnyObjectByType<CerveauPnj>(FindObjectsInactive.Include)) return false;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CheminCorpsPnj);
            if (!prefab) { Debug.LogWarning("Essai du recrutement : pas de PnjModulaire : pas d'habitant."); return false; }
            var pnj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            pnj.name = "Hank";
            pnj.transform.SetPositionAndRotation(new Vector3(-8f, 0f, -10f), Quaternion.LookRotation(Vector3.back));
            var apparence = pnj.GetComponent<ApparencePnj>();
            if (apparence) Regler(apparence, "graine", p => p.intValue = 4242);   // toujours le même homme
            pnj.AddComponent<CerveauPnj>();
            Debug.Log("Essai du recrutement : un habitant (Hank) qui vit sa vie : parle-lui pour le recruter.");
            return true;
        }

        // Un pick-up à côté de John (2026-11-27 : essayer « Monte, je t'emmène » : embaucher, choisir le Terrain du nord, conduire jusque-là,
        // s'arrêter : l'employé descend et va à son poste). Vrai si ajouté.
        static bool AjouterVoitureEssai()
        {
            if (Object.FindAnyObjectByType<Vehicule>(FindObjectsInactive.Include)) return false;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Vehicules/PickUp4x4.prefab");
            if (!prefab) { Debug.LogWarning("Essai du recrutement : pas de prefab PickUp4x4 : pas de voiture pour emmener l'employé."); return false; }
            var v = (GameObject)PrefabUtility.InstantiatePrefab(prefab, UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            v.transform.SetPositionAndRotation(new Vector3(-7f, 0.05f, -14f), Quaternion.LookRotation(Vector3.forward));
            Debug.Log("Essai du recrutement : un pick-up à côté de John, pour emmener l'employé au Terrain du nord.");
            return true;
        }

        // Les clics de souris dans l'interface (onglets et boutons du PC…) : un EventSystem et un GraphicRaycaster sur chaque canvas racine
        // (2026-11-21 : la scène n'en avait pas — ailleurs ils viennent de ConstruireMenuVente — et l'onglet Salariés ne répondait pas).
        // Vrai si quelque chose a été ajouté.
        static bool BrancherClicsInterface()
        {
            bool ajoute = false;
            if (!Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include))
            {
                new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
                ajoute = true;
            }
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (canvas.transform.parent && canvas.transform.parent.GetComponentInParent<Canvas>(true)) continue;
                if (canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>()) continue;
                canvas.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
                ajoute = true;
            }
            if (ajoute) Debug.Log("Essai du recrutement : EventSystem et GraphicRaycaster ajoutés (clics dans le PC).");
            return ajoute;
        }

        // Le seau et le sac de graines de 10 kg que l'essai met dans le coffre du poulailler (2026-11-22, Benjamin) : branchés sur le panneau
        // d'essai s'il ne les a pas (une scène faite avant). Vrai si quelque chose a été branché.
        static bool BrancherObjetsDuCoffre()
        {
            var essai = Object.FindAnyObjectByType<EssaiRecrutement>();
            if (!essai) return false;
            var objet = new SerializedObject(essai);
            bool change = false;
            void Brancher(string champ, string chemin)
            {
                var p = objet.FindProperty(champ);
                if (p == null || p.objectReferenceValue) return;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                Component modele = prefab ? (champ == "modeleSeau" ? prefab.GetComponent<Recipient>() : prefab.GetComponent<SacGraines>()) : null;
                if (!modele) { Debug.LogWarning($"Essai du recrutement : modèle introuvable ({chemin})."); return; }
                p.objectReferenceValue = modele;
                change = true;
            }
            Brancher("modeleSeau", "Assets/Ranch/Prefabs/Objets/Seau.prefab");
            Brancher("modeleSac", "Assets/Ranch/Prefabs/Objets/SacGraines10kg.prefab");
            if (change)
            {
                objet.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log("Essai du recrutement : un seau et un sac de graines de 10 kg iront dans le coffre du poulailler.");
            }
            return change;
        }

        // Les candidats en VRAIS PNJ (2026-11-23, Benjamin : « arrête de tester avec des mesh pour faire un PNJ, prends un PNJ au hasard ») :
        // chacun reçoit le corps des PNJ (PnjModulaire, « Apparence », sans fiche : son apparence est tirée au hasard à chaque Play), et les
        // rendus de l'ancienne capsule sont cachés (son collider, son Employe et son dialogue restent). Il marche alors par CorpsPnj. Vrai si
        // un candidat a été habillé.
        const string CheminCorpsPnj = "Assets/_Sandbox/VieDesPnj/Prefabs/PnjModulaire.prefab";

        static bool HabillerCandidats()
        {
            var corps = AssetDatabase.LoadAssetAtPath<GameObject>(CheminCorpsPnj);
            if (!corps) { Debug.LogWarning($"Essai du recrutement : {CheminCorpsPnj} introuvable : les candidats restent en capsule."); return false; }
            bool change = false;
            foreach (var e in Object.FindObjectsByType<Employe>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (e.GetComponentInChildren<ApparencePnj>(true)) continue;
                var apparence = (GameObject)PrefabUtility.InstantiatePrefab(corps, e.transform);
                apparence.name = "Apparence";
                apparence.transform.localPosition = Vector3.zero;
                apparence.transform.localRotation = Quaternion.identity;
                apparence.transform.localScale = Vector3.one;
                foreach (var r in e.GetComponentsInChildren<Renderer>(true))
                    if (!r.transform.IsChildOf(apparence.transform)) r.enabled = false;
                EditorUtility.SetDirty(e.gameObject);
                change = true;
            }
            if (change) Debug.Log("Essai du recrutement : les candidats sont de vrais PNJ (apparence tirée au hasard à chaque Play).");
            return change;
        }

        static void Candidat(ReglagesRanch reglages, GrapheDialogue graphe, Yarn.Unity.YarnProject projet, string nom, Vector3 position, int loyaute)
        {
            var ouvrier = InstancierPrefab(PrefabOuvrier, () => ConstruireModeleOuvrier(reglages), position,
                Quaternion.LookRotation(Vector3.back), DossierEmployes);
            ouvrier.name = nom;
            var employe = ouvrier.GetComponent<Employe>();
            if (employe) Regler(employe, "nom", p => p.stringValue = nom);
            var caractere = ouvrier.gameObject.AddComponent<CaractereIci>();
            caractere.ReglerLoyaute(loyaute);
            EditorUtility.SetDirty(caractere);
            var dialogue = ouvrier.gameObject.AddComponent<DialoguePnj>();
            if (projet) Lier(dialogue, "projet", projet);
            Regler(dialogue, "noeud", p => p.stringValue = graphe.Titre);
        }

        // Le choix du terrain (2026-11-18, Benjamin : « dans le dialogue, le joueur lui dit à quel terrain aller ») AJOUTÉ à un dialogue déjà
        // là, sans toucher à ses textes (une seule fois : rien si une carte « choisir_terrain » existe) :
        //  - juste après « L'embaucher » : une réplique « Sur quel terrain je travaille ? », puis Faire… « Lui dire sur quel terrain
        //    travailler » (les terrains du joueur en choix), puis la suite d'avant ;
        //  - embauché : un choix « Va travailler sur un autre terrain. » → le même choix → « D'accord, j'y vais. » → fin.
        static void AjouterChoixDuTerrain(GrapheDialogue g)
        {
            if (g.cartes.Exists(c => c.type == GrapheDialogue.TypeCarte.Faire && c.lignes.Exists(l => l.fonction == "choisir_terrain"))) return;
            Undo.RecordObject(g, "Choix du terrain de l'employé");
            GrapheDialogue.Carte Carte(GrapheDialogue.TypeCarte type, Vector2 position, string texte = null, string fonction = null)
            {
                var c = g.Ajouter(type, position);
                if (texte != null) c.texte = texte;
                if (fonction != null) c.lignes.Add(new GrapheDialogue.Ligne { fonction = fonction });
                return c;
            }
            var embaucher = g.cartes.Find(c => c.type == GrapheDialogue.TypeCarte.Faire && c.lignes.Exists(l => l.fonction == "embaucher"));
            if (embaucher != null)
            {
                var question = Carte(GrapheDialogue.TypeCarte.Replique, embaucher.position + new Vector2(150f, 160f), "Sur quel terrain je travaille ?");
                var choix = Carte(GrapheDialogue.TypeCarte.Faire, embaucher.position + new Vector2(450f, 160f), fonction: "choisir_terrain");
                choix.suivante = embaucher.suivante;
                question.suivante = choix.id;
                embaucher.suivante = question.id;
            }
            var si = g.cartes.Find(c => c.type == GrapheDialogue.TypeCarte.Si && c.lignes.Exists(l => l.fonction == "est_employe"));
            var accueil = si != null ? g.Trouver(si.suivante) : null;
            if (accueil != null && accueil.type == GrapheDialogue.TypeCarte.Replique)
            {
                var choix = Carte(GrapheDialogue.TypeCarte.Faire, accueil.position + new Vector2(300f, -160f), fonction: "choisir_terrain");
                accueil.choix.Add(new GrapheDialogue.Choix { texte = "Va travailler sur un autre terrain.", suivante = choix.id });
                var daccord = Carte(GrapheDialogue.TypeCarte.Replique, accueil.position + new Vector2(600f, -160f), "D'accord, j'y vais.");
                choix.suivante = daccord.id;
                var fin = Carte(GrapheDialogue.TypeCarte.Fin, accueil.position + new Vector2(900f, -160f));
                daccord.suivante = fin.id;
            }
            EditorUtility.SetDirty(g);
            AssetDatabase.SaveAssetIfDirty(g);
            Debug.Log("Ranch : dialogue des candidats : le choix du terrain est ajouté (après l'embauche, et « Va travailler sur un autre terrain. »). " +
                      "Si ce dialogue était ouvert dans Ranch > Dialogues, rouvre-le.");
        }

        // La NÉGOCIATION DU SALAIRE (2026-11-23, Benjamin : le prix dépend du statut social du joueur ; il peut négocier ; trop peu, le PNJ
        // refuse et on ne peut plus lui demander de la journée) AJOUTÉE au dialogue, sans toucher à ses textes (une seule fois : rien si
        // une carte « proposer_moins_10 » existe). Le choix qui menait à « L'embaucher » mène maintenant à :
        //   Si… on peut l'embaucher (pas de refus aujourd'hui) → « Pour @SalaireDemande par jour, je veux bien. »
        //        « D'accord. » → L'embaucher au salaire qu'il demande → la suite d'avant (le choix du terrain…)
        //        « Et pour 10 % de moins ? » / « Et pour 25 % de moins ? » → la proposition → Si… il accepte → « Bon… d'accord, marché
        //          conclu. » → la suite d'avant ; sinon « Non. Pour ce prix-là, je ne travaille pas. Revenez demain. » → fin
        //        « Je vais réfléchir. » → fin
        //   sinon → « Je vous ai déjà répondu. Revenez demain. » → fin
        // L'ancienne carte « L'embaucher » reste dans le graphe (plus reliée). Vrai si le graphe a changé.
        static bool AjouterNegociation(GrapheDialogue g)
        {
            if (g.cartes.Exists(c => c.type == GrapheDialogue.TypeCarte.Faire && c.lignes.Exists(l => l.fonction == "proposer_moins_10")))
                return MontantsDansLesChoix(g) | BarreAvantLePrix(g);
            var embaucher = g.cartes.Find(c => c.type == GrapheDialogue.TypeCarte.Faire && c.lignes.Exists(l => l.fonction == "embaucher"));
            if (embaucher == null) return false;
            GrapheDialogue.Choix choixEmbauche = null;
            foreach (var c in g.cartes)
                foreach (var ch in c.choix)
                    if (ch.suivante == embaucher.id) choixEmbauche = ch;
            if (choixEmbauche == null) return false;

            Undo.RecordObject(g, "Négociation du salaire");
            GrapheDialogue.Carte Carte(GrapheDialogue.TypeCarte type, Vector2 position, string texte = null, string fonction = null)
            {
                var c = g.Ajouter(type, position);
                if (texte != null) c.texte = texte;
                if (fonction != null) c.lignes.Add(new GrapheDialogue.Ligne { fonction = fonction });
                return c;
            }
            string apres = embaucher.suivante;
            Vector2 p = embaucher.position + new Vector2(0f, 420f);

            var peut = Carte(GrapheDialogue.TypeCarte.Si, p, fonction: "peut_embaucher");
            choixEmbauche.suivante = peut.id;
            var dejaNon = Carte(GrapheDialogue.TypeCarte.Replique, p + new Vector2(300f, 240f), "Je vous ai déjà répondu. Revenez demain.");
            peut.sinon = dejaNon.id;
            dejaNon.suivante = Carte(GrapheDialogue.TypeCarte.Fin, p + new Vector2(600f, 240f)).id;

            var prix = Carte(GrapheDialogue.TypeCarte.Replique, p + new Vector2(300f, 0f), "Pour @SalaireDemande par jour, je veux bien.");
            // la barre du statut social, au moment où il annonce son prix
            var barre = Carte(GrapheDialogue.TypeCarte.Faire, p + new Vector2(150f, -160f), fonction: "montrer_statut_social");
            peut.suivante = barre.id;
            barre.suivante = prix.id;
            var auPrix = Carte(GrapheDialogue.TypeCarte.Faire, p + new Vector2(600f, -160f), fonction: "embaucher_au_prix");
            auPrix.suivante = apres;
            prix.choix.Add(new GrapheDialogue.Choix { texte = "D'accord.", suivante = auPrix.id });
            float y = 0f;
            foreach (var (mot, fonction) in new[] { ("@SalaireMoins10", "proposer_moins_10"), ("@SalaireMoins25", "proposer_moins_25") })
            {
                var proposer = Carte(GrapheDialogue.TypeCarte.Faire, p + new Vector2(600f, y), fonction: fonction);
                prix.choix.Add(new GrapheDialogue.Choix { texte = $"Et pour {mot} ?", suivante = proposer.id });
                var accepte = Carte(GrapheDialogue.TypeCarte.Si, p + new Vector2(900f, y), fonction: "offre_acceptee");
                proposer.suivante = accepte.id;
                var oui = Carte(GrapheDialogue.TypeCarte.Replique, p + new Vector2(1200f, y - 60f), "Bon… d'accord, marché conclu.");
                accepte.suivante = oui.id;
                oui.suivante = apres;
                var non = Carte(GrapheDialogue.TypeCarte.Replique, p + new Vector2(1200f, y + 60f), "Non. Pour ce prix-là, je ne travaille pas. Revenez demain.");
                accepte.sinon = non.id;
                non.suivante = Carte(GrapheDialogue.TypeCarte.Fin, p + new Vector2(1500f, y + 60f)).id;
                y += 200f;
            }
            prix.choix.Add(new GrapheDialogue.Choix { texte = "Je vais réfléchir.", suivante = Carte(GrapheDialogue.TypeCarte.Fin, p + new Vector2(600f, y)).id });

            EditorUtility.SetDirty(g);
            AssetDatabase.SaveAssetIfDirty(g);
            Debug.Log("Ranch : dialogue des candidats : la négociation du salaire est ajoutée (selon le statut social du joueur). " +
                      "Si ce dialogue était ouvert dans Ranch > Dialogues, rouvre-le.");
            return true;
        }

        // « JE T'EMMÈNE » (2026-11-27, Benjamin : « tu ajoutes un dialogue après que le PNJ demande où aller ») AJOUTÉ au dialogue des
        // candidats, une seule fois (rien si une carte « emmener_au_terrain » existe), sans toucher à ses textes. Après le choix du terrain
        // qui suit « Sur quel terrain je travaille ? » :
        //   « Vous m'y emmenez, ou j'y vais à pied ? »
        //      « Monte, je t'emmène. » (gris sans voiture tout près) → Faire… « L'emmener à son terrain en voiture » → la suite d'avant
        //      « Vas-y à pied. » → la suite d'avant (« Avec plaisir. Dites-moi quoi faire depuis votre ordinateur. »)
        // Vrai si le graphe a changé.
        static bool AjouterEmmener(GrapheDialogue g)
        {
            if (g.cartes.Exists(c => c.type == GrapheDialogue.TypeCarte.Faire && c.lignes.Exists(l => l.fonction == "emmener_au_terrain"))) return false;
            GrapheDialogue.Carte choixTerrain = null;
            foreach (var c in g.cartes)
            {
                if (c.type != GrapheDialogue.TypeCarte.Replique || c.choix.Count > 0) continue;
                var apres = g.Trouver(c.suivante);
                if (apres != null && apres.type == GrapheDialogue.TypeCarte.Faire && apres.lignes.Exists(l => l.fonction == "choisir_terrain")) { choixTerrain = apres; break; }
            }
            if (choixTerrain == null)
            {
                Debug.LogWarning("Ranch : dialogue des candidats : pas trouvé « Sur quel terrain je travaille ? » suivi du choix du terrain : « Je t'emmène » n'est pas ajouté.");
                return false;
            }
            Undo.RecordObject(g, "L'emmener au terrain");
            string suite = choixTerrain.suivante;
            Vector2 p = choixTerrain.position + new Vector2(300f, 0f);
            var question = g.Ajouter(GrapheDialogue.TypeCarte.Replique, p);
            question.texte = "Vous m'y emmenez, ou j'y vais à pied ?";
            var emmener = g.Ajouter(GrapheDialogue.TypeCarte.Faire, p + new Vector2(300f, -120f));
            emmener.lignes.Add(new GrapheDialogue.Ligne { fonction = "emmener_au_terrain" });
            emmener.suivante = suite;
            question.choix.Add(new GrapheDialogue.Choix { texte = "Monte, je t'emmène.", suivante = emmener.id });
            question.choix.Add(new GrapheDialogue.Choix { texte = "Vas-y à pied.", suivante = suite });
            choixTerrain.suivante = question.id;
            EditorUtility.SetDirty(g);
            AssetDatabase.SaveAssetIfDirty(g);
            Debug.Log("Ranch : dialogue des candidats : « Vous m'y emmenez, ou j'y vais à pied ? » ajouté après le choix du terrain. " +
                      "Si ce dialogue était ouvert dans Ranch > Dialogues, rouvre-le.");
            return true;
        }

        // Une fois par session : le dialogue des candidats déjà là reçoit « Je t'emmène » s'il ne l'a pas (2026-11-27, demandé par Benjamin),
        // puis il est rangé et réécrit en Yarn ; et les terrains s'affichent tout de suite sous « Sur quel terrain je travaille ? ».
        [InitializeOnLoadMethod]
        static void PreparerEmmener()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool("Ranch.EmmenerAjoute2", false)) return;
                SessionState.SetBool("Ranch.EmmenerAjoute2", true);
                var graphe = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminDialogueCandidat);
                if (!graphe) return;
                bool range = AjouterEmmener(graphe);
                bool direct = TerrainsToutDeSuite(graphe);
                if (range) RangerDialogue(graphe);
                if (range || direct) ExportYarn.Ecrire(graphe);
            };
        }

        // La réplique juste avant le choix du terrain (« Sur quel terrain je travaille ? ») passe en « Choix tout de suite » (2026-11-27,
        // Benjamin : « on ne voit aucun terrain du joueur au moment du recrutement » : il fallait d'abord cliquer « … »). Vrai si changé.
        static bool TerrainsToutDeSuite(GrapheDialogue g)
        {
            bool change = false;
            foreach (var c in g.cartes)
            {
                if (c.type != GrapheDialogue.TypeCarte.Replique || c.choix.Count > 0 || c.choixDirects) continue;
                var apres = g.Trouver(c.suivante);
                if (apres == null || apres.type != GrapheDialogue.TypeCarte.Faire || !apres.lignes.Exists(l => l.fonction == "choisir_terrain")) continue;
                if (!change) Undo.RecordObject(g, "Terrains tout de suite");
                c.choixDirects = true;
                change = true;
            }
            if (!change) return false;
            EditorUtility.SetDirty(g);
            AssetDatabase.SaveAssetIfDirty(g);
            Debug.Log("Ranch : dialogue des candidats : « Sur quel terrain je travaille ? » montre les terrains tout de suite (« Choix tout de suite »). " +
                      "Si ce dialogue était ouvert dans Ranch > Dialogues, rouvre-le.");
            return true;
        }

        // Le dialogue rangé comme le fait « Ranger les cartes » (RangementCartes, tailles estimées par excès : aucune carte sur une autre).
        static void RangerDialogue(GrapheDialogue g)
        {
            Undo.RecordObject(g, "Ranger les cartes");
            RangementCartes.Ranger(g, null, RangementCartes.TailleEstimee);
            EditorUtility.SetDirty(g);
            AssetDatabase.SaveAssetIfDirty(g);
            Debug.Log("Ranch : dialogue des candidats rangé (les cartes ne se chevauchent plus). Si ce dialogue était ouvert dans Ranch > Dialogues, rouvre-le.");
        }

        // La barre du statut social juste avant l'annonce du prix (2026-11-23, Benjamin : « affiche le statut social du joueur au moment de
        // la négo »), dans une négociation déjà ajoutée : une carte Faire… « montrer_statut_social » glissée entre « Si… on peut l'embaucher »
        // et la réplique du prix. Rien si elle y est déjà. Vrai si le graphe a changé.
        static bool BarreAvantLePrix(GrapheDialogue g)
        {
            if (g.cartes.Exists(c => c.type == GrapheDialogue.TypeCarte.Faire && c.lignes.Exists(l => l.fonction == "montrer_statut_social"))) return false;
            var peut = g.cartes.Find(c => c.type == GrapheDialogue.TypeCarte.Si && c.lignes.Exists(l => l.fonction == "peut_embaucher"));
            var prix = peut != null ? g.Trouver(peut.suivante) : null;
            if (prix == null) return false;
            Undo.RecordObject(g, "Statut social pendant la négociation");
            var barre = g.Ajouter(GrapheDialogue.TypeCarte.Faire, peut.position + new Vector2(150f, -160f));
            barre.lignes.Add(new GrapheDialogue.Ligne { fonction = "montrer_statut_social" });
            peut.suivante = barre.id;
            barre.suivante = prix.id;
            EditorUtility.SetDirty(g);
            AssetDatabase.SaveAssetIfDirty(g);
            Debug.Log("Ranch : dialogue des candidats : la barre du statut social s'affiche quand il annonce son prix.");
            return true;
        }

        // Les choix de la négociation déjà ajoutée : les montants au lieu des pourcentages (2026-11-23, Benjamin : « affiche plutôt le prix »).
        // Seuls les deux textes d'origine sont remplacés ; un texte réécrit à la main est gardé. Vrai si le graphe a changé.
        static bool MontantsDansLesChoix(GrapheDialogue g)
        {
            bool change = false;
            foreach (var c in g.cartes)
                foreach (var ch in c.choix)
                {
                    string nouveau = ch.texte == "Et pour 10 % de moins ?" ? "Et pour @SalaireMoins10 ?"
                        : ch.texte == "Et pour 25 % de moins ?" ? "Et pour @SalaireMoins25 ?" : null;
                    if (nouveau == null) continue;
                    if (!change) Undo.RecordObject(g, "Montants de la négociation");
                    ch.texte = nouveau;
                    change = true;
                }
            if (!change) return false;
            EditorUtility.SetDirty(g);
            AssetDatabase.SaveAssetIfDirty(g);
            Debug.Log("Ranch : dialogue des candidats : les choix de la négociation affichent le montant proposé.");
            return true;
        }

        // Le dialogue de départ (prototype, Benjamin le réécrit) : embauché, il propose ce qu'il veut (une prime) ; sinon, la question de
        // l'embauche. Les choix reliés à une carte Faire… sont grisés quand c'est impossible, cachés quand ça n'a plus de sens.
        static GrapheDialogue NouveauDialogueCandidat()
        {
            var g = ScriptableObject.CreateInstance<GrapheDialogue>();
            g.titre = "CandidatEmploye";
            var debut = g.Debut;
            debut.position = new Vector2(40f, 300f);
            GrapheDialogue.Carte Replique(string texte, float x, float y)
            {
                var c = g.Ajouter(GrapheDialogue.TypeCarte.Replique, new Vector2(x, y));
                c.texte = texte;
                return c;
            }
            GrapheDialogue.Carte Faire(string fonction, float x, float y)
            {
                var c = g.Ajouter(GrapheDialogue.TypeCarte.Faire, new Vector2(x, y));
                c.lignes.Add(new GrapheDialogue.Ligne { fonction = fonction });
                return c;
            }
            var si = g.Ajouter(GrapheDialogue.TypeCarte.Si, new Vector2(300f, 300f));
            si.lignes.Add(new GrapheDialogue.Ligne { fonction = "est_employe" });
            debut.suivante = si.id;

            // embauché
            var oui = Replique("Oui, patron ?", 600f, 120f);
            si.suivante = oui.id;
            var prime = Faire("donner_prime", 900f, 60f);
            oui.choix.Add(new GrapheDialogue.Choix { texte = "Tiens, une prime.", suivante = prime.id });
            var merci = Replique("Merci, patron ! Ça fait plaisir.", 1200f, 60f);
            prime.suivante = merci.id;
            var fin1 = g.Ajouter(GrapheDialogue.TypeCarte.Fin, new Vector2(1500f, 60f));
            merci.suivante = fin1.id;
            var finOui = g.Ajouter(GrapheDialogue.TypeCarte.Fin, new Vector2(900f, 200f));
            oui.choix.Add(new GrapheDialogue.Choix { texte = "Rien, continue.", suivante = finOui.id });

            // pas encore embauché
            var bonjour = Replique("Bonjour.", 600f, 460f);
            si.sinon = bonjour.id;
            var embaucher = Faire("embaucher", 900f, 400f);
            bonjour.choix.Add(new GrapheDialogue.Choix { texte = "Est-ce que ça vous intéresserait de travailler pour moi ?", suivante = embaucher.id });
            var accepte = Replique("Avec plaisir. Dites-moi quoi faire depuis votre ordinateur.", 1200f, 400f);
            embaucher.suivante = accepte.id;
            var fin2 = g.Ajouter(GrapheDialogue.TypeCarte.Fin, new Vector2(1500f, 400f));
            accepte.suivante = fin2.id;
            var finNon = g.Ajouter(GrapheDialogue.TypeCarte.Fin, new Vector2(900f, 560f));
            bonjour.choix.Add(new GrapheDialogue.Choix { texte = "Au revoir.", suivante = finNon.id });
            return g;
        }
    }
}
