using UnityEngine;

namespace Ranch
{
    // Brouette : garée à côté du tas, on la charge depuis le mini-jeu de la
    // fourche, puis on la pousse jusqu'au râtelier pour la vider d'un coup.
    // On la prend en main ([E], le seau est alors rangé) ; elle se range aussi dans l'inventaire.
    public class Brouette : MonoBehaviour, IInteractif, IReceptacleFoin, IObjetInventaire
    {
        [SerializeField] ReglagesRanch reglages;
        [Tooltip("Pivot du foin visible, étiré en hauteur selon la quantité.")]
        [SerializeField] Transform niveauFoin;
        [SerializeField] Transform roue;
        [SerializeField] float rayonRoue = 0.18f;
        [Tooltip("Distance devant le joueur quand il la pousse.")]
        [SerializeField] float distanceDevant = 1.3f;
        [Tooltip("Centre de la caisse : là où doit tomber le foin.")]
        [SerializeField] Transform centreCaisse;
        [Tooltip("Emplacements où la brouette se range toute seule quand on la lâche assez près.")]
        [SerializeField] Transform[] emplacements;
        [SerializeField] float rayonAimant = 2.5f;
        [Tooltip("Poussée jusqu'à cette distance de son emplacement, elle s'y gare toute seule.")]
        [SerializeField] float rayonGarageAuto = 1f;

        [Header("Stockage (remplie à la fourche, vidée d'un coup dans un râtelier)")]
        [Tooltip("Foin que contient la brouette (en unités de place).")]
        [SerializeField] float contenanceSimple = 80f;
        [Tooltip("Foin que contient la brouette moyenne (en unités de place).")]
        [SerializeField] float contenanceMoyenne = 110f;

        // Toutes les brouettes (poussées, rangées ou garées).
        static readonly System.Collections.Generic.List<Brouette> toutes = new System.Collections.Generic.List<Brouette>();
        public static System.Collections.Generic.IReadOnlyList<Brouette> Toutes => toutes;

        Collider[] colliders;
        Mains pousseur;
        Vector3 positionPrecedente;
        bool sortieDeSaPlace;

        // Une seule nourriture à la fois.
        readonly Lot contenu = new Lot();
        public Lot Contenu => contenu;

        // Emplacement où elle est garée (null si elle n'est pas garée).
        public Transform Emplacement { get; private set; }
        public bool EstGareeA(Transform emplacement) => Emplacement && Emplacement == emplacement;
        public float CapacitePlace => moyenne ? contenanceMoyenne : contenanceSimple;
        public float ContenanceSimple => contenanceSimple;
        public float ContenanceMoyenne => contenanceMoyenne;

        // La brouette moyenne : même brouette, plus de foin (un peu plus grande, pour la reconnaître).
        bool moyenne;
        public bool EstMoyenne => moyenne;
        public void PasserAMoyenne() => DefinirMoyenne(true);
        public void DefinirMoyenne(bool oui)
        {
            moyenne = oui;
            transform.localScale = Vector3.one * (oui ? 1.15f : 1f);
        }
        public TypeObjet Type => moyenne ? TypeObjet.BrouetteMoyenne : TypeObjet.Brouette;
        public int Niveau => 0;
        public Vector3 CentreCaisse => centreCaisse.position;
        public Vector3 CentreOuverture => centreCaisse.position;

        // La fourche est-elle au-dessus de la caisse, ou déjà dedans ? (calculé dans le repère de la brouette)
        // La fourche traverse les bords : lâché dans la caisse, même bas (jusqu'au fond, 15 cm sous son centre), le
        // foin y tombe aussi.
        public bool EstAuDessus(Vector3 point)
        {
            Vector3 p = centreCaisse.InverseTransformPoint(point);
            return Mathf.Abs(p.x) <= 0.4f && Mathf.Abs(p.z) <= 0.5f && p.y >= -0.15f;
        }

        public float Recevoir(Nourriture nourriture, float quantite, float age) =>
            contenu.Ajouter(nourriture, quantite, age, CapacitePlace);


        void Awake()
        {
            toutes.Add(this);
            colliders = GetComponentsInChildren<Collider>();
            positionPrecedente = transform.position;
            var proche = EmplacementLePlusProche(out float distance);
            if (proche && distance < 0.05f) Emplacement = proche;
        }

        // (2026-12-17, Benjamin : « je dois prendre et remettre la brouette ») à son Awake, les granges de la scène n'étaient pas encore toutes
        // dans Grange.Toutes : posée à sa place, elle ne se savait pas garée. On regarde de nouveau, toutes les granges réveillées.
        void Start()
        {
            if (Emplacement || pousseur || Employe) return;
            var proche = EmplacementLePlusProche(out float distance);
            if (proche && distance < 0.05f) Emplacement = proche;
        }

        void OnDestroy() => toutes.Remove(this);

        // Une nouvelle brouette, vide et rangée : un exemplaire acheté au magasin.
        public Brouette Copier(bool enMoyenne)
        {
            var copie = Instantiate(this);
            copie.gameObject.SetActive(true);
            copie.transform.localScale = Vector3.one;
            copie.name = enMoyenne ? "BrouetteMoyenne" : "Brouette";
            if (enMoyenne) copie.PasserAMoyenne();
            copie.contenu.quantite = 0f;
            copie.contenu.nourriture = null;
            copie.Ranger();
            return copie;
        }

        // Lâchée à cet endroit (sauvegarde) ; garée si c'est sur sa place.
        public void PoserA(Vector3 position, float rotationY)
        {
            gameObject.SetActive(true);
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotationY, 0f));
            positionPrecedente = position;
            var proche = EmplacementLePlusProche(out float distance);
            Emplacement = proche && distance < 0.05f ? proche : null;
        }

        // ───── Poussée par un employé (Employe : il la place lui-même devant lui chaque image) ─────

        public Employe Employe { get; private set; }
        public bool PousseeParLeJoueur => pousseur;

        public void PrendrePar(Employe employe)
        {
            Employe = employe;
            Emplacement = null;
            foreach (var c in colliders) c.enabled = false;
        }

        // Il la lâche à cet endroit (garée si c'est sur un emplacement).
        public void LacherPar(Employe employe, Vector3 position, Quaternion rotation)
        {
            if (Employe != employe) return;
            Employe = null;
            foreach (var c in colliders) c.enabled = true;
            PoserA(position, rotation.eulerAngles.y);
        }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (Employe) return $"{Employe.Nom} pousse la brouette";
            // (la fourche chargée s'y vide au clic gauche : Fourche ; [E] ne sert qu'à prendre la brouette)
            if (mains.BeteMenee) return $"Les mains sont prises par le licol de {mains.BeteMenee.Nom}";
            if (mains.Pancarte) return "Les mains sont prises par la pancarte (remets-la sur son poteau)";
            if (!mains.Inventaire.APlace) return "Inventaire plein";
            peutAgir = true;
            return "Prendre la brouette";
        }

        public void Interagir(Mains mains) => mains.Inventaire.Prendre(this);

        // Dans les mains (depuis le monde ou l'inventaire) : elle réapparaît devant le joueur.
        public void Sortir(Mains mains)
        {
            gameObject.SetActive(true);
            Pousser(mains);
            LateUpdate();
            positionPrecedente = transform.position;
        }

        // Rangée dans l'inventaire : cachée, elle garde son foin.
        public void Ranger()
        {
            if (pousseur) pousseur.Brouette = null;
            pousseur = null;
            Emplacement = null;
            foreach (var c in colliders) c.enabled = true;
            gameObject.SetActive(false);
        }

        // Pendant qu'on la pousse, ses colliders sont coupés pour ne pas bloquer le joueur.
        void Pousser(Mains mains)
        {
            pousseur = mains;
            mains.Brouette = this;
            Emplacement = null;
            // Reprise sur sa place : elle doit d'abord en sortir pour pouvoir s'y regarer.
            EmplacementLePlusProche(out float distance);
            sortieDeSaPlace = distance > rayonGarageAuto;
            foreach (var c in colliders) c.enabled = false;
        }

        // Son emplacement a été déplacé (grange déplacée au PC) : elle le suit si elle y est garée.
        public void Recaler()
        {
            if (Emplacement && !pousseur) transform.SetPositionAndRotation(Emplacement.position, Emplacement.rotation);
        }

        public void Lacher()
        {
            if (!pousseur) return;
            pousseur.Inventaire.Retirer(this);
            pousseur.Brouette = null;
            pousseur = null;
            foreach (var c in colliders) c.enabled = true;
            var proche = EmplacementLePlusProche(out float distance);
            if (proche && distance <= rayonAimant)
            {
                transform.SetPositionAndRotation(proche.position, proche.rotation);
                Emplacement = proche;
            }
        }

        Transform EmplacementLePlusProche(out float distance)
        {
            Transform meilleur = null;
            distance = float.MaxValue;
            foreach (var e in emplacements)
                Comparer(e, ref meilleur, ref distance);
            // (2026-12-04, Benjamin : « la brouette ne se met pas sur la surface du foin ») la place de chaque grange de la scène aussi :
            // une grange posée au PC et une brouette achetée ne se connaissent pas (la liste « emplacements » du prefab est vide)
            foreach (var g in Grange.Toutes)
                if (g) Comparer(g.EmplacementBrouette, ref meilleur, ref distance);
            return meilleur;
        }

        void Comparer(Transform e, ref Transform meilleur, ref float distance)
        {
            if (!e) return;
            Vector3 ecart = transform.position - e.position;
            ecart.y = 0f;
            if (ecart.magnitude < distance) { distance = ecart.magnitude; meilleur = e; }
        }

        
        void LateUpdate()
        {
            if (pousseur)
            {
                Transform joueur = pousseur.Joueur.transform;
                Vector3 devant = joueur.forward;
                devant.y = 0f;
                devant.Normalize();
                Vector3 position = joueur.position + devant * distanceDevant;
                position.y = joueur.position.y - 0.05f;
                transform.SetPositionAndRotation(position, Quaternion.LookRotation(devant));

                // Poussée sur sa place devant le tas : elle s'y gare d'elle-même.
                EmplacementLePlusProche(out float distance);
                if (distance > rayonGarageAuto) sortieDeSaPlace = true;
                else if (sortieDeSaPlace) Lacher();
            }

            // La roue tourne de la distance parcourue vers l'avant.
            Vector3 deplacement = transform.position - positionPrecedente;
            positionPrecedente = transform.position;
            float avance = Vector3.Dot(deplacement, transform.forward);
            roue.Rotate(Vector3.right, avance / rayonRoue * Mathf.Rad2Deg, Space.Self);

            contenu.VieillirCetteFrame();
            contenu.Afficher(niveauFoin, CapacitePlace);
        }
    }
}
