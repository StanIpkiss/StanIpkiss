using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA SCÈNE D'ESSAI DE LA NÉGOCIATION (2026-12-16, Docs/NegociationBoucherie.md). Assets/Ranch/Scenes/Essais/NegociationBoucherie.unity
    // (générée : rien de Benjamin dedans), sur le sol des essais (100 × 100 m, tout dans ±45 m). Refaite le même jour avec LE VRAI JEU
    // (Benjamin : « base-toi sur le gameplay actuel : comment prendre les bêtes, comment les transporter ; tu as créé ton propre truc ») :
    //  - au sud, TON PÂTURAGE (niveau 4, 18 places) et tes vraies bêtes ; devant, TON PICK-UP (PickUp4x4) et le VAN derrière lui, pas accroché ;
    //  - au nord, la rue, la BOUCHERIE (Sam Miller au comptoir) et son ENCLOS DE VENTE à droite ; John devant la boutique ;
    //  - devant le pâturage, une GRANGE compacte pleine de foin et une brouette (nourrir les bêtes : le problème de Sam, une bête de 500 kg) ;
    //  - au nord-ouest, TA MAISON (MaisonDepart) et son lit : l'horloge tourne, on livre « avant demain 18:00 », donc on peut dormir.
    // Les chiffres de Sam sont sur son PREFAB (NegociationCommercant) : refaire la scène ne les touche pas.
    public static partial class ConstructeurScene
    {
        const string CheminEssaiNegociation = "Assets/Ranch/Scenes/Essais/NegociationBoucherie.unity";
        const string CheminDialogueNegociation = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/NegocierSamMiller.asset";
        const string CleBoucherNego = "SamMillerNego";
        const int VersionNegociation = 6;   // à monter quand la scène générée change

        [OutilRanch("Ranch/Essais/TOUT LANCER : négocier avec la boucherie")]
        static void ToutLancerNegociation()
        {
            if (ApresLePlay(ToutLancerNegociation)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            VanAJour();
            if (File.Exists(CheminEssaiNegociation)) EditorSceneManager.OpenScene(CheminEssaiNegociation);
            // (une scène d'une version d'avant se reconstruit)
            var dedans = Object.FindAnyObjectByType<EssaiNegociation>();
            if ((!File.Exists(CheminEssaiNegociation) || !dedans || dedans.version != VersionNegociation) && !ConstruireEssaiNegociation()) return;
            FenetreNegociation.Ouvrir();
            Debug.Log("Ranch : négocier avec la boucherie : Play. Parle à Sam dans sa boutique, négocie, puis amène tes bêtes (pâturage au sud, pick-up et van devant) dans son enclos et va le lui dire. " +
                      "État : fenêtre « Négocier : en direct » ; journal Logs/Tests/negociation_boucherie.txt.");
            EditorApplication.EnterPlaymode();
        }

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

        static bool ConstruireEssaiNegociation()
        {
            if (!BoucherDeLaNegociation()) { Debug.LogError("Négociation : le boucher n'a pas pu être créé."); return false; }
            foreach (var nom in new[] { "Vache", "Taureau", NomPrefabTerrain(4), "PickUp4x4", "Remorque" })
                if (!TrouverPrefab(nom)) { Debug.LogError($"Négociation : il manque le prefab {nom}."); return false; }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // chargés APRÈS NewScene (elle décharge les assets)
            var prefabBoucher = BoucherDeLaNegociation();
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            ConstruireEnvironnement(m, m.prairie);   // le sol des essais : 100 × 100 m, murs à 48 m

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

            Bloc(PrimitiveType.Cube, "Chaussée", null, new Vector3(0f, 0.01f, 12f), new Vector3(90f, 0.02f, 8f), MateriauExistant("RouteEssai", new Color(0.24f, 0.24f, 0.25f)), false);
            Bloc(PrimitiveType.Cube, "Trottoir", null, new Vector3(-2f, 0.06f, 18.5f), new Vector3(14f, 0.12f, 5f), MateriauExistant("TrottoirEssai", new Color(0.62f, 0.6f, 0.56f)));

            // ───── la boucherie, son boucher, son enclos de vente (l'entrée face à la rue) ─────
            ConstruireLocalBoucherie(m, new Vector3(0f, 0f, 21f), out _, out var poste);
            var boucher = (GameObject)PrefabUtility.InstantiatePrefab(prefabBoucher, scene);
            boucher.name = "Boucher (Sam Miller)";
            boucher.transform.SetPositionAndRotation(poste.position, poste.rotation);
            // (plus grand que le prefab EnclosVente, 5 bêtes : Sam en demande jusqu'à 7, et 3 de plus si on négocie)
            var enclos = ConstruireModeleEnclosVente(14f, 10f, 3f);
            enclos.name = "Enclos de vente de la boucherie";
            enclos.SetPositionAndRotation(new Vector3(13.5f, 0f, 25f), Quaternion.identity);
            var regles = new SerializedObject(enclos.GetComponent<EnclosVente>());
            regles.FindProperty("taille").vector2Value = new Vector2(14f, 10f);
            regles.FindProperty("capacite").intValue = 12;
            regles.ApplyModifiedPropertiesWithoutUndo();

            // ───── ton pâturage, au sud (sa barrière vers la rue) ─────
            var terrain = (GameObject)PrefabUtility.InstantiatePrefab(TrouverPrefab(NomPrefabTerrain(4)), scene);
            terrain.name = "Ton pâturage";
            terrain.transform.SetPositionAndRotation(new Vector3(0f, 0f, -31f), Quaternion.Euler(0f, 180f, 0f));

            // ───── le foin : une grange compacte (foin moyen) et la brouette à sa place ─────
            var prefabGrange = TrouverPrefab("GrangeCompacte");
            var prefabBrouette = TrouverPrefab("Brouette");
            var foin = AssetDatabase.LoadAssetAtPath<Nourriture>($"{DossierNourritures}/FoinMoyen.asset");
            if (prefabGrange && prefabBrouette && foin)
            {
                var objet = (GameObject)PrefabUtility.InstantiatePrefab(prefabGrange, scene);
                objet.name = "Ta grange";
                objet.transform.SetPositionAndRotation(new Vector3(-13f, 0f, -11f), Quaternion.identity);
                var grange = objet.GetComponentInChildren<Grange>(true);
                if (grange) Lier(grange, "nourritureDepart", foin);
                if (grange && grange.EmplacementBrouette)
                {
                    var brouette = (GameObject)PrefabUtility.InstantiatePrefab(prefabBrouette, scene);
                    brouette.name = "Ta brouette";
                    brouette.transform.SetPositionAndRotation(grange.EmplacementBrouette.position, grange.EmplacementBrouette.rotation);
                }
            }
            else Debug.LogWarning("Négociation : il manque la grange compacte, la brouette ou le foin moyen.");

            // ───── ton pick-up, et le van derrière lui, pas accroché ([E] sur le van l'accroche) : de la place derrière pour la rampe ─────
            var pickUp = (GameObject)PrefabUtility.InstantiatePrefab(TrouverPrefab("PickUp4x4"), scene);
            pickUp.name = "Ton pick-up";
            pickUp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var remorque = (GameObject)PrefabUtility.InstantiatePrefab(TrouverPrefab("Remorque"), scene);
            remorque.name = "Van à bêtes";
            var placePickUp = new Vector3(9f, 0.05f, 3f);
            remorque.transform.position = placePickUp + new Vector3(0f, 0f, BoiteVitrine(pickUp).min.z - BoiteVitrine(remorque).max.z + remorque.transform.position.z - 0.3f);
            pickUp.transform.position = placePickUp;

            // ───── ta maison : le lit, pour passer la nuit ─────
            var maison = TrouverPrefab("MaisonDepart");
            if (maison)
            {
                var objet = (GameObject)PrefabUtility.InstantiatePrefab(maison, scene);
                objet.name = "Ta maison";
                objet.transform.SetPositionAndRotation(new Vector3(-22f, 0f, 24f), Quaternion.LookRotation(Vector3.back));
                foreach (var pc in objet.GetComponentsInChildren<PosteDeGestion>(true)) Object.DestroyImmediate(pc);   // (branché sur rien ici)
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

            // le sol partout où l'on marche, pose ou conduit (scene-essai-sol-verifie)
            Physics.SyncTransforms();
            foreach (var p in new[] { new Vector3(0f, 0f, 17.5f), poste.position, enclos.position, terrain.transform.position, placePickUp, remorque.transform.position, new Vector3(0f, 0f, 12f) })
                if (!Physics.Raycast(new Vector3(p.x, 5f, p.z), Vector3.down, 20f))
                    Debug.LogWarning($"Négociation : pas de sol en {p} !");
            var bornes = new Bounds(terrain.transform.position, Vector3.zero);
            foreach (var rendu in terrain.GetComponentsInChildren<Renderer>()) bornes.Encapsulate(rendu.bounds);
            if (bornes.min.z < -46f || bornes.max.x > 46f || bornes.min.x < -46f) Debug.LogWarning($"Négociation : le pâturage dépasse le sol des essais ({bornes.min} → {bornes.max}).");

            Directory.CreateDirectory(Path.GetDirectoryName(CheminEssaiNegociation));
            EditorSceneManager.SaveScene(scene, CheminEssaiNegociation);
            Selection.activeGameObject = boucher;
            Debug.Log($"Scène de la négociation : {CheminEssaiNegociation}. Les chiffres (fictifs) : composant « Negociation Commercant » du prefab PnjEssai_{CleBoucherNego}.");
            return true;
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
            var defi = Replique("On va voir. Montre-moi une bête d'au moins @ProblemeDemande kg, et on fera affaire.", 1500f, 1400f);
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
            foreach (var c in new[] { libre, retard, autre }) Choix(c, "J'ai des bêtes à vendre.", negocier);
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
        public static void Ouvrir() => GetWindow<FenetreNegociation>("Négocier : en direct");

        void OnInspectorUpdate() => Repaint();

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
            EditorGUILayout.LabelField("Sam te paye (3 150 $)", EditorStyles.boldLabel);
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
            if (!Application.isPlaying) { EditorGUILayout.HelpBox("Lance « TOUT LANCER : négocier avec la boucherie » : l'état s'affiche ici pendant le Play.", MessageType.Info); return; }
            var essai = EssaiNegociation.Instance;
            var c = essai ? essai.Commercant : null;
            if (!c) { EditorGUILayout.HelpBox("Pas de commerçant qui négocie dans cette scène.", MessageType.Warning); return; }

            if (Temps.Horloge) EditorGUILayout.LabelField($"Jour {Temps.JourActuel}, {Temps.Horloge.HeureAffichee} (un jour de jeu = 15 min réelles)");
            EditorGUILayout.LabelField($"{c.Nom} : {NegociationCommercant.NomsNiveaux[c.Niveau]}", EditorStyles.boldLabel);
            EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(false, 18f), c.PlaceSurLaBarre, $"{c.Points:0.#} / {c.PointsMax:0.#} bonnes négociations");
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Passer à :", GUILayout.Width(70f));
            for (int i = 0; i < NegociationCommercant.NomsNiveaux.Length; i++)
                if (GUILayout.Button(NegociationCommercant.NomsNiveaux[i])) c.EssaiNiveau(i);
            EditorGUILayout.EndHorizontal();

            if (c.Probleme is ProblemeBetesMaigres p)
                EditorGUILayout.LabelField($"Son problème (bêtes maigres, il en veut une de {p.PoidsMin:0} kg) : " + (p.Regle ? "RÉGLÉ" : !p.Accepte ? "pas encore parlé" : p.Bete ? $"{p.Bete.Nom}, {p.Bete.Poids:0} kg, dans l'enclos" : "tu cherches une bête"), EditorStyles.boldLabel);

            EditorGUILayout.Space();
            var n = c.EnCours;
            if (c.ALivrer != null)
                EditorGUILayout.LabelField($"À LIVRER : {c.Comptees} / {c.ALivrer.offre.nombre} bêtes dans l'enclos, {c.ALivrer.offre.Total} $ à la fin, avant {c.AvantQuand} ({c.MinutesRestantes:0.0} min à jouer)", EditorStyles.boldLabel);
            else if (n != null && n.Fin == Negociation.Issue.EnCours)
            {
                EditorGUILayout.LabelField($"IL NÉGOCIE : patience {n.Patience} / {n.PatienceMax}, {n.Refus} refus", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"Ce qui compte pour lui : {(n.Compte == Negociation.Besoin.Delai ? "être livré vite" : n.Compte == Negociation.Besoin.Nombre ? "avoir plus de bêtes" : "le prix, rien d'autre")}");
                EditorGUILayout.LabelField($"Il offre {n.Demande.prix} $ pour {n.Demande.nombre} bêtes ; il accepterait jusqu'à :");
                for (int i = 0; i < c.Regles.delais.Length; i++)
                    EditorGUILayout.LabelField($"   en {c.Jours(i)} jour(s) : {n.Limite(n.Demande.nombre, i)} $, avec {c.Regles.betesEnPlusMax} bêtes de plus : {n.Limite(n.Demande.nombre + c.Regles.betesEnPlusMax, i)} $");
            }
            else EditorGUILayout.LabelField("Il attend que tu viennes négocier.");
            EditorGUILayout.LabelField($"Tes bêtes prêtes : {c.Pretes(0)} demain, {c.Pretes(1)} dans {c.Jours(1)} jours, {c.Pretes(2)} dans {c.Jours(2)} jours   ·   {Argent.Solde} $");

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Essai", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(c.ALivrer == null)) if (GUILayout.Button("Finir le délai (en retard)")) c.EssaiFinirLeDelai();
            if (GUILayout.Button("+3 bêtes prêtes")) essai.Ajouter(3);
            if (GUILayout.Button("+1 bête assez lourde")) essai.AjouterBelle();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label($"Vitesse : ×{essai.Vitesse:0.#}", GUILayout.Width(90f));
            foreach (float v in new[] { 0.3f, 1f, 3f, 6f }) if (GUILayout.Button($"×{v:0.#}")) essai.ChangerVitesse(v);
            EditorGUILayout.EndHorizontal();

            Paiement(essai, c);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Tes bêtes", EditorStyles.boldLabel);
            foreach (var b in Bovin.Toutes)
                if (b && b.AuJoueur) EditorGUILayout.LabelField($"{b.Nom}, {b.Poids:0} kg : {EssaiVenteBetes.Ou(b)}{(b.EstAdulte ? "" : $" (jeune, prête dans {b.MinutesAvantAdulte:0} min)")}");
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Journal : Logs/Tests/negociation_boucherie.txt", EditorStyles.miniLabel);
        }
    }
}
