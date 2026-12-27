using UnityEngine;

namespace Ranch
{
    // La remorque à bétail (2 places). Elle est indépendante du pick-up : on recule le pick-up
    // devant elle et [E] l'accroche (elle suit alors le pick-up) ; [E] la décroche.
    // Accrochée ou non, on y fait monter les bêtes menées au licol, et descendre en les visant.
    // (2026-12-02, Benjamin : « je ne peux pas l'accrocher sur le véhicule, elle reste en l'air ») : elle s'accroche à N'IMPORTE QUEL
    // véhicule (le pick-up 4x4 de John n'est pas une Camionnette : il n'avait pas d'attelage) ; son attelage est le sien s'il en a un, sinon
    // un point à l'arrière de sa carrosserie ; accrochée, elle suit le relief (essieu au sol, penchée) ; décrochée, elle se pose au sol.
    // (2026-12-07) Avec une porte arrière (« porte »), c'est un VAN : la porte visée s'ouvre en rampe ; la bête qui suit le joueur va seule
    // dans la place visée (cerne jaune) ; [E] sur elle, « Faire sortir », elle sort à reculons (Bovin.EntrerDansVan / SortirDuVan).
    // (2026-12-16) Le GRAND VAN : 4 places, deux couloirs de deux places (prefab GrandVan ; l'avant se remplit d'abord).
    // (2026-12-17) Remorque8 (2 couloirs de 4), à l'essai ; elles pivotent sur l'attelage (« articulee »).
    // Sans porte, l'ancienne remorque ouverte : les bêtes y sont posées. Les chevaux et les voleurs (ChargerParPnj) y sont encore posés.
    public partial class Remorque : MonoBehaviour, IInteractif, IActionsColonne, ITransportePoules
    {
        [Tooltip("Le pick-up réglé d'avance (tutoriel). Vide : le véhicule garé devant elle.")]
        [SerializeField] Camionnette pickUp;
        [Tooltip("Le camion dont elle est la caisse : un seul véhicule, rien ne s'accroche ni ne plie. Vide : une remorque.")]
        [SerializeField] Vehicule camion;
        [Tooltip("Camion : ce qui se balance d'un bloc (cabine et caisse, sans les roues).")]
        [SerializeField] Transform carrosserie;
        public Vehicule Camion => camion;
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

        // ───── Le van (2026-12-07, Benjamin : « j'ouvre la porte ; la bête me suit ; je vise la place et je mets la bête ; elle va toute
        // seule dans sa place. Pour la sortir : j'interagis avec elle, faire sortir, et elle sort, elle recule ») ─────
        [Header("Van : porte arrière, la bête monte seule")]
        [Tooltip("Le pivot de la porte arrière (en bas : ouverte, c'est la rampe). Vide : ancienne remorque ouverte, les bêtes y sont posées.")]
        [SerializeField] Transform porte;
        [Tooltip("Angle de la porte ouverte (degrés, depuis fermée) : son bout touche le sol.")]
        [SerializeField, Range(60f, 140f)] float angleOuverture = 104.5f;
        [Tooltip("Longueur de la porte, du pivot au bout (m) : la rampe.")]
        [SerializeField, Min(0.3f)] float longueurPorte = 2.4f;
        [Tooltip("Temps pour ouvrir ou fermer la porte (s).")]
        [SerializeField, Min(0.05f)] float dureePorte = 0.8f;
        [Tooltip("Où est la face intérieure de l'avant du van (z, dans le repère du van) : le museau de la bête s'arrête juste derrière.")]
        [SerializeField] float avantInterieur = 2.1f;
        [Tooltip("Vitesse de la bête qui monte la rampe et va à sa place (m/s).")]
        [SerializeField, Min(0.1f)] float vitesseMontee = 1.8f;
        [Tooltip("Vitesse de la bête qui sort à reculons (m/s).")]
        [SerializeField, Min(0.1f)] float vitesseRecul = 1.3f;

        [Header("Attelage")]
        [Tooltip("Coché : elle pivote sur l'attelage dans les virages. Décoché : elle tourne d'un bloc avec le véhicule.")]
        [SerializeField] bool articulee = true;
        [Tooltip("Jusqu'où elle se plie derrière le véhicule (degrés) : une vraie va presque à l'équerre.")]
        [SerializeField, Range(20f, 85f)] float pliageMax = 78f;
        [Tooltip("En marche arrière, volant à fond : l'angle cherché (degrés). Plus haut : elle tourne plus serré.")]
        [SerializeField, Range(5f, 70f)] float pliageRecul = 42f;
        [Tooltip("En marche arrière, à quelle vitesse elle répond au volant.")]
        [SerializeField, Range(0.2f, 3f)] float reponseRecul = 1f;
        [Tooltip("Timon le plus court (m), de la caisse à l'attelage : plus court, son coin toucherait le véhicule en se pliant (allongé en l'accrochant).")]
        [SerializeField, Min(0f)] float timonMin = 1.3f;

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

        // Celle d'un PNJ (les Hill qui livrent, 2026-12-21) : le joueur n'ouvre pas sa porte, n'y monte et n'en descend aucune bête.
        public bool AUnPnj { get; set; }
        public Vehicule Tireur => tracteur;

        // Un PNJ fait descendre ou remonter la porte (la rampe) ; jamais sur une bête qui passe.
        public void PorteParPnj(bool ouvrir)
        {
            if (porte && porteVoulue != ouvrir) OuvrirOuFermer();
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
            if (porte) CreerBouton();
            PreparerAttache();
            colliders = GetComponentsInChildren<Collider>();
            if (porte)
            {
                colliderPorte = porte.GetComponentInChildren<Collider>();
                demiLargeur = 1f;
                var versLocal = transform.worldToLocalMatrix;
                foreach (var r in GetComponentsInChildren<MeshRenderer>())
                {
                    var b = r.localBounds;
                    var m = versLocal * r.transform.localToWorldMatrix;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 coin = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                        demiLargeur = Mathf.Max(demiLargeur, Mathf.Abs(m.MultiplyPoint3x4(coin).x));
                    }
                }
                porte.localRotation = Quaternion.identity;
            }
        }

        // ───── Le van ─────
        Collider colliderPorte;
        float demiLargeur, ouverture;
        bool porteVoulue;
        LineRenderer cerne;
        int cerneVise = -1, imageCerne = -10;

        public bool EstUnVan => porte;
        // Grande ouverte : les bêtes peuvent monter ou sortir.
        public bool PorteOuverte => !porte || (porteVoulue && ouverture >= 0.999f);
        public float VitesseMontee => vitesseMontee * (presse ? allureAbattoir : 1f);
        public float VitesseRecul => vitesseRecul * (presse ? allureAbattoir : 1f);

        // Une bête marche sur la rampe ou dans le van (elle monte ou sort) : la porte ne se ferme pas sur elle.
        bool BeteEnChemin
        {
            get
            {
                foreach (var b in betes) if (b && b.DansLeCheminDuVan) return true;
                return false;
            }
        }

        // Le pivot de la porte (en haut de la rampe) et le bout de la rampe ouverte, dans le repère du van.
        Vector3 Charniere => transform.InverseTransformPoint(porte.position);
        // Ce point est-il dans la caisse, sur la rampe ou juste au pied ? (un PNJ n'y va pas : AbattoirAccueil)
        public bool SousLesPieds(Vector3 point)
        {
            var p = transform.InverseTransformPoint(point);
            return Mathf.Abs(p.x) < demiLargeur + 0.2f && p.z < avantInterieur && p.z > (PorteOuverte ? PiedRampe.z : Charniere.z) - 0.8f;
        }
        // Au sol, à côté d'elle, à la hauteur de ce point, du côté du bouton (à gauche) : jamais contre la caisse, au plus près le long de la rampe.
        public Vector3 ACote(Vector3 point)
        {
            var p = transform.InverseTransformPoint(point);
            return transform.TransformPoint(new Vector3(-demiLargeur - 0.9f, 0f, Mathf.Min(p.z, Charniere.z - 0.6f)));
        }
        Vector3 PiedRampe => Charniere + Quaternion.Euler(-angleOuverture, 0f, 0f) * Vector3.up * longueurPorte;
        float XPlace(int i) => transform.InverseTransformPoint(placesBetes[i].position).x;
        float ZPlace(int i) => transform.InverseTransformPoint(placesBetes[i].position).z;

        // LE GRAND VAN (2026-12-16) : plusieurs places l'une derrière l'autre dans le même couloir. On remplit l'avant d'abord ; pour sortir
        // celle de l'avant, celles de derrière s'écartent (RemorqueDescente).
        bool MemeCouloir(int i, int j) => Mathf.Abs(XPlace(i) - XPlace(j)) < 0.1f;
        bool Prise(int i) => betes[i] || chevaux[i];
        int Rangs
        {
            get
            {
                int n = 0;
                for (int j = 0; j < placesBetes.Length; j++) if (MemeCouloir(0, j)) n++;
                return Mathf.Max(1, n);
            }
        }
        // L'avant et l'arrière de cette place (z, repère du van).
        float AvantPlace(int i) => Mathf.Min(avantInterieur, ZPlace(i) + (avantInterieur - Charniere.z) / Rangs / 2f);
        float ArrierePlace(int i) => Mathf.Max(Charniere.z, ZPlace(i) - (avantInterieur - Charniere.z) / Rangs / 2f);

        // La place où va une bête qui entre dans ce couloir : la plus à l'avant, si rien ne barre le chemin ; -1 : plus de place.
        int PlaceDuCouloir(int couloir)
        {
            int choix = -1;
            float barre = float.MaxValue;   // la place prise la plus à l'arrière
            for (int j = 0; j < placesBetes.Length; j++)
                if (MemeCouloir(couloir, j) && Prise(j)) barre = Mathf.Min(barre, ZPlace(j));
            for (int j = 0; j < placesBetes.Length; j++)
                if (MemeCouloir(couloir, j) && !Prise(j) && ZPlace(j) < barre && (choix < 0 || ZPlace(j) > ZPlace(choix))) choix = j;
            return choix;
        }
        public Transform PlaceBete(int i) => placesBetes[i];

        // La hauteur du sol sous ce z (repère du van) : le plancher dedans, la rampe, puis le sol derrière.
        public float HauteurSol(float z)
        {
            Vector3 haut = Charniere, bas = PiedRampe;
            if (z >= haut.z) return haut.y;
            if (z <= bas.z) return bas.y;
            return Mathf.Lerp(bas.y, haut.y, (z - bas.z) / Mathf.Max(0.01f, haut.z - bas.z));
        }

        // Où la bête s'arrête dans sa place (repère du van) : le museau juste derrière l'avant, sans dépasser le centre de la place.
        public Vector3 FinDePlace(int i, float boutAvant)
        {
            Vector3 p = transform.InverseTransformPoint(placesBetes[i].position);
            return new Vector3(p.x, Charniere.y, Mathf.Max(Charniere.z + 0.3f, Mathf.Min(p.z, AvantPlace(i) - boutAvant - 0.05f)));
        }

        // Jusqu'où elle recule (repère du van) : ses pattes avant descendues de la rampe.
        public Vector3 FinDeRecul(int i, float boutAvant) => new Vector3(XPlace(i), PiedRampe.y, PiedRampe.z - 0.6f * boutAvant - 0.4f);

        // Le chemin au sol jusqu'au pied de la rampe, dans l'axe de sa place (repère du van) : derrière le van, elle y va droit ; à côté ou
        // devant, elle le contourne par son côté.
        public void CheminDeSol(int i, Vector3 depuis, float boutAvant, System.Collections.Generic.List<Vector3> points)
        {
            points.Clear();
            Vector3 local = transform.InverseTransformPoint(depuis);
            var approche = new Vector3(XPlace(i), PiedRampe.y, PiedRampe.z - 0.6f * boutAvant - 0.6f);
            // (déjà tout près du pied de la rampe : pas de détour)
            if (local.z > approche.z + 0.5f && new Vector2(local.x - approche.x, local.z - approche.z).magnitude > 2.5f)
            {
                float cote = (local.x < 0f ? -1f : 1f) * (demiLargeur + 1.8f);
                if (Mathf.Abs(local.x) < demiLargeur + 1.2f) points.Add(new Vector3(cote, approche.y, local.z));
                points.Add(new Vector3(cote, approche.y, approche.z - 1f));
            }
            points.Add(approche);
        }

        // Tous ses colliders ignorent (ou non) le corps de la bête qui est dedans : elle ne se cogne ni aux parois ni au pick-up.
        public void IgnorerCorps(Collider corpsBete, bool ignorer)
        {
            if (!corpsBete || !corpsBete.enabled) return;
            foreach (var c in colliders) if (c && c.enabled) Physics.IgnoreCollision(corpsBete, c, ignorer);
            if (CorpsPickUp) Physics.IgnoreCollision(corpsBete, CorpsPickUp, ignorer);
        }

        // Le bout de la rampe ouverte, dans la scène (l'essai du parc de vente cale le van dessus).
        public Vector3 PiedDeRampe => porte ? transform.TransformPoint(PiedRampe) : transform.position;
        // Le bas de la rampe ouverte (z, repère du van) : au-delà, la bête est sur la rampe ou le plancher (les sabots sonnent).
        public float BasDeRampeZ => porte ? PiedRampe.z : float.MinValue;

        // Accrochée à CE véhicule (l'essai du parc de vente : le pick-up de John) ; faux s'il n'a pas d'attelage.
        public bool AccrocherA(Vehicule vehicule)
        {
            if (!vehicule || Accrochee || corpsTracteur) return false;
            Choisir(vehicule);
            if (!attelageTracteur) return false;
            Accrocher();
            return true;
        }

        // Ouverte tout de suite (l'essai).
        public void OuvrirPorteMaintenant()
        {
            if (!porte) return;
            porteVoulue = true;
            ouverture = 1f;
            porte.localRotation = Quaternion.Euler(-angleOuverture, 0f, 0f);
        }

        // La bête est sortie (au pied de la rampe) : sa place se libère.
        public void Liberer(Bovin bete)
        {
            int place = System.Array.IndexOf(betes, bete);
            if (place >= 0) betes[place] = null;
        }

        void OuvrirOuFermer()
        {
            if (porteVoulue && (BeteEnChemin || EnDescente)) return;   // (EnDescente : des refusées sont au parc de l'abattoir, elles vont remonter)
            porteVoulue = !porteVoulue;
            Debug.Log($"Ranch : van {name} : porte {(porteVoulue ? "ouverte" : "fermée")}.", this);
        }

        // Le rayon de la vue du joueur.
        static Camera cameraJoueur;
        static bool RayonJoueur(out Ray rayon)
        {
            if (!cameraJoueur || !cameraJoueur.isActiveAndEnabled) cameraJoueur = Camera.main;
            rayon = cameraJoueur ? new Ray(cameraJoueur.transform.position, cameraJoueur.transform.forward) : default;
            return cameraJoueur;
        }

        // la porte est la PREMIÈRE chose touchée (vue de l'avant, la paroi la cache)
        bool PorteVisee => colliderPorte && !AUnPnj && RayonJoueur(out var r)
                           && Physics.Raycast(r, out var touche, 8f, ~0, QueryTriggerInteraction.Ignore) && touche.collider == colliderPorte;

        // Le cerne jaune au plancher d'une place (« Faire descendre une bête » : laquelle).
        void Cerner(int place)
        {
            imageCerne = Time.frameCount;
            if (place == cerneVise && cerne) { cerne.enabled = place >= 0; return; }
            cerneVise = place;
            if (place < 0) { if (cerne) cerne.enabled = false; return; }
            if (!cerne)
            {
                var o = new GameObject("CernePlace");
                o.transform.SetParent(transform, false);
                cerne = o.AddComponent<LineRenderer>();
                cerne.sharedMaterial = MateriauxPartages.Trait();
                cerne.startColor = cerne.endColor = new Color(1f, 0.85f, 0.1f);
                cerne.useWorldSpace = false;
                cerne.loop = true;
                cerne.widthMultiplier = 0.06f;
                cerne.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                cerne.positionCount = 4;
            }
            float x = XPlace(place), demi = 0.7f, y = Charniere.y + 0.03f, z0 = ArrierePlace(place) + 0.15f, z1 = AvantPlace(place) - 0.1f;
            for (int i = 0; i < placesBetes.Length; i++)
                if (!MemeCouloir(place, i)) demi = Mathf.Min(demi, Mathf.Abs(XPlace(place) - XPlace(i)) / 2f - 0.06f);
            cerne.SetPositions(new[] { new Vector3(x - demi, y, z0), new Vector3(x + demi, y, z0), new Vector3(x + demi, y, z1), new Vector3(x - demi, y, z1) });
            cerne.enabled = true;
        }

        // La porte qui s'ouvre ou se ferme ; le cerne disparaît dès qu'on ne vise plus le van.
        void AnimerPorte()
        {
            if (!porte) return;
            // (2026-12-19, Benjamin : « la rampe se ferme toute seule, c'est hors de question : c'est au joueur de décider ») : jamais refermée d'elle-même,
            // ni après le chargement, ni en roulant
            float voulue = porteVoulue ? 1f : 0f;
            if (ouverture != voulue)
            {
                ouverture = Mathf.MoveTowards(ouverture, voulue, Time.deltaTime / dureePorte);
                porte.localRotation = Quaternion.Euler(-angleOuverture * Mathf.SmoothStep(0f, 1f, ouverture), 0f, 0f);
            }
            if (cerne && cerne.enabled && imageCerne < Time.frameCount - 1) cerne.enabled = false;
        }

        // Le pick-up roule à travers sa propre remorque sans s'y bloquer. Sans pick-up réglé : le véhicule garé devant elle (ChercherPickUp).
        void Start()
        {
            if (corpsTracteur) return;
            if (camion) { tracteur = camion; Accrochee = true; }
            else if (pickUp) Choisir(pickUp);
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
            for (int i = 0; i < betes.Length; i++)
            {
                if (Prise(i)) continue;
                int place = porte ? PlaceDuCouloir(i) : i;
                if (place >= 0) return place;
            }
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
            AnimerPorte();
            if (camion) { RoulerEnCamion(); return; }
            if (!Accrochee || corpsTracteur || !tracteur || !attelageTracteur) return;
            Vector3 avant = tracteur.transform.position;
            float solAvant = TerrainJeu.SolOuRoute(avant, avant.y, tracteur.transform), solEssieu = TerrainJeu.SolOuRoute(transform.position, avant.y, tracteur.transform);
            float longueur = Mathf.Max(1f, Vector3.ProjectOnPlane(attelageTracteur.position - transform.position, Vector3.up).magnitude);
            float k = 1f - Mathf.Exp(-8f * Time.deltaTime);
            hauteurRelief = Mathf.Lerp(hauteurRelief, Mathf.Clamp(solEssieu - solAvant, -1.5f, 1.5f), k);
            penteRelief = Mathf.Lerp(penteRelief, Mathf.Clamp(Mathf.Atan2(solEssieu - solAvant, longueur) * Mathf.Rad2Deg, -12f, 12f), k);
            var t = transform;
            if (articulee) Pivoter();
            Vector3 place = articulee ? pivot - Quaternion.Euler(0f, angle, 0f) * bras : t.localPosition;
            Rouler(new Vector3(place.x, hauteurBase + hauteurRelief, place.z), Quaternion.Euler(penteRelief, angle, 0f));
        }

        // ───── Elle pivote sur l'attelage (2026-12-17, les remorques de 4, 8 et 12 places) : d'un seul bloc avec le pick-up, 17 m balayaient
        // toute la rue ─────
        // Son essieu suit l'attelage comme une vraie remorque, en avant ET en arrière : il roule, il ne glisse jamais de côté ; seul le timon la
        // tient, elle se plie librement. (2026-12-17, Benjamin : « beaucoup trop raide, elle ne fait pas comme une remorque en vrai » : elle
        // était bloquée à 35°, atteints à chaque virage, puis d'un bloc avec le pick-up.) Le joueur n'a rien à contre-braquer : Braquer.
        float angle, longueurBras;              // son angle par rapport au véhicule ; de l'attelage à l'essieu (m)
        Vector3 pivot, bras, dernierAttelage;   // l'attelage, et le bras essieu → attelage remorque droite (repère du véhicule)
        float capAvant;                         // son cap dans le monde, à l'image d'avant

        // Droite derrière le véhicule, tout de suite (déplacés d'un coup : l'essai).
        public void Redresser()
        {
            if (!Accrochee || !tracteur || !attelageTracteur) return;
            angle = 0f;
            dernierAttelage = Vector3.ProjectOnPlane(attelageTracteur.position, Vector3.up);
            capAvant = tracteur.transform.eulerAngles.y;
        }

        void PreparerPivot()
        {
            angle = 0f;
            pivot = tracteur.transform.InverseTransformPoint(attelageTracteur.position);
            bras = pivot - transform.localPosition;
            bras.y = 0f;
            dernierAttelage = Vector3.ProjectOnPlane(attelageTracteur.position, Vector3.up);
            longueurBras = Mathf.Max(1f, (dernierAttelage - Vector3.ProjectOnPlane(transform.position, Vector3.up)).magnitude);
            capAvant = tracteur.transform.eulerAngles.y;
        }

        public bool Articulee => articulee;
        // De l'origine du véhicule à l'arrière de la remorque, droite derrière lui (m).
        public float LongueurDerriere => camion ? -camion.transform.InverseTransformPoint(PointArriere).z : Accrochee ? -pivot.z + bras.z - (porte ? porte.localPosition.z : 0f) : 0f;

        // Le braquage des roues du véhicule (degrés) quand il la tire ou la pousse ; « voulu » : celui du volant, sans elle.
        //  - En reculant, la touche dit où va la REMORQUE (à droite : son arrière part à droite) : le véhicule contre-braque tout seul pour
        //    la plier de ce côté, puis la suit ; volant lâché, il se remet droit devant elle. C'est ce que fait un bon conducteur.
        //  - En avant, il ne la plie pas au-delà de la limite (ils ne se bloquent jamais d'un seul bloc).
        public float Braquer(float voulu, float tourner, bool recule, float empattement, float max)
        {
            float a = angle * Mathf.Deg2Rad, effet = (1f + Mathf.Max(0f, -pivot.z) * Mathf.Cos(a) / longueurBras) / empattement, plie = Mathf.Sin(a) / longueurBras;
            float t;
            if (recule)
            {
                float but = -tourner * Mathf.Min(pliageRecul, pliageMax * 0.9f) * Mathf.Deg2Rad;
                t = (reponseRecul * (but - a) - plie) / effet;
            }
            else
            {
                const float Approche = 0.5f;   // (par m)
                float limite = pliageMax * Mathf.Deg2Rad;
                t = Mathf.Tan(voulu * Mathf.Deg2Rad);
                if (t > 0f) t = Mathf.Min(t, Mathf.Max(0f, (Approche * (limite + a) - plie) / effet));
                else t = Mathf.Max(t, Mathf.Min(0f, (-Approche * (limite - a) - plie) / effet));
            }
            return Mathf.Clamp(Mathf.Atan(t) * Mathf.Rad2Deg, -max, max);
        }

        // Le timon assez long pour se plier sans que la caisse entre dans le véhicule (une fois).
        void AllongerTimon()
        {
            if (!articulee || !porte || attache.parent != transform) return;
            float manque = timonMin - (attache.localPosition.z - avantInterieur - 0.1f);
            if (manque < 0.01f) return;
            attache.localPosition += Vector3.forward * manque;
            var timon = transform.Find("Timon");
            if (!timon) return;
            timon.localPosition += Vector3.forward * (manque / 2f);
            timon.localScale += Vector3.forward * manque;
        }

        void Pivoter()
        {
            pivot = tracteur.transform.InverseTransformPoint(attelageTracteur.position);
            Vector3 ici = Vector3.ProjectOnPlane(attelageTracteur.position, Vector3.up), pas = ici - dernierAttelage;
            dernierAttelage = ici;
            float cap = tracteur.transform.eulerAngles.y;
            if (pas.sqrMagnitude > longueurBras * longueurBras) angle = 0f;   // (déplacée d'un coup : droite)
            else
            {
                Vector3 versAttelage = pas + Quaternion.Euler(0f, capAvant, 0f) * Vector3.forward * longueurBras;
                angle = Mathf.DeltaAngle(cap, Mathf.Atan2(versAttelage.x, versAttelage.z) * Mathf.Rad2Deg);
            }
            Chasser();
            angle = Mathf.Clamp(angle, -pliageMax, pliageMax);
            capAvant = cap + angle;
        }

        // Le cheval mené à la longe (null : aucun).
        static Cheval ChevalMene(Mains mains) => mains.Inventaire.EnMain is Longe longe && longe.Tenue ? longe.Cheval : null;

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (AUnPnj) return null;
            if (mains.PouleTenue)
            {
                if (PlacePouleLibre() < 0) return "La remorque est pleine de poules";
                peutAgir = true;
                return "Mettre la poule dans la remorque";
            }
            // le van : sa porte visée s'ouvre ou se ferme (pas sur une bête qui passe)
            if (PorteAction(mains))
            {
                peutAgir = !porteVoulue || !(BeteEnChemin || EnDescente);
                return porteVoulue ? "Fermer la porte" : "Ouvrir la porte";
            }
            // des bêtes le suivent : c'est le bouton à l'intérieur (BoutonVan, 2026-12-17) ; la porte s'ouvre en la regardant
            if (mains.BeteMenee && porte) return null;
            if (mains.BeteMenee)
            {
                if (PlaceLibre() < 0) return $"Faire monter {mains.BeteMenee.Nom} (remorque pleine)";
                peutAgir = true;
                return $"Faire monter {mains.BeteMenee.Nom} dans la remorque";
            }
            var cheval = ChevalMene(mains);
            if (cheval)
            {
                if (!EntreeVisee) return null;
                if (PlaceLibre() < 0) return $"Faire monter {cheval.Nom} (remorque pleine)";
                peutAgir = true;
                return $"Faire monter {cheval.Nom} dans la remorque";
            }
            return null;   // (ailleurs sur la caisse : rien ; accrocher et décrocher se font sur l'attache, AttacheRemorque)
        }

        // Le timon regardé. Rien : celle des Hill ; la caisse d'un camion n'a pas d'attache.
        public string TexteAttache(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (camion || corpsTracteur || mains.PouleTenue) return null;
            peutAgir = PeutAtteler;
            return Accrochee ? "Décrocher" : "Accrocher";
        }

        // ───── ACCROCHER / DÉCROCHER dans la colonne des actions (2026-12-17, Benjamin : « je ne peux pas décrocher la remorque, mets des
        // actions Accrocher / Décrocher » : [E] la décrochait sans rien montrer, le suivant la raccrochait). Toujours la colonne, même pour
        // une seule action ; « Accrocher » grisé : aucun véhicule devant son attache. ─────
        bool PeutAtteler => !AUnPnj && Accrochee ? (!tracteur || !tracteur.EstConduite) && !Occupee && !BeteEnChemin
            : PickUpAPortee && !(tracteur is Camionnette c && c.GareeAuStock);

        public bool ColonneMemeSeule => true;

        // La porte (Decrire) seulement : la colonne s'ouvre, même pour une ligne.
        public System.Collections.Generic.List<ActionColonne> ActionsColonne(Mains mains) => aucuneAction;
        static readonly System.Collections.Generic.List<ActionColonne> aucuneAction = new System.Collections.Generic.List<ActionColonne>();

        public void Atteler()
        {
            if (!PeutAtteler) return;
            if (Accrochee) Decrocher();
            else Accrocher();
        }

        // Le timon se vise (et ne se traverse plus) : on accroche et on décroche là, et seulement là (AttacheRemorque).
        void PreparerAttache()
        {
            if (camion || corpsTracteur) return;
            var timon = transform.Find("Timon");
            if (!timon)
            {
                // (un modèle sans cette pièce : une boîte autour du point d'attache)
                if (!attache) return;
                timon = new GameObject("PriseAttache").transform;
                timon.SetParent(attache, false);
                timon.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.6f, 0.6f, 1f);
            }
            else if (!timon.GetComponent<Collider>())
                timon.gameObject.AddComponent<BoxCollider>().size = new Vector3(4f, 5f, 1f);   // (la barre fait 12 × 10 cm)
            timon.gameObject.AddComponent<AttacheRemorque>().Remorque = this;
        }

        public void Interagir(Mains mains)
        {
            if (AUnPnj) return;
            if (mains.PouleTenue)
            {
                int rang = PlacePouleLibre();
                if (rang < 0) return;
                PlaceDePoule(rang, out var parent, out var local);
                poules[rang] = mains.PouleTenue;
                poules[rang].MonterDans(this, parent, local);
            }
            else if (PorteAction(mains)) OuvrirOuFermer();
            else if (mains.BeteMenee && porte) { }
            else if (mains.BeteMenee)
            {
                int place = PlaceLibre();
                betes[place] = mains.BeteMenee;
                betes[place].MonterDans(this, placesBetes[place]);
            }
            else if (ChevalMene(mains) is Cheval cheval)
            {
                int place = PlaceLibre();
                if (place < 0 || !EntreeVisee) return;
                chevaux[place] = cheval;
                cheval.MonterDans(this, placesBetes[place]);
                Debug.Log($"Ranch : remorque {name} : {cheval.name} monte dedans (place {place}).", this);
            }
        }

        // Alignée sur le pick-up, l'attache posée sur l'attelage, puis elle le suit.
        void Accrocher()
        {
            if (!tracteur || !attelageTracteur) return;
            transform.rotation = Quaternion.Euler(0f, tracteur.transform.eulerAngles.y, 0f);
            AllongerTimon();
            transform.position += attelageTracteur.position - attache.position;
            transform.SetParent(tracteur.transform, true);
            hauteurBase = transform.localPosition.y;
            hauteurRelief = penteRelief = 0f;
            PreparerPivot();
            CaisseAuRepos();
            Accrochee = true;
            if (tracteur is Camionnette c) c.RemorqueAccrochee = this;
            Debug.Log($"Ranch : remorque {name} accrochée à {tracteur.name} (attelage {attelageTracteur.name}).", this);
        }

        public void Decrocher()
        {
            transform.SetParent(null, true);
            Accrochee = false;
            Debug.Log($"Ranch : remorque {name} décrochée.", this);
            CaisseAuRepos();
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

        // La porte visée : l'ouvrir ou la fermer (un cheval au bout de la longe : l'ouvrir ; ouverte, il y monte).
        bool PorteAction(Mains mains) => porte && PorteVisee && !(porteVoulue && ChevalMene(mains));

        // L'entrée du van visée : la rampe ouverte, ou l'intérieur (pas une paroi vue de dehors).
        bool EntreeVisee
        {
            get
            {
                if (!porte) return true;
                if (!porteVoulue || !RayonJoueur(out var r) || !Physics.Raycast(r, out var touche, 8f, ~0, QueryTriggerInteraction.Ignore)) return false;
                if (touche.collider == colliderPorte) return true;
                Vector3 p = transform.InverseTransformPoint(touche.point);
                return touche.collider.GetComponentInParent<Remorque>() == this && Mathf.Abs(p.x) < demiLargeur - 0.15f && p.z > Charniere.z - 0.1f && p.z < avantInterieur + 0.1f;
            }
        }

        // La bête descend : du van, elle sort à reculons par la rampe (sa place se libère en bas : Liberer) ; de l'ancienne remorque, elle
        // est posée à côté. Puis elle suit le joueur.
        public void Decharger(Bovin bete, Mains mains)
        {
            int place = System.Array.IndexOf(betes, bete);
            if (place < 0) return;
            if (porte)
            {
                FaireDescendre(bete, mains);
                return;
            }
            Vector3 sol = placesBetes[place].position - transform.right * 2.5f;
            sol.y = transform.position.y;
            bete.DescendreA(sol, mains);
            betes[place] = null;
        }
    }
}
