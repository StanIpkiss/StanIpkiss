using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Ranch
{
    // L'ESSAI « LE RANCH QUI GRANDIT » (2026-12-29, Docs/RanchQuiGrandit.md ; Benjamin : « le joueur, il est tout seul. Et au fur et à mesure, il pourra grandir, donc recruter,
    // etc. […] j'aimerais qu'on puisse tester tout ensemble ») : l'état de départ, trois points de départ (début, milieu, fin), l'état en clair, les boutons et le journal.
    // La boucle elle-même : ForetRanch, ChampDeFoin, EquipeVoisin, les salariés, la livraison à protéger (LivraisonBoucle), Sam (NegociationCommercant).
    public class EssaiRanchQuiGrandit : MonoBehaviour
    {
        [SerializeField] ForetRanch foret;
        [Tooltip("Le poulailler de départ.")]
        [SerializeField] Poulailler poulailler;
        [SerializeField] Panier modelePanier;
        [SerializeField] Recipient modeleSeau;
        [SerializeField] SacGraines modeleSac;
        [Tooltip("Poules au départ.")]
        [SerializeField, Min(0)] int poules = 3;
        [Tooltip("Où l'amènent les boutons : à l'entrée du ranch, devant le PC, chez le voisin, en ville (tourné vers +Z).")]
        [SerializeField] Transform auRanch, auPC, chezLeVoisin, enVille;
        [Tooltip("L'ordre dans lequel les morceaux s'ouvrent, pour les départs plus loin.")]
        [SerializeField] MorceauForet[] ordre;
        [SerializeField] ConstructionRanch paturage, champ, poulaillerDePlus, logement, chalet;

        public static EssaiRanchQuiGrandit Instance { get; private set; }
        public const string CleEtape = "Ranch.GrandirEtape";
        const string Journal = "Logs/Tests/ranch_qui_grandit.txt";

        class Depart
        {
            public string nom;
            public int ouverts, argent, troncs, oeufs, bottes, hommes, betes;
            public (char quoi, float x, float z)[] batir;   // P pâturage, C champ, O poulailler, L logement, G chalet ; dans le repère du ranch
        }

        static readonly Depart[] Departs =
        {
            new Depart { nom = "Le début : John tout seul" },
            new Depart
            {
                nom = "Le milieu : deux hommes, un pâturage, trois morceaux ouverts", ouverts = 3, argent = 900, troncs = 8, oeufs = 18, bottes = 4, hommes = 2, betes = 3,
                batir = new[] { ('P', 18f, -20f), ('L', -4f, 4f), ('C', -20f, 0f) },
            },
            new Depart
            {
                nom = "La fin : toute la forêt ouverte, six hommes, trois pâturages", ouverts = 8, argent = 4000, troncs = 24, oeufs = 40, bottes = 8, hommes = 6, betes = 9,
                batir = new[] { ('P', 18f, -20f), ('L', -4f, 4f), ('C', -20f, 0f), ('G', 0f, 21f), ('P', 20f, 2f), ('P', -20f, 21f), ('C', 20f, 20f), ('O', 6f, 3f) },
            },
        };

        public int Etape { get; private set; }
        public float Vitesse { get; private set; } = 1f;
        bool occupe;
        float prochain;

        static Mains MainsDeJohn => Joueur.Actuel ? Joueur.Actuel.GetComponentInChildren<Mains>() : null;
        static LivraisonProtegee Livraison => LivraisonProtegee.Actuelle;

        void Awake() => Instance = this;

        void OnEnable()
        {
            ForetRanch.Evenement += Noter;
            Employe.Evenement += NoterHomme;
        }

        void OnDisable()
        {
            ForetRanch.Evenement -= Noter;
            Employe.Evenement -= NoterHomme;
        }

        void OnDestroy()
        {
            if (Instance == this) { Instance = null; Time.timeScale = 1f; }
        }

        IEnumerator Start()
        {
            Noter($"───── le ranch qui grandit, {System.DateTime.Now:dd/MM HH:mm} ─────");
            occupe = true;
            foret.GardeManger.Mettre(foret.Reglages.oeufsDeDepart);
            yield return null;
            yield return null;
            Garnir(poulailler);
            int voulue = 0;
#if UNITY_EDITOR
            voulue = UnityEditor.SessionState.GetInt(CleEtape, 0);
            UnityEditor.SessionState.SetInt(CleEtape, 0);
#endif
            // (la livraison met John chez lui, derrière son écran noir)
            while (!Livraison || Livraison.EnCours != LivraisonProtegee.Moment.Ranch) yield return null;
            occupe = false;
            Noter($"John est chez lui : {Argent.Solde} $, {foret.GardeManger.Oeufs} œufs, {foret.Lits} lit(s) libre(s)");
            if (voulue > 0) Aller(voulue);
        }

        // ───── Le départ ─────

        // Ses poules, de l'eau, des graines ; dans le coffre du poulailler : deux paniers, un seau, un sac de graines.
        void Garnir(Poulailler p)
        {
            while (!p.Plein && p.ModelePoule && p.NombreDePoules < poules)
                if (!p.Accueillir(Instantiate(p.ModelePoule, p.PointAleatoire(), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f)))) break;
            NourrirLesPoules(p);
            var coffre = p.Coffre;
            if (!coffre) return;
            void Ranger(IObjetInventaire o) { if (o != null && coffre.CaseLibre >= 0) coffre.Remplacer(coffre.CaseLibre, o); }
            for (int i = 0; i < 2; i++) Ranger(modelePanier.Copier());
            Ranger(modeleSeau.Copier());
            Ranger(modeleSac.Nouveau());
        }

        void NourrirLesPoules(Poulailler p)
        {
            foreach (var m in p.Mangeoires) if (m) m.Ajouter(modeleSac.Graines, 1000f);
            foreach (var a in p.Abreuvoirs) if (a) a.Restaurer(a.Capacite);
        }

        // ───── Les boutons ─────

        static void Amener(Transform la) { if (la) EssaiNegociation.PlacerJohn(la.position, la.forward); }
        public void AllerAuRanch() => Amener(auRanch);
        public void AllerAuPC() => Amener(auPC);
        public void AllerChezLeVoisin() => Amener(chezLeVoisin);
        public void AllerEnVille() => Amener(enVille);

        public void AjouterArgent(int n) { Argent.Ajouter(n); Noter($"essai : +{n} $"); }
        public void AjouterTroncs(int n) => foret.Tas.Ajouter(n);
        public void AjouterOeufs(int n) => foret.GardeManger.Mettre(n);
        public void AjouterBottes(int n)
        {
            var foin = ReglagesRanch.Charges ? ReglagesRanch.Charges.foinVendu : null;
            if (foin) foret.Zone.RecevoirFoin(foin, n * foret.Reglages.poidsBotte);
        }

        public void MurirLesChamps() { foreach (var t in TravailRanch.Tous) if (t is ChampDeFoin c) c.Murir(); }

        // Le voisin finit tout de suite le morceau en cours ; restent ses troncs et ses bottes à tirer.
        public void FinirLeMorceau()
        {
            var equipe = EquipeVoisin.Actuelle;
            if (equipe && equipe.Morceau) equipe.Morceau.OuvrirMaintenant();
        }

        public void JourSuivant()
        {
            if (!Temps.Horloge) return;
            Temps.Horloge.Dormir();
            Noter($"jour {Temps.JourActuel}");
        }

        public void ChangerVitesse(float v)
        {
            Vitesse = v;
            Time.timeScale = v;
            Noter($"vitesse ×{v:0}");
        }

        // ───── Commencer plus loin : en avant, on ajoute ce qui manque ; en arrière, la scène repart du début ─────

        public static string NomEtape(int e) => Departs[Mathf.Clamp(e, 0, Departs.Length - 1)].nom;

        public void Aller(int etape)
        {
            if (occupe) return;
            etape = Mathf.Clamp(etape, 0, Departs.Length - 1);
            if (etape <= Etape) { Relancer(etape); return; }
            StartCoroutine(Avancer(etape));
        }

        void Relancer(int etape)
        {
#if UNITY_EDITOR
            UnityEditor.SessionState.SetInt(CleEtape, etape);
            Time.timeScale = 1f;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(gameObject.scene.path,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
        }

        IEnumerator Avancer(int etape)
        {
            occupe = true;
            var d = Departs[etape];
            var avant = Departs[Etape];
            for (int i = 0; i < d.ouverts && i < ordre.Length; i++) ordre[i].OuvrirMaintenant();
            foreach (var t in new List<TroncRanch>(TroncRanch.Tous)) if (!t.Tenu) Destroy(t.gameObject);
            if (EquipeVoisin.Actuelle) EquipeVoisin.Actuelle.DejaOuverts(d.ouverts);
            yield return null;
            for (int i = avant.batir?.Length ?? 0; i < d.batir.Length; i++)
            {
                var (quoi, x, z) = d.batir[i];
                var c = quoi == 'P' ? paturage : quoi == 'C' ? champ : quoi == 'O' ? poulaillerDePlus : quoi == 'L' ? logement : chalet;
                if (!foret.PlaceLibre(c, foret.Zone.transform.position + new Vector3(x, 0f, z), out var place, out var angle)) { Noter($"{c.titre} : pas de place libre"); continue; }
                var chantier = foret.Commencer(c, place, angle, false);
                if (chantier && !chantier.Fini) chantier.Avancer(c.coups, true);
                yield return null;
            }
            yield return null;
            yield return null;   // (les pâturages ont pris leur place)
            // les bêtes : une bonne à vendre, les autres grandissent ; l'eau est mise
            int n = 0;
            foreach (var p in Paturage.Tous)
            {
                if (!p || !p.Achete) continue;
                foreach (var a in p.Abreuvoirs) if (a) a.Restaurer(a.Capacite);
                for (int deja = p.Occupants; deja < p.CapaciteBetes && n < d.betes; deja++, n++) EssaiNegociation.Instance.Creer(0f, n % 3 == 0 ? 560f + 10f * n : 380f + 25f * (n % 5), p);
            }
            while (foret.Hommes.Count < d.hommes)
            {
                int rang = foret.Hommes.Count;
                foret.FaireVenir(auRanch.position + new Vector3((rang % 4 - 1.5f) * 1.2f, 0f, 7f + rang / 4 * 1.2f), Quaternion.LookRotation(Vector3.back));
            }
            foreach (var h in foret.Hommes) { h.DejaMange(); h.DejaPaye(); }
            if (foret.Troncs < d.troncs) foret.Tas.Ajouter(d.troncs - foret.Troncs);
            if (foret.GardeManger.Oeufs < d.oeufs) foret.GardeManger.Mettre(d.oeufs - foret.GardeManger.Oeufs);
            int manque = d.bottes - Mathf.FloorToInt(TasDeFoin.Stock(foret.Zone) / foret.Reglages.poidsBotte);
            if (manque > 0) AjouterBottes(manque);
            MurirLesChamps();
            foreach (var p in Poulailler.Tous) NourrirLesPoules(p);
            if (Argent.Solde < d.argent) Argent.Restaurer(d.argent);
            Etape = etape;
            Noter($"===== {d.nom} =====");
            occupe = false;
        }

        // ───── L'état en clair, et le journal ─────

        public string Etat()
        {
            if (!foret || !foret.Zone) return "";
            var t = new StringBuilder();
            t.AppendLine($"Jour {Temps.JourActuel}, {(Temps.Horloge ? Temps.Horloge.HeureAffichee : "")}  ·  vitesse ×{Vitesse:0}");
            t.AppendLine($"ARGENT : {Argent.Solde} $ (aujourd'hui {Argent.BilanJournee:+0;−0;0} $)");
            int auSol = 0;
            foreach (var tronc in TroncRanch.Tous) if (tronc) auSol++;
            var equipe = EquipeVoisin.Actuelle;
            t.AppendLine($"ESPACE : {foret.MorceauxOuverts} morceaux ouverts sur {foret.Morceaux.Count} · bois : {foret.Troncs} troncs au tas, {auSol} au sol");
            if (equipe)
                t.AppendLine($"   Voisin : {(equipe.Morceau ? $"ses hommes ouvrent {equipe.Morceau.Nom} ({equipe.Morceau.Restants} arbres)" : equipe.Occupee ? $"ils rapportent {equipe.TasDuRanch.Promises} botte(s)" : $"libre, le prochain morceau : {equipe.Prix} bottes")}");
            t.AppendLine($"   Foin : {TasDeFoin.Stock(foret.Zone):0} kg ({TasDeFoin.Stock(foret.Zone) / foret.Reglages.poidsBotte:0.0} bottes)");
            foreach (var w in TravailRanch.Tous) if (w is ChampDeFoin c) t.AppendLine($"   Champ : {c.Detail} ({c.Mures} touffes sur {c.Touffes})");
            foreach (var c in FindObjectsByType<Chantier>(FindObjectsSortMode.None)) t.AppendLine($"   Chantier : {c.Nom}, {c.Avancement * 100f:0} %");
            t.AppendLine($"HOMMES : {foret.Hommes.Count} pour {foret.Lits} lits · œufs : {foret.GardeManger.Oeufs} au garde-manger, {foret.OeufsParJour} mangés par jour, {OeufsDansLesNids} dans les nids");
            foreach (var h in foret.Hommes) if (h) t.AppendLine($"   {h.Nom} : {h.EtatAuRanch} ({h.Activite})");
            int adultes = 0, jeunes = 0;
            foreach (var b in Bovin.Toutes) if (b && b.AuJoueur) { if (b.EstAdulte) adultes++; else jeunes++; }
            t.AppendLine($"BÊTES : {adultes} adultes, {jeunes} veaux, {foret.Zone.BetesEnAttente.Count} en attente au PC");
            if (Livraison) t.AppendLine($"PROTECTION : {(Livraison.EnCours == LivraisonProtegee.Moment.Ranch ? "au ranch" : Livraison.EnCours.ToString())}, {Livraison.NombreEscorte} voiture(s) d'escorte, {Livraison.Groupes.Count} pick-up des Hill");
            return t.ToString().TrimEnd();
        }

        static int OeufsDansLesNids { get { int n = 0; foreach (var p in Poulailler.Tous) if (p) n += p.Oeufs; return n; } }

        int argentNote = int.MinValue;
        void Update()
        {
            if (occupe) return;
            if (argentNote != Argent.Solde)
            {
                if (argentNote != int.MinValue) Noter($"argent : {argentNote} $ → {Argent.Solde} $");
                argentNote = Argent.Solde;
            }
            if (Time.unscaledTime < prochain) return;
            prochain = Time.unscaledTime + 15f;
            Noter(Etat().Replace("\r", "").Replace("\n", " | "));
        }

        void NoterHomme(Employe e, string quoi) => Noter($"{e.Nom} : {quoi}");

        static void Noter(string ligne)
        {
#if UNITY_EDITOR
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Journal));
                File.AppendAllText(Journal, $"[{Time.time:0}s, jour {Temps.JourActuel} {(Temps.Horloge ? Temps.Horloge.HeureAffichee : "")}] {ligne}\n");
            }
            catch (IOException) { }
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => Instance = null;
    }
}
