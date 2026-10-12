using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Le tuyau de la voiture citerne. Rangé sur son support, on le prend ([E]) : son bout suit la main et
    // le tuyau pend entre la citerne et le joueur. Près de la source, [E] plonge le bout dans le bassin ;
    // près de la citerne d'un abreuvoir relié à la source, [E] le plonge dedans ; ailleurs, [E] le pose
    // au sol. On le reprend sur place, et [E] près de la voiture le range.
    // La pompe (boutons Marche / Arrêt, voir BoutonPompe) prend l'eau à la source, ou la donne à l'abreuvoir.
    // Trop loin de la citerne, il échappe des mains et tombe au sol.
    public class TuyauCiterne : MonoBehaviour
    {
        public enum Etat { Range, EnMain, AuSol, DansSource, DansAbreuvoir }

        [SerializeField] Citerne citerne;
        [Tooltip("Le support sur la citerne : le tuyau y est enroulé, et il en sort.")]
        [SerializeField] Transform support;
        [Tooltip("Le bout du tuyau (l'embout), avec son collider pour le reprendre.")]
        [SerializeField] Transform bout;
        [Tooltip("Le tuyau lui-même, dessiné du support au bout.")]
        [SerializeField] LineRenderer ligne;
        [Tooltip("Longueur du tuyau (m) : au-delà, il échappe des mains.")]
        [SerializeField] float longueur = 20f;
        [Tooltip("Distance max entre le joueur et le bassin de la source (ou la citerne d'un abreuvoir) pour y plonger le tuyau (m).")]
        [SerializeField] float porteeSource = 4f;
        [SerializeField] Key toucheInteraction = Key.E;

        const int Points = 24;
        // La moitié de la longueur de l'embout : le tuyau s'y emmanche par l'arrière.
        const float DemiEmbout = 0.15f;
        readonly Vector3[] trace = new Vector3[Points];
        Collider priseBout;
        Mains porteur;
        Source source;
        Abreuvoir abreuvoir;
        InterfaceJeu interfaceJeu;

        public Etat EtatActuel { get; private set; } = Etat.Range;
        public bool DansSource => EtatActuel == Etat.DansSource;
        // L'abreuvoir dont le bout est dans la citerne (sinon null).
        public Abreuvoir AbreuvoirBranche => EtatActuel == Etat.DansAbreuvoir ? abreuvoir : null;
        public bool Sorti => EtatActuel != Etat.Range;
        public Citerne Citerne => citerne;

        void Awake()
        {
            priseBout = bout.GetComponentInChildren<Collider>();
            ligne.positionCount = Points;
        }

        void Start() => interfaceJeu = FindAnyObjectByType<InterfaceJeu>();

        // ───── Les gestes ─────

        public string Refus(Mains mains)
        {
            if (mains.Tuyau) return null;
            if (mains.Brouette) return mains.LibererBrouette;
            if (mains.BeteMenee) return $"Les mains sont prises par le licol de {mains.BeteMenee.Nom}";
            if (mains.Inventaire.EnMain != null) return $"Range d'abord ce que tu tiens [{mains.Inventaire.Touche(mains.Inventaire.EnMain)}]";
            return null;
        }

        public void Prendre(Mains mains)
        {
            porteur = mains;
            mains.Tuyau = this;
            source = null;
            abreuvoir = null;
            EtatActuel = Etat.EnMain;
        }

        void Lacher(Etat nouvelEtat)
        {
            if (porteur) porteur.Tuyau = null;
            porteur = null;
            EtatActuel = nouvelEtat;
        }

        public void Ranger() => Lacher(Etat.Range);

        // Le tuyau en main : seuls ses gestes sont proposés (Interaction n'appelle que ceci).
        public void GererEnMain(IInteractif cible, Keyboard clavier, InterfaceJeu affichage)
        {
            bool agir = clavier != null && clavier[toucheInteraction].wasPressedThisFrame;
            // Près de sa citerne (on vise le camion, son support ou ses boutons) : on le range.
            if (cible is Component visee && visee.transform.IsChildOf(transform.parent))
            {
                affichage.AfficherInvite($"[{toucheInteraction}] Ranger le tuyau", true);
                if (agir) Ranger();
                return;
            }
            // La source et la citerne d'un abreuvoir peuvent être côte à côte : on prend la plus proche.
            var sourceProche = SourceProche(out float distanceSource);
            var abreuvoirProche = AbreuvoirProche(out float distanceAbreuvoir);
            if (sourceProche && distanceSource <= distanceAbreuvoir)
            {
                affichage.AfficherInvite($"[{toucheInteraction}] Mettre le tuyau dans la source", true);
                if (!agir) return;
                source = sourceProche;
                Lacher(Etat.DansSource);
                return;
            }
            if (abreuvoirProche)
            {
                affichage.AfficherInvite($"[{toucheInteraction}] Mettre le tuyau dans la citerne de l'abreuvoir", true);
                if (!agir) return;
                abreuvoir = abreuvoirProche;
                Lacher(Etat.DansAbreuvoir);
                return;
            }
            affichage.AfficherInvite($"[{toucheInteraction}] Poser le tuyau au sol    (source : remplir la voiture · citerne d'abreuvoir : la remplir)", true);
            if (agir) PoserAuSol(porteur.Joueur.transform.position + porteur.Joueur.transform.forward * 0.8f);
        }

        Source SourceProche(out float distance)
        {
            Source plusProche = null;
            distance = float.MaxValue;
            Vector3 joueur = Plat(porteur.Joueur.transform.position);
            foreach (var s in FindObjectsByType<Source>(FindObjectsSortMode.None))
            {
                float d = Vector3.Distance(Plat(s.PointBassin), joueur);
                if (d <= porteeSource && d < distance) { plusProche = s; distance = d; }
            }
            return plusProche;
        }

        // Seuls les abreuvoirs reliés à la source ont une citerne où brancher le tuyau.
        Abreuvoir AbreuvoirProche(out float distance)
        {
            Abreuvoir plusProche = null;
            distance = float.MaxValue;
            Vector3 joueur = Plat(porteur.Joueur.transform.position);
            foreach (var a in Abreuvoir.Tous)
            {
                if (!a.RelieALaSource) continue;
                float d = Vector3.Distance(Plat(a.EntreeTuyau), joueur);
                if (d <= porteeSource && d < distance) { plusProche = a; distance = d; }
            }
            return plusProche;
        }

        void PoserAuSol(Vector3 point)
        {
            Lacher(Etat.AuSol);
            bout.position = Sol(point) + Vector3.up * 0.05f;
            bout.rotation = Quaternion.LookRotation(Plat(point - support.position).normalized + Vector3.down * 0.01f);
        }

        // ───── Placement du bout et dessin du tuyau ─────

        void LateUpdate()
        {
            if (EtatActuel == Etat.EnMain && porteur)
            {
                var camera = porteur.CameraJoueur;
                bout.position = camera.position + camera.forward * 0.6f + camera.right * 0.25f - camera.up * 0.3f;
                bout.rotation = Quaternion.LookRotation(camera.forward);
                // Trop loin de la citerne : il échappe des mains.
                Vector3 ecart = Plat(porteur.Joueur.transform.position - support.position);
                if (ecart.magnitude > longueur)
                {
                    PoserAuSol(support.position + ecart.normalized * (longueur - 0.5f));
                    interfaceJeu?.AfficherMessage("Le tuyau est trop court : il t'a échappé des mains");
                }
            }
            else if (EtatActuel == Etat.DansSource && source)
            {
                bout.position = source.PointBassin - Vector3.up * 0.05f;
                bout.rotation = Quaternion.LookRotation(Vector3.down, Plat(source.PointBassin - support.position).normalized);
            }
            else if (EtatActuel == Etat.DansAbreuvoir)
            {
                // L'abreuvoir a été rangé (PC) : le tuyau retombe au sol.
                if (!abreuvoir || !abreuvoir.isActiveAndEnabled) PoserAuSol(bout.position);
                else
                {
                    // Branché sur le raccord, l'embout dépasse du flanc : on le vise sans que la cuve gêne.
                    Vector3 dedans = abreuvoir.DirectionEntreeTuyau;
                    bout.position = abreuvoir.EntreeTuyau + dedans * 0.05f;
                    bout.rotation = Quaternion.LookRotation(dedans);
                }
            }
            else if (EtatActuel == Etat.Range)
            {
                bout.SetPositionAndRotation(support.position, support.rotation);
            }

            // Le collider du bout gênerait la visée quand on le tient ; rangé, on reprend par le support.
            if (priseBout) priseBout.enabled = EtatActuel == Etat.AuSol || EtatActuel == Etat.DansSource || EtatActuel == Etat.DansAbreuvoir;
            ligne.enabled = Sorti;
            if (Sorti) Dessiner();
        }

        // Le tuyau en deux temps : il pend du support et traîne au sol jusque sous l'embout, puis remonte
        // et s'emmanche dans l'axe de l'embout, par son arrière (comme un vrai tuyau).
        void Dessiner()
        {
            Vector3 depart = support.position, arrivee = bout.position - bout.forward * DemiEmbout;
            Vector3 approche = arrivee - bout.forward * 0.3f;
            // Le pied de la remontée : au sol, un peu en retrait de l'embout.
            Vector3 coude = approche - Plat(bout.forward).normalized * 0.3f;
            Vector3 pied = Sol(coude) + Vector3.up * 0.04f;
            pied.y = Mathf.Min(pied.y, approche.y);

            // Du support au pied : plus il est déroulé (moins il est tendu), plus il traîne au sol.
            float sol = Mathf.Min(Sol(depart).y, pied.y - 0.04f) + 0.04f;
            float mou = Mathf.Clamp01(1f - Vector3.Distance(depart, pied) / longueur);
            Vector3 milieu = (depart + pied) / 2f;
            milieu.y = Mathf.Lerp(Mathf.Min(depart.y, pied.y) - 0.3f, sol, 0.5f + 0.5f * mou);
            const int PointsAuSol = 14;
            for (int i = 0; i < PointsAuSol; i++)
            {
                float t = i / (PointsAuSol - 1f), u = 1f - t;
                Vector3 p = u * u * depart + 2f * u * t * milieu + t * t * pied;
                p.y = Mathf.Max(p.y, sol);
                trace[i] = p;
            }
            // Du pied à l'embout : il remonte, se courbe et entre droit (le dernier point est l'embout).
            Vector3 virage = new Vector3(pied.x, approche.y, pied.z);
            int remontee = Points - PointsAuSol - 1;
            for (int i = 1; i <= remontee; i++)
            {
                float t = i / (float)remontee, u = 1f - t;
                trace[PointsAuSol - 1 + i] = u * u * pied + 2f * u * t * virage + t * t * approche;
            }
            trace[Points - 1] = arrivee;
            ligne.SetPositions(trace);
        }

        static Vector3 Plat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static Vector3 Sol(Vector3 point)
        {
            return Physics.Raycast(point + Vector3.up * 3f, Vector3.down, out RaycastHit impact, 10f, ~0, QueryTriggerInteraction.Ignore)
                ? impact.point : new Vector3(point.x, 0f, point.z);
        }
    }
}
