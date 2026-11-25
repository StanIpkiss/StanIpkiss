using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Ranch > Essais > Scène d'essai des témoins » (2026-11-14, Benjamin : « on fera des tests dans une scène »). Ouvre
    // Assets/Ranch/Scenes/Essais/Temoins.unity (la crée la première fois ; « Refaire… » la reconstruit) : un sol, l'heure (jour et nuit), le joueur
    // et son interface, une voiture garée qu'on peut voler (VoitureVolable : forcer la portière), et quatre habitants qui se promènent
    // autour (PromeneurResidences), chacun avec un CARACTÈRE différent (CaractereIci) : honnête, peureux, dur, je-m'en-foutiste. Le
    // panneau « Essai des témoins » (EssaiTemoins) : ses boutons et ce que fait chaque témoin, en Play.
    // Rien du jeu n'est touché ; la scène d'avant est proposée à l'enregistrement.
    public static partial class ConstructeurScene
    {
        const string CheminEssaiTemoins = "Assets/Ranch/Scenes/Essais/Temoins.unity";

        [OutilRanch("Ranch/Essais/Scène d'essai des témoins")]
        static void OuvrirEssaiTemoins()
        {
            // cliqué en Play (2026-11-14 : « rien ne se lance ») : le Play s'arrête, puis la scène s'ouvre
            if (ApresLePlay(OuvrirEssaiTemoins)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(CheminEssaiTemoins)) { EditorSceneManager.OpenScene(CheminEssaiTemoins); return; }
            ConstruireEssaiTemoins();
        }

        [OutilRanch("Ranch/Essais/Refaire la scène d'essai des témoins")]
        static void RefaireEssaiTemoins()
        {
            if (ApresLePlay(RefaireEssaiTemoins)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConstruireEssaiTemoins();
        }

        // En Play : arrête le Play et refait l'action une fois revenu dans l'éditeur (vrai : l'action est remise à plus tard).
        static bool ApresLePlay(System.Action action)
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) return false;
            void Retour(PlayModeStateChange etat)
            {
                if (etat != PlayModeStateChange.EnteredEditMode) return;
                EditorApplication.playModeStateChanged -= Retour;
                EditorApplication.delayCall += () => action();
            }
            EditorApplication.playModeStateChanged += Retour;
            EditorApplication.isPlaying = false;
            Debug.Log("Ranch : le Play s'arrête ; la scène d'essai des témoins s'ouvre ensuite.");
            return true;
        }

        // La scène est créée TOUTE SEULE une fois si elle manque (2026-11-14, Benjamin : « je n'ai aucune scène dans Essais ») : après la
        // compilation, si la scène ouverte n'a rien de non enregistré, on construit la scène d'essai, on l'enregistre, puis on rouvre la
        // sienne. Sinon (des changements non enregistrés, plusieurs scènes ouvertes, Play) : rien, le menu reste là.
        [InitializeOnLoadMethod]
        static void CreerEssaiTemoinsUneFois()
        {
            EditorApplication.delayCall += () =>
            {
                RegroupementScenes.Regrouper();   // (déplacée : pas manquante)
                if (File.Exists(CheminEssaiTemoins) || EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool("Ranch.EssaiTemoinsTente", false)) return;
                SessionState.SetBool("Ranch.EssaiTemoinsTente", true);
                var ouverte = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                if (ouverte.isDirty || UnityEngine.SceneManagement.SceneManager.sceneCount > 1 || !TrouverPrefab("PromeneurResidences"))
                {
                    Debug.Log("Ranch : la scène d'essai des témoins n'existe pas encore : Ranch > Essais > Scène d'essai des témoins la crée.");
                    return;
                }
                string chemin = ouverte.path;
                ConstruireEssaiTemoins();
                if (!string.IsNullOrEmpty(chemin)) EditorSceneManager.OpenScene(chemin);
                Debug.Log($"Ranch : scène d'essai des témoins créée ({CheminEssaiTemoins}) ; ta scène est rouverte. Ranch > Essais > Scène d'essai des témoins l'ouvre.");
            };
        }

        static void ConstruireEssaiTemoins()
        {
            if (!TrouverPrefab("PromeneurResidences"))
            {
                Debug.LogError("Scène d'essai des témoins : pas de prefab PromeneurResidences (Ranch > PNJ > Créer le prefab PromeneurResidences).");
                return;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // chargés APRÈS NewScene (elle décharge les assets)
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            ConstruireEnvironnement(m, m.terre);

            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);
            ConstruireAffichageHeure(temps);

            // le joueur et son interface (comme dans les scènes du jeu, sans acheteur)
            ConstruireJoueur(m, reglages, new Vector3(0f, 0.05f, -12f), out _, out var mains, out var interaction);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);

            // la voiture à voler, garée au milieu
            // le modèle du pick-up 4x4 (2026-11-16 : les voitures de décor sont supprimées ; VoitureVolable en fait une voiture à voler)
            GameObject modeleVoiture = null;
            foreach (var guid in AssetDatabase.FindAssets("SM_DonttouchmyranchVehicules t:Model"))
            {
                var chemin = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(chemin) == "SM_DonttouchmyranchVehicules") { modeleVoiture = AssetDatabase.LoadAssetAtPath<GameObject>(chemin); break; }
            }
            VoitureVolable volable = null;
            if (modeleVoiture)
            {
                var voiture = (GameObject)PrefabUtility.InstantiatePrefab(modeleVoiture, scene);
                voiture.name = "Voiture à voler";
                voiture.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
                volable = voiture.AddComponent<VoitureVolable>();
            }
            else Debug.LogWarning("Scène d'essai des témoins : pas de modèle de voiture (SM_DonttouchmyranchVehicules).");

            // quatre habitants, chacun son caractère (civisme, peur, tempérament)
            var promeneur = TrouverPrefab("PromeneurResidences");
            Temoin(scene, promeneur, "Témoin honnête", new Vector3(12f, 0f, 8f), 90, 50, 30);
            Temoin(scene, promeneur, "Témoin peureux", new Vector3(-12f, 0f, 9f), 50, 90, 20);
            Temoin(scene, promeneur, "Témoin dur", new Vector3(10f, 0f, -8f), 70, 10, 90);
            Temoin(scene, promeneur, "Témoin je-m'en-foutiste", new Vector3(-10f, 0f, -6f), 10, 30, 40);

            var essai = new GameObject("Essai des témoins").AddComponent<EssaiTemoins>();
            if (volable) Lier(essai, "voiture", volable);

            Directory.CreateDirectory(Path.GetDirectoryName(CheminEssaiTemoins));
            EditorSceneManager.SaveScene(scene, CheminEssaiTemoins);
            Selection.activeGameObject = essai.gameObject;
            Debug.Log($"Scène d'essai des témoins : {CheminEssaiTemoins}. Play : force la portière de la voiture ([E] côté conducteur) près des habitants ; " +
                      "boutons et état de chaque témoin sur « Essai des témoins ».");
        }

        static void Temoin(UnityEngine.SceneManagement.Scene scene, GameObject prefab, string nom, Vector3 position, int civisme, int peur, int temperament)
        {
            var pnj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            pnj.name = nom;
            pnj.transform.SetPositionAndRotation(position, Quaternion.LookRotation(-position.normalized + Vector3.up * 0.0001f));
            var caractere = pnj.AddComponent<CaractereIci>();
            caractere.Regler(civisme, peur, temperament);
            var flaner = pnj.GetComponent<FlanerPnj>();
            if (!flaner) flaner = pnj.AddComponent<FlanerPnj>();
            Regler(flaner, "rayonPromenade", p => p.floatValue = 14f);
            Regler(flaner, "distanceMin", p => p.floatValue = 4f);
            if (!pnj.GetComponentInChildren<TemoinPnj>()) pnj.AddComponent<TemoinPnj>();
        }
    }
}
