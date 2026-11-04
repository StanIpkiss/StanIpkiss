using UnityEngine;

namespace Ranch
{
    // La SÉANCE « ACCEPTER LA SELLE », le mini-jeu de la compétence OBÉISSANCE (Benjamin, 2026-10-30 : il faut au moins 30 % d'Obéissance pour monter le cheval ;
    // au début il se manie très mal, c'est pour ça qu'on fait l'élevage). Dans le rond, le cheval mené à la longe. Une manche, en trois temps (2e version,
    // Benjamin, 2026-10-30 : « on enlève la mécanique où il ne faut pas bouger ; le joueur prépare le cheval, puis le fait marcher dans le rond, et le cheval
    // voudra se débattre : clic gauche plein de fois, comme pour attraper un animal ; réussi, il passe ; raté, il doit refaire ») :
    //  1. PRÉPARER (une seule fois par séance : à la première manche ; ensuite il reste sellé, même après un raté) : le mini-jeu de la selle (MiniJeuSelle :
    //     couverture, selle, sangle accrochée, dans l'ordre ; il bouge : pas de côté, coups de dos). Rien ne fait tout tomber.
    //  2. LE FAIRE MARCHER sellé dans le rond, `marcheAvantDebat` secondes de marche (la longe en main).
    //  3. IL SE DÉBAT : il rue (Cheval.Ruade), râle, l'écran tremble ; une jauge de MAÎTRISE (l'anneau de la séance) part de `maitriseDepart`, baisse toute
    //     seule (`perteParSeconde`, plus vite sans Obéissance), chaque clic gauche la fait monter (`gainParClic`) : pleine, la manche est réussie ; vide (ou
    //     après `dureeMaxDebat`), elle est ratée : il faut refaire (la base : le mini-jeu recommence si l'on reste dans le rond).
    // Le reste (fiche, manches, paliers, attente, recommencement, image, objectifs) : la base, SeanceElevage. Réglages sur le rond (RondDebourrage > Accepter La Selle).
    public class SeanceSelle : SeanceElevage
    {
        [System.Serializable]
        public class Reglages : ReglagesSeance, IObjetAMousqueton
        {
            [Header("Il bouge pendant qu'on le selle (sans Obéissance)")]
            [Tooltip("Le rythme de ses mouvements (pas de côté, coups de dos), en fois par minute, à chaque niveau d'Obéissance (entre deux niveaux, en ligne " +
                     "droite ; 100 % : jamais).")]
            [Min(0f)] public float agitationsParMinuteA0 = 12f;
            [Min(0f)] public float agitationsParMinuteA30 = 9f;
            [Min(0f)] public float agitationsParMinuteA50 = 7f;
            [Min(0f)] public float agitationsParMinuteA60 = 6f;
            [Min(0f)] public float agitationsParMinuteA70 = 4f;
            [Min(0f)] public float agitationsParMinuteA100 = 0f;
            [Tooltip("Pas de côté (en avant, en arrière, ou à l'opposé du joueur, jamais vers lui) : combien pour une unité de ce rythme, de combien de mètres, " +
                     "en combien de secondes. Les places des pièces bougent avec lui.")]
            [Min(0f)] public float decalagesParAgitation = 1f;
            public Vector2 distanceDecalage = new Vector2(0.3f, 0.6f);
            [Range(0.2f, 2f)] public float dureeDecalage = 0.7f;
            [Tooltip("Coup de dos (l'arrière monte) : combien pour une unité de ce rythme. Tant que la sangle n'est pas bouclée, la dernière pièce posée (la " +
                     "selle, sinon la couverture) glisse et retombe : il faut la reposer.")]
            [Min(0f)] public float coupsDeDosParAgitation = 0.5f;
            [Range(0f, 1f)] public float forceCoupDeDos = 0.5f;

            [Header("La difficulté monte au fil des manches")]
            [Tooltip("Un facteur par manche (Benjamin, 2026-10-30 : « il faut que la difficulté monte au fur et à mesure ») : il multiplie, pour cette manche, le rythme " +
                     "de ses mouvements pendant qu'on le selle, et, quand il se débat, la maîtrise perdue par seconde, la force de ses ruades et la vitesse à " +
                     "laquelle il change de direction. Au-delà de la liste : la dernière valeur.")]
            public float[] difficulteParManche = { 1f, 1.35f, 1.7f };

            [Header("Sellé, on le fait marcher : il se débat")]
            [Tooltip("Secondes de marche avec lui dans le rond (au hasard entre les deux) avant qu'il se débatte.")]
            public Vector2 marcheAvantDebat = new Vector2(2f, 4f);
            [Tooltip("La maîtrise (0 à 1) au début du débat ; gagnée à chaque clic gauche ; perdue par seconde (sans Obéissance, puis acquise à 100 %) ; " +
                     "le débat le plus long (s). Avec 0,07 par clic et 0,2 par seconde, il faut 3 clics par seconde pour la tenir, 5 pour la remplir en 8 s.")]
            [Range(0.05f, 0.95f)] public float maitriseDepart = 0.35f;
            [Min(0f)] public float gainParClic = 0.07f;
            [Min(0f)] public float perteParSecondeA0 = 0.2f;
            [Min(0f)] public float perteParSecondeA100 = 0.1f;
            [Range(3f, 60f)] public float dureeMaxDebat = 20f;
            [Tooltip("En se débattant il BOUGE dans le rond (Benjamin, 2026-10-30 : « il doit plus bouger pour que le joueur le suive ») : il part vers un point au " +
                     "hasard, à cette distance du joueur (m), en change toutes les tant de secondes, à l'allure `allureDebat` (0 pas, 1 trot) ; la longe tendue, il " +
                     "entraîne le joueur (il faut le suivre) ; elle ne tombe pas pendant le débat.")]
            public Vector2 distanceDebat = new Vector2(2.5f, 4.5f);
            public Vector2 changementDebat = new Vector2(1.2f, 2.2f);
            [Range(0, 2)] public int allureDebat = 1;
            [Tooltip("Comme il rue en se débattant (la bascule du modèle, 0 à 1), et combien l'écran tremble (degrés).")]
            [Range(0f, 1f)] public float forceDebat = 0.45f;
            [Range(0f, 5f)] public float secousseDebat = 1.5f;

            [Header("Le geste (à la souris)")]
            [Tooltip("Distance (m) de la caméra au flanc du cheval.")]
            [Range(0.8f, 4f)] public float distanceCamera = 1.9f;
            [Tooltip("Rayon (pixels à 1080 de haut) autour d'une pièce où un clic la saisit.")]
            [Range(10f, 200f)] public float rayonSaisie = 80f;
            [Tooltip("Distance (m) de la pièce à sa place où elle se pose en la lâchant.")]
            [Range(0.02f, 0.5f)] public float rayonPose = 0.15f;
            [Tooltip("Largeur (m) de la sangle (la boucle et son cerne en suivent la taille).")]
            [Range(0.01f, 0.15f)] public float largeurSangle = 0.08f;
            [Range(0.1f, 3f)] public float dureeChangementCote = 0.8f;
            [Range(0f, 1f)] public float volumeClip = 0.8f;

            public float DistanceCamera => distanceCamera;
            public float RayonSaisie => rayonSaisie;
            public float RayonClip => rayonPose;
            public float LargeurSangle => largeurSangle;
            public float MargeTete => 0.01f;
            public float DureeChangementCote => dureeChangementCote;
            public float VolumeClip => volumeClip;

            // Le rythme de ses mouvements à ce niveau d'Obéissance (0 à 100).
            public float AgitationsParMinute(float niveau)
            {
                float[] niveaux = { 0f, 30f, 50f, 60f, 70f, 100f };
                float[] valeurs = { agitationsParMinuteA0, agitationsParMinuteA30, agitationsParMinuteA50, agitationsParMinuteA60, agitationsParMinuteA70, agitationsParMinuteA100 };
                niveau = Mathf.Clamp(niveau, 0f, 100f);
                for (int i = 1; i < niveaux.Length; i++)
                    if (niveau <= niveaux[i]) return Mathf.Lerp(valeurs[i - 1], valeurs[i], Mathf.InverseLerp(niveaux[i - 1], niveaux[i], niveau));
                return agitationsParMinuteA100;
            }
        }

        public enum Etape { Seller, Marcher, Debat }

        public override CompetenceDeBase Competence => CompetenceDeBase.Obeissance;
        protected override string ObjectifDeManche => "Le seller, puis le maîtriser";

        public static string Refus(Cheval cheval, Mains mains) => RefusDe(cheval, mains, CompetenceDeBase.Obeissance);
        public static SeanceSelle Preparer(Cheval cheval, Mains mains) => PreparerDe<SeanceSelle>(cheval, mains);
        public static SeanceSelle Lancer(Cheval cheval, Mains mains) => LancerDe<SeanceSelle>(cheval, mains);

        Reglages r;
        MiniJeuSelle jeu;
        float marche, marcheVoulue, maitrise, finDebat, vitesseJoueur;
        Vector3 joueurAvant;
        bool joueurConnu;
        Longe longe;

        public MiniJeuSelle MiniJeu => jeu;
        public Etape EtapeDeLaManche { get; private set; }
        public float Maitrise => maitrise;
        public int Clics { get; private set; }

        // Pas d'objectif par étape ni de ligne qui explique un raté (Benjamin 2026-10-30 : un objectif = une tâche à finir) : le point rouge de la manche suffit.

        protected override ReglagesSeance ReglagesDe(RondDebourrage rond) => r = rond.AccepterLaSelle ?? new Reglages();

        // Le facteur de difficulté de la manche en cours (1 : la première).
        public float Difficulte => r == null || r.difficulteParManche == null || r.difficulteParManche.Length == 0 ? 1f
            : Mathf.Max(0.1f, r.difficulteParManche[Mathf.Clamp(Manche, 0, r.difficulteParManche.Length - 1)]);

        // Le cheval est sellé (les pièces du mini-jeu sur son dos) : la préparation ne se fait qu'UNE fois par séance (Benjamin, 2026-10-30 : « enlève la mécanique de
        // mettre les objets ; le joueur doit le faire une fois, ensuite il fait le reste 3 fois ») ; les manches suivantes (et après un raté) commencent à la marche.
        bool selle;
        public bool Selle => selle;

        protected override void CommencerManche()
        {
            Progression = 0f;
            if (selle && jeu)
            {
                CommencerLaMarche();
                return;
            }
            EtapeDeLaManche = Etape.Seller;
            if (jeu) jeu.RangerPieces();
            if (!jeu) jeu = new GameObject("MiniJeuSelle").AddComponent<MiniJeuSelle>();
            jeu.Lancer(Cheval, mains, r, Difficulte);
        }

        void CommencerLaMarche()
        {
            EtapeDeLaManche = Etape.Marcher;
            marche = 0f;
            marcheVoulue = Random.Range(r.marcheAvantDebat.x, r.marcheAvantDebat.y);
            longe = Cheval.Longe;
        }

        void SuivreVitesse(float dt)
        {
            Vector3 p = mains.Joueur.transform.position;
            if (joueurConnu && dt > 0f) vitesseJoueur = Mathf.Lerp(vitesseJoueur, Vector3.ProjectOnPlane(p - joueurAvant, Vector3.up).magnitude / dt, 1f - Mathf.Exp(-10f * dt));
            joueurAvant = p;
            joueurConnu = true;
        }

        protected override void SuivreHorsManche(float dt) => SuivreVitesse(dt);

        // Un clic gauche pendant qu'il se débat (le banc l'appelle aussi).
        public void Cliquer()
        {
            if (EtapeDeLaManche != Etape.Debat) return;
            maitrise += r.gainParClic;
            Clics++;
            dernierClic = Time.time;
        }

        protected override Faute SuivreManche(float dt, out bool reussie)
        {
            reussie = false;
            SuivreVitesse(dt);
            if (!jeu) return Faute.Abandon;
            switch (EtapeDeLaManche)
            {
                case Etape.Seller:
                    Progression = jeu.Avancement * 0.5f;
                    if (jeu.EnCoursDeJeu) return Faute.Aucune;
                    if (!jeu.Fini) return Faute.Abandon;
                    // Sellé (pour toute la séance) : on le fait marcher.
                    selle = true;
                    CommencerLaMarche();
                    return Faute.Aucune;

                case Etape.Marcher:
                    if (!longe || Cheval.Longe != longe || !longe.Tenue) return Faute.LongeTombee;
                    if (vitesseJoueur > 0.5f) marche += dt;
                    Progression = 0.5f + 0.1f * Mathf.Clamp01(marche / marcheVoulue);
                    if (marche < marcheVoulue) return Faute.Aucune;
                    // Il se débat : il part dans le rond (MenerEnMain.EnDebat, la longe l'applique), il faut le suivre en cliquant.
                    EtapeDeLaManche = Etape.Debat;
                    maitrise = r.maitriseDepart;
                    finDebat = Time.time + r.dureeMaxDebat;
                    Cheval.MenerEnMain.CommencerDebat(rond.Centre, Mathf.Max(1f, rond.Rayon - 1.3f), r.distanceDebat, r.changementDebat / Difficulte, r.allureDebat);
                    Cheval.Raler(false, 1f);
                    return Faute.Aucune;

                default:
                {
                    if (!longe || Cheval.Longe != longe || !longe.Tenue) { CalmerLeCheval(); return Faute.LongeTombee; }
                    var souris = UnityEngine.InputSystem.Mouse.current;
                    if (souris != null && souris.leftButton.wasPressedThisFrame) Cliquer();
                    float qualite = Cheval.Education.Maitrise(CompetenceDeBase.Obeissance);
                    maitrise -= Mathf.Lerp(r.perteParSecondeA0, r.perteParSecondeA100, qualite) * Difficulte * dt;
                    // Ce qui se voit : il rue en courant, la tête haute, il râle de temps en temps ; l'écran tremble ; la jauge de maîtrise au milieu de l'écran.
                    float t = Time.time;
                    Cheval.Ruade = Mathf.Clamp01(0.5f + 0.5f * Mathf.Sin(t * 7f)) * Mathf.Min(1f, r.forceDebat * Difficulte);
                    Cheval.Agite = true;
                    if (Random.value < 0.4f * dt) Cheval.Raler(false, 1.5f);
                    mains.Joueur.SecousseCamera = new Vector2(Mathf.Sin(t * 31f), Mathf.Sin(t * 23f + 1f)) * r.secousseDebat;
                    Progression = Mathf.Clamp01(maitrise);
                    if (maitrise >= 1f) { CalmerLeCheval(); reussie = true; return Faute.Aucune; }
                    if (maitrise <= 0f || Time.time > finDebat)
                    {
                        CalmerLeCheval();
                        return Faute.NonMaitrise;
                    }
                    return Faute.Aucune;
                }
            }
        }

        void CalmerLeCheval()
        {
            if (Cheval)
            {
                Cheval.Ruade = 0f;
                Cheval.Agite = false;
                Cheval.MenerEnMain.FinirDebat();
            }
            if (mains && mains.Joueur) mains.Joueur.SecousseCamera = Vector2.zero;
        }

        // ───── La jauge de maîtrise : l'anneau de la séance, sous le viseur, seulement pendant le débat (Benjamin, 2026-10-30 : « le cercle remplace la barre ») ─────
        // Il se remplit avec la maîtrise : rouge quand elle va lâcher (il clignote), puis jaune, vert près du but ; il sursaute à chaque clic.
        float dernierClic = -10f;
        public bool JaugeVisible => EtapeDeLaManche == Etape.Debat && !EnPause && !EnRelance && !Terminee;
        protected override bool AnneauVisible => EtapeDeLaManche == Etape.Debat;
        protected override float SautAnneau => Mathf.Clamp01(1f - (Time.time - dernierClic) / 0.15f);
        protected override Color CouleurAnneau
        {
            get
            {
                float m = Mathf.Clamp01(maitrise);
                if (m < 0.25f) return Color.Lerp(new Color(0.95f, 0.25f, 0.2f), new Color(1f, 0.6f, 0.55f), 0.5f + 0.5f * Mathf.Sin(Time.time * 14f));
                return Color.Lerp(new Color(1f, 0.75f, 0.2f), new Color(0.4f, 0.95f, 0.4f), Mathf.InverseLerp(0.25f, 1f, m));
            }
        }

        protected override void Arreter()
        {
            // Les pièces restent sur son dos d'une manche à l'autre (sellé une fois) : elles s'en vont avec la séance (OnDestroy).
            if (jeu && jeu.EnCoursDeJeu) jeu.Abandonner();
            if (EtapeDeLaManche == Etape.Debat) CalmerLeCheval();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (jeu)
            {
                jeu.RangerPieces();
                Destroy(jeu.gameObject);
            }
        }
    }
}