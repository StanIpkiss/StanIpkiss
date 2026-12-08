using UnityEngine;

namespace Ranch
{
    // L'abattoir : il prend n'importe quelle bête, mais au prix au kilo le plus bas,
    // sans regarder la qualité de l'élevage.
    public class Abattoir : Acheteur
    {
        public override string NomAffiche => "l'abattoir";
        public override string Titre => "Abattoir";

        // (× le facteur du marché, 2026-12-03 : le jour où les Hill livrent leurs bêtes, BoucleClans ; 1 sinon)
        protected override float PrixAuKg(Bovin bete) => bete.PrixKgAbattoir * Facteur;

        // Son menu (2026-11-11, Benjamin : « re fais le même que le boucher ») : MenuBoucher, un seul palier (il prend tout).
        protected override string NomBoutiqueParDefaut => "Abattoir de Beckwood";
        public override string PhraseDonne => "L'abattoir vous en donne {0}.";
        public override string BoutonVendre => "Vendre à l'abattoir";
        protected override bool AvecFicheDeVente => false;

        public override void OuvrirVente(Mains mains)
        {
            if (BeteApportee(mains)) MenuBoucher.Ouvrir(this, mains);
        }

        // Un veau est payé à prix fixe (celui de son prefab) ; un adulte, au poids.
        protected override int PrixPropose(Bovin bete) =>
            bete.EstAdulte ? Mathf.RoundToInt(bete.Poids * PrixAuKg(bete)) : Mathf.RoundToInt(bete.PrixVenteVeau * FacteurPalier);

        public override string DetailPrix(Bovin bete) => bete.EstAdulte
            ? $"{bete.Poids:0} kg × {PrixAuKg(bete):0.##} €/kg ({Genre(bete)})"
            : $"Veau {(bete.SexeBete == Bovin.Sexe.Taureau ? "mâle" : "femelle")} : prix fixe";
    }
}
