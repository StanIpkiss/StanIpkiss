using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA SCÈNE D'ESSAI DU VOL DE BÊTES (2026-11-25, Benjamin : « on commence à tester avec une scène pour voir comment ça se passe ? ») :
    // Assets/Ranch/Scenes/Essais/VolDeBetes.unity : la maison, un pâturage de 12 places avec 8 vaches, John devant la maison ; la nuit, deux hommes des
    // Hill arrivent en pick-up avec une remorque (VolDeBetes). Le vol part tout seul ; état et boutons sur « Essai du vol » ; journal
    // Logs/Tests/vol_betes.txt.
    public static partial class ConstructeurScene
    {
        const string CheminEssaiVol = "Assets/Ranch/Scenes/Essais/VolDeBetes.unity";

        [OutilRanch("Ranch/Essais/TOUT LANCER : le vol de bêtes")]
        static void ToutLancerVol()
        {
            if (ApresLePlay(ToutLancerVol)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(CheminEssaiVol)) EditorSceneManager.OpenScene(CheminEssaiVol);
            else ConstruireEssaiVol();
            // une scène faite avant les dialogues (2026-11-25) : refaite
            var homme = Object.FindAnyObjectByType<HommeDeMain>(FindObjectsInactive.Include);
            if (homme && !homme.GetComponent<DialoguePnj>()) ConstruireEssaiVol();
            var essai = Object.FindAnyObjectByType<EssaiVolDeBetes>();
            if (!essai) return;
            Selection.activeGameObject = essai.gameObject;
            EditorApplication.EnterPlaymode();
        }

        [OutilRanch("Ranch/Essais/Refaire la scène d'essai du vol de bêtes")]
        static void RefaireEssaiVol()
        {
            if (ApresLePlay(RefaireEssaiVol)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConstruireEssaiVol();
        }

        static void ConstruireEssaiVol()
        {
            var pickUpPrefab = TrouverPrefab("PickUp4x4");
            var remorquePrefab = TrouverPrefab("Remorque");
            var vachePrefab = TrouverPrefab("Vache");
            var paturagePrefab = TrouverPrefab(NomPrefabTerrain(3));
            var corpsPnj = AssetDatabase.LoadAssetAtPath<GameObject>(CheminCorpsPnj);
            if (!pickUpPrefab || !remorquePrefab || !vachePrefab || !paturagePrefab || !corpsPnj)
            {
                Debug.LogError("Essai du vol : il manque un prefab (PickUp4x4, Remorque, Vache, TerrainNiveau3 ou PnjModulaire).");
                return;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var graphe = DialogueDuVol(out var projet);
            // chargés APRÈS NewScene (elle décharge les assets)
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            ConstruireEnvironnement(m, m.prairie, false);
            Bloc(PrimitiveType.Plane, "Sol", null, Vector3.zero, new Vector3(16f, 1f, 14f), m.prairie);
            var limites = new GameObject("Limites").transform;
            MurInvisible(limites, new Vector3(0f, 2f, 68f), new Vector3(156f, 4f, 1f));
            MurInvisible(limites, new Vector3(0f, 2f, -68f), new Vector3(156f, 4f, 1f));
            MurInvisible(limites, new Vector3(78f, 2f, 0f), new Vector3(1f, 4f, 136f));
            MurInvisible(limites, new Vector3(-78f, 2f, 0f), new Vector3(1f, 4f, 136f));

            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);
            ConstruireJoueur(m, reglages, new Vector3(0f, 0.05f, 24f), out _, out var mains, out var interaction);
            mains.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);
            BrancherClicsInterface();

            var maison = TrouverPrefab("MaisonDepart");
            if (maison)
            {
                var objet = (GameObject)PrefabUtility.InstantiatePrefab(maison, scene);
                objet.transform.SetPositionAndRotation(new Vector3(0f, 0f, 34f), Quaternion.LookRotation(Vector3.back));
                // (son PC n'est branché sur rien dans cette scène : il ne sert pas)
                foreach (var pc in objet.GetComponentsInChildren<PosteDeGestion>(true)) Object.DestroyImmediate(pc);
                var lit = objet.GetComponentInChildren<Lit>(true);
                if (lit) BrancherLit(lit, temps, ConstruireMenuBilan(reglages));
            }

            // le pâturage : sa barrière au sud
            var terrain = (GameObject)PrefabUtility.InstantiatePrefab(paturagePrefab, scene);
            terrain.transform.SetPositionAndRotation(new Vector3(0f, 0f, 4f), Quaternion.identity);
            var paturage = terrain.GetComponent<Paturage>();
            for (int i = 0; i < 8; i++)
            {
                var vache = (GameObject)PrefabUtility.InstantiatePrefab(vachePrefab, scene);
                vache.transform.SetPositionAndRotation(terrain.transform.TransformPoint(new Vector3(-7.5f + (i % 4) * 5f, 0f, i < 4 ? 1f : 5f)), Quaternion.Euler(0f, 47f * i, 0f));
                var bovin = vache.GetComponent<Bovin>();
                if (bovin) Lier(bovin, "paturage", paturage);
            }

            // leur chemin : ils arrivent de l'est, s'arrêtent le long de la barrière, repartent par l'ouest et le sud
            var racine = new GameObject("Vol des Hill").transform;
            Transform[] Chemin(string nom, params Vector3[] points)
            {
                var parent = Vide(nom, racine, Vector3.zero);
                var liste = new Transform[points.Length];
                for (int i = 0; i < points.Length; i++) liste[i] = Vide($"{i}", parent, points[i]);
                return liste;
            }
            var depart0 = new Vector3(70f, 0f, -44f);
            var arrivee = Chemin("Arrivee", new Vector3(45f, 0f, -28f), new Vector3(24f, 0f, -14f), new Vector3(12f, 0f, -12.5f), new Vector3(-5f, 0f, -12.5f));
            var depart = Chemin("Depart", new Vector3(-20f, 0f, -14f), new Vector3(-34f, 0f, -24f), new Vector3(-30f, 0f, -42f), new Vector3(-8f, 0f, -50f), new Vector3(30f, 0f, -50f), new Vector3(68f, 0f, -50f));

            // le pick-up et sa remorque
            var pickUp = (GameObject)PrefabUtility.InstantiatePrefab(pickUpPrefab, scene);
            pickUp.name = "Pick-up des Hill";
            pickUp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var boitePickUp = BoiteVitrine(pickUp);
            var remorque = (GameObject)PrefabUtility.InstantiatePrefab(remorquePrefab, scene);
            remorque.name = "Remorque des Hill";
            var boiteRemorque = BoiteVitrine(remorque);
            // l'avant du timon juste derrière le pare-chocs arrière
            remorque.transform.position = new Vector3(0f, 0f, boitePickUp.min.z - boiteRemorque.max.z + remorque.transform.position.z + 0.1f);
            remorque.transform.SetParent(pickUp.transform, true);
            Vector3 sens = arrivee[0].position - depart0;
            sens.y = 0f;
            pickUp.transform.SetPositionAndRotation(depart0, Quaternion.LookRotation(sens));
            pickUp.AddComponent<VehiculeEnVitrine>();   // le joueur ne monte pas dedans

            // les deux hommes
            var chargeur = HommeDesHill("Homme des Hill", null, depart0 + new Vector3(3f, 0f, 3f), corpsPnj, projet, graphe.Titre);
            var guetteur = HommeDesHill("Homme des Hill", null, depart0 + new Vector3(3f, 0f, 5f), corpsPnj, projet, graphe.Titre);

            var vol = racine.gameObject.AddComponent<VolDeBetes>();
            Lier(vol, "pickUp", pickUp.GetComponent<VehiculeAMoteur>());
            Lier(vol, "remorque", remorque.GetComponent<Remorque>());
            Lier(vol, "chargeur", chargeur);
            Lier(vol, "guetteur", guetteur);
            Lier(vol, "cible", paturage);
            LierListe(vol, "arrivee", arrivee);
            LierListe(vol, "depart", depart);

            var essai = new GameObject("Essai du vol").AddComponent<EssaiVolDeBetes>();
            Lier(essai, "vol", vol);

            Directory.CreateDirectory(Path.GetDirectoryName(CheminEssaiVol));
            EditorSceneManager.SaveScene(scene, CheminEssaiVol);
            Selection.activeGameObject = essai.gameObject;
            Debug.Log($"Scène d'essai du vol de bêtes : {CheminEssaiVol}.");
        }

        // ───── Le dialogue des hommes des Hill (prototype : Benjamin le réécrit dans Ranch > Dialogues, « Systèmes ») : créé SEULEMENT s'il
        // n'existe pas, jamais retouché ensuite. ─────
        const string CheminDialogueVol = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/VolHill.asset";

        static GrapheDialogue DialogueDuVol(out Yarn.Unity.YarnProject projet)
        {
            projet = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(CheminProjetDialogues);
            var g = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminDialogueVol);
            if (g) return g;
            g = NouveauDialogueVol();
            if (projet) g.projet = projet;
            AssetDatabase.CreateAsset(g, CheminDialogueVol);
            RangerDialogue(g);
            AssetDatabase.SaveAssets();
            ExportYarn.Ecrire(g);
            return g;
        }

        static GrapheDialogue NouveauDialogueVol()
        {
            var g = ScriptableObject.CreateInstance<GrapheDialogue>();
            g.titre = "VolHill";
            var debut = g.Debut;
            GrapheDialogue.Carte Replique(string texte, float x, float y)
            {
                var c = g.Ajouter(GrapheDialogue.TypeCarte.Replique, new Vector2(x, y));
                c.texte = texte;
                return c;
            }
            GrapheDialogue.Carte Carte(GrapheDialogue.TypeCarte type, string fonction, float x, float y)
            {
                var c = g.Ajouter(type, new Vector2(x, y));
                if (fonction != null) c.lignes.Add(new GrapheDialogue.Ligne { fonction = fonction });
                return c;
            }
            GrapheDialogue.Carte Fin(float x, float y) => Carte(GrapheDialogue.TypeCarte.Fin, null, x, y);

            var si = Carte(GrapheDialogue.TypeCarte.Si, "vol_en_cours", 300f, 300f);
            debut.suivante = si.id;

            var menace = Replique("Rentre chez toi. Les Hill se servent, c'est tout.", 600f, 300f);
            si.suivante = menace.id;

            var battre = Carte(GrapheDialogue.TypeCarte.Faire, "voleurs_se_battent", 900f, 100f);
            menace.choix.Add(new GrapheDialogue.Choix { texte = "Lâchez mes bêtes. Tout de suite.", suivante = battre.id });
            var viens = Replique("Viens donc nous le dire de plus près.", 1200f, 100f);
            battre.suivante = viens.id;
            viens.suivante = Fin(1500f, 100f).id;

            var payer = Carte(GrapheDialogue.TypeCarte.Faire, "payer_voleurs", 900f, 300f);
            menace.choix.Add(new GrapheDialogue.Choix { texte = "Tenez, @PrixVol, et partez.", suivante = payer.id });
            var merci = Replique("Tu vois, quand tu veux. On te rend tes bêtes.", 1200f, 300f);
            payer.suivante = merci.id;
            merci.suivante = Fin(1500f, 300f).id;

            var laisser = Carte(GrapheDialogue.TypeCarte.Faire, "laisser_faire_voleurs", 900f, 500f);
            menace.choix.Add(new GrapheDialogue.Choix { texte = "Prenez-les et allez-vous-en.", suivante = laisser.id });
            var sage = Replique("Voilà quelqu'un de raisonnable.", 1200f, 500f);
            laisser.suivante = sage.id;
            sage.suivante = Fin(1500f, 500f).id;

            var apres = Replique("On n'a plus rien à se dire.", 600f, 700f);
            si.sinon = apres.id;
            apres.suivante = Fin(900f, 700f).id;
            return g;
        }
    }
}
