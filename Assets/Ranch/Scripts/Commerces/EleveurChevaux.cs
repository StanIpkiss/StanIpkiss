using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // L'ÉLEVEUR DE CHEVAUX (2026-12-02, Docs/BoucleJouable.md : « le cheval vient d'un éleveur qui en vend ; il vit dans une écurie à
    // acheter » ; Benjamin le place lui-même : « Ranch > PNJ > Poser l'éleveur de chevaux ici »). Sa boutique (l'interface des commerces) :
    //  - l'ÉCURIE (ReglagesRanch.prixEcurie) : livrée au stock de la propriété du joueur, posée depuis son PC, comme la grange ;
    //  - les CHEVAUX, un par race (ReglagesRanch.chevauxEnVente, prix FICTIFS), déjà débourrés (règle du 2026-10-29) : ils attendent au
    //    stock du PC (ZoneRanch.ChevauxEnAttente) ; au PC, on les met dans un box libre de l'écurie qu'on choisit (PosteDeGestion).
    // Un cheval acheté est sauvé et recréé au chargement (ChevalSauve.achete).
    public class EleveurChevaux : MenuMagasin
    {
        static readonly string[] NomsDeChevaux =
        {
            "Dakota", "Scout", "Pépite", "Cassidy", "Bandit", "Willow", "Ranger", "Sierra", "Maverick", "Comanche",
            "Duke", "Daisy", "Blue", "Cheyenne", "Rusty", "Lucky", "Apache", "Sundance", "Cody", "Belle",
        };

        ReglagesRanch R => ReglagesRanch.Charges;

        protected override string Titre => "Éleveur de chevaux";

        protected override List<Produit> Produits()
        {
            var liste = new List<Produit>();
            var r = R;
            if (!r) return liste;
            var zone = ZoneRanch.DuJoueur();
            if (r.modeleEcurie)
                liste.Add(new Produit
                {
                    groupe = "Écurie",
                    nom = "Écurie",
                    prix = r.prixEcurie,
                    limite = 99,
                    refus = zone ? null : "Aucune propriété où l'installer",
                    details = $"{r.modeleEcurie.GetComponentsInChildren<BoxCheval>(true).Length} box pour tes chevaux",
                    description = "Des box pour tes chevaux : livrée à ton terrain, tu la poses depuis ton PC.",
                    annonce = zone ? $"Écurie : livrée à {zone.Nom}" : null,
                    donnerOuEchoue = () =>
                    {
                        var z = ZoneRanch.DuJoueur();
                        if (!z) return false;
                        z.RecevoirEcurie();
                        return true;
                    },
                });

            if (r.modeleCarriere)
                liste.Add(new Produit
                {
                    groupe = "Écurie",
                    nom = "Carrière",
                    prix = r.prixCarriere,
                    limite = 99,
                    refus = zone ? null : "Aucune propriété où l'installer",
                    details = "Sable, obstacles, piste",
                    description = "Le manège de sable pour dresser tes chevaux : livrée à ton terrain, tu la poses depuis ton PC.",
                    annonce = zone ? $"Carrière : livrée à {zone.Nom}" : null,
                    donnerOuEchoue = () =>
                    {
                        var z = ZoneRanch.DuJoueur();
                        if (!z) return false;
                        z.RecevoirCarriere();
                        return true;
                    },
                });

            // (2026-12-02, 2e version, Benjamin : « on doit acheter une écurie, revenir pour re-acheter un cheval… ça ne va pas ») : le
            // cheval acheté attend au STOCK du PC, comme une bête du marché ; au PC, on le met dans l'écurie qu'on choisit. Plus besoin d'écurie
            // pour l'acheter.
            string refus = !r.modeleCheval ? "L'éleveur n'a pas de cheval à vendre" : zone ? null : "Aucune propriété où l'installer";
            if (r.chevauxEnVente != null)
                foreach (var offre in r.chevauxEnVente)
                {
                    if (offre == null) continue;
                    var o = offre;
                    liste.Add(new Produit
                    {
                        groupe = "Chevaux",
                        nom = o.nom,
                        prix = o.prix,
                        limite = 99,
                        refus = refus,
                        details = "Déjà débourré",
                        description = o.description,
                        annonce = $"{o.nom} : dans le stock de ton PC",
                        donnerOuEchoue = () => Livrer(o),
                    });
                }
            return liste;
        }

        // Le cheval acheté attend au stock de la propriété du joueur, avec son nom ; le PC le crée dans un box libre de l'écurie choisie.
        bool Livrer(ChevalEnVente offre)
        {
            var z = ZoneRanch.DuJoueur();
            if (!z || !R || !R.modeleCheval) return false;
            string nom = NomLibre();
            z.RecevoirCheval(offre.race, nom);
            Debug.Log($"Ranch : éleveur : {offre.nom} acheté ({offre.prix} $) : « {nom} » attend dans le stock de {z.Nom} (à mettre dans une écurie au PC).");
            return true;
        }

        // Un nom pas encore pris (ni par un cheval de la scène, ni par un cheval qui attend au stock).
        public static string NomLibre()
        {
            var pris = new HashSet<string>();
            foreach (var c in Cheval.Tous) if (c) pris.Add(c.name);
            foreach (var z in ZoneRanch.Toutes) if (z) foreach (var s in z.ChevauxEnAttente) pris.Add(s.nom);
            foreach (var n in NomsDeChevaux) if (!pris.Contains(n)) return n;
            for (int i = 2; ; i++) if (!pris.Contains($"Cheval {i}")) return $"Cheval {i}";
        }

        // Le nom de la race en boutique (« Quarter Horse »…).
        public static string NomRace(RaceCheval race)
        {
            var r = ReglagesRanch.Charges;
            if (r && r.chevauxEnVente != null) foreach (var o in r.chevauxEnVente) if (o != null && o.race == race) return o.nom;
            return race.ToString();
        }
    }
}
