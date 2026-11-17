using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ranch.Editeur
{
    // Les outils communs aux commandes qui modifient les scènes générées ou les prefabs sans rien reconstruire
    // (Editor/Migrations) : ouvrir chaque scène, la modifier, l'enregistrer, et toujours revenir à la scène
    // d'origine avec un bilan, même si une étape échoue.
    public static partial class ConstructeurScene
    {
        // « modifier » reçoit le chemin de chaque scène générée (ouverte) et rend ce qu'il a fait (vide : rien,
        // la scène n'est pas enregistrée). Une erreur dans une scène est signalée, cette scène n'est pas
        // enregistrée, et les suivantes sont traitées quand même. Une copie de toutes les scènes est faite avant
        // (Sauvegardes/Avant-scenes-generees_<date>/). Plus appelée dans le projet (2026-11-17) mais gardée : les migrations
        // rangées dans Sauvegardes/Migrations-rangees/ l'appellent, et « Remettre » doit pouvoir les recompiler.
        static void ModifierScenesGenerees(string titre, Func<string, List<string>> modifier)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning($"Ranch : quitte le mode Play avant de lancer « {titre} ».");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string sceneOuverte = SceneManager.GetActiveScene().path;

            // Copie de toutes les scènes générées AVANT d'en enregistrer une (2026-11-17) : un seul dossier daté par passage.
            var existantes = new List<string>();
            foreach (var (chemin, _) in ScenesGenerees)
                if (File.Exists(chemin)) existantes.Add(chemin);
            string copie = SauvegardeAvant.Faire("scenes-generees", existantes.ToArray());
            if (existantes.Count > 0 && copie == null)
            {
                Debug.LogError($"Ranch : copie de sécurité des scènes impossible : « {titre} » n'est pas lancé, rien n'est touché.");
                return;
            }

            var bilan = new List<string>();
            if (copie != null) bilan.Add($"(copie d'avant : {copie})");
            try
            {
                foreach (var (chemin, _) in ScenesGenerees)
                {
                    if (!File.Exists(chemin)) continue;
                    string nom = Path.GetFileNameWithoutExtension(chemin);
                    EditorSceneManager.OpenScene(chemin, OpenSceneMode.Single);
                    List<string> faits;
                    try
                    {
                        faits = modifier(chemin);
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                        bilan.Add($"{nom} : ERREUR ({e.Message}), scène non enregistrée");
                        continue;
                    }
                    if (faits.Count == 0)
                    {
                        bilan.Add($"{nom} : rien à faire");
                        continue;
                    }
                    var scene = SceneManager.GetActiveScene();
                    EditorSceneManager.MarkSceneDirty(scene);
                    bilan.Add(EditorSceneManager.SaveScene(scene)
                        ? $"{nom} : {string.Join(", ", faits)}"
                        : $"{nom} : ERREUR, la scène n'a pas pu être enregistrée ({string.Join(", ", faits)})");
                }
            }
            finally
            {
                if (!string.IsNullOrEmpty(sceneOuverte) && File.Exists(sceneOuverte))
                    EditorSceneManager.OpenScene(sceneOuverte, OpenSceneMode.Single);
                Debug.Log($"Ranch : {titre}.\n" + string.Join("\n", bilan));
            }
        }

        // Ouvre le contenu d'un prefab, le modifie et l'enregistre si « modifier » rend vrai ; toujours déchargé.
        static void ModifierPrefab(string cheminPrefab, Func<GameObject, bool> modifier)
        {
            var contenu = PrefabUtility.LoadPrefabContents(cheminPrefab);
            try
            {
                if (modifier(contenu)) PrefabUtility.SaveAsPrefabAsset(contenu, cheminPrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contenu);
            }
        }

        // Un panneau d'interface remplacé par une nouvelle version n'est pas détruit : il est caché et renommé,
        // pour pouvoir récupérer une mise en page faite à la main (à supprimer quand on n'en veut plus).
        static void MettreDeCote(GameObject ancien)
        {
            ancien.name += " (ancienne version)";
            ancien.SetActive(false);
        }

        // Avant de remplacer une scène générée qui existe : tout ce qui y a été réglé à la main sera perdu.
        static bool ConfirmerReconstruction(string cheminScene)
        {
            if (Application.isBatchMode || !File.Exists(cheminScene)) return true;
            return EditorUtility.DisplayDialog("Reconstruire la scène ?",
                $"{cheminScene} existe déjà. La reconstruire la remplace entièrement : tout ce que tu y as réglé à la main " +
                "(positions, valeurs dans la scène) sera perdu. Les prefabs et les réglages (ReglagesRanch) ne sont pas touchés.",
                "Reconstruire", "Annuler");
        }
    }
}
