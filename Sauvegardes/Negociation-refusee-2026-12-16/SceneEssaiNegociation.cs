using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA SCÈNE D'ESSAI « NÉGOCIER AVEC LA BOUCHERIE » (2026-12-16, Benjamin : « tu peux en créer une autre scène, tu mets des bêtes fictives, et
    // on voit comment ça marche en jeu » ; Docs/NegociationBoucherie.md). Assets/Ranch/Scenes/Essais/NegociationBoucherie.unity (générée : rien
    // de Benjamin dedans), sur le sol des essais (100 × 100 m, tout dans ±45 m) :
    //  - au nord de la rue, la BOUCHERIE (Sam Miller au comptoir), le tableau des fournisseurs sur sa façade, son enclos à droite ;
    //  - au sud-ouest, le RANCH DES HILL : 24 bêtes noires, un homme des Hill qui livre chaque semaine ;
    //  - au sud-est, TON ENCLOS : 4 bêtes brunes et 2 veaux ; au sud, le MARCHÉ : 4 bêtes à vendre ; John dans la rue.
    // L'ancienne scène de la boucherie (SceneEssaiBoucherie) n'est pas touchée : on reprend seulement son local.
    public static partial class ConstructeurScene
    {
        const string CheminEssaiNegociation = "Assets/Ranch/Scenes/Essais/NegociationBoucherie.unity";
        const string CheminDialogueNegociation = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/NegociationBoucher.asset";
        const string CleBoucherNego = "SamMillerNego";

        [OutilRanch("Ranch/Essais/TOUT LANCER : négocier avec la boucherie")]
        static void ToutLancerNegociation()
        {
            if (ApresLePlay(ToutLancerNegociation)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(CheminEssaiNegociation)) EditorSceneManager.OpenScene(CheminEssaiNegociation);
            if ((!File.Exists(CheminEssaiNegociation) || !Object.FindAnyObjectByType<NegociationBoucherie>()) && !ConstruireEssaiNegociation()) return;
            FenetreNegociation.Ouvrir();
            Debug.Log("Ranch : négocier avec la boucherie : Play. Les Hill (bêtes noires, sud-ouest) livrent la boucherie ; parle au boucher dans sa boutique. " +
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
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(CheminHommeHillNego)) CreerHillAPied();
            if (!TrouverPrefab("VacheDecor") || !AssetDatabase.LoadAssetAtPath<GameObject>(CheminHommeHillNego))
            {
                Debug.LogError("Négociation : il manque un prefab (VacheDecor ou PnjEssai_CodyHill).");
                return false;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // chargés APRÈS NewScene (elle décharge les assets)
            var prefabBoucher = BoucherDeLaNegociation();
            var prefabHill = AssetDatabase.LoadAssetAtPath<GameObject>(CheminHommeHillNego);
            var prefabVache = TrouverPrefab("VacheDecor");
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            ConstruireEnvironnement(m, m.prairie);   // le sol des essais : 100 × 100 m, murs à 48 m

            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);
            ConstruireJoueur(m, reglages, new Vector3(0f, 0.05f, -10f), out _, out var mains, out var interaction);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);
            ConstruireAffichageHeure(temps);
            BrancherClicsInterface();

            Bloc(PrimitiveType.Cube, "Chaussée", null, new Vector3(0f, 0.01f, -6f), new Vector3(90f, 0.02f, 8f), MateriauExistant("RouteEssai", new Color(0.24f, 0.24f, 0.25f)), false);
            Bloc(PrimitiveType.Cube, "Trottoir", null, new Vector3(-2f, 0.06f, 0.5f), new Vector3(14f, 0.12f, 5f), MateriauExistant("TrottoirEssai", new Color(0.62f, 0.6f, 0.56f)));

            // ───── la boucherie, son boucher, son enclos et le tableau des fournisseurs ─────
            var boutique = ConstruireLocalBoucherie(m, new Vector3(0f, 0f, 3f), out _, out var poste);
            var boucher = (GameObject)PrefabUtility.InstantiatePrefab(prefabBoucher, scene);
            boucher.name = "Boucher (Sam Miller)";
            boucher.transform.SetPositionAndRotation(poste.position, poste.rotation);

            var enclosBoucherie = EnclosNego(m, "Enclos de la boucherie", new Vector3(11.3f, 0f, 8f), new Vector2(12f, 9f), 0f, false, null, true);
            var noirPorte = MateriauExistant("PorteSombreEssai", new Color(0.06f, 0.05f, 0.05f));
            Bloc(PrimitiveType.Cube, "Porte des bêtes", boutique, new Vector3(5.1f, 1.1f, 5f), new Vector3(0.12f, 2.2f, 2f), noirPorte, false);
            var porteBetes = Vide("Porte des bêtes (où elles entrent)", boutique, new Vector3(5.6f, 0f, 5f));

            var tableau = new GameObject("Tableau des fournisseurs").AddComponent<ArdoiseFournisseurs>();
            tableau.transform.SetParent(boutique, false);
            tableau.transform.localPosition = new Vector3(3.05f, 1.75f, -0.2f);
            Bloc(PrimitiveType.Cube, "Cadre", tableau.transform, new Vector3(0f, 0f, 0.02f), new Vector3(3.5f, 2.3f, 0.06f), m.boisSombre, false);
            Bloc(PrimitiveType.Cube, "Planche", tableau.transform, Vector3.zero, new Vector3(3.3f, 2.1f, 0.08f), MateriauExistant("TableauFournisseurs", StyleRanch.CremeClair), false);
            Lier(tableau, "ligneHill", TexteNego(tableau.transform, "Hill", "HILL", new Vector3(0f, -0.42f, -0.06f), 2f, new Color(0.1f, 0.09f, 0.09f), 3.1f));
            Lier(tableau, "ligneJoueur", TexteNego(tableau.transform, "John", "JOHN", new Vector3(0f, -0.76f, -0.06f), 2f, new Color(0.55f, 0.28f, 0.1f), 3.1f));

            // ───── le ranch des Hill, ton enclos, le marché (leurs ouvertures vers la rue) ─────
            var enclosHill = EnclosNego(m, "Ranch des Hill", new Vector3(-31f, 0f, -27f), new Vector2(20f, 14f), 180f, true, "HILL RANCH");
            var enclosJoueur = EnclosNego(m, "Ton enclos", new Vector3(30f, 0f, -27f), new Vector2(18f, 14f), 180f, false, "JOHN");
            var enclosMarche = EnclosNego(m, "Marché aux bêtes", new Vector3(4f, 0f, -29f), new Vector2(11f, 9f), 180f, true, "MARCHÉ AUX BÊTES\n$");

            // ───── l'homme des Hill ─────
            var chezLui = Vide("Place de l'homme des Hill", null, new Vector3(-27f, 0.05f, -17f));
            var chezLeBoucher = Vide("Place de l'homme des Hill à la boucherie", null, new Vector3(14.8f, 0.05f, 1.4f));
            chezLeBoucher.rotation = Quaternion.LookRotation(Vector3.left);
            var homme = (GameObject)PrefabUtility.InstantiatePrefab(prefabHill, scene);
            homme.name = "Homme des Hill (Cody Hill)";
            homme.transform.SetPositionAndRotation(chezLui.position, chezLui.rotation);
            var convoi = homme.AddComponent<ConvoiDesHill>();
            Lier(convoi, "chezLui", chezLui);
            Lier(convoi, "chezLeBoucher", chezLeBoucher);
            var route = new[] { Vide("Route des Hill 1", null, new Vector3(-22f, 0.05f, -6f)), Vide("Route des Hill 2", null, new Vector3(6f, 0.05f, -4.5f)) };
            Regler(convoi, "route", p =>
            {
                p.arraySize = route.Length;
                for (int i = 0; i < route.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = route[i];
            });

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

            // ───── la négociation ─────
            var nego = new GameObject("Négociation avec la boucherie").AddComponent<NegociationBoucherie>();
            Lier(nego, "modele", bete);
            Lier(nego, "enclosBoucherie", enclosBoucherie);
            Lier(nego, "enclosHill", enclosHill);
            Lier(nego, "enclosJoueur", enclosJoueur);
            Lier(nego, "enclosMarche", enclosMarche);
            Lier(nego, "porteBetes", porteBetes);
            Lier(nego, "convoi", convoi);
            Lier(nego, "enseigneMarche", enclosMarche.GetComponentInChildren<TextMeshPro>());
            Lier(nego, "robeHill", MateriauExistant("RobeBeteHill", new Color(0.07f, 0.065f, 0.065f)));
            Lier(nego, "tacheHill", MateriauExistant("TacheBeteHill", new Color(0.13f, 0.12f, 0.12f)));
            Lier(nego, "robeJoueur", MateriauExistant("RobeBeteJoueur", new Color(0.6f, 0.32f, 0.13f)));
            Lier(nego, "tacheJoueur", MateriauExistant("TacheBeteJoueur", new Color(0.93f, 0.86f, 0.74f)));
            new GameObject("Essai de la négociation").AddComponent<EssaiNegociation>();

            // le sol partout où l'on marche (scene-essai-sol-verifie)
            Physics.SyncTransforms();
            foreach (var p in new[] { new Vector3(0f, 0f, -10f), chezLui.position, chezLeBoucher.position, route[0].position, route[1].position,
                         enclosBoucherie.PorteDehors, enclosHill.PorteDehors, enclosJoueur.PorteDehors, enclosMarche.PorteDehors, porteBetes.position })
                if (!Physics.Raycast(new Vector3(p.x, 5f, p.z), Vector3.down, 20f))
                    Debug.LogWarning($"Négociation : pas de sol en {p} !");

            Directory.CreateDirectory(Path.GetDirectoryName(CheminEssaiNegociation));
            EditorSceneManager.SaveScene(scene, CheminEssaiNegociation);
            Selection.activeGameObject = nego.gameObject;
            Debug.Log($"Scène de la négociation : {CheminEssaiNegociation}. Les chiffres (fictifs) : objet « {nego.name} », inspecteur.");
            return true;
        }

        const string CheminHommeHillNego = "Assets/Ranch/Prefabs/NPC/PnjEssai_CodyHill.prefab";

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

        // Sam Miller, le même que dans l'essai de la boucherie (sa fiche copiée), avec SON dialogue de négociation ; créé s'il manque, jamais
        // retouché ensuite.
        static GameObject BoucherDeLaNegociation()
        {
            string cheminPrefab = $"Assets/Ranch/Prefabs/NPC/PnjEssai_{CleBoucherNego}.prefab";
            var deja = AssetDatabase.LoadAssetAtPath<GameObject>(cheminPrefab);
            var g = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminDialogueNegociation);
            if (deja && g) return deja;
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
            return PrefabDeMarchand(cheminPrefab, $"PnjEssai_{CleBoucherNego}", fiche, "Sam Miller (négociation)", contenu => null);
        }

        static GrapheDialogue CreerDialogueNegociation()
        {
            var g = ScriptableObject.CreateInstance<GrapheDialogue>();
            g.titre = "NegociationBoucher";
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

            var fin = g.Ajouter(GrapheDialogue.TypeCarte.Fin, new Vector2(2700f, 300f));
            var selon = g.Ajouter(GrapheDialogue.TypeCarte.Selon, new Vector2(300f, 300f));
            selon.selon = "nego_etat";
            g.Debut.suivante = selon.id;

            // combien, puis à quel prix, puis sa réponse
            var combien = Replique("Combien de bêtes par semaine ?", 900f, 300f);
            var prix = Replique("@NegoQuantite bêtes par semaine. À quel prix ? Les Hill me les vendent @NegoPrixHill $.", 1500f, 300f);
            foreach (int q in new[] { 2, 4, 6, 8, 10 })
            {
                var faire = Faire("nego_quantite", 1200f, q * 80f, q.ToString());
                faire.suivante = prix.id;
                Choix(combien, q == 10 ? "10 bêtes. Tout ce qu'il vous faut." : $"{q} bêtes.", faire);
            }
            Choix(combien, "Laissez tomber.", fin);
            var si = g.Ajouter(GrapheDialogue.TypeCarte.Si, new Vector2(2100f, 300f));
            si.lignes.Add(new GrapheDialogue.Ligne { fonction = "nego_accepte" });
            for (int i = 1; i <= 4; i++)
            {
                var faire = Faire("nego_prix", 1800f, i * 110f, i.ToString());
                faire.suivante = si.id;
                Choix(prix, $"@NegoPrix{i} $ la bête.", faire);
            }
            Choix(prix, "Je change la quantité.", combien);

            var oui = Replique("@NegoQuantite bêtes par semaine, à @NegoPrix $. Ça me va. Mais si tu me plantes, je retourne chez les Hill.", 2400f, 150f);
            si.suivante = oui.id;
            var conclure = Faire("nego_conclure", 2550f, 100f);
            conclure.suivante = fin.id;
            Choix(oui, "Marché conclu.", conclure);
            Choix(oui, "Attendez, je réfléchis.", combien);
            var non = Replique("À @NegoPrix $, il m'en faut au moins @NegoMinimum par semaine. Sinon je garde les Hill.", 2400f, 450f);
            si.sinon = non.id;
            Choix(non, "Je change la quantité.", combien);
            Choix(non, "Je change le prix.", prix);
            Choix(non, "Tant pis.", fin);

            // selon où en est le contrat
            void Cas(string valeur, GrapheDialogue.Carte carte) => selon.choix.Add(new GrapheDialogue.Choix { texte = valeur, suivante = carte.id });
            var hill = Replique("Les Hill me livrent @NegoPartHill bêtes par semaine, à @NegoPrixHill $ la bête. Qu'est-ce que tu veux ?", 600f, 100f);
            Choix(hill, "Je peux vous livrer, moi.", combien);
            Choix(hill, "Rien, merci.", fin);
            Cas("hill", hill);
            var doit = Replique("Il me manque encore @NegoReste sur ce que tu m'as promis cette semaine.", 600f, 500f);
            Choix(doit, "Ça arrive.", fin);
            Cas("doit", doit);
            var tenu = Replique("Le compte est bon. Les Hill m'en livrent encore @NegoPartHill par semaine.", 600f, 700f);
            Choix(tenu, "Je peux vous en livrer plus.", combien);
            Choix(tenu, "À la semaine prochaine.", fin);
            Cas("tenu", tenu);
            var tout = Replique("Toutes mes bêtes viennent de chez toi, maintenant. Je n'ai plus besoin des Hill.", 600f, 900f);
            var garder = Faire("nego_quantite", 1200f, 900f, "10");
            garder.suivante = prix.id;
            Choix(tout, "J'aimerais revoir le prix.", garder);
            Choix(tout, "À la semaine prochaine.", fin);
            Cas("tout", tout);
            var fache = Replique("Tu m'avais promis des bêtes, je ne les ai pas eues. Les Hill, eux, ils livrent.", 600f, 1100f);
            Choix(fache, "Je comprends.", fin);
            Cas("fache", fache);
            selon.sinon = hill.id;

            AssetDatabase.CreateAsset(g, CheminDialogueNegociation);
            RangerDialogue(g);
            AssetDatabase.SaveAssets();
            ExportYarn.Ecrire(g);
            Debug.Log($"Ranch : dialogue de la négociation créé : {CheminDialogueNegociation} (Ranch > Dialogues).");
            return g;
        }
    }

    // L'ÉTAT EN DIRECT de la négociation (méthode de debug) : pour Benjamin et Claude, jamais pour le joueur (lui voit le tableau, les files de
    // bêtes et l'enclos).
    public class FenetreNegociation : EditorWindow
    {
        [OutilRanch("Ranch/Essais/Négocier avec la boucherie, en direct")]
        public static void Ouvrir() => GetWindow<FenetreNegociation>("Négocier : en direct");

        void OnInspectorUpdate() => Repaint();

        void OnGUI()
        {
            if (!Application.isPlaying) { EditorGUILayout.HelpBox("Lance « TOUT LANCER : négocier avec la boucherie » : l'état s'affiche ici pendant le Play.", MessageType.Info); return; }
            var n = NegociationBoucherie.Instance;
            if (!n) { EditorGUILayout.HelpBox("Pas de négociation dans cette scène.", MessageType.Warning); return; }

            EditorGUILayout.LabelField($"Semaine {n.Semaine}   ·   fin dans {n.SecondesRestantes:0} s", EditorStyles.boldLabel);
            Barre($"Les Hill : {n.PartHill} / {n.Besoin} bêtes par semaine, à {n.PrixHill} $", (float)n.PartHill / n.Besoin);
            Barre(n.Promis > 0 ? $"Toi : {n.Promis} / {n.Besoin} bêtes par semaine, à {n.PrixConvenu} $" : "Toi : rien", (float)n.Promis / n.Besoin);
            if (n.Promis > 0) EditorGUILayout.LabelField($"Promesse : {n.Livrees} / {n.Promis} livrées cette semaine{(n.Reste == 0 ? " : TENUE" : "")}");
            if (n.PromisEnsuite > 0) EditorGUILayout.LabelField($"La semaine prochaine : {n.PromisEnsuite} bêtes, à {n.PrixEnsuite} $");
            if (n.Fache) EditorGUILayout.HelpBox("Promesse ratée : le boucher ne négocie plus cette semaine.", MessageType.Warning);
            EditorGUILayout.LabelField($"Confiance : {n.SemainesTenues} semaine(s) tenue(s)");
            EditorGUILayout.LabelField($"Chez toi : {n.Compter(BeteFictive.Maitre.Joueur, false)} bêtes prêtes, {n.Compter(BeteFictive.Maitre.Joueur, true)} veaux   ·   {Argent.Solde} $");

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Ce que le boucher accepte (au moins … bêtes par semaine)", EditorStyles.boldLabel);
            for (int i = 0; i < n.NombrePrix; i++) EditorGUILayout.LabelField($"à {n.PrixPropose(i)} $ : {n.MinimumPour(i)}");

            if (n.Convoi)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"Homme des Hill : {n.Convoi.Etat}");
                if (GUILayout.Button("Voir", GUILayout.Width(50f)))
                {
                    Selection.activeTransform = n.Convoi.transform;
                    if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.FrameSelected();
                }
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Essai", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Finir la semaine")) n.FinirSemaineMaintenant();
            if (GUILayout.Button("+2 bêtes chez toi")) n.EssaiDonnerBetes(2);
            if (GUILayout.Button("+1 000 $")) Argent.Ajouter(1000);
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

        static void Barre(string texte, float part) => EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(false, 18f), part, texte);
    }
}
