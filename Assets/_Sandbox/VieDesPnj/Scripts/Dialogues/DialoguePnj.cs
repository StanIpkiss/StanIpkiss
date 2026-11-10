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

        void Update()
        {
            if (MemoirePnj.Version == versionLue) return;
            versionLue = MemoirePnj.Version;
            ceQuIlSait = MemoirePnj.Resume(Identifiant);
        }

        static DialogueRunner lecteur;
        static PresentateurDialogueRanch presentateur;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RemettreAZero() { lecteur = null; presentateur = null; }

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

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = projet && (!lecteur || !lecteur.IsDialogueRunning);
            return $"Parler à {Nom}";   // pas affiché (aucun texte d'aide) : le viseur s'entoure
        }

        public void Interagir(Mains mains)
        {
            if (!projet) { Debug.LogWarning($"PNJ {name} : pas de projet de dialogues.", this); return; }
            var runner = Lecteur();
            if (runner.IsDialogueRunning) return;

            TryGetComponent(out RoutineCommercant routine);
            if (routine) routine.Parler(mains.transform.position);
            var apparence = GetComponent<ApparencePnj>();
            PontYarn.PnjEnCours = Identifiant;
            PontYarn.MainsEnCours = mains;
            // il l'a déjà vu ? (avant cette conversation) ; puis il le retient tout seul : la prochaine fois, il l'aura déjà rencontré
            PontYarn.ConnaissaitAuDebut = MemoirePnj.Souvient(Identifiant, PontYarn.Rencontre);
            MemoirePnj.Retenir(Identifiant, PontYarn.Rencontre, 0.6f);
            PontYarn.NomPnjEnCours = Nom;
            PontYarn.CommerceEnCours = routine ? routine.Commerce : null;
            PontYarn.CatalogueEnCours = apparence ? apparence.Catalogue : null;

            if (runner.YarnProject != projet) runner.SetProject(projet);
            presentateur.Mains = mains;
            presentateur.NomParDefaut = Nom;
            _ = runner.StartDialogue(Noeud);
        }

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
