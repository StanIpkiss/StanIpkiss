using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA SCÈNE D'ESSAI DE LA NÉGOCIATION (2026-12-16, Docs/NegociationBoucherie.md). Assets/Ranch/Scenes/Essais/NegociationBoucherie.unity
    // (générée : rien de Benjamin dedans), sur un sol de 300 × 110 m (la progression : 160 × 110). Refaite le même jour avec LE VRAI JEU
    // (Benjamin : « base-toi sur le gameplay actuel : comment prendre les bêtes, comment les transporter ; tu as créé ton propre truc ») :
    //  - au sud, TON PÂTURAGE et le fumier (SceneEssaiFumier.cs) ; ou, dans ProgressionBetes.unity, LES QUATRE ÉTAPES en tableau (SceneProgressionBetes.cs) : le 4e est TON PÂTURAGE ;
    //  - au nord, la rue, la BOUCHERIE (Sam Miller au comptoir) et son ENCLOS DE VENTE à droite (la progression seulement : ici, on livre à l'abattoir) ; John devant la boutique ;
    //  - plus à l'est : le GRAND ABATTOIR où l'on livre les bêtes de Sam (2026-12-21, SceneEssaiAbattoir.cs), le SUPERMARCHÉ (10 bêtes au moins, SceneEssaiCommerces.cs), et deux pâturages déjà pleins de bêtes ;
    //  - au nord-ouest, TA MAISON (MaisonDepart) et son lit : l'horloge tourne, on livre « avant demain 18:00 », donc on peut dormir.
    // Les chiffres de Sam sont sur son PREFAB (NegociationCommercant) : refaire la scène ne les touche pas.
    public static partial class ConstructeurScene
    {
        const string CheminEssaiNegociation = "Assets/Ranch/Scenes/Essais/NegociationBoucherie.unity";
        // (la progression avec les bêtes a sa scène à elle depuis le 2026-12-16 : la même, avec les quatre étapes au lieu d'un seul pâturage)
        const string CheminEssaiProgressionBetes = "Assets/Ranch/Scenes/Essais/ProgressionBetes.unity";
        const string CheminDialogueNegociation = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/NegocierSamMiller.asset";
        const string CleBoucherNego = "SamMillerNego";
        static readonly Vector2 DemiSolNego = new Vector2(80f, 55f);   // le sol : 160 × 110 m, des murs invisibles 2 m avant le bord
        // (la négociation seule, depuis les deux autres commerces : 300 × 110 m, plus long vers l'est)
        static readonly Vector2 DemiSolCommerces = new Vector2(150f, 55f);
        const float CentreSolCommerces = 70f;
        const int VersionNegociation = 46;   // à monter quand la scène générée change

        // LA LIVRAISON DES HILL, en vrai (2026-12-18) : leur pick-up arrive par la rue (de l'ouest, voie sud), s'arrête la remorque devant
        // l'enclos de Sam, et repart vers l'est (LivraisonHill).
        static void ConstruireLivraisonHill(VitrineBoucherie vitrine, Transform enclos)
        {
            var modele = TrouverPrefab("VolDesHill");
            if (!vitrine || !enclos || !modele) { Debug.LogWarning("Négociation : la livraison des Hill n'est pas posée (vitrine, enclos ou prefab VolDesHill manquant : lancer une fois « Vol des Hill » sur la carte)."); return; }
            var racine = new GameObject("Livraison des Hill").transform;
            var livraison = racine.gameObject.AddComponent<LivraisonHill>();
            Transform Point(string nom, Vector3 p, Vector3 face) { var t = new GameObject(nom).transform; t.SetParent(racine, false); t.SetPositionAndRotation(p, Quaternion.LookRotation(face)); return t; }
            Lier(livraison, "vitrine", vitrine);
            Lier(livraison, "enclos", enclos.GetComponentInChildren<EnclosVente>());
            Lier(livraison, "modeleHill", modele);
            Lier(livraison, "modeleBete", TrouverPrefab("Vache").GetComponent<Bovin>());
            var grandVan = TrouverPrefab("GrandVan");
            if (grandVan) Lier(livraison, "modeleRemorque", grandVan);
            var rue = GameObject.Find("Chaussée");
            if (rue) Lier(livraison, "chaussee", rue.GetComponent<Renderer>());
            Lier(livraison, "naissance", Point("Ils arrivent d'ici", new Vector3(-64f, 0.15f, 10f), Vector3.right));
            // la rue, puis l'allée du quai (côté est de l'enclos, z de l'enclos) prise par son bout, le nez vers l'est : il reculera jusqu'au quai
            float zAllee = enclos.position.z, xQuai = enclos.position.x + enclos.GetComponent<EnclosVente>().DemiLargeur;
            var arrivee = new[] { Point("Arrivée 1", new Vector3(-40f, 0f, 10f), Vector3.right), Point("Arrivée 2", new Vector3(0f, 0f, 10f), Vector3.right),
                Point("Arrivée 3", new Vector3(xQuai + 10f, 0f, 10f), Vector3.right), Point("Vers l'allée 1", new Vector3(xQuai + 16f, 0f, 14f), Vector3.forward),
                Point("Vers l'allée 2", new Vector3(xQuai + 18.5f, 0f, 19.5f), Vector3.forward), Point("Vers l'allée 3", new Vector3(xQuai + 22f, 0f, zAllee - 0.6f), Vector3.right),
                Point("Dans l'allée", new Vector3(xQuai + 30f, 0f, zAllee), Vector3.right), Point("Bout de l'allée (il recule d'ici)", new Vector3(xQuai + 39f, 0f, zAllee), Vector3.right) };
            var depart = new[] { Point("Départ 1", new Vector3(xQuai + 26f, 0f, zAllee), Vector3.right), Point("Départ 2", new Vector3(xQuai + 34f, 0f, zAllee - 1f), Vector3.right),
                Point("Départ 3", new Vector3(xQuai + 38f, 0f, 17f), Vector3.back), Point("Départ 4", new Vector3(xQuai + 42f, 0f, 11f), Vector3.right),
                Point("Départ 5 (bout de la rue)", new Vector3(205f, 0f, 10f), Vector3.right) };
            Regler(livraison, "arrivee", p => { p.arraySize = arrivee.Length; for (int i = 0; i < arrivee.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = arrivee[i]; });
            Regler(livraison, "depart", p => { p.arraySize = depart.Length; for (int i = 0; i < depart.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = depart[i]; });
        }

        [OutilRanch("Ranch/Essais/TOUT LANCER : négocier avec la boucherie")]
        static void ToutLancerNegociation()
        {
            if (ApresLePlay(ToutLancerNegociation)) return;
            LancerSceneNegociation(false);
        }

        static void LancerSceneNegociation(bool progression, System.Action fenetre = null)
        {
            string chemin = progression ? CheminEssaiProgressionBetes : CheminEssaiNegociation;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            VanAJour();
            if (File.Exists(chemin)) EditorSceneManager.OpenScene(chemin);
            // (une scène d'une version d'avant se reconstruit)
            var dedans = Object.FindAnyObjectByType<EssaiNegociation>();
            if ((!File.Exists(chemin) || !dedans || dedans.version != VersionNegociation) && !ConstruireEssaiNegociation(progression)) return;
            (fenetre ?? FenetreNegociation.Ouvrir)();
            if (fenetre == null) Debug.Log("Ranch : négocier avec la boucherie : Play. Parle à Sam dans sa boutique, négocie, puis amène tes bêtes (pâturage au sud, pick-up et van devant) à l'abattoir, plus à l'est, et retourne le voir. " +
                      "État : fenêtre « Négocier : en direct » ; journal Logs/Tests/negociation_boucherie.txt.");
            EditorApplication.EnterPlaymode();
        }

        // Play appuyé directement dans une scène d'une version d'avant (2026-12-16, Benjamin : « l'herbe que je t'ai dit est où ? » : elle n'était
        // pas dans l'ancienne scène) : le Play s'arrête, la scène se reconstruit, puis il repart.
        [InitializeOnLoadMethod]
        static void RefaireAvantLePlay() => EditorApplication.playModeStateChanged += etat =>
        {
            // (EnteredPlayMode : Play appuyé pendant que les scripts compilaient, l'ancien code a laissé partir l'ancienne scène)
            if (etat != PlayModeStateChange.ExitingEditMode && etat != PlayModeStateChange.EnteredPlayMode) return;
            var dedans = Object.FindAnyObjectByType<EssaiNegociation>();
            if (!dedans || dedans.version == VersionNegociation) return;
            string chemin = dedans.gameObject.scene.path;
            if (chemin != CheminEssaiNegociation && chemin != CheminEssaiProgressionBetes) return;
            Debug.Log("Ranch : cette scène d'essai date d'avant les derniers changements : elle se reconstruit, puis le Play repart.");
            void Relancer() => LancerSceneNegociation(chemin == CheminEssaiProgressionBetes);
            if (etat == PlayModeStateChange.EnteredPlayMode) { ApresLePlay(Relancer); return; }
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += Relancer;
        };

        // METTRE LES BÊTES DANS LA REMORQUE (2026-12-19, Benjamin : « un debug où je peux être à pied ou à cheval dans le pâturage, avec le pick-up et la
        // remorque à 4 places garés juste devant le portail ») : la même scène, reprise à zéro à chaque appui (remorque vide, bêtes au pâturage).
        const string CleRemorque = "Ranch.EssaiRemorque";

        public static void LancerEssaiRemorque(bool aCheval) => LancerEssaiRemorque(aCheval ? "cheval" : "pied");

        // « pied », « cheval » (les mettre dans la remorque) ; à l'abattoir (2026-12-21) : « decharger » (4 bêtes pour Sam), « premiere » (la bête de
        // son problème), « camion » (une tournée, sans les bêtes), « hill » (les Hill livrent)
        public static void LancerEssaiRemorque(string comment)
        {
            if (ApresLePlay(() => LancerEssaiRemorque(comment))) return;
            SessionState.SetString(CleRemorque, comment);
            LancerSceneNegociation(false, comment == "pied" || comment == "cheval" ? FenetreNegociation.OuvrirRemorque : FenetreNegociation.OuvrirAbattoir);
            if (!EditorApplication.isPlayingOrWillChangePlaymode) SessionState.EraseString(CleRemorque);   // (annulé)
        }

        [InitializeOnLoadMethod]
        static void SuivreEssaiRemorque() => EditorApplication.playModeStateChanged += etat =>
        {
            if (etat != PlayModeStateChange.EnteredPlayMode) return;
            string comment = SessionState.GetString(CleRemorque, "");
            SessionState.EraseString(CleRemorque);
            if (comment.Length == 0) return;
            void Attendre()
            {
                if (Application.isPlaying && (!EssaiNegociation.Instance || Time.timeSinceLevelLoad < 1f)) return;
                EditorApplication.update -= Attendre;
                if (!Application.isPlaying) return;
                if (comment == "cheval") EssaiNegociation.Instance.EssaiCheval();
                else if (comment == "decharger") EssaiNegociation.Instance.EssaiDechargement();
                else if (comment.StartsWith("lot:")) EssaiNegociation.Instance.EssaiLot(comment.Substring(4));
                else if (comment == "premiere") EssaiNegociation.Instance.EssaiDechargement(true);
                else if (comment == "camion") EssaiNegociation.Instance.EssaiCamion();
                else if (comment == "commande") EssaiNegociation.Instance.EssaiCommande(-1);
                else if (comment == "supermarche") EssaiNegociation.Instance.EssaiCommande(-1, 1);
                else if (comment == "premierefois") EssaiNegociation.Instance.AllerVoir(EssaiNegociation.Instance.Commercants[1]);
                else if (comment == "camionsuper") EssaiNegociation.Instance.EssaiCamion(false, 1);
                else if (comment == "gene") EssaiNegociation.Instance.EssaiCamionGene();
                else if (comment == "direct") EssaiNegociation.Instance.EssaiCamion(true);
                else if (comment == "ensemble")
                {
                    EssaiNegociation.Instance.EssaiDechargement();
                    FenetreNegociation.HillMaintenant(EssaiNegociation.Instance.Commercant.Vitrine);
                }
                else if (comment == "hill" || comment == "bloquer") FenetreNegociation.VoirLivraisonHill(EssaiNegociation.Instance.Commercant.Vitrine, comment == "bloquer");
                else EssaiNegociation.Instance.EssaiBoucle();
            }
            EditorApplication.update += Attendre;
        };

        // LE CONTRAT (2026-12-17, Benjamin : « je peux pas tester le contrat ») : un seul bouton, la même scène, Sam fidèle, l'écran du contrat ouvert.
        const string CleContrat = "Ranch.EssaiContrat";

        [OutilRanch("Ranch/Essais/TOUT LANCER : le contrat d'un client fidèle")]
        static void ToutLancerContrat()
        {
            if (Application.isPlaying && EssaiNegociation.Instance)
            {
                FenetreNegociation.Ouvrir();
                EssaiNegociation.Instance.EssaiContrat();
                return;
            }
            if (ApresLePlay(ToutLancerContrat)) return;
            SessionState.SetBool(CleContrat, true);
            ToutLancerNegociation();
            if (!EditorApplication.isPlayingOrWillChangePlaymode) SessionState.EraseBool(CleContrat);   // (annulé)
        }

        [InitializeOnLoadMethod]
        static void SuivreEssaiContrat() => EditorApplication.playModeStateChanged += etat =>
        {
            if (etat != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(CleContrat, false)) return;
            SessionState.EraseBool(CleContrat);
            void Attendre()
            {
                if (Application.isPlaying && (!EssaiNegociation.Instance || Time.timeSinceLevelLoad < 2f)) return;
                EditorApplication.update -= Attendre;
                if (Application.isPlaying) EssaiNegociation.Instance.EssaiContrat();
            }
            EditorApplication.update += Attendre;
        };

        // SEULEMENT LE PAIEMENT (2026-12-16, Benjamin : « un bouton pour tester, pour qu'il me donne l'argent ») : la même scène, John face à Sam,
        // qui le paye tout de suite ; déjà en Play dans cette scène : il repaye.
        const string ClePaiement = "Ranch.EssaiPaiement";

        [OutilRanch("Ranch/Essais/TOUT LANCER : Sam me paye (liasses)")]
        static void ToutLancerPaiement()
        {
            if (Application.isPlaying && EssaiNegociation.Instance)
            {
                FenetreNegociation.Ouvrir();
                EssaiNegociation.Instance.EssaiPaiement(false, 3150);
                return;
            }
            if (ApresLePlay(ToutLancerPaiement)) return;
            SessionState.SetBool(ClePaiement, true);
            ToutLancerNegociation();
            if (!EditorApplication.isPlayingOrWillChangePlaymode) SessionState.EraseBool(ClePaiement);   // (annulé)
        }

        [InitializeOnLoadMethod]
        static void SuivreEssaiPaiement() => EditorApplication.playModeStateChanged += etat =>
        {
            if (etat != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(ClePaiement, false)) return;
            SessionState.EraseBool(ClePaiement);
            void Attendre()
            {
                if (Application.isPlaying && (!EssaiNegociation.Instance || Time.timeSinceLevelLoad < 1.5f)) return;
                EditorApplication.update -= Attendre;
                if (Application.isPlaying) EssaiNegociation.Instance.EssaiPaiement(false, 3150);
            }
            EditorApplication.update += Attendre;
        };

        [OutilRanch("Ranch/Essais/Refaire la scène de la négociation avec la boucherie")]
        static void RefaireEssaiNegociation()
        {
            if (ApresLePlay(RefaireEssaiNegociation)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            VanAJour();
            ConstruireEssaiNegociation();
        }

        static bool ConstruireEssaiNegociation(bool progression = false)
        {
            if (!BoucherDeLaNegociation()) { Debug.LogError("Négociation : le boucher n'a pas pu être créé."); return false; }
            ClientsDeLaBoutique();
            if (!progression && (System.Array.Exists(EmployesDeLAbattoir(), e => !e) || !AcheteurSupermarche())) { Debug.LogError("Négociation : les employés de l'abattoir ou le gérant du supermarché n'ont pas pu être créés."); return false; }
            foreach (var nom in new[] { "Vache", "Taureau", NomPrefabTerrain(1), NomPrefabTerrain(2), NomPrefabTerrain(3), NomPrefabTerrain(4), "PickUp4x4", "Remorque" })
                if (!TrouverPrefab(nom)) { Debug.LogError($"Négociation : il manque le prefab {nom}."); return false; }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // chargés APRÈS NewScene (elle décharge les assets)
            var prefabBoucher = BoucherDeLaNegociation();
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            ConstruireEnvironnement(m, m.prairie, false);
            var demiSol = progression ? DemiSolNego : DemiSolCommerces;
            float centreSol = progression ? 0f : CentreSolCommerces;
            Bloc(PrimitiveType.Plane, "Sol", null, new Vector3(centreSol, 0f, 0f), new Vector3(demiSol.x / 5f, 1f, demiSol.y / 5f), m.prairie);
            var limites = new GameObject("Limites").transform;
            foreach (float cote in new[] { -1f, 1f })
            {
                MurInvisible(limites, new Vector3(centreSol, 2f, cote * (demiSol.y - 2f)), new Vector3(demiSol.x * 2f, 4f, 1f));
                MurInvisible(limites, new Vector3(centreSol + cote * (demiSol.x - 2f), 2f, 0f), new Vector3(1f, 4f, demiSol.y * 2f));
            }

            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);
            ConstruireJoueur(m, reglages, new Vector3(0f, 0.2f, 17.5f), out _, out var mains, out var interaction);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);
            ConstruireAffichageHeure(temps);
            BrancherClicsInterface();

            Bloc(PrimitiveType.Cube, "Chaussée", null, new Vector3(centreSol, 0.01f, 12f), new Vector3(demiSol.x * 2f - 10f, 0.02f, 8f), MateriauExistant("RouteEssai", new Color(0.24f, 0.24f, 0.25f)), false);
            Bloc(PrimitiveType.Cube, "Trottoir", null, new Vector3(-2f, 0.06f, 18.5f), new Vector3(14f, 0.12f, 5f), MateriauExistant("TrottoirEssai", new Color(0.62f, 0.6f, 0.56f)));

            // ───── la boucherie, son boucher, son enclos de vente (l'entrée face à la rue) ─────
            var boutique = ConstruireLocalBoucherie(m, new Vector3(0f, 0f, 21f), out _, out var poste);
            var boucher = (GameObject)PrefabUtility.InstantiatePrefab(prefabBoucher, scene);
            boucher.name = "Boucher (Sam Miller)";
            boucher.transform.SetPositionAndRotation(poste.position, poste.rotation);
            PoserPancarteHoraires(m, boutique, boucher);
            // (2026-12-22) à l'essai : il demande une mise sur son comptoir (ProblemeMise) au lieu de la bête de 500 kg ; son prefab garde l'ancien problème
            if (!progression)
            {
                foreach (var ancien in boucher.GetComponents<ProblemeCommercant>()) Object.DestroyImmediate(ancien);
                Lier(boucher.AddComponent<ProblemeMise>(), "place", Vide("Place de la mise", boutique, new Vector3(-1.95f, 1.1f, 5.45f)));
            }
            boucher.AddComponent<CommandesCommercant>();   // (ce que Sam aime commander : ses valeurs sont celles du composant)
            ConstruireVitrine(m, boutique, boucher.GetComponent<NegociationCommercant>());
            // la progression : son enclos (plus grand que le prefab EnclosVente, 5 bêtes : Sam en demande jusqu'à 7, et 3 de plus si on négocie) ;
            // la négociation : ses bêtes vont au grand abattoir (2026-12-21, plus bas)
            var vitrine = boutique.GetComponentInChildren<VitrineBoucherie>();
            Transform enclos = null;
            if (progression)
            {
                enclos = PoserEnclosVente("Enclos de vente de la boucherie", new Vector3(13.5f, 0f, 25f), new Vector2(14f, 10f), 12);
                ConstruireLivraisonHill(vitrine, enclos);
            }

            // ───── au sud : la propriété ; un seul pâturage et le fumier (SceneEssaiFumier), ou les quatre étapes (SceneProgressionBetes) ─────
            var zone = progression ? ConstruireZoneRanch(m, new Vector3(3f, 0f, -22f), new Vector2(126f, 58f), false, "Zone de ton terrain")
                : ConstruireZoneRanch(m, new Vector3(50f, 0f, -20.75f), new Vector2(160f, 45.5f), false, "Zone de ton terrain");   // (jusqu'à z 2 : le bas-côté de la rue n'est pas à lui)
            Regler(zone, "nom", p => p.stringValue = "Ton terrain");
            var terrain = progression ? ConstruireProgressionBetes(m, reglages, scene, zone) : ConstruirePaturageFumier(m, reglages, scene);
            if (!progression) ConstruireBrasero(m, scene, new Vector3(-3.2f, 0f, -3.6f));

            // ───── ta maison : le lit, pour passer la nuit ─────
            var maison = TrouverPrefab("MaisonDepart");
            if (maison)
            {
                var objet = (GameObject)PrefabUtility.InstantiatePrefab(maison, scene);
                objet.name = "Ta maison";
                objet.transform.SetPositionAndRotation(new Vector3(-28f, 0f, 24f), Quaternion.LookRotation(Vector3.back));
                // son PC : ta propriété vue du ciel, et le travail de l'employé
                var pc = objet.GetComponentInChildren<PosteDeGestion>(true);
                if (pc)
                {
                    Lier(pc, "zone", zone);
                    Regler(pc, "limitesHauteur", p => p.vector2Value = new Vector2(20f, progression ? 140f : 170f));
                    ConstruireInventairePC(new Carte { canvas = canvas.transform.root, poste = pc });
                }
                var lit = objet.GetComponentInChildren<Lit>(true);
                if (lit) BrancherLit(lit, temps, ConstruireMenuBilan(reglages));
                else Debug.LogWarning("Négociation : la maison n'a pas de lit.");
            }
            else Debug.LogWarning("Négociation : il manque le prefab MaisonDepart (pas de lit pour passer la nuit).");

            // ───── l'essai : le troupeau, l'heure, le journal ─────
            var essai = new GameObject("Essai de la négociation").AddComponent<EssaiNegociation>();
            essai.version = VersionNegociation;
            Lier(essai, "commercant", boucher.GetComponent<NegociationCommercant>());
            Lier(essai, "paturage", terrain.GetComponent<Paturage>());
            Lier(essai, "modeleVache", TrouverPrefab("Vache").GetComponent<Bovin>());
            Lier(essai, "modeleTaureau", TrouverPrefab("Taureau").GetComponent<Bovin>());

            // les remorques de 4, 8 et 12 places (2026-12-17), garées à gauche du pick-up, l'attache vers lui ; pas dans la progression (elle a les siennes)
            if (!progression)
            {
                var remorques = new System.Collections.Generic.List<Remorque> { Object.FindAnyObjectByType<Remorque>() };
                foreach (var (prefab, places, z) in new[] { (PrefabGrandVan(m), 4, 5.5f), (PrefabRemorque8(m), 8, 0f) })
                {
                    var garee = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    garee.name = $"Remorque {places} places";
                    float attache = garee.transform.Find("Attache").localPosition.z;
                    garee.transform.SetPositionAndRotation(new Vector3(-34f - attache, 0f, z), Quaternion.Euler(0f, 90f, 0f));
                    remorques.Add(garee.GetComponent<Remorque>());
                }
                // les 12 places : le camion, garé à l'est des granges, près des grands pâturages, le nez vers la route
                var camion = (GameObject)PrefabUtility.InstantiatePrefab(PrefabCamionBetes(m, reglages), scene);
                camion.name = "Camion à bêtes";
                camion.transform.SetPositionAndRotation(PlaceCamion, Quaternion.identity);
                remorques.Add(camion.GetComponentInChildren<Remorque>());
                Regler(essai, "remorques", p =>
                {
                    p.arraySize = remorques.Count;
                    for (int i = 0; i < remorques.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = remorques[i];
                });
                var pickUp = GameObject.Find("Pick-up");
                if (pickUp) Lier(essai, "pickUp", pickUp.GetComponent<Vehicule>());
                var rayon = ConstruireGrosCommerces(m, reglages, scene, essai, boucher.GetComponent<NegociationCommercant>());
                enclos = ConstruireAbattoir(m, reglages, scene, essai, vitrine, rayon);
                ConstruireLivraisonHill(vitrine, enclos);
                ConstruireLivraisonHill(rayon, enclos);
            }

            ConstruireSauvegardeEssai(reglages);

            // le sol partout où l'on marche, pose ou conduit (scene-essai-sol-verifie)
            Physics.SyncTransforms();
            foreach (var p in new[] { new Vector3(0f, 0f, 17.5f), poste.position, enclos.position, terrain.position, new Vector3(54f, 0f, -28f), new Vector3(29f, 0f, 0.5f), new Vector3(-3f, 0f, 0.5f), new Vector3(0f, 0f, 12f), new Vector3(34f, 0f, 25f), new Vector3(62f, 0f, 25f), new Vector3(-61f, 0f, 3f), new Vector3(-61f, 0f, -19f) })
                if (!Physics.Raycast(new Vector3(p.x, 5f, p.z), Vector3.down, 20f))
                    Debug.LogWarning($"Négociation : pas de sol en {p} !");
            var bornes = new Bounds(terrain.position, Vector3.zero);
            foreach (var rendu in terrain.GetComponentsInChildren<Renderer>()) bornes.Encapsulate(rendu.bounds);
            if (bornes.min.z < 2f - demiSol.y || bornes.max.x > centreSol + demiSol.x - 2f || bornes.min.x < centreSol + 2f - demiSol.x) Debug.LogWarning($"Négociation : le pâturage dépasse le sol des essais ({bornes.min} → {bornes.max}).");

            Directory.CreateDirectory(Path.GetDirectoryName(CheminEssaiNegociation));
            string chemin = progression ? CheminEssaiProgressionBetes : CheminEssaiNegociation;
            EditorSceneManager.SaveScene(scene, chemin);
            Selection.activeGameObject = boucher;
            Debug.Log($"Scène de la négociation : {chemin}. Les chiffres (fictifs) : composant « Negociation Commercant » du prefab PnjEssai_{CleBoucherNego}.");
            return true;
        }

        // ───── Le fer à marquer et son brasero (2026-12-18, Benjamin : « qu'on marque les bêtes qu'on achète », « le fer offert au départ ») ─────

        // Le fer : la tête (la marque, vers +Z) à l'origine, la tige vers −Z, la poignée en bois au bout ; le bout est rouge (émissif).
        static GameObject PrefabFerAMarquer(Materiaux m) => PrefabModele("FerAMarquer", () =>
        {
            var racine = new GameObject("FerAMarquer");
            var t = racine.transform;
            var rouge = MateriauBraiseFer("BoutFerAMarquer", new Color(0.45f, 0.08f, 0.02f), new Color(2.2f, 0.55f, 0.08f));
            var fer = MateriauExistant("FerNoir", new Color(0.16f, 0.16f, 0.17f));
            // la tête : un rond barré, comme la marque
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f * Mathf.Deg2Rad;
                Bloc(PrimitiveType.Cube, "Rond", t, new Vector3(Mathf.Cos(a) * 0.05f, Mathf.Sin(a) * 0.05f, 0f), new Vector3(0.034f, 0.012f, 0.016f), rouge, false)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, i * 36f + 90f);
            }
            Bloc(PrimitiveType.Cube, "Barre", t, Vector3.zero, new Vector3(0.13f, 0.012f, 0.016f), rouge, false);
            Bloc(PrimitiveType.Cube, "Col", t, new Vector3(0f, 0f, -0.06f), new Vector3(0.014f, 0.014f, 0.1f), rouge, false);
            Bloc(PrimitiveType.Cylinder, "Tige", t, new Vector3(0f, 0f, -0.48f), new Vector3(0.016f, 0.37f, 0.016f), fer, false)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Bloc(PrimitiveType.Cylinder, "Poignée", t, new Vector3(0f, 0f, -0.92f), new Vector3(0.034f, 0.08f, 0.034f), m.boisSombre, false)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var fumee = new GameObject("Fumee").AddComponent<ParticleSystem>();
            fumee.transform.SetParent(t, false);
            fumee.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            ReglerFumee(fumee, MateriauFumee(), new Color(0.85f, 0.85f, 0.85f, 0.35f), duree: new Vector2(1.2f, 2f), taille: new Vector2(0.06f, 0.12f),
                croissance: 4f, maximum: 120, bruit: 0.08f, frequenceBruit: 0.9f);
            var principal = fumee.main;
            principal.playOnAwake = false;
            principal.startSpeed = 0.05f;
            principal.simulationSpace = ParticleSystemSimulationSpace.World;
            var vitesse = fumee.velocityOverLifetime;
            vitesse.enabled = true;
            vitesse.space = ParticleSystemSimulationSpace.World;
            vitesse.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            vitesse.y = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            vitesse.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            var debit = fumee.emission;
            debit.enabled = true;
            debit.rateOverTime = 45f;
            var prise = racine.AddComponent<BoxCollider>();
            prise.center = new Vector3(0f, 0f, -0.48f);
            prise.size = new Vector3(0.14f, 0.14f, 1.02f);
            var composant = racine.AddComponent<FerAMarquer>();
            Lier(composant, "prise", prise);
            Lier(composant, "fumee", fumee);
            Regler(composant, "positionEnMain", p => p.vector3Value = new Vector3(0.26f, -0.42f, 1.05f));
            Lier(composant, "image", Photographier(racine, "FerAMarquer", copie => copie.transform.rotation = Quaternion.Euler(-60f, 35f, 0f)));
            // une seule main, sur la poignée
            racine.AddComponent<PriseEnMain>().Regler(null, new Vector3(0.02f, -0.03f, -0.94f), new Vector3(-0.02f, 0f, -0.88f), false, Vector3.zero);
            return t;
        }, "Objets");

        static Material MateriauBraiseFer(string nom, Color couleur, Color emission)
        {
            var materiau = MateriauExistant(nom, couleur);
            if (materiau.IsKeywordEnabled("_EMISSION")) return materiau;
            materiau.EnableKeyword("_EMISSION");
            materiau.SetColor("_EmissionColor", emission);
            materiau.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(materiau);
            return materiau;
        }

        // Le brasero : trois pieds, une vasque, les braises qui rougeoient, une petite lumière et un filet de fumée ; le fer planté dedans.
        static void ConstruireBrasero(Materiaux m, UnityEngine.SceneManagement.Scene scene, Vector3 position)
        {
            var racine = new GameObject("Brasero (fer à marquer)").transform;
            racine.position = position;
            var fonte = MateriauExistant("FonteBrasero", new Color(0.12f, 0.11f, 0.1f));
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                Bloc(PrimitiveType.Cube, "Pied", racine, new Vector3(Mathf.Cos(a) * 0.24f, 0.3f, Mathf.Sin(a) * 0.24f), new Vector3(0.04f, 0.62f, 0.04f), fonte, false)
                    .transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * -8f, 0f, Mathf.Cos(a) * 8f);
            }
            Bloc(PrimitiveType.Cylinder, "Vasque", racine, new Vector3(0f, 0.68f, 0f), new Vector3(0.66f, 0.07f, 0.66f), fonte);
            var braises = Bloc(PrimitiveType.Cylinder, "Braises", racine, new Vector3(0f, 0.755f, 0f), new Vector3(0.56f, 0.012f, 0.56f),
                MateriauBraiseFer("BraisesBrasero", new Color(0.4f, 0.1f, 0.03f), new Color(1.6f, 0.4f, 0.06f)), false);
            for (int i = 0; i < 7; i++)
                Bloc(PrimitiveType.Cube, "Charbon", racine, new Vector3(Mathf.Cos(i * 2.4f) * 0.16f, 0.775f, Mathf.Sin(i * 2.4f) * 0.16f), Vector3.one * 0.07f, fonte, false)
                    .transform.localRotation = Quaternion.Euler(i * 31f, i * 53f, i * 17f);
            var lueur = new GameObject("Lueur").AddComponent<Light>();
            lueur.transform.SetParent(racine, false);
            lueur.transform.localPosition = new Vector3(0f, 1f, 0f);
            lueur.type = LightType.Point;
            lueur.color = new Color(1f, 0.5f, 0.2f);
            lueur.range = 3.5f;
            lueur.intensity = 1.6f;
            lueur.shadows = LightShadows.None;
            var fumee = new GameObject("Fumee").AddComponent<ParticleSystem>();
            fumee.transform.SetParent(racine, false);
            fumee.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            ReglerFumee(fumee, MateriauFumee(), new Color(0.8f, 0.8f, 0.82f, 0.12f), duree: new Vector2(2.5f, 3.5f), taille: new Vector2(0.15f, 0.25f),
                croissance: 3f, maximum: 40, bruit: 0.1f, frequenceBruit: 0.6f);
            var vitesseBrasero = fumee.velocityOverLifetime;
            vitesseBrasero.enabled = true;
            vitesseBrasero.space = ParticleSystemSimulationSpace.World;
            vitesseBrasero.y = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
            var debitBrasero = fumee.emission;
            debitBrasero.rateOverTime = 4f;

            // le fer planté : la tête dans les braises, la tige qui remonte vers l'extérieur
            var place = Vide("Place du fer", racine, new Vector3(0.05f, 0.77f, 0f));
            place.localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Cos(35f * Mathf.Deg2Rad), -Mathf.Sin(35f * Mathf.Deg2Rad), 0f), Vector3.up);
            var fer = (GameObject)PrefabUtility.InstantiatePrefab(PrefabFerAMarquer(m), scene);
            fer.name = "Fer à marquer";
            fer.transform.SetPositionAndRotation(place.position, place.rotation);

            var brasero = racine.gameObject.AddComponent<Brasero>();
            Lier(brasero, "fer", fer.GetComponent<FerAMarquer>());
            Lier(brasero, "placeFer", place);
            Lier(brasero, "braises", braises.GetComponent<Renderer>());
            Lier(brasero, "lueur", lueur);
        }

        // ───── Sa vitrine, ses clients (2026-12-18, Benjamin : « un avant et un après », « des clients qui viennent », « nos aliments à nous ») ─────

        static GameObject[] ClientsDeLaBoutique() => new[]
        {
            PnjEssai("ClientBoutique1", "Cliente de la boucherie", new[] { ("Bonjour.", new[] { "Bonjour." }) }),
            PnjEssai("ClientBoutique2", "Client de la boucherie", new[] { ("Bonjour.", new[] { "Bonjour." }) }),
            PnjEssai("ClientBoutique3", "Client de la boucherie", new[] { ("Il a de la belle viande, Sam.", new[] { "C'est la mienne." }) }),
        };

        // Contre le mur de droite de la boutique : un étal (2 rangées de 6 morceaux), une pancarte au-dessus ; une bannière sur la façade.
        // « parRang » places sur deux rangs ; « recule » : le comptoir et le fond sont plus loin de la porte que chez Sam (m) ; « rue » : d'où viennent les clients.
        static VitrineBoucherie ConstruireVitrine(Materiaux m, Transform boutique, NegociationCommercant commercant, int parRang = 6, float recule = 0f, float rue = 12f)
        {
            var racine = Vide("Vitrine", boutique, Vector3.zero);
            float longueur = parRang * 0.8f, milieu = 3f + (parRang - 1) * 0.4f;
            Bloc(PrimitiveType.Cube, "Meuble", racine, new Vector3(4.3f, 0.45f, milieu), new Vector3(0.9f, 0.9f, longueur), m.boisSombre);
            Bloc(PrimitiveType.Cube, "Dessus", racine, new Vector3(4.3f, 0.92f, milieu), new Vector3(0.94f, 0.05f, longueur + 0.04f), MateriauExistant("EtalBlanc", new Color(0.88f, 0.88f, 0.86f)), false);
            Bloc(PrimitiveType.Cube, "Fond", racine, new Vector3(4.82f, 1.6f, milieu), new Vector3(0.06f, 1.3f, longueur), m.boisSombre, false);
            var places = new Transform[parRang * 2];
            for (int i = 0; i < places.Length; i++) places[i] = Vide($"Place {i + 1:00}", racine, new Vector3(i < parRang ? 4.05f : 4.5f, 1.0f, 3f + (i % parRang) * 0.8f));
            Transform Place(string nom, Vector3 p, Vector3 face) { var t = Vide(nom, racine, p); t.localRotation = Quaternion.LookRotation(face); return t; }
            var vitrine = racine.gameObject.AddComponent<VitrineBoucherie>();
            Lier(vitrine, "commercant", commercant);
            Regler(vitrine, "places", p => { p.arraySize = places.Length; for (int i = 0; i < places.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = places[i]; });
            Lier(vitrine, "placeClient", Place("Place du client à la vitrine", new Vector3(3.2f, 0.12f, 4f), Vector3.right));
            Lier(vitrine, "placeRemplir", Place("Place du boucher à la vitrine", new Vector3(3.2f, 0.12f, 6.2f), Vector3.right));
            Lier(vitrine, "placeComptoir", Place("Place du client au comptoir", new Vector3(-2.2f, 0.12f, 4.3f + recule), Vector3.forward));
            Lier(vitrine, "porteDehors", Place("Porte (dehors)", new Vector3(0f, 0.12f, -1.2f), Vector3.back));
            Lier(vitrine, "porteDedans", Place("Porte (dedans)", new Vector3(0f, 0.12f, 1.4f), Vector3.forward));
            var depart = new GameObject("Bout de la rue (clients)").transform;
            // (2026-12-21 : à l'est, devant l'enclos ; à l'ouest, ils naissaient en plein dans le demi-tour du camion de l'abattoir)
            depart.SetPositionAndRotation(new Vector3(boutique.position.x + rue, 0.1f, 17.4f), Quaternion.LookRotation(Vector3.right));
            Lier(vitrine, "departClients", depart);
            // la table d'emballage, contre le mur du fond derrière le comptoir (2026-12-18)
            Bloc(PrimitiveType.Cube, "Table d'emballage", racine, new Vector3(-2.2f, 0.45f, 8.35f + recule), new Vector3(2.2f, 0.9f, 0.8f), MateriauExistant("EtalBlanc", new Color(0.88f, 0.88f, 0.86f)));
            var dessusTable = Vide("Dessus de la table d'emballage", racine, new Vector3(-2.2f, 0.9f, 8.35f + recule));
            Lier(vitrine, "tableEmballage", dessusTable);
            Lier(vitrine, "placeEmballer", Place("Où il emballe", new Vector3(-2.2f, 0.12f, 7.45f + recule), Vector3.forward));
            var clients = ClientsDeLaBoutique();
            Regler(vitrine, "modelesClients", p => { p.arraySize = clients.Length; for (int i = 0; i < clients.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = clients[i]; });
            // sa réserve : une palette au fond à droite, où il range les caisses de l'abattoir (2026-12-21)
            Bloc(PrimitiveType.Cube, "Palette de la réserve", racine, new Vector3(3.1f, 0.16f, 8.4f + recule), new Vector3(1.3f, 0.08f, 0.6f), m.boisSombre, false);
            Lier(vitrine, "reserve", PileDeCaisses("Réserve", racine, new Vector3(3.1f, 0.2f, 8.4f + recule), Quaternion.Euler(0f, 180f, 0f), 2));
            Regler(vitrine.GetComponentInChildren<PileCaisses>(), "parMarque", p => p.boolValue = true);
            Lier(vitrine, "viande", MateriauExistant("ViandeEtal", new Color(0.62f, 0.16f, 0.14f)));
            Lier(vitrine, "etiquetteJoueur", MateriauExistant("EtiquetteJoueur", new Color(0.16f, 0.36f, 0.72f)));
            Lier(vitrine, "etiquetteHill", MateriauExistant("EtiquetteHill", new Color(0.5f, 0.12f, 0.1f)));
            Lier(vitrine, "caisse", MateriauExistant("CaisseViande", new Color(0.5f, 0.36f, 0.22f)));
            return vitrine;
        }

        // ───── Le boucher et son dialogue ─────

        // Sam Miller, le même que dans l'essai de la boucherie (sa fiche copiée), avec SON dialogue et ses chiffres (NegociationCommercant) ; créé
        // s'il manque, jamais retouché ensuite.
        static GameObject BoucherDeLaNegociation()
        {
            string cheminPrefab = $"Assets/Ranch/Prefabs/NPC/PnjEssai_{CleBoucherNego}.prefab";
            var deja = AssetDatabase.LoadAssetAtPath<GameObject>(cheminPrefab);
            var g = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminDialogueNegociation);
            if (deja && g && deja.GetComponent<NegociationCommercant>() && deja.GetComponent<ProblemeCommercant>()) return deja;
            if (!g) g = CreerDialogueNegociation();
            string cheminFiche = $"Assets/Ranch/CreatorPersonnages/Essai_{CleBoucherNego}.asset";
            // (la fiche de Sam Miller par son prefab : le créateur de personnages renomme les fiches au nom du personnage)
            var prefabSam = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/NPC/PnjEssai_SamMiller.prefab");
            var apparence = prefabSam ? prefabSam.GetComponentInChildren<ApparencePnj>(true) : null;
            var ficheSam = apparence ? new SerializedObject(apparence).FindProperty("profil").objectReferenceValue : null;
            string modele = ficheSam ? AssetDatabase.GetAssetPath(ficheSam) : null;
            var fiche = AssetDatabase.LoadAssetAtPath<ProfilPnj>(cheminFiche);
            if (!fiche && !string.IsNullOrEmpty(modele) && AssetDatabase.CopyAsset(modele, cheminFiche))
            {
                fiche = AssetDatabase.LoadAssetAtPath<ProfilPnj>(cheminFiche);
                fiche.identifiant = System.Guid.NewGuid().ToString("N").Substring(0, 12);
                fiche.porteur = null;
            }
            if (fiche && fiche.dialogue != g)
            {
                fiche.dialogue = g;
                EditorUtility.SetDirty(fiche);
                AssetDatabase.SaveAssetIfDirty(fiche);
            }
            // (sans fiche à copier : PnjEssai en crée une, avec le dialogue qui existe déjà à ce chemin)
            if (!fiche) fiche = FicheDeMarchand(cheminFiche, "Sam Miller", CheminDialogueNegociation, g.titre, new (string, string[])[0]);
            if (g.personnage != fiche)
            {
                g.personnage = fiche;
                EditorUtility.SetDirty(g);
                AssetDatabase.SaveAssetIfDirty(g);
                ExportYarn.Ecrire(g);
            }
            var prefab = PrefabDeMarchand(cheminPrefab, $"PnjEssai_{CleBoucherNego}", fiche, "Sam Miller (négociation)", contenu => null);
            if (!prefab || (prefab.GetComponent<NegociationCommercant>() && prefab.GetComponent<ProblemeCommercant>())) return prefab;
            var ouvert = PrefabUtility.LoadPrefabContents(cheminPrefab);
            try
            {
                if (!ouvert.GetComponent<NegociationCommercant>()) ouvert.AddComponent<NegociationCommercant>();
                if (!ouvert.GetComponent<ProblemeCommercant>()) ouvert.AddComponent<ProblemeBetesMaigres>();   // son problème à lui
                PrefabUtility.SaveAsPrefabAsset(ouvert, cheminPrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(ouvert); }
            return AssetDatabase.LoadAssetAtPath<GameObject>(cheminPrefab);
        }

        static GrapheDialogue CreerDialogueNegociation()
        {
            var g = ScriptableObject.CreateInstance<GrapheDialogue>();
            g.titre = "NegocierSamMiller";
            g.projet = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(CheminProjetDialogues);
            GrapheDialogue.Carte Replique(string texte, float x, float y)
            {
                var c = g.Ajouter(GrapheDialogue.TypeCarte.Replique, new Vector2(x, y));
                c.texte = texte;
                return c;
            }
            GrapheDialogue.Carte Faire(string fonction, float x, float y, params string[] valeurs)
            {
                var c = g.Ajouter(GrapheDialogue.TypeCarte.Faire, new Vector2(x, y));
                var l = new GrapheDialogue.Ligne { fonction = fonction };
                l.valeurs.AddRange(valeurs);
                c.lignes.Add(l);
                return c;
            }
            void Choix(GrapheDialogue.Carte c, string texte, GrapheDialogue.Carte vers) =>
                c.choix.Add(new GrapheDialogue.Choix { texte = texte, suivante = vers.id });

            var fin = g.Ajouter(GrapheDialogue.TypeCarte.Fin, new Vector2(1800f, 500f));
            var selon = g.Ajouter(GrapheDialogue.TypeCarte.Selon, new Vector2(300f, 300f));
            selon.selon = "nego_etat";

            // SON PROBLÈME d'abord (2026-12-16) : pas réglé, il ne veut pas de tes bêtes
            var selonProbleme = g.Ajouter(GrapheDialogue.TypeCarte.Selon, new Vector2(0f, 300f));
            selonProbleme.selon = "probleme_etat";
            g.Debut.suivante = selonProbleme.id;
            var inconnu = Replique("Salut. Qu'est-ce que je peux faire pour toi ?", 600f, 1400f);
            var fournis = Replique("Les Hill me fournissent déjà. Leurs bêtes sont maigres, mais je n'ai personne d'autre.", 1200f, 1400f);
            var defi = Replique("On va voir. Amène-moi une bête d'au moins @ProblemeDemande kg, et on fera affaire.", 1500f, 1400f);
            var accepter = Faire("probleme_accepter", 1800f, 1400f);
            var malAffaires = Replique("Mal. Les Hill me vendent des bêtes maigres, et mes clients s'en plaignent.", 1200f, 1700f);
            Choix(inconnu, "J'ai des bêtes à vendre.", fournis);
            Choix(inconnu, "Comment vont les affaires ?", malAffaires);
            Choix(inconnu, "Au revoir.", fin);
            foreach (var c in new[] { fournis, malAffaires })
            {
                Choix(c, "Je peux faire mieux.", defi);
                Choix(c, "Je vois. Au revoir.", fin);
            }
            Choix(defi, "Tu vas l'avoir.", accepter);
            Choix(defi, "Non, pas maintenant.", fin);   // (2026-12-17, Benjamin : il peut accepter ou refuser)
            accepter.suivante = fin.id;
            var cherche = Replique("Alors, cette bête d'au moins @ProblemeDemande kg ?", 600f, 2000f);
            Choix(cherche, "Elle arrive.", fin);
            var legere = Replique("Pas mal, mais trop légère. Il lui manque encore @ProblemeManque kg.", 600f, 2300f);
            Choix(legere, "Je reviendrai.", fin);
            var belle = Replique("Ça, c'est une belle bête. Les Hill ne m'en ont jamais amené une comme ça.", 600f, 2600f);
            var regler = Faire("probleme_regler", 1200f, 2600f);
            var accepte = Replique("Ça marche. Quand tu as des bêtes à vendre, viens me voir.", 1500f, 2600f);
            Choix(belle, "Alors, on travaille ensemble ?", regler);
            regler.suivante = accepte.id;
            void CasProbleme(string valeur, string carte) => selonProbleme.choix.Add(new GrapheDialogue.Choix { texte = valeur, suivante = carte });
            CasProbleme("inconnu", inconnu.id);
            CasProbleme("cherche", cherche.id);
            CasProbleme("presque", legere.id);
            CasProbleme("fait", belle.id);
            CasProbleme("regle", selon.id);
            selonProbleme.sinon = selon.id;

            // l'accueil, puis le joueur choisit son sujet (Benjamin : « il faut pas que ça lance direct le truc de négociation »)
            var libre = Replique("Salut. Qu'est-ce que je peux faire pour toi ?", 600f, 100f);
            var retard = Replique("Tu m'avais promis des bêtes. Je ne les ai pas toutes eues.", 600f, 400f);
            var attend = Replique("Alors, mes bêtes ? Il m'en manque encore @NegoReste.", 600f, 700f);
            var negocier = Faire("negocier", 1200f, 100f);
            var affaires = Replique("Mieux, depuis que tu m'as donné un coup de main. Mais les Hill me surveillent.", 1200f, 400f);
            var autre = Replique("Autre chose ?", 1500f, 300f);
            foreach (var c in new[] { libre, retard, autre })
            {
                Choix(c, "J'ai des bêtes à vendre.", negocier);
            }
            foreach (var c in new[] { libre, retard, attend }) Choix(c, "Comment vont les affaires ?", affaires);
            foreach (var c in new[] { libre, retard, autre }) Choix(c, "Au revoir.", fin);
            // le compte y est dans son enclos : le marché se conclut, il paye tout
            var livre = Replique("Elles sont toutes là.", 600f, 1000f);
            var conclure = Faire("nego_conclure", 1200f, 1000f);
            var paye = Replique("Belles bêtes. Voilà ton argent.", 1500f, 1000f);
            Choix(livre, "Marché conclu.", conclure);
            conclure.suivante = paye.id;
            paye.suivante = autre.id;
            Choix(attend, "Elles arrivent.", fin);
            affaires.suivante = autre.id;
            accepte.suivante = autre.id;

            void Cas(string valeur, GrapheDialogue.Carte carte) => selon.choix.Add(new GrapheDialogue.Choix { texte = valeur, suivante = carte.id });
            Cas("libre", libre);
            Cas("attend", attend);
            Cas("livre", livre);
            Cas("retard", retard);
            selon.sinon = libre.id;

            AssetDatabase.CreateAsset(g, CheminDialogueNegociation);
            RangerDialogue(g);
            AssetDatabase.SaveAssets();
            ExportYarn.Ecrire(g);
            Debug.Log($"Ranch : dialogue de la négociation créé : {CheminDialogueNegociation} (Ranch > Dialogues).");
            return g;
        }
    }

    // L'ÉTAT EN DIRECT de la négociation (méthode de debug) : pour Benjamin et Claude, jamais pour le joueur.
    public class FenetreNegociation : EditorWindow
    {
        [OutilRanch("Ranch/Essais/Négocier avec la boucherie, en direct")]
        public static void Ouvrir() => Montrer(true);

        // (2026-12-19, Benjamin : « dans la fenêtre du debug, enlève le reste pour la phase de mettre dans la remorque ») : la même fenêtre, avec
        // seulement ses deux boutons ; la négociation et les autres essais reviennent par « La négociation, en direct » (Outils et debug).
        [OutilRanch("Ranch/Essais/Mettre les bêtes dans la remorque")]
        public static void OuvrirRemorque() => Montrer(false);

        // LIVRER À L'ABATTOIR (2026-12-21) : ses quatre boutons et l'état en clair.
        [OutilRanch("Ranch/Essais/Livrer à l'abattoir")]
        public static void OuvrirAbattoir() => Montrer(false, true);

        [SerializeField] bool negociation, abattoir;
        static bool suivreCamion = true;

        // Les caisses de chaque tournée à l'essai (0 : le vrai compte) ; gardé d'un Play à l'autre.
        static int Caisses
        {
            get => EditorPrefs.GetInt("Ranch.Abattoir.Caisses", 8);
            set { if (value != Caisses) EditorPrefs.SetInt("Ranch.Abattoir.Caisses", value); }
        }

        static void Montrer(bool negociation, bool abattoir = false)
        {
            var f = GetWindow<FenetreNegociation>(negociation ? "Négocier : en direct" : abattoir ? "Livrer à l'abattoir" : "Bêtes dans la remorque");
            f.negociation = negociation;
            f.abattoir = abattoir;
        }

        void LivrerALAbattoir()
        {
            void Bouton(string nom, string comment, string explication)
            {
                EditorGUILayout.Space(4f);
                if (GUILayout.Button(nom, GUILayout.Height(44f))) EditorApplication.delayCall += () => ConstructeurScene.LancerEssaiRemorque(comment);
                EditorGUILayout.LabelField(explication, EditorStyles.wordWrappedMiniLabel);
            }
            void Descendre(string nom, string etape, string explication)
            {
                EditorGUILayout.Space(4f);
                if (GUILayout.Button(nom, GUILayout.Height(44f)))
                {
                    if (Application.isPlaying && EssaiNegociation.Instance && EssaiNegociation.Instance.Abattoir) EssaiNegociation.Instance.EssaiLot(etape);
                    else EditorApplication.delayCall += () => ConstructeurScene.LancerEssaiRemorque("lot:" + etape);
                }
                EditorGUILayout.LabelField(explication, EditorStyles.wordWrappedMiniLabel);
            }
            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField("DESCENDRE LES BÊTES À L'ABATTOIR", EditorStyles.boldLabel);
            Descendre("DEUX BÊTES SONT TROP LÉGÈRES", "legeres", "4 bêtes dans la remorque, Sam en veut 2 de 500 kg : les 2 légères attendent dans le petit parc, puis remontent, et l'employé te prévient.");
            Descendre("DEUX BÊTES SONT EN TROP", "trop", "Sam en veut 2, tu en amènes 4.");
            Descendre("TOUT EST BON", "seul", "4 bêtes pour Sam : elles descendent toutes, l'employé les compte.");
            Descendre("DEUX COMMERÇANTS ATTENDENT", "deux", "2 bêtes pour Sam, 2 pour le supermarché.");
            Descendre("PERSONNE N'ATTEND", "personne", "4 bêtes, aucune commande.");
            if (Application.isPlaying && EssaiNegociation.Instance && EssaiNegociation.Instance.Abattoir) EditorGUILayout.HelpBox(EssaiNegociation.Instance.EtatLot, MessageType.None);
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("COMBIEN DE CAISSES LE CAMION LIVRE", EditorStyles.boldLabel);
            Caisses = EditorGUILayout.IntSlider(Caisses, 0, 12);
            EditorGUILayout.LabelField(Caisses == 0 ? "Le vrai compte du jeu : une caisse pour 2 bêtes." : (Caisses < 3 ? "Portées à la main, une par une" : "Sur le transpalette, tout d'un coup") + $" : {Caisses * VitrineBoucherie.BarquettesParCaisse} barquettes.", EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.BeginHorizontal();
            foreach (var (nom, n) in new[] { ("2 : à la main", 2), ("6 : transpalette", 6), ("12 : palette pleine", 12), ("Vrai compte", 0) })
                if (GUILayout.Button(nom, GUILayout.Height(26f))) Caisses = n;
            EditorGUILayout.EndHorizontal();
            Bouton("SAM ME FAIT UNE COMMANDE", "commande", "Il te demande des vaches, des taureaux ou les deux, selon ton troupeau. Négocie, puis livre à l'abattoir.");
            Commandes();
            Bouton("LA PREMIÈRE FOIS AU SUPERMARCHÉ", "premierefois", "Tu es devant chez lui : parle au gérant. Les Hill lui imposent 4 bêtes, il lui en manque 6 ; tu les livres, il te les paye, et ensuite il négocie.");
            Bouton("LE SUPERMARCHÉ ME FAIT UNE COMMANDE", "supermarche", "Son problème est déjà réglé. 10 bêtes au moins, 3 jours : la moitié de ton troupeau d'habitude, les trois quarts pour une promotion. En jeu, un bouton par commande apparaît juste au-dessus.");
            Bouton("SEULEMENT LE CAMION, AU SUPERMARCHÉ", "camionsuper", "Tu es devant le supermarché : le camion de l'abattoir arrive avec le nombre de caisses choisi au-dessus.");
            Bouton("LIVRER 4 BÊTES POUR SAM", "decharger", "Tout, du début à la fin : tu décharges à l'abattoir, tu retournes te faire payer par Sam, le camion lui livre les caisses, il remplit sa vitrine.");
            // (en pleine partie : une livraison de plus, sans repartir de zéro)
            bool enJeu = Application.isPlaying && EssaiNegociation.Instance && EssaiNegociation.Instance.Abattoir, occupe = enJeu && EssaiNegociation.Instance.Abattoir.EnTournee;
            EditorGUILayout.Space(4f);
            using (new EditorGUI.DisabledScope(occupe))
                if (GUILayout.Button(enJeu ? "ENCORE UNE LIVRAISON, DIRECTEMENT CHEZ SAM" : "DIRECTEMENT CHEZ SAM", GUILayout.Height(44f)))
                {
                    if (enJeu) EssaiNegociation.Instance.EssaiCamion(true);
                    else EditorApplication.delayCall += () => ConstructeurScene.LancerEssaiRemorque("direct");
                }
            EditorGUILayout.LabelField(occupe ? "Le camion est en tournée : le bouton revient dès qu'il est rentré." : "Le camion est déjà garé devant chez Sam, chargé : ils déchargent tout de suite. Clique encore pendant le jeu pour une autre livraison (et voir la palette vide repartir).", EditorStyles.wordWrappedMiniLabel);
            Bouton("SEULEMENT LE CAMION", "camion", "Tu es devant chez Sam : le camion arrive avec le nombre de caisses choisi au-dessus.");
            Bouton("LE CAMION, ET JE SUIS GARÉ SUR SA ROUTE", "gene", "Ton pick-up est garé au milieu de sa voie : le camion doit passer à côté, sans te toucher et sans descendre te parler. Gare-toi ensuite où tu veux pour le gêner au retour.");
            Bouton("LES HILL LIVRENT", "hill", "Leurs bêtes passent aussi par l'abattoir, puis le camion livre leurs caisses rouges à Sam.");
            Bouton("JE LIVRE, ET LES HILL ARRIVENT", "ensemble", "Ta remorque est dans l'allée avec 4 bêtes pour Sam ; les Hill arrivent par la rue au même moment. Décharge et pars : ils prennent ta place. Reste au quai, remorque vide : l'un d'eux vient te voir.");
            var hill = Application.isPlaying && EssaiNegociation.Instance && EssaiNegociation.Instance.Commercant.Vitrine ? LivraisonHill.De(EssaiNegociation.Instance.Commercant.Vitrine) : null;
            if (hill && hill.EnCours)
            {
                EditorGUILayout.LabelField("Les Hill : " + hill.Etape, EditorStyles.boldLabel);
                if (GUILayout.Button("ME METTRE SUR LE QUAI, DERRIÈRE EUX", GUILayout.Height(30f))) SurLeQuai(hill);
            }
            if (hill && !hill.EnCours && GUILayout.Button("LES HILL ARRIVENT MAINTENANT (je reste où je suis)", GUILayout.Height(30f))) HillMaintenant(EssaiNegociation.Instance.Commercant.Vitrine);
            if (!hill || !hill.EnCours) Bouton("LES HILL LIVRENT, ET JE BLOQUE LE QUAI", "bloquer", "Tu es à pied devant la barrière, là où ils reculent. Reste là : ils s'arrêtent, l'un d'eux descend te dire de bouger, il insiste, puis il se bat. Écarte-toi : il remonte et ils livrent.");
            var essai = Application.isPlaying ? EssaiNegociation.Instance : null;
            if (!essai || !essai.Abattoir) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("SA FIDÉLITÉ : elle décide de tes places dans sa vitrine", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            for (int i = 0; i < NegociationCommercant.NomsNiveaux.Length; i++)
                if (GUILayout.Button(NegociationCommercant.NomsNiveaux[i], GUILayout.Height(26f))) essai.Commercant.EssaiNiveau(i);
            EditorGUILayout.EndHorizontal();
            var vitrine = essai.Commercant.Vitrine;
            if (vitrine)
            {
                EditorGUILayout.LabelField($"Vitrine : {vitrine.DuJoueur} à toi (sur {vitrine.TaPart} places), {vitrine.DesHill} des Hill (sur {vitrine.Capacite - vitrine.TaPart})");
                EditorGUILayout.LabelField($"Réserve : {vitrine.EnReserve(VitrineBoucherie.Origine.Joueur)} barquettes à toi, {vitrine.EnReserve(VitrineBoucherie.Origine.Hill)} des Hill  (1 caisse = {VitrineBoucherie.BarquettesParCaisse} barquettes)");
                if (vitrine.TaPart >= vitrine.Capacite) EditorGUILayout.LabelField("Les Hill ne livrent plus ici : il est à toi.", EditorStyles.boldLabel);
                else if (vitrine.ProchaineHill > 0f)
                {
                    int jourHill = Mathf.FloorToInt(vitrine.ProchaineHill / 24f);
                    EditorGUILayout.LabelField($"Prochaine livraison des Hill : {Temps.NomDuJour(jourHill)} (jour {jourHill}) à {Temps.FormatHeure(vitrine.ProchaineHill % 24f)} ; il est {(Temps.Horloge ? Temps.Horloge.HeureAffichee : "?")}, jour {Temps.JourActuel}", EditorStyles.boldLabel);
                    if (GUILayout.Button("Avancer jusqu'à la livraison des Hill (10 min avant)", GUILayout.Height(26f))) vitrine.EssaiHeureDesHill();
                }
                if (GUILayout.Button("Les clients ont acheté 4 barquettes (il regarnit)", GUILayout.Height(26f))) vitrine.EssaiVider(4);
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(essai.EtatDechargement, EditorStyles.wordWrappedLabel);
            EditorGUILayout.Space();
            suivreCamion = EditorGUILayout.ToggleLeft("La vue Scene suit le camion (son trajet : vert à l'aller, bleu au retour, en sélectionnant « Grand abattoir »)", suivreCamion);
            EditorGUILayout.LabelField("Journal : Logs/Tests/negociation_boucherie.txt", EditorStyles.miniLabel);
        }

        void OnInspectorUpdate() => Repaint();

        // LES HILL LIVRENT, À VOIR (2026-12-18) : John au nord de l'allée du quai, tourné vers la rue d'où ils arrivent ; la vue Scene
        // suit leur pick-up jusqu'au bout de la rue.
        // En jeu : lui faire demander une commande précise, tout de suite.
        static void Commandes()
        {
            var essai = Application.isPlaying ? EssaiNegociation.Instance : null;
            var c = essai ? essai.Commercant : null;
            if (!c || !c.Commandes) return;
            EditorGUILayout.BeginHorizontal();
            foreach (var autre in essai.Commercants)
                using (new EditorGUI.DisabledScope(autre == c)) if (autre && GUILayout.Button($"Aller voir : {autre.Nom}", GUILayout.Height(26f))) essai.AllerVoir(autre);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField($"{c.Nom} : une commande précise (l'écran s'ouvre)" + (c.Commandes.Derniere != null ? $" ; la dernière : {c.Commandes.Derniere.nom}, {c.Commandes.DerniereSorte}" : ""), EditorStyles.boldLabel);
            for (int i = 0; i < c.Commandes.Toutes.Count; i++)
            {
                if (i % 2 == 0) EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button(c.Commandes.Toutes[i].nom, GUILayout.Height(26f))) essai.EssaiCommande(i);
                if (i % 2 == 1 || i == c.Commandes.Toutes.Count - 1) EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.LabelField($"Prêtes maintenant : {c.PretesDe(Bovin.Sexe.Vache, 0f, 500f)} vaches de 500 kg (dont {c.PretesDe(Bovin.Sexe.Vache, 0f, 550f)} de 550 kg), {c.PretesDe(Bovin.Sexe.Taureau, 0f, 600f)} taureaux de 600 kg");
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+3 vaches de 555 kg et plus")) essai.AjouterVaches(3);
            if (GUILayout.Button("+2 taureaux de 625 kg et plus")) essai.AjouterTaureaux(2);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Il est 22 h : ils ferment")) essai.EssaiHeure(22.02f);
            if (GUILayout.Button("Il est 10 h : ils sont ouverts")) essai.EssaiHeure(10f);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(c.ALivrer == null || !essai.Remorque)) if (GUILayout.Button("Mettre sa commande dans ma remorque")) essai.RemplirRemorque();
            using (new EditorGUI.DisabledScope(c.ALivrer == null || c.ALivrer.recue)) if (GUILayout.Button("Un voyage : camion de 12 plein, à l'abattoir")) essai.EssaiVoyage();
            using (new EditorGUI.DisabledScope(c.ALivrer == null)) if (GUILayout.Button("Louper le délai")) c.EssaiFinirLeDelai();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space(4f);
        }

        static LivraisonHill suivie;

        // Les Hill partent livrer tout de suite, John reste où il est.
        public static void HillMaintenant(VitrineBoucherie vi)
        {
            var l = vi ? LivraisonHill.De(vi) : null;
            if (!l || !l.Lancer()) { Debug.LogWarning("Ranch : les Hill ne peuvent pas venir (livraison déjà en route, ou absente de cette scène)."); return; }
            suivie = l;
        }

        // John à pied devant la barrière du quai, là où ils reculent.
        static void SurLeQuai(LivraisonHill l)
        {
            var q = l.Quai ? l.Quai.transform : null;
            if (q) EssaiNegociation.PlacerJohn(q.position + q.forward * 6f + Vector3.up * 0.2f, q.forward);
        }

        public static void VoirLivraisonHill(VitrineBoucherie vi, bool surLeQuai = false)
        {
            if (!Application.isPlaying) { Debug.LogWarning("Ranch : lance d'abord le Play (TOUT LANCER : négocier avec la boucherie)."); return; }
            var l = LivraisonHill.De(vi);
            if (!l) { Debug.LogWarning("Ranch : pas de livraison des Hill dans cette scène (elle se reconstruit au prochain TOUT LANCER)."); return; }
            if (!l.Lancer()) { Debug.LogWarning("Ranch : une livraison des Hill est déjà en route."); return; }
            var quai = l.Quai ? l.Quai.transform.position : new Vector3(20.5f, 0f, 25f);
            EssaiNegociation.PlacerJohn(new Vector3(quai.x + 15.5f, 0.2f, quai.z + 7f), new Vector3(-0.55f, 0f, -1f));   // au nord de l'allée : la rue, l'allée et le quai
            if (surLeQuai) SurLeQuai(l);
            suivie = l;
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            if (abattoir) AbattoirCentral.CaissesEssai = Caisses;
            var essai = EssaiNegociation.Instance;
            var quoi = suivie && suivie.Suivi ? suivie.Suivi : suivreCamion && essai && essai.Abattoir ? essai.Abattoir.Suivi : null;
            if (!quoi) return;
            var vue = SceneView.lastActiveSceneView;
            if (vue) vue.LookAt(quoi.position + Vector3.up * 1.5f, vue.rotation, 22f, false, true);
        }

        // Sam te paye : le rejouer, et régler les bras à la souris pendant le Play (les valeurs gardées vont dans un fichier que Claude lit).
        static readonly (string champ, string nom)[] ReglagesPaiement =
        {
            ("brasJoueur", "Ton bras (1 : tendu à fond)"), ("brasCommercant", "Le bras de Sam (1 : tendu à fond)"), ("mainDuJoueur", "Ta main : X droite, Y hauteur, Z devant"),
            ("distanceVoulue", "Distance entre vous (m)"), ("tempsTendre", "Temps pour tendre une liasse (s)"), ("tempsRevenir", "Temps pour reprendre une liasse (s)"),
            ("tempsRegarder", "Temps avant la poche (s)"),
        };
        string garde;

        void Paiement(EssaiNegociation essai, NegociationCommercant c)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"{c.Nom} te paye (3 150 $)", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Face à face", GUILayout.Height(28f))) essai.EssaiPaiement(false, 3150);
            if (GUILayout.Button("Derrière son comptoir", GUILayout.Height(28f))) essai.EssaiPaiement(true, 3150);
            EditorGUILayout.EndHorizontal();
            var remise = new SerializedObject(RemiseArgent.Sur(c.transform));
            float largeur = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 230f;
            foreach (var (champ, nom) in ReglagesPaiement) EditorGUILayout.PropertyField(remise.FindProperty(champ), new GUIContent(nom));
            EditorGUIUtility.labelWidth = largeur;
            remise.ApplyModifiedProperties();
            if (GUILayout.Button("Garder ces réglages (Claude les mettra dans le jeu)"))
            {
                garde = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                foreach (var (champ, _) in ReglagesPaiement)
                {
                    var p = remise.FindProperty(champ);
                    garde += $" ; {champ} = " + (p.propertyType == SerializedPropertyType.Vector3 ? p.vector3Value.ToString("F2") : p.floatValue.ToString("0.00"));
                }
                Directory.CreateDirectory("Logs/Tests");
                File.AppendAllText("Logs/Tests/remise_argent.txt", garde + "\n");
            }
            if (!string.IsNullOrEmpty(garde)) EditorGUILayout.LabelField("Gardé : " + garde, EditorStyles.wordWrappedMiniLabel);
        }

        void OnGUI()
        {
            if (!negociation) { if (abattoir) LivrerALAbattoir(); else MettreDansLaRemorque(); return; }
            if (!Application.isPlaying) { EditorGUILayout.HelpBox("Lance « TOUT LANCER : négocier avec la boucherie » : l'état s'affiche ici pendant le Play.", MessageType.Info); return; }
            var essai = EssaiNegociation.Instance;
            var c = essai ? essai.Commercant : null;
            if (!c) { EditorGUILayout.HelpBox("Pas de commerçant qui négocie dans cette scène.", MessageType.Warning); return; }

            // (2026-12-18, Benjamin : « il y a trop de trucs, je peux même pas descendre toute la fenêtre ; reste simple ») : un onglet par
            // sujet, celui qu'on teste en premier ; chaque onglet défile. Rien n'est retiré.
            ongletEssai = GUILayout.Toolbar(ongletEssai, OngletsEssai, GUILayout.Height(30f));
            EditorGUILayout.Space();
            defil = EditorGUILayout.BeginScrollView(defil);
            if (ongletEssai == 0) Negocier(essai, c);
            else Autres(essai, c);
            EditorGUILayout.EndScrollView();
        }

        static int ongletEssai;
        static readonly string[] OngletsEssai = { "Négociation", "Autres essais" };
        Vector2 defil;

        // METTRE LES BÊTES DANS LA REMORQUE (le sujet en cours) : à pied ou à cheval, et l'état en clair. Marche aussi hors du Play : il le lance.
        void MettreDansLaRemorque()
        {
            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("À PIED", GUILayout.Height(60f))) EditorApplication.delayCall += () => ConstructeurScene.LancerEssaiRemorque(false);
            if (GUILayout.Button("À CHEVAL", GUILayout.Height(60f))) EditorApplication.delayCall += () => ConstructeurScene.LancerEssaiRemorque(true);
            EditorGUILayout.EndHorizontal();
            var essai = Application.isPlaying ? EssaiNegociation.Instance : null;
            if (!essai) return;
            EditorGUILayout.Space();
            var r = essai.Remorque;
            if (r) EditorGUILayout.LabelField($"Remorque : {r.NombreBetes} / {r.PlacesBetes} bêtes", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(essai.EtatDechargement, EditorStyles.wordWrappedLabel);
            var choisies = TroupeauChoisi.Betes;
            EditorGUILayout.LabelField($"Choisies : {choisies.Count}{(choisies.Count > 0 ? " · " + TroupeauChoisi.Etape : "")}", EditorStyles.boldLabel);
        }

        void Negocier(EssaiNegociation essai, NegociationCommercant c)
        {
            if (Temps.Horloge) EditorGUILayout.LabelField($"Jour {Temps.JourActuel}, {Temps.Horloge.HeureAffichee} (un jour de jeu = 15 min réelles)");
            // chez qui (change tout seul quand on négocie) ; le bouton amène John devant
            if (essai.Commercants.Length > 1)
            {
                EditorGUILayout.BeginHorizontal();
                foreach (var autre in essai.Commercants)
                    if (autre && GUILayout.Button((autre == c ? "▶ " : "") + autre.Nom, GUILayout.Height(32f))) essai.AllerVoir(autre);
                EditorGUILayout.EndHorizontal();
                foreach (var autre in essai.Commercants)
                    if (autre && autre != c && autre.ALivrer != null) EditorGUILayout.LabelField($"Promis aussi : {autre.Comptees} / {autre.ALivrer.offre.nombre} bêtes à {autre.Nom}, avant {autre.AvantQuand}");
            }
            EditorGUILayout.LabelField($"{c.Nom} : {NegociationCommercant.NomsNiveaux[c.Niveau]}", EditorStyles.boldLabel);
            EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(false, 18f), c.PlaceSurLaBarre, $"{c.Points:0.#} / {c.PointsMax:0.#} bonnes négociations");
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Passer à :", GUILayout.Width(70f));
            for (int i = 0; i < NegociationCommercant.NomsNiveaux.Length; i++)
                if (GUILayout.Button(NegociationCommercant.NomsNiveaux[i])) c.EssaiNiveau(i);
            EditorGUILayout.EndHorizontal();

            var vi = c.Vitrine;
            if (vi)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField($"SA VITRINE : {vi.Stock} / {vi.Capacite} morceaux, {vi.DuJoueur} à toi, {vi.DesHill} des Hill (tes places : {vi.TaPart}) ; en réserve {vi.Caisses(VitrineBoucherie.Origine.Joueur)} caisse(s) à toi ({vi.EnReserve(VitrineBoucherie.Origine.Joueur)} barquettes avec la table), {vi.Caisses(VitrineBoucherie.Origine.Hill)} des Hill ({vi.EnReserve(VitrineBoucherie.Origine.Hill)}) ; besoin {(vi.Urgence == 2 ? "PRESSÉ (vide)" : vi.Urgence == 1 ? "à moitié" : "pas pressé")}{(vi.PleineDesHill ? " ; les Hill l'ont livré : il n'achète rien" : "")} ; {vi.ClientsServis} client(s) servi(s){(vi.EtatSam.Length > 0 ? " ; Sam " + vi.EtatSam : "")}", EditorStyles.boldLabel);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Vider de 4 (une demi-journée)")) vi.EssaiVider(4);
                if (GUILayout.Button("Les Hill livrent : LES VOIR")) VoirLivraisonHill(vi);
                if (GUILayout.Button("Avancer jusqu'à la livraison des Hill")) vi.EssaiHeureDesHill();
                EditorGUILayout.EndHorizontal();
                var lh = LivraisonHill.De(vi);
                if (lh && lh.Etape.Length > 0) EditorGUILayout.LabelField($"LIVRAISON DES HILL : {lh.Etape}{(lh.EnCours ? "" : " (finie)")}", EditorStyles.boldLabel);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Un client maintenant")) vi.EssaiClient();
                if (GUILayout.Button("2 caisses de TA viande dans sa réserve")) vi.EssaiJoueur();
                EditorGUILayout.EndHorizontal();
            }

            if (c.Probleme is ProblemeBetesMaigres p)
                EditorGUILayout.LabelField($"Son problème (bêtes maigres, il en veut une de {p.PoidsMin:0} kg) : " + (p.Regle ? "RÉGLÉ" : !p.Accepte ? "pas encore parlé" : p.Bete ? $"{p.Bete.Nom}, {p.Bete.Poids:0} kg, dans l'enclos" : "tu cherches une bête"), EditorStyles.boldLabel);

            EditorGUILayout.Space();
            var n = c.EnCours;
            if (c.ALivrer != null)
                EditorGUILayout.LabelField($"À LIVRER : {c.Comptees} / {c.ALivrer.offre.nombre} bêtes d'au moins {c.ALivrer.poidsMin:0} kg dans l'enclos, {c.ALivrer.offre.Total} $ à la fin, avant {c.AvantQuand} ({c.MinutesRestantes:0.0} min à jouer)", EditorStyles.boldLabel);
            else if (c.Contrat != null) EditorGUILayout.LabelField("Livraison faite : la suivante s'ouvre le jour de livraison passé (18:00).");
            else if (n != null && n.Fin == Negociation.Issue.EnCours)
            {
                if (n.Marchandage) EditorGUILayout.LabelField($"IL MARCHANDE : son prix {n.SonPrix} $ (offre {n.Demande.prix} $), son MAXIMUM CACHÉ {n.MaxCache} $, ta dernière demande {n.TaDemande} $, agacement {n.Agacement} / {n.AgacementMax}", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"IL NÉGOCIE{(n.Grosse ? " UNE GROSSE COMMANDE" : "")} (bêtes d'au moins {n.PoidsMin:0} kg) : patience {n.Patience} / {n.PatienceMax}, {n.Refus} refus", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"Ce qui compte pour lui : {(n.Compte == Negociation.Besoin.Poids ? $"le POIDS (son problème) : +{n.Limite(n.Demande.nombre, n.Demande.delai, n.Demande.poids + n.PoidsPalier) - n.Limite(n.Demande.nombre, n.Demande.delai, n.Demande.poids)} $ par {n.PoidsPalier} kg, jusqu'à {n.PoidsMax} kg ({n.PrixMax} $)" : n.Compte == Negociation.Besoin.Delai ? "être livré vite" : n.Compte == Negociation.Besoin.Nombre ? "avoir plus de bêtes" : "le prix, rien d'autre")}");
                EditorGUILayout.LabelField($"Il offre {n.Demande.prix} $ pour {n.Demande.nombre} bêtes, en prend {n.Plafond} au plus ; il accepterait jusqu'à :");
                for (int i = 0; i < c.Regles.delais.Length; i++)
                    EditorGUILayout.LabelField($"   en {(n.Contrat ? c.ReglesContrat.delais[i] + " livraison(s) par semaine" : c.Jours(i) + " jour(s)")} : {n.Limite(n.Demande.nombre, i)} $, avec {n.Plafond} bêtes : {n.Limite(n.Plafond, i)} $");
            }
            else if (n != null && n.Contrat && n.Fin == Negociation.Issue.Accord) EditorGUILayout.LabelField("CONTRAT : il a signé, il attend ta signature (retourne lui parler).", EditorStyles.boldLabel);
            else EditorGUILayout.LabelField("Il attend que tu viennes négocier.");
            EditorGUILayout.LabelField($"Tes bêtes prêtes (adultes, {c.PoidsDemande:0} kg ou plus) : {c.Pretes(0)} demain, {c.Pretes(1)} dans {c.Jours(1)} jours   ·   {Argent.Solde} $");

            EditorGUILayout.Space();
            if (c.Contrat != null) EditorGUILayout.LabelField($"SOUS CONTRAT : {c.Contrat.parSemaine} bêtes par semaine à {c.Contrat.prix} $, en {c.Contrat.livraisons} livraison(s) ; {c.Contrat.faites} faite(s)" + (c.AttendUneReponse ? " ; IL ATTEND TA RÉPONSE AU TÉLÉPHONE" : ""), EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Essai", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("LE CONTRAT : tout recommencer avec lui, fidèle, l'écran ouvert", GUILayout.Height(28f))) essai.EssaiContrat();
            if (GUILayout.Button("Dormir jusqu'à demain", GUILayout.Height(28f)) && Temps.Horloge) Temps.Horloge.Dormir();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(c.ALivrer == null)) if (GUILayout.Button("Finir le délai (en retard)")) c.EssaiFinirLeDelai();
            if (GUILayout.Button("+3 bêtes prêtes")) essai.Ajouter(3);
            if (GUILayout.Button("+1 bête assez lourde")) essai.AjouterBelle();
            if (GUILayout.Button("+1 bête trop légère")) essai.AjouterLegere();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+1 veau mâle")) essai.AjouterVeau(true);
            if (GUILayout.Button("+1 veau femelle")) essai.AjouterVeau(false);
            EditorGUILayout.EndHorizontal();
            Paiement(essai, c);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Journal : Logs/Tests/negociation_boucherie.txt", EditorStyles.miniLabel);
        }

        void Autres(EssaiNegociation essai, NegociationCommercant c)
        {
            if (essai.Remorques.Length > 0)
            {
                EditorGUILayout.Space();
                var r = essai.Remorque;
                EditorGUILayout.LabelField("Je livre avec : " + (r ? $"{(r.Camion ? "le camion" : "le pick-up et sa remorque")}, {r.NombreBetes} / {r.PlacesBetes} bêtes" : "aucune remorque"), EditorStyles.boldLabel);
                EditorGUILayout.BeginHorizontal();
                foreach (var garee in essai.Remorques)
                    if (garee && GUILayout.Button(garee.Camion ? $"CAMION {garee.PlacesBetes} places" : $"{garee.PlacesBetes} places", GUILayout.Height(28f))) essai.ChangerRemorque(garee);
                EditorGUILayout.EndHorizontal();
                using (new EditorGUI.DisabledScope(!r))
                    if (GUILayout.Button("Me mettre dans l'allée du quai, prêt à reculer")) essai.AllerAuQuai();
                    if (GUILayout.Button("4 bêtes me suivent, le van ouvert devant moi")) essai.EssaiVanOuvert();
                using (new EditorGUI.DisabledScope(!r))
                    if (GUILayout.Button("La remplir tout de suite avec mes bêtes prêtes")) essai.RemplirRemorque();
            }
            EditorGUILayout.Space();
            if (GUILayout.Button("À CHEVAL : la remorque PLEINE, devant la barrière", GUILayout.Height(26f))) essai.EssaiCheval(true);
            if (GUILayout.Button("À CHEVAL : la remorque TROP LOIN, sur la route", GUILayout.Height(26f))) essai.EssaiCheval(false, true);
            EditorGUILayout.LabelField(essai.DistanceRemorque);
            if (GUILayout.Button("SUIVRE : 3 bêtes me suivent, devant les granges", GUILayout.Height(26f))) essai.EssaiSuivre();
            if (GUILayout.Button("LASSO : le lasso en main, 3 bêtes libres devant moi", GUILayout.Height(26f))) essai.EssaiLasso();
            EditorGUILayout.LabelField("MARQUAGE : " + essai.EtatMarquage, EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Le fer en main, 3 bêtes pas marquées devant moi", GUILayout.Height(26f))) essai.EssaiMarquage();
            if (GUILayout.Button("Effacer toutes les marques", GUILayout.Height(26f))) essai.EffacerMarques();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("VOL : " + essai.EtatVol + (essai.Commercant ? $" · Sam : {NegociationCommercant.NomsNiveaux[essai.Commercant.Niveau]}" : ""), EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Les Hill volent 2 bêtes (1 marquée, 1 non)", GUILayout.Height(26f))) essai.EssaiVol();
            if (GUILayout.Button("Me mettre devant l'enclos", GUILayout.Height(26f))) essai.DevantEnclosDeSam();
            if (GUILayout.Button("Fin des jours (elle part)", GUILayout.Height(26f))) essai.EssaiFinVol();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Remplir le râtelier :", GUILayout.Width(200f));
            if (GUILayout.Button("Foin moyen")) essai.EssaiFoin(ReglagesRanch.Charges.foinVendu);
            if (GUILayout.Button("Foin de qualité")) essai.EssaiFoin(ReglagesRanch.Charges.foinQualiteVendu);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label($"Vitesse : ×{essai.Vitesse:0.#}", GUILayout.Width(90f));
            foreach (float v in new[] { 0.3f, 1f, 3f, 6f }) if (GUILayout.Button($"×{v:0.#}")) essai.ChangerVitesse(v);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Tes bêtes", EditorStyles.boldLabel);
            foreach (var b in Bovin.Toutes)
                if (b && b.AuJoueur) EditorGUILayout.LabelField($"{b.Nom} ({b.Description}), {b.Poids:0} kg : {EssaiNegociation.Ou(b)}{(b.EstAdulte ? "" : $" (jeune, prête dans {b.MinutesAvantAdulte:0} min)")}");
        }
    }
}
