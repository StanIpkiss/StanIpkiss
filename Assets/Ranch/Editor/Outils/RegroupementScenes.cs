using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // TOUTES LES SCÈNES DANS UN DOSSIER (2026-11-25, Benjamin : « regroupe toutes les scènes dans un dossier ») : Assets/Ranch/Scenes (le jeu),
    // Scenes/Essais (les scènes d'essai), Scenes/Vitrines. Déplacées par Unity (AssetDatabase.MoveAsset : même identifiant, rien n'est perdu,
    // même une scène ouverte pas encore enregistrée), une fois, hors Play ; déjà faites : rien. Les scènes du Cartographe (plugin autonome)
    // restent chez lui.
    public static class RegroupementScenes
    {
        public const string Dossier = "Assets/Ranch/Scenes";

        static readonly (string avant, string apres)[] Deplacements =
        {
            ("Assets/Ranch/CartePrincipale.unity", Dossier + "/CartePrincipale.unity"),
            ("Assets/Ranch/Tutoriel.unity", Dossier + "/Tutoriel.unity"),
            ("Assets/Ranch/BacASable.unity", Dossier + "/BacASable.unity"),
            ("Assets/Ranch/Niveau1.unity", Dossier + "/Niveau1.unity"),
            ("Assets/Ranch/RanchTest.unity", Dossier + "/RanchTest.unity"),
            ("Assets/Scenes/SampleScene.unity", Dossier + "/SampleScene.unity"),
            ("Assets/Ranch/VitrineExterieur.unity", Dossier + "/Vitrines/VitrineExterieur.unity"),
            ("Assets/Ranch/VitrineMaisons.unity", Dossier + "/Vitrines/VitrineMaisons.unity"),
            ("Assets/Ranch/Essais/Ameliorations.unity", Dossier + "/Essais/Ameliorations.unity"),
            ("Assets/Ranch/Essais/ChoixActions.unity", Dossier + "/Essais/ChoixActions.unity"),
            ("Assets/Ranch/Essais/MenuBoucher.unity", Dossier + "/Essais/MenuBoucher.unity"),
            ("Assets/Ranch/Essais/Recrutement.unity", Dossier + "/Essais/Recrutement.unity"),
            ("Assets/Ranch/Essais/Temoins.unity", Dossier + "/Essais/Temoins.unity"),
            ("Assets/Ranch/Essais/VolDeBetes.unity", Dossier + "/Essais/VolDeBetes.unity"),
            ("Assets/_Sandbox/VieDesPnj/Scenes/CreateurPersonnages.unity", Dossier + "/Essais/CreateurPersonnages.unity"),
            ("Assets/_Sandbox/VieDesPnj/Scenes/VieDesPnj_Essai.unity", Dossier + "/Essais/VieDesPnj_Essai.unity"),
        };

        [InitializeOnLoadMethod]
        static void Brancher()
        {
            EditorApplication.delayCall += Regrouper;
            EditorApplication.playModeStateChanged += etat => { if (etat == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Regrouper; };
        }

        public static void Regrouper()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            int faites = 0;
            foreach (var (avant, apres) in Deplacements)
            {
                if (!File.Exists(avant)) continue;
                if (File.Exists(apres)) { Debug.LogWarning($"Scènes : « {avant} » reste là, « {apres} » existe déjà."); continue; }
                CreerDossier(Path.GetDirectoryName(apres).Replace('\\', '/'));
                string erreur = AssetDatabase.MoveAsset(avant, apres);
                if (string.IsNullOrEmpty(erreur)) faites++;
                else Debug.LogError($"Scènes : « {avant} » n'a pas pu être déplacée : {erreur}");
            }
            if (faites == 0) return;
            // la liste du build suit
            var build = EditorBuildSettings.scenes;
            foreach (var s in build)
                foreach (var (avant, apres) in Deplacements) if (s.path == avant && File.Exists(apres)) s.path = apres;
            EditorBuildSettings.scenes = build;
            // les anciens dossiers, seulement s'ils sont vides
            foreach (var d in new[] { "Assets/Scenes", "Assets/Ranch/Essais", "Assets/_Sandbox/VieDesPnj/Scenes" })
                if (AssetDatabase.IsValidFolder(d) && Directory.GetFileSystemEntries(d).Length == 0) AssetDatabase.DeleteAsset(d);
            Debug.Log($"Scènes : {faites} scène(s) regroupée(s) dans {Dossier}.");
        }

        static void CreerDossier(string dossier)
        {
            if (AssetDatabase.IsValidFolder(dossier)) return;
            string parent = Path.GetDirectoryName(dossier).Replace('\\', '/');
            CreerDossier(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(dossier));
        }
    }
}
