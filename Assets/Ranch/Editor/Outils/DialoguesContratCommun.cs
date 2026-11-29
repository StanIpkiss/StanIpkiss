using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // LES DIALOGUES DU CONTRAT COMMUN (2026-11-29, Benjamin : « fais le contrat commun et change aussi les dialogues ») : le patron des Fox
    // et le chef des Reed parlent du nouveau contrat (des services d'abord, la dette rachetée ou effacée À LA FIN, 3 jours, un seul contrat à
    // la fois) et proposent d'ANNULER le contrat en cours.
    //  - une COPIE COMPLÈTE des deux dialogues d'abord : Sauvegardes/Dialogues-avant-contrat-commun/ ;
    //  - une réplique n'est changée QUE si elle a encore son texte d'origine (une réplique réécrite par Benjamin depuis n'est pas touchée) ;
    //  - le choix « annuler » est AJOUTÉ (s'il n'y a pas déjà une carte « annuler_contrat_… ») : chez le patron, sous « Vous me devez encore
    //    des services… » ; chez le chef, dans son menu « Qu'est-ce que tu veux ? » ; le groupe touché est rangé ensuite (RangementCartes) ;
    //  - passe une seule fois, toute seule, à l'ouverture de l'éditeur (relancée : rien ne change, tout est déjà fait).
    public static class DialoguesContratCommun
    {
        const string Graphes = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/";
        const string Copie = "Sauvegardes/Dialogues-avant-contrat-commun/";

        [InitializeOnLoadMethod]
        static void Planifier()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool("Ranch.DialoguesContratCommun", false)) return;
                SessionState.SetBool("Ranch.DialoguesContratCommun", true);
                Appliquer();
            };
        }

        [OutilRanch("Ranch/Dialogues : mettre à jour le patron des Fox et le chef des Reed (contrat commun)")]
        public static void Appliquer()
        {
            var patron = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(Graphes + "PatronFox.asset");
            var chef = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(Graphes + "ChefDesReed.asset");
            bool aFaire = (patron && APatron(patron, false)) || (chef && AChef(chef, false));
            if (!aFaire) return;
            // la copie complète d'abord (une fois : la première version)
            Directory.CreateDirectory(Copie);
            foreach (var g in new[] { patron, chef })
            {
                if (!g) continue;
                string chemin = AssetDatabase.GetAssetPath(g);
                string dest = Copie + Path.GetFileName(chemin);
                if (!File.Exists(dest)) File.Copy(chemin, dest);
            }
            if (patron && APatron(patron, true)) Enregistrer(patron);
            if (chef && AChef(chef, true)) Enregistrer(chef);
            Debug.Log($"Ranch : dialogues du patron des Fox et du chef des Reed mis à jour pour le contrat commun (copie d'avant : {Copie}). Si un de ces dialogues était ouvert dans Ranch > Dialogues, rouvre-le.");
        }

        static void Enregistrer(GrapheDialogue g)
        {
            EditorUtility.SetDirty(g);
            AssetDatabase.SaveAssetIfDirty(g);
            ExportYarn.Ecrire(g);
        }

        // Change le texte d'une carte s'il a encore son texte d'origine (« ancien » : un morceau de ce texte). Vrai si changé (ou à changer).
        static bool Texte(GrapheDialogue g, string id, string ancien, string nouveau, bool faire)
        {
            var c = g.Trouver(id);
            if (c == null || c.texte == null || !c.texte.Contains(ancien)) return false;
            if (faire) c.texte = nouveau;
            return true;
        }

        // ───── Le patron des Fox ─────

        static bool APatron(GrapheDialogue g, bool faire)
        {
            bool change = false;
            change |= Texte(g, "c32", "Je rachète votre dette aux Hill. En échange",
                "Rendez-moi quelques services d'ici trois jours, et je rachète votre dette aux Hill. D'ici là, la banque attend toujours ses échéances.", faire);
            change |= Texte(g, "c44", "Il vous reste",
                "Bien. J'ai racheté votre dette aux Hill : vous ne leur devez plus rien. Les Fox n'oublient jamais ce qu'on leur doit.", faire);
            // annuler : sous « Vous me devez encore des services… »
            if (!g.cartes.Exists(c => c.type == GrapheDialogue.TypeCarte.Faire && c.lignes.Exists(l => l.fonction == "annuler_contrat_fox")))
            {
                var rappel = g.Trouver("c20");
                if (rappel != null && rappel.type == GrapheDialogue.TypeCarte.Replique && rappel.choix.Count == 0)
                {
                    change = true;
                    if (faire) AjouterAnnuler(g, rappel, "Je m'en occupe.", "Je veux annuler notre accord.", "annuler_contrat_fox",
                        "Comme vous voudrez. Les Fox n'oublient pas ceux qui reviennent sur leur parole.");
                }
            }
            return change;
        }

        // ───── Le chef des Reed ─────

        static bool AChef(GrapheDialogue g, bool faire)
        {
            bool change = false;
            change |= Texte(g, "c10", "Tu me l'amènes ici, et ta dette n'existe plus",
                "Les Hill… On peut t'arranger ça. Rends-nous trois services d'ici trois jours, et ta dette n'existe plus.", faire);
            change |= Texte(g, "c12", "Vas-y la nuit",
                "Commence par une voiture qui t'attend dans les résidences : ramène-la ici. On a aussi des caisses à livrer et des pièces à récupérer à la casse.", faire);
            change |= Texte(g, "c35", "Attends la nuit",
                "Alors, cette voiture ? Elle t'attend dans les résidences.", faire);
            change |= Texte(g, "c33", "Les Hill n'entendront plus parler de ta dette. Les Reed, eux, s'en souviendront.",
                "Bien. Finis le reste, et les Hill n'entendront plus parler de ta dette.", faire);
            // annuler : dans le menu « Qu'est-ce que tu veux ? » (avant « Rien. J'y vais. »)
            if (!g.cartes.Exists(c => c.type == GrapheDialogue.TypeCarte.Faire && c.lignes.Exists(l => l.fonction == "annuler_contrat_reed")))
            {
                var menu = g.Trouver("c6");
                if (menu != null && menu.type == GrapheDialogue.TypeCarte.Replique)
                {
                    change = true;
                    if (faire)
                    {
                        var p = menu.position + new Vector2(300f, 260f);
                        var annuler = g.Ajouter(GrapheDialogue.TypeCarte.Faire, p);
                        annuler.groupe = menu.groupe;
                        annuler.lignes.Add(new GrapheDialogue.Ligne { fonction = "annuler_contrat_reed" });
                        var reponse = g.Ajouter(GrapheDialogue.TypeCarte.Replique, p + new Vector2(300f, 0f));
                        reponse.groupe = menu.groupe;
                        reponse.texte = "Comme tu veux. Mais ne reviens pas nous demander un service.";
                        var fin = g.Ajouter(GrapheDialogue.TypeCarte.Fin, p + new Vector2(600f, 0f));
                        fin.groupe = menu.groupe;
                        annuler.suivante = reponse.id;
                        reponse.suivante = fin.id;
                        int avantRien = menu.choix.FindIndex(ch => ch.texte != null && ch.texte.StartsWith("Rien"));
                        var choix = new GrapheDialogue.Choix { texte = "Je veux arrêter notre accord.", suivante = annuler.id };
                        if (avantRien >= 0) menu.choix.Insert(avantRien, choix);
                        else menu.choix.Add(choix);
                        RangementCartes.Ranger(g, menu.groupe, RangementCartes.TailleEstimee);
                    }
                }
            }
            return change;
        }

        // Une réplique sans choix reçoit deux choix : « continuer » (sa suite d'avant) et « annuler » → Faire… l'action → la réponse → la
        // suite d'avant.
        static void AjouterAnnuler(GrapheDialogue g, GrapheDialogue.Carte rappel, string continuer, string annulerTexte, string fonction, string reponseTexte)
        {
            string suite = rappel.suivante;
            var p = rappel.position + new Vector2(300f, 200f);
            var annuler = g.Ajouter(GrapheDialogue.TypeCarte.Faire, p);
            annuler.groupe = rappel.groupe;
            annuler.lignes.Add(new GrapheDialogue.Ligne { fonction = fonction });
            var reponse = g.Ajouter(GrapheDialogue.TypeCarte.Replique, p + new Vector2(300f, 0f));
            reponse.groupe = rappel.groupe;
            reponse.texte = reponseTexte;
            annuler.suivante = reponse.id;
            reponse.suivante = suite;
            rappel.choix.Add(new GrapheDialogue.Choix { texte = continuer, suivante = suite });
            rappel.choix.Add(new GrapheDialogue.Choix { texte = annulerTexte, suivante = annuler.id });
            rappel.suivante = null;
            RangementCartes.Ranger(g, rappel.groupe, RangementCartes.TailleEstimee);
        }
    }
}
