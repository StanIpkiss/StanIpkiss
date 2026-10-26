using UnityEngine;

namespace Ranch
{
    // Le poste de lavage de l'écurie : un enrouleur de tuyau contre le mur, le pistolet du tuyau (TuyauArrosage) et le mini-jeu de lavage
    // (LavageCheval). Le tuyau a la physique de la corde du lasso (CordeSimulee) : une vraie corde simulée point par point, attachée à
    // l'enrouleur d'un bout et au pistolet de l'autre. Il se déroule à mesure qu'on s'éloigne (jamais plus que sa longueur), tombe, frotte sur le
    // sol, se pose et s'accroche aux obstacles (poteaux, cloisons, seuil) ; quand on revient, ce qui est déroulé reste par terre, en boucles.
    // Le joueur peut le laisser par terre ([G]) ; pour le ranger, [E] sur l'enrouleur (RangementTuyau). Trop loin, le pistolet lui échappe.
    public class PosteLavage : MonoBehaviour
    {
        [Tooltip("Où le tuyau sort de l'enrouleur.")]
        [SerializeField] Transform ancrage;
        [Tooltip("Le tuyau (une ligne dans le monde).")]
        [SerializeField] LineRenderer ligne;
        [Tooltip("Longueur du tuyau (m) : au-delà, il s'enroule.")]
        [SerializeField, Min(2f)] float longueur = 22f;
        [Tooltip("Le tuyau reste à tant (m) au-dessus du sol : son rayon, et de quoi passer sur la dalle de l'écurie et la paille (sans collider : " +
           "le sol que voit la physique est le terrain en dessous).")]
        [SerializeField, Min(0f)] float gardeAuSol = 0.06f;

        [Header("Physique du tuyau (la même que la corde du lasso, voir CordeSimulee)")]
        [SerializeField] CordeSimulee.Reglages simulation = new CordeSimulee.Reglages
        {
            gravite = 9.81f, amortissement = 0.97f, frottement = 0.7f, raideurBoucle = 0f, rayonObstacles = 0.05f, passes = 8,
            vitesseMax = 8f,
        };

        const int PointsTuyau = 32;
        TuyauArrosage tuyau;
        LavageCheval lavage;
        Mains mains;
        CordeSimulee corde;
        readonly Vector3[] pointsCorde = new Vector3[PointsTuyau];
        readonly RaycastHit[] impacts = new RaycastHit[16];
        // Le tuyau est simulé (sorti du poste) ; la longueur déroulée jusqu'ici.
        bool sorti;
        float longueurDeroulee;

        public LavageCheval Lavage => lavage;
        public TuyauArrosage Tuyau => tuyau;

        void Awake()
        {
            tuyau = GetComponentInChildren<TuyauArrosage>(true);
            lavage = GetComponentInChildren<LavageCheval>(true);
            if (ligne) ligne.useWorldSpace = true;
            // La sonde : une petite sphère (trigger, ignorée des rayons) qui mesure les chevauchements du tuyau avec les obstacles.
            var objetSonde = new GameObject("SondeTuyau") { layer = 2 };
            objetSonde.transform.SetParent(transform, false);
            var sonde = objetSonde.AddComponent<SphereCollider>();
            sonde.isTrigger = true;
            corde = new CordeSimulee(PointsTuyau, 1, sonde, gardeAuSol, Ignorer, SolSous);
        }

        void Start() => mains = FindAnyObjectByType<Mains>();

        // Le tuyau ne se pose ni sur le joueur, ni sur son cheval, ni sur les bêtes, ni sur le poste.
        bool Ignorer(Collider c) =>
            c.transform.IsChildOf(transform) || c.GetComponentInParent<Animal>()
            || (mains && (c.transform.IsChildOf(mains.Joueur.transform) || (mains.Monture && c.transform.IsChildOf(mains.Monture.transform))));

        void LateUpdate()
        {
            if (!tuyau || !ligne || !ancrage) return;
            Vector3 enrouleur = ancrage.position;

            // Accroché : une courte ligne de l'enrouleur au pistolet.
            if (tuyau.AuPoste)
            {
                sorti = false;
                ligne.positionCount = 2;
                ligne.SetPosition(0, enrouleur);
                ligne.SetPosition(1, tuyau.transform.position);
                return;
            }

            Vector3 main;
            if (lavage && lavage.PistoletEnJeu) main = lavage.PositionPistolet;
            else if (tuyau.EnMain || tuyau.EstPose) main = tuyau.transform.position;
            // Dans une case de l'inventaire : le tuyau pend à la ceinture du joueur.
            else if (mains) main = mains.Joueur.transform.position + Vector3.up * 0.9f;
            else main = enrouleur;

            // Trop loin (tuyau en main ou à la ceinture) : il échappe des mains et reste par terre, tendu.
            if (mains && !tuyau.EstPose && !(lavage && lavage.PistoletEnJeu)
                && Vector3.Distance(mains.Joueur.transform.position, enrouleur) > longueur)
            {
                if (mains.Inventaire.Contient(tuyau)) mains.Inventaire.Retirer(tuyau);
                tuyau.Poser(mains.Joueur.transform);
                mains.Inventaire.Annoncer("Le tuyau est trop court : tu l'as lâché");
                return;
            }

            if (!sorti) Sortir(enrouleur, main);
            // Il se déroule quand on s'éloigne ; il ne se rembobine pas quand on revient (il reste en boucles au sol).
            longueurDeroulee = Mathf.Clamp(Mathf.Max(longueurDeroulee, Vector3.Distance(main, enrouleur) + 0.2f), 0.5f, longueur);
            corde.FixerFin(enrouleur);
            corde.Avancer(Time.deltaTime, main, longueurDeroulee, simulation);
            corde.CopierCorde(pointsCorde);
            ligne.positionCount = PointsTuyau;
            ligne.SetPositions(pointsCorde);
        }

        // Le tuyau sort de l'enrouleur : une ligne droite de la main à l'enrouleur, que la simulation fait tomber.
        void Sortir(Vector3 enrouleur, Vector3 main)
        {
            for (int i = 0; i < PointsTuyau; i++) pointsCorde[i] = Vector3.Lerp(main, enrouleur, i / (float)(PointsTuyau - 1));
            longueurDeroulee = Mathf.Max(0.5f, Vector3.Distance(main, enrouleur) + 0.2f);
            corde.Initialiser(pointsCorde, new[] { enrouleur }, longueurDeroulee, 0f);
            sorti = true;
        }

        // La hauteur du sol sous un point : la surface la plus haute qui ne dépasse pas « plafond » ; à défaut, la première au-dessus de lui
        // (le tuyau passe sous une barre au lieu d'y grimper). Comme pour la corde du lasso. NegativeInfinity s'il n'y a rien.
        float SolSous(Vector3 point, float plafond)
        {
            float haut = Mathf.Max(point.y, plafond) + 2f;
            int nombre = Physics.RaycastNonAlloc(new Vector3(point.x, haut, point.z), Vector3.down, impacts, haut - point.y + 6f,
                ~0, QueryTriggerInteraction.Ignore);
            float dessous = float.NegativeInfinity, plusBas = float.PositiveInfinity;
            for (int i = 0; i < nombre; i++)
            {
                if (Ignorer(impacts[i].collider)) continue;
                float y = impacts[i].point.y;
                if (y <= plafond) dessous = Mathf.Max(dessous, y);
                plusBas = Mathf.Min(plusBas, y);
            }
            if (!float.IsNegativeInfinity(dessous)) return dessous;
            if (float.IsPositiveInfinity(plusBas)) return float.NegativeInfinity;
            float sol = plusBas;
            for (int i = 0; i < nombre; i++)
            {
                if (Ignorer(impacts[i].collider)) continue;
                float y = impacts[i].point.y;
                if (y <= plusBas + 0.5f) sol = Mathf.Max(sol, y);
            }
            return sol;
        }
    }
}
