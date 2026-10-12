using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Bac à sable : la carte du niveau 1 pour tout tester librement. Beaucoup d'argent, plus de bêtes
    // (taureau, vaches, veaux), plus de terrains autorisés, et pas de sauvegarde : chaque Play repart à neuf.
    public static partial class ConstructeurScene
    {
        const string CheminBacASable = "Assets/Ranch/BacASable.unity";
        static string CleVersionBacASable => "Ranch.VersionBacASable." + Application.dataPath;
        const int ArgentBacASable = 100000;
        const int TerrainsMaxBacASable = 5;

        [MenuItem("Ranch/Construire le bac à sable")]
        public static void ConstruireBacASable()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant de construire le bac à sable.");
                return;
            }
            if (!ConfirmerReconstruction(CheminBacASable)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            CreerDossier("Assets", "Ranch");
            CreerDossier(DossierRanch, "Genere");
            CreerDossier(DossierGenere, "Materiaux");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RemplirBacASable();
            EditorSceneManager.SaveScene(scene, CheminBacASable);
            AssetDatabase.SaveAssets();
            EditorPrefs.SetInt(CleVersionBacASable, VersionGenerateur);
            Debug.Log($"Ranch : bac à sable généré ({CheminBacASable}). Appuie sur Play.");
        }

        // Tout le contenu du bac à sable, dans la scène ouverte (vide). Sert aussi à réparer son interface.
        static void RemplirBacASable()
        {
            // Chargés APRÈS NewScene (voir Construire).
            var reglages = ChargerOuCreerReglages();
            var n = ChargerOuCreerNourritures();
            var m = CreerMateriaux();

            var carte = ConstruireCarte(m, reglages, n, "ta nouvelle parcelle", barriereOuverte: true, new[]
            {
                (false, new Vector3(-4f, 0f, 2f), Boeuf.Sexe.Taureau, false),
                (false, new Vector3(3f, 0f, 3f), Boeuf.Sexe.Vache, false),
                (false, new Vector3(0f, 0f, -3f), Boeuf.Sexe.Vache, false),
                (true, new Vector3(-3f, 0f, 2f), Boeuf.Sexe.Taureau, true),
                (true, new Vector3(3f, 0f, -2f), Boeuf.Sexe.Vache, true),
            });
            Regler(carte.argent, "argentDepartScene", p => p.intValue = ArgentBacASable);

            var propriete = ConstruirePropriete(m, reglages, n, carte);
            Regler(propriete, "terrainsMaxScene", p => p.intValue = TerrainsMaxBacASable);
            ConstruireVendeurTerrains(m, reglages, carte.argent, propriete, carte.canvas, carte.positionAgent);

            LierPancartes();
            DonnerHorairesAuxCommercants();
        }
    }
}
