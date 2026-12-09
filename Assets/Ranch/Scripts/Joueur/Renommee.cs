using UnityEngine;

namespace Ranch
{
    // La RENOMMÉE du joueur (Docs/Renommee.md ; validé le 2026-11-14, ClansMecaniques.md bloc ★) : à quel point TOUTE LA VILLE le connaît,
    // sa puissance ; « c'est ce que tu possèdes » (Benjamin). Une seule valeur, de 0 (personne) à 100 (le boss de Beckwood). À côté du
    // RESPECT de chaque clan (StatutSocial : ce que CE clan pense de lui), qui donne les avantages du clan.
    //  - Elle vient de 4 familles (validé) : les clans (missions, dette effacée ou rachetée), son empire (terrains, commerces, hommes),
    //    les exploits publics (rodéo, compétitions), les coups qui se savent ; jamais du travail de tous les jours.
    //  - Ses paliers (proposés : Inconnu, Un nom, Quelqu'un, Une figure, Le boss ; seuils dans ReglagesRanch > Renommée).
    //  - Une barre la montre quelques secondes quand elle change (BarreRenommee ; plus tard, dans le téléphone).
    // Un par joueur (sur son objet Joueur, posé tout seul s'il manque) : en coop, chacun la sienne.
    public class Renommee : MonoBehaviour
    {
        public const float Minimum = 0f, Maximum = 100f;
        // Les noms des paliers, du plus bas au plus haut (traduits à l'affichage).
        public static readonly string[] Paliers = { "Inconnu", "Un nom", "Quelqu'un", "Une figure", "Le boss" };

        [Tooltip("À quel point toute la ville le connaît : 0 personne, 100 le boss de Beckwood.")]
        [SerializeField, Range(Minimum, Maximum)] float valeur;

        public float Valeur => valeur;

        // Le palier (0 Inconnu … 4 Le boss), d'après les seuils des réglages.
        public int Palier => PalierDe(valeur);

        public static int PalierDe(float v)
        {
            var seuils = Seuils;
            int p = 0;
            for (int i = 0; i < seuils.Length && i < Paliers.Length - 1; i++) if (v >= seuils[i]) p = i + 1;
            return p;
        }

        public static string NomPalier(int palier) => Paliers[Mathf.Clamp(palier, 0, Paliers.Length - 1)];

        // Les seuils des paliers (Un nom, Quelqu'un…), du plus bas au plus haut.
        public static float[] Seuils
        {
            get
            {
                var r = ReglagesRanch.Charges;
                return r && r.seuilsRenommee != null && r.seuilsRenommee.Length > 0 ? r.seuilsRenommee : new[] { 20f, 40f, 60f, 80f };
            }
        }

        // Change la renommée (bornée) et montre la barre. Rien si l'écart ne change rien (déjà au bout).
        // (2026-12-04) Elle ne monte jamais au-dessus du PLAFOND (ce que le joueur possède : PlafondRenommee) ; déjà au plafond, un gain
        // montre la barre qui bute sur le cadenas. Une perte la fait toujours descendre. Au-dessus du plafond (une vieille partie, un bien
        // perdu), elle ne redescend pas d'elle-même : seulement plus de gain.
        // Essai (inspecteur de Renommee, en Play) : les gains passent au-dessus du plafond.
        public static bool IgnorerPlafond;

        public void Changer(float ecart)
        {
            float avant = valeur;
            PlafondRenommee.Invalider();   // (un bien qu'on vient d'acheter compte déjà : sa renommée d'achat passe)
            float plafond = IgnorerPlafond ? Maximum : PlafondRenommee.Valeur;
            float haut = ecart > 0f ? Mathf.Max(avant, plafond) : Maximum;
            valeur = Mathf.Clamp(valeur + ecart, Minimum, Mathf.Min(haut, Maximum));
            if (Mathf.Approximately(avant, valeur))
            {
                if (ecart > 0f && avant < Maximum)
                {
                    BarreRenommee.MontrerBloquee(valeur);   // au plafond : la barre bute sur le cadenas
                    Debug.Log($"[Renommée] au plafond ({plafond:0}) : +{ecart:0.#} refusé, reste à {valeur:0}");
                }
                return;
            }
            BarreRenommee.Montrer(avant, valeur);
        }

        // Sans barre (relecture d'une sauvegarde).
        public void Poser(float v) => valeur = Mathf.Clamp(v, Minimum, Maximum);

        // Posé sur le joueur dès le début de la scène : visible dans l'inspecteur pour les essais.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void PoserAuDepart() => De(null);

        // ───── pour les autres systèmes ─────

        static Joueur joueurVu;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OublierLeJoueur() => joueurVu = null;

        // La renommée du joueur à qui appartient cet objet (ses Mains…) ; sans objet : le joueur de la scène. Posée s'il manque.
        public static Renommee De(Component c)
        {
            var r = c ? c.GetComponentInParent<Renommee>() : null;
            if (r) return r;
            var joueur = c ? c.GetComponentInParent<Joueur>() : null;
            if (!joueur)
            {
                // le joueur de la scène, gardé (la recherche dans toute la scène à chaque lecture de la renommée coûtait) ; recherché de nouveau
                // s'il est détruit ou éteint
                if (!joueurVu || !joueurVu.gameObject.activeInHierarchy) joueurVu = Object.FindAnyObjectByType<Joueur>();
                joueur = joueurVu;
            }
            if (!joueur) return null;
            return joueur.TryGetComponent(out Renommee s) ? s : joueur.gameObject.AddComponent<Renommee>();
        }

        public static void Changer(Component source, float ecart)
        {
            if (Mathf.Approximately(ecart, 0f)) return;
            var r = De(source);
            if (r) r.Changer(ecart);
        }

        public static float ValeurDe(Component c)
        {
            var r = De(c);
            return r ? r.valeur : 0f;
        }
    }
}
