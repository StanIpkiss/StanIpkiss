using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Menu « Ranch > Migrations > Chien : le retirer des scènes » (relançable). Le chien est supprimé du jeu : le joueur oriente lui-même les
    // bêtes (voir Bovin.Rabattre). Dans chaque scène générée, la commande détruit les objets « Chien » et « Niche » (même cachés) et retire
    // les composants dont le script a disparu (celui du chien) ; elle propose ensuite de supprimer les prefabs « Chien » et « Niche ».
    // Annulable (Ctrl+Z) scène par scène tant qu'elle n'est pas enregistrée ; les scènes sont enregistrées par la commande.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Chien : le retirer des scènes")]
        public static void RetirerLeChienDesScenes()
        {
            ModifierScenesGenerees("retrait du chien (objets « Chien » et « Niche », scripts manquants)", _ => RetirerLeChien());
            SupprimerLesPrefabsDuChien();
        }

        static List<string> RetirerLeChien()
        {
            var faits = new List<string>();
            var aDetruire = new List<GameObject>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (EditorUtility.IsPersistent(t)) continue;
                if (t.name == "Chien" || t.name == "Niche") aDetruire.Add(t.gameObject);
            }
            int detruits = 0;
            foreach (var objet in aDetruire)
            {
                // Déjà détruit avec son parent.
                if (!objet) continue;
                Undo.DestroyObjectImmediate(objet);
                detruits++;
            }
            if (detruits > 0) faits.Add($"{detruits} objet(s) « Chien » / « Niche » retiré(s)");

            int scripts = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (EditorUtility.IsPersistent(t)) continue;
                try
                {
                    scripts += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                }
                catch (System.Exception)
                {
                    // Un composant manquant dans une instance de prefab ne se retire pas depuis la scène : il reste (inoffensif).
                }
            }
            if (scripts > 0) faits.Add($"{scripts} composant(s) au script manquant retiré(s)");
            return faits;
        }

        static void SupprimerLesPrefabsDuChien()
        {
            var chemins = new List<string>();
            foreach (var nom in new[] { "Chien", "Niche" })
            {
                var prefab = TrouverPrefab(nom);
                if (prefab) chemins.Add(AssetDatabase.GetAssetPath(prefab));
            }
            if (chemins.Count == 0) return;
            if (!EditorUtility.DisplayDialog("Chien", $"Supprimer aussi les prefabs du chien et de la niche ?\n\n{string.Join("\n", chemins)}\n\n" +
                    "À faire une fois que toutes les scènes sont passées par cette commande.", "Supprimer", "Garder")) return;
            foreach (var chemin in chemins) AssetDatabase.DeleteAsset(chemin);
            Debug.Log($"Ranch : prefabs supprimés : {string.Join(", ", chemins)}.");
        }
    }
}
