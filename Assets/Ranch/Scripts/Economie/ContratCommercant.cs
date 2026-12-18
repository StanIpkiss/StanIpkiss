using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE CONTRAT D'UN CLIENT FIDÈLE (2026-12-17, Benjamin : « quand on a fidélisé un client, ça n'a plus de sens de négocier ; on pourrait fixer un
    // prix, et après c'est lui qui négocie » ; à l'essai, Docs/NegociationBoucherie.md « Le contrat »). La suite de NegociationCommercant :
    //  - fidèle, sa prochaine négociation est la dernière : un PRIX, un nombre de bêtes PAR SEMAINE, en 1, 2 ou 3 livraisons (jours fixes) ;
    //  - ensuite chaque livraison s'ouvre toute seule (l'objectif), sans écran ; la suivante n'ouvre qu'après le jour de la précédente ;
    //  - toutes les 2 ou 3 livraisons il ÉCRIT au téléphone : plus de bêtes, mieux payées, ou moins ; on accepte ou on refuse ;
    //  - livrée à l'heure, la fidélité monte un peu ; en retard, elle descend ; plus fidèle : le contrat s'arrête. Rien d'autre ne la baisse.
    // PAS ENCORE SAUVÉ (comme toute la négociation, dit à Benjamin).
    public partial class NegociationCommercant
    {
        [Header("Le contrat (une fois fidèle)")]
        [Tooltip("Les bêtes qu'il demande par semaine (de X à Y).")]
        [SerializeField] Vector2Int betesContrat = new Vector2Int(10, 12);
        [Tooltip("« delais » : les livraisons par semaine possibles (pas des jours), de la plus fréquente à la plus rare ; sa demande est toujours au 2e.")]
        [SerializeField] Negociation.Reglages reglesContrat = new Negociation.Reglages { delais = new[] { 3, 2, 1 }, betesEnPlusMax = 4, betesEnPlusAutrement = 2 };
        [Tooltip("Chaque livraison du contrat faite à l'heure : ce que gagne la fidélité.")]
        [Min(0f)] [SerializeField] float gainContrat = 0.5f;
        [Tooltip("Il écrit pour changer une livraison toutes les X à Y livraisons.")]
        [SerializeField] Vector2Int livraisonsEntreDemandes = new Vector2Int(2, 3);
        [Tooltip("Il en veut plus : ce qu'il paye en plus ($ par bête, toute la livraison), de X à Y.")]
        [SerializeField] Vector2Int plusPayeSiPlus = new Vector2Int(100, 200);

        // Les jours de livraison (0 = lundi), selon le nombre de livraisons par semaine.
        static readonly int[][] JoursDeLivraison = { new[] { 4 }, new[] { 1, 4 }, new[] { 0, 2, 4 } };

        public class ContratSigne
        {
            public int prix, parSemaine, livraisons;
            public float poidsMin;
            public int dernierJour;          // le jour de la dernière livraison ouverte
            public float ouvre;              // la suivante ne s'ouvre pas avant (heure absolue du jeu)
            public int faites, avantDemande; // livraisons faites ; livraisons à ouvrir avant qu'il écrive
            public int Total => prix * parSemaine;
        }

        // Ce qu'il demande de changer à la livraison en cours (sans réponse : elle ne change pas).
        public class Changement
        {
            public string cle;
            public int nombre, prix;
            public bool Plus;
            public Vente vente;
        }

        public ContratSigne Contrat { get; private set; }
        public Changement Demande { get; private set; }
        public bool AEteSousContrat { get; private set; }   // (son contact reste dans le téléphone)
        public Negociation.Reglages ReglesContrat => reglesContrat;
        int contratPasAvant;
        bool demandePlus;

        public bool PeutContrat => PeutNegocier && Niveau >= pourPasser.Length && Temps.JourActuel >= contratPasAvant;

        static string AccrocheContrat(Negociation.Besoin b) => b == Negociation.Besoin.Delai ? "On fait un contrat. Je veux de la viande fraîche, souvent."
            : b == Negociation.Besoin.Nombre ? "On fait un contrat. Plus tu m'en amènes, mieux je te paye." : "On fait un contrat. Mais je surveille mes dépenses.";

        Negociation DemanderContrat()
        {
            // (d'accord mais pas encore signé par le joueur : la même feuille l'attend)
            if (demandes[2] != null && demandes[2].Fin != Negociation.Issue.Non) return EnCours = demandes[2];
            int n = Niveau;
            var b = (Negociation.Besoin)Random.Range(0, 3);
            var h = Au(humeurs, n);
            var m = b == Negociation.Besoin.Prix ? new Vector2Int((h.plusMax + 1) / 2, h.plusMax) : Au(plusSansEchange, n);
            var demande = new Negociation.Offre
            {
                prix = Au(offreDeDepart, n) + Random.Range(0, hasardOffre / 50 + 1) * 50,
                nombre = Random.Range(betesContrat.x, betesContrat.y + 1),
                delai = Mathf.Min(1, reglesContrat.delais.Length - 1),
                poids = Mathf.RoundToInt(poidsMin),
            };
            EnCours = demandes[2] = new Negociation(reglesContrat, h, b, demande, Mathf.RoundToInt(Random.Range(m.x, m.y + 1) / 10f) * 10, true, AccrocheContrat(b), poidsMin, false, true);
            DevaitLivrer = false;
            DemandeFaite?.Invoke(this);
            Noter($"LE CONTRAT : {EnCours.Resume}");
            return EnCours;
        }

        // La dernière négociation vient de finir.
        void ReglerContrat(Negociation n)
        {
            if (n.Fin != Negociation.Issue.Accord)
            {
                // pas d'accord : rien de perdu ; aujourd'hui on peut encore lui vendre comme avant
                DernierGain = 0f;
                contratPasAvant = Temps.JourActuel + 1;
                Noter("pas de contrat aujourd'hui, il en reparle demain");
                return;
            }
            DernierGain = 0f;
            Noter($"d'accord pour {n.Conclu.nombre} bêtes par semaine à {n.Conclu.prix} $ : il signe, au joueur de signer");
        }

        // Le joueur signe la feuille (MenuContrat) : le contrat commence.
        public bool Signer()
        {
            var n = demandes[2];
            if (n == null || n.Fin != Negociation.Issue.Accord || Contrat != null || ALivrer != null) return false;
            demandes[2] = null;
            DernierGain = gainParfait;
            Changer(gainParfait, "contrat signé");
            Contrat = new ContratSigne
            {
                prix = n.Conclu.prix, parSemaine = n.Conclu.nombre, livraisons = reglesContrat.delais[n.Conclu.delai], poidsMin = n.PoidsMin,
                dernierJour = Temps.JourActuel + 1, avantDemande = 1,   // (pas de livraison avant après-demain)
            };
            AEteSousContrat = true;
            demandePlus = true;
            Noter($"CONTRAT SIGNÉ : {Contrat.parSemaine} bêtes par semaine d'au moins {Contrat.poidsMin:0} kg à {Contrat.prix} $, en {Contrat.livraisons} livraison(s) ({Contrat.Total} $ par semaine)");
            OuvrirLivraison();
            VenteConclue?.Invoke(this);
            return true;
        }

        // « mardi, vendredi » : les jours de livraison, pour ce nombre de livraisons par semaine.
        public static string JoursEnClair(int livraisons)
        {
            string texte = "";
            foreach (int j in JoursDeLivraison[Mathf.Clamp(livraisons, 1, 3) - 1]) texte += (texte == "" ? "" : ", ") + Langue.T(Temps.NomDuJour(j + 1));
            return texte;
        }

        // Les bêtes d'une livraison : celles de la semaine, réparties à une près.
        public static int Part(int parSemaine, int livraisons, int rang) => parSemaine * (rang + 1) / livraisons - parSemaine * rang / livraisons;
        public static int PartMax(int parSemaine, int livraisons) => (parSemaine + livraisons - 1) / livraisons;

        void OuvrirLivraison()
        {
            var jours = JoursDeLivraison[Mathf.Clamp(Contrat.livraisons, 1, 3) - 1];
            int jour = Mathf.Max(Contrat.dernierJour, Temps.JourActuel), rang = -1;
            while (rang < 0) rang = System.Array.IndexOf(jours, (++jour - 1) % 7);   // (le jour 1 est un lundi)
            Contrat.dernierJour = jour;
            ALivrer = new Vente
            {
                offre = new Negociation.Offre { prix = Contrat.prix, nombre = Part(Contrat.parSemaine, jours.Length, rang) },
                poidsMin = Contrat.poidsMin, echeance = jour * 24f + heureLimite, duContrat = true,
            };
            Contrat.ouvre = ALivrer.echeance;
            Noter($"contrat : livraison ouverte, {ALivrer.offre.nombre} bêtes avant {AvantQuand} ({MinutesRestantes:0.0} min à jouer)");
            if (--Contrat.avantDemande < 0) Ecrire();
        }

        // ───── Il écrit : il veut changer cette livraison ─────

        void Ecrire()
        {
            Contrat.avantDemande = Random.Range(livraisonsEntreDemandes.x, livraisonsEntreDemandes.y + 1) - 1;
            int avant = ALivrer.offre.nombre, change = Mathf.Max(1, Mathf.RoundToInt(avant * 0.4f));
            bool plus = demandePlus;
            demandePlus = Random.value < 0.5f;
            int nombre = plus ? Mathf.Min(avant + change, PlacesEnclos) : avant - change;
            if (nombre == avant || nombre < 1) return;
            int prix = Contrat.prix + (plus ? Mathf.RoundToInt(Random.Range(plusPayeSiPlus.x, plusPayeSiPlus.y + 1) / 10f) * 10 : 0);
            Demande = new Changement { nombre = nombre, prix = prix, Plus = plus, vente = ALivrer };
            Demande.cle = MessagesContrat.Envoyer(this, plus ? "plus" : "moins", nombre, avant, prix, Contrat.prix);
            Noter($"il écrit : {nombre} bêtes au lieu de {avant}, à {prix} $ (d'habitude {Contrat.prix} $)");
        }

        public bool AttendUneReponse => Demande != null && Demande.vente == ALivrer && ALivrer != null && !CompteBon;

        public void Repondre(bool oui)
        {
            if (!AttendUneReponse) { Demande = null; return; }
            var d = Demande;
            Demande = null;
            MessagesContrat.NoterReponse(d.cle, oui);
            Noter($"le joueur {(oui ? "accepte" : "refuse")} le changement ({d.nombre} bêtes à {d.prix} $)");
            if (!oui) return;
            ALivrer.offre.nombre = d.nombre;
            ALivrer.offre.prix = d.prix;
            objectif = null;   // (l'objectif se réécrit)
            if (!d.Plus) Changer(gainContrat, "arrangé quand c'était dur pour lui");
        }

        // ───── La livraison du contrat est finie ─────

        void LivraisonFaite()
        {
            DevaitLivrer = false;
            Contrat.faites++;
            Changer(gainContrat, "livraison du contrat à l'heure");
        }

        void LivraisonManquee()
        {
            if (Niveau >= pourPasser.Length)
            {
                MessagesContrat.Envoyer(this, "retard");
                return;
            }
            Noter($"CONTRAT ROMPU après {Contrat.faites} livraison(s) faite(s)");
            Contrat = null;
            MessagesContrat.Envoyer(this, "rompu");
        }

        void SuivreLeContrat()
        {
            if (Contrat != null && ALivrer == null && Temps.Maintenant >= Contrat.ouvre) OuvrirLivraison();
        }

        // La fenêtre de debug : il est fidèle, prêt à parler du contrat.
        public void EssaiContrat()
        {
            EssaiNiveau(pourPasser.Length);
            Noter("essai : prêt pour le contrat");
        }

        void OublierLeContrat()
        {
            if (ALivrer != null) { Objectifs.Retirer(CleObjectif); Finir(); }   // (la vente en cours aussi)
            Contrat = null;
            Demande = null;
            contratPasAvant = 0;
        }

        // Ceux qui sont (ou ont été) sous contrat, et les fidèles (2026-12-18 : ils te préviennent d'une bête volée) : des contacts du téléphone.
        public static void AjouterContacts(List<string> liste)
        {
            foreach (var c in tous) if (c && (c.AEteSousContrat || c.Fidele)) liste.Add(c.Nom);
        }

        public static NegociationCommercant DeNom(string nom)
        {
            foreach (var c in tous) if (c && c.Nom == nom) return c;
            return null;
        }
    }
}
