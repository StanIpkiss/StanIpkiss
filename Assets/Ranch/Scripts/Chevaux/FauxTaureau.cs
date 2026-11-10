using UnityEngine;

namespace Ranch
{
    // Le faux taureau de la séance « Tenir la corde » (SeanceCorde) : une silhouette sur un socle, posée dans la carrière le temps de la séance. Il se prend au lasso comme une bête ;
    // le cheval le tient quand le joueur descend ; le joueur vient l'immobiliser avec [E]. Forme provisoire (Benjamin, 2026-11-05), en prefab depuis le 2026-11-08 (exercice gardé) :
    // Prefabs/Chevaux/Resources/SeancesCheval/FauxTaureau, la même forme que le code (Construire), réglable là ; sans lui, la forme est faite par code.
    public class FauxTaureau : MonoBehaviour, ICibleLasso, ITenuParCheval, IInteractif
    {
        const float Tremblement = 0.05f, FrequenceTremblement = 9f;

        SeanceCorde seance;
        Vector3 place;
        Cheval tenuPar;
        float course, vitesseRail, phaseRail;

        // Il va de gauche à droite ; arrêté, il reste où il est, sans revenir au centre.
        public bool SurRail { get; set; }
        // Il tire sur la corde.
        public bool Tire { get; set; }

        public string Nom => "le faux taureau";
        public bool PeutEtreAttrapee => seance.PeutEtrePris;
        public bool Attraper(Mains mains, Lasso lasso) => seance.Prendre();
        public bool TenueAuLasso(Mains mains, Lasso lasso) => seance.EstAuLasso;
        public void EnleverLeLasso(Mains mains) => seance.Relacher();

        public Cheval TenuPar => tenuPar;
        public void ConfierAuCheval(Cheval cheval) => tenuPar = cheval;
        public void ReprendreDuCheval(Mains mains)
        {
            tenuPar = null;
            seance.CordeReprise();
        }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = seance.PeutImmobiliser;
            return peutAgir ? "Immobiliser le faux taureau" : null;
        }

        public void Interagir(Mains mains) => seance.Immobiliser();

        public static FauxTaureau Creer(SeanceCorde seance, Transform carriere, Vector3 place, float course, float vitesseRail)
        {
            var modele = Resources.Load<FauxTaureau>(ObjetEffrayant.DossierModeles + NomModele);
            var faux = modele ? Instantiate(modele, carriere, false) : Construire();
            faux.name = "Faux taureau";
            faux.transform.SetParent(carriere, false);
            faux.transform.localPosition = place;
            faux.seance = seance;
            faux.place = place;
            faux.course = course;
            faux.vitesseRail = vitesseRail;
            return faux;
        }

        // Le nom de son prefab (Prefabs/Chevaux/Resources/SeancesCheval, créé par la migration « Chevaux : prefabs des objets des séances » ; tant qu'il manque, la forme
        // est faite par code, comme avant).
        public const string NomModele = "FauxTaureau";

        // Sa forme provisoire, au point zéro, sans parent (`materiau` : la matière de chaque couleur ; rien : MateriauxPartages). Sert aussi à la migration qui en fait le prefab.
        public static FauxTaureau Construire(System.Func<Color, Material> materiau = null)
        {
            var o = new GameObject("Faux taureau");
            var faux = o.AddComponent<FauxTaureau>();
            Color bois = new Color(0.55f, 0.38f, 0.2f), carton = new Color(0.3f, 0.2f, 0.14f), corne = new Color(0.9f, 0.86f, 0.72f);
            ObjetEffrayant.Forme(PrimitiveType.Cube, "Socle", o.transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.5f, 0.6f, 1.1f), bois, materiau);
            ObjetEffrayant.Forme(PrimitiveType.Cube, "Corps", o.transform, new Vector3(0f, 0.95f, 0f), new Vector3(0.45f, 0.75f, 1.6f), carton, materiau);
            ObjetEffrayant.Forme(PrimitiveType.Cube, "Tete", o.transform, new Vector3(0f, 1.2f, 1f), new Vector3(0.4f, 0.45f, 0.5f), carton, materiau);
            ObjetEffrayant.Forme(PrimitiveType.Cube, "Cornes", o.transform, new Vector3(0f, 1.48f, 1.05f), new Vector3(0.95f, 0.08f, 0.08f), corne, materiau);
            // Un corps pour le lasso, et pour que le cheval ne le traverse pas.
            var corps = o.AddComponent<BoxCollider>();
            corps.center = new Vector3(0f, 0.75f, 0.2f);
            corps.size = new Vector3(0.7f, 1.5f, 2f);
            return faux;
        }

        void Update()
        {
            if (SurRail) phaseRail += Time.deltaTime * vitesseRail / Mathf.Max(0.1f, course);
            float x = Mathf.Sin(phaseRail) * course;
            float secousse = Tire ? Mathf.Sin(Time.time * FrequenceTremblement * Mathf.PI * 2f) * Tremblement : 0f;
            transform.localPosition = place + Vector3.right * (x + secousse);
        }
    }
}
