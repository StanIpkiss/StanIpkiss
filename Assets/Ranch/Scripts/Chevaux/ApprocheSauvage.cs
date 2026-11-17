using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // L'approche d'un cheval sauvage (Benjamin, 2026-11-04). Une ZONE autour de lui (`rayonZone`) : le joueur y entre AGITÉ (il marche trop vite ou court, au-dessus de
    // `vitesseDouce`), le cheval s'enfuit ; il y entre doucement (accroupi), le cheval le laisse venir. Sur PC, pas de vibration de manette : l'écran tremble, « plus ça
    // tremble, plus tu gères pas » : une TENSION (0 à 1) va vers 0 à l'arrêt, vers `tensionDouce` à pas doux, vers 1 agité. Tout près de lui, on peut le caresser
    // (PeutCaresser) ; il reste nerveux jusque-là, c'est la caresse qui l'apaise (Confiant : il s'arrête, plus de gestes, puis tête basse). Elle remplit une jauge
    // invisible, le CALME, en un temps qui dépend de son tempérament ; pleine, il n'est plus sauvage et se laisse monter. Une fuite en reprend une part. L'anneau au sol
    // montre la zone (`zoneVisible`, débogage) ; pas d'anneau : ce cheval n'est pas sauvage. BeteSauvage appelle Suivre tant que le cheval flâne.
    [System.Serializable]
    public class ApprocheSauvage
    {
        [Tooltip("Rayon (m) de la zone autour du cheval : y être agité le fait fuir.")]
        [Min(1f)] public float rayonZone = 8f;
        [Tooltip("Au-dessus de cette vitesse (m/s), le joueur est agité (accroupi : 2,2 ; marche : 5 ; sprint : 8).")]
        [Min(0.1f)] public float vitesseDouce = 2.6f;
        [Tooltip("Secondes d'agitation dans la zone avant qu'il parte.")]
        [Min(0f)] public float patience = 0.2f;
        [Tooltip("La tension que garde un joueur qui avance doucement dans la zone : l'écran tremble un peu.")]
        [Range(0f, 1f)] public float tensionDouce = 0.5f;
        [Tooltip("Tension gagnée ou perdue par seconde.")]
        [Min(0.1f)] public float reactivite = 1.2f;
        [Tooltip("Distance (m) de son milieu à laquelle le joueur est tout près de lui : il peut le caresser.")]
        [Min(0.5f)] public float distanceContact = 2.6f;
        [Tooltip("Tremblement de l'écran (degrés) à la tension maximale.")]
        [Min(0f)] public float secousseMax = 0.6f;
        [Header("Lui parler doucement")]
        [Tooltip("Un appui : le joueur l'apaise de la voix.")]
        public Key toucheApaiser = Key.H;
        [Tooltip("Secondes entre deux appuis.")]
        [Min(0f)] public float delaiApaiser = 2f;
        [Tooltip("Secondes que dure l'effet d'un appui.")]
        [Min(0f)] public float dureeApaise = 1.5f;
        [Tooltip("Part de la tension à pas doux qui reste quand le joueur l'apaise (0 : plus de tremblement).")]
        [Range(0f, 1f)] public float partApaisee = 0.3f;
        [Tooltip("Chance qu'il réponde d'un râle à un appui : il reste sauvage.")]
        [Range(0f, 1f)] public float chanceRaleApaise = 0.35f;

        [Header("Pas à l'aise")]
        [Tooltip("Le joueur dans sa zone, il ne quitte plus ce petit périmètre (m autour de l'endroit où il était) : on peut le rejoindre, et l'y acculer.")]
        [Min(0.5f)] public float rayonNerveux = 2.5f;
        [Tooltip("Il réagit quand le joueur s'est rapproché de tant (m) depuis sa dernière réaction : rien sans raison.")]
        [Min(0.1f)] public float avanceJoueur = 1.2f;
        [Tooltip("Longueur (m) d'un écart : quelques pas pour s'éloigner du joueur.")]
        [Min(0.1f)] public float longueurEcart = 1.4f;
        [Tooltip("Vitesse (m/s) d'un écart.")]
        [Min(0.1f)] public float vitesseEcart = 2f;
        [Tooltip("Degrés par seconde pendant un écart : il tourne en marchant, sans pivoter d'un coup.")]
        [Min(1f)] public float virageEcart = 80f;
        [Tooltip("Secondes au moins entre deux réactions : il se fige et regarde le joueur.")]
        [Min(0f)] public float repitReaction = 1.2f;
        [Tooltip("Secondes entre deux gestes forts (ruade, cabrage).")]
        public Vector2 repitGesteFort = new Vector2(6f, 10f);
        [Tooltip("Plus près que tant (m), un joueur derrière lui prend une ruade (dans le vide).")]
        [Min(0f)] public float distanceRuade = 3.5f;
        [Tooltip("Force d'une ruade (0 à 1 de la bascule du modèle).")]
        [Range(0f, 1f)] public float forceRuade = 0.5f;
        [Tooltip("Plus près que tant (m), il peut se cabrer au lieu de s'écarter.")]
        [Min(0f)] public float distanceCabre = 4f;
        [Tooltip("Chance de se cabrer quand il le peut ; s'il est acculé, il le fait à coup sûr.")]
        [Range(0f, 1f)] public float chanceCabre = 0.25f;
        [Tooltip("Secondes entre deux râles : rares, à part des gestes.")]
        public Vector2 intervalleRale = new Vector2(8f, 14f);

        [Header("Au bout du lasso")]
        [Tooltip("Vitesse (m/s) à laquelle il tire sur la corde.")]
        [Min(0.1f)] public float vitesseTraction = 2.6f;
        [Tooltip("Secondes d'un à-coup sur la corde, et de pause entre deux (au hasard entre les deux valeurs).")]
        public Vector2 dureeTraction = new Vector2(0.7f, 1.4f), pauseTraction = new Vector2(1.2f, 2.5f);
        [Tooltip("Secondes de panique quand le joueur arrive agité : il tire fort, et l'entraîne.")]
        [Min(0.1f)] public float dureePanique = 1.4f;

        [Header("Calme")]
        [Tooltip("Son tempérament : 0 doux, 1 difficile. -1 : tiré au sort pour chaque cheval.")]
        [Range(-1f, 1f)] public float temperament = -1f;
        [Tooltip("Secondes de caresse pour le calmer : du tempérament le plus doux au plus difficile.")]
        public Vector2 dureeCaresse = new Vector2(3f, 8f);
        [Tooltip("Part du calme perdue quand il s'enfuit.")]
        [Range(0f, 1f)] public float perteFuite = 0.25f;
        [Tooltip("Débogage : un anneau au sol montre la zone ; vert au calme, rouge quand la tension monte.")]
        public bool zoneVisible = true;

        // MargeCaresse : une caresse commencée à la limite de `distanceContact` ne se coupe pas au moindre écart.
        const float VitesseArret = 0.2f, VitesseCaresse = 0.6f, VitesseMarcheCaresse = 1.9f, MargeCaresse = 1f;
        const int QuartsCalme = 4;

        // La jauge invisible : 0 à 1 ; à 1, il est calmé.
        public float Calme { get; private set; }
        public bool EstCalme => Calme >= 1f;
        public float DureeCalme
        {
            get
            {
                if (dureeTiree < 0f) dureeTiree = Mathf.Lerp(dureeCaresse.x, dureeCaresse.y, temperament < 0f ? Random.value : temperament);
                return dureeTiree;
            }
        }
        float dureeTiree = -1f;

        public float Tension { get; private set; }
        public bool Confiant { get; private set; }
        public bool DansLaZone { get; private set; }
        public bool Apaise { get; private set; }
        public float VitesseJoueur { get; private set; }
        public bool JoueurBouge => VitesseJoueur >= VitesseArret;
        // Le centre de son petit périmètre : où il était quand le joueur est entré dans sa zone.
        public Vector3 Ancre { get; private set; }

        const float DureeRuade = 0.7f;
        Vector3 positionAvant;
        float tempsAgite, distanceJoueur, distanceReference, prochaineReaction, prochainGesteFort, prochainRale, debutRuade = -10f;
        bool toutPres;
        float prochainApaisement, finApaise;
        // Le joueur est tout près de lui, dans sa zone : la colonne des actions propose de le caresser.
        // Pas pendant qu'il se cabre (Benjamin, 2026-11-04 : la caresse coupait son cabrage).
        public bool PeutCaresser => DansLaZone && distanceJoueur <= distanceContact && !seCabre;
        bool seCabre;
        bool dejaVu, secoue;
        LineRenderer anneau;

        // Une image, le cheval flânant. Vrai : le joueur l'a effrayé, il s'enfuit.
        public bool Suivre(Transform corps, Cheval cheval, bool cabre, float dt)
        {
            seCabre = cabre;
            var joueur = Joueur.Actuel;
            if (!joueur) return false;
            Vector3 position = joueur.transform.position;
            if (dejaVu) VitesseJoueur = Mathf.Lerp(VitesseJoueur, Vector3.ProjectOnPlane(position - positionAvant, Vector3.up).magnitude / dt, 1f - Mathf.Exp(-10f * dt));
            positionAvant = position;
            dejaVu = true;

            float distance = Vector3.ProjectOnPlane(position - corps.position, Vector3.up).magnitude;
            distanceJoueur = distance;
            bool dedans = distance < rayonZone;
            if (dedans && !DansLaZone)
            {
                Debug.Log($"Ranch : approche : le joueur entre dans la zone de {corps.name} à {VitesseJoueur:0.0} m/s (doux : {vitesseDouce:0.0} au plus).", corps);
                distanceReference = distance;
                prochaineReaction = 0f;
                prochainRale = Time.time + Random.Range(2f, 6f);
                Ancre = corps.position;
            }
            if (!dedans)
            {
                Oublier(cheval);
                return false;
            }
            DansLaZone = true;

            bool agite = VitesseJoueur > vitesseDouce, arrete = VitesseJoueur < VitesseArret;
            tempsAgite = agite ? tempsAgite + dt : 0f;
            if (tempsAgite >= patience && agite)
            {
                Calme = Mathf.Max(0f, Calme - perteFuite);
                return true;
            }
            // Le joueur lui parle doucement (un appui sur [H], toutes les `delaiApaiser` s) : pendant `dureeApaise`, le tremblement baisse et il faut approcher davantage pour
            // qu'il réagisse. Courir le fait fuir quand même. Le repère à l'écran dit la touche et l'attente.
            if (Keyboard.current != null && Keyboard.current[toucheApaiser].wasPressedThisFrame && !agite && Time.time >= prochainApaisement)
            {
                prochainApaisement = Time.time + delaiApaiser;
                finApaise = Time.time + dureeApaise;
                // Il reste sauvage : il répond parfois d'un râle (Benjamin, 2026-11-04 : « faut pas qu'il se passe rien »).
                if (Random.value < chanceRaleApaise) prochainRale = Mathf.Min(prochainRale, Time.time + Random.Range(0.3f, 1f));
            }
            Apaise = !agite && Time.time < finApaise;
            RepereApaiser.Montrer(toucheApaiser.ToString(), Time.time >= prochainApaisement);
            float voulue = agite ? 1f : arrete ? 0f : Apaise ? tensionDouce * partApaisee : tensionDouce;
            Tension = Mathf.MoveTowards(Tension, voulue, reactivite * (Apaise ? 2f : 1f) * dt);

            // Il vient de l'approcher : il le dit, sans attendre son prochain râle.
            if (PeutCaresser && !toutPres) prochainRale = Mathf.Min(prochainRale, Time.time + 1f);
            toutPres = PeutCaresser;
            // La caresse dure tant que le joueur reste là sans bouger (pas un geste à refaire toutes les 3 s) ; c'est elle qui l'apaise.
            bool caressait = Confiant, enCaresse = cheval.EnCaresse;
            Confiant = enCaresse && !seCabre && distance <= distanceContact + MargeCaresse && VitesseJoueur < (cheval.JoueurSeRapproche ? VitesseMarcheCaresse : VitesseCaresse);
            if (Confiant && !caressait) Debug.Log($"Ranch : approche : caresse de {corps.name} : calme {Calme * 100f:0} %, il faut {DureeCalme:0.0} s en tout.", corps);
            if (caressait && !Confiant)
                Debug.Log($"Ranch : approche : caresse coupée à {Calme * 100f:0} % ({(!enCaresse ? "elle a pris fin" : seCabre ? "il se cabre" : VitesseJoueur >= VitesseCaresse ? $"le joueur bouge, {VitesseJoueur:0.0} m/s" : $"trop loin, {distance:0.0} m")}).", corps);
            if (Confiant)
            {
                // Il souffle à chaque quart du chemin : le joueur entend que ça prend.
                int avant = Mathf.FloorToInt(Calme * QuartsCalme);
                Calme = Mathf.Min(1f, Calme + dt / DureeCalme);
                if (Mathf.FloorToInt(Calme * QuartsCalme) > avant && Calme < 1f) cheval.Souffler();
                cheval.ProlongerCaresse();
            }
            else if (cheval.EnCaresse) cheval.FinirCaresse();
            // Il baisse la tête dès la caresse : le joueur voit qu'elle prend.
            cheval.TeteBasse = Confiant;

            // « Plus ça tremble, plus tu gères pas. »
            float force = secousseMax * Mathf.Pow(Tension, 1.5f);
            secoue = force > 0.01f;
            joueur.SecousseCamera = secoue ? new Vector2(Mathf.Sin(Time.time * 29f), Mathf.Sin(Time.time * 23f + 1f)) * force : Vector2.zero;
            return false;
        }

        // Pas à l'aise, le joueur dans sa zone. Chaque réaction a une cause (Benjamin, 2026-11-04 : tirés au hasard, ses gestes partaient dans tous les sens) : il est figé et
        // surveille ; le joueur s'est rapproché de `avanceJoueur` : il s'écarte de lui (vrai : BeteSauvage le déplace), ou rue si le joueur est derrière lui, ou se cabre
        // s'il est tout près. `accule` : il n'a plus la place de s'écarter. Un râle de temps en temps, à part. Moins de tout à mesure qu'il se calme.
        public bool Agiter(Cheval cheval, Transform corps, bool accule)
        {
            cheval.Cabrage = 0f;
            float t = (Time.time - debutRuade) / DureeRuade;
            cheval.Ruade = t >= 0f && t <= 1f ? Mathf.Sin(t * Mathf.PI) * forceRuade : 0f;
            if (Time.time >= prochainRale)
            {
                prochainRale = Time.time + Random.Range(intervalleRale.x, intervalleRale.y);
                if (Random.value >= Calme) cheval.Raler(true, 3f);
            }
            // Le joueur recule : c'est de là que compte sa prochaine avance.
            distanceReference = Mathf.Max(distanceReference, distanceJoueur);
            if (Time.time < prochaineReaction || !JoueurBouge || distanceJoueur > distanceReference - avanceJoueur * (Apaise ? 2f : 1f)) return false;
            distanceReference = distanceJoueur;
            prochaineReaction = Time.time + repitReaction;
            if (Random.value < Calme) return false;

            bool gesteFort = Time.time >= prochainGesteFort;
            Vector3 versJoueur = Vector3.ProjectOnPlane(Joueur.Actuel.transform.position - corps.position, Vector3.up).normalized;
            if (gesteFort && distanceJoueur < distanceRuade && Vector3.Dot(corps.forward, versJoueur) < -0.4f)
            {
                debutRuade = Time.time;
                prochainGesteFort = Time.time + Random.Range(repitGesteFort.x, repitGesteFort.y);
                return false;
            }
            if (gesteFort && distanceJoueur < distanceCabre && (accule || Random.value < chanceCabre))
            {
                cheval.Cabrage = 1f;
                prochainGesteFort = Time.time + Random.Range(repitGesteFort.x, repitGesteFort.y);
                return false;
            }
            return true;
        }

        public void ArreterGestes(Cheval cheval)
        {
            cheval.Cabrage = cheval.Ruade = 0f;
            debutRuade = -10f;
        }

        // Il repart de zéro (joueur sorti de la zone, fuite, pris au lasso) ; l'écran cesse de trembler.
        public void Oublier(Cheval cheval)
        {
            if (cheval) ArreterGestes(cheval);
            if (Confiant && cheval) cheval.TeteBasse = false;
            Confiant = DansLaZone = toutPres = false;
            Tension = tempsAgite = 0f;
            if (secoue && Joueur.Actuel) Joueur.Actuel.SecousseCamera = Vector2.zero;
            secoue = false;
        }

        // L'anneau de débogage : autour du cheval sauvage, jamais sur un autre.
        public void Afficher(Transform corps, bool visible)
        {
            visible &= zoneVisible;
            if (!visible)
            {
                if (anneau) anneau.enabled = false;
                return;
            }
            if (!anneau)
            {
                anneau = new GameObject("Zone d'approche (débogage)").AddComponent<LineRenderer>();
                // Le matériau commun des traits (blanc, Sprites/Default ; la couleur vient du LineRenderer) : rien à détruire avec l'anneau.
                anneau.sharedMaterial = MateriauxPartages.Trait();
                anneau.loop = true;
                anneau.useWorldSpace = false;
                anneau.widthMultiplier = 0.08f;
                anneau.positionCount = 64;
            }
            anneau.enabled = true;
            anneau.transform.position = new Vector3(corps.position.x, corps.position.y + 0.1f, corps.position.z);
            for (int i = 0; i < anneau.positionCount; i++)
            {
                float a = i * Mathf.PI * 2f / anneau.positionCount;
                anneau.SetPosition(i, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rayonZone);
            }
            anneau.startColor = anneau.endColor = Color.Lerp(Color.green, Color.red, Tension);
        }

        public void RetirerAnneau()
        {
            if (anneau) Object.Destroy(anneau.gameObject);
        }
    }
}
