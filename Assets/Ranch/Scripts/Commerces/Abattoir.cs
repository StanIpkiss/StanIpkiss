using UnityEngine;

namespace Ranch
{
    // L'abattoir : il prend n'importe quelle bête, mais au prix au kilo le plus bas,
    // sans regarder la qualité de l'élevage.
    public class Abattoir : Acheteur
    {
        public override string NomAffiche => "l'abattoir";
        public override string Titre => "Abattoir";

        protected override float PrixAuKg(Bovin bete) => bete.PrixKgAbattoir;

        // Un veau est payé à prix fixe (celui de son prefab) ; un adulte, au poids.
        protected override int PrixPropose(Bovin bete) =>
            bete.EstAdulte ? Mathf.RoundToInt(bete.Poids * PrixAuKg(bete)) : bete.PrixVenteVeau;

        public override string DetailPrix(Bovin bete) => bete.EstAdulte
            ? $"{bete.Poids:0} kg × {PrixAuKg(bete):0.##} €/kg ({Genre(bete)})"
            : $"Veau {(bete.SexeBete == Bovin.Sexe.Taureau ? "mâle" : "femelle")} : prix fixe";
    }
}
