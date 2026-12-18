using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA SCÈNE D'ESSAI DE LA NÉGOCIATION (2026-12-16, refaite après le refus de la première : Docs/NegociationBoucherie.md).
    // Assets/Ranch/Scenes/Essais/NegociationBoucherie.unity (générée : rien de Benjamin dedans), sur le sol des essais (100 × 100 m, tout dans
    // ±45 m) : au nord de la rue, la BOUCHERIE (Sam Miller au comptoir) et son enclos à droite ; au sud-est, TON ENCLOS (bêtes fictives) ;
    // John devant la boutique. Les chiffres de Sam sont sur son PREFAB (NegociationCommercant) : refaire la scène ne les touche pas.
    public static partial class ConstructeurScene
    {
        const string CheminEssaiNegociation = "Assets/Ranch/Scenes/Essais/NegociationBoucherie.unity";
        const string CheminDialogueNegociation = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/NegocierSamMiller.asset";
        const string CleBoucherNego = "SamMillerNego";

        [OutilRanch("Ranch/Essais/TOUT LANCER : négocier avec la boucherie")]
        static void ToutLancerNegociation()
        {
            if (ApresLePlay(ToutLancerNegociation)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(CheminEssaiNegociation)) EditorSceneManager.OpenScene(CheminEssaiNegociation);
            if ((!File.Exists(CheminEssaiNegociation) || !Object.FindAnyObjectByType<TroupeauFictif>()) && !ConstruireEssaiNegociation()) return;
            FenetreNegociation.Ouvrir();
            Debug.Log("Ranch : négocier avec la boucherie : Play. Parle à Sam dans sa boutique, négocie, puis emmène tes bêtes (enclos JOHN, au sud) dans son enclos. " +
                      "État : fenêtre « Négocier : en direct » ; journal Logs/Tests/negociation_boucherie.txt.");
            EditorApplication.EnterPlaymode();
        }

        [OutilRanch("Ranch/Essais/Refaire la scène de la négociation avec la boucherie")]
        static void RefaireEssaiNegociation()
        {
            if (ApresLePlay(RefaireEssaiNegociation)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConstruireEssaiNegociation();
        }

        static bool ConstruireEssaiNegociation()
        {
            if (!BoucherDeLaNegociation()) { Debug.LogError("Négociation : le boucher n'a pas pu être créé."); return false; }
            if (!TrouverPrefab("VacheDecor")) { Debug.LogError("Négociation : il manque le prefab VacheDecor."); return false; }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // chargés APRÈS NewScene (elle décharge les assets)
            var prefabBoucher = BoucherDeLaNegociation();
            var prefabVache = TrouverPrefab("VacheDecor");
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            ConstruireEnvironnement(m, m.prairie);   // le sol des essais : 100 × 100 m, murs à 48 m

            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);
            ConstruireJoueur(m, reglages, new Vector3(0f, 0.05f, -5f), out _, out var mains, out var interaction);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);
            ConstruireAffichageHeure(temps);
            BrancherClicsInterface();

            Bloc(PrimitiveType.Cube, "Chaussée", null, new Vector3(0f, 0.01f, -6f), new Vector3(90f, 0.02f, 8f), MateriauExistant("RouteEssai", new Color(0.24f, 0.24f, 0.25f)), false);
            Bloc(PrimitiveType.Cube, "Trottoir", null, new Vector3(-2f, 0.06f, 0.5f), new Vector3(14f, 0.12f, 5f), MateriauExistant("TrottoirEssai", new Color(0.62f, 0.6f, 0.56f)));

            // ───── la boucherie, son boucher, son enclos ─────
            var boutique = ConstruireLocalBoucherie(m, new Vector3(0f, 0f, 3f), out _, out var poste);
            var boucher = (GameObject)PrefabUtility.InstantiatePrefab(prefabBoucher, scene);
            boucher.name = "Boucher (Sam Miller)";
            boucher.transform.SetPositionAndRotation(poste.position, poste.rotation);

            var enclosBoucherie = EnclosNego(m, "Enclos de la boucherie", new Vector3(11.3f, 0f, 8f), new Vector2(12f, 9f), 0f, false, null, true);
            var noirPorte = MateriauExistant("PorteSombreEssai", new Color(0.06f, 0.05f, 0.05f));
            Bloc(PrimitiveType.Cube, "Porte des bêtes", boutique, new Vector3(5.1f, 1.1f, 5f), new Vector3(0.12f, 2.2f, 2f), noirPorte, false);
            var porteBetes = Vide("Porte des bêtes (où elles entrent)", boutique, new Vector3(5.6f, 0f, 5f));

            // ───── ton enclos (son ouverture vers la rue ; un abri au fond, d'où sortent les nouvelles bêtes) ─────
            var enclosJoueur = EnclosNego(m, "Ton enclos", new Vector3(18f, 0f, -23f), new Vector2(18f, 14f), 180f, true, "JOHN");

            // ───── la bête modèle (cachée) : la vache de décor, de quoi la viser, sans rien d'autre ─────
            var modele = (GameObject)PrefabUtility.InstantiatePrefab(prefabVache, scene);
            PrefabUtility.UnpackPrefabInstance(modele, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            modele.name = "Bête fictive (modèle)";
            foreach (var c in modele.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var boite = modele.AddComponent<BoxCollider>();
            boite.center = new Vector3(0f, 0.95f, 0.15f);
            boite.size = new Vector3(0.95f, 1.3f, 2.4f);
            var corps = modele.AddComponent<Rigidbody>();
            corps.isKinematic = true;
            corps.useGravity = false;
            var bete = modele.AddComponent<BeteFictive>();
            modele.transform.position = Vector3.zero;
            modele.SetActive(false);

            // ───── le troupeau et la livraison ─────
            var troupeau = new GameObject("Troupeau fictif et livraison").AddComponent<TroupeauFictif>();
            Lier(troupeau, "commercant", boucher.GetComponent<NegociationCommercant>());
            Lier(troupeau, "modele", bete);
            Lier(troupeau, "enclos", enclosJoueur);
            Lier(troupeau, "enclosCommercant", enclosBoucherie);
            Lier(troupeau, "porteBetes", porteBetes);
            Lier(troupeau, "robe", MateriauExistant("RobeBeteJoueur", new Color(0.6f, 0.32f, 0.13f)));
            Lier(troupeau, "tache", MateriauExistant("TacheBeteJoueur", new Color(0.93f, 0.86f, 0.74f)));
            new GameObject("Essai de la négociation").AddComponent<EssaiNegociation>();

            // le sol partout où l'on marche (scene-essai-sol-verifie)
            Physics.SyncTransforms();
            foreach (var p in new[] { new Vector3(0f, 0f, -5f), poste.position, enclosBoucherie.PorteDehors, enclosJoueur.PorteDehors, enclosJoueur.transform.position, porteBetes.position })
                if (!Physics.Raycast(new Vector3(p.x, 5f, p.z), Vector3.down, 20f))
                    Debug.LogWarning($"Négociation : pas de sol en {p} !");

            Directory.CreateDirectory(Path.GetDirectoryName(CheminEssaiNegociation));
            EditorSceneManager.SaveScene(scene, CheminEssaiNegociation);
            Selection.activeGameObject = boucher;
            Debug.Log($"Scène de la négociation : {CheminEssaiNegociation}. Les chiffres (fictifs) : composant « Negociation Commercant » du prefab PnjEssai_{CleBoucherNego}.");
            return true;
        }

        // Un enclos : piquets et deux lisses, une ouverture au milieu du côté -Z (local) ; un abri au fond d'où sortent les nouvelles bêtes ;
        // une enseigne à côté de l'ouverture.
        static EnclosFictif EnclosNego(Materiaux m, string nom, Vector3 position, Vector2 taille, float angle, bool avecAbri, string enseigne, bool contreUnMur = false)
        {
            var enclos = new GameObject(nom).AddComponent<EnclosFictif>();
            var racine = enclos.transform;
            racine.SetPositionAndRotation(position, Quaternion.Euler(0f, angle, 0f));
            enclos.taille = taille;
            var bois = m.cloture ? m.cloture : m.boisSombre;
            float x = taille.x / 2f, z = taille.y / 2f, trou = enclos.ouverture / 2f;
            void Cote(Vector3 a, Vector3 b)
            {
                float longueur = Vector3.Distance(a, b);
                int n = Mathf.Max(1, Mathf.RoundToInt(longueur / 2f));
                for (int i = 0; i <= n; i++) Piquet(racine, bois, Vector3.Lerp(a, b, i / (float)n));
                foreach (float h in new[] { 0.45f, 0.85f })
                    Bloc(PrimitiveType.Cube, "Lisse", racine, (a + b) / 2f + Vector3.up * h,
                        Mathf.Abs(b.x - a.x) > 0.01f ? new Vector3(longueur, 0.08f, 0.05f) : new Vector3(0.05f, 0.08f, longueur), bois);
            }
            Cote(new Vector3(-x, 0f, z), new Vector3(x, 0f, z));
            if (!contreUnMur) Cote(new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z));   // (à gauche, le mur de la boucherie)
            Cote(new Vector3(x, 0f, -z), new Vector3(x, 0f, z));
            Cote(new Vector3(-x, 0f, -z), new Vector3(-trou, 0f, -z));
            Cote(new Vector3(trou, 0f, -z), new Vector3(x, 0f, -z));
            if (avecAbri)
            {
                // fermé, contre le côté du fond, dehors ; sa porte sombre donne dans l'enclos
                var mur = m.murGrange ? m.murGrange : m.boisSombre;
                var toit = m.toitGrange ? m.toitGrange : m.boisSombre;
                Bloc(PrimitiveType.Cube, "Abri", racine, new Vector3(0f, 1.4f, z + 1.5f), new Vector3(6f, 2.8f, 2.8f), mur);
                Bloc(PrimitiveType.Cube, "Abri : toit", racine, new Vector3(0f, 2.95f, z + 1.5f), new Vector3(6.6f, 0.3f, 3.4f), toit);
                Bloc(PrimitiveType.Cube, "Abri : porte", racine, new Vector3(0f, 1.1f, z + 0.08f), new Vector3(2.4f, 2.2f, 0.12f), MateriauExistant("PorteSombreEssai", new Color(0.06f, 0.05f, 0.05f)), false);
                enclos.abri = Vide("Sortie de l'abri", racine, new Vector3(0f, 0f, z - 0.4f));
            }
            if (!string.IsNullOrEmpty(enseigne))
            {
                var pancarte = Vide("Enseigne", racine, new Vector3(trou + 2.2f, 0f, -z - 0.3f));
                Bloc(PrimitiveType.Cube, "Poteau gauche", pancarte, new Vector3(-1.5f, 0.9f, 0.06f), new Vector3(0.12f, 1.8f, 0.12f), bois);
                Bloc(PrimitiveType.Cube, "Poteau droit", pancarte, new Vector3(1.5f, 0.9f, 0.06f), new Vector3(0.12f, 1.8f, 0.12f), bois);
                Bloc(PrimitiveType.Cube, "Planche", pancarte, new Vector3(0f, 1.75f, 0f), new Vector3(3.4f, 0.95f, 0.08f), m.boisSombre);
                TexteNego(pancarte, "Nom", enseigne, new Vector3(0f, 1.75f, -0.06f), enseigne.Contains("\n") ? 2.6f : 3.6f, new Color(0.97f, 0.9f, 0.7f), 3.2f);
            }
            return enclos;
        }

        // Un texte peint sur une planche (lu depuis le côté -Z).
        static TextMeshPro TexteNego(Transform parent, string nom, string contenu, Vector3 position, float taille, Color couleur, float largeur)
        {
            var t = new GameObject(nom).AddComponent<TextMeshPro>();
            t.transform.SetParent(parent, false);
            t.transform.localPosition = position;
            t.text = contenu;
            if (StyleRanch.Titre) t.font = StyleRanch.Titre;
            t.fontSize = taille;
            t.alignment = TextAlignmentOptions.Center;
            t.color = couleur;
            t.enableWordWrapping = false;
            t.rectTransform.sizeDelta = new Vector2(largeur, 0.9f);
            return t;
        }

        // ───── Le boucher et son dialogue ─────

        // Sam Miller, le même que dans l'essai de la boucherie (sa fiche copiée), avec SON dialogue et ses chiffres (NegociationCommercant) ; créé
        // s'il manque, jamais retouché ensuite.
        static GameObject BoucherDeLaNegociation()
        {
            string cheminPrefab = $"Assets/Ranch/Prefabs/NPC/PnjEssai_{CleBoucherNego}.prefab";
            var deja = AssetDatabase.LoadAssetAtPath<GameObject>(cheminPrefab);
            var g = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminDialogueNegociation);
            if (deja && g && deja.GetComponent<NegociationCommercant>()) return deja;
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
            if (!prefab || prefab.GetComponent<NegociationCommercant>()) return prefab;
            var ouvert = PrefabUtility.LoadPrefabContents(cheminPrefab);
            try
            {
                ouvert.AddComponent<NegociationCommercant>();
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
            g.Debut.suivante = selon.id;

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
            Choix(attend, "Elles arrivent.", fin);
            affaires.suivante = autre.id;

            void Cas(string valeur, GrapheDialogue.Carte carte) => selon.choix.Add(new GrapheDialogue.Choix { texte = valeur, suivante = carte.id });
            Cas("libre", libre);
            Cas("attend", attend);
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

        void OnGUI()
        {
            if (!Application.isPlaying) { EditorGUILayout.HelpBox("Lance « TOUT LANCER : négocier avec la boucherie » : l'état s'affiche ici pendant le Play.", MessageType.Info); return; }
            var troupeau = TroupeauFictif.Instance;
            var c = troupeau ? troupeau.Commercant : null;
            if (!c) { EditorGUILayout.HelpBox("Pas de commerçant qui négocie dans cette scène.", MessageType.Warning); return; }

            EditorGUILayout.LabelField($"{c.Nom} : {NegociationCommercant.NomsNiveaux[c.Niveau]}", EditorStyles.boldLabel);
            EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(false, 18f), c.PlaceSurLaBarre, $"{c.Points:0.#} / {c.PointsMax:0.#} bonnes négociations");
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Passer à :", GUILayout.Width(70f));
            for (int i = 0; i < NegociationCommercant.NomsNiveaux.Length; i++)
                if (GUILayout.Button(NegociationCommercant.NomsNiveaux[i])) c.EssaiNiveau(i);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();
            var n = c.EnCours;
            if (c.ALivrer != null)
                EditorGUILayout.LabelField($"À LIVRER : {c.ALivrer.livrees} / {c.ALivrer.offre.nombre} bêtes à {c.ALivrer.offre.prix} $, encore {c.SecondesRestantes:0} s", EditorStyles.boldLabel);
            else if (n != null && n.Fin == Negociation.Issue.EnCours)
            {
                EditorGUILayout.LabelField($"IL NÉGOCIE : patience {n.Patience}, {n.Refus} refus", EditorStyles.boldLabel);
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
            if (GUILayout.Button("+3 bêtes prêtes")) troupeau.EssaiAjouter(3);
            EditorGUILayout.EndHorizontal();
            var essai = EssaiNegociation.Instance;
            if (essai)
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label($"Vitesse : ×{essai.Vitesse:0.#}", GUILayout.Width(90f));
                foreach (float v in new[] { 1f, 3f, 6f }) if (GUILayout.Button($"×{v:0}")) essai.ChangerVitesse(v);
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.LabelField("Journal : Logs/Tests/negociation_boucherie.txt", EditorStyles.miniLabel);
        }
    }
}
