using UnityEngine;

namespace Ranch
{
    // Une CAMÉRA QUI SUIT un PNJ (outil de debug, 2026-11-16, Benjamin : « ajoute une caméra qui suit le PNJ pour que je voie »).
    // Une caméra à part, au-dessus de celle du joueur (profondeur + 10) : derrière et au-dessus de la voiture quand un conducteur roule,
    // derrière le PNJ quand il marche ; douce (elle rattrape sa cible). Le joueur garde ses commandes. Arreter : la vue du joueur revient.
    // Suit un conducteur (ConducteurPnj) ou n'importe quel PNJ (un habitant).
    public class CameraSuiviPnj : MonoBehaviour
    {
        [SerializeField] Vector3 derriereVoiture = new Vector3(0f, 4.5f, -10f);
        [SerializeField] Vector3 derrierePieton = new Vector3(0.6f, 2.2f, -4.5f);
        [Tooltip("Vitesse à laquelle elle rattrape sa place (plus haut : plus raide).")]
        [SerializeField] float douceur = 4f;

        ConducteurPnj conducteur;
        Transform pnj;
        Camera cam;

        public static CameraSuiviPnj Active { get; private set; }
        public Transform Suivi => pnj;

        public static void Suivre(ConducteurPnj c)
        {
            if (!c) return;
            Creer();
            Active.conducteur = c;
            Active.fixe = false;
            Active.pnj = c.transform;
            Active.Placer(true);
        }

        public static void Suivre(Transform t)
        {
            if (!t) return;
            Creer();
            Active.conducteur = t.GetComponent<ConducteurPnj>();
            Active.fixe = false;
            Active.pnj = t;
            Active.Placer(true);
        }

        static void Creer()
        {
            if (Active) return;
            var go = new GameObject("Caméra qui suit le PNJ (debug)");
            Active = go.AddComponent<CameraSuiviPnj>();
            Active.cam = go.AddComponent<Camera>();
            var principale = Camera.main;
            Active.cam.depth = (principale ? principale.depth : 0f) + 10f;
            Active.cam.fieldOfView = 60f;
            Active.cam.nearClipPlane = 0.1f;
            Active.cam.farClipPlane = principale ? principale.farClipPlane : 2000f;
        }

        // Une vue FIXE (l'essai du carrefour) : la caméra en « depuis », tournée vers « point ».
        public static void Regarder(Vector3 point, Vector3 depuis)
        {
            Creer();
            Active.conducteur = null;
            Active.pnj = null;
            Active.fixe = true;
            Active.transform.SetPositionAndRotation(depuis, Quaternion.LookRotation(point - depuis));
        }

        bool fixe;

        public static void Arreter()
        {
            if (Active) Destroy(Active.gameObject);
            Active = null;
        }

        void LateUpdate() => Placer(false);

        void Placer(bool dUnCoup)
        {
            if (fixe) return;
            if (!pnj) { Arreter(); return; }
            bool auVolant = conducteur && conducteur.vehicule
                            && (conducteur.EtapeEnCours == ConducteurPnj.Etape.Monte || conducteur.EtapeEnCours == ConducteurPnj.Etape.Roule);
            Transform cible = auVolant ? conducteur.vehicule.transform : pnj;
            Vector3 avant = Vector3.ProjectOnPlane(auVolant ? cible.forward : AvantDuCorps(pnj), Vector3.up);
            if (avant.sqrMagnitude < 1e-4f) avant = Vector3.forward;
            var repere = Quaternion.LookRotation(avant.normalized);
            Vector3 voulu = cible.position + repere * (auVolant ? derriereVoiture : derrierePieton);
            float t = dUnCoup ? 1f : 1f - Mathf.Exp(-douceur * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, voulu, t);
            var regard = Quaternion.LookRotation(cible.position + Vector3.up * (auVolant ? 1.2f : 1.3f) - transform.position);
            transform.rotation = dUnCoup ? regard : Quaternion.Slerp(transform.rotation, regard, t);
        }

        static Vector3 AvantDuCorps(Transform t)
        {
            var animator = t.GetComponentInChildren<Animator>();
            return animator ? OrientationPnj.Avant(animator, t) : t.forward;
        }
    }
}
