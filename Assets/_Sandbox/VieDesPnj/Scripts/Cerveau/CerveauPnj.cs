using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE CERVEAU d'un PNJ (étape 2 de Docs/Pnj.md, 2026-11-16 ; choix de Benjamin : 3-4 habitants dans la carte principale, la maison, le
    // diner, les bancs du parc, flâner ; debout partout pour l'instant).
    //  - Ses BESOINS (faim, repos, compagnie : 0 = urgent, 100 = comblé) baissent avec l'heure du jeu (Temps).
    //  - Quand il n'a rien à faire, il NOTE toutes les actions que proposent les lieux (LieuActif) et lui-même (flâner), et fait la meilleure :
    //      valeur = Σ (ce que l'action rend au besoin, sans dépasser 100) × poids du besoin (plus il est bas, plus il pèse)
    //      score  = valeur × horaire (bonus dans un créneau, malus hors créneau) − marche (minutes du jeu pour y aller) + un peu de hasard
    //  - Il ne fait que DÉCIDER : pour bouger, il donne des ordres à son corps (CorpsPnj), comme toute la base des PNJ.
    //  - Un témoin, un combat, une conversation, un geste ont la main : il attend (ses besoins continuent de vivre ; parler au joueur lui
    //    rend de la compagnie).
    //  - La nuit sautée (le joueur dort : l'heure revient au matin) : il a dormi chez lui ; il se réveille dedans, reposé, avec faim.
    //  - SON TRAVAIL (2026-11-17, Benjamin : « le commerçant et le promeneur ne doivent plus disparaître ») : un lieu privé à lui
    //    (`travail`, sa boutique) dont l'action est un HORAIRE À TENIR (OffreAction.obligatoire) : à l'heure, il y va (il part à temps),
    //    il y reste jusqu'à la fin du créneau ; pendant ce temps, ce qu'il fait dans la boutique (ouvrir, s'occuper, fermer) est à
    //    RoutineCommercant. Le reste du temps, c'est un habitant comme les autres (manger, dormir chez lui, flâner).
    //  - PERSONNE NE DISPARAÎT : rien n'est jamais caché (l'ancienne action « dedans » est retirée le 2026-11-17).
    // Le pourquoi de chaque choix se lit dans le journal (Logs/Tests/cerveau_pnj.txt) et la fenêtre « Debug PNJ et circulation ».
    public class CerveauPnj : MonoBehaviour
    {
        [Header("Besoins (0 = urgent, 100 = comblé) : valeurs de départ")]
        [SerializeField, Range(0f, 100f)] float faim = 70f;
        [SerializeField, Range(0f, 100f)] float repos = 80f;
        [SerializeField, Range(0f, 100f)] float compagnie = 60f;
        [Tooltip("Au lancement, chaque besoin de départ est tiré à ± ce nombre de points (chacun le sien).")]
        [SerializeField] float ecartDepart = 15f;

        [Header("Baisse des besoins, par heure du jeu")]
        [SerializeField] float baisseFaim = 6f;
        [SerializeField] float baisseRepos = 4f;
        [SerializeField] float baisseCompagnie = 3f;

        [Header("Chez lui")]
        [Tooltip("Sa maison (un LieuActif privé) : il y dort, y mange, y rentre après une nuit sautée.")]
        [SerializeField] LieuActif maison;

        [Header("Son travail")]
        [Tooltip("Là où il travaille (un LieuActif privé : sa boutique, avec l'action « Travailler », un horaire à tenir). Vide : il ne travaille pas.")]
        [SerializeField] LieuActif travail;
        [Tooltip("Pour un horaire à tenir, il part ce nombre de minutes du jeu de plus que le temps de marche estimé (une marge).")]
        [SerializeField] float avanceObligation = 10f;

        [Header("Décision")]
        [Tooltip("Secondes réelles entre deux choix quand il n'a rien à faire (pas à chaque image).")]
        [SerializeField] float intervalle = 1.5f;
        [Tooltip("Un besoin vide pèse 1 + ça fois plus qu'un besoin comblé.")]
        [SerializeField] float poidsUrgence = 3f;
        // (2026-11-16 : « ils ne font que marcher » : 0,01 par minute coûtait 1,7 point pour aller au diner, plus qu'un repas ne vaut ;
        // seule la promenade, gratuite, gagnait. Champ renommé pour repartir de la nouvelle valeur.)
        [Tooltip("Ce que coûte une HEURE du jeu de marche pour y aller (retiré du score). Plus haut : ils restent près de chez eux.")]
        [SerializeField] float coutMarcheParHeure = 0.15f;
        [Tooltip("Hasard ajouté au score (0 à ça) : deux habitants pareils ne font pas tout pareil.")]
        [SerializeField] float hasard = 0.1f;
        [Tooltip("Après un chemin introuvable, ce lieu est oublié tant de minutes du jeu.")]
        [SerializeField] float oubliSansChemin = 60f;

        [Header("Flâner (une action à lui)")]
        [Tooltip("Score de base de flâner : ce qu'il fait quand rien ne presse.")]
        [SerializeField] float envieFlaner = 0.15f;
        [Tooltip("Compagnie rendue par heure du jeu en flânant (il croise du monde).")]
        [SerializeField] float compagnieFlaner = 8f;
        [Tooltip("Il flâne jusqu'à cette distance (m) de chez lui.")]
        [SerializeField] float rayonFlaner = 45f;
        // (2026-11-16 : 10-20 min, la promenade était surtout de la marche. Champ renommé pour repartir de la nouvelle valeur.)
        [Tooltip("Arrivé au bout de sa promenade, il reste là ce temps (minutes du jeu), tiré entre les deux.")]
        [SerializeField] Vector2 arretFlaner = new Vector2(25f, 45f);

        [Header("Journal (mesure)")]
        [Tooltip("Écrit chaque choix, arrivée et fin d'action dans Logs/Tests/cerveau_pnj.txt (éditeur seulement).")]
        [SerializeField] bool journal = true;

        [Header("Parler")]
        [Tooltip("Compagnie rendue par heure du jeu quand le joueur lui parle.")]
        [SerializeField] float compagnieConversation = 30f;

        [Header("Marche")]
        [Tooltip("Rayon de son corps pour le calcul du chemin (A*).")]
        [SerializeField] float rayon = 0.3f;
        [Tooltip("Vitesse de marche supposée pour estimer le temps d'un trajet (m/s ; la vraie marche est celle de CorpsPnj).")]
        [SerializeField] float vitesseEstimee = 1.4f;
        // (2026-11-17, relecture : 10 m comptait le trottoir devant chez lui comme « dedans ». Champ renommé pour repartir de la nouvelle
        // valeur ; 2 m et pas 4 : à 4 m, le pied du porche d'une maison (3,6 m) et le trottoir devant la porte d'une boutique (2,4 m)
        // comptaient encore.)
        [Tooltip("Il est DEDANS un lieu à passage d'entrée s'il est à moins de ça (m, à plat) de son point « dedans » (Entree3_Dedans, "
                 + "PorteDedans), ou dans sa pièce (au-dessus de son sol : Plancher, Sol). Une place (lit, comptoir…) ne compte que si elle "
                 + "est elle-même dedans. Sinon il est dehors : il en sort sans repasser par la porte.")]
        [SerializeField] float rayonPointDedans = 2f;

        [Header("Sa voiture (étape 4 de la circulation)")]
        [Tooltip("Sa voiture, garée dans son allée au départ (« Donner une voiture à chaque habitant »). Vide : toujours à pied.")]
        [SerializeField] VehiculeAMoteur voiture;
        [Tooltip("En dessous de cette distance (m), il y va toujours à pied.")]
        [SerializeField] float distanceVoitureMin = 120f;
        [Tooltip("Il prend la voiture si le trajet en voiture prend moins de cette part du temps à pied.")]
        [SerializeField, Range(0.3f, 1f)] float gainVoiture = 0.75f;
        [Tooltip("Vitesse moyenne supposée en voiture (m/s), arrêts compris.")]
        [SerializeField] float vitesseVoitureEstimee = 7f;
        [Tooltip("Le temps (s) pour monter, sortir de sa place, se garer et descendre.")]
        [SerializeField] float tempsVoitureFixe = 20f;
        [Tooltip("Il ne se gare pas à plus de cette distance (m) de là où il va.")]
        [SerializeField] float parkingMax = 150f;

        [Header("Lecture (en Play)")]
        [SerializeField] string activite;

        // ── Ce que lit le panneau de debug ──
        public struct Candidat
        {
            public string action, lieu, refus;
            public float score, valeur, horaire, marche;
            public bool enVoiture;
        }
        readonly List<Candidat> candidats = new List<Candidat>();
        public IReadOnlyList<Candidat> Candidats => candidats;
        public string Activite => activite;
        public string ActionEnCours => enCours != null ? enCours.nom : "—";
        public string LieuEnCours => lieuEnCours ? lieuEnCours.Nom : (enCours == offreFlaner ? "dehors" : "—");
        public float Niveau(Besoin b) => b == Ranch.Besoin.Faim ? faim : b == Ranch.Besoin.Repos ? repos : compagnie;
        public LieuActif Maison => maison;
        public LieuActif Travail => travail;
        public float FinAction => etat == Etat.Faire ? finAction : -1f;
        public float HeureDuJeu => temps ? temps.Heure : 0f;
        public Transform Place => placeEnCours;
        // Arrivé à son travail, il y fait son horaire (RoutineCommercant prend alors la main sur ce qu'il fait dans la boutique).
        public bool AuTravail => etat == Etat.Faire && enCours != null && enCours.Horaire && lieuEnCours && lieuEnCours == travail;
        // En route (à pied ou en voiture) ou déjà sur place pour une action.
        public bool EnRoute => etat == Etat.Aller || etat == Etat.VersVoiture || etat == Etat.EnVoiture;

        // Pour un essai seulement (EssaiCommercantHabitant) : ses besoins posés à ces valeurs.
        public void ImposerBesoins(float nouvelleFaim, float nouveauRepos, float nouvelleCompagnie)
        {
            faim = Mathf.Clamp(nouvelleFaim, 0f, 100f);
            repos = Mathf.Clamp(nouveauRepos, 0f, 100f);
            compagnie = Mathf.Clamp(nouvelleCompagnie, 0f, 100f);
            Ecrire($"BESOINS POSÉS (essai) : faim {faim:0} repos {repos:0} comp {compagnie:0}");
        }

        enum Etat { Libre, Aller, Faire, VersVoiture, EnVoiture }
        Etat etat = Etat.Libre;
        OffreAction enCours;
        LieuActif lieuEnCours;
        Transform placeEnCours;
        float finAction;            // heure du jeu (0-24+) où l'action finit (un horaire à tenir : au plus 24)
        float finVisee = -1f;       // un horaire à tenir en route : la fin du créneau visé (au plus 24) ; arrivé à cette heure ou après : trop tard
        float prochaineDecision;
        float limiteAller;          // Time.time après lequel un trajet est abandonné (coincé)
        float heurePrecedente = -1f;
        bool nuitEnAttente;         // le joueur a dormi (Temps.NuitSautee) : traité à la prochaine image
        float voitureOublieeJusqua = -1f;   // heure du jeu : sa voiture n'a pas pu le mener (bloquée, sans itinéraire) : à pied jusque-là
        float prochainCoupDOeil;            // Time.time du prochain regard sur l'heure de son travail (pendant une autre action)
        Temps temps;
        Transform[] ignores;
        readonly List<Vector3> chemin = new List<Vector3>();
        readonly Dictionary<LieuActif, float> sansChemin = new Dictionary<LieuActif, float>();   // lieu → heure du jeu de fin d'oubli
        readonly OffreAction offreFlaner = new OffreAction { nom = "Flâner", duree = Vector2.zero };
        static readonly Besoin[] LesBesoins = { Ranch.Besoin.Faim, Ranch.Besoin.Repos, Ranch.Besoin.Compagnie };

        CorpsPnj corps;
        CorpsPnj Corps => corps ? corps : corps = CorpsPnj.De(transform);

        void Start()
        {
            // lui-même, et les portes : fermées, elles barreraient le chemin ; son corps les ouvre en passant (OuvrablesPnj)
            var ignorer = new List<Transform> { transform };
            foreach (var porte in FindObjectsByType<Porte>(FindObjectsSortMode.None)) ignorer.Add(porte.transform);
            ignores = ignorer.ToArray();
            temps = FindAnyObjectByType<Temps>();
            if (!temps)
            {
                Debug.LogWarning($"PNJ {name} : pas d'horloge (Temps) dans la scène : pas de cerveau.", this);
                enabled = false;
                return;
            }
            faim = Mathf.Clamp(faim + Random.Range(-ecartDepart, ecartDepart), 0f, 100f);
            repos = Mathf.Clamp(repos + Random.Range(-ecartDepart, ecartDepart), 0f, 100f);
            compagnie = Mathf.Clamp(compagnie + Random.Range(-ecartDepart, ecartDepart), 0f, 100f);
            offreFlaner.compagnie = compagnieFlaner;
            heurePrecedente = temps.Heure;
            prochaineDecision = Time.time + Random.Range(0.3f, intervalle);
            activite = "se demande quoi faire";
            // posé dans un lieu à passage d'entrée (le commerçant derrière son comptoir, un habitant chez lui) : il y est déjà (sinon son
            // premier trajet sortirait par la porte pour rentrer aussitôt) ; posé sur le trottoir devant : dehors (LieuActif.Dedans)
            foreach (var lieu in new[] { travail, maison })
                if (lieu && lieu.Dedans(transform.position, rayonPointDedans)) { dansLieu = lieu; break; }
            // sa voiture : garée dans son allée (cette place est prise)
            var reseau = ReseauRoutier.Charge;
            if (voiture && reseau)
            {
                placeMaison = maison ? reseau.AlleeLaPlusProche(maison.transform.position) : null;
                var ici = reseau.AlleeLaPlusProche(voiture.transform.position);
                placeVoiture = ici != null && Plat(ici.position - voiture.transform.position) < 3f ? ici : null;
                if (placeVoiture != null) reseau.occupees.Add(placeVoiture);
                conducteur = GetComponent<ConducteurPnj>() ? GetComponent<ConducteurPnj>() : gameObject.AddComponent<ConducteurPnj>();
            }
        }

        // ───── La voiture (étape 4, 2026-11-16, Benjamin : « le cerveau prend sa voiture ») ─────
        // Loin et plus rapide en voiture (marcher jusqu'à elle, rouler, se garer sur la place libre la plus proche, finir à pied) : il
        // la prend. Il sort de chez lui par sa porte, marche à sa portière, et ConducteurPnj fait le reste (monter, sortir de la place en
        // marche arrière, rouler, se garer, descendre) ; puis il finit à pied. La voiture reste là ; il revient la chercher.
        ReseauRoutier.Place placeVoiture, placeMaison, parkingVise;
        ConducteurPnj conducteur;
        public VehiculeAMoteur Voiture => voiture;
        public bool EnVoiture => etat == Etat.VersVoiture || etat == Etat.EnVoiture;

        // La place où se garer pour aller à « but » (chez lui : son allée ; sinon la place libre la plus proche, ou là où est déjà sa voiture).
        ReseauRoutier.Place ParkingPour(ReseauRoutier reseau, LieuActif lieu, Vector3 but)
        {
            if (lieu == maison && placeMaison != null) return placeMaison;
            if (placeVoiture != null && placeVoiture.genre != ReseauRoutier.GenrePlace.Allee && Plat(placeVoiture.position - but) < parkingMax) return placeVoiture;
            return reseau.PlaceLibreLaPlusProche(but, parkingMax);
        }

        // Le temps (s réelles) en voiture jusqu'à « but » par « parking » ; MaxValue : pas de voiture.
        float TempsEnVoiture(Vector3 but, ReseauRoutier.Place parking)
        {
            if (!voiture || parking == null) return float.MaxValue;
            Vector3 v = voiture.transform.position;
            return Plat(v - transform.position) * 1.3f / Mathf.Max(0.1f, vitesseEstimee)
                   + Plat(parking.position - v) * 1.4f / Mathf.Max(0.1f, vitesseVoitureEstimee)
                   + Plat(but - parking.position) * 1.3f / Mathf.Max(0.1f, vitesseEstimee)
                   + tempsVoitureFixe;
        }

        // Pour l'essai : y aller en voiture tout de suite (le premier lieu dont le nom contient « nomLieu », sa première action).
        public bool AllerEnVoiture(string nomLieu)
        {
            var reseau = ReseauRoutier.Charge;
            if (!voiture || !reseau || !conducteur) return false;
            foreach (var lieu in LieuActif.Tous)
            {
                if (!lieu || !lieu.Permis(this) || !lieu.Nom.Contains(nomLieu) || lieu.Actions.Count == 0) continue;
                var offre = lieu.Actions[0];
                if (!lieu.PlaceLibre(this, transform.position, offre, out var place)) continue;
                var parking = ParkingPour(reseau, lieu, place.position);
                if (parking == null) return false;
                if (conducteur.EtapeEnCours != ConducteurPnj.Etape.Attend) conducteur.Annuler();
                // un trajet en cours est oublié : sa place visée rendue, sa place à lui seulement si la voiture y est encore
                RendreParkingVise();
                ReprendrePlaceVoiture();
                PartirEnVoiture(offre, lieu, parking);
                return etat == Etat.VersVoiture || etat == Etat.EnVoiture;
            }
            return false;
        }

        void PartirEnVoiture(OffreAction offre, LieuActif lieu, ReseauRoutier.Place parking)
        {
            var reseau = ReseauRoutier.Charge;
            if (!lieu.PlaceLibre(this, transform.position, offre, out var place)) return;
            Vector3 portiere = ConducteurPnj.PointPortiere(voiture);
            if (!Construire(portiere, null, chemin) || chemin.Count == 0) { Ecrire($"PAS DE CHEMIN jusqu'à sa voiture : {dernierEchec} ; il y va à pied"); PartirVers(offre, lieu, null); return; }
            Prendre(offre, lieu, place);
            parkingVise = parking;
            if (parking != placeVoiture) reseau.occupees.Add(parking);
            Corps.SuivreChemin(chemin, voiture.transform.right);   // face à la portière
            LimiterTrajet();
            etat = Etat.VersVoiture;
            ViserHoraire();
            activite = $"va à sa voiture : {offre.nom} ({lieu.Nom}) en voiture";
            Ecrire($"PART EN VOITURE vers {lieu.Nom} : voiture à {Plat(voiture.transform.position - transform.position):0} m, se garera à {Plat(parking.position - place.position):0} m du but ({parking.genre})");
        }

        // À sa portière : ConducteurPnj prend la main jusqu'à ce qu'il soit descendu.
        void MonterEnVoiture()
        {
            var reseau = ReseauRoutier.Charge;
            if (placeVoiture != null && placeVoiture != parkingVise) reseau.occupees.Remove(placeVoiture);   // sa voiture quitte sa place
            dansLieu = null;
            if (!conducteur.Conduire(voiture, parkingVise, ApresConduite))
            {
                // (2026-11-17, audit) il ne part pas : la place visée est rendue, sa voiture est toujours sur la sienne (avant : les deux
                // restaient fausses pour toujours)
                RendreParkingVise();
                if (reseau && placeVoiture != null) reseau.occupees.Add(placeVoiture);
                voitureOublieeJusqua = temps.Heure + oubliSansChemin / 60f;
                Ecrire("ne peut pas conduire : il y va à pied");
                var offre = enCours;
                var lieu = lieuEnCours;
                etat = Etat.Libre;
                if (offre != null && lieu) PartirVers(offre, lieu, null);
                if (etat == Etat.Libre) Abandonner();   // pas de chemin à pied non plus : il choisira autre chose
                return;
            }
            etat = Etat.EnVoiture;
            activite = $"conduit : {enCours?.nom} ({LieuEnCours})";
        }

        // La place où il allait se garer n'est plus la sienne (réservée pour rien).
        void RendreParkingVise()
        {
            var reseau = ReseauRoutier.Charge;
            if (reseau && parkingVise != null && parkingVise != placeVoiture) reseau.occupees.Remove(parkingVise);
            parkingVise = null;
        }

        // Sa voiture est-elle encore sur sa place ? Oui : la place reste prise ; non (laissée ailleurs) : il n'a plus de place.
        void ReprendrePlaceVoiture()
        {
            var reseau = ReseauRoutier.Charge;
            if (placeVoiture != null && voiture && Plat(placeVoiture.position - voiture.transform.position) < 3f) { if (reseau) reseau.occupees.Add(placeVoiture); }
            else placeVoiture = null;
        }

        // Descendu de sa voiture : il finit à pied jusqu'à sa place.
        void ApresConduite()
        {
            var reseau = ReseauRoutier.Charge;
            if (conducteur && conducteur.Gare)
            {
                placeVoiture = parkingVise;
                parkingVise = null;
                Ecrire($"GARÉ ({placeVoiture.genre}) ; finit à pied vers {LieuEnCours}");
            }
            else
            {
                // (2026-11-17, audit) pas garé (bloqué, sans itinéraire) : la voiture reste où elle est ; sa place d'avant n'est la sienne
                // que si elle y est encore
                if (reseau && parkingVise != null) reseau.occupees.Remove(parkingVise);
                parkingVise = null;
                ReprendrePlaceVoiture();
                voitureOublieeJusqua = temps.Heure + oubliSansChemin / 60f;
                Ecrire($"PAS GARÉ (voiture laissée {(placeVoiture != null ? "sur sa place" : "là où elle était")}) ; finit à pied vers {LieuEnCours}");
            }
            dansLieu = null;   // il est dehors, à côté de sa voiture
            if (!placeEnCours || !lieuEnCours || !Construire(placeEnCours.position, lieuEnCours, chemin) || chemin.Count == 0) { Abandonner(); return; }
            Corps.SuivreChemin(chemin, placeEnCours.forward);
            LimiterTrajet();
            etat = Etat.Aller;
            activite = $"va à pied : {enCours?.nom} ({LieuEnCours})";
        }

        // La nuit sautée en pleine voiture : il en sort ; sa voiture est rentrée dans son allée (comme lui, chez lui).
        void VoitureRentree()
        {
            var reseau = ReseauRoutier.Charge;
            if (conducteur && conducteur.EtapeEnCours != ConducteurPnj.Etape.Attend) conducteur.Annuler();
            RendreParkingVise();   // (même sans allée où la remettre : la place visée n'est plus à lui)
            if (!voiture || !reseau || placeMaison == null) return;
            if (placeVoiture != null) reseau.occupees.Remove(placeVoiture);
            var cc = voiture.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            voiture.transform.SetPositionAndRotation(placeMaison.position + Vector3.up * 0.05f, placeMaison.Rotation);
            if (cc) cc.enabled = true;
            placeVoiture = placeMaison;
            parkingVise = null;
            reseau.occupees.Add(placeMaison);
        }

        void OnEnable() => Temps.NuitSautee += QuandNuitSautee;

        void OnDisable()
        {
            Temps.NuitSautee -= QuandNuitSautee;
            if (lieuEnCours) lieuEnCours.Liberer(this);
            // (2026-11-17, audit) la place visée par un trajet pas encore commencé est rendue (en voiture, elle reste : la voiture y va)
            if (etat == Etat.VersVoiture)
            {
                RendreParkingVise();
                etat = Etat.Libre;
                enCours = null;
                lieuEnCours = null;
                placeEnCours = null;
            }
        }

        void QuandNuitSautee() => nuitEnAttente = true;

        void Update()
        {
            float h = temps.Heure;
            // la NUIT SAUTÉE (le joueur a dormi : Temps.Dormir) : il a dormi chez lui
            if (nuitEnAttente)
            {
                nuitEnAttente = false;
                ApresNuit(h < heurePrecedente ? (24f - heurePrecedente) + h : h - heurePrecedente);
                heurePrecedente = h;
                return;
            }
            // (2026-11-17, audit) un autre saut d'horloge (une partie chargée, la dette, un essai : Temps.Restaurer) n'est PAS une nuit :
            // avant, il était téléporté au lit et sa voiture dans son allée. Il reste où il est ; seules ses échéances suivent l'heure.
            if (h < heurePrecedente - 0.01f || h - heurePrecedente > 0.5f)
            {
                Recaler(h, h - heurePrecedente);
                heurePrecedente = h;
                return;
            }
            float heures = h - heurePrecedente;
            heurePrecedente = h;

            bool occupeAilleurs = Corps.Suspendu || TemoinPnj.OccupeDe(transform) || CombattantPnj.OccupeDe(transform);
            bool parle = DialoguePnj.Parle(transform);
            Vivre(heures, parle);
            if (occupeAilleurs || parle)
            {
                limiteAller += Time.deltaTime;   // un autre a la main sur son corps : il reprendra là où il en était
                return;
            }

            switch (etat)
            {
                case Etat.Libre:
                    if (Time.time >= prochaineDecision) Decider();
                    break;
                case Etat.Aller:
                    if (Corps.Arrive) Commencer();
                    else if (Time.time > limiteAller)
                    {
                        // garde-fou : coincé en route, il abandonne et choisit autre chose
                        Debug.Log($"PNJ {name} : bloqué en allant à « {LieuEnCours} » : il abandonne.", this);
                        Corps.Arreter();
                        Abandonner();
                    }
                    else if (HeureDeSonTravail(h))
                    {
                        // en route pour autre chose, et c'est l'heure de son travail : il y va (choisi au prochain coup)
                        Ecrire($"L'HEURE DE SON TRAVAIL : il laisse « {enCours?.nom} » en route");
                        Corps.Arreter();
                        Abandonner();
                    }
                    break;
                case Etat.Faire:
                    if (h >= finAction) Finir();
                    else if (HeureDeSonTravail(h))
                    {
                        Ecrire($"L'HEURE DE SON TRAVAIL : il arrête « {enCours?.nom} »");
                        Finir();
                    }
                    break;
                case Etat.VersVoiture:
                    if (Corps.Arrive) MonterEnVoiture();
                    else if (Time.time > limiteAller)
                    {
                        // garde-fou : posé à sa portière
                        Corps.Teleporter(ConducteurPnj.PointPortiere(voiture), voiture.transform.right);
                        MonterEnVoiture();
                    }
                    break;
                case Etat.EnVoiture:
                    // ConducteurPnj a la main (ApresConduite la rend ; bloqué trop longtemps, il descend tout seul : abandonBloque).
                    // Garde-fou (2026-11-17, audit) : le conducteur a lâché sans la rendre (annulé, échec) : il finit à pied.
                    if (!conducteur || conducteur.EtapeEnCours == ConducteurPnj.Etape.Echec || conducteur.EtapeEnCours == ConducteurPnj.Etape.Attend)
                    {
                        Ecrire("le trajet en voiture s'est arrêté sans lui rendre la main : il finit à pied");
                        if (conducteur && conducteur.EtapeEnCours == ConducteurPnj.Etape.Echec) conducteur.Annuler();
                        ApresConduite();
                    }
                    break;
            }
        }

        // Les besoins baissent ; l'action en cours (une fois sur place) en rend.
        void Vivre(float heures, bool parle)
        {
            if (heures <= 0f) return;
            faim -= baisseFaim * heures;
            repos -= baisseRepos * heures;
            compagnie -= baisseCompagnie * heures;
            if (etat == Etat.Faire && enCours != null)
            {
                faim += enCours.faim * heures;
                repos += enCours.repos * heures;
                compagnie += enCours.compagnie * heures;
            }
            if (parle) compagnie += compagnieConversation * heures;
            faim = Mathf.Clamp(faim, 0f, 100f);
            repos = Mathf.Clamp(repos, 0f, 100f);
            compagnie = Mathf.Clamp(compagnie, 0f, 100f);
        }

        // ───── Choisir ─────

        void Decider()
        {
            prochaineDecision = Time.time + intervalle;
            candidats.Clear();
            float h = temps.Heure;
            float minutesParSeconde = MinutesDuJeuParSeconde();

            OffreAction meilleure = null;
            LieuActif meilleurLieu = null;
            ReseauRoutier.Place meilleurParking = null;
            var reseauIci = ReseauRoutier.Charge;
            float meilleurScore = float.MinValue;

            foreach (var lieu in LieuActif.Tous)
            {
                if (!lieu || !lieu.isActiveAndEnabled) continue;
                if (!lieu.Permis(this)) continue;   // la maison d'un autre : même pas candidate
                bool sansCheminIci = sansChemin.TryGetValue(lieu, out float jusqua) && h < jusqua;
                foreach (var offre in lieu.Actions)
                {
                    string refus = null;
                    Transform place = null;
                    if (sansCheminIci) refus = "pas de chemin";
                    else if (!lieu.PlaceLibre(this, transform.position, offre, out place)) refus = "plus de place";
                    Vector3 but = place ? place.position : lieu.Position;
                    float distance = Plat(but - transform.position) * 1.3f;
                    float secondes = distance / Mathf.Max(0.1f, vitesseEstimee);
                    float minutesAPied = secondes * minutesParSeconde;   // (l'heure de partir à son travail se compte à pied : HeureDeSonTravail)
                    // loin : en voiture, si c'est nettement plus rapide
                    ReseauRoutier.Place parking = null;
                    if (voiture && conducteur && reseauIci && refus == null && distance > distanceVoitureMin && h >= voitureOublieeJusqua)
                    {
                        var p = ParkingPour(reseauIci, lieu, but);
                        float enVoiture = TempsEnVoiture(but, p);
                        if (enVoiture < secondes * gainVoiture) { parking = p; secondes = enVoiture; }
                    }
                    float marche = secondes * minutesParSeconde;
                    // un horaire à tenir (son travail) : pas encore l'heure de partir → impossible ; il arriverait après la fin du
                    // créneau (parti trop tard, trajet trop long) → impossible aussi (avant : le créneau du lendemain, toute la nuit) ;
                    // l'heure → avant tout le reste
                    bool obligation = offre.Horaire && refus == null;
                    if (obligation && !offre.HeureDePartir(h, minutesAPied, avanceObligation)) { refus = "pas l'heure"; obligation = false; }
                    else if (obligation && !offre.ArriveAvantLaFin(h, marche)) { refus = "arriverait après la fin"; obligation = false; }
                    var c = Noter(offre, lieu.Nom, h, marche);
                    if (obligation) { c.horaire = 1f; c.score = c.valeur - coutMarcheParHeure * marche / 60f + PrioriteObligation; }
                    c.refus = refus;
                    c.enVoiture = parking != null;
                    candidats.Add(c);
                    if (refus == null && c.score > meilleurScore) { meilleurScore = c.score; meilleure = offre; meilleurLieu = lieu; meilleurParking = parking; }
                }
            }

            // flâner : une action à lui, sans lieu
            var flaner = Noter(offreFlaner, "dehors", h, rayonFlaner * 0.6f / Mathf.Max(0.1f, vitesseEstimee) * minutesParSeconde);   // une promenade moyenne
            flaner.score += envieFlaner;
            candidats.Add(flaner);
            if (flaner.score > meilleurScore) { meilleurScore = flaner.score; meilleure = offreFlaner; meilleurLieu = null; meilleurParking = null; }

            candidats.Sort((a, b) => b.score.CompareTo(a.score));
            if (meilleure == null) return;
            if (journal)
            {
                var top = new List<string>();
                for (int i = 0; i < candidats.Count && top.Count < 4; i++)
                {
                    var k = candidats[i];
                    top.Add($"{k.action}@{k.lieu} {k.score:0.00} (v {k.valeur:0.00} ×{k.horaire:0.##} {(k.enVoiture ? "EN VOITURE" : "marche")} {k.marche:0}min{(k.refus != null ? " REFUS " + k.refus : "")})");
                }
                Ecrire($"CHOIX faim {faim:0} repos {repos:0} comp {compagnie:0} | {string.Join(" | ", top)}");
            }
            if (meilleure == offreFlaner) PartirFlaner();
            else PartirVers(meilleure, meilleurLieu, meilleurParking);
        }

        // ───── Journal (mesure, éditeur seulement) ─────
        float debutTrajet;
        static System.IO.StreamWriter fichierJournal;
        static float debutJournal;

        void Ecrire(string ligne)
        {
#if UNITY_EDITOR
            if (!journal) return;
            if (fichierJournal == null)
            {
                try
                {
                    System.IO.Directory.CreateDirectory("Logs/Tests");
                    fichierJournal = new System.IO.StreamWriter("Logs/Tests/cerveau_pnj.txt", false) { AutoFlush = true };
                }
                catch (System.Exception e) { Debug.LogWarning($"PNJ : journal du cerveau impossible ({e.Message})."); journal = false; return; }
                debutJournal = Time.time;
                // un seul abonnement (2026-11-17, audit : avant, un de plus à chaque Play, sans rechargement des scripts)
                Application.quitting -= FermerJournal;
                Application.quitting += FermerJournal;
                UnityEditor.EditorApplication.playModeStateChanged -= FermerJournalEnSortant;
                UnityEditor.EditorApplication.playModeStateChanged += FermerJournalEnSortant;
            }
            fichierJournal.WriteLine($"{Time.time - debutJournal,7:0.0}s {Temps.FormatHeure(temps ? temps.Heure : 0f)} {name} : {ligne}");
#endif
        }

#if UNITY_EDITOR
        static void FermerJournal()
        {
            fichierJournal?.Dispose();
            fichierJournal = null;
        }

        static void FermerJournalEnSortant(UnityEditor.PlayModeStateChange e)
        {
            if (e == UnityEditor.PlayModeStateChange.ExitingPlayMode) FermerJournal();
        }
#endif

        // Ajouté au score d'un horaire à tenir quand c'est l'heure : plus haut que tout ce que les besoins peuvent donner.
        const float PrioriteObligation = 100f;

        // Pendant une autre action (ou en route pour elle) : est-ce l'heure de partir à son travail ? (un coup d'œil par « intervalle »)
        bool HeureDeSonTravail(float h)
        {
            if (enCours != null && enCours.Horaire) return false;
            if (Time.time < prochainCoupDOeil) return false;
            prochainCoupDOeil = Time.time + intervalle;
            float minutesParSeconde = MinutesDuJeuParSeconde();
            foreach (var lieu in LieuActif.Tous)
            {
                if (!lieu || !lieu.isActiveAndEnabled || !lieu.Permis(this)) continue;
                if (sansChemin.TryGetValue(lieu, out float jusqua) && h < jusqua) continue;
                foreach (var offre in lieu.Actions)
                {
                    if (!offre.Horaire || !lieu.PlaceLibre(this, transform.position, offre, out _)) continue;
                    Vector3 but = offre.place ? offre.place.position : lieu.Position;
                    float marche = Plat(but - transform.position) * 1.3f / Mathf.Max(0.1f, vitesseEstimee) * minutesParSeconde;
                    // (à pied : s'il n'arriverait qu'après la fin, il ne laisse pas ce qu'il fait pour rien)
                    if (offre.HeureDePartir(h, marche, avanceObligation) && offre.ArriveAvantLaFin(h, marche)) return true;
                }
            }
            return false;
        }

        Candidat Noter(OffreAction offre, string lieu, float h, float marche)
        {
            float dureeH = (offre == offreFlaner ? (arretFlaner.x + arretFlaner.y) / 2f : offre.DureeMoyenne) / 60f;
            float valeur = 0f;
            foreach (var b in LesBesoins)
            {
                float v = Niveau(b);
                float rendu = Mathf.Min(offre.Gain(b) * dureeH, 100f - v);
                if (rendu <= 0f) continue;
                float manque = (100f - v) / 100f;
                valeur += rendu / 100f * (1f + poidsUrgence * manque * manque);
            }
            float horaire = offre.FacteurHoraire(h);
            float score = valeur * horaire - coutMarcheParHeure * marche / 60f + Random.Range(0f, hasard);
            return new Candidat { action = offre.nom, lieu = lieu, valeur = valeur, horaire = horaire, marche = marche, score = score };
        }

        // Une heure du jeu = minutesParJour × 60 / 24 secondes réelles (ReglagesRanch).
        static float MinutesDuJeuParSeconde()
        {
            var r = ReglagesRanch.Charges;
            float minutesParJour = r ? r.minutesParJour : 15f;
            return 24f * 60f / (minutesParJour * 60f);
        }

        // ───── Faire ─────

        void PartirVers(OffreAction offre, LieuActif lieu, ReseauRoutier.Place parking = null)
        {
            if (parking != null && voiture && conducteur) { PartirEnVoiture(offre, lieu, parking); return; }
            if (!lieu.PlaceLibre(this, transform.position, offre, out var place)) return;
            if (!Construire(place.position, lieu, chemin) || chemin.Count == 0)
            {
                sansChemin[lieu] = temps.Heure + oubliSansChemin / 60f;
                string detail = $"{dernierEchec}{(lieu.Prive && !lieu.AUneEntree ? " ; SA MAISON N'A PAS DE PASSAGE D'ENTRÉE (relancer « Ranch > PNJ > Ouvrir les maisons des habitants »)" : "")}";
                Debug.Log($"PNJ {name} : pas de chemin vers « {lieu.Nom} » : oublié {oubliSansChemin:0} min du jeu. {detail}", this);
                Ecrire($"PAS DE CHEMIN vers {lieu.Nom} : {detail}");
                return;
            }
            Prendre(offre, lieu, place);
            Corps.SuivreChemin(chemin, place.forward);
            LimiterTrajet();
            etat = Etat.Aller;
            ViserHoraire();
            activite = $"va : {offre.nom} ({lieu.Nom})";
        }

        // Un horaire à tenir : au départ, la fin du créneau qu'il vise (celui en cours, sinon celui qui va commencer ; au plus 24).
        void ViserHoraire() => finVisee = enCours != null && enCours.Horaire ? enCours.FinVisee(temps.Heure) : -1f;

        // Ce qui lui reste de trajet, en minutes du jeu, estimé comme au choix (à pied : distance × 1,3 ; en voiture : jusqu'à sa place
        // de parking, puis à pied).
        float MinutesRestantes()
        {
            if (!placeEnCours) return 0f;
            Vector3 but = placeEnCours.position;
            float secondes;
            if (etat == Etat.VersVoiture && parkingVise != null) secondes = TempsEnVoiture(but, parkingVise);
            else if (etat == Etat.EnVoiture && parkingVise != null && voiture)
                secondes = Plat(parkingVise.position - voiture.transform.position) * 1.4f / Mathf.Max(0.1f, vitesseVoitureEstimee)
                           + Plat(but - parkingVise.position) * 1.3f / Mathf.Max(0.1f, vitesseEstimee) + tempsVoitureFixe * 0.5f;
            else secondes = Plat(but - transform.position) * 1.3f / Mathf.Max(0.1f, vitesseEstimee);
            return secondes * MinutesDuJeuParSeconde();
        }

        void Prendre(OffreAction offre, LieuActif lieu, Transform place)
        {
            if (lieuEnCours && lieuEnCours != lieu) lieuEnCours.Liberer(this);
            lieu.Reserver(this, place);
            enCours = offre;
            lieuEnCours = lieu;
            placeEnCours = place;
        }

        void PartirFlaner()
        {
            if (!ButDePromenade(out var but)) { prochaineDecision = Time.time + 2f; return; }
            if (lieuEnCours) lieuEnCours.Liberer(this);
            enCours = offreFlaner;
            lieuEnCours = null;
            placeEnCours = null;
            Corps.SuivreChemin(chemin);
            LimiterTrajet();
            etat = Etat.Aller;
            activite = "va flâner";
        }

        // ───── Le trajet ─────
        // Un lieu peut avoir un PASSAGE D'ENTRÉE (une maison : pied du porche, seuil, dedans) : le chemin A* (Chemin) va sur une grille à
        // la hauteur du départ et prend un porche de 30 cm pour un mur (2026-11-16 : « Manger chez lui : pas de chemin »). Le trajet est
        // donc fait de morceaux : sortir du lieu où il est (son passage à l'envers), A* jusqu'au passage du lieu visé, le passage, puis A*
        // jusqu'à la place. Sur ces points, le corps (CorpsPnj) monte et descend les marches tout seul.
        LieuActif dansLieu;   // le lieu à passage d'entrée où il est (dedans)

        bool Construire(Vector3 but, LieuActif versLieu, List<Vector3> sortie)
        {
            // (2026-11-17, audit) « dedans » se déduit aussi de sa position : loin du point « dedans » de ce lieu, il n'y est plus (avant :
            // un trajet abandonné dehors laissait dansLieu = sa maison, et plus aucun chemin ne se trouvait jusqu'à la nuit). Dedans = près
            // du point « dedans » ou dans la pièce (le comptoir du commerçant, à 11 m de sa porte, est dans sa pièce) : LieuActif.Dedans.
            if (dansLieu && !dansLieu.Dedans(transform.position, rayonPointDedans)) dansLieu = null;
            if (Assembler(but, versLieu, sortie, dansLieu)) return true;
            // il se croyait dedans : il est peut-être dehors
            if (dansLieu && Assembler(but, versLieu, sortie, null)) return true;
            // il est peut-être chez lui sans le savoir (un trajet abandonné) : on essaie en sortant de chez lui
            return dansLieu != maison && maison && maison.AUneEntree && Assembler(but, versLieu, sortie, maison);
        }

        bool Assembler(Vector3 but, LieuActif versLieu, List<Vector3> sortie, LieuActif depuisLieu)
        {
            sortie.Clear();
            Vector3 depuis = transform.position;
            if (depuisLieu && depuisLieu.AUneEntree && depuisLieu != versLieu)
            {
                var e = depuisLieu.Entree;
                if (!Morceau(depuis, e[e.Count - 1].position, sortie)) return false;
                for (int i = e.Count - 2; i >= 0; i--) sortie.Add(e[i].position);
                depuis = e[0].position;
            }
            if (versLieu && versLieu.AUneEntree && depuisLieu != versLieu)
            {
                var e = versLieu.Entree;
                if (!Morceau(depuis, e[0].position, sortie)) return false;
                for (int i = 1; i < e.Count; i++) sortie.Add(e[i].position);
                depuis = e[e.Count - 1].position;
            }
            if (!Morceau(depuis, but, sortie)) return false;
            dansLieu = depuisLieu;   // gardé tel quel jusqu'à l'arrivée (Commencer le remet à jour)
            return true;
        }

        readonly List<Vector3> morceau = new List<Vector3>();

        bool Morceau(Vector3 a, Vector3 b, List<Vector3> sortie)
        {
            if (Plat(b - a) < 0.05f) { sortie.Add(b); return true; }
            // les trottoirs d'abord (le coût du sol vient du réseau routier ; sans réseau : le chemin le plus court)
            var reseau = ReseauRoutier.Charge;
            System.Func<Vector3, float> cout = reseau ? reseau.CoutPieton : null;
            if (Chemin.Trouver(a, b, rayon, ignores, morceau, cout) && morceau.Count > 0) { sortie.AddRange(morceau); return true; }
            // (mesure) le morceau qui coince : sans le coût du sol, le chemin existe-t-il ?
            bool sansCout = Chemin.Trouver(a, b, rayon, ignores, morceau) && morceau.Count > 0;
            dernierEchec = $"morceau {a:F1} → {b:F1} ({Plat(b - a):0} m) : {(sansCout ? "trouvé SANS le coût des trottoirs (le coût fait abandonner)" : "introuvable même sans coût")}"
                           + $"{(Chemin.Libre(b, rayon, ignores) ? "" : " ; le but est dans un obstacle")}";
            if (sansCout) { sortie.AddRange(morceau); return true; }   // mieux vaut le chemin direct que rien
            return false;
        }

        string dernierEchec;

        // Le temps laissé pour le trajet (chemin en cours) : 2,5 fois la marche estimée, au moins 20 s.
        void LimiterTrajet()
        {
            float longueur = 0f;
            Vector3 p = transform.position;
            foreach (var q in chemin) { longueur += Plat(q - p); p = q; }
            limiteAller = Time.time + Mathf.Max(20f, longueur / Mathf.Max(0.1f, vitesseEstimee) * 2.5f);
            debutTrajet = Time.time;
            Ecrire($"PART vers {(enCours != null ? enCours.nom : "?")} : chemin {longueur:0} m ({chemin.Count} points)");
        }

        void Commencer()
        {
            if (enCours == null) { etat = Etat.Libre; return; }
            float h = temps.Heure;
            dansLieu = lieuEnCours && lieuEnCours.AUneEntree ? lieuEnCours : null;   // arrivé : il est dedans (ou dehors)
            float minutes = enCours == offreFlaner ? Random.Range(arretFlaner.x, arretFlaner.y) : Random.Range(enCours.duree.x, enCours.duree.y);
            if (enCours.Horaire)
            {
                // un horaire à tenir : jusqu'à la fin du créneau qu'il visait en partant (arrivé en avance : il attend qu'il commence).
                // (2026-11-17, relecture) Arrivé à cette fin ou après (trajet plus long que prévu, heure réglée en route) : trop tard, il
                // ne commence pas (avant : FinCreneau prenait le créneau du LENDEMAIN, il « travaillait » toute la nuit).
                if (finVisee < 0f || h >= finVisee)
                {
                    Ecrire($"ARRIVE {enCours.nom} TROP TARD ({Temps.FormatHeure(Mathf.Min(h, 24f))}, le créneau finissait à "
                           + $"{(finVisee < 0f ? "?" : Temps.FormatHeure(finVisee % 24f))}) : il ne commence pas");
                    finVisee = -1f;
                    Finir();
                    return;
                }
                minutes = (finVisee - h) * 60f;
            }
            finAction = h + minutes / 60f;
            etat = Etat.Faire;
            activite = enCours == offreFlaner ? "flâne" : $"{enCours.nom} ({lieuEnCours.Nom})";
            Ecrire($"ARRIVE {enCours.nom} après {Time.time - debutTrajet:0.0}s de marche ; reste {minutes:0} min du jeu ({minutes / MinutesDuJeuParSeconde():0.0}s)"
                   + (enCours.Horaire ? $", jusqu'à {Temps.FormatHeure(finAction % 24f)} (horaire à tenir)" : ""));
        }

        void Finir()
        {
            // il reste là où il est jusqu'au prochain choix (chez lui comme ailleurs : toujours visible)
            Ecrire($"FINI {(enCours != null ? enCours.nom : "?")}");
            if (lieuEnCours) lieuEnCours.Liberer(this);
            enCours = null;
            lieuEnCours = null;
            placeEnCours = null;
            etat = Etat.Libre;
            prochaineDecision = Time.time + 0.2f;
            activite = "se demande quoi faire";
        }

        // Un trajet abandonné en route (coincé, voiture qui n'a pas pu le mener) : il n'est plus dans le lieu d'où il partait (avant :
        // dansLieu restait sa maison, et chaque chemin suivant partait de sa porte : « PAS DE CHEMIN » partout jusqu'à la nuit). S'il est
        // vraiment encore dedans, Construire le rattrape (essai en sortant de chez lui).
        void Abandonner()
        {
            dansLieu = null;
            Finir();
        }

        // L'horloge a sauté sans nuit (Temps.Restaurer : une partie chargée, la dette, un essai) : il ne bouge pas ; l'action en cours
        // garde le temps qu'il lui restait, les lieux oubliés et la voiture oubliée reviennent. Un horaire à tenir suit l'heure : il finit
        // avec son créneau (hors créneau : tout de suite). En route pour un horaire à tenir (2026-11-17, relecture) : la même règle qu'au
        // départ (HeureDePartir, ArriveAvantLaFin) avec ce qui lui reste de trajet ; plus tenable : à pied ou vers sa voiture, il laisse
        // tomber tout de suite ; au volant, il finit son trajet et ne commence pas en arrivant (Commencer : trop tard).
        void Recaler(float h, float ecartHeures)
        {
            bool horaire = enCours != null && enCours.Horaire;
            if (etat == Etat.Faire)
            {
                if (horaire) finAction = enCours.DansCreneau(h) ? enCours.FinVisee(h) : h;
                else finAction += ecartHeures;
            }
            else if (horaire && EnRoute)
            {
                float restant = MinutesRestantes();
                if (enCours.HeureDePartir(h, restant, avanceObligation) && enCours.ArriveAvantLaFin(h, restant)) finVisee = enCours.FinVisee(h);
                else if (etat == Etat.EnVoiture)
                {
                    finVisee = -1f;
                    Ecrire($"HEURE RÉGLÉE en route (au volant) : « {enCours.nom} » plus tenable ; il ne le commencera pas en arrivant");
                }
                else
                {
                    Ecrire($"HEURE RÉGLÉE en route : « {enCours.nom} » plus tenable (pas l'heure, ou il arriverait après la fin) : il laisse tomber");
                    Corps.Arreter();
                    if (etat == Etat.VersVoiture) RendreParkingVise();   // (sa voiture n'a pas bougé : sa place reste prise)
                    Abandonner();
                }
            }
            sansChemin.Clear();
            voitureOublieeJusqua = -1f;
            Ecrire($"HEURE RÉGLÉE ({ecartHeures:+0.0;-0.0} h) : pas une nuit, il reste où il est");
        }

        // La nuit sautée : il a dormi chez lui ; il se réveille dedans, reposé, avec plus faim (la nuit a passé).
        void ApresNuit(float heuresPassees)
        {
            heuresPassees = Mathf.Clamp(heuresPassees, 0f, 24f);
            sansChemin.Clear();   // (les heures d'oubli d'hier ne veulent plus rien dire)
            voitureOublieeJusqua = -1f;
            VoitureRentree();
            if (lieuEnCours) lieuEnCours.Liberer(this);
            enCours = null;
            lieuEnCours = null;
            placeEnCours = null;
            etat = Etat.Libre;
            repos = Mathf.Max(repos, 90f);
            faim = Mathf.Clamp(faim - baisseFaim * heuresPassees * 0.5f, 0f, 100f);
            compagnie = Mathf.Clamp(compagnie - baisseCompagnie * heuresPassees * 0.5f, 0f, 100f);
            if (maison)
            {
                // à côté de son lit (sinon devant chez lui), bien visible : personne ne disparaît
                var lit = maison.PlaceDe("Dormir");
                if (lit) Corps.Teleporter(lit.position, lit.forward);
                else Corps.Teleporter(maison.Position, maison.transform.forward);
                dansLieu = maison.AUneEntree ? maison : null;
                activite = "se réveille chez lui";
            }
            prochaineDecision = Time.time + Random.Range(0.5f, 3f);
        }

        // Un but de promenade : le trottoir d'une maison du quartier autour de chez lui (sinon un point libre au hasard autour de lui), et le
        // chemin pour y aller (gardé dans `chemin`).
        bool ButDePromenade(out Vector3 but)
        {
            Vector3 centre = maison ? maison.Position : transform.position;
            var trottoirs = new List<Vector3>();
            foreach (var lot in QuartierResidentiel.Lots())
            {
                var p = QuartierResidentiel.Trottoir(lot);
                if (Plat(p - centre) <= rayonFlaner && Plat(p - transform.position) >= 8f) trottoirs.Add(p);
            }
            for (int essai = 0; essai < 6; essai++)
            {
                if (trottoirs.Count > 0) but = trottoirs[Random.Range(0, trottoirs.Count)];
                else
                {
                    var c = Random.insideUnitCircle * rayonFlaner;
                    but = QuartierResidentiel.AuSol(centre + new Vector3(c.x, 0f, c.y), centre.y);
                    if (Plat(but - transform.position) < 8f) continue;
                }
                if (!Chemin.Libre(but, rayon, ignores)) continue;
                if (Construire(but, null, chemin) && chemin.Count > 0) return true;
            }
            but = transform.position;
            return false;
        }

        static float Plat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up).magnitude;
    }
}
