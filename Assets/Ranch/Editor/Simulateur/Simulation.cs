using System;
using System.Collections.Generic;

namespace Ranch.Editeur.Simulation
{
    // Ce que fait le joueur (ou un employé) pendant son temps.
    public enum Tache { EauPoules, Graines, Oeufs, EauBetes, Foin, Ville, VenteBete, AchatBete, Rotation }

    // Une partie simulée, du début à la fin : ce qui a été débloqué et quand, l'argent minute par minute, les ventes,
    // le temps de travail. Lue par RapportSimulation.
    public class Partie
    {
        public string strategie;
        public int numero;
        public readonly List<Deblocage> deblocages = new List<Deblocage>();
        public readonly List<Point> serie = new List<Point>();
        public readonly List<VenteBete> ventes = new List<VenteBete>();
        public readonly Dictionary<Tache, float> tempsJoueur = new Dictionary<Tache, float>();
        public readonly Dictionary<Tache, float> tempsEmployes = new Dictionary<Tache, float>();
        public readonly Dictionary<string, float> revenus = new Dictionary<string, float>();
        public readonly Dictionary<string, float> depenses = new Dictionary<string, float>();
        public float secondesJouees, secondesLibresJoueur;
        public int oeufsPondus, oeufsVendus, naissances, pertesSantePoules, pertesSanteBetes;
        public float minutesPoules, minutesPoulesBienNourries, minutesBetes, minutesBetesAssoiffees, minutesBetesAffamees;
        public readonly List<string> remarques = new List<string>();
    }

    public class Deblocage
    {
        public string quoi;
        public float minute;
        public int jour;
    }

    public class Point
    {
        public float minute;
        public int jour;
        public float argent, revenus, depenses, partTravailJoueur;
        public int poules, betes, oeufsEnAttente;
        public float graines, foinGrange;
    }

    public class VenteBete
    {
        public float minute;
        public string bete, acheteur, palier;
        public float ageMois, poids, qualite, sante;
        public int prix, prixAchat;
    }

    // Le moteur : un pas d'une seconde. Les poules et les bœufs suivent les mêmes règles que dans le jeu (jauges,
    // repas, ponte, croissance, santé, reproduction, herbe) ; le joueur et les employés choisissent à chaque moment
    // libre la tâche la plus urgente, qui prend le temps réglé dans les paramètres, et son effet tombe à la fin.
    // Ce qui n'est pas simulé : marcher dans l'enclos, se battre avec les mini-jeux (une durée fixe les remplace),
    // les horaires des commerces, les évasions.
    public class Simulation
    {
        const float Rassasiee = 98f;
        const float Pas = 1f;

        readonly ValeursJeu v;
        readonly ParametresSimulation p;
        readonly Strategie s;
        readonly Random hasard;
        readonly Partie partie;

        float t, debutJour;
        int jour;
        float argent;
        int indexPlan;
        float graines, grangeFoin;
        int oeufsPortes, oeufsRanges, paniers;
        bool bonbonne, citerne, brouetteMoyenne, quad;
        bool veauMaleSuivant;
        readonly List<PoulaillerS> poulaillers = new List<PoulaillerS>();
        readonly List<PaturageS> paturages = new List<PaturageS>();
        readonly List<Agent> agents = new List<Agent>();
        readonly Agent joueur;
        readonly HashSet<string> jalons = new HashSet<string>();
        float revenusTotal, depensesTotal;

        public static Partie Jouer(ValeursJeu valeurs, ParametresSimulation parametres, Strategie strategie, int numero)
        {
            var simulation = new Simulation(valeurs, parametres, strategie, numero);
            simulation.Derouler();
            return simulation.partie;
        }

        Simulation(ValeursJeu valeurs, ParametresSimulation parametres, Strategie strategie, int numero)
        {
            v = valeurs;
            p = parametres;
            s = strategie;
            hasard = new Random(parametres.graine * 7919 + numero * 104729 + strategie.nom.GetHashCode());
            partie = new Partie { strategie = strategie.nom, numero = numero };

            argent = parametres.argentDepart >= 0 ? parametres.argentDepart : valeurs.argentDepart;
            paniers = parametres.paniers;
            grangeFoin = Math.Min(valeurs.grange, valeurs.stockGrangeDepart);
            joueur = new Agent { nom = "Joueur", joueur = true };
            agents.Add(joueur);

            foreach (var depart in parametres.poulaillers)
            {
                int taille = (int)depart.taille;
                var poulailler = new PoulaillerS
                {
                    nom = $"Poulailler {poulaillers.Count + 1} ({depart.taille})",
                    nids = valeurs.nidsPoulaillers[taille],
                    capEau = valeurs.eauAbreuvoirsPoules[0],
                    capGraines = valeurs.grainesMangeoires[0],
                };
                int nombre = Math.Min(depart.poules, valeurs.maxPoulesPoulaillers[taille]);
                if (nombre < depart.poules) partie.remarques.Add($"{poulailler.nom} : {depart.poules} poules demandées, {nombre} au plus.");
                for (int i = 0; i < nombre; i++)
                    poulailler.poules.Add(new PouleS { ponte = valeurs.minutesEntrePontes * (float)hasard.NextDouble() });
                if (parametres.stocksPleinsAuDepart)
                {
                    poulailler.eau = poulailler.capEau;
                    poulailler.graines = poulailler.capGraines;
                }
                poulaillers.Add(poulailler);
            }
            foreach (var depart in parametres.paturages)
            {
                var paturage = NouveauPaturage(depart.niveau);
                if (!parametres.stocksPleinsAuDepart) paturage.eau = paturage.foin = 0f;
                for (int i = 0; i < depart.vaches; i++) paturage.betes.Add(NouvelleBete(false, true, true));
                for (int i = 0; i < depart.taureaux; i++) paturage.betes.Add(NouvelleBete(true, true, true));
                for (int i = 0; i < depart.veauxFemelles; i++) paturage.betes.Add(NouvelleBete(false, false, false));
                for (int i = 0; i < depart.veauxMales; i++) paturage.betes.Add(NouvelleBete(true, false, false));
            }
        }

        // ───── La boucle ─────

        void Derouler()
        {
            float fin = p.minutesSimulees * 60f;
            int minuteSuivante = 0;
            while (t < fin)
            {
                if (t - debutJour >= DureeJour(jour)) NouveauJour();
                foreach (var agent in agents.ToArray())
                {
                    if (t < agent.libreA) continue;
                    var effet = agent.effet;
                    agent.effet = null;
                    effet?.Invoke();
                    Choisir(agent);
                }
                foreach (var poulailler in poulaillers) EvoluerPoulailler(poulailler, Pas);
                foreach (var paturage in paturages) EvoluerPaturage(paturage, Pas);
                if (t >= minuteSuivante * 60f)
                {
                    Enregistrer(minuteSuivante);
                    minuteSuivante++;
                }
                Jalons();
                t += Pas;
            }
            partie.secondesJouees = t;
        }

        float DureeJour(int numero) => v.minutesParJour * 60f * (24f - (numero == 0 ? v.heureDepart : v.heureReveil)) / 24f;
        float Heure => (jour == 0 ? v.heureDepart : v.heureReveil) + (t - debutJour) / (v.minutesParJour * 60f) * 24f;

        // Le joueur dort à minuit (la nuit est sautée : rien n'avance) ; le matin, il paie ses employés s'il le peut.
        void NouveauJour()
        {
            debutJour = t;
            jour++;
            foreach (var agent in agents)
            {
                if (agent.joueur) continue;
                agent.paye = Depenser(v.salaireEmploye, "Salaires");
                if (!agent.paye) partie.remarques.Add($"Jour {jour + 1} : pas assez d'argent pour payer {agent.nom}.");
            }
        }

        // ───── Les choix du joueur et des employés ─────

        struct Option
        {
            public float urgence, duree;
            public Tache tache;
            public Action effet;
        }

        readonly List<Option> options = new List<Option>();

        void Proposer(float urgence, float duree, Tache tache, Action effet) =>
            options.Add(new Option { urgence = urgence, duree = duree, tache = tache, effet = effet });

        void Choisir(Agent agent)
        {
            options.Clear();
            if (agent.joueur) OptionsJoueur();
            else if (agent.paye && Heure >= v.heureDebutTravail && Heure < v.heureFinTravail) OptionsEmploye(agent);

            int meilleure = -1;
            for (int i = 0; i < options.Count; i++)
                if (options[i].urgence > 0f && (meilleure < 0 || options[i].urgence > options[meilleure].urgence)) meilleure = i;
            if (meilleure < 0)
            {
                agent.libreA = t + 5f;
                if (agent.joueur) partie.secondesLibresJoueur += 5f;
                return;
            }
            var choix = options[meilleure];
            float duree = Math.Max(1f, choix.duree * (1f + ((float)hasard.NextDouble() * 2f - 1f) * p.variationGestes)
                                       * (agent.joueur ? 1f : p.facteurEmploye));
            agent.libreA = t + duree;
            agent.effet = choix.effet;
            var temps = agent.joueur ? partie.tempsJoueur : partie.tempsEmployes;
            temps.TryGetValue(choix.tache, out float deja);
            temps[choix.tache] = deja + duree;
        }

        float ContenanceRecipient(bool duJoueur) => duJoueur && bonbonne ? v.contenanceBonbonne : v.contenanceSeau;
        float TempsRemplissageRecipient(bool duJoueur) => duJoueur && bonbonne ? v.tempsRemplissageBonbonne : v.tempsRemplissageSeau;

        void OptionsJoueur()
        {
            foreach (var poulailler in poulaillers)
            {
                if (poulailler.soigneur == null) OptionsSoinsPoulailler(poulailler, true);
                if (poulailler.ramasseur == null) OptionOeufs(poulailler, true);
            }
            foreach (var paturage in paturages)
                if (paturage.soigneur == null) OptionsSoinsPaturage(paturage, true);
            OptionVille();
            OptionVenteBete();
            OptionAchatBete();
            OptionRotation();
        }

        // L'herbe ne repousse que sans bêtes : quand elle manque, il mène le troupeau dans un pâturage vide et vert
        // (au licol, une bête à la fois), s'il y en a un assez grand.
        void OptionRotation()
        {
            if (!s.rotationPaturages) return;
            foreach (var depart in paturages)
            {
                if (depart.betes.Count == 0 || depart.herbe >= p.seuilHerbe) continue;
                foreach (var arrivee in paturages)
                {
                    if (arrivee == depart || arrivee.betes.Count > 0 || arrivee.herbe < v.herbeMax * 0.8f || arrivee.capBetes < depart.betes.Count) continue;
                    var de = depart;
                    var vers = arrivee;
                    Proposer(1.2f, p.deplacerUneBete * depart.betes.Count, Tache.Rotation, () =>
                    {
                        if (vers.betes.Count > 0 || vers.capBetes < de.betes.Count) return;
                        vers.betes.AddRange(de.betes);
                        de.betes.Clear();
                    });
                    return;
                }
            }
        }

        void OptionsEmploye(Agent agent)
        {
            foreach (var poulailler in poulaillers)
            {
                if (poulailler.soigneur == agent) OptionsSoinsPoulailler(poulailler, false);
                if (poulailler.ramasseur == agent) OptionOeufs(poulailler, false);
            }
            foreach (var paturage in paturages)
                if (paturage.soigneur == agent) OptionsSoinsPaturage(paturage, false);
        }

        void OptionsSoinsPoulailler(PoulaillerS poulailler, bool duJoueur)
        {
            float partEau = poulailler.eau / poulailler.capEau;
            if (poulailler.poules.Count > 0 && partEau < (duJoueur ? p.seuilEau : v.seuilEauEmploye))
            {
                float c = ContenanceRecipient(duJoueur);
                Proposer(1f - partEau + (poulailler.eau < 0.05f ? 0.5f : 0f),
                    p.trajetSourcePoulailler + p.gestesEau + TempsRemplissageRecipient(duJoueur) + c / v.debitVersement,
                    Tache.EauPoules, () => poulailler.eau = Math.Min(poulailler.capEau, poulailler.eau + c));
            }
            float partGraines = poulailler.graines / poulailler.capGraines;
            if (poulailler.poules.Count > 0 && graines > 0.01f && partGraines < (duJoueur ? p.seuilGraines : v.seuilMangeoireEmploye))
            {
                float kg = Math.Min(poulailler.capGraines - poulailler.graines, graines);
                float debit = duJoueur ? v.debitVerserGraines : v.grainesParSecondeEmploye;
                Proposer(1f - partGraines + (poulailler.graines < 0.01f ? 0.5f : 0f), p.trajetPoulailler + p.gestesGraines + kg / debit,
                    Tache.Graines, () =>
                    {
                        float verse = Math.Min(Math.Min(kg, graines), poulailler.capGraines - poulailler.graines);
                        poulailler.graines += verse;
                        graines -= verse;
                    });
            }
        }

        int CapaciteOeufs => paniers * v.contenancePanier;

        void OptionOeufs(PoulaillerS poulailler, bool duJoueur)
        {
            int place = duJoueur ? CapaciteOeufs - oeufsPortes : int.MaxValue;
            int presents = poulailler.Oeufs;
            if (place <= 0 || presents < Math.Min(p.oeufsPourRamasser, place)) return;
            int pris = Math.Min(presents, place);
            float parOeuf = duJoueur ? p.parOeuf : v.secondesParOeufEmploye;
            Proposer(0.3f + 0.6f * Math.Min(1f, presents / (float)poulailler.CapNids), p.trajetPoulailler + pris * parOeuf, Tache.Oeufs, () =>
            {
                int n = Math.Min(pris, poulailler.Oeufs);
                int duNid = Math.Min(n, poulailler.oeufsNids);
                poulailler.oeufsNids -= duNid;
                poulailler.oeufsSol -= n - duNid;
                if (duJoueur) oeufsPortes += n;
                else oeufsRanges += n;
            });
        }

        void OptionsSoinsPaturage(PaturageS paturage, bool duJoueur)
        {
            if (paturage.betes.Count == 0) return;
            float partEau = paturage.eau / paturage.capEau;
            if (partEau < (duJoueur ? p.seuilEau : v.seuilEauEmploye))
            {
                float urgence = 1f - partEau + (paturage.eau < 0.5f ? 0.5f : 0f);
                if (duJoueur && citerne)
                    Proposer(urgence, p.trajetCiterne + v.tempsRemplissageCiterne + v.tempsVidageCiterne, Tache.EauBetes, () =>
                    {
                        float reste = v.contenanceCiterne;
                        foreach (var autre in paturages)
                        {
                            float verse = Math.Min(reste, autre.capEau - autre.eau);
                            autre.eau += verse;
                            reste -= verse;
                        }
                    });
                else
                {
                    float c = ContenanceRecipient(duJoueur);
                    float debit = Math.Min(v.debitVersement, paturage.capEau / Math.Max(0.1f, v.tempsRemplissageAbreuvoir));
                    Proposer(urgence, p.trajetSourcePaturage + p.gestesEau + TempsRemplissageRecipient(duJoueur) + c / debit, Tache.EauBetes,
                        () => paturage.eau = Math.Min(paturage.capEau, paturage.eau + c));
                }
            }
            float partFoin = paturage.foin / paturage.capFoin;
            if (paturage.herbe < p.seuilHerbe && grangeFoin > 1f && partFoin < (duJoueur ? p.seuilRatelier : v.seuilRatelierEmploye))
            {
                bool avecQuad = duJoueur && quad;
                float charge = Math.Min(avecQuad ? v.quad : brouetteMoyenne ? v.brouetteMoyenne : v.brouetteSimple,
                    Math.Min(grangeFoin, paturage.capFoin - paturage.foin));
                float duree = p.trajetGrangeRatelier + (avecQuad
                    ? charge / (v.quad / Math.Max(0.1f, v.tempsRemplissageQuad)) + charge / (v.quad / Math.Max(0.1f, v.tempsVidageQuad))
                    : charge / p.fourcheKgParSeconde + 5f);
                Proposer(1f - partFoin + (paturage.herbe < 1f && paturage.foin < 1f ? 0.5f : 0f), duree, Tache.Foin, () =>
                {
                    float pose = Math.Min(Math.Min(charge, grangeFoin), paturage.capFoin - paturage.foin);
                    paturage.foin += pose;
                    grangeFoin -= pose;
                });
            }
        }

        // ───── La ville : vendre les œufs, acheter graines, foin, matériel, terrains, embaucher ─────

        float GrainesParMinute()
        {
            int poules = 0;
            foreach (var poulailler in poulaillers) poules += poulailler.poules.Count;
            // Une poule adulte consomme kgParMinutePoule de graines par minute.
            return poules * v.kgParMinutePoule;
        }

        // Il part en racheter quand il lui en reste pour moins d'un tiers de son avance, et en reprend jusqu'à l'avance.
        bool BesoinDeGraines => GrainesParMinute() > 0f && graines < GrainesParMinute() * p.minutesDeGraines / 3f;
        bool GrainesAvantPlein => graines < GrainesParMinute() * p.minutesDeGraines;

        bool BesoinDeFoin
        {
            get
            {
                if (grangeFoin + v.foinParAchat > v.grange) return false;
                foreach (var paturage in paturages)
                    if (paturage.betes.Count > 0 && (paturage.herbe < p.seuilHerbe * 2f || grangeFoin < v.grange * 0.3f)) return true;
                return false;
            }
        }

        Achat ProchainAchat => indexPlan < s.plan.Count ? s.plan[indexPlan] : null;

        static bool EstUneBete(TypeAchat quoi) =>
            quoi == TypeAchat.VeauFemelle || quoi == TypeAchat.VeauMale || quoi == TypeAchat.VacheAdulte || quoi == TypeAchat.TaureauAdulte;

        void OptionVille()
        {
            int oeufsAVendre = oeufsPortes + oeufsRanges;
            // Pour les œufs seuls, il attend que les paniers soient pleins ET que les nids se remplissent (le trajet
            // vaut alors le coup) ; ou que le ramasseur en ait rangé deux paniers.
            int dansLesNids = 0, placeDesNids = 0;
            foreach (var poulailler in poulaillers)
                if (poulailler.ramasseur == null)
                {
                    dansLesNids += poulailler.Oeufs;
                    placeDesNids += poulailler.CapNids;
                }
            bool paniersPleins = CapaciteOeufs > 0 && oeufsPortes >= CapaciteOeufs;
            bool oeufs = (paniersPleins && dansLesNids >= placeDesNids * 0.6f) || oeufsRanges >= v.contenancePanier * 2;
            bool grainesUrgentes = BesoinDeGraines && graines < GrainesParMinute() * 3f;
            bool achatGraines = BesoinDeGraines && argent + oeufsAVendre * v.prixOeuf >= PrixSacLeMoinsCher;
            bool achatFoin = BesoinDeFoin && argent + oeufsAVendre * v.prixOeuf >= v.prixStockFoin;
            PasserLesAchatsImpossibles();
            var prochain = ProchainAchat;
            bool achatPlan = prochain != null && !EstUneBete(prochain.quoi) && argent + oeufsAVendre * v.prixOeuf >= Prix(prochain) + s.reserve;
            if (!oeufs && !achatGraines && !achatFoin && !achatPlan) return;

            float urgence = 0.45f + (grainesUrgentes ? 0.6f : 0f) + (oeufs ? 0.2f : 0f) + (achatPlan ? 0.45f : 0f);
            float duree = p.trajetVille + p.tempsMagasins + (oeufsRanges > 0 ? p.trajetPoulailler : 0f);
            if (achatFoin) duree += v.foinParAchat / p.fourcheKgParSeconde + v.foinParAchat / (v.grange / Math.Max(0.1f, v.tempsRemplissageGrange));
            if (achatPlan && prochain.quoi == TypeAchat.Terrain) duree += p.installerTerrain;
            Proposer(urgence, duree, Tache.Ville, () =>
            {
                if (oeufsPortes + oeufsRanges > 0)
                {
                    int vendus = oeufsPortes + oeufsRanges;
                    Gagner(vendus * v.prixOeuf, "Œufs");
                    partie.oeufsVendus += vendus;
                    oeufsPortes = oeufsRanges = 0;
                    Jalon("Premier œuf vendu");
                }
                AcheterGraines();
                if (achatFoin && grangeFoin + v.foinParAchat <= v.grange && Depenser(v.prixStockFoin, "Foin"))
                    grangeFoin += v.foinParAchat;
                // Le matériel du plan, dans l'ordre, tant qu'il est payable (une bête attend le marché).
                while (true)
                {
                    PasserLesAchatsImpossibles();
                    var achat = ProchainAchat;
                    if (achat == null || EstUneBete(achat.quoi) || argent < Prix(achat) + s.reserve) break;
                    Depenser(Prix(achat), CategorieDepense(achat.quoi));
                    Appliquer(achat);
                    Debloquer(achat.Nom);
                    indexPlan++;
                }
            });
        }

        int PrixSacLeMoinsCher
        {
            get
            {
                int prix = int.MaxValue;
                foreach (int p_ in v.prixSacs) prix = Math.Min(prix, p_);
                return prix == int.MaxValue ? 0 : prix;
            }
        }

        // Le sac le moins cher au kilo qu'il peut payer, jusqu'à avoir assez d'avance (au plus sacsParPassage sacs).
        void AcheterGraines()
        {
            for (int n = 0; n < p.sacsParPassage && GrainesAvantPlein; n++)
            {
                int choisi = -1;
                for (int i = 0; i < v.kgSacs.Length && i < v.prixSacs.Length; i++)
                    if (v.prixSacs[i] <= argent && (choisi < 0 || v.prixSacs[i] / v.kgSacs[i] < v.prixSacs[choisi] / v.kgSacs[choisi])) choisi = i;
                if (choisi < 0)
                {
                    if (graines < 0.01f) partie.remarques.Add($"{Horodatage} : plus de graines et pas de quoi en acheter.");
                    return;
                }
                Depenser(v.prixSacs[choisi], "Graines");
                graines += v.kgSacs[choisi];
            }
        }

        // ───── Les bêtes : vendre, acheter ─────

        void OptionVenteBete()
        {
            foreach (var paturage in paturages)
                foreach (var bete in paturage.betes)
                {
                    if (AVendre(bete, out _, out _, out bool boucher) == null) continue;
                    var b = bete;
                    var pat = paturage;
                    // Pour le boucher, la fenêtre d'âge est courte : ça passe avant le reste.
                    Proposer(boucher ? 1.5f : 0.7f, p.venteBete, Tache.VenteBete, () => Vendre(b, pat));
                    return;
                }
        }

        void Vendre(BeteS bete, PaturageS paturage)
        {
            if (!paturage.betes.Contains(bete)) return;
            string acheteur = AVendre(bete, out int prix, out string palier, out _);
            if (acheteur == null) return;
            paturage.betes.Remove(bete);
            Gagner(prix, acheteur == "Boucher" ? "Boucher" : "Abattoir");
            partie.ventes.Add(new VenteBete
            {
                minute = t / 60f, bete = bete.Nom, acheteur = acheteur, palier = palier, ageMois = AgeMois(bete), poids = bete.poids,
                qualite = bete.Qualite, sante = bete.sante, prix = prix, prixAchat = bete.prixAchat,
            });
            Jalon("Première bête vendue");
        }

        void OptionAchatBete()
        {
            PasserLesAchatsImpossibles();
            var prochain = ProchainAchat;
            if (prochain != null && EstUneBete(prochain.quoi))
            {
                var paturage = PaturageAvecPlace();
                if (paturage != null && argent >= Prix(prochain) + s.reserve)
                {
                    Proposer(0.9f, p.achatBete, Tache.AchatBete, () =>
                    {
                        var achat = ProchainAchat;
                        var ou = PaturageAvecPlace();
                        if (achat == null || !EstUneBete(achat.quoi) || ou == null || argent < Prix(achat)) return;
                        Depenser(Prix(achat), "Bêtes achetées");
                        Appliquer(achat);
                        Debloquer(achat.Nom);
                        indexPlan++;
                    });
                    return;
                }
            }
            if (!s.racheterVeaux) return;
            bool male = s.veauxRachetes == SexeVeaux.Males || (s.veauxRachetes == SexeVeaux.Alterner && veauMaleSuivant);
            int prix = male ? v.prixVeauMale : v.prixVeauFemelle;
            int garde = s.reserve + (s.economiserPourLePlan && prochain != null ? Prix(prochain) : 0);
            if (PaturageAvecPlace() == null || argent < prix + garde) return;
            Proposer(0.5f, p.achatBete, Tache.AchatBete, () =>
            {
                var ou = PaturageAvecPlace();
                if (ou == null || !Depenser(prix, "Bêtes achetées")) return;
                var veau = NouvelleBete(male, false, false);
                veau.prixAchat = prix;
                ou.betes.Add(veau);
                veauMaleSuivant = !veauMaleSuivant;
            });
        }

        PaturageS PaturageAvecPlace()
        {
            foreach (var paturage in paturages)
            {
                int aNaitre = 0;
                foreach (var bete in paturage.betes) if (bete.gestation > 0f) aNaitre++;
                if (paturage.betes.Count + aNaitre < paturage.capBetes) return paturage;
            }
            return null;
        }

        // ───── Le plan d'achats ─────

        int Prix(Achat achat) => achat.quoi switch
        {
            TypeAchat.Bonbonne => v.prixBonbonne,
            TypeAchat.VoitureCiterne => v.prixCiterne,
            TypeAchat.BrouetteMoyenne => v.prixBrouetteMoyenne,
            TypeAchat.Quad => v.prixQuad,
            TypeAchat.AbreuvoirPaturage => v.prixAbreuvoirSimple,
            TypeAchat.AbreuvoirDouble => v.prixAbreuvoirDouble,
            TypeAchat.GrandRatelier => v.prixGrandRatelier,
            TypeAchat.AbreuvoirPoule => Rang(v.prixAbreuvoirsPoules, achat.rang),
            TypeAchat.MangeoirePoule => Rang(v.prixMangeoires, achat.rang),
            TypeAchat.Panier => v.prixPanier,
            TypeAchat.Terrain => Rang(v.prixTerrains, achat.rang - 1),
            TypeAchat.VeauFemelle => v.prixVeauFemelle,
            TypeAchat.VeauMale => v.prixVeauMale,
            TypeAchat.VacheAdulte => v.prixVacheAdulte,
            TypeAchat.TaureauAdulte => v.prixTaureauAdulte,
            TypeAchat.Soigneur or TypeAchat.Ramasseur => v.salaireEmploye,
            _ => 0,
        };

        static int Rang(int[] tableau, int rang) => tableau.Length == 0 ? 0 : tableau[Math.Clamp(rang, 0, tableau.Length - 1)];
        static float Rang(float[] tableau, int rang) => tableau.Length == 0 ? 0f : tableau[Math.Clamp(rang, 0, tableau.Length - 1)];

        static string CategorieDepense(TypeAchat quoi) => quoi switch
        {
            TypeAchat.Terrain => "Terrains",
            TypeAchat.Soigneur or TypeAchat.Ramasseur => "Salaires",
            _ => "Matériel",
        };

        // Pourquoi cet achat ne peut pas se faire (null : il peut). Un achat impossible est sauté et noté.
        string Impossible(Achat achat)
        {
            switch (achat.quoi)
            {
                case TypeAchat.VoitureCiterne: return bonbonne ? null : "il faut d'abord une bonbonne";
                case TypeAchat.Quad: return brouetteMoyenne ? null : "il faut d'abord une brouette moyenne";
                case TypeAchat.Bonbonne: return bonbonne ? "déjà achetée" : null;
                case TypeAchat.BrouetteMoyenne: return brouetteMoyenne ? "déjà achetée" : null;
                case TypeAchat.AbreuvoirPaturage:
                case TypeAchat.AbreuvoirDouble:
                case TypeAchat.GrandRatelier:
                    return achat.ou < paturages.Count ? null : $"pas de pâturage n° {achat.ou + 1}";
                case TypeAchat.AbreuvoirPoule:
                case TypeAchat.MangeoirePoule:
                    return achat.ou < poulaillers.Count ? null : $"pas de poulailler n° {achat.ou + 1}";
                case TypeAchat.Terrain:
                    if (achat.rang < 1 || achat.rang > v.prixTerrains.Length) return $"pas de terrain de niveau {achat.rang}";
                    return paturages.Count < v.terrainsMax ? null : $"maximum de terrains atteint ({v.terrainsMax})";
                case TypeAchat.Soigneur:
                    return ZonesSansSoigneur() > 0 ? null : "rien à confier à un soigneur";
                case TypeAchat.Ramasseur:
                    foreach (var poulailler in poulaillers) if (poulailler.ramasseur == null) return null;
                    return "aucun poulailler à confier";
                default: return null;
            }
        }

        void PasserLesAchatsImpossibles()
        {
            while (ProchainAchat != null)
            {
                string raison = Impossible(ProchainAchat);
                if (raison == null) return;
                partie.remarques.Add($"{Horodatage} : « {ProchainAchat.Nom} » sauté ({raison}).");
                indexPlan++;
            }
        }

        int ZonesSansSoigneur()
        {
            int n = 0;
            foreach (var poulailler in poulaillers) if (poulailler.soigneur == null && poulailler.poules.Count > 0) n++;
            foreach (var paturage in paturages) if (paturage.soigneur == null) n++;
            return n;
        }

        void Appliquer(Achat achat)
        {
            switch (achat.quoi)
            {
                case TypeAchat.Bonbonne: bonbonne = true; break;
                case TypeAchat.VoitureCiterne: citerne = true; break;
                case TypeAchat.BrouetteMoyenne: brouetteMoyenne = true; break;
                case TypeAchat.Quad: quad = true; break;
                case TypeAchat.Panier: paniers++; break;
                case TypeAchat.AbreuvoirPaturage: paturages[achat.ou].capEau += v.eauAbreuvoirSimple; break;
                case TypeAchat.AbreuvoirDouble: paturages[achat.ou].capEau += v.eauAbreuvoirDouble; break;
                case TypeAchat.GrandRatelier: paturages[achat.ou].capFoin = v.ratelierGrand; break;
                case TypeAchat.AbreuvoirPoule: poulaillers[achat.ou].capEau += Rang(v.eauAbreuvoirsPoules, achat.rang); break;
                case TypeAchat.MangeoirePoule: poulaillers[achat.ou].capGraines += Rang(v.grainesMangeoires, achat.rang); break;
                case TypeAchat.Terrain: NouveauPaturage(achat.rang); break;
                case TypeAchat.VeauFemelle: PaturageAvecPlace().betes.Add(Achetee(NouvelleBete(false, false, s.veauxDuPlanGardes), achat)); break;
                case TypeAchat.VeauMale: PaturageAvecPlace().betes.Add(Achetee(NouvelleBete(true, false, s.veauxDuPlanGardes), achat)); break;
                case TypeAchat.VacheAdulte: PaturageAvecPlace().betes.Add(Achetee(NouvelleBete(false, true, true), achat)); break;
                case TypeAchat.TaureauAdulte: PaturageAvecPlace().betes.Add(Achetee(NouvelleBete(true, true, true), achat)); break;
                case TypeAchat.Soigneur: Embaucher(true); break;
                case TypeAchat.Ramasseur: Embaucher(false); break;
            }
        }

        BeteS Achetee(BeteS bete, Achat achat)
        {
            bete.prixAchat = Prix(achat);
            return bete;
        }

        // Le soigneur prend des zones entières (2 stocks chacune : l'eau et la nourriture) jusqu'à son maximum ; le
        // ramasseur, des poulaillers.
        void Embaucher(bool soigneur)
        {
            var employe = new Agent { nom = $"{(soigneur ? "Soigneur" : "Ramasseur")} {agents.Count}", paye = true, libreA = t };
            agents.Add(employe);
            if (soigneur)
            {
                int stocks = 0;
                foreach (var poulailler in poulaillers)
                    if (poulailler.soigneur == null && poulailler.poules.Count > 0 && stocks + 2 <= v.stocksMaxSoigneur)
                    {
                        poulailler.soigneur = employe;
                        stocks += 2;
                    }
                foreach (var paturage in paturages)
                    if (paturage.soigneur == null && stocks + 2 <= v.stocksMaxSoigneur)
                    {
                        paturage.soigneur = employe;
                        stocks += 2;
                    }
            }
            else
            {
                int zones = 0;
                foreach (var poulailler in poulaillers)
                    if (poulailler.ramasseur == null && zones < v.poulaillersMaxRamasseur)
                    {
                        poulailler.ramasseur = employe;
                        zones++;
                    }
            }
        }

        PaturageS NouveauPaturage(int niveau)
        {
            int n = Math.Clamp(niveau, 1, v.betesTerrains.Length);
            var paturage = new PaturageS
            {
                nom = $"Pâturage {paturages.Count + 1} (niveau {n})",
                capBetes = v.betesTerrains[n - 1],
                herbe = v.herbeDepart,
                capEau = v.eauAbreuvoirSimple,
                eau = v.eauAbreuvoirSimple,
                capFoin = v.ratelierPetit,
                foin = v.ratelierPetit,
            };
            paturages.Add(paturage);
            return paturage;
        }

        BeteS NouvelleBete(bool taureau, bool adulte, bool reproducteur) => new BeteS
        {
            numero = ++numeroBete,
            taureau = taureau,
            reproducteur = reproducteur,
            poids = adulte ? v.poidsDepart : v.poidsNaissance,
            age = adulte ? v.minutesCroissance : 0f,
            soif = v.soifDepart,
            faim = v.faimDepart,
            sante = v.santeDepart,
        };

        int numeroBete;

        // ───── Les poules ─────

        void EvoluerPoulailler(PoulaillerS poulailler, float dt)
        {
            float minutes = dt / 60f;
            foreach (var poule in poulailler.poules)
            {
                poule.soif = Math.Max(0f, poule.soif - 100f / v.secondesSoifPoule * dt);
                poule.faim = Math.Max(0f, poule.faim - 100f / v.secondesFaimPoule * dt);

                if (poule.boit)
                {
                    float points = 100f / v.secondesPourBoire * dt;
                    float eau = Math.Min(points * v.eauParPointDeSoifPoule, poulailler.eau);
                    poulailler.eau -= eau;
                    poule.soif = Math.Min(100f, poule.soif + (v.eauParPointDeSoifPoule > 0f ? eau / v.eauParPointDeSoifPoule : points));
                    if (poule.soif >= Rassasiee || poulailler.eau <= 0.01f) poule.boit = false;
                }
                else if (poule.mange)
                {
                    // kg par point de faim : kgParMinutePoule pour la faim perdue en une minute.
                    float parPoint = v.kgParMinutePoule / (100f * 60f / v.secondesFaimPoule);
                    float points = 100f / v.secondesPourManger * dt;
                    float kg = Math.Min(points * parPoint, poulailler.graines);
                    poulailler.graines -= kg;
                    poule.faim = Math.Min(100f, poule.faim + kg / parPoint);
                    if (poule.faim >= Rassasiee || poulailler.graines <= 0.0001f) poule.mange = false;
                }
                else if (poule.soif < v.seuilSoifPoule && poulailler.eau > 0.01f) poule.boit = true;
                else if (poule.faim < v.seuilFaimPoule && poulailler.graines > 0.0001f) poule.mange = true;

                bool bienNourrie = poule.soif > v.seuilBienNourriPoule && poule.faim > v.seuilBienNourriPoule;
                partie.minutesPoules += minutes;
                if (bienNourrie)
                {
                    partie.minutesPoulesBienNourries += minutes;
                    poule.ponte -= minutes;
                    if (poule.ponte <= 0f)
                    {
                        poule.ponte += v.minutesEntrePontes;
                        if (poulailler.oeufsNids < poulailler.CapNids) poulailler.oeufsNids++;
                        else poulailler.oeufsSol++;
                        partie.oeufsPondus++;
                    }
                }
                int pertes = Privation(ref poule.privation, poule.soif, poule.faim, minutes, v.secondesPerteUnePoule, v.secondesPerteDeuxPoule);
                partie.pertesSantePoules += pertes;
                poule.sante = Math.Clamp(poule.sante - pertes * v.perteSantePoule + (bienNourrie ? v.gainSantePoule * minutes : 0f), 0f, 100f);
            }
        }

        // Comme Animal.SanteGagnee : un palier de perte toutes les « une » secondes si une jauge est vide, toutes les
        // « deux » si les deux le sont. Rend le nombre de paliers perdus.
        static int Privation(ref float minutesPrivation, float soif, float faim, float minutes, float une, float deux)
        {
            bool soifVide = soif <= 0f, faimVide = faim <= 0f;
            if (!soifVide && !faimVide)
            {
                minutesPrivation = 0f;
                return 0;
            }
            float intervalle = Math.Max(1f, soifVide && faimVide ? deux : une) / 60f;
            minutesPrivation += minutes;
            int pertes = 0;
            while (minutesPrivation >= intervalle)
            {
                minutesPrivation -= intervalle;
                pertes++;
            }
            return pertes;
        }

        // ───── Les bœufs ─────

        void EvoluerPaturage(PaturageS paturage, float dt)
        {
            float minutes = dt / 60f;
            int presentes = paturage.betes.Count;
            paturage.herbe = Math.Max(0f, paturage.herbe - presentes * v.ConsommationHerbeParBeteParMinute * minutes);
            if (presentes == 0 || !v.repousseSeulementSansBetes)
                paturage.herbe = Math.Min(v.herbeMax, paturage.herbe + v.RepousseHerbeParMinute * minutes);

            var foin = v.Foin(p.foin);
            List<BeteS> nees = null;
            foreach (var bete in paturage.betes)
            {
                float multiplicateurFaim = bete.taureau ? v.faimTaureau : v.faimVache;
                bete.soif = Math.Max(0f, bete.soif - v.BaisseSoifParMinute * minutes);
                bete.faim = Math.Max(0f, bete.faim - v.BaisseFaimParMinute * multiplicateurFaim * minutes);

                if (bete.boit)
                {
                    float points = v.soifRegagneeParSeconde * dt;
                    float eau = Math.Min(points * v.eauParPointDeSoifBovin, paturage.eau);
                    paturage.eau -= eau;
                    bete.soif = Math.Min(100f, bete.soif + (v.eauParPointDeSoifBovin > 0f ? eau / v.eauParPointDeSoifBovin : points));
                    if (bete.soif >= Rassasiee || paturage.eau <= 0f) bete.boit = false;
                }
                else if (bete.mange)
                {
                    float points = v.faimRegagneeParSeconde * dt;
                    if (paturage.herbe >= 1f) Manger(bete, v.herbe, points / v.herbe.valeurNutritive);
                    else if (paturage.foin > 0f)
                    {
                        float parPoint = v.FoinParPointDeFaim;
                        points = Math.Min(points, paturage.foin / parPoint);
                        paturage.foin -= points * parPoint;
                        Manger(bete, foin, points / foin.valeurNutritive);
                    }
                    else bete.mange = false;
                    if (bete.faim >= Rassasiee) bete.mange = false;
                }
                else if (bete.soif < v.seuilSoif && paturage.eau > 0f) bete.boit = true;
                else if (bete.faim < v.seuilFaim && (paturage.herbe >= 1f || paturage.foin > 0f)) bete.mange = true;

                partie.minutesBetes += minutes;
                if (bete.soif <= 0f) partie.minutesBetesAssoiffees += minutes;
                if (bete.faim <= 0f) partie.minutesBetesAffamees += minutes;

                // Santé : l'effet de la nourriture, le gain quand elle est bien nourrie, les paliers de privation.
                float gain = 0f;
                if (bete.dernierRepas != null)
                {
                    bete.minutesMemeNourriture += minutes;
                    if (bete.dernierRepas.effet == EffetAliment.Positif) gain += bete.dernierRepas.santeParMinute * minutes;
                    else if (bete.dernierRepas.effet == EffetAliment.NegatifALaLongue
                             && bete.minutesMemeNourriture > bete.dernierRepas.minutesAvantEffetNegatif)
                        gain -= bete.dernierRepas.santeParMinute * minutes;
                }
                int pertes = Privation(ref bete.privation, bete.soif, bete.faim, minutes, v.secondesPerteUne, v.secondesPerteDeux);
                partie.pertesSanteBetes += pertes;
                gain -= pertes * v.perteSante;
                if (pertes == 0 && bete.soif > v.seuilBienNourri && bete.faim > v.seuilBienNourri) gain += v.gainSante * minutes;
                bete.sante = Math.Clamp(bete.sante + gain, 0f, 100f);

                bete.age += minutes;
                bete.cumulJauges += (bete.soif + bete.faim + bete.sante) / 3f * minutes;
                bete.minutesSuivies += minutes;

                var veau = Reproduire(bete, paturage, minutes);
                if (veau != null) (nees ??= new List<BeteS>()).Add(veau);
            }
            if (nees != null) paturage.betes.AddRange(nees);
        }

        void Manger(BeteS bete, Aliment aliment, float unites)
        {
            if (unites <= 0f) return;
            if (aliment != bete.dernierRepas) bete.minutesMemeNourriture = 0f;
            bete.dernierRepas = aliment;
            bete.faim = Math.Min(100f, bete.faim + unites * aliment.valeurNutritive);
            bete.cumulNote += aliment.note * unites;
            bete.unites += unites;
            float poidsMax = Math.Max(1f, bete.taureau ? v.poidsMaxTaureau : v.poidsMaxVache);
            float brut = unites * aliment.gainPoids * v.multiplicateurPrisePoids * (EstAdulte(bete) ? 1f : v.multiplicateurCroissanceVeau);
            float rapport = bete.poids / poidsMax;
            bete.poids += brut * Math.Max(0f, 1f - rapport * rapport);
        }

        bool EstAdulte(BeteS bete) => bete.age >= v.minutesCroissance;
        bool BienNourrie(BeteS bete) => bete.soif > v.seuilBienNourri && bete.faim > v.seuilBienNourri;
        float AgeMois(BeteS bete) => bete.age * 60f / Math.Max(1f, v.secondesParMois);

        BeteS Reproduire(BeteS vache, PaturageS paturage, float minutes)
        {
            if (vache.taureau || !EstAdulte(vache)) return null;
            if (vache.gestation > 0f)
            {
                vache.gestation = Math.Min(vache.gestation, v.minutesGestation) - minutes;
                if (vache.gestation > 0f) return null;
                vache.gestation = 0f;
                vache.repos = v.minutesReposApresNaissance;
                partie.naissances++;
                Jalon("Première naissance");
                bool male = hasard.NextDouble() < 0.5;
                // Une femelle née rejoint le troupeau reproducteur si la stratégie garde ses reproducteurs.
                return NouvelleBete(male, false, s.garderReproducteurs && !male);
            }
            if (vache.repos > 0f)
            {
                vache.repos = Math.Min(vache.repos, v.minutesReposApresNaissance) - minutes;
                return null;
            }
            if (!BienNourrie(vache)) return null;
            int aNaitre = 0;
            foreach (var autre in paturage.betes) if (autre.gestation > 0f) aNaitre++;
            if (paturage.betes.Count + aNaitre >= paturage.capBetes) return null;
            foreach (var autre in paturage.betes)
                if (autre.taureau && EstAdulte(autre) && BienNourrie(autre))
                {
                    vache.gestation = v.minutesGestation;
                    return null;
                }
            return null;
        }

        // À qui la vendre maintenant (null : on la garde encore) : au boucher dès qu'elle atteint son meilleur palier
        // possible, ou quand sa fenêtre d'âge se referme ; à l'abattoir si le boucher ne la prendra jamais, une fois
        // assez lourde.
        string AVendre(BeteS bete, out int prix, out string palier, out bool boucher)
        {
            prix = 0;
            palier = null;
            boucher = false;
            if (bete.reproducteur && s.garderReproducteurs) return null;
            float age = AgeMois(bete);
            int niveau = v.NiveauElevage(bete.Qualite);
            int atteint = -1;
            for (int i = 0; i < v.paliers.Length; i++)
            {
                var pal = v.paliers[i];
                if (bete.sante > pal.santeMin && bete.poids > pal.poidsMin && age >= pal.ageMin && age <= pal.ageMax && niveau >= pal.qualiteMin)
                    atteint = i;
            }
            if (atteint >= 0)
            {
                // Un palier plus haut est encore possible s'il reste du temps dans sa fenêtre et que la qualité y est
                // déjà (elle bouge lentement) ; sinon on vend tout de suite.
                bool meilleurPossible = true;
                for (int i = atteint + 1; i < v.paliers.Length; i++)
                    if (age <= v.paliers[i].ageMax && niveau >= v.paliers[i].qualiteMin) meilleurPossible = false;
                // Le temps d'aller la vendre : on n'attend pas la dernière minute.
                bool fenetreSeFerme = age >= v.paliers[atteint].ageMax - (p.venteBete / Math.Max(1f, v.secondesParMois) + 1f);
                if (!meilleurPossible && !fenetreSeFerme) return null;
                var pal = v.paliers[atteint];
                prix = (int)Math.Round(bete.poids * (bete.taureau ? v.boucherKgTaureau : v.boucherKgVache) * pal.multiplicateur);
                palier = pal.nom;
                boucher = true;
                return "Boucher";
            }
            float ageMaxBoucher = 0f;
            foreach (var pal in v.paliers) ageMaxBoucher = Math.Max(ageMaxBoucher, pal.ageMax);
            if (age <= ageMaxBoucher) return null;
            float poidsMax = bete.taureau ? v.poidsMaxTaureau : v.poidsMaxVache;
            if (bete.poids < poidsMax * s.partPoidsAbattoir) return null;
            prix = (int)Math.Round(bete.poids * (bete.taureau ? v.abattoirKgTaureau : v.abattoirKgVache));
            palier = "—";
            return "Abattoir";
        }

        // ───── Argent et traces ─────

        void Gagner(float montant, string source)
        {
            argent += montant;
            revenusTotal += montant;
            partie.revenus.TryGetValue(source, out float deja);
            partie.revenus[source] = deja + montant;
        }

        bool Depenser(float montant, string categorie)
        {
            if (argent < montant) return false;
            argent -= montant;
            depensesTotal += montant;
            partie.depenses.TryGetValue(categorie, out float deja);
            partie.depenses[categorie] = deja + montant;
            return true;
        }

        string Horodatage => $"min {t / 60f:0} (jour {jour + 1})";

        // Le même achat une deuxième fois devient « Panier (2) ».
        void Debloquer(string quoi)
        {
            int deja = 0;
            foreach (var d in partie.deblocages) if (d.quoi == quoi || d.quoi.StartsWith(quoi + " (")) deja++;
            partie.deblocages.Add(new Deblocage { quoi = deja == 0 ? quoi : $"{quoi} ({deja + 1})", minute = t / 60f, jour = jour + 1 });
        }

        void Jalon(string quoi)
        {
            if (jalons.Add(quoi)) Debloquer(quoi);
        }

        static readonly int[] Paliers = { 500, 1000, 2500, 5000, 10000, 25000 };

        void Jalons()
        {
            foreach (int palier in Paliers)
                if (argent >= palier) Jalon($"Argent ≥ {palier}");
        }

        void Enregistrer(int minute)
        {
            int poules = 0, betes = 0, oeufs = oeufsPortes + oeufsRanges;
            foreach (var poulailler in poulaillers)
            {
                poules += poulailler.poules.Count;
                oeufs += poulailler.Oeufs;
            }
            foreach (var paturage in paturages) betes += paturage.betes.Count;
            float travail = 0f;
            foreach (var temps in partie.tempsJoueur.Values) travail += temps;
            partie.serie.Add(new Point
            {
                minute = minute, jour = jour + 1, argent = argent, revenus = revenusTotal, depenses = depensesTotal,
                poules = poules, betes = betes, oeufsEnAttente = oeufs, graines = graines, foinGrange = grangeFoin,
                partTravailJoueur = t > 0f ? Math.Min(1f, travail / t) : 0f,
            });
        }
    }

    class Agent
    {
        public string nom;
        public bool joueur, paye;
        public float libreA;
        public Action effet;
    }

    class PouleS
    {
        public float soif = 80f, faim = 80f, sante = 100f, ponte, privation;
        public bool boit, mange;
    }

    class PoulaillerS
    {
        public string nom;
        public int nids, oeufsNids, oeufsSol;
        public float eau, capEau, graines, capGraines;
        public readonly List<PouleS> poules = new List<PouleS>();
        public Agent soigneur, ramasseur;
        public int oeufsParNid = 3;
        public int CapNids => nids * oeufsParNid;
        public int Oeufs => oeufsNids + oeufsSol;
    }

    class PaturageS
    {
        public string nom;
        public int capBetes;
        public float herbe, eau, capEau, foin, capFoin;
        public readonly List<BeteS> betes = new List<BeteS>();
        public Agent soigneur;
    }

    class BeteS
    {
        public int numero, prixAchat;
        public bool taureau, reproducteur, boit, mange;
        public float poids, age, soif, faim, sante, gestation, repos, privation;
        public float cumulJauges, minutesSuivies, cumulNote, unites, minutesMemeNourriture;
        public Aliment dernierRepas;

        public string Nom => $"{(taureau ? "Mâle" : "Femelle")} n° {numero}";

        public float Qualite
        {
            get
            {
                float jauges = minutesSuivies > 0f ? cumulJauges / minutesSuivies : (soif + faim + sante) / 3f;
                return unites > 0f ? (jauges + cumulNote / unites) / 2f : jauges;
            }
        }
    }
}
