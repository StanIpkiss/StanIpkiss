using System.Collections.Generic;

namespace Ranch
{
    // LE GUICHET DU BUREAU DU COMTÉ (2026-12-04, BureauDuComte, Docs/Commandes.md) : les permis de vente (`ReglagesRanch.permisVente`), au
    // prix officiel ; refusé : déjà à toi, ou pas assez de renommée.
    public class MenuBureauComte : MenuMagasin
    {
        protected override string Titre => "Bureau du comté";

        protected override List<Produit> Produits()
        {
            var liste = new List<Produit>();
            var r = ReglagesRanch.Charges;
            if (!r || r.permisVente == null) return liste;
            foreach (var p in r.permisVente)
            {
                if (p == null || string.IsNullOrEmpty(p.nom)) continue;
                string nom = p.nom;
                liste.Add(new Produit
                {
                    groupe = "Permis",
                    nom = nom,
                    prix = p.prix,
                    limite = 1,
                    refus = BureauDuComte.Refus(p),
                    details = $"Renommée requise : {p.renommeeRequise:0}",
                    description = p.description,
                    donnerOuEchoue = () => BureauDuComte.Delivrer(nom),
                });
            }
            return liste;
        }
    }
}
