using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // 2026-11-16, Benjamin : « supprime tous les faux véhicules, aussi dans le projet » (choix : les voitures garées de décor). Les PNJ
    // auront de vrais véhicules (le pick-up 4x4) ; les voitures de décor (des blocs sans conduite) partent :
    //  1. « Retirer les voitures de décor (scène ouverte) » : toutes leurs copies dans la scène ouverte (rues de Beckwood, allées des
    //     maisons, concessionnaire, supermarché, agence Fox, domaines des clans, épaves de la casse, Beckwood Trucks…) ; copie du
    //     fichier de la scène avant. À lancer dans CartePrincipale, Tutoriel et la scène d'essai des témoins (ou la refaire).
    //  2. « Supprimer les prefabs des voitures de décor » : seulement quand plus aucune scène du projet ne s'en sert ; une copie de
    //     chaque prefab va dans Sauvegardes/Voitures-decor/.
    // Les générateurs ne les posent plus.
    public static class RetirerVoituresDecor
    {
        static readonly string[] Noms = { "PickUpRouge", "PickUpGris", "PickUpBleu", "PickUpBeck", "BerlineBlanche", "BerlineNoire" };
        const string Dossier = "Assets/Ranch/Prefabs/Vehicules";

        static List<GameObject> Prefabs()
        {
            var liste = new List<GameObject>();
            foreach (var nom in Noms)
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dossier}/{nom}.prefab");
                if (p) liste.Add(p);
            }
            return liste;
        }

        [OutilRanch("Ranch/Migrations/Voitures de décor : 1. les retirer de la scène ouverte")]
        public static void RetirerDeLaScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Ranch : sortir du mode Play d'abord."); return; }
            var scene = EditorSceneManager.GetActiveScene();
            var prefabs = Prefabs();
            var aRetirer = new List<GameObject>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var racine = PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject);
                if (racine != t.gameObject) continue;
                var source = PrefabUtility.GetCorrespondingObjectFromSource(racine);
                if (source && prefabs.Contains(source)) aRetirer.Add(racine);
                // une voiture de décor rendue « volable » dans un essai (VoitureVolable posée dessus) part aussi
            }
            if (aRetirer.Count == 0) { Debug.Log($"Ranch : aucune voiture de décor dans « {scene.name} »."); return; }
            if (!string.IsNullOrEmpty(scene.path) && File.Exists(scene.path))
            {
                string copie = $"Sauvegardes/{scene.name}-avant-retrait-voitures-decor.unity";
                Directory.CreateDirectory("Sauvegardes");
                if (!File.Exists(copie)) File.Copy(scene.path, copie);
            }
            foreach (var g in aRetirer) if (g) Undo.DestroyObjectImmediate(g);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"Ranch : {aRetirer.Count} voiture(s) de décor retirée(s) de « {scene.name} » (copie d'avant dans Sauvegardes/). Enregistrer la scène (Ctrl+S).");
        }

        [OutilRanch("Ranch/Migrations/Voitures de décor : 2. supprimer leurs prefabs du projet")]
        public static void SupprimerPrefabs()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Ranch : sortir du mode Play d'abord."); return; }
            // qui s'en sert encore ? (le texte des scènes et prefabs enregistrés : le GUID de chaque prefab)
            var guids = new Dictionary<string, string>();
            foreach (var nom in Noms)
            {
                string chemin = $"{Dossier}/{nom}.prefab";
                string guid = AssetDatabase.AssetPathToGUID(chemin);
                if (!string.IsNullOrEmpty(guid) && File.Exists(chemin)) guids[guid] = nom;
            }
            if (guids.Count == 0) { Debug.Log("Ranch : les prefabs des voitures de décor sont déjà supprimés."); return; }
            var utilises = new List<string>();
            foreach (var fichier in Directory.GetFiles("Assets", "*.*", SearchOption.AllDirectories))
            {
                if (!fichier.EndsWith(".unity") && !fichier.EndsWith(".prefab")) continue;
                if (guids.ContainsKey(AssetDatabase.AssetPathToGUID(fichier.Replace('\\', '/')))) continue;   // eux-mêmes
                string texte = File.ReadAllText(fichier);
                foreach (var kv in guids)
                    if (texte.Contains(kv.Key)) utilises.Add($"{kv.Value} dans {fichier}");
            }
            if (EditorSceneManager.GetActiveScene().isDirty) utilises.Add("(la scène ouverte n'est pas enregistrée : Ctrl+S d'abord)");
            if (utilises.Count > 0)
            {
                Debug.LogError("Ranch : prefabs des voitures de décor GARDÉS, encore utilisés (lancer « 1. les retirer de la scène ouverte » dans chaque scène, Ctrl+S) :\n" + string.Join("\n", utilises));
                return;
            }
            Directory.CreateDirectory("Sauvegardes/Voitures-decor");
            foreach (var kv in guids)
            {
                string chemin = $"{Dossier}/{kv.Value}.prefab";
                File.Copy(chemin, $"Sauvegardes/Voitures-decor/{kv.Value}.prefab", true);
                AssetDatabase.DeleteAsset(chemin);
            }
            AssetDatabase.Refresh();
            Debug.Log($"Ranch : {guids.Count} prefab(s) de voitures de décor supprimé(s) ({string.Join(", ", guids.Values)}) ; copies dans Sauvegardes/Voitures-decor/.");
        }
    }
}
