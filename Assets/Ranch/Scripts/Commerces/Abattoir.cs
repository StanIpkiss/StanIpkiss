using UnityEngine;

namespace Ranch
{
    // L'abattoir : il prend n'importe quelle bête, mais au prix au kilo le plus bas,
    // sans regarder la qualité de l'élevage.
    public class Abattoir : Acheteur
    {
        public override string NomAffiche => "l'abattoir";
        public override string Titre => "Abattoir";

        // Ses prix de départ (les plus bas), posés à l'ajout du composant.
        void Reset()
        {
            prixParKgVache = 1.5f;
            prixParKgTaureau = 1.8f;
        }

        protected override int PrixPropose(Boeuf bete) => Mathf.RoundToInt(bete.Poids * PrixAuKg(bete));

        public override string DetailPrix(Boeuf bete) => $"{bete.Poids:0} kg × {PrixAuKg(bete):0.##} €/kg ({Genre(bete)})";
    }
}
