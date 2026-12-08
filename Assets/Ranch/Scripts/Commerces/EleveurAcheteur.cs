using UnityEngine;

namespace Ranch
{
    // L'ÉLEVEUR d'un ranch qui commande des bêtes (2026-12-07, Benjamin : « un éleveur à l'enclos » ; Docs/CommandesBetes.md). Il attend à
    // côté de l'enclos de livraison de son ranch, posé en jeu par CommandesBetes ; on lui parle, « Voir les bêtes » (action « Ouvrir sa
    // boutique ») ouvre le même menu de vente que le boucher (MenuBoucher), avec la colonne « Commande ». Il n'achète QUE ce qu'il a
    // commandé : aucun palier à lui.
    public class EleveurAcheteur : Acheteur
    {
        // Le client qu'il représente (« Le ranch du fleuve ») : le nom en haut de son menu. Donné par CommandesBetes quand il le pose.
        public string Client { get; set; }

        static readonly Boucher.Palier[] Aucun = new Boucher.Palier[0];
        protected override Boucher.Palier[] PaliersPropres => Aucun;

        protected override float PrixAuKg(Bovin bete) => 0f;
        public override string NomAffiche => "l'éleveur";
        public override string Titre => "Éleveur";
        protected override string NomBoutiqueParDefaut => string.IsNullOrEmpty(Client) ? Titre : Client;
        public override string Refus(Bovin bete) => "Il n'achète que ce qu'il a commandé.";
        protected override int PrixPropose(Bovin bete) => 0;
        public override string DetailPrix(Bovin bete) => Refus(bete);
        public override string PhraseDonne => "L'éleveur vous en donne {0}.";
        public override string BoutonVendre => "Vendre à l'éleveur";
        protected override bool AvecFicheDeVente => false;

        public override void OuvrirVente(Mains mains)
        {
            if (BeteApportee(mains)) MenuBoucher.Ouvrir(this, mains);
        }
    }
}
