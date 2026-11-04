using UnityEngine;

namespace Ranch
{
    // Le cheval, partie COMPÉTENCES (Benjamin, 2026-10-30 : « pour une meilleure lisibilité, tout ce qui concerne les compétences du cheval dans un script à
    // part »). C'est le même composant que Cheval (classe partielle : les réglages restent sur le composant Cheval, avec leurs valeurs) ; le reste (allures,
    // saut, cavalier, besoins…) est dans Cheval.cs. Ici :
    //  - les réglages « sans compétences » (saut maladroit, désobéissances, râles et leurs sons), la résistance aux ordres (Mener) et Mener à la longe ;
    //  - « pas monté avant l'élevage » (Obéissance) : refuser la selle, se déchaîner, éjecter le cavalier ;
    //  - le saut permis ou non (Saut) ;
    //  - sa bonne volonté en selle : résister aux ordres, casser son allure, râler (et le son du râle).
    // Les niveaux eux-mêmes sont dans EducationCheval ; les séances d'élevage dans SeanceElevage (Mener, Selle, Saut). Voir Docs/Education.md.
    public partial class Cheval
    {
        [Header("Sans compétences, il est au plus bas (EducationCheval, compétences de base)")]
        [Tooltip("Saut à 0 : part de la hauteur de saut qu'il atteint (à 0,6 : 78 cm, le vertical de 95 cm tombe) ; acquis : toute la hauteur.")]
        [SerializeField, Range(0.2f, 1f)] float sautMaladroit = 0.6f;
        [Tooltip("Saut à 0 : il part en retard jusqu'à tant de secondes après l'ordre (il saute mal placé).")]
        [SerializeField, Range(0f, 0.6f)] float retardSautMaladroit = 0.25f;
        [Tooltip("Saut à 0 : part de sa vitesse qu'il garde à la réception (maladroit, il se reçoit lourdement).")]
        [SerializeField, Range(0.3f, 1f)] float receptionMaladroite = 0.75f;
        [Tooltip("Pendant la séance de Saut (pas encore acquis) : sa qualité de saut au moins (0 : au plus bas, le vertical tombe toujours ; 1 : comme acquis). " +
                 "Il saute assez haut si le cavalier part au bon moment.")]
        [SerializeField, Range(0f, 1f)] float qualiteSautEnSeance = 0.8f;
        [Tooltip("Obéissance à 0 : combien de fois par minute il casse son allure (et tire d'un côté), au trot ; au galop, une fois et demie plus.")]
        [SerializeField, Min(0f)] float desobeissancesParMinute = 6f;
        [Tooltip("Secondes où il casse son allure : du galop au trot, du trot au pas (au hasard entre les deux).")]
        [SerializeField] Vector2 dureeDesobeissance = new Vector2(1.2f, 2.5f);
        [Tooltip("Pendant qu'il désobéit, il tire d'un côté (0 : non ; 1 : un plein virage).")]
        [SerializeField, Range(0f, 1f)] float tirageDesobeissance = 0.35f;
        [Tooltip("Secondes entre deux râles (au hasard entre les deux valeurs), désobéissances comprises. Plus il est obéissant, plus il en saute ; acquis, plus aucun.")]
        [SerializeField] Vector2 intervalleRales = new Vector2(10f, 20f);
        [Header("Monté : il résiste aux ordres (compétence Mener)")]
        [Tooltip("Monté, Mener à 0 : la chance qu'il résiste à CHAQUE ordre (tourner, aller plus vite, s'arrêter) en râlant ; elle baisse avec Mener, 0 une fois " +
                 "Mener acquis (Mener = se laisser diriger, à pied comme monté ; Benjamin, 2026-10-30).")]
        [SerializeField, Range(0f, 1f)] float resisterA0 = 1f;
        [Tooltip("Secondes où il résiste à un ordre (au hasard entre les deux).")]
        [SerializeField] Vector2 dureeResistance = new Vector2(0.7f, 1.4f);
        [Tooltip("Pendant qu'il résiste à un virage : la part du virage qu'il fait quand même (0 : rien ; 1 : tout).")]
        [SerializeField, Range(0f, 1f)] float virageEnResistant = 0.15f;
        [Tooltip("Secondes d'un râle : la tête qui se lève d'un coup, secoue, les oreilles couchées, puis redescend (RaleCheval).")]
        [SerializeField, Range(0.5f, 4f)] float dureeRale = 1.6f;
        [Header("Sons du râle (à mettre : un au hasard à chaque fois ; vide, rien)")]
        [Tooltip("Quand il râle : souffle, ronchonnement…")]
        [SerializeField] AudioClip[] sonsRale = new AudioClip[0];
        [Tooltip("Quand il casse son allure malgré l'ordre : un hennissement de protestation… (vide : un son de râle).")]
        [SerializeField] AudioClip[] sonsDesobeissance = new AudioClip[0];
        [SerializeField, Range(0f, 1f)] float volumeRale = 0.8f;
        [Tooltip("Mené à la longe, sans la compétence Mener : il se plante, ne s'arrête pas, tire la tête (voir Docs/Education.md).")]
        [SerializeField] MenerEnMain menerEnMain = new MenerEnMain();
        public MenerEnMain MenerEnMain => menerEnMain;

        // ───── Pas monté avant l'élevage (RÈGLE de Benjamin, 2026-10-30 ; Docs/Education.md) ─────
        // « Le cheval, au départ, ne peut pas être monté. Si le joueur veut mettre une selle, il s'énerve et enlève la selle. S'il tente de monter sur un cheval
        // qui n'est pas élevé, il se déchaîne, court partout et éjecte le joueur. » Il faut au moins `obeissancePourMonter` (30 %) d'Obéissance (son mini-jeu :
        // « accepter la selle », SeanceSelle). Pas de texte : son comportement le dit (un objectif = une tâche à finir, pas un constat ; Benjamin 2026-10-30).

        [Header("Pas monté avant l'élevage")]
        [Tooltip("Obéissance (0-100) qu'il faut pour le seller et le monter. En dessous : il refuse la selle (elle tombe à côté), et monté (déjà sellé), il se " +
                 "déchaîne puis éjecte le cavalier.")]
        [SerializeField, Range(0f, 100f)] float obeissancePourMonter = 30f;
        [Tooltip("Secondes qu'il se déchaîne avant d'éjecter le cavalier (au hasard entre les deux) ; force de ses ruades (0 à 1) ; vitesse à laquelle le cavalier est " +
                 "projeté (m/s) : sur le côté, et vers le haut.")]
        [SerializeField] Vector2 dureeDechaine = new Vector2(2f, 3.5f);
        [SerializeField, Range(0f, 1f)] float ruadeDechaine = 0.6f;
        [SerializeField] Vector2 projectionEjection = new Vector2(3f, 3.5f);

        // L'Obéissance ne décide plus rien (Benjamin, 2026-11-04 : l'élevage est refait, elle sera retirée) : un cheval qui n'est plus sauvage se monte.
        public bool PeutEtreMonte => true;
        // Calmé à l'approche (Benjamin, 2026-11-04 : « s'il arrive à le calmer, ensuite il pourra le monter ») : il reste à le débourrer.
        public void AccepterLeCavalier()
        {
            vitesse = 0f;
            ADebourrer = true;
        }

        // Le rodéo : calmé à l'approche, il reste à le débourrer : il se monte à cru, et se débat (RodeoCheval).
        [Header("Rodéo (le monter après l'avoir calmé)")]
        [SerializeField] RodeoCheval rodeo = new RodeoCheval();
        public RodeoCheval Rodeo => rodeo;
        public bool ADebourrer { get; set; }
        const string ObjectifRodeo = "Rodeo";
        // Ce que le cavalier ressent d'un coup, très exagéré (Benjamin, 2026-11-04 : « il faut vraiment sentir la différence ») : par degré de bascule, le regard (degrés), sa
        // place (m) et le champ de vision. Cabré : loin en arrière et vers le haut, presque le ciel, le champ s'ouvre. Vers l'avant : il plonge, presque les sabots, le champ
        // se resserre ; moins loin devant, pour ne pas traverser l'encolure.
        const float RegardRodeoAvant = 1.9f, RegardRodeoArriere = 1.7f, AvanceRodeo = 0.02f, BaisseRodeo = 0.012f, ReculRodeo = 0.03f, MonteeRodeo = 0.03f, ChampRodeo = 0.45f;
        float RegardRodeo => rodeo.Bascule * (rodeo.Bascule > 0f ? RegardRodeoAvant : RegardRodeoArriere);
        Vector3 PlaceRodeo => rodeo.Bascule > 0f
            ? (transform.forward * AvanceRodeo + Vector3.down * BaisseRodeo) * rodeo.Bascule
            : (transform.forward * ReculRodeo + Vector3.down * MonteeRodeo) * rodeo.Bascule;

        // Où il en est, dans l'objectif : un point par réussite ; une erreur en retire un.
        int pointsRodeo = -1;

        void EcrireObjectifRodeo()
        {
            int pleins = rodeo.Reussites;
            if (!rodeo.EnCours || pleins == pointsRodeo) return;
            pointsRodeo = pleins;
            var texte = new System.Text.StringBuilder("Rester sur le cheval ");
            for (int i = 0; i < rodeo.reussitesATenir; i++) texte.Append(i < pleins ? " <color=#73F273>•</color>" : " <color=#FFFFFF66>•</color>");
            Objectifs.Ajouter(ObjectifRodeo, texte.ToString());
        }

        void SuivreRodeo()
        {
            var issue = rodeo.Suivre(this);
            Agite = rodeo.EnCours;
            EcrireObjectifRodeo();
            if (cavalier) cavalier.Joueur.SecousseCamera = rodeo.Secousse;
            if (issue == RodeoCheval.Issue.Tenu)
            {
                ADebourrer = false;
                if (cavalier) cavalier.Joueur.SecousseCamera = Vector2.zero;
                Objectifs.Cocher(ObjectifRodeo);
                Raler(false, 0f);
            }
            else if (issue == RodeoCheval.Issue.Tombe)
            {
                Ejecter();
            }
        }
        public bool Dechaine => Time.time < finDechaine;
        bool dechainePrevu;
        float finDechaine = -1f, prochainVirageDechaine, sensDechaine, finRuadeRefus = -1f;

        // Il refuse la selle : il rue, râle, et la selle tombe par terre à côté de lui.
        void RefuserLaSelle(Mains mains, Selle selle)
        {
            mains.Inventaire.Retirer(selle);
            Vector3 cote = Vector3.Dot(mains.Joueur.transform.position - transform.position, transform.right) >= 0f ? transform.right : -transform.right;
            Vector3 ou = transform.position + cote * (corps.radius + 0.7f) + Vector3.up;
            if (Physics.Raycast(ou, Vector3.down, out RaycastHit sol, 3f, ~0, QueryTriggerInteraction.Ignore)) ou = sol.point;
            selle.PoserA(ou, transform.eulerAngles.y + 90f);
            Raler(false, 1f);
            finRuadeRefus = Time.time + 0.7f;
        }

        // Il se déchaîne (monté sans assez d'Obéissance) : il trotte en virant au hasard, rue, l'écran du cavalier tremble ; puis il l'éjecte.
        void SeDechainer(ref bool avance, ref bool retient, ref float direction, ref int allure)
        {
            if (dechainePrevu && EnSelle)
            {
                dechainePrevu = false;
                finDechaine = Time.time + Random.Range(dureeDechaine.x, dureeDechaine.y);
                prochainVirageDechaine = -1f;
                Raler(false, 1f);
            }
            if (!Dechaine) return;
            if (Time.time >= prochainVirageDechaine)
            {
                sensDechaine = Random.Range(-1f, 1f);
                prochainVirageDechaine = Time.time + Random.Range(0.5f, 1.1f);
            }
            avance = true;
            retient = false;
            direction = sensDechaine;
            allure = Trot;
            Ruade = Mathf.Clamp01(0.5f + 0.5f * Mathf.Sin(Time.time * 8f)) * ruadeDechaine;
            Agite = true;
            if (cavalier) cavalier.Joueur.SecousseCamera = new Vector2(Mathf.Sin(Time.time * 29f), Mathf.Sin(Time.time * 21f + 1f)) * 2.5f;
            if (Time.time >= finDechaine - Time.deltaTime) Ejecter();
        }

        // Le cavalier est éjecté sur le côté (ChuteJoueur : il tombe, se relève) ; le cheval se calme.
        void Ejecter()
        {
            finDechaine = -1f;
            Ruade = 0f;
            Agite = false;
            // Le rodéo s'arrête avec lui (sinon il continuait sans cavalier).
            if (rodeo.EnCours) rodeo.Arreter();
            Objectifs.Retirer(ObjectifRodeo);
            if (!cavalier) return;
            Debug.Log($"Ranch : rodéo : éjecté ({rodeo.Reussites} réussites, {rodeo.Erreurs} erreurs).", this);
            var pilote = cavalier;
            var joueur = pilote.Joueur;
            joueur.SecousseCamera = Vector2.zero;
            joueur.TangagePorte = joueur.RoulisPorte = joueur.ChampPorte = 0f;
            joueur.DecalagePorte = Vector3.zero;
            IgnorerCavalier(false);
            pilote.Monture = null;
            cavalier = null;
            descend = false;
            transition = 1f;
            trot = galop = false;
            Vector3 cote = Random.value < 0.5f ? transform.right : -transform.right;
            ChuteJoueur.Renverser(joueur, cote * projectionEjection.x + Vector3.up * projectionEjection.y + transform.forward * vitesse * 0.3f, 1.6f, 1.2f, 3f);
            vitesse *= 0.3f;
        }

        // RÈGLE (Benjamin, 2026-10-30) : de base le cheval NE SAUTE PAS ; il saute une fois la compétence Saut ACQUISE (100 %), ou pendant sa séance de Saut
        // (SeanceSaut, dans la carrière). Sinon, [Espace] le fait râler, et devant la barre d'un obstacle il s'arrête au lieu de la prendre.
        public bool PeutSauter
        {
            get
            {
                if (Education.Niveau(CompetenceDeBase.Saut) >= 100f) return true;
                var s = SeanceElevage.Courante as SeanceSaut;
                return s && s.Cheval == this && !s.EnAttente && !s.Terminee;
            }
        }

        // ───── Son saut MAX (onglet Amélioration ; Benjamin, 2026-10-30 : « chaque cheval aura un saut max ; au début il est au niveau le plus bas ;
        // à 100 %, il atteint son max ») ─────
        [Header("Saut max (onglet Amélioration)")]
        [Tooltip("La plus haute barre (m) qu'il passe une fois l'Amélioration du saut à 100 %. Au plus bas (0 %) : le vertical, 0,95 m. À régler pour chaque " +
                 "cheval (selon son type, plus tard).")]
        [SerializeField, Min(BarreDeBase)] float hauteurBarreMax = 1.3f;
        public const float BarreDeBase = 0.95f;
        public float HauteurBarreMax => Mathf.Max(BarreDeBase, hauteurBarreMax);
        // La barre qu'il passe à ce niveau d'amélioration (0-100).
        public float BarreA(float amelioration) => Mathf.Lerp(BarreDeBase, HauteurBarreMax, Mathf.Clamp01(amelioration / 100f));
        // Le niveau d'amélioration du saut qui compte maintenant : pendant sa séance d'amélioration, le niveau visé (la barre est posée à sa hauteur).
        float AmeliorationSautEnCours
        {
            get
            {
                var s = SeanceElevage.Courante as SeanceAmeliorationSaut;
                return s && s.Cheval == this && !s.EnAttente && !s.Terminee ? s.Cible : Education.Niveau(Amelioration.Saut);
            }
        }
        // Ce qu'il saute en plus (m) grâce à son amélioration : la barre qu'il passe au-dessus du vertical (0 au plus bas).
        float BonusSaut => BarreA(AmeliorationSautEnCours) - BarreDeBase;

        // ───── Sa bonne volonté en selle (compétence Obéissance ; Benjamin, 2026-10-29 : « au début, quand le joueur manie le cheval, il va râler, faire des
        // trucs qu'il n'a pas envie ») ─────
        // Sans dressage : il RÂLE (oreilles couchées, la tête qui secoue : RaleCheval), parfois sans rien faire, parfois en CASSANT SON ALLURE (du galop au
        // trot, du trot au pas) et en tirant d'un côté, un moment, malgré l'ordre ; et il résiste aux ordres selon Mener (ResisterAuxOrdres). Le dressage =
        // le plus bas d'Obéissance et de Mener (Dressage) : plus il est dressé, plus c'est rare ; les deux acquises, plus jamais.
        float finDesobeissance = -1f, sensTirage;
        int allureCassee;
        float debutRale = -100f, prochainRale = -1f;
        public float DureeRale => dureeRale;
        // Où en est le râle (0 à 1), -1 : il ne râle pas (RaleCheval en tire le geste : la tête qui se lève, secoue, redescend).
        public float PhaseRale
        {
            get
            {
                float t = (Time.time - debutRale) / DureeRale;
                return t >= 0f && t <= 1f ? t : -1f;
            }
        }
        public int Desobeissances { get; private set; }
        public int Rales { get; private set; }
        public bool Desobeit => Time.time < finDesobeissance;
        // 0 à 1 : il râle (lu par RaleCheval : oreilles et tête).
        public float Rale { get; private set; }

        // LES DEUX COMPÉTENCES (Benjamin, 2026-10-30) : MENER = se laisser DIRIGER par le joueur, à pied (la longe) comme monté ; OBÉISSANCE = se laisser MONTER.
        // Monté, c'est donc Mener qui décide s'il écoute les ordres (tourner, accélérer, s'arrêter) ; il n'est normal que les deux acquises.
        public float Dressage => Mathf.Min(Education.Maitrise(CompetenceDeBase.Obeissance), Education.Maitrise(CompetenceDeBase.Mener));
        // 0 (Mener acquis) à 1 (Mener à 0) : la chance qu'il résiste à chaque ordre.
        public float Resistance => resisterA0 * (1f - Education.Maitrise(CompetenceDeBase.Mener));
        public int Resistances { get; private set; }
        public bool ResisteVirage => Time.time < finResisteVirage;
        public bool ResisteArret => Time.time < finResisteArret;
        public bool ResisteAllure => Time.time < finResisteAllure;
        float finResisteVirage = -1f, finResisteArret = -1f, finResisteAllure = -1f, directionAvant;
        int allureAvant, allureGardee;
        bool avanceAvant, retientAvant;

        // Chaque ORDRE du cavalier (Benjamin, 2026-10-30 : « il doit à chaque fois huer, râler, pour montrer qu'il ne veut pas ») : avec la chance `Resistance`,
        // il résiste un moment ET LE MONTRE (il râle : son, tête qui secoue, oreilles couchées ; ruade légère) : un virage demandé, il tourne à peine ; une
        // allure plus vive, il garde la sienne ; l'arrêt, il continue un peu.
        void ResisterAuxOrdres(ref bool avance, ref bool retient, ref int allure, ref float direction)
        {
            float chance = Resistance;
            bool nouveauVirage = Mathf.Abs(direction) > 0.1f && (Mathf.Abs(directionAvant) <= 0.1f || Mathf.Sign(direction) != Mathf.Sign(directionAvant));
            bool plusVite = avance && avanceAvant && allure > allureAvant;
            bool arret = (avanceAvant && !avance) || (retient && !retientAvant);
            int allureDavant = allureAvant;
            directionAvant = direction;
            allureAvant = allure;
            avanceAvant = avance;
            retientAvant = retient;
            if (chance > 0f)
            {
                if (nouveauVirage && vitesse > 0.5f && Random.value < chance) Resister(ref finResisteVirage);
                if (plusVite && Random.value < chance) { Resister(ref finResisteAllure); allureGardee = allureDavant; }
                if (arret && vitesse > 0.5f && Random.value < chance) Resister(ref finResisteArret);
            }
            if (ResisteVirage) direction *= virageEnResistant;
            if (ResisteAllure) allure = Mathf.Min(allure, allureGardee);
            if (ResisteArret) { avance = true; retient = false; allure = Mathf.Min(allure, Mathf.Max(Pas, allureAvant)); }
        }

        void Resister(ref float fin)
        {
            fin = Time.time + Random.Range(dureeResistance.x, dureeResistance.y);
            Resistances++;
            // Un râle à chaque fois (au plus un par durée de râle : deux ordres coup sur coup, un seul râle).
            Raler(true, DureeRale);
        }

        void Desobeir(float dt, ref bool avance, ref bool retient, ref int allure, ref float direction)
        {
            ResisterAuxOrdres(ref avance, ref retient, ref allure, ref direction);
            float mauvais = Mathf.Pow(1f - Dressage, 1.5f);
            if (Desobeit)
            {
                allure = Mathf.Min(allure, allureCassee);
                direction += sensTirage * tirageDesobeissance;
            }
            else if (avance && vitesse > 1f)
            {
                float effort = allure >= allures.Length - 1 ? 1.5f : allure >= Trot ? 1f : 0.4f;
                if (Random.value < desobeissancesParMinute / 60f * mauvais * effort * dt)
                {
                    finDesobeissance = Time.time + Random.Range(dureeDesobeissance.x, dureeDesobeissance.y);
                    allureCassee = Mathf.Max(Pas, allure - 1);
                    sensTirage = Random.value < 0.5f ? -1f : 1f;
                    Desobeissances++;
                    Raler(true);
                }
                // (Plus de gain d'Obéissance en le montant : elle ne monte que par les séances, palier par palier ; règle du 2026-10-30.)
            }
            RalerSansRaison(mauvais);
        }

        // Le râle sans rien faire (monté, ou mené à la longe) : un toutes les 10 à 20 s (`intervalleRales`) après le précédent ; à chaque échéance, il râle
        // avec la chance `mauvais` (compétence à 0 : toujours ; acquise : jamais), sinon il attend la suivante.
        void RalerSansRaison(float mauvais)
        {
            if (prochainRale < 0f) prochainRale = Time.time + Random.Range(intervalleRales.x, intervalleRales.y);
            if (Time.time >= prochainRale)
            {
                if (Random.value < mauvais) Raler();
                prochainRale = Time.time + Random.Range(intervalleRales.x, intervalleRales.y);
            }
        }

        // Faux s'il vient déjà de râler (moins de `ecartMin` s ; par défaut `intervalleRales.x`). Mené, MenerEnMain le fait râler à son rythme (4 s au plus près).
        public bool Raler(bool desobeit = false, float ecartMin = -1f)
        {
            // Jamais deux râles à moins de `intervalleRales.x` (10 s) l'un de l'autre, même quand il casse son allure (il désobéit, mais sans râler une
            // deuxième fois) ; chaque râle repousse le prochain râle sans rien faire.
            if (Time.time - debutRale < (ecartMin >= 0f ? Mathf.Max(ecartMin, DureeRale) : intervalleRales.x)) return false;
            debutRale = Time.time;
            prochainRale = Time.time + Random.Range(intervalleRales.x, intervalleRales.y);
            Rales++;
            // Son son (ceux de Benjamin : un au hasard, jamais deux fois le même de suite ; quand il désobéit, ceux de la désobéissance s'il y en a). Les cases
            // vides de la liste sont sautées (avant, tomber sur l'une d'elles faisait un râle muet).
            var clip = SonAuHasard(desobeit ? sonsDesobeissance : null) ?? SonAuHasard(sonsRale);
            if (!clip) return true;
            if (sourcesRale == null)
            {
                var o = new GameObject("SonsRale");
                o.transform.SetParent(transform, false);
                o.transform.localPosition = new Vector3(0f, 1.6f, 1.1f);
                sourcesRale = new AudioSource[2];
                for (int k = 0; k < 2; k++)
                {
                    var s = sourcesRale[k] = o.AddComponent<AudioSource>();
                    s.playOnAwake = false;
                    s.spatialBlend = 1f;
                    s.dopplerLevel = 0f;   // sans Doppler (comme les sabots) : au galop, le son ne doit pas « chanter »
                    s.minDistance = 2f;
                    s.maxDistance = 30f;
                }
            }
            // Une seule voix de râle à la fois : celle qui joue encore s'éteint en 80 ms (couper net claque), la nouvelle part sur l'autre source.
            var ancienne = sourcesRale[voixRale];
            if (ancienne.isPlaying) StartCoroutine(Eteindre(ancienne, 0.08f));
            voixRale = 1 - voixRale;
            var source = sourcesRale[voixRale];
            source.Stop();
            source.clip = clip;
            source.volume = volumeRale;
            source.pitch = Random.Range(0.94f, 1.06f);
            source.Play();
            return true;
        }

        // 0 à 1 : la courbe du râle en cours (lue par RaleCheval), monté ou mené.
        void SuivreRale()
        {
            float t = (Time.time - debutRale) / DureeRale;
            Rale = t >= 0f && t <= 1f ? Mathf.Sin(t * Mathf.PI) : 0f;
        }

        AudioSource[] sourcesRale;
        int voixRale;

        static System.Collections.IEnumerator Eteindre(AudioSource source, float duree)
        {
            float depart = source.volume;
            for (float t = 0f; t < duree && source; t += Time.deltaTime)
            {
                source.volume = depart * (1f - t / duree);
                yield return null;
            }
            if (source) source.Stop();
        }

        AudioClip dernierSonRale;
        AudioClip SonAuHasard(AudioClip[] sons)
        {
            if (sons == null) return null;
            var pleins = System.Array.FindAll(sons, s => s);
            if (pleins.Length == 0) return null;
            var autres = pleins.Length > 1 ? System.Array.FindAll(pleins, s => s != dernierSonRale) : pleins;
            dernierSonRale = autres[Random.Range(0, autres.Length)];
            return dernierSonRale;
        }

    }
}
