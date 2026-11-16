using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le dialogue de base du sellier (2026-11-14, Benjamin : « la sellerie ? ») : sa fiche (CreatorPersonnages/PnjSellerie, celle du prefab
    // PnjSellier) n'avait pas de dialogue. Même forme que le marché aux bêtes et le matériel agricole (DialogueDeMarchand : une première
    // fois / il le connaît ; « Voir la sellerie » ouvre sa boutique, `<<boutique>>` ; au revoir). Fait UNE fois, tout seul après la
    // compilation (rien dans la scène : le sellier posé parle dès que sa fiche a un dialogue) ; aussi par le menu, s'il manque encore.
    static class DialogueSellerie
    {
        const string Fiche = "Assets/Ranch/CreatorPersonnages/PnjSellerie.asset";
        const string Graphe = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/Sellier.asset";
        const string CleFait = "Ranch.DialogueSellerie.Fait";

        [InitializeOnLoadMethod]
        static void UneFois() => EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorPrefs.GetBool(CleFait, false)) return;
            Creer();
        };

        [OutilRanch("Ranch/PNJ/Dialogue de base du sellier (s'il n'en a pas)")]
        static void Creer()
        {
            var fiche = AssetDatabase.LoadAssetAtPath<ProfilPnj>(Fiche);
            if (!fiche) { Debug.LogWarning($"Sellerie : fiche {Fiche} introuvable."); return; }
            EditorPrefs.SetBool(CleFait, true);
            if (fiche.dialogue) { Debug.Log($"Sellerie : « {fiche.nom} » a déjà un dialogue ({fiche.dialogue.name}).", fiche.dialogue); return; }
            var g = ConstructeurScene.DialogueDeMarchandPour(fiche, Graphe, "Sellier", new[]
            {
                ("Bonjour @NomJoueur. Selles, licols, brosses : tout pour vos chevaux.", new[] { "Voir la sellerie", "Non, au revoir." }),
                ("Re-bonjour @NomJoueur. Votre cheval a besoin de quelque chose ?", new[] { "Voir la sellerie", "Pas aujourd'hui." }),
            });
            if (!g) return;
            fiche.dialogue = g;
            EditorUtility.SetDirty(fiche);
            AssetDatabase.SaveAssetIfDirty(fiche);
            Debug.Log($"Sellerie : dialogue de base créé ({Graphe}) et relié à la fiche « {fiche.nom} » : à réécrire dans Ranch > Dialogues.", g);
        }
    }

    public static partial class ConstructeurScene
    {
        // Pour les autres outils : le dialogue de base d'un marchand (voir DialogueDeMarchand).
        internal static GrapheDialogue DialogueDeMarchandPour(ProfilPnj fiche, string chemin, string titre, (string texte, string[] choix)[] phrases) =>
            DialogueDeMarchand(fiche, chemin, titre, phrases);
    }
}
