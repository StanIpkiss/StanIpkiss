using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Ranch
{
    // ───── Les données d'une partie de playtest (ce qui est écrit dans le fichier JSON) ─────

    // Un achat : ce qui a été acheté, combien, à quel prix, quand, et ce qu'il restait ensuite.
    // Sans lui : on saurait combien on a dépensé, mais pas en quoi ni à quel moment de la partie.
    [Serializable]
    public class AchatPlaytest
    {
        public string nom;
        public int quantite;
        public int prixUnitaire;
        public int total;
        // Minute de JEU (le temps qui tient compte de Time.timeScale), depuis le début de la partie.
        public float minuteJeu;
        public int argentRestant;
    }

    // L'argent gagné pour une source (« Œuf », « Vente de vache »…). Une liste et non un dictionnaire, parce que
    // JsonUtility ne sait pas écrire les dictionnaires.
    [Serializable]
    public class GainPlaytest
    {
        public string source;
        public int montant;
    }

    // Toute une partie : c'est ce qui est écrit dans le JSON, un fichier par partie.
    [Serializable]
    public class SessionPlaytest
    {
        public string dateDebut;
        public string dateFin;
        public string scene;
        // Temps réel (l'horloge du joueur) et temps de jeu (Time.time : accélère avec Time.timeScale, s'arrête en pause).
        public float dureeReelleSecondes;
        public float dureeJeuSecondes;
        public int argentDepart;
        public int argentActuel;
        public int totalDepense;
        public int totalGagne;
        public List<GainPlaytest> gainsParSource = new List<GainPlaytest>();
        public List<AchatPlaytest> achats = new List<AchatPlaytest>();
    }

    // Le suivi de partie pour les playtests (scène « Bac à sable ») : il note l'argent de départ, tout ce qui est dépensé
    // et gagné, le temps de jeu et chaque achat, et l'écrit sur le disque (JSON + CSV des achats) pour l'analyser ensuite.
    // Il ne change rien au jeu : il se contente d'être prévenu (voir les appels « PlaytestTracker.Noter… » dans
    // MenuMagasin, Acheteur et Employe). Se pose tout seul dans la scène BacASable ; pour l'avoir ailleurs, l'ajouter à
    // un objet de la scène.
    // [F9] : résumé dans la console. Fichiers : Application.persistentDataPath/Playtests/.
    public class PlaytestTracker : MonoBehaviour
    {
        const Key ToucheResume = Key.F9;
        // Sans cette sauvegarde régulière, un plantage ou un arrêt brutal ferait perdre ce qui s'est passé depuis le dernier achat.
        const float SecondesEntreSauvegardes = 30f;

        // Le tracker de la partie en cours (null : pas de suivi, et tout appel statique est sans effet).
        public static PlaytestTracker Instance { get; private set; }

        // ───── Mise en place ─────

        // À chaque Play, on repart de zéro (même sans rechargement du code).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Vider() => Instance = null;

        // Sans cet abonnement, le tracker ne se créerait pas : on le pose dès que la scène Bac à sable est chargée.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        // (et dans la carte principale depuis le 2026-11-16 : mesurer la tranche jouable)
        static void Abonner() => PoseAutomatique.Abonner<PlaytestTracker>("PlaytestTracker", scene => !Instance && (scene.name == ScenesRanch.BacASable || ScenesRanch.EstCartePrincipale(scene.name)));

        // ───── Appels depuis le jeu (sans effet s'il n'y a pas de tracker) ─────

        // Un achat de « quantite » exemplaires de « nom », à « prix » € pièce (déjà payés : l'argent restant est lu ici).
        public static void NoterAchat(string nom, int quantite, int prix)
        {
            if (Instance) Instance.RegisterPurchase(nom, quantite, prix);
        }

        // De l'argent gagné (une vente) : « montant » €, venu de « source » (« Œuf », « Vente de vache »…).
        public static void NoterGain(int montant, string source)
        {
            if (Instance) Instance.RegisterEarning(montant, source);
        }

        // ───── L'état de la partie ─────

        SessionPlaytest session;
        // Le total gagné par source, pendant la partie (converti en liste au moment d'écrire).
        readonly Dictionary<string, int> gains = new Dictionary<string, int>();
        // L'heure réelle et l'heure de jeu au début de la partie : sans elles, les durées partiraient du lancement de Unity.
        float debutReel, debutJeu;
        string fichierJson, fichierCsv;
        bool argentDepartNote;

        void Awake()
        {
            if (Instance && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            // Le tracker reste quand on change de scène : la partie n'est pas coupée en morceaux.
            DontDestroyOnLoad(gameObject);
            debutReel = Time.realtimeSinceStartup;
            debutJeu = Time.time;
            session = new SessionPlaytest
            {
                dateDebut = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                scene = SceneManager.GetActiveScene().name,
            };
            string dossier = Path.Combine(Application.persistentDataPath, "Playtests");
            string nomFichier = "playtest_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            fichierJson = Path.Combine(dossier, nomFichier + ".json");
            fichierCsv = Path.Combine(dossier, nomFichier + "_achats.csv");
            // Sans ce message, on ne saurait pas où aller chercher les fichiers.
            Debug.Log($"Ranch : playtest : fichiers dans « {dossier} » (partie : {nomFichier}).");
        }

        IEnumerator Start()
        {
            // Un doublon (détruit dans Awake) ne fait rien : sans cela il écrirait dans une session vide.
            if (Instance != this) yield break;
            // L'argent de départ est lu APRÈS la reprise d'une sauvegarde (2026-11-17, audit : lu une image plus tard, en même temps que
            // Sauvegarde.Start relit son fichier, il notait parfois l'argent de départ au lieu de celui de la partie reprise). La
            // sauvegarde décide une image après son Start (Sauvegarde.Reprise passe à vrai à ce moment-là) : deux images plus tard, elle a
            // fini ou elle est en cours ; on attend alors qu'elle ait fini.
            yield return null;
            yield return null;
            // (30 s réelles au plus : une reprise coupée sans remettre Reprise ne bloque pas le suivi pour tout le Play)
            float limite = Time.realtimeSinceStartup + 30f;
            while (Sauvegarde.Reprise && Time.realtimeSinceStartup < limite) yield return null;
            if (!argentDepartNote) RegisterStartMoney(Argent.Solde);
            // Sauvegarde régulière, en temps réel (elle continue même si Time.timeScale est à 0).
            var attente = new WaitForSecondsRealtime(SecondesEntreSauvegardes);
            while (true)
            {
                yield return attente;
                Sauvegarder();
            }
        }

        // ───── Ce qu'on enregistre ─────

        // L'argent avec lequel la partie commence (appelé une fois, au lancement).
        public void RegisterStartMoney(int montant)
        {
            argentDepartNote = true;
            session.argentDepart = montant;
            session.argentActuel = montant;
            Sauvegarder();
        }

        // Un achat : on ajoute une ligne à la liste (nom, quantité, prix, minute de jeu, argent restant) et au total dépensé.
        public void RegisterPurchase(string nom, int quantite, int prix)
        {
            if (quantite <= 0) return;
            int total = quantite * prix;
            session.totalDepense += total;
            session.achats.Add(new AchatPlaytest
            {
                nom = nom,
                quantite = quantite,
                prixUnitaire = prix,
                total = total,
                minuteJeu = MinuteDeJeu,
                // Le jeu a déjà retiré l'argent quand on est prévenu : le solde est donc ce qui reste après l'achat.
                argentRestant = Argent.Solde,
            });
            // À chaque achat : sans ça, on perdrait les achats faits depuis la dernière sauvegarde en cas d'arrêt brutal.
            Sauvegarder();
        }

        // De l'argent gagné : on l'ajoute au total gagné et au total de sa source.
        public void RegisterEarning(int montant, string source)
        {
            if (montant <= 0) return;
            session.totalGagne += montant;
            source = string.IsNullOrWhiteSpace(source) ? "Autre" : source;
            gains.TryGetValue(source, out int deja);
            gains[source] = deja + montant;
        }

        // La partie en cours, à jour (pour l'afficher dans le menu de partie).
        public SessionPlaytest SessionCourante
        {
            get
            {
                // Le menu de partie la lit à chaque événement d'interface : recalculée deux fois par seconde au plus.
                if (Time.realtimeSinceStartup - derniereMiseAJour >= 0.5f) MettreAJourSession();
                return session;
            }
        }
        float derniereMiseAJour = float.NegativeInfinity;

        float MinuteDeJeu => (Time.time - debutJeu) / 60f;

        // ───── Écrire sur le disque ─────

        // Remet la session à jour (durées, argent actuel, gains par source) puis écrit le JSON et le CSV des achats.
        // Les erreurs d'écriture sont signalées sans arrêter le jeu : un disque plein ne doit pas casser le playtest.
        void Sauvegarder()
        {
            if (session == null) return;
            MettreAJourSession();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(fichierJson));
                File.WriteAllText(fichierJson, JsonUtility.ToJson(session, true), Encoding.UTF8);
                File.WriteAllText(fichierCsv, Csv(), new UTF8Encoding(true));
            }
            catch (Exception erreur)
            {
                Debug.LogWarning($"Ranch : playtest : écriture impossible ({erreur.Message}).");
            }
        }

        // Met les durées, l'argent actuel et les gains par source à jour dans la session (avant de l'écrire ou de la copier).
        void MettreAJourSession()
        {
            derniereMiseAJour = Time.realtimeSinceStartup;
            session.dateFin = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            session.dureeReelleSecondes = Time.realtimeSinceStartup - debutReel;
            session.dureeJeuSecondes = Time.time - debutJeu;
            session.argentActuel = Argent.Solde;
            session.gainsParSource.Clear();
            foreach (var g in gains) session.gainsParSource.Add(new GainPlaytest { source = g.Key, montant = g.Value });
        }

        // ───── Avec les sauvegardes de partie (menu de partie) ─────

        // Une copie de la partie en cours, à ranger dans une sauvegarde. Une copie (et non la session elle-même) : sans cela,
        // la sauvegarde changerait en même temps que la partie continue.
        public SessionPlaytest Instantane()
        {
            MettreAJourSession();
            return JsonUtility.FromJson<SessionPlaytest>(JsonUtility.ToJson(session));
        }

        // Une partie chargée : le suivi reprend là où elle en était (argent de départ, achats, gains, durées), et s'écrit
        // dans de nouveaux fichiers. Sans cela, les statistiques d'une partie chargée seraient celles de la partie
        // précédente.
        public void Restaurer(SessionPlaytest sauvee)
        {
            if (sauvee == null) return;
            session = JsonUtility.FromJson<SessionPlaytest>(JsonUtility.ToJson(sauvee));
            gains.Clear();
            foreach (var g in session.gainsParSource) gains[g.source] = g.montant;
            // Les durées continuent là où la partie sauvegardée s'était arrêtée.
            debutReel = Time.realtimeSinceStartup - session.dureeReelleSecondes;
            debutJeu = Time.time - session.dureeJeuSecondes;
            argentDepartNote = true;
            string nomFichier = "playtest_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + "_reprise";
            string dossier = Path.GetDirectoryName(fichierJson);
            fichierJson = Path.Combine(dossier, nomFichier + ".json");
            fichierCsv = Path.Combine(dossier, nomFichier + "_achats.csv");
            Sauvegarder();
        }

        // La liste des achats en CSV pour Google Sheets : séparateur « ; », nombres décimaux avec une virgule. L'encodage
        // UTF-8 avec marque (BOM) évite que les accents (« Œuf ») s'affichent de travers à l'ouverture.
        string Csv()
        {
            var fr = new CultureInfo("fr-FR");
            var texte = new StringBuilder();
            texte.AppendLine("nom;quantite;prix_unitaire;total;minute_jeu;argent_restant");
            foreach (var a in session.achats)
            {
                // Un « ; » ou un guillemet dans un nom casserait les colonnes : on le met entre guillemets.
                string nom = a.nom.Contains(";") || a.nom.Contains("\"") ? "\"" + a.nom.Replace("\"", "\"\"") + "\"" : a.nom;
                texte.AppendLine(string.Join(";", nom, a.quantite.ToString(fr), a.prixUnitaire.ToString(fr), a.total.ToString(fr),
                    a.minuteJeu.ToString("0.00", fr), a.argentRestant.ToString(fr)));
            }
            return texte.ToString();
        }

        // ───── Débogage ─────

        void Update()
        {
            var clavier = Keyboard.current;
            if (clavier != null && clavier[ToucheResume].wasPressedThisFrame) AfficherResume();
        }

        // Le résumé dans la console : argent de départ, dépensé, gagné (par source), temps, et chaque achat avec sa minute.
        public void AfficherResume()
        {
            var fr = new CultureInfo("fr-FR");
            var texte = new StringBuilder();
            texte.AppendLine("Ranch : ───── Résumé du playtest ─────");
            texte.AppendLine($"Argent de départ : {session.argentDepart} €   Argent actuel : {Argent.Solde} €");
            texte.AppendLine($"Dépensé : {session.totalDepense} €   Gagné : {session.totalGagne} €");
            foreach (var g in gains) texte.AppendLine($"   gagné « {g.Key} » : {g.Value} €");
            texte.AppendLine($"Temps réel : {Formats.Duree(Time.realtimeSinceStartup - debutReel)}   Temps de jeu : {Formats.Duree(Time.time - debutJeu)}");
            texte.AppendLine($"Achats ({session.achats.Count}) :");
            foreach (var a in session.achats)
                texte.AppendLine($"   min {a.minuteJeu.ToString("0.0", fr)} : {a.quantite} × {a.nom} à {a.prixUnitaire} € = {a.total} € (reste {a.argentRestant} €)");
            texte.AppendLine($"Fichier : {fichierJson}");
            Debug.Log(texte.ToString());
        }

        // À la fermeture : la dernière sauvegarde, pour que le fichier contienne la fin de la partie.
        void OnApplicationQuit() => Sauvegarder();
    }
}
