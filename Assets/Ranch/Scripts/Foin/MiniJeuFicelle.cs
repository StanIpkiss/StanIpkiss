using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // DÉNOUER LA FICELLE DE LA GROSSE BOTTE (2026-12-22, Docs/Foin.md, à l'essai ; Benjamin : « quelque chose avec la souris où le joueur doit tirer, comme un
    // nœud… la caméra qui change »). [E] sur la ficelle : la caméra se met devant la botte, un peu au-dessus, souris libre. On attrape un bout du nœud (cerne jaune), clic
    // tenu, et on tire, dans le sens qu'on veut : l'oreille rétrécit, ça résiste, ça lâche, et le brin de devant vient avec la souris tant qu'on le tient. Lâché trop tôt, le
    // nœud reste à moitié défait. Un seul nœud, une seule tirée ; ensuite la caméra revient toute seule. [E] : on s'arrête là. Aucun texte.
    public class MiniJeuFicelle : MiniJeu
    {
        [Header("La ficelle")]
        [SerializeField] FicelleBotte ficelle;
        [Tooltip("Où la caméra se met, dans le repère du support (devant : -Z), et ce qu'elle regarde.")]
        [SerializeField] Vector3 placeCamera = new Vector3(0f, 2f, -1.49f);
        [SerializeField] Vector3 regarde = new Vector3(0f, 1.12f, -0.28f);
        [Tooltip("À combien de pixels d'un bout on l'attrape (écran de 1080 de haut).")]
        [SerializeField, Min(10f)] float rayonSaisie = 85f;
        [Tooltip("Secondes avant que la caméra revienne, quand elle est détachée.")]
        [SerializeField, Min(0f)] float attenteFin = 0.6f;
        [Tooltip("Le recul de la caméra quand un nœud lâche (m).")]
        [SerializeField, Min(0f)] float recul = 0.07f;

        Camera vue;
        bool tenue;
        int cote, survole = -1;   // le bout tenu, celui sous la souris (0 : gauche, 1 : droite, -1 : aucun)
        Vector3 point;
        float fin = -1f, choc;
        LineRenderer[] cernes;
        readonly List<Renderer> caches = new List<Renderer>();

        protected override bool OutilALaSouris => false;
        protected override bool InclinaisonActive => false;
        protected override void PlacerOutil() { }
        protected override Vector3 PositionCadrage => placeCamera + new Vector3(0f, 0.3f, -1f) * (recul * choc);
        protected override Vector3 PointVise => regarde;

        public override string Decrire(Mains mainsDuJoueur, out bool peutAgir) { peutAgir = false; return null; }

        protected override void Commencer()
        {
            vue = mains.CameraJoueur.GetComponent<Camera>();
            tenue = false;
            survole = -1;
            fin = -1f;
            choc = 0f;
            // ce qu'il tient (la fourche) resterait devant la caméra : caché le temps du geste
            caches.Clear();
            if (mains.Inventaire && mains.Inventaire.EnMain is Component objet && objet)
                foreach (var r in objet.GetComponentsInChildren<Renderer>())
                    if (r.enabled) { r.enabled = false; caches.Add(r); }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        protected override void Terminer()
        {
            if (tenue) ficelle.Relacher();
            tenue = false;
            survole = -1;
            foreach (var r in caches) if (r) r.enabled = true;
            caches.Clear();
            MontrerCernes();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        protected override void MettreAJour()
        {
            choc = Mathf.MoveTowards(choc, 0f, Time.deltaTime / 0.22f);
            if (!actif) return;
            var souris = Mouse.current;
            if (souris != null && vue)
            {
                Vector2 ecran = souris.position.ReadValue();
                if (!tenue) Survoler(ecran);
                if (!tenue && survole >= 0 && souris.leftButton.wasPressedThisFrame)
                {
                    tenue = true;
                    cote = survole;
                    point = ficelle.Bout(cote);
                    ficelle.Prendre(cote);
                }
                if (tenue && souris.leftButton.isPressed)
                {
                    point = Vector3.Lerp(point, SousLaSouris(ecran), 1f - Mathf.Exp(-28f * Time.deltaTime));
                    if (ficelle.Tirer(point)) choc = 1f;
                }
                else if (tenue)
                {
                    ficelle.Relacher();
                    tenue = false;
                }
            }
            MontrerCernes();
            if (ficelle.Attachee) fin = -1f;
            else if (fin < 0f) fin = Time.time + attenteFin;
            else if (Time.time >= fin) Quitter();
        }

        // Le bout du nœud le plus près de la souris.
        void Survoler(Vector2 ecran)
        {
            survole = -1;
            if (!ficelle.Attachee) return;
            float mieux = rayonSaisie * Screen.height / 1080f;
            for (int c = 0; c < 2; c++)
            {
                Vector3 e = vue.WorldToScreenPoint(ficelle.Bout(c));
                float d = Vector2.Distance(ecran, e);
                if (e.z <= 0f || d >= mieux) continue;
                mieux = d;
                survole = c;
            }
        }

        // La main : à la hauteur des nœuds, face à la caméra, là où pointe la souris (FicelleBotte la garde hors du foin).
        Vector3 SousLaSouris(Vector2 ecran)
        {
            var rayon = vue.ScreenPointToRay(ecran);
            var plan = new Plane(-vue.transform.forward, transform.TransformPoint(new Vector3(0f, 1.13f, -0.25f)) - vue.transform.forward * 0.08f);
            return plan.Raycast(rayon, out float d) ? rayon.GetPoint(d) : point;
        }

        // ───── Les cernes jaunes : ce qu'on peut attraper ─────

        void MontrerCernes()
        {
            if (cernes == null)
            {
                if (!actif) return;
                cernes = new LineRenderer[2];
                for (int i = 0; i < cernes.Length; i++)
                {
                    var o = new GameObject("Cerne");
                    o.transform.SetParent(transform, false);
                    var l = cernes[i] = o.AddComponent<LineRenderer>();
                    l.positionCount = 24;
                    l.loop = true;
                    l.useWorldSpace = true;
                    l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    l.sharedMaterial = MateriauxPartages.Trait();
                }
            }
            for (int i = 0; i < cernes.Length; i++)
            {
                bool ceBout = i == (tenue ? cote : survole);
                // en tirant, l'autre s'efface
                cernes[i].enabled = actif && ficelle.Attachee && (!tenue || ceBout);
                if (!cernes[i].enabled) continue;
                float rayon = ceBout ? 0.042f : 0.034f;
                cernes[i].widthMultiplier = ceBout ? 0.008f : 0.005f;
                cernes[i].startColor = cernes[i].endColor = new Color(1f, 0.82f, 0.2f, ceBout ? 0.95f : 0.5f);
                Vector3 centre = ficelle.Bout(i) - vue.transform.forward * 0.03f;
                for (int k = 0; k < 24; k++)
                {
                    float a = k * Mathf.PI * 2f / 24f;
                    cernes[i].SetPosition(k, centre + (vue.transform.right * Mathf.Cos(a) + vue.transform.up * Mathf.Sin(a)) * rayon);
                }
            }
        }
    }
}
