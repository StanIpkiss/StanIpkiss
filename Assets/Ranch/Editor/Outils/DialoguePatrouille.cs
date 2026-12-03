using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // LE DIALOGUE DE LA PATROUILLE DES HILL (2026-12-03 ; PatrouilleClan, Docs/BoucleClans.md) : le chef aborde le joueur qui porte des
    // œufs : les donner, ou se battre. Créé SEULEMENT s'il n'existe pas (à chaque compilation, ou par l'outil), jamais retouché ensuite :
    // Benjamin le réécrit dans Ranch > Dialogues, onglet Systèmes, rubrique « Les Hill ».
    // (Même jour : « PatrouillePaniers » remplace « PatrouilleOeufs » : le joueur choisit 1, 2 ou 3 paniers ; puis « RacketHill » ajoute
    // REFUSER, la poursuite ; les anciens restent tels quels, plus utilisés.)
    public static partial class ConstructeurScene
    {
        const string CheminDialoguePatrouille = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/RacketHill.asset";

        // (2026-12-03 : « le racket ne fonctionne pas » : Unity passait en Play juste après la compilation, la création était sautée ; aussi
        // au retour en édition)
        [InitializeOnLoadMethod]
        static void DialoguePatrouilleSiAbsent()
        {
            EditorApplication.delayCall += CreerDialoguePatrouilleSiAbsent;
            EditorApplication.playModeStateChanged += etat => { if (etat == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += CreerDialoguePatrouilleSiAbsent; };
        }

        static void CreerDialoguePatrouilleSiAbsent()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminDialoguePatrouille)) return;
            CreerDialoguePatrouille();
        }

        [OutilRanch("Ranch/Clans/Créer le dialogue de la patrouille")]
        static void OutilDialoguePatrouille()
        {
            var g = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminDialoguePatrouille);
            if (g) { Debug.Log($"Ranch : le dialogue de la patrouille existe déjà ({CheminDialoguePatrouille}) : il n'est pas retouché."); Selection.activeObject = g; return; }
            Selection.activeObject = CreerDialoguePatrouille();
        }

        static GrapheDialogue CreerDialoguePatrouille()
        {
            var projet = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(CheminProjetDialogues);
            var g = ScriptableObject.CreateInstance<GrapheDialogue>();
            g.titre = PatrouilleClan.NoeudDialogue;
            g.rubriqueListe = "Les Hill";
            g.nomListe = "Le racket des Hill";
            g.aideListe = "Le chef aborde le joueur qui porte des œufs : un panier, refuser (ils le poursuivent) ou se battre.";
            if (projet) g.projet = projet;
            var debut = g.Debut;
            GrapheDialogue.Carte Replique(string texte, float x, float y)
            {
                var c = g.Ajouter(GrapheDialogue.TypeCarte.Replique, new Vector2(x, y));
                c.texte = texte;
                return c;
            }
            GrapheDialogue.Carte Carte(GrapheDialogue.TypeCarte type, string fonction, float x, float y)
            {
                var c = g.Ajouter(type, new Vector2(x, y));
                if (fonction != null) c.lignes.Add(new GrapheDialogue.Ligne { fonction = fonction });
                return c;
            }
            GrapheDialogue.Carte Fin(float x, float y) => Carte(GrapheDialogue.TypeCarte.Fin, null, x, y);

            var si = Carte(GrapheDialogue.TypeCarte.Si, "patrouille_demande", 300f, 300f);
            debut.suivante = si.id;
            var demande = Replique("Belle récolte. Les Hill prennent leur part.", 600f, 300f);
            si.suivante = demande.id;
            (string choix, string fonction, string reponse)[] reponses =
            {
                // (2026-12-03, Benjamin : « juste un panier, ça suffit ; même s'il en a plusieurs, ce sera toujours un »)
                ("Tenez, un panier.", "patrouille_donner_1", "Ça ira pour cette fois."),
                ("Non. Je garde mes œufs.", "patrouille_refuser", "Tu vas le regretter."),
                ("Venez les prendre.", "patrouille_se_battre", "Tu l'auras voulu."),
            };
            for (int i = 0; i < reponses.Length; i++)
            {
                float y = 100f + i * 200f;
                var faire = Carte(GrapheDialogue.TypeCarte.Faire, reponses[i].fonction, 900f, y);
                demande.choix.Add(new GrapheDialogue.Choix { texte = reponses[i].choix, suivante = faire.id });
                var r = Replique(reponses[i].reponse, 1200f, y);
                faire.suivante = r.id;
                r.suivante = Fin(1500f, y).id;
            }

            var circule = Replique("Circule.", 600f, 1100f);
            si.sinon = circule.id;
            circule.suivante = Fin(900f, 1100f).id;

            AssetDatabase.CreateAsset(g, CheminDialoguePatrouille);
            RangerDialogue(g);
            AssetDatabase.SaveAssets();
            ExportYarn.Ecrire(g);
            Debug.Log($"Ranch : dialogue de la patrouille créé : {CheminDialoguePatrouille} (Ranch > Dialogues, Systèmes, « Les Hill »).");
            return g;
        }
    }
}
