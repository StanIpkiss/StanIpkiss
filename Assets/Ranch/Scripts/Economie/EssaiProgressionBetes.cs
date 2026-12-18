using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ranch
{
    // L'ESSAI DE LA PROGRESSION AVEC LES BÊTES (2026-12-16, Benjamin : « tous les transports possibles, toutes les améliorations possibles pour
    // les bêtes ») : dans la scène de la négociation, quatre pâturages équipés, du début au gros élevage, et tout ce qui transporte l'eau, le foin
    // et les bêtes. Ici : ce qui se prépare au Play (troupeaux, réserves, l'employé de l'étape 4), aller d'une étape à l'autre, le journal.
    // Tout le reste est le vrai jeu. Docs/NegociationBoucherie.md « La progression avec les bêtes ».
    public class EssaiProgressionBetes : MonoBehaviour
    {
        [System.Serializable]
        public class Etape
        {
            public string nom;
            public Paturage paturage;
            [Tooltip("Où John arrive : dans la rue, face au grand panneau de l'étape.")]
            public Vector3 depart;
        }

        [System.Serializable]
        public class Chose
        {
            [Tooltip("0 : étape 1.")]
            public int etape;
            public string nom;
            public Transform objet;
        }

        [SerializeField] Etape[] etapes = new Etape[0];
        [Tooltip("Ce qu'on va voir directement (fenêtre en direct).")]
        [SerializeField] Chose[] choses = new Chose[0];
        [SerializeField] Nourriture foin;
        [Tooltip("La brouette qui devient moyenne au Play.")]
        [SerializeField] Brouette brouetteMoyenne;

        [Header("L'employé (étape 4)")]
        [SerializeField] Employe employe;
        [SerializeField] ZoneRanch terrain;
        [SerializeField] Recipient modeleSeau;
        [SerializeField] Source source;
        [SerializeField] Grange grange;
        [SerializeField] Brouette brouetteEmploye;

        [Header("Au départ")]
        [Tooltip("L'eau et le foin au début, en part du plein : il y a tout de suite quelque chose à faire.")]
        [SerializeField, Range(0f, 1f)] float reserves = 0.4f;

        public static EssaiProgressionBetes Instance { get; private set; }
        public IReadOnlyList<Etape> Etapes => etapes;
        public IReadOnlyList<Chose> Choses => choses;
        public Employe Employe => employe;
        public bool Lance { get; private set; }

        const string Journal = "Logs/Tests/progression_betes.txt";
        float prochainReleve;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        IEnumerator Start()
        {
            yield return null;   // (après le Start des abreuvoirs et des râteliers)
            if (brouetteMoyenne) brouetteMoyenne.PasserAMoyenne();
            foreach (var c in FindObjectsByType<Citerne>(FindObjectsSortMode.None)) c.Restaurer(c.Capacite);
            foreach (var e in etapes)
            {
                foreach (var a in e.paturage.Abreuvoirs)
                {
                    a.Restaurer(a.Capacite * reserves);
                    if (a.RelieALaSource) a.RestaurerCiterne(a.CapaciteCiterne * reserves);
                }
                foreach (var r in e.paturage.Rateliers)
                {
                    float manque = r.CapacitePlace * reserves - r.Contenu.quantite;
                    if (manque > 0f && foin) r.Deposer(foin, manque, 0f);
                }
            }
        }

        // Les quatre troupeaux et l'employé. Sans ça (la négociation seule), seul ton pâturage a ses bêtes.
        public void ToutLancer()
        {
            if (Lance || !EssaiNegociation.Instance) return;
            Lance = true;
            EssaiNegociation.Instance.EauAutomatique = false;   // (on apporte l'eau pour de vrai)
            Noter("───── la progression avec les bêtes ─────");
            foreach (var e in etapes)
            {
                int la = BetesDans(e.paturage);
                for (; la < e.paturage.CapaciteBetes; la++) EssaiNegociation.Instance.Creer(0f, Random.Range(250f, 420f), e.paturage);
                Noter($"{e.nom} : {la} bêtes");
            }
            PreparerEmploye();
        }

        // L'eau et le foin du grand pâturage, réglés comme au PC.
        void PreparerEmploye()
        {
            if (!employe || etapes.Length == 0) return;
            var paturage = etapes[etapes.Length - 1].paturage;
            employe.Embaucher();
            employe.Affecter(terrain);
            Payer();
            var coffre = paturage.GetComponentInChildren<Coffre>();
            Abreuvoir abreuvoir = null;
            foreach (var a in paturage.Abreuvoirs) if (!a.RelieALaSource) abreuvoir = a;
            if (!coffre || !abreuvoir || paturage.Rateliers.Count == 0 || !employe.ReglerZone(0, paturage))
            {
                Noter($"EMPLOYÉ PAS RÉGLÉ : coffre {(coffre ? "oui" : "NON")}, abreuvoir {(abreuvoir ? "oui" : "NON")}, râteliers {paturage.Rateliers.Count}");
                return;
            }
            if (modeleSeau && coffre.CaseLibre >= 0) coffre.Remplacer(coffre.CaseLibre, modeleSeau.Copier());
            employe.Cocher(0, abreuvoir);
            employe.Cocher(0, paturage.Rateliers[0]);
            foreach (var t in employe.TravauxDe(0))
            {
                bool eau = t.type == TypeTache.Eau;
                bool prise = employe.ReglerPrise(t, eau ? (Component)coffre : brouetteEmploye);
                bool provision = employe.ReglerProvision(t, eau ? (Component)source : grange);
                Noter($"employé, {TacheEmploye.Travail(t.type)} : prise {(prise ? "oui" : "NON")}, provision {(provision ? "oui" : "NON")}, complet {(t.Complete ? "oui" : "NON")}");
            }
        }

        // Payé chaque matin tout seul : l'essai porte sur son travail.
        void Payer()
        {
            if (employe.PayeAujourdhui) return;
            if (Argent.Solde < employe.Salaire) Argent.Restaurer(employe.Salaire);
            employe.Payer();
        }

        public void AllerA(int i)
        {
            if (i >= 0 && i < etapes.Length) EssaiNegociation.PlacerJohn(etapes[i].depart, Vector3.back);
        }

        // À côté, au nord de l'objet, en le regardant.
        public void AllerVoir(Chose chose)
        {
            if (chose == null || !chose.objet) return;
            Vector3 p = chose.objet.position;
            EssaiNegociation.PlacerJohn(new Vector3(p.x, 0.05f, p.z + 4f), Vector3.back);
        }

        public static int BetesDans(Paturage p)
        {
            int n = 0;
            foreach (var b in Bovin.Toutes) if (b && b.Paturage == p) n++;
            return n;
        }

        // Où en est un pâturage, en une ligne.
        public static string Etat(Paturage p)
        {
            float soif = 0f, faim = 0f, eau = 0f, eauMax = 0f, foinLa = 0f, foinMax = 0f;
            int n = 0;
            foreach (var b in Bovin.Toutes) if (b && b.Paturage == p) { n++; soif += b.Soif; faim += b.Faim; }
            foreach (var a in p.Abreuvoirs) { eau += a.Eau + a.StockCiterne; eauMax += a.Capacite + a.CapaciteCiterne; }
            foreach (var r in p.Rateliers) { foinLa += r.Contenu.quantite; foinMax += r.CapacitePlace; }
            return $"{n} / {p.CapaciteBetes} bêtes · eau {eau:0} / {eauMax:0} L · foin {foinLa:0} / {foinMax:0}" +
                   (n > 0 ? $" · soif {soif / n:0} %, faim {faim / n:0} % (100 : rassasiées)" : "");
        }

        void Update()
        {
            if (!Lance) return;
            if (employe && employe.Recrute) Payer();
            if (Time.time < prochainReleve) return;
            prochainReleve = Time.time + 30f;
            foreach (var e in etapes) Noter($"{e.nom} : {Etat(e.paturage)}");
            if (employe) Noter($"employé : {employe.Activite}");
        }

        static void Noter(string ligne)
        {
#if UNITY_EDITOR
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Journal));
                File.AppendAllText(Journal, $"{System.DateTime.Now:HH:mm:ss} [{Time.time:0}s] {ligne}\n");
            }
            catch (IOException) { }
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => Instance = null;
    }
}
