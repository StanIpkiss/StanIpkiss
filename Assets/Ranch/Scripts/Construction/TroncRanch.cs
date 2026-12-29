using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Une cible du lasso qui dit elle-même où la boucle se serre (dans son repère) : sans cela, le lasso cherche un cou.
    public interface IAttacheLasso
    {
        Vector3 PointLasso { get; }
    }

    // UN TRONC ABATTU (essai du ranch dans la forêt, 2026-12-29) : il reste au sol ; le joueur le prend au lasso et le traîne jusqu'au tas de bois, à pied (plus lent) ou
    // à cheval. Son bout suit la corde, l'autre bout traîne derrière. Clic droit : la corde le lâche (Lasso). Prefabs/Exterieur/Bois/TroncSapin, son axe sur Z.
    // Dans « Le ranch qui grandit », ce sont les hommes du voisin qui le tirent (AttraperParUnHomme, EmployeVoisin) : la même traîne, au bout de leur corde.
    public class TroncRanch : MonoBehaviour, ICibleLasso, IAttacheLasso
    {
        [Tooltip("Longueur et rayon du tronc (m).")]
        [SerializeField, Min(0.5f)] float longueur = 4.2f;
        [SerializeField, Min(0.05f)] float rayon = 0.24f;
        [Tooltip("La corde se raccourcit à cette vitesse (m/s) quand on vient de le prendre de loin.")]
        [SerializeField, Min(0.5f)] float vitesseRamener = 4f;

        static readonly List<TroncRanch> tous = new List<TroncRanch>();
        public static IReadOnlyList<TroncRanch> Tous => tous;
        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        public float Longueur => longueur;
        public float Rayon => rayon;

        // Celui que tire le joueur (null : aucun), et ce qu'il ralentit sa marche.
        static TroncRanch tire;
        public static float Frein(Mains mains) =>
            tire && tire.mains == mains && !mains.Monture && ForetRanch.Actuelle ? ForetRanch.Actuelle.Reglages.vitesseAPied : 1f;

        Mains mains;
        bool auTas;
        float corde;
        Vector3 avant, arriere;

        public bool Tenu => mains || homme;

        // ───── Un homme du voisin ─────

        Transform homme;
        CordeTiree cordeDeLHomme;
        // Celui qui vient le chercher : les autres le laissent.
        public Employe Reserve { get; set; }

        public bool AttraperParUnHomme(Transform qui)
        {
            if (!PeutEtreAttrapee) return false;
            homme = qui;
            Prendre();
            cordeDeLHomme = CordeTiree.Creer(transform);
            return true;
        }

        // ───── Le lasso ─────

        public string Nom => "le tronc";
        public Vector3 PointLasso => new Vector3(0f, 0f, longueur * 0.5f - 0.35f);
        public bool PeutEtreAttrapee => !auTas && !Tenu;

        public bool Attraper(Mains lesMains, Lasso lasso)
        {
            if (!PeutEtreAttrapee) return false;
            mains = lesMains;
            tire = this;
            Prendre();
            return true;
        }

        void Prendre()
        {
            // le bout le plus près de celui qui tire passe devant
            Vector3 moi = Porteur.position;
            Vector3 a = transform.position + transform.forward * longueur * 0.5f, b = transform.position - transform.forward * longueur * 0.5f;
            bool demiTour = (b - moi).sqrMagnitude < (a - moi).sqrMagnitude;
            if (demiTour) transform.rotation = Quaternion.AngleAxis(180f, Vector3.up) * transform.rotation;
            avant = demiTour ? b : a;
            arriere = demiTour ? a : b;
            corde = Distance(avant, moi);
        }

        public bool TenueAuLasso(Mains lesMains, Lasso lasso) => mains && mains == lesMains;
        public void EnleverLeLasso(Mains lesMains) => Lacher();

        public void Lacher()
        {
            mains = null;
            homme = null;
            Reserve = null;
            if (cordeDeLHomme) Destroy(cordeDeLHomme.gameObject);
            if (tire == this) tire = null;
        }

        // Il part sur le tas : plus rien ne le prend.
        public void Ranger()
        {
            auTas = true;
            Lacher();
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        }

        // ───── Traîné ─────

        Transform Porteur => homme ? homme : mains.Monture ? mains.Monture.transform : mains.Joueur.transform;

        static float Distance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        void Update()
        {
            var foret = ForetRanch.Actuelle;
            if (!Tenu || !foret) return;
            Vector3 moi = Porteur.position;
            float voulue = homme ? foret.Reglages.cordeDesHommes : mains.Monture ? foret.Reglages.cordeACheval : foret.Reglages.cordeAPied;
            corde = Mathf.Max(voulue, Mathf.MoveTowards(corde, voulue, vitesseRamener * Time.deltaTime));
            Vector3 ecart = avant - moi;
            ecart.y = 0f;
            if (cordeDeLHomme) cordeDeLHomme.Tendre(homme, avant + Vector3.up * 0.1f);
            if (ecart.magnitude <= corde) return;   // (la corde n'est pas tendue)
            avant = Degager(moi + ecart.normalized * corde);
            Vector3 axe = avant - arriere;
            axe.y = 0f;
            axe = axe.sqrMagnitude > 0.0001f ? axe.normalized : transform.forward;
            arriere = Degager(avant - axe * longueur);
            axe = avant - arriere;
            axe.y = 0f;
            arriere = avant - axe.normalized * longueur;
            Poser(avant, arriere);
            if (foret.Tas && foret.Tas.Proche(avant)) foret.Tas.Recevoir(this);
        }

        void Poser(Vector3 a, Vector3 b)
        {
            float bas = ForetRanch.Actuelle.Zone.transform.position.y;
            a.y = TerrainJeu.Sol(a, bas) + rayon;
            b.y = TerrainJeu.Sol(b, bas) + rayon;
            transform.SetPositionAndRotation((a + b) * 0.5f, Quaternion.LookRotation(a - b));
        }

        // Un bout ne rentre pas dans un arbre, une clôture ni un mur : il glisse le long.
        static readonly Collider[] touches = new Collider[16];

        Vector3 Degager(Vector3 p)
        {
            const float R = 0.35f;
            var centre = new Vector3(p.x, ForetRanch.Actuelle.Zone.transform.position.y + 0.6f, p.z);
            int n = Physics.OverlapSphereNonAlloc(centre, R, touches, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = touches[i];
                if (c is TerrainCollider || c is CharacterController || c.attachedRigidbody || (c is MeshCollider m && !m.convex)) continue;
                if (c.GetComponentInParent<TroncRanch>() || c.GetComponentInParent<Animal>() || c.GetComponentInParent<Employe>() || c.GetComponentInParent<Joueur>()) continue;
                Vector3 hors = centre - c.ClosestPoint(centre);
                hors.y = 0f;
                float d = hors.magnitude;
                if (d < 0.001f || d >= R) continue;
                centre += hors / d * (R - d);
            }
            return new Vector3(centre.x, p.y, centre.z);
        }
    }
}
