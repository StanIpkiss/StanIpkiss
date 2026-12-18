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

        [YarnFunction("nego_etat"), SelonDialogue("Selon où en est la vente avec ce commerçant…", "libre=On peut négocier", "attend=Il attend ses bêtes", "retard=La dernière livraison a été ratée")]
        public static string Etat() => !N ? "libre" : N.ALivrer != null ? "attend" : N.DevaitLivrer ? "retard" : "libre";

        [YarnFunction("nego_possible"), ConditionDialogue("On peut négocier avec lui (pas de livraison en attente)", Categorie = "Commerce")]
        public static bool Possible() => N && N.PeutNegocier;

        [YarnCommand("negocier"), ActionDialogue("Négocier une vente avec lui", Termine = true, Categorie = "Commerce", Possible = "nego_possible")]
        public static void Negocier()
        {
            var commercant = N;
            var mains = PontYarn.MainsEnCours;
            if (!commercant || !mains || !commercant.PeutNegocier) return;
            MenuDialogue.FermerMaintenant();
            MenuNegociation.Ouvrir(commercant, mains);
        }

        [YarnFunction("nego_mot_reste"), MotDialogue("NegoReste", "vente négociée : les bêtes qu'il reste à lui livrer")]
        public static int MotReste() => N && N.ALivrer != null ? N.ALivrer.Reste : 0;
    }
}
