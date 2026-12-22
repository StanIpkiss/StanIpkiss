using Yarn.Unity;

namespace Ranch
{
    // Ce que lit le dialogue « AbattoirRefuse » (AbattoirCentral : une bête n'entre pas dans l'enclos).
    public static class DialoguesAbattoir
    {
        [YarnFunction("abattoir_refus"), SelonDialogue("Selon pourquoi l'abattoir refuse la bête…", "legere=Trop légère", "sexe=Pas ce qui est commandé (vache ou taureau)", "trop=Le compte y est déjà", "personne=Personne n'attend de bêtes")]
        public static string Refus() => AbattoirCentral.DernierRefus;
    }
}
