using UnityEngine;

namespace Ranch
{
    // Parler au commerçant (2026-11-09, demande de Benjamin) : [E] sur lui ouvre le rectangle de dialogue du jeu (MenuDialogue : en haut
    // ce qu'il dit, en dessous les choix du joueur) :
    //   « Bonjour monsieur ! »
    //     1. Oui, je veux tester  → la cabine d'essayage (CabineEssayage) : le joueur essaie les habits de la boutique
    //     2. Retour               → « Au revoir ! », qui reste 2 s puis la conversation se ferme seule (le joueur reprend la main)
    // Pendant la conversation il se tourne vers le joueur et ne part pas s'occuper dans sa boutique (RoutineCommercant.Parler).
    // Il faut un collider (non trigger) sous lui pour être visé : posé sur son modèle par la commande de pose (il le suit partout :
    // depuis le 2026-11-17, le commerçant ne disparaît plus la nuit, il rentre chez lui à pied).
    public class DialogueCommercant : MonoBehaviour, IInteractif
    {
        [Tooltip("Son nom dans le rectangle (vide : le nom de sa fiche de personnage).")]
        [SerializeField] string nom;

        [Header("Répliques")]
        [SerializeField] string bonjour = "Bonjour monsieur !";
        [SerializeField] string tester = "Oui, je veux tester";
        [SerializeField] string retour = "Retour";
        [SerializeField] string auRevoir = "Au revoir !";
        [Tooltip("Secondes pendant lesquelles « Au revoir ! » reste à l'écran.")]
        [SerializeField] float dureeAuRevoir = 2f;

        string Nom
        {
            get
            {
                if (!string.IsNullOrEmpty(nom)) return nom;
                var apparence = GetComponent<ApparencePnj>();
                return apparence && apparence.Profil ? apparence.Profil.nom : name;
            }
        }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = true;
            return $"Parler à {Nom}";   // pas affiché (aucun texte d'aide) : le viseur s'entoure
        }

        public void Interagir(Mains mains)
        {
            TryGetComponent(out RoutineCommercant routine);
            if (routine) routine.Parler(mains.transform.position);
            MenuDialogue.Ouvrir(mains, Nom, bonjour,
                (tester, () =>
                {
                    MenuDialogue.FermerMaintenant();
                    CabineEssayage.Ouvrir(mains, routine ? routine.Commerce : null, Catalogue());
                    return "";
                }),
                (retour, () =>
                {
                    MenuDialogue.FermerDans(dureeAuRevoir);
                    return auRevoir;
                }));
        }

        CataloguePiecesPnj Catalogue()
        {
            var apparence = GetComponent<ApparencePnj>();
            return apparence ? apparence.Catalogue : null;
        }
    }
}
