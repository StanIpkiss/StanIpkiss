using UnityEngine;

namespace Ranch
{
    // La remorque à bétail (2 places). Elle est indépendante du pick-up : on recule le pick-up
    // devant elle et [E] l'accroche (elle suit alors le pick-up) ; [E] la décroche.
    // Accrochée ou non, on y fait monter les bêtes menées au licol, et descendre en les visant.
    public class Remorque : MonoBehaviour, IInteractif
    {
        [SerializeField] Camionnette pickUp;
        [Tooltip("Point d'attache, à l'avant du timon : il vient se placer sur l'attelage du pick-up.")]
        [SerializeField] Transform attache;
        [Tooltip("Où se tiennent les bêtes transportées (une place par bête).")]
        [SerializeField] Transform[] placesBetes;
        [Tooltip("Distance max entre l'attelage du pick-up et l'attache pour pouvoir accrocher (m).")]
        [SerializeField] float distanceAccroche = 4f;

        Boeuf[] betes;
        Collider[] colliders;

        public bool Accrochee { get; private set; }
        // Les bêtes dans la remorque (cases vides : null).
        public Boeuf[] Betes => betes;
        public Collider CorpsPickUp => pickUp.Corps;

        void Awake()
        {
            betes = new Boeuf[placesBetes.Length];
            colliders = GetComponentsInChildren<Collider>();
        }

        // Le pick-up roule à travers sa propre remorque sans s'y bloquer.
        void Start()
        {
            foreach (var c in colliders) Physics.IgnoreCollision(c, pickUp.Corps, true);
        }

        int PlaceLibre() => System.Array.FindIndex(betes, b => !b);

        bool PickUpAPortee => !pickUp.EstConduite &&
            Vector3.Distance(pickUp.Attelage.position, attache.position) <= distanceAccroche;

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (mains.BeteMenee)
            {
                if (PlaceLibre() < 0) return "La remorque est pleine";
                peutAgir = true;
                return $"Faire monter {mains.BeteMenee.Nom} dans la remorque";
            }
            if (Accrochee)
            {
                peutAgir = !pickUp.EstConduite;
                return "Décrocher la remorque";
            }
            if (!PickUpAPortee) return "Recule le pick-up devant la remorque pour l'accrocher";
            if (pickUp.GareeAuStock) return "Éloigne d'abord le pick-up du stock pour accrocher la remorque";
            peutAgir = true;
            return "Accrocher la remorque au pick-up";
        }

        public void Interagir(Mains mains)
        {
            if (mains.BeteMenee)
            {
                int place = PlaceLibre();
                betes[place] = mains.BeteMenee;
                betes[place].MonterDans(this, placesBetes[place]);
            }
            else if (Accrochee) Decrocher();
            else Accrocher();
        }

        // Alignée sur le pick-up, l'attache posée sur l'attelage, puis elle le suit.
        void Accrocher()
        {
            transform.rotation = pickUp.transform.rotation;
            transform.position += pickUp.Attelage.position - attache.position;
            transform.SetParent(pickUp.transform, true);
            Accrochee = true;
            pickUp.RemorqueAccrochee = this;
        }

        void Decrocher()
        {
            transform.SetParent(null, true);
            Accrochee = false;
            pickUp.RemorqueAccrochee = null;
        }

        // La bête descend à côté de la remorque, au licol du joueur.
        public void Decharger(Boeuf bete, Mains mains)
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
