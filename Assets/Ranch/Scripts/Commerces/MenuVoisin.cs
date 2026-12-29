using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // CHEZ LE VOISIN (essai « Le ranch qui grandit », 2026-12-29, Docs/RanchQuiGrandit.md ; Benjamin : « tu vas chez quelqu'un et après, ce service, ils viennent te couper ») :
    //  - « La forêt » : un morceau de son ranch contre des bottes de foin ; ses hommes viennent l'ouvrir (EquipeVoisin) ;
    //  - « Veaux » : de quoi remplir ses pâturages. Payé, le veau attend au PC, comme au marché.
    // Sur le PNJ (VendeurMenu l'ouvre depuis son dialogue), sans panneau : l'interface des commerces.
    public class MenuVoisin : MenuMagasin
    {
        [SerializeField] string titre = "Chez le voisin";
        [SerializeField] Bovin modeleVache, modeleTaureau;
        [SerializeField] Sprite imageForet, imageVeauFemelle, imageVeauMale;

        protected override string Titre => titre;

        protected override List<Produit> Produits()
        {
            var liste = new List<Produit>();
            var foret = ForetRanch.Actuelle;
            var equipe = EquipeVoisin.Actuelle;
            if (!foret || !equipe) return liste;
            int prix = equipe.Prix, manque = prix - equipe.TasDuRanch.Disponibles;
            string bottes = Bottes(prix);
            foreach (var m in foret.Morceaux)
            {
                if (m.Ouvert) continue;
                var ici = m;
                int troncs = 0;
                foreach (var a in m.Arbres) if (a.Debout && a.Grand) troncs++;
                liste.Add(new Produit
                {
                    groupe = "La forêt",
                    nom = char.ToUpper(m.Nom[0]) + m.Nom.Substring(1),
                    image = imageForet,
                    prixTexte = bottes,
                    verbe = "Donner",
                    question = "Lui donner {0} ?",
                    detailQuestion = "Ses hommes ouvrent ce morceau de forêt.",
                    details = $"{m.Restants} arbres · {troncs} troncs pour toi",
                    description = "Ses hommes viennent l'ouvrir et rangent le bois sur ton tas. Ils repartent avec le foin.",
                    refus = equipe.Morceau == m ? "Ses hommes y sont déjà" : equipe.Occupee ? "Ses hommes sont pris" : manque == 1 ? "Il te manque 1 botte" : manque > 1 ? $"Il te manque {manque} bottes" : null,
                    limite = 1,
                    donnerOuEchoue = () => equipe.Commander(ici),
                });
            }
            Veau(liste, "Veau femelle", modeleVache, Bovin.Sexe.Vache, imageVeauFemelle, foret.Zone);
            Veau(liste, "Veau mâle", modeleTaureau, Bovin.Sexe.Taureau, imageVeauMale, foret.Zone);
            return liste;
        }

        static string Bottes(int n) => n == 1 ? "1 botte" : $"{n} bottes";

        // Les places de ses pâturages, moins ses bêtes et celles qui attendent au PC.
        static int PlacesLibres(ZoneRanch zone, out bool unPaturage)
        {
            int n = 0;
            unPaturage = false;
            foreach (var p in Paturage.Tous)
            {
                if (!p || !p.Achete) continue;
                unPaturage = true;
                n += Mathf.Max(0, p.CapaciteBetes - p.Occupants);
            }
            return n - zone.BetesEnAttente.Count;
        }

        void Veau(List<Produit> liste, string nom, Bovin modele, Bovin.Sexe sexe, Sprite image, ZoneRanch zone)
        {
            if (!modele) return;
            int places = PlacesLibres(zone, out bool unPaturage);
            liste.Add(new Produit
            {
                groupe = "Veaux",
                nom = nom,
                image = image,
                prix = modele.PrixAchatVeau,
                details = $"{modele.PoidsNaissance:0} kg · adulte en {modele.MinutesCroissance:0} min",
                description = "Il t'attend au PC de ton ranch : tu choisis dans quel pâturage le mettre.",
                refus = !unPaturage ? "Construis d'abord un pâturage" : places <= 0 ? "Tes pâturages sont pleins" : null,
                limite = Mathf.Max(1, places),
                annonce = $"{nom} : livré à ton ranch",
                donner = () => zone.RecevoirBete(sexe, true),
            });
        }

#if UNITY_EDITOR
        public void Configurer(ReglagesRanch sesReglages, string sonTitre, Bovin vache, Bovin taureau, Sprite foret, Sprite femelle, Sprite male)
        {
            reglages = sesReglages;
            titre = sonTitre;
            modeleVache = vache;
            modeleTaureau = taureau;
            imageForet = foret;
            imageVeauFemelle = femelle;
            imageVeauMale = male;
        }
#endif
    }
}
