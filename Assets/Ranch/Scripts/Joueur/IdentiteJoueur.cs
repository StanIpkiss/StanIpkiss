using UnityEngine;

namespace Ranch
{
    // Le nom du joueur (2026-11-09, choix de Benjamin : choisi par le joueur). Un par joueur (sur son objet Joueur) : en coop, chaque
    // PNJ dit le nom de celui qui lui parle. Dans une réplique de l'éditeur « Ranch > Dialogues », le mot JOUEUR devient son nom si le
    // PNJ le connaît déjà (une conversation d'avant), sinon son appellation (« monsieur »).
    // Pas encore : l'écran où le joueur le tape, et sa sauvegarde avec la partie (à faire ensemble, quand l'écran existera).
    // Posé tout seul sur le joueur s'il manque (aucun prefab à toucher), avec le nom par défaut.
    public class IdentiteJoueur : MonoBehaviour
    {
        public const string NomParDefaut = "John";

        [Tooltip("Le nom du joueur, dit par les PNJ qui le connaissent (« {joueur} » dans les dialogues).")]
        [SerializeField] string nom = NomParDefaut;
        [Tooltip("Ce que disent à la place de son nom les PNJ qui ne le connaissent pas encore (traduit).")]
        [SerializeField] string appellation = "monsieur";

        public string Nom
        {
            get => string.IsNullOrWhiteSpace(nom) ? NomParDefaut : nom.Trim();
            set => nom = value;
        }

        public string Appellation => string.IsNullOrWhiteSpace(appellation) ? "monsieur" : appellation.Trim();

        public static string AppellationDe(Component c)
        {
            var id = De(c);
            return id ? id.Appellation : "monsieur";
        }

        // L'identité du joueur à qui appartient cet objet (ses Mains, par exemple) ; posée si elle manque.
        public static IdentiteJoueur De(Component c)
        {
            if (!c) return null;
            var id = c.GetComponentInParent<IdentiteJoueur>();
            if (id) return id;
            var joueur = c.GetComponentInParent<Joueur>();
            return joueur ? joueur.gameObject.AddComponent<IdentiteJoueur>() : null;
        }

        public static string NomDe(Component c)
        {
            var id = De(c);
            return id ? id.Nom : NomParDefaut;
        }
    }
}
