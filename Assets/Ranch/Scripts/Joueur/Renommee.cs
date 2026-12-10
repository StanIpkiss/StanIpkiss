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

        // Change la renommée (bornée de 0 à 100) et montre la barre. Rien si l'écart ne change rien (déjà au bout).
        // (2026-12-10, Benjamin : « enlève cette limite ») : plus de plafond lié à ce que le joueur possède.
        public void Changer(float ecart)
        {
            float avant = valeur;
            valeur = Mathf.Clamp(valeur + ecart, Minimum, Maximum);
            if (Mathf.Approximately(avant, valeur)) return;
            BarreRenommee.Montrer(avant, valeur);
        }

        // Sans barre (relecture d'une sauvegarde).
        public void Poser(float v) => valeur = Mathf.Clamp(v, Minimum, Maximum);

        // ───── Les missions par PAQUET (2026-12-10, Benjamin : « c'est une mauvaise chose qu'il gagne de la renommée à chaque mission ;
        // au palier 1, 3 missions → +2 ; le palier suivant, 6 missions ; que ça ne monte pas en quelques minutes de jeu ») : chaque mission
        // réussie (œufs, bêtes, chevaux ; une = une, quelle que soit son étoile) compte ; le paquet du palier du joueur rempli : +2 et il
        // repart à 0. Une mission ratée garde sa perte (−2) et ne touche pas au paquet. Réglages : ReglagesRanch > Renommée. ─────

        [Tooltip("Missions réussies du paquet en cours (sauvé).")]
        [SerializeField, Min(0)] int missionsDuPaquet;
        public int MissionsDuPaquet => missionsDuPaquet;
        public void PoserPaquet(int n) => missionsDuPaquet = Mathf.Max(0, n);

        // Combien de missions fait un paquet à ce palier (0 Inconnu … 4 Le boss).
        public static int TaillePaquet(int palier)
        {
            var r = ReglagesRanch.Charges;
            var t = r ? r.missionsParPaquet : null;
            if (t == null || t.Length == 0) return 3 * (Mathf.Max(0, palier) + 1);
            return Mathf.Max(1, t[Mathf.Clamp(palier, 0, t.Length - 1)]);
        }

        // Une mission réussie : compte dans le paquet ; rend la renommée gagnée (0 tant que le paquet n'est pas plein).
        public static float MissionReussie(Component source)
        {
            var r = De(source);
            if (!r) return 0f;
            r.missionsDuPaquet++;
            int taille = TaillePaquet(r.Palier);
            if (r.missionsDuPaquet < taille) return 0f;
            r.missionsDuPaquet = 0;
            var reglages = ReglagesRanch.Charges;
            float gain = reglages ? reglages.renommeeParPaquet : 2f;
            r.Changer(gain);
            return gain;
        }

        // « 2/6 » : où en est le paquet (journal, [F8]).
        public static string Paquet(Component source)
        {
            var r = De(source);
            return r ? $"{r.missionsDuPaquet}/{TaillePaquet(r.Palier)}" : "";
        }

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
