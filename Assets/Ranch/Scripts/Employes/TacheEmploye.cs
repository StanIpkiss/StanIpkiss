using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les sortes de travail qu'un employé peut faire. Toujours ajouter à la fin.
    public enum TypeTache { Eau, Foin, Graines, Oeufs }

    // Un TRAVAIL d'un employé (2026-11-21/22 ; revu le 2026-11-27, maquette validée « Tâches des employés ») : une chose qu'il fait dans
    // la zone d'une de ses tâches du PC (Groupe). Une tâche du PC = une zone + jusqu'à 2 choses à remplir + les œufs en plus (Employe).
    // Au PC (onglet Salariés → « Gérer », vue iso), dans cet ordre :
    //   1. la ZONE de la tâche : un poulailler, un pâturage, un box ;
    //   2. ce qu'il y FAIT (Lieu), coché : un abreuvoir, un râtelier, une mangeoire de la zone, ou les œufs (le poulailler lui-même) ;
    //      le travail en découle (eau, foin, graines, œufs) ;
    //   puis pour chaque chose cochée :
    //   3. le RANGEMENT où il prend ses objets (Prise) : une armoire ou un coffre (seau, sac de graines, panier) ; pour le foin, la brouette ;
    //   4. la PROVISION : la source (eau), la grange (foin) ; pour les œufs, où il range les paniers pleins (Depot) ; les graines : rien.
    // Docs/Employes.md.
    public class TacheEmploye
    {
        public TypeTache type { get; internal set; }
        public bool TypeConnu => Lieu;
        // La tâche du PC dont ce travail fait partie (0 : « Tâche 1 »).
        public int Groupe { get; internal set; }
        // Ramasser (les œufs) : ne compte pas dans les 2 choses à remplir.
        public bool Ramasse => TypeConnu && type == TypeTache.Oeufs;
        // 1. La zone : Poulailler ou Paturage.
        public Component Zone { get; internal set; }
        // 2. Où il prend l'objet (et le range) : un Stockage (eau, graines, œufs) ; une Brouette (foin).
        public Component Prise { get; internal set; }
        // 3. Ce qu'il remplit : Abreuvoir (eau), Ratelier (foin), Mangeoire (graines), Poulailler (œufs).
        public Component Lieu { get; internal set; }
        // 4. La provision : une Source (eau) ou une Grange (foin).
        public Component Provision { get; internal set; }
        // 4 bis. Où il RANGE ce qu'il produit (2026-11-22, Benjamin : « quand une action doit stocker quelque chose, le joueur doit pouvoir
        // choisir ») : pour les œufs, le rangement où il pose les paniers pleins.
        public Stockage Depot { get; internal set; }

        public Stockage Rangement => Prise as Stockage;
        public Source Source => Provision as Source;
        public Grange Grange => Provision as Grange;
        // Le travail demande-t-il une provision à choisir (l'eau : une source ; le foin : une grange) ?
        public bool AvecProvision => TypeConnu && (type == TypeTache.Eau || type == TypeTache.Foin);
        // Le travail produit-il quelque chose à ranger (les œufs : les paniers pleins) ? L'étape 4 est alors « où le ranger ».
        // (2026-12-04, Benjamin : « je veux qu'il remette un objet là où il l'a pris » : le panier plein retourne dans le coffre d'où il
        // l'a pris ; l'étape « Où ranger les œufs ? » n'a plus lieu d'être. Depot reste lu et sauvé, sans effet.)
        public bool AvecDepot => false;
        // Ce qui est choisi à l'étape 4 : la provision, ou le rangement des produits.
        public Component Etape4 => AvecDepot ? Depot : Provision;
        public bool Complete => Zone && Prise && Lieu && PriseConvient(type, Prise) && (!AvecProvision || Provision) && (!AvecDepot || Depot);

        // La prochaine étape à choisir (1 à 4), ou 0 : tout est choisi.
        public int EtapeSuivante => !Zone ? 1 : !Prise ? 2 : !Lieu ? 3 : (AvecProvision && !Provision) || (AvecDepot && !Depot) ? 4 : 0;

        // ───── Le travail ─────

        // Le travail que demande ce qu'on remplit (faux : ce n'est pas un lieu de travail).
        public static bool TypeDe(Component lieu, out TypeTache type)
        {
            switch (lieu)
            {
                case Abreuvoir a when !a.RelieALaSource: type = TypeTache.Eau; return true;
                case Ratelier: type = TypeTache.Foin; return true;
                case Mangeoire: type = TypeTache.Graines; return true;
                case Poulailler: type = TypeTache.Oeufs; return true;
                default: type = TypeTache.Eau; return false;
            }
        }

        // Le foin se fait avec une brouette ; le reste avec un objet pris dans un rangement.
        public static bool PriseConvient(TypeTache type, Component prise) => type == TypeTache.Foin ? prise is Brouette : prise is Stockage;

        // ───── Les mots ─────

        public static string Nom(TypeTache type) => type switch
        {
            TypeTache.Eau => "Eau",
            TypeTache.Foin => "Foin",
            TypeTache.Graines => "Graines",
            _ => "Œufs",
        };

        public static string Travail(TypeTache type) => type switch
        {
            TypeTache.Eau => "Remplir l'abreuvoir",
            TypeTache.Foin => "Remplir le râtelier",
            TypeTache.Graines => "Remplir la mangeoire",
            _ => "Ramasser les œufs",
        };

        public static string Objet(TypeTache type) => type switch
        {
            TypeTache.Eau => "Seau",
            TypeTache.Foin => "Brouette",
            TypeTache.Graines => "Sac de graines",
            _ => "Panier",
        };

        // Ce qu'il fait à chaque arrêt du trajet : au rangement, à la provision, à ce qu'il remplit (null : pas d'arrêt).
        public static string[] Gestes(TypeTache type) => type switch
        {
            TypeTache.Eau => new[] { "Prend un seau", "Remplit le seau", "Verse l'eau" },
            TypeTache.Foin => new[] { "Prend la brouette", "Charge le foin", "Vide la brouette" },
            TypeTache.Graines => new[] { "Prend un sac", null, "Verse les graines" },
            _ => new[] { "Prend un panier vide", null, "Ramasse les œufs" },
        };

        // Le trajet : prendre l'objet au rangement → la provision → ce qu'il remplit → retour au rangement. Tant que la tâche n'est pas
        // finie, seulement les arrêts déjà connus. (chose, geste, retour)
        public List<(Component chose, string geste, bool retour)> Trajet()
        {
            var arrets = new List<(Component, string, bool)>();
            var gestes = TypeConnu ? Gestes(type) : new[] { "Prend ses objets", null, null };
            if (Prise) arrets.Add((Prise, gestes[0], false));
            if (Provision) arrets.Add((Provision, gestes[1], false));
            if (Lieu) arrets.Add((Lieu, gestes[2], false));
            // les œufs : le panier plein va là où le joueur a choisi (puis il reprend un panier vide, tant qu'il reste des œufs)
            if (AvecDepot && Depot && Lieu)
            {
                if (Depot == Prise) arrets.Add((Prise, "Range le panier plein", true));
                else arrets.Add((Depot, "Range le panier plein", false));
                return arrets;
            }
            if (Prise && Lieu) arrets.Add((Prise, "Range", true));
            return arrets;
        }

        // ───── Ce qu'on peut choisir à chaque étape ─────

        // Une zone qu'un employé entretient : un poulailler, un pâturage, un box à cheval (2026-11-24).
        public static bool EstZone(Component c) => c is Poulailler || c is Paturage || c is BoxCheval;

        // 1. Les zones du ranch : poulaillers, pâturages, puis les box des propriétés du joueur (pas ceux d'un autre ranch).
        public static List<Component> ZonesPossibles()
        {
            var liste = new List<Component>();
            // (2026-12-03 : jamais chez Stanley ni ailleurs : seulement chez le joueur)
            foreach (var p in Poulailler.Tous) if (p && ZoneRanch.SurLesTerresDuJoueur(p.transform.position)) liste.Add(p);
            foreach (var p in Paturage.Tous) if (p && ZoneRanch.PaturageAuJoueur(p)) liste.Add(p);
            foreach (var b in BoxCheval.Tous)
                if (b)
                    foreach (var z in ZoneRanch.Toutes)
                        if (z && z.Contient(b.transform.position)) { liste.Add(b); break; }
            return liste;
        }

        // 2. Les rangements (armoires, coffres) et les brouettes ; une fois le travail connu, seulement ce qui lui convient.
        public List<Component> PrisesPossibles()
        {
            var liste = new List<Component>();
            if (!TypeConnu || type != TypeTache.Foin) foreach (var s in Stockage.Tous) if (s && ChezLeJoueur(s)) liste.Add(s);
            if (!TypeConnu || type == TypeTache.Foin) foreach (var b in Brouette.Toutes) if (b) liste.Add(b);
            return liste;
        }

        // 3. Ce qu'on peut remplir dans la zone : ses abreuvoirs (pas ceux reliés à la source), râteliers, mangeoires, et pour un
        // poulailler, ses œufs (le poulailler lui-même).
        public static List<Component> LieuxDe(Component zone)
        {
            var liste = new List<Component>();
            if (!zone) return liste;
            foreach (var s in Employe.StocksDe(zone)) if (s && TypeDe(s, out _)) liste.Add(s);
            if (zone is Poulailler) liste.Add(zone);
            return liste;
        }

        // 4. Les sources (eau) ou les granges (foin) ; pour les œufs, les rangements où poser les paniers pleins.
        public List<Component> ProvisionsPossibles()
        {
            var liste = new List<Component>();
            if (AvecDepot)
            {
                foreach (var s in Stockage.Tous) if (s && ChezLeJoueur(s)) liste.Add(s);
                return liste;
            }
            if (!AvecProvision) return liste;
            if (type == TypeTache.Eau) foreach (var s in Object.FindObjectsByType<Source>(FindObjectsSortMode.InstanceID)) { if (ChezLeJoueur(s)) liste.Add(s); }
            else foreach (var g in Object.FindObjectsByType<Grange>(FindObjectsSortMode.InstanceID)) if (ChezLeJoueur(g)) liste.Add(g);
            return liste;
        }

        // Chez le joueur (son terrain, ses terrains achetés) ; un coffre de véhicule (le sien) aussi.
        public static bool ChezLeJoueur(Component c) => c && (c is CoffreVehicule || ZoneRanch.SurLesTerresDuJoueur(c.transform.position));

        // Combien d'objets utiles attendent dans ce rangement (seaux, sacs pas vides, paniers pas pleins) ; travail inconnu : tous.
        public static int ObjetsDans(TypeTache? type, Stockage s)
        {
            if (!s) return 0;
            int n = 0;
            for (int i = 0; i < s.NombreCases; i++)
            {
                var o = s.Case(i);
                bool seau = o is Recipient, sac = o is SacGraines sg && !sg.Vide, panier = o is Panier p && !p.Plein;
                if (type == null ? seau || sac || panier
                    : type == TypeTache.Eau ? seau : type == TypeTache.Graines ? sac : type == TypeTache.Oeufs && panier) n++;
            }
            return n;
        }

        // « 2 seaux · 3 sacs », « 1 panier », « vide » : ce qu'un rangement contient d'utile.
        public static string Contenu(Stockage s)
        {
            if (!s) return "";
            int seaux = 0, sacs = 0, paniers = 0;
            for (int i = 0; i < s.NombreCases; i++)
            {
                var o = s.Case(i);
                if (o is Recipient) seaux++;
                else if (o is SacGraines sg && !sg.Vide) sacs++;
                else if (o is Panier p && !p.Plein) paniers++;
            }
            var mots = new List<string>();
            if (seaux > 0) mots.Add(seaux > 1 ? $"{seaux} seaux" : "1 seau");
            if (sacs > 0) mots.Add(sacs > 1 ? $"{sacs} sacs" : "1 sac");
            if (paniers > 0) mots.Add(paniers > 1 ? $"{paniers} paniers" : "1 panier");
            return mots.Count == 0 ? "vide" : string.Join(" · ", mots);
        }
    }
}
