using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA CARTE DE DEBUG (2026-12-08, Benjamin : « un copier-coller de la carte principale ; dans l'autre carte, des parties de debug où je
    // peux sauvegarder ce que j'ai fait en debug ; tester le nombre de terrains, acheter des terrains, y poser des choses, voir comment ça
    // fonctionne concrètement ») : Scenes/Essais/CarteDebug.unity, copie de CartePrincipale.unity (la carte principale n'est jamais
    // touchée). En jeu, tout y est comme sur la carte principale (ScenesRanch.EstCartePrincipale, ReglagesRanch.SceneAvecDette) ; ses
    // sauvegardes sont à elle (un fichier par scène : sauvegarde_CarteDebug.json et ses parties) ; le debug [F8] n'y bloque pas la
    // sauvegarde (DebugJeu.BloqueLaSauvegarde). Une nouvelle partie commence comme une vraie (l'argent de départ normal).
    public static class CarteDebug
    {
        const string CheminCartePrincipale = "Assets/Ranch/Scenes/CartePrincipale.unity";

        [OutilRanch("Ranch/Essais/TOUT LANCER : la carte de debug (parties sauvées)")]
        public static void ToutLancer()
        {
            if (Application.isPlaying)
            {
                if (EditorSceneManager.GetActiveScene().name == ScenesRanch.CarteDebug) Debug.Log("Carte de debug : déjà lancée.");
                else Debug.LogError("Carte de debug : arrête le Play, puis relance (il ouvre la carte de debug).");
                return;
            }
            if (!File.Exists(ScenesRanch.CheminCarteDebug) && !Copier()) return;
            if (EditorSceneManager.GetActiveScene().path != ScenesRanch.CheminCarteDebug)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenesRanch.CheminCarteDebug);
            }
            Debug.Log("Carte de debug : Play. [F8] n'y bloque pas la sauvegarde : [F5] sauve ce que tu as fait (parties à part de ta vraie partie).");
            EditorApplication.EnterPlaymode();
        }

        [OutilRanch("Ranch/Essais/Carte de debug : la refaire depuis la carte principale")]
        public static void Recopier()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Carte de debug : sortir du mode Play d'abord."); return; }
            if (File.Exists(ScenesRanch.CheminCarteDebug) && !EditorUtility.DisplayDialog("Refaire la carte de debug ?",
                    "La carte de debug est remplacée par une nouvelle copie de ta carte principale (ce que tu as changé DANS LA SCÈNE de la " +
                    "carte de debug est perdu ; une copie est gardée dans Sauvegardes/).\n\nTes parties de debug sauvées ne sont pas effacées.",
                    "Refaire", "Annuler"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (Copier())
            {
                EditorSceneManager.OpenScene(ScenesRanch.CheminCarteDebug);
                Debug.Log("Carte de debug : refaite depuis la carte principale (ouverte). « TOUT LANCER : la carte de debug » pour jouer.");
            }
        }

        // La copie de la carte principale (l'ancienne carte de debug d'abord copiée dans Sauvegardes/). Faux si elle a échoué.
        static bool Copier()
        {
            if (!File.Exists(CheminCartePrincipale)) { Debug.LogError($"Carte de debug : {CheminCartePrincipale} introuvable."); return false; }
            if (File.Exists(ScenesRanch.CheminCarteDebug))
            {
                if (SauvegardeAvant.Faire("carte-debug", ScenesRanch.CheminCarteDebug) == null)
                {
                    Debug.LogError("Carte de debug : copie de sécurité impossible : rien n'est remplacé.");
                    return false;
                }
                // (la scène ouverte ne doit pas être celle qu'on remplace)
                if (EditorSceneManager.GetActiveScene().path == ScenesRanch.CheminCarteDebug) EditorSceneManager.OpenScene(CheminCartePrincipale);
                AssetDatabase.DeleteAsset(ScenesRanch.CheminCarteDebug);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(ScenesRanch.CheminCarteDebug));
            if (!AssetDatabase.CopyAsset(CheminCartePrincipale, ScenesRanch.CheminCarteDebug))
            {
                Debug.LogError("Carte de debug : la copie de la carte principale a échoué.");
                return false;
            }
            Debug.Log($"Carte de debug : {ScenesRanch.CheminCarteDebug}, copie de ta carte principale (qui n'est pas touchée).");
            return true;
        }
    }
}
