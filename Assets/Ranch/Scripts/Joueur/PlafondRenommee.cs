using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE PLAFOND DE RENOMMÉE (2026-12-04, Benjamin : « si je ne fais que des missions, je peux aller au max ; un joueur avec un terrain,
    // aucune boutique, à 100 de renommée, il y a un problème » ; validé : « ta renommée ne peut pas dépasser ce que tu possèdes »).
    // Renommee.Changer ne monte jamais au-dessus ; seul ce que le joueur POSSÈDE fait monter le plafond : le départ, ses terrains
    // (pâturages, selon leur niveau), ses poulaillers, ses bâtiments (grange, carrière, écurie), ses propriétés achetées aux Fox, ses
    // commerces (un local : aménagé), ses employés et ses bêtes (avec un maximum chacun). Chiffres : ReglagesRanch > Renommée ; un
    // commerce ou une propriété peut avoir sa propre valeur (`plafondRenommee` sur son composant). Rien à sauver : il se recalcule.
    public static class PlafondRenommee
    {
        // Une ligne du détail : « 2 commerces : +20 ».
        public struct Part
        {
            public string quoi;
            public float valeur;
        }

        static float cacheValeur = -1f, cacheTemps = -10f;
        static readonly List<Part> cacheParts = new List<Part>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() { cacheValeur = -1f; cacheTemps = -10f; cacheParts.Clear(); }

        // Le plafond actuel (0 à 100), recalculé au plus deux fois par seconde.
        public static float Valeur
        {
            get
            {
                if (cacheValeur < 0f || Time.unscaledTime - cacheTemps > 0.5f) Calculer();
                return cacheValeur;
            }
        }

        // D'où il vient (pour [F8] et le journal).
        public static IReadOnlyList<Part> Parts { get { _ = Valeur; return cacheParts; } }

        // À recalculer tout de suite (un bien vient d'être acheté : la renommée de l'achat doit voir le nouveau plafond).
        public static void Invalider() => cacheValeur = -1f;

        static void Calculer()
        {
            cacheTemps = Time.unscaledTime;
            cacheParts.Clear();
            var r = ReglagesRanch.Charges;
            if (!r) { cacheValeur = Renommee.Maximum; return; }
            float total = r.plafondDepart;
            Ajouter("Départ", total);

            // les terrains (pâturages achetés, posés ou en attente au PC), selon leur niveau
            float terrains = 0f;
            int nbTerrains = 0;
            foreach (var p in Paturage.Tous) if (p && p.Achete) { terrains += Par(r.plafondParTerrain, p.Niveau); nbTerrains++; }
            foreach (var zone in ZoneRanch.Toutes)
            {
                if (!zone) continue;
                foreach (int niveau in zone.TerrainsEnAttente) { terrains += Par(r.plafondParTerrain, niveau); nbTerrains++; }
            }
            total += Ajouter($"{nbTerrains} terrain(s)", terrains);

            // les poulaillers achetés, selon leur taille
            float poulaillers = 0f;
            int nbPoulaillers = 0;
            foreach (var p in Poulailler.Tous) if (p && p.Rang > 0) { poulaillers += Par(r.plafondParPoulailler, p.Rang); nbPoulaillers++; }
            foreach (var zone in ZoneRanch.Toutes)
            {
                if (!zone) continue;
                foreach (int rang in zone.PoulaillersEnAttente) { poulaillers += Par(r.plafondParPoulailler, rang); nbPoulaillers++; }
            }
            total += Ajouter($"{nbPoulaillers} poulailler(s)", poulaillers);

            // les bâtiments (posés ou en attente)
            float batiments = 0f;
            int nbBatiments = 0;
            foreach (var b in BatimentAchete.Tous) if (b) { batiments += ValeurBatiment(r, b.Type); nbBatiments++; }
            foreach (var zone in ZoneRanch.Toutes)
            {
                if (!zone) continue;
                foreach (TypeBatiment type in System.Enum.GetValues(typeof(TypeBatiment)))
                {
                    int n = zone.BatimentsEnAttente(type);
                    batiments += n * ValeurBatiment(r, type);
                    nbBatiments += n;
                }
            }
            total += Ajouter($"{nbBatiments} bâtiment(s)", batiments);

            // les propriétés achetées aux Fox
            float proprietes = 0f;
            int nbProprietes = 0;
            foreach (var t in TerrainAVendre.Tous)
                if (t && t.Achete) { proprietes += t.plafondRenommee > 0f ? t.plafondRenommee : r.plafondPropriete; nbProprietes++; }
            total += Ajouter($"{nbProprietes} propriété(s)", proprietes);

            // les commerces (un local : aménagé) et leurs employés
            float commerces = 0f;
            int nbCommerces = 0, employes = 0;
            foreach (var c in CommerceAVendre.Tous)
            {
                if (!c || !c.Achete) continue;
                employes += c.Equipe.Count;
                if (c.localVide && c.Type == null) continue;
                commerces += c.plafondRenommee > 0f ? c.plafondRenommee : r.plafondCommerce;
                nbCommerces++;
            }
            total += Ajouter($"{nbCommerces} commerce(s)", commerces);

            // les employés du ranch et des commerces (avec un maximum)
            foreach (var e in Employe.Tous) if (e && e.Recrute) employes++;
            total += Ajouter($"{employes} employé(s)", Mathf.Min(employes * r.plafondParEmploye, r.plafondEmployesMax));

            // les bêtes du joueur : bovins et chevaux (avec un maximum)
            int betes = 0;
            foreach (var b in Bovin.Toutes) if (b && b.AuJoueur) betes++;
            foreach (var c in Cheval.Tous) if (c && !c.Sauvage && c.Achete) betes++;
            total += Ajouter($"{betes} bête(s)", Mathf.Min(betes / Mathf.Max(1, r.betesParPointDePlafond), r.plafondBetesMax));

            cacheValeur = Mathf.Clamp(total, Renommee.Minimum, Renommee.Maximum);
        }

        static float ValeurBatiment(ReglagesRanch r, TypeBatiment type) => type switch
        {
            TypeBatiment.Grange => r.plafondGrange,
            TypeBatiment.Carriere => r.plafondCarriere,
            TypeBatiment.Ecurie => r.plafondEcurie,
            _ => 0f,
        };

        // La valeur d'un tableau pour ce niveau (1 = la première ; au-delà : la dernière).
        static float Par(float[] valeurs, int niveau) =>
            valeurs == null || valeurs.Length == 0 ? 0f : valeurs[Mathf.Clamp(niveau, 1, valeurs.Length) - 1];

        static float Ajouter(string quoi, float valeur)
        {
            if (valeur > 0f) cacheParts.Add(new Part { quoi = quoi, valeur = valeur });
            return valeur;
        }
    }
}
