using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Le marché aux bêtes : veaux et adultes (reproducteurs), prix dans ReglagesRanch.
    // La bête achetée apparaît devant l'étal, déjà au licol du joueur.
    public class MenuMarche : MenuMagasin
    {
        static readonly (string nom, Boeuf.Sexe sexe, bool veau, string description)[] Offres =
        {
            ("Veau femelle", Boeuf.Sexe.Vache, true, "Une jeune femelle. Adulte et bien nourrie, elle fera des veaux avec un taureau du même pâturage."),
            ("Veau mâle", Boeuf.Sexe.Taureau, true, "Un jeune mâle. Engraissé, un taureau se vend plus cher au kilo qu'une vache."),
            ("Vache adulte", Boeuf.Sexe.Vache, false, "Une reproductrice, prête à faire des veaux avec un taureau adulte du même pâturage."),
            ("Taureau adulte", Boeuf.Sexe.Taureau, false, "Un reproducteur : il féconde les vaches adultes de son pâturage. Le plus cher au kilo à la vente."),
        };

        [Tooltip("Prefab de la bête.")]
        [SerializeField] Boeuf modele;
        [Tooltip("Où apparaît la bête achetée.")]
        [SerializeField] Transform pointArrivee;
        [Tooltip("Une image par offre : veau femelle, veau mâle, vache adulte, taureau adulte.")]
        [SerializeField] Sprite[] images;

        int prixVeauImpose = -1;

        // Le tutoriel fixe le prix des veaux (jeune veau : 150 €).
        public void ImposerPrixVeaux(int prix) => prixVeauImpose = prix;

        // La dernière bête achetée (le tutoriel la suit jusqu'au ranch).
        public Boeuf DerniereAchetee { get; private set; }

        int Prix(int offre) => offre <= 1 && prixVeauImpose >= 0 ? prixVeauImpose : offre switch
        {
            0 => reglages.prixVeauFemelle,
            1 => reglages.prixVeauMale,
            2 => reglages.prixVacheAdulte,
            _ => reglages.prixTaureauAdulte,
        };

        protected override string Titre => "Marché aux bêtes";

        // Raison pour laquelle on ne peut pas acheter (null : on peut).
        string Refus()
        {
            if (mains.BeteMenee) return $"Tu mènes déjà {mains.BeteMenee.Nom}";
            if (mains.Brouette) return mains.LibererBrouette;
            if (mains.Recipient.EnMain) return mains.LibererRecipient;
            if (mains.Pancarte) return "Remets d'abord la pancarte";
            return null;
        }

        protected override List<Produit> Produits()
        {
            var r = reglages;
            var liste = new List<Produit>();
            for (int i = 0; i < Offres.Length; i++)
            {
                var (nom, sexe, veau, description) = Offres[i];
                int offre = i;
                liste.Add(new Produit
                {
                    groupe = veau ? "Veaux" : "Adultes (reproducteurs)",
                    nom = nom,
                    image = i < images.Length ? images[i] : null,
                    prix = Prix(i),
                    refus = Refus(),
                    // Une seule bête au licol à la fois.
                    limite = 1,
                    details = veau ? $"{r.poidsNaissance:0} kg · adulte en {r.minutesCroissance:0} min" : $"{r.poidsDepart:0} kg · adulte",
                    description = description + " Achetée, la bête apparaît devant l'étal et te suit au licol.",
                    donner = () =>
                    {
                        var bete = Instantiate(modele, pointArrivee.position, pointArrivee.rotation);
                        bete.PreparerAchat(sexe, veau, mains);
                        DerniereAchetee = bete;
                        Fermer();
                    },
                });
            }
            return liste;
        }
    }
}
