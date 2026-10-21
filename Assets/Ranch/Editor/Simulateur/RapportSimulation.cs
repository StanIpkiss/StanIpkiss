using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace Ranch.Editeur.Simulation
{
    // Joue toutes les parties et écrit les résultats : resume.md (à lire), et des CSV pour un tableur (séparateur « ; »,
    // virgule décimale) : deblocages, serie (minute par minute), ventes (chaque bête vendue), travail, valeurs (ce que
    // le simulateur a lu dans le jeu).
    public static class RapportSimulation
    {
        static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

        public static List<Partie> JouerTout(ValeursJeu v, ParametresSimulation p, Action<float> progres = null)
        {
            var parties = new List<Partie>();
            int total = p.strategies.Count * p.partiesParStrategie, faites = 0;
            foreach (var strategie in p.strategies)
                for (int i = 0; i < p.partiesParStrategie; i++)
                {
                    parties.Add(Simulation.Jouer(v, p, strategie, i));
                    progres?.Invoke(++faites / (float)total);
                }
            return parties;
        }

        // Écrit tout dans le dossier et rend le résumé.
        public static string Ecrire(string dossier, ValeursJeu v, ParametresSimulation p, List<Partie> parties)
        {
            Directory.CreateDirectory(dossier);
            string resume = Resume(v, p, parties);
            File.WriteAllText(Path.Combine(dossier, "resume.md"), resume, Encoding.UTF8);
            EcrireCsv(Path.Combine(dossier, "deblocages.csv"), "stratégie;partie;quoi;minute;jour",
                parties.SelectMany(partie => partie.deblocages.Select(d => $"{partie.strategie};{partie.numero};{d.quoi};{N(d.minute)};{d.jour}")));
            EcrireCsv(Path.Combine(dossier, "serie.csv"),
                "stratégie;partie;minute;jour;argent;revenus cumulés;dépenses cumulées;poules;bêtes;œufs en attente;graines (kg);foin grange;part du temps travaillé",
                parties.SelectMany(partie => partie.serie.Select(pt =>
                    $"{partie.strategie};{partie.numero};{N(pt.minute)};{pt.jour};{N(pt.argent)};{N(pt.revenus)};{N(pt.depenses)};{pt.poules};{pt.betes};" +
                    $"{pt.oeufsEnAttente};{N(pt.graines)};{N(pt.foinGrange)};{N(pt.partTravailJoueur)}")));
            EcrireCsv(Path.Combine(dossier, "ventes.csv"), "stratégie;partie;minute;bête;acheteur;palier;âge (mois);poids;qualité;santé;prix;prix d'achat",
                parties.SelectMany(partie => partie.ventes.Select(vb =>
                    $"{partie.strategie};{partie.numero};{N(vb.minute)};{vb.bete};{vb.acheteur};{vb.palier};{N(vb.ageMois)};{N(vb.poids)};" +
                    $"{N(vb.qualite)};{N(vb.sante)};{vb.prix};{vb.prixAchat}")));
            EcrireCsv(Path.Combine(dossier, "travail.csv"), "stratégie;partie;tâche;secondes joueur;secondes employés",
                parties.SelectMany(partie => Enum.GetValues(typeof(Tache)).Cast<Tache>().Select(tache =>
                    $"{partie.strategie};{partie.numero};{NomTache(tache)};{N(Valeur(partie.tempsJoueur, tache))};{N(Valeur(partie.tempsEmployes, tache))}")));
            File.WriteAllText(Path.Combine(dossier, "valeurs.txt"), Valeurs(v), Encoding.UTF8);
            return resume;
        }

        static void EcrireCsv(string chemin, string entete, IEnumerable<string> lignes)
        {
            var texte = new StringBuilder();
            texte.AppendLine(entete);
            foreach (var ligne in lignes) texte.AppendLine(ligne);
            // Le BOM : Excel reconnaît alors les accents.
            File.WriteAllText(chemin, texte.ToString(), new UTF8Encoding(true));
        }

        static string N(float valeur) => valeur.ToString("0.##", Fr);
        static string E(float valeur) => valeur.ToString("#,0", Fr);
        static float Valeur<T>(Dictionary<T, float> table, T cle) => table.TryGetValue(cle, out float x) ? x : 0f;

        public static string NomTache(Tache tache) => tache switch
        {
            Tache.EauPoules => "Eau des poules",
            Tache.Graines => "Graines",
            Tache.Oeufs => "Ramasser les œufs",
            Tache.EauBetes => "Eau des bêtes",
            Tache.Foin => "Foin",
            Tache.Ville => "Ville (vente, achats)",
            Tache.VenteBete => "Vendre une bête",
            Tache.AchatBete => "Acheter une bête",
            Tache.Rotation => "Changer le troupeau de pâturage",
            _ => tache.ToString(),
        };

        static float Mediane(List<float> valeurs)
        {
            if (valeurs.Count == 0) return float.NaN;
            var tri = valeurs.OrderBy(x => x).ToList();
            int milieu = tri.Count / 2;
            return tri.Count % 2 == 1 ? tri[milieu] : (tri[milieu - 1] + tri[milieu]) / 2f;
        }

        // L'argent cumulé (revenus ou dépenses) à cette minute, d'après la série.
        static float A(Partie partie, float minute, Func<Point, float> champ)
        {
            Point dernier = null;
            foreach (var pt in partie.serie)
            {
                if (pt.minute > minute) break;
                dernier = pt;
            }
            return dernier == null ? 0f : champ(dernier);
        }

        static string Resume(ValeursJeu v, ParametresSimulation p, List<Partie> parties)
        {
            var r = new StringBuilder();
            r.AppendLine("# Simulation de l'économie");
            r.AppendLine();
            r.AppendLine($"{p.partiesParStrategie} parties par stratégie, {N(p.minutesSimulees)} minutes de jeu chacune " +
                         $"(une journée = {N(v.minutesParJour)} min, nuits sautées). Argent de départ : " +
                         $"{(p.argentDepart >= 0 ? p.argentDepart : v.argentDepart)}. Départ : " +
                         $"{string.Join(", ", p.poulaillers.Select(x => $"poulailler {x.taille} ({x.poules} poules)"))}" +
                         $"{(p.poulaillers.Count > 0 && p.paturages.Count > 0 ? ", " : "")}" +
                         $"{string.Join(", ", p.paturages.Select(x => $"pâturage niveau {x.niveau} ({x.vaches + x.taureaux + x.veauxFemelles + x.veauxMales} bêtes)"))}.");
            r.AppendLine();
            r.AppendLine("Les durées sont en minutes de jeu (temps réel, nuits sautées). « Médiane » : la moitié des parties font mieux.");
            r.AppendLine();

            float fin = p.minutesSimulees;
            var tranches = new List<(float de, float a)>();
            float[] bornes = { 0f, 15f, 30f, 60f, 120f, 240f, 480f };
            for (int i = 0; i + 1 < bornes.Length && bornes[i] < fin; i++) tranches.Add((bornes[i], Math.Min(bornes[i + 1], fin)));
            if (tranches.Count > 0 && tranches[tranches.Count - 1].a < fin) tranches.Add((tranches[tranches.Count - 1].a, fin));

            foreach (var groupe in parties.GroupBy(x => x.strategie))
            {
                var lot = groupe.ToList();
                int n = lot.Count;
                r.AppendLine($"## {groupe.Key}");
                r.AppendLine();

                // Déblocages, dans l'ordre où ils arrivent en général.
                r.AppendLine("### Déblocages");
                r.AppendLine();
                r.AppendLine("| Quoi | Médiane (min) | Plus tôt | Plus tard | Atteint |");
                r.AppendLine("|---|---:|---:|---:|---:|");
                var quois = lot.SelectMany(x => x.deblocages).GroupBy(d => d.quoi)
                    .Select(g => (quoi: g.Key, minutes: g.Select(d => d.minute).ToList()))
                    .OrderBy(g => Mediane(g.minutes));
                foreach (var (quoi, minutes) in quois)
                    r.AppendLine($"| {quoi} | {N(Mediane(minutes))} | {N(minutes.Min())} | {N(minutes.Max())} | {minutes.Count}/{n} |");
                r.AppendLine();

                // Argent : bénéfice net par minute, par tranche.
                r.AppendLine("### Argent");
                r.AppendLine();
                r.AppendLine("| Tranche (min) | Revenus / min | Dépenses / min | Bénéfice net / min | Argent en fin de tranche |");
                r.AppendLine("|---|---:|---:|---:|---:|");
                foreach (var (de, a) in tranches)
                {
                    float duree = Math.Max(0.01f, a - de);
                    float rev = Mediane(lot.Select(x => (A(x, a, pt => pt.revenus) - A(x, de, pt => pt.revenus)) / duree).ToList());
                    float dep = Mediane(lot.Select(x => (A(x, a, pt => pt.depenses) - A(x, de, pt => pt.depenses)) / duree).ToList());
                    float net = Mediane(lot.Select(x => (A(x, a, pt => pt.revenus - pt.depenses) - A(x, de, pt => pt.revenus - pt.depenses)) / duree).ToList());
                    float argent = Mediane(lot.Select(x => A(x, a, pt => pt.argent)).ToList());
                    r.AppendLine($"| {N(de)}–{N(a)} | {N(rev)} | {N(dep)} | {N(net)} | {E(argent)} |");
                }
                r.AppendLine();
                r.AppendLine("Sur toute la partie (moyenne par minute) :");
                r.AppendLine();
                foreach (var source in lot.SelectMany(x => x.revenus.Keys).Distinct())
                    r.AppendLine($"- revenu « {source} » : {N(lot.Average(x => Valeur(x.revenus, source)) / fin)} / min");
                foreach (var categorie in lot.SelectMany(x => x.depenses.Keys).Distinct())
                    r.AppendLine($"- dépense « {categorie} » : {N(lot.Average(x => Valeur(x.depenses, categorie)) / fin)} / min");
                r.AppendLine();

                // Travail du joueur.
                r.AppendLine("### Travail du joueur");
                r.AppendLine();
                r.AppendLine("| Tâche | Part du temps | Minutes par heure de jeu |");
                r.AppendLine("|---|---:|---:|");
                float secondes = lot.Average(x => x.secondesJouees);
                foreach (Tache tache in Enum.GetValues(typeof(Tache)))
                {
                    float temps = lot.Average(x => Valeur(x.tempsJoueur, tache));
                    if (temps <= 0f) continue;
                    r.AppendLine($"| {NomTache(tache)} | {(temps / secondes * 100f).ToString("0.#", Fr)} % | {N(temps / secondes * 60f)} |");
                }
                float libre = lot.Average(x => x.secondesLibresJoueur);
                r.AppendLine($"| *Rien à faire* | {(libre / secondes * 100f).ToString("0.#", Fr)} % | {N(libre / secondes * 60f)} |");
                float employes = lot.Average(x => x.tempsEmployes.Values.Sum());
                if (employes > 0f)
                {
                    r.AppendLine();
                    r.AppendLine("Employés (minutes de travail par heure de jeu, tous ensemble) : " + string.Join(", ",
                        Enum.GetValues(typeof(Tache)).Cast<Tache>()
                            .Select(tache => (tache, temps: lot.Average(x => Valeur(x.tempsEmployes, tache))))
                            .Where(x => x.temps > 0f).Select(x => $"{NomTache(x.tache)} {N(x.temps / secondes * 60f)}")) + ".");
                }
                r.AppendLine();

                // Poules.
                float minutesPoules = lot.Average(x => x.minutesPoules);
                if (minutesPoules > 0f)
                {
                    r.AppendLine("### Poules");
                    r.AppendLine();
                    float pondus = (float)lot.Average(x => x.oeufsPondus), vendus = (float)lot.Average(x => x.oeufsVendus);
                    r.AppendLine($"- œufs pondus : {N(pondus / fin)} / min ; vendus : {N(vendus / fin)} / min ({N(vendus * v.prixOeuf / fin)} € / min) ;");
                    r.AppendLine($"- temps passé bien nourries (et donc à pondre) : {(lot.Average(x => x.minutesPoulesBienNourries) / minutesPoules * 100f).ToString("0.#", Fr)} % ;");
                    r.AppendLine($"- pertes de santé (paliers) : {N(lot.Average(x => (float)x.pertesSantePoules))} par partie.");
                    r.AppendLine();
                }

                // Bêtes.
                var ventes = lot.SelectMany(x => x.ventes).ToList();
                float minutesBetes = lot.Average(x => x.minutesBetes);
                if (minutesBetes > 0f || ventes.Count > 0)
                {
                    r.AppendLine("### Bêtes");
                    r.AppendLine();
                    r.AppendLine($"- vendues : {N(ventes.Count / (float)n)} par partie ; naissances : {N(lot.Average(x => (float)x.naissances))} par partie ;");
                    if (minutesBetes > 0f)
                        r.AppendLine($"- temps passé assoiffées : {(lot.Average(x => x.minutesBetesAssoiffees) / minutesBetes * 100f).ToString("0.#", Fr)} %, " +
                                     $"affamées : {(lot.Average(x => x.minutesBetesAffamees) / minutesBetes * 100f).ToString("0.#", Fr)} % ; " +
                                     $"pertes de santé : {N(lot.Average(x => (float)x.pertesSanteBetes))} paliers par partie ;");
                    if (ventes.Count > 0)
                    {
                        r.AppendLine();
                        r.AppendLine("| Vendue à | Palier | Nombre | Âge moyen (mois) | Poids moyen | Qualité moyenne | Prix moyen | Bénéfice moyen (prix − achat) |");
                        r.AppendLine("|---|---|---:|---:|---:|---:|---:|---:|");
                        foreach (var g in ventes.GroupBy(x => (x.acheteur, x.palier)).OrderBy(g => g.Key.acheteur))
                            r.AppendLine($"| {g.Key.acheteur} | {g.Key.palier} | {g.Count()} | {N(g.Average(x => x.ageMois))} | {N(g.Average(x => x.poids))} | " +
                                         $"{N(g.Average(x => x.qualite))} | {N((float)g.Average(x => x.prix))} | {N((float)g.Average(x => x.prix - x.prixAchat))} |");
                    }
                    r.AppendLine();
                }

                var remarques = lot.SelectMany(x => x.remarques).GroupBy(x => x).Select(g => (texte: g.Key, fois: g.Count())).Take(15).ToList();
                if (remarques.Count > 0)
                {
                    r.AppendLine("### Remarques");
                    r.AppendLine();
                    foreach (var (texte, fois) in remarques) r.AppendLine($"- {texte}{(fois > 1 ? $" (×{fois})" : "")}");
                    r.AppendLine();
                }
            }

            r.AppendLine("## Ce que le simulateur ne fait pas");
            r.AppendLine();
            r.AppendLine("Il ne marche pas dans les enclos et ne joue pas les mini-jeux : chaque geste a une durée fixe (paramètres, ± la variation). " +
                         "Pas d'horaires des commerces, pas d'évasions, pas de foin gratuit au tas de la ville, pas de vente des poules, " +
                         "pas de chien (le troupeau change de pâturage au licol, une bête à la fois). " +
                         "Les employés travaillent de leur heure de début à leur heure de fin, payés chaque matin s'il y a l'argent.");
            return r.ToString();
        }

        // Toutes les valeurs lues dans le jeu, une par ligne.
        static string Valeurs(ValeursJeu v)
        {
            var texte = new StringBuilder();
            foreach (var champ in typeof(ValeursJeu).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object valeur = champ.GetValue(v);
                string affiche = valeur switch
                {
                    float f => N(f),
                    Array tableau => "[" + string.Join(" ; ", tableau.Cast<object>().Select(Decrire)) + "]",
                    _ => Decrire(valeur),
                };
                texte.AppendLine($"{champ.Name} = {affiche}");
            }
            return texte.ToString();
        }

        static string Decrire(object valeur) => valeur switch
        {
            null => "—",
            float f => N(f),
            Aliment a => $"{a.nom} (valeur {N(a.valeurNutritive)}, gain {N(a.gainPoids)}, note {N(a.note)}, {a.effet})",
            PalierBoucher pb => $"{pb.nom} (santé > {N(pb.santeMin)}, poids > {N(pb.poidsMin)}, âge {N(pb.ageMin)}–{N(pb.ageMax)}, qualité ≥ {pb.qualiteMin}, ×{N(pb.multiplicateur)})",
            _ => Convert.ToString(valeur, Fr),
        };
    }
}
