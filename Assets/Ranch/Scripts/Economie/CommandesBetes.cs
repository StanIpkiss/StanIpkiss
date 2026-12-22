using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ranch
{
    // LES COMMANDES DE BÊTES (2026-12-07, Benjamin : des missions de vente de bêtes « comme les œufs », avec « plusieurs acheteurs » ;
    // validés : le PARC D'ENGRAISSEMENT (des jeunes bêtes, 6-10 mois : vente rapide, moins chère) et les AUTRES RANCHS (des
    // reproducteurs : la qualité compte, pas le poids), en plus du boucher et de l'abattoir ; « il faut que ce ne soit pas tout le temps la
    // même chose » ; Docs/CommandesBetes.md). Comme les commandes d'œufs (CommandesOeufs : même appli « Commandes » du téléphone, mêmes
    // étoiles, même renommée), mais :
    //  - LA VARIÉTÉ VIENT DE LA DEMANDE : chaque client (`ReglagesRanch.clientsBetes`) a ses demandes, chacune à un niveau (1★ à 3★) : quelle
    //    bête (sexe, âge en mois), combien, quelle santé, quel poids, quelle qualité d'élevage, à quel prix. Il y a toujours une offre de
    //    chaque niveau qui attend (d'un client au hasard qui a une demande de ce niveau) ; le délai vient du vrai trajet.
    //  - LA LIVRAISON : les bêtes demandées, lâchées dans l'ENCLOS DE LIVRAISON du client (au licol ou sorties du van) : chacune qui
    //    convient est comptée tout de suite (l'objectif dit ce qui reste) et n'est plus au joueur (Bovin.Livrer : elle reste dans l'enclos ;
    //    retirée quand John est loin et ne regarde pas). Une bête qui ne convient pas reste à lui. L'enclos : celui de l'acheteur pour le
    //    boucher et l'abattoir (« @boucher », « @abattoir ») ; chez les autres, posé en jeu (aucune scène touchée) au bord de la route la
    //    plus proche de leur lieu, ou à un objet « Livraison des bêtes » posé à la main près du lieu.
    //  - Complète avant l'heure : payée (bêtes × prix), +`renommeeCommandeBetesReussie`. L'heure passée sans tout : les bêtes livrées sont
    //    payées, −`renommeeCommandeBetesRatee`.
    // Sauvé (Sauvegarde.Partie.commandesBetes). Journal : Logs/Tests/commandes_betes.txt. [F8] > Commandes (en bas).
    public class CommandesBetes : MonoBehaviour
    {
        static CommandesBetes instance;
        public static CommandesBetes Instance => instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier()
        {
            instance = null;
            enclosDesClients.Clear();
            lieux.Clear();
            paliersCommande.Clear();
            eleveurs.Clear();
            NouvelleOffre = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Brancher()
        {
            PoseAutomatique.Abonner<CommandesBetes>("Commandes de bêtes", scene =>
            {
                var r = ReglagesRanch.Charges;
                return r && r.SceneAvecDette(scene.name);
            });
            // (2026-12-07) le message d'un NOUVEAU client (voir VoirNouveauxClients)
            TelephoneJoueur.Declarer(new TelephoneJoueur.SorteMessage
            {
                prefixe = PrefixeNouveau,
                contact = cle => cle.Substring(PrefixeNouveau.Length),
                bulles = (cle, bulles) => bulles.Add(Langue.T("Bonjour. On entend parler de vos bêtes : on aimerait vous en acheter.")),
            });
            // (2026-12-07) le message des acheteurs quand le joueur achète son premier pâturage (voir Ouvrir)
            TelephoneJoueur.Declarer(new TelephoneJoueur.SorteMessage
            {
                prefixe = PrefixeTerres,
                contact = cle => cle.Substring(PrefixeTerres.Length),
                bulles = (cle, bulles) => bulles.Add(Langue.T("Bonjour. On a appris que vous avez acheté des terres. Quand vous aurez des bêtes, on vous les achète.")),
            });
            TelephoneJoueur.DeclarerContacts(42, ContactsNouveaux);
        }

        const string PrefixeNouveau = "nouveauclientbetes|";
        const string PrefixeTerres = "terresbetes|";

        static void ContactsNouveaux(List<string> liste)
        {
            foreach (var cle in TelephoneJoueur.MessagesRecus())
                foreach (var prefixe in new[] { PrefixeNouveau, PrefixeTerres })
                    if (cle.StartsWith(prefixe) && !liste.Contains(cle.Substring(prefixe.Length))) liste.Add(cle.Substring(prefixe.Length));
        }

        // ───── Les données (sauvées) ─────

        [System.Serializable]
        public class Commande
        {
            public int id;
            public string client;
            public int demande;            // l'index de la demande dans les demandes du client
            public int quantite, livrees;
            public int prixParBete;
            public float echeance;         // heure absolue du jeu (jour × 24 + heure) avant laquelle livrer
            public float offreJusqua;      // offre pas encore acceptée : elle s'en va à cette heure absolue
            public bool acceptee;
            public int etoiles;
            public float distance;         // du ranch à l'enclos de livraison (m), au moment de l'offre
            public float delai;            // le temps pour livrer une fois acceptée (heures du jeu)
            // (2026-12-08, PaliersMissions) le palier de renommée de la mission (0 Inconnu … 4 Le boss) ; -1 : ancienne partie (celui du joueur)
            public int palier = -1;
            public int Palier => palier >= 0 ? palier : PaliersMissions.DuJoueur;
            public int Etoiles => Mathf.Clamp(etoiles, 1, 3);
            public int Reste => Mathf.Max(0, quantite - livrees);
            public int Total => quantite * prixParBete;
        }

        [System.Serializable]
        class Etat
        {
            public List<Commande> commandes = new List<Commande>();
            public float[] prochaineParEtoiles = new float[3];   // (avant le 2026-12-08 ; plus lu)
            // (2026-12-08, PaliersMissions) l'heure à partir de laquelle chaque offre peut revenir : [palier × 3 + étoiles − 1]
            public float[] prochaineParPalier = new float[0];
            public int prochainId = 1;
            public int reussies, ratees;
            // (2026-12-07) les clients déjà ouverts au joueur ; ceux qui viennent de s'ouvrir et attendent leur 1re offre
            public List<string> connus = new List<string>();
            public bool connusFaits;
            public List<string> nouveaux = new List<string>();
            // (2026-12-07) les commandes de bêtes sont ouvertes : un pâturage a été acheté (reste vrai ensuite ; ancienne partie : faux,
            // elles s'ouvrent dès qu'elle a un pâturage acheté)
            public bool ouvertes;
        }

        Etat etat = new Etat();
        Temps temps;
        float prochain;
        static readonly Dictionary<string, EnclosVente> enclosDesClients = new Dictionary<string, EnclosVente>();
        static ReglagesRanch Reglages => ReglagesRanch.Charges;

        public static IReadOnlyList<Commande> Commandes => instance ? instance.etat.commandes : new List<Commande>();
        public static bool NouvelleOffre { get; private set; }
        public static void OffresVues() => NouvelleOffre = false;

        void Awake()
        {
            if (instance && instance != this) { Destroy(this); return; }
            instance = this;
        }

        void OnDestroy() { if (instance == this) instance = null; }

        float Maintenant => temps ? temps.Jour * 24f + temps.Heure : 0f;

        // ───── Les clients et leurs demandes ─────

        public static ReglagesRanch.ClientBetes Client(string nom)
        {
            var r = Reglages;
            if (!r || r.clientsBetes == null) return null;
            foreach (var c in r.clientsBetes) if (c != null && c.nom == nom) return c;
            return null;
        }

        public static ReglagesRanch.DemandeBetes Demande(Commande c)
        {
            var client = c != null ? Client(c.client) : null;
            return client != null && client.demandes != null && c.demande >= 0 && c.demande < client.demandes.Length ? client.demandes[c.demande] : null;
        }

        // Le nom des bêtes demandées (une ou plusieurs), traduit.
        public static string NomBetes(ReglagesRanch.DemandeBetes d, int n) => d == null ? Langue.T("bêtes") : Langue.T(n > 1 ? d.nomPlusieurs : d.nomUne);

        // Ce qu'il demande en plus de la sorte de bête, en clair : la carte du téléphone.
        // (2026-12-10, Benjamin : « j'ai eu un taureau de qualité, je ne sais pas de quelle qualité il faut qu'il soit ; il faut que ce soit
        // clair sur la bête qu'on veut vendre ») le nom dit la bête (vache, taureau, jeune vache, veau, vache ou taureau) ; CHAQUE exigence
        // a son mot et son chiffre, comme sur la fiche de la bête (« Âge : 24 mois ou plus · Santé : 80 ou plus · Qualité : 70 ou plus »).
        // Sans exigence : « Âge, poids, qualité : peu importe ».
        public static string Exigences(ReglagesRanch.DemandeBetes d)
        {
            if (d == null) return "";
            var parts = new List<string>();
            if (d.ageMois.x > 0f && d.ageMois.y < 999f) parts.Add(string.Format(Langue.T("Âge : {0} à {1} mois"), d.ageMois.x.ToString("0"), d.ageMois.y.ToString("0")));
            else if (d.ageMois.x > 0f) parts.Add(string.Format(Langue.T("Âge : {0} mois ou plus"), d.ageMois.x.ToString("0")));
            else if (d.ageMois.y < 999f) parts.Add(string.Format(Langue.T("Âge : {0} mois au plus"), d.ageMois.y.ToString("0")));
            if (d.santeMin > 0f) parts.Add(string.Format(Langue.T("Santé : {0} ou plus"), d.santeMin.ToString("0")));
            if (d.poidsMin > 0f) parts.Add(string.Format(Langue.T("Poids : {0} kg ou plus"), d.poidsMin.ToString("0")));
            if (d.qualiteMin > 0f) parts.Add(string.Format(Langue.T("Qualité : {0} ou plus"), d.qualiteMin.ToString("0")));
            return parts.Count > 0 ? string.Join(" · ", parts) : Langue.T("Âge, poids, qualité : peu importe");
        }

        // La même chose en court, pour la petite ligne grise de l'objectif (« 24 mois et plus · santé 80+ · qualité 70+ ») ; vide : aucune exigence.
        public static string ExigencesCourtes(ReglagesRanch.DemandeBetes d)
        {
            if (d == null) return "";
            var parts = new List<string>();
            if (d.ageMois.x > 0f && d.ageMois.y < 999f) parts.Add(string.Format(Langue.T("{0} à {1} mois"), d.ageMois.x.ToString("0"), d.ageMois.y.ToString("0")));
            else if (d.ageMois.x > 0f) parts.Add(string.Format(Langue.T("{0} mois et plus"), d.ageMois.x.ToString("0")));
            else if (d.ageMois.y < 999f) parts.Add(string.Format(Langue.T("{0} mois au plus"), d.ageMois.y.ToString("0")));
            if (d.santeMin > 0f) parts.Add(string.Format(Langue.T("santé {0}+"), d.santeMin.ToString("0")));
            if (d.poidsMin > 0f) parts.Add(string.Format(Langue.T("{0} kg et plus"), d.poidsMin.ToString("0")));
            if (d.qualiteMin > 0f) parts.Add(string.Format(Langue.T("qualité {0}+"), d.qualiteMin.ToString("0")));
            return string.Join(" · ", parts);
        }

        // Cette bête convient-elle à la demande ? Null : oui ; sinon pourquoi non (journal, [F8]).
        public static string Refus(Bovin b, ReglagesRanch.DemandeBetes d)
        {
            if (!b || d == null) return "pas de demande";
            if (d.sexe == ReglagesRanch.SexeDemande.Male && b.SexeBete != Bovin.Sexe.Taureau) return "il faut un mâle";
            if (d.sexe == ReglagesRanch.SexeDemande.Femelle && b.SexeBete != Bovin.Sexe.Vache) return "il faut une femelle";
            float age = b.AgeMois;
            if (age < d.ageMois.x) return $"trop jeune ({age:0.0} mois < {d.ageMois.x:0})";
            if (age > d.ageMois.y) return $"trop vieille ({age:0.0} mois > {d.ageMois.y:0})";
            if (b.Sante < d.santeMin) return $"santé {b.Sante:0} < {d.santeMin:0}";
            if (b.Poids < d.poidsMin) return $"poids {b.Poids:0} kg < {d.poidsMin:0}";
            if (b.Qualite < d.qualiteMin) return $"qualité {b.Qualite:0} < {d.qualiteMin:0}";
            return null;
        }

        // (2026-12-10, Benjamin : comme « Œufs sur toi : X/Y ») combien de ses bêtes conviennent à cette commande (les bovins du joueur
        // posés dans le monde ; pas celles encore dans le stock du PC, pas encore sorties).
        public static int BetesQuiConviennent(Commande c)
        {
            var d = c != null ? Demande(c) : null;
            if (d == null) return 0;
            int n = 0;
            foreach (var b in Bovin.Toutes) if (b && b.AuJoueur && Refus(b, d) == null) n++;
            return n;
        }

        // ───── Où livrer : l'enclos du client ─────

        // Le lieu du client : l'acheteur (« @boucher », « @abattoir »), sinon un repère de la carte (RepereCarte) de ce nom, sinon l'objet de
        // la carte dont le nom contient le lieu (le moins profond). Null : introuvable.
        // Gardé une fois trouvé : chercher parcourt tous les objets de la carte (le [F8] le demandait plusieurs fois par image et ramait).
        // Introuvable : on recherche au plus toutes les 10 s.
        // (2026-12-08, les saccades : un lieu absent de la carte était recherché par son nom dans TOUTE la scène toutes les 10 s, 55 ms à
        // chaque fois) un lieu introuvable n'est recherché de nouveau que si une scène s'est chargée depuis (les lieux sont posés dans la
        // scène, pas pendant le jeu).
        static readonly Dictionary<string, (Transform t, int scenes)> lieux = new Dictionary<string, (Transform, int)>();
        static int scenesChargees;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void SuivreLesScenes()
        {
            scenesChargees = 0;
            reperesLivraison = null;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= SceneChargee;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += SceneChargee;
        }

        static void SceneChargee(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m)
        {
            scenesChargees++;
            reperesLivraison = null;
        }

        public static Transform Lieu(ReglagesRanch.ClientBetes c)
        {
            if (c == null || string.IsNullOrEmpty(c.lieu)) return null;
            if (lieux.TryGetValue(c.lieu, out var connu) && (connu.t || connu.scenes == scenesChargees)) return connu.t;
            var trouve = ChercherLieu(c);
            lieux[c.lieu] = (trouve, scenesChargees);
            return trouve;
        }

        static Transform ChercherLieu(ReglagesRanch.ClientBetes c)
        {
            if (c.lieu == "@boucher") { var b = FindAnyObjectByType<Boucher>(); return b ? b.transform : null; }
            if (c.lieu == "@abattoir") { var a = FindAnyObjectByType<Abattoir>(); return a ? a.transform : null; }
            string cherche = c.lieu.ToLowerInvariant();
            foreach (var r in FindObjectsByType<RepereCarte>(FindObjectsSortMode.None))
                if (r && r.nom != null && r.nom.ToLowerInvariant() == cherche) return r.transform;
            Transform trouve = null;
            int profondeur = int.MaxValue;
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.name.IndexOf(cherche, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                int p = 0;
                for (var x = t.parent; x; x = x.parent) p++;
                if (p < profondeur) { profondeur = p; trouve = t; }
            }
            return trouve;
        }

        // L'enclos de livraison du client (posé la première fois qu'on le demande, gardé ensuite). Null : pas de lieu, ou pas de place.
        public static EnclosVente EnclosDe(ReglagesRanch.ClientBetes c) => EnclosDe(c, out _);

        public static EnclosVente EnclosDe(ReglagesRanch.ClientBetes c, out string comment)
        {
            comment = "";
            if (c == null) { comment = "client inconnu"; return null; }
            if (enclosDesClients.TryGetValue(c.nom, out var deja) && deja) { comment = "(posé)"; PoserEleveur(c, deja); return deja; }
            var lieu = Lieu(c);
            if (!lieu) { comment = $"LIEU « {c.lieu} » INTROUVABLE"; return null; }
            EnclosVente enclos = null;
            if (c.lieu == "@boucher" || c.lieu == "@abattoir")
            {
                enclos = lieu.GetComponent<Acheteur>() is Acheteur a && a ? a.Enclos : EnclosVente.Pres(lieu.position);
                comment = enclos ? "l'enclos de vente de l'acheteur" : "l'acheteur n'a PAS d'enclos de vente à moins de 50 m";
            }
            else
            {
                var r = Reglages;
                if (!r || !r.enclosLivraisonBetes) { comment = "pas de modèle d'enclos (Réglages > Enclos Livraison Betes)"; return null; }
                if (!PlaceDeLivraison(lieu.position, out var p, out var rotation, out comment)) return null;
                var objet = Instantiate(r.enclosLivraisonBetes, p, rotation);
                objet.name = $"Enclos de livraison ({c.nom})";
                enclos = objet.GetComponentInChildren<EnclosVente>();
                if (!enclos) { Destroy(objet); comment = "le modèle d'enclos n'a pas d'EnclosVente"; return null; }
                NoterJournal($"enclos de livraison de {c.nom} posé en ({p.x:0},{p.y:0.0},{p.z:0}), {comment}");
            }
            if (enclos) enclosDesClients[c.nom] = enclos;
            PoserEleveur(c, enclos);
            return enclos;
        }

        // OÙ POSER L'ENCLOS DE LIVRAISON près d'un lieu : un objet « Livraison des bêtes » posé à la main à moins de 150 m (sa position et sa
        // rotation) ; sinon au bord de la route la plus proche du lieu (à moins de 200 m), la barrière vers la route, en glissant le long de
        // la route ; sinon autour du lieu. La place : à plat (moins de 1 m d'écart sous l'enclos et devant lui), rien de solide dedans ni
        // devant (8 m pour le van), pas sur une route, pas dans un pâturage.
        static readonly Vector3 DemiEnclos = new Vector3(4.6f, 1.1f, 3.6f);
        // les repères « Livraison des bêtes » de la scène (cherchés une fois par scène chargée, pas à chaque enclos)
        static List<Transform> reperesLivraison;

        static bool PlaceDeLivraison(Vector3 lieu, out Vector3 point, out Quaternion rotation, out string comment)
        {
            point = lieu;
            rotation = Quaternion.identity;
            // (2026-12-07, la scène de la progression : plusieurs repères à moins de 150 m) le plus proche du lieu
            Transform repere = null;
            if (reperesLivraison == null)
            {
                reperesLivraison = new List<Transform>();
                foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                    if (t.name == "Livraison des bêtes") reperesLivraison.Add(t);
            }
            foreach (var t in reperesLivraison)
                if (t && Plat(t.position - lieu).magnitude < 150f
                    && (!repere || Plat(t.position - lieu).sqrMagnitude < Plat(repere.position - lieu).sqrMagnitude))
                    repere = t;
            if (repere)
            {
                point = repere.position;
                point.y = TerrainJeu.Sol(point, point.y);
                var avant = Plat(repere.forward);
                rotation = Quaternion.LookRotation(avant.sqrMagnitude > 0.01f ? avant.normalized : Vector3.forward);
                comment = "repère « Livraison des bêtes » posé à la main";
                return true;
            }
            var reseau = ReseauRoutier.Charge;
            var candidats = new List<(Vector3 p, Vector3 avant)>();
            if (reseau && reseau.PlusProche(lieu, out int troncon, out float d, out _, out Vector3 axe) && d < 200f)
            {
                float demi = reseau.troncons[troncon].demiChaussee;
                Vector3 versLieu = Plat(lieu - axe);
                if (versLieu.sqrMagnitude < 1f) versLieu = Vector3.forward;
                versLieu.Normalize();
                Vector3 long_ = Vector3.Cross(Vector3.up, versLieu).normalized;
                foreach (float recul in new[] { demi + 2.5f + DemiEnclos.z + 1f, demi + 2.5f + DemiEnclos.z + 6f, demi + 2.5f + DemiEnclos.z + 12f })
                    foreach (float decale in new[] { 0f, 9f, -9f, 18f, -18f, 27f, -27f, 36f, -36f })
                        candidats.Add((axe + versLieu * recul + long_ * decale, versLieu));
            }
            foreach (float rayon in new[] { 14f, 22f, 32f, 45f })
                for (int k = 0; k < 12; k++)
                {
                    Vector3 dir = Quaternion.Euler(0f, k * 30f, 0f) * Vector3.forward;
                    candidats.Add((lieu + dir * rayon, -dir));
                }
            int essais = 0;
            foreach (var (p, avant) in candidats)
            {
                essais++;
                if (!PlaceLibre(p, avant, reseau, out float sol)) continue;
                point = new Vector3(p.x, sol, p.z);
                rotation = Quaternion.LookRotation(avant);
                comment = $"trouvée toute seule ({essais}e place essayée, {Plat(point - lieu).magnitude:0} m du lieu)";
                return true;
            }
            comment = $"AUCUNE place libre et à plat près du lieu ({essais} essayées)";
            return false;
        }

        // L'enclos en p (sa barrière, côté -Z local, vers -avant), et la place du van devant elle : à plat, libre, hors route et pâturage.
        static bool PlaceLibre(Vector3 p, Vector3 avant, ReseauRoutier reseau, out float sol)
        {
            var rotation = Quaternion.LookRotation(avant);
            sol = TerrainJeu.Sol(p, p.y);
            float bas = sol, haut = sol;
            var points = new List<Vector3>();
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    points.Add(p + rotation * new Vector3(i * DemiEnclos.x, 0f, j * DemiEnclos.z));
            points.Add(p + rotation * new Vector3(0f, 0f, -DemiEnclos.z - 8f));   // là où le van recule
            foreach (var q in points)
            {
                float h = TerrainJeu.Sol(q, sol);
                bas = Mathf.Min(bas, h);
                haut = Mathf.Max(haut, h);
            }
            if (haut - bas > 1f) return false;
            sol = (bas + haut) / 2f;
            foreach (var q in points)
            {
                if (Paturage.Contenant(q)) return false;
                if (reseau && reseau.PlusProche(q, out int t, out float d, out _, out _) && q != points[points.Count - 1]
                    && d < reseau.troncons[t].demiChaussee + 2f) return false;
            }
            // rien de solide dans l'enclos ni devant lui (le terrain et les bêtes ne comptent pas)
            if (Bloque(new Vector3(p.x, sol + DemiEnclos.y + 0.3f, p.z), DemiEnclos, rotation)) return false;
            Vector3 devant = p + rotation * new Vector3(0f, 0f, -DemiEnclos.z - 4.5f);
            if (Bloque(new Vector3(devant.x, sol + 1.4f, devant.z), new Vector3(1.8f, 1.1f, 4f), rotation)) return false;
            return true;
        }

        static readonly Collider[] touches = new Collider[32];

        static bool Bloque(Vector3 centre, Vector3 demi, Quaternion rotation)
        {
            int n = Physics.OverlapBoxNonAlloc(centre, demi, touches, rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = touches[i];
                if (!c || c is TerrainCollider || c.GetComponentInParent<Animal>() || c.GetComponentInParent<Joueur>()) continue;
                return true;
            }
            return false;
        }

        static Vector3 Plat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        // Du ranch du joueur (le centre de sa zone ; sinon le joueur) au lieu du client, à vol d'oiseau (m) ; -1 : lieu introuvable.
        public static float DistanceDuRanch(ReglagesRanch.ClientBetes c)
        {
            var lieu = Lieu(c);
            if (!lieu) return -1f;
            // (2026-12-07) une scène d'essai : la distance que ce lieu compte (DistanceSimulee)
            if (DistanceSimulee.De(lieu, out float simulee)) return simulee;
            var ranch = ZoneRanch.DuJoueur();
            Vector3 depuis = ranch ? ranch.transform.position : Joueur.Actuel ? Joueur.Actuel.transform.position : Vector3.zero;
            return Plat(lieu.position - depuis).magnitude;
        }

        bool Occupe(string client) => etat.commandes.Exists(c => c.client == client);

        static float Par(float[] valeurs, int etoiles, float sinon) =>
            valeurs != null && valeurs.Length >= etoiles && etoiles >= 1 ? valeurs[etoiles - 1] : sinon;

        // Le TROUPEAU du joueur (2026-12-10) : ses bovins (veaux compris), posés ou en attente au stock d'une de ses propriétés.
        public static int TroupeauDuJoueur()
        {
            int n = 0;
            foreach (var b in Bovin.Toutes) if (b && b.AuJoueur) n++;
            foreach (var zone in ZoneRanch.DuJoueurToutes()) if (zone) n += zone.BetesEnAttente.Count;
            return n;
        }

        // Combien de bêtes demande une mission de ce niveau pour ce troupeau (2026-12-10, tableau validé par Benjamin : 2 bêtes → 1 / 2 / 3 ;
        // 5 → 2 / 3-4 / 5-6 ; 10 → 3 / 6-7 / 10-11 ; 20 → 7 / 13 / 20-22) : tiré entre la part du troupeau (arrondie en dessous) et cette
        // part + « un peu plus » (arrondie au-dessus) ; au moins 1.
        public static int QuantitePourTroupeau(int troupeau, int etoiles)
        {
            var r = ReglagesRanch.Charges;
            float part = Par(r ? r.partTroupeauParEtoiles : null, etoiles, etoiles / 3f) * Mathf.Max(0, troupeau);
            float enPlus = Par(r ? r.enPlusTroupeauParEtoiles : null, etoiles, etoiles >= 3 ? 0.1f : 0f);
            int bas = Mathf.Max(1, Mathf.FloorToInt(part + 0.001f));
            int haut = Mathf.Max(bas, Mathf.CeilToInt(part * (1f + enPlus) - 0.001f));
            if (etoiles >= 3 && troupeau > 0) haut = Mathf.Max(haut, bas + 1);   // la 3★ : « ou un peu plus » même pour un petit troupeau
            return Random.Range(bas, haut + 1);
        }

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
                    float delai = c.delai > 0f ? c.delai : 10f;
                    c.echeance = c.offreJusqua - Reglages.heuresPourAccepterBetes + delai;
                    c.offreJusqua = Mathf.Min(c.offreJusqua, c.echeance - CommandesOeufs.HeuresTrajet(c.distance));
                }
                if (!c.acceptee && maintenant >= c.offreJusqua)
                {
                    Noter($"offre {c.Etoiles}★ de {c.client} ({c.quantite} {NomBetes(Demande(c), c.quantite)}) pas acceptée à temps : elle s'en va");
                    etat.commandes.RemoveAt(i);
                    PlusDOffre(c.Etoiles, c.Palier);
                }
                else if (c.acceptee && maintenant >= c.echeance) Rater(c);
            }
            // les commandes acceptées : leur enclos et leur objectif (au chargement aussi)
            foreach (var c in new List<Commande>(etat.commandes))
                if (c.acceptee) { Suivre(c); MettreAJourObjectif(c); }

            // (2026-12-07, Benjamin : « dès le pâturage acheté ; comme ça, on annonce au joueur qu'il pourra vendre des bêtes ») : pas de
            // commande de bêtes tant que le joueur n'a pas acheté de pâturage ; au premier, les acheteurs écrivent (Ouvrir)
            if (!etat.ouvertes)
            {
                if (etat.commandes.RemoveAll(c => !c.acceptee) > 0) Noter("pas de pâturage acheté : les offres qui attendaient s'en vont");
                if (!PaturageAchete()) return;
                Ouvrir("premier pâturage acheté");
            }
            VoirNouveauxClients();
            // une nouvelle offre de chaque niveau ?
            var r = Reglages;
            if (temps.HeureFigee || temps.Heure < r.heuresCommandes.x || temps.Heure >= r.heuresCommandes.y) return;
            if (!clientsNotes) NoterClients();
            // (2026-12-08, PaliersMissions) une offre de chaque niveau POUR CHAQUE PALIER ATTEINT ET COCHÉ ; pas de 1★ à partir de Quelqu'un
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
            if (n > 0) instance.Noter($"palier {Renommee.NomPalier(palier)} coupé : {n} offre(s) de bêtes s'en vont");
        }

        // (l'essai : TOUT LANCER) une offre de chaque niveau du palier du joueur tout de suite, s'il n'y en a pas déjà une ; rend ce qui
        // s'est passé.
        public static string OffresDeChaqueNiveau()
        {
            if (!instance) return "pas de commandes de bêtes dans cette scène";
            if (!instance.etat.ouvertes) return "fermées : pas de pâturage acheté";
            var faits = new List<string>();
            int palier = PaliersMissions.DuJoueur;
            for (int n = 1; n <= 3; n++)
            {
                int niveau = n;
                if (instance.etat.commandes.Exists(x => !x.acceptee && x.Etoiles == niveau && x.Palier == palier)) { faits.Add($"{n}★ déjà là"); continue; }
                string refus = instance.Proposer(null, n, palier);
                faits.Add(refus == null ? $"{n}★ proposée" : $"{n}★ : {refus}");
            }
            return string.Join(" ; ", faits);
        }

        void PlusDOffre(int etoiles, int palier)
        {
            AssurerProchaines();
            var r = Reglages;
            int case_ = Mathf.Clamp(palier, 0, PaliersMissions.Nombre - 1) * 3 + Mathf.Clamp(etoiles, 1, 3) - 1;
            etat.prochaineParPalier[case_] = Maintenant + (r ? r.heuresEntreCommandesBetes : 2f);
        }

        // Une fois par partie, dans le journal : chaque client, sa distance, son enclos, ses demandes.
        bool clientsNotes;
        void NoterClients()
        {
            clientsNotes = true;
            var r = Reglages;
            float renommee = Renommee.ValeurDe(null);
            var lignes = new List<string>();
            foreach (var c in r.clientsBetes)
            {
                if (c == null) continue;
                float d = DistanceDuRanch(c);
                var niveaux = new List<string>();
                if (c.demandes != null) foreach (var dm in c.demandes) if (dm != null) niveaux.Add($"{dm.etoiles}★ {dm.nomPlusieurs}");
                lignes.Add(d < 0f ? $"{c.nom} : LIEU « {c.lieu} » INTROUVABLE" : $"{c.nom} : {d:0} m ({string.Join(", ", niveaux)})" +
                                                                         $"{(renommee < c.renommeeRequise ? $" (renommée {c.renommeeRequise:0} pas encore)" : "")}" +
                                                                         $"{(!string.IsNullOrEmpty(c.permisRequis) && !BureauDuComte.A(c.permisRequis) ? " (permis manquant)" : "")}");
            }
            Noter($"CLIENTS (renommée {renommee:0}) : {string.Join(" ; ", lignes)}");
        }

        // ───── UN NOUVEAU CLIENT T'ÉCRIT (2026-12-07, comme les œufs : CommandesOeufs.VoirNouveauxClients) : un client qui s'ouvre (renommée,
        // permis, son lieu et quelqu'un pour acheter) écrit au téléphone ; sa première offre passe avant les autres. ─────
        void VoirNouveauxClients()
        {
            var r = Reglages;
            if (r.clientsBetes == null) return;
            float renommee = Renommee.ValeurDe(null);
            foreach (var c in r.clientsBetes)
            {
                if (c == null || etat.connus.Contains(c.nom)) continue;
                if (renommee < c.renommeeRequise || (!string.IsNullOrEmpty(c.permisRequis) && !BureauDuComte.A(c.permisRequis))) continue;
                etat.connus.Add(c.nom);
                if (!etat.connusFaits) continue;
                if (!Lieu(c) || !PeutAcheter(c)) { Noter($"{c.nom} s'ouvre, mais pas de lieu ou personne pour acheter : il n'écrit pas"); continue; }
                if (!etat.nouveaux.Contains(c.nom)) etat.nouveaux.Add(c.nom);
                TelephoneJoueur.Recevoir(PrefixeNouveau + c.nom);
                Noter($"NOUVEAU CLIENT : {c.nom} écrit (renommée {renommee:0}) ; sa première offre passe avant les autres");
            }
            etat.connusFaits = true;
        }

        // ───── L'OUVERTURE : LE PREMIER PÂTURAGE ACHETÉ (2026-12-07) ─────

        // Un pâturage acheté à l'agence : posé, ou en attente au PC (pas un pâturage de départ de la scène).
        public static bool PaturageAchete()
        {
            foreach (var p in Paturage.Tous) if (p && p.Achete) return true;
            foreach (var zone in ZoneRanch.Toutes) if (zone && zone.TerrainsEnAttente.Count > 0) return true;
            return false;
        }

        public static bool Ouvertes => instance && instance.etat.ouvertes;

        // Les commandes de bêtes s'ouvrent : chaque acheteur déjà ouvert au joueur (renommée, permis, son lieu, quelqu'un pour acheter)
        // l'écrit au téléphone et sa première offre passe avant les autres ; ceux qui s'ouvriront plus tard écriront le message habituel.
        void Ouvrir(string pourquoi)
        {
            etat.ouvertes = true;
            var r = Reglages;
            float renommee = Renommee.ValeurDe(null);
            var ecrivent = new List<string>();
            if (r && r.clientsBetes != null)
                foreach (var c in r.clientsBetes)
                {
                    if (c == null || etat.connus.Contains(c.nom)) continue;
                    if (renommee < c.renommeeRequise || (!string.IsNullOrEmpty(c.permisRequis) && !BureauDuComte.A(c.permisRequis))) continue;
                    if (!Lieu(c) || !PeutAcheter(c)) continue;
                    etat.connus.Add(c.nom);
                    if (!etat.nouveaux.Contains(c.nom)) etat.nouveaux.Add(c.nom);
                    TelephoneJoueur.Recevoir(PrefixeTerres + c.nom);
                    ecrivent.Add(c.nom);
                }
            etat.connusFaits = true;
            etat.prochaineParPalier = new float[0];
            Noter($"COMMANDES DE BÊTES OUVERTES ({pourquoi}) : {(ecrivent.Count > 0 ? string.Join(", ", ecrivent) + " écrivent" : "personne n'écrit")}");
        }

        // L'essai de la progression : comme si le joueur venait d'acheter un pâturage (ouvrir), ou pas encore (fermer).
        public static void OuvrirPourEssai(string pourquoi) { if (instance && !instance.etat.ouvertes) instance.Ouvrir(pourquoi); }
        public static void FermerPourEssai()
        {
            if (!instance) return;
            instance.etat.ouvertes = false;
            instance.etat.connus.Clear();
            instance.etat.nouveaux.Clear();
            instance.etat.connusFaits = false;
            instance.Noter("essai : commandes de bêtes fermées (comme sans pâturage)");
        }

        // Une offre (quiForce : ce client, sans renommée ni permis : debug ; etoiles : ce niveau, 0 : au hasard ; palier : celui de la
        // mission, -1 : celui du joueur). Null : faite ; sinon pourquoi non.
        string Proposer(string quiForce, int etoiles = 0, int palier = -1)
        {
            var r = Reglages;
            if (palier < 0) palier = PaliersMissions.DuJoueur;
            float renommee = Renommee.ValeurDe(null);
            int voulu = etoiles > 0 ? etoiles : Random.Range(1, 4);
            var possibles = new List<(ReglagesRanch.ClientBetes client, int demande)>();
            foreach (var c in r.clientsBetes)
            {
                if (c == null || c.demandes == null) continue;
                if (quiForce != null && c.nom != quiForce) continue;
                if (quiForce == null && renommee < c.renommeeRequise) continue;
                if (quiForce == null && !string.IsNullOrEmpty(c.permisRequis) && !BureauDuComte.A(c.permisRequis)) continue;
                // il faut quelqu'un pour acheter à son lieu (le boucher, l'abattoir ; un ranch : son éleveur, posé avec l'enclos)
                if (Occupe(c.nom) || !Lieu(c) || !PeutAcheter(c)) continue;
                for (int i = 0; i < c.demandes.Length; i++)
                    if (c.demandes[i] != null && (quiForce != null && etoiles == 0 || c.demandes[i].etoiles == voulu)) possibles.Add((c, i));
            }
            if (possibles.Count == 0) return $"aucun client libre avec une demande {voulu}★";
            // (2026-12-07) un NOUVEAU client d'abord (il vient d'écrire)
            var nouveaux = quiForce == null ? possibles.FindAll(x => etat.nouveaux.Contains(x.client.nom)) : possibles;
            if (nouveaux.Count == 0) nouveaux = possibles;
            var (client, index) = nouveaux[Random.Range(0, nouveaux.Count)];
            etat.nouveaux.Remove(client.nom);
            var d = client.demandes[index];
            int niveau = Mathf.Clamp(d.etoiles, 1, 3);
            float distance = DistanceDuRanch(client);
            float trajet = CommandesOeufs.HeuresTrajet(distance);
            float delai = Par(r.heuresPreparationBetesParEtoiles, niveau, 8f) + trajet * Par(r.margeTrajetBetesParEtoiles, niveau, 4f);
            delai = Mathf.Max(2f, Mathf.Round(delai * 2f) / 2f);
            // (2026-12-10, Benjamin : « les missions s'adaptent à ce que le joueur a ») le nombre de bêtes vient de son troupeau et des
            // étoiles ; le prix d'une bête × le multiplicateur de prix du palier de la mission (Docs/VentesParPalier.md)
            int troupeau = TroupeauDuJoueur();
            int quantite = QuantitePourTroupeau(troupeau, niveau);
            int prix = Mathf.RoundToInt(r.PrixAuPalier((float)d.prixParBete, palier) * (1f + r.bonusPrixParKmBetes * distance / 1000f) / 10f) * 10;
            var commande = new Commande
            {
                id = etat.prochainId++,
                client = client.nom,
                demande = index,
                quantite = quantite,
                prixParBete = prix,
                // (2026-12-10, Benjamin : « il faut une heure fixe ») l'heure de livraison est FIXÉE dès l'offre (maintenant + le délai) :
                // accepter tard laisse moins de temps ; l'offre s'en va quand il ne reste plus le temps du trajet
                echeance = Maintenant + delai,
                offreJusqua = Mathf.Max(Maintenant + 0.25f, Mathf.Min(Maintenant + r.heuresPourAccepterBetes, Maintenant + delai - trajet)),
                etoiles = niveau,
                distance = distance,
                delai = delai,
                palier = palier,
            };
            etat.commandes.Add(commande);
            NouvelleOffre = true;
            TelephoneJoueur.Sonner();
            Noter($"OFFRE {Renommee.NomPalier(palier)} {niveau}★ de {client.nom} : {quantite} {d.nomPlusieurs} (troupeau : {troupeau}) ({Exigences(d)}) en {delai:0.#} h (trajet {trajet:0.##} h, {distance:0} m), " +
                  $"à {prix} $ la bête (total {commande.Total} $), à livrer avant {Temps.FormatHeure(commande.echeance % 24f)}, à accepter avant {Temps.FormatHeure(commande.offreJusqua % 24f)}");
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
            if (c.echeance <= 0f) c.echeance = instance.Maintenant + (c.delai > 0f ? c.delai : 10f);   // (offre d'une ancienne partie : pas encore d'heure fixée)
            instance.Noter($"ACCEPTÉE : {c.client}, {c.quantite} {NomBetes(Demande(c), c.quantite)} avant {Temps.FormatHeure(c.echeance % 24f)} (jour {Mathf.FloorToInt(c.echeance / 24f)})");
            instance.Suivre(c);
        }

        public static void Refuser(int id)
        {
            if (!instance) return;
            var c = instance.etat.commandes.Find(x => x.id == id);
            if (c == null || c.acceptee) return;
            instance.etat.commandes.Remove(c);
            instance.PlusDOffre(c.Etoiles, c.Palier);
            instance.Noter($"refusée : {c.Etoiles}★ {c.client} ({c.quantite} {NomBetes(Demande(c), c.quantite)})");
        }

        // « 14:00 », ou « le lendemain à 14:00 » (la carte du téléphone, l'objectif : « avant … »).
        public static string Avant(float echeance)
        {
            int jour = Temps.JourActuel;
            string heure = Temps.FormatHeure(echeance % 24f);
            return Mathf.FloorToInt(echeance / 24f) > jour ? string.Format(Langue.T("le lendemain à {0}"), heure) : heure;
        }

        // ───── La livraison ─────

        static string CleObjectif(Commande c) => $"commande_betes_{c.id}";

        // (2026-12-10, Benjamin : « dans l'objectif à l'écran, pas ailleurs ») + combien de ses bêtes conviennent / combien il en reste
        // (2026-12-10, Benjamin : « la grosse ligne, c'est énorme, trop d'informations » ; choisi : « court + petite ligne grise ») la
        // phrase courte (« Livrer 0/1 taureau adulte : Le ranch du fleuve, avant 04:26 ») ; ce que la bête doit avoir va dans le détail
        // (DetailObjectif : « 24 mois et plus · santé 80+ · qualité 70+ »), une petite ligne grise dessous.
        static string TexteObjectif(Commande c) =>
            string.Format(Langue.T("Livrer {4}/{0} {1} : {2}"), c.Reste, NomBetes(Demande(c), c.Reste), Langue.T(c.client),
                          Temps.FormatHeure(c.echeance % 24f), BetesQuiConviennent(c));

        static string DetailObjectif(Commande c) => ExigencesCourtes(Demande(c));

        // L'objectif suit ce compte (chaque seconde) : refait seulement quand son texte change.
        readonly Dictionary<int, string> textesObjectifs = new Dictionary<int, string>();
        void MettreAJourObjectif(Commande c)
        {
            if (!suivies.Contains(c.id) || c.Reste <= 0) return;
            string texte = TexteObjectif(c);
            if (textesObjectifs.TryGetValue(c.id, out var avant) && avant == texte) return;
            textesObjectifs[c.id] = texte;
            Objectifs.Ajouter(CleObjectif(c), texte, DetailObjectif(c), c.echeance);
        }

        readonly HashSet<int> suivies = new HashSet<int>();

        // Une commande acceptée : son enclos et son objectif (une fois). Rien n'est compté dans l'enclos (2026-12-07, Benjamin : « il faut que
        // j'aille voir le vendeur ») : on parle à l'acheteur, et la vente dans son menu, à la colonne « Commande », compte (Vendue).
        void Suivre(Commande c)
        {
            var client = Client(c.client);
            var enclos = EnclosDe(client, out string comment);
            if (!suivies.Contains(c.id))
            {
                suivies.Add(c.id);
                Objectifs.Ajouter(CleObjectif(c), TexteObjectif(c), DetailObjectif(c), c.echeance);
                if (enclos) Objectifs.Placer(CleObjectif(c), enclos.transform);
                Noter(enclos ? $"{c.client} : livrer dans « {enclos.name} » ({comment}) à ({enclos.transform.position.x:0},{enclos.transform.position.z:0})"
                             : $"{c.client} : PAS D'ENCLOS ({comment})");
            }
        }

        // ───── La vente chez l'acheteur : la colonne « Commande » de son menu (Acheteur.LesPaliers) ─────

        // L'acheteur du client : son éleveur posé à l'enclos (un ranch), sinon celui de son lieu (le boucher, l'abattoir). Null : aucun (encore).
        public static Acheteur AcheteurDe(ReglagesRanch.ClientBetes c)
        {
            if (c == null) return null;
            if (eleveurs.TryGetValue(c.nom, out var e) && e) return e;
            var lieu = Lieu(c);
            return lieu ? lieu.GetComponent<Acheteur>() : null;
        }

        // Quelqu'un achètera chez lui : un acheteur à son lieu, ou un éleveur (posé avec l'enclos à l'acceptation). Sinon : pas d'offre.
        public static bool PeutAcheter(ReglagesRanch.ClientBetes c) => c != null && (c.eleveur || AcheteurDe(c));

        // ───── L'éleveur d'un ranch (2026-12-07, Benjamin : « un éleveur à l'enclos ») : posé avec l'enclos de livraison, à côté de lui,
        // près de la barrière (côté -Z local, là où le van recule), tourné vers elle ; le même pour toute la session. ─────
        static readonly Dictionary<string, EleveurAcheteur> eleveurs = new Dictionary<string, EleveurAcheteur>();

        static void PoserEleveur(ReglagesRanch.ClientBetes c, EnclosVente enclos)
        {
            if (c == null || !c.eleveur || !enclos) return;
            if (eleveurs.TryGetValue(c.nom, out var deja) && deja) return;
            var t = enclos.transform;
            Vector3 p = t.position + t.rotation * new Vector3(DemiEnclos.x + 1.3f, 0f, -DemiEnclos.z + 0.8f);
            p.y = TerrainJeu.Sol(p, p.y);
            Vector3 regard = Plat(-t.forward);
            var objet = Instantiate(c.eleveur, p, Quaternion.LookRotation(regard.sqrMagnitude > 0.01f ? regard.normalized : Vector3.forward));
            objet.name = $"{c.eleveur.name} ({c.nom})";
            var e = objet.GetComponentInChildren<EleveurAcheteur>();
            if (!e) { Destroy(objet); NoterJournal($"l'éleveur de {c.nom} ({c.eleveur.name}) n'a pas d'EleveurAcheteur : pas posé"); return; }
            e.Client = c.nom;
            eleveurs[c.nom] = e;
            NoterJournal($"éleveur de {c.nom} posé à l'enclos en ({p.x:0},{p.y:0.0},{p.z:0})");
        }

        // La colonne « Commande » : ce que demande une commande acceptée (la même par commande, tant qu'elle court).
        public class PalierCommande : Boucher.Palier
        {
            public readonly int id;
            public PalierCommande(int id) : base("Commande", 0f, 0f, Vector2.zero, NiveauElevage.Mauvais, 1f) { this.id = id; }

            public Commande LaCommande
            {
                get
                {
                    if (!instance) return null;
                    foreach (var c in instance.etat.commandes) if (c.id == id) return c;
                    return null;
                }
            }

            ReglagesRanch.DemandeBetes D => Demande(LaCommande);
            public int Prix => LaCommande?.prixParBete ?? 0;
            public bool SanteOk(Bovin b) { var d = D; return d != null && b.Sante >= d.santeMin; }
            public bool PoidsOk(Bovin b) { var d = D; return d != null && b.Poids >= d.poidsMin; }
            public bool QualiteOk(Bovin b) { var d = D; return d != null && b.Qualite >= d.qualiteMin; }
            // l'âge, et le sexe s'il en demande un (la même case : le tableau n'a que quatre lignes)
            public bool AgeOk(Bovin b)
            {
                var d = D;
                if (d == null) return false;
                if (d.sexe == ReglagesRanch.SexeDemande.Male && b.SexeBete != Bovin.Sexe.Taureau) return false;
                if (d.sexe == ReglagesRanch.SexeDemande.Femelle && b.SexeBete != Bovin.Sexe.Vache) return false;
                return b.AgeMois >= d.ageMois.x && b.AgeMois <= d.ageMois.y;
            }
            public bool Atteint(Bovin b)
            {
                var c = LaCommande;
                return b && c != null && c.acceptee && c.Reste > 0 && Refus(b, Demande(c)) == null;
            }

            // Ce qu'elle demande, case par case (0 santé, 1 poids, 2 âge, 3 qualité), déjà traduit (le menu repasse par Langue.T : sans effet).
            public string Texte(int critere)
            {
                var d = D;
                if (d == null) return "—";
                switch (critere)
                {
                    case 0: return d.santeMin > 0f ? $"≥ {d.santeMin:0}" : Langue.T("Toute santé");
                    case 1: return d.poidsMin > 0f ? $"≥ {d.poidsMin:0} kg" : Langue.T("Tout poids");
                    case 2:
                        string age = d.ageMois.y < 999f ? string.Format(Langue.T("{0} à {1} mois"), d.ageMois.x.ToString("0"), d.ageMois.y.ToString("0"))
                            : d.ageMois.x > 0f ? string.Format(Langue.T("{0} mois et plus"), d.ageMois.x.ToString("0")) : Langue.T("Tout âge");
                        return d.sexe == ReglagesRanch.SexeDemande.Male ? $"{Langue.T("Mâle")} · {age}"
                            : d.sexe == ReglagesRanch.SexeDemande.Femelle ? $"{Langue.T("Femelle")} · {age}" : age;
                    default: return d.qualiteMin > 0f ? $"≥ {d.qualiteMin:0}" : Langue.T("Toute qualité");
                }
            }
        }

        static readonly Dictionary<int, PalierCommande> paliersCommande = new Dictionary<int, PalierCommande>();

        // La commande acceptée, pas finie, chez cet acheteur (sa colonne dans son menu). Null : aucune.
        public static PalierCommande PalierPour(Acheteur a)
        {
            if (!instance || !a) return null;
            foreach (var c in instance.etat.commandes)
            {
                if (!c.acceptee || c.Reste <= 0) continue;
                if (AcheteurDe(Client(c.client)) != a) continue;
                if (!paliersCommande.TryGetValue(c.id, out var p)) paliersCommande[c.id] = p = new PalierCommande(c.id);
                return p;
            }
            return null;
        }

        // Une bête vendue à la colonne « Commande » (Acheteur.Vendre l'a payée au prix de la commande) : elle compte.
        public static void Vendue(PalierCommande p, Bovin b, int prix)
        {
            var c = p != null ? p.LaCommande : null;
            if (!instance || c == null) return;
            c.livrees++;
            instance.Noter($"vendue pour la commande : {b.Nom} ({(b.SexeBete == Bovin.Sexe.Taureau ? "mâle" : "femelle")}, {b.AgeMois:0.0} mois, santé {b.Sante:0}, " +
                           $"{b.Poids:0} kg, qualité {b.Qualite:0}) à {c.client}, {prix} $ ({c.livrees}/{c.quantite})");
            if (c.Reste <= 0) instance.Reussir(c);
            else Objectifs.Ajouter(CleObjectif(c), TexteObjectif(c), DetailObjectif(c), c.echeance);
        }

        // Toutes vendues avant l'heure (chacune déjà payée à sa vente) : la renommée.
        void Reussir(Commande c)
        {
            var mains = Joueur.Actuel ? Joueur.Actuel.GetComponent<Mains>() : null;
            if (mains && mains.Inventaire) mains.Inventaire.Annoncer(string.Format(Langue.T("Commande livrée : {0}"), Langue.T(c.client)));
            // (2026-12-10) plus de renommée à chaque mission : elle compte dans le paquet (Renommee.MissionReussie)
            float gain = Renommee.MissionReussie(null);
            etat.reussies++;
            Objectifs.Cocher(CleObjectif(c));
            Finir(c);
            Noter($"RÉUSSIE : {c.client}, {c.Total} $ en tout, {(gain > 0f ? $"paquet rempli : renommée +{gain:0.#}" : $"paquet {Renommee.Paquet(null)}")}, mission {c.Etoiles}★");
        }

        void Rater(Commande c)
        {
            var r = Reglages;
            int paye = c.livrees * c.prixParBete;   // déjà payées, à chaque vente
            Renommee.Changer(null, -(r ? r.renommeeCommandeBetesRatee : 2f));
            etat.ratees++;
            Objectifs.Echouer(CleObjectif(c), string.Format(Langue.T("Commande ratée : {0}"), Langue.T(c.client)));
            Finir(c);
            Noter($"RATÉE : {c.client}, {c.livrees}/{c.quantite} livrées ({paye} $ payés), renommée −{(r ? r.renommeeCommandeBetesRatee : 2f):0.#}, mission {c.Etoiles}★");
        }

        void Finir(Commande c)
        {
            etat.commandes.Remove(c);
            suivies.Remove(c.id);
            paliersCommande.Remove(c.id);
        }

        // ───── La sauvegarde ─────

        // (2026-12-07, l'essai de la progression : EssaiProgression) les offres pas encore acceptées partent, et une de chaque niveau revient
        // tout de suite (à la seconde suivante, entre les heures des commandes) : celles de la renommée du moment.
        public static void RefaireLesOffres()
        {
            if (!instance) return;
            instance.etat.commandes.RemoveAll(c => !c.acceptee);
            instance.etat.prochaineParPalier = new float[0];
            instance.clientsNotes = false;
            instance.Noter("offres refaites (essai de la progression)");
        }

        public static string Sauver() => instance ? JsonUtility.ToJson(instance.etat) : null;

        public static void Restaurer(string json)
        {
            if (!instance || string.IsNullOrEmpty(json)) return;
            instance.etat = JsonUtility.FromJson<Etat>(json) ?? new Etat();
            instance.suivies.Clear();
            // (les enclos et les objectifs reviennent à la prochaine seconde : Update)
        }

        // ───── [F8] > Commandes (en bas) ─────

        // Les lignes des clients, recalculées une fois par seconde (le [F8] ramait : voir Lieu).
        static readonly List<(ReglagesRanch.ClientBetes c, string texte, bool lieu)> lignesClients = new List<(ReglagesRanch.ClientBetes, string, bool)>();
        static float prochainesLignes;

        // ───── [F8] > Vendre (réorganisé le 2026-12-08, Benjamin : « beaucoup trop de boutons, pas lisible ») ─────

        // Les missions de bêtes : fermées (pas de pâturage) : un bouton les ouvre ; faire venir une offre ; celles en cours (accepter,
        // heure passée, me donner les bêtes).
        public static void DessinerMissions()
        {
            if (!instance) { GUILayout.Label("Pas de commandes de bêtes dans cette scène (la carte principale seulement)."); return; }
            GUILayout.BeginHorizontal();
            DebugJeu.SousTitre($"BÊTES   ·   réussies {instance.etat.reussies}, ratées {instance.etat.ratees}{(Ouvertes ? "" : "   ·   FERMÉES : pas de pâturage acheté")}");
            if (!Ouvertes && GUILayout.Button("Comme si j'achetais un pâturage", GUILayout.Width(230f)))
            {
                OuvrirPourEssai("debug : « Comme si j'achetais un pâturage »");
                DebugJeu.MarquerUtilise("commandes de bêtes ouvertes");
            }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("   Faire venir une offre :", GUILayout.Width(170f));
            for (int n = 1; n <= 3; n++)
                if (GUILayout.Button($"{n}★", GUILayout.Width(50f))) ProposerDebug(null, n);
            GUILayout.EndHorizontal();
            if (instance.etat.commandes.Count == 0) DebugJeu.Note("   aucune offre ni commande");
            foreach (var c in new List<Commande>(instance.etat.commandes))
            {
                var dm = Demande(c);
                GUILayout.BeginHorizontal();
                GUILayout.Label($"   {Renommee.NomPalier(c.Palier)} {c.Etoiles}★ {c.client} : {c.livrees}/{c.quantite} {(dm != null ? dm.nomPlusieurs : "?")} ({Exigences(dm)}), {c.prixParBete * c.quantite} $ — " +
                                (c.acceptee ? $"à livrer avant {Temps.FormatHeure(c.echeance % 24f)}" : $"offre jusqu'à {Temps.FormatHeure(c.offreJusqua % 24f)}"));
                if (!c.acceptee && GUILayout.Button("Accepter", GUILayout.Width(100f))) Accepter(c.id);
                if (c.acceptee)
                {
                    if (GUILayout.Button("Me donner les bêtes", GUILayout.Width(150f)))
                    {
                        string refus = DonnerBetes(c);
                        if (refus != null) Debug.Log($"Ranch : commandes de bêtes : {refus}");
                    }
                    if (GUILayout.Button("Heure passée", GUILayout.Width(100f))) instance.Rater(c);
                }
                GUILayout.EndHorizontal();
            }
        }

        public static bool ProposerDebug(string client, int etoiles)
        {
            if (!instance) return false;
            string refus = instance.Proposer(client, etoiles);
            if (refus != null) Debug.Log($"Ranch : commandes de bêtes : pas d'offre : {refus}");
            return refus == null;
        }

        // Le détail technique de chaque acheteur (distance, éleveur, enclos de livraison) et une offre de lui.
        public static void DessinerClients()
        {
            if (!instance) return;
            var r = Reglages;
            float renommee = Renommee.ValeurDe(null);
            DebugJeu.SousTitre("BÊTES : chaque acheteur (où il est, son enclos)");
            if (Event.current.type == EventType.Layout && Time.unscaledTime >= prochainesLignes)
            {
                prochainesLignes = Time.unscaledTime + 1f;
                lignesClients.Clear();
                if (r && r.clientsBetes != null)
                    foreach (var c in r.clientsBetes)
                    {
                        if (c == null) continue;
                        float d = DistanceDuRanch(c);
                        enclosDesClients.TryGetValue(c.nom, out var e);
                        lignesClients.Add((c, $"   {c.nom} : {(d < 0f ? $"LIEU « {c.lieu} » INTROUVABLE" : $"{d:0} m du ranch")}{(d >= 0f && !PeutAcheter(c) ? ", PERSONNE POUR ACHETER (pas d'offre)" : "")}{(eleveurs.TryGetValue(c.nom, out var el) && el ? $", éleveur en ({el.transform.position.x:0},{el.transform.position.z:0})" : "")}, renommée {c.renommeeRequise:0} " +
                                              $"{(renommee >= c.renommeeRequise ? "(ok)" : "(pas encore)")}{(e ? $", enclos en ({e.transform.position.x:0},{e.transform.position.z:0})" : "")}", d >= 0f));
                    }
            }
            foreach (var (c, texte, lieu) in lignesClients)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(texte);
                    if (lieu && GUILayout.Button("Offre de lui", GUILayout.Width(100f))) ProposerDebug(c.nom, 0);
                    if (lieu && GUILayout.Button("Enclos", GUILayout.Width(70f)))
                    {
                        var enclos = EnclosDe(c, out string comment);
                        Debug.Log($"Ranch : commandes de bêtes : enclos de {c.nom} : {(enclos ? enclos.name : "aucun")} ({comment})", enclos);
                    }
                    GUILayout.EndHorizontal();
                }
        }

        // ───── [F8] « Me donner les bêtes » (2026-12-07, Benjamin : « j'ai que des œufs, j'ai pas de bêtes ») ─────
        // Celles qui restent à livrer pour cette commande, créées à droite de John comme au marché (PreparerAchat : au joueur, au licol),
        // réglées pour convenir à la demande (sexe, âge, santé, poids, qualité), puis laissées là : [E] « Faire suivre ». La sauvegarde est
        // bloquée jusqu'à la fin du Play (des bêtes données par le debug).
        public static string DonnerBetes(Commande c)
        {
            var d = Demande(c);
            var r = Reglages;
            if (d == null) return "demande introuvable";
            if (!r || !r.modeleBovin) return "pas de modèle de bovin (Réglages > Modele Bovin)";
            var mains = FindAnyObjectByType<Mains>();
            if (!mains) return "pas de joueur";
            if (mains.BeteMenee) return $"tu mènes déjà {mains.BeteMenee.Nom} : lâche-la d'abord";
            int n = Mathf.Max(1, c.quantite - c.livrees);
            DebugJeu.MarquerUtilise($"{n} bête(s) pour la commande de {c.client}");
            instance.StartCoroutine(instance.CreerBetes(c.client, d, n, mains));
            return null;
        }

        System.Collections.IEnumerator CreerBetes(string client, ReglagesRanch.DemandeBetes d, int n, Mains mains)
        {
            var r = Reglages;
            var sexe = d.sexe == ReglagesRanch.SexeDemande.Male ? Bovin.Sexe.Taureau : Bovin.Sexe.Vache;
            float mois = d.ageMois.y < 200f ? (d.ageMois.x + d.ageMois.y) / 2f : Mathf.Max(d.ageMois.x + 2f, 24f);
            float poids = Mathf.Max(d.poidsMin + 20f, mois < 12f ? 250f : 520f);
            float sante = Mathf.Min(100f, Mathf.Max(d.santeMin + 5f, 85f));
            float qualite = Mathf.Min(100f, Mathf.Max(d.qualiteMin + 5f, 65f));
            var modele = r.modeleBovin.ModelePour(sexe);
            if (!modele) modele = r.modeleBovin;
            for (int i = 0; i < n; i++)
            {
                if (!mains || mains.BeteMenee) yield break;
                var j = mains.transform;
                Vector3 p = j.position + Plat(j.right).normalized * (3f + i * 3.2f);
                p.y = TerrainJeu.Sol(p, p.y) + 0.05f;
                var b = Instantiate(modele, p, Quaternion.LookRotation(Plat(j.forward).sqrMagnitude > 0.01f ? Plat(j.forward) : Vector3.forward));
                b.PreparerAchat(sexe, false, mains);
                // son Start remet ses valeurs de départ : on règle après
                for (int k = 0; k < 3; k++) yield return null;
                if (!b) continue;
                Poser(b, typeof(Bovin), "sante", sante);
                Poser(b, typeof(Bovin), "poids", poids);
                Poser(b, typeof(Bovin), "ageMinutes", mois * r.secondesParMois / 60f);
                Poser(b, typeof(Animal), "cumulJauges", qualite * 100000f);
                Poser(b, typeof(Animal), "minutesSuivies", 100000f);
                Poser(b, typeof(Animal), "cumulNoteNourriture", 0f);
                Poser(b, typeof(Animal), "unitesMangees", 0f);
                if (mains.BeteMenee == b) b.Lacher();
                string refus = Refus(b, d);
                Noter($"debug : {b.Nom} donnée pour {client} ({b.AgeMois:0.0} mois, santé {b.Sante:0}, {b.Poids:0} kg, qualité {b.Qualite:0}) : " +
                      (refus == null ? "convient" : $"NE CONVIENT PAS ({refus})"));
            }
        }

        static void Poser(object cible, System.Type type, string champ, float valeur)
        {
            var f = type.GetField(champ, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (f != null) f.SetValue(cible, valeur);
            else Debug.LogWarning($"Ranch : commandes de bêtes : champ « {champ} » introuvable sur {type.Name}.");
        }

        // ───── Le journal (éditeur) : Logs/Tests/commandes_betes.txt ─────

#if UNITY_EDITOR
        const string Journal = "Logs/Tests/commandes_betes.txt";
        static bool journalOuvert;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RouvrirJournal() => journalOuvert = false;
#endif

        public static void NoterJournal(string quoi)
        {
            if (instance) instance.Noter(quoi);
            else Debug.Log("Ranch : commandes de bêtes : " + quoi);
        }

        void Noter(string quoi)
        {
            string ligne = $"[{Time.timeSinceLevelLoad:0.0} s, {(temps ? temps.HeureAffichee : "?")}] {quoi}";
            Debug.Log("Ranch : commandes de bêtes : " + ligne, this);
#if UNITY_EDITOR
            try
            {
                if (!journalOuvert)
                {
                    journalOuvert = true;
                    Directory.CreateDirectory(Path.GetDirectoryName(Journal));
                    File.WriteAllText(Journal, $"Commandes de bêtes — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");
                }
                File.AppendAllText(Journal, ligne + "\n");
            }
            catch (System.Exception) { }
#endif
        }
    }
}
