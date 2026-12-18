using UnityEngine;

namespace Ranch
{
    // LE QUAI DE DÉCHARGEMENT d'un enclos de vente (2026-12-17, Benjamin : « la livraison n'est pas agréable, surtout quand on a plus de bêtes » ;
    // « on peut tester et je te dis » ; À L'ESSAI). Le joueur recule sa remorque contre lui : la barrière s'ouvre, la lampe passe au vert, et le
    // bouton du quai (le même que dans le van) fait descendre les bêtes droit dans l'enclos, sans passer par la rue.
    // Son avant (+Z) sort de l'enclos, vers la remorque. Pas besoin d'être parfait : voir les tolérances. Sans quai, rien ne change.
    public class QuaiLivraison : MonoBehaviour
    {
        [Tooltip("La barrière s'ouvre quand l'arrière d'une remorque arrive à cette distance (m).")]
        [SerializeField, Min(1f)] float distanceOuverture = 10f;
        [Tooltip("À quai : l'arrière à moins de cette distance de la barrière (m). Entrée dans l'enclos : à quai aussi.")]
        [SerializeField, Min(0.2f)] float distanceQuai = 3f;
        [Tooltip("De combien elle peut être décalée sur le côté (m).")]
        [SerializeField, Min(0.1f)] float decalageQuai = 2.2f;
        [Tooltip("De combien elle peut être de travers (degrés).")]
        [SerializeField, Range(1f, 80f)] float angleQuai = 35f;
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

        static readonly System.Collections.Generic.List<QuaiLivraison> tous = new System.Collections.Generic.List<QuaiLivraison>();
        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OublierTous() => tous.Clear();

        // Le quai devant lequel recule cette remorque (le radar de recul) : la distance qui reste avant d'y être, et si elle y est.
        public static bool Vise(Remorque r, out float reste, out bool aQuai)
        {
            foreach (var q in tous)
            {
                if (!q || !r.EstUnVan) continue;
                aQuai = q.Remorque == r;
                var a = q.Arriere(r);
                reste = Mathf.Max(0f, a.z - q.distanceQuai);
                if (aQuai || (a.z > 0f && a.z < q.distanceOuverture + 2f && Mathf.Abs(a.x) < q.decalageQuai * 2f && q.Angle(r) < 60f)) return true;
            }
            reste = float.MaxValue;
            aQuai = false;
            return false;
        }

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
            float voulue = Remorque || approche || OuvertPourPnj ? 1f : 0f;
            if (ouverture == voulue) return;
            ouverture = Mathf.MoveTowards(ouverture, voulue, Time.deltaTime / 0.7f);
            float angle = 100f * Mathf.SmoothStep(0f, 1f, ouverture);
            if (battantGauche) battantGauche.localRotation = departG * Quaternion.Euler(0f, angle, 0f);
            if (battantDroit) battantDroit.localRotation = departD * Quaternion.Euler(0f, -angle, 0f);
        }

        bool approche;          // une remorque arrive : la barrière est déjà ouverte
        // Un PNJ décharge ici (LivraisonHill : leur remorque n'est pas un van) : la barrière s'ouvre.
        public bool OuvertPourPnj { get; set; }
        float immobile;
        bool manqueNote;

        void Regarder()
        {
            Remorque la = null, pres = null;
            // celle qui est à quai y reste tant qu'elle n'est pas vraiment repartie
            if (Remorque && (Remorque.EnDescente || AQuai(Remorque, 1.5f))) la = Remorque;
            foreach (var r in Ranch.Remorque.Toutes)
            {
                if (!r || !r.EstUnVan) continue;
                if (!la && AQuai(r, 1f)) la = r;
                var a = Arriere(r);
                if (a.z > -7f && a.z < distanceOuverture && Mathf.Abs(a.x) < decalageQuai * 2f) pres = r;
            }
            approche = pres;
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
            return a.z > -7f && a.z < distanceQuai * marge && Mathf.Abs(a.x) < decalageQuai * marge && Angle(r) < angleQuai * marge;
        }

        // Juste derrière la barrière, à l'intérieur : une bête y passe avant d'aller à sa place.
        public Vector3 Entree => transform.TransformPoint(new Vector3(0f, 0f, -3f));

        void Colorer()
        {
            if (!lampe) return;
            lampe.material.color = Remorque ? Verte : Eteinte;
        }
    }
}
