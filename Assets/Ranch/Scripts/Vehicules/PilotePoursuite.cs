using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE PILOTE D'UNE POURSUITE (2026-12-03, Benjamin : « la poursuite est catastrophique : il fait des grands détours alors qu'il peut aller
    // tout droit vers moi ; fais une IA intelligente » ; puis « ne prends pas des trucs déjà faits : c'est de l'amélioration de l'IA »).
    // Écrit pour CE métier (le pilote de la circulation suit les routes et le code : mesures du 2026-12-03, 29 km/h dans les virages,
    // marche arrière, tours de pâtés de maisons). À chaque image :
    //  1. LE BUT : là où sera la cible (sa voiture, ou lui à pied) quand il l'atteindra (anticipation : distance / sa vitesse, 1,5 s au
    //     plus) ;
    //  2. LA LIGNE DROITE : un bâtiment entre lui et le but (une boîte de la largeur de la voiture) ? Non : il va droit au but. Oui (depuis
    //     0,4 s) : il suit l'itinéraire du réseau routier vers la rue du but, refait chaque seconde, en visant 14 m devant lui sur cet
    //     itinéraire, jusqu'à ce que la ligne droite se libère ;
    //  3. LES CAPTEURS : un éventail de 15 directions (de −70° à +70° autour de la direction voulue) ; dans chacune, la distance libre
    //     (boîtes de la largeur de la voiture, jusqu'à 8 m + 1,3 s de route) ; il prend la meilleure (de la place, et proche de la direction
    //     voulue) : il dévie tout ce qui gêne (passant, voiture, poteau) sans s'arrêter tant qu'il reste un passage ;
    //  4. LE VOLANT vers cette direction ; LES PÉDALES : pleine vitesse, freinage au dernier moment pour un virage serré (plus l'angle est
    //     grand, moins vite) ou un obstacle (il doit pouvoir s'arrêter avant) ; près d'une cible lente, il se cale à sa vitesse ;
    //  5. COINCÉ (gaz, moins de 0,6 m/s pendant 1 s) : il recule 1,2 s en braquant à l'opposé, puis repart.
    // `Etat` et les chiffres (but, écart d'angle, distance libre) pour le journal de la chasse.
    public class PilotePoursuite : MonoBehaviour, IPiloteVehicule
    {
        [Tooltip("Sa vitesse la plus haute en chasse (m/s ; la voiture a aussi sa limite).")]
        [SerializeField] float vitesseMax = 25f;
        [Tooltip("Anticipation : il vise là où la cible sera dans (distance / sa vitesse) secondes, au plus ça.")]
        [SerializeField] float anticipationMax = 0.6f;   // (2026-12-03 : 1,5 s, il ne le lâchait jamais)
        [Tooltip("Demi-largeur (m) regardée par les capteurs (le pick-up fait ~2 m de large).")]
        [SerializeField] float demiLargeur = 1.05f;
        [Tooltip("Du centre de la voiture à son avant (m).")]
        [SerializeField] float avant = 2.6f;
        [Tooltip("Freinage qu'il s'autorise (m/s²) : grand, il freine tard et fort.")]
        [SerializeField] float freinage = 7f;   // (2026-12-03, « un tout petit peu moins sportive » : 10 → 7)

        public Transform Cible { get; set; }
        public string Etat { get; private set; } = "";
        public float EcartAngle { get; private set; }
        public float DistanceLibre { get; private set; }
        public bool ParLaRoute { get; private set; }
        public float VitesseVoulue { get; private set; }

        static readonly float[] Eventail = { 0f, 10f, -10f, 20f, -20f, 30f, -30f, 40f, -40f, 50f, -50f, 60f, -60f, 70f, -70f };
        static readonly Collider[] touches = new Collider[32];
        readonly List<Vector3> itineraire = new List<Vector3>();
        Collider[] miens = new Collider[0];
        float bloqueDepuis = -1f, libreDepuis = -1f, prochainItineraire, coinceDepuis = -1f, reculeJusqua = -1f, sensRecul = 1f;

        public static PilotePoursuite De(VehiculeAMoteur v)
        {
            var p = v.GetComponent<PilotePoursuite>();
            if (!p) p = v.gameObject.AddComponent<PilotePoursuite>();
            p.miens = v.GetComponentsInChildren<Collider>(true);
            return p;
        }

        public void Regler(float vitesseMaxMs) => vitesseMax = vitesseMaxMs;

        // Voit-il la cible (aucun obstacle fixe, un bâtiment, entre eux) ?
        public bool VoitLaCible(VehiculeAMoteur v)
        {
            if (!Cible) return false;
            var vehiculeCible = Cible.GetComponentInParent<VehiculeAMoteur>();
            return !LigneBloquee(v.transform, Cible.position, vehiculeCible ? vehiculeCible.transform : Cible);
        }

        static Vector3 Plat(Vector3 v) { v.y = 0f; return v; }

        public bool Commandes(VehiculeAMoteur v, out float gaz, out float frein, out float tourner)
        {
            gaz = 0f; frein = 0f; tourner = 0f;
            if (!Cible) { frein = 1f; Etat = "sans cible"; return true; }
            var t = v.transform;
            float vitesse = v.Vitesse;

            // 5. il recule (coincé)
            if (Time.time < reculeJusqua)
            {
                gaz = -1f;
                tourner = sensRecul;
                Etat = "recule (coincé)";
                return true;
            }

            // 1. le but : là où sera la cible
            var vehiculeCible = Cible.GetComponentInParent<VehiculeAMoteur>();
            Vector3 vitesseCible = vehiculeCible ? vehiculeCible.transform.forward * vehiculeCible.Vitesse : Vector3.zero;
            float distance = Plat(Cible.position - t.position).magnitude;
            float anticipation = Mathf.Min(anticipationMax, distance / Mathf.Max(6f, Mathf.Abs(vitesse)));
            Vector3 but = Cible.position + vitesseCible * anticipation;

            // 2. la ligne droite, sinon la route
            bool bloquee = LigneBloquee(t, but, vehiculeCible ? vehiculeCible.transform : Cible);
            if (bloquee) { libreDepuis = -1f; if (bloqueDepuis < 0f) bloqueDepuis = Time.time; }
            else { bloqueDepuis = -1f; if (libreDepuis < 0f) libreDepuis = Time.time; }
            if (!ParLaRoute && bloquee && Time.time - bloqueDepuis > 0.4f) ParLaRoute = true;
            else if (ParLaRoute && !bloquee && Time.time - libreDepuis > 0.4f) ParLaRoute = false;
            Vector3 vise = but;
            if (ParLaRoute)
            {
                if (Time.time >= prochainItineraire)
                {
                    prochainItineraire = Time.time + 1f;
                    var reseau = ReseauRoutier.Charge;
                    var place = RouteVol.PlaceDeRue(reseau, but);
                    if (!reseau || place == null || !reseau.Itineraire(t.position, t.forward, place, itineraire, null)) itineraire.Clear();
                }
                if (itineraire.Count > 1) vise = PointDevant(t.position, 14f);
            }
            Vector3 voulue = Plat(vise - t.position);
            if (voulue.sqrMagnitude < 0.01f) voulue = Plat(t.forward);
            float angleVoulu = Vector3.SignedAngle(Plat(t.forward), voulue, Vector3.up);

            // 3. les capteurs : la meilleure direction autour de la voulue
            float portee = 8f + Mathf.Abs(vitesse) * 1.3f;
            float meilleurScore = float.MinValue, meilleurAngle = angleVoulu, meilleureLibre = 0f;
            var ignores = vehiculeCible ? vehiculeCible.transform : null;
            foreach (float decalage in Eventail)
            {
                float a = Mathf.Clamp(angleVoulu + decalage, -100f, 100f);
                float libre = Libre(t, a, portee, ignores);
                // de la place d'abord, puis le moins de détour
                float score = Mathf.Min(libre, portee) / portee * 2f - Mathf.Abs(decalage) / 70f;
                if (libre >= portee - 0.01f && decalage == 0f) score += 0.5f;   // la voie voulue est libre : on la garde
                if (score > meilleurScore) { meilleurScore = score; meilleurAngle = a; meilleureLibre = libre; }
            }
            EcartAngle = angleVoulu;
            DistanceLibre = meilleureLibre;

            // 4. le volant
            float braquageVoulu = Mathf.Atan(2f * v.Empattement * Mathf.Sin(meilleurAngle * Mathf.Deg2Rad) / Mathf.Max(4f, Mathf.Min(meilleureLibre, 12f))) * Mathf.Rad2Deg;
            tourner = Mathf.Clamp(braquageVoulu / Mathf.Max(1f, v.BraquagePossible), -1f, 1f);

            // les pédales
            // (« un tout petit peu moins sportive » : il ralentit dès 10° d'écart, et plus franchement : 75° → 60°)
            float cible = Mathf.Min(vitesseMax, Mathf.Lerp(vitesseMax, 5.5f, Mathf.Clamp01((Mathf.Abs(meilleurAngle) - 10f) / 60f)));
            cible = Mathf.Min(cible, Mathf.Sqrt(2f * freinage * Mathf.Max(0f, meilleureLibre - 1.5f)) + 1f);
            float vCible = vehiculeCible ? Mathf.Abs(vehiculeCible.Vitesse) : 0f;
            if (distance < 10f) cible = Mathf.Min(cible, vCible + 2f + distance * 0.3f);   // près d'elle : il se cale sur elle
            VitesseVoulue = cible;
            if (vitesse < cible - 0.3f) gaz = 1f;
            else if (vitesse > cible + 0.8f) frein = Mathf.Clamp01((vitesse - cible) / 4f);

            // 5. coincé ?
            if (gaz > 0f && Mathf.Abs(vitesse) < 0.6f && distance > 6f)
            {
                if (coinceDepuis < 0f) coinceDepuis = Time.time;
                if (Time.time - coinceDepuis > 1f)
                {
                    reculeJusqua = Time.time + 1.2f;
                    sensRecul = meilleurAngle > 0f ? -1f : 1f;   // en reculant, il braque à l'opposé pour se dégager
                    coinceDepuis = -1f;
                }
            }
            else coinceDepuis = -1f;

            Etat = (ParLaRoute ? "par la route" : "tout droit") + (Mathf.Abs(meilleurAngle - angleVoulu) > 5f ? $", dévie de {meilleurAngle - angleVoulu:0}°" : "");
            return true;
        }

        // Le point de l'itinéraire à « loin » m devant lui (depuis le point le plus proche).
        Vector3 PointDevant(Vector3 p, float loin)
        {
            int proche = 0;
            float d = float.MaxValue;
            for (int i = 0; i < itineraire.Count; i++)
            {
                float e = Plat(itineraire[i] - p).sqrMagnitude;
                if (e < d) { d = e; proche = i; }
            }
            float l = 0f;
            for (int i = proche + 1; i < itineraire.Count; i++)
            {
                l += Plat(itineraire[i] - itineraire[i - 1]).magnitude;
                if (l >= loin) return itineraire[i];
            }
            return itineraire[itineraire.Count - 1];
        }

        // Un obstacle FIXE (pas un être vivant, pas une voiture) sur la ligne droite jusqu'au but ?
        bool LigneBloquee(Transform t, Vector3 but, Transform cible)
        {
            Vector3 dir = Plat(but - t.position);
            float l = dir.magnitude;
            if (l < 4f) return false;
            dir /= l;
            var rot = Quaternion.LookRotation(dir);
            for (float d = avant; d < l - 2f; d += 2f)
            {
                Vector3 c = t.position + dir * d;
                c.y = TrajetVoiture.HauteurSol(c, t.position.y) + 1.2f;
                int n = Physics.OverlapBoxNonAlloc(c, new Vector3(demiLargeur, 0.7f, 1f), touches, rot, ~0, QueryTriggerInteraction.Ignore);
                for (int k = 0; k < n; k++)
                {
                    var col = touches[k];
                    if (Ignore(col, t, cible)) continue;
                    if (Vivant(col) || col.GetComponentInParent<Vehicule>()) continue;   // (on le dévie en route)
                    return true;
                }
            }
            return false;
        }

        // La distance libre (m, depuis son avant) dans la direction « angle » (degrés depuis son avant), jusqu'à « portee ».
        float Libre(Transform t, float angle, float portee, Transform cible)
        {
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * Plat(t.forward).normalized;
            var rot = Quaternion.LookRotation(dir);
            for (float d = 0.8f; d <= portee; d += 1.4f)
            {
                Vector3 c = t.position + dir * (avant + d);
                c.y = TrajetVoiture.HauteurSol(c, t.position.y) + 1.1f;
                int n = Physics.OverlapBoxNonAlloc(c, new Vector3(demiLargeur, 0.8f, 0.7f), touches, rot, ~0, QueryTriggerInteraction.Ignore);
                for (int k = 0; k < n; k++)
                    if (!Ignore(touches[k], t, cible)) return Mathf.Max(0f, d - 0.7f);
            }
            return portee;
        }

        bool Ignore(Collider c, Transform t, Transform cible)
        {
            if (!c || c is TerrainCollider || c.transform.IsChildOf(t) || c.GetComponent<SolMarchable>()) return true;
            if (cible && c.transform.IsChildOf(cible)) return true;   // (la cible : on va vers elle)
            foreach (var m in miens) if (m == c) return true;
            // un petit objet libre qu'on pousse
            if (c.attachedRigidbody && !c.attachedRigidbody.isKinematic && c.bounds.size.y < 0.6f) return true;
            return false;
        }

        static bool Vivant(Collider c) =>
            c is CharacterController || c.GetComponentInParent<Animal>() || c.GetComponentInParent<Joueur>() || c.GetComponentInParent<HommeDeMain>()
            || c.GetComponentInParent<CorpsPnj>();
    }
}
