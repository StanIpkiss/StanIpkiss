using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ranch
{
    // REVENDRE CE QU'ON A ACHETÉ (2026-12-08, Benjamin : « le joueur peut revendre ses pâturages, dans son PC, à condition qu'il n'y ait
    // aucune bête à l'intérieur ; il récupère la moitié du prix de vente » ; puis, même jour : « j'ai pas réussi à vendre un poulailler »,
    // « tout ce qu'il a acheté », en cliquant dans la vue du ranch) : pâturages achetés, poulaillers achetés, grange / écurie / carrière,
    // coffres posés. Chacun rapporte `ReglagesRanch.partRevente` (0,5) de son prix d'achat, s'il est vide :
    //  - pâturage : aucune bête ; poulailler : aucune poule, aucun œuf qui couve, son coffre vide ; bâtiment : son refus de rangement
    //    (foin, chevaux, séance) ; coffre : vide.
    //  - jamais ce qui est livré avec le ranch (la maison, le pâturage et le poulailler de départ…).
    // Ce qu'on avait ajouté dedans (abreuvoirs, grand râtelier, mangeoires) va au stock du PC (ZoneRanch.ObjetsEnAttente), à reprendre
    // dans l'inventaire. Perdus : l'eau, le foin du râtelier, les graines, les œufs des nids, l'herbe.
    // Aussi depuis le stock du PC, pour ce qui est acheté et pas encore posé (pâturage, poulailler, bâtiment).
    public static class Revente
    {
        static ReglagesRanch R => ReglagesRanch.Charges;
        static int Part(int prix) => Mathf.RoundToInt(prix * (R ? R.partRevente : 0.5f));

        static int PrixBatiment(TypeBatiment type) => !R ? 0 : type switch
        {
            TypeBatiment.Grange => R.prixGrange,
            TypeBatiment.Ecurie => R.prixEcurie,
            TypeBatiment.Carriere => R.prixCarriere,
            _ => 0,
        };

        static string Majuscule(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        // Le prix de revente de cet élément posé ; « refus » non null : il ne se vend pas (la raison, courte, sans prix si jamais vendable).
        public static int Prix(Deplacable e, out string refus)
        {
            refus = null;
            if (!e) { refus = "Introuvable"; return 0; }
            if (e.GetComponentInChildren<PosteDeGestion>(true)) { refus = "C'est ta maison"; return 0; }
            var paturage = e.GetComponent<Paturage>();
            if (paturage)
            {
                if (!paturage.Achete) { refus = "Livré avec le ranch"; return 0; }
                int betes = ZoneRanch.BetesDans(paturage);
                if (betes > 0) refus = betes == 1 ? "1 bête dedans" : $"{betes} bêtes dedans";
                return R ? Part(R.Niveau(paturage.Niveau).prix) : 0;
            }
            var poulailler = e.GetComponent<Poulailler>();
            if (poulailler)
            {
                if (poulailler.Rang <= 0) { refus = "Livré avec le ranch"; return 0; }
                int poules = poulailler.NombreDePoules;
                if (poules > 0) refus = poules == 1 ? "1 poule dedans" : $"{poules} poules dedans";
                else if (poulailler.NombreDeCouvaisons > 0) refus = "Un œuf couve";
                else if (poulailler.Coffre && poulailler.Coffre.Occupees > 0) refus = "Son coffre n'est pas vide";
                return R ? Part(R.PrixPoulailler(poulailler.Rang)) : 0;
            }
            var batiment = e.GetComponent<BatimentAchete>();
            if (batiment)
            {
                refus = Majuscule(batiment.RefusRanger());
                return Part(PrixBatiment(batiment.Type));
            }
            var coffre = e.GetComponent<CoffrePose>();
            if (coffre)
            {
                if (!coffre.Videe) refus = "Il n'est pas vide";
                return R ? Part(R.PrixCoffre(coffre.Rang)) : 0;
            }
            refus = "Livré avec le ranch";
            return 0;
        }

        // Vend cet élément posé : l'argent, ce qu'on y avait ajouté au stock, puis il disparaît. Faux : refusé.
        public static bool Vendre(Deplacable e, ZoneRanch zone)
        {
            int prix = Prix(e, out var refus);
            if (refus != null || !zone) return false;
            var rendus = new List<string>();
            void Rendre(TypeObjet type)
            {
                zone.RecevoirObjet(type, 0);
                rendus.Add(ObjetAPoser.Nom(type, 0));
            }

            var paturage = e.GetComponent<Paturage>();
            if (paturage)
            {
                foreach (var a in paturage.GetComponentsInChildren<Abreuvoir>(true))
                    if (a && a != paturage.Abreuvoir)
                        Rendre(a.Genre == GenreAbreuvoir.Double ? TypeObjet.AbreuvoirDouble : a.Genre == GenreAbreuvoir.Source ? TypeObjet.AbreuvoirSource : TypeObjet.AbreuvoirSimple);
                if (paturage.Ratelier && paturage.Ratelier.Amelioration >= 1) Rendre(TypeObjet.GrandRatelier);
            }
            var poulailler = e.GetComponent<Poulailler>();
            if (poulailler && R)
            {
                // ceux posés par le joueur : après ceux du prefab ; leur type retrouvé par le nom de leur modèle
                for (int i = poulailler.MangeoiresDOrigine; i < poulailler.Mangeoires.Count; i++)
                {
                    var m = poulailler.Mangeoires[i];
                    for (int rang = 0; m && rang < 3; rang++)
                        if (R.MangeoireDeRang(rang) && R.MangeoireDeRang(rang).name == m.name)
                        { Rendre(rang == 0 ? TypeObjet.MangeoireSimple : rang == 1 ? TypeObjet.MangeoireMoyenne : TypeObjet.MangeoireGrande); break; }
                }
                for (int i = poulailler.AbreuvoirsDOrigine; i < poulailler.Abreuvoirs.Count; i++)
                {
                    var a = poulailler.Abreuvoirs[i];
                    for (int rang = 0; a && rang < 3; rang++)
                        if (R.AbreuvoirPoule(rang) && R.AbreuvoirPoule(rang).name == a.name)
                        { Rendre(rang == 0 ? TypeObjet.AbreuvoirPouleSimple : rang == 1 ? TypeObjet.AbreuvoirPouleMoyen : TypeObjet.AbreuvoirPouleGrand); break; }
                }
            }
            if (e.TryGetComponent<PaturageCloture>(out var enclos)) enclos.Rendre(zone);   // (son foin au stock, la fourche par terre)
            Argent.Ajouter(prix);
            Debug.Log($"Ranch : vendu au PC : {e.Nom} ({e.name}) : +{prix} $ ; rendu au stock du PC : {(rendus.Count > 0 ? string.Join(", ", rendus) : "rien")}.", zone);
            e.gameObject.SetActive(false);   // (tout de suite : plus dans les listes ni dans la vue du PC)
            Object.Destroy(e.gameObject);
            return true;
        }

        // Ce qui est acheté et encore au stock du PC : son prix de revente (0 : ne se vend pas depuis le stock).
        public static int PrixEnStock(PosteDeGestion.EntreeStock s)
        {
            if (!R) return 0;
            if (s.terrain > 0) return Part(R.Niveau(s.terrain).prix);
            if (s.poulailler > 0) return Part(R.PrixPoulailler(s.poulailler));
            if (s.batiment.HasValue) return Part(PrixBatiment(s.batiment.Value));
            return 0;
        }

        public static bool VendreEnStock(PosteDeGestion.EntreeStock s, ZoneRanch zone)
        {
            int prix = PrixEnStock(s);
            if (prix <= 0 || !zone) return false;
            if (s.terrain > 0)
            {
                if (!zone.TerrainsEnAttente.Contains(s.terrain)) return false;
                zone.RetirerTerrain(s.terrain, false);
            }
            else if (s.poulailler > 0)
            {
                if (!zone.PoulaillersEnAttente.Contains(s.poulailler)) return false;
                zone.RetirerPoulailler(s.poulailler);
            }
            else if (s.batiment.HasValue)
            {
                if (zone.BatimentsEnAttente(s.batiment.Value) <= 0) return false;
                zone.RetirerBatiment(s.batiment.Value);
            }
            Argent.Ajouter(prix);
            Debug.Log($"Ranch : vendu depuis le stock du PC : {(s.terrain > 0 ? $"pâturage niveau {s.terrain}" : s.poulailler > 0 ? $"poulailler rang {s.poulailler}" : s.batiment.ToString())} : +{prix} $.", zone);
            return true;
        }
    }
}
