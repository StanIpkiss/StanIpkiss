using UnityEngine;

namespace Ranch
{
    // Le cheval, partie COMPORTEMENT (classe partielle : même composant que Cheval). Le reste (allures, saut, cavalier, besoins…) est dans Cheval.cs. Ici : son saut au plus
    // bas, le rodéo (RodeoCheval : le monter après l'avoir calmé, ApprocheSauvage), l'éjection, et le râle (son et geste). L'élevage (Obéissance, Mener, Saut, leurs séances,
    // la désobéissance en selle) est retiré depuis le 2026-11-04 (gardé dans Sauvegardes/Elevage-retire-2026-11-04) : Docs/Elevage.md.
    public partial class Cheval
    {
        [Header("Son saut (compétence de compétition) : au plus bas sans elle (Benjamin, 2026-11-04)")]
        [Tooltip("Sans la compétence : part de la hauteur de saut qu'il atteint (à 0,6 : 78 cm : il passe le cavaletti, le vertical de 95 cm tombe) ; acquise : toute la hauteur.")]
        [SerializeField, Range(0.2f, 1f)] float sautMaladroit = 0.6f;
        [Tooltip("Sans la compétence : il part en retard jusqu'à tant de secondes après l'ordre (il saute mal placé).")]
        [SerializeField, Range(0f, 0.6f)] float retardSautMaladroit = 0.25f;
        [Tooltip("Sans la compétence : part de sa vitesse qu'il garde à la réception (il se reçoit lourdement).")]
        [SerializeField, Range(0.3f, 1f)] float receptionMaladroite = 0.75f;
        [Tooltip("La barre de sa séance de saut, en part de sa limite : un peu en dessous. Plus haut : il faut décoller plus juste.")]
        [SerializeField, Range(0.3f, 1f)] float margeDeLaBarre = 0.75f;
        // 0 (au plus bas) à 1 (100 % : trois séances réussies, Benjamin, 2026-11-04).
        float QualiteSaut => Education.Niveau(CompetenceCompetition.Saut) / 100f;
        // La hauteur de saut à son niveau ; ce qu'il atteint au mieux, lancé à son galop ; la barre de sa séance.
        float HauteurSautNiveau => hauteurSaut * Mathf.Lerp(sautMaladroit, 1f, QualiteSaut);
        float LimiteSaut => HauteurSautNiveau * Mathf.Lerp(0.75f, 1f, Mathf.InverseLerp(vitesseMinSaut, allures[allures.Length - 1].vitesse, VitesseDe(allures.Length - 1)));
        public float BarreDeSeance => LimiteSaut * margeDeLaBarre;
        [Header("Le saut ressenti (Benjamin, 2026-11-04 : sinon il monte tout droit, comme un ascenseur)")]
        [Tooltip("Degrés dont le regard du cavalier suit la courbe du saut : vers le haut en décollant, vers le bas en redescendant.")]
        [SerializeField, Min(0f)] float regardSaut = 16f;
        [Tooltip("Mètres dont la caméra monte en plus au décollage.")]
        [SerializeField, Min(0f)] float hausseSaut = 0.25f;
        [Tooltip("La réception : mètres dont la caméra s'écrase, degrés dont le regard plonge.")]
        [SerializeField, Min(0f)] float descenteReception = 0.28f, plongeReception = 7f;
        [Tooltip("Secondes pour que la caméra se remette de la réception.")]
        [SerializeField, Min(0.05f)] float dureeReception = 0.4f;
        // Où il en est dans la courbe (1 : il décolle, -1 : il retombe), adouci ; et ce qu'il reste de la réception (1 à 0).
        float courbeSaut, reception, elanVertical;

        void SuivreSautRessenti(float dt)
        {
            float voulue = sautEnCours && elanVertical > 0f ? Mathf.Clamp(vitesseVerticale / elanVertical, -1f, 1f) : 0f;
            courbeSaut = Mathf.Lerp(courbeSaut, voulue, 1f - Mathf.Exp(-16f * dt));
            reception = Mathf.MoveTowards(reception, 0f, dt / dureeReception);
        }

        float RegardSaut => -courbeSaut * regardSaut + plongeReception * reception * reception;
        Vector3 PlaceSaut => Vector3.up * (hausseSaut * Mathf.Max(0f, courbeSaut) - descenteReception * reception * reception);

        [Tooltip("Secondes au moins entre deux râles (la première valeur), quand celui qui râle ne dit pas d'écart.")]
        [SerializeField] Vector2 intervalleRales = new Vector2(10f, 20f);
        [Tooltip("Secondes d'un râle : la tête qui se lève d'un coup, secoue, les oreilles couchées, puis redescend (RaleCheval).")]
        [SerializeField, Range(0.5f, 4f)] float dureeRale = 1.6f;
        [Header("Sons du râle (à mettre : un au hasard à chaque fois ; vide, rien)")]
        [Tooltip("Quand il râle : souffle, ronchonnement…")]
        [SerializeField] AudioClip[] sonsRale = new AudioClip[0];
        [Tooltip("Quand il casse son allure malgré l'ordre : un hennissement de protestation… (vide : un son de râle).")]
        [SerializeField] AudioClip[] sonsDesobeissance = new AudioClip[0];
        [SerializeField, Range(0f, 1f)] float volumeRale = 0.8f;
        [Tooltip("Vitesse à laquelle le cavalier éjecté est projeté (m/s) : sur le côté, et vers le haut.")]
        [SerializeField] Vector2 projectionEjection = new Vector2(3f, 3.5f);

        // Le débogage : à l'arrêt, d'un coup.
        public void Immobiliser() => vitesse = 0f;

        // Le sprint : la course de sa séance, et ce que la compétence ajoute à son galop.
        [Header("Sprint (compétence de compétition)")]
        [SerializeField] CourseSprint sprint = new CourseSprint();
        public CourseSprint Sprint => sprint;
        [Tooltip("Part de son galop gagnée à 100 % de la compétence.")]
        [SerializeField, Range(0f, 1f)] float gainGalopSprint = 0.2f;
        float BonusGalop => 1f + gainGalopSprint * Education.Niveau(CompetenceCompetition.Sprint) / 100f;
        public int AllureGalop => allures.Length - 1;
        // L'allure à sa vitesse du moment (-1 : à l'arrêt).
        public int AllureTenue
        {
            get
            {
                float v = Mathf.Abs(vitesse);
                if (v < VitesseDe(Pas) * 0.5f) return -1;
                if (v < (VitesseDe(Pas) + VitesseDe(Trot)) / 2f) return Pas;
                return v < (VitesseDe(Trot) + VitesseDe(AllureGalop)) / 2f ? Trot : AllureGalop;
            }
        }
        // Le temps qu'il met à passer d'une allure à l'autre (s).
        public float TempsPourAllure(int de, int vers)
        {
            float ecart = VitesseDe(vers) - VitesseDe(de);
            return ecart > 0f ? delaiReaction + ecart / acceleration : -ecart / ralentissement;
        }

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
        // Le cavalier est éjecté sur le côté (ChuteJoueur : il tombe, se relève) ; le cheval se calme.
        void Ejecter()
        {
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

        // Le râle : le son et le geste de la tête (RaleCheval, oreilles couchées, tête qui secoue).
        float debutRale = -100f;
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
        public int Rales { get; private set; }
        // 0 à 1 : il râle (lu par RaleCheval : oreilles et tête).
        public float Rale { get; private set; }

        // Faux s'il vient déjà de râler (moins de `ecartMin` s ; par défaut `intervalleRales.x`).
        public bool Raler(bool desobeit = false, float ecartMin = -1f)
        {
            if (Time.time - debutRale < (ecartMin >= 0f ? Mathf.Max(ecartMin, DureeRale) : intervalleRales.x)) return false;
            debutRale = Time.time;
            Rales++;
            // Son son (ceux de Benjamin : un au hasard, jamais deux fois le même de suite ; `desobeit` : une erreur au rodéo, ceux de la protestation s'il y en a). Les cases
            // vides de la liste sont sautées (avant, tomber sur l'une d'elles faisait un râle muet).
            JouerSonRale(desobeit, volumeRale);
            return true;
        }

        // Il souffle, apaisé : le son seul, plus doux, sans le geste de la tête (la caresse, ApprocheSauvage).
        public void Souffler() => JouerSonRale(false, volumeRale * 0.5f);

        void JouerSonRale(bool desobeit, float volume)
        {
            var clip = SonAuHasard(desobeit ? sonsDesobeissance : null) ?? SonAuHasard(sonsRale);
            if (!clip) return;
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
            source.volume = volume;
            source.pitch = Random.Range(0.94f, 1.06f);
            source.Play();
        }

        // 0 à 1 : la courbe du râle en cours (lue par RaleCheval).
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
