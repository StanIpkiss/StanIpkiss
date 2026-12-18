using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ranch
{
    // LES CLIENTS D'UN COMMERCE POSSÉDÉ (2026-12-02, Benjamin : « il n'y a pas de clients qui viennent, comment rendre ça plus vivant ? »
    // → choisi : « les clients font la recette » ; Docs/CommercesPossedes.md « Les clients »). La recette ne coule plus toute seule dans
    // la caisse : de vrais PNJ (ReglagesRanch.clientsCommerce, fiche + corps + dialogue) arrivent du bout de la rue, entrent par la porte,
    // font la queue devant le comptoir, paient (l'argent entre à ce moment-là, le son de la caisse si le joueur est tout près), repartent.
    //  - COMBIEN : la recette de la semaine ne change pas (RecetteParSemaine : le type, les employés au comptoir et leur qualité) ; elle se
    //    fait pendant les heures des clients (`heuresClients`, 8 h à 20 h) ; un client dépense `panierClient` (± `ecartPanierClient`) : il
    //    en vient donc d'autant plus que la recette est grosse. Personne au comptoir : pas de client.
    //  - LES FOX (leur hausse, MoteurClans, lue par MenacesCommerce.HausseFournisseurs) : ce qu'un client paie arrive diminué de la part
    //    des fournisseurs.
    //  - LE RACKET (une menace en cours sur cette boutique, MenacesCommerce : RacketClan s'y inscrit) : aucun client ne vient, ceux qui sont
    //    là s'enfuient en courant sans payer.
    //  - LE JOUEUR LOIN (> `distanceClientsVisibles`) ou trop de monde (> `clientsMaxEnBoutique`) : les achats comptent sans corps (la
    //    boutique tourne sans lui ; pas de PNJ qui marche là où personne ne le voit). Un client n'apparaît que hors de la vue du joueur.
    // Pas sauvé : les clients en route (au chargement, la boutique est vide ; l'argent déjà payé est dans la caisse, sauvée).
    // Journal (éditeur) : Logs/Tests/clients_commerce.txt.
    public partial class CommerceAVendre
    {
        class ClientEnBoutique
        {
            public Transform pnj;
            public CorpsPnj corps;
            public int rang = -1;        // sa place dans la file (0 : au comptoir)
            public float auComptoirDepuis = -1f;
            public float panier;
            public float depuis;
            // (2026-12-02, Benjamin : « qu'ils se baladent un peu dans la boutique, qu'ils regardent les produits, et après ils paient »)
            public int arretsRestants;
            public bool enFlanerie;      // en marche vers un arrêt, ou arrêté à regarder
            public float finArret = -1f; // l'heure où il quitte l'arrêt en cours (-1 : en marche)
            public bool dansLaFile;
        }

        // Tous les clients dans la boutique (ceux qui flânent et ceux de la file) ; la file : dans l'ordre où ils viennent payer.
        readonly List<ClientEnBoutique> file = new List<ClientEnBoutique>();
        readonly List<ClientEnBoutique> filePaiement = new List<ClientEnBoutique>();
        float attenteClients;           // l'argent « dû » par les clients à venir ($) : un client vient quand il y a de quoi faire son panier
        float prochainPanier = -1f;
        float prochainControleClients;

        // ce que montre le debug ([F8] > Commerces)
        public int ClientsDuJour { get; private set; }
        public int ClientsSansCorpsDuJour { get; private set; }
        public float VentesDuJour { get; private set; }
        public int ClientsEnBoutique => file.Count;
        public string EtatClients { get; private set; } = "";
        int jourDesClients = -1;

        static StreamWriter journalClients;

        // ───── UNE MARCHANDISE EN STOCK (2026-12-02, prototype du marché de la viande : Economie/MarcheViande, Docs/MarcheViande.md) ─────
        // Un commerce qui vend une marchandise en stock (la viande) : ses clients ne viennent plus de sa recette par semaine, mais de ce que
        // décide le marché (combien par jour, leur panier) ; sans stock, il ferme ; chaque client vendu consomme le stock. Le commerce ne
        // connaît pas le marché : le marché s'inscrit ici (même façon que MenacesCommerce).
        public interface IVenteEnStock
        {
            bool Gere(CommerceAVendre commerce);
            float ClientsParJour(CommerceAVendre commerce);
            float Panier(CommerceAVendre commerce);
            // Pourquoi il est fermé à cause du stock (null : ouvert).
            string Fermeture(CommerceAVendre commerce);
            void Vendu(CommerceAVendre commerce, float panier, bool avecCorps);
        }
        public static IVenteEnStock VenteEnStock;
        IVenteEnStock Stock => VenteEnStock != null && VenteEnStock.Gere(this) ? VenteEnStock : null;

        // Les clients viennent-ils en ce moment ? (pourquoi pas, sinon)
        bool ClientsOuverts(out string pourquoi)
        {
            if (!(Achete || tenuParLeClan) || AAmenager) { pourquoi = "pas à toi (ou pas encore aménagé)"; return false; }
            if (!clientsAutomatiques) { pourquoi = "ses clients viennent d'ailleurs (clients automatiques coupés)"; return false; }
            if (!tenuParLeClan && RecetteParSemaine <= 0) { pourquoi = "personne au comptoir"; return false; }
            if (RacketEnCours()) { pourquoi = "racket en cours : les clients ne viennent pas"; return false; }
            var stock = Stock;
            string rupture = stock != null ? stock.Fermeture(this) : null;
            if (rupture != null) { pourquoi = rupture; return false; }
            var t = Temps.Horloge;
            if (t && R)
            {
                if (t.Minuit || t.Heure < R.heuresClients.x || t.Heure >= R.heuresClients.y)
                {
                    pourquoi = $"fermé (clients de {Temps.FormatHeure(R.heuresClients.x)} à {Temps.FormatHeure(R.heuresClients.y)})";
                    return false;
                }
            }
            pourquoi = "ouvert";
            return true;
        }

        // (audit 2026-12-02 : par MenacesCommerce, où le racket du clan s'inscrit ; le commerce ne connaît pas les clans)
        bool RacketEnCours() => MenacesCommerce.EnCoursSur(this);

        // Appelé par Update (CommerceAVendre.Personnel.cs), le commerce acheté.
        void MettreAJourClients()
        {
            if (!R) return;
            int jour = Temps.JourActuel;
            if (jour != jourDesClients) { jourDesClients = jour; ClientsDuJour = 0; ClientsSansCorpsDuJour = 0; VentesDuJour = 0f; }

            bool ouvert = ClientsOuverts(out string pourquoi);
            if (ouvert)
            {
                // la recette de la semaine, répartie sur les heures des clients (minutes réelles : une journée = minutesParJour)
                float fractionOuverte = Mathf.Clamp01((R.heuresClients.y - R.heuresClients.x) / 24f);
                float minutesOuvertes = Mathf.Max(0.1f, R.minutesParJour * fractionOuverte);
                var stock = Stock;
                float parJour = stock != null ? stock.ClientsParJour(this) * stock.Panier(this) : RecetteParSemaine / 7f;
                attenteClients += parJour / minutesOuvertes * Temps.MinutesEcoulees;
            }
            if (RacketEnCours() && file.Count > 0) FuirTous();

            if (Time.time >= prochainControleClients)
            {
                prochainControleClients = Time.time + 0.25f;
                if (prochainPanier < 0f) prochainPanier = TirerPanier();
                bool joueurLoin = JoueurLoin();
                // un client de plus : il y a de quoi faire son panier
                while (ouvert && attenteClients >= prochainPanier)
                {
                    bool place = file.Count < R.clientsMaxEnBoutique && R.clientsCommerce != null && R.clientsCommerce.Length > 0;
                    if (!joueurLoin && place)
                    {
                        bool vu = VuParLeJoueur(PointArrivee());
                        if (vu && attenteClients < prochainPanier * 3f) break;   // il attend que le bout de la rue soit hors de vue
                        if (!vu && FaireVenirClient(prochainPanier)) { attenteClients -= prochainPanier; prochainPanier = TirerPanier(); continue; }
                    }
                    // sans corps : le joueur est loin, la boutique est pleine, ou le bout de la rue reste en vue trop longtemps
                    Encaisser(prochainPanier, null);
                    ClientsSansCorpsDuJour++;
                    attenteClients -= prochainPanier;
                    prochainPanier = TirerPanier();
                }
                if (!ouvert) attenteClients = 0f;   // (fermé : rien ne s'accumule)
                PlacerFile();
                EtatClients = $"{pourquoi} ; {file.Count} en boutique ; prochain client dans {(ouvert ? $"{Mathf.Max(0f, prochainPanier - attenteClients):0.0} $" : "—")}";
            }
        }

        float TirerPanier()
        {
            var stock = Stock;
            float panier = stock != null ? stock.Panier(this) : R ? R.panierClient : 6f;
            return R ? Mathf.Max(1f, panier * Random.Range(1f - R.ecartPanierClient, 1f + R.ecartPanierClient)) : panier;
        }

        bool JoueurLoin()
        {
            var cam = Camera.main;
            return !cam || (cam.transform.position - transform.position).sqrMagnitude > R.distanceClientsVisibles * R.distanceClientsVisibles;
        }

        bool FaireVenirClient(float panier)
        {
            var prefab = R.clientsCommerce[Random.Range(0, R.clientsCommerce.Length)];
            if (!prefab) return false;
            // pas deux fois le même personnage en même temps
            foreach (var c in file) if (c.pnj && c.pnj.name == prefab.name) { prefab = null; break; }
            if (!prefab) foreach (var p in R.clientsCommerce) if (p && !file.Exists(c => c.pnj && c.pnj.name == p.name)) { prefab = p; break; }
            if (!prefab) return false;
            var depart = PointArrivee();
            var comptoir = PlaceClient(0, out var face);
            var vers = Vector3.ProjectOnPlane(comptoir - depart, Vector3.up);
            var pnj = Instantiate(prefab, depart, vers.sqrMagnitude > 0.01f ? Quaternion.LookRotation(vers) : Quaternion.identity);
            pnj.name = prefab.name;
            var client = new ClientEnBoutique { pnj = pnj.transform, panier = panier, depuis = Time.time,
                arretsRestants = Random.Range(Mathf.Max(0, R.arretsClient.x), Mathf.Max(R.arretsClient.x, R.arretsClient.y) + 1) };
            file.Add(client);
            ClientsDuJour++;
            NoterClient($"un client arrive ({prefab.name}, panier {panier:0} $) ; {file.Count} en boutique");
            return true;
        }

        // La place du n-ième client : devant le comptoir (face au commerçant), la file derrière.
        Vector3 PlaceClient(int rang, out Vector3 face)
        {
            var poste = PostePosition(0, out var faceCommercant);
            faceCommercant = Vector3.ProjectOnPlane(faceCommercant, Vector3.up).normalized;
            face = -faceCommercant;
            return poste + faceCommercant * (R.distanceClientComptoir + 0.9f * rang);
        }

        // Un endroit où flâner : dans la boutique, devant le comptoir, sans mur ni meuble entre lui et l'espace des clients ; null : aucun trouvé.
        Vector3? PointFlanerie()
        {
            var place = PlaceClient(0, out var versCommercant);
            var avant = -versCommercant;   // du comptoir vers la salle
            var cote = Vector3.Cross(Vector3.up, avant).normalized;
            var centre = place + avant * (R.rayonFlanerBoutique * 0.6f);
            for (int essai = 0; essai < 12; essai++)
            {
                var p = centre + cote * Random.Range(-R.rayonFlanerBoutique, R.rayonFlanerBoutique) + avant * Random.Range(-R.rayonFlanerBoutique * 0.5f, R.rayonFlanerBoutique * 0.6f);
                if (porteDehors && porteDedans && !Dedans(p)) continue;
                var haut = p + Vector3.up * 1f;
                if (Physics.CheckSphere(haut, 0.35f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.Linecast(place + Vector3.up * 1f, haut, out var touche, ~0, QueryTriggerInteraction.Ignore) && !touche.collider.GetComponentInParent<CorpsPnj>()) continue;
                return p;
            }
            return null;
        }

        // Il flâne (quelques arrêts : il regarde les produits), puis vient payer.
        void Flaner(ClientEnBoutique c)
        {
            if (c.finArret >= 0f)
            {
                if (Time.time < c.finArret) return;
                c.finArret = -1f;
                c.arretsRestants--;
            }
            else if (c.enFlanerie)
            {
                if (!c.corps.Arrive)
                {
                    if (Time.time - c.depuis > 90f) { c.arretsRestants = 0; c.enFlanerie = false; }
                    return;
                }
                // arrivé : il regarde (tourné un peu au hasard, vers les rayons)
                PlaceClient(0, out var versCommercant);
                var regard = Quaternion.Euler(0f, Random.Range(-120f, 120f), 0f) * -versCommercant;
                c.corps.FaireFace(regard);
                c.finArret = Time.time + Random.Range(R.secondesParArret.x, Mathf.Max(R.secondesParArret.x, R.secondesParArret.y));
                return;
            }
            if (c.arretsRestants > 0)
            {
                var p = PointFlanerie();
                if (p.HasValue)
                {
                    c.enFlanerie = true;
                    c.depuis = Time.time;
                    c.corps.SuivreChemin(Chemin(c.pnj.position, p.Value));
                    return;
                }
                c.arretsRestants = 0;   // pas de place pour flâner : il va payer
            }
            c.enFlanerie = false;
            c.dansLaFile = true;
            c.depuis = Time.time;
            filePaiement.Add(c);
            NoterClient($"un client a fini de regarder : il vient payer ({filePaiement.Count} dans la file)");
        }

        // Chacun à sa place : ceux qui flânent flânent ; dans la file, le premier au comptoir, les suivants derrière ; le premier paie vite et repart.
        void PlacerFile()
        {
            for (int i = file.Count - 1; i >= 0; i--)
            {
                var c = file[i];
                if (!c.pnj) { file.RemoveAt(i); filePaiement.Remove(c); continue; }
                if (!c.corps) c.corps = CorpsPnj.De(c.pnj);
            }
            foreach (var c in file.ToArray()) if (c.corps && !c.dansLaFile) Flaner(c);
            for (int i = 0; i < filePaiement.Count; i++)
            {
                var c = filePaiement[i];
                if (!c.corps) continue;
                if (c.rang != i)
                {
                    c.rang = i;
                    c.auComptoirDepuis = -1f;
                    var place = PlaceClient(i, out var face);
                    c.corps.SuivreChemin(Chemin(c.pnj.position, place), face);
                }
                // coincé en route : au bout de 90 s, il renonce et repart (sa vente est perdue ; le journal le dit)
                if (!c.corps.Arrive)
                {
                    if (Time.time - c.depuis > 90f) { NoterClient($"un client coincé en route renonce (à {Vector3.Distance(c.pnj.position, PlaceClient(i, out _)):0.0} m de sa place)"); Partir(c, false); i--; }
                    continue;
                }
                if (i != 0) continue;
                if (c.auComptoirDepuis < 0f) c.auComptoirDepuis = Time.time;
                if (Time.time - c.auComptoirDepuis < R.secondesPourPayer) continue;
                Encaisser(c.panier, c.pnj);
                Partir(c, false);
                i--;
            }
        }

        void Encaisser(float panier, Transform client)
        {
            Stock?.Vendu(this, panier, client != null);
            float hausse = Achete ? MenacesCommerce.HausseFournisseurs : 0f;
            float paye = panier * (1f - hausse);
            if (caisse) caisse.Encaisser(paye);
            VentesDuJour += paye;
            if (client)
            {
                var cam = Camera.main;
                if (cam && (cam.transform.position - client.position).sqrMagnitude < 10f * 10f) MenuBoucher.JouerSonVente();
                NoterClient($"un client paie {paye:0.0} $ (panier {panier:0.0} ${(hausse > 0f ? $", −{hausse:P0} hausse des Fox" : "")}) ; caisse {(caisse ? caisse.Argent : 0f):0} $");
            }
        }

        void Partir(ClientEnBoutique c, bool enCourant)
        {
            file.Remove(c);
            filePaiement.Remove(c);
            if (!c.pnj) return;
            if (c.corps) c.corps.Courir(enCourant);
            StartCoroutine(PartirAPied(c.pnj, PointArrivee()));
        }

        void FuirTous()
        {
            NoterClient($"racket : {file.Count} client(s) s'enfuient sans payer");
            foreach (var c in file.ToArray()) Partir(c, true);
        }

        // L'essai : un client tout de suite (son panier compte dans la recette).
        public void EssaiClient()
        {
            if (!R || !Achete) return;
            if (!FaireVenirClient(TirerPanier())) NoterClient("essai : pas de client possible (personnages manquants ?)");
        }

        void NoterClient(string quoi)
        {
            Noter($"clients : {quoi}");
#if UNITY_EDITOR
            try
            {
                if (journalClients == null)
                {
                    Directory.CreateDirectory("Logs/Tests");
                    journalClients = new StreamWriter("Logs/Tests/clients_commerce.txt", false) { AutoFlush = true };
                    journalClients.WriteLine($"Clients des commerces — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                }
                var t = Temps.Horloge;
                journalClients.WriteLine($"[{Time.time:0} s, {(t ? t.HeureAffichee : "?")}] {nomCommerce} : {quoi}");
            }
            catch (System.Exception ex) { Debug.LogWarning($"Ranch : clients : journal impossible ({ex.Message})."); }
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OublierJournalClients() { journalClients?.Dispose(); journalClients = null; }
    }
}
