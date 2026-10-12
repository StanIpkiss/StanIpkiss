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

        protected override string Titre => $"Agence foncière · tes terrains : {propriete.Terrains} / {propriete.TerrainsMax}";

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
                    details = $"{zone.Taille.x:0} × {zone.Taille.y:0} m · {zone.TerrainsEnAttente.Count} terrain(s) à installer",
                    annonce = $"envoyé à {zone.Nom}. Installe-le depuis le PC de la propriété",
                });
            for (int i = 0; i < offres.Length; i++)
            {
                var offre = offres[i];
                int niveau = i + 1;
                liste.Add(new Produit
                {
                    groupe = "Terrains",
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
            return liste;
        }
    }
}
