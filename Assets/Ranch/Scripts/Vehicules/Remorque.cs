using UnityEngine;

namespace Ranch
{
    // La remorque à bétail (2 places). Elle est indépendante du pick-up : on recule le pick-up
    // devant elle et [E] l'accroche (elle suit alors le pick-up) ; [E] la décroche.
    // Accrochée ou non, on y fait monter les bêtes menées au licol, et descendre en les visant.
    public class Remorque : MonoBehaviour, IInteractif, ITransportePoules
    {
        [SerializeField] Camionnette pickUp;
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
        Poule[] poules;
        Collider[] colliders;

        public bool Accrochee { get; private set; }
        // Combien de bêtes elle transporte (la fiche du concessionnaire).
        public int PlacesBetes => placesBetes != null ? placesBetes.Length : 0;
        // Les bêtes dans la remorque (cases vides : null).
        public Bovin[] Betes => betes;
        public Collider CorpsPickUp => pickUp ? pickUp.Corps : corpsTracteur;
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
            betes = new Bovin[placesBetes.Length];
            poules = new Poule[poulesMax];
            colliders = GetComponentsInChildren<Collider>();
        }

        // Le pick-up roule à travers sa propre remorque sans s'y bloquer. Une remorque sans pick-up réglé (achetée chez Beckwood Trucks,
        // 2026-11-14) prend celui de la scène.
        void Start()
        {
            if (corpsTracteur) return;
            if (!pickUp) pickUp = FindAnyObjectByType<Camionnette>();
            if (!pickUp) { Debug.LogWarning($"Ranch : la remorque {name} n'a aucun pick-up à qui s'accrocher.", this); return; }
            foreach (var c in colliders) Physics.IgnoreCollision(c, pickUp.Corps, true);
        }

        int PlaceLibre() => System.Array.FindIndex(betes, b => !b);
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

        bool PickUpAPortee => pickUp && !pickUp.EstConduite &&
            Vector3.Distance(pickUp.Attelage.position, attache.position) <= distanceAccroche;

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
