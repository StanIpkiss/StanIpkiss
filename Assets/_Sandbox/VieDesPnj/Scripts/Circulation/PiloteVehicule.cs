using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE PNJ AU VOLANT (étape 2 de la circulation, 2026-11-16 ; Benjamin : « vraie conduite ») : il conduit le même VehiculeAMoteur que le
    // joueur, en dosant le gaz, le frein et le volant (IPiloteVehicule) ; jamais en déplaçant la voiture lui-même.
    //  - L'ITINÉRAIRE vient du réseau routier (ReseauRoutier.Itineraire) : sa voie, à droite, de carrefour en carrefour, jusqu'à la place.
    //  - Le VOLANT : il vise un point sur l'itinéraire, devant lui (plus loin quand il va vite), et braque pour y passer (poursuite pure :
    //    braquage = atan(2 × empattement × sin(angle) / distance visée)).
    //  - La VITESSE voulue est la plus petite de : la vitesse en ville ; celle du virage à venir ; celle qui permet de s'arrêter au
    //    carrefour (il y marque l'arrêt) ; celle qui permet de s'arrêter à la place ; celle qui laisse de la place devant (un obstacle,
    //    une voiture, un piéton : il freine, il attend).
    //  - Le joueur monte au volant : il lâche tout (la voiture est au joueur).
    public class PiloteVehicule : MonoBehaviour, IPiloteVehicule
    {
        [Header("Vitesses")]
        [SerializeField] float vitesseVilleKmh = 35f;
        [Tooltip("Vitesse dans le virage le plus serré (km/h).")]
        [SerializeField] float vitesseVirageKmh = 12f;
        [Tooltip("Angle de virage (degrés, sur la distance d'anticipation) où il est à la vitesse de virage.")]
        [SerializeField] float angleVirageSerre = 70f;
        [Tooltip("Il regarde les virages jusqu'à cette distance (m), plus 2 s de route.")]
        [SerializeField] float anticipation = 10f;
        [Tooltip("Freinage confortable (m/s²) : pour s'arrêter au carrefour, à la place, derrière un obstacle.")]
        [SerializeField] float freinConfort = 3f;
        [Tooltip("Vitesse en entrant dans la place (km/h).")]
        [SerializeField] float vitesseManoeuvreKmh = 6f;

        [Header("Volant")]
        [Tooltip("Distance du point visé (m) : à l'arrêt, puis en plus par m/s de vitesse.")]
        [SerializeField] float viseeMin = 3.5f;
        [SerializeField] float viseeParVitesse = 0.35f;
        [SerializeField] float viseeMax = 8f;

        [Header("Carrefours")]
        [Tooltip("Marquer l'arrêt aux BANDES D'ARRÊT peintes des carrefours (2026-11-16, Benjamin : « il doit s'arrêter au stop, la bande blanche au sol »).")]
        [SerializeField] bool marquerArret = true;
        [Tooltip("Où s'arrête l'avant de la voiture, avant la bande d'arrêt (m).")]
        [SerializeField] float avantLaBande = 0.3f;
        [Tooltip("Temps d'arrêt (s).")]
        [SerializeField] float tempsArret = 1.5f;

        [Header("Devant lui")]
        [Tooltip("Il garde au moins cette distance (m) avec ce qu'il y a devant.")]
        [SerializeField] float distanceSecurite = 2.5f;
        [Tooltip("Il regarde devant à cette distance (m), plus 1,5 s de route.")]
        [SerializeField] float regardDevant = 6f;

        [Header("Lecture (en Play)")]
        [SerializeField] string etat;
        [SerializeField] float vitesseVoulueKmh;

        VehiculeAMoteur vehicule;
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<float> cumul = new List<float>();
        // les arrêts aux carrefours : où (m sur l'itinéraire, le centre de la voiture), à quel carrefour (nœud), dans quel sens il arrive
        struct ArretCarrefour { public float s; public int noeud; public Vector3 direction; }
        readonly List<ArretCarrefour> arrets = new List<ArretCarrefour>();
        readonly List<Vector3> carrefours = new List<Vector3>();
        readonly List<int> noeudsArrets = new List<int>();

        // ───── La PRIORITÉ (2026-11-16, Benjamin : « une vraie circulation avec priorité à droite ; ajoute d'autres automobilistes ») ─────
        // Toutes les voitures conduites par un PNJ se voient (Tous). À sa bande d'arrêt, il marque l'arrêt, puis il ne passe que si :
        // personne n'est déjà DANS le carrefour, et aucune voiture n'arrive ou n'attend À SA DROITE (elle roule vers sa gauche). Si tout
        // le monde attend (quatre voitures, chacune a quelqu'un à sa droite), le premier arrivé passe après `blocage` s.
        public static readonly List<PiloteVehicule> Tous = new List<PiloteVehicule>();
        [Header("Priorité à droite")]
        [Tooltip("Une voiture à droite compte si elle est à moins de ça (m) de sa bande d'arrêt (ou si elle y attend).")]
        [SerializeField] float distancePriorite = 20f;
        [Tooltip("Tout le monde attend depuis ce temps (s) : le premier arrivé passe.")]
        [SerializeField] float blocage = 4f;
        public int NoeudVise => actif && prochainArret < arrets.Count ? arrets[prochainArret].noeud : -1;
        public Vector3 DirectionArrivee => prochainArret < arrets.Count ? arrets[prochainArret].direction : transform.forward;
        public float DistanceALaBande { get; private set; } = float.MaxValue;
        public bool AttendALaBande { get; private set; }
        public float ArriveALaBande { get; private set; } = -1f;
        public int NoeudEngage { get; private set; } = -1;
        Vector3 centreEngage;
        float rayonEngage;

        void OnEnable() { if (!Tous.Contains(this)) Tous.Add(this); }
        void OnDisable() => Tous.Remove(this);

        void Engager(int noeud)
        {
            var reseau = ReseauRoutier.Charge;
            NoeudEngage = noeud;
            if (reseau && noeud >= 0 && noeud < reseau.noeuds.Count) { centreEngage = reseau.noeuds[noeud].position; rayonEngage = reseau.RayonCarrefour(noeud); }
        }

        // null : il peut passer ; sinon pourquoi il attend.
        string QuiAPriorite(ArretCarrefour a)
        {
            foreach (var o in Tous)
            {
                if (o == this || !o || !o.actif) continue;
                if (o.NoeudEngage == a.noeud) return $"attend : {o.name} est dans le carrefour";
                if (o.NoeudVise != a.noeud) continue;
                if (!o.AttendALaBande && o.DistanceALaBande > distancePriorite) continue;
                // vient-il de ma droite ? (il roule vers ma gauche : angle de mon sens au sien ≈ −90°)
                float angle = Vector3.SignedAngle(a.direction, o.DirectionArrivee, Vector3.up);
                if (angle > -45f || angle < -135f) continue;
                // tout le monde attend : le premier arrivé passe
                if (o.AttendALaBande && ArriveALaBande >= 0f && ArriveALaBande < o.ArriveALaBande && Time.time - ArriveALaBande > blocage) continue;
                return $"priorité à droite : laisse passer {o.name}";
            }
            return null;
        }
        Collider[] miens;
        int index;
        int prochainArret;
        float arreteDepuis = -1f;
        bool actif;

        // Plus pressé que les autres (les Hill qui viennent voler) : sa vitesse en ligne droite ; 0 : celle de la ville.
        public float AllureKmh { get; set; }

        // CONDUITE ÉNERVÉE (2026-12-03, Benjamin : « ils respectent le code de la route : je les sème en 2 secondes, ils s'arrêtent au stop ;
        // une conduite plus énervée, plus sportive ») : ni arrêt aux bandes ni priorité à droite, virages pris `facteurVirageEnerve` fois
        // plus vite, freinage `facteurFreinEnerve` fois plus tard (il freine fort au dernier moment). Les obstacles devant lui restent
        // évités. Posée par la chasse des Hill (PatrouilleClan).
        public bool Enerve { get; set; }
        // ÉVITER (2026-12-03, Benjamin : « dès qu'il y a un obstacle, une personne, il s'arrête et attend ; l'IA doit prendre des initiatives,
        // dévier l'obstacle ») : quelque chose devant à moins de 12 m : il braque vers un côté libre (EvitementVehicule) au lieu de s'arrêter,
        // 1,2 s, puis reprend sa route ; aucun côté libre : il s'arrête comme avant. Les voitures des Hill.
        public bool Evite { get; set; }
        float angleEvitement = float.NaN, finEvitement;
        [Header("Conduite énervée (une poursuite)")]
        [Tooltip("Énervé : ses virages sont pris tant de fois plus vite.")]
        [SerializeField] float facteurVirageEnerve = 2.5f;
        [Tooltip("Énervé : il freine tant de fois plus fort (donc plus tard).")]
        [SerializeField] float facteurFreinEnerve = 2.5f;
        public bool Actif => actif;

        // (2026-11-17, audit : une voiture bloquée devant laissait son PNJ assis pour toujours) Depuis combien de secondes il est ARRÊTÉ
        // et attend : quelque chose devant lui, ou son tour au carrefour (après avoir marqué l'arrêt). 0 : il roule. ConducteurPnj
        // abandonne la voiture au-delà de son seuil. Valable seulement si ses commandes sont lues (pas quand le joueur a le volant).
        public float AttenteDevant => actif && debutAttente >= 0f && Time.time - derniereCommande < 0.5f ? Time.time - debutAttente : 0f;
        float debutAttente = -1f, derniereCommande = -1f;

        [Header("Mesure")]
        [Tooltip("Écrit aussi la mesure de conduite dans la Console toutes les 2 s (elle va toujours dans Logs/Tests/conduite_pnj.txt dans l'éditeur).")]
        [SerializeField] bool journalConsole;

        public bool Arrive { get; private set; }
        public IReadOnlyList<Vector3> Points => points;
        public Vector3 Vise { get; private set; }
        public float EcartVoie { get; private set; }
        public string Etat => etat;
        public ReseauRoutier.Place Destination { get; private set; }

        void Awake()
        {
            vehicule = GetComponent<VehiculeAMoteur>();
            if (vehicule) vehicule.Pilote = this;
            miens = GetComponentsInChildren<Collider>(true);
        }

        void OnDestroy()
        {
            if (vehicule && ReferenceEquals(vehicule.Pilote, this)) vehicule.Pilote = null;
        }

        // Part vers cette place. Faux : pas d'itinéraire.
        public bool Aller(ReseauRoutier.Place place)
        {
            var reseau = ReseauRoutier.Charge;
            Arrive = false;
            actif = false;
            recule = false;
            debutAttente = -1f;
            // garé nez dans une place ou une allée, la route derrière lui : il sort d'abord en MARCHE ARRIÈRE (étape 4, 2026-11-16)
            if (reseau && DoitReculer(reseau, place, out var sens))
            {
                recule = true;
                directionSortie = sens;
                departRecul = transform.position;
                placeApresRecul = place;
                actif = true;
                Destination = place;
                etat = "sort en marche arrière";
                return true;
            }
            return Lancer(reseau, place);
        }

        // ───── Sortir en marche arrière ─────
        // Garé le nez vers un garage ou le fond d'un parking, il recule en braquant pour se remettre dans le sens de la route (celui qui
        // mène le plus court à sa destination), puis repart en marche avant. Jamais deux fois de suite (un trajet dont le début reste
        // derrière lui après la marche arrière est pris tel quel).
        [Header("Sortir en marche arrière")]
        [Tooltip("Il recule au plus de cette distance (m).")]
        [SerializeField] float reculMax = 11f;
        [Tooltip("Vitesse en marche arrière (km/h).")]
        [SerializeField] float vitesseReculKmh = 6f;
        bool recule;
        Vector3 directionSortie, departRecul;
        ReseauRoutier.Place placeApresRecul;

        bool DoitReculer(ReseauRoutier reseau, ReseauRoutier.Place place, out Vector3 sens)
        {
            sens = transform.forward;
            if (Enerve) return false;   // (en chasse : jamais de marche arrière ; 1er essai : −1,5 m/s, il reculait à chaque nouveau but)
            if (!reseau.Itineraire(transform.position, transform.forward, place, points, carrefours, noeudsArrets) || points.Count < 2) return false;
            // le point de l'itinéraire à 6 m : derrière lui ?
            Vector3 p = transform.position, cible = points[points.Count - 1];
            float l = 0f;
            for (int i = 1; i < points.Count; i++) { l += Plat(points[i] - points[i - 1]); if (l >= 6f) { cible = points[i]; break; } }
            if (Vector3.Dot(cible - p, transform.forward) > -1f) return false;
            // le sens de la route le plus court vers la destination
            if (!reseau.PlusProche(p, out int t, out _, out float s, out _)) return false;
            reseau.SurAxe(t, s, out var tangente);
            float longueurAvec(Vector3 avant)
            {
                if (!reseau.Itineraire(p, avant, place, points, carrefours, noeudsArrets)) return float.MaxValue;
                float total = 0f;
                for (int i = 1; i < points.Count; i++) total += Plat(points[i] - points[i - 1]);
                return total;
            }
            sens = longueurAvec(tangente) <= longueurAvec(-tangente) ? tangente : -tangente;
            return true;
        }

        // En marche arrière : braquer pour que le NEZ tourne vers « directionSortie » (en reculant, le braquage tourne la voiture dans
        // l'autre sens) ; fini quand il est dans le sens (25°), qu'il a reculé reculMax ou que quelque chose est derrière lui.
        void Reculer(VehiculeAMoteur v, out float gaz, out float frein, out float tourner)
        {
            gaz = 0f; frein = 0f; tourner = 0f;
            float angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(transform.forward, Vector3.up), directionSortie, Vector3.up);
            float recul = Plat(transform.position - departRecul);
            bool derriere = false;
            foreach (var c in Physics.OverlapBox(transform.position - transform.forward * 3.6f + Vector3.up * 1.05f, new Vector3(0.95f, 0.55f, 0.8f), transform.rotation, ~0, QueryTriggerInteraction.Ignore))
                if (c && !(c is TerrainCollider) && !c.GetComponent<SolMarchable>() && !c.transform.IsChildOf(transform)) { derriere = true; Obstacle = c.name; break; }
            if (Mathf.Abs(angle) < 25f || recul >= reculMax || derriere)
            {
                // fini : frein, puis le trajet en marche avant
                if (Mathf.Abs(v.Vitesse) > 0.2f) { frein = 1f; return; }
                recule = false;
                if (!Lancer(ReseauRoutier.Charge, placeApresRecul)) { actif = false; etat = "pas d'itinéraire"; }
                return;
            }
            etat = "sort en marche arrière";
            tourner = -Mathf.Sign(angle) * Mathf.Clamp01(Mathf.Abs(angle) / 40f);
            float voulue = -vitesseReculKmh / 3.6f;
            if (v.Vitesse > voulue + 0.2f) gaz = -0.6f;
            else if (v.Vitesse < voulue - 0.3f) frein = 0.4f;
        }

        bool Lancer(ReseauRoutier reseau, ReseauRoutier.Place place)
        {
            Arrive = false;
            actif = false;
            if (!reseau || !reseau.Itineraire(transform.position, transform.forward, place, points, carrefours, noeudsArrets) || points.Count < 2)
            {
                etat = "pas d'itinéraire";
                return false;
            }
            cumul.Clear();
            float total = 0f;
            for (int i = 0; i < points.Count; i++)
            {
                if (i > 0) total += Plat(points[i] - points[i - 1]);
                cumul.Add(total);
            }
            // les bandes d'arrêt (des points de l'itinéraire, rendus par Itineraire) : le CENTRE de la voiture s'arrête à 2,7 m (son avant)
            // + avantLaBande avant chacune
            arrets.Clear();
            for (int k = 0; k < carrefours.Count; k++)
            {
                var c = carrefours[k];
                int meilleur = 0;
                float d = float.MaxValue;
                for (int i = 0; i < points.Count; i++) { float e = Plat(points[i] - c); if (e < d) { d = e; meilleur = i; } }
                float s = cumul[meilleur] - 2.7f - avantLaBande;
                Vector3 dir = Vector3.ProjectOnPlane(points[Mathf.Min(meilleur + 1, points.Count - 1)] - points[Mathf.Max(meilleur - 1, 0)], Vector3.up).normalized;
                if (s > 1f) arrets.Add(new ArretCarrefour { s = s, noeud = k < noeudsArrets.Count ? noeudsArrets[k] : -1, direction = dir });
            }
            arrets.Sort((x, y) => x.s.CompareTo(y.s));
            NoeudEngage = -1;
            AttendALaBande = false;
            DistanceALaBande = float.MaxValue;
            index = 0;
            prochainArret = 0;
            arreteDepuis = -1f;
            debutAttente = -1f;
            Destination = place;
            actif = true;
            etat = "roule";
            return true;
        }

        public void Arreter() { actif = false; etat = "arrêté"; debutAttente = -1f; }

        public bool Commandes(VehiculeAMoteur v, out float gaz, out float frein, out float tourner)
        {
            gaz = 0f; frein = 0f; tourner = 0f;
            derniereCommande = Time.time;
            if (actif && recule) { debutAttente = -1f; Reculer(v, out gaz, out frein, out tourner); return true; }
            if (!actif || points.Count < 2)
            {
                debutAttente = -1f;
                frein = 1f;   // garé : frein à main
                return true;
            }
            float vitesse = v.Vitesse;

            // où il en est sur l'itinéraire (il avance, ne recule jamais)
            Vector3 p = transform.position;
            float meilleur = float.MaxValue, s = cumul[index];
            int fin = Mathf.Min(points.Count - 1, index + 8);
            for (int i = index; i < fin; i++)
            {
                Vector3 a = points[i], b = points[i + 1];
                Vector3 ab = Vector3.ProjectOnPlane(b - a, Vector3.up);
                float l = ab.magnitude;
                float t = l > 1e-4f ? Mathf.Clamp01(Vector3.Dot(Vector3.ProjectOnPlane(p - a, Vector3.up), ab) / (l * l)) : 0f;
                float d = Plat(a + ab * t - p);
                if (d < meilleur) { meilleur = d; index = i; s = cumul[i] + l * t; }
            }
            float total = cumul[cumul.Count - 1];
            float reste = total - s;
            sCourant = s;
            // (mesure) l'écart à son itinéraire, + : à droite de sa voie, − : à gauche (vers le milieu de la route)
            {
                Vector3 a = points[index], b = points[Mathf.Min(index + 1, points.Count - 1)];
                Vector3 dir = Vector3.ProjectOnPlane(b - a, Vector3.up).normalized;
                Vector3 droite = new Vector3(dir.z, 0f, -dir.x);
                EcartVoie = Vector3.Dot(Vector3.ProjectOnPlane(p - a, Vector3.up), droite);
            }

            // le volant : poursuite pure
            float visee = Mathf.Clamp(viseeMin + viseeParVitesse * Mathf.Abs(vitesse), viseeMin, viseeMax);
            Vise = Au(Mathf.Min(total, s + visee));
            Vector3 local = transform.InverseTransformPoint(Vise);
            float angle = Mathf.Atan2(local.x, Mathf.Max(0.01f, local.z));
            if (local.z < 0f) angle = Mathf.Sign(local.x) * Mathf.PI / 2f;   // derrière lui : braquage à fond du bon côté
            float braquage = Mathf.Atan(2f * v.Empattement * Mathf.Sin(angle) / Mathf.Max(1f, visee)) * Mathf.Rad2Deg;
            tourner = Mathf.Clamp(braquage / Mathf.Max(1f, v.BraquagePossible), -1f, 1f);

            // la vitesse voulue
            float vVille = (AllureKmh > 0f ? AllureKmh : vitesseVilleKmh) / 3.6f, voulue = vVille;
            float porteeVirage = anticipation + Mathf.Abs(vitesse) * 2f;
            float virage = AngleDevant(s, porteeVirage);
            float vVirage = vitesseVirageKmh * (Enerve ? facteurVirageEnerve : 1f), freinVoulu = freinConfort * (Enerve ? facteurFreinEnerve : 1f);
            voulue = Mathf.Min(voulue, Mathf.Lerp(vVille, vVirage / 3.6f, Mathf.Clamp01(virage / angleVirageSerre)));
            // la place : on s'arrête dessus (et on y entre doucement)
            voulue = Mathf.Min(voulue, Mathf.Sqrt(2f * freinVoulu * Mathf.Max(0f, reste - 0.3f)));
            if (reste < 6f) voulue = Mathf.Min(voulue, Mathf.Max(vitesseManoeuvreKmh / 3.6f * Mathf.Clamp01(reste / 2f), reste > 0.4f ? 0.6f : 0f));
            // le carrefour : marquer l'arrêt, puis la priorité à droite
            etat = "roule";
            AttendALaBande = false;
            DistanceALaBande = float.MaxValue;
            if (NoeudEngage >= 0 && Plat(p - centreEngage) > rayonEngage + 3f) NoeudEngage = -1;   // sorti du carrefour
            if (marquerArret && !Enerve && prochainArret < arrets.Count)
            {
                var a = arrets[prochainArret];
                float jusqua = a.s - s;
                DistanceALaBande = jusqua;
                if (jusqua < -2f) { Engager(a.noeud); prochainArret++; arreteDepuis = -1f; }   // passé (une voiture devant l'a fait attendre plus loin)
                else
                {
                    voulue = Mathf.Min(voulue, Mathf.Sqrt(2f * freinConfort * Mathf.Max(0f, jusqua)));
                    if (jusqua < 1.5f && Mathf.Abs(vitesse) < 0.4f)
                    {
                        AttendALaBande = true;
                        if (arreteDepuis < 0f) { arreteDepuis = Time.time; ArriveALaBande = Time.time; }
                        string attente = Time.time - arreteDepuis < tempsArret ? "marque l'arrêt" : QuiAPriorite(a);
                        if (attente == null)
                        {
                            Engager(a.noeud);
                            prochainArret++;
                            arreteDepuis = -1f;
                            AttendALaBande = false;
                        }
                        else { etat = attente; voulue = 0f; }
                    }
                }
            }
            // devant lui
            float libre = DevantLibre(Mathf.Abs(vitesse));
            bool evite = false;
            if (Evite && libre < 12f)
            {
                if (!(Time.time < finEvitement))
                {
                    float a = EvitementVehicule.DirectionLibre(transform, 2.7f, 1.0f, Mathf.Max(6f, libre + 6f), local.x);
                    if (!float.IsNaN(a)) { angleEvitement = a; finEvitement = Time.time + 1.2f; }
                }
                evite = Time.time < finEvitement && !float.IsNaN(angleEvitement);
            }
            else if (Evite && Time.time < finEvitement && !float.IsNaN(angleEvitement)) evite = true;
            if (evite)
            {
                // il braque vers le côté libre et garde de l'allure
                tourner = Mathf.Clamp(angleEvitement * 0.9f / Mathf.Max(5f, v.BraquagePossible), -1f, 1f);
                voulue = Mathf.Min(voulue, Mathf.Max(vVille * 0.6f, 5f));
                etat = $"évite « {Obstacle} »";
            }
            else if (libre < float.MaxValue)
            {
                voulue = Mathf.Min(voulue, Mathf.Sqrt(2f * freinVoulu * Mathf.Max(0f, libre - distanceSecurite)));
                if (libre < distanceSecurite + 0.5f) { voulue = 0f; etat = "attend (devant)"; }
            }
            // arrêté à attendre (devant lui, ou son tour au carrefour après l'arrêt marqué) : depuis quand
            bool attend = Mathf.Abs(vitesse) < 0.5f
                          && (libre < distanceSecurite + 0.5f || (AttendALaBande && arreteDepuis >= 0f && Time.time - arreteDepuis >= tempsArret));
            if (!attend) debutAttente = -1f;
            else if (debutAttente < 0f) debutAttente = Time.time;
            vitesseVoulueKmh = voulue * 3.6f;
            if (Time.time >= prochaineMesure) Mesurer(vitesse, voulue, virage, libre);

            // arrivé
            if (reste < 0.5f && Mathf.Abs(vitesse) < 0.3f)
            {
                actif = false;
                Arrive = true;
                etat = "garé";
                frein = 1f;
                return true;
            }

            // les pédales
            float ecart = voulue - vitesse;
            if (ecart > 0.2f) gaz = Mathf.Clamp(ecart / 2f, 0.25f, 1f);
            else if (ecart < -0.3f || voulue < 0.05f) frein = Mathf.Clamp(-ecart / 2f, voulue < 0.05f ? 0.6f : 0.15f, 1f);
            return true;
        }

        // Le point de l'itinéraire à l'abscisse s.
        Vector3 Au(float s)
        {
            for (int i = 0; i + 1 < points.Count; i++)
                if (s <= cumul[i + 1]) return Vector3.Lerp(points[i], points[i + 1], cumul[i + 1] > cumul[i] ? (s - cumul[i]) / (cumul[i + 1] - cumul[i]) : 0f);
            return points[points.Count - 1];
        }

        // Le plus grand changement de direction entre ici et « portee » m plus loin (degrés).
        float AngleDevant(float s, float portee)
        {
            Vector3 dir0 = Vector3.ProjectOnPlane(Au(s + 2f) - Au(s), Vector3.up);
            float pire = 0f;
            for (float d = 4f; d <= portee; d += 2f)
            {
                Vector3 dir = Vector3.ProjectOnPlane(Au(s + d + 2f) - Au(s + d), Vector3.up);
                if (dir.sqrMagnitude < 1e-4f || dir0.sqrMagnitude < 1e-4f) continue;
                pire = Mathf.Max(pire, Vector3.Angle(dir0, dir));
            }
            return pire;
        }

        // La distance (m, depuis l'avant de la voiture) jusqu'à ce qui le gêne SUR SON CHEMIN ; MaxValue : rien. (2026-11-16, Benjamin :
        // « il s'arrête dans un virage » : avant, une boîte tout droit devant le capot, qui touchait le coin de la rue dans un virage.)
        // Des boîtes de sa largeur, posées le long de l'itinéraire tous les 1,5 m, tournées comme lui.
        public string Obstacle { get; private set; }
        float sCourant;

        float DevantLibre(float vitesse)
        {
            Obstacle = null;
            if (points.Count < 2) return float.MaxValue;
            float portee = regardDevant + vitesse * 1.5f;
            const float Avant = 2.7f;   // du centre à l'avant de la voiture
            var demi = new Vector3(0.95f, 0.55f, 0.8f);
            float total = cumul[cumul.Count - 1];
            for (float d = Avant + 0.8f; d <= Avant + portee && sCourant + d <= total + 0.5f; d += 1.5f)
            {
                Vector3 centre = Au(sCourant + d), apres = Au(sCourant + d + 1f);
                Vector3 dir = Vector3.ProjectOnPlane(apres - centre, Vector3.up);
                var rot = dir.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(dir) : transform.rotation;
                int n = Physics.OverlapBoxNonAlloc(centre + Vector3.up * 1.05f, demi, touches, rot, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var c = touches[i];
                    if (!c || c is TerrainCollider || c.GetComponent<SolMarchable>() || c.transform.IsChildOf(transform)) continue;
                    bool mien = false;
                    foreach (var m in miens) if (m == c) { mien = true; break; }
                    if (mien) continue;
                    Obstacle = c.name;
                    return Mathf.Max(0f, d - Avant - 0.8f);
                }
            }
            return float.MaxValue;
        }

        static readonly Collider[] touches = new Collider[16];

        // (l'ancienne détection, tout droit devant : gardée pour comparer, plus utilisée)
        float DevantToutDroit(float vitesse)
        {
            float portee = regardDevant + vitesse * 1.5f;
            Vector3 avant = transform.forward;
            Vector3 depart = transform.position + Vector3.up * 1f;
            var demi = new Vector3(0.95f, 0.45f, 0.1f);
            float plusPres = float.MaxValue;
            foreach (var impact in Physics.BoxCastAll(depart, demi, avant, transform.rotation, portee + 3f, ~0, QueryTriggerInteraction.Ignore))
            {
                var c = impact.collider;
                if (!c || c is TerrainCollider || c.GetComponent<SolMarchable>()) continue;
                bool mien = false;
                foreach (var m in miens) if (m == c) { mien = true; break; }
                if (mien || c.transform.IsChildOf(transform)) continue;
                // la distance depuis l'avant de la voiture (le centre est à ~2,7 m de l'avant)
                float d = impact.distance - 2.7f;
                if (impact.distance <= 0f) d = 0f;
                if (d < plusPres) plusPres = d;
            }
            return plusPres;
        }

        // ───── Mesure (2026-11-16, Benjamin : « rien ne va quand il conduit : il s'arrête au mauvais moment, dans un virage, prend la
        // mauvaise voie ») : toutes les 2 s, dans la console et dans Logs/Tests/conduite_pnj.txt (éditeur) : vitesse et vitesse voulue, ce
        // qui la limite (virage, obstacle et son nom), l'écart à l'itinéraire, et sa place sur la route : de quel côté de l'axe dans son
        // sens de marche (DROIT = bon côté), à quelle distance, la voie attendue.
        float prochaineMesure;
        static System.IO.StreamWriter journal;

        void Mesurer(float vitesse, float voulue, float virage, float libre)
        {
            prochaineMesure = Time.time + 2f;
            string route = "";
            var reseau = ReseauRoutier.Charge;
            if (reseau && reseau.PlusProche(transform.position, out int t, out _, out float s, out Vector3 surAxe))
            {
                reseau.SurAxe(t, s, out var dirAxe);
                Vector3 avant = Vector3.Dot(transform.forward, dirAxe) >= 0f ? dirAxe : -dirAxe;
                Vector3 droite = new Vector3(avant.z, 0f, -avant.x);
                float cote = Vector3.Dot(Vector3.ProjectOnPlane(transform.position - surAxe, Vector3.up), droite);
                route = $" | route : {Mathf.Abs(cote):0.0} m de l'axe côté {(cote >= 0f ? "DROIT" : "GAUCHE")}, voie attendue {reseau.Decalage(reseau.troncons[t]):0.0} m (demi-chaussée {reseau.troncons[t].demiChaussee:0.0})";
            }
            string ligne = $"{name} : {vitesse * 3.6f:0} km/h (voulue {voulue * 3.6f:0}) {etat} | virage {virage:0}° | "
                           + $"{(libre < float.MaxValue ? $"obstacle « {Obstacle} » à {libre:0.0} m" : "rien devant")} | écart à l'itinéraire {EcartVoie:+0.0;-0.0} m{route}"
                           + $"{(AttenteDevant > 0f ? $" | arrêté depuis {AttenteDevant:0} s" : "")}";
            // (2026-11-17, audit) la Console seulement si on la demande (avant : une ligne toutes les 2 s par voiture, même hors éditeur)
            if (journalConsole) Debug.Log("Circulation (conduite) : " + ligne, this);
#if UNITY_EDITOR
            try
            {
                if (journal == null)
                {
                    System.IO.Directory.CreateDirectory("Logs/Tests");
                    journal = new System.IO.StreamWriter("Logs/Tests/conduite_pnj.txt", false) { AutoFlush = true };
                    // un seul abonnement (avant : un de plus à chaque Play, sans rechargement des scripts)
                    UnityEditor.EditorApplication.playModeStateChanged -= FermerJournal;
                    UnityEditor.EditorApplication.playModeStateChanged += FermerJournal;
                }
                journal.WriteLine($"{Time.time,7:0.0}s {ligne}");
            }
            catch (System.Exception) { }
#endif
        }

#if UNITY_EDITOR
        static void FermerJournal(UnityEditor.PlayModeStateChange e)
        {
            if (e != UnityEditor.PlayModeStateChange.ExitingPlayMode) return;
            journal?.Dispose();
            journal = null;
        }
#endif

        static float Plat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up).magnitude;
    }
}
