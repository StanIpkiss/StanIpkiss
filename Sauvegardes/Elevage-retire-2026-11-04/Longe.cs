using UnityEngine;

namespace Ranch
{
    // La longe : une corde de `longueur` (1,5 m) avec un mousqueton au bout, qu'on prend ([E]) et qu'on tient en main ; Docs/Elevage.md « La longe ».
    // En main, elle pend de la main du joueur. Sur un cheval qui porte le licol, « Attacher la longe » (roue d'actions) lance son mini-jeu (MiniJeuLonge :
    // brancher le mousqueton sur l'anneau sous la mâchoire, comme pour le licol). Attachée, le cheval SUIT le joueur : il marche vers lui dès qu'il est à plus de
    // `distanceSuivi`, s'arrête à `distanceArret`, trotte si le joueur va plus vite que son pas ; la corde (physique de CordeSimulee) le RETIENT : jamais plus de
    // `longueur` entre la main et l'anneau (le cheval est tiré, et s'il bute, c'est le joueur qui est retenu). Tant qu'il est mené, le débourrage le laisse.
    // « Détacher la longe » (roue), ranger la longe ou la poser par terre libère le cheval. Non sauvegardé.
    [DefaultExecutionOrder(-20)]
    public class Longe : ObjetTenu, IObjetAMousqueton, IEmpecheDeCourir
    {
        public override TypeObjet Type => TypeObjet.Longe;
        public override string Nom => "la longe";

        [Header("La corde")]
        [Tooltip("Longueur (m) de la corde, de la main à l'anneau du licol : le cheval n'est jamais plus loin.")]
        [SerializeField, Range(0.5f, 5f)] float longueur = 1.5f;
        [Tooltip("Longueur (m) de toute la corde : en menant, la main en garde une partie roulée (on ne mène qu'à « longueur ») ; lâchée, elle pend de l'anneau " +
                 "de toute sa longueur et traîne par terre (à 1,5 m, elle ne touchait pas le sol depuis la tête levée).")]
        [SerializeField, Range(0.5f, 6f)] float longueurTotale = 2.5f;
        [Tooltip("Longueur (m) de corde au départ de la simulation. (Non attachée, la longe ne pend plus : elle est roulée dans la main, comme un lasso.)")]
        [SerializeField, Range(0.1f, 1.5f)] float pendantEnMain = 0.5f;
        [Tooltip("Épaisseur (m) de la corde dessinée.")]
        [SerializeField, Range(0.004f, 0.05f)] float epaisseurCorde = 0.014f;
        [SerializeField] Color couleurCorde = new Color(0.55f, 0.46f, 0.3f);        [Header("Physique de la corde (celle du lasso, voir CordeSimulee)")]
        [SerializeField] CordeSimulee.Reglages simulation = new CordeSimulee.Reglages
        {
            gravite = 9.81f, amortissement = 0.96f, frottement = 0.7f, raideurBoucle = 0f, rayonObstacles = 0.03f, passes = 8, vitesseMax = 10f,
        };

        [Header("Dans la main")]
        [Tooltip("Où la main droite tient la corde, par rapport à la longe tenue (m). Une seule main : l'autre bras garde son animation.")]
        [SerializeField] Vector3 poignetEnMain = Vector3.zero;
        [Tooltip("Vers où pointent les doigts de la main qui tient la corde, par rapport à la longe tenue (m).")]
        [SerializeField] Vector3 doigtsEnMain = new Vector3(0f, -0.05f, 0.1f);
        [Tooltip("Où est la main quand elle mène le cheval, par rapport au CORPS du joueur (ses pieds ; pas à la caméra : la main ne suit pas le regard) : le " +
                 "long du corps, à droite, un peu en arrière, la corde vers le cheval derrière. Non attachée, c'est « position en main » (devant la caméra).")]
        [SerializeField] Vector3 mainQuandMene = new Vector3(0.3f, 0.95f, -0.08f);
        [Tooltip("Le mou (m) que la main laisse à la corde quand elle mène : le reste est repris dans la main (sans ça, la corde de 1,5 m traînait aux pieds " +
                 "quand le cheval est à 1 m). Jamais plus que « longueur ».")]
        [SerializeField, Range(0f, 1f)] float mou = 0.25f;

        [Header("Le cheval mené")]
        [Tooltip("Le cheval avance vers le joueur quand l'anneau est à plus de tant (m) de la main.")]
        [SerializeField, Range(0.3f, 5f)] float distanceSuivi = 1.1f;
        [Tooltip("Il s'arrête quand l'anneau revient à moins de tant (m) de la main.")]
        [SerializeField, Range(0.2f, 5f)] float distanceArret = 0.9f;
        [Tooltip("Il trotte quand le joueur va plus vite que tant (m/s) ou que la corde est presque tendue.")]
        [SerializeField, Range(0.5f, 6f)] float vitessePourTrotter = 1.8f;

        [Header("Mini-jeu : brancher le mousqueton")]
        [SerializeField, Range(0.4f, 3f)] float distanceCamera = 1.1f;
        [SerializeField, Range(10f, 150f)] float rayonSaisie = 55f;
        [SerializeField, Range(0.01f, 0.3f)] float rayonClip = 0.07f;
        [Tooltip("Taille (m) du mousqueton (la boule et son cerne jaune).")]
        [SerializeField, Range(0.005f, 0.08f)] float tailleMousqueton = 0.025f;
        [SerializeField, Range(0.002f, 0.05f)] float margeTete = 0.012f;
        [SerializeField, Range(0.1f, 3f)] float dureeChangementCote = 0.8f;
        [SerializeField, Range(0f, 1f)] float volumeClip = 0.8f;

        public float Longueur => longueur;
        public float DistanceCamera => distanceCamera;
        public float RayonSaisie => rayonSaisie;
        public float RayonClip => rayonClip;
        public float LargeurSangle => tailleMousqueton;
        public float MargeTete => margeTete;
        public float DureeChangementCote => dureeChangementCote;
        public float VolumeClip => volumeClip;

        // Le cheval au bout de la longe (null : libre), l'anneau où elle est clipsée.
        public Cheval Cheval { get; private set; }
        public Transform Anneau { get; private set; }
        // Attachée et tenue : le cheval est mené. Attachée et lâchée ([G]) : elle traîne au sol derrière lui, il est libre ; on la reprend par sa roue.
        public bool Tenue => Cheval && EnMain;
        public bool Lachee => Cheval && !EnMain;
        // Tenue en main, on ne court pas (Benjamin, 2026-10-29).
        public bool EmpecheDeCourir => true;
        // La main qui la tient (pour le mini-jeu, qui dessine la corde depuis elle).
        public Vector3 Main => PositionMain();

        MiniJeuLonge miniJeu;
        public MiniJeuLonge MiniJeu => miniJeu;
        Mains mainsDuJoueur;
        LineRenderer ligne;
        Transform mousqueton;
        CordeSimulee corde;
        const int PointsCorde = 20;
        readonly Vector3[] pointsCorde = new Vector3[PointsCorde];
        readonly RaycastHit[] impacts = new RaycastHit[16];
        bool simulee;
        Vector3 positionJoueurAvant, deplacementJoueur;
        float vitesseJoueur;

        protected override void Awake()
        {
            base.Awake();
            // La corde : une ligne dans le monde, et le mousqueton au bout ; la sonde mesure ses chevauchements avec les obstacles (trigger, ignorée des rayons).
            var objetLigne = new GameObject("Corde");
            objetLigne.transform.SetParent(transform, false);
            ligne = objetLigne.AddComponent<LineRenderer>();
            ligne.useWorldSpace = true;
            ligne.widthMultiplier = epaisseurCorde;
            ligne.numCapVertices = 2;
            ligne.generateLightingData = true;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit) ligne.material = new Material(lit) { color = couleurCorde };
            ligne.enabled = false;
            var boule = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            boule.name = "Mousqueton";
            Destroy(boule.GetComponent<Collider>());
            mousqueton = boule.transform;
            mousqueton.SetParent(transform, false);
            mousqueton.localScale = Vector3.one * tailleMousqueton;
            if (lit) boule.GetComponent<Renderer>().material = new Material(lit) { color = new Color(0.62f, 0.62f, 0.6f) };
            boule.SetActive(false);
            var objetSonde = new GameObject("SondeLonge") { layer = 2 };
            objetSonde.transform.SetParent(transform, false);
            var sonde = objetSonde.AddComponent<SphereCollider>();
            sonde.isTrigger = true;
            corde = new CordeSimulee(PointsCorde, 1, sonde, epaisseurCorde, Ignorer, SolSous);

            // Le modèle roulé (la corde enroulée et son mousqueton du prefab) : seulement accrochée ou posée ; en main, on ne voit que la corde qui sort de la main.
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                if (r != ligne && r.transform != mousqueton) rouleau.Add(r);
            // La prise : la main droite seule (sans elle, la prise automatique voyait un rouleau de 30 cm et le faisait tenir à deux mains).
            priseMain = GetComponent<PriseEnMain>();
            if (!priseMain) priseMain = gameObject.AddComponent<PriseEnMain>();
            priseMain.Regler(transform, poignetEnMain, doigtsEnMain, false, Vector3.zero);
        }

        readonly System.Collections.Generic.List<Renderer> rouleau = new System.Collections.Generic.List<Renderer>();
        PriseEnMain priseMain;

        void MontrerRouleau(bool oui)
        {
            foreach (var r in rouleau)
                if (r) r.enabled = oui;
        }

        // En main : roulée comme un lasso tant qu'elle n'est attachée à rien ; attachée (elle mène le cheval), on ne voit que la corde qui sort de la main.
        public override void Sortir(Mains mains)
        {
            base.Sortir(mains);
            mainsDuJoueur = mains;
            simulee = false;
            MontrerRouleau(!Cheval);
        }

        // Rangée : elle lâche le cheval.
        public override void Ranger()
        {
            Detacher();
            base.Ranger();
        }

        // Posée au sol : roulée, à cet endroit. Attachée à un cheval ([G] en le menant) : LÂCHÉE, elle reste clipsée au licol et traîne par terre derrière lui ;
        // le cheval est libre ; on ne la ramasse pas par terre, on la reprend par la roue du cheval (« Reprendre la longe »).
        public override void PoserA(Vector3 position, float rotationY)
        {
            base.PoserA(position, rotationY);
            if (Cheval)
            {
                if (prise) prise.enabled = false;
                MontrerRouleau(false);
                Cheval.Pilote = false;
                Cheval.MenerEnMain.Oublier();
                simulee = false;
                return;
            }
            MontrerRouleau(true);
        }

        // La reprendre en main (roue du cheval, longe lâchée) : il est mené de nouveau. Faux si l'inventaire est plein.
        public bool Reprendre(Mains mains)
        {
            if (!Lachee || !mains.Inventaire.Prendre(this)) return false;
            mainsDuJoueur = mains;
            // La corde part de la distance d'aujourd'hui (plus de 1,5 m : elle traînait) et ne raccourcit qu'à mesure que le cheval vient vers le joueur ; avant
            // (Benjamin, 2026-10-30), elle le ramenait d'un coup à « longueur » : il se téléportait.
            longueurEnCours = Mathf.Max(longueur, Plat(PositionMain() - Anneau.position).magnitude);
            return true;
        }

        // On ne la reprend pas de plus loin que toute sa corde (la roue dit « Trop loin ») : mesuré du joueur à l'anneau du licol.
        public bool APortee(Mains mains) => Anneau && Plat(mains.Joueur.transform.position - Anneau.position).magnitude <= Mathf.Max(longueur, longueurTotale);

        // La longueur que la corde laisse en ce moment : `longueur`, sauf juste après une reprise (voir Reprendre).
        float longueurEnCours;
        float LongueurEnCours => Mathf.Max(longueur, longueurEnCours);

        // ───── Attacher, détacher ─────

        // Le mini-jeu du mousqueton sur ce cheval (il doit porter le licol : son anneau du bas).
        public void MettreSur(Cheval cheval, Mains mains)
        {
            if (!miniJeu) miniJeu = new GameObject("MiniJeuLonge").AddComponent<MiniJeuLonge>();
            miniJeu.Lancer(cheval, mains, this);
        }

        // Le mousqueton est clipsé sur cet anneau : le cheval est mené.
        public void Attacher(Cheval cheval, Transform anneau, Mains mains)
        {
            if (!cheval || !anneau) return;
            if (Cheval && Cheval != cheval) Detacher();
            Cheval = cheval;
            Anneau = anneau;
            mainsDuJoueur = mains;
            longueurEnCours = 0f;
            cheval.Longe = this;
            simulee = false;
            MontrerRouleau(false);
        }

        public void Detacher()
        {
            if (!Cheval) return;
            if (Cheval.Longe == this)
            {
                Cheval.Longe = null;
                Cheval.Pilote = false;
            }
            Cheval.MenerEnMain.Oublier();
            Cheval = null;
            Anneau = null;
            simulee = false;
            // Le bout n'est plus tenu à l'anneau (sinon la corde restait tendue en l'air vers l'endroit où il était).
            corde.LibererFin();
            if (EnMain) MontrerRouleau(true);
        }

        void OnDestroy()
        {
            Detacher();
            if (miniJeu) Destroy(miniJeu.gameObject);
        }

        // ───── Le cheval mené (avant Cheval : il lui dit où aller) ─────

        void Update()
        {
            float dt = Time.deltaTime;
            if (mainsDuJoueur && dt > 0f)
            {
                Vector3 p = mainsDuJoueur.Joueur.transform.position;
                p.y = 0f;
                deplacementJoueur = Vector3.Lerp(deplacementJoueur, Vector3.ClampMagnitude((p - positionJoueurAvant) / dt, 15f), 1f - Mathf.Exp(-8f * dt));
                vitesseJoueur = deplacementJoueur.magnitude;
                positionJoueurAvant = p;
            }
            // Seulement tenue (lâchée, elle traîne : le cheval est libre).
            if (!Tenue || !Anneau || !mainsDuJoueur || Cheval.EnSelle || Cheval.EnSoin)
            {
                if (secoue && mainsDuJoueur) mainsDuJoueur.Joueur.SecousseCamera = Vector2.zero;
                secoue = false;
                return;
            }
            Vector3 main = PositionMain();
            Vector3 ecart = Plat(main - Anneau.position);
            float d = ecart.magnitude;
            Cheval.Pilote = true;
            // Il va vers la main ; arrivé, il s'arrête et se tourne vers le joueur.
            Vector3 versJoueur = Plat(mainsDuJoueur.Joueur.transform.position - Cheval.transform.position);
            float angle = Vector3.SignedAngle(Cheval.transform.forward, versJoueur, Vector3.up);
            // Il cesse d'avancer assez tôt pour s'arrêter à « distanceArret » sur son élan (v² / 2a), pas contre le joueur (il finissait à 16 cm de la main).
            float elan = Cheval.Vitesse * Cheval.Vitesse / (2f * Mathf.Max(0.1f, Cheval.Ralentissement));
            bool avancer = d > distanceSuivi + elan || (Cheval.PiloteAvance && d > distanceArret + elan);
            float direction = Mathf.Abs(angle) < 6f ? 0f : Mathf.Clamp(angle / 40f, -1f, 1f);
            avancer = avancer && Mathf.Abs(angle) < 75f;
            int allure = vitesseJoueur > vitessePourTrotter || d > longueur * 0.95f ? 1 : 0;
            // Selon sa compétence Mener, il tire parfois sur la longe (il recule) ; corde tendue trop longtemps, elle tombe de la main (elle se lâche, elle traîne).
            var mener = Cheval.MenerEnMain;
            // Collé : mesuré du corps du joueur à l'anneau (la main, à ce moment de l'image, n'est pas encore à sa place : la distance main-anneau trompait).
            float dJoueur = Plat(mainsDuJoueur.Joueur.transform.position - Anneau.position).magnitude;
            if (mener.Appliquer(Cheval, mainsDuJoueur.Joueur.transform, deplacementJoueur, d, LongueurEnCours, cordeRetient, dJoueur, dt, ref avancer, ref direction, ref allure))
            {
                Arracher();
                return;
            }
            Cheval.PiloteDirection = direction;
            Cheval.PiloteAvance = avancer;
            Cheval.PiloteAllure = allure;
            if (mener.Recule) Cheval.PiloteRecule = true;
            // La corde tendue pendant qu'il tire : l'écran vibre (de plus en plus, jusqu'à ce qu'elle tombe).
            float secousse = mener.Secousse;
            if (secousse > 0f || secoue)
            {
                mainsDuJoueur.Joueur.SecousseCamera = new Vector2(Mathf.Sin(Time.time * 41f), Mathf.Sin(Time.time * 33f + 1.1f)) * secousse;
                secoue = secousse > 0f;
            }
        }

        bool secoue, cordeRetient;

        // Le cheval tire et la longe part de la main : comme lâchée ([G]) : elle reste clipsée, elle traîne, on la reprend par la roue.
        public void Arracher()
        {
            if (!Tenue || !mainsDuJoueur) return;
            var mains = mainsDuJoueur;
            if (secoue) { mains.Joueur.SecousseCamera = Vector2.zero; secoue = false; }
            Poser(mains.Joueur.transform);
            mains.Inventaire.Retirer(this);
            Arrachee?.Invoke(this);
        }

        public event System.Action<Longe> Arrachee;

        // La corde retient : après le pas du cheval, jamais plus de « longueur » entre la main et l'anneau. Le cheval est tiré vers le joueur ; s'il bute (clôture),
        // c'est le joueur qui est retenu. Puis la corde est simulée et dessinée.
        void LateUpdate()
        {
            if (Lachee)
            {
                Trainer();
                return;
            }
            cordeRetient = false;
            bool enMain = EnMain && mainsDuJoueur;
            // La main va le long du corps quand elle mène, devant la caméra quand elle tient seulement la longe (en douceur).
            if (enMain && transform.parent)
            {
                Vector3 voulue = Cheval ? transform.parent.InverseTransformPoint(mainsDuJoueur.Joueur.transform.TransformPoint(mainQuandMene)) : positionEnMain;
                transform.localPosition = Vector3.Lerp(transform.localPosition, voulue, 1f - Mathf.Exp(-6f * Time.deltaTime));
            }
            // Pas attachée : roulée dans la main, comme un lasso (le rouleau du prefab, debout face à soi) ; plus de corde qui pend. Attachée : la corde, à plat.
            if (enMain) transform.localRotation = Quaternion.Slerp(transform.localRotation, Cheval ? Quaternion.identity : Quaternion.Euler(-80f, 0f, 0f), 1f - Mathf.Exp(-10f * Time.deltaTime));
            bool visible = Cheval && !(miniJeu && miniJeu.EnCoursDeJeu);
            ligne.enabled = visible;
            mousqueton.gameObject.SetActive(false);
            if (!visible) { simulee = false; return; }
            Vector3 main = PositionMain();

            if (Cheval && Anneau && !Cheval.EnSelle)
            {
                Vector3 ecart = Plat(main - Anneau.position);
                // Juste après une reprise : la corde ne raccourcit qu'à mesure que le cheval se rapproche (il marche vers le joueur, pas de saut).
                if (longueurEnCours > longueur) longueurEnCours = Mathf.Min(longueurEnCours, ecart.magnitude + 0.02f);
                float trop = ecart.magnitude - LongueurEnCours;
                // La corde a dû le retenir à cette image : elle est tendue (MenerEnMain le lit à l'image suivante ; la distance seule restait juste sous 1,5 m,
                // la corde la ramenant à chaque image).
                cordeRetient = trop > 0.005f;
                if (trop > 0f)
                {
                    var corps = Cheval.GetComponent<CharacterController>();
                    if (corps && corps.enabled) corps.Move(ecart.normalized * trop);
                    ecart = Plat(main - Anneau.position);
                    trop = ecart.magnitude - LongueurEnCours;
                    // Il n'a pas pu suivre (il bute) : la corde retient le joueur.
                    if (trop > 0.02f)
                    {
                        var joueur = mainsDuJoueur.Joueur.GetComponent<CharacterController>();
                        if (joueur && joueur.enabled) joueur.Move(-ecart.normalized * trop);
                        main = PositionMain();
                    }
                }
                // Il tire, la corde tendue : il entraîne le joueur vers lui (MenerEnMain.Entraine).
                var mener = Cheval.MenerEnMain;
                if (mener.Entraine && mainsDuJoueur)
                {
                    var joueur = mainsDuJoueur.Joueur.GetComponent<CharacterController>();
                    if (joueur && joueur.enabled) joueur.Move(-ecart.normalized * mener.vitesseEntraine * Time.deltaTime);
                    main = PositionMain();
                }
            }

            Vector3 fin = Cheval && Anneau ? Anneau.position : main + Vector3.down * pendantEnMain;
            if (!simulee)
            {
                for (int i = 0; i < PointsCorde; i++) pointsCorde[i] = Vector3.Lerp(main, fin, i / (PointsCorde - 1f));
                corde.Initialiser(pointsCorde, new[] { fin }, Vector3.Distance(main, fin), 0f);
                simulee = true;
            }
            if (Cheval && Anneau) corde.FixerFin(Anneau.position);
            float deroulee = Cheval ? Mathf.Min(LongueurEnCours, Vector3.Distance(main, fin) + mou) : pendantEnMain;
            corde.Avancer(Time.deltaTime, main, deroulee, simulation);
            if (Cheval) corde.TendreEntreLesBouts(8);
            corde.CopierCorde(pointsCorde);
            ligne.positionCount = PointsCorde;
            ligne.SetPositions(pointsCorde);
            mousqueton.position = pointsCorde[PointsCorde - 1];
        }

        // Lâchée : la corde pend de l'anneau du licol et traîne par terre derrière le cheval (sa physique : elle tombe, frotte, suit le cheval). L'objet suit
        // l'anneau (rien à viser : on la reprend par la roue du cheval).
        void Trainer()
        {
            if (!Anneau)
            {
                Detacher();
                return;
            }
            transform.position = Anneau.position;
            ligne.enabled = true;
            mousqueton.gameObject.SetActive(false);
            Vector3 depart = Anneau.position;
            if (!simulee)
            {
                // Elle tombe de l'anneau, couchée vers l'arrière du cheval.
                float toute = Mathf.Max(longueur, longueurTotale);
                Vector3 bout = depart - Cheval.transform.forward * (toute * 0.6f) + Vector3.down * (toute * 0.6f);
                for (int i = 0; i < PointsCorde; i++) pointsCorde[i] = Vector3.Lerp(depart, bout, i / (PointsCorde - 1f));
                corde.LibererFin();
                corde.Initialiser(pointsCorde, new[] { bout }, toute, 0f);
                simulee = true;
            }
            corde.Avancer(Time.deltaTime, depart, Mathf.Max(longueur, longueurTotale), simulation);
            corde.CopierCorde(pointsCorde);
            ligne.positionCount = PointsCorde;
            ligne.SetPositions(pointsCorde);
        }

        // La main qui tient la corde. En main : le point de prise (le poignet droit y est amené par le corps du joueur, après ce script : l'os de la main, lu
        // ici, était encore dans la pose de l'animation, à 70 cm ; banc LongeCheval du 2026-10-29). Sinon (rangée, posée) : la main droite, ou le point de tenue.
        Vector3 PositionMain()
        {
            if (!mainsDuJoueur) return transform.position;
            if (EnMain && priseMain) return priseMain.PoignetDroit;
            var corps = mainsDuJoueur.Joueur.GetComponent<CorpsJoueur>();
            var os = corps && corps.Animateur && corps.Animateur.isHuman ? corps.Animateur.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (os && os.gameObject.activeInHierarchy) return os.position;
            return mainsDuJoueur.PointDeTenue ? mainsDuJoueur.PointDeTenue.position : transform.position;
        }

        static Vector3 Plat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        // La corde ne se pose ni sur le joueur, ni sur le cheval mené, ni sur elle-même.
        bool Ignorer(Collider c) =>
            c.transform.IsChildOf(transform)
            || (mainsDuJoueur && c.transform.IsChildOf(mainsDuJoueur.Joueur.transform))
            || (Cheval && c.transform.IsChildOf(Cheval.transform));

        // La hauteur du sol sous un point (comme le tuyau d'arrosage, PosteLavage.SolSous).
        float SolSous(Vector3 point, float plafond)
        {
            float haut = Mathf.Max(point.y, plafond) + 2f;
            int nombre = Physics.RaycastNonAlloc(new Vector3(point.x, haut, point.z), Vector3.down, impacts, haut - point.y + 6f, ~0, QueryTriggerInteraction.Ignore);
            float dessous = float.NegativeInfinity, plusBas = float.PositiveInfinity;
            for (int i = 0; i < nombre; i++)
            {
                if (Ignorer(impacts[i].collider)) continue;
                float y = impacts[i].point.y;
                if (y <= plafond) dessous = Mathf.Max(dessous, y);
                plusBas = Mathf.Min(plusBas, y);
            }
            if (!float.IsNegativeInfinity(dessous)) return dessous;
            return float.IsPositiveInfinity(plusBas) ? float.NegativeInfinity : plusBas;
        }
    }
}
