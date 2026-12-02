using UnityEngine;

namespace Ranch
{
    // La remorque à bétail (2 places). Elle est indépendante du pick-up : on recule le pick-up
    // devant elle et [E] l'accroche (elle suit alors le pick-up) ; [E] la décroche.
    // Accrochée ou non, on y fait monter les bêtes menées au licol, et descendre en les visant.
    // (2026-12-02, Benjamin : « je ne peux pas l'accrocher sur le véhicule, elle reste en l'air ») : elle s'accroche à N'IMPORTE QUEL
    // véhicule (le pick-up 4x4 de John n'est pas une Camionnette : il n'avait pas d'attelage) ; son attelage est le sien s'il en a un, sinon
    // un point à l'arrière de sa carrosserie ; accrochée, elle suit le relief (essieu au sol, penchée) ; décrochée, elle se pose au sol.
    public class Remorque : MonoBehaviour, IInteractif, ITransportePoules
    {
        [Tooltip("Le pick-up réglé d'avance (tutoriel). Vide : le véhicule garé devant elle.")]
        [SerializeField] Camionnette pickUp;
        // Le véhicule devant elle (à qui elle s'accroche) ou auquel elle est accrochée.
        Vehicule tracteur;
        Transform attelageTracteur;
        [Tooltip("Point d'attache, à l'avant du timon : il vient se placer sur l'attelage du pick-up.")]
        [SerializeField] Transform attache;
        [Tooltip("Où se tiennent les bêtes transportées (une place par bête).")]
        [SerializeField] Transform[] placesBetes;
        [Tooltip("Distance max entre l'attelage du pick-up et l'attache pour pouvoir accrocher (m).")]
        [SerializeField] float distanceAccroche = 4f;

        [Tooltip("Où se tiennent les poules transportées (une place par poule). Vide : elles se tiennent à côté des places des bêtes.")]
        [SerializeField] Transform[] placesPoules;
        [Tooltip("Combien de poules la remorque peut porter (en plus des bêtes).")]
        [SerializeField, Min(0)] int poulesMax = 4;

        Bovin[] betes;
        // (2026-12-02) les chevaux, une place de bête chacun (ChevalRemorque)
        Cheval[] chevaux;
        Poule[] poules;
        Collider[] colliders;

        public bool Accrochee { get; private set; }
        // Combien de bêtes elle transporte (la fiche du concessionnaire).
        public int PlacesBetes => placesBetes != null ? placesBetes.Length : 0;
        // Les bêtes dans la remorque (cases vides : null).
        public Bovin[] Betes => betes;
        public Collider CorpsPickUp => tracteur ? tracteur.Corps : corpsTracteur;
        public Collider CorpsDuVehicule => CorpsPickUp;

        // Attelée pour de bon au véhicule de quelqu'un d'autre (les hommes des Hill : VolDeBetes) : elle en est l'enfant, le joueur ne la
        // décroche pas.
        Collider corpsTracteur;
        public void Atteler(Vehicule tracteur)
        {
            corpsTracteur = tracteur.Corps;
            transform.SetParent(tracteur.transform, true);
            if (!corpsTracteur) return;
            foreach (var c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, corpsTracteur, true);
        }

        public bool APlace => PlaceLibre() >= 0;
        public int NombreBetes
        {
            get { int n = 0; foreach (var b in betes) if (b) n++; return n; }
        }

        // Toutes les bêtes descendent, libres, derrière elle.
        public void ToutDecharger()
        {
            for (int i = 0; i < chevaux.Length; i++) if (chevaux[i]) DechargerCheval(chevaux[i]);
            for (int i = 0; i < betes.Length; i++)
            {
                if (!betes[i]) continue;
                Vector3 sol = transform.TransformPoint(new Vector3(i % 2 == 0 ? -0.8f : 0.8f, 0f, -3.5f - 1.6f * (i / 2)));
                sol.y = transform.position.y;
                betes[i].DescendreLibre(sol);
                betes[i] = null;
            }
        }

        // Un PNJ y fait monter la bête qu'il mène (faux : pleine).
        public bool ChargerParPnj(Bovin bete)
        {
            int place = PlaceLibre();
            if (place < 0 || !bete) return false;
            betes[place] = bete;
            bete.MonterDans(this, placesBetes[place]);
            return true;
        }

        void Awake()
        {
            if (placesBetes == null) placesBetes = new Transform[0];   // (audit 2026-12-02 : une remorque sans places ne plante pas)
            betes = new Bovin[placesBetes.Length];
            chevaux = new Cheval[placesBetes.Length];
            poules = new Poule[poulesMax];
            colliders = GetComponentsInChildren<Collider>();
        }

        // Le pick-up roule à travers sa propre remorque sans s'y bloquer. Sans pick-up réglé : le véhicule garé devant elle (ChercherPickUp).
        void Start()
        {
            if (corpsTracteur) return;
            if (pickUp) Choisir(pickUp);
            // posée par le debug, achetée : au sol (elle restait en l'air, sur le toit qu'un rayon avait touché)
            else if (!transform.parent) PoserAuSol();
        }

        void Choisir(Vehicule v)
        {
            if (v == tracteur) return;
            if (tracteur && tracteur.Corps) foreach (var c in colliders) Physics.IgnoreCollision(c, tracteur.Corps, false);
            tracteur = v;
            attelageTracteur = v ? AttelageDe(v) : null;
            if (tracteur && tracteur.Corps) foreach (var c in colliders) Physics.IgnoreCollision(c, tracteur.Corps, true);
        }

        // L'attelage d'un véhicule : celui de la Camionnette ; sinon un point créé à l'arrière de sa carrosserie (au milieu, à 55 cm du sol,
        // 15 cm derrière le pare-chocs), mesuré une fois sur ses rendus.
        static Transform AttelageDe(Vehicule v)
        {
            if (v is Camionnette c && c.Attelage) return c.Attelage;
            var existant = v.transform.Find("AttelageRemorque");
            if (existant) return existant;
            float arriere = 0f;
            bool trouve = false;
            foreach (var r in v.GetComponentsInChildren<MeshRenderer>())
            {
                var b = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var coin = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    float z = v.transform.InverseTransformPoint(coin).z;
                    if (!trouve || z < arriere) arriere = z;
                    trouve = true;
                }
            }
            if (!trouve) arriere = -2.5f;
            var point = new GameObject("AttelageRemorque").transform;
            point.SetParent(v.transform, false);
            point.localPosition = new Vector3(0f, 0.55f, arriere - 0.15f);
            return point;
        }

        int PlaceLibre()
        {
            for (int i = 0; i < betes.Length; i++) if (!betes[i] && !chevaux[i]) return i;
            return -1;
        }
        int PlacePouleLibre() => System.Array.FindIndex(poules, p => !p);

        // Les poules dans la remorque.
        public int NombrePoules
        {
            get
            {
                int n = 0;
                foreach (var poule in poules) if (poule) n++;
                return n;
            }
        }

        // Où se tient la poule n° « index » : sa place, sinon à côté de la place d'une bête (décalée selon son rang).
        void PlaceDePoule(int index, out Transform parent, out Vector3 local)
        {
            if (placesPoules != null && index < placesPoules.Length && placesPoules[index])
            {
                parent = placesPoules[index];
                local = Vector3.zero;
                return;
            }
            parent = placesBetes.Length > 0 ? placesBetes[index % placesBetes.Length] : transform;
            int rang = placesBetes.Length > 0 ? index / placesBetes.Length : index;
            local = new Vector3(rang % 2 == 0 ? -0.6f : 0.6f, 0f, 0.6f);
        }

        // Une poule reprise dans les bras (ou détruite) : sa place se libère.
        public void RetirerPoule(Poule poule)
        {
            int place = System.Array.IndexOf(poules, poule);
            if (place >= 0) poules[place] = null;
        }

        bool PickUpAPortee
        {
            get
            {
                ChercherPickUp();
                return tracteur && attelageTracteur && !tracteur.EstConduite &&
                       Vector3.Distance(attelageTracteur.position, attache.position) <= distanceAccroche;
            }
        }

        // Pas accrochée : le véhicule dont l'arrière (son attelage) est le plus près de son attache, à « distanceAccroche » au plus
        // (cherché au plus deux fois par seconde). Pas un véhicule qui tire déjà une remorque.
        float prochaineRecherche;
        void ChercherPickUp()
        {
            if (Accrochee || corpsTracteur || Time.time < prochaineRecherche) return;
            prochaineRecherche = Time.time + 0.5f;
            Vehicule meilleur = null;
            float meilleure = distanceAccroche;
            foreach (var v in FindObjectsByType<Vehicule>(FindObjectsSortMode.None))
            {
                if (!v || !v.gameObject.activeInHierarchy || v.transform.IsChildOf(transform) || v.GetComponentInChildren<Remorque>() ) continue;
                // (au plus près d'abord, sans créer d'attelage sur des véhicules lointains)
                if ((v.transform.position - attache.position).sqrMagnitude > 12f * 12f) continue;
                float d = Vector3.Distance(AttelageDe(v).position, attache.position);
                if (d <= meilleure) { meilleure = d; meilleur = v; }
            }
            if (meilleur) Choisir(meilleur);
        }

        // Posée au sol (le vrai sol où l'on marche : relief, route), droite. Une remorque posée par le debug, achetée, ou décrochée.
        void PoserAuSol()
        {
            Vector3 p = transform.position;
            p.y = TerrainJeu.SolOuRoute(p, p.y, transform);
            transform.SetPositionAndRotation(p, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            Physics.SyncTransforms();
        }

        // Accrochée : elle suit le relief, son essieu (son origine) au sol, penchée entre lui et l'attelage (comme celle des Hill, VolDeBetes).
        float hauteurBase, hauteurRelief, penteRelief;
        void LateUpdate()
        {
            if (!Accrochee || corpsTracteur || !tracteur || !attelageTracteur) return;
            Vector3 avant = tracteur.transform.position;
            float solAvant = TerrainJeu.SolOuRoute(avant, avant.y, tracteur.transform), solEssieu = TerrainJeu.SolOuRoute(transform.position, avant.y, tracteur.transform);
            float longueur = Mathf.Max(1f, Vector3.ProjectOnPlane(attelageTracteur.position - transform.position, Vector3.up).magnitude);
            float k = 1f - Mathf.Exp(-8f * Time.deltaTime);
            hauteurRelief = Mathf.Lerp(hauteurRelief, Mathf.Clamp(solEssieu - solAvant, -1.5f, 1.5f), k);
            penteRelief = Mathf.Lerp(penteRelief, Mathf.Clamp(Mathf.Atan2(solEssieu - solAvant, longueur) * Mathf.Rad2Deg, -12f, 12f), k);
            var t = transform;
            t.localPosition = new Vector3(t.localPosition.x, hauteurBase + hauteurRelief, t.localPosition.z);
            t.localRotation = Quaternion.Euler(penteRelief, 0f, 0f);
        }

        // Le cheval mené à la longe (null : aucun).
        static Cheval ChevalMene(Mains mains) => mains.Inventaire.EnMain is Longe longe && longe.Tenue ? longe.Cheval : null;

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (mains.PouleTenue)
            {
                if (PlacePouleLibre() < 0) return "La remorque est pleine de poules";
                peutAgir = true;
                return "Mettre la poule dans la remorque";
            }
            if (mains.BeteMenee)
            {
                if (PlaceLibre() < 0) return "La remorque est pleine";
                peutAgir = true;
                return $"Faire monter {mains.BeteMenee.Nom} dans la remorque";
            }
            var cheval = ChevalMene(mains);
            if (cheval)
            {
                if (PlaceLibre() < 0) return "La remorque est pleine";
                peutAgir = true;
                return $"Faire monter {cheval.Nom} dans la remorque";
            }
            if (Accrochee)
            {
                peutAgir = !tracteur || !tracteur.EstConduite;
                return "Décrocher la remorque";
            }
            if (!PickUpAPortee) return "Recule le pick-up devant la remorque pour l'accrocher";
            if (tracteur is Camionnette c && c.GareeAuStock) return "Éloigne d'abord le pick-up du stock pour accrocher la remorque";
            peutAgir = true;
            return "Accrocher la remorque au pick-up";
        }

        public void Interagir(Mains mains)
        {
            if (mains.PouleTenue)
            {
                int rang = PlacePouleLibre();
                if (rang < 0) return;
                PlaceDePoule(rang, out var parent, out var local);
                poules[rang] = mains.PouleTenue;
                poules[rang].MonterDans(this, parent, local);
            }
            else if (mains.BeteMenee)
            {
                int place = PlaceLibre();
                betes[place] = mains.BeteMenee;
                betes[place].MonterDans(this, placesBetes[place]);
            }
            else if (ChevalMene(mains) is Cheval cheval)
            {
                int place = PlaceLibre();
                if (place < 0) return;
                chevaux[place] = cheval;
                cheval.MonterDans(this, placesBetes[place]);
                Debug.Log($"Ranch : remorque {name} : {cheval.name} monte dedans (place {place}).", this);
            }
            else if (Accrochee) Decrocher();
            else Accrocher();
        }

        // Alignée sur le pick-up, l'attache posée sur l'attelage, puis elle le suit.
        void Accrocher()
        {
            if (!tracteur || !attelageTracteur) return;
            transform.rotation = Quaternion.Euler(0f, tracteur.transform.eulerAngles.y, 0f);
            transform.position += attelageTracteur.position - attache.position;
            transform.SetParent(tracteur.transform, true);
            hauteurBase = transform.localPosition.y;
            hauteurRelief = penteRelief = 0f;
            Accrochee = true;
            if (tracteur is Camionnette c) c.RemorqueAccrochee = this;
            Debug.Log($"Ranch : remorque {name} accrochée à {tracteur.name} (attelage {attelageTracteur.name}).", this);
        }

        void Decrocher()
        {
            transform.SetParent(null, true);
            Accrochee = false;
            if (tracteur is Camionnette c) c.RemorqueAccrochee = null;
            PoserAuSol();
        }

        // Le cheval descend à côté de la remorque, libre (on lui rattache la longe).
        public void DechargerCheval(Cheval cheval)
        {
            int place = System.Array.IndexOf(chevaux, cheval);
            if (place < 0 || !cheval) return;
            // (audit 2026-12-02) la place de descente AVANT de vider la case : sinon il descendait toujours à l'origine de la remorque
            Vector3 descente = PlaceDescenteCheval(cheval);
            chevaux[place] = null;
            cheval.DescendreA(descente, transform.rotation);
            Debug.Log($"Ranch : remorque {name} : {cheval.name} descend.", this);
        }

        // À 2,5 m sur le côté de sa place (comme une bête), au sol.
        public Vector3 PlaceDescenteCheval(Cheval cheval)
        {
            int place = System.Array.IndexOf(chevaux, cheval);
            Vector3 p = (place >= 0 ? placesBetes[place].position : transform.position) - transform.right * 2.5f;
            p.y = transform.position.y;
            return p;
        }

        // La bête descend à côté de la remorque, au licol du joueur.
        public void Decharger(Bovin bete, Mains mains)
        {
            int place = System.Array.IndexOf(betes, bete);
            if (place < 0) return;
            Vector3 sol = placesBetes[place].position - transform.right * 2.5f;
            sol.y = transform.position.y;
            bete.DescendreA(sol, mains);
            betes[place] = null;
        }
    }
}
