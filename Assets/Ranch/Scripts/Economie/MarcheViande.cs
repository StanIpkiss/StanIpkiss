using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEngine;

namespace Ranch
{
    // LE MARCHÉ DE LA VIANDE DES HILL — PROTOTYPE (2026-12-02, Docs/MarcheViande.md). Benjamin : « fais le prototype, carte blanche ; il faut
    // que j'arrive à sentir le gameplay en jeu ». Ce qu'on teste : vendre sa viande devient-il un vrai choix, et sent-on les Hill réagir,
    // sans qu'on l'explique ? Un seul maillon de « la chaîne » validée (les Hill ont besoin de viande pour leurs boutiques).
    //  - LA VILLE mange de la viande : `clientsVilleParJour` clients, `kgParClient` kg chacun, aux heures des clients.
    //  - LA BOUCHERIE DES HILL (CommerceAVendre « tenu par le clan ») a un STOCK : leur ranch la livre chaque matin (`livraisonHill`, moins
    //    que ce que la ville mange) ; ses clients le vident ; vide : elle FERME (pancarte « FERMÉ », plus personne n'y entre).
    //  - LEUR BOUCHER t'achète tes bêtes (Boucher, ses paliers) au prix du MARCHÉ : stock bas, il paie cher (`prixManque`) ; stock plein, il
    //    paie mal (`prixPlein`) ; ton respect chez les Hill compte (`effetRespect`). Ta bête vendue remplit LEUR stock (poids × rendement).
    //  - TA BOUCHERIE (une boutique à toi) : tu mènes une bête à son ÉTAL (devant la porte) → sa viande en stock ; elle vend au détail, plus
    //    cher (`margeBoutique` sur le prix du boucher). Ses clients sont PRIS AUX HILL : `partJoueur` (+ ta renommée) quand les deux sont
    //    ouvertes ; TOUS quand les Hill sont fermés.
    //  - LES HILL RÉAGISSENT À LEUR MANQUE ET À TOI :
    //    · en manque (stock < `seuilManque` jour) et ils te respectent assez : leur boucherie t'ÉCRIT, « amène-nous N bêtes avant … », payées
    //      plus (`bonusOffre`) ; objectif à l'écran ; tenu : respect +, raté : respect − ;
    //    · en manque et ils te détestent (respect ≤ `respectColere`) : ils viennent à ta boutique (le racket) ;
    //    · tu leur prends trop de clients (`clientsAvantRacket`) : ils viennent à ta boutique (le racket), respect − ;
    //    · leur FORCE (0-100 : la part de la ville qu'ils servent, jour après jour) se voit : leurs hommes devant leur boucherie (0 à 3).
    // ARTIFICES DE L'ESSAI (dits à Benjamin) : le troupeau de l'essai ne vieillit pas et reste en forme (âge 20 mois, santé ≥ 90 : sinon le
    // boucher refuse tout au bout de 6 minutes, un mois de bête = 60 s) ; rien n'est sauvé (prototype : sauvé une fois validé).
    // Debug [F8] > Viande : l'état en clair, boutons ; journal Logs/Tests/marche_viande.txt (une ligne par heure de jeu + chaque événement).
    public class MarcheViande : MonoBehaviour, CommerceAVendre.IVenteEnStock
    {
        public static MarcheViande Instance { get; private set; }

        [Header("Les lieux (posés par la scène d'essai)")]
        [SerializeField] CommerceAVendre boucherieHill;
        [SerializeField] Acheteur boucherHill;
        [SerializeField] CommerceAVendre boucherieJoueur;
        [Tooltip("L'étal de chaque boucherie (devant la porte) : les morceaux de viande y montrent le stock.")]
        [SerializeField] Transform etalHill, etalJoueur;
        [Tooltip("La pancarte « FERMÉ » de chaque boucherie (visible quand elle n'a plus de viande).")]
        [SerializeField] GameObject fermeHill, fermeJoueur;
        [Tooltip("Les hommes des Hill (prefabs) et leurs places devant leur boucherie : autant que leur force le permet.")]
        [SerializeField] GameObject[] hommesHill;
        [SerializeField] Transform[] placesHommes;
        [Tooltip("Le troupeau de l'essai (ne vieillit pas, reste en forme) et le modèle d'une bête de plus ([F8]).")]
        [SerializeField] List<Bovin> troupeau = new List<Bovin>();
        [SerializeField] Bovin modeleBete;
        [SerializeField] Transform pointNouvelleBete;

        [Header("La ville (FICTIF, à régler)")]
        [Tooltip("Combien de clients achètent de la viande en ville par jour (toutes boucheries).")]
        [Min(1f)] public float clientsVilleParJour = 40f;
        [Tooltip("Ce qu'un client emporte (kg).")]
        [Min(0.5f)] public float kgParClient = 8f;
        [Tooltip("La viande d'une bête : poids vivant × ceci.")]
        [Range(0.3f, 0.8f)] public float rendement = 0.55f;

        [Header("Les Hill")]
        [Tooltip("Ce que leur ranch livre chaque matin à 6 h (kg, au hasard entre les deux) : moins que ce que la ville mange (40 × 8 = 320).")]
        public Vector2 livraisonHill = new Vector2(100f, 260f);
        [Min(0f)] public float stockHillDepart = 200f;
        [Tooltip("Facteur du prix du boucher quand leur stock est vide.")]
        [Min(0.1f)] public float prixManque = 1.6f;
        [Tooltip("Facteur du prix du boucher quand leur stock couvre « ratioPlein » jour(s).")]
        [Min(0.1f)] public float prixPlein = 0.75f;
        [Min(0.1f)] public float ratioPlein = 1.2f;
        [Tooltip("Le respect chez les Hill change le prix : +100 → × (1 + ceci), −100 → × (1 − ceci).")]
        [Range(0f, 0.5f)] public float effetRespect = 0.25f;
        [Tooltip("En manque : leur stock couvre moins que ceci (en jours de la ville).")]
        [Range(0.05f, 1f)] public float seuilManque = 0.3f;
        [Min(1)] public int betesOffre = 2;
        [Tooltip("Une bête livrée pour leur offre est payée × ceci.")]
        [Min(1f)] public float bonusOffre = 1.25f;
        [Tooltip("Le délai de leur offre (heures de jeu).")]
        [Min(1f)] public float heuresOffre = 30f;
        public float respectOffreTenue = 10f, respectOffreRatee = -10f, respectRacket = -5f;
        [Tooltip("En manque et ils te détestent (respect ≤ ceci) : ils viennent à ta boutique au lieu de te demander.")]
        public float respectColere = -30f;
        [Tooltip("Clients pris aux Hill par ta boucherie avant qu'ils viennent te voir.")]
        [Min(1)] public int clientsAvantRacket = 30;
        [Range(0f, 100f)] public float forceDepart = 70f;

        [Header("Ta boucherie")]
        [Tooltip("Ta part des clients quand les deux boucheries sont ouvertes (+ ta renommée × bonusRenommee / 100).")]
        [Range(0f, 1f)] public float partJoueur = 0.35f;
        [Range(0f, 1f)] public float bonusRenommee = 0.25f;
        [Tooltip("Le prix de détail de ta viande : (prix du boucher au kilo vivant ÷ rendement) × ceci.")]
        [Min(0.5f)] public float margeBoutique = 1.4f;
        [Min(0f)] public float argentDepart = 2000f;

        // ───── L'état ─────
        public float StockHill { get; private set; }
        public float StockJoueur { get; private set; }
        public float ForceHill { get; private set; }
        int clientsHillJour, clientsJoueurJour;
        float clientsRatesHillJour;     // ceux qui ne trouvent rien chez les Hill (fermés) pendant les heures des clients
        int clientsPris;                 // pris aux Hill depuis leur dernière visite
        int jour = -1, jourLivraison = -1, jourOffre = -1, jourColere = -1;
        float prixDetailKg = 7.5f;
        bool offreActive;
        int offreLivrees;
        float offreFin;                  // heure absolue (jour × 24 + heure)
        string dernierEvenement = "";
        readonly List<GameObject> hommes = new List<GameObject>();
        readonly List<Renderer> morceauxHill = new List<Renderer>(), morceauxJoueur = new List<Renderer>();
        RacketClan racket;
        float prochainControle, prochaineHeureJournal = -1f, prochainEntretien;
        StreamWriter journal;
        const string CleObjectif = "viande_hill";

        float Besoin => clientsVilleParJour * kgParClient;
        public float RatioHill => StockHill / Mathf.Max(1f, Besoin);
        bool HillOuverte => StockHill >= kgParClient * 0.5f;
        bool JoueurOuverte => boucherieJoueur && boucherieJoueur.Achete && StockJoueur >= kgParClient * 0.5f && boucherieJoueur.RecetteParSemaine > 0;
        static float HeureAbsolue => Temps.Horloge ? Temps.JourActuel * 24f + Temps.Horloge.Heure : Time.time / 60f;
        float RespectHill => Joueur.Actuel ? StatutSocial.ValeurDe(Joueur.Actuel, Clan.Hill) : 0f;

        void OnEnable()
        {
            Instance = this;
            CommerceAVendre.VenteEnStock = this;
            Acheteur.FacteurMarche = Facteur;
            Acheteur.BeteVendue += BeteVendue;
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            if (CommerceAVendre.VenteEnStock == (CommerceAVendre.IVenteEnStock)this) CommerceAVendre.VenteEnStock = null;
            Acheteur.FacteurMarche = null;
            Acheteur.BeteVendue -= BeteVendue;
            journal?.Dispose();
            journal = null;
        }

        void Start()
        {
            StockHill = stockHillDepart;
            ForceHill = forceDepart;
            if (boucherieJoueur) { boucherieJoueur.Restaurer(true, 0f); racket = boucherieJoueur.GetComponent<RacketClan>(); }
            Argent.Ajouter(Mathf.RoundToInt(argentDepart));
            // le prix de détail : celui du boucher pour une bête du troupeau, ramené à la viande, avec la marge de la boutique
            var exemple = troupeau.Find(b => b);
            if (exemple) prixDetailKg = exemple.PrixKgBoucher / Mathf.Max(0.1f, rendement) * margeBoutique;
            // la pancarte « FERMÉ » dans la langue du joueur
            foreach (var p in new[] { fermeHill, fermeJoueur })
                if (p) foreach (var texte in p.GetComponentsInChildren<TMP_Text>(true)) texte.text = Langue.T("FERMÉ");
            morceauxHill.AddRange(Morceaux(etalHill));
            morceauxJoueur.AddRange(Morceaux(etalJoueur));
            if (hommesHill != null && placesHommes != null)
                for (int i = 0; i < Mathf.Min(hommesHill.Length, placesHommes.Length); i++)
                {
                    if (!hommesHill[i] || !placesHommes[i]) continue;
                    var h = Instantiate(hommesHill[i], placesHommes[i].position, placesHommes[i].rotation);
                    h.name = hommesHill[i].name;
                    hommes.Add(h);
                }
            // (2e version : « la vente ne fonctionne pas ») John commence avec une vache au licol, à côté de lui dans la rue
            VacheAuLicol();
            Entretenir();
            Noter($"début : la ville mange {Besoin:0} kg/jour ({clientsVilleParJour:0} clients × {kgParClient:0} kg) ; les Hill livrent {livraisonHill.x:0}-{livraisonHill.y:0} kg chaque matin ; " +
                  $"stock des Hill {StockHill:0} kg ; ta viande au détail {prixDetailKg:0.00} $/kg ; respect Hill {RespectHill:0} ; renommée {Renommee.ValeurDe(Joueur.Actuel):0}");
            MontrerEtat();
        }

        // Les morceaux de viande de l'étal (ses enfants « Morceau »).
        static IEnumerable<Renderer> Morceaux(Transform etal)
        {
            if (!etal) yield break;
            foreach (var r in etal.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("Morceau")) yield return r;
        }

        void Update()
        {
            var t = Temps.Horloge;
            var R = ReglagesRanch.Charges;
            if (t && t.Jour != jour)
            {
                if (jour >= 0) FinDeJournee();
                jour = t.Jour;
            }
            // la livraison du ranch des Hill, chaque matin à 6 h
            if (t && t.Heure >= 6f && jourLivraison != t.Jour)
            {
                jourLivraison = t.Jour;
                float kg = Random.Range(livraisonHill.x, livraisonHill.y);
                StockHill += kg;
                Evenement($"le ranch des Hill livre {kg:0} kg à leur boucherie (stock {StockHill:0} kg, {RatioHill:0.00} jour)");
            }
            // les clients perdus pour tout le monde : les Hill fermés (rupture) et ta boucherie aussi (sinon ils vont chez toi, comptés là-bas)
            if (t && R && !HillOuverte && !JoueurOuverte && !t.Minuit && t.Heure >= R.heuresClients.x && t.Heure < R.heuresClients.y)
            {
                float minutesOuvertes = Mathf.Max(0.1f, R.minutesParJour * Mathf.Clamp01((R.heuresClients.y - R.heuresClients.x) / 24f));
                clientsRatesHillJour += clientsVilleParJour / minutesOuvertes * Temps.MinutesEcoulees;
            }
            if (Time.time >= prochainControle)
            {
                prochainControle = Time.time + 0.5f;
                Reagir();
                MontrerEtat();
            }
            if (Time.time >= prochainEntretien) { prochainEntretien = Time.time + 5f; Entretenir(); }
            float h = HeureAbsolue;
            if (h >= prochaineHeureJournal)
            {
                prochaineHeureJournal = Mathf.Floor(h) + 1f;
                Noter($"état : Hill {StockHill:0} kg ({RatioHill:0.00} j, {(HillOuverte ? "ouverte" : "FERMÉE")}), prix ×{Facteur(boucherHill):0.00}, force {ForceHill:0} ; " +
                      $"toi {StockJoueur:0} kg ({(JoueurOuverte ? "ouverte" : "fermée")}) ; clients aujourd'hui Hill {clientsHillJour}, toi {clientsJoueurJour}, ratés Hill {clientsRatesHillJour:0} ; " +
                      $"pris aux Hill {clientsPris}/{clientsAvantRacket} ; respect Hill {RespectHill:0}{(offreActive ? $" ; offre {offreLivrees}/{betesOffre}" : "")}");
            }
        }

        // ───── Le marché, pour les boutiques (CommerceAVendre.IVenteEnStock) ─────

        public bool Gere(CommerceAVendre c) => c && (c == boucherieHill || c == boucherieJoueur);

        // Ta part des clients : rien si ta boucherie est fermée ; tous si celle des Hill l'est ; sinon ta part (+ ta renommée).
        float PartJoueur(bool joueurOuverte, bool hillOuverte)
        {
            if (!joueurOuverte) return 0f;
            if (!hillOuverte) return 1f;
            float renommee = Joueur.Actuel ? Renommee.ValeurDe(Joueur.Actuel) : 0f;
            return Mathf.Clamp01(partJoueur + bonusRenommee * renommee / 100f);
        }

        public float ClientsParJour(CommerceAVendre c)
        {
            float part = PartJoueur(JoueurOuverte, HillOuverte);
            return clientsVilleParJour * (c == boucherieJoueur ? part : 1f - part);
        }

        public float Panier(CommerceAVendre c) => kgParClient * prixDetailKg;

        public string Fermeture(CommerceAVendre c)
        {
            if (c == boucherieHill && !HillOuverte) return "rupture de viande";
            if (c == boucherieJoueur && StockJoueur < kgParClient * 0.5f) return "plus de viande à l'étal";
            return null;
        }

        public void Vendu(CommerceAVendre c, float panier, bool avecCorps)
        {
            float kg = panier / Mathf.Max(0.01f, prixDetailKg);
            if (c == boucherieHill)
            {
                StockHill = Mathf.Max(0f, StockHill - kg);
                clientsHillJour++;
                if (!HillOuverte) Evenement($"la boucherie des Hill n'a plus de viande : elle FERME ({clientsHillJour} clients servis aujourd'hui)");
            }
            else if (c == boucherieJoueur)
            {
                StockJoueur = Mathf.Max(0f, StockJoueur - kg);
                clientsJoueurJour++;
                clientsPris++;   // chaque client de ta boucherie est un client que les Hill n'ont pas
                if (StockJoueur < kgParClient * 0.5f) Evenement("ton étal est vide : ta boucherie ferme");
            }
        }

        // ───── Le prix du boucher des Hill (Acheteur.FacteurMarche) ─────

        float Facteur(Acheteur a)
        {
            if (!a || a != boucherHill) return 1f;
            float manque = Mathf.Lerp(prixManque, prixPlein, Mathf.Clamp01(RatioHill / Mathf.Max(0.05f, ratioPlein)));
            float respect = 1f + effetRespect * Mathf.Clamp(RespectHill, -100f, 100f) / 100f;
            return manque * respect * (offreActive ? bonusOffre : 1f);
        }

        void BeteVendue(Acheteur a, Bovin bete, int prix)
        {
            if (a != boucherHill || !bete) return;
            float kg = bete.Poids * rendement;
            bool enManque = RatioHill < seuilManque;
            StockHill += kg;
            troupeau.Remove(bete);
            Evenement($"tu vends {bete.Nom} au boucher des Hill : {prix} $ ({bete.Poids:0} kg, prix ×{Facteur(a):0.00}) ; leur stock +{kg:0} kg → {StockHill:0} kg");
            if (enManque) ChangerRespect(3f, "tu les dépannes en plein manque");
            if (offreActive)
            {
                offreLivrees++;
                if (offreLivrees >= betesOffre)
                {
                    offreActive = false;
                    Objectifs.Cocher(CleObjectif);
                    ChangerRespect(respectOffreTenue, "offre tenue");
                    Message("merci");
                    Evenement($"offre des Hill TENUE ({offreLivrees}/{betesOffre})");
                }
                else Objectifs.Ajouter(CleObjectif, TexteObjectif());
            }
        }

        // ───── Ta boucherie : une bête menée à son étal (EtalViande) ─────

        public float KgDe(Bovin bete) => bete ? bete.Poids * rendement : 0f;

        public void MettreALEtal(Bovin bete)
        {
            if (!bete) return;
            float kg = KgDe(bete);
            StockJoueur += kg;
            troupeau.Remove(bete);
            Evenement($"tu mets {bete.Nom} à l'étal de ta boucherie : +{kg:0} kg (stock {StockJoueur:0} kg, {StockJoueur / kgParClient:0} clients, {StockJoueur * prixDetailKg:0} $ au détail)");
            Destroy(bete.gameObject);
            MontrerEtat();
        }

        // ───── Les Hill réagissent ─────

        void Reagir()
        {
            var t = Temps.Horloge;
            float h = HeureAbsolue;
            bool enManque = RatioHill < seuilManque;
            // leur offre expire
            if (offreActive && h > offreFin)
            {
                offreActive = false;
                Objectifs.Echouer(CleObjectif, $"{offreLivrees} / {betesOffre}");
                ChangerRespect(respectOffreRatee, "offre ratée");
                Message("rate");
                Evenement($"offre des Hill RATÉE ({offreLivrees}/{betesOffre}) : ils s'en souviendront");
            }
            bool journee = t && !t.Minuit && t.Heure >= 8f && t.Heure < 18f;
            // en manque, ils te respectent : ils t'écrivent (une fois par jour au plus)
            if (enManque && journee && !offreActive && jourOffre != Temps.JourActuel && RespectHill > respectColere)
            {
                jourOffre = Temps.JourActuel;
                offreActive = true;
                offreLivrees = 0;
                offreFin = h + heuresOffre;
                Message("offre");
                Objectifs.Ajouter(CleObjectif, TexteObjectif());
                if (boucherHill) Objectifs.Placer(CleObjectif, boucherHill.transform);
                Evenement($"les Hill sont en manque ({StockHill:0} kg) : leur boucherie t'écrit (offre : {betesOffre} bêtes avant {heuresOffre:0} h, payées ×{bonusOffre:0.00})");
            }
            // en manque, ils te détestent : ils viennent se servir à ta boutique
            if (enManque && journee && RespectHill <= respectColere && jourColere != Temps.JourActuel && LancerRacket($"en manque et ils te détestent (respect {RespectHill:0})"))
                jourColere = Temps.JourActuel;
            // tu leur prends trop de clients
            if (clientsPris >= clientsAvantRacket && LancerRacket($"tu leur as pris {clientsPris} clients"))
            {
                clientsPris = 0;
                ChangerRespect(respectRacket, "tu leur prends leurs clients");
            }
        }

        string TexteObjectif() => Langue.T($"Livrer {betesOffre} bêtes à la boucherie des Hill ({offreLivrees}/{betesOffre})");

        bool LancerRacket(string pourquoi)
        {
            if (!racket || !racket.AuCalme || !boucherieJoueur || !boucherieJoueur.Achete) return false;
            racket.Lancer();
            Evenement($"les Hill viennent à ta boucherie (racket) : {pourquoi}");
            return true;
        }

        void ChangerRespect(float ecart, string pourquoi)
        {
            if (!Joueur.Actuel || Mathf.Approximately(ecart, 0f)) return;
            StatutSocial.Changer(Joueur.Actuel, Clan.Hill, ecart);
            Evenement($"respect Hill {(ecart > 0 ? "+" : "")}{ecart:0} ({pourquoi}) → {RespectHill:0}");
        }

        // Leur force : la part de la ville qu'ils ont servie aujourd'hui (servis / (servis + chez toi + ratés)), lissée jour après jour.
        void FinDeJournee()
        {
            float total = clientsHillJour + clientsJoueurJour + clientsRatesHillJour;
            float part = total > 0.5f ? clientsHillJour / total : 1f;
            float avant = ForceHill;
            ForceHill = Mathf.Lerp(ForceHill, 100f * part, 0.4f);
            Evenement($"fin du jour {jour} : Hill {clientsHillJour} clients, toi {clientsJoueurJour}, ratés par les Hill {clientsRatesHillJour:0} → part des Hill {part:P0} ; force {avant:0} → {ForceHill:0}");
            clientsHillJour = clientsJoueurJour = 0;
            clientsRatesHillJour = 0f;
        }

        // ───── Ce qui se voit ─────

        void MontrerEtat()
        {
            Remplir(morceauxHill, StockHill / Mathf.Max(1f, Besoin));
            Remplir(morceauxJoueur, StockJoueur / Mathf.Max(1f, Besoin * 0.6f));
            if (fermeHill && fermeHill.activeSelf == HillOuverte) fermeHill.SetActive(!HillOuverte);
            bool joueurVide = boucherieJoueur && boucherieJoueur.Achete && StockJoueur < kgParClient * 0.5f;
            if (fermeJoueur && fermeJoueur.activeSelf != joueurVide) fermeJoueur.SetActive(joueurVide);
            // leurs hommes : autant que leur force (0 à 3)
            int presents = Mathf.Clamp(Mathf.CeilToInt(ForceHill / 100f * hommes.Count - 0.15f), 0, hommes.Count);
            for (int i = 0; i < hommes.Count; i++) if (hommes[i] && hommes[i].activeSelf != i < presents) hommes[i].SetActive(i < presents);
        }

        static void Remplir(List<Renderer> morceaux, float part)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Clamp01(part) * morceaux.Count), 0, morceaux.Count);
            if (part > 0.001f) n = Mathf.Max(1, n);
            for (int i = 0; i < morceaux.Count; i++) if (morceaux[i] && morceaux[i].enabled != i < n) morceaux[i].enabled = i < n;
        }

        // Le troupeau de l'essai : prêt pour le boucher, et il le reste (voir l'en-tête : artifice de l'essai).
        void Entretenir()
        {
            var r = ReglagesRanch.Charges;
            float mois = 20f;
            foreach (var b in troupeau)
            {
                if (!b) continue;
                Poser(b, typeof(Bovin), "ageMinutes", mois * (r ? r.secondesParMois : 60f) / 60f);
                if (b.Sante < 92f) Poser(b, typeof(Bovin), "sante", 95f);
                if (b.Poids < 540f) Poser(b, typeof(Bovin), "poids", 560f + Random.Range(0f, 40f));
                Poser(b, typeof(Bovin), "faim", 100f);
                Poser(b, typeof(Bovin), "soif", 100f);
                Poser(b, typeof(Animal), "cumulJauges", 85f * 100000f);
                Poser(b, typeof(Animal), "minutesSuivies", 100000f);
            }
            troupeau.RemoveAll(b => !b);
        }

        static void Poser(object cible, System.Type type, string champ, float valeur)
        {
            var f = type.GetField(champ, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (f != null && f.FieldType == typeof(float)) f.SetValue(cible, valeur);
        }

        // ───── Les messages de leur boucherie (téléphone) ─────

        const string PrefixeMessage = "viandehill|";
        const string ContactHill = "Boucherie des Hill";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void DeclarerMessages()
        {
            TelephoneJoueur.Declarer(new TelephoneJoueur.SorteMessage { prefixe = PrefixeMessage, contact = _ => ContactHill, bulles = Bulles });
            TelephoneJoueur.DeclarerContacts(40, liste =>
            {
                foreach (var cle in TelephoneJoueur.MessagesRecus()) if (cle.StartsWith(PrefixeMessage)) { liste.Add(ContactHill); return; }
            });
        }

        void Message(string sorte) =>
            TelephoneJoueur.Recevoir($"{PrefixeMessage}{TelephoneJoueur.MessagesRecus().Length}|{sorte}|{betesOffre}|{Mathf.RoundToInt(heuresOffre)}|{Mathf.RoundToInt((bonusOffre - 1f) * 100f)}");

        static void Bulles(string cle, List<string> bulles)
        {
            var v = cle.Substring(PrefixeMessage.Length).Split('|');
            if (v.Length < 5) return;
            switch (v[1])
            {
                case "offre":
                    bulles.Add(Langue.T($"On n'a presque plus de viande à la boucherie. Amène-nous {v[2]} bêtes dans les {v[3]} heures, on te les paie {v[4]} % de plus."));
                    break;
                case "merci": bulles.Add(Langue.T("Bien reçu. Les Hill n'oublient pas ceux qui les aident.")); break;
                case "rate": bulles.Add(Langue.T("Tu n'es pas venu. Les Hill n'oublient pas non plus ça.")); break;
            }
        }

        // ───── Journal et debug ─────

        void Evenement(string quoi)
        {
            dernierEvenement = quoi;
            Noter(quoi);
        }

        void Noter(string quoi)
        {
            var t = Temps.Horloge;
            string ligne = $"[{Time.time:0} s, jour {(t ? t.Jour : 0)} {(t ? t.HeureAffichee : "?")}] {quoi}";
            Debug.Log("Ranch : marché de la viande : " + quoi);
#if UNITY_EDITOR
            try
            {
                if (journal == null)
                {
                    Directory.CreateDirectory("Logs/Tests");
                    journal = new StreamWriter("Logs/Tests/marche_viande.txt", false) { AutoFlush = true };
                    journal.WriteLine($"Marché de la viande des Hill — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                }
                journal.WriteLine(ligne);
            }
            catch (System.Exception ex) { Debug.LogWarning($"Ranch : marché de la viande : journal impossible ({ex.Message})."); }
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // [F8] > Viande : l'état en clair et de quoi forcer les situations.
        public static void DessinerOnglet()
        {
            var m = Instance;
            if (!m) { GUILayout.Label("Pas de marché de la viande dans cette scène (« TOUT LANCER : le marché de la viande des Hill »)."); return; }
            var t = Temps.Horloge;
            GUILayout.Label($"Jour {(t ? t.Jour : 0)}, {(t ? t.HeureAffichee : "?")}   ·   vitesse ×{Time.timeScale:0}");
            GUILayout.Label($"BOUCHERIE DES HILL : {m.StockHill:0} kg = {m.RatioHill:0.00} jour de la ville ({(m.HillOuverte ? "ouverte" : "FERMÉE : rupture")})");
            GUILayout.Label($"  le boucher paie ×{m.Facteur(m.boucherHill):0.00} (manque, respect{(m.offreActive ? ", offre" : "")}) ; force des Hill {m.ForceHill:0}/100");
            GUILayout.Label($"TA BOUCHERIE : {m.StockJoueur:0} kg ({m.StockJoueur / m.kgParClient:0} clients) au détail {m.prixDetailKg:0.00} $/kg ({(m.JoueurOuverte ? "ouverte" : "fermée")})");
            GUILayout.Label($"Clients aujourd'hui : Hill {m.clientsHillJour}, toi {m.clientsJoueurJour}, ratés par les Hill {m.clientsRatesHillJour:0} ; ta part {m.PartJoueur(m.JoueurOuverte, m.HillOuverte):P0}");
            GUILayout.Label($"Pris aux Hill : {m.clientsPris}/{m.clientsAvantRacket} avant leur visite ; respect Hill {m.RespectHill:0} (colère ≤ {m.respectColere:0})");
            GUILayout.Label(m.offreActive ? $"OFFRE DES HILL : {m.offreLivrees}/{m.betesOffre} bêtes, encore {m.offreFin - HeureAbsolue:0} h" : "Pas d'offre en cours.");
            GUILayout.Label($"Ton troupeau : {m.troupeau.Count} bête(s) prêtes");
            if (!string.IsNullOrEmpty(m.dernierEvenement)) GUILayout.Label("Dernier : " + m.dernierEvenement);
            GUILayout.BeginHorizontal();
            foreach (float v in new[] { 1f, 3f, 6f }) if (GUILayout.Button($"Vitesse ×{v:0}")) Time.timeScale = v;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Hill : stock à 0")) { m.StockHill = 0f; m.Evenement("debug : stock des Hill vidé"); }
            if (GUILayout.Button("Hill : livraison")) { m.StockHill += m.livraisonHill.y; m.Evenement("debug : livraison des Hill"); }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Respect Hill −30")) m.ChangerRespect(-30f, "debug");
            if (GUILayout.Button("Respect Hill +30")) m.ChangerRespect(30f, "debug");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Une vache au licol")) m.VacheAuLicol();
            if (GUILayout.Button("Une bête de plus (pâturage)")) m.NouvelleBete();
            if (GUILayout.Button("+100 kg à ton étal")) { m.StockJoueur += 100f; m.Evenement("debug : +100 kg à ton étal"); }
            GUILayout.EndHorizontal();
        }
#endif

        // Une vache adulte au licol de John, à côté de lui (comme une bête achetée au marché : Bovin.PreparerAchat, avant son Start).
        void VacheAuLicol()
        {
            var mains = FindAnyObjectByType<Mains>();
            if (!modeleBete || !mains) return;
            if (mains.BeteMenee) { Evenement("debug : tu mènes déjà une bête"); return; }
            var j = mains.transform;
            var b = Instantiate(modeleBete, j.position + j.right * 1.8f - j.forward * 0.5f, j.rotation);
            b.PreparerAchat(Bovin.Sexe.Vache, false, mains);
            troupeau.Add(b);
            Entretenir();
            Evenement($"une vache au licol pour toi : {b.Nom}");
        }

        void NouvelleBete()
        {
            if (!modeleBete) return;
            var p = pointNouvelleBete ? pointNouvelleBete.position : transform.position;
            var b = Instantiate(modeleBete, p + new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-2f, 2f)), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            troupeau.Add(b);
            Evenement("debug : une bête de plus dans ton pâturage");
        }
    }
}
