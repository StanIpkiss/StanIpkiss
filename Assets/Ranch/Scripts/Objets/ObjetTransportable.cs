using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UN OBJET QU'ON TRANSPORTE (2026-11-28, Benjamin : le déménagement des Fox) : un carton, un meuble… Il ne va PAS dans la barre
    // d'inventaire : on le porte à DEUX MAINS (accroché au point de tenue, le corps y pose les mains tout seul : CorpsJoueur, prise
    // automatique), un seul à la fois (Mains.Porte) ; [E] le prend, la touche de dépose le pose devant soi. Porté, il RALENTIT et empêche de
    // courir (réglable). Il se RANGE dans un coffre de véhicule (CoffreVehicule, le système de stock : il prend une case, caché) ; un clic
    // sur lui dans le menu du coffre le remet dans les mains (jamais dans la barre d'inventaire). Au sol, il a sa physique (Rigidbody).
    [RequireComponent(typeof(Rigidbody))]
    public class ObjetTransportable : MonoBehaviour, IInteractif, IObjetInventaire
    {
        public enum Etat { AuSol, Porte, Range }

        [Header("L'objet")]
        [Tooltip("Son nom dans les phrases (« le carton », « le fauteuil »).")]
        [SerializeField] string nom = "le carton";
        [Tooltip("Son image dans les cases d'un rangement (coffre du véhicule).")]
        [SerializeField] Sprite image;

        [Header("Porté")]
        [Tooltip("Position quand on le porte, par rapport à la caméra (devant soi, à hauteur de ventre).")]
        [SerializeField] Vector3 positionPorte = new Vector3(0f, -0.55f, 0.65f);
        [Tooltip("Rotation (degrés) quand on le porte.")]
        [SerializeField] Vector3 rotationPorte = Vector3.zero;
        [Tooltip("Vitesse de marche quand on le porte (1 = normale ; un meuble lourd : plus bas).")]
        [SerializeField, Range(0.2f, 1f)] float facteurVitesse = 0.85f;
        [Tooltip("Coché : on ne peut pas courir en le portant.")]
        [SerializeField] bool empecheDeCourir = true;

        static readonly List<ObjetTransportable> tous = new List<ObjetTransportable>();
        public static IReadOnlyList<ObjetTransportable> Tous => tous;

        public string Nom => nom;
        public Sprite Image => image;
        public float FacteurVitesse => facteurVitesse;
        public bool EmpecheDeCourir => empecheDeCourir;
        public Etat EtatActuel { get; private set; } = Etat.AuSol;

        // IObjetInventaire : pour aller dans les cases d'un rangement.
        public TypeObjet Type => TypeObjet.Affaire;
        public int Niveau => 0;

        Rigidbody corps;
        Collider[] colliders;
        Mains porteur;

        void Awake()
        {
            corps = GetComponent<Rigidbody>();
            colliders = GetComponentsInChildren<Collider>(true);
            // (2026-11-29 : les roues de la casse traversaient le sol) un MeshCollider pas convexe est ignoré par la physique d'un Rigidbody
            foreach (var c in colliders) if (c is MeshCollider m && !m.convex) m.convex = true;
            tous.Add(this);
        }

        void OnDestroy()
        {
            tous.Remove(this);
            if (porteur && porteur.Porte == this) porteur.Porte = null;
        }

        // ───── [E] dessus ─────

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (EtatActuel != Etat.AuSol) return "";
            string pris = MainsPrises(mains);
            if (pris != null) return pris;
            peutAgir = true;
            return $"Prendre {nom}";
        }

        public void Interagir(Mains mains)
        {
            Decrire(mains, out bool ok);
            if (ok) Prendre(mains);
        }

        // Ce qui occupe les mains (null : elles sont libres pour porter).
        public static string MainsPrises(Mains mains)
        {
            if (mains.Porte) return $"Les mains sont prises par {mains.Porte.nom}";
            if (mains.PouleTenue) return "Les mains sont prises par la poule";
            if (mains.BeteMenee) return $"Les mains sont prises par le licol de {mains.BeteMenee.Nom}";
            if (mains.Brouette) return mains.LibererBrouette;
            if (mains.Pancarte) return "Les mains sont prises par la pancarte (remets-la sur son poteau)";
            if (mains.Tuyau) return "Les mains sont prises par le tuyau de la citerne";
            if (mains.Inventaire && mains.Inventaire.EnMain != null) return "Range d'abord ce que tu tiens";
            return null;
        }

        // ───── Porté ─────

        public void Prendre(Mains mains)
        {
            gameObject.SetActive(true);
            porteur = mains;
            mains.Porte = this;
            EtatActuel = Etat.Porte;
            corps.isKinematic = true;
            corps.interpolation = RigidbodyInterpolation.None;
            foreach (var c in colliders) if (c) c.enabled = false;   // il ne pousse ni le joueur ni ce qu'il frôle
            transform.SetParent(mains.PointDeTenue, false);
            transform.SetLocalPositionAndRotation(positionPorte, Quaternion.Euler(rotationPorte));
        }

        // IObjetInventaire : sorti d'un rangement, il va dans les mains.
        public void Sortir(Mains mains) => Prendre(mains);

        // Posé DEVANT le joueur, là où il regarde, au sol (2026-11-28, Benjamin : « quand je le lâche il tombe derrière le joueur » : posé à
        // 0,9 m du corps, un meuble d'1 m chevauchait sa capsule et la physique le rejetait) : à une distance qui dépend de sa taille (il ne
        // touche pas le joueur), et il ignore le joueur une demi-seconde, le temps de se poser.
        public void Lacher(Transform joueur)
        {
            var mains = joueur ? joueur.GetComponent<Mains>() : null;
            Vector3 regard = mains && mains.CameraJoueur ? mains.CameraJoueur.forward : joueur.forward;
            regard.y = 0f;
            if (regard.sqrMagnitude < 0.01f) regard = joueur.forward;
            regard.Normalize();
            Liberer();
            gameObject.SetActive(true);
            var rotation = Quaternion.LookRotation(regard, Vector3.up);
            transform.SetPositionAndRotation(joueur.position, rotation);
            // sa demi-profondeur dans la direction du regard, et le rayon du joueur
            var b = Bornes();
            float demi = Mathf.Abs(regard.x) * b.extents.x + Mathf.Abs(regard.z) * b.extents.z;
            var capsule = joueur.GetComponent<CharacterController>();
            float rayon = capsule ? capsule.radius * Mathf.Max(joueur.lossyScale.x, joueur.lossyScale.z) : 0.4f;
            Vector3 devant = joueur.position + regard * (rayon + demi + 0.15f);
            Vector3 sol = Physics.Raycast(devant + Vector3.up * 1.5f, Vector3.down, out RaycastHit impact, 4f, ~0, QueryTriggerInteraction.Ignore) ? impact.point : devant;
            // posé par sa boîte (le pivot n'est pas forcément sous l'objet), son centre à la place voulue
            transform.position += sol - transform.position;
            b = Bornes();
            transform.position += new Vector3(devant.x - b.center.x, sol.y - b.min.y + 0.02f, devant.z - b.center.z);
            EtatActuel = Etat.AuSol;
            foreach (var c in colliders) if (c) c.enabled = true;
            corps.isKinematic = false;
            corps.interpolation = RigidbodyInterpolation.Interpolate;
            corps.linearVelocity = Vector3.zero;
            corps.angularVelocity = Vector3.zero;
            if (capsule) StartCoroutine(IgnorerUnMoment(capsule, 0.5f));
        }

        System.Collections.IEnumerator IgnorerUnMoment(Collider autre, float duree)
        {
            foreach (var c in colliders) if (c && autre) Physics.IgnoreCollision(c, autre, true);
            yield return new WaitForSeconds(duree);
            foreach (var c in colliders) if (c && autre) Physics.IgnoreCollision(c, autre, false);
        }

        // IObjetInventaire : rangé dans une case (le coffre du véhicule), il disparaît du monde.
        public void Ranger()
        {
            Liberer();
            EtatActuel = Etat.Range;
            corps.isKinematic = true;
            gameObject.SetActive(false);
        }

        // Rangé ET VISIBLE à sa case d'un coffre de véhicule (la benne : on voit ce qu'on transporte) : il suit le véhicule, sans collider
        // (on vise la benne à travers lui).
        public void MontrerDans(Transform place)
        {
            if (porteur && porteur.Porte == this) porteur.Porte = null;
            porteur = null;
            EtatActuel = Etat.Range;
            corps.isKinematic = true;
            corps.interpolation = RigidbodyInterpolation.None;
            foreach (var c in colliders) if (c) c.enabled = false;
            gameObject.SetActive(true);
            transform.SetParent(place, false);
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        void Liberer()
        {
            if (porteur && porteur.Porte == this) porteur.Porte = null;
            porteur = null;
            transform.SetParent(null, true);
        }

        // Ce qu'il occupe dans le monde (ses rendus).
        public Bounds Bornes()
        {
            var rendus = GetComponentsInChildren<Renderer>();
            if (rendus.Length == 0) return new Bounds(transform.position, Vector3.one * 0.4f);
            var b = rendus[0].bounds;
            for (int i = 1; i < rendus.Length; i++) b.Encapsulate(rendus[i].bounds);
            return b;
        }

        // Il ne bouge plus (au sol et posé).
        public bool Immobile => EtatActuel == Etat.AuSol && (corps.isKinematic || corps.linearVelocity.sqrMagnitude < 0.05f);
    }
}
