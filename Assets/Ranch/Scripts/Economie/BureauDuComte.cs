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
                return r && r.scenesAvecDette != null && System.Array.IndexOf(r.scenesAvecDette, scene.name) >= 0;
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
            Transform trouve = null;
            int profondeur = int.MaxValue;
            string cherche = r.lieuBureauComte.ToLowerInvariant();
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.ToLowerInvariant().Contains(cherche)) continue;
                int p = 0;
                for (var x = t.parent; x; x = x.parent) p++;
                if (p < profondeur) { profondeur = p; trouve = t; }
            }
            return trouve;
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
            if (!r || r.clientsOeufs == null || !CommandesOeufs.Instance) return;
            float renommee = Renommee.ValeurDe(null);
            foreach (var c in r.clientsOeufs)
            {
                if (c == null || string.IsNullOrEmpty(c.permisRequis) || A(c.permisRequis) || renommee < c.renommeeRequise) continue;
                string cle = $"{PrefixeMessage}{c.nom}|{c.permisRequis}";
                if (TelephoneJoueur.Recu(cle)) continue;
                if (!CommandesOeufs.OuLivrer(c, out _, out _)) continue;
                if (TelephoneJoueur.Recevoir(cle))
                    CommandesOeufs.NoterJournal($"{c.nom} écrit : il attend le « {c.permisRequis} » (renommée {renommee:0} ≥ {c.renommeeRequise:0})");
            }
        }

        const string PrefixeMessage = "permisclient|";

        static string ContactDuMessage(string cle) => cle.Substring(PrefixeMessage.Length).Split('|')[0];

        static void Bulles(string cle, List<string> bulles)
        {
            var v = cle.Substring(PrefixeMessage.Length).Split('|');
            if (v.Length < 2) return;
            string permis = Langue.T(v[1]);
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

        // ───── [F8] > Commandes ─────

        public static void DessinerOnglet()
        {
            var r = Reglages;
            GUILayout.Label($"BUREAU DU COMTÉ : {(instance && instance.employe ? $"employé devant « {r.lieuBureauComte} »" : $"PAS D'EMPLOYÉ (bâtiment « {(r ? r.lieuBureauComte : "?")} » ou prefab manquant)")}");
            if (!r || r.permisVente == null) return;
            foreach (var p in r.permisVente)
            {
                if (p == null) continue;
                GUILayout.BeginHorizontal();
                string refus = Refus(p);
                GUILayout.Label($"   {p.nom} : {p.prix} $, renommée {p.renommeeRequise:0} — {(A(p.nom) ? "OBTENU" : refus ?? "peut l'obtenir")}");
                if (!A(p.nom) && GUILayout.Button("Donner", GUILayout.Width(70f)))
                {
                    obtenus.Add(p.nom);
                    CommandesOeufs.NoterJournal($"bureau du comté : {p.nom} donné (debug)");
                }
                if (A(p.nom) && GUILayout.Button("Retirer", GUILayout.Width(70f))) Retirer(p.nom);
                GUILayout.EndHorizontal();
            }
        }
    }
}
