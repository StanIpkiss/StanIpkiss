using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Les POINGS du joueur (Docs/Combat.md ; 2026-11-14, Benjamin : « le joueur peut attaquer aussi avec ses poings » ; validé : clic gauche
    // les mains vides, garde au clic droit). Posé tout seul sur le joueur.
    //  - CLIC GAUCHE (rien en main, pas de menu, de dialogue, de véhicule, de cheval, de mini-jeu) : un coup (Jab_1 et Punch_1 en
    //    alternance, CorpsJoueur) ; au moment du coup, ce qui est devant lui à `porteePoing` est touché : un PNJ perd de la vie
    //    (`degatsPoingJoueur`), il réagit (CombattantPnj : il se bat ou il fuit, selon son caractère) ; c'est une AGRESSION (un délit : les
    //    autres témoins réagissent, sa victime non).
    //  - CLIC DROIT tenu : la garde (Fight_idle_1) ; les coups font moins mal (`reductionGarde`).
    //  - K.O. (sa Vie à 0) : au sol (Dying_1), il ne bouge plus, l'écran s'assombrit (EcranCombat), puis il se relève.
    public class PoingsJoueur : MonoBehaviour
    {
        const float Impact = 0.22f;   // s après le début du coup

        Mains mains;
        Joueur joueur;
        CorpsJoueur corps;
        Vie vie;
        float prochainCoup, impactA = -1f;
        bool droit;
        readonly RaycastHit[] touches = new RaycastHit[16];

        static PoingsJoueur actuel;
        // Le joueur est K.O. (Interaction bloque alors le déplacement).
        public static bool KO => actuel && actuel.vie && actuel.vie.EstKO;

        static ReglagesRanch R => ReglagesRanch.Charges;

        // Posé sur le joueur à CHAQUE chargement de scène (2026-11-17, audit : posé une seule fois par Play, le joueur de la carte principale
        // après le tutoriel, ou celui d'une partie chargée [F10], n'avait ni poings ni écran K.O.). Comme TemoinPnj : un seul abonnement
        // (retiré puis remis : Play rapide, sans rechargement du code), jamais deux PoingsJoueur sur le même joueur.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Brancher()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Poser;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += Poser;
        }

        static void Poser(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            var j = Object.FindAnyObjectByType<Joueur>();
            if (j && !j.GetComponent<PoingsJoueur>()) j.gameObject.AddComponent<PoingsJoueur>();
        }

        void OnDestroy()
        {
            if (actuel == this) actuel = null;
        }

        void Awake()
        {
            actuel = this;
            joueur = GetComponent<Joueur>();
            mains = GetComponentInChildren<Mains>();
            corps = GetComponentInChildren<CorpsJoueur>();
            vie = Vie.De(this);
            vie.Touche += (degats, frappeur) =>
            {
                EcranCombat.Coup();
                // (2026-12-28, Benjamin : « quand je tire accroupi, la caméra est buggée […] elle va vers trop le bas » : en visant, le coup ne baisse
                // plus la vue ; accroupi, pas le geste « Hit », fait debout : le corps se relevait dans la caméra ; et presque plus repoussé)
                bool vise = joueur && joueur.ZoomVisee > 0f, bas = joueur && joueur.Accroupi;
                float cote = Random.value < 0.5f ? -1f : 1f;
                Secouer(vise ? new Vector2(0f, cote) : new Vector2(3f, 2f * cote));   // le coup reçu secoue la vue
                if (corps && !vie.EstKO && !bas) corps.JouerGeste("Hit");
                if (frappeur && mains) Bousculade.Pousser(mains, frappeur.position, (R ? R.reculBagarre : 0.6f) * (bas ? 0.15f : 1f));
            };
        }

        // Les mains sont libres pour se battre : rien en main, rien d'autre en cours, le curseur pris par le jeu.
        bool Libre =>
            mains && mains.Inventaire && mains.Inventaire.EnMain == null && !mains.Brouette && !mains.BeteMenee && !mains.PouleTenue && !mains.Porte && !mains.Pancarte
            && !mains.Vehicule && !mains.Monture && !mains.Siege && !mains.Tuyau && !mains.Occupe && !mains.MenuOuvert
            && Cursor.lockState == CursorLockMode.Locked && !DialoguePnj.DialogueBloquant && !vie.EstKO;   // (une réplique seule laisse frapper, 2026-11-30)

        void Update()
        {
            if (corps) corps.KO = vie.EstKO;
            EcranCombat.Suivre(vie);
            var souris = Mouse.current;
            bool libre = Libre && souris != null;

            bool garde = libre && souris.rightButton.isPressed;
            vie.Garde = garde;
            if (corps) corps.Garde = garde;

            if (libre && !garde && souris.leftButton.wasPressedThisFrame && Interaction.ImageClic != Time.frameCount && Time.time >= prochainCoup)
            {
                prochainCoup = Time.time + (R ? R.cadencePoing : 0.55f);
                droit = !droit;
                if (corps) { corps.JouerGeste(droit ? "Punch_1" : "Jab_1"); corps.Coup(droit); }
                Secouer(new Vector2(-1.2f, droit ? 0.6f : -0.6f));   // le regard part un peu avec le coup
                impactA = Time.time + Impact;
            }
            if (impactA >= 0f && Time.time >= impactA)
            {
                impactA = -1f;
                Toucher();
            }
            SuivreSecousse();
        }

        // Une petite secousse du regard (un coup donné, un coup reçu), qui s'éteint en 0,2 s (Joueur.SecousseCamera : celui qui secoue la
        // remet à zéro).
        Vector2 secousse;
        float finSecousse = -1f;
        const float DureeSecousse = 0.2f;

        void Secouer(Vector2 force)
        {
            secousse = force;
            finSecousse = Time.time + DureeSecousse;
        }

        void SuivreSecousse()
        {
            if (!joueur || finSecousse < 0f) return;
            if (Time.time >= finSecousse) { joueur.SecousseCamera = Vector2.zero; finSecousse = -1f; return; }
            joueur.SecousseCamera = secousse * ((finSecousse - Time.time) / DureeSecousse);
        }

        // Ce qui est devant lui, à portée de poing : un PNJ prend le coup.
        void Toucher()
        {
            var vue = mains ? mains.CameraJoueur : null;
            if (!vue) return;
            float portee = R ? R.porteePoing : 1.8f;
            int n = Physics.SphereCastNonAlloc(vue.position, 0.35f, vue.forward, touches, portee, ~0, QueryTriggerInteraction.Ignore);
            Transform cible = null;
            float plusPres = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var t = touches[i].transform;
                if (t.IsChildOf(transform)) continue;
                if (touches[i].distance < plusPres) { plusPres = touches[i].distance; cible = t; }
            }
            if (!cible) return;
            var combattant = CombattantPnj.De(cible);
            if (!combattant) return;   // (pas un PNJ : un mur, une bête… rien pour l'instant)
            combattant.PrendreCoup(R ? R.degatsPoingJoueur : 15f, joueur ? joueur.transform : transform, mains);
            // le coup porte : une secousse plus forte, une bouffée de poussière là où il touche
            Secouer(new Vector2(-2.2f, droit ? 1.2f : -1.2f));
            EffetCoup.Jouer(PointTouche(cible, vue));
        }

        static Vector3 PointTouche(Transform cible, Transform vue)
        {
            var c = cible.GetComponentInParent<Collider>();
            var p = c ? c.ClosestPoint(vue.position + vue.forward * 0.8f) : cible.position + Vector3.up * 1.4f;
            return p;
        }
    }
}
