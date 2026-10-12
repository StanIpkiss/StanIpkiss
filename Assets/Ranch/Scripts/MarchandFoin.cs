using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Le marchand de foin (son magasin s'ouvre avec [E]) : on lui paie un stock, il le pose sur son tas,
    // puis on le charge à la fourche dans la camionnette.
    public class MarchandFoin : MenuMagasin
    {
        [Tooltip("Le tas (payant) où le stock acheté est posé.")]
        [SerializeField] Fournisseur tas;
        [SerializeField] Sprite image;

        int prixImpose = -1;

        // Le tutoriel fixe le prix d'un stock de foin.
        public void ImposerPrix(int prix) => prixImpose = prix;
        int Prix => prixImpose >= 0 ? prixImpose : reglages.prixStockFoin;

        protected override string Titre => "Magasin d'alimentation";

        protected override List<Produit> Produits() => new List<Produit>
        {
            new Produit
            {
                groupe = "Foin",
                nom = $"Stock de {tas.Nourriture.Nom}",
                image = image,
                prix = Prix,
                details = $"Quantité : {reglages.foinParAchat:0} · sur le tas : {tas.Quantite:0}",
                description = "Posé sur le tas de la cour, à côté. Gare le pick-up sur la planche et charge-le à la fourche, puis vide-le dans le stock de la grange.",
                limite = 10,
                donner = () => tas.Livrer(reglages.foinParAchat),
            },
        };
    }
}
