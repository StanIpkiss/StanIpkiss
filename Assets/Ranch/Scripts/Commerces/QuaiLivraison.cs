using UnityEngine;

namespace Ranch
{
    // LE QUAI DE DÉCHARGEMENT d'un enclos de vente (2026-12-17, Benjamin : « la livraison n'est pas agréable, surtout quand on a plus de bêtes » ;
    // « on peut tester et je te dis » ; À L'ESSAI). Le joueur recule sa remorque contre lui : la barrière s'ouvre, la lampe passe au vert, et le
    // bouton du quai (le même que dans le van) fait descendre les bêtes droit dans l'enclos, sans passer par la rue.
    // (2026-12-20, Benjamin : « on se gare devant la porte », « automatiquement, les bêtes, elles vont dans l'enclos ») : être garé DEVANT suffit (12 m, même de travers :
    // à son essai, 4 arrêts sur 6 étaient à 6 ou 10 m), les bêtes finissent à pied. LA BARRIÈRE S'OUVRE DÈS QU'ON APPROCHE (Benjamin, après essai : « elle reste
    // fermée et le joueur, il va pas comprendre ») : une remorque, ou le joueur s'il a une livraison à faire ici ; le commerçant ne fait que la refermer.
    // Son avant (+Z) sort de l'enclos, vers la remorque. Pas besoin d'être parfait : voir les tolérances. Sans quai, rien ne change.
    public class QuaiLivraison : MonoBehaviour
    {
        [Tooltip("Une remorque « arrive » quand son arrière est à cette distance de la barrière (m) : on lui ouvre.")]
        [SerializeField, Min(1f)] float distanceArrivee = 20f;
        [Tooltip("Garée devant : l'arrière à moins de cette distance de la barrière (m) ; les bêtes finissent à pied.")]
        [SerializeField, Min(0.2f)] float distanceGaree = 12f;
        [Tooltip("De combien elle peut être décalée sur le côté (m).")]
        [SerializeField, Min(0.1f)] float decalageGaree = 5f;
        [Tooltip("De combien elle peut être de travers (degrés).")]
        [SerializeField, Range(1f, 80f)] float angleGaree = 60f;
        [Tooltip("Les pneus l'arrêtent quand son arrière arrive là (m ; 0 : à la barrière).")]
        [SerializeField] float arret = 0f;
        [Tooltip("Les deux battants de la barrière (pivots aux poteaux) : ils s'ouvrent vers l'intérieur.")]
        [SerializeField] Transform battantGauche, battantDroit;
        [SerializeField] Renderer lampe;
        [Tooltip("Où est le bouton (repère du quai).")]
        [SerializeField] Vector3 placeBouton = new Vector3(3.3f, 1.35f, 0.2f);

        static readonly Color Eteinte = new Color(0.35f, 0.1f, 0.08f), Verte = new Color(0.2f, 1f, 0.3f);

        public EnclosVente Enclos { get; private set; }
        // La remorque à quai (null : aucune).
        public Remorque Remorque { get; private set; }
        BoutonVan bouton;
        float prochainRegard, ouverture;
        Quaternion departG, departD;

        void Awake()
        {
            Enclos = GetComponentInParent<EnclosVente>();
            bouton = BoutonVan.Creer(null, transform, placeBouton, Quaternion.Euler(0f, 180f, 0f));
            if (battantGauche) departG = battantGauche.localRotation;
            if (battantDroit) departD = battantDroit.localRotation;
            Colorer();
        }

        void Update()
        {
            // elle touche les pneus : elle s'arrête là (2026-12-17 : rien ne l'arrêtait, elle traversait le quai)
            if (Remorque && Arriere(Remorque).z < arret) Remorque.Buter();
            if (Time.time >= prochainRegard)
            {
                prochainRegard = Time.time + 0.15f;
                Regarder();
            }
            float voulue = OuvertPourPnj || (Remorque && Remorque.EnDescente) || joueurAttendu || ((Remorque || approche) && (!attendDepart || LivraisonAttendue)) ? 1f : 0f;
            if (ouverture == voulue) return;
            ouverture = Mathf.MoveTowards(ouverture, voulue, Time.deltaTime / 0.7f);
            float angle = 100f * Mathf.SmoothStep(0f, 1f, ouverture);
            if (battantGauche) battantGauche.localRotation = departG * Quaternion.Euler(0f, angle, 0f);
            if (battantDroit) battantDroit.localRotation = departD * Quaternion.Euler(0f, -angle, 0f);
        }

        Remorque approche;      // une remorque arrive
        public Remorque EnApproche => Remorque ? Remorque : approche;

        [Tooltip("Une livraison est attendue ici : la barrière s'ouvre aussi quand le joueur, à pied ou au volant, est à cette distance (m).")]
        [SerializeField, Min(1f)] float distanceJoueur = 12f;
        bool attendDepart;      // refermée par le commerçant : elle le reste tant que la remorque est devant
        bool joueurAttendu;     // le joueur est tout près, avec une livraison à faire ici
        public bool Ouverte => ouverture >= 0.95f;
        public void Refermer() => attendDepart = true;

        // Un commerçant attend encore des bêtes dans cet enclos.
        bool LivraisonAttendue
        {
            get
            {
                foreach (var c in NegociationCommercant.Tous) if (c && c.Enclos == Enclos && c.ALivrer != null && !c.CompteBon) return true;
                return false;
            }
        }

        // Où il se tient : dehors, à côté de la barrière (du côté du poteau du bouton), hors du passage des bêtes.
        public Vector3 PlaceAccueil => transform.TransformPoint(new Vector3((battantDroit ? battantDroit.localPosition.x : 2.7f) + 1.8f, 0f, 0.9f));
        // Un PNJ décharge ici (LivraisonHill : leur remorque n'est pas un van) : la barrière s'ouvre.
        public bool OuvertPourPnj { get; set; }
        float immobile;
        bool manqueNote;

        void Regarder()
        {
            Remorque la = null, pres = null;
            // celle qui est à quai y reste tant qu'elle n'est pas vraiment repartie
            if (Remorque && (Remorque.EnDescente || AQuai(Remorque, 1.2f))) la = Remorque;
            foreach (var r in Ranch.Remorque.Toutes)
            {
                if (!r || !r.EstUnVan) continue;
                if (!la && AQuai(r, 1f)) la = r;
                var a = Arriere(r);
                if (a.z > -7f && a.z < distanceArrivee && Mathf.Abs(a.x) < decalageGaree * 1.6f) pres = r;
            }
            approche = pres;
            joueurAttendu = Joueur.Actuel && (Joueur.Actuel.transform.position - transform.position).sqrMagnitude < distanceJoueur * distanceJoueur && LivraisonAttendue;
            if (!pres && !la) attendDepart = false;
            Manque(la ? null : pres);
            if (la == Remorque) return;
            if (Remorque) Remorque.Quai = null;
            Remorque = la;
            if (la) la.Quai = this;
            bouton.Van = la;
            Colorer();
            NegociationCommercant.Noter(la ? $"à quai : {la.name}, {la.NombreBetes} bête(s) dedans ({Ecarts(la)})" : "plus de remorque à quai");
        }

        // Arrêtée tout près sans être à quai : de combien c'est raté (le journal).
        void Manque(Remorque r)
        {
            if (!r || Mathf.Abs(r.VitesseRoute) > 0.05f) { immobile = 0f; if (!r) manqueNote = false; return; }
            immobile += 0.15f;
            if (immobile < 1.5f || manqueNote) return;
            manqueNote = true;
            NegociationCommercant.Noter($"arrêtée devant le quai sans y être : {r.name} ({Ecarts(r)})");
        }

        // L'arrière de la remorque dans le repère du quai, et son angle.
        Vector3 Arriere(Remorque r) => transform.InverseTransformPoint(r.PointArriere);
        float Angle(Remorque r) => Vector3.Angle(Vector3.ProjectOnPlane(r.transform.forward, Vector3.up), transform.forward);
        string Ecarts(Remorque r) { var a = Arriere(r); return $"à {a.z:0.0} m, décalée de {a.x:0.0} m, {Angle(r):0}°"; }

        bool AQuai(Remorque r, float marge)
        {
            var a = Arriere(r);
            return a.z > -7f && a.z < distanceGaree * marge && Mathf.Abs(a.x) < decalageGaree * marge && Angle(r) < angleGaree * marge;
        }

        // Juste derrière la barrière, à l'intérieur : une bête y passe avant d'aller à sa place.
        public Vector3 Entree => transform.TransformPoint(new Vector3(0f, 0f, -3f));

        // Le chemin d'une bête descendue ici : devant la barrière si elle en est loin ou de côté, l'entrée, sa place. Rend le rang à partir duquel elle passe la barrière.
        public int CheminVers(Vector3 depuis, Vector3 place, System.Collections.Generic.List<Vector3> points)
        {
            points.Clear();
            if (Enclos && Enclos.Contient(depuis)) { points.Add(place); return 0; }
            var p = transform.InverseTransformPoint(depuis);
            if (p.z > 3.5f || Mathf.Abs(p.x) > 1.6f) points.Add(transform.TransformPoint(new Vector3(0f, 0f, 2.4f)));
            int passe = points.Count;
            points.Add(Entree);
            points.Add(place);
            return passe;
        }

        void Colorer()
        {
            if (!lampe) return;
            lampe.material.color = Remorque ? Verte : Eteinte;
        }
    }
}
