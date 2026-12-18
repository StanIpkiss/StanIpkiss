using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // RETIRER LES COMMERCES ACHETABLES DES CARTES (2026-12-16, Benjamin : « tout l'aspect où on peut acheter les commerces, tu peux tout
    // supprimer »). L'ancien outil avait posé un seul objet, « Commerces achetables » (pancartes, agents des Fox, caisses, PC, repères),
    // dans la carte principale, la carte de debug et la copie de la boucle : il est effacé. Les bâtiments (BAKERY, BARBER) restent.
    // Copie de chaque scène avant (Sauvegardes/Avant-retrait-commerces-cartes_…). Relancé : ne trouve plus rien, ne touche à rien.
    public static partial class ConstructeurScene
    {
        static readonly string[] CartesAvecCommerces =
        {
            "Assets/Ranch/Scenes/CartePrincipale.unity",
            "Assets/Ranch/Scenes/Essais/CarteDebug.unity",
            "Assets/Ranch/Scenes/Essais/CartePrincipaleBoucle.unity",
        };

        [OutilRanch("Ranch/Migrations/Retirer les commerces à vendre des cartes")]
        static void RetirerCommercesDesCartes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Retirer les commerces à vendre : sors du mode Play d'abord."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string ouverte = EditorSceneManager.GetActiveScene().path;
            string copie = SauvegardeAvant.Faire("retrait-commerces-cartes", CartesAvecCommerces);
            var bilan = new List<string>();
            foreach (var chemin in CartesAvecCommerces)
            {
                string nom = Path.GetFileNameWithoutExtension(chemin);
                if (!File.Exists(chemin)) { bilan.Add($"{nom} : pas de scène"); continue; }
                var scene = EditorSceneManager.OpenScene(chemin);
                int retires = 0;
                foreach (var racine in scene.GetRootGameObjects())
                {
                    if (racine.name != "Commerces achetables") continue;
                    retires += racine.transform.childCount;
                    Object.DestroyImmediate(racine);
                }
                if (retires > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) { Debug.LogError($"Retirer les commerces à vendre : {nom} n'a pas pu être enregistrée."); return; }
                }
                bilan.Add(retires > 0 ? $"{nom} : {retires} local(aux) à vendre retiré(s)" : $"{nom} : rien à retirer");
            }
            if (!string.IsNullOrEmpty(ouverte) && File.Exists(ouverte)) EditorSceneManager.OpenScene(ouverte);
            Debug.Log($"Ranch : commerces à vendre retirés des cartes : {string.Join(" ; ", bilan)}. Copie d'avant : {copie}.");
        }
    }
}
