using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // RETIRER LES RÉVERBÈRES ET POTEAUX SUR LA ROUTE (2026-12-03, Benjamin : « il y a les poteaux aussi qui gênent ; supprime tous les
    // lampadaires, etc. sur la route » ; journal : la voiture des Hill bloquée 40 s contre Lieux/Beckwood/Mobilier/Reverbere/Mat). Dans la
    // carte principale : chaque réverbère, lampadaire ou poteau (son nom) et chaque objet du « Mobilier » dont un collider touche la CHAUSSÉE
    // d'une route du réseau (à moins de sa demi-chaussée de l'axe, + 0,3 m) est supprimé. Avant : la liste et une confirmation, et une
    // copie de la scène dans Sauvegardes/Scenes-avant-retrait. Annulable (Ctrl+Z) tant que la scène n'est pas refermée.
    // Les générateurs de la ville (ConstructeurBeckwood) les reposeraient s'ils étaient relancés.
    public static partial class ConstructeurScene
    {
        static readonly string[] NomsPoteaux = { "reverbere", "réverbère", "lampadaire", "poteau", "lampe" };

        [OutilRanch("Ranch/Circulation/Retirer les réverbères et poteaux sur la route (carte principale)")]
        static void RetirerObstaclesRoute()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Retirer les poteaux : sortir du mode Play d'abord."); return; }
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != CheminCartePrincipale)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(CheminCartePrincipale, OpenSceneMode.Single);
            }
            var reseau = ReseauRoutier.Charge;
            if (!reseau) { Debug.LogError("Retirer les poteaux : pas de réseau routier (Resources/ReseauRoutier)."); return; }

            var aRetirer = new List<GameObject>();
            var lignes = new List<string>();
            foreach (var racine in scene.GetRootGameObjects())
                foreach (var t in racine.GetComponentsInChildren<Transform>(true))
                {
                    var go = t.gameObject;
                    if (!EstPoteauOuMobilier(t)) continue;
                    if (aRetirer.Exists(a => t.IsChildOf(a.transform))) continue;   // (déjà pris avec son parent)
                    if (!SurLaChaussee(reseau, go, out string ou)) continue;
                    aRetirer.Add(go);
                    lignes.Add($"{CheminObjet(t)} {ou}");
                }
            if (aRetirer.Count == 0) { EditorUtility.DisplayDialog("Retirer les poteaux", "Aucun réverbère, poteau ni mobilier sur la chaussée.", "OK"); return; }
            string apercu = string.Join("\n", lignes.GetRange(0, Mathf.Min(15, lignes.Count))) + (lignes.Count > 15 ? $"\n… et {lignes.Count - 15} autre(s)" : "");
            if (!EditorUtility.DisplayDialog("Retirer les poteaux sur la route",
                    $"{aRetirer.Count} objet(s) touchent la chaussée dans la carte principale :\n\n{apercu}\n\nUne copie de la scène est faite avant. Les retirer ?",
                    "Retirer", "Annuler")) return;

            // copie de la scène d'abord
            string dossier = "Sauvegardes/Scenes-avant-retrait";
            Directory.CreateDirectory(dossier);
            string copie = $"{dossier}/CartePrincipale_{System.DateTime.Now:yyyy-MM-dd_HH-mm-ss}.unity";
            File.Copy(CheminCartePrincipale, copie, true);

            int supprimes = 0, caches = 0;
            Undo.SetCurrentGroupName("Retirer les poteaux sur la route");
            foreach (var go in aRetirer)
            {
                if (!go) continue;
                try { Undo.DestroyObjectImmediate(go); supprimes++; }
                catch (System.Exception)
                {
                    // (un morceau de prefab qu'on ne peut pas supprimer : caché, il ne gêne plus)
                    Undo.RecordObject(go, "Cacher un poteau");
                    go.SetActive(false);
                    caches++;
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Ranch : retirer les poteaux sur la route : {supprimes} supprimé(s), {caches} caché(s) (pas supprimables) ; copie de la scène d'avant : {copie}.\n"
                      + string.Join("\n", lignes));
        }

        static bool EstPoteauOuMobilier(Transform t)
        {
            string nom = t.name.ToLowerInvariant();
            foreach (var n in NomsPoteaux) if (nom.StartsWith(n)) return true;
            // un objet posé directement dans un dossier « Mobilier » (pas ses morceaux)
            return t.parent && t.parent.name == "Mobilier";
        }

        // Un de ses colliders touche-t-il la chaussée d'une route (à moins de la demi-chaussée de l'axe, + 0,3 m) ?
        static bool SurLaChaussee(ReseauRoutier reseau, GameObject go, out string ou)
        {
            ou = null;
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
            {
                if (c.isTrigger) continue;
                var b = c.bounds;
                if (!reseau.PlusProche(b.center, out int t, out float distance, out _, out _)) continue;
                float rayon = Mathf.Max(b.extents.x, b.extents.z);
                float demi = reseau.troncons[t].demiChaussee;
                if (distance - rayon < demi + 0.3f)
                {
                    ou = $"en ({b.center.x:0.0}, {b.center.z:0.0}) : à {distance:0.0} m de l'axe (demi-chaussée {demi:0.0} m)";
                    return true;
                }
            }
            return false;
        }

        static string CheminObjet(Transform t)
        {
            string s = t.name;
            for (var p = t.parent; p; p = p.parent) s = p.name + "/" + s;
            return s;
        }
    }
}
