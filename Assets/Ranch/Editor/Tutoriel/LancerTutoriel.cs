using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch
{
    // Les boutons pour essayer le tutoriel (fenêtre « Outils et debug », onglet Tester) : ils ouvrent la bonne scène et lancent le Play.
    // Chaque étape s'écrit dans la console (« tutoriel : « … » commence / passée ») ; [F9] passe l'étape en cours.
    static class LancerTutoriel
    {
        const string SceneTutoriel = "Assets/Ranch/Tutoriel.unity";
        const string SceneCarte = "Assets/Ranch/CartePrincipale.unity";

        // Tout le tutoriel, depuis l'arrivée chez Stanley ; à la fin, la carte principale s'ouvre sur une partie neuve (la sauvegarde
        // automatique n'est pas relue).
        [OutilRanch("Ranch/Tutoriel : TOUT LANCER depuis le début (chez Stanley)")]
        static void DepuisLeDebut() => Lancer(SceneTutoriel, false);

        // Le tutoriel repris quand Stanley donne Ton terrain (l'arrivée passée d'office) : le dialogue, puis le PC, les achats, les poules…
        // (2026-11-17 : tout le tutoriel se fait dans sa scène ; avant, ce bouton lançait la suite dans la carte principale.)
        [OutilRanch("Ranch/Tutoriel : TOUT LANCER la suite (arrivée sur Ton terrain)")]
        static void LaSuite()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Lancer(SceneTutoriel, false); return; }
            EditorPrefs.SetString(SauvegardeTutoriel.CleBoutonReprise, SauvegardeTutoriel.PrefixeMoment + "EtapeTerrain");
            Lancer(SceneTutoriel, false);
        }

        // Le tutoriel repris au moment où John monte dans la voiture des Hill (point de debug : la dernière fois qu'il y est monté, sinon le
        // début du trajet) : la route jusqu'au domaine, puis la visite.
        [OutilRanch("Ranch/Tutoriel : TOUT LANCER au départ avec les Hill")]
        static void DepartAvecLesHill()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Lancer(SceneTutoriel, false); return; }
            EditorPrefs.SetString(SauvegardeTutoriel.CleBoutonReprise, EtapeHillALaFerme.RepriseTrajet);
            Lancer(SceneTutoriel, false);
        }

        static void Lancer(string scene, bool sansSauvegarde)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : arrête le Play, puis relance le bouton du tutoriel.");
                EditorApplication.isPlaying = false;
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (EditorSceneManager.GetActiveScene().path != scene) EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            if (sansSauvegarde) EditorPrefs.SetBool(Sauvegarde.CleSansSauvegardeAuProchainPlay, true);
            Debug.Log($"Ranch : tutoriel : lancement de « {System.IO.Path.GetFileNameWithoutExtension(scene)} »" +
                      (sansSauvegarde ? " (partie neuve : la sauvegarde automatique n'est pas relue)." : "."));
            EditorApplication.EnterPlaymode();
        }
    }
}
