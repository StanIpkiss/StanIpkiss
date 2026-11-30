using UnityEngine;

namespace Ranch
{
    // La DETTE envers les Hill (Docs/Dette.md ; 2026-11-13, Benjamin : 4 800 $, 1 600 $ par semaine, 3 semaines).
    //  - Le joueur paie à la banque : le dialogue du banquier, par les cartes « La dette » (PontYarn). Il CHOISIT de payer ou non.
    //  - Chaque semaine (ReglagesRanch.joursParSemaine jours de jeu), une échéance à payer avant la fin du dernier jour (le passage au jour
    //    suivant, en dormant). Payer plus est possible : la dette baisse d'autant.
    //  - Échéance manquée : le montant non payé passe sur l'échéance suivante, plus une pénalité (% du manque) ajoutée à la dette.
    //    (Les saisies de bêtes par les Hill : une étape à part, pas encore.)
    //  - Objectif à gauche (et sur le téléphone) : « Payer la banque : 1 600 $ avant dimanche » ; coché quand l'échéance de la semaine est payée ; croix rouge si elle est manquée.
    // Posé tout seul dans les scènes de ReglagesRanch.scenesAvecDette (la carte principale). Un seul pour la partie (coop : la dette du
    // ranch, comme l'argent).
    public class Dette : MonoBehaviour
    {
        public const string CleObjectif = "dette_hill";
        const string TexteObjectifCourt = "Payer la banque";
        // « Payer la banque : 1 600 $ avant dimanche » (2026-11-18, Benjamin : un vrai but, avec le montant et le jour) : ce qui reste à payer
        // cette semaine et le nom du dernier jour (Temps.NomDuJour : le jour 1 est un lundi). Réécrit quand le montant change.
        string TexteObjectif => ResteCetteSemaine > 0
            ? $"Payer la banque : {Montant(ResteCetteSemaine)} $ avant {Temps.NomDuJour(JourLimite)}"
            : TexteObjectifCourt;
        string texteAffiche;

        static Dette instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Brancher() => PoseAutomatique.Abonner<Dette>("Dette envers les Hill", scene =>
        {
            var r = ReglagesRanch.Charges;
            return r && r.scenesAvecDette != null && System.Array.IndexOf(r.scenesAvecDette, scene.name) >= 0;
        });

        [Header("État (lecture en Play)")]
        [SerializeField] int restant;
        [Tooltip("Ce qu'il faut payer cette semaine (échéance + ce qui reste des semaines manquées).")]
        [SerializeField] int aPayerSemaine;
        [SerializeField] int payeSemaine;
        [Tooltip("Numéro de la semaine en cours (0 = la première).")]
        [SerializeField] int semaine;
        [Tooltip("Échéances manquées depuis le début.")]
        [SerializeField] int retards;
        [Tooltip("Les Fox ont racheté la dette (le joueur leur doit des services : ContratFox).")]
        [SerializeField] bool rachetee;
        [Tooltip("Les Reed l'ont effacée (la voiture volée pour eux : VolReed).")]
        [SerializeField] bool effacee;

        Temps temps;
        ReglagesRanch reglages;
        bool commencee;
        enum EtatObjectif { Aucun, APayer, Paye, Finie }
        EtatObjectif etatObjectif;
        float reafficherA = -1f;

        // ───── Ce que le reste du jeu lit ─────

        // Vrai dans une scène où la dette compte (même payée).
        public static bool Existe => instance;
        public static int Restant => instance ? instance.restant : 0;
        public static bool Finie => instance && instance.restant <= 0;
        // Ce qui reste à payer cette semaine (0 : l'échéance est payée).
        public static int ResteCetteSemaine => instance ? Mathf.Max(0, Mathf.Min(instance.aPayerSemaine - instance.payeSemaine, instance.restant)) : 0;
        public static bool EcheancePayee => instance && ResteCetteSemaine <= 0;
        public static int Retards => instance ? instance.retards : 0;
        // Une échéance manquée n'est pas encore rattrapée : ce qu'il doit cette semaine dépasse l'échéance normale.
        public static bool EnRetard => instance && !EcheancePayee && instance.aPayerSemaine > Mathf.Min(instance.Echeance, instance.restant);
        // Le dernier jour de jeu pour payer l'échéance de la semaine.
        public static int JourLimite => instance ? (instance.semaine + 1) * instance.JoursParSemaine : 0;
        // Un montant comme il s'affiche dans les dialogues : « 4 800 ».
        public static string Montant(int montant) => montant.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", " ");

        int JoursParSemaine => reglages ? Mathf.Max(1, reglages.joursParSemaine) : 7;
        int SemaineActuelle => temps ? (temps.Jour - 1) / JoursParSemaine : 0;
        int Echeance => reglages ? reglages.echeanceParSemaine : 1000;

        // ───── Payer (le banquier, le dialogue) ─────

        // Paie ce montant (borné à la dette) ; faux s'il n'y a rien à payer ou pas assez d'argent (rien n'est pris).
        public static bool Payer(int montant)
        {
            if (!instance) return false;
            montant = Mathf.Min(montant, instance.restant);
            if (montant <= 0 || !Argent.Depenser(montant)) return false;
            instance.restant -= montant;
            instance.payeSemaine += montant;
            PlaytestTracker.NoterAchat("Banque : dette des Hill", 1, montant);
            instance.MettreAJourObjectif();
            return true;
        }

        public static bool PayerEcheance() => ResteCetteSemaine > 0 && Payer(ResteCetteSemaine);
        public static bool ToutRembourser() => Payer(Restant);

        // ───── Les Fox rachètent la dette (2026-11-13, ClansMecaniques.md bloc ★) ─────
        // Ils paient les Hill : plus rien à la banque ; l'objectif « Payer la banque » se COCHE (2026-11-13, Benjamin : « il faut que le
        // joueur ait un feedback qu'il n'a plus la dette chez les Hill ») ; le joueur doit des services aux Fox (ContratFox).
        public static bool Rachetee => instance && instance.rachetee;

        public static bool Racheter()
        {
            if (!instance || instance.restant <= 0) return false;
            instance.restant = 0;
            instance.rachetee = true;
            instance.reafficherA = -1f;
            instance.etatObjectif = EtatObjectif.Finie;
            Objectifs.Ajouter(CleObjectif, instance.texteAffiche ?? TexteObjectifCourt);   // (déjà affiché d'habitude ; sinon il apparaît pour être coché)
            Objectifs.Cocher(CleObjectif);
            return true;
        }

        // ───── Les Reed l'effacent (2026-11-14, ClansMecaniques.md bloc ★ ; VolReed) ─────
        // La voiture volée est arrivée à leur casse : ils règlent l'affaire avec les Hill, la dette est à 0 ; l'objectif « Payer la banque »
        // se coche (comme le rachat des Fox). Rien à rendre ensuite.
        public static bool EffaceeParReed => instance && instance.effacee;

        public static bool EffacerParReed()
        {
            if (!instance || instance.restant <= 0) return false;
            instance.restant = 0;
            instance.effacee = true;
            instance.reafficherA = -1f;
            instance.etatObjectif = EtatObjectif.Finie;
            Objectifs.Ajouter(CleObjectif, instance.texteAffiche ?? TexteObjectifCourt);
            Objectifs.Cocher(CleObjectif);
            return true;
        }

        // ───── La sauvegarde ─────

        // Ce que la sauvegarde garde : restant, à payer cette semaine, payé cette semaine, semaine, retards, rachetée par les Fox (1),
        // effacée par les Reed (1), échéances manquées de suite (null : pas de dette ici).
        public static int[] Instantane() => instance
            ? new[] { instance.restant, instance.aPayerSemaine, instance.payeSemaine, instance.semaine, instance.retards, instance.rachetee ? 1 : 0, instance.effacee ? 1 : 0, instance.manquesDeSuite }
            : null;

        // valeurs null ou incomplètes : une sauvegarde d'avant la dette.
        public static void Restaurer(int[] valeurs)
        {
            if (!instance) return;
            instance.Preparer();
            if (valeurs != null && valeurs.Length >= 5)
            {
                instance.restant = valeurs[0];
                instance.aPayerSemaine = valeurs[1];
                instance.payeSemaine = valeurs[2];
                instance.semaine = valeurs[3];
                instance.retards = valeurs[4];
                instance.rachetee = valeurs.Length >= 6 && valeurs[5] == 1;
                instance.effacee = valeurs.Length >= 7 && valeurs[6] == 1;
                instance.manquesDeSuite = valeurs.Length >= 8 ? valeurs[7] : 0;
            }
            else
            {
                // Une sauvegarde d'avant la dette : elle commence maintenant, à la semaine du jour sauvé, sans retard compté.
                instance.semaine = instance.SemaineActuelle;
            }
            instance.etatObjectif = EtatObjectif.Aucun;
            instance.MettreAJourObjectif();
        }

        // ───── La semaine qui passe ─────

        void Awake()
        {
            if (instance && instance != this) { Debug.LogWarning("Ranch : deux Dette dans la scène, la seconde est retirée.", this); Destroy(this); return; }
            instance = this;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void Start() => Preparer();

        void Preparer()
        {
            if (commencee) return;
            commencee = true;
            reglages = ReglagesRanch.Charges;
            temps = FindAnyObjectByType<Temps>();
            if (!temps) Debug.LogWarning("Ranch : pas d'horloge (Temps) dans la scène : la dette reste à la semaine 1.", this);
            restant = reglages ? reglages.detteDepart : 3000;
            semaine = SemaineActuelle;
            aPayerSemaine = Mathf.Min(Echeance, restant);
            payeSemaine = 0;
            retards = 0;
            MettreAJourObjectif();
        }

        void Update()
        {
            if (!commencee) return;
            while (semaine < SemaineActuelle) FinirSemaine();
            NotifierRetards();
            if (reafficherA >= 0f && Time.time >= reafficherA)
            {
                reafficherA = -1f;
                etatObjectif = EtatObjectif.Aucun;
                MettreAJourObjectif();
            }
        }

        // La fin d'une semaine (le joueur a dormi après le dernier jour) : l'échéance est payée, ou manquée.
        void FinirSemaine()
        {
            semaine++;
            if (restant <= 0) return;
            int manque = Mathf.Max(0, Mathf.Min(aPayerSemaine - payeSemaine, restant));
            payeSemaine = 0;
            if (manque > 0)
            {
                retards++;
                // LES SAISIES (validé le 2026-11-13, codé le 2026-11-29 : « appliquer les saisies dans la carte principale ») : 1re échéance
                // manquée = la pénalité seulement ; dès la 2e DE SUITE, une saisie par semaine manquée : les Hill viennent prendre sa bête la
                // plus chère (VolsDesHill, comme un vol) ; sa valeur est retirée de la dette si elle part avec eux
                manquesDeSuite++;
                if (manquesDeSuite >= 2) VolsDesHill.DemanderSaisie();
                int penalite = Mathf.RoundToInt(manque * (reglages ? reglages.penaliteRetard : 10f) / 100f);
                restant += penalite;
                aPayerSemaine = Mathf.Min(Echeance + manque + penalite, restant);
                Debug.Log($"Ranch : échéance manquée ({manque} $) : +{penalite} $ de pénalité, dette {restant} $, à payer cette semaine {aPayerSemaine} $.");
                // Le RETOUR attend que le jeu reparte (2026-11-18, Benjamin : « je n'ai aucun feedback de la dette ! » : la semaine passe en
                // dormant, sous l'écran noir du bilan de la nuit, jeu en pause : la croix rouge s'y effaçait sans être vue).
                retardsANotifier.Add((semaine, manque, penalite, aPayerSemaine, JourLimite));
                notifierApres = Time.time + 1f;   // (Time.time ne passe pas pendant le bilan, en pause : 1 s de jeu APRÈS sa fermeture)
                etatObjectif = EtatObjectif.Aucun;
                return;
            }
            manquesDeSuite = 0;   // payée : plus de saisie tant qu'il ne manque pas deux fois de suite
            aPayerSemaine = Mathf.Min(Echeance, restant);
            MettreAJourObjectif();
        }

        [Tooltip("Échéances manquées DE SUITE (à partir de 2 : une saisie par semaine manquée ; une semaine payée le remet à 0).")]
        [SerializeField] int manquesDeSuite;
        public static int ManquesDeSuite => instance ? instance.manquesDeSuite : 0;

        // Une bête saisie est partie avec les Hill : sa valeur est retirée de la dette (et de ce qui reste à payer cette semaine, si elle
        // dépasse ce qui reste en tout).
        public static void RetirerSaisie(int valeur, string nomBete)
        {
            if (!instance || instance.restant <= 0 || valeur <= 0) return;
            int retire = Mathf.Min(valeur, instance.restant);
            instance.restant -= retire;
            instance.aPayerSemaine = Mathf.Min(instance.aPayerSemaine, instance.restant);
            Debug.Log($"Ranch : saisie : {nomBete} (valeur {retire} $) retirée de la dette : il reste {instance.restant} $.");
            instance.MettreAJourObjectif();
        }

        // Le lieu de la tâche (la boussole, 2026-11-18) : la banque des Hill, le bâtiment « HILL NATIONAL BANK » de Beckwood.
        public const string NomBanque = "HILL NATIONAL BANK";
        Transform banque;
        bool banqueCherchee;

        void PlacerObjectif()
        {
            if (!banqueCherchee)
            {
                banqueCherchee = true;
                var b = GameObject.Find(NomBanque);
                banque = b ? b.transform : null;
                if (!banque) Debug.LogWarning($"Ranch : dette : pas de « {NomBanque} » dans la scène : la tâche « Payer la banque » n'a pas de lieu sur la boussole.", this);
            }
            if (banque) Objectifs.Placer(CleObjectif, banque);
        }

        // ───── Le retour d'une échéance manquée, une fois le jeu reparti (le bilan de la nuit fermé) ─────
        // La croix rouge sur la tâche (« Échéance manquée »), puis la tâche de la nouvelle semaine ; et un MESSAGE de la banque sur le
        // téléphone (TelephoneJoueur.MessageRetardBanque : le montant manqué, la pénalité, ce qu'il faut payer et avant quel jour).
        readonly System.Collections.Generic.List<(int semaine, int manque, int penalite, int aPayer, int jourLimite)> retardsANotifier =
            new System.Collections.Generic.List<(int, int, int, int, int)>();

        float notifierApres;

        void NotifierRetards()
        {
            if (retardsANotifier.Count == 0 || Time.timeScale <= 0f || Sauvegarde.Reprise || Time.time < notifierApres) return;
            foreach (var r in retardsANotifier)
                TelephoneJoueur.Recevoir(TelephoneJoueur.CleRetardBanque(r.semaine, r.manque, r.penalite, r.aPayer, r.jourLimite));
            retardsANotifier.Clear();
            Objectifs.Echouer(CleObjectif, "Échéance manquée");
            reafficherA = Time.time + 3.5f;   // la croix rouge s'efface, puis l'objectif de la nouvelle semaine
        }

        void MettreAJourObjectif()
        {
            if (reafficherA >= 0f || retardsANotifier.Count > 0) return;   // la croix d'une échéance manquée est encore là (ou va venir)
            var voulu = restant <= 0 ? EtatObjectif.Finie : ResteCetteSemaine <= 0 ? EtatObjectif.Paye : EtatObjectif.APayer;
            // Un paiement partiel : l'objectif reste, avec le nouveau montant.
            if (voulu == EtatObjectif.APayer && etatObjectif == EtatObjectif.APayer && texteAffiche != TexteObjectif)
            {
                texteAffiche = TexteObjectif;
                Objectifs.Ajouter(CleObjectif, texteAffiche);
                PlacerObjectif();
                return;
            }
            if (voulu == etatObjectif) return;
            var avant = etatObjectif;
            etatObjectif = voulu;
            if (voulu == EtatObjectif.APayer) { Objectifs.Ajouter(CleObjectif, texteAffiche = TexteObjectif); PlacerObjectif(); }
            else if (avant == EtatObjectif.APayer && !rachetee && !effacee) Objectifs.Cocher(CleObjectif);
            else Objectifs.Retirer(CleObjectif);   // une sauvegarde relue (payée ou rachetée) : rien à montrer
        }

        // ───── Essais (clic droit sur le composant, en Play) ─────

        // (fenêtre de debug [F8]) la semaine suivante, sans rien payer de plus
        public static void EssaiSemaineSuivanteSansPayer() { if (instance) instance.EssaiSemaineSuivante(); }

        [ContextMenu("Essai : passer à la semaine suivante")]
        void EssaiSemaineSuivante()
        {
            if (!Application.isPlaying || !temps) return;
            // l'horloge saute au premier jour de la semaine suivante, comme après une nuit
            temps.Restaurer(JourLimite + 1, reglages ? reglages.heureReveil : 6f);
            while (semaine < SemaineActuelle) FinirSemaine();
            Debug.Log($"Ranch : semaine {semaine + 1} ; dette {restant} $, à payer {aPayerSemaine} $, retards {retards}.");
        }

        // Essai (VolReedEditeur…) : la dette de départ, ni rachetée ni effacée, à la semaine en cours.
        public static void EssaiRemettre()
        {
            if (!instance) return;
            instance.restant = instance.reglages ? instance.reglages.detteDepart : 3000;
            instance.rachetee = false;
            instance.effacee = false;
            instance.semaine = instance.SemaineActuelle;
            instance.aPayerSemaine = Mathf.Min(instance.Echeance, instance.restant);
            instance.payeSemaine = 0;
            instance.manquesDeSuite = 0;
            instance.reafficherA = -1f;
            instance.etatObjectif = EtatObjectif.Aucun;
            instance.MettreAJourObjectif();
        }

        [ContextMenu("Essai : donner 2 000 $")]
        void EssaiArgent()
        {
            if (Application.isPlaying) Argent.Ajouter(2000);
        }
    }
}
