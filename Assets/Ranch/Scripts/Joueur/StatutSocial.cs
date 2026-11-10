using UnityEngine;

namespace Ranch
{
    // Le STATUT SOCIAL du joueur (2026-11-10, demande de Benjamin) : de 0 (inconnu) à 100 (extrêmement connu). Un par joueur (sur son
    // objet Joueur, posé tout seul s'il manque, comme IdentiteJoueur) : en coop, chacun sa réputation.
    //  - Monte : achat de biens (terrain, achat cher au magasin), et plus tard les missions. Les ventes (bêtes, produits) ne comptent
    //    PAS (Benjamin, 2026-11-10). Baisse : seulement sur une mauvaise action précise (mauvais comportement, attaqué et volé… quand elles existeront) ;
    //    jamais tout seul avec le temps (choix de Benjamin).
    //  - Changer(source, écart) depuis n'importe quel système : la barre (BarreStatutSocial) apparaît quelques secondes et le curseur
    //    glisse. Les écarts se règlent dans ReglagesRanch > Statut social.
    //  - Les dialogues le lisent et le changent (cartes Si… / Faire…).
    public class StatutSocial : MonoBehaviour
    {
        public const float Minimum = 0f, Maximum = 100f;

        [Tooltip("Le statut social du joueur : 0 = inconnu, 100 = extrêmement connu.")]
        [SerializeField, Range(Minimum, Maximum)] float valeur;

        public float Valeur => valeur;

        // Change le statut (borné de 0 à 100) et montre la barre. Rien si l'écart ne change rien (déjà au bout).
        public void Changer(float ecart)
        {
            float avant = valeur;
            valeur = Mathf.Clamp(valeur + ecart, Minimum, Maximum);
            if (Mathf.Approximately(avant, valeur)) return;
            BarreStatutSocial.Montrer(avant, valeur);
        }

        // Sans barre (relecture d'une sauvegarde).
        public void Poser(float v) => valeur = Mathf.Clamp(v, Minimum, Maximum);

        // ───── pour les autres systèmes ─────

        // Le statut du joueur à qui appartient cet objet (ses Mains…) ; sans objet : le joueur de la scène (un seul pour l'instant).
        // Posé sur le joueur s'il manque.
        public static StatutSocial De(Component c)
        {
            var id = c ? c.GetComponentInParent<StatutSocial>() : null;
            if (id) return id;
            var joueur = c ? c.GetComponentInParent<Joueur>() : null;
            if (!joueur) joueur = Object.FindAnyObjectByType<Joueur>();
            if (!joueur) return null;
            return joueur.TryGetComponent(out StatutSocial s) ? s : joueur.gameObject.AddComponent<StatutSocial>();
        }

        public static void Changer(Component source, float ecart)
        {
            if (Mathf.Approximately(ecart, 0f)) return;
            var s = De(source);
            if (s) s.Changer(ecart);
        }

        public static float ValeurDe(Component c)
        {
            var s = De(c);
            return s ? s.Valeur : Minimum;
        }

        // ───── les sources déjà branchées (écarts dans ReglagesRanch > Statut social) ─────

        static ReglagesRanch R => ReglagesRanch.Charges;

        // Un achat : compte seulement si c'est un bien (prix unitaire au moins prixMinimumBien : véhicule, cheval…).
        public static void AchatDeBien(Component source, int prixUnitaire, int quantite = 1)
        {
            if (!R || quantite <= 0 || prixUnitaire < R.prixMinimumBien) return;
            Changer(source, R.statutParBien * quantite);
        }

        public static void AchatDeTerrain(Component source)
        {
            if (R) Changer(source, R.statutParTerrain);
        }
    }
}
