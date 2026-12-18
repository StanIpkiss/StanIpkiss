using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE SHÉRIF, À SON BUREAU (2026-12-03, boucle des clans : BoucleClans, Docs/BoucleClans.md ; le pilier CORROMPRE de son GDD) : il
    // « arrange » un permis sans regarder ta renommée, moins cher ; mais tu dois une FAVEUR aux Hill (le prix officiel), qu'ils prennent
    // sur tes ventes, et ça peut se savoir. On peut aussi régler la faveur d'un coup.
    public class MenuSherif : MenuMagasin
    {
        protected override string Titre => "Bureau du shérif";

        protected override List<Produit> Produits()
        {
            var liste = new List<Produit>();
            var r = ReglagesRanch.Charges;
            for (int i = 0; i < 4; i++)
            {
                var p = (BoucleClans.Permis)i;
                if (p == BoucleClans.Permis.Commerce) continue;   // (on n'achète plus de commerces : 2026-12-16)
                var regle = BoucleClans.Regle(p);
                if (regle == null) continue;
                liste.Add(new Produit
                {
                    groupe = "Arranger un permis",
                    nom = regle.nom,
                    prix = BoucleClans.PrixArrange(p),
                    limite = 1,
                    refus = BoucleClans.A(p) ? "Déjà à toi" : null,
                    details = $"Tu devras {regle.prix} $ aux Hill",
                    description = r ? $"Sans passer par la mairie. Les Hill prendront {Mathf.RoundToInt(r.partVentesHill * 100f)} % de chaque bête vendue jusqu'à ce que ta dette soit réglée."
                                    : regle.description,
                    donnerOuEchoue = () => BoucleClans.Arranger(p),
                });
            }
            int faveur = Mathf.CeilToInt(BoucleClans.Faveur);
            liste.Add(new Produit
            {
                groupe = "Ta dette envers les Hill",
                nom = "Régler ta dette",
                prix = faveur,
                limite = 1,
                refus = faveur <= 0 ? "Tu ne leur dois rien" : null,
                details = faveur > 0 ? $"Reste : {faveur} $" : "",
                description = "Tes permis arrangés deviennent propres.",
                donnerOuEchoue = BoucleClans.ReglerFaveur,
            });
            return liste;
        }
    }
}
