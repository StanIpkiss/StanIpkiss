using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // LE DIALOGUE DE CELUI QUE LE JOUEUR BLOQUE (2026-12-21 ; Agacement, Docs/Agacement.md) : créé SEULEMENT s'il n'existe pas, jamais retouché ensuite :
    // Benjamin le réécrit dans Ranch > Dialogues, onglet Systèmes, « Le joueur bloque quelqu'un ».
    public static partial class ConstructeurScene
    {
        const string CheminDialogueBloque = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/" + Agacement.Noeud + ".asset";

        [InitializeOnLoadMethod]
        static void DialogueBloqueSiAbsent()
        {
            EditorApplication.delayCall += CreerDialogueBloqueSiAbsent;
            EditorApplication.playModeStateChanged += etat => { if (etat == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += CreerDialogueBloqueSiAbsent; };
        }

        static void CreerDialogueBloqueSiAbsent()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminDialogueBloque)) return;
            var g = ScriptableObject.CreateInstance<GrapheDialogue>();
            g.titre = Agacement.Noeud;
            g.rubriqueListe = "Autres";
            g.nomListe = "Le joueur bloque quelqu'un";
            g.aideListe = "Il vient demander de bouger, insiste, puis se bat ; ou il est content que le joueur s'écarte.";
            var projet = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(CheminProjetDialogues);
            if (projet) g.projet = projet;

            string Replique(string texte, float x, float y)
            {
                var c = g.Ajouter(GrapheDialogue.TypeCarte.Replique, new Vector2(x, y));
                c.texte = texte;
                c.suivante = g.Ajouter(GrapheDialogue.TypeCarte.Fin, new Vector2(x + 300f, y)).id;
                return c.id;
            }
            string Si(string fonction, float x, float y, string oui, string non)
            {
                var c = g.Ajouter(GrapheDialogue.TypeCarte.Si, new Vector2(x, y));
                c.lignes.Add(new GrapheDialogue.Ligne { fonction = fonction });
                c.suivante = oui;
                c.sinon = non;
                return c.id;
            }

            string content = Replique("Ah, quand même.", 900f, 100f);
            string insiste = Si("bloque_vehicule", 900f, 300f, Replique("Vire-moi ça de là, ou c'est moi qui te vire !", 1200f, 250f), Replique("T'es sourd ? Je t'ai dit de dégager !", 1200f, 450f));
            string demande = Si("bloque_vehicule", 900f, 700f, Replique("Hé, bouge ton véhicule. Tu bloques le passage.", 1200f, 650f), Replique("Hé, bouge de là. Tu bloques le passage.", 1200f, 850f));
            g.Debut.suivante = Si("bloque_plus", 300f, 300f, content, Si("bloque_insiste", 600f, 500f, insiste, demande));

            AssetDatabase.CreateAsset(g, CheminDialogueBloque);
            RangerDialogue(g);
            AssetDatabase.SaveAssets();
            ExportYarn.Ecrire(g);
            Debug.Log($"Ranch : dialogue « Le joueur bloque quelqu'un » créé : {CheminDialogueBloque} (Ranch > Dialogues, Systèmes).");
        }
    }
}
