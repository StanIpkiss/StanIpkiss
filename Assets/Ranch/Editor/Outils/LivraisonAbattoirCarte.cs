using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // ESSAYER LA LIVRAISON À L'ABATTOIR dans la carte principale (2026-12-29, Benjamin : « est-ce que c'est trop long, est-ce que c'est trop court ») : un clic,
    // le Play part, John est au volant devant sa cabane la remorque pleine de bêtes. La fenêtre dit où il en est et chronomètre (EssaiLivraisonAbattoir).
    public static partial class ConstructeurScene
    {
        const string CleLivraisonCarte = "Ranch.LivraisonAbattoirCarte";

        [OutilRanch("Ranch/Essais/TOUT LANCER : livrer à l'abattoir (carte principale)")]
        static void ToutLancerLivraisonCarte()
        {
            bool carte = EditorSceneManager.GetActiveScene().name == "CartePrincipale";
            if (Application.isPlaying && carte) { FenetreLivraisonAbattoir.Ouvrir(); EssayerLivraisonCarte(false); return; }
            if (ApresLePlay(ToutLancerLivraisonCarte)) return;
            if (!carte)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(CheminCartePrincipale);
            }
            if (!Object.FindAnyObjectByType<AbattoirCentral>())
            {
                EditorUtility.DisplayDialog("Livrer à l'abattoir", "L'abattoir n'est pas encore dans la carte. Lance d'abord « La ferme du père au ranch, l'abattoir à sa place ».", "OK");
                return;
            }
            FenetreLivraisonAbattoir.Ouvrir();
            SessionState.SetBool(CleLivraisonCarte, true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        static void EcouterLivraisonCarte() => EditorApplication.playModeStateChanged += etat =>
        {
            if (etat != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(CleLivraisonCarte, false)) return;
            SessionState.EraseBool(CleLivraisonCarte);
            EssayerLivraisonCarte(false);
        };

        internal static void EssayerLivraisonCarte(bool devantLAbattoir)
        {
            var essai = EssaiLivraisonAbattoir.Instance;
            if (!essai) essai = new GameObject("Essai : livrer à l'abattoir").AddComponent<EssaiLivraisonAbattoir>();
            essai.modeleVache = TrouverPrefab("Vache").GetComponent<Bovin>();
            essai.modeleTaureau = TrouverPrefab("Taureau").GetComponent<Bovin>();
            var ou = new Vector3(PlacePickUp.x, 0f, PlacePickUp.y);
            ou.y = TerrainJeu.Sol(ou, RiveRanch);
            essai.depart = new Pose(ou, Quaternion.LookRotation(new Vector3(SensPickUp.x, 0f, SensPickUp.y)));
            essai.Lancer(devantLAbattoir);
        }
    }

    public class FenetreLivraisonAbattoir : EditorWindow
    {
        public static void Ouvrir() => GetWindow<FenetreLivraisonAbattoir>("Livrer à l'abattoir").minSize = new Vector2(380f, 170f);

        void OnInspectorUpdate() => Repaint();

        void OnGUI()
        {
            var essai = Application.isPlaying ? EssaiLivraisonAbattoir.Instance : null;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(essai ? essai.Etat : "L'essai n'est pas lancé.", new GUIStyle(EditorStyles.wordWrappedLabel) { fontSize = 14, fontStyle = FontStyle.Bold });
            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(!Application.isPlaying || EditorSceneManager.GetActiveScene().name != "CartePrincipale"))
            {
                if (GUILayout.Button("DEPUIS LE RANCH, au volant, remorque pleine", GUILayout.Height(34f))) ConstructeurScene.EssayerLivraisonCarte(false);
                if (GUILayout.Button("DÉJÀ DEVANT L'ABATTOIR, il reste à reculer", GUILayout.Height(34f))) ConstructeurScene.EssayerLivraisonCarte(true);
            }
            EditorGUILayout.LabelField("Ces bêtes sont pour l'essai : ne sauvegarde pas ([F5]) si tu ne veux pas les garder.", EditorStyles.wordWrappedMiniLabel);
        }
    }
}
