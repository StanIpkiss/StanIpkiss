using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ranch
{
    // LES COMMANDES D'ŒUFS (2026-12-03, Benjamin : « pour l'instant, vendre, c'est chiant ; il faut du jeu » ; validé : les COMMANDES, la
    // progression par la RENOMMÉE, la confiance de chaque client en 1 à 3 ÉTOILES ; Docs/Commandes.md). La ville commande des œufs au
    // joueur ; il choisit lesquelles accepter (téléphone, appli « Commandes ») et livre lui-même, avant l'heure.
    //  - LES CLIENTS (`ReglagesRanch.clientsOeufs`) : un nom, OÙ livrer (le nom d'un objet de la carte, ou « @voisine » : la maison du
    //    quartier la plus proche du ranch), la renommée qu'il faut pour qu'il commande (les gros clients viennent avec la renommée), ses
    //    quantités selon ses étoiles, son prix à 3 étoiles, le temps pour livrer. Chaque client commence à 1 étoile.
    //  - LES OFFRES : toutes les `heuresEntreCommandes` (de `heuresCommandes`), au plus `commandesMax` en même temps, un client sans
    //    commande en cours en propose une (quantité de ses étoiles, prix × la part de ses étoiles) : le téléphone sonne ; acceptée dans
    //    `heuresPourAccepter`, sinon elle s'en va.
    //  - ACCEPTÉE : un objectif (« Livrer 12 œufs à l'épicerie avant 14:00 »), marqué sur la boussole, et une CAISSE DE LIVRAISON posée
    //    devant chez lui ([E] : les œufs des paniers du joueur y vont, en une ou plusieurs fois).
    //  - COMPLÈTE avant l'heure : payée (œufs × prix), +`renommeeCommandeReussie`, une étoile de plus (3 au plus). L'HEURE PASSÉE sans
    //    tout : les œufs livrés sont payés, −`renommeeCommandeRatee`, une étoile de moins (1 au moins) ; il ne perd pas le client.
    //  - Refuser une offre : rien (c'est un choix).
    //  - GARDÉES (2026-12-03, Benjamin : « sur certaines commandes, des Hill qui attendent, qui nous gênent ; quelque chose pour les
    //    contourner ») : `chanceCommandeGardee` des commandes ont `gardesParCommande` Hill postés devant la caisse (PatrouilleClan.LancerGarde :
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
            public int Reste => Mathf.Max(0, quantite - livres);
            public int Total => Mathf.RoundToInt(quantite * prixOeuf);
        }

        [System.Serializable]
        class Etat
        {
            public List<Commande> commandes = new List<Commande>();
            public List<string> clients = new List<string>();
            public List<int> etoiles = new List<int>();
            public float prochaineOffre = -1f;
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

        public static int Etoiles(string client)
        {
            if (!instance) return 1;
            int i = instance.etat.clients.IndexOf(client);
            return i >= 0 ? Mathf.Clamp(instance.etat.etoiles[i], 1, 3) : 1;
        }

        void ChangerEtoiles(string client, int ecart)
        {
            int i = etat.clients.IndexOf(client);
            if (i < 0) { etat.clients.Add(client); etat.etoiles.Add(1); i = etat.clients.Count - 1; }
            etat.etoiles[i] = Mathf.Clamp(etat.etoiles[i] + ecart, 1, 3);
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
            if (arrieres.TryGetValue(c.nom, out var deja)) { comment = "(en mémoire)"; if (deja.HasValue) point = deja.Value; return deja.HasValue; }
            var b = Batiment(c);
            if (!b || !OuLivrer(c, out var entree, out _)) { arrieres[c.nom] = null; return false; }
            // posé à la main
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name == "Livraison arrière" && Vector3.Distance(t.position, b.position) < 35f)
                {
                    point = t.position; arrieres[c.nom] = point; comment = "repère posé à la main"; return true;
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
                arrieres[c.nom] = point;
                comment = $"trouvée toute seule ({angle:0}° du dos, {l:0} m à pied depuis l'entrée)";
                return true;
            }
            arrieres[c.nom] = null;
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
                    Noter($"offre de {c.client} ({c.quantite} œufs) pas acceptée à temps : elle s'en va");
                    etat.commandes.RemoveAt(i);
                }
                else if (c.acceptee && maintenant >= c.echeance) Rater(c);
            }
            // la caisse de chaque commande acceptée (posée au chargement aussi)
            foreach (var c in etat.commandes) if (c.acceptee && !caisses.ContainsKey(c.id)) PoserCaisse(c);

            // une nouvelle offre ?
            var r = Reglages;
            if (temps.HeureFigee || temps.Heure < r.heuresCommandes.x || temps.Heure >= r.heuresCommandes.y) return;
            if (etat.prochaineOffre < 0f) etat.prochaineOffre = maintenant + 0.5f;
            if (maintenant < etat.prochaineOffre || etat.commandes.Count >= r.commandesMax) return;
            etat.prochaineOffre = maintenant + r.heuresEntreCommandes;
            Proposer(null);
        }

        // Une offre d'un client (null : tiré au hasard parmi ceux qui peuvent). Null : elle est faite ; sinon pourquoi non.
        string Proposer(string quiForce)
        {
            var r = Reglages;
            float renommee = Renommee.ValeurDe(null);
            var possibles = new List<ReglagesRanch.ClientOeufs>();
            foreach (var c in r.clientsOeufs)
            {
                if (c == null || Occupe(c.nom)) continue;
                if (quiForce != null && c.nom != quiForce) continue;
                if (quiForce == null && renommee < c.renommeeRequise) continue;
                if (!OuLivrer(c, out _, out _)) continue;
                possibles.Add(c);
            }
            if (possibles.Count == 0) return "aucun client libre (renommée, lieu introuvable, ou commande déjà en cours)";
            var client = possibles[Random.Range(0, possibles.Count)];
            int etoiles = Etoiles(client.nom);
            int quantite = client.quantiteParEtoiles != null && client.quantiteParEtoiles.Length > 0
                ? client.quantiteParEtoiles[Mathf.Clamp(etoiles - 1, 0, client.quantiteParEtoiles.Length - 1)] : 6;
            float part = r.partPrixParEtoiles != null && r.partPrixParEtoiles.Length >= 3 ? r.partPrixParEtoiles[etoiles - 1] : 1f;
            var commande = new Commande
            {
                id = etat.prochainId++,
                client = client.nom,
                quantite = quantite,
                prixOeuf = Mathf.Round(client.prixOeufTroisEtoiles * part * 10f) / 10f,
                offreJusqua = Maintenant + r.heuresPourAccepter,
                echeance = -1f,
                gardee = Random.value < r.chanceCommandeGardee && r.hommesGardes != null && System.Array.Exists(r.hommesGardes, h => h),
            };
            etat.commandes.Add(commande);
            NouvelleOffre = true;
            TelephoneJoueur.Sonner();
            Noter($"OFFRE de {client.nom} ({etoiles}★){(commande.gardee ? " GARDÉE PAR LES HILL" : "")} : {quantite} œufs à {commande.prixOeuf:0.0} $ (total {commande.Total} $), à accepter avant {Temps.FormatHeure(commande.offreJusqua % 24f)}");
            return null;
        }

        // ───── Ce que le téléphone fait ─────

        public static void Accepter(int id)
        {
            if (!instance) return;
            var c = instance.etat.commandes.Find(x => x.id == id);
            if (c == null || c.acceptee) return;
            var client = Client(c.client);
            c.acceptee = true;
            c.echeance = instance.Maintenant + (client != null ? client.heuresPourLivrer : 8f);
            instance.PoserCaisse(c);
            instance.Noter($"ACCEPTÉE : {c.client}, {c.quantite} œufs avant {Temps.FormatHeure(c.echeance % 24f)} (jour {Mathf.FloorToInt(c.echeance / 24f)})");
        }

        public static void Refuser(int id)
        {
            if (!instance) return;
            var c = instance.etat.commandes.Find(x => x.id == id);
            if (c == null || c.acceptee) return;
            instance.etat.commandes.Remove(c);
            instance.Noter($"refusée : {c.client} ({c.quantite} œufs)");
        }

        // ───── La livraison (PointLivraison) ─────

        static string CleObjectif(Commande c) => $"commande_oeufs_{c.id}";

        string TexteObjectif(Commande c) =>
            string.Format(Langue.T("Livrer {0} œufs : {1}, avant {2}"), c.Reste, Langue.T(c.client), Temps.FormatHeure(c.echeance % 24f));

        void PoserCaisse(Commande c)
        {
            var client = Client(c.client);
            if (!OuLivrer(client, out var point, out var regard)) { Noter($"{c.client} : lieu introuvable, pas de caisse"); return; }
            var caisse = PointLivraison.Creer(point, regard, c.id);
            caisses[c.id] = caisse;
            Objectifs.Ajouter(CleObjectif(c), TexteObjectif(c));
            Objectifs.Placer(CleObjectif(c), caisse.transform);
            if (!c.gardee) return;
            // GARDÉE : l'entrée arrière (l'objectif la montre) et les Hill devant
            if (EntreeArriere(client, out var arriere, out string comment))
            {
                var derriere = PointLivraison.Creer(arriere, regard, c.id);
                derriere.name += " (arrière)";
                caissesArriere[c.id] = derriere;
                Objectifs.Placer(CleObjectif(c), derriere.transform);
                Noter($"{c.client} : entrée arrière en ({arriere.x:0},{arriere.z:0}), {comment}");
            }
            else Noter($"{c.client} : pas d'entrée arrière ({comment}) : seulement l'infiltration");
            PoserGardes(c, point, regard);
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
            ChangerEtoiles(c.client, +1);
            etat.reussies++;
            Objectifs.Cocher(CleObjectif(c));
            Finir(c);
            Noter($"RÉUSSIE : {c.client}, {c.Total} $, renommée +{(r ? r.renommeeCommandeReussie : 2f):0.#}, {Etoiles(c.client)}★");
        }

        void Rater(Commande c)
        {
            var r = Reglages;
            int paye = Mathf.RoundToInt(c.livres * c.prixOeuf);
            if (paye > 0) Argent.Ajouter(paye);
            Renommee.Changer(null, -(r ? r.renommeeCommandeRatee : 3f));
            ChangerEtoiles(c.client, -1);
            etat.ratees++;
            Objectifs.Echouer(CleObjectif(c), string.Format(Langue.T("Commande ratée : {0}"), Langue.T(c.client)));
            Finir(c);
            Noter($"RATÉE : {c.client}, {c.livres}/{c.quantite} livrés ({paye} $ payés), renommée −{(r ? r.renommeeCommandeRatee : 3f):0.#}, {Etoiles(c.client)}★");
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
            GUILayout.Label($"Renommée {renommee:0}   ·   réussies {instance.etat.reussies}, ratées {instance.etat.ratees}   ·   prochaine offre vers " +
                            $"{(instance.etat.prochaineOffre >= 0f ? Temps.FormatHeure(instance.etat.prochaineOffre % 24f) : "?")}");
            GUILayout.Label("CLIENTS :");
            if (r && r.clientsOeufs != null)
                foreach (var c in r.clientsOeufs)
                {
                    if (c == null) continue;
                    bool lieu = OuLivrer(c, out var p, out _);
                    GUILayout.BeginHorizontal();
                    string arriere = lieu ? (EntreeArriere(c, out var pa, out string comment) ? $", arrière ({pa.x:0},{pa.z:0}) {comment}" : $", PAS D'ARRIÈRE ({comment})") : "";
                    GUILayout.Label($"   {c.nom} : {Etoiles(c.nom)}★, renommée {c.renommeeRequise:0} {(renommee >= c.renommeeRequise ? "(ok)" : "(pas encore)")}, " +
                                    $"{(lieu ? $"livré en ({p.x:0},{p.z:0})" : $"LIEU « {c.lieu} » INTROUVABLE")}{arriere}");
                    if (lieu && GUILayout.Button("Commande", GUILayout.Width(90f)))
                    {
                        string refus = instance.Proposer(c.nom);
                        if (refus != null) Debug.Log($"Ranch : commandes : {refus}");
                    }
                    GUILayout.EndHorizontal();
                }
            GUILayout.Label("EN COURS :");
            foreach (var c in new List<Commande>(instance.etat.commandes))
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"   {c.client}{(c.gardee ? " [GARDÉE]" : "")} : {c.livres}/{c.quantite} œufs à {c.prixOeuf:0.0} $ — " +
                                (c.acceptee ? $"avant {Temps.FormatHeure(c.echeance % 24f)}" : $"offre jusqu'à {Temps.FormatHeure(c.offreJusqua % 24f)}"));
                if (!c.acceptee && GUILayout.Button("Accepter", GUILayout.Width(80f))) Accepter(c.id);
                if (c.acceptee && GUILayout.Button("Heure passée", GUILayout.Width(100f))) instance.Rater(c);
                GUILayout.EndHorizontal();
            }
            if (GUILayout.Button("Une offre maintenant (au hasard)"))
            {
                string refus = instance.Proposer(null);
                if (refus != null) Debug.Log($"Ranch : commandes : {refus}");
            }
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
