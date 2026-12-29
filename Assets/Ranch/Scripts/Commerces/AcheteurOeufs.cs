using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // CELUI QUI PREND SES ŒUFS EN VILLE (essai « Le ranch qui grandit », 2026-12-29) : le premier argent, tous les jours, avant d'avoir des bêtes. Il achète ceux des paniers de
    // l'inventaire, jamais plus que ce qu'il vend dans une journée. Sur le PNJ (VendeurMenu l'ouvre depuis son dialogue), sans panneau : l'interface des commerces.
    public class AcheteurOeufs : MenuMagasin
    {
        [SerializeField] string titre = "Œufs frais";
        [Tooltip("Œufs qu'il prend par jour, jamais plus.")]
        [SerializeField, Min(1)] int parJour = 20;
        [Tooltip("Prix d'un œuf ($) ; −1 : celui des réglages du jeu.")]
        [SerializeField] int prixDUnOeuf = -1;
        [SerializeField] Sprite image;

        int jour = -1, prisAujourdhui;

        int Reste
        {
            get
            {
                if (jour != Temps.JourActuel) { jour = Temps.JourActuel; prisAujourdhui = 0; }
                return Mathf.Max(0, parJour - prisAujourdhui);
            }
        }

        protected override string Titre => titre;

        protected override List<Produit> Produits()
        {
            var liste = new List<Produit>();
            if (!mains || !reglages) return liste;
            int oeufs = 0;
            foreach (var o in mains.Inventaire.Cases) if (o is Panier p) oeufs += p.Oeufs;
            liste.Add(new Produit
            {
                groupe = "Vendre",
                nom = "Œuf",
                image = image,
                prix = prixDUnOeuf >= 0 ? prixDUnOeuf : reglages.PrixAuPalier(reglages.prixOeuf),
                vente = true,
                limite = Mathf.Min(oeufs, Reste),
                refus = Reste == 0 ? "Il en a assez pour aujourd'hui" : null,
                details = $"{oeufs} dans tes paniers · il en prend encore {Reste} aujourd'hui",
                description = "Il prend les œufs de tes paniers, tous les jours.",
                donner = Prendre,
            });
            return liste;
        }

        void Prendre()
        {
            foreach (var o in mains.Inventaire.Cases)
                if (o is Panier p && p.RetirerOeuf())
                {
                    prisAujourdhui++;
                    if (ForetRanch.Actuelle && prisAujourdhui == 1) ForetRanch.Actuelle.Noter($"il vend des œufs en ville (jour {jour})");
                    return;
                }
        }

#if UNITY_EDITOR
        public void Configurer(ReglagesRanch sesReglages, string sonTitre, int oeufsParJour, Sprite sonImage)
        {
            reglages = sesReglages;
            titre = sonTitre;
            parJour = oeufsParJour;
            image = sonImage;
        }
#endif
    }
}
