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
    public class Poule : Animal, IInteractif, IObjetInventaire
    {
        const float AngleTeteBaissee = 70f;

        enum Activite { Errance, VersNid, Pond, VersMangeoire, Mange, VersAbreuvoir, Boit, VersLaBarriere, Sort, Tenue, Transportee }

        [Tooltip("Pour la note de la nourriture (qualité d'élevage) et la durée d'un mois (âge).")]
        [SerializeField] ReglagesRanch reglages;
        [Tooltip("Son poulailler. Vide : celui dans lequel elle est posée au lancement.")]
        [SerializeField] Poulailler poulailler;

        [Header("Prix")]
        [Tooltip("Prix d'une poule adulte au marché aux bêtes (€).")]
        [SerializeField, Min(0)] int prixAchat = 40;
        public int PrixAchat => prixAchat;

        [Header("Croissance")]
        [Tooltip("Poids (kg) d'un poussin qui vient d'éclore.")]
        [SerializeField, Min(0.001f)] float poidsNaissance = 0.04f;
        [Tooltip("Poids (kg) que la poule adulte approche sans le dépasser : la prise de poids ralentit à mesure qu'elle s'en rapproche.")]
        [SerializeField, Min(0.001f)] float poidsMaxAdulte = 2.5f;
        [Tooltip("Multiplie le poids pris en mangeant (le « gain de poids » de la nourriture, en kg par unité). 2 = grossit deux fois plus vite.")]
        [SerializeField, Min(0f)] float vitessePrisePoids = 0.05f;
        [Tooltip("Âge (minutes) auquel le poussin devient une poule.")]
        [SerializeField, Min(0f)] float minutesCroissance = 20f;
        [Tooltip("Taille du poussin qui vient d'éclore, par rapport à la poule adulte (0,4 = 40 %). Elle grandit avec son âge, jusqu'à minutesCroissance.")]
        [SerializeField, Range(0.05f, 1f)] float tailleNaissance = 0.4f;

        [Header("Ponte")]
        [Tooltip("Minutes entre deux œufs (le temps qu'elle met à faire un œuf). Le compte n'avance que si elle est adulte, " +
                 "bien nourrie (soif et faim au-dessus du seuil « bien nourri ») et dans un poulailler.")]
        [SerializeField, Min(0.1f)] float minutesEntrePontes = 3f;
        [Tooltip("Tous les nids sont pleins : minutes entre deux œufs qu'elle pond PAR TERRE (0 = comme d'habitude, " +
                 "« Minutes Entre Pontes »). Plus long : un joueur qui oublie de ramasser perd moins d'œufs au sol.")]
        [SerializeField, Min(0f)] float minutesEntrePontesAuSol = 0f;
        [Tooltip("Tous les nids sont pleins : coché, elle pond par terre ; décoché, elle ne pond plus (son œuf attend qu'un nid se libère).")]
        [SerializeField] bool pondParTerre = true;
        [Tooltip("Secondes passées à pondre (dans le nid, ou par terre si tous les nids sont pleins).")]
        [SerializeField, Min(0f)] float secondesDansLeNid = 3f;

        [Header("Faim")]
        [Tooltip("Secondes pour que la jauge de faim passe de pleine (100) à vide.")]
        [SerializeField, Min(1f)] float secondesFaimPleineAVide = 120f;
        [Tooltip("Ce que consomme une poule adulte, en kg par minute, en moyenne : 1 = 1 kg par minute, 0,3 = 300 g par minute. " +
                 "Elle mange seulement quand elle a faim, et ce qu'elle prend remplit exactement la faim perdue. " +
                 "Un poussin, plus léger, consomme moins (proportionnel à son poids).")]
        [SerializeField, Min(0.001f)] float kgParMinute = 0.25f;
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
        [Tooltip("Santé perdue d'un coup, à chaque palier, quand la soif ou la faim est à 0 (elle rougit, chancelle et crie).")]
        [SerializeField, Min(0f)] float perteSante = 5f;
        [Tooltip("Secondes entre deux pertes de santé si la soif OU la faim est à 0.")]
        [SerializeField, Min(1f)] float secondesPerteUneJaugeVide = 60f;
        [Tooltip("Secondes entre deux pertes de santé si la soif ET la faim sont à 0.")]
        [SerializeField, Min(1f)] float secondesPerteDeuxJaugesVides = 30f;
        [Tooltip("Gain de santé par minute si la soif ET la faim sont au-dessus du seuil « bien nourri ».")]
        [SerializeField, Min(0f)] float gainSanteParMinute = 0.5f;

        [Header("Évasion")]
        [Tooltip("Barrière du poulailler ouverte : chance (0 à 1), chaque fois qu'elle choisit où flâner, qu'elle aille " +
                 "s'échapper par là (0,25 = une fois sur quatre).")]
        [SerializeField, Range(0f, 1f)] float chanceEvasion = 0.25f;
        [Tooltip("Échappée : mètres autour de l'endroit où elle est sortie (ou posée) où elle erre.")]
        [SerializeField, Min(0.5f)] float rayonEchappee = 3f;
        [Tooltip("Dans les bras : position par rapport à la caméra.")]
        [SerializeField] Vector3 positionDansLesBras = new Vector3(0f, -0.6f, 0.3f);   // contre la poitrine (le corps du joueur est visible)

        [Header("Errance")]
        [Tooltip("Sans poulailler : mètres autour du point de départ où elle flâne.")]
        [SerializeField, Min(0.5f)] float rayonErrance = 3f;
        [Tooltip("Mètres par seconde quand elle flâne.")]
        [SerializeField, Min(0.1f)] float vitesseErrance = 0.7f;
        [Tooltip("Pause aléatoire entre deux déplacements (secondes, min/max) : elle picore.")]
        [SerializeField] Vector2 pauseErrance = new Vector2(1f, 4f);
        [Tooltip("Pivot de la tête, baissé quand elle picore.")]
        [SerializeField] Transform tete;
        [Tooltip("Hauteur (m) de la plus haute marche qu'elle enjambe en marchant : bas, elle ne grimpe pas sur " +
                 "l'abreuvoir, la mangeoire ou le coffre.")]
        [SerializeField, Min(0f)] float marcheMax = 0.04f;
        [Tooltip("Mètres entre elle et le bord de l'abreuvoir ou de la mangeoire quand elle y boit ou mange.")]
        [SerializeField, Min(0f)] float distanceAuBord = 0.12f;
        [Tooltip("Portée du bec devant elle quand elle picore dans un bac (m, à l'échelle 1) : la distance entre son pivot " +
                 "et son bec, tête baissée (celle du modèle animé). Elle se place à cette distance du point à picorer.")]
        [SerializeField, Min(0f)] float porteeBec = 0.36f;
        [Tooltip("De combien son bec dépasse le bord du bac, au-dessus des graines ou de l'eau (m, à l'échelle 1).")]
        [SerializeField, Min(0f)] float enfoncementBec = 0.07f;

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
        protected override float SeuilEtat => seuilBienNourri;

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

        // Les nids sont tous pleins : son prochain œuf sera pondu par terre, avec son propre délai (s'il est réglé).
        float IntervallePonte => poulailler && poulailler.NidsPleins && minutesEntrePontesAuSol > 0f ? minutesEntrePontesAuSol : minutesEntrePontes;

        float BaisseFaimParMinute => 100f * 60f / secondesFaimPleineAVide;
        float BaisseSoifParMinute => 100f * 60f / secondesSoifPleineAVide;

        // Appelé juste après Instantiate (avant Start) pour un poussin qui vient d'éclore.
        public void PreparerNaissance() => estNee = true;

        // ───── Sauvegarde ─────

        public static System.Collections.Generic.IReadOnlyList<Poule> Toutes => toutes;

        // Recréée depuis une sauvegarde : Start ne remet pas l'âge, le poids ni la ponte de départ.
        bool restauree;

        // Son état à sauver. Dans les bras ou dans un véhicule : elle est sauvée dans son poulailler (au hasard dans l'enclos) ; sans
        // poulailler (tout juste achetée), devant le joueur qui la tient.
        public PouleSauvee Sauver()
        {
            Vector3 position = transform.position;
            bool dehors = echappee;
            if (activite == Activite.Tenue || activite == Activite.Transportee)
            {
                if (poulailler)
                {
                    position = poulailler.PointAleatoire();
                    dehors = false;
                }
                else if (porteur) position = porteur.Joueur.transform.position + porteur.Joueur.transform.forward * 0.8f;
            }
            var sauvee = new PouleSauvee
            {
                poulailler = poulailler ? poulailler.name : "", position = position, rotationY = transform.eulerAngles.y,
                soif = soif, faim = faim, sante = sante, poids = poids, ageMinutes = ageMinutes, minutesAvantPonte = minutesAvantPonte,
                echappee = dehors,
            };
            // (2026-12-08) dans une case du coffre d'un véhicule : le coffre et sa case (au chargement, elle y retourne ; coffre introuvable :
            // dans son poulailler, comme avant)
            var coffre = DansLeCoffre;
            int caseCoffre = coffre ? coffre.CaseDe(this) : -1;
            if (caseCoffre >= 0)
            {
                sauvee.coffre = Sauvegarde.CheminDe(coffre.transform);
                sauvee.positionCoffre = coffre.transform.position;
                sauvee.caseCoffre = caseCoffre;
            }
            return sauvee;
        }

        // Appelé juste après Instantiate (avant Start) pour une poule recréée depuis une sauvegarde.
        public void PreparerRestauration(PouleSauvee sauvee, Poulailler sonPoulailler)
        {
            restauree = true;
            poulailler = sonPoulailler;
            echappee = sauvee.echappee && sonPoulailler;
            soif = sauvee.soif;
            faim = sauvee.faim;
            sante = sauvee.sante;
            poids = sauvee.poids;
            ageMinutes = sauvee.ageMinutes;
            minutesAvantPonte = sauvee.minutesAvantPonte;
        }

        protected override void Awake()
        {
            base.Awake();
            if (!reglages)
            {
                Debug.LogError("Ranch : la poule n'a pas de réglages (champ « Reglages » vide sur le prefab).", this);
                enabled = false;
            }
            corps.stepOffset = Mathf.Min(marcheMax, corps.height * 0.5f);
            toutes.Add(this);
        }

        void Start()
        {
            if (!restauree)
            {
                poids = estNee ? poidsNaissance : poidsMaxAdulte;
                ageMinutes = estNee ? 0f : minutesCroissance;
                minutesAvantPonte = minutesEntrePontes;
            }
            // Prise dans les bras dès sa création (achetée en boutique) : elle n'est dans aucun poulailler tant qu'on ne l'y a pas posée
            // (la pose s'en occupe), même si elle apparaît dans une zone de poulailler.
            // (rangée dans le coffre d'un véhicule dès sa création, au chargement : elle n'est pas dans son poulailler)
            if (activite != Activite.Tenue && activite != Activite.Transportee)
            {
                if (!poulailler) poulailler = Poulailler.Contenant(transform.position);
                // Poulailler plein : elle n'y est pas comptée (elle flâne là où elle est et ne pond pas).
                // (échappée, recréée depuis une sauvegarde : elle garde son poulailler sans y tenir de place)
                if (poulailler && !echappee && !poulailler.Accueillir(this))
                {
                    Debug.LogWarning($"Ranch : {poulailler.name} est plein ({poulailler.MaxPoules} poules au plus) : cette poule n'y entre pas.", this);
                    poulailler = null;
                    refusee = true;
                }
                if (poulailler) poulailler.LaisserPasser(corps);
            }
            centreErrance = transform.position;
            destination = PointAleatoire();
            finPause = Time.time + UnityEngine.Random.Range(0f, pauseErrance.y);
            AjusterTaille();
        }

        void OnDestroy()
        {
            toutes.Remove(this);
            if (poulailler) poulailler.Quitter(this);
            if (porteur) porteur.PouleTenue = null;
            // (« ?. » ne voit pas un véhicule détruit : c'est un MonoBehaviour, on le teste comme objet Unity.)
            if (vehicule is UnityEngine.Object v && v) vehicule.RetirerPoule(this);
        }

        // Vrai si son poulailler était plein quand elle est arrivée.
        bool refusee;

        // ───── Sur un pick-up (2026-11-17, Benjamin : « elle traverse le pick-up et elle tombe ») ─────
        // Une poule LIBRE qui se trouve sur un véhicule à benne (posée, sautée, arrivée on ne sait comment) y passe d'office à sa place,
        // figée : libre, elle flânait sur la tôle et le véhicule lui passait à travers en roulant.
        float prochainControleBenne;

        void MonterSiSurUnPickUp()
        {
            if (activite == Activite.Tenue || activite == Activite.Transportee || Time.time < prochainControleBenne) return;
            prochainControleBenne = Time.time + 0.2f;
            Vector3 haut = transform.position + Vector3.up * 0.4f;
            if (!Physics.Raycast(haut, Vector3.down, out RaycastHit sous, 1.5f, ~0, QueryTriggerInteraction.Ignore)) return;
            if (sous.collider == corps) return;
            var benne = BennePoules.De(sous.collider);
            if (!benne) return;
            Noter($"libre sur le pick-up (sur « {sous.collider.name} », activité {activite}) : mise d'office dans la benne");
            if (!benne.Accueillir(this, "libre sur le pick-up"))
            {
                // benne pleine : elle descend à côté
                transform.position = sous.collider.bounds.ClosestPoint(transform.position + transform.forward * 3f) + transform.forward;
            }
        }

        // Journal (éditeur) : Logs/Tests/poule.txt, ce que font les poules autour des véhicules.
        [Header("Debug")]
        [Tooltip("Coché : le journal des poules (console + Logs/Tests/poule.txt) est écrit, avec le suivi chaque seconde près des " +
                 "véhicules. Décoché : aucun journal, aucun travail.")]
        [SerializeField] bool journalDebug = false;
        static System.IO.StreamWriter journalPoule;
        // Vrai dès qu'une poule a le journal coché : Noter (statique, appelée aussi par la benne) ne fait rien sinon.
        static bool journalActif;
        float prochainSuivi;

        void OnEnable()
        {
            if (journalDebug) journalActif = true;
        }

        public static void Noter(string ligne)
        {
            if (!journalActif) return;
            Debug.Log($"Ranch : poule : {ligne}");
#if UNITY_EDITOR
            try
            {
                if (journalPoule == null)
                {
                    System.IO.Directory.CreateDirectory("Logs/Tests");
                    journalPoule = new System.IO.StreamWriter("Logs/Tests/poule.txt", false) { AutoFlush = true };
                    UnityEditor.EditorApplication.playModeStateChanged += e =>
                    {
                        if (e == UnityEditor.PlayModeStateChange.ExitingPlayMode) { journalPoule?.Dispose(); journalPoule = null; }
                    };
                }
                journalPoule.WriteLine($"{Time.time,7:0.0}s {ligne}");
            }
            catch (System.Exception) { }
#endif
        }

        void SuivreDansLeJournal()
        {
#if UNITY_EDITOR
            if (!journalDebug) return;
            journalActif = true;
            if (Time.time < prochainSuivi) return;
            prochainSuivi = Time.time + 1f;
            if (activite == Activite.Transportee)
            {
                Noter($"{name} transportée : parent « {(transform.parent ? transform.parent.name : "aucun")} », locale {transform.localPosition:F2}, monde {transform.position:F2}");
                return;
            }
            // libre près d'un véhicule : où elle est par rapport à lui
            foreach (var v in FindObjectsByType<Vehicule>(FindObjectsSortMode.None))
            {
                if ((v.transform.position - transform.position).sqrMagnitude > 16f) continue;
                Noter($"{name} libre ({activite}, tenue : {(porteur ? "oui" : "non")}) à {(v.transform.InverseTransformPoint(transform.position)):F2} dans le repère de « {v.name} »");
                break;
            }
#endif
        }

        void Update()
        {
            MonterSiSurUnPickUp();
            SuivreDansLeJournal();
            // Dans un véhicule, tout est figé (jauges, santé) : le trajet ne la pénalise pas.
            if (activite != Activite.Transportee) EvoluerAvecLeTemps(Temps.MinutesEcoulees);
            // Perchée sur un abreuvoir, une mangeoire, un coffre ou une autre bête : elle redescend d'abord.
            // Tenue ou transportée : le test est remis à zéro, il se refait dès l'image où on la pose (comme avant).
            if (activite == Activite.Tenue || activite == Activite.Transportee) prochainControleSupport = 0f;
            if (activite != Activite.Tenue && activite != Activite.Transportee && Redescendre())
            {
                AnimerTete();
                AjusterTaille();
                return;
            }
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
                case Activite.Transportee: break;
            }
            AnimerTete();
            AjusterTaille();
        }

        void EvoluerAvecLeTemps(float minutes)
        {
            soif = Mathf.Max(0f, soif - BaisseSoifParMinute * minutes);
            faim = Mathf.Max(0f, faim - BaisseFaimParMinute * minutes);
            sante = Mathf.Clamp(sante + SanteGagnee(minutes, seuilBienNourri, gainSanteParMinute,
                perteSante, secondesPerteUneJaugeVide, secondesPerteDeuxJaugesVides), 0f, 100f);
            ageMinutes += minutes;
            SuivreJauges(minutes);
            // L'œuf se fait seulement chez une poule adulte, bien nourrie, dans son poulailler.
            // Plafonné au réglage : si on raccourcit le temps entre deux œufs, elle en profite tout de suite.
            if (EstAdulte && BienNourrie && poulailler && !echappee && activite != Activite.Tenue)
                minutesAvantPonte = Mathf.Max(0f, Mathf.Min(minutesAvantPonte, IntervallePonte) - minutes);
        }

        // ───── Manger et boire (appelé par ce qui la nourrit : mangeoire, abreuvoir du poulailler…) ─────

        public bool Accepte(Nourriture nourriture) => nourriture && Array.IndexOf(nourrituresAcceptees, nourriture.type) >= 0;

        // Kg à manger pour regagner « points » de faim. En une minute la faim baisse de BaisseFaimParMinute et il faut
        // alors kgParMinute (à son poids adulte, moins si elle est plus légère) : en moyenne elle consomme kgParMinute.
        // Quelle que soit la nourriture.
        public float UnitesPourPoints(float points) =>
            points / BaisseFaimParMinute * kgParMinute * poids / Mathf.Max(0.001f, poidsMaxAdulte);

        // Ce qu'elle mange pendant cette frame si elle est à table (0 si elle est rassasiée).
        public float UnitesVoulues(Nourriture nourriture) =>
            Rassasie ? 0f : UnitesPourPoints(100f / secondesPourManger * Time.deltaTime);

        // Elle mange « unites » kg de nourriture : la faim remonte, le poids aussi.
        public void Manger(Nourriture nourriture, float unites)
        {
            if (unites <= 0f || !Accepte(nourriture)) return;
            faim = Mathf.Min(100f, faim + unites / UnitesPourPoints(1f));
            NoterRepas(nourriture, unites, reglages.NoteNourriture(nourriture));
            poids += PoidsPris(unites * nourriture.gainPoids * vitessePrisePoids, poids, poidsMaxAdulte);
        }

        // Elle boit : la soif remonte de « points ».
        public void Boire(float points) => soif = Mathf.Clamp(soif + points, 0f, 100f);

        // ───── Comportement ─────

        bool EnPause => Time.time < finPause;

        // Lu par PouleAnimation (le modèle animé choisit ses clips là-dessus). Pendant une pause de flânerie, une fois sur
        // deux elle picore (tirage fait au début de la pause) ; sinon elle regarde autour d'elle.
        bool picoreEnPause;
        public bool EstTenue => activite == Activite.Tenue;
        // Dans un véhicule (benne du pick-up, remorque) : elle ne bouge pas, ses jauges sont figées.
        public bool EstTransportee => activite == Activite.Transportee;
        public bool EnTrainDeManger => activite == Activite.Mange || activite == Activite.Boit
                                       || (activite == Activite.Errance && EnPause && picoreEnPause);
        // Le point où son bec doit arriver pour picorer dans cet objet : le plus proche d'elle, un peu enfoncé au-dessus de ce
        // qu'il contient. Mangeoire : la surface des graines, juste sous le rebord. Abreuvoir siphoïde : l'eau de la coupelle
        // (sinon le haut de son emprise). La logique est celle de Animal.PointDeBouche, avec la portée du bec de la poule.
        Vector3 PointDeBec(Transform objet, bool eau)
        {
            Bounds emprise = EmpriseRepas(objet, eau, out float hauteur);
            return PointDeBouche(emprise, transform.position, enfoncementBec * transform.lossyScale.x, hauteur);
        }

        // L'emprise de ce qu'elle picore (la coupelle d'un abreuvoir siphoïde, sinon tout l'objet) et la hauteur de sa surface.
        static Bounds EmpriseRepas(Transform objet, bool eau, out float hauteur)
        {
            Bounds emprise = Emprise(objet);
            hauteur = emprise.max.y - 0.03f;
            if (eau)
            {
                var coupelle = objet.Find("Coupelle");
                var rendu = coupelle ? coupelle.GetComponent<Renderer>() : null;
                if (rendu)
                {
                    emprise = rendu.bounds;
                    hauteur = emprise.max.y - 0.01f;
                }
            }
            return emprise;
        }

        // Les poules qui existent : pour ne pas se mettre à la même place qu'une autre.
        static readonly System.Collections.Generic.List<Poule> toutes = new System.Collections.Generic.List<Poule>();

        // Hauteur (m, au-dessus du sol) du point qu'elle picore ; 0 quand elle picore le sol. Lue par PouleAnimation : le
        // modèle animé mélange le geste du sol et celui du bac selon cette hauteur.
        // Recalculée 5 fois par seconde au plus (lue à chaque image par PouleAnimation : l'emprise du bac coûte cher à mesurer).
        public float HauteurRepas
        {
            get
            {
                bool mange = activite == Activite.Mange && mangeoire, boit = activite == Activite.Boit && abreuvoir;
                if (!mange && !boit)
                {
                    hauteurRepas = 0f;
                    prochainCalculHauteur = 0f;
                    return 0f;
                }
                if (Time.time >= prochainCalculHauteur)
                {
                    prochainCalculHauteur = Time.time + 0.2f;
                    var bac = mange ? mangeoire.transform : abreuvoir.transform;
                    hauteurRepas = Mathf.Max(0f, PointDeBec(bac, boit).y - transform.position.y);
                }
                return hauteurRepas;
            }
        }
        float hauteurRepas, prochainCalculHauteur;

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
                if (poulailler.NidsPleins && pondParTerre)
                {
                    activite = Activite.Pond;
                    finPonte = Time.time + secondesDansLeNid;
                    return;
                }
            }
            // La soif passe avant la faim : elle a soif et un abreuvoir a de l'eau, elle va au plus proche.
            if (soif < seuilSoif && poulailler && (abreuvoir = poulailler.AbreuvoirUtile(transform.position)))
            {
                destination = PlaceAuBord(abreuvoir.transform, true);
                activite = Activite.VersAbreuvoir;
                return;
            }
            // Elle a faim et une mangeoire a des graines qu'elle mange : elle va à la plus proche.
            if (AFaim && poulailler && (mangeoire = poulailler.MangeoireUtile(transform.position, Accepte)))
            {
                destination = PlaceAuBord(mangeoire.transform, false);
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
            picoreEnPause = UnityEngine.Random.value < 0.5f;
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
                // Dehors : elle ne tient plus de place dans le poulailler (le joueur peut y faire éclore un œuf).
                if (poulailler) poulailler.Quitter(this);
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

        // ───── Dans une case du coffre d'un véhicule (2026-12-08, Benjamin : « les poules ne prennent pas la place des slots, on peut en
        // mettre autant qu'on veut ; reprends le système des slots : on la met dans le slot et après elle va dans le coffre ») ─────
        // Elle est un objet de rangement (IObjetInventaire) : dans le menu du coffre, la poule tenue est dans la case « dans les mains » ;
        // glissée dans une case, elle y prend la place d'un objet et le coffre la pose dans la benne (CoffreVehicule). Jamais dans la
        // barre d'inventaire ni dans un rangement qui n'est pas le coffre d'un véhicule (MenuStockage).
        public TypeObjet Type => TypeObjet.Poule;
        public int Niveau => 0;
        // (sortie du coffre : dans les bras)
        public void Sortir(Mains mains) => Interagir(mains);
        // Rien : c'est le coffre qui la pose à sa place (MonterDans).
        public void Ranger() { }

        // Pourquoi ces mains ne peuvent pas la prendre (null : elles peuvent).
        public static string MainsPrises(Mains mains)
        {
            if (!mains) return "";
            if (mains.PouleTenue) return "Tu tiens déjà une poule";
            if (mains.Porte) return "Les mains sont prises";
            if (mains.BeteMenee) return $"Les mains sont prises par le licol de {mains.BeteMenee.Nom}";
            if (mains.Brouette) return mains.LibererBrouette;
            if (mains.Pancarte) return "Les mains sont prises par la pancarte (remets-la sur son poteau)";
            if (mains.Inventaire.EnMain != null) return $"Range d'abord ce que tu tiens [{mains.Inventaire.Touche(mains.Inventaire.EnMain)}] pour l'attraper";
            return null;
        }

        // Dans un véhicule (le coffre d'un véhicule, la remorque) : elle tient sur sa place, immobile ; l'attraper la rend aux bras du joueur.
        ITransportePoules vehicule;

        // Le coffre de véhicule où elle est rangée (null : aucun).
        public CoffreVehicule DansLeCoffre => vehicule is CoffreVehicule c && c ? c : null;

        public void MonterDans(ITransportePoules transporteur, Transform place, Vector3 positionLocale)
        {
            if (porteur) porteur.PouleTenue = null;
            porteur = null;
            vehicule = transporteur;
            activite = Activite.Transportee;
            corps.enabled = false;
            transform.SetParent(place, false);
            transform.localPosition = positionLocale;
            transform.localRotation = Quaternion.identity;
            // Le corps reste actif (on peut la viser pour la reprendre), sans gêner le pick-up : aucun de ses morceaux ne la touche
            // (avant : seulement le « Corps », et les ridelles la poussaient).
            corps.enabled = true;
            collidersIgnores = transporteur is CoffreVehicule coffre ? coffre.CollidersDuVehicule
                : transporteur.CorpsDuVehicule ? new[] { transporteur.CorpsDuVehicule } : new Collider[0];
            foreach (var c in collidersIgnores) if (c) Physics.IgnoreCollision(corps, c, true);
        }

        Collider[] collidersIgnores;

        public void Interagir(Mains mains)
        {
            if (vehicule != null)
            {
                if (collidersIgnores != null)
                    foreach (var c in collidersIgnores) if (c) Physics.IgnoreCollision(corps, c, false);
                collidersIgnores = null;
                // (Le véhicule a pu être détruit : un MonoBehaviour détruit n'est pas null pour l'interface.)
                if (vehicule is UnityEngine.Object v && v) vehicule.RetirerPoule(this);
                vehicule = null;
            }
            // Attrapée : elle ne tient plus de place dans son poulailler (elle la reprend en y étant reposée).
            if (poulailler) { poulailler.LibererNid(this); poulailler.Quitter(this); }
            nid = null;
            porteur = mains;
            mains.PouleTenue = this;
            activite = Activite.Tenue;
            corps.enabled = false;
            transform.SetParent(mains.PointDeTenue, false);   // le corps la rapproche si les mains ne l'atteignent pas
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
            // Lâchée sur un pick-up : à sa place dans la benne (posée libre, elle flânait et tombait en roulant).
            var benne = impact.collider ? BennePoules.De(impact.collider) : null;
            Noter($"posée par le joueur sur « {(impact.collider ? impact.collider.name : "rien")} » à {sol:F2}{(benne ? " → benne" : "")}");
            if (benne) return benne.Recevoir(porteur) ? null : "La benne est pleine";
            var ici = Poulailler.Contenant(sol);
            if (ici && !ici.Accueillir(this)) return $"Ce poulailler est plein ({ici.MaxPoules} poules au plus)";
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

        // Déplacée avec son poulailler (le PC le pose ailleurs).
        public void Teleporter(Vector3 position, Quaternion rotation)
        {
            bool actif = corps.enabled;
            corps.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            corps.enabled = actif;
            centreErrance = position;
            destination = position;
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
            minutesAvantPonte = IntervallePonte;
            RetournerFlaner();
        }

        // La mangeoire et l'abreuvoir où elle va (choisis quand la faim ou la soif la prend).
        Mangeoire mangeoire;
        Abreuvoir abreuvoir;
        bool MangeoireUtile => mangeoire &&mangeoire.AGraines && Accepte(mangeoire.Contenu.nourriture);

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
            // Précision de 4 cm : son bec doit tomber sur les graines (à 15 cm près, il s'arrêtait au bord).
            if (Avancer(destination, vitesseErrance * 1.3f, 0.04f) || (tempsBloque > 0.4f && ecart.magnitude < 0.35f))
                activite = Activite.Mange;
            else if (Bloquee()) destination = PlaceAuBord(mangeoire.transform, false);
        }

        // Elle picore jusqu'à être rassasiée (ou que la mangeoire soit vide).
        void MangerALaMangeoire()
        {
            if (!MangeoireUtile || Rassasie)
            {
                RetournerFlaner();
                return;
            }
            Regarder(PointDeBec(mangeoire.transform, false));
            var graines = mangeoire.Contenu.nourriture;
            Manger(graines, mangeoire.Retirer(UnitesVoulues(graines)));
        }

        bool AbreuvoirUtile => abreuvoir && abreuvoir.EauABoire > 0.01f;

        // Une place au sol au bord de cet objet (abreuvoir, mangeoire), jamais dessus, où son bec tombe sur la nourriture :
        // une place libre du pourtour (24 places régulières, tournées au hasard à chaque fois), dans l'enclos, pas sur un
        // autre objet, et pas déjà prise par une autre poule (qui y va ou y mange) ; la plus proche d'elle. Si toutes sont
        // prises, la moins proche des autres (elles se serrent, mais ne se superposent pas).
        Vector3 PlaceAuBord(Transform objet, bool eau)
        {
            Bounds emprise = EmpriseRepas(objet, eau, out _);
            float echelle = transform.lossyScale.x;
            // À la portée de son bec moins ce dont il dépasse le bord : le bec arrive au-dessus de la nourriture (au moins
            // « distanceAuBord » entre elle et le bord, pour ne pas monter dessus).
            float ecart = Mathf.Max(RayonCorps + distanceAuBord, (porteeBec - enfoncementBec) * echelle);
            float espace = LargeurPoule * echelle;
            Vector3 sol = new Vector3(0f, objet.position.y, 0f);
            Vector3 demi = emprise.extents;

            const int NombrePlaces = 24;
            float depart = UnityEngine.Random.value * Mathf.PI * 2f / NombrePlaces;
            bool libreTrouvee = false, secoursTrouvee = false;
            Vector3 meilleureLibre = emprise.center, meilleureSecours = emprise.center;
            float distanceLibre = float.MaxValue, ecartSecours = -1f;
            for (int i = 0; i < NombrePlaces; i++)
            {
                float angle = depart + i * Mathf.PI * 2f / NombrePlaces;
                float cx = Mathf.Cos(angle), cz = Mathf.Sin(angle);
                // Le point du pourtour dans cette direction depuis le centre, et la normale (vers l'extérieur) de la face touchée.
                float tx = Mathf.Abs(cx) < 0.0001f ? float.MaxValue : demi.x / Mathf.Abs(cx);
                float tz = Mathf.Abs(cz) < 0.0001f ? float.MaxValue : demi.z / Mathf.Abs(cz);
                Vector3 normale = tx < tz ? new Vector3(Mathf.Sign(cx), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(cz));
                float t = Mathf.Min(tx, tz);
                Vector3 place = new Vector3(emprise.center.x + cx * t, 0f, emprise.center.z + cz * t) + normale * ecart + sol;
                if (poulailler && !poulailler.Contient(place, RayonCorps)) continue;
                if (!PlaceLibre(place)) continue;

                float libre = DistanceAuxPlacesPrises(place, eau);
                Vector3 enChemin = place - transform.position;
                enChemin.y = 0f;
                float distance = enChemin.magnitude;
                if (libre >= espace)
                {
                    if (distance < distanceLibre) { distanceLibre = distance; meilleureLibre = place; libreTrouvee = true; }
                }
                else if (libre > ecartSecours) { ecartSecours = libre; meilleureSecours = place; secoursTrouvee = true; }
            }
            if (libreTrouvee) return meilleureLibre;
            return secoursTrouvee ? meilleureSecours : emprise.center + sol;
        }

        // Largeur d'une poule adulte (m, à l'échelle 1) : deux poules à un bac sont à au moins cet écart.
        const float LargeurPoule = 0.34f;

        // Distance de cette place à la place la plus proche déjà prise par une autre poule du même bac (qui y va ou qui y
        // mange) ; très grande s'il n'y en a pas.
        float DistanceAuxPlacesPrises(Vector3 place, bool eau)
        {
            float plusProche = float.MaxValue;
            foreach (var autre in toutes)
            {
                if (!autre || autre == this) continue;
                Vector3 sa;
                if (!eau && mangeoire && autre.mangeoire == mangeoire)
                {
                    if (autre.activite == Activite.VersMangeoire) sa = autre.destination;
                    else if (autre.activite == Activite.Mange) sa = autre.transform.position;
                    else continue;
                }
                else if (eau && abreuvoir && autre.abreuvoir == abreuvoir)
                {
                    if (autre.activite == Activite.VersAbreuvoir) sa = autre.destination;
                    else if (autre.activite == Activite.Boit) sa = autre.transform.position;
                    else continue;
                }
                else continue;
                Vector3 ecart = sa - place;
                ecart.y = 0f;
                plusProche = Mathf.Min(plusProche, ecart.magnitude);
            }
            return plusProche;
        }

        // Tampon réutilisé par Emprise (pas de tableau alloué à chaque mesure).
        static readonly System.Collections.Generic.List<Collider> collidersEmprise = new System.Collections.Generic.List<Collider>();

        // L'emprise au sol de l'objet : ses colliders solides (sinon sa position).
        static Bounds Emprise(Transform objet)
        {
            var emprise = new Bounds(objet.position, Vector3.zero);
            bool premiere = true;
            objet.GetComponentsInChildren(false, collidersEmprise);
            foreach (var collider in collidersEmprise)
            {
                if (collider.isTrigger || !collider.enabled) continue;
                if (premiere) emprise = collider.bounds;
                else emprise.Encapsulate(collider.bounds);
                premiere = false;
            }
            return emprise;
        }

        float RayonCorps => corps.radius * transform.lossyScale.x;

        // Tampon commun de PlaceLibre : pas de tableau alloué à chaque test de place.
        static readonly Collider[] touchesPlace = new Collider[256];

        // Rien de solide à cet endroit, à hauteur de poule (le sol, les nids et les autres bêtes ne comptent pas).
        bool PlaceLibre(Vector3 place)
        {
            float rayon = RayonCorps + 0.03f;
            int nombre = Physics.OverlapCapsuleNonAlloc(place + Vector3.up * (0.1f + rayon), place + Vector3.up * 0.45f, rayon, touchesPlace, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < nombre; i++)
                if (EstUnObstacle(touchesPlace[i])) return false;
            return true;
        }

        // Un objet sur lequel elle ne doit ni viser ni rester : abreuvoir, mangeoire, coffre, cabane… (pas le sol,
        // les nids, les bêtes).
        bool EstUnObstacle(Collider collider)
        {
            if (collider == corps || collider is TerrainCollider) return false;
            if (collider.GetComponentInParent<Animal>()) return false;
            if (collider.GetComponent<RamassageOeufs>()) return false;
            // Un sol plat (le plan du sol) n'est pas un obstacle.
            return collider.bounds.size.y > 0.02f;
        }

        // Perchée sur un objet (abreuvoir, mangeoire, coffre, une autre bête) : elle marche vers le bord le plus
        // proche et se laisse tomber. Vrai tant qu'elle redescend.
        // Le test se fait toutes les 0,1 s ; tant qu'elle redescend, il se fait chaque image (comme avant).
        float prochainControleSupport;
        bool redescend;

        bool Redescendre()
        {
            if (!corps.enabled) { redescend = false; return false; }
            if (!redescend && Time.time < prochainControleSupport) return false;
            prochainControleSupport = Time.time + 0.1f;
            redescend = false;
            Vector3 depart = transform.position + Vector3.up * 0.1f;
            if (!Physics.Raycast(depart, Vector3.down, out RaycastHit dessous, 0.3f, ~0, QueryTriggerInteraction.Ignore)) return false;
            var support = dessous.collider;
            if (support == corps || support is TerrainCollider || support.GetComponent<RamassageOeufs>()) return false;
            bool surUneBete = support.GetComponentInParent<Animal>();
            bool surUnObjet = support.GetComponentInParent<Abreuvoir>() || support.GetComponentInParent<Mangeoire>() || support.GetComponentInParent<Stockage>();
            if (!surUneBete && !surUnObjet) return false;
            redescend = true;

            var emprise = support.bounds;
            Vector3 dehors = transform.position - emprise.center;
            dehors.y = 0f;
            if (dehors.sqrMagnitude < 0.0001f) dehors = transform.forward;
            // Vers le bord le plus proche : l'axe où elle est la plus près de sortir.
            Vector3 local = transform.position - emprise.center;
            float resteX = emprise.extents.x - Mathf.Abs(local.x), resteZ = emprise.extents.z - Mathf.Abs(local.z);
            dehors = resteX < resteZ ? new Vector3(Mathf.Sign(dehors.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(dehors.z));
            Regarder(transform.position + dehors);
            corps.Move((dehors * vitesseErrance * 1.3f + Vector3.down * 5f) * Time.deltaTime);
            return true;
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
            if (Avancer(destination, vitesseErrance * 1.3f, 0.04f) || (tempsBloque > 0.4f && ecart.magnitude < 0.35f)) activite = Activite.Boit;
            else if (Bloquee()) destination = PlaceAuBord(abreuvoir.transform, true);
        }

        // Elle boit jusqu'à ne plus avoir soif (ou que l'abreuvoir soit vide) ; l'eau bouge un peu.
        void BoireAlAbreuvoir()
        {
            if (!AbreuvoirUtile || soif >= Rassasiee)
            {
                RetournerFlaner();
                return;
            }
            Regarder(PointDeBec(abreuvoir.transform, true));
            float points = 100f / secondesPourBoire * Time.deltaTime;
            Boire(eauParPointDeSoif > 0f ? abreuvoir.Retirer(points * eauParPointDeSoif) / eauParPointDeSoif : points);
            abreuvoir.Agiter(0.15f * Time.deltaTime);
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
        // Un point libre : pas sur l'abreuvoir, la mangeoire, la cabane…
        Vector3 PointAleatoire()
        {
            if (poulailler && !echappee)
            {
                Vector3 point = poulailler.PointAleatoire();
                for (int essai = 0; essai < 10 && !PlaceLibre(point); essai++) point = poulailler.PointAleatoire();
                return point;
            }
            float rayon = echappee ? rayonEchappee : rayonErrance;
            for (int essai = 0; essai < 6; essai++)
            {
                var cercle = UnityEngine.Random.insideUnitCircle * rayon;
                Vector3 point = centreErrance + new Vector3(cercle.x, 0f, cercle.y);
                if ((!echappee || !Poulailler.Contenant(point)) && PlaceLibre(point)) return point;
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

        // La taille suit l'âge, en ligne droite : « tailleNaissance » à la naissance, la taille du prefab quand elle
        // devient adulte (âge ≥ minutesCroissance), quoi qu'elle ait mangé.
        void AjusterTaille()
        {
            float croissance = Mathf.Clamp01(ageMinutes / Mathf.Max(0.001f, minutesCroissance));
            Vector3 taille = Vector3.one * Mathf.Lerp(tailleNaissance, 1f, croissance);
            // Rien à réécrire si la taille n'a pas changé (évite de prévenir le Transform et ses enfants pour rien) ; on compare à la
            // taille réelle, donc une échelle changée ailleurs (changement de parent) est quand même remise.
            if (transform.localScale == taille) return;
            transform.localScale = taille;
        }
    }
}
