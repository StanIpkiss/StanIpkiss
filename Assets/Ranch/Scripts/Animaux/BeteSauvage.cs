using UnityEngine;

namespace Ranch
{
    // Sauvage ou pas : ce composant est sur chaque bête qui peut l'être (prefabs Bovin, Cheval, TaureauNoir), avec sa
    // case « Sauvage ». Une bête sauvage est en liberté, à personne : elle ne se laisse pas attraper. Elle flâne sur
    // son territoire, s'enfuit quand on l'approche, et prise au lasso elle se débat : c'est le mini-jeu. Elle tire sur
    // la corde dans tous les sens, rue (elle bondit, tire plus fort, la caméra est secouée) et entraîne le joueur à
    // pied ; il faut cliquer vite (clic gauche) pour la maîtriser avant qu'elle ne se libère. Maîtrisée, la case se
    // décoche : la même bête devient ce que son espèce prévoit (IApprivoisable : un bœuf du ranch mené au lasso, un
    // cheval qu'on peut monter…). Libérée (ou lasso enlevé au clic droit), elle s'enfuit et la corde revient.
    // Une bête qui n'est pas sauvage (case décochée) est à quelqu'un : ce composant ne fait rien, son espèce la mène
    // et elle se laisse attraper. La case se coche et se décoche aussi en jeu, pour tester.
    [RequireComponent(typeof(CharacterController))]
    public class BeteSauvage : MonoBehaviour, ICibleLasso
    {
        enum Etat { Flane, Fuit, SeDebat }

        [Tooltip("Coché : en liberté, à personne ; elle fuit, et se débat au lasso (il faut la maîtriser). Décoché : elle " +
                 "est à quelqu'un et se laisse attraper. Se décoche toute seule une fois maîtrisée ; se change en jeu pour tester.")]
        [SerializeField] bool sauvage;
        [Tooltip("Son nom dans les messages, si son espèce n'en donne pas (un bœuf, un cheval ont le leur).")]
        [SerializeField] string nom = "la bête sauvage";

        [Header("Sur son territoire")]
        [Tooltip("Elle flâne à moins de tant (m) de l'endroit où elle est posée.")]
        [SerializeField, Min(1f)] float rayonTerritoire = 12f;
        [SerializeField, Min(0.1f)] float vitesseFlane = 1.2f;
        [Tooltip("Secondes de pause entre deux déplacements (au hasard entre les deux valeurs).")]
        [SerializeField] Vector2 pauseFlane = new Vector2(2f, 6f);
        [Tooltip("Elle s'enfuit quand le joueur s'approche à moins de tant (m).")]
        [SerializeField, Min(0f)] float distanceFuite = 8f;
        [SerializeField, Min(0.1f)] float vitesseFuite = 6f;
        [Tooltip("Secondes de fuite avant de se calmer, si on ne la suit plus.")]
        [SerializeField, Min(0.1f)] float dureeFuite = 3f;

        [Header("Déplacements")]
        [Tooltip("Distance (m) à laquelle elle voit les obstacles devant elle (murs, clôtures, bêtes) : elle les contourne.")]
        [SerializeField, Min(0.5f)] float vueObstacles = 5f;
        [Tooltip("Directions essayées autour d'elle pour choisir où courir (plus : plus fin, mais plus coûteux).")]
        [SerializeField, Range(4, 32)] int directionsEssayees = 16;

        [Header("Au lasso : le mini-jeu")]
        [Tooltip("Maîtrise au départ (0 à 1) : à 1, elle est maîtrisée ; à 0, elle se libère.")]
        [SerializeField, Range(0.05f, 0.95f)] float maitriseDepart = 0.35f;
        [Tooltip("Maîtrise gagnée à chaque clic gauche.")]
        [SerializeField, Min(0f)] float gainParClic = 0.06f;
        [Tooltip("Maîtrise perdue par seconde : elle se débat sans arrêt.")]
        [SerializeField, Min(0f)] float perteParSeconde = 0.22f;
        [Tooltip("Secondes entre deux ruades (au hasard entre les deux valeurs) : elle bondit, tire fort, la maîtrise chute.")]
        [SerializeField] Vector2 intervalleRuades = new Vector2(1f, 2.5f);
        [Tooltip("Maîtrise perdue d'un coup à chaque ruade.")]
        [SerializeField, Min(0f)] float perteRuade = 0.08f;
        [Tooltip("Hauteur (m) du bond d'une ruade.")]
        [SerializeField, Min(0f)] float hauteurRuade = 0.35f;
        [Tooltip("Vitesse à laquelle elle tire sur la corde (m/s) ; une ruade la multiplie un instant.")]
        [SerializeField, Min(0.1f)] float vitesseDebat = 3.5f;
        [Tooltip("Corde tendue, part de sa traction qui entraîne le joueur à pied (0 : le joueur ne bouge pas, 1 : il suit tout).")]
        [SerializeField, Range(0f, 1f)] float entrainement = 0.35f;
        [Tooltip("Secousse de la caméra (degrés) au plus fort d'une ruade.")]
        [SerializeField, Min(0f)] float secousseRuade = 4f;

        const float Gravite = 20f;

        public bool Sauvage => sauvage;
        // Une bête sauvage se prend au lasso (pour se débattre) ; une bête à quelqu'un, c'est son espèce qu'on attrape.
        public bool PeutEtreAttrapee => sauvage && etat != Etat.SeDebat;
        public bool SeDebat => etat == Etat.SeDebat;
        // La maîtrise du mini-jeu (0 à 1).
        public float Maitrise => maitrise;
        // Son agitation au bout de la corde (0 à 1) : la main qui la tient tremble d'autant.
        public float Agitation { get; private set; }
        // Sa vitesse à plat (m/s) et sa rotation (degrés par seconde) : pour l'animation de son espèce (un cheval galope).
        public float Vitesse { get; private set; }
        public float VitesseLacet { get; private set; }

        // Le nom de son espèce s'il y en a un (« Gaston », « le cheval »), sinon le sien.
        public string Nom => GetComponent<Bovin>() is Bovin bovin && bovin ? bovin.Nom
                           : GetComponent<Cheval>() is Cheval cheval && cheval ? cheval.Nom : nom;

        CharacterController corps;
        Etat etat;
        Vector3 territoire, destination, directionDebat;
        float finPause, finFuite, maitrise, prochaineRuade, prochainChangement, ruade, longueurTenue;
        float lacet, bascule, vitesseVerticale, tempsBloque;
        // La fuite : la direction choisie, et quand la rechoisir.
        Vector3 directionFuite;
        float prochainChoix;
        readonly RaycastHit[] impacts = new RaycastHit[16];
        Mains meneur;
        Lasso lasso;
        Transform joueur;

        void Awake()
        {
            corps = GetComponent<CharacterController>();
            etaitSauvage = sauvage;
            CommencerLiberte();
        }

        void Start()
        {
            var j = FindAnyObjectByType<Joueur>();
            joueur = j ? j.transform : null;
        }

        void OnDisable() => ArreterSecousse();

        // Son territoire est là où elle est quand elle devient sauvage (au départ, ou cochée en jeu).
        void CommencerLiberte()
        {
            territoire = transform.position;
            lacet = transform.eulerAngles.y;
            etat = Etat.Flane;
            destination = PointDuTerritoire();
        }

        bool etaitSauvage;

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            // La case changée en jeu (pour tester) : elle devient sauvage là où elle est, ou se calme.
            if (sauvage != etaitSauvage)
            {
                etaitSauvage = sauvage;
                if (sauvage) DevenirSauvage();
                else Calmer();
            }
            if (!sauvage) return;
            Vector3 avant = transform.position;
            float lacetAvant = lacet;
            switch (etat)
            {
                case Etat.Flane: Flaner(dt); break;
                case Etat.Fuit: Fuir(dt); break;
                case Etat.SeDebat: SeDebattre(dt); break;
            }
            // Maîtrisée pendant l'image : elle n'est plus sauvage (et reste droite), plus rien à faire.
            if (!sauvage) return;
            Vector3 fait = transform.position - avant;
            fait.y = 0f;
            Vitesse = Mathf.Lerp(Vitesse, fait.magnitude / dt, 1f - Mathf.Exp(-8f * dt));
            VitesseLacet = Mathf.DeltaAngle(lacetAvant, lacet) / dt;
            // Le corps penche : il rue (l'arrière se lève) au bout de la corde, galope en fuyant.
            float t = Time.time;
            float voulue = etat == Etat.SeDebat ? Mathf.Sin(t * 9f) * 12f * (0.3f + ruade)
                         : etat == Etat.Fuit ? Mathf.Sin(t * 7f) * 3f : 0f;
            bascule = Mathf.Lerp(bascule, voulue, 1f - Mathf.Exp(-15f * dt));
            transform.rotation = Quaternion.Euler(bascule, lacet, 0f);
        }

        // ───── Libre ─────

        void Flaner(float dt)
        {
            if (JoueurProche())
            {
                CommencerFuite();
                return;
            }
            if (Time.time < finPause)
            {
                Deplacer(Vector3.zero, dt);
                return;
            }
            if (AllerVers(destination, vitesseFlane, dt))
            {
                finPause = Time.time + Random.Range(pauseFlane.x, pauseFlane.y);
                destination = PointDuTerritoire();
            }
        }

        // La fuite : plusieurs fois par seconde, elle choisit où courir (loin du joueur, là où c'est libre), tourne vers
        // là et court, plus lentement près d'un obstacle. Tant que le joueur la suit, elle continue ; sinon elle se calme.
        void Fuir(float dt)
        {
            if (JoueurProche(distanceFuite * 1.5f)) finFuite = Time.time + dureeFuite;
            if (Time.time >= finFuite)
            {
                etat = Etat.Flane;
                finPause = Time.time + Random.Range(pauseFlane.x, pauseFlane.y);
                destination = PointDuTerritoire();
                return;
            }
            if (Time.time >= prochainChoix)
            {
                directionFuite = ChoisirDirection(LoinDuJoueur(), 2f, 1.5f, 0.1f);
                prochainChoix = Time.time + 0.2f;
            }
            Tourner(directionFuite, dt, 270f);
            Vector3 devant = Quaternion.Euler(0f, lacet, 0f) * Vector3.forward;
            float alignement = Mathf.Max(0.3f, Vector3.Dot(devant, directionFuite));
            float prudence = Mathf.Clamp(EspaceLibre(devant) / 2.5f, 0.25f, 1f);
            Deplacer(devant * vitesseFuite * alignement * prudence, dt);
        }

        bool JoueurProche() => JoueurProche(distanceFuite);

        bool JoueurProche(float distance)
        {
            if (!joueur) return false;
            Vector3 ecart = joueur.position - transform.position;
            ecart.y = 0f;
            return ecart.magnitude < distance;
        }

        void CommencerFuite()
        {
            etat = Etat.Fuit;
            finFuite = Time.time + dureeFuite;
            prochainChoix = 0f;
        }

        // À plat, la direction qui l'éloigne du joueur (son cap, s'il n'y a pas de joueur).
        Vector3 LoinDuJoueur()
        {
            Vector3 loin = joueur ? transform.position - joueur.position : Vector3.zero;
            loin.y = 0f;
            return loin.sqrMagnitude > 0.01f ? loin.normalized : Quaternion.Euler(0f, lacet, 0f) * Vector3.forward;
        }

        // La meilleure direction parmi « directionsEssayees » autour d'elle : vers « fuir » (poids « poidsFuite »), libre
        // devant (un mur, une clôture ou une bête proche la rendent mauvaise), vers son territoire si elle en sort
        // (« poidsTerritoire »), proche de son cap (pas de demi-tour brusque), plus un peu de « hasard ».
        Vector3 ChoisirDirection(Vector3 fuir, float poidsFuite, float poidsTerritoire, float hasard)
        {
            Vector3 cap = Quaternion.Euler(0f, lacet, 0f) * Vector3.forward;
            Vector3 versCentre = territoire - transform.position;
            versCentre.y = 0f;
            float dehors = Mathf.Clamp01((versCentre.magnitude - rayonTerritoire) / rayonTerritoire);
            Vector3 retour = versCentre.sqrMagnitude > 0.01f ? versCentre.normalized : Vector3.zero;
            Vector3 meilleure = cap;
            float meilleurScore = float.MinValue;
            int nombre = Mathf.Max(4, directionsEssayees);
            for (int i = 0; i < nombre; i++)
            {
                Vector3 d = Quaternion.Euler(0f, i * 360f / nombre, 0f) * Vector3.forward;
                float libre = EspaceLibre(d) / vueObstacles;
                float score = poidsFuite * Vector3.Dot(d, fuir) + 0.5f * Vector3.Dot(d, cap)
                              + poidsTerritoire * dehors * Vector3.Dot(d, retour) + Random.Range(-hasard, hasard)
                              - 3f * (1f - libre) * (1f - libre);
                if (score <= meilleurScore) continue;
                meilleurScore = score;
                meilleure = d;
            }
            return meilleure;
        }

        // Combien de mètres (jusqu'à « vueObstacles ») elle peut courir dans cette direction avant de toucher quelque
        // chose de son corps : un mur, une clôture, une autre bête, le joueur. Pas le sol (une pente se monte).
        float EspaceLibre(Vector3 direction)
        {
            Vector3 centre = transform.position + Vector3.up * (corps.center.y);
            int nombre = Physics.SphereCastNonAlloc(centre, corps.radius * 0.8f, direction, impacts, vueObstacles, ~0, QueryTriggerInteraction.Ignore);
            float libre = vueObstacles;
            for (int i = 0; i < nombre; i++)
            {
                var c = impacts[i].collider;
                if (c.transform.IsChildOf(transform) || impacts[i].normal.y > 0.6f) continue;
                // Ce qui la touche déjà (distance 0) compte comme collé à elle.
                libre = Mathf.Min(libre, impacts[i].distance);
            }
            return libre;
        }

        // Un point de son territoire qu'elle peut rejoindre tout droit (sinon le premier essayé : elle ira ailleurs si
        // elle bute).
        Vector3 PointDuTerritoire()
        {
            Vector3 premier = territoire;
            for (int essai = 0; essai < 8; essai++)
            {
                var cercle = Random.insideUnitCircle * rayonTerritoire;
                Vector3 point = territoire + new Vector3(cercle.x, 0f, cercle.y);
                if (essai == 0) premier = point;
                if (!corps) return point;
                Vector3 ecart = point - transform.position;
                ecart.y = 0f;
                if (ecart.magnitude < 0.5f || EspaceLibre(ecart.normalized) >= Mathf.Min(ecart.magnitude, vueObstacles)) return point;
            }
            return premier;
        }

        // ───── Au lasso ─────

        public bool Attraper(Mains mains, Lasso lassoQuiPrend)
        {
            if (etat == Etat.SeDebat || mains.BeteMenee) return false;
            meneur = mains;
            lasso = lassoQuiPrend;
            etat = Etat.SeDebat;
            maitrise = maitriseDepart;
            Ruer();
            prochainChangement = 0f;
            // La corde la tient à peu près là où elle a été prise.
            Vector3 ecart = transform.position - mains.Joueur.transform.position;
            ecart.y = 0f;
            longueurTenue = Mathf.Clamp(ecart.magnitude + 1f, 4f, lasso ? lasso.LongueurCorde : 16f);
            return true;
        }

        public bool TenueAuLasso(Mains mains, Lasso lassoQuiTient) => etat == Etat.SeDebat && meneur == mains && lasso == lassoQuiTient;

        // Clic droit : on lui enlève le lasso, elle s'enfuit.
        public void EnleverLeLasso(Mains mains)
        {
            if (etat == Etat.SeDebat) Liberer();
        }

        // Un clic gauche pendant qu'elle se débat : on la maîtrise un peu plus.
        public void Tirer()
        {
            if (etat != Etat.SeDebat) return;
            maitrise += gainParClic;
            if (maitrise >= 1f) Maitriser();
        }

        void Ruer()
        {
            ruade = 1f;
            if (corps.isGrounded) vitesseVerticale = Mathf.Sqrt(2f * Gravite * hauteurRuade);
            prochaineRuade = Time.time + Random.Range(intervalleRuades.x, intervalleRuades.y);
            prochainChangement = 0f;
        }

        void SeDebattre(float dt)
        {
            // Le lasso rangé ou posé en plein mini-jeu : elle se libère.
            if (!meneur || !lasso || !ReferenceEquals(meneur.Inventaire.EnMain, lasso))
            {
                Liberer();
                return;
            }
            maitrise -= perteParSeconde * dt;
            if (Time.time >= prochaineRuade)
            {
                Ruer();
                maitrise -= perteRuade;
            }
            if (maitrise <= 0f)
            {
                Liberer();
                return;
            }

            // Elle tire dans tous les sens, surtout loin du joueur, mais pas dans un mur (beaucoup de hasard : elle se débat).
            Vector3 positionJoueur = meneur.Joueur.transform.position;
            if (Time.time >= prochainChangement)
            {
                directionDebat = ChoisirDirection(LoinDuJoueur(), 1.5f, 0f, 0.9f);
                prochainChangement = Time.time + Random.Range(0.4f, 1.1f);
            }
            Tourner(directionDebat, dt, 360f);
            Deplacer(directionDebat * vitesseDebat * (1f + ruade * 1.5f), dt);

            // La corde la retient : au-delà de sa longueur, elle est ramenée… et elle entraîne le joueur à pied.
            Vector3 ecart = transform.position - positionJoueur;
            ecart.y = 0f;
            float exces = ecart.magnitude - longueurTenue;
            if (exces > 0f)
            {
                Vector3 sens = ecart.normalized;
                var controleur = meneur.Joueur.GetComponent<CharacterController>();
                bool aPied = controleur && controleur.enabled;
                corps.Move(-sens * exces * (aPied ? 1f - entrainement : 1f));
                if (aPied) controleur.Move(sens * exces * entrainement);
            }

            ruade = Mathf.Max(0f, ruade - dt / 0.5f);
            Agitation = Mathf.Clamp01(0.35f + ruade * 0.65f);
            float force = secousseRuade * (0.15f + ruade);
            meneur.Joueur.SecousseCamera = new Vector2(Mathf.Sin(Time.time * 37f), Mathf.Sin(Time.time * 29f + 1.3f)) * force;
        }

        // Maîtrisée : elle n'est plus sauvage (la case se décoche) ; elle devient ce que son espèce prévoit
        // (IApprivoisable), et ce qu'elle laisse au bout de la corde y reste (un bœuf mené) ; sinon la corde revient.
        void Maitriser()
        {
            var mains = meneur;
            var lassoQuiTient = lasso;
            ArreterSecousse();
            meneur = null;
            lasso = null;
            Agitation = Vitesse = VitesseLacet = 0f;
            transform.rotation = Quaternion.Euler(0f, lacet, 0f);
            sauvage = etaitSauvage = false;
            var resteAuBout = GetComponent<IApprivoisable>()?.Apprivoiser(mains);
            if (lassoQuiTient) lassoQuiTient.ChangerDeCible(resteAuBout);
        }

        // Cochée en jeu : son espèce la lâche (plus de pâturage, plus de cavalier…), elle est en liberté là où elle est.
        void DevenirSauvage()
        {
            GetComponent<IApprivoisable>()?.DevenirSauvage();
            CommencerLiberte();
        }

        // Décochée en jeu : si elle se débattait, elle est lâchée ; elle se tient droite, son espèce reprend la main.
        void Calmer()
        {
            if (etat == Etat.SeDebat) Liberer();
            etat = Etat.Flane;
            Agitation = Vitesse = VitesseLacet = 0f;
            transform.rotation = Quaternion.Euler(0f, lacet, 0f);
        }

        // Elle se libère (ou on lui enlève le lasso) : elle s'enfuit, la corde revient.
        void Liberer()
        {
            ArreterSecousse();
            meneur = null;
            lasso = null;
            Agitation = 0f;
            CommencerFuite();
        }

        void ArreterSecousse()
        {
            if (meneur && meneur.Joueur) meneur.Joueur.SecousseCamera = Vector2.zero;
        }

        // ───── Le corps ─────

        // Vers « point », en tournant d'abord vers lui ; vrai une fois arrivée (ou bloquée : elle ira ailleurs).
        bool AllerVers(Vector3 point, float vitesse, float dt)
        {
            Vector3 ecart = point - transform.position;
            ecart.y = 0f;
            if (ecart.magnitude < 0.3f) return true;
            Vector3 sens = ecart.normalized;
            Tourner(sens, dt, 180f);
            Vector3 devant = Quaternion.Euler(0f, lacet, 0f) * Vector3.forward;
            float alignement = Mathf.Max(0.2f, Vector3.Dot(devant, sens));
            Vector3 avant = transform.position;
            Deplacer(devant * vitesse * alignement, dt);
            Vector3 fait = transform.position - avant;
            fait.y = 0f;
            tempsBloque = fait.magnitude < vitesse * alignement * dt * 0.3f ? tempsBloque + dt : 0f;
            if (tempsBloque < 1.5f) return false;
            tempsBloque = 0f;
            return true;
        }

        void Tourner(Vector3 sens, float dt, float degresParSeconde)
        {
            if (sens.sqrMagnitude < 0.0001f) return;
            float voulu = Mathf.Atan2(sens.x, sens.z) * Mathf.Rad2Deg;
            lacet = Mathf.MoveTowardsAngle(lacet, voulu, degresParSeconde * dt);
        }

        // Un pas : « horizontal » (m/s), avec la gravité (et le bond des ruades).
        void Deplacer(Vector3 horizontal, float dt)
        {
            if (corps.isGrounded && vitesseVerticale < 0f) vitesseVerticale = -2f;
            vitesseVerticale -= Gravite * dt;
            corps.Move((horizontal + Vector3.up * vitesseVerticale) * dt);
        }
    }
}
