using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA SCÈNE DU VOL COMPLET (2026-11-25, Benjamin : « ne fais pas les essais sur la carte principale, ça plante ; un bouton pour l'appliquer sur
    // une scène séparée ») : Assets/Ranch/Scenes/Essais/VolComplet.unity, petite et légère : une boucle de route, la maison et son lit, un
    // pâturage et 8 vaches, un employé, John loin de là. Le même système que la carte (VolsDesHill). La carte n'est jamais ouverte.
    public static partial class ConstructeurScene
    {
        const string CheminEssaiVolComplet = "Assets/Ranch/Scenes/Essais/VolComplet.unity";

        [OutilRanch("Ranch/Essais/TOUT LANCER : le vol complet (route, employé, message)")]
        static void ToutLancerVolComplet()
        {
            if (ApresLePlay(ToutLancerVolComplet)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!CreerPrefabVol()) return;
            if (File.Exists(CheminEssaiVolComplet)) EditorSceneManager.OpenScene(CheminEssaiVolComplet);
            else ConstruireEssaiVolComplet();
            var vols = Object.FindAnyObjectByType<VolsDesHill>();
            if (!vols) return;
            RegerEssaiSaisie(false);
            Selection.activeGameObject = vols.gameObject;
            EditorApplication.EnterPlaymode();
        }

        // (2026-11-29 : les saisies de la banque) la même scène, la dette en plus : les Hill viennent SAISIR la bête la plus chère ; sa
        // valeur est retirée de la dette s'ils partent avec. [F8] > Missions : « Semaine suivante sans payer », « Saisie maintenant ».
        [OutilRanch("Ranch/Essais/TOUT LANCER : la saisie des Hill (dette pas payée)")]
        static void ToutLancerSaisie()
        {
            if (ApresLePlay(ToutLancerSaisie)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!CreerPrefabVol()) return;
            if (File.Exists(CheminEssaiVolComplet)) EditorSceneManager.OpenScene(CheminEssaiVolComplet);
            else ConstruireEssaiVolComplet();
            var vols = Object.FindAnyObjectByType<VolsDesHill>();
            if (!vols) return;
            RegerEssaiSaisie(true);
            Selection.activeGameObject = vols.gameObject;
            Debug.Log("Ranch : essai de la saisie : Play. Les Hill viennent saisir la bête la plus chère au bout de 6 s ; partie avec eux, sa valeur est retirée de la dette (console, [F8] > Missions).");
            EditorApplication.EnterPlaymode();
        }

        // La dette dans la scène (pour la saisie) et le choix vol / saisie de l'essai ; la scène enregistrée si elle a changé.
        static void RegerEssaiSaisie(bool saisie)
        {
            bool change = false;
            if (saisie && !Object.FindAnyObjectByType<Dette>()) { new GameObject("Dette envers les Hill").AddComponent<Dette>(); change = true; }
            var essai = Object.FindAnyObjectByType<EssaiVolComplet>();
            if (essai)
            {
                var so = new SerializedObject(essai);
                var p = so.FindProperty("saisie");
                if (p != null && p.boolValue != saisie) { p.boolValue = saisie; so.ApplyModifiedPropertiesWithoutUndo(); change = true; }
            }
            if (change) EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }

        [OutilRanch("Ranch/Essais/Refaire la scène du vol complet")]
        static void RefaireEssaiVolComplet()
        {
            if (ApresLePlay(RefaireEssaiVolComplet)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (CreerPrefabVol()) ConstruireEssaiVolComplet();
        }

        static void ConstruireEssaiVolComplet()
        {
            var vachePrefab = TrouverPrefab("Vache");
            var paturagePrefab = TrouverPrefab(NomPrefabTerrain(3));
            if (!vachePrefab || !paturagePrefab) { Debug.LogError("Essai du vol complet : il manque un prefab (Vache ou TerrainNiveau3)."); return; }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // chargés APRÈS NewScene (elle décharge les assets)
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            ConstruireEnvironnement(m, m.prairie, false);
            Bloc(PrimitiveType.Plane, "Sol", null, new Vector3(0f, 0f, -45f), new Vector3(32f, 1f, 28f), m.prairie);
            var limites = new GameObject("Limites").transform;
            MurInvisible(limites, new Vector3(0f, 2f, 92f), new Vector3(312f, 4f, 1f));
            MurInvisible(limites, new Vector3(0f, 2f, -182f), new Vector3(312f, 4f, 1f));
            MurInvisible(limites, new Vector3(156f, 2f, -45f), new Vector3(1f, 4f, 276f));
            MurInvisible(limites, new Vector3(-156f, 2f, -45f), new Vector3(1f, 4f, 276f));

            // la route : seulement dessinée (elle est au niveau du sol)
            var gris = MateriauExistant("RouteEssai", new Color(0.24f, 0.24f, 0.25f));
            var route = new GameObject("Route").transform;
            foreach (var axe in EssaiVolComplet.Axes())
                for (int i = 0; i + 1 < axe.Count; i++)
                {
                    Vector3 a = axe[i], b = axe[i + 1];
                    if ((b - a).sqrMagnitude < 0.01f) continue;
                    var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Object.DestroyImmediate(quad.GetComponent<Collider>());
                    quad.name = "Chaussée";
                    quad.transform.SetParent(route, false);
                    quad.transform.SetPositionAndRotation((a + b) / 2f + Vector3.up * 0.03f, Quaternion.LookRotation(Vector3.down, b - a));
                    quad.transform.localScale = new Vector3(8f, Vector3.Distance(a, b) + 1.6f, 1f);
                    quad.GetComponent<Renderer>().sharedMaterial = gris;
                }

            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);
            // John loin du pâturage, dos à la route : il ne voit pas d'où ils viennent, et un employé doit le prévenir
            ConstruireJoueur(m, reglages, new Vector3(-70f, 0.05f, 60f), out _, out var mains, out var interaction);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);
            ConstruireAffichageHeure(temps);
            BrancherClicsInterface();

            var maison = TrouverPrefab("MaisonDepart");
            if (maison)
            {
                var objet = (GameObject)PrefabUtility.InstantiatePrefab(maison, scene);
                objet.transform.SetPositionAndRotation(new Vector3(-60f, 0f, 75f), Quaternion.LookRotation(Vector3.back));
                foreach (var pc in objet.GetComponentsInChildren<PosteDeGestion>(true)) Object.DestroyImmediate(pc);
                var lit = objet.GetComponentInChildren<Lit>(true);
                if (lit) BrancherLit(lit, temps, ConstruireMenuBilan(reglages));
            }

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

            // l'employé qui prévient, à côté du pâturage (son dialogue : celui des candidats, jamais retouché)
            Employe employe = null;
            var graphe = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminDialogueCandidat);
            if (graphe)
            {
                Candidat(reglages, graphe, AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(CheminProjetDialogues), "Earl", new Vector3(22f, 0f, 6f), 85);
                HabillerCandidats();
                employe = Object.FindAnyObjectByType<Employe>();
            }
            else Debug.LogWarning("Essai du vol complet : pas de dialogue des candidats (lance une fois « TOUT LANCER : le recrutement ») : pas d'employé.");

            var vols = new GameObject("Vols des Hill").AddComponent<VolsDesHill>();
            var essai = new GameObject("Essai du vol complet").AddComponent<EssaiVolComplet>();
            if (employe) Lier(essai, "employe", employe);

            Directory.CreateDirectory(Path.GetDirectoryName(CheminEssaiVolComplet));
            EditorSceneManager.SaveScene(scene, CheminEssaiVolComplet);
            Selection.activeGameObject = vols.gameObject;
            Debug.Log($"Scène du vol complet : {CheminEssaiVolComplet}.");
        }
    }
}
