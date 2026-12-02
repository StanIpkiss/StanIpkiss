using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA SCÈNE D'ESSAI « ACHETER UN COMMERCE » (2026-11-29, Benjamin : « go, lance le prototype » ; la boucle Gagner → Posséder → Défendre,
    // d'abord seulement l'achat ; Docs/CommercesPossedes.md). Assets/Ranch/Scenes/Essais/AchatCommerce.unity, sur le sol des essais
    // (100 × 100 m, murs à 48 m) : une rue, un GARAGE à vendre (enseigne, pancarte « À VENDRE », comptoir et caisse), un AGENT DES FOX
    // devant (un vrai personnage : fiche, corps, dialogue de base), John de l'autre côté de la rue avec 8 000 $.
    // « TOUT LANCER : acheter un commerce » : la scène (faite une fois, puis rouverte), Play ; l'état en direct en haut à gauche
    // (EssaiAchatCommerce), le journal Logs/Tests/achat_commerce.txt.
    public static partial class ConstructeurScene
    {
        const string CheminEssaiAchatCommerce = "Assets/Ranch/Scenes/Essais/AchatCommerce.unity";
        const string PrefabAgentCommerce = "Assets/Ranch/Prefabs/NPC/PnjAgentFoxCommerce.prefab";
        const string FicheAgentCommerce = "Assets/Ranch/CreatorPersonnages/AgentFoxCommerce.asset";
        const string GrapheAgentCommerce = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/AgentFoxCommerce.asset";

        [OutilRanch("Ranch/Essais/TOUT LANCER : acheter un commerce")]
        static void ToutLancerAchatCommerce()
        {
            if (ApresLePlay(ToutLancerAchatCommerce)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(CheminEssaiAchatCommerce)) EditorSceneManager.OpenScene(CheminEssaiAchatCommerce);
            else if (!ConstruireEssaiAchatCommerce()) return;
            // (2026-11-29) une scène d'avant le local vide : refaite (c'est une scène d'essai générée, rien de Benjamin dedans)
            bool aUnLocalVide = false, sansGaragiste = false;
            foreach (var c in Object.FindObjectsByType<CommerceAVendre>(FindObjectsSortMode.None))
            {
                if (c.localVide) aUnLocalVide = true;
                else if (!c.Commercant) sansGaragiste = true;
            }
            // (et celle de la table aux plans, retirée : c'est l'agent qui demande ; et celle d'avant le garagiste)
            bool sansPC = !Object.FindAnyObjectByType<PCBoutique>();
            bool sansRacket = !Object.FindAnyObjectByType<RacketClan>();
            // (2026-11-29, la scène du racket validée) un racket d'avant la voiture : la scène est refaite
            // (et une voiture qui ne roule pas : seul PickUp4x4 a un VehiculeAMoteur)
            foreach (var r in Object.FindObjectsByType<RacketClan>(FindObjectsSortMode.None))
            {
                var v = new SerializedObject(r).FindProperty("voiture").objectReferenceValue as GameObject;
                if (!v || !v.GetComponent<VehiculeAMoteur>()) sansRacket = true;
                // (2026-11-29, Benjamin : « les Fox ne rackettent jamais les boutiques, il faut l'enlever ») : une scène avec la boutique
                // rackettée par les Fox, ou un racket aux hommes manquants (leurs personnages d'essai rangés) : refaite
                if (r.Commerce && r.Commerce.clanDuQuartier == Clan.Fox) sansRacket = true;
                var liste = new SerializedObject(r).FindProperty("hommes");
                for (int i = 0; i < liste.arraySize; i++) if (!liste.GetArrayElementAtIndex(i).objectReferenceValue) sansRacket = true;
            }
            if ((!aUnLocalVide || sansGaragiste || sansPC || sansRacket || GameObject.Find("Table aux plans")) && !ConstruireEssaiAchatCommerce()) return;
            AjouterQuestionDuLocal();
            VoirCommercesPossiblesDansLeDialogue(GrapheAgentCommerce.Replace(".asset", "Local.asset"));   // (2026-12-01)
            PreparerCandidats(ChargerOuCreerReglages());
            PreparerClients(ChargerOuCreerReglages());   // (2026-12-02) les clients font la recette
            var essai = Object.FindAnyObjectByType<EssaiAchatCommerce>();
            if (essai) Selection.activeGameObject = essai.gameObject;
            Debug.Log("Ranch : essai de l'achat d'un commerce : Play. Lis la pancarte « À VENDRE » du garage, parle à l'agent des Fox, signe ; l'état en haut à gauche, le journal dans Logs/Tests/achat_commerce.txt.");
            EditorApplication.EnterPlaymode();
        }

        [OutilRanch("Ranch/Essais/Refaire la scène de l'achat d'un commerce")]
        static void RefaireEssaiAchatCommerce()
        {
            if (ApresLePlay(RefaireEssaiAchatCommerce)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConstruireEssaiAchatCommerce();
        }

        static bool ConstruireEssaiAchatCommerce()
        {
            var agentPrefab = PrefabDeLAgentCommerce();
            if (!agentPrefab) { Debug.LogError("Essai de l'achat d'un commerce : le prefab de l'agent des Fox n'a pas pu être créé."); return false; }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            ConstruireEnvironnement(m, m.prairie);   // le sol des essais : 100 × 100 m, murs à 48 m

            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);
            ConstruireJoueur(m, reglages, new Vector3(0f, 0.05f, -14f), out _, out var mains, out var interaction);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);
            ConstruireAffichageHeure(temps);
            BrancherClicsInterface();

            // la rue (dessinée), le trottoir devant le garage
            var gris = MateriauExistant("RouteEssai", new Color(0.24f, 0.24f, 0.25f));
            var trottoir = MateriauExistant("TrottoirEssai", new Color(0.62f, 0.6f, 0.56f));
            Bloc(PrimitiveType.Cube, "Chaussée", null, new Vector3(0f, 0.01f, -6f), new Vector3(90f, 0.02f, 8f), gris, false);
            Bloc(PrimitiveType.Cube, "Trottoir", null, new Vector3(0f, 0.06f, 0.5f), new Vector3(90f, 0.12f, 5f), trottoir);

            var garage = ConstruireGarage(m, reglages, out var commerce, out var enseigne);
            PlacerAgentEtVue(scene, agentPrefab, "Agent des Fox", garage, commerce, enseigne);
            // le garagiste derrière son comptoir, tourné vers la porte
            var garagistePrefab = PrefabDuGaragiste();
            if (garagistePrefab)
            {
                var garagiste = (GameObject)PrefabUtility.InstantiatePrefab(garagistePrefab, scene);
                garagiste.name = "Garagiste";
                garagiste.transform.SetPositionAndRotation(garage.position + new Vector3(-2.2f, 0.12f, 6.4f), Quaternion.LookRotation(Vector3.back));
                Lier(commerce, "commercant", garagiste.transform);
            }

            // (2026-11-29, choix B) un LOCAL VIDE à côté : on l'achète, puis on choisit ce qu'il devient (table aux plans) ; son agent à lui
            var agentLocalPrefab = PrefabDeLAgentCommerce(true);
            AjouterQuestionDuLocal();
            PreparerCandidats(reglages);
            var local = ConstruireLocal(m, new Vector3(14f, 0f, 3f), "Local de Main Street", 3500, true, out var commerceLocal, out var enseigneLocal);
            if (agentLocalPrefab) PlacerAgentEtVue(scene, agentLocalPrefab, "Agent des Fox (local vide)", local, commerceLocal, enseigneLocal);

            var essai = new GameObject("Essai de l'achat d'un commerce").AddComponent<EssaiAchatCommerce>();
            Lier(essai, "commerce", commerce);

            // (2026-11-29) LE RACKET : deux boutiques déjà au joueur, chez les Hill et chez les Reed, chacune avec son commerçant ; les hommes
            // du clan viennent les racketter (RacketClan : boutons en haut à gauche). PAS les Fox (Benjamin : ils ne rackettent jamais).
            var possedes = new[]
            {
                BoutiqueDuRacket(scene, m, new Vector3(-14f, 0f, 3f), "Bazar de Main Street", Clan.Hill, 380, ("NedCollins", "Ned Collins"),
                    new[] { ("CarlVance", "Carl Vance"), ("WesTurner", "Wes Turner"), ("RoyMercer", "Roy Mercer") }, "PickUp4x4"),
                BoutiqueDuRacket(scene, m, new Vector3(28f, 0f, 3f), "Bar du désert", Clan.Reed, 420, ("LouReyes", "Lou Reyes"),
                    new[] { ("BoReed", "Bo Reed"), ("JesseReed", "Jesse Reed"), ("TyReed", "Ty Reed") }, "PickUp4x4"),
            };
            var soEssai = new SerializedObject(essai);
            var champ = soEssai.FindProperty("possedesAuDebut");
            champ.arraySize = possedes.Length;
            for (int i = 0; i < possedes.Length; i++) champ.GetArrayElementAtIndex(i).objectReferenceValue = possedes[i];
            soEssai.ApplyModifiedPropertiesWithoutUndo();

            // le sol partout où l'on marche (scene-essai-sol-verifie)
            foreach (var p in new[] { new Vector3(0f, 0f, -14f), new Vector3(0f, 0f, 1.6f), new Vector3(0f, 0f, 9f), new Vector3(-30f, 0f, -30f), new Vector3(30f, 0f, 30f) })
                if (!Physics.Raycast(p + Vector3.up * 5f, Vector3.down, 20f))
                    Debug.LogWarning($"Essai de l'achat d'un commerce : pas de sol en {p} !");

            Directory.CreateDirectory(Path.GetDirectoryName(CheminEssaiAchatCommerce));
            EditorSceneManager.SaveScene(scene, CheminEssaiAchatCommerce);
            Selection.activeGameObject = essai.gameObject;
            Debug.Log($"Scène de l'achat d'un commerce : {CheminEssaiAchatCommerce}.");
            return true;
        }

        // L'agent devant la porte (à gauche), tourné vers la rue ; d'où la caméra regarde la façade quand l'enseigne change.
        static void PlacerAgentEtVue(UnityEngine.SceneManagement.Scene scene, GameObject agentPrefab, string nom, Transform racine, CommerceAVendre commerce, Transform enseigne)
        {
            var agent = (GameObject)PrefabUtility.InstantiatePrefab(agentPrefab, scene);
            agent.name = nom;
            agent.transform.SetPositionAndRotation(racine.position + new Vector3(-2.6f, 0.12f, -1.4f), Quaternion.LookRotation(Vector3.back));
            Lier(commerce, "agent", agent.transform);
            var vue = new GameObject("Vue de la façade").transform;
            vue.SetParent(racine, false);
            vue.position = racine.position + new Vector3(0f, 2.4f, -11f);
            vue.rotation = Quaternion.LookRotation(enseigne.position - vue.position);
            Lier(commerce, "vueFacade", vue);
        }

        static Transform ConstruireGarage(Materiaux m, ReglagesRanch reglages, out CommerceAVendre commerce, out Transform enseigne) =>
            ConstruireLocal(m, new Vector3(0f, 0f, 3f), "Garage", 6000, false, out commerce, out enseigne);

        // Un commerce de l'essai : 10 × 9 m, la façade côté rue (vers -Z) avec sa porte, l'enseigne au-dessus, la pancarte « À VENDRE » à
        // droite de la porte ; dedans, le comptoir et sa caisse ; un local VIDE : en plus, la table aux plans (« Aménager le local »), et son
        // enseigne est vide. Blockout (les vrais bâtiments viendront avec les assets).
        static Transform ConstruireLocal(Materiaux m, Vector3 position, string nom, int prix, bool vide, out CommerceAVendre commerce, out Transform enseigne)
        {
            var racine = new GameObject(nom).transform;
            racine.position = position;
            var mur = m.murMaison ? m.murMaison : m.boisPeint;
            var toit = m.toitGrange ? m.toitGrange : m.boisSombre;
            const float L = 10f, P = 9f, H = 4.2f, E = 0.25f;
            // le fond et les côtés
            Bloc(PrimitiveType.Cube, "Mur du fond", racine, new Vector3(0f, H / 2f, P), new Vector3(L, H, E), mur);
            Bloc(PrimitiveType.Cube, "Mur gauche", racine, new Vector3(-L / 2f, H / 2f, P / 2f), new Vector3(E, H, P), mur);
            Bloc(PrimitiveType.Cube, "Mur droit", racine, new Vector3(L / 2f, H / 2f, P / 2f), new Vector3(E, H, P), mur);
            // la façade et sa porte (2,2 × 2,6 m au milieu)
            const float porte = 2.2f, hautPorte = 2.6f;
            float cote = (L - porte) / 2f;
            Bloc(PrimitiveType.Cube, "Façade gauche", racine, new Vector3(-(porte + cote) / 2f, H / 2f, 0f), new Vector3(cote, H, E), mur);
            Bloc(PrimitiveType.Cube, "Façade droite", racine, new Vector3((porte + cote) / 2f, H / 2f, 0f), new Vector3(cote, H, E), mur);
            Bloc(PrimitiveType.Cube, "Au-dessus de la porte", racine, new Vector3(0f, (H + hautPorte) / 2f, 0f), new Vector3(porte, H - hautPorte, E), mur);
            Bloc(PrimitiveType.Cube, "Toit", racine, new Vector3(0f, H + 0.15f, P / 2f), new Vector3(L + 0.6f, 0.3f, P + 0.6f), toit);
            Bloc(PrimitiveType.Cube, "Sol du garage", racine, new Vector3(0f, 0.06f, P / 2f), new Vector3(L, 0.12f, P), m.roche ? m.roche : mur);

            commerce = racine.gameObject.AddComponent<CommerceAVendre>();
            commerce.nomCommerce = nom;
            commerce.prixDeBase = prix;
            commerce.localVide = vide;

            // l'enseigne : un bandeau sombre au-dessus de la porte, le nom en lettres claires (côté rue)
            var bandeau = Bloc(PrimitiveType.Cube, "Enseigne", racine, new Vector3(0f, H - 0.55f, -0.2f), new Vector3(5.6f, 0.8f, 0.12f), m.boisSombre).transform;
            var texteObjet = new GameObject("Nom");
            texteObjet.transform.SetParent(racine, false);
            texteObjet.transform.localPosition = new Vector3(0f, H - 0.55f, -0.28f);
            var texte = texteObjet.AddComponent<TextMeshPro>();
            texte.text = vide ? "" : nom.ToUpperInvariant();
            texte.font = StyleRanch.Titre ? StyleRanch.Titre : texte.font;
            texte.fontSize = 5f;
            texte.alignment = TextAlignmentOptions.Center;
            texte.color = new Color(0.97f, 0.9f, 0.7f);
            texte.rectTransform.sizeDelta = new Vector2(5.4f, 0.8f);
            texte.enableWordWrapping = false;
            Lier(commerce, "enseigne", texte);
            enseigne = bandeau;

            // la pancarte « À VENDRE », accrochée à la façade, à droite de la porte
            var pancarte = new GameObject("Pancarte À VENDRE").transform;
            pancarte.SetParent(racine, false);
            pancarte.localPosition = new Vector3(2.3f, 1.55f, -0.2f);
            var panneau = Bloc(PrimitiveType.Cube, "Panneau", pancarte, Vector3.zero, new Vector3(1.1f, 0.7f, 0.06f), m.boisPeint ? m.boisPeint : mur).transform;
            var ecriteau = new GameObject("À vendre");
            ecriteau.transform.SetParent(panneau, false);
            ecriteau.transform.localPosition = new Vector3(0f, 0f, -0.6f);
            ecriteau.transform.localScale = new Vector3(1f / 1.1f, 1f / 0.7f, 1f);
            var mots = ecriteau.AddComponent<TextMeshPro>();
            mots.text = "À VENDRE";
            mots.font = StyleRanch.Titre ? StyleRanch.Titre : mots.font;
            mots.fontSize = 2.6f;
            mots.alignment = TextAlignmentOptions.Center;
            mots.color = new Color(0.62f, 0.12f, 0.1f);
            mots.rectTransform.sizeDelta = new Vector2(1f, 0.6f);
            var lecture = pancarte.gameObject.AddComponent<PancarteCommerce>();
            Lier(lecture, "commerce", commerce);
            Lier(lecture, "panneauCommerce", panneau);
            var fiche = Object.FindAnyObjectByType<FichePancarte>(FindObjectsInactive.Include);
            if (fiche) Lier(lecture, "fiche", fiche);
            Lier(commerce, "pancarteAVendre", pancarte.gameObject);

            // dedans : le comptoir et la caisse
            Bloc(PrimitiveType.Cube, "Comptoir", racine, new Vector3(-2.2f, 0.55f, 5.5f), new Vector3(3f, 1.1f, 0.8f), m.boisSombre);
            var caisse = Bloc(PrimitiveType.Cube, "Caisse", racine, new Vector3(-2.6f, 1.25f, 5.5f), new Vector3(0.5f, 0.3f, 0.4f), m.metal ? m.metal : m.boisSombre);
            var composant = caisse.AddComponent<CaisseCommerce>();
            Lier(commerce, "caisse", composant);

            // (2026-11-29) le petit PC de la boutique, sur le comptoir : il ne gère que ce commerce
            var pc = Bloc(PrimitiveType.Cube, "PC de la boutique", racine, new Vector3(-1.3f, 1.4f, 5.6f), new Vector3(0.55f, 0.4f, 0.08f), m.metal ? m.metal : m.boisSombre);
            pc.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Bloc(PrimitiveType.Cube, "Écran", pc.transform, new Vector3(0f, 0f, 0.6f), new Vector3(0.9f, 0.85f, 0.2f), MateriauExistant("EcranPCBoutique", new Color(0.55f, 0.75f, 0.85f)), false);
            pc.AddComponent<PCBoutique>();
            // la place du commerçant, derrière le comptoir ; d'où arrive un candidat embauché (le bout de la rue)
            var poste = new GameObject("Poste du commerçant").transform;
            poste.SetParent(racine, false);
            poste.localPosition = new Vector3(-2.2f, 0.12f, 6.4f);
            poste.localRotation = Quaternion.LookRotation(Vector3.back);
            Lier(commerce, "posteCommercant", poste);
            var arrivee = new GameObject("Arrivée des candidats").transform;
            arrivee.SetParent(racine, false);
            arrivee.position = new Vector3(-30f, 0.12f, 1.6f);
            Lier(commerce, "arriveeCandidat", arrivee);
            return racine;
        }

        // L'agent des Fox qui vend les commerces : une copie du marchand de la quincaillerie (corps, dialogue), SANS boutique ; sa fiche
        // (apparence au hasard, à retoucher dans le créateur) et son dialogue de base (« Je le prends » → acheter_commerce) ; jamais écrasés.
        // LA QUESTION DE L'AGENT DU LOCAL (2026-11-29, Benjamin : « ça doit être l'agent des Fox qui demande, pas une boîte ») : au début de
        // son dialogue, une carte Si… « Son local vide est acheté, pas encore aménagé » → « Le local est à vous. Qu'est-ce que vous voulez en
        // faire ? » : « Voir ce qu'on peut en faire. » (Faire… choisir_amenagement) / « Je verrai plus tard. » ; sinon : son dialogue d'avant.
        // Ajoutée une seule fois (s'il n'y a pas déjà une carte choisir_amenagement), copie du dialogue avant, cartes rangées ensuite.
        static void AjouterQuestionDuLocal() =>
            AjouterBrancheAuDebut(GrapheAgentCommerce.Replace(".asset", "Local.asset"), "local_a_amenager",
                "Le local est à vous. Qu'est-ce que vous voulez en faire ?",
                ("Voir ce qu'on peut en faire.", "choisir_amenagement", null),
                ("Je verrai plus tard.", null, "Je reste dans le coin. Revenez me voir quand vous aurez décidé."));

        // Au DÉBUT d'un dialogue (fait par mes outils, jamais un dialogue de Benjamin) : une carte Si… « condition » → une réplique et ses
        // choix ; chaque choix : une action Faire… (fonction) puis la fin, ou une réponse puis la fin ; sinon : son dialogue d'avant.
        // Une seule fois (une carte Si… avec cette condition existe déjà : rien), copie du dialogue avant, cartes rangées ensuite.
        static void AjouterBrancheAuDebut(string chemin, string condition, string texte, params (string choix, string fonction, string reponse)[] choix)
        {
            // (audit 2026-12-02, règle « dialogues jamais retouchés » du 2026-11-23) UNE SEULE FOIS par dialogue et par branche, retenu dans
            // EditorPrefs : si Benjamin retire la carte dans sa fenêtre des dialogues, l'outil ne la remet plus
            string fait = $"Ranch.SceneEssaiAchatCommerce.Branche.{Path.GetFileName(chemin)}.{condition}";
            if (EditorPrefs.GetBool(fait)) return;
            var g = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(chemin);
            if (!g) return;
            if (g.cartes.Exists(c => c.type == GrapheDialogue.TypeCarte.Si && c.lignes.Exists(l => l.fonction == condition))) { EditorPrefs.SetBool(fait, true); return; }
            EditorPrefs.SetBool(fait, true);
            var debut = g.cartes.Find(c => c.type == GrapheDialogue.TypeCarte.Debut);
            if (debut == null || string.IsNullOrEmpty(debut.suivante)) { Debug.LogWarning($"Dialogue {chemin} : pas de carte de début : « {condition} » non ajouté."); return; }
            const string Copie = "Sauvegardes/Dialogues-avant-commerces/";
            Directory.CreateDirectory(Copie);
            if (!File.Exists(Copie + Path.GetFileName(chemin))) File.Copy(chemin, Copie + Path.GetFileName(chemin));

            var p = debut.position + new Vector2(0f, -320f);
            var si = g.Ajouter(GrapheDialogue.TypeCarte.Si, p);
            si.lignes.Add(new GrapheDialogue.Ligne { fonction = condition });
            var replique = g.Ajouter(GrapheDialogue.TypeCarte.Replique, p + new Vector2(300f, 0f));
            replique.texte = texte;
            for (int i = 0; i < choix.Length; i++)
            {
                var (libelle, fonction, reponse) = choix[i];
                var q = p + new Vector2(600f, (i - (choix.Length - 1) / 2f) * 160f);
                // (une action, puis sa réponse, puis la fin ; l'une ou l'autre peut manquer)
                var fin = g.Ajouter(GrapheDialogue.TypeCarte.Fin, q + new Vector2(600f, 0f));
                string suite = fin.id;
                if (!string.IsNullOrEmpty(reponse))
                {
                    var r = g.Ajouter(GrapheDialogue.TypeCarte.Replique, q + new Vector2(300f, 0f));
                    r.texte = reponse;
                    r.suivante = suite;
                    suite = r.id;
                }
                if (!string.IsNullOrEmpty(fonction))
                {
                    var faire = g.Ajouter(GrapheDialogue.TypeCarte.Faire, q);
                    faire.lignes.Add(new GrapheDialogue.Ligne { fonction = fonction });
                    faire.suivante = suite;
                    suite = faire.id;
                }
                replique.choix.Add(new GrapheDialogue.Choix { texte = libelle, suivante = suite });
            }
            si.suivante = replique.id;
            si.sinon = debut.suivante;
            debut.suivante = si.id;
            RangementCartes.Ranger(g, debut.groupe, RangementCartes.TailleEstimee);
            EditorUtility.SetDirty(g);
            AssetDatabase.SaveAssetIfDirty(g);
            ExportYarn.Ecrire(g);
            Debug.Log($"Dialogue {Path.GetFileNameWithoutExtension(chemin)} : « {texte} » ajouté au début (copie d'avant : {Copie}).");
        }

        // ───── LE RACKET (2026-11-29) : une boutique du joueur dans le quartier d'un clan, son commerçant, les hommes du clan ─────

        // Le dialogue du chef d'un racket : ses répliques de la SCÈNE validée le 2026-11-29 (demande à 3 choix, recule, s'énerve, recule devant
        // l'arme). Les Hill et les Reed seulement (les Fox ne rackettent pas). Une ancienne branche « racket_demande » sans « tenir tête »
        // (1er prototype, faite par cet outil) est remplacée.
        static void RepliquesDuChef(string grapheChef, Clan clan)
        {
            var g = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(grapheChef);
            if (g && g.cartes.Exists(c => c.type == GrapheDialogue.TypeCarte.Si && c.lignes.Exists(l => l.fonction == "racket_demande"))
                  && !g.cartes.Exists(c => c.type == GrapheDialogue.TypeCarte.Faire && c.lignes.Exists(l => l.fonction == "racket_tenir_tete")))
                RetirerBranche(g, "racket_demande");
            string demande = clan == Clan.Hill ? "Ici, c'est la ville des Hill. Tout le monde paie sa part : @PartRacket $ par semaine."
                : "Belle boutique. Les Reed tiennent ce coin. @PartRacket $ par semaine, et il ne lui arrivera rien. À lui non plus.";
            AjouterBrancheAuDebut(grapheChef, "racket_demande", demande,
                ("Je paie.", "racket_payer", "Voilà. C'était pas si dur."),
                ("Sortez de ma boutique.", "racket_tenir_tete", null),
                ("Je ne paierai rien.", "racket_refuser", null));
            AjouterBrancheAuDebut(grapheChef, "racket_recule", "D'accord… D'accord. On reviendra.", ("…", null, null));
            AjouterBrancheAuDebut(grapheChef, "racket_enerve", "T'aurais pas dû dire ça.", ("…", null, null));
            AjouterBrancheAuDebut(grapheChef, "racket_recule_arme", "Doucement… Doucement. On repassera quand ton patron sera là.", ("…", null, null));
        }

        // Retire une branche ajoutée par AjouterBrancheAuDebut : la carte Si… et tout ce qu'on n'atteint que par son « Oui ».
        static void RetirerBranche(GrapheDialogue g, string condition)
        {
            var si = g.cartes.Find(c => c.type == GrapheDialogue.TypeCarte.Si && c.lignes.Exists(l => l.fonction == condition));
            if (si == null) return;
            var aRetirer = new System.Collections.Generic.HashSet<string>();
            var pile = new System.Collections.Generic.Stack<string>();
            pile.Push(si.suivante);
            while (pile.Count > 0)
            {
                var id = pile.Pop();
                var c = g.Trouver(id);
                if (c == null || !aRetirer.Add(id)) continue;
                pile.Push(c.suivante);
                foreach (var ch in c.choix) pile.Push(ch.suivante);
            }
            foreach (var c in g.cartes)
            {
                if (c.suivante == si.id) c.suivante = si.sinon;
                if (c.sinon == si.id) c.sinon = si.sinon;
                foreach (var ch in c.choix) if (ch.suivante == si.id) ch.suivante = si.sinon;
            }
            g.cartes.RemoveAll(c => c == si || aRetirer.Contains(c.id));
            EditorUtility.SetDirty(g);
            AssetDatabase.SaveAssetIfDirty(g);
        }

        static CommerceAVendre BoutiqueDuRacket(UnityEngine.SceneManagement.Scene scene, Materiaux m, Vector3 position, string nom, Clan clan, int recette,
            (string cle, string nom) commercant, (string cle, string nom)[] hommes, string voiture = null)
        {
            var racine = ConstruireLocal(m, position, nom, 5000, false, out var commerce, out _);
            commerce.clanDuQuartier = clan;
            commerce.recetteParSemaine = recette;
            var poste = racine.Find("Poste du commerçant");
            var prefabCommercant = PnjEssai(commercant.cle, commercant.nom, new[]
            {
                ("Bonjour patron. La boutique tourne.", new[] { "Bon travail.", "À plus tard." }),
                ("Re-bonjour @NomJoueur. Tout va bien ici.", new[] { "Parfait.", "À plus tard." }),
            });
            if (prefabCommercant && poste)
            {
                var pnj = (GameObject)PrefabUtility.InstantiatePrefab(prefabCommercant, scene);
                pnj.transform.SetPositionAndRotation(poste.position, poste.rotation);
                Lier(commerce, "commercant", pnj.transform);
            }
            // les hommes du clan (le chef en premier) et son dialogue : la demande ; chez les Fox, aussi l'offre de rachat
            var prefabs = new GameObject[hommes.Length];
            for (int i = 0; i < hommes.Length; i++)
                prefabs[i] = PnjEssai(hommes[i].cle, hommes[i].nom, new[]
                {
                    ("Tu parles au chef, pas à moi.", new[] { "D'accord.", "…" }),
                    ("Quoi encore ?", new[] { "Rien.", "…" }),
                });
            RepliquesDuChef($"Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/Essai_{hommes[0].cle}.asset", clan);
            var racket = racine.gameObject.AddComponent<RacketClan>();
            var so = new SerializedObject(racket);
            so.FindProperty("commerce").objectReferenceValue = commerce;
            var liste = so.FindProperty("hommes");
            liste.arraySize = prefabs.Length;
            for (int i = 0; i < prefabs.Length; i++) liste.GetArrayElementAtIndex(i).objectReferenceValue = prefabs[i];
            // leur voiture arrive par la route, du bout de la rue le plus proche (hors de vue), et s'arrête devant la boutique
            var arrivee = new GameObject("Arrivée du clan").transform;
            arrivee.SetParent(racine, false);
            arrivee.position = new Vector3(position.x > 0f ? 43f : -43f, 0.05f, position.z - 8.3f);
            so.FindProperty("arrivee").objectReferenceValue = arrivee;
            if (!string.IsNullOrEmpty(voiture))
                so.FindProperty("voiture").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Ranch/Prefabs/Vehicules/{voiture}.prefab");
            // l'arme de l'employé armé : le pistolet du pack d'armes (s'il est là)
            so.FindProperty("armeEmploye").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Low Poly Weapons VOL.1/Prefabs/M1911.prefab");
            so.ApplyModifiedPropertiesWithoutUndo();
            return commerce;
        }

        // Un personnage de la scène d'essai (vrai : fiche au hasard, corps, dialogue de base) : Prefabs/NPC/PnjEssai_<cle> ; jamais écrasé.
        static GameObject PnjEssai(string cle, string nom, (string texte, string[] choix)[] phrases)
        {
            string chemin = $"Assets/Ranch/Prefabs/NPC/PnjEssai_{cle}.prefab";
            var deja = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (deja) return deja;
            var fiche = FicheDeMarchand($"Assets/Ranch/CreatorPersonnages/Essai_{cle}.asset", nom,
                $"Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/Essai_{cle}.asset", $"Essai_{cle}", phrases);
            return PrefabDeMarchand(chemin, $"PnjEssai_{cle}", fiche, nom, contenu => null);
        }

        // LES CANDIDATS (2026-11-29, choix A : on recrute au PC de la boutique) : un vrai personnage chacun (fiche au hasard, corps, dialogue
        // de base), Prefabs/NPC/PnjCandidatCommerce_<nom> ; mis dans ReglagesRanch.candidatsCommerce (seulement là où le prefab manque).
        static void PreparerCandidats(ReglagesRanch reglages)
        {
            if (!reglages || reglages.candidatsCommerce == null) return;
            var so = new SerializedObject(reglages);
            var liste = so.FindProperty("candidatsCommerce");
            bool change = false;
            for (int i = 0; i < reglages.candidatsCommerce.Length && i < liste.arraySize; i++)
            {
                var c = reglages.candidatsCommerce[i];
                if (c == null || c.prefab) continue;
                string cle = System.Text.RegularExpressions.Regex.Replace(c.nom, "[^A-Za-z0-9]", "");
                string cheminPrefab = $"Assets/Ranch/Prefabs/NPC/PnjCandidatCommerce_{cle}.prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(cheminPrefab);
                if (!prefab)
                {
                    var fiche = FicheDeMarchand($"Assets/Ranch/CreatorPersonnages/CandidatCommerce_{cle}.asset", c.nom,
                        $"Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/CandidatCommerce_{cle}.asset", $"CandidatCommerce_{cle}", new[]
                        {
                            ("Bonjour. Je tiens la boutique, patron.", new[] { "Bon travail.", "À plus tard." }),
                            ("Re-bonjour @NomJoueur. Tout va bien ici.", new[] { "Parfait.", "À plus tard." }),
                        });
                    prefab = PrefabDeMarchand(cheminPrefab, $"PnjCandidatCommerce_{cle}", fiche, $"Candidat {c.nom}", contenu => null);
                }
                if (!prefab) continue;
                liste.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue = prefab;
                change = true;
            }
            // (2026-12-01, les profils au recrutement) un caractère différent pour chacun : le 1er peureux, le 2e prudent (et déjà loyal),
            // le 3e courageux ; SEULEMENT là où rien n'a été réglé (le caractère par défaut 50 / 50 de sa fiche ; la loyauté de départ de mes
            // chiffres d'avant, 45) : un réglage de Benjamin n'est jamais écrasé
            var caracteres = new (int peur, int temperament)[] { (80, 30), (50, 45), (25, 75) };
            for (int i = 0; i < reglages.candidatsCommerce.Length && i < liste.arraySize && i < caracteres.Length; i++)
            {
                var c = reglages.candidatsCommerce[i];
                var apparence = c != null && c.prefab ? c.prefab.GetComponentInChildren<ApparencePnj>(true) : null;
                var fiche = apparence ? apparence.Profil : null;
                if (fiche && fiche.caractere != null && fiche.caractere.peur == 50 && fiche.caractere.temperament == 50)
                {
                    fiche.caractere.peur = caracteres[i].peur;
                    fiche.caractere.temperament = caracteres[i].temperament;
                    EditorUtility.SetDirty(fiche);
                    AssetDatabase.SaveAssetIfDirty(fiche);
                    Debug.Log($"Ranch : candidat {c.nom} : caractère posé (peur {caracteres[i].peur}, tempérament {caracteres[i].temperament}) — il était encore par défaut.");
                }
                if (i == 1 && Mathf.Approximately(c.loyaute, 45f))
                {
                    liste.GetArrayElementAtIndex(i).FindPropertyRelative("loyaute").floatValue = 65f;
                    change = true;
                    Debug.Log($"Ranch : candidat {c.nom} : loyauté de départ 45 → 65 (un candidat déjà loyal, pour voir l'étiquette « Loyal »).");
                }
            }
            if (!change) return;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(reglages);
            AssetDatabase.SaveAssetIfDirty(reglages);
        }

        // LES CLIENTS DES COMMERCES (2026-12-02, choisi : « les clients font la recette ») : un vrai personnage chacun (fiche au hasard,
        // corps, dialogue de base), Prefabs/NPC/PnjClientCommerce_<nom> (jamais écrasé) ; mis dans ReglagesRanch.clientsCommerce s'il n'y
        // est pas encore (la liste de Benjamin n'est jamais vidée ni réordonnée).
        static readonly string[] NomsClients = { "Ruth Miller", "Earl Dawson", "Nina Brooks", "Walt Jensen", "Cora Hayes", "Gus Turner" };

        [OutilRanch("Ranch/Commerces/Créer les clients des commerces")]
        static void CreerClientsCommerces()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Clients des commerces : sortir du mode Play d'abord."); return; }
            PreparerClients(ChargerOuCreerReglages());
        }

        static void PreparerClients(ReglagesRanch reglages)
        {
            if (!reglages) return;
            var so = new SerializedObject(reglages);
            var liste = so.FindProperty("clientsCommerce");
            if (liste == null) return;
            int ajoutes = 0;
            foreach (var nom in NomsClients)
            {
                string cle = System.Text.RegularExpressions.Regex.Replace(nom, "[^A-Za-z0-9]", "");
                string cheminPrefab = $"Assets/Ranch/Prefabs/NPC/PnjClientCommerce_{cle}.prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(cheminPrefab);
                if (!prefab)
                {
                    var fiche = FicheDeMarchand($"Assets/Ranch/CreatorPersonnages/ClientCommerce_{cle}.asset", nom,
                        $"Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/ClientCommerce_{cle}.asset", $"ClientCommerce_{cle}", new[]
                        {
                            ("Bonjour. Je fais juste mes courses.", new[] { "Bonne journée.", "…" }),
                            ("Encore vous ? Belle journée, hein ?", new[] { "Oui.", "…" }),
                        });
                    prefab = PrefabDeMarchand(cheminPrefab, $"PnjClientCommerce_{cle}", fiche, nom, contenu => null);
                }
                if (!prefab) { Debug.LogWarning($"Ranch : client {nom} : personnage pas créé."); continue; }
                bool deja = false;
                for (int i = 0; i < liste.arraySize; i++) if (liste.GetArrayElementAtIndex(i).objectReferenceValue == prefab) deja = true;
                if (deja) continue;
                liste.arraySize++;
                liste.GetArrayElementAtIndex(liste.arraySize - 1).objectReferenceValue = prefab;
                ajoutes++;
            }
            if (ajoutes == 0) { Debug.Log($"Ranch : clients des commerces : déjà prêts ({liste.arraySize} personnages)."); return; }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(reglages);
            AssetDatabase.SaveAssetIfDirty(reglages);
            Debug.Log($"Ranch : clients des commerces : {ajoutes} personnage(s) ajouté(s) à ReglagesRanch > Commerces possédés > Clients Commerce ({liste.arraySize} en tout).");
        }

        // LE GARAGISTE (2026-11-29, validé : un commerce racheté garde son commerçant, qui travaille pour le joueur) : derrière son comptoir ;
        // son dialogue : avant l'achat, il parle du garage à vendre ; à toi (commerce_au_joueur) : « Bonjour patron », la recette et son salaire.
        const string PrefabCommercantGarage = "Assets/Ranch/Prefabs/NPC/PnjCommercantGarage.prefab";
        const string FicheCommercantGarage = "Assets/Ranch/CreatorPersonnages/CommercantGarage.asset";
        const string GrapheCommercantGarage = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/CommercantGarage.asset";

        static GameObject PrefabDuGaragiste()
        {
            var deja = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabCommercantGarage);
            if (!deja)
            {
                var fiche = FicheDeMarchand(FicheCommercantGarage, "Garagiste", GrapheCommercantGarage, "CommercantGarage", new[]
                {
                    ("Bienvenue au garage. Le propriétaire le vend, vous savez ? Si vous l'achetez, moi je reste.", new[] { "Bon à savoir.", "Au revoir." }),
                    ("Re-bonjour @NomJoueur. Une panne ?", new[] { "Non, je passais.", "Au revoir." }),
                });
                deja = PrefabDeMarchand(PrefabCommercantGarage, "PnjCommercantGarage", fiche, "Garagiste", contenu => null);
            }
            AjouterBrancheAuDebut(GrapheCommercantGarage, "commerce_au_joueur",
                "Bonjour patron. Le garage tourne : @RecetteCommerce $ par semaine, moins mon salaire de @SalaireCommercant $.",
                ("Continue comme ça.", null, "Comptez sur moi."));
            return deja;
        }

        // localVide : le second agent (un autre visage, ses phrases à lui : un local vide ne rapporte rien tant qu'on n'a pas choisi).
        static GameObject PrefabDeLAgentCommerce(bool localVide = false)
        {
            string cheminPrefab = localVide ? PrefabAgentCommerce.Replace(".prefab", "Local.prefab") : PrefabAgentCommerce;
            string cheminFiche = localVide ? FicheAgentCommerce.Replace(".asset", "Local.asset") : FicheAgentCommerce;
            string cheminGraphe = localVide ? GrapheAgentCommerce.Replace(".asset", "Local.asset") : GrapheAgentCommerce;
            var deja = AssetDatabase.LoadAssetAtPath<GameObject>(cheminPrefab);
            if (deja) { if (localVide) VoirCommercesPossiblesDansLeDialogue(cheminGraphe); return deja; }
            var fiche = localVide
                ? FicheDeMarchand(cheminFiche, "Agent des Fox (locaux)", cheminGraphe, "AgentFoxCommerceLocal", new[]
                {
                    ("Bonjour. Ce local est vide : à vous d'en faire ce que vous voulez. @PrixCommerce $. Il vous intéresse ?",
                        new[] { "Je le prends.", "Je vais réfléchir." }),
                    ("Re-bonjour @NomJoueur. Le local vous attend toujours : @PrixCommerce $.", new[] { "Je le prends.", "Pas encore." }),
                })
                : FicheDeMarchand(cheminFiche, "Agent des Fox", cheminGraphe, "AgentFoxCommerce", new[]
                {
                    ("Bonjour. Le @NomCommerce est à vendre : @PrixCommerce $, et il rapporte environ @RecetteCommerce $ par semaine. Il vous intéresse ?",
                        new[] { "Je le prends.", "Je vais réfléchir." }),
                    ("Re-bonjour @NomJoueur. Toujours intéressé par le @NomCommerce ? @PrixCommerce $ pour vous.", new[] { "Je le prends.", "Pas encore." }),
                });
            // le choix « Je le prends » : la signature (acheter_commerce) au lieu de la boutique
            var graphe = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(cheminGraphe);
            if (graphe)
            {
                bool change = false;
                foreach (var carte in graphe.cartes)
                    foreach (var ligne in carte.lignes)
                        if (ligne.fonction == "boutique") { ligne.fonction = "acheter_commerce"; change = true; }
                if (change)
                {
                    EditorUtility.SetDirty(graphe);
                    AssetDatabase.SaveAssetIfDirty(graphe);
                    ExportYarn.Ecrire(graphe);   // (la forme du modèle est gardée : les cartes ne bougent pas)
                }
            }
            if (localVide) VoirCommercesPossiblesDansLeDialogue(cheminGraphe);
            return PrefabDeMarchand(cheminPrefab, localVide ? "PnjAgentFoxCommerceLocal" : "PnjAgentFoxCommerce", fiche,
                localVide ? "Agent des Fox (locaux vides)" : "Agent des Fox (commerces)", contenu => null);
        }

        // LE DIALOGUE DE L'AGENT D'UN LOCAL VIDE (2026-12-01, Benjamin : « tu peux changer le dialogue et proposer une option pour voir les
        // marchés » ; un seul prix, le choix à l'achat) : le choix « Je le prends. » (acheter_commerce) devient « Voir les commerces
        // possibles. » (voir_commerces_possibles : le choix « Que devient ce local ? », chacun à son prix) ; « … @PrixCommerce $ » devient
        // « … à partir de @PrixCommerce $ ». Seulement mes textes d'origine (s'il les a retouchés dans sa fenêtre des dialogues, rien) ;
        // une fois (plus d'acheter_commerce : rien) ; copie du dialogue avant ; les cartes ne bougent pas.
        // (même jour, Benjamin : « arrête de dire le prix du local dans le dialogue, vu que différents prix sont annoncés ») : ses phrases ne
        // disent plus AUCUN prix (ni « @PrixCommerce $ », ni « à partir de ») ; les prix sont dans le choix.
        static readonly (string avant, string apres)[] PhrasesSansPrix =
        {
            ("à vous d'en faire ce que vous voulez. @PrixCommerce $. Il vous intéresse ?", "à vous d'en faire ce que vous voulez. Il vous intéresse ?"),
            ("à vous d'en faire ce que vous voulez, à partir de @PrixCommerce $. Il vous intéresse ?", "à vous d'en faire ce que vous voulez. Il vous intéresse ?"),
            ("Le local vous attend toujours : @PrixCommerce $.", "Le local vous attend toujours."),
            ("Le local vous attend toujours, à partir de @PrixCommerce $.", "Le local vous attend toujours."),
        };

        static void VoirCommercesPossiblesDansLeDialogue(string cheminGraphe)
        {
            // (audit 2026-12-02, règle « dialogues jamais retouchés » du 2026-11-23) UNE SEULE FOIS par dialogue, retenu dans EditorPrefs : ce
            // qu'il écrit ensuite dans sa fenêtre des dialogues (même « Je le prends. » ou un prix) n'est plus jamais réécrit par l'outil
            string fait = $"Ranch.SceneEssaiAchatCommerce.VoirCommerces.{Path.GetFileName(cheminGraphe)}";
            if (EditorPrefs.GetBool(fait)) return;
            var g = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(cheminGraphe);
            if (!g) return;
            EditorPrefs.SetBool(fait, true);
            bool aFaire = g.cartes.Exists(c => c.type == GrapheDialogue.TypeCarte.Faire && c.lignes.Exists(l => l.fonction == "acheter_commerce"))
                          || g.cartes.Exists(c => c.type == GrapheDialogue.TypeCarte.Replique && !string.IsNullOrEmpty(c.texte) && System.Linq.Enumerable.Any(PhrasesSansPrix, p => c.texte.Contains(p.avant)));
            if (!aFaire) return;
            const string Copie = "Sauvegardes/Dialogues-avant-voir-commerces/";
            Directory.CreateDirectory(Copie);
            if (!File.Exists(Copie + Path.GetFileName(cheminGraphe))) File.Copy(cheminGraphe, Copie + Path.GetFileName(cheminGraphe));
            int actions = 0, choix = 0, phrases = 0;
            var faires = new System.Collections.Generic.HashSet<string>();
            foreach (var carte in g.cartes)
            {
                if (carte.type == GrapheDialogue.TypeCarte.Faire)
                    foreach (var ligne in carte.lignes)
                        if (ligne.fonction == "acheter_commerce") { ligne.fonction = "voir_commerces_possibles"; faires.Add(carte.id); actions++; }
                if (carte.type == GrapheDialogue.TypeCarte.Replique && !string.IsNullOrEmpty(carte.texte))
                {
                    string avant = carte.texte;
                    foreach (var (vieux, neuf) in PhrasesSansPrix) carte.texte = carte.texte.Replace(vieux, neuf);
                    if (carte.texte != avant) phrases++;
                }
            }
            foreach (var carte in g.cartes)
                if (carte.choix != null)
                    foreach (var c in carte.choix)
                        if (faires.Contains(c.suivante) && c.texte == "Je le prends.") { c.texte = "Voir les commerces possibles."; choix++; }
            EditorUtility.SetDirty(g);
            AssetDatabase.SaveAssetIfDirty(g);
            ExportYarn.Ecrire(g);
            Debug.Log($"Dialogue {Path.GetFileNameWithoutExtension(cheminGraphe)} : {actions} action(s) « Je le prends » → « voir les commerces possibles », {choix} choix renommé(s), " +
                      $"{phrases} phrase(s) sans prix (copie d'avant : {Copie}).");
        }
    }
}
