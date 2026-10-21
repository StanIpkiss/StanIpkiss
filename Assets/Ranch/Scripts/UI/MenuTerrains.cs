using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // L'agence foncière : un produit par niveau de terrain de ReglagesRanch. À l'achat, le joueur choisit
    // la propriété où l'envoyer ; le terrain l'y attend, et il l'installe depuis le PC de cette propriété.
    public class MenuTerrains : MenuMagasin
    {
        [SerializeField] Propriete propriete;
        [Tooltip("Une image par niveau de terrain, dans l'ordre de ReglagesRanch.")]
        [SerializeField] Sprite[] images;

        protected override string Titre => $"Agence foncière · tes pâturages : {propriete.Terrains} / {propriete.TerrainsMax}";

        protected override List<Produit> Produits()
        {
            var liste = new List<Produit>();
            var offres = reglages.niveauxTerrain;
            var zones = ZoneRanch.Toutes;
            var destinations = new List<Destination>();
            foreach (var zone in zones)
                destinations.Add(new Destination
                {
                    nom = zone.Nom,
                    details = $"{zone.Taille.x:0} × {zone.Taille.y:0} m · {zone.TerrainsEnAttente.Count} pâturage(s) à installer",
                    annonce = $"envoyé à {zone.Nom}. Installe-le depuis le PC de la propriété",
                });
            for (int i = 0; i < offres.Length; i++)
            {
                var offre = offres[i];
                int niveau = i + 1;
                liste.Add(new Produit
                {
                    groupe = "Pâturages",
                    nom = ObjetAPoser.Nom(TypeObjet.Terrain, niveau),
                    image = i < images.Length ? images[i] : null,
                    prix = offre.prix,
                    refus = propriete.Refus() ?? (zones.Count == 0 ? "Aucune propriété où l'installer" : null),
                    limite = propriete.TerrainsMax - propriete.Terrains,
                    details = $"{offre.taille.x:0} × {offre.taille.y:0} m · {offre.maxBetes} bêtes max",
                    description = "Un pâturage clôturé, avec son abreuvoir et son râtelier. À l'achat, choisis la propriété où l'envoyer : tu l'installeras depuis le PC de cette propriété.",
                    destinations = destinations,
                    donnerA = destination => zones[destination].RecevoirTerrain(niveau),
                });
            }
            // Les poulaillers : le même trajet (choisir la propriété, puis l'installer depuis son PC).
            string[] nomsPoulaillers = { "Petit poulailler", "Poulailler moyen", "Grand poulailler" };
            for (int rang = 1; rang <= Mathf.Min(propriete.ModelesPoulailler, nomsPoulaillers.Length); rang++)
            {
                int r = rang;
                var modele = propriete.ModelePoulailler(r);
                var deplacable = modele ? modele.GetComponent<Deplacable>() : null;
                liste.Add(new Produit
                {
                    groupe = "Poulaillers",
                    nom = nomsPoulaillers[r - 1],
                    image = deplacable ? deplacable.Image : null,
                    prix = reglages.PrixPoulailler(r),
                    refus = zones.Count == 0 ? "Aucune propriété où l'installer" : null,
                    details = $"{modele.MaxPoules} poules au plus · {modele.NombreDeNids} nids",
                    description = "Un enclos avec sa cabane, ses nids, sa mangeoire, son abreuvoir et son coffre. Sans poules : fais couver des œufs pour les faire naître. À l'achat, choisis la propriété où l'envoyer : tu l'installeras depuis son PC.",
                    destinations = destinations,
                    donnerA = destination => zones[destination].RecevoirPoulailler(r),
                });
            }
            return liste;
        }
    }
}
