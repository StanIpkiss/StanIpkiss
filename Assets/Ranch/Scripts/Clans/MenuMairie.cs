using System.Collections.Generic;

namespace Ranch
{
    // LE GUICHET DE LA MAIRIE (2026-12-03, boucle des clans : BoucleClans, Docs/BoucleClans.md) : l'employée vend les PERMIS, honnêtement :
    // il faut la renommée requise et le prix officiel (ReglagesRanch.permis). Refusé : déjà à toi, ou pas assez de renommée.
    public class MenuMairie : MenuMagasin
    {
        protected override string Titre => "Mairie de Beckwood";

        protected override List<Produit> Produits()
        {
            var liste = new List<Produit>();
            for (int i = 0; i < 4; i++)
            {
                var p = (BoucleClans.Permis)i;
                if (p == BoucleClans.Permis.Commerce) continue;   // (on n'achète plus de commerces : 2026-12-16)
                var regle = BoucleClans.Regle(p);
                if (regle == null) continue;
                float renommee = BoucleClans.RenommeeJoueur;
                string refus = BoucleClans.A(p) ? "Déjà à toi"
                    : renommee < regle.renommeeRequise ? $"Il faut {regle.renommeeRequise:0} de renommée (tu as {renommee:0})" : null;
                liste.Add(new Produit
                {
                    groupe = "Permis",
                    nom = regle.nom,
                    prix = regle.prix,
                    limite = 1,
                    refus = refus,
                    details = $"Renommée requise : {regle.renommeeRequise:0}",
                    description = regle.description,
                    donnerOuEchoue = () => BoucleClans.Obtenir(p),
                });
            }
            return liste;
        }
    }
}
