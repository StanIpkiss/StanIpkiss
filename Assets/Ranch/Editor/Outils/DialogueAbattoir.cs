using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // L'EMPLOYÉ DE L'ABATTOIR REFUSE DES BÊTES (2026-12-22 ; AbattoirCentral) : son dialogue, créé SEULEMENT s'il n'existe pas, jamais retouché ensuite :
    // Benjamin le réécrit dans Ranch > Dialogues, onglet Systèmes, « L'abattoir refuse des bêtes ».
    public static partial class ConstructeurScene
    {
        const string CheminDialogueAbattoir = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/" + AbattoirCentral.NoeudRefus + ".asset";

        [InitializeOnLoadMethod]
        static void DialogueAbattoirSiAbsent()
        {
            EditorApplication.delayCall += CreerDialogueAbattoirSiAbsent;
            EditorApplication.delayCall += CreerDialogueBilanSiAbsent;
            EditorApplication.playModeStateChanged += etat =>
            {
                if (etat != PlayModeStateChange.EnteredEditMode) return;
                EditorApplication.delayCall += CreerDialogueAbattoirSiAbsent;
                EditorApplication.delayCall += CreerDialogueBilanSiAbsent;
            };
        }

        // LE BILAN DE L'EMPLOYÉ (2026-12-23) : créé s'il manque, puis à Benjamin (Systèmes, « L'abattoir : le bilan de l'employé »).
        const string CheminDialogueBilan = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/" + AbattoirCentral.NoeudBilan + ".asset";

        static void CreerDialogueBilanSiAbsent()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminDialogueBilan)) return;
            var g = ScriptableObject.CreateInstance<GrapheDialogue>();
            g.titre = AbattoirCentral.NoeudBilan;
            g.rubriqueListe = "Autres";
            g.nomListe = "L'abattoir : le bilan de l'employé";
            g.aideListe = "Toutes les bêtes sont en bas : l'employé dit combien il en a pour chacun, et ce qui manque.";
            var projet = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(CheminProjetDialogues);
            if (projet) g.projet = projet;
            var bilan = g.Ajouter(GrapheDialogue.TypeCarte.Replique, new Vector2(300f, 300f));
            bilan.texte = "@AbattoirBilan";
            g.Debut.suivante = bilan.id;
            bilan.suivante = g.Ajouter(GrapheDialogue.TypeCarte.Fin, new Vector2(650f, 300f)).id;
            AssetDatabase.CreateAsset(g, CheminDialogueBilan);
            RangerDialogue(g);
            AssetDatabase.SaveAssets();
            ExportYarn.Ecrire(g);
            Debug.Log($"Ranch : dialogue « L'abattoir : le bilan de l'employé » créé : {CheminDialogueBilan} (Ranch > Dialogues, Systèmes).");
        }

        static void CreerDialogueAbattoirSiAbsent()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminDialogueAbattoir)) return;
            var g = ScriptableObject.CreateInstance<GrapheDialogue>();
            g.titre = AbattoirCentral.NoeudRefus;
            g.rubriqueListe = "Autres";
            g.nomListe = "L'abattoir refuse des bêtes";
            g.aideListe = "L'employé de la barrière vient dire au joueur pourquoi une bête n'entre pas dans l'enclos.";
            var projet = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(CheminProjetDialogues);
            if (projet) g.projet = projet;

            var selon = g.Ajouter(GrapheDialogue.TypeCarte.Selon, new Vector2(300f, 300f));
            selon.selon = "abattoir_refus";
            g.Debut.suivante = selon.id;
            var fin = g.Ajouter(GrapheDialogue.TypeCarte.Fin, new Vector2(1000f, 300f));
            GrapheDialogue.Carte Cas(string valeur, string texte, float y)
            {
                var c = g.Ajouter(GrapheDialogue.TypeCarte.Replique, new Vector2(600f, y));
                c.texte = texte;
                c.suivante = fin.id;
                selon.choix.Add(new GrapheDialogue.Choix { texte = valeur, suivante = c.id });
                return c;
            }
            Cas("legere", "Trop léger pour ce qu'on m'a commandé. Ça n'entre pas.", 0f);
            Cas("sexe", "Ce n'est pas ce qu'on m'a commandé. Ça n'entre pas.", 200f);
            Cas("trop", "J'ai mon compte. Le reste, tu le gardes.", 400f);
            selon.sinon = Cas("personne", "Personne ne m'a commandé de bêtes. Tu les gardes.", 600f).id;

            AssetDatabase.CreateAsset(g, CheminDialogueAbattoir);
            RangerDialogue(g);
            AssetDatabase.SaveAssets();
            ExportYarn.Ecrire(g);
            Debug.Log($"Ranch : dialogue « L'abattoir refuse des bêtes » créé : {CheminDialogueAbattoir} (Ranch > Dialogues, Systèmes).");
        }
    }
}
