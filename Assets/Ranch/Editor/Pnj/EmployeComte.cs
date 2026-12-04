using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // L'EMPLOYÉE DU BUREAU DU COMTÉ (2026-12-04, Benjamin : les permis de vente « au bureau du comté » ; BureauDuComte, Docs/Commandes.md) :
    // un vrai personnage (fiche au hasard, corps, dialogue de base : « Voir les permis » ouvre son guichet, MenuBureauComte), comme les
    // marchands : Prefabs/NPC/PnjEmployeComte.prefab. Créée SEULEMENT si elle manque (à la compilation), jamais retouchée ensuite ; puis
    // ReglagesRanch.employeBureauComte la reçoit (s'il est vide). Son apparence se retouche dans le créateur de personnages.
    public static partial class ConstructeurScene
    {
        const string CheminPnjEmployeComte = "Assets/Ranch/Prefabs/NPC/PnjEmployeComte.prefab";

        [InitializeOnLoadMethod]
        static void EmployeComteSiAbsente() => EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(CheminPnjEmployeComte))
            {
                var fiche = FicheDeMarchand("Assets/Ranch/CreatorPersonnages/EmployeComte.asset", "Ruth Calloway",
                    "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/EmployeComte.asset", "EmployeComte", new[]
                {
                    ("Bureau du comté, bonjour. C'est pour un permis ?", new[] { "Voir les permis", "Non, merci." }),
                    ("Re-bonjour @NomJoueur. Un autre permis ?", new[] { "Voir les permis", "Pas aujourd'hui." }),
                });
                if (!PrefabDeMarchand(CheminPnjEmployeComte, "PnjEmployeComte", fiche, "Ruth Calloway", contenu => contenu.AddComponent<MenuBureauComte>()))
                    return;
            }
            var reglages = AssetDatabase.LoadAssetAtPath<ReglagesRanch>(CheminReglages);
            if (reglages && !reglages.employeBureauComte)
            {
                reglages.RemplirModelesPoulailler();
                AssetDatabase.SaveAssetIfDirty(reglages);
            }
        };
    }
}
