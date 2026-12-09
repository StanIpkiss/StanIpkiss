using UnityEngine;

namespace Ranch
{
    // Le STATUT SOCIAL du joueur (2026-11-10, demande de Benjamin), UN PAR CLAN depuis le 2026-11-12 (Benjamin : « une seule barre qui fait
    // les deux, notoriété et réputation » ; « si tu aides un clan, les autres ne t'aiment pas : tu perds quelque chose mais tu gagnes
    // aussi quelque chose, c'est le joueur qui choisit »). Pour chaque clan (Hill, Reed, Fox) : de -100 (détesté) à +100 (respecté) ;
    // 0 = inconnu. La distance au milieu dit à quel point il est connu, le côté dit ce que le clan pense de lui.
    // Un par joueur (sur son objet Joueur, posé tout seul s'il manque) : en coop, chacun le sien.
    //  - Changer(source, écart) SANS clan : le clan du TERRITOIRE où est la source (TerritoireClan.ClanEn) ; en terre neutre, rien.
    //    C'est le cas de la carte de dialogue « Changer le statut
    //    social du joueur de… ». Changer(source, clan, écart) : un clan précis (cartes « … chez les Hill / Reed / Fox »).
    //  - Jamais tout seul avec le temps (choix de Benjamin).
    //  - La barre (BarreStatutSocial) apparaît quand un statut change, et quand le joueur entre dans le territoire d'un clan
    //    (ReglagesRanch > Statut social > montrer en entrant).
    public class StatutSocial : MonoBehaviour
    {
        public const float Minimum = -100f, Maximum = 100f;

        [Tooltip("Ce que les Hill pensent du joueur : -100 détesté, 0 inconnu, +100 respecté.")]
        [SerializeField, Range(Minimum, Maximum)] float hill;
        [Tooltip("Ce que les Reed pensent du joueur.")]
        [SerializeField, Range(Minimum, Maximum)] float reed;
        [Tooltip("Ce que les Fox pensent du joueur.")]
        [SerializeField, Range(Minimum, Maximum)] float fox;

        public float Valeur(Clan clan) => clan switch
        {
            Clan.Hill => hill,
            Clan.Reed => reed,
            Clan.Fox => fox,
            _ => 0f,
        };

        void Mettre(Clan clan, float v)
        {
            v = Mathf.Clamp(v, Minimum, Maximum);
            switch (clan)
            {
                case Clan.Hill: hill = v; break;
                case Clan.Reed: reed = v; break;
                case Clan.Fox: fox = v; break;
            }
        }

        // Change le statut auprès d'un clan (borné) et montre la barre. Rien pour Aucun, ni si l'écart ne change rien (déjà au bout).
        public void Changer(Clan clan, float ecart)
        {
            if (clan == Clan.Aucun) return;
            float avant = Valeur(clan);
            Mettre(clan, avant + ecart);
            float apres = Valeur(clan);
            if (Mathf.Approximately(avant, apres)) return;
            BarreStatutSocial.Montrer(clan, avant, apres);
        }

        // Sans barre (relecture d'une sauvegarde).
        public void Poser(Clan clan, float v) => Mettre(clan, v);

        // ───── le territoire où il est : la barre apparaît en y entrant ─────

        Clan territoire = Clan.Aucun;
        float prochainRegard;

        void Update()
        {
            if (Time.unscaledTime < prochainRegard) return;
            prochainRegard = Time.unscaledTime + 0.5f;
            var ici = TerritoireClan.ClanEn(transform.position);
            if (ici == territoire) return;
            territoire = ici;
            var r = R;
            if (ici != Clan.Aucun && r && r.barreStatutEnEntrant && Time.timeSinceLevelLoad > 1f)
                BarreStatutSocial.Rappeler(ici, Valeur(ici));
        }

        // Posé sur le joueur dès le début de la scène (pas seulement au premier changement) : visible dans l'inspecteur pour les essais.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void PoserAuDepart() => De(null);

        // ───── pour les autres systèmes ─────

        static Joueur joueurVu;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OublierLeJoueur() => joueurVu = null;

        // Le statut du joueur à qui appartient cet objet (ses Mains…) ; sans objet : le joueur de la scène (un seul pour l'instant).
        // Posé sur le joueur s'il manque.
        public static StatutSocial De(Component c)
        {
            var id = c ? c.GetComponentInParent<StatutSocial>() : null;
            if (id) return id;
            var joueur = c ? c.GetComponentInParent<Joueur>() : null;
            if (!joueur)
            {
                // le joueur de la scène, gardé (la recherche dans toute la scène à chaque lecture du statut coûtait) ; recherché de nouveau
                // s'il est détruit ou éteint
                if (!joueurVu || !joueurVu.gameObject.activeInHierarchy) joueurVu = Object.FindAnyObjectByType<Joueur>();
                joueur = joueurVu;
            }
            if (!joueur) return null;
            return joueur.TryGetComponent(out StatutSocial s) ? s : joueur.gameObject.AddComponent<StatutSocial>();
        }

        // Le clan du territoire où est cet objet (Aucun : terre neutre ou pas d'objet).
        public static Clan ClanIci(Component c) => c ? TerritoireClan.ClanEn(c.transform.position) : Clan.Aucun;

        // Le clan du territoire où est la source (son joueur, en général).
        public static void Changer(Component source, float ecart) => Changer(source, ClanIci(source), ecart);

        public static void Changer(Component source, Clan clan, float ecart)
        {
            if (Mathf.Approximately(ecart, 0f) || clan == Clan.Aucun) return;
            var s = De(source);
            if (s) s.Changer(clan, ecart);
        }

        // Le statut auprès du clan du territoire où est cet objet (0 en terre neutre).
        public static float ValeurDe(Component c) => ValeurDe(c, ClanIci(c));

        public static float ValeurDe(Component c, Clan clan)
        {
            var s = De(c);
            return s ? s.Valeur(clan) : 0f;
        }

        // (Les achats ne changent plus le statut depuis le 2026-11-12 — AchatDeBien et AchatDeTerrain retirés, Benjamin : « il ne faut pas que
        // ce soit automatique ». Seuls les CHOIX du joueur le changent : cartes de dialogue aujourd'hui, faveurs demain ; barème dans
        // Docs/ClansMecaniques.md § 0 bis.)

        static ReglagesRanch R => ReglagesRanch.Charges;
    }
}
