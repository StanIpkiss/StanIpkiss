using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // LE PROBLÈME DU SUPERMARCHÉ (2026-12-21 ; ProblemeNombreImpose) : créé SEULEMENT s'il n'existe pas, jamais retouché ensuite : Benjamin le réécrit dans
    // Ranch > Dialogues, onglet Systèmes, « Le problème du supermarché ».
    public static partial class ConstructeurScene
    {
        const string CheminDialogueSupermarche = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/" + ProblemeNombreImpose.Noeud + ".asset";

        [InitializeOnLoadMethod]
        static void DialogueSupermarcheSiAbsent()
        {
            EditorApplication.delayCall += CreerDialogueSupermarcheSiAbsent;
            EditorApplication.playModeStateChanged += etat => { if (etat == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += CreerDialogueSupermarcheSiAbsent; };
        }

        static void CreerDialogueSupermarcheSiAbsent()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminDialogueSupermarche)) return;
            var g = ScriptableObject.CreateInstance<GrapheDialogue>();
            g.titre = ProblemeNombreImpose.Noeud;
            g.rubriqueListe = "Autres";
            g.nomListe = "Le problème du supermarché";
            g.aideListe = "Avant de négocier : les Hill lui imposent leur nombre de bêtes, le joueur peut lui livrer celles qui manquent (payées).";
            var projet = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(CheminProjetDialogues);
            if (projet) g.projet = projet;
            GrapheDialogue.Carte Replique(string texte, float x, float y)
            {
                var c = g.Ajouter(GrapheDialogue.TypeCarte.Replique, new Vector2(x, y));
                c.texte = texte;
                return c;
            }
            void Choix(GrapheDialogue.Carte c, string texte, GrapheDialogue.Carte vers) => c.choix.Add(new GrapheDialogue.Choix { texte = texte, suivante = vers.id });

            var salut = Replique("Salut. Qu'est-ce que je peux faire pour toi ?", 300f, 300f);
            var hill = Replique("Les Hill me livrent @ProblemeHill bêtes, pas une de plus. Et si je ne suis pas content, c'est pareil. Mon rayon reste à moitié vide.", 600f, 300f);
            var marche = Replique("Il m'en manque @ProblemeDemande, d'au moins 500 kg. Livre-les à l'abattoir dans les trois jours, je te les paye @ProblemePrix pièce. Après, on pourra négocier.", 900f, 300f);
            var accepter = g.Ajouter(GrapheDialogue.TypeCarte.Faire, new Vector2(1200f, 300f));
            accepter.lignes.Add(new GrapheDialogue.Ligne { fonction = "probleme_accepter" });
            var fin = g.Ajouter(GrapheDialogue.TypeCarte.Fin, new Vector2(1500f, 300f));
            Choix(salut, "J'ai des bêtes à vendre.", hill);
            Choix(salut, "Comment vont les affaires ?", hill);
            Choix(salut, "Au revoir.", fin);
            Choix(hill, "Je peux t'en livrer plus.", marche);
            Choix(hill, "Je vois. Au revoir.", fin);
            Choix(marche, "Tu vas les avoir.", accepter);
            Choix(marche, "Non, pas maintenant.", fin);
            accepter.suivante = fin.id;
            g.Debut.suivante = salut.id;
            AssetDatabase.CreateAsset(g, CheminDialogueSupermarche);
            RangerDialogue(g);
            AssetDatabase.SaveAssets();
            ExportYarn.Ecrire(g);
            Debug.Log($"Ranch : dialogue « Le problème du supermarché » créé : {CheminDialogueSupermarche} (Ranch > Dialogues, Systèmes).");
        }
    }
}
