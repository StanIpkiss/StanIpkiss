using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ranch
{
    // LES COMMANDES D'ŒUFS (2026-12-03, Benjamin : « pour l'instant, vendre, c'est chiant ; il faut du jeu » ; validé : les COMMANDES, la
    // progression par la RENOMMÉE ; les ÉTOILES de chaque mission ; Docs/Commandes.md). La ville commande des œufs au
    // joueur ; il choisit lesquelles accepter (téléphone, appli « Commandes ») et livre lui-même, avant l'heure.
    //  - LES CLIENTS (`ReglagesRanch.clientsOeufs`) : un nom, OÙ livrer (le nom d'un objet de la carte, ou « @voisine » : la maison du
    //    quartier la plus proche du ranch), la renommée qu'il faut pour qu'il commande (les gros clients viennent avec la renommée), ses
    //    quantités à 1, 2 et 3 étoiles de mission, son prix à 3 étoiles, le permis qu'il demande (BureauDuComte).
    //  - LES OFFRES (2026-12-04, Benjamin : « ça manque de missions » ; « le mieux, c'est d'ajouter chaque niveau de mission : une
    //    mission niveau 1, 2 et 3 » ; « si je n'ai pas beaucoup d'œufs, je peux prendre celle qui est à côté ») : de `heuresCommandes`,
    //    il y a TOUJOURS UNE OFFRE DE CHAQUE NIVEAU qui attend (1★, 2★, 3★), chacune d'un client de sa tranche de distance ; le joueur
    //    choisit. Une offre acceptée, refusée ou partie (pas acceptée en `heuresPourAccepter`) : la suivante de ce niveau arrive
    //    `heuresEntreCommandes` plus tard ; le téléphone sonne. Aucun client libre dans la tranche (renommée, permis, déjà une
    //    commande) : pas d'offre de ce niveau, il réessaie toutes les demi-heures.
    //  - ACCEPTÉE : un objectif (« Livrer 12 œufs à l'épicerie avant 14:00 »), marqué sur la boussole, et une CAISSE DE LIVRAISON posée
    //    devant chez lui ([E] : les œufs des paniers du joueur y vont, en une ou plusieurs fois).
    //  - COMPLÈTE avant l'heure : payée (œufs × prix), +`renommeeCommandeReussie`. L'HEURE PASSÉE sans tout : les œufs livrés sont payés,
    //    −`renommeeCommandeRatee` ; il ne perd pas le client.
    //  - LES ÉTOILES CLASSENT LA MISSION (2026-12-04, Benjamin : « les missions 3 étoiles où il y a de l'argent++ sont faciles, parfois
    //    proches » ; « les étoiles catégorisent les missions ») : 1★ facile, 3★ dure, et CE QUI PAIE, C'EST CE QUI REND DUR. Une mission
    //    à N étoiles : la quantité N du PALIER DU JOUEUR (`paliersDeVente`, 2026-12-08 ; avant : celle du client), n'importe quel client
    //    ouvert (2026-12-07 : plus de tranche de distance), un délai tiré du VRAI trajet (`heuresPreparationParEtoiles`[N] + trajet ×
    //    `margeTrajetParEtoiles`[N] : serré à 3★), le prix × le palier du joueur × `prixParEtoiles`[N] × (1 + `bonusPrixParKm` × km), et la chance d'être
    //    GARDÉE par les Hill `chanceGardeeParEtoiles`[N] (+`bonusPrixGardee` au prix). Il y a toujours une 1★ qui attend.
    //    (Avant : les étoiles étaient la confiance du client et rendaient ses missions faciles plus grosses et mieux payées.)
    //  - Refuser une offre : rien (c'est un choix).
    //  - GARDÉES (2026-12-03, Benjamin : « sur certaines commandes, des Hill qui attendent, qui nous gênent ; quelque chose pour les
    //    contourner ») : `chanceGardeeParEtoiles` des commandes ont `gardesParCommande` Hill postés devant la caisse (PatrouilleClan.LancerGarde :
    //    racket, poursuite, bagarre comme les autres) ; pour les contourner : l'ENTRÉE ARRIÈRE (une 2e caisse, derrière le bâtiment, trouvée
    //    toute seule ou un objet « Livraison arrière » posé près de lui ; l'objectif la montre) et NE PAS SE FAIRE VOIR (ils ne repèrent
    //    que ce qu'ils voient ; accroupi, deux fois plus près). Sur la carte du téléphone : l'icône des Hill.
    // Sauvé (Sauvegarde.Partie.commandesOeufs). Journal : Logs/Tests/commandes_oeufs.txt. [F8] > Commandes.
    public class CommandesOeufs : MonoBehaviour
    {
        static CommandesOeufs instance;
        public static CommandesOeufs Instance => instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Brancher()
        {
            PoseAutomatique.Abonner<CommandesOeufs>("Commandes d'œufs", scene =>
            {
                var r = ReglagesRanch.Charges;
                return r && r.SceneAvecDette(scene.name);
            });
            // (2026-12-07) le message d'un NOUVEAU client (voir VoirNouveauxClients)
            TelephoneJoueur.Declarer(new TelephoneJoueur.SorteMessage
            {
                prefixe = PrefixeNouveau,
                contact = cle => cle.Substring(PrefixeNouveau.Length),
                bulles = (cle, bulles) => bulles.Add(Langue.T("Bonjour. On entend parler de vos œufs : on aimerait vous en commander.")),
            });
            TelephoneJoueur.DeclarerContacts(41, ContactsNouveaux);
        }

        const string PrefixeNouveau = "nouveauclientoeufs|";

        static void ContactsNouveaux(List<string> liste)
        {
            foreach (var cle in TelephoneJoueur.MessagesRecus())
                if (cle.StartsWith(PrefixeNouveau) && !liste.Contains(cle.Substring(PrefixeNouveau.Length))) liste.Add(cle.Substring(PrefixeNouveau.Length));
        }

        // ───── Les données (sauvées) ─────

        [System.Serializable]
        public class Commande
        {
            public int id;
            public string client;
            public int quantite, livres;
            public float prixOeuf;
            public float echeance;        // heure absolue du jeu (jour × 24 + heure) avant laquelle livrer
            public float offreJusqua;     // offre pas encore acceptée : elle s'en va à cette heure absolue
            public bool acceptee;
            public bool gardee;           // des Hill gardent l'entrée principale (2026-12-03)
            public bool exigeante;        // (2026-12-04, remplacé le même jour par les étoiles ; lu seulement dans une ancienne partie)
            public int etoiles;           // (2026-12-04) sa catégorie : 1 facile … 3 dure ; 0 : ancienne partie
            public float distance;        // du ranch au point de livraison (m), au moment de l'offre
            public int Etoiles => etoiles > 0 ? Mathf.Clamp(etoiles, 1, 3) : (exigeante ? 3 : 1);
            // (2026-12-04, Benjamin : « diversifie les endroits, ce sont les mêmes ; le quartier résidentiel… ») le client de
            // ReglagesRanch.clientsOeufs (vide : « client ») et, pour les habitants (« @quartier »), le numéro de leur maison
            public string type;
            public int lot = -1;
            public string Type => string.IsNullOrEmpty(type) ? client : type;
            public float delai;           // le temps pour livrer une fois acceptée (heures du jeu ; 0 : celui du client)
            // (2026-12-08, PaliersMissions) le palier de renommée de la mission (0 Inconnu … 4 Le boss) : ses quantités, ses prix, son
            // onglet dans le téléphone ; -1 : ancienne partie (le palier du joueur)
            public int palier = -1;
            public int Palier => palier >= 0 ? palier : PaliersMissions.DuJoueur;
            public int Reste => Mathf.Max(0, quantite - livres);
            public int Total => Mathf.RoundToInt(quantite * prixOeuf);
        }

        [System.Serializable]
        class Etat
        {
            public List<Commande> commandes = new List<Commande>();
            // (les étoiles des clients, avant le 2026-12-04 : plus lues)
            public List<string> clients = new List<string>();
            public List<int> etoiles = new List<int>();
            public float prochaineOffre = -1f;   // (avant le 2026-12-04 ; plus lu)
            // (2026-12-04) l'heure absolue à partir de laquelle une offre 1★, 2★, 3★ peut revenir (avant le 2026-12-08 ; plus lu)
            public float[] prochaineParEtoiles = new float[3];
            // (2026-12-08, PaliersMissions) la même chose pour chaque palier : [palier × 3 + étoiles − 1] (vide : ancienne partie, tout de suite)
            public float[] prochaineParPalier = new float[0];
            public int prochainId = 1;
            public int reussies, ratees;
            // (2026-12-07) les clients déjà ouverts au joueur ; ceux qui viennent de s'ouvrir et attendent leur 1re offre
            public List<string> connus = new List<string>();
            public bool connusFaits;
            public List<string> nouveaux = new List<string>();
        }

        Etat etat = new Etat();
        Temps temps;
        float prochain;
        readonly Dictionary<int, PointLivraison> caisses = new Dictionary<int, PointLivraison>();
        readonly Dictionary<int, PointLivraison> caissesArriere = new Dictionary<int, PointLivraison>();
        readonly Dictionary<int, PatrouilleClan> gardes = new Dictionary<int, PatrouilleClan>();
        static ReglagesRanch Reglages => ReglagesRanch.Charges;

        public static IReadOnlyList<Commande> Commandes => instance ? instance.etat.commandes : new List<Commande>();
        public static int Reussies => instance ? instance.etat.reussies : 0;
        public static int Ratees => instance ? instance.etat.ratees : 0;
        // Une offre pas encore vue dans le téléphone (la pastille).
        public static bool NouvelleOffre { get; private set; }
        public static void OffresVues() => NouvelleOffre = false;

        void Awake()
        {
            if (instance && instance != this) { Destroy(this); return; }
            instance = this;
        }

        void OnDestroy()
        {
            if (instance != this) return;
            instance = null;
            PaliersMissions.Vider();   // (la carte quittée : une nouvelle partie a tous ses paliers cochés)
        }

        float Maintenant => temps ? temps.Jour * 24f + temps.Heure : 0f;

        // ───── Les clients ─────

        public static ReglagesRanch.ClientOeufs Client(string nom)
        {
            var r = Reglages;
            if (!r || r.clientsOeufs == null) return null;
            foreach (var c in r.clientsOeufs) if (c != null && c.nom == nom) return c;
            return null;
        }

        // Où livrer à ce client (le trottoir devant son lieu) ; faux : son lieu n'est pas dans la carte.
        public static bool OuLivrer(ReglagesRanch.ClientOeufs c, out Vector3 point, out Vector3 regard)
        {
            point = regard = Vector3.zero;
            if (c == null || string.IsNullOrEmpty(c.lieu)) return false;
            if (c.lieu == "@voisine")
            {
                // la maison du quartier la plus proche du ranch du joueur
                var ranch = ZoneRanch.DuJoueur();
                Vector3 depuis = ranch ? ranch.transform.position : Vector3.zero;
                Transform proche = null;
                foreach (var lot in QuartierResidentiel.Lots())
                    if (lot && (!proche || Vector3.Distance(lot.position, depuis) < Vector3.Distance(proche.position, depuis))) proche = lot;
                if (!proche) return false;
                point = QuartierResidentiel.DevantPorte(proche);
                regard = proche.position;
                return true;
            }
            var trouve = Lieu(c.lieu);
            if (!trouve) return false;
            point = DevantLaPorte(trouve, PatrouilleClan.Trottoir(trouve.position));
            regard = trouve.position;
            return true;
        }

        // (2026-12-10, Benjamin : « mets les points de livraison devant les maisons, que ce soit visible ; si c'est un bâtiment, à la porte
        // d'entrée ») avant : sur le trottoir le plus proche du centre du bâtiment, parfois loin de l'entrée. Maintenant : devant SA porte
        // (une PorteMaison, ou un enfant nommé « Porte » / « Door » / « Entree ») la plus proche de la rue ; sans porte, contre la façade
        // côté rue (visée depuis le trottoir vers le bâtiment) ; sinon le trottoir.
        static Vector3 DevantLaPorte(Transform batiment, Vector3 trottoir)
        {
            Transform porte = null;
            float meilleure = float.MaxValue;
            foreach (var t in batiment.GetComponentsInChildren<Transform>())
            {
                string n = t.name.ToLowerInvariant();
                bool estPorte = t.GetComponent<PorteMaison>() || n == "porte" || n.StartsWith("porte_entree") || n.Contains("door") || n.Contains("entree");
                if (!estPorte || n.Contains("interieur")) continue;
                float d = Vector3.ProjectOnPlane(t.position - trottoir, Vector3.up).sqrMagnitude;
                if (d < meilleure) { meilleure = d; porte = t; }
            }
            if (porte)
            {
                Vector3 versRue = Vector3.ProjectOnPlane(trottoir - porte.position, Vector3.up);
                Vector3 p = porte.position + (versRue.sqrMagnitude > 0.01f ? versRue.normalized : Vector3.zero) * 1.2f;
                p.y = TerrainJeu.SolOuRoute(p, trottoir.y);
                return p;
            }
            // contre la façade : du trottoir vers le centre du bâtiment, à hauteur d'homme, le premier mur du bâtiment touché
            var boite = new Bounds(batiment.position, Vector3.zero);
            foreach (var r in batiment.GetComponentsInChildren<Renderer>()) boite.Encapsulate(r.bounds);
            Vector3 depart = trottoir + Vector3.up * 1.2f;
            Vector3 vers = Vector3.ProjectOnPlane(boite.center - trottoir, Vector3.up);
            if (vers.sqrMagnitude > 0.01f)
            {
                var touches = Physics.RaycastAll(depart, vers.normalized, vers.magnitude + 2f, ~0, QueryTriggerInteraction.Ignore);
                System.Array.Sort(touches, (a, b) => a.distance.CompareTo(b.distance));
                foreach (var touche in touches)
                {
                    if (!touche.transform.IsChildOf(batiment)) continue;
                    Vector3 normale = Vector3.ProjectOnPlane(touche.normal, Vector3.up);
                    if (normale.sqrMagnitude < 0.01f) normale = -vers;
                    Vector3 p = touche.point + normale.normalized * 1f;
                    p.y = TerrainJeu.SolOuRoute(p, trottoir.y);
                    return p;
                }
            }
            return trottoir;
        }

        // ───── LE LIEU D'UN CLIENT dans la carte : l'objet dont le nom contient ce lieu (le moins profond : le bâtiment, pas un de ses
        // morceaux). (2026-12-09, Benjamin : « ça bug encore trop à cause des messages ») La recherche parcourt TOUS les objets de la carte
        // (pics de 30 à 40 ms, Docs/Performances.md) et se faisait à chaque offre POUR CHAQUE CLIENT (Destinataires), toutes les 2 s au
        // bureau du comté, plusieurs fois par image dans [F8] : un lieu trouvé est retenu (tant que l'objet existe) ; un lieu introuvable
        // n'est recherché de nouveau qu'à une nouvelle scène ou au bout de `RechercheIntrouvable` s. ─────
        const float RechercheIntrouvable = 60f;
        static readonly Dictionary<string, Transform> lieux = new Dictionary<string, Transform>();
        static readonly Dictionary<string, float> lieuxIntrouvables = new Dictionary<string, float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void BrancherLieux()
        {
            OublierLieux();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= SceneChargee;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += SceneChargee;
        }

        static void SceneChargee(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode) => OublierLieux();

        static void OublierLieux()
        {
            lieux.Clear();
            lieuxIntrouvables.Clear();
        }

        public static Transform Lieu(string lieu)
        {
            if (string.IsNullOrEmpty(lieu)) return null;
            if (lieux.TryGetValue(lieu, out var connu) && connu) return connu;
            if (lieuxIntrouvables.TryGetValue(lieu, out float jusqua) && Time.unscaledTime < jusqua) return null;
            Transform trouve = null;
            int profondeur = int.MaxValue;
            string cherche = lieu.ToLowerInvariant();
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.name.IndexOf(cherche, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                int p = 0;
                for (var x = t.parent; x; x = x.parent) p++;
                if (p < profondeur) { profondeur = p; trouve = t; }
            }
            if (trouve) { lieux[lieu] = trouve; lieuxIntrouvables.Remove(lieu); }
            else { lieux.Remove(lieu); lieuxIntrouvables[lieu] = Time.unscaledTime + RechercheIntrouvable; }
            return trouve;
        }

        // ───── LES HABITANTS (2026-12-04) : un client « @quartier » = chaque maison du quartier résidentiel (sauf celle de la voisine), une
        // famille par maison (son nom : `Familles`, par le numéro de la maison) ─────
        static readonly string[] Familles =
        {
            "Famille Johnson", "Famille Walker", "Famille Bennett", "Famille Harper", "Famille Collins", "Famille Turner", "Famille Morgan",
            "Famille Hayes", "Famille Brooks", "Famille Foster", "Famille Graham", "Famille Palmer", "Famille Sullivan", "Famille Warren",
            "Famille Dawson", "Famille Fletcher", "Famille Russell", "Famille Lawson", "Famille Mitchell", "Famille Cooper",
        };

        public static string NomHabitant(int lot) => lot < Familles.Length ? Familles[lot] : $"{Familles[lot % Familles.Length]} ({lot / Familles.Length + 1})";

        // La maison de la voisine (« @voisine ») : la plus proche du ranch.
        static int LotDeLaVoisine()
        {
            var ranch = ZoneRanch.DuJoueur();
            Vector3 depuis = ranch ? ranch.transform.position : Vector3.zero;
            var lots = QuartierResidentiel.Lots();
            int proche = -1;
            for (int i = 0; i < lots.Count; i++)
                if (lots[i] && (proche < 0 || Vector3.Distance(lots[i].position, depuis) < Vector3.Distance(lots[proche].position, depuis))) proche = i;
            return proche;
        }

        // Où livrer CETTE commande (sa maison pour un habitant, sinon le lieu de son client) et le bâtiment ; faux : introuvable.
        static bool OuLivrer(Commande c, out Vector3 point, out Vector3 regard, out Transform batiment)
        {
            point = regard = Vector3.zero;
            batiment = null;
            if (c == null) return false;
            if (c.lot >= 0)
            {
                batiment = QuartierResidentiel.Lot(c.lot);
                if (!batiment) return false;
                point = QuartierResidentiel.DevantPorte(batiment);
                regard = batiment.position;
                return true;
            }
            var client = Client(c.Type);
            batiment = Batiment(client);
            return OuLivrer(client, out point, out regard);
        }

        // ───── L'ENTRÉE ARRIÈRE (2026-12-03) ─────
        // Un objet « Livraison arrière » à moins de 35 m du bâtiment (posé à la main), sinon trouvée toute seule : du côté opposé à la rue,
        // juste derrière le bâtiment (puis à 35° et 70° de part et d'autre), au sol, dehors (rien de solide à hauteur d'homme), à plus de
        // 8 m de l'entrée, et qu'on peut rejoindre à pied (Chemin.Trouver, moins de 160 m). Gardée en mémoire par client. Faux : aucune.
        static readonly Dictionary<string, Vector3?> arrieres = new Dictionary<string, Vector3?>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OublierArrieres() => arrieres.Clear();

        static Transform Batiment(ReglagesRanch.ClientOeufs c)
        {
            if (c == null || string.IsNullOrEmpty(c.lieu)) return null;
            if (c.lieu == "@voisine")
            {
                var ranch = ZoneRanch.DuJoueur();
                Vector3 depuis = ranch ? ranch.transform.position : Vector3.zero;
                Transform proche = null;
                foreach (var lot in QuartierResidentiel.Lots())
                    if (lot && (!proche || Vector3.Distance(lot.position, depuis) < Vector3.Distance(proche.position, depuis))) proche = lot;
                return proche;
            }
            return Lieu(c.lieu);
        }

        public static bool EntreeArriere(ReglagesRanch.ClientOeufs c, out Vector3 point, out string comment)
        {
            point = Vector3.zero;
            comment = "";
            if (c == null) return false;
            var b = Batiment(c);
            if (!b || !OuLivrer(c, out var entree, out _)) { comment = "lieu introuvable"; return false; }
            return EntreeArriere(c.nom, b, entree, out point, out comment);
        }

        // (même jour) celle d'une commande : le bâtiment de son client, ou la maison de l'habitant
        static bool EntreeArriere(Commande c, out Vector3 point, out string comment)
        {
            point = Vector3.zero;
            comment = "lieu introuvable";
            if (!OuLivrer(c, out var entree, out _, out var b) || !b) return false;
            return EntreeArriere(c.lot >= 0 ? $"@lot{c.lot}" : c.Type, b, entree, out point, out comment);
        }

        static bool EntreeArriere(string cle, Transform b, Vector3 entree, out Vector3 point, out string comment)
        {
            point = Vector3.zero;
            comment = "";
            if (arrieres.TryGetValue(cle, out var deja)) { comment = "(en mémoire)"; if (deja.HasValue) point = deja.Value; return deja.HasValue; }
            // posé à la main
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name == "Livraison arrière" && Vector3.Distance(t.position, b.position) < 35f)
                {
                    point = t.position; arrieres[cle] = point; comment = "repère posé à la main"; return true;
                }
            // trouvée toute seule
            var boite = new Bounds(b.position, Vector3.zero);
            foreach (var r in b.GetComponentsInChildren<Renderer>()) boite.Encapsulate(r.bounds);
            Vector3 centre = boite.center;
            Vector3 dos = Vector3.ProjectOnPlane(centre - entree, Vector3.up);
            if (dos.sqrMagnitude < 0.01f) dos = -b.forward;
            dos.Normalize();
            var reseau = ReseauRoutier.Charge;
            var chemin = new List<Vector3>();
            foreach (float angle in new[] { 0f, 35f, -35f, 70f, -70f })
            {
                Vector3 d = Quaternion.Euler(0f, angle, 0f) * dos;
                float tx = Mathf.Abs(d.x) > 1e-3f ? boite.extents.x / Mathf.Abs(d.x) : float.MaxValue;
                float tz = Mathf.Abs(d.z) > 1e-3f ? boite.extents.z / Mathf.Abs(d.z) : float.MaxValue;
                Vector3 p = centre + d * (Mathf.Min(tx, tz) + 2.5f);
                p.y = TerrainJeu.SolOuRoute(p, entree.y);
                if (Vector3.ProjectOnPlane(p - entree, Vector3.up).magnitude < 8f) continue;
                if (Physics.CheckCapsule(p + Vector3.up * 0.5f, p + Vector3.up * 1.6f, 0.4f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (!Chemin.Trouver(entree, p, 0.35f, null, chemin, reseau ? reseau.CoutPieton : null)) continue;
                float l = 0f;
                for (int i = 1; i < chemin.Count; i++) l += Vector3.Distance(chemin[i - 1], chemin[i]);
                if (l > 160f) continue;
                point = p;
                arrieres[cle] = point;
                comment = $"trouvée toute seule ({angle:0}° du dos, {l:0} m à pied depuis l'entrée)";
                return true;
            }
            arrieres[cle] = null;
            comment = "aucun arrière dehors et accessible";
            return false;
        }

        // Il commande déjà (une offre ou une commande en cours) ?
        bool Occupe(string client) => etat.commandes.Exists(c => c.client == client);

        // ───── Chaque seconde ─────

        void Update()
        {
            if (Time.time < prochain) return;
            prochain = Time.time + 1f;
            if (!temps) temps = FindAnyObjectByType<Temps>();
            if (!temps || !Reglages) return;
            float maintenant = Maintenant;

            // les offres qui s'en vont, les commandes dont l'heure est passée
            for (int i = etat.commandes.Count - 1; i >= 0; i--)
            {
                var c = etat.commandes[i];
                // (2026-12-10) une offre d'une partie d'avant l'heure fixe : son heure de livraison = l'heure de l'offre + son délai
                if (!c.acceptee && c.echeance <= 0f)
                {
                    float delai = c.delai > 0f ? c.delai : 8f;
                    c.echeance = c.offreJusqua - Reglages.heuresPourAccepter + delai;
                    c.offreJusqua = Mathf.Min(c.offreJusqua, c.echeance - HeuresTrajet(c.distance));
                }
                if (!c.acceptee && maintenant >= c.offreJusqua)
                {
                    Noter($"offre {c.Etoiles}★ de {c.client} ({c.quantite} œufs) pas acceptée à temps : elle s'en va");
                    etat.commandes.RemoveAt(i);
                    PlusDOffre(c.Etoiles, c.Palier);
                }
                else if (c.acceptee && maintenant >= c.echeance) Rater(c);
            }
            // la caisse de chaque commande acceptée (posée au chargement aussi)
            foreach (var c in etat.commandes) if (c.acceptee && !caisses.ContainsKey(c.id)) PoserCaisse(c);
            foreach (var c in etat.commandes) MettreAJourObjectif(c);
            VoirNouveauxClients();

            // une nouvelle offre ?
            var r = Reglages;
            if (temps.HeureFigee || temps.Heure < r.heuresCommandes.x || temps.Heure >= r.heuresCommandes.y) return;
            if (!distancesNotees) NoterDistances();
            // UNE OFFRE DE CHAQUE NIVEAU (2026-12-04), POUR CHAQUE PALIER ATTEINT ET COCHÉ (2026-12-08, PaliersMissions : « chaque palier a
            // ses propres missions, comme d'habitude 1★ 2★ 3★, pas mélangées ») : il en manque une et son heure est venue : elle arrive.
            // Les paliers à partir de Quelqu'un (`renommeeSans1Etoile`) n'ont pas de 1★ (PaliersMissions.Sans1Etoile).
            AssurerProchaines();
            for (int p = 0; p <= PaliersMissions.DuJoueur && p < PaliersMissions.Nombre; p++)
            {
                if (!PaliersMissions.Coche(p)) continue;
                for (int n = PaliersMissions.Sans1Etoile(p) ? 2 : 1; n <= 3; n++)
                {
                    int case_ = p * 3 + n - 1;
                    if (maintenant < etat.prochaineParPalier[case_]) continue;
                    int niveau = n, palier = p;
                    if (etat.commandes.Exists(x => !x.acceptee && x.Etoiles == niveau && x.Palier == palier)) continue;
                    // aucun client libre : il réessaie dans une demi-heure
                    if (Proposer(null, n, p) != null) etat.prochaineParPalier[case_] = maintenant + 0.5f;
                }
            }
        }

        void AssurerProchaines()
        {
            int cases = PaliersMissions.Nombre * 3;
            if (etat.prochaineParPalier == null || etat.prochaineParPalier.Length != cases) etat.prochaineParPalier = new float[cases];
        }

        // (PaliersMissions : un palier coupé) ses offres qui attendaient s'en vont ; ses commandes acceptées se livrent.
        public static void RetirerOffresDuPalier(int palier)
        {
            if (!instance) return;
            int n = instance.etat.commandes.RemoveAll(c => !c.acceptee && c.Palier == palier);
            if (n > 0) instance.Noter($"palier {Renommee.NomPalier(palier)} coupé : {n} offre(s) d'œufs s'en vont");
        }

        // ───── UN NOUVEAU CLIENT T'ÉCRIT (2026-12-07, Benjamin : « je ne vois aucune différence entre chaque rang de renommée » ; validé le
        // 2026-12-04 : « chaque passage de palier se remarque : le client qui écrit ») : un client qui s'ouvre (sa renommée atteinte, son
        // permis obtenu) écrit au téléphone, et sa première offre passe avant les autres. Ceux qui sont ouverts au début de la partie
        // (ou d'une partie d'avant) n'écrivent pas. Son lieu est cherché une seule fois (introuvable : il n'écrit pas). ─────
        void VoirNouveauxClients()
        {
            var r = Reglages;
            if (r.clientsOeufs == null) return;
            float renommee = Renommee.ValeurDe(null);
            foreach (var c in r.clientsOeufs)
            {
                if (c == null || etat.connus.Contains(c.nom)) continue;
                if (renommee < c.renommeeRequise || (!string.IsNullOrEmpty(c.permisRequis) && !BureauDuComte.A(c.permisRequis))) continue;
                etat.connus.Add(c.nom);
                if (!etat.connusFaits) continue;
                if (c.lieu != "@quartier" && !OuLivrer(c, out _, out _)) { Noter($"{c.nom} s'ouvre, mais son lieu « {c.lieu} » est introuvable : il n'écrit pas"); continue; }
                if (!etat.nouveaux.Contains(c.nom)) etat.nouveaux.Add(c.nom);
                TelephoneJoueur.Recevoir(PrefixeNouveau + c.nom);
                Noter($"NOUVEAU CLIENT : {c.nom} écrit (renommée {renommee:0}) ; sa première offre passe avant les autres");
            }
            etat.connusFaits = true;
        }

        // L'offre de ce niveau et de ce palier est partie (acceptée, refusée, pas acceptée à temps) : la suivante dans `heuresEntreCommandes`.
        void PlusDOffre(int etoiles, int palier)
        {
            AssurerProchaines();
            var r = Reglages;
            int case_ = Mathf.Clamp(palier, 0, PaliersMissions.Nombre - 1) * 3 + Mathf.Clamp(etoiles, 1, 3) - 1;
            etat.prochaineParPalier[case_] = Maintenant + (r ? r.heuresEntreCommandes : 1f);
        }

        // Une fois par partie, dans le journal : chaque client, sa distance et les étoiles de ses missions (pour régler les tranches).
        bool distancesNotees;
        void NoterDistances()
        {
            distancesNotees = true;
            var r = Reglages;
            float renommee = Renommee.ValeurDe(null);
            var lignes = new List<string>();
            foreach (var c in r.clientsOeufs)
            {
                if (c == null) continue;
                if (c.lieu == "@quartier") { lignes.Add($"{c.nom} : {Habitants()}"); continue; }
                float d = DistanceDuRanch(c);
                lignes.Add(d < 0f ? $"{c.nom} : LIEU INTROUVABLE" : $"{c.nom} : {d:0} m{(renommee < c.renommeeRequise ? $" (renommée {c.renommeeRequise:0} pas encore)" : "")}" +
                                                                   $"{(!string.IsNullOrEmpty(c.permisRequis) && !BureauDuComte.A(c.permisRequis) ? " (permis manquant)" : "")}");
            }
            Noter($"CLIENTS (renommée {renommee:0}) : {string.Join(" ; ", lignes)}");
        }

        // Les maisons des habitants : combien, et combien dans chaque tranche (journal, [F8]).
        static string Habitants()
        {
            var lots = QuartierResidentiel.Lots();
            if (lots.Count == 0) return "AUCUNE MAISON (pas de quartier résidentiel)";
            var ranch = ZoneRanch.DuJoueur();
            Vector3 depuis = ranch ? ranch.transform.position : Vector3.zero;
            int voisine = LotDeLaVoisine();
            float min = float.MaxValue, max = 0f;
            for (int i = 0; i < lots.Count; i++)
            {
                if (!lots[i] || i == voisine) continue;
                float d = DistanceSimulee.De(lots[i], out float simulee) ? simulee : APlat(depuis, QuartierResidentiel.DevantPorte(lots[i]));
                min = Mathf.Min(min, d);
                max = Mathf.Max(max, d);
            }
            return $"{lots.Count - 1} maisons de {min:0} à {max:0} m";
        }

        // ───── LA DISTANCE ET LE TRAJET (2026-12-04) ─────
        // Du ranch du joueur (le centre de sa zone ; sinon le joueur) au point de livraison du client, à vol d'oiseau (m).
        public static float DistanceDuRanch(ReglagesRanch.ClientOeufs c)
        {
            if (!OuLivrer(c, out var point, out _)) return -1f;
            // (2026-12-07) une scène d'essai : la distance que ce lieu compte (DistanceSimulee)
            if (DistanceSimulee.Actives && DistanceSimulee.De(Batiment(c), out float simulee)) return simulee;
            var ranch = ZoneRanch.DuJoueur();
            Vector3 depuis = ranch ? ranch.transform.position : Joueur.Actuel ? Joueur.Actuel.transform.position : Vector3.zero;
            return Vector3.Distance(new Vector3(depuis.x, 0f, depuis.z), new Vector3(point.x, 0f, point.z));
        }

        // Le temps d'un aller en véhicule (heures du jeu) : la distance × `detourRoute`, à `vitesseTrajetKmh` de moyenne.
        public static float HeuresTrajet(float distance)
        {
            var r = Reglages;
            if (!r || distance <= 0f) return 0f;
            float secondes = distance * r.detourRoute / Mathf.Max(1f, r.vitesseTrajetKmh / 3.6f);
            float secondesParHeure = r.minutesParJour * 60f / 24f;
            return secondes / Mathf.Max(1f, secondesParHeure);
        }

        static float Par(float[] valeurs, int etoiles, float sinon) =>
            valeurs != null && valeurs.Length >= etoiles && etoiles >= 1 ? valeurs[etoiles - 1] : sinon;

        // Qui peut commander : un client, et pour les habitants leur maison (son nom, sa distance au ranch).
        class Destinataire
        {
            public ReglagesRanch.ClientOeufs client;
            public int lot = -1;
            public string nom;
            public float distance;
        }

        // Ceux qui peuvent faire une offre maintenant (null : tous ; sinon ce client seulement, sans renommée ni permis : debug) ; un
        // client « @quartier » : chaque maison libre du quartier (sauf la voisine).
        List<Destinataire> Destinataires(string quiForce)
        {
            var r = Reglages;
            float renommee = Renommee.ValeurDe(null);
            var possibles = new List<Destinataire>();
            var ranch = ZoneRanch.DuJoueur();
            Vector3 depuis = ranch ? ranch.transform.position : Joueur.Actuel ? Joueur.Actuel.transform.position : Vector3.zero;
            foreach (var c in r.clientsOeufs)
            {
                if (c == null) continue;
                if (quiForce != null && c.nom != quiForce) continue;
                if (quiForce == null && renommee < c.renommeeRequise) continue;
                // (2026-12-04) le PERMIS en plus de la renommée (BureauDuComte)
                if (quiForce == null && !string.IsNullOrEmpty(c.permisRequis) && !BureauDuComte.A(c.permisRequis)) continue;
                if (c.lieu == "@quartier")
                {
                    var lots = QuartierResidentiel.Lots();
                    int voisine = LotDeLaVoisine();
                    for (int i = 0; i < lots.Count; i++)
                    {
                        int n = i;
                        if (!lots[i] || i == voisine || etat.commandes.Exists(x => x.lot == n)) continue;
                        Vector3 p = QuartierResidentiel.DevantPorte(lots[i]);
                        possibles.Add(new Destinataire { client = c, lot = i, nom = NomHabitant(i),
                                                         distance = DistanceSimulee.De(lots[i], out float simulee) ? simulee : APlat(depuis, p) });
                    }
                    continue;
                }
                if (Occupe(c.nom) || !OuLivrer(c, out var point, out _)) continue;
                float distance = DistanceSimulee.Actives && DistanceSimulee.De(Batiment(c), out float simulee2) ? simulee2 : APlat(depuis, point);
                possibles.Add(new Destinataire { client = c, nom = c.nom, distance = distance });
            }
            return possibles;
        }

        static float APlat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        // Une offre (quiForce : ce client ; etoilesForcees : ce niveau, 0 : au hasard ; palier : celui de la mission, -1 : celui du joueur).
        // Null : elle est faite ; sinon pourquoi non.
        string Proposer(string quiForce, int etoilesForcees = 0, int palier = -1)
        {
            var r = Reglages;
            if (palier < 0) palier = PaliersMissions.DuJoueur;
            var libres = Destinataires(quiForce);
            if (libres.Count == 0)
            {
                return "aucun client libre (renommée, permis, lieu introuvable, ou commande déjà en cours)";
            }
            // LE NIVEAU : celui demandé (Update : chaque niveau à son tour), sinon au hasard ([F8]) ; un palier à partir de Quelqu'un : plus
            // de 1★ (sauf le bouton [F8] « Offre 1★ »)
            bool sans1Etoile = PaliersMissions.Sans1Etoile(palier);
            int voulu = etoilesForcees > 0 ? etoilesForcees : Random.Range(sans1Etoile ? 2 : 1, 4);
            if (voulu == 1 && etoilesForcees != 1 && sans1Etoile) return "plus de 1★ à ce palier";
            int etoiles = voulu;
            // LE CLIENT : N'IMPORTE LEQUEL (2026-12-07, Benjamin : « les étoiles disent simplement la difficulté et la récompense de la
            // mission : une étoile, c'est faisable, peu de ressources, dans un temps imparti ; plus on monte, plus il faut de ressources dans
            // un temps un peu plus serré ») : les étoiles ne viennent plus de la distance (avant : un proche ne donnait que des 1★, un loin
            // que des 3★ ; la boulangerie n'avait jamais de 2★). Le niveau fait la quantité, le délai et le prix ; la distance ajoute le
            // trajet au délai et son bonus au prix.
            // (2026-12-07) un NOUVEAU client d'abord ; sinon un client au hasard, CHACUN LA MÊME CHANCE (avant : chaque maison des habitants
            // comptait comme un client, et les habitants prenaient presque toutes les offres : les nouveaux clients ne se voyaient pas)
            Destinataire qui;
            var nouveaux = quiForce == null ? libres.FindAll(x => x.lot < 0 && etat.nouveaux.Contains(x.client.nom)) : new List<Destinataire>();
            if (nouveaux.Count > 0) qui = nouveaux[Random.Range(0, nouveaux.Count)];
            else
            {
                var noms = new List<string>();
                foreach (var x in libres) if (!noms.Contains(x.client.nom)) noms.Add(x.client.nom);
                string nom = noms[Random.Range(0, noms.Count)];
                var siens = libres.FindAll(x => x.client.nom == nom);
                qui = siens[Random.Range(0, siens.Count)];
            }
            etat.nouveaux.Remove(qui.client.nom);
            var client = qui.client;
            float distance = qui.distance;
            float trajet = HeuresTrajet(distance);
            // (2026-12-08, Benjamin : « une bonne progression pour chaque palier ; tu es passé de 18 œufs à 42, c'est énorme ») : la quantité
            // vient du PALIER (ReglagesRanch.paliersDeVente), plus du client ; le prix est × le palier (plus bas). (2026-12-08,
            // PaliersMissions) le palier de la MISSION : chaque palier atteint et coché donne les siennes.
            int quantite = r.OeufsDeMission(etoiles, palier);
            float delai = Par(r.heuresPreparationParEtoiles, etoiles, 1f) + trajet * Par(r.margeTrajetParEtoiles, etoiles, 2f);
            delai = Mathf.Max(1f, Mathf.Round(delai * 4f) / 4f);
            // (2026-12-10) plus de commandes gardées par les Hill : « on va retravailler les Hill qui nous barrent la route »
            bool gardee = false;
            float prix = r.PrixAuPalier(client.prixOeufTroisEtoiles, palier) * Par(r.prixParEtoiles, etoiles, 1f) * (1f + r.bonusPrixParKm * distance / 1000f) * (gardee ? 1f + r.bonusPrixGardee : 1f);
            var commande = new Commande
            {
                id = etat.prochainId++,
                client = qui.nom,
                type = client.nom,
                lot = qui.lot,
                quantite = quantite,
                prixOeuf = Mathf.Round(prix * 10f) / 10f,
                // (2026-12-10, Benjamin : « il faut une heure fixe ») l'heure de livraison est FIXÉE dès l'offre (maintenant + le délai) :
                // accepter tard laisse moins de temps ; l'offre s'en va quand il ne reste plus le temps du trajet
                echeance = Maintenant + delai,
                offreJusqua = Mathf.Max(Maintenant + 0.25f, Mathf.Min(Maintenant + r.heuresPourAccepter, Maintenant + delai - trajet)),
                etoiles = etoiles,
                distance = distance,
                delai = delai,
                gardee = gardee,
                palier = palier,
            };
            etat.commandes.Add(commande);
            NouvelleOffre = true;
            TelephoneJoueur.Sonner();
            Noter($"OFFRE {Renommee.NomPalier(palier)} {etoiles}★ de {qui.nom}{(qui.lot >= 0 ? $" (maison {qui.lot})" : "")}{(gardee ? " GARDÉE PAR LES HILL" : "")} : " +
                  $"{quantite} œufs en {delai:0.##} h (trajet {trajet:0.##} h, {distance:0} m), à {commande.prixOeuf:0.0} $ (total {commande.Total} $), " +
                  $"à livrer avant {Temps.FormatHeure(commande.echeance % 24f)}, à accepter avant {Temps.FormatHeure(commande.offreJusqua % 24f)}");
            return null;
        }

        // ───── Ce que le téléphone fait ─────

        public static void Accepter(int id)
        {
            if (!instance) return;
            var c = instance.etat.commandes.Find(x => x.id == id);
            if (c == null || c.acceptee) return;
            c.acceptee = true;
            instance.PlusDOffre(c.Etoiles, c.Palier);
            if (c.echeance <= 0f) c.echeance = instance.Maintenant + (c.delai > 0f ? c.delai : 8f);   // (offre d'une ancienne partie : pas encore d'heure fixée)
            instance.PoserCaisse(c);
            instance.Noter($"ACCEPTÉE : {c.client}, {c.quantite} œufs avant {Temps.FormatHeure(c.echeance % 24f)} (jour {Mathf.FloorToInt(c.echeance / 24f)})");
        }

        public static void Refuser(int id)
        {
            if (!instance) return;
            var c = instance.etat.commandes.Find(x => x.id == id);
            if (c == null || c.acceptee) return;
            instance.etat.commandes.Remove(c);
            instance.PlusDOffre(c.Etoiles, c.Palier);
            instance.Noter($"refusée : {Renommee.NomPalier(c.Palier)} {c.Etoiles}★ {c.client} ({c.quantite} œufs)");
        }

        // ───── La livraison (PointLivraison) ─────

        static string CleObjectif(Commande c) => $"commande_oeufs_{c.id}";

        // (2026-12-10, Benjamin : « combien le joueur a d'œufs sur lui / combien il faut », dans l'objectif à l'écran)
        string TexteObjectif(Commande c) =>
            string.Format(Langue.T("Livrer {3}/{0} œufs : {1}"), c.Reste, Langue.T(c.client), Temps.FormatHeure(c.echeance % 24f), OeufsSurLui());

        Mains mainsJoueur;
        int OeufsSurLui()
        {
            if (!mainsJoueur) mainsJoueur = FindAnyObjectByType<Mains>();
            return ContratFox.OeufsDuJoueur(mainsJoueur);
        }

        // L'objectif suit les œufs des paniers (chaque seconde) : refait seulement quand son texte change.
        readonly Dictionary<int, string> textesObjectifs = new Dictionary<int, string>();
        void MettreAJourObjectif(Commande c)
        {
            if (!c.acceptee || c.Reste <= 0 || !caisses.ContainsKey(c.id)) return;
            string texte = TexteObjectif(c);
            if (textesObjectifs.TryGetValue(c.id, out var avant) && avant == texte) return;
            textesObjectifs[c.id] = texte;
            Objectifs.Ajouter(CleObjectif(c), texte, "", c.echeance);
        }

        void PoserCaisse(Commande c)
        {
            if (!OuLivrer(c, out var point, out var regard, out _)) { Noter($"{c.client} : lieu introuvable, pas de caisse"); return; }
            var caisse = PointLivraison.Creer(point, regard, c.id);
            caisses[c.id] = caisse;
            Objectifs.Ajouter(CleObjectif(c), TexteObjectif(c), "", c.echeance);
            Objectifs.Placer(CleObjectif(c), caisse.transform);
            Noter($"{c.client} : caisse devant l'entrée en ({point.x:0},{point.z:0})");
            // (2026-12-10, Benjamin : « tu peux annuler la règle d'un colis derrière un bâtiment et devant ; on va retravailler les Hill qui
            // nous barrent la route ») plus de caisse à l'entrée arrière ni d'hommes de garde : une seule caisse, devant l'entrée. Une
            // commande « gardée » d'une ancienne partie se livre comme les autres.
        }

        void PoserGardes(Commande c, Vector3 caisse, Vector3 batiment)
        {
            var r = Reglages;
            var tous = System.Array.FindAll(r.hommesGardes, h => h);
            // des hommes pas déjà de garde ailleurs
            var pris = new HashSet<GameObject>();
            foreach (var kv in gardes) if (kv.Value) foreach (var h in kv.Value.Hommes) if (h) pris.Add(PrefabDe(h));
            var equipe = new List<GameObject>();
            foreach (var h in tous) if (!pris.Contains(h) && equipe.Count < r.gardesParCommande) equipe.Add(h);
            if (equipe.Count == 0) { Noter($"{c.client} : plus de Hill libres pour la garder"); return; }
            // ils se postent entre la caisse et la rue ; ils apparaissent là si le joueur ne regarde pas, sinon plus loin et y marchent
            Vector3 rue = caisse + Vector3.ProjectOnPlane(caisse - batiment, Vector3.up).normalized * 2.5f;
            Vector3 depart = rue;
            if (HommeDeMain.Vu(rue, 120f)) depart = PatrouilleClan.Trottoir(rue + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * 35f);
            var garde = new GameObject($"Garde des Hill (commande {c.id})").AddComponent<PatrouilleClan>();
            int id = c.id;
            garde.Evenement += quoi => Noter($"garde de la commande {id} : {quoi}");
            garde.LancerGarde(equipe.ToArray(), depart, rue, rue + Vector3.ProjectOnPlane(rue - batiment, Vector3.up).normalized * 6f,
                () => !etat.commandes.Exists(x => x.id == id && x.acceptee), Clan.Hill);
            gardes[c.id] = garde;
            Noter($"{c.client} : {equipe.Count} Hill la gardent (en ({rue.x:0},{rue.z:0}))");
        }

        static GameObject PrefabDe(HommeDeMain h)
        {
            // (le nom de l'instance : « PnjEssai_X (patrouille) »)
            var r = Reglages;
            if (!r || r.hommesGardes == null) return null;
            foreach (var p in r.hommesGardes) if (p && h.name.StartsWith(p.name)) return p;
            return null;
        }

        public static Commande DeLaCaisse(int id) => instance ? instance.etat.commandes.Find(x => x.id == id && x.acceptee) : null;

        // Les œufs des paniers du joueur vont dans la caisse (au plus ce qui reste à livrer). Rend combien.
        public static int Livrer(int id, Mains mains)
        {
            var c = DeLaCaisse(id);
            if (c == null || !mains || !mains.Inventaire) return 0;
            int n = 0;
            if (mains.Inventaire.EnMain is Panier enMain) while (n < c.Reste && enMain.RetirerOeuf()) n++;
            foreach (var objet in mains.Inventaire.Cases)
                if (objet is Panier p) while (c.Reste - n > 0 && p.RetirerOeuf()) n++;
            if (n == 0) return 0;
            c.livres += n;
            instance.Noter($"livré {n} œufs à {c.client} ({c.livres}/{c.quantite})");
            if (c.Reste <= 0) instance.Reussir(c, mains);
            else Objectifs.Ajouter(CleObjectif(c), instance.TexteObjectif(c), "", c.echeance);
            return n;
        }

        void Reussir(Commande c, Mains mains)
        {
            Argent.Ajouter(c.Total);
            MenuBoucher.JouerSonVente();
            if (mains && mains.Inventaire) mains.Inventaire.Annoncer(string.Format(Langue.T("+ {0} $ : commande livrée ({1})"), c.Total, Langue.T(c.client)));
            // (2026-12-10) plus de renommée à chaque mission : elle compte dans le paquet (Renommee.MissionReussie)
            float gain = Renommee.MissionReussie(null);
            etat.reussies++;
            Objectifs.Cocher(CleObjectif(c));
            Finir(c);
            Noter($"RÉUSSIE : {c.client}, {c.Total} $, {(gain > 0f ? $"paquet rempli : renommée +{gain:0.#}" : $"paquet {Renommee.Paquet(null)}")}, mission {c.Etoiles}★");
        }

        void Rater(Commande c)
        {
            var r = Reglages;
            int paye = Mathf.RoundToInt(c.livres * c.prixOeuf);
            if (paye > 0) Argent.Ajouter(paye);
            Renommee.Changer(null, -(r ? r.renommeeCommandeRatee : 3f));
            etat.ratees++;
            Objectifs.Echouer(CleObjectif(c), string.Format(Langue.T("Commande ratée : {0}"), Langue.T(c.client)));
            Finir(c);
            Noter($"RATÉE : {c.client}, {c.livres}/{c.quantite} livrés ({paye} $ payés), renommée −{(r ? r.renommeeCommandeRatee : 3f):0.#}, mission {c.Etoiles}★");
        }

        void Finir(Commande c)
        {
            etat.commandes.Remove(c);
            if (caisses.TryGetValue(c.id, out var caisse) && caisse) Destroy(caisse.gameObject);
            caisses.Remove(c.id);
            if (caissesArriere.TryGetValue(c.id, out var derriere) && derriere) Destroy(derriere.gameObject);
            caissesArriere.Remove(c.id);
            gardes.Remove(c.id);   // (ils voient la commande finie et s'en vont d'eux-mêmes : PatrouilleClan.DeroulerGarde)
        }

        // ───── La sauvegarde ─────

        // (2026-12-07, l'essai de la progression : EssaiProgression) les offres pas encore acceptées partent, et une de chaque niveau revient
        // tout de suite (à la seconde suivante, entre les heures des commandes) : celles de la renommée du moment.
        public static void RefaireLesOffres()
        {
            if (!instance) return;
            instance.etat.commandes.RemoveAll(c => !c.acceptee);
            instance.etat.prochaineParPalier = new float[0];
            instance.Noter("offres refaites (essai de la progression)");
        }

        public static string Sauver() => instance ? JsonUtility.ToJson(instance.etat) : null;

        public static void Restaurer(string json)
        {
            if (!instance || string.IsNullOrEmpty(json)) return;
            foreach (var kv in instance.caisses) if (kv.Value) Destroy(kv.Value.gameObject);
            instance.caisses.Clear();
            foreach (var kv in instance.caissesArriere) if (kv.Value) Destroy(kv.Value.gameObject);
            instance.caissesArriere.Clear();
            foreach (var kv in instance.gardes) if (kv.Value) kv.Value.Retirer();
            instance.gardes.Clear();
            instance.etat = JsonUtility.FromJson<Etat>(json) ?? new Etat();
            // (les caisses et les objectifs reviennent à la prochaine seconde : Update)
        }

        // ───── [F8] > Commandes ─────

        // Les lignes des clients, calculées UNE fois (à la première ouverture de l'onglet, puis sur « Recalculer les clients ») : chaque ligne
        // parcourt toute la carte pour trouver le lieu et l'entrée arrière ; mesuré le 2026-12-07 : 1,5 à 2 s pour toutes, le jeu gelait.
        static readonly List<(ReglagesRanch.ClientOeufs c, string texte, bool bouton)> lignesClients = new List<(ReglagesRanch.ClientOeufs, string, bool)>();
        static bool lignesCalculees, recalculerLignes;

        static void CalculerLignesClients(ReglagesRanch r, float renommee)
        {
            lignesClients.Clear();
            if (!r || r.clientsOeufs == null) return;
            foreach (var c in r.clientsOeufs)
            {
                if (c == null) continue;
                if (c.lieu == "@quartier")
                {
                    lignesClients.Add((c, $"   {c.nom} : {Habitants()}, renommée {c.renommeeRequise:0} {(renommee >= c.renommeeRequise ? "(ok)" : "(pas encore)")}", true));
                    continue;
                }
                bool lieu = OuLivrer(c, out var p, out _);
                string arriere = lieu ? (EntreeArriere(c, out var pa, out string comment) ? $", arrière ({pa.x:0},{pa.z:0}) {comment}" : $", PAS D'ARRIÈRE ({comment})") : "";
                string permis = string.IsNullOrEmpty(c.permisRequis) ? "" : $"{c.permisRequis} {(BureauDuComte.A(c.permisRequis) ? "(ok)" : "(MANQUE)")}, ";
                float d = lieu ? DistanceDuRanch(c) : -1f;
                string loin = lieu ? $"{d:0} m du ranch (trajet {HeuresTrajet(d):0.##} h), " : "";
                lignesClients.Add((c, $"   {c.nom} : {loin}renommée {c.renommeeRequise:0} {(renommee >= c.renommeeRequise ? "(ok)" : "(pas encore)")}, {permis}" +
                                      $"{(lieu ? $"livré en ({p.x:0},{p.z:0})" : $"LIEU « {c.lieu} » INTROUVABLE")}{arriere}", lieu));
            }
        }

        // ───── [F8] > Vendre (réorganisé le 2026-12-08, Benjamin : « beaucoup trop de boutons, pas lisible ») ─────

        // Les missions d'œufs : faire venir une offre (1★, 2★, 3★, au hasard, gardée par les Hill), celles en cours (accepter, heure passée).
        public static void DessinerMissions()
        {
            if (!instance) { GUILayout.Label("Pas de commandes d'œufs dans cette scène (la carte principale seulement)."); return; }
            // (2026-12-08) les prochaines offres du palier du joueur (les autres paliers : dans le journal)
            instance.AssurerProchaines();
            var pro = instance.etat.prochaineParPalier;
            int pj = PaliersMissions.DuJoueur;
            DebugJeu.SousTitre($"ŒUFS   ·   réussies {instance.etat.reussies}, ratées {instance.etat.ratees}   ·   palier {Renommee.NomPalier(pj)} : prochaines 1★/2★/3★ vers " +
                            $"{(PaliersMissions.Sans1Etoile(pj) ? "pas de 1★" : Temps.FormatHeure(pro[pj * 3] % 24f))} / {Temps.FormatHeure(pro[pj * 3 + 1] % 24f)} / {Temps.FormatHeure(pro[pj * 3 + 2] % 24f)}");
            GUILayout.BeginHorizontal();
            GUILayout.Label("   Faire venir une offre :", GUILayout.Width(170f));
            for (int n = 1; n <= 3; n++)
                if (GUILayout.Button($"{n}★", GUILayout.Width(50f))) ProposerDebug(null, n);
            if (GUILayout.Button("Au hasard", GUILayout.Width(90f))) ProposerDebug(null, 0);
            if (GUILayout.Button("Gardée par les Hill", GUILayout.Width(150f)))
            {
                if (ProposerDebug(null, 0) && instance.etat.commandes.Count > 0) instance.etat.commandes[instance.etat.commandes.Count - 1].gardee = true;
            }
            GUILayout.EndHorizontal();
            if (instance.etat.commandes.Count == 0) DebugJeu.Note("   aucune offre ni commande");
            foreach (var c in new List<Commande>(instance.etat.commandes))
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"   {Renommee.NomPalier(c.Palier)} {c.Etoiles}★ {c.client}{(c.gardee ? " [GARDÉE]" : "")} : {c.livres}/{c.quantite} œufs, {Mathf.RoundToInt(c.quantite * c.prixOeuf)} $ — " +
                                (c.acceptee ? $"à livrer avant {Temps.FormatHeure(c.echeance % 24f)}" : $"offre jusqu'à {Temps.FormatHeure(c.offreJusqua % 24f)}"));
                if (!c.acceptee && GUILayout.Button("Accepter", GUILayout.Width(100f))) Accepter(c.id);
                if (c.acceptee && GUILayout.Button("Heure passée", GUILayout.Width(100f))) instance.Rater(c);
                GUILayout.EndHorizontal();
            }
        }

        // Une offre d'un client (null : au hasard) ; vrai si elle est venue (sinon : pourquoi dans la console).
        public static bool ProposerDebug(string client, int etoiles)
        {
            if (!instance) return false;
            string refus = instance.Proposer(client, etoiles);
            if (refus != null) Debug.Log($"Ranch : commandes d'œufs : pas d'offre : {refus}");
            return refus == null;
        }

        // Le détail technique de chaque client (distance, lieu de livraison, entrée arrière) et une offre de lui.
        public static void DessinerClients()
        {
            if (!instance) return;
            var r = Reglages;
            float renommee = Renommee.ValeurDe(null);
            DebugJeu.SousTitre("ŒUFS : chaque client (où il est livré)");
            // calculées seulement au Layout (le Repaint qui suit doit voir les mêmes lignes)
            if (Event.current.type == EventType.Layout && (!lignesCalculees || recalculerLignes))
            {
                lignesCalculees = true;
                recalculerLignes = false;
                CalculerLignesClients(r, renommee);
            }
            if (GUILayout.Button("Recalculer les clients (gèle le jeu une seconde)", GUILayout.Width(330f))) recalculerLignes = true;
            foreach (var (c, texte, bouton) in lignesClients)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(texte);
                if (bouton && GUILayout.Button("Offre de lui", GUILayout.Width(100f))) ProposerDebug(c.nom, 0);
                GUILayout.EndHorizontal();
            }
        }

        // ───── Le journal (éditeur) : Logs/Tests/commandes_oeufs.txt ─────

#if UNITY_EDITOR
        const string Journal = "Logs/Tests/commandes_oeufs.txt";
        bool journalOuvert;
#endif

        // (2026-12-04) pour le bureau du comté : le même journal
        public static void NoterJournal(string quoi)
        {
            if (instance) instance.Noter(quoi);
            else Debug.Log("Ranch : commandes d'œufs : " + quoi);
        }

        void Noter(string quoi)
        {
            string ligne = $"[{Time.timeSinceLevelLoad:0.0} s, {(temps ? temps.HeureAffichee : "?")}] {quoi}";
            Debug.Log("Ranch : commandes d'œufs : " + ligne, this);
#if UNITY_EDITOR
            try
            {
                if (!journalOuvert)
                {
                    journalOuvert = true;
                    Directory.CreateDirectory(Path.GetDirectoryName(Journal));
                    File.WriteAllText(Journal, $"Commandes d'œufs — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");
                }
                File.AppendAllText(Journal, ligne + "\n");
            }
            catch (System.Exception) { }
#endif
        }
    }
}
