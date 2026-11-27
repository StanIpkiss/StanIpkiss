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

        // Le PNJ entier (ce qui bouge et tourne) : le porteur de sa boutique (VendeurMenu) ou de sa routine, sinon cet objet.
        public static Transform RacineDe(Transform t)
        {
            var vendeur = t.GetComponentInParent<VendeurMenu>();
            if (vendeur) return vendeur.transform;
            var routine = t.GetComponentInParent<RoutineCommercant>();
            return routine ? routine.transform : t;
        }

        // Une conversation est-elle en cours (n'importe quel PNJ) ?
        public static bool UnDialogueEnCours => lecteur && lecteur.IsDialogueRunning;

        // Ce PNJ (ou une de ses parties) est-il en train de parler avec le joueur ?
        public static bool Parle(Transform t)
        {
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

        // Le nœud lancé : celui du dialogue relié à sa fiche (un personnage = sa fiche = son dialogue), sinon le champ « noeud ».
        public string Noeud
        {
            get
            {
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

        // A-t-il de quoi parler (un projet et un dialogue), et le lecteur est-il libre ?
        // (pas pendant qu'il se bat, fuit ou est au sol : 2026-11-25)
        public bool PeutParler => Projet && (!lecteur || !lecteur.IsDialogueRunning) && !CombattantPnj.OccupeDe(transform);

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
