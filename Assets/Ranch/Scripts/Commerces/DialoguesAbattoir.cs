using Yarn.Unity;

namespace Ranch
{
    // Ce que lit le dialogue « AbattoirRefuse » (AbattoirCentral : une bête n'entre pas dans l'enclos).
    public static class DialoguesAbattoir
    {
        [YarnFunction("abattoir_refus"), SelonDialogue("Selon pourquoi l'abattoir refuse la bête…", "legere=Trop légère", "sexe=Pas ce qui est commandé (vache ou taureau)", "trop=Le compte y est déjà", "personne=Personne n'attend de bêtes")]
        public static string Refus() => AbattoirCentral.DernierRefus;

        [YarnFunction("abattoir_bilan"), MotDialogue("AbattoirBilan", "abattoir : le compte de l'employé (pour qui, ce qui manque, va te faire payer)")]
        public static string Bilan() => AbattoirCentral.DernierBilan;
    }
}
