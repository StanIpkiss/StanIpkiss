using UnityEngine;
using Yarn.Unity;

namespace Ranch
{
    // Parler à un PNJ : [E] lance son dialogue Yarn (le nœud « noeud » du projet de dialogues), montré dans le rectangle du jeu.
    // Le dialogue lit et écrit la mémoire de CE PNJ (identifiant de sa fiche) : voir PontYarn pour ce qu'on peut écrire dans Yarn.
    // Un seul « lecteur » de dialogues pour toute la scène (créé à la première conversation).
    // Il faut un collider (non trigger) sous lui pour être visé (posé par la commande de pose du commerçant, sur son modèle).
    public class DialoguePnj : MonoBehaviour, IInteractif
    {
        [Tooltip("Le projet de dialogues Yarn (Assets/_Sandbox/VieDesPnj/Dialogues/Dialogues.yarnproject).")]
        [SerializeField] YarnProject projet;
        [Tooltip("Le nœud de départ de ses dialogues (title: dans le fichier .yarn).")]
        [SerializeField] string noeud = "Commercant";

        [Tooltip("Lecture, en Play : ce qu'il sait du joueur (souvenirs, relation). Pour régler et tester les dialogues.")]
        [SerializeField, TextArea(3, 10)] string ceQuIlSait;
        int versionLue = -1;

        // Posé en jeu (RecrutementPnj : un habitant qui devient candidat) : son projet et son dialogue.
        public void Regler(YarnProject leProjet, string leNoeud)
        {
            projet = leProjet;
            noeud = leNoeud;
        }

        void Update()
        {
            if (MemoirePnj.Version == versionLue) return;
            versionLue = MemoirePnj.Version;
            ceQuIlSait = MemoirePnj.Resume(Identifiant);
        }

        static DialogueRunner lecteur;
        static PresentateurDialogueRanch presentateur;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RemettreAZero() { lecteur = null; presentateur = null; racineEnCours = null; }

        // ───── qui parle (2026-11-13, Benjamin : le PNJ s'arrête et regarde le joueur ; il faut être proche) ─────

        static Transform racineEnCours;

        // Le PNJ entier (ce qui bouge et tourne) : le porteur de sa boutique (VendeurMenu) ou de sa routine, sinon celui de son corps
        // (CorpsPnj) ou de son rôle d'homme de main, sinon cet objet. (2026-11-30 : le gros bras et le guetteur du racket n'ont plus de
        // VendeurMenu, retiré pour qu'ils ne parlent pas ; leur « PNJ entier » devenait le morceau touché : une balle ne les blessait pas.)
        public static Transform RacineDe(Transform t)
        {
            var vendeur = t.GetComponentInParent<VendeurMenu>();
            if (vendeur) return vendeur.transform;
            var routine = t.GetComponentInParent<RoutineCommercant>();
            if (routine) return routine.transform;
            var corps = t.GetComponentInParent<CorpsPnj>();
            if (corps) return corps.transform;
            var homme = t.GetComponentInParent<HommeDeMain>();
            return homme ? homme.transform : t;
        }

        // Une conversation est-elle en cours (n'importe quel PNJ) ?
        public static bool UnDialogueEnCours => lecteur && lecteur.IsDialogueRunning;
        // Et qui BLOQUE le jeu (des choix à l'écran) ? Une réplique seule laisse le jeu libre (2026-11-30, MenuDialogue.Bloque).
        public static bool DialogueBloquant => UnDialogueEnCours && MenuDialogue.Bloque;

        // La ZONE de la conversation (2026-11-30, Benjamin : « il faut vraiment s'éloigner pour qu'il s'enlève ; 2 mètres, ça suffit ») : la
        // distance du joueur quand elle a commencé + ReglagesRanch.metresZoneDialogue (2 m) ; plus loin, le dialogue se cache. (Un total
        // fixe de 2 m le cacherait dès le début : on peut parler jusqu'à 2,5 m, et le chef du racket aborde à 5 m.)
        public static float DistanceAuDebut { get; private set; }
        public static float LimiteZone
        {
            get
            {
                var r = ReglagesRanch.Charges;
                return DistanceAuDebut + (r ? r.metresZoneDialogue : 2f);
            }
        }

        // UN COMBAT COUPE LA CONVERSATION (2026-11-30, Benjamin : « quand je tire sur l'interlocuteur, le dialogue reste ; dès qu'il y a un
        // combat, il faut que le dialogue disparaisse ») : un coup reçu (Vie.Encaisser) ou un tir (Pistolet) à moins de
        // `distanceCombatDialogue` du joueur : la conversation en cours se termine, et aucune ne commence pendant
        // `secondesSansDialogueApresCombat` (un chef qui relancerait sa phrase en pleine bagarre).
        static float finCombat = -1f;
        public static bool CombatRecent => Time.time < finCombat;

        public static void Combat(Vector3 ou, string quoi)
        {
            var joueur = Joueur.Actuel;
            if (!joueur) return;
            var r = ReglagesRanch.Charges;
            if (Vector3.Distance(joueur.transform.position, ou) > (r ? r.distanceCombatDialogue : 25f)) return;
            finCombat = Time.time + (r ? r.secondesSansDialogueApresCombat : 6f);
            Interrompre($"{quoi} (combat)");
        }

        // La conversation en cours se termine tout de suite (un combat ; le joueur qui tient en joue celui qui lui parle).
        public static void Interrompre(string pourquoi)
        {
            if (!UnDialogueEnCours) return;
            Debug.Log($"Ranch : dialogue : {pourquoi} : la conversation se termine.");
            MenuDialogue.FermerMaintenant();
            if (lecteur && lecteur.IsDialogueRunning) _ = lecteur.Stop();
        }

        // Ce PNJ (ou une de ses parties) est-il en train de parler avec le joueur ? (2026-12-16 : la négociation ouverte depuis son dialogue en
        // fait partie ; Benjamin : « il est revenu à son poste et moi j'étais toujours dans la négociation ; il faut que la personne soit bien là »)
        public static bool Parle(Transform t)
        {
            if (MenuNegociation.Avec(t)) return true;
            if (!t || !racineEnCours || !lecteur || !lecteur.IsDialogueRunning) return false;
            return t == racineEnCours || t.IsChildOf(racineEnCours) || racineEnCours.IsChildOf(t);
        }

        // Assez près pour lui parler (le joueur, pas la caméra ; à plat) ?
        public bool Proche(Mains mains)
        {
            if (!mains) return false;
            var r = ReglagesRanch.Charges;
            var joueur = mains.Joueur ? mains.Joueur.transform.position : mains.transform.position;
            var ecart = Vector3.ProjectOnPlane(joueur - RacineDe(transform).position, Vector3.up);
            return ecart.magnitude <= (r ? r.distanceConversation : 2.5f);
        }

        // Son nom dans le rectangle : toujours celui de sa fiche, lu à chaque conversation (pas de nom à part : un renommage suit).
        public string Nom
        {
            get
            {
                var apparence = GetComponent<ApparencePnj>();
                return apparence && apparence.Profil ? apparence.Profil.nom : name;
            }
        }

        // Un dialogue de SYSTÈME imposé pour un moment (2026-12-03 : le chef de la patrouille des Hill parle « PatrouilleOeufs ») : il passe
        // avant celui de sa fiche, sans toucher à sa fiche ni à son graphe. Vide : son dialogue habituel.
        public string NoeudImpose { get; set; }

        // Le nœud lancé : celui imposé par un système, sinon celui du dialogue relié à sa fiche (un personnage = sa fiche = son dialogue),
        // sinon le champ « noeud ».
        public string Noeud
        {
            get
            {
                if (!string.IsNullOrEmpty(NoeudImpose)) return NoeudImpose;
                var apparence = GetComponent<ApparencePnj>();
                var d = apparence && apparence.Profil ? apparence.Profil.dialogue : null;
                return d ? d.Titre : noeud;
            }
        }

        // L'identifiant de sa mémoire : celui de sa fiche, sinon le nom de l'objet.
        public string Identifiant
        {
            get
            {
                var apparence = GetComponent<ApparencePnj>();
                return apparence && apparence.Profil ? apparence.Profil.Identifiant : name;
            }
        }

        // Le projet Yarn : celui réglé ici, sinon celui du dialogue de sa fiche (posé par l'éditeur de dialogues) : un PNJ ajouté par code
        // (le boucher, 2026-11-10) parle sans réglage.
        public YarnProject Projet
        {
            get
            {
                if (projet) return projet;
                var apparence = GetComponent<ApparencePnj>();
                var d = apparence && apparence.Profil ? apparence.Profil.dialogue : null;
                if (!d) return null;
                if (d.projet) return d.projet;
#if UNITY_EDITOR
                // un dialogue pas encore réenregistré par l'éditeur de dialogues : le projet du dossier
                return UnityEditor.AssetDatabase.LoadAssetAtPath<YarnProject>("Assets/_Sandbox/VieDesPnj/Dialogues/Dialogues.yarnproject");
#else
                return null;
#endif
            }
        }

        // Pris par son travail (l'employé de l'abattoir qui compte les bêtes, 2026-12-23) : on ne peut pas lui parler, le viseur ne s'entoure pas.
        public bool Occupe { get; set; }

        // A-t-il de quoi parler (un projet et un dialogue), et le lecteur est-il libre ?
        // (pas pendant qu'il se bat, fuit ou est au sol : 2026-11-25)
        // (2026-12-03) ni un Hill en bagarre ou en poursuite avec le joueur (PatrouilleClan.EmpecheDeParler)
        public bool PeutParler => !Occupe && Projet && (!lecteur || !lecteur.IsDialogueRunning) && !CombattantPnj.OccupeDe(transform) && !CombatRecent
                                  && !PatrouilleClan.EmpecheDeParler(transform) && !CombattantPnj.QuelquUnSeBatContreLeJoueur;

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = PeutParler && Proche(mains);   // trop loin : on ne lui parle pas (le viseur ne s'entoure pas)
            return $"Parler à {Nom}";   // pas affiché (aucun texte d'aide) : le viseur s'entoure
        }

        public void Interagir(Mains mains)
        {
            var projet = Projet;
            Debug.Log($"Ranch : [E] dialogue de {Nom} : nœud « {Noeud} », projet {(projet ? projet.name : "AUCUN")}");   // (mesure provisoire)
            if (!projet) { Debug.LogWarning($"PNJ {name} : pas de projet de dialogues.", this); return; }
            if (CombatRecent) { Debug.Log($"Ranch : dialogue de {Nom} : pas maintenant, un combat vient d'avoir lieu."); return; }
            var runner = Lecteur();
            if (runner.IsDialogueRunning) { Debug.LogWarning($"PNJ {Nom} : un dialogue tourne déjà : rien de lancé.", this); return; }

            TryGetComponent(out RoutineCommercant routine);
            if (routine) routine.Parler(mains.transform.position);
            var apparence = GetComponent<ApparencePnj>();
            PontYarn.PnjEnCours = Identifiant;
            PontYarn.MainsEnCours = mains;
            PontYarn.PnjObjetEnCours = transform;
            // il lui a déjà parlé AUJOURD'HUI ? (avant cette conversation ; 2026-11-13, Benjamin : « une rencontre, ce n'est pas une
            // connaissance : il se souvient dans la journée, le lendemain il ne se souvient plus ») ; puis il le retient tout seul
            PontYarn.ConnaissaitAuDebut = MemoirePnj.JoursDepuis(Identifiant, PontYarn.Rencontre) == 0;
            MemoirePnj.Retenir(Identifiant, PontYarn.Rencontre, 0.6f);
            PontYarn.NomPnjEnCours = Nom;
            PontYarn.CommerceEnCours = routine ? routine.Commerce : null;
            PontYarn.CatalogueEnCours = apparence ? apparence.Catalogue : null;

            // il s'arrête, se tourne et regarde le joueur pendant la conversation (RegardConversation)
            racineEnCours = RacineDe(transform);
            var positionJoueur = mains.Joueur ? mains.Joueur.transform.position : mains.transform.position;
            DistanceAuDebut = Vector3.ProjectOnPlane(positionJoueur - racineEnCours.position, Vector3.up).magnitude;
            if (!GetComponent<RegardConversation>()) gameObject.AddComponent<RegardConversation>();
            if (runner.YarnProject != projet) runner.SetProject(projet);
            presentateur.Mains = mains;
            presentateur.NomParDefaut = Nom;
            // un COMMERÇANT (2026-11-11, Benjamin : « seulement pour les commerçants ») : ses répliques attendent le clic gauche, sans aucun
            // temps ; les autres PNJ gardent le temps de lecture et le « … »
            presentateur.Commercant = EstCommercant();
            if (System.Array.IndexOf(projet.NodeNames, Noeud) < 0) { Debug.LogWarning($"PNJ {Nom} : le dialogue « {Noeud} » n'est pas dans le projet de dialogues (rien ne s'affiche).", this); return; }
            Debug.Log($"Ranch : dialogue : {Nom} lance « {Noeud} ».", this);
            _ = runner.StartDialogue(Noeud);
        }

        // Commerçant : il tient une boutique (RoutineCommercant), achète des bêtes (Acheteur : boucher, abattoir), a un menu de vente
        // (MenuPnj) ou des horaires d'ouverture (HorairesOuverture, posés sur tous les commerçants).
        bool EstCommercant() =>
            GetComponent<RoutineCommercant>() || GetComponentInParent<Acheteur>() || GetComponentInParent<MenuPnj>() || GetComponentInParent<HorairesOuverture>();

        static DialogueRunner Lecteur()
        {
            if (lecteur) return lecteur;
            var go = new GameObject("Dialogues (Yarn)");
            presentateur = go.AddComponent<PresentateurDialogueRanch>();
            lecteur = go.AddComponent<DialogueRunner>();
            lecteur.DialoguePresenters = new DialoguePresenterBase[] { presentateur };
            return lecteur;
        }
    }
}
