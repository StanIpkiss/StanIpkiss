using UnityEngine;
using Yarn.Unity;

namespace Ranch
{
    // Négocier depuis un DIALOGUE (2026-12-16, Benjamin : « il faut pas que ça lance direct le truc de négociation, il faut quand même un
    // dialogue pour négocier ») : le joueur choisit son sujet ; « Négocier une vente avec lui » ouvre l'écran (MenuNegociation). Pour tout PNJ
    // qui porte un NegociationCommercant.
    public static class DialoguesNegociation
    {
        static NegociationCommercant N => PontYarn.PnjObjetEnCours ? PontYarn.PnjObjetEnCours.GetComponentInParent<NegociationCommercant>() : null;

        [YarnFunction("nego_etat"), SelonDialogue("Selon où en est la vente avec ce commerçant…", "libre=On peut négocier", "attend=Il attend ses bêtes", "livre=Toutes ses bêtes sont dans son enclos", "retard=La dernière livraison a été ratée")]
        public static string Etat() => !N ? "libre" : N.ALivrer != null ? (N.CompteBon ? "livre" : "attend") : N.DevaitLivrer ? "retard" : "libre";

        [YarnFunction("nego_possible"), ConditionDialogue("On peut négocier avec lui (pas de livraison en attente)", Categorie = "Commerce")]
        public static bool Possible() => N && N.PeutNegocier;

        [YarnCommand("negocier"), ActionDialogue("Négocier une vente avec lui", Termine = true, Categorie = "Commerce", Possible = "nego_possible")]
        public static void Negocier() => Ouvrir(false);

        // (2026-12-17, Benjamin : « Sam lui-même, une fois fidèle » : des bêtes plus lourdes, mieux payées)
        [YarnFunction("nego_grosse_possible"), ConditionDialogue("Il propose une grosse commande (fidèle, pas de livraison en attente)", Categorie = "Commerce")]
        public static bool GrossePossible() => N && N.PeutGrosse;

        [YarnCommand("negocier_grosse"), ActionDialogue("Négocier une grosse commande avec lui", Termine = true, Categorie = "Commerce", Possible = "nego_grosse_possible")]
        public static void NegocierGrosse() => Ouvrir(true);

        static void Ouvrir(bool grosse)
        {
            var commercant = N;
            var mains = PontYarn.MainsEnCours;
            if (!commercant || !mains || !(grosse ? commercant.PeutGrosse : commercant.PeutNegocier)) return;
            MenuDialogue.FermerMaintenant();
            MenuNegociation.Ouvrir(commercant, mains, grosse);
        }

        // (l'enclos compte les bêtes ; le compte y est : on va lui parler, il les prend et paye tout d'un coup)
        [YarnFunction("nego_compte_bon"), ConditionDialogue("Toutes les bêtes promises sont dans son enclos", Categorie = "Commerce")]
        public static bool CompteBon() => N && N.CompteBon;

        [YarnCommand("nego_conclure"), ActionDialogue("Conclure la vente : il prend les bêtes et paye", Categorie = "Commerce", Possible = "nego_compte_bon")]
        public static void Conclure()
        {
            if (!N) return;
            N.Conclure();
            // (2026-12-20, Benjamin : « c'est au joueur à lui de venir parler au commerçant s'il a besoin de quelque chose ») : payé, pas de « Autre chose ? »
            PresentateurDialogueRanch.FinirApresReplique = true;
            PresentateurDialogueRanch.AutreReplique = N.PhraseTransport;   // (à la place de « Belles bêtes » : elles ont pris des coups)
        }

        [YarnFunction("nego_mot_reste"), MotDialogue("NegoReste", "vente négociée : les bêtes qu'il reste à lui livrer")]
        public static int MotReste() => N ? N.Reste : 0;
    }
}
