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

        static float[] Seuils
        {
            get
            {
                var r = ReglagesRanch.Charges;
                return r && r.seuilsRenommee != null && r.seuilsRenommee.Length > 0 ? r.seuilsRenommee : new[] { 20f, 40f, 60f, 80f };
            }
        }

        // Change la renommée (bornée) et montre la barre. Rien si l'écart ne change rien (déjà au bout).
        public void Changer(float ecart)
        {
            float avant = valeur;
            valeur = Mathf.Clamp(valeur + ecart, Minimum, Maximum);
            if (Mathf.Approximately(avant, valeur)) return;
            BarreRenommee.Montrer(avant, valeur);
        }

        // Sans barre (relecture d'une sauvegarde).
        public void Poser(float v) => valeur = Mathf.Clamp(v, Minimum, Maximum);

        // Posé sur le joueur dès le début de la scène : visible dans l'inspecteur pour les essais.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void PoserAuDepart() => De(null);

        // ───── pour les autres systèmes ─────

        // La renommée du joueur à qui appartient cet objet (ses Mains…) ; sans objet : le joueur de la scène. Posée s'il manque.
        public static Renommee De(Component c)
        {
            var r = c ? c.GetComponentInParent<Renommee>() : null;
            if (r) return r;
            var joueur = c ? c.GetComponentInParent<Joueur>() : null;
            if (!joueur) joueur = Object.FindAnyObjectByType<Joueur>();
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
