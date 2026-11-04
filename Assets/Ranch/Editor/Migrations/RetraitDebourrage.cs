using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (2026-10-29) : le débourrage en étapes dans le rond est abandonné (règle de Benjamin : les chevaux achetés sont déjà débourrés, les sauvages se
    // débourreront au lasso ; Docs/Elevage.md). Son script (Debourrage) est supprimé : sur les chevaux qui sont dans un rond de débourrage, dans la scène
    // ouverte, le composant devenu manquant est retiré, et le cheval devient SAUVAGE (case « Sauvage » de BeteSauvage) : il ne se laisse pas approcher.
    // La scène est seulement marquée modifiée : c'est Benjamin qui l'enregistre. Relançable.
    public static class RetraitDebourrage
    {
        [MenuItem("Ranch/Migrations/Chevaux : retirer le débourrage (le cheval du rond devient sauvage)")]
        public static void Lancer()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant cette migration.");
                return;
            }
            var faits = new List<string>();
            foreach (var cheval in Object.FindObjectsByType<Cheval>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!RondDebourrage.Contenant(cheval.transform.position)) continue;
                var go = cheval.gameObject;
                int manquants = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
                if (manquants > 0)
                {
                    Undo.RegisterCompleteObjectUndo(go, "Retirer le débourrage");
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
                    faits.Add($"{go.name} : {manquants} script(s) manquant(s) retiré(s)");
                }
                var sauvage = go.GetComponent<BeteSauvage>();
                if (sauvage)
                {
                    var so = new SerializedObject(sauvage);
                    var p = so.FindProperty("sauvage");
                    if (p != null && !p.boolValue)
                    {
                        p.boolValue = true;
                        so.ApplyModifiedProperties();
                        faits.Add($"{go.name} : sauvage");
                    }
                }
                if (faits.Count > 0) EditorSceneManager.MarkSceneDirty(go.scene);
            }
            Debug.Log(faits.Count > 0 ? $"Ranch : {string.Join(" ; ", faits)}. Enregistre la scène." : "Ranch : aucun cheval de rond à changer.");
        }
    }
}
