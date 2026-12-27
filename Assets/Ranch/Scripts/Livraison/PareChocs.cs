using System;
using UnityEngine;

namespace Ranch
{
    // UN VÉHICULE QUI ENCAISSE (2026-12-27, la livraison à protéger ; refait le même jour, Benjamin : « la voiture s'arrête, c'est pas du tout agréable »).
    // Son corps est une capsule au milieu : sans ça, le capot entrait d'un mètre dans une haie.
    //  - UN CHOC LE POUSSE (Encaisser, appelé par Carambolages) : il perd ou prend de la vitesse, glisse de côté, tourne, et sa caisse bascule.
    //  - CE QUI NE BOUGE PAS (haie, mur, arbre) : de face, il s'arrête et rebondit un peu ; en biais ou du coin, il glisse le long au lieu de se bloquer.
    // Posé sur le pick-up du joueur et ceux des Hill de la livraison ; les autres véhicules du jeu ne changent pas.
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(VehiculeAMoteur))]
    public class PareChocs : MonoBehaviour
    {
        public const float DemiLargeur = 1.1f, DemiLongueur = 2.3f;
        const float ForceChoc = 1.5f, Inertie = 2.2f, Prise = 0.3f, VrilleMax = 2f, FreinVrille = 6f, DeFace = 0.72f;

        // Ce qu'il a tapé qui ne bouge pas : la vitesse perdue d'un coup (m/s), et quoi.
        public event Action<float, Collider> Choc;
        // Comme ses pneus tiennent quand on le pousse de côté (m/s²), et ce qu'il pèse face aux autres.
        public float Adherence { get; set; } = 12f;
        public float Masse { get; set; } = 1.2f;
        // Sa glissade (m/s) et son tour sur lui-même (rad/s), en plus de sa conduite.
        public Vector3 Elan { get; private set; }
        public float Vrille { get; private set; }
        public float DernierCoup { get; private set; } = -100f;
        // On le pousse, là, maintenant (Trainer).
        public bool Traine => Time.time - derniereTraine < 0.25f;
        float derniereTraine = -100f;
        public VehiculeAMoteur Vehicule => vehicule ? vehicule : vehicule = GetComponent<VehiculeAMoteur>();

        static readonly RaycastHit[] touches = new RaycastHit[24];
        VehiculeAMoteur vehicule;
        RouesAuSol sol;
        float dernierFrottement = -100f;

        public static PareChocs De(VehiculeAMoteur v)
        {
            var p = v.GetComponent<PareChocs>();
            return p ? p : v.gameObject.AddComponent<PareChocs>();
        }

        public Vector3 Vitesse => transform.forward * Vehicule.Vitesse + Elan;
        public ChocsDeBoites.Boite Boite => new ChocsDeBoites.Boite(transform.position, transform.forward, DemiLargeur, DemiLongueur);

        // Il change de vitesse d'un coup de « dv » (m/s, repère du monde), touché en ce point.
        public void Encaisser(Vector3 dv, Vector3 point)
        {
            dv.y = 0f;
            Vector3 f = transform.forward;
            float long_ = Vector3.Dot(dv, f);
            Vehicule.Heurter(long_);
            Elan += dv - f * long_;
            Vector3 c = transform.position;
            float tour = ChocsDeBoites.Tour(new Vector2(dv.x, dv.z), new Vector2(c.x, c.z), new Vector2(point.x, point.z), Inertie) * Prise;
            Vrille = Mathf.Clamp(Vrille + tour, -VrilleMax, VrilleMax);
            DernierCoup = Time.time;
            Basculer(dv);
        }

        // On le pousse sans à-coup, pneus qui glissent : ce point de lui avance à « v » m/s dans ce sens. Poussé au milieu, il recule tout droit ; vers un
        // bout, il pivote et s'efface.
        public void Trainer(Vector3 sens, float v, Vector3 point)
        {
            Vector3 c = transform.position;
            float bras = ChocsDeBoites.Tour(new Vector2(sens.x, sens.z), new Vector2(c.x, c.z), new Vector2(point.x, point.z), 1f), lourd = Inertie + bras * bras;
            Elan = sens * (v * Inertie / lourd) - transform.forward * Vehicule.Vitesse;
            Vrille = v * bras / lourd;
            derniereTraine = Time.time;
        }

        // La caisse penche sur ses roues.
        void Basculer(Vector3 dv)
        {
            if (dv.sqrMagnitude < 0.6f) return;
            if (!sol) sol = GetComponent<RouesAuSol>();
            if (sol) sol.Cogner(transform.InverseTransformDirection(dv));
        }

        // Rend ce qu'il a vraiment fait (une haie a pu l'arrêter).
        public Vector3 Deplacer(Vector3 pas)
        {
            if (!(Vehicule.Corps is CharacterController corps) || !corps.enabled) return Vector3.zero;
            Vector3 avant = transform.position;
            corps.Move(pas + Vector3.down * 0.02f);
            return transform.position - avant;
        }
        public void Calmer() { Elan = Vector3.zero; Vrille = 0f; DernierCoup = -100f; }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (Elan.sqrMagnitude > 0.0001f)
            {
                Deplacer(Elan * dt);
                Elan = Vector3.MoveTowards(Elan, Vector3.zero, Adherence * dt);
            }
            if (Vrille != 0f)
            {
                transform.Rotate(0f, Vrille * Mathf.Rad2Deg * dt, 0f);
                Vrille = Mathf.MoveTowards(Vrille, 0f, FreinVrille * dt);
            }
            if (Vehicule.Vitesse > 0.01f) Devant(vehicule.Vitesse, dt);
        }

        void Devant(float v, float dt)
        {
            const float Depart = 0.6f;
            Vector3 f = transform.forward, ici = transform.TransformPoint(new Vector3(0f, 0.98f, Depart));
            float portee = DemiLongueur - Depart + v * dt + 0.08f;
            int n = Physics.BoxCastNonAlloc(ici, new Vector3(1f, 0.3f, 0.05f), f, touches, transform.rotation, portee, ~0, QueryTriggerInteraction.Ignore);
            int mieux = -1;
            for (int i = 0; i < n; i++)
                if (Arrete(touches[i].collider) && (mieux < 0 || touches[i].distance < touches[mieux].distance)) mieux = i;
            if (mieux < 0) return;
            var touche = touches[mieux];
            Vector3 normale = Vector3.ProjectOnPlane(touche.normal, Vector3.up);
            normale = touche.distance <= 0f || normale.sqrMagnitude < 0.01f ? -f : normale.normalized;
            // touché du coin de l'aile : ça le dévie, ça ne l'arrête pas
            float x = touche.distance > 0f ? transform.InverseTransformPoint(touche.point).x : 0f;
            if (Mathf.Abs(x) > 0.6f) normale = (normale - transform.right * (Mathf.Sign(x) * 1.4f)).normalized;
            float face = Mathf.Clamp01(-Vector3.Dot(normale, f));
            if (face >= DeFace)
            {
                if (v > ForceChoc)
                {
                    float rebond = Mathf.Min(v * 0.2f, 1.8f);
                    Vehicule.Heurter(-v - rebond);
                    DernierCoup = Time.time;
                    Basculer(-f * v);
                    Choc?.Invoke(v, touche.collider);
                }
                vehicule.ButerDevant(0f);
                return;
            }
            // il frotte : le nez revient le long de l'obstacle, il s'en écarte, il perd un peu de vitesse
            float dedans = v * face;
            Vector3 le_long = Vector3.ProjectOnPlane(f, normale);
            float angle = le_long.sqrMagnitude > 0.001f ? Vector3.SignedAngle(f, le_long, Vector3.up) : 0f;
            transform.Rotate(0f, Mathf.Clamp(angle, -170f * dt, 170f * dt), 0f);
            Deplacer(normale * ((dedans + 0.6f) * dt));
            if (Time.time - dernierFrottement > 0.4f && dedans > ForceChoc)
            {
                Vehicule.Heurter(-dedans * 0.6f);
                Basculer(normale * dedans);
                Choc?.Invoke(dedans, touche.collider);
            }
            else Vehicule.Heurter(-Mathf.Min(v, 4f * dt));
            dernierFrottement = Time.time;
        }

        // Ce qui arrête un véhicule : un mur, une haie, un arbre ; pas le sol, ni quelqu'un, ni une bête, ni un petit objet qui se pousse. Un autre
        // véhicule qui encaisse, et sa remorque : Carambolages.
        bool Arrete(Collider c)
        {
            if (!c || c is TerrainCollider || c.transform.IsChildOf(transform) || c.GetComponentInParent<PareChocs>()) return false;
            if (c.GetComponentInParent<Joueur>() || c.GetComponentInParent<HommeDeMain>() || c.GetComponentInParent<Animal>() || c.GetComponentInParent<CorpsPnj>()) return false;
            if (c.GetComponent<SolMarchable>()) return false;
            return !(c.attachedRigidbody && !c.attachedRigidbody.isKinematic && c.bounds.size.y < 0.6f);
        }
    }
}
