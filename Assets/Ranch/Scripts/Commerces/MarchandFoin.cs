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

        protected override List<Produit> Produits()
        {
            var produits = new List<Produit>();
            if (!reglages)
            {
                Debug.LogError("Ranch : le marchand de foin n'a pas de réglages : menu « Ranch > Mettre à jour les prefabs et les scènes ».", this);
                return produits;
            }
            // Sans son tas (lien vide dans la scène), il ne vend que les graines.
            if (tas) produits.Add(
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
                });
            // Les sacs de graines des poules (réglages : un prefab par taille).
            foreach (var sac in reglages.sacsGraines)
            {
                if (!sac) continue;
                produits.Add(new Produit
                {
                    groupe = "Graines (poules)",
                    nom = sac.NomProduit,
                    image = sac.Image,
                    prix = reglages.PrixSac(sac),
                    details = $"{sac.Contenance:0} kg de graines",
                    description = "Dans ton inventaire. Sac en main, vise la mangeoire d'un poulailler et verse-le : les poules qui ont faim viennent picorer.",
                    versInventaire = true,
                    donner = () => mains.Inventaire.Ajouter(sac.Nouveau()),
                });
            }
            // Il rachète les œufs des paniers de l'inventaire du joueur.
            int oeufs = OeufsAVendre(out var panierImage);
            produits.Add(new Produit
            {
                groupe = "Vendre",
                nom = "Œuf",
                image = panierImage,
                prix = reglages.PrixAuPalier(reglages.prixOeuf),   // (2026-12-08) × le palier de renommée du joueur
                vente = true,
                limite = oeufs,
                details = oeufs > 0 ? $"{oeufs} œuf{(oeufs > 1 ? "s" : "")} dans tes paniers" : "Aucun œuf dans tes paniers",
                description = "Le marchand rachète les œufs des paniers de ton inventaire. Ramasse-les dans les nids du poulailler, panier en main.",
                donner = RetirerUnOeuf,
            });
            return produits;
        }

        // Les œufs de tous les paniers de l'inventaire (et l'image d'un panier, pour la fiche).
        int OeufsAVendre(out Sprite imagePanier)
        {
            int total = 0;
            imagePanier = null;
            foreach (var objet in mains.Inventaire.Cases)
                if (objet is Panier panier)
                {
                    total += panier.Oeufs;
                    if (!imagePanier) imagePanier = panier.Image;
                }
            return total;
        }

        void RetirerUnOeuf()
        {
            foreach (var objet in mains.Inventaire.Cases)
                if (objet is Panier panier && panier.RetirerOeuf()) return;
        }
    }
}
