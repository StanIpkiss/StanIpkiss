using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE BUREAU DU COMTÉ (2026-12-04, Benjamin : « la renommée ne suffit pas pour débloquer les autres paliers : à un moment donné, le joueur
    // va devoir avoir le permis ET la bonne renommée » ; « au bureau du comté » ; Docs/Commandes.md). Les PERMIS DE VENTE
    // (`ReglagesRanch.permisVente`) : un client qui a un « Permis Requis » (`ReglagesRanch.ClientOeufs`) ne commande que si le joueur a ce
    // permis ET la renommée du client (CommandesOeufs.Proposer).
    //  - L'EMPLOYÉ du comté (`employeBureauComte`, menu MenuBureauComte) se tient devant le bâtiment `lieuBureauComte` (« CITY HALL » de la
    //    carte principale), sur le trottoir, tourné vers la rue ; on lui parle, « Voir les permis » ouvre le guichet : chaque permis à son
    //    prix, délivré seulement avec la renommée requise.
    //  - QUAND UN CLIENT ATTEND UN PERMIS (sa renommée atteinte, le permis manque), il l'écrit une fois au joueur, dans le téléphone : c'est
    //    le monde qui le dit, pas une aide à l'écran.
    // Sauvé (Sauvegarde.Partie.permisVente : les noms des permis obtenus ; les messages, par le téléphone). Journal :
    // Logs/Tests/commandes_oeufs.txt. [F8] > Commandes (donner, retirer un permis).
    public class BureauDuComte : MonoBehaviour
    {
        static BureauDuComte instance;
        // (les permis obtenus : gardés même si le bureau n'est pas encore là au chargement)
        static readonly List<string> obtenus = new List<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier()
        {
            instance = null;
            obtenus.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Brancher()
        {
            PoseAutomatique.Abonner<BureauDuComte>("Bureau du comté", scene =>
            {
                var r = ReglagesRanch.Charges;
                return r && r.SceneAvecDette(scene.name);
            });
            TelephoneJoueur.Declarer(new TelephoneJoueur.SorteMessage { prefixe = PrefixeMessage, contact = ContactDuMessage, bulles = Bulles });
            TelephoneJoueur.DeclarerContacts(40, Contacts);
        }

        static ReglagesRanch Reglages => ReglagesRanch.Charges;
        GameObject employe;
        float prochainRegard;

        void Awake()
        {
            if (instance && instance != this) { Destroy(this); return; }
            instance = this;
        }

        // (la carte quittée : retour au menu, puis une nouvelle partie commence sans permis)
        void OnDestroy()
        {
            if (instance != this) return;
            instance = null;
            obtenus.Clear();
        }

        void Start() => PoserEmploye();

        // ───── Les permis ─────

        public static ReglagesRanch.PermisVente Regle(string nom)
        {
            var r = Reglages;
            if (!r || r.permisVente == null || string.IsNullOrEmpty(nom)) return null;
            foreach (var p in r.permisVente) if (p != null && p.nom == nom) return p;
            return null;
        }

        public static bool A(string nom) => !string.IsNullOrEmpty(nom) && obtenus.Contains(nom);

        // Pourquoi le comté ne le délivre pas (null : il peut) ; le prix est payé par le guichet (MenuMagasin).
        public static string Refus(ReglagesRanch.PermisVente p)
        {
            if (p == null) return "Introuvable";
            if (A(p.nom)) return "Déjà à toi";
            float renommee = Renommee.ValeurDe(null);
            if (renommee < p.renommeeRequise) return $"Il faut {p.renommeeRequise:0} de renommée (tu as {renommee:0})";
            return null;
        }

        // Délivré (payé au guichet) ; faux : refusé, l'argent est rendu par le guichet.
        public static bool Delivrer(string nom)
        {
            var p = Regle(nom);
            if (Refus(p) != null) return false;
            obtenus.Add(nom);
            CommandesOeufs.NoterJournal($"BUREAU DU COMTÉ : {nom} obtenu ({p.prix} $, renommée {Renommee.ValeurDe(null):0})");
            return true;
        }

        public static void Retirer(string nom)
        {
            if (obtenus.Remove(nom)) CommandesOeufs.NoterJournal($"bureau du comté : {nom} retiré (debug)");
        }

        public static IReadOnlyList<string> Obtenus => obtenus;

        // ───── L'employé, devant le bâtiment ─────

        static Transform Batiment()
        {
            var r = Reglages;
            if (!r || string.IsNullOrEmpty(r.lieuBureauComte)) return null;
            // (2026-12-09) la recherche commune, qui retient le lieu trouvé (elle se faisait plusieurs fois par image dans [F8])
            return CommandesOeufs.Lieu(r.lieuBureauComte);
        }

        void PoserEmploye()
        {
            var r = Reglages;
            if (employe || !r || !r.employeBureauComte) return;
            var batiment = Batiment();
            if (!batiment)
            {
                CommandesOeufs.NoterJournal($"bureau du comté : bâtiment « {r.lieuBureauComte} » introuvable : pas d'employé");
                return;
            }
            Vector3 point = PatrouilleClan.Trottoir(batiment.position);
            // contre la façade : à mi-chemin entre le trottoir et le bâtiment, au plus 1,5 m du trottoir ; tourné vers la rue
            Vector3 versBatiment = Vector3.ProjectOnPlane(batiment.position - point, Vector3.up);
            if (versBatiment.sqrMagnitude > 0.01f) point += versBatiment.normalized * Mathf.Min(1.5f, versBatiment.magnitude * 0.5f);
            point.y = TerrainJeu.SolOuRoute(point, point.y);
            Quaternion regard = versBatiment.sqrMagnitude > 0.01f ? Quaternion.LookRotation(-versBatiment.normalized) : Quaternion.identity;
            employe = Instantiate(r.employeBureauComte, point, regard);
            employe.name = r.employeBureauComte.name;
            CommandesOeufs.NoterJournal($"bureau du comté : employé posé devant « {batiment.name} » en ({point.x:0},{point.y:0.0},{point.z:0})");
        }

        // ───── Le client qui attend un permis l'écrit (une fois) ─────

        void Update()
        {
            if (Time.time < prochainRegard) return;
            prochainRegard = Time.time + 2f;
            var r = Reglages;
            if (!r) return;
            float renommee = Renommee.ValeurDe(null);
            if (r.clientsOeufs != null && CommandesOeufs.Instance)
                foreach (var c in r.clientsOeufs)
                {
                    if (c == null || !AttendSonPermis(c.permisRequis, c.renommeeRequise, renommee)) continue;
                    string cle = $"{PrefixeMessage}{c.nom}|{c.permisRequis}";
                    if (TelephoneJoueur.Recu(cle)) continue;
                    if (!CommandesOeufs.OuLivrer(c, out _, out _)) continue;
                    if (TelephoneJoueur.Recevoir(cle))
                        CommandesOeufs.NoterJournal($"{c.nom} écrit : il attend le « {c.permisRequis} » (renommée {renommee:0} ≥ {c.renommeeRequise:0})");
                }
            // (2026-12-09, Benjamin : « à chaque permis, on puisse débloquer la possibilité de vendre des bêtes ») : les acheteurs de bêtes
            // aussi écrivent (une 3e part « betes » dans la clé : leurs bulles parlent des bêtes)
            if (r.clientsBetes != null && CommandesBetes.Ouvertes)   // (pas avant le premier pâturage acheté)
                foreach (var c in r.clientsBetes)
                {
                    if (c == null || !AttendSonPermis(c.permisRequis, c.renommeeRequise, renommee)) continue;
                    string cle = $"{PrefixeMessage}{c.nom}|{c.permisRequis}|betes";
                    if (TelephoneJoueur.Recu(cle)) continue;
                    if (TelephoneJoueur.Recevoir(cle))
                        CommandesOeufs.NoterJournal($"{c.nom} écrit : il attend le « {c.permisRequis} » pour acheter des bêtes (renommée {renommee:0})");
                }
            // (2026-12-09) les acheteurs de chevaux aussi, quand le joueur a un cheval à lui (une 3e part « chevaux » dans la clé)
            if (r.clientsChevaux != null && CommandesChevaux.Instance && CommandesChevaux.JoueurAUnCheval())
                foreach (var c in r.clientsChevaux)
                {
                    if (c == null || !AttendSonPermis(c.permisRequis, c.renommeeRequise, renommee)) continue;
                    string cle = $"{PrefixeMessage}{c.nom}|{c.permisRequis}|chevaux";
                    if (TelephoneJoueur.Recu(cle)) continue;
                    if (TelephoneJoueur.Recevoir(cle))
                        CommandesOeufs.NoterJournal($"{c.nom} écrit : il attend le « {c.permisRequis} » pour acheter des chevaux (renommée {renommee:0})");
                }
        }

        // Le client a besoin d'un permis qui manque, et le joueur a la renommée du client ET celle que le comté exige pour le délivrer
        // (sinon il écrirait d'aller au bureau, qui refuserait).
        static bool AttendSonPermis(string permis, float renommeeClient, float renommee)
        {
            if (string.IsNullOrEmpty(permis) || A(permis) || renommee < renommeeClient) return false;
            var p = Regle(permis);
            return p != null && renommee >= p.renommeeRequise;
        }

        const string PrefixeMessage = "permisclient|";

        static string ContactDuMessage(string cle) => cle.Substring(PrefixeMessage.Length).Split('|')[0];

        static void Bulles(string cle, List<string> bulles)
        {
            var v = cle.Substring(PrefixeMessage.Length).Split('|');
            if (v.Length < 2) return;
            string permis = Langue.T(v[1]);
            if (v.Length >= 3 && v[2] == "betes")
                bulles.Add(Langue.T($"Bonjour. On a entendu parler de vos bêtes, on aimerait vous en acheter. Mais il nous faut votre {permis}, c'est la loi."));
            else if (v.Length >= 3 && v[2] == "chevaux")
                bulles.Add(Langue.T($"Bonjour. On a entendu parler de vos chevaux, on aimerait vous en acheter. Mais il nous faut votre {permis}, c'est la loi."));
            else
                bulles.Add(Langue.T($"Bonjour. On a entendu parler de vos œufs, on aimerait vous en commander. Mais il nous faut votre {permis}, c'est la loi."));
            bulles.Add(Langue.T("Ça se demande au bureau du comté."));
        }

        static void Contacts(List<string> liste)
        {
            foreach (var cle in TelephoneJoueur.MessagesRecus())
                if (cle.StartsWith(PrefixeMessage)) liste.Add(ContactDuMessage(cle));
        }

        // ───── La sauvegarde ─────

        public static List<string> Sauver() => new List<string>(obtenus);

        public static void Restaurer(List<string> permis)
        {
            obtenus.Clear();
            if (permis != null) foreach (var p in permis) if (!string.IsNullOrEmpty(p) && !obtenus.Contains(p)) obtenus.Add(p);
        }

        // ───── [F8] > Vendre > Permis (2026-12-08, Benjamin : « mets-moi dans le debug tous les permis qu'on a actuellement, que je puisse
        // les acheter et acquérir les bénéfices ») ─────
        // Chaque permis des réglages : son état, ce qu'il débloque (les clients qui le demandent), « Acheter » (le prix est payé, comme au
        // guichet, mais sans la renommée exigée), « Retirer ». Si la renommée manque, ses clients ne commandent pas encore : un bouton la
        // monte à ce qu'il faut (le plafond ignoré, comme l'essai de la progression).
        public static void DessinerPermis()
        {
            var r = Reglages;
            if (!r || r.permisVente == null || r.permisVente.Length == 0) { GUILayout.Label("Aucun permis dans les réglages."); return; }
            float renommee = Renommee.ValeurDe(null);
            foreach (var p in r.permisVente)
            {
                if (p == null) continue;
                bool a = A(p.nom);
                GUILayout.BeginHorizontal();
                DebugJeu.Ligne($"{p.nom}  ·  {p.prix} $  ·  renommée {p.renommeeRequise:0}  ·  {(a ? "OBTENU" : "pas encore")}", a);
                if (!a)
                {
                    GUI.enabled = Argent.Solde >= p.prix;
                    if (GUILayout.Button($"Acheter ({p.prix} $)", GUILayout.Width(130f)) && Argent.Depenser(p.prix))
                    {
                        obtenus.Add(p.nom);
                        DebugJeu.MarquerUtilise($"permis acheté : {p.nom} ({p.prix} $)");
                        CommandesOeufs.NoterJournal($"bureau du comté : {p.nom} acheté (debug, {p.prix} $)");
                    }
                    GUI.enabled = true;
                }
                else if (GUILayout.Button("Retirer", GUILayout.Width(130f)))
                {
                    Retirer(p.nom);
                    DebugJeu.MarquerUtilise($"permis retiré : {p.nom}");
                }
                GUILayout.EndHorizontal();
                DebugJeu.Note($"      débloque : {Debloque(r, p.nom)}");
                if (renommee < p.renommeeRequise)
                {
                    GUILayout.BeginHorizontal();
                    DebugJeu.Note($"      ta renommée ({renommee:0}) est sous {p.renommeeRequise:0} : ses clients ne commandent pas encore");
                    if (GUILayout.Button($"Renommée → {p.renommeeRequise:0}", GUILayout.Width(130f)))
                    {
                        Renommee.IgnorerPlafond = true;
                        var ren = Renommee.De(Joueur.Actuel);
                        if (ren) ren.Poser(p.renommeeRequise);
                        DebugJeu.MarquerUtilise($"renommée posée à {p.renommeeRequise:0} (permis {p.nom})");
                    }
                    GUILayout.EndHorizontal();
                }
            }
            if (!instance || !instance.employe)
            {
                DebugJeu.Note($"(pas d'employée du comté dans cette scène : bâtiment « {r.lieuBureauComte} » ou prefab manquant)");
                return;
            }
            // (2026-12-08, Benjamin : « il y a rien du tout dans la carte principale ») : où elle est, si elle se voit, et y aller
            var e = instance.employe;
            int visibles = 0, rendus = 0;
            foreach (var rd in e.GetComponentsInChildren<Renderer>(true)) { rendus++; if (rd.enabled && rd.gameObject.activeInHierarchy) visibles++; }
            var bat = Batiment();
            GUILayout.BeginHorizontal();
            DebugJeu.Note($"Employée du comté : {e.name} en ({e.transform.position.x:0},{e.transform.position.y:0.0},{e.transform.position.z:0}), " +
                $"{(e.activeInHierarchy ? "active" : "CACHÉE")}, {visibles}/{rendus} maillages visibles ; bâtiment « {(bat ? bat.name : "?")} »" +
                (bat ? $" à {Vector3.Distance(bat.position, e.transform.position):0} m" : ""));
            if (GUILayout.Button("Aller la voir", GUILayout.Width(130f)) && Joueur.Actuel)
            {
                var j = Joueur.Actuel.transform;
                var cc = j.GetComponent<CharacterController>();
                if (cc) cc.enabled = false;
                j.position = e.transform.position + e.transform.forward * 3f + Vector3.up * 0.3f;
                j.rotation = Quaternion.LookRotation(-e.transform.forward);
                if (cc) cc.enabled = true;
                CommandesOeufs.NoterJournal($"debug : John amené devant l'employée du comté ({visibles}/{rendus} maillages visibles, active {e.activeInHierarchy})");
                DebugJeu.MarquerUtilise("amené devant l'employée du comté");
            }
            GUILayout.EndHorizontal();
        }

        // Les clients qui demandent ce permis (œufs et bêtes).
        static string Debloque(ReglagesRanch r, string permis)
        {
            var oeufs = new List<string>();
            var betes = new List<string>();
            if (r.clientsOeufs != null) foreach (var c in r.clientsOeufs) if (c != null && c.permisRequis == permis) oeufs.Add(c.nom);
            if (r.clientsBetes != null) foreach (var c in r.clientsBetes) if (c != null && c.permisRequis == permis) betes.Add(c.nom);
            var parts = new List<string>();
            if (oeufs.Count > 0) parts.Add($"œufs : {string.Join(", ", oeufs)}");
            if (betes.Count > 0) parts.Add($"bêtes : {string.Join(", ", betes)}");
            return parts.Count > 0 ? string.Join(" ; ", parts) : "aucun client ne le demande pour l'instant";
        }
    }
}
