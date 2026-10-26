using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Le débourrage d'un cheval (voir Docs/Elevage.md) : le dressage de base qui le rend montable, en étapes successives. Pour l'instant, seule la première
    // existe : L'APPROCHE. Le cheval est dans un rond de débourrage (RondDebourrage) ; le joueur, à pied, s'approche de lui, et le cheval réagit à SA FAÇON de
    // s'approcher, sans aucune jauge affichée : tout se lit dans son comportement.
    //  - Le joueur avance doucement, accroupi ([Ctrl], sous `vitesseCalme`) : la peur baisse, la confiance monte (plus vite s'il s'arrête, le cheval tendu).
    //  - Il fonce (au-dessus de `vitesseCalme`, d'autant plus près du cheval) : la peur monte ; trop de peur érode la confiance.
    // Selon sa peur et sa confiance, le cheval est :
    //  - MÉFIANT : tête haute, oreilles en arrière, il garde ses distances, s'éloigne si on avance, se tourne pour nous suivre des yeux ;
    //  - CURIEUX : tête plus basse, oreilles en avant, il s'approche par petits pas (seulement tant que le joueur reste calme) ;
    //  - EN FUITE : il galope ou trotte le long de la clôture, loin du joueur ;
    //  - EN RÉACTION : trop effrayé et le joueur trop près, il CABRE (si le joueur est devant lui) ou RUE (s'il est derrière), perd de la confiance ;
    //  - DOCILE : confiance acquise (`confianceVisee`) : il vient près du joueur et le suit ; la première fois, l'approche est réussie (étape 1).
    // LE CONTACT (étape 2) : [E] tenu sur le cheval (à moins de `distanceCaresse`, en le visant) le caresse. S'il a la confiance qu'il faut pour cette partie
    // (l'encolure, le dos, la croupe : de plus en plus de confiance) et pas trop peur, il se laisse faire : il s'immobilise, la tête basse, les oreilles
    // de côté ; sinon il SE DÉBAT (il recule, cabre ou rue selon où est le joueur) et perd de la confiance. Les trois parties caressées : étape 2.
    // Un cheval qui n'est pas débourré ne se monte pas. Ce composant est posé sur les chevaux à débourrer ; non sauvegardé (comme le cheval).
    // Il s'exécute avant Cheval, à qui il dit où aller (Cheval.Pilote…) et quelles poses prendre (Tension, Cabrage, Ruade).
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(Cheval))]
    public class Debourrage : MonoBehaviour
    {
        // Les étapes (voir Elevage.md) : 1 approche, 2 contact, 3 soins, 4 licol, 5 selle, 6 premier cavalier, 7 allures de base. Débourré à la 7e.
        public const int EtapesTotal = 7;

        enum Humeur { Mefiant, Curieux, Fuite, Docile, Reaction }

        [Header("Distances au joueur (m)")]
        [Tooltip("Au-delà, le cheval ne s'occupe pas du joueur.")]
        [SerializeField, Min(1f)] float distanceVue = 10f;
        [Tooltip("En dessous, un cheval qui n'a pas confiance est sur ses gardes.")]
        [SerializeField, Min(0.5f)] float distanceProche = 2.5f;
        [Tooltip("Distance où un cheval qui a confiance reste près du joueur.")]
        [SerializeField, Min(0.5f)] float distanceContact = 1.6f;

        [Header("La façon d'approcher (vitesse du joueur, m/s)")]
        [Tooltip("En dessous : une approche calme. Le joueur accroupi va à 2,2 m/s : c'est la bonne façon d'approcher (debout il marche à 5 m/s, au sprint 8).")]
        [SerializeField, Min(0.1f)] float vitesseCalme = 2.4f;
        [Tooltip("Au-dessus : une approche brusque (la peur monte à fond). Marcher debout fait déjà peur à un cheval proche.")]
        [SerializeField, Min(0.2f)] float vitesseBrusque = 6.5f;

        [Header("Confiance et peur")]
        [Tooltip("Confiance (0-100) à atteindre : l'approche est réussie.")]
        [SerializeField, Range(1f, 100f)] float confianceVisee = 70f;
        [Tooltip("Confiance gagnée par seconde, joueur calme et près (le double s'il s'arrête).")]
        [SerializeField, Min(0f)] float gainConfiance = 7f;
        [Tooltip("Peur gagnée par seconde par une approche brusque, tout près.")]
        [SerializeField, Min(0f)] float tauxPeur = 1.6f;
        [Tooltip("Peur perdue par seconde quand le joueur est calme.")]
        [SerializeField, Min(0f)] float apaisement = 0.4f;
        [Tooltip("Confiance perdue par seconde et par point de peur au-dessus de 0,5.")]
        [SerializeField, Min(0f)] float perteConfianceParPeur = 25f;

        [Header("Cabrer, ruer")]
        [Tooltip("Peur à partir de laquelle il peut cabrer ou ruer (si le joueur est près).")]
        [SerializeField, Range(0.5f, 1f)] float seuilReaction = 0.9f;
        [Tooltip("Secondes minimum entre deux réactions.")]
        [SerializeField, Min(0f)] float delaiReactions = 6f;
        [SerializeField, Min(0.1f)] float dureeCabrage = 1.3f, dureeRuade = 0.9f;
        [Tooltip("Confiance perdue d'un coup à chaque réaction.")]
        [SerializeField, Min(0f)] float perteReaction = 12f;

        [Tooltip("Une fois l'approche réussie, la peur ne dépasse plus cette valeur (même si le joueur court) : il ne se sauve plus et se laisse toujours caresser.")]
        [SerializeField, Range(0f, 0.25f)] float peurMaxAcquise = 0.2f;

        [Header("Les soins (étape 3 : brosser, toucher les pattes)")]
        [Tooltip("Sous cette hauteur (m, repère du cheval), viser le cheval, c'est viser ses pattes.")]
        [SerializeField, Min(0.2f)] float hauteurPattes = 0.8f;
        [Tooltip("Secondes à tenir chaque patte.")]
        [SerializeField, Min(0.5f)] float dureePatte = 2.5f;

        [Header("Le contact (caresser, [E] tenu)")]
        [Tooltip("Distance (m) du joueur au cheval pour le caresser.")]
        [SerializeField, Min(0.5f)] float distanceCaresse = 2.4f;
        [Tooltip("Confiance qu'il faut pour se laisser toucher à l'encolure (X), au dos (Y), à la croupe (Z) : de plus en plus.")]
        [SerializeField] Vector3 confianceParZone = new Vector3(55f, 65f, 75f);
        [Tooltip("Peur maximale pour se laisser toucher.")]
        [SerializeField, Range(0f, 1f)] float peurMaxContact = 0.3f;
        [Tooltip("Secondes de caresse pour chaque partie.")]
        [SerializeField, Min(0.5f)] float dureeCaresse = 3f;
        [Tooltip("Confiance perdue quand il se débat.")]
        [SerializeField, Min(0f)] float perteRefusContact = 8f;

        [Header("État (modifiable en Play pour tester ; rien ne s'affiche au joueur)")]
        [SerializeField, Range(0f, 100f)] float confiance;
        [SerializeField, Range(0f, 1f)] float peur;
        [Tooltip("Étape franchie (0 : sauvage ; 1 : approche réussie ; 7 : débourré).")]
        [SerializeField, Range(0, EtapesTotal)] int etape;

        public int Etape => etape;
        public float Confiance => confiance;
        public bool Termine => etape >= EtapesTotal;

        Cheval cheval;
        Joueur joueur;
        Mains mains;
        RondDebourrage rond;
        Humeur humeur = Humeur.Mefiant;
        Vector3 dernierePosition;
        float vitesseJoueur;
        float sensFuite = 1f;
        // La réaction en cours (cabrage ou ruade) : sa durée, ce qu'il en reste, et laquelle ; et la prochaine possible.
        float dureeReaction, resteReaction, prochaineReaction;
        bool reactionEstCabrage;
        // Le contact : une caresse est en cours, acceptée ou pas ; ce qui a été caressé (encolure, dos, croupe : 0 à 1).
        bool caresse, caresseAcceptee;
        // Le souffle (signe de confiance) en cours.
        float resteSouffle;
        const float DureeSouffle = 1.4f;
        static readonly float[] SeuilsDeSouffle = { 10f, 20f, 30f, 40f, 50f, 60f, 70f };
        // La vie libre (quand il a confiance) : repos, balade dans le rond, ou attention au joueur.
        enum Occupation { Repos, Balade, Attention }
        Occupation occupation = Occupation.Attention;
        float finOccupation;
        Vector3 pointBalade;
        readonly float[] caresses = new float[3];
        // Les soins : le pelage du cheval (le brossage le démêle), et les quatre pattes (0 avant gauche, 1 avant droite, 2 arrière gauche, 3 arrière droite : 0 à 1).
        Pelage pelage;
        readonly float[] pattes = new float[4];
        static readonly string[] NomsDesZones = { "l'encolure", "le dos", "la croupe" };

        void Awake()
        {
            cheval = GetComponent<Cheval>();
            pelage = GetComponent<Pelage>();
        }

        void Start()
        {
            joueur = FindAnyObjectByType<Joueur>();
            mains = FindAnyObjectByType<Mains>();
            if (joueur) dernierePosition = Plat(joueur.transform.position);
            // Jamais soigné : le poil est feutré (la brosse viendra à bout du travail).
            if (etape < 3 && pelage) pelage.Hirsute();
        }

        static Vector3 Plat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        void OnDisable()
        {
            if (cheval) Relacher();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || !joueur) return;
            rond = RondDebourrage.Contenant(transform.position);
            // Piloté seulement dans un rond, sans cavalier, pas pendant un soin, tant qu'il n'est pas débourré.
            bool actif = rond && !cheval.EnSelle && !cheval.EnSoin && !Termine;
            // La vitesse du joueur (lissée) : sa façon d'approcher.
            Vector3 position = Plat(joueur.transform.position);
            vitesseJoueur = Mathf.Lerp(vitesseJoueur, Mathf.Min((position - dernierePosition).magnitude / dt, 12f), 1f - Mathf.Exp(-6f * dt));
            dernierePosition = position;
            VerifierSoins();
            if (!actif)
            {
                Relacher();
                return;
            }
            Evoluer(dt);
            // Une caresse acceptée : il se laisse faire, immobile ; refusée, il se débat (la réaction démarre dans Decider).
            if (caresse && TraiterCaresse(dt)) return;
            Decider(dt);
        }

        // Plus piloté : il reprend sa vie normale, immobile.
        void Relacher()
        {
            cheval.Pilote = false;
            cheval.Tension = 0f;
            cheval.Cabrage = 0f;
            cheval.Ruade = 0f;
            cheval.Detente = 0f;
            resteReaction = 0f;
            caresse = caresseAcceptee = false;
        }

        // ───── Confiance et peur ─────

        void Evoluer(float dt)
        {
            float avant = confiance;
            Vector3 versJoueur = Plat(joueur.transform.position - transform.position);
            float distance = versJoueur.magnitude;
            bool dansLeRond = rond.Contient(joueur.transform.position) && !(mains && mains.Monture);
            float proximite = dansLeRond ? Mathf.Clamp01(1f - distance / distanceVue) : 0f;
            // Une approche brusque (de la vitesse, tout près) fait peur ; un cheval qui n'a pas confiance n'aime pas qu'on soit trop près.
            float brusque = Mathf.Clamp01((vitesseJoueur - vitesseCalme) / Mathf.Max(0.01f, vitesseBrusque - vitesseCalme));
            peur += brusque * proximite * tauxPeur * dt;
            if (dansLeRond && distance < distanceProche && confiance < 40f) peur += 0.25f * (1f - confiance / 40f) * dt;
            bool calme = vitesseJoueur <= vitesseCalme;
            bool immobile = vitesseJoueur < 0.25f;
            if (calme || !dansLeRond) peur -= apaisement * (immobile ? 2.5f : 1f) * dt;
            // Un cheval qui a déjà accepté le joueur (approche réussie) ne s'affole plus parce qu'il court : il garde un peu de tension, pas plus.
            peur = Mathf.Clamp(peur, 0f, etape >= 1 ? peurMaxAcquise : 1f);
            if (dansLeRond && calme && distance < distanceVue)
                confiance += gainConfiance * (immobile && peur > 0.15f ? 2f : 1f) * (1f - peur) * Mathf.Max(0.3f, proximite) * dt;
            if (peur > 0.5f) confiance -= (peur - 0.5f) * perteConfianceParPeur * dt;
            // La confiance acquise ne se perd plus : approche réussie = au moins la confiance visée ; contact établi = assez pour toutes les caresses.
            float acquise = etape >= 2 ? Mathf.Max(confianceVisee, Mathf.Max(confianceParZone.x, Mathf.Max(confianceParZone.y, confianceParZone.z)) + 5f) : etape >= 1 ? confianceVisee : 0f;
            confiance = Mathf.Clamp(confiance, Mathf.Min(acquise, 100f), 100f);
            // Chaque palier de confiance franchi vers le haut : un souffle (la tête s'abaisse, les oreilles se tournent vers le joueur).
            foreach (float palier in SeuilsDeSouffle)
                if (avant < palier && confiance >= palier) resteSouffle = DureeSouffle;
            resteSouffle = Mathf.Max(0f, resteSouffle - dt);
        }

        // ───── Ce qu'il fait ─────

        void Decider(float dt)
        {
            Vector3 versJoueur = Plat(joueur.transform.position - transform.position);
            float distance = versJoueur.magnitude;
            bool joueurDansLeRond = rond.Contient(joueur.transform.position);

            // Une réaction en cours : il ne bouge pas, il cabre ou il rue.
            if (resteReaction > 0f)
            {
                Reagir(dt);
                return;
            }
            humeur = ChoisirHumeur(distance, joueurDansLeRond);
            if (humeur == Humeur.Reaction)
            {
                Reagir(dt);
                return;
            }
            cheval.Pilote = true;
            cheval.Cabrage = cheval.Ruade = cheval.Detente = 0f;
            cheval.PiloteAvance = false;
            cheval.PiloteDirection = 0f;
            cheval.PiloteAllure = 0;
            // Tendu quand il a peur ou qu'il se méfie ; détendu (la tête basse) quand il a confiance.
            cheval.Tension = Mathf.Clamp01(peur * 1.3f + Mathf.Clamp01((60f - confiance) / 60f) * 0.45f);
            cheval.Soupir = resteSouffle > 0f ? Mathf.Sin(Mathf.PI * (1f - resteSouffle / DureeSouffle)) : 0f;

            if (!joueurDansLeRond)
            {
                // Le joueur est dehors : il se calme, il ne bouge pas.
                Face(versJoueur, false);
                return;
            }
            Vector3 loin = distance > 0.01f ? -versJoueur / distance : transform.forward;
            switch (humeur)
            {
                case Humeur.Fuite:
                    Fuir(loin);
                    break;
                case Humeur.Mefiant:
                {
                    // Il garde ses distances : trop près, il s'éloigne ; sinon il se tourne vers le joueur, la tête haute.
                    if (distance < DistanceAdmise() - 0.5f) Marcher(Eviter(loin), false);
                    else Face(versJoueur, false);
                    break;
                }
                case Humeur.Curieux:
                {
                    // Il n'a pas peur : il fait sa vie, en laissant le joueur approcher aussi près que sa confiance le permet.
                    VieLibre(versJoueur, distance, loin);
                    break;
                }
                case Humeur.Docile:
                {
                    VieLibre(versJoueur, distance, loin);
                    break;
                }
            }
        }

        Humeur ChoisirHumeur(float distance, bool joueurDansLeRond)
        {
            // Trop effrayé, le joueur près : il cabre ou il rue (pas plus souvent que `delaiReactions`).
            if (joueurDansLeRond && peur >= seuilReaction && distance < 4f && Time.time >= prochaineReaction && !(mains && mains.Monture))
            {
                CommencerReaction(Plat(joueur.transform.position - transform.position));
                return Humeur.Reaction;
            }
            // Il fuit tant que la peur est haute (un peu d'hystérésis : il ne s'arrête pas d'un coup).
            if (peur > 0.5f || (humeur == Humeur.Fuite && peur > 0.32f)) return Humeur.Fuite;
            if (confiance >= confianceVisee && peur < 0.25f)
            {
                if (etape < 1)
                {
                    etape = 1;
                    resteSouffle = DureeSouffle;
                }
                return Humeur.Docile;
            }
            if (peur > 0.25f) return Humeur.Mefiant;
            return Humeur.Curieux;
        }

        // ───── Le contact : se laisser caresser, ou se débattre ─────

        // Un soin (la caresse, et les pattes une fois le contact établi) est en cours : lancé par la roue d'actions, il dure jusqu'à ce qu'on l'arrête
        // ([E], Échap, s'éloigner). Le brossage est le mini-jeu de lavage avec la brosse (LavageCheval), pendant lequel le cheval est en soin (Cheval.EnSoin).
        public bool SoinEnCours => caresse;

        // Pourquoi le soin n'est pas possible maintenant (null : possible). « brosse » : pour le brossage, qu'il faut avoir gagné par le contact (étape 2).
        public string RefusSoin(bool brosse)
        {
            if (!rond || !joueur) return "Il doit être dans son rond";
            if (cheval.EnSelle) return "Quelqu'un est en selle";
            if (Plat(joueur.transform.position - transform.position).magnitude > distanceCaresse) return "Tu es trop loin";
            if (brosse && etape < 2) return "Il faut d'abord qu'il se laisse caresser partout";
            return null;
        }

        // La caresse commence : tant qu'elle dure et que le joueur regarde le cheval, elle avance.
        public void CommencerSoin()
        {
            if (RefusSoin(false) != null || Termine) return;
            caresse = true;
            caresseAcceptee = false;
        }

        public void ArreterSoin() => FinirCaresse();

        // Vrai : il se laisse caresser (immobile, détendu) ; faux : le soin est fini, ou il se débat (Decider fait le reste).
        bool TraiterCaresse(float dt)
        {
            var clavier = Keyboard.current;
            float ecart = Plat(joueur.transform.position - transform.position).magnitude;
            if (!mains || mains.Monture || ecart > distanceCaresse + 1.5f || (clavier != null && clavier.escapeKey.wasPressedThisFrame))
            {
                FinirCaresse();
                return false;
            }
            // Ce que regarde le joueur : le cheval en entier (sa boîte, pas seulement son corps), de près. S'il regarde ailleurs, le soin est en pause
            // (il reste calme s'il était accepté).
            var camera = mains.CameraJoueur;
            if (!cheval.RayonTouche(new Ray(camera.position, camera.forward), distanceCaresse + 1.5f, out _, out Vector3 point))
            {
                if (!caresseAcceptee)
                {
                    FinirCaresse();
                    return false;
                }
                Detendre();
                return true;
            }
            Vector3 local = transform.InverseTransformPoint(point);
            // Contact établi : les mains vides sur le bas du cheval, il laisse toucher ses pattes.
            if (etape >= 2 && local.y < hauteurPattes) return TraiterPatte(dt, local);
            // La partie touchée : l'encolure (devant), le dos (au milieu), la croupe (derrière).
            float z = local.z;
            int zone = z > 0.5f ? 0 : z > -0.4f ? 1 : 2;
            float confianceVoulue = zone == 0 ? confianceParZone.x : zone == 1 ? confianceParZone.y : confianceParZone.z;
            if (confiance < confianceVoulue || peur > peurMaxContact)
            {
                SeDebattre(confianceVoulue);
                return false;
            }
            caresseAcceptee = true;
            caresses[zone] = Mathf.Min(1f, caresses[zone] + dt / dureeCaresse);
            confiance = Mathf.Min(100f, confiance + 1.5f * dt);
            Detendre();
            if (etape < 2 && caresses[0] >= 1f && caresses[1] >= 1f && caresses[2] >= 1f)
            {
                etape = 2;
            }
            return true;
        }

        // Les pattes (étape 3) : il laisse toucher chacune un moment.
        bool TraiterPatte(float dt, Vector3 local)
        {
            caresseAcceptee = true;
            confiance = Mathf.Min(100f, confiance + 1.5f * dt);
            Detendre();
            int patte = (local.z > 0f ? 0 : 2) + (local.x > 0f ? 1 : 0);
            pattes[patte] = Mathf.Min(1f, pattes[patte] + dt / dureePatte);
            return true;
        }

        // Étape 3 : tout le pelage brossé (mini-jeu) et les quatre pattes faites.
        void VerifierSoins()
        {
            if (etape != 2 || (pelage && !pelage.TouteBrossee)) return;
            for (int i = 0; i < pattes.Length; i++)
                if (pattes[i] < 1f) return;
            etape = 3;
            resteSouffle = DureeSouffle;
        }

        // Il se laisse faire : immobile, la tête basse, les oreilles de côté.
        void Detendre()
        {
            cheval.Pilote = true;
            cheval.PiloteAvance = false;
            cheval.PiloteDirection = 0f;
            cheval.PiloteAllure = 0;
            cheval.Tension = 0f;
            cheval.Cabrage = cheval.Ruade = 0f;
            cheval.Detente = 1f;
        }

        void FinirCaresse()
        {
            caresse = caresseAcceptee = false;
            cheval.Detente = 0f;
        }

        // Pas assez de confiance : il se débat. Il cabre (le joueur devant) ou rue (derrière) tout de suite, et perd de la confiance.
        void SeDebattre(float confianceVoulue)
        {
            FinirCaresse();
            // Pas très loin de la confiance qu'il faut : il s'écarte en secouant la tête. Loin : il cabre ou il rue.
            if (confiance >= confianceVoulue - 25f)
            {
                peur = Mathf.Max(peur, 0.6f);
                confiance = Mathf.Max(0f, confiance - perteRefusContact * 0.5f);
                return;
            }
            peur = Mathf.Max(peur, 0.9f);
            confiance = Mathf.Max(0f, confiance - perteRefusContact);
            prochaineReaction = 0f;
            CommencerReaction(Plat(joueur.transform.position - transform.position));
        }

        // ───── Cabrer, ruer ─────

        // Le joueur devant le cheval : il cabre ; derrière (ou presque) : il rue.
        void CommencerReaction(Vector3 versJoueur)
        {
            reactionEstCabrage = Vector3.Angle(transform.forward, versJoueur) < 110f;
            dureeReaction = resteReaction = reactionEstCabrage ? dureeCabrage : dureeRuade;
            prochaineReaction = Time.time + delaiReactions;
            confiance = Mathf.Max(0f, confiance - perteReaction);
        }

        void Reagir(float dt)
        {
            resteReaction = Mathf.Max(0f, resteReaction - dt);
            float t = 1f - resteReaction / dureeReaction;
            // Une montée vive, un plateau, une retombée : une cloche aplatie.
            float forme = Mathf.Pow(Mathf.Sin(Mathf.PI * t), 0.55f);
            cheval.Pilote = true;
            cheval.PiloteAvance = false;
            cheval.PiloteDirection = 0f;
            cheval.PiloteAllure = 0;
            cheval.Tension = 1f;
            cheval.Detente = 0f;
            cheval.Cabrage = reactionEstCabrage ? forme : 0f;
            cheval.Ruade = reactionEstCabrage ? 0f : forme;
        }

        // ───── La vie libre ─────

        // La distance jusqu'à laquelle il laisse le joueur approcher : loin sans confiance, tout près (de quoi le caresser) avec assez de confiance.
        float DistanceAdmise()
        {
            return Mathf.Lerp(distanceVue * 0.75f, distanceContact * 0.8f, Mathf.Clamp01(confiance / (confianceVisee * 0.75f)));
        }

        // Quand il n'a pas peur, il ne reste pas face au joueur : il se repose (immobile, détendu), se balade dans le rond, et vient de temps en temps voir le joueur.
        // Trop près du joueur pour sa confiance, il s'éloigne tranquillement : il ne se laisse pas approcher.
        void VieLibre(Vector3 versJoueur, float distance, Vector3 loin)
        {
            float admise = DistanceAdmise();
            if (distance < admise - 0.5f)
            {
                Marcher(Eviter(loin), false);
                return;
            }
            if (Time.time >= finOccupation) ChoisirOccupation(distance);
            switch (occupation)
            {
                case Occupation.Balade:
                {
                    Vector3 versPoint = Plat(pointBalade - transform.position);
                    if (versPoint.magnitude < 1.5f) finOccupation = 0f;
                    else Marcher(versPoint, false);
                    break;
                }
                case Occupation.Attention:
                    if (distance > admise + 0.6f) Marcher(versJoueur, false);
                    else Face(versJoueur, false);
                    break;
            }
        }

        void ChoisirOccupation(float distance)
        {
            float tirage = Random.value;
            // Curieux d'un joueur calme tant qu'il ne le connaît pas ; plus il a confiance, moins il a besoin de venir le voir.
            float attention = Mathf.Lerp(0.6f, 0.2f, confiance / 100f);
            if (tirage < attention)
            {
                occupation = Occupation.Attention;
                finOccupation = Time.time + Random.Range(3f, 6f);
            }
            else if (tirage < attention + 0.4f && distance > 3f)
            {
                occupation = Occupation.Balade;
                finOccupation = Time.time + 8f;
                Vector2 hasard = Random.insideUnitCircle * Mathf.Max(1f, rond.Rayon - 4f);
                pointBalade = rond.Centre + new Vector3(hasard.x, 0f, hasard.y);
            }
            else
            {
                occupation = Occupation.Repos;
                finOccupation = Time.time + Random.Range(4f, 9f);
            }
        }

        // ───── Les mouvements ─────

        // Il se tourne vers « voulue » (sans avancer), ou y va.
        void Face(Vector3 voulue, bool avancer)
        {
            float angle = Vector3.SignedAngle(transform.forward, voulue, Vector3.up);
            cheval.PiloteDirection = Mathf.Abs(angle) < 6f ? 0f : Mathf.Clamp(angle / 40f, -1f, 1f);
            cheval.PiloteAvance = avancer && Mathf.Abs(angle) < 70f;
        }

        void Marcher(Vector3 voulue, bool trot)
        {
            Face(BiaisCentre(voulue), true);
            cheval.PiloteAllure = trot ? 1 : 0;
        }

        // Il fuit : loin du joueur, le long de la clôture (il tourne dans le rond), au trot puis au galop selon sa peur.
        void Fuir(Vector3 loin)
        {
            Vector3 radial = Plat(transform.position - rond.Centre);
            Vector3 tangente = Vector3.Cross(Vector3.up, radial.normalized) * sensFuite;
            // Il tourne dans le sens qui l'éloigne du joueur.
            if (Vector3.Dot(tangente, loin) < -0.2f) sensFuite = -sensFuite;
            Vector3 voulue = loin * 0.5f + tangente * 0.8f;
            Face(BiaisCentre(voulue), true);
            cheval.PiloteAllure = peur > 0.8f ? 2 : 1;
        }

        // S'éloigner du joueur sans se coincer contre la clôture : il longe la clôture quand il en est proche.
        Vector3 Eviter(Vector3 loin)
        {
            Vector3 radial = Plat(transform.position - rond.Centre);
            if (radial.magnitude < rond.Rayon - 2.5f) return loin;
            Vector3 tangente = Vector3.Cross(Vector3.up, radial.normalized) * sensFuite;
            if (Vector3.Dot(tangente, loin) < 0f) tangente = -tangente;
            return tangente;
        }

        // Près de la clôture, la direction est ramenée vers le centre : il ne se jette pas contre elle.
        Vector3 BiaisCentre(Vector3 voulue)
        {
            Vector3 radial = Plat(transform.position - rond.Centre);
            float bord = (radial.magnitude - (rond.Rayon - 3.2f)) / 2.2f;
            if (bord <= 0f) return voulue;
            return (voulue.normalized + (-radial.normalized) * Mathf.Clamp01(bord) * 1.6f).normalized;
        }
    }
}
