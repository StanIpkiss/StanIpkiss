using UnityEngine;

namespace Ranch
{
    // L'abattoir : il prend toute bête d'au moins `poidsMin` kg (2026-12-17, Benjamin ; un veau, à prix fixe, quel que soit son poids), mais au prix au kilo le plus bas,
    // sans regarder la qualité de l'élevage.
    public class Abattoir : Acheteur
    {
        [Tooltip("Il ne prend pas une bête adulte plus légère (kg).")]
        [SerializeField, Min(0f)] float poidsMin = 350f;
        public float PoidsMin => poidsMin;

        // (2026-12-30, prototype des croisements) une bête de race : adulte et en bonne santé, quel que soit son poids ; plus elle est grosse, plus elle paie.
        public override string Refus(Bovin bete) => bete.Race ? RefusDeRace(bete) : bete.EstAdulte && bete.Poids < poidsMin ? $"Trop légère : {poidsMin:0} kg et plus" : null;
        static string RefusDeRace(Bovin bete) => !bete.EstAdulte ? "Trop jeune" : bete.Sante < bete.Race.reglages.santeMin ? "Pas en bonne santé" : null;
        protected override bool PoidsRempliAuPalier(Bovin bete, Boucher.Palier p) => Refus(bete) == null;
        protected override string TexteExigencePropre(int critere, Boucher.Palier p) =>
            critere == 1 && poidsMin > 0f ? $"{poidsMin:0} kg et plus" : base.TexteExigencePropre(critere, p);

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
