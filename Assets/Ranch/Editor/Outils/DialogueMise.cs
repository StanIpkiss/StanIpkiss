using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA MISE (2026-12-22 ; ProblemeMise) : son dialogue, créé SEULEMENT s'il n'existe pas, jamais retouché ensuite : Benjamin le réécrit dans
    // Ranch > Dialogues, onglet Systèmes, « La mise sur le comptoir ».
    public static partial class ConstructeurScene
    {
        const string CheminDialogueMise = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/" + ProblemeMise.Noeud + ".asset";

        [InitializeOnLoadMethod]
        static void DialogueMiseSiAbsent()
        {
            EditorApplication.delayCall += CreerDialogueMiseSiAbsent;
            EditorApplication.playModeStateChanged += etat => { if (etat == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += CreerDialogueMiseSiAbsent; };
        }

        static void CreerDialogueMiseSiAbsent()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminDialogueMise)) return;
            var g = ScriptableObject.CreateInstance<GrapheDialogue>();
            g.titre = ProblemeMise.Noeud;
            g.rubriqueListe = "Autres";
            g.nomListe = "La mise sur le comptoir";
            g.aideListe = "Avant de négocier : le joueur promet des bêtes et pose de l'argent dessus (Sam, scène d'essai).";
            var projet = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(CheminProjetDialogues);
            if (projet) g.projet = projet;
            GrapheDialogue.Carte Replique(string texte, float x, float y)
            {
                var c = g.Ajouter(GrapheDialogue.TypeCarte.Replique, new Vector2(x, y));
                c.texte = texte;
                return c;
            }
            GrapheDialogue.Carte Faire(string fonction, float x, float y, params string[] valeurs)
            {
                var c = g.Ajouter(GrapheDialogue.TypeCarte.Faire, new Vector2(x, y));
                var l = new GrapheDialogue.Ligne { fonction = fonction };
                l.valeurs.AddRange(valeurs);
                c.lignes.Add(l);
                return c;
            }
            void Choix(GrapheDialogue.Carte c, string texte, GrapheDialogue.Carte vers) => c.choix.Add(new GrapheDialogue.Choix { texte = texte, suivante = vers.id });

            var selon = g.Ajouter(GrapheDialogue.TypeCarte.Selon, new Vector2(300f, 300f));
            selon.selon = "mise_etat";
            g.Debut.suivante = selon.id;
            var fin = g.Ajouter(GrapheDialogue.TypeCarte.Fin, new Vector2(2100f, 300f));

            var salut = Replique("Salut. Qu'est-ce que je peux faire pour toi ?", 600f, 0f);
            var preuve = Replique("Les Hill me livrent toujours. Toi, je ne te connais pas. Qu'est-ce qui me prouve que tu tiendras parole ?", 900f, 0f);
            var montrer = Faire("mise_montrer", 1200f, 0f);   // (la suite n'est plus dans le dialogue : MenuMise)
            Choix(salut, "J'ai des bêtes à vendre.", preuve);
            Choix(salut, "Au revoir.", fin);
            Choix(preuve, "Mon argent, sur ton comptoir.", montrer);
            Choix(preuve, "Je vois. Au revoir.", fin);

            var attend = Replique("Alors, mes bêtes ? Il m'en manque encore @NegoReste. Ton argent n'a pas bougé.", 600f, 700f);
            Choix(attend, "Elles arrivent.", fin);

            var livre = Replique("Elles sont toutes là. Tu as tenu parole.", 600f, 1000f);
            var conclure = Faire("nego_conclure", 900f, 1000f);
            var paye = Replique("Voilà pour tes bêtes. Et reprends ta mise sur le comptoir. Maintenant, on peut négocier.", 1200f, 1000f);
            Choix(livre, "Marché conclu.", conclure);
            conclure.suivante = paye.id;
            paye.suivante = fin.id;

            var perdue = Replique("Trois jours, et je n'ai pas mes bêtes. Ta mise, je la garde.", 600f, 1300f);
            var prendre = Faire("mise_perdue", 900f, 1300f);
            Choix(perdue, "C'était le marché.", prendre);
            prendre.suivante = fin.id;

            var demain = Replique("Tu veux remettre ça ? Reviens demain.", 600f, 1600f);
            Choix(demain, "À demain.", fin);

            void Cas(string valeur, GrapheDialogue.Carte carte) => selon.choix.Add(new GrapheDialogue.Choix { texte = valeur, suivante = carte.id });
            Cas("inconnu", salut);
            Cas("attend", attend);
            Cas("livre", livre);
            Cas("perdue", perdue);
            Cas("demain", demain);
            selon.sinon = salut.id;

            AssetDatabase.CreateAsset(g, CheminDialogueMise);
            RangerDialogue(g);
            AssetDatabase.SaveAssets();
            ExportYarn.Ecrire(g);
            Debug.Log($"Ranch : dialogue « La mise sur le comptoir » créé : {CheminDialogueMise} (Ranch > Dialogues, Systèmes).");
        }
    }
}
