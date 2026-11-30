using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Le TÉLÉPHONE de John (2026-11-18, tranche jouable étape 2 ; Docs/Telephone.md). Posé tout seul dans toute scène qui a un joueur.
    //  - [Tab] (ReglagesRanch > Téléphone) le sort ou le range : le téléphone dans la main libre (Telephone), son écran en bas à droite
    //    (EcranTelephone). Sorti, il est INTERACTIF : la souris est libre (le regard ne suit plus), on clique sur ses icônes : « Tâches »
    //    (les objectifs en cours, ceux d'Objectifs) et « Contacts » (Stanley, et ses messages). Pas de téléphone pendant un mini-jeu, un
    //    menu ou une conversation, ni avec un objet à deux mains (son de refus).
    //  - Les MESSAGES (Benjamin : « Stanley envoie un message et non passe un coup de fil ») : un message reçu fait deux petits bips et une
    //    icône bat en bas à droite tant qu'il n'est pas lu ; ses bulles sont les répliques d'un graphe de Ranch > Dialogues (ses textes).
    //    Reçus et lus sont SAUVÉS (Sauvegarde.Partie.messagesRecus / messagesLus) : un message ne revient jamais.
    //  - Le message de STANLEY LE LENDEMAIN MATIN (seulement là où la dette compte : la carte principale) : quand John se lève le jour 2
    //    (ou plus tard, pour une partie d'avant le téléphone).
    public class TelephoneJoueur : MonoBehaviour
    {
        public const string CleMessageStanley = "stanley_lendemain";
        public const string ContactStanley = "Stanley";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Brancher()
        {
            recus.Clear();
            lus.Clear();
            PoseAutomatique.Abonner<TelephoneJoueur>("Téléphone du joueur", scene => FindAnyObjectByType<Mains>() != null);
        }

        // ───── Les messages (reçus dans l'ordre, et lus ; sauvés) ─────

        static readonly List<string> recus = new List<string>();
        static readonly HashSet<string> lus = new HashSet<string>();
        static TelephoneJoueur instance;

        // Les contacts du téléphone (Benjamin : « un icône Contact avec dedans Stanley ») ; la banque (2026-11-18 : ses messages de retard).
        public const string ContactBanque = "Hill National Bank";
        // Et chaque EMPLOYÉ, tant qu'il travaille pour lui (2026-11-25, Benjamin : « au moment d'un recrutement le joueur a le contact de
        // l'employé ; quand il démissionne ou est viré, il n'a plus son contact »).
        public static List<string> Contacts
        {
            get
            {
                contacts.Clear();
                contacts.Add(ContactStanley);
                contacts.Add(ContactBanque);
                foreach (var e in Employe.Tous)
                    if (e && e.Recrute && !string.IsNullOrEmpty(e.Nom) && !contacts.Contains(e.Nom)) contacts.Add(e.Nom);
                // et les employés de ses BOUTIQUES (2026-11-29, Benjamin : « quand on recrute un employé, on a le contact dans son téléphone »)
                foreach (var c in CommerceAVendre.Tous)
                    if (c && c.Achete)
                        foreach (var e in c.Equipe)
                            if (!e.enRoute && !string.IsNullOrEmpty(e.nom) && !contacts.Contains(e.nom)) contacts.Add(e.nom);
                return contacts;
            }
        }
        static readonly List<string> contacts = new List<string>();

        // ───── Un employé de BOUTIQUE prévient (le racket, 2026-11-29, Benjamin : « les messages, je t'ai dit que ça va dans le téléphone…
        // je veux un message dans les messages des contacts ») : « boutique|nom|numéro|sorte|clan|montant » ─────
        // sorte : « arrivent » (le clan est là), « caisse » (ils ont vidé la caisse), « part » (la part de la semaine prise), « arme » (il
        // les a fait partir, arme en main). Le numéro rend chaque message unique (un racket peut revenir le même jour).
        const string PrefixeBoutique = "boutique|";

        public static bool EnvoyerBoutique(string employe, string sorte, Clan clan, int montant = 0)
        {
            if (string.IsNullOrEmpty(employe)) return false;
            return Recevoir($"{PrefixeBoutique}{employe}|{recus.Count}|{sorte}|{clan}|{montant}");
        }

        static bool BullesBoutique(string cle, List<string> bulles)
        {
            if (!cle.StartsWith(PrefixeBoutique)) return false;
            var v = cle.Substring(PrefixeBoutique.Length).Split('|');
            if (v.Length < 5) return true;
            string clan = v[3];
            string montant = int.TryParse(v[4], out int m) ? Dette.Montant(m) : v[4];
            switch (v[2])
            {
                case "arrivent": bulles.Add(Langue.T($"Patron, les {clan} sont là, à la boutique. Viens vite.")); break;
                case "caisse": bulles.Add(Langue.T($"Les {clan} ont vidé la caisse de la boutique : {montant} $ de perdus.")); break;
                case "part": bulles.Add(Langue.T($"Les {clan} sont passés prendre leur part : {montant} $ pris dans la caisse de la boutique.")); break;
                case "arme": bulles.Add(Langue.T($"Les {clan} sont venus à la boutique. Je les ai fait partir.")); break;
            }
            return true;
        }

        // ───── Un employé prévient : les Hill volent des bêtes (VolsDesHill, 2026-11-25) : « vol_hill|nom|jour|loyal|bêtes » ─────
        const string PrefixeVolHill = "vol_hill|";

        public static string CleVolHill(string employe, int jour, bool loyal, int betes) => $"{PrefixeVolHill}{employe}|{jour}|{(loyal ? 1 : 0)}|{betes}";

        static bool BullesVolHill(string cle, List<string> bulles)
        {
            if (!cle.StartsWith(PrefixeVolHill)) return false;
            var v = cle.Substring(PrefixeVolHill.Length).Split('|');
            if (v.Length < 4) return true;
            bool une = v[3] == "1";
            if (v[2] == "1")
            {
                bulles.Add(Langue.T("Les Hill sont là !"));
                bulles.Add(Langue.T(une ? "Ils sont venus voler une de tes bêtes. Viens vite." : "Ils sont venus voler tes bêtes. Viens vite."));
            }
            else bulles.Add(Langue.T(une ? "Les Hill sont venus voler une bête." : "Les Hill sont venus voler des bêtes."));
            return true;
        }

        // ───── Les messages de la banque : une échéance manquée (Dette.NotifierRetards, 2026-11-18, Benjamin : « je n'ai aucun feedback
        // de la dette ! ») ─────
        // Les chiffres sont dans la clé (sauvée avec les messages) : « banque_retard|semaine|manqué|pénalité|à payer|jour limite ».
        const string PrefixeRetardBanque = "banque_retard|";

        public static string CleRetardBanque(int semaine, int manque, int penalite, int aPayer, int jourLimite) =>
            $"{PrefixeRetardBanque}{semaine}|{manque}|{penalite}|{aPayer}|{jourLimite}";

        static bool BullesRetardBanque(string cle, List<string> bulles)
        {
            if (!cle.StartsWith(PrefixeRetardBanque)) return false;
            var v = cle.Substring(PrefixeRetardBanque.Length).Split('|');
            if (v.Length < 5 || !int.TryParse(v[1], out int manque) || !int.TryParse(v[2], out int penalite)
                || !int.TryParse(v[3], out int aPayer) || !int.TryParse(v[4], out int jour)) return true;
            bulles.Add(Langue.T($"Votre échéance n'a pas été payée : {Dette.Montant(manque)} $ manquants."));
            bulles.Add(Langue.T($"Pénalité de retard : {Dette.Montant(penalite)} $, ajoutée à votre dette."));
            bulles.Add(Langue.T($"À payer avant {Temps.NomDuJour(jour)} : {Dette.Montant(aPayer)} $."));
            return true;
        }

        public static bool Recu(string cle) => recus.Contains(cle);
        public static string[] MessagesRecus() => recus.ToArray();
        public static string[] MessagesLus() => new List<string>(lus).ToArray();

        // Une sauvegarde relue : ses messages remplacent ceux de la scène (vide : aucun).
        public static void Restaurer(string[] messagesRecus, string[] messagesLus)
        {
            recus.Clear();
            lus.Clear();
            if (messagesRecus != null) foreach (var m in messagesRecus) if (!string.IsNullOrEmpty(m) && !recus.Contains(m)) recus.Add(m);
            if (messagesLus != null) foreach (var m in messagesLus) if (!string.IsNullOrEmpty(m)) lus.Add(m);
        }

        // Le contact d'un message et le graphe de ses bulles (un seul message pour l'instant).
        static string ContactDe(string cle) => cle == CleMessageStanley || cle == CleMessageRecrutement || cle == CleMessagePaturage ? ContactStanley
            : cle.StartsWith(PrefixeRetardBanque) ? ContactBanque
            : cle.StartsWith(PrefixeVolHill) ? cle.Substring(PrefixeVolHill.Length).Split('|')[0]
            : cle.StartsWith(PrefixeBoutique) ? cle.Substring(PrefixeBoutique.Length).Split('|')[0] : null;
        static GrapheDialogue GrapheDe(string cle)
        {
            var r = ReglagesRanch.Charges;
            if (!r) return null;
            return cle == CleMessageStanley ? r.messageStanley : cle == CleMessageRecrutement ? r.messageRecrutement
                : cle == CleMessagePaturage ? r.messagePaturage : null;
        }

        // ───── Le message du 2e PÂTURAGE (2026-11-27, Benjamin : « quand le joueur achète un 2e pâturage, il reçoit une notification de
        // Stanley : “Si tu vois que tu t'en sors pas trop tout seul, tu peux aller recruter une personne pour ton terrain” ») : une fois,
        // dès que John a ReglagesRanch.paturagesPourMessage pâturages à lui (posés sur ses terrains ou achetés, installés, à installer ou
        // rangés au stock). Texte : le graphe ReglagesRanch.messagePaturage (Ranch > Dialogues). ─────
        public const string CleMessagePaturage = "stanley_paturage";

        static int PaturagesDuJoueur() => PaturagesDuJoueur(out _);

        // LES ENCLOS DE JOHN : pâturages ET poulaillers (2026-11-27, Benjamin : « dès qu'il a 2 choses, pâturage ou poulailler, il reçoit la
        // notif »). Comptés : achetés et posés, posés sur ses terrains, à installer (au PC) et rangés au stock. « detail » : pour la console.
        static int PaturagesDuJoueur(out string detail)
        {
            int paturages = 0, poulaillers = 0, aInstaller = 0, auStock = 0, autres = 0;
            bool SurSesTerrains(Vector3 position)
            {
                foreach (var z in ZoneRanch.Toutes)
                    if (z && z.Contient(position) && ZoneRanch.EstAuJoueur(z)) return true;
                return false;
            }
            foreach (var p in Paturage.Tous)
                if (p) { if (p.Achete || SurSesTerrains(p.transform.position)) paturages++; else autres++; }
            foreach (var p in Poulailler.Tous)
                if (p) { if (p.Rang > 0 || SurSesTerrains(p.transform.position)) poulaillers++; else autres++; }
            foreach (var z in ZoneRanch.Toutes)
            {
                if (!z) continue;
                aInstaller += z.TerrainsEnAttente.Count + z.PoulaillersEnAttente.Count;
                foreach (var element in z.ElementsEnStock)
                    if (element && (element.GetComponent<Paturage>() || element.GetComponent<Poulailler>())) auStock++;
            }
            detail = $"pâturages {paturages}, poulaillers {poulaillers}, à installer {aInstaller}, au stock {auStock} (pas à lui : {autres})";
            return paturages + poulaillers + aInstaller + auStock;
        }

        int dernierCompte = -1;

        void MessagePaturage()
        {
            if (Recu(CleMessagePaturage) || Time.timeSinceLevelLoad < 3f) return;
            // le compte, à chaque changement (2026-11-27 : « je n'ai pas de notif dans ma partie » : savoir ce qui manque)
            int compte = PaturagesDuJoueur(out string detail);
            if (compte != dernierCompte)
            {
                dernierCompte = compte;
                Debug.Log($"Ranch : téléphone : message des 2 enclos : {compte} enclos à John ({detail}) ; il en faut {reglages.paturagesPourMessage}" +
                          $"{(!Dette.Existe ? " ; PAS de dette dans cette scène (pas de message hors de la partie principale)" : "")}{(Sauvegarde.Reprise ? " ; partie en cours de chargement" : "")}.", this);
            }
            if (!Dette.Existe || Sauvegarde.Reprise) return;
            if (compte < Mathf.Max(1, reglages.paturagesPourMessage)) return;
            if (!reglages.messagePaturage)
            {
                if (!avertiSansPaturage)
                    Debug.LogWarning("Ranch : téléphone : le message du 2e pâturage n'a pas de texte (ReglagesRanch > Téléphone > Message Paturage).", this);
                avertiSansPaturage = true;
                return;
            }
            Recevoir(CleMessagePaturage);
            Debug.Log($"Ranch : téléphone : message de Stanley envoyé ({PaturagesDuJoueur()} enclos à John).", this);
        }
        bool avertiSansPaturage;

        // ───── Le message du recrutement (2026-11-18, Benjamin : « quand le joueur achète 2 poulaillers, Stanley explique qu'il peut recruter
        // des personnes ») : une fois, dès que John a acheté ReglagesRanch.poulaillersPourRecrutement poulaillers (installés ou au stock). ─────
        public const string CleMessageRecrutement = "stanley_recrutement";

        static int PoulaillersAchetes()
        {
            int n = 0;
            foreach (var p in Poulailler.Tous) if (p && p.Rang > 0) n++;
            foreach (var z in ZoneRanch.Toutes) if (z) n += z.PoulaillersEnAttente.Count;
            return n;
        }

        void MessageRecrutement()
        {
            if (!Dette.Existe || Recu(CleMessageRecrutement) || Sauvegarde.Reprise || Time.timeSinceLevelLoad < 3f) return;
            if (PoulaillersAchetes() < Mathf.Max(1, reglages.poulaillersPourRecrutement)) return;
            if (!reglages.messageRecrutement)
            {
                if (!avertiSansRecrutement)
                    Debug.LogWarning("Ranch : téléphone : le message du recrutement n'a pas de texte (ReglagesRanch > Téléphone) : lance « Téléphone : préparer ».", this);
                avertiSansRecrutement = true;
                return;
            }
            Recevoir(CleMessageRecrutement);
        }
        bool avertiSansRecrutement;

        // Les bulles reçues de ce contact, dans l'ordre (déjà traduites) : les répliques de chaque message, du Début à la fin.
        public static void Bulles(string contact, List<string> bulles)
        {
            bulles.Clear();
            foreach (var cle in recus)
            {
                if (ContactDe(cle) != contact) continue;
                if (BullesRetardBanque(cle, bulles) || BullesVolHill(cle, bulles) || BullesBoutique(cle, bulles)) continue;
                var g = GrapheDe(cle);
                if (!g) continue;
                var c = g.Destination(g.Debut?.suivante);
                for (int i = 0; c != null && i < 64; i++)
                {
                    if (c.type == GrapheDialogue.TypeCarte.Replique && !string.IsNullOrWhiteSpace(c.texte)) bulles.Add(Langue.T(c.texte));
                    var suite = !string.IsNullOrEmpty(c.suivante) ? c.suivante : c.choix.Count > 0 ? c.choix[0].suivante : null;
                    c = g.Destination(suite);
                }
            }
        }

        public static bool NonLu(string contact)
        {
            foreach (var cle in recus) if (ContactDe(cle) == contact && !lus.Contains(cle)) return true;
            return false;
        }
        public static bool UnMessageNonLu
        {
            get { foreach (var c in Contacts) if (NonLu(c)) return true; return false; }
        }

        // La conversation de ce contact ouverte à l'écran : ses messages sont lus.
        public static void MarquerLu(string contact)
        {
            foreach (var cle in recus) if (ContactDe(cle) == contact) lus.Add(cle);
        }

        // Un message arrive (une seule fois par clé) : deux bips, l'icône qui bat jusqu'à ce qu'il soit lu.
        public static bool Recevoir(string cle)
        {
            if (Recu(cle)) return false;
            recus.Add(cle);
            lus.Remove(cle);
            if (instance) instance.Bip();
            Debug.Log($"Ranch : téléphone : message reçu de {ContactDe(cle)} ({cle}).");
            return true;
        }

        // ───── Le téléphone en main ─────

        ReglagesRanch reglages;
        Mains mains;
        CorpsJoueur corps;
        Telephone telephone;
        AudioSource haut;
        Temps temps;
        bool sorti;
        // Ce que le téléphone a changé en s'ouvrant (rendu en le rangeant).
        bool regardAvant, menuAvant, curseurVisibleAvant;
        CursorLockMode curseurAvant;

        public static bool Sorti => instance && instance.sorti;

        void Awake()
        {
            instance = this;
            // Une nouvelle scène : la partie qui y commence n'a reçu aucun message (une sauvegarde relue les remet ensuite).
            recus.Clear();
            lus.Clear();
        }

        void OnDestroy()
        {
            if (sorti) RendreLaMain();
            if (instance == this) instance = null;
            if (telephone) Destroy(telephone.gameObject);
        }

        void Start()
        {
            reglages = ReglagesRanch.Charges;
            mains = FindAnyObjectByType<Mains>();
            corps = mains && mains.Joueur ? mains.Joueur.GetComponent<CorpsJoueur>() : null;
            temps = FindAnyObjectByType<Temps>();
            haut = gameObject.AddComponent<AudioSource>();
            haut.playOnAwake = false;
            haut.spatialBlend = 0f;
            telephone = CreerTelephone();
        }

        Telephone CreerTelephone()
        {
            Telephone t;
            if (reglages && reglages.prefabTelephone) t = Instantiate(reglages.prefabTelephone);
            else
            {
                // Sans prefab (outil pas encore lancé) : une boîte sombre, pour que tout marche quand même.
                Debug.LogWarning("Ranch : téléphone : pas de prefab (ReglagesRanch > Téléphone) : une boîte provisoire. Lance « Téléphone : préparer ».");
                var boite = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(boite.GetComponent<Collider>());
                boite.transform.localScale = new Vector3(0.07f, 0.145f, 0.009f);
                t = boite.AddComponent<Telephone>();
            }
            t.name = "Téléphone de John";
            foreach (var c in t.GetComponentsInChildren<Collider>()) c.enabled = false;
            t.gameObject.SetActive(false);
            return t;
        }

        void Update()
        {
            if (!mains || !reglages) return;
            MessageDuLendemain();
            // (l'ancien message du 2e poulailler n'est plus envoyé : 2026-11-27, Benjamin : un seul message, aux 2 enclos, pâturages ou poulaillers)
            MessagePaturage();
            EcranTelephone.Notifier(!sorti && UnMessageNonLu);

            var clavier = Keyboard.current;
            if (clavier != null && clavier[reglages.toucheTelephone].wasPressedThisFrame) Basculer();
            // Quelque chose d'autre prend la main (un mini-jeu, un dialogue) : le téléphone se range.
            // (2026-11-30 : un dialogue qui ne fait que parler laisse le jeu libre : seulement quand il bloque, des choix à l'écran)
            if (sorti && (mains.MiniJeuEnCours || MenuDialogue.Bloque)) Ranger();
        }

        // Après le mouvement de la caméra, avant le corps (CorpsJoueur, ordre 200, lit la main libre).
        void LateUpdate()
        {
            if (!telephone || !mains) return;
            bool corpsVisible = !(mains.Monture || mains.Vehicule || mains.Siege || mains.MiniJeuEnCours);
            telephone.Placer(mains.CameraJoueur, corps, corpsVisible);
            // Un autre écran a repris la souris (rare) : elle reste libre tant que le téléphone est sorti.
            if (sorti && Cursor.lockState != CursorLockMode.None) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }

        void Basculer()
        {
            if (sorti) { Ranger(); return; }
            bool occupe = mains.MiniJeuEnCours || mains.MenuOuvert || MenuDialogue.Bloque;
            bool sansMain = corps && !corps.MainLibreDisponible && !(mains.Monture || mains.Vehicule || mains.Siege);
            if (occupe || sansMain)
            {
                SonsInterface.Sons.commun.refus.Jouer();
                return;
            }
            sorti = true;
            telephone.Lever(true);
            // Interactif : la souris libre, le regard arrêté, pas d'autre interaction ([E]) tant qu'il est sorti.
            curseurAvant = Cursor.lockState;
            curseurVisibleAvant = Cursor.visible;
            menuAvant = mains.MenuOuvert;
            regardAvant = mains.Joueur && mains.Joueur.RegardBloque;
            mains.MenuOuvert = true;
            if (mains.Joueur) mains.Joueur.RegardBloque = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            // Un message non lu : il s'ouvre directement sur la conversation.
            string nonLu = null;
            foreach (var c in Contacts) if (NonLu(c)) { nonLu = c; break; }
            EcranTelephone.Ouvrir(nonLu);
            SonsInterface.Ouverture();
        }

        void Ranger()
        {
            sorti = false;
            telephone.Lever(false);
            EcranTelephone.Fermer();
            RendreLaMain();
            SonsInterface.Fermeture();
        }

        void RendreLaMain()
        {
            if (mains)
            {
                mains.MenuOuvert = menuAvant;
                if (mains.Joueur) mains.Joueur.RegardBloque = regardAvant;
            }
            Cursor.lockState = curseurAvant == CursorLockMode.None ? CursorLockMode.Locked : curseurAvant;
            Cursor.visible = curseurAvant == CursorLockMode.None ? false : curseurVisibleAvant;
        }

        // ───── Le message de Stanley, le lendemain matin du tutoriel (2026-11-18, Benjamin : « le lendemain matin quand le joueur se lève ») ─────
        // Seulement là où la dette compte (la carte principale), une fois la partie relue et le jeu reparti (le bilan de la nuit fermé).
        float jeuRepartiDepuis = -1f;

        void MessageDuLendemain()
        {
            if (!Dette.Existe || Recu(CleMessageStanley) || !temps || temps.Jour < 2) { jeuRepartiDepuis = -1f; return; }
            if (Sauvegarde.Reprise || Time.timeSinceLevelLoad < 3f || Time.timeScale <= 0f) { jeuRepartiDepuis = -1f; return; }
            if (jeuRepartiDepuis < 0f) jeuRepartiDepuis = Time.time;
            if (Time.time - jeuRepartiDepuis < 2f) return;   // le temps de se lever
            if (!reglages.messageStanley && !avertiSansMessage)
            {
                avertiSansMessage = true;
                Debug.LogWarning("Ranch : téléphone : le message de Stanley n'a pas de texte (ReglagesRanch > Téléphone > Message Stanley) : lance « Téléphone : préparer ».", this);
            }
            Recevoir(CleMessageStanley);
        }
        bool avertiSansMessage;

        // Essai (bouton « Téléphone : recevoir le message de Stanley maintenant », en Play) : il arrive tout de suite, même déjà reçu.
        public static void EssaiMessageStanley()
        {
            if (!instance) { Debug.LogWarning("Ranch : téléphone : pas de téléphone dans cette scène (lance le Play sur la carte)."); return; }
            recus.Remove(CleMessageStanley);
            Recevoir(CleMessageStanley);
        }

        // Essai (EssaiVolComplet) : le téléphone sorti sur la page Contacts ; un message reçu même déjà reçu.
        public static void EssaiContacts()
        {
            if (!instance) { Debug.LogWarning("Ranch : téléphone : pas de téléphone dans cette scène."); return; }
            if (!instance.sorti) instance.Basculer();
            if (instance.sorti) EcranTelephone.OuvrirContacts();
            else Debug.LogWarning("Ranch : téléphone : il ne peut pas sortir maintenant (menu, conversation, mini-jeu ou objet à deux mains).");
        }
        public static void EssaiRecevoir(string cle)
        {
            recus.Remove(cle);
            Recevoir(cle);
        }
        // Ce qu'il contient, en clair (l'inspecteur de l'essai).
        public static string EssaiResume()
        {
            if (!instance) return "pas de téléphone dans cette scène";
            string s = "Contacts : " + string.Join(", ", Contacts);
            foreach (var cle in recus) s += $"\nMessage de {ContactDe(cle)}{(lus.Contains(cle) ? "" : " (pas lu)")}";
            return s;
        }

        // ───── Le son d'un message : deux petits bips (ou le son des réglages) ─────
        static AudioClip bipFabrique;

        void Bip()
        {
            var clip = reglages && reglages.sonMessage ? reglages.sonMessage : BipFabrique();
            if (haut && clip) haut.PlayOneShot(clip, reglages ? reglages.volumeMessage : 0.5f);
        }

        static AudioClip BipFabrique()
        {
            if (bipFabrique) return bipFabrique;
            const int frequence = 44100;
            const float bip = 0.09f, entre = 0.07f;
            int n = (int)((bip * 2f + entre) * frequence);
            var donnees = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / frequence;
                bool second = t >= bip + entre;
                float local = second ? t - bip - entre : t;
                if (!second && t >= bip) continue;
                float note = second ? 1568f : 1318.5f;   // mi puis sol
                float enveloppe = Mathf.Clamp01(local * 300f) * Mathf.Clamp01((bip - local) * 120f);
                donnees[i] = 0.35f * enveloppe * Mathf.Sin(2f * Mathf.PI * note * local);
            }
            bipFabrique = AudioClip.Create("Message (fabriqué)", n, 1, frequence, false);
            bipFabrique.SetData(donnees, 0);
            return bipFabrique;
        }
    }
}
