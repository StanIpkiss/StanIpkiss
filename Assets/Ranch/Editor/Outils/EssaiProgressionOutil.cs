using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // TOUT LANCER : LA PROGRESSION (2026-12-07, Benjamin : « fais une scène où je peux tester les choses et voir l'évolution » ; puis « fais-moi
    // une scène avec tout ce qu'il faut pour vendre, et j'aimerais tester chaque palier »). Ouvre la scène d'essai de la progression
    // (SceneEssaiProgression : tous les acheteurs le long d'une rue ; faite la 1re fois), lance le Play, puis ouvre [F8] sur l'onglet
    // « Progression » et met la partie à l'étape 1 (Inconnu). Cinq boutons, un par palier de renommée : chacun met la partie dans l'état
    // de l'étape (renommée, argent, permis, offres refaites) et liste ce qui s'ouvre (EssaiProgression). Journal : Logs/Tests/progression.txt.
    [InitializeOnLoad]
    public static class EssaiProgressionOutil
    {
        const string CleEnAttente = "Ranch.EssaiProgression.EnAttente";
        const float AttenteApresReprise = 2f;
        static double pretA = -1;

        static EssaiProgressionOutil()
        {
            EditorApplication.playModeStateChanged += etat =>
            {
                if (etat == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(CleEnAttente, false))
                {
                    SessionState.SetBool(CleEnAttente, false);
                    pretA = -1;
                    EditorApplication.update += Attendre;
                }
                if (etat == PlayModeStateChange.ExitingPlayMode) EditorApplication.update -= Attendre;
            };
        }

        [OutilRanch("Ranch/Essais/TOUT LANCER : la progression")]
        public static void ToutLancer()
        {
            if (Application.isPlaying)
            {
                if (!Object.FindAnyObjectByType<SceneProgression>()) { Debug.LogError("Progression : arrête le Play, puis relance (il ouvre la scène de la progression)."); return; }
                pretA = EditorApplication.timeSinceStartup;
                EditorApplication.update -= Attendre;
                EditorApplication.update += Attendre;
                return;
            }
            if (!ConstructeurScene.OuvrirEssaiProgression()) return;
            SessionState.SetBool(CleEnAttente, true);
            Debug.Log("[Progression] Play lancé : [F8] > Progression s'ouvre tout de suite après.");
            EditorApplication.isPlaying = true;
        }

        static void Attendre()
        {
            if (!Application.isPlaying) { EditorApplication.update -= Attendre; return; }
            if (Sauvegarde.Reprise) { pretA = -1; return; }
            if (pretA < 0) { pretA = EditorApplication.timeSinceStartup + AttenteApresReprise; return; }
            if (EditorApplication.timeSinceStartup < pretA) return;
            EditorApplication.update -= Attendre;
            if (EssaiProgression.Etape < 0) EssaiProgression.Appliquer(0);
            DebugJeu.OuvrirSur(DebugJeu.OngletProgression);
            Debug.Log("[Progression] Étape 1 posée ; [F8] > Progression ouvert : clique les étapes 1 à 5.");
        }
    }
}
