using System;
using UnityEngine;

namespace Ranch
{
    // Une poule : soif, faim et santé comme les autres bêtes (une poule boit peu : sa soif baisse bien plus
    // lentement que sa faim), un âge, une qualité d'élevage, et un poids qui monte quand elle mange (de moins
    // en moins près de son poids max) ; plus elle est grosse, plus elle mange. Elle vit dans un poulailler
    // (celui où on la pose), y flâne et picore ; adulte et bien nourrie, elle va pondre un œuf dans un nid
    // libre à intervalle réglé. Quand elle a faim, elle va picorer à la mangeoire du poulailler s'il y a des
    // graines. Sans poulailler, elle flâne autour de son point de départ et ne pond pas.
    // Barrière du poulailler ouverte : elle peut s'échapper par là ; dehors, elle erre près du poulailler, ne
    // mange, ne boit ni ne pond plus, et ne revient pas seule. [E] l'attrape (dans les bras), [G] la pose : dans
    // un poulailler, elle y vit (s'il a de la place).
    // Tout se règle sur le prefab (Prefabs/Animaux/Poule).
    public class Poule : Animal, IInteractif
    {
        // Rassasiée un peu avant 100 : sinon la baisse continue de la faim l'empêcherait de jamais finir de manger.
        const float Rassasiee = 98f;
        const float AngleTeteBaissee = 70f;

        enum Activite { Errance, VersNid, Pond, VersMangeoire, Mange, VersAbreuvoir, Boit, VersLaBarriere, Sort, Tenue }

        [Tooltip("Pour la note de la nourriture (qualité d'élevage) et la durée d'un mois (âge).")]
        [SerializeField] ReglagesRanch reglages;
        [Tooltip("Son poulailler. Vide : celui dans lequel elle est posée au lancement.")]
        [SerializeField] Poulailler poulailler;

        [Header("Croissance")]
        [Tooltip("Poids (kg) d'un poussin qui vient d'éclore.")]
        [SerializeField, Min(0.001f)] float poidsNaissance = 0.04f;
        [Tooltip("Poids (kg) que la poule adulte approche sans le dépasser : la prise de poids ralentit à mesure qu'elle s'en rapproche.")]
        [SerializeField, Min(0.001f)] float poidsMaxAdulte = 2.5f;
        [Tooltip("Multiplie le poids pris en mangeant (le « gain de poids » de la nourriture, en kg par unité). 2 = grossit deux fois plus vite.")]
        [SerializeField, Min(0f)] float vitessePrisePoids = 0.05f;
        [Tooltip("Âge (minutes) auquel le poussin devient une poule.")]
        [SerializeField, Min(0f)] float minutesCroissance = 20f;
        [Tooltip("Taille du poussin qui vient d'éclore, par rapport à la poule adulte (0,4 = 40 %). Elle grandit avec son poids.")]
        [SerializeField, Range(0.05f, 1f)] float tailleNaissance = 0.4f;

        [Header("Ponte")]
        [Tooltip("Minutes entre deux œufs (le temps qu'elle met à faire un œuf). Le compte n'avance que si elle est adulte, " +
                 "bien nourrie (soif et faim au-dessus du seuil « bien nourri ») et dans un poulailler.")]
        [SerializeField, Min(0.1f)] float minutesEntrePontes = 3f;
        [Tooltip("Secondes passées à pondre (dans le nid, ou par terre si tous les nids sont pleins).")]
        [SerializeField, Min(0f)] float secondesDansLeNid = 3f;

        [Header("Faim")]
        [Tooltip("Secondes pour que la jauge de faim passe de pleine (100) à vide.")]
        [SerializeField, Min(1f)] float secondesFaimPleineAVide = 120f;
        [Tooltip("Plus elle est grosse, plus elle mange : unités de nourriture pour remplir sa jauge (de 0 à 100), " +
                 "par kg de poule, divisées par la valeur nutritive de la nourriture.")]
        [SerializeField, Min(0.001f)] float rationParKg = 1f;
        [Tooltip("En dessous, elle a faim et va manger.")]
        [SerializeField, Range(0f, 100f)] float seuilFaim = 60f;
        [Tooltip("Secondes de repas pour remplir sa jauge de faim de vide (0) à pleine (100). Plus haut, elle reste plus longtemps à manger.")]
        [SerializeField, Min(0.1f)] float secondesPourManger = 20f;
        [Tooltip("Ce qu'elle mange.")]
        [SerializeField] TypeNourriture[] nourrituresAcceptees = { TypeNourriture.Graines, TypeNourriture.Foin };

        [Header("Soif")]
        [Tooltip("Secondes pour que la jauge de soif passe de pleine (100) à vide. Une poule boit peu : bien plus long que la faim.")]
        [SerializeField, Min(1f)] float secondesSoifPleineAVide = 600f;
        [Tooltip("En dessous, elle a soif et va boire à l'abreuvoir du poulailler (s'il y a de l'eau).")]
        [SerializeField, Range(0f, 100f)] float seuilSoif = 60f;
        [Tooltip("Secondes pour remplir sa jauge de soif de vide (0) à pleine (100) en buvant.")]
        [SerializeField, Min(0.1f)] float secondesPourBoire = 8f;
        [Tooltip("Eau retirée de l'abreuvoir pour 1 point de soif (une poule boit peu).")]
        [SerializeField, Min(0f)] float eauParPointDeSoif = 0.02f;

        [Header("Santé")]
        [Tooltip("Au-dessus de ce seuil (soif et faim), elle guérit.")]
        [SerializeField, Range(0f, 100f)] float seuilBienNourri = 50f;
        [Tooltip("Perte de santé par minute si la soif OU la faim est à 0.")]
        [SerializeField, Min(0f)] float perteSanteParMinute = 2f;
        [Tooltip("Gain de santé par minute si la soif ET la faim sont au-dessus du seuil « bien nourri ».")]
        [SerializeField, Min(0f)] float gainSanteParMinute = 0.5f;

        [Header("Évasion")]
        [Tooltip("Barrière du poulailler ouverte : chance (0 à 1), chaque fois qu'elle choisit où flâner, qu'elle aille " +
                 "s'échapper par là (0,25 = une fois sur quatre).")]
        [SerializeField, Range(0f, 1f)] float chanceEvasion = 0.25f;
        [Tooltip("Échappée : mètres autour de l'endroit où elle est sortie (ou posée) où elle erre.")]
        [SerializeField, Min(0.5f)] float rayonEchappee = 3f;
        [Tooltip("Dans les bras : position par rapport à la caméra.")]
        [SerializeField] Vector3 positionDansLesBras = new Vector3(0f, -0.35f, 0.55f);

        [Header("Errance")]
        [Tooltip("Sans poulailler : mètres autour du point de départ où elle flâne.")]
        [SerializeField, Min(0.5f)] float rayonErrance = 3f;
        [Tooltip("Mètres par seconde quand elle flâne.")]
        [SerializeField, Min(0.1f)] float vitesseErrance = 0.7f;
        [Tooltip("Pause aléatoire entre deux déplacements (secondes, min/max) : elle picore.")]
        [SerializeField] Vector2 pauseErrance = new Vector2(1f, 4f);
        [Tooltip("Pivot de la tête, baissé quand elle picore.")]
        [SerializeField] Transform tete;

        [Header("État — piloté en jeu (modifiable en Play pour tester)")]
        [Tooltip("Coché : elle commence poussin (poids de naissance, âge 0) ; décoché : adulte, à son poids max.")]
        [SerializeField] bool estNee;
        [SerializeField, Range(0f, 100f)] float soif = 80f;
        [SerializeField, Range(0f, 100f)] float faim = 80f;
        [SerializeField, Range(0f, 100f)] float sante = 100f;
        [Tooltip("Kilos.")]
        [SerializeField] float poids;
        [Tooltip("Âge en minutes.")]
        [SerializeField] float ageMinutes;
        [Tooltip("Minutes avant le prochain œuf.")]
        [SerializeField] float minutesAvantPonte;
        [SerializeField] Activite activite;

        Vector3 centreErrance;
        Vector3 destination;
        float finPause;
        // Le nid réservé pour pondre, et quand elle aura fini d'y pondre.
        Transform nid;
        float finPonte;
        // Sortie du poulailler (barrière ouverte, ou posée dehors) : elle erre autour de cet endroit.
        bool echappee;
        // Qui la tient dans ses bras (null sinon).
        Mains porteur;

        public override float Soif => soif;
        public override float Faim => faim;
        public override float Sante => sante;
        public float Poids => poids;
        public float PoidsMaxAdulte => poidsMaxAdulte;
        public float SeuilBienNourri => seuilBienNourri;
        public bool AFaim => faim < seuilFaim;
        public bool Rassasie => faim >= Rassasiee;
        public bool EstAdulte => ageMinutes >= minutesCroissance;
        bool BienNourrie => soif > seuilBienNourri && faim > seuilBienNourri;
        public float AgeMois => ageMinutes * 60f / reglages.secondesParMois;

        public string Nom => EstAdulte ? "Poule" : "Poussin";

        // Ce que montre la fiche sous son nom : où en est son prochain œuf (rien pour un poussin).
        public string Ponte
        {
            get
            {
                if (activite == Activite.Tenue) return "Dans tes bras : pose-la dans un poulailler [G]";
                if (echappee) return "Échappée : ne mange, ne boit ni ne pond plus. Attrape-la [E]";
                if (!EstAdulte) return "";
                if (!poulailler) return refusee ? "Poulailler plein : ne pond pas" : "Hors d'un poulailler : ne pond pas";
                if (activite == Activite.VersNid || activite == Activite.Pond || minutesAvantPonte <= 0f) return "Va pondre";
                int secondes = Mathf.CeilToInt(minutesAvantPonte * 60f);
                return $"Œuf dans {secondes / 60} min {secondes % 60:00}" + (BienNourrie ? "" : " (en pause : mal nourrie)");
            }
        }

        float BaisseFaimParMinute => 100f * 60f / secondesFaimPleineAVide;
        float BaisseSoifParMinute => 100f * 60f / secondesSoifPleineAVide;

        // Appelé juste après Instantiate (avant Start) pour un poussin qui vient d'éclore.
        public void PreparerNaissance() => estNee = true;

        protected override void Awake()
        {
            base.Awake();
            if (!reglages)
            {
                Debug.LogError("Ranch : la poule n'a pas de réglages (champ « Reglages » vide sur le prefab).", this);
                enabled = false;
            }
        }

        void Start()
        {
            poids = estNee ? poidsNaissance : poidsMaxAdulte;
            ageMinutes = estNee ? 0f : minutesCroissance;
            minutesAvantPonte = minutesEntrePontes;
            if (!poulailler) poulailler = Poulailler.Contenant(transform.position);
            // Poulailler plein : elle n'y est pas comptée (elle flâne là où elle est et ne pond pas).
            if (poulailler && !poulailler.Accueillir(this))
            {
                Debug.LogWarning($"Ranch : {poulailler.name} est plein ({poulailler.MaxPoules} poules au plus) : cette poule n'y entre pas.", this);
                poulailler = null;
                refusee = true;
            }
            if (poulailler) poulailler.LaisserPasser(corps);
            centreErrance = transform.position;
            destination = PointAleatoire();
            finPause = Time.time + UnityEngine.Random.Range(0f, pauseErrance.y);
            AjusterTaille();
        }

        void OnDestroy()
        {
            if (poulailler) poulailler.Quitter(this);
            if (porteur) porteur.PouleTenue = null;
        }

        // Vrai si son poulailler était plein quand elle est arrivée.
        bool refusee;

        void Update()
        {
            EvoluerAvecLeTemps(Temps.MinutesEcoulees);
            switch (activite)
            {
                case Activite.Errance: Flaner(); break;
                case Activite.VersNid: AllerAuNid(); break;
                case Activite.Pond: Pondre(); break;
                case Activite.VersMangeoire: AllerALaMangeoire(); break;
                case Activite.Mange: MangerALaMangeoire(); break;
                case Activite.VersAbreuvoir: AllerAlAbreuvoir(); break;
                case Activite.Boit: BoireAlAbreuvoir(); break;
                case Activite.VersLaBarriere: AllerALaBarriere(); break;
                case Activite.Sort: SortirParLaBarriere(); break;
                case Activite.Tenue: break;
            }
            AnimerTete();
            AjusterTaille();
        }

        void EvoluerAvecLeTemps(float minutes)
        {
            soif = Mathf.Max(0f, soif - BaisseSoifParMinute * minutes);
            faim = Mathf.Max(0f, faim - BaisseFaimParMinute * minutes);
            sante = Mathf.Clamp(sante + SanteGagnee(minutes, seuilBienNourri, perteSanteParMinute, gainSanteParMinute), 0f, 100f);
            ageMinutes += minutes;
            SuivreJauges(minutes);
            // L'œuf se fait seulement chez une poule adulte, bien nourrie, dans son poulailler.
            // Plafonné au réglage : si on raccourcit le temps entre deux œufs, elle en profite tout de suite.
            if (EstAdulte && BienNourrie && poulailler && !echappee && activite != Activite.Tenue)
                minutesAvantPonte = Mathf.Max(0f, Mathf.Min(minutesAvantPonte, minutesEntrePontes) - minutes);
        }

        // ───── Manger et boire (appelé par ce qui la nourrit : mangeoire, abreuvoir du poulailler…) ─────

        public bool Accepte(Nourriture nourriture) => nourriture && Array.IndexOf(nourrituresAcceptees, nourriture.type) >= 0;

        // Unités de cette nourriture pour regagner « points » de faim : plus elle est grosse, plus il en faut.
        public float UnitesPourPoints(Nourriture nourriture, float points) =>
            points / 100f * rationParKg * poids / Mathf.Max(0.01f, nourriture.valeurNutritive);

        // Ce qu'elle mange pendant cette frame si elle est à table (0 si elle est rassasiée).
        public float UnitesVoulues(Nourriture nourriture) =>
            Rassasie ? 0f : UnitesPourPoints(nourriture, 100f / secondesPourManger * Time.deltaTime);

        // Elle mange « unites » de nourriture : la faim remonte, le poids aussi.
        public void Manger(Nourriture nourriture, float unites)
        {
            if (unites <= 0f || !Accepte(nourriture)) return;
            faim = Mathf.Min(100f, faim + unites / UnitesPourPoints(nourriture, 1f));
            NoterRepas(nourriture, unites, reglages.NoteNourriture(nourriture));
            poids += PoidsPris(unites * nourriture.gainPoids * vitessePrisePoids, poids, poidsMaxAdulte);
        }

        // Elle boit : la soif remonte de « points ».
        public void Boire(float points) => soif = Mathf.Clamp(soif + points, 0f, 100f);

        // ───── Comportement ─────

        bool EnPause => Time.time < finPause;

        void Flaner()
        {
            // Échappée : elle erre dehors, sans manger, boire ni pondre.
            if (echappee)
            {
                Promener();
                return;
            }
            // L'œuf est prêt : elle va au nid le plus proche qui a de la place. Tous les nids pleins : elle pond
            // là où elle est. (Des nids ont de la place mais d'autres poules y vont : elle attendra son tour.)
            if (minutesAvantPonte <= 0f && poulailler)
            {
                nid = poulailler.ReserverNid(this);
                if (nid)
                {
                    activite = Activite.VersNid;
                    return;
                }
                if (poulailler.NidsPleins)
                {
                    activite = Activite.Pond;
                    finPonte = Time.time + secondesDansLeNid;
                    return;
                }
            }
            // La soif passe avant la faim : elle a soif et l'abreuvoir a de l'eau, elle y va.
            if (soif < seuilSoif && AbreuvoirUtile)
            {
                destination = PresDe(Abreuvoir.transform, 0.4f);
                activite = Activite.VersAbreuvoir;
                return;
            }
            // Elle a faim et la mangeoire a des graines qu'elle mange : elle y va.
            if (AFaim && MangeoireUtile)
            {
                destination = poulailler.Mangeoire.PlaceAuHasard();
                activite = Activite.VersMangeoire;
                return;
            }
            if (!Promener()) return;
            // Elle repart flâner : barrière ouverte, elle peut choisir d'aller voir dehors.
            if (poulailler && poulailler.BarriereOuverte && UnityEngine.Random.value < chanceEvasion)
            {
                destination = poulailler.DevantLaBarriere;
                activite = Activite.VersLaBarriere;
            }
        }

        // Une étape de flânerie : marcher vers son but, puis une pause (elle picore) et un nouveau but.
        // Vrai quand elle vient de choisir un nouveau but.
        bool Promener()
        {
            if (EnPause) return false;
            if (!Avancer(destination, vitesseErrance) && !Bloquee()) return false;
            finPause = Time.time + UnityEngine.Random.Range(pauseErrance.x, pauseErrance.y);
            destination = PointAleatoire();
            return true;
        }

        // ───── S'échapper ─────

        // Elle va devant la barrière ouverte… (refermée entre-temps : elle retourne flâner).
        void AllerALaBarriere()
        {
            if (!poulailler || !poulailler.BarriereOuverte)
            {
                RetournerFlaner();
                return;
            }
            if (Avancer(destination, vitesseErrance) || ArriveePres(0.5f))
            {
                destination = poulailler.DerriereLaBarriere;
                activite = Activite.Sort;
            }
            else if (Bloquee()) RetournerFlaner();
        }

        // … puis passe de l'autre côté : la voilà dehors.
        void SortirParLaBarriere()
        {
            if (Avancer(destination, vitesseErrance) || ArriveePres(0.4f))
            {
                echappee = true;
                centreErrance = transform.position;
                RetournerFlaner();
            }
            else if (Bloquee()) RetournerFlaner();
        }

        // Coincée tout près de son but (une autre poule, un poteau) : on considère qu'elle y est.
        bool ArriveePres(float distance)
        {
            Vector3 ecart = destination - transform.position;
            ecart.y = 0f;
            return tempsBloque > 0.4f && ecart.magnitude < distance;
        }

        // ───── Dans les bras du joueur ─────

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (activite == Activite.Tenue) return "";
            if (mains.PouleTenue) return "Tu tiens déjà une poule";
            if (mains.BeteMenee) return $"Les mains sont prises par le licol de {mains.BeteMenee.Nom}";
            if (mains.Brouette) return mains.LibererBrouette;
            if (mains.Pancarte) return "Les mains sont prises par la pancarte (remets-la sur son poteau)";
            if (mains.Inventaire.EnMain != null) return $"Range d'abord ce que tu tiens [{mains.Inventaire.Touche(mains.Inventaire.EnMain)}] pour l'attraper";
            peutAgir = true;
            return $"Attraper {(EstAdulte ? "la poule" : "le poussin")}";
        }

        public void Interagir(Mains mains)
        {
            if (poulailler) poulailler.LibererNid(this);
            nid = null;
            porteur = mains;
            mains.PouleTenue = this;
            activite = Activite.Tenue;
            corps.enabled = false;
            transform.SetParent(mains.CameraJoueur, false);
            transform.localPosition = positionDansLesBras;
            transform.localRotation = Quaternion.identity;
        }

        // Posée par terre devant le joueur. Dans un poulailler : elle y vit (le sien, ou un autre qui a de la
        // place) ; dehors : elle erre là. Retourne pourquoi on ne peut pas la poser (null : posée).
        public string Poser(Transform joueur)
        {
            Vector3 devant = joueur.position + joueur.forward * 0.8f + Vector3.up;
            Vector3 sol = Physics.Raycast(devant, Vector3.down, out RaycastHit impact, 3f, ~0, QueryTriggerInteraction.Ignore)
                ? impact.point : devant + Vector3.down;
            var ici = Poulailler.Contenant(sol);
            if (ici && ici != poulailler && !ici.Accueillir(this)) return $"Ce poulailler est plein ({ici.MaxPoules} poules au plus)";
            if (ici && ici != poulailler)
            {
                if (poulailler) poulailler.Quitter(this);
                poulailler = ici;
                poulailler.LaisserPasser(corps);
                refusee = false;
            }
            transform.SetParent(null, true);
            transform.SetPositionAndRotation(sol, Quaternion.Euler(0f, joueur.eulerAngles.y, 0f));
            corps.enabled = true;
            porteur.PouleTenue = null;
            porteur = null;
            echappee = !ici && poulailler;
            centreErrance = sol;
            finPause = Time.time + 1f;
            RetournerFlaner();
            return null;
        }

        void AllerAuNid()
        {
            Vector3 ecart = nid.position - transform.position;
            ecart.y = 0f;
            // Arrivée, ou coincée tout près (une autre poule la gêne) : elle s'installe.
            if (Avancer(nid.position, vitesseErrance) || (tempsBloque > 0.5f && ecart.magnitude < 0.6f))
            {
                activite = Activite.Pond;
                finPonte = Time.time + secondesDansLeNid;
            }
            // Bloquée loin du nid : elle le laisse à une autre et repart flâner.
            else if (Bloquee()) RetournerFlaner();
        }

        void Pondre()
        {
            if (Time.time < finPonte) return;
            if (nid) poulailler.Pondre(this, nid);
            else poulailler.PondreAuSol(transform.position);
            minutesAvantPonte = minutesEntrePontes;
            RetournerFlaner();
        }

        Mangeoire Mangeoire => poulailler ? poulailler.Mangeoire : null;
        bool MangeoireUtile => Mangeoire && Mangeoire.AGraines && Accepte(Mangeoire.Contenu.nourriture);

        void AllerALaMangeoire()
        {
            if (!MangeoireUtile)
            {
                RetournerFlaner();
                return;
            }
            Vector3 ecart = destination - transform.position;
            ecart.y = 0f;
            // Arrivée, ou coincée tout près (d'autres poules picorent déjà) : elle se met à manger.
            if (Avancer(destination, vitesseErrance * 1.3f) || (tempsBloque > 0.4f && ecart.magnitude < 0.35f)) activite = Activite.Mange;
            else if (Bloquee()) destination = Mangeoire.PlaceAuHasard();
        }

        // Elle picore jusqu'à être rassasiée (ou que la mangeoire soit vide).
        void MangerALaMangeoire()
        {
            if (!MangeoireUtile || Rassasie)
            {
                RetournerFlaner();
                return;
            }
            Regarder(Mangeoire.transform.position);
            var graines = Mangeoire.Contenu.nourriture;
            Manger(graines, Mangeoire.Retirer(UnitesVoulues(graines)));
        }

        Abreuvoir Abreuvoir => poulailler ? poulailler.Abreuvoir : null;
        bool AbreuvoirUtile => Abreuvoir && Abreuvoir.Eau > 0.01f;

        // Une place au hasard autour de cet objet, au sol.
        static Vector3 PresDe(Transform objet, float rayon)
        {
            var cercle = UnityEngine.Random.insideUnitCircle.normalized * rayon;
            return objet.position + new Vector3(cercle.x, 0f, cercle.y);
        }

        void AllerAlAbreuvoir()
        {
            if (!AbreuvoirUtile)
            {
                RetournerFlaner();
                return;
            }
            Vector3 ecart = destination - transform.position;
            ecart.y = 0f;
            // Arrivée, ou coincée tout près (d'autres poules boivent déjà) : elle se met à boire.
            if (Avancer(destination, vitesseErrance * 1.3f) || (tempsBloque > 0.4f && ecart.magnitude < 0.35f)) activite = Activite.Boit;
            else if (Bloquee()) destination = PresDe(Abreuvoir.transform, 0.4f);
        }

        // Elle boit jusqu'à ne plus avoir soif (ou que l'abreuvoir soit vide) ; l'eau bouge un peu.
        void BoireAlAbreuvoir()
        {
            if (!AbreuvoirUtile || soif >= Rassasiee)
            {
                RetournerFlaner();
                return;
            }
            Regarder(Abreuvoir.transform.position);
            float points = 100f / secondesPourBoire * Time.deltaTime;
            Boire(eauParPointDeSoif > 0f ? Abreuvoir.Retirer(points * eauParPointDeSoif) / eauParPointDeSoif : points);
            Abreuvoir.Agiter(0.15f * Time.deltaTime);
        }

        void RetournerFlaner()
        {
            if (poulailler) poulailler.LibererNid(this);
            nid = null;
            activite = Activite.Errance;
            destination = PointAleatoire();
        }

        // Dans son poulailler ; échappée, autour de l'endroit où elle est sortie (jamais dans un enclos : elle ne
        // revient pas seule) ; sans poulailler, autour de son point de départ.
        Vector3 PointAleatoire()
        {
            if (poulailler && !echappee) return poulailler.PointAleatoire();
            float rayon = echappee ? rayonEchappee : rayonErrance;
            for (int essai = 0; essai < 6; essai++)
            {
                var cercle = UnityEngine.Random.insideUnitCircle * rayon;
                Vector3 point = centreErrance + new Vector3(cercle.x, 0f, cercle.y);
                if (!echappee || !Poulailler.Contenant(point)) return point;
            }
            return transform.position;
        }

        // À l'arrêt, elle picore : la tête plonge par petits coups.
        void AnimerTete()
        {
            if (!tete) return;
            // À l'arrêt elle picore de temps en temps ; à la mangeoire, sans arrêt et plus vite.
            // En buvant : elle plonge le bec puis relève la tête pour avaler, plus lentement.
            float vitesse = activite == Activite.Mange ? 3f : activite == Activite.Boit ? 1.2f : 1.5f;
            float rythme = Mathf.Repeat(Time.time * vitesse + GetInstanceID() * 0.37f, 1f);
            bool picore = (activite == Activite.Errance && EnPause && rythme < 0.25f) || (activite == Activite.Mange && rythme < 0.45f)
                          || (activite == Activite.Boit && rythme < 0.5f);
            Quaternion cible = Quaternion.Euler(picore ? AngleTeteBaissee : 0f, 0f, 0f);
            tete.localRotation = Quaternion.RotateTowards(tete.localRotation, cible, 900f * Time.deltaTime);
        }

        // La taille suit le poids : de « tailleNaissance » au poids de naissance jusqu'à la taille du prefab au
        // poids max. Racine carrée : le poussin grandit vite au début, on le voit profiter.
        void AjusterTaille()
        {
            float croissance = Mathf.Clamp01((poids - poidsNaissance) / Mathf.Max(0.001f, poidsMaxAdulte - poidsNaissance));
            transform.localScale = Vector3.one * Mathf.Lerp(tailleNaissance, 1f, Mathf.Sqrt(croissance));
        }
    }
}
