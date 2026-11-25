using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les sortes de services des Fox (toujours ajouter à la FIN : enum sérialisé).
    public enum GenreServiceFox { Habitant, Oeufs, Bete }

    // Une mission due aux Fox : son nom (l'objectif affiché), sa sorte, combien de fois (un seul objectif « nom · 0 / 2 »), une quantité
    // (œufs à chaque fois…). Réglé dans ReglagesRanch > Contrat des Fox.
    [System.Serializable]
    public class ServiceFox
    {
        [Tooltip("Ce que dit l'objectif à gauche (une phrase courte : quoi faire).")]
        public string nom = "Service des Fox";
        public GenreServiceFox genre;
        [Tooltip("Combien de fois la faire (2 : un seul objectif « … · 0 / 2 »).")]
        [Min(1)] public int nombre = 1;
        [Tooltip("La quantité à chaque fois (œufs…).")]
        [Min(1)] public int quantite = 1;
    }

    // Le CONTRAT des Fox (Docs/ContratFox.md ; validé le 2026-11-12/13, ClansMecaniques.md bloc ★) : les Fox rachètent la dette des
    // Hill (Dette.Racheter, dans le dialogue du PATRON) ; en échange le joueur leur doit des services avant une date (8 semaines).
    //  - Les services sont DONNÉS par la secrétaire (2026-11-13, Benjamin : « il parle à la secrétaire et elle lui dit ce qu'il faut
    //    faire ») : chaque MISSION devient un OBJECTIF avec son nom (Benjamin : « n'affiche pas 0/6, affiche chaque mission ») ; une mission
    //    à faire plusieurs fois = un seul objectif « nom · 0 / 2 » (Benjamin : « deux missions pareilles, raccourcis-les »).
    //  - Un service fait (carte de dialogue « Service des Fox : réussi », plus tard les livraisons) : son objectif se coche ; Fox +3,
    //    Hill −1, Reed −1 (réglable). Tous faits : le contrat est rempli.
    //  - La date passée : chaque service pas fait prend une croix rouge ; Fox −10 par service (réglable) ; le contrat est raté. Pas
    //    d'interdiction : les terres des Fox suivent le statut (agence).
    // Posé tout seul dans les mêmes scènes que la dette (ReglagesRanch.scenesAvecDette).
    public class ContratFox : MonoBehaviour
    {
        const string PrefixeObjectif = "contrat_fox_";

        public enum Etat { Aucun, EnCours, Rempli, Rate }

        static ContratFox instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Brancher() => PoseAutomatique.Abonner<ContratFox>("Contrat des Fox", scene =>
        {
            var r = ReglagesRanch.Charges;
            return r && r.scenesAvecDette != null && System.Array.IndexOf(r.scenesAvecDette, scene.name) >= 0;
        });

        [Header("État (lecture en Play)")]
        [SerializeField] Etat etat;
        [Tooltip("La secrétaire a donné les services (leurs objectifs sont affichés).")]
        [SerializeField] bool donnes;
        [Tooltip("Un par service à rendre (chaque mission en compte « nombre », dans l'ordre des réglages) : fait ou non.")]
        [SerializeField] List<bool> faits = new List<bool>();
        [Tooltip("Le dernier jour de jeu pour faire les services.")]
        [SerializeField] int jourLimite;
        [Tooltip("L'argent des habitants que le joueur porte POUR les Fox ($ ; pas dans son argent : il ne peut pas le garder).")]
        [SerializeField] int argentPorte;
        [Tooltip("Combien d'habitants ont payé sans que l'argent soit encore remis au patron (un service chacun, compté à la remise).")]
        [SerializeField] int paiementsPortes;
        [Tooltip("Les maisons des habitants à faire payer (numéro du « Lot » dans le quartier résidentiel), tirées au hasard.")]
        [SerializeField] List<int> maisons = new List<int>();
        [Tooltip("Pour chaque maison : l'habitant a payé.")]
        [SerializeField] List<bool> maisonsPayees = new List<bool>();

        readonly List<GameObject> debiteursPoses = new List<GameObject>();

        Temps temps;

        // ───── Ce que le reste du jeu lit ─────

        public static Etat EtatActuel => instance ? instance.etat : Etat.Aucun;
        public static bool EnCours => EtatActuel == Etat.EnCours;
        public static bool Donnes => instance && instance.donnes;
        public static int ServicesFaits => instance ? instance.faits.FindAll(f => f).Count : 0;
        public static int ServicesDus => instance ? instance.faits.Count : 0;
        public static int ServicesRestants => ServicesDus - ServicesFaits;
        public static int JourLimite => instance ? instance.jourLimite : 0;

        static ReglagesRanch Reglages => ReglagesRanch.Charges;
        static ServiceFox[] Liste => Reglages && Reglages.servicesFox != null ? Reglages.servicesFox : new ServiceFox[0];

        // ───── Le rachat (dialogue du patron : « Les Fox rachètent la dette du joueur ») ─────

        // Possible s'il reste une dette envers les Hill et pas déjà de contrat.
        public static bool PeutRacheter => instance && instance.etat == Etat.Aucun && Dette.Existe && !Dette.Finie;

        public static bool Racheter()
        {
            if (!PeutRacheter || !Dette.Racheter()) return false;
            var r = Reglages;
            instance.etat = Etat.EnCours;
            instance.donnes = false;
            int total = 0;
            foreach (var s in Liste) total += Mathf.Max(1, s.nombre);
            instance.faits = new List<bool>(new bool[Mathf.Max(1, total)]);
            int jours = (r ? Mathf.Max(1, r.semainesContratFox) : 8) * (r ? Mathf.Max(1, r.joursParSemaine) : 7);
            instance.jourLimite = instance.Jour + jours - 1;
            AjouterAuBureau(CleSecretaire, TexteSecretaire);
            return true;
        }

        // Après le rachat, un objectif pour aller voir la secrétaire (2026-11-13, Benjamin : « le joueur peut oublier, partir ») ; coché
        // quand elle donne les services.
        const string CleSecretaire = "contrat_fox_secretaire", TexteSecretaire = "Parler à la secrétaire des Fox";

        // ───── Les services donnés (dialogue de la secrétaire : « Donner les services des Fox ») ─────

        public static bool PeutDonner => EnCours && !instance.donnes;

        public static bool DonnerServices()
        {
            if (!PeutDonner) return false;
            instance.donnes = true;
            Objectifs.Cocher(CleSecretaire);
            instance.Afficher();
            instance.ChoisirMaisons();
            instance.PoserDebiteurs();
            return true;
        }

        // ───── Les maisons des habitants (2026-11-13, Benjamin : « prends une maison au hasard pour la mission ») ─────

        // Les maisons du quartier résidentiel des Fox (QuartierResidentiel).
        static List<Transform> Lots() => QuartierResidentiel.Lots();

        // Une maison différente par habitant à faire payer, au hasard.
        void ChoisirMaisons()
        {
            maisons.Clear();
            maisonsPayees.Clear();
            int n = 0;
            foreach (var s in Liste) if (s.genre == GenreServiceFox.Habitant) n += Mathf.Max(1, s.nombre);
            var libres = new List<int>();
            for (int i = 0; i < Lots().Count; i++) libres.Add(i);
            for (int k = 0; k < n && libres.Count > 0; k++)
            {
                int j = Random.Range(0, libres.Count);
                maisons.Add(libres[j]);
                maisonsPayees.Add(false);
                libres.RemoveAt(j);
            }
            if (n > 0 && maisons.Count == 0) Debug.LogWarning("Ranch : contrat des Fox : pas de maison (« Lot » sous « Quartier résidentiel ») dans la scène pour les habitants à faire payer.");
        }

        // Chaque habitant attend sur le porche de sa maison, face à la rue (le prefab de la liste ReglagesRanch.habitantsDebiteursFox, un
        // différent par maison tant qu'il y en a : chacun sa fiche).
        void PoserDebiteurs()
        {
            foreach (var d in debiteursPoses) if (d) Destroy(d);
            debiteursPoses.Clear();
            var r = Reglages;
            var modeles = r ? r.habitantsDebiteursFox : null;
            if (maisons.Count == 0) return;
            if (modeles == null || modeles.Length == 0)
            {
                Debug.LogWarning("Ranch : contrat des Fox : aucun habitant à poser (ReglagesRanch > Contrat des Fox > Habitants Debiteurs Fox ; Ranch > PNJ > Créer le prefab HabitantDebiteurFox).");
                return;
            }
            var lots = Lots();
            for (int k = 0; k < maisons.Count; k++)
            {
                if (maisons[k] < 0 || maisons[k] >= lots.Count) continue;
                var modele = modeles[k % modeles.Length];
                if (!modele) continue;
                var lot = lots[maisons[k]];
                Vector3 place = QuartierResidentiel.DevantPorte(lot);
                var habitant = Instantiate(modele, place, Quaternion.LookRotation(lot.forward, Vector3.up));
                habitant.name = $"{modele.name} (maison {maisons[k]})";
                var debiteur = habitant.GetComponentInChildren<DebiteurFox>(true);
                if (!debiteur) debiteur = habitant.AddComponent<DebiteurFox>();
                debiteur.Habiter(maisons[k]);
                debiteursPoses.Add(habitant);
            }
        }

        public static bool MaisonPayee(int maison)
        {
            if (!instance) return false;
            int k = instance.maisons.IndexOf(maison);
            return k >= 0 && k < instance.maisonsPayees.Count && instance.maisonsPayees[k];
        }

        // ───── Un service fait ─────

        // Le premier service pas encore fait (de cette sorte, si elle est donnée).
        public static bool ServiceReussi(GenreServiceFox? genre = null)
        {
            if (!EnCours || !instance.donnes) return false;
            var liste = Liste;
            int i = -1;
            for (int k = 0; k < instance.faits.Count; k++)
                if (!instance.faits[k] && (genre == null || (MissionDe(k) < liste.Length && liste[MissionDe(k)].genre == genre.Value))) { i = k; break; }
            if (i < 0) return false;
            instance.faits[i] = true;
            int mission = MissionDe(i);
            Objectifs.Ajouter(PrefixeObjectif + mission, instance.Texte(mission));   // le compte « 1 / 2 »
            if (instance.FaitsDe(mission) >= NombreDe(mission)) Objectifs.Cocher(PrefixeObjectif + mission);
            var r = Reglages;
            var joueur = Object.FindAnyObjectByType<Mains>();
            if (joueur)
            {
                StatutSocial.Changer(joueur, Clan.Fox, r ? r.gainFoxParService : 3);
                StatutSocial.Changer(joueur, Clan.Hill, -(r ? r.perteHillParServiceFox : 1));
                StatutSocial.Changer(joueur, Clan.Reed, -(r ? r.perteReedParServiceFox : 1));
            }
            if (ServicesRestants <= 0) instance.etat = Etat.Rempli;
            return true;
        }

        // Combien de services de cette sorte restent à faire.
        public static int RestantsDe(GenreServiceFox genre)
        {
            if (!instance) return 0;
            var liste = Liste;
            int n = 0;
            for (int k = 0; k < instance.faits.Count; k++)
            {
                int m = MissionDe(k);
                if (!instance.faits[k] && m < liste.Length && liste[m].genre == genre) n++;
            }
            return n;
        }

        // ───── L'argent des habitants (2026-11-13, Benjamin : « il récupère la somme et doit l'emmener au patron ; il ne peut pas garder
        // les sous ») ─────

        public static int ArgentPorte => instance ? instance.argentPorte : 0;
        public static bool ArgentARemettre => instance && instance.paiementsPortes > 0;

        // Faire payer un habitant a un sens : contrat en cours, services donnés, et encore un habitant à faire payer (ceux déjà portés compris).
        public static bool PeutEncaisser => EnCours && instance.donnes && RestantsDe(GenreServiceFox.Habitant) - instance.paiementsPortes > 0;

        // Un habitant paie : la somme est portée pour les Fox ; objectif « Rapporter l'argent au patron des Fox ».
        public static bool Encaisser(DebiteurFox habitant)
        {
            if (!PeutEncaisser || !habitant || !habitant.Doit) return false;
            int k = instance.maisons.IndexOf(habitant.Maison);
            if (k < 0) return false;
            instance.maisonsPayees[k] = true;
            instance.argentPorte += Mathf.Max(0, habitant.Somme);
            instance.paiementsPortes++;
            AjouterAuBureau(CleArgent, TexteArgent);
            return true;
        }

        // Le joueur remet l'argent au PATRON : un service « Habitant » par paiement porté ; l'objectif de l'argent se coche.
        public static bool RemettreArgent()
        {
            if (!EnCours || !ArgentARemettre) return false;
            int n = instance.paiementsPortes;
            instance.paiementsPortes = 0;
            instance.argentPorte = 0;
            Objectifs.Cocher(CleArgent);
            for (int i = 0; i < n; i++) ServiceReussi(GenreServiceFox.Habitant);
            return true;
        }

        const string CleArgent = "contrat_fox_argent", TexteArgent = "Rapporter l'argent au patron des Fox";

        // Les tâches qui se font au bureau des Fox (la secrétaire, le patron) : leur lieu sur la boussole est l'agence, le bâtiment
        // « FOX REALTY » de Beckwood (2026-11-18 : les tâches suivies ont leur repère). Les services eux-mêmes n'ont pas encore de lieu.
        public const string NomAgence = "FOX REALTY";
        static Transform agence;

        static void AjouterAuBureau(string cle, string texte)
        {
            Objectifs.Ajouter(cle, texte);
            if (!agence)
            {
                var a = GameObject.Find(NomAgence);
                agence = a ? a.transform : null;
            }
            if (agence) Objectifs.Placer(cle, agence);
        }

        // ───── La sauvegarde ─────

        // état, donnés (1), jour limite, argent porté, paiements portés, nombre de services puis un par service (1 = fait), puis pour
        // chaque maison d'habitant : son numéro et payée (1) (null : pas de contrat ici)
        public static int[] Instantane()
        {
            if (!instance) return null;
            var v = new List<int> { (int)instance.etat, instance.donnes ? 1 : 0, instance.jourLimite, instance.argentPorte, instance.paiementsPortes, instance.faits.Count };
            foreach (bool f in instance.faits) v.Add(f ? 1 : 0);
            for (int k = 0; k < instance.maisons.Count; k++)
            {
                v.Add(instance.maisons[k]);
                v.Add(k < instance.maisonsPayees.Count && instance.maisonsPayees[k] ? 1 : 0);
            }
            return v.ToArray();
        }

        public static void Restaurer(int[] valeurs)
        {
            if (!instance || valeurs == null || valeurs.Length < 6) return;
            instance.etat = (Etat)valeurs[0];
            instance.donnes = valeurs[1] == 1;
            instance.jourLimite = valeurs[2];
            instance.argentPorte = valeurs[3];
            instance.paiementsPortes = valeurs[4];
            int n = Mathf.Clamp(valeurs[5], 0, valeurs.Length - 6);
            instance.faits = new List<bool>();
            for (int i = 0; i < n; i++) instance.faits.Add(valeurs[6 + i] == 1);
            instance.maisons.Clear();
            instance.maisonsPayees.Clear();
            for (int i = 6 + n; i + 1 < valeurs.Length; i += 2)
            {
                instance.maisons.Add(valeurs[i]);
                instance.maisonsPayees.Add(valeurs[i + 1] == 1);
            }
            if (instance.etat == Etat.EnCours && instance.donnes) { instance.Afficher(); instance.PoserDebiteurs(); }
            else if (instance.etat == Etat.EnCours) AjouterAuBureau(CleSecretaire, TexteSecretaire);
            if (instance.etat == Etat.EnCours && instance.paiementsPortes > 0) AjouterAuBureau(CleArgent, TexteArgent);
        }

        // ───── Le temps qui passe ─────

        int Jour => temps ? temps.Jour : 1;

        void Awake()
        {
            if (instance && instance != this) { Destroy(this); return; }
            instance = this;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void Start() => temps = FindAnyObjectByType<Temps>();

        void Update()
        {
            if (etat != Etat.EnCours || Jour <= jourLimite) return;
            // la date est passée : chaque service pas fait coûte chez les Fox
            etat = Etat.Rate;
            int manquants = ServicesRestants;
            for (int m = 0; donnes && m < Liste.Length; m++)
                if (FaitsDe(m) < NombreDe(m)) Objectifs.Echouer(PrefixeObjectif + m, Texte(m));
            // jamais allé voir la secrétaire : son objectif ne peut plus se faire, il prend une croix lui aussi (2026-11-17, audit : il
            // restait affiché pour toujours ; rechargé en « raté », il n'est plus remis)
            if (!donnes) Objectifs.Echouer(CleSecretaire, TexteSecretaire);
            if (paiementsPortes > 0) Objectifs.Echouer(CleArgent, TexteArgent);   // trop tard : l'argent n'est plus attendu
            paiementsPortes = 0;
            argentPorte = 0;
            var joueur = FindAnyObjectByType<Mains>();
            float perte = (Reglages ? Reglages.perteFoxParServiceManque : 10f) * manquants;
            if (joueur && perte > 0f) StatutSocial.Changer(joueur, Clan.Fox, -perte);
            Debug.Log($"Ranch : contrat des Fox raté ({ServicesFaits}/{ServicesDus}) : Fox -{perte}.");
        }

        // ───── Les missions (un objectif chacune) ─────

        static int NombreDe(int mission) => mission < Liste.Length ? Mathf.Max(1, Liste[mission].nombre) : 1;

        // La mission d'un service (les services sont rangés mission par mission, « nombre » chacune).
        static int MissionDe(int service)
        {
            int debut = 0;
            for (int m = 0; m < Liste.Length; m++)
            {
                debut += NombreDe(m);
                if (service < debut) return m;
            }
            return Mathf.Max(0, Liste.Length - 1);
        }

        int FaitsDe(int mission)
        {
            int n = 0;
            for (int i = 0; i < faits.Count; i++) if (faits[i] && MissionDe(i) == mission) n++;
            return n;
        }

        // « Livrer des bêtes aux Fox · 1 / 2 » (le « · » sépare : le nom se traduit seul) ; une mission à faire une fois : son nom seul.
        string Texte(int mission)
        {
            string nom = mission < Liste.Length ? Liste[mission].nom : "Service des Fox";
            int n = NombreDe(mission);
            return n > 1 ? $"{nom} · {FaitsDe(mission)} / {n}" : nom;
        }

        // Un objectif par mission pas encore finie.
        void Afficher()
        {
            for (int m = 0; m < Liste.Length; m++)
                if (FaitsDe(m) < NombreDe(m)) Objectifs.Ajouter(PrefixeObjectif + m, Texte(m));
        }
    }
}
