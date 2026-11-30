using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La boutique du VENDEUR DE PÂTURAGES (2026-11-29, Benjamin : « fais les deux commerçants, pâturage et foin chez Reed Feed ») :
    // les 4 niveaux de pâturage de ReglagesRanch (taille, bêtes max, prix : 300 / 1 200 / 2 000 / 2 600 $). Acheté, le pâturage va dans le
    // stock de la propriété du joueur (ZoneRanch.DuJoueur, comme un poulailler chez Reed) et s'installe depuis son PC (modèles :
    // Propriete.ModeleDeTerrain). Pas de nombre maximum ici : la place sur le terrain, au PC, décide.
    // Sauvé : un pâturage pas encore installé (ZoneRanch.TerrainsEnAttente) et un pâturage posé (Sauvegarde.terrainsPoses), comme avant.
    public class VentePaturages : MenuMagasin
    {
        [SerializeField] string titreMagasin = "Pâturages";

        protected override string Titre => titreMagasin;

        protected override List<Produit> Produits()
        {
            var liste = new List<Produit>();
            if (!reglages) return liste;
            var zone = ZoneRanch.DuJoueur();
            var offres = reglages.niveauxTerrain;
            for (int i = 0; i < offres.Length; i++)
            {
                int niveau = i + 1;
                var offre = offres[i];
                var modele = Propriete.ModeleDeTerrain(niveau);
                var emprise = modele ? modele.GetComponent<Deplacable>() : null;
                string nom = ObjetAPoser.Nom(TypeObjet.Terrain, niveau);
                liste.Add(new Produit
                {
                    groupe = "Pâturages",
                    nom = nom,
                    image = emprise ? emprise.Image : null,
                    prix = offre.prix,
                    limite = 99,
                    refus = !zone ? "Aucune propriété où l'installer" : !modele ? "Pas de modèle de pâturage" : null,
                    details = $"{offre.taille.x:0} × {offre.taille.y:0} m · {offre.maxBetes} bêtes max",
                    description = "Un pâturage clôturé, avec son abreuvoir et son râtelier.",
                    annonce = zone ? $"{nom} : livré à {zone.Nom}" : null,
                    donnerOuEchoue = () =>
                    {
                        var z = ZoneRanch.DuJoueur();
                        if (!z) return false;
                        z.RecevoirTerrain(niveau);
                        return true;
                    },
                });
            }
            return liste;
        }
    }
}
