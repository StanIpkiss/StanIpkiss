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
    //    à N étoiles : la quantité N du client (`quantiteParEtoiles`), un client dans la TRANCHE de distance N (à partir de
    //    `distanceMinParEtoiles`[N], jusqu'à celle de N+1 : un client proche ne donne que des 1★, un client loin que des 3★ ; même jour,
    //    Benjamin : « pourquoi une mission 1★ est à plus de 400 m ? »), un délai tiré du VRAI trajet (`heuresPreparationParEtoiles`[N] + trajet ×
    //    `margeTrajetParEtoiles`[N] : serré à 3★), le prix × `prixParEtoiles`[N] × (1 + `bonusPrixParKm` × km), et la chance d'être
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
        static void Brancher() => PoseAutomatique.Abonner<CommandesOeufs>("Commandes d'œufs", scene =>
        {
            var r = ReglagesRanch.Charges;
            return r && r.scenesAvecDette != null && System.Array.IndexOf(r.scenesAvecDette, scene.name) >= 0;
        });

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
            // (2026-12-04) l'heure absolue à partir de laquelle une offre 1★, 2★, 3★ peut revenir (vide : ancienne partie, tout de suite)
            public float[] prochaineParEtoiles = new float[3];
            public int prochainId = 1;
            public int reussies, ratees;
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

        void OnDestroy() { if (instance == this) instance = null; }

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
            // un objet de la carte dont le nom contient le lieu (le moins profond : le bâtiment, pas un de ses morceaux)
            Transform trouve = null;
            int profondeur = int.MaxValue;
            string cherche = c.lieu.ToLowerInvariant();
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.ToLowerInvariant().Contains(cherche)) continue;
                int p = 0;
                for (var x = t.parent; x; x = x.parent) p++;
                if (p < profondeur) { profondeur = p; trouve = t; }
            }
            if (!trouve) return false;
            point = PatrouilleClan.Trottoir(trouve.position);
            regard = trouve.position;
            return true;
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
            Transform trouve = null;
            int profondeur = int.MaxValue;
            string cherche = c.lieu.ToLowerInvariant();
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.ToLowerInvariant().Contains(cherche)) continue;
                int p = 0;
                for (var x = t.parent; x; x = x.parent) p++;
                if (p < profondeur) { profondeur = p; trouve = t; }
            }
            return trouve;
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
                if (!c.acceptee && maintenant >= c.offreJusqua)
                {
                    Noter($"offre {c.Etoiles}★ de {c.client} ({c.quantite} œufs) pas acceptée à temps : elle s'en va");
                    etat.commandes.RemoveAt(i);
                    PlusDOffre(c.Etoiles);
                }
                else if (c.acceptee && maintenant >= c.echeance) Rater(c);
            }
            // la caisse de chaque commande acceptée (posée au chargement aussi)
            foreach (var c in etat.commandes) if (c.acceptee && !caisses.ContainsKey(c.id)) PoserCaisse(c);

            // une nouvelle offre ?
            var r = Reglages;
            if (temps.HeureFigee || temps.Heure < r.heuresCommandes.x || temps.Heure >= r.heuresCommandes.y) return;
            if (!distancesNotees) NoterDistances();
            // UNE OFFRE DE CHAQUE NIVEAU (2026-12-04) : il en manque une et son heure est venue : elle arrive
            if (etat.prochaineParEtoiles == null || etat.prochaineParEtoiles.Length != 3) etat.prochaineParEtoiles = new float[3];
            // ASSEZ CONNU, PLUS DE 1★ (`renommeeSans1Etoile`) : l'offre 1★ qui attendait s'en va (une 1★ acceptée se livre)
            bool sans1Etoile = Sans1Etoile;
            if (sans1Etoile)
                for (int i = etat.commandes.Count - 1; i >= 0; i--)
                {
                    var c = etat.commandes[i];
                    if (c.acceptee || c.Etoiles != 1) continue;
                    Noter($"renommée {Renommee.ValeurDe(null):0} ≥ {r.renommeeSans1Etoile:0} : plus de 1★, l'offre de {c.client} s'en va");
                    etat.commandes.RemoveAt(i);
                }
            for (int n = sans1Etoile ? 2 : 1; n <= 3; n++)
            {
                if (maintenant < etat.prochaineParEtoiles[n - 1]) continue;
                int niveau = n;
                if (etat.commandes.Exists(x => !x.acceptee && x.Etoiles == niveau)) continue;
                // aucun client libre dans sa tranche : il réessaie dans une demi-heure
                if (Proposer(null, n, seulementCeNiveau: true) != null) etat.prochaineParEtoiles[n - 1] = maintenant + 0.5f;
            }
        }

        // Le joueur est assez connu pour ne plus avoir de missions 1★ (`renommeeSans1Etoile`).
        static bool Sans1Etoile => Reglages && Renommee.ValeurDe(null) >= Reglages.renommeeSans1Etoile;

        // L'offre de ce niveau est partie (acceptée, refusée, pas acceptée à temps) : la suivante dans `heuresEntreCommandes`.
        void PlusDOffre(int etoiles)
        {
            if (etat.prochaineParEtoiles == null || etat.prochaineParEtoiles.Length != 3) etat.prochaineParEtoiles = new float[3];
            var r = Reglages;
            etat.prochaineParEtoiles[Mathf.Clamp(etoiles, 1, 3) - 1] = Maintenant + (r ? r.heuresEntreCommandes : 1f);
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
                lignes.Add(d < 0f ? $"{c.nom} : LIEU INTROUVABLE" : $"{c.nom} : {d:0} m → {EtoilesDe(d)}★{(renommee < c.renommeeRequise ? $" (renommée {c.renommeeRequise:0} pas encore)" : "")}" +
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
            var parEtoiles = new int[3];
            float min = float.MaxValue, max = 0f;
            for (int i = 0; i < lots.Count; i++)
            {
                if (!lots[i] || i == voisine) continue;
                float d = APlat(depuis, QuartierResidentiel.DevantPorte(lots[i]));
                parEtoiles[EtoilesDe(d) - 1]++;
                min = Mathf.Min(min, d);
                max = Mathf.Max(max, d);
            }
            return $"{lots.Count - 1} maisons de {min:0} à {max:0} m (1★ {parEtoiles[0]}, 2★ {parEtoiles[1]}, 3★ {parEtoiles[2]})";
        }

        // ───── LA DISTANCE ET LE TRAJET (2026-12-04) ─────
        // Du ranch du joueur (le centre de sa zone ; sinon le joueur) au point de livraison du client, à vol d'oiseau (m).
        public static float DistanceDuRanch(ReglagesRanch.ClientOeufs c)
        {
            if (!OuLivrer(c, out var point, out _)) return -1f;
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

        // Les étoiles des missions de ce client : sa TRANCHE de distance (2026-12-04 : proche 1★, moyen 2★, loin 3★ ; avant, un client
        // loin pouvait aussi donner une 1★ : « pourquoi une mission 1★ est à plus de 400 m ? »).
        public static int EtoilesDe(float distance)
        {
            var r = Reglages;
            if (!r || r.distanceMinParEtoiles == null || distance < 0f) return 1;
            int max = 1;
            for (int n = 2; n <= 3 && n - 1 < r.distanceMinParEtoiles.Length; n++)
                if (distance >= r.distanceMinParEtoiles[n - 1]) max = n;
            return max;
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
                        possibles.Add(new Destinataire { client = c, lot = i, nom = NomHabitant(i), distance = APlat(depuis, p) });
                    }
                    continue;
                }
                if (Occupe(c.nom) || !OuLivrer(c, out var point, out _)) continue;
                possibles.Add(new Destinataire { client = c, nom = c.nom, distance = APlat(depuis, point) });
            }
            return possibles;
        }

        static float APlat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        // Une offre (quiForce : ce client ; etoilesForcees : ce niveau, 0 : au hasard ; seulementCeNiveau : aucun client dans sa tranche,
        // pas d'offre, sinon le niveau le plus proche qui en a un). Null : elle est faite ; sinon pourquoi non.
        string Proposer(string quiForce, int etoilesForcees = 0, bool seulementCeNiveau = false)
        {
            var r = Reglages;
            var libres = Destinataires(quiForce);
            if (libres.Count == 0)
            {
                return "aucun client libre (renommée, permis, lieu introuvable, ou commande déjà en cours)";
            }
            // LE NIVEAU : celui demandé (Update : chaque niveau à son tour), sinon au hasard ([F8])
            int voulu = etoilesForcees > 0 ? etoilesForcees : Random.Range(1, 4);
            // LE CLIENT : un client de la tranche de cette catégorie ; aucun de libre : la catégorie la plus proche qui en a un (d'abord
            // en dessous), et le journal le dit
            int etoiles = 0;
            List<Destinataire> dansLaTranche = null;
            foreach (int n in seulementCeNiveau ? new[] { voulu } : new[] { voulu, voulu - 1, voulu + 1, voulu - 2, voulu + 2 })
            {
                if (n < 1 || n > 3) continue;
                if (n == 1 && etoilesForcees != 1 && Sans1Etoile) continue;   // assez connu : plus de 1★ (sauf le bouton [F8] « Offre 1★ »)
                dansLaTranche = libres.FindAll(d => EtoilesDe(d.distance) == n);
                if (dansLaTranche.Count > 0) { etoiles = n; break; }
            }
            if (etoiles == 0) return $"aucun client libre à {voulu}★";
            var qui = dansLaTranche[Random.Range(0, dansLaTranche.Count)];
            var client = qui.client;
            float distance = qui.distance;
            float trajet = HeuresTrajet(distance);
            int quantite = client.quantiteParEtoiles != null && client.quantiteParEtoiles.Length > 0
                ? client.quantiteParEtoiles[Mathf.Clamp(etoiles - 1, 0, client.quantiteParEtoiles.Length - 1)] : 6;
            float delai = Par(r.heuresPreparationParEtoiles, etoiles, 1f) + trajet * Par(r.margeTrajetParEtoiles, etoiles, 2f);
            delai = Mathf.Max(1f, Mathf.Round(delai * 4f) / 4f);
            bool gardee = Random.value < Par(r.chanceGardeeParEtoiles, etoiles, 0f) && r.hommesGardes != null && System.Array.Exists(r.hommesGardes, h => h);
            float prix = client.prixOeufTroisEtoiles * Par(r.prixParEtoiles, etoiles, 1f) * (1f + r.bonusPrixParKm * distance / 1000f) * (gardee ? 1f + r.bonusPrixGardee : 1f);
            var commande = new Commande
            {
                id = etat.prochainId++,
                client = qui.nom,
                type = client.nom,
                lot = qui.lot,
                quantite = quantite,
                prixOeuf = Mathf.Round(prix * 10f) / 10f,
                offreJusqua = Maintenant + r.heuresPourAccepter,
                echeance = -1f,
                etoiles = etoiles,
                distance = distance,
                delai = delai,
                gardee = gardee,
            };
            etat.commandes.Add(commande);
            NouvelleOffre = true;
            TelephoneJoueur.Sonner();
            Noter($"OFFRE {etoiles}★{(etoiles != voulu ? $" (voulue {voulu}★ : aucun client libre à cette distance)" : "")} de {qui.nom}{(qui.lot >= 0 ? $" (maison {qui.lot})" : "")}{(gardee ? " GARDÉE PAR LES HILL" : "")} : " +
                  $"{quantite} œufs en {delai:0.##} h (trajet {trajet:0.##} h, {distance:0} m), à {commande.prixOeuf:0.0} $ (total {commande.Total} $), " +
                  $"à accepter avant {Temps.FormatHeure(commande.offreJusqua % 24f)}");
            return null;
        }

        // ───── Ce que le téléphone fait ─────

        public static void Accepter(int id)
        {
            if (!instance) return;
            var c = instance.etat.commandes.Find(x => x.id == id);
            if (c == null || c.acceptee) return;
            c.acceptee = true;
            instance.PlusDOffre(c.Etoiles);
            c.echeance = instance.Maintenant + (c.delai > 0f ? c.delai : 8f);
            instance.PoserCaisse(c);
            instance.Noter($"ACCEPTÉE : {c.client}, {c.quantite} œufs avant {Temps.FormatHeure(c.echeance % 24f)} (jour {Mathf.FloorToInt(c.echeance / 24f)})");
        }

        public static void Refuser(int id)
        {
            if (!instance) return;
            var c = instance.etat.commandes.Find(x => x.id == id);
            if (c == null || c.acceptee) return;
            instance.etat.commandes.Remove(c);
            instance.PlusDOffre(c.Etoiles);
            instance.Noter($"refusée : {c.Etoiles}★ {c.client} ({c.quantite} œufs)");
        }

        // ───── La livraison (PointLivraison) ─────

        static string CleObjectif(Commande c) => $"commande_oeufs_{c.id}";

        string TexteObjectif(Commande c) =>
            string.Format(Langue.T("Livrer {0} œufs : {1}, avant {2}"), c.Reste, Langue.T(c.client), Temps.FormatHeure(c.echeance % 24f));

        void PoserCaisse(Commande c)
        {
            if (!OuLivrer(c, out var point, out var regard, out _)) { Noter($"{c.client} : lieu introuvable, pas de caisse"); return; }
            var caisse = PointLivraison.Creer(point, regard, c.id);
            caisses[c.id] = caisse;
            Objectifs.Ajouter(CleObjectif(c), TexteObjectif(c));
            Objectifs.Placer(CleObjectif(c), caisse.transform);
            // L'ENTRÉE ARRIÈRE (l'objectif la montre), pour TOUTES les commandes depuis le 2026-12-04 (Benjamin : « je ne veux pas que le
            // joueur soit notifié des Hill dans les missions » : seulement aux gardées, elle les annonçait)
            if (EntreeArriere(c, out var arriere, out string comment))
            {
                var derriere = PointLivraison.Creer(arriere, regard, c.id);
                derriere.name += " (arrière)";
                caissesArriere[c.id] = derriere;
                Objectifs.Placer(CleObjectif(c), derriere.transform);
                Noter($"{c.client} : entrée arrière en ({arriere.x:0},{arriere.z:0}), {comment}");
            }
            else Noter($"{c.client} : pas d'entrée arrière ({comment})");
            if (c.gardee) PoserGardes(c, point, regard);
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
            else Objectifs.Ajouter(CleObjectif(c), instance.TexteObjectif(c));
            return n;
        }

        void Reussir(Commande c, Mains mains)
        {
            var r = Reglages;
            Argent.Ajouter(c.Total);
            MenuBoucher.JouerSonVente();
            if (mains && mains.Inventaire) mains.Inventaire.Annoncer(string.Format(Langue.T("+ {0} $ : commande livrée ({1})"), c.Total, Langue.T(c.client)));
            Renommee.Changer(null, r ? r.renommeeCommandeReussie : 2f);
            etat.reussies++;
            Objectifs.Cocher(CleObjectif(c));
            Finir(c);
            Noter($"RÉUSSIE : {c.client}, {c.Total} $, renommée +{(r ? r.renommeeCommandeReussie : 2f):0.#}, mission {c.Etoiles}★");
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

        public static void DessinerOnglet()
        {
            if (!instance) { GUILayout.Label("Pas de commandes d'œufs dans cette scène (la carte principale seulement)."); return; }
            var r = Reglages;
            float renommee = Renommee.ValeurDe(null);
            var pro = instance.etat.prochaineParEtoiles;
            GUILayout.Label($"Renommée {renommee:0}   ·   réussies {instance.etat.reussies}, ratées {instance.etat.ratees}   ·   prochaines offres 1★/2★/3★ vers " +
                            (pro != null && pro.Length == 3 ? $"{(Sans1Etoile ? "plus de 1★" : Temps.FormatHeure(pro[0] % 24f))} / {Temps.FormatHeure(pro[1] % 24f)} / {Temps.FormatHeure(pro[2] % 24f)}" : "?") +
                            (r ? $"   ·   plus de 1★ dès {r.renommeeSans1Etoile:0} de renommée" : ""));
            GUILayout.Label("CLIENTS :");
            if (r && r.clientsOeufs != null)
                foreach (var c in r.clientsOeufs)
                {
                    if (c == null) continue;
                    if (c.lieu == "@quartier")
                    {
                        GUILayout.BeginHorizontal();
                        GUILayout.Label($"   {c.nom} : {Habitants()}, renommée {c.renommeeRequise:0} {(renommee >= c.renommeeRequise ? "(ok)" : "(pas encore)")}");
                        if (GUILayout.Button("Commande", GUILayout.Width(90f)))
                        {
                            string refus = instance.Proposer(c.nom);
                            if (refus != null) Debug.Log($"Ranch : commandes : {refus}");
                        }
                        GUILayout.EndHorizontal();
                        continue;
                    }
                    bool lieu = OuLivrer(c, out var p, out _);
                    GUILayout.BeginHorizontal();
                    string arriere = lieu ? (EntreeArriere(c, out var pa, out string comment) ? $", arrière ({pa.x:0},{pa.z:0}) {comment}" : $", PAS D'ARRIÈRE ({comment})") : "";
                    string permis = string.IsNullOrEmpty(c.permisRequis) ? "" : $"{c.permisRequis} {(BureauDuComte.A(c.permisRequis) ? "(ok)" : "(MANQUE)")}, ";
                    float d = lieu ? DistanceDuRanch(c) : -1f;
                    string loin = lieu ? $"{d:0} m du ranch (trajet {HeuresTrajet(d):0.##} h) → missions {EtoilesDe(d)}★, " : "";
                    GUILayout.Label($"   {c.nom} : {loin}renommée {c.renommeeRequise:0} {(renommee >= c.renommeeRequise ? "(ok)" : "(pas encore)")}, {permis}" +
                                    $"{(lieu ? $"livré en ({p.x:0},{p.z:0})" : $"LIEU « {c.lieu} » INTROUVABLE")}{arriere}");
                    if (lieu && GUILayout.Button("Commande", GUILayout.Width(90f)))
                    {
                        string refus = instance.Proposer(c.nom);
                        if (refus != null) Debug.Log($"Ranch : commandes : {refus}");
                    }
                    GUILayout.EndHorizontal();
                }
            BureauDuComte.DessinerOnglet();
            GUILayout.Label("EN COURS :");
            foreach (var c in new List<Commande>(instance.etat.commandes))
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"   {c.Etoiles}★ {c.client}{(c.gardee ? " [GARDÉE]" : "")} ({c.distance:0} m, {c.delai:0.##} h) : {c.livres}/{c.quantite} œufs à {c.prixOeuf:0.0} $ — " +
                                (c.acceptee ? $"avant {Temps.FormatHeure(c.echeance % 24f)}" : $"offre jusqu'à {Temps.FormatHeure(c.offreJusqua % 24f)}"));
                if (!c.acceptee && GUILayout.Button("Accepter", GUILayout.Width(80f))) Accepter(c.id);
                if (c.acceptee && GUILayout.Button("Heure passée", GUILayout.Width(100f))) instance.Rater(c);
                GUILayout.EndHorizontal();
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Une offre maintenant (au hasard)"))
            {
                string refus = instance.Proposer(null);
                if (refus != null) Debug.Log($"Ranch : commandes : {refus}");
            }
            for (int n = 1; n <= 3; n++)
                if (GUILayout.Button($"Offre {n}★", GUILayout.Width(80f)))
                {
                    string refus = instance.Proposer(null, n);
                    if (refus != null) Debug.Log($"Ranch : commandes : {refus}");
                }
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Renommée +10")) Renommee.Changer(null, 10f);
            if (GUILayout.Button("Une offre GARDÉE maintenant (au hasard)"))
            {
                string refus = instance.Proposer(null);
                if (refus == null && instance.etat.commandes.Count > 0) instance.etat.commandes[instance.etat.commandes.Count - 1].gardee = true;
                else if (refus != null) Debug.Log($"Ranch : commandes : {refus}");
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
