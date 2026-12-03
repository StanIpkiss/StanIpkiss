using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Un véhicule avec un vrai moteur (2026-11-15) : on accélère jusqu'à une vitesse max, on freine, on recule,
    // il ralentit seul quand on lâche tout. Il tourne comme une vraie voiture (roues avant braquées, il ne tourne
    // pas à l'arrêt). Les roues tournent, les roues avant braquent, le volant suit. Monter, descendre, klaxon,
    // garage : la base Vehicule. Tout se règle sur le prefab (Docs/Vehicules.md).
    // Celui qui conduit à la place du clavier (un PNJ) : gaz −1..1 (négatif = marche arrière), frein 0..1, tourner −1..1 (part du
    // braquage possible). Faux : il ne touche à rien (la voiture roule en roue libre).
    public interface IPiloteVehicule
    {
        bool Commandes(VehiculeAMoteur vehicule, out float gaz, out float frein, out float tourner);
    }

    public class VehiculeAMoteur : Vehicule
    {
        [Header("Moteur")]
        [Tooltip("Vitesse maximale en marche avant (km/h).")]
        [SerializeField, Min(1f)] float vitesseMaxKmh = 70f;
        [Tooltip("Vitesse maximale en marche arrière (km/h).")]
        [SerializeField, Min(1f)] float vitesseMaxArriereKmh = 15f;
        [Tooltip("Vitesse gagnée par seconde, pied au plancher, au départ (km/h par seconde). Elle diminue près de la vitesse max.")]
        [SerializeField, Min(0.1f)] float accelerationKmh = 14f;
        [Tooltip("Vitesse perdue par seconde en freinant (km/h par seconde).")]
        [SerializeField, Min(0.1f)] float freinageKmh = 45f;
        [Tooltip("Vitesse perdue par seconde quand on lâche les pédales (km/h par seconde).")]
        [SerializeField, Min(0f)] float ralentissementKmh = 7f;

        [Header("Direction")]
        [Tooltip("Braquage maximal des roues avant (degrés), à l'arrêt.")]
        [SerializeField, Range(5f, 45f)] float braquageMax = 32f;
        [Tooltip("Part du braquage qui reste à la vitesse max (on tourne moins sec en allant vite).")]
        [SerializeField, Range(0.1f, 1f)] float braquageAVitesseMax = 0.35f;
        [Tooltip("Vitesse à laquelle les roues braquent (degrés par seconde).")]
        [SerializeField, Min(1f)] float vitesseBraquage = 90f;
        [Tooltip("Distance entre l'essieu avant et l'essieu arrière (m) : plus long, il tourne plus large.")]
        [SerializeField, Min(0.5f)] float empattement = 3.2f;

        [Header("Pièces qui bougent (facultatives)")]
        [Tooltip("Pivots de braquage des roues avant (SteerPivot_FL, SteerPivot_FR).")]
        [SerializeField] Transform[] pivotsBraquage = new Transform[0];
        [Tooltip("Les quatre roues (Wheel_*) : elles tournent avec la vitesse.")]
        [SerializeField] Transform[] roues = new Transform[0];
        [SerializeField, Min(0.05f)] float rayonRoue = 0.6f;
        [SerializeField] Transform volant;
        [Tooltip("Tours du volant pour un braquage complet des roues (degrés du volant par degré de roue).")]
        [SerializeField, Min(1f)] float rapportVolant = 14f;
        [Tooltip("Le volant tourne à l'envers des roues : cocher.")]
        [SerializeField] bool inverserVolant;

        float braquage, verticale, tourRoues;
        bool piecesAuRepos;   // la dernière pose des pièces a été faite à l'arrêt complet
        Quaternion[] departPivots, departRoues;
        Vector3[] axesPivots, axesRoues;
        Quaternion departVolant;
        Vector3 axeVolant;

        const float KmhVersMs = 1f / 3.6f;

        // Vitesse réelle (m/s, négative en marche arrière) : pour les sons, l'interface…
        public float Vitesse => vitesse;

        // Le PNJ qui conduit (PiloteVehicule) : lu quand le joueur n'est pas au volant. Ce que le pilote doit savoir de la voiture :
        public IPiloteVehicule Pilote { get; set; }
        // (2026-12-03, la chasse des Hill : « en voiture, il faut qu'ils soient vraiment plus rapides ») : leur moteur, × ça (vitesse max et
        // reprise) pendant une poursuite ; 1 : normal.
        public float FacteurMoteur { get; set; } = 1f;
        // Sa vitesse max d'origine (m/s, sans FacteurMoteur).
        public float VitesseMaxMs => vitesseMaxKmh * KmhVersMs;
        public float Empattement => empattement;
        // Le braquage des roues possible à cette vitesse (degrés).
        public float BraquagePossible => braquageMax * Mathf.Lerp(1f, braquageAVitesseMax, Mathf.Clamp01(Mathf.Abs(vitesse) / (vitesseMaxKmh * KmhVersMs)));
        public float FreinageMs2 => freinageKmh * KmhVersMs;

        protected override void Awake()
        {
            base.Awake();
            // Les axes sont pris pièce par pièce dans le repère de son parent, roues droites : peu importe
            // comment le modèle a été exporté.
            departPivots = new Quaternion[pivotsBraquage.Length];
            axesPivots = new Vector3[pivotsBraquage.Length];
            for (int i = 0; i < pivotsBraquage.Length; i++)
            {
                if (!pivotsBraquage[i]) continue;
                departPivots[i] = pivotsBraquage[i].localRotation;
                axesPivots[i] = AxeLocal(pivotsBraquage[i], transform.up);
            }
            departRoues = new Quaternion[roues.Length];
            axesRoues = new Vector3[roues.Length];
            for (int i = 0; i < roues.Length; i++)
            {
                if (!roues[i]) continue;
                departRoues[i] = roues[i].localRotation;
                axesRoues[i] = AxeLocal(roues[i], transform.right);
            }
            if (volant)
            {
                departVolant = volant.localRotation;
                axeVolant = AxeColonne(volant);
            }
            // les roues posées sur la route (RouesAuSol, 2026-11-16 : « les roues ne touchent pas la route »)
            if (roues.Length > 0)
            {
                var sol = GetComponent<RouesAuSol>() ? GetComponent<RouesAuSol>() : gameObject.AddComponent<RouesAuSol>();
                sol.Regler(roues, rayonRoue);
            }
        }

        static Vector3 AxeLocal(Transform piece, Vector3 directionMonde)
        {
            var parent = piece.parent;
            return (parent ? parent.InverseTransformDirection(directionMonde) : directionMonde).normalized;
        }

        // L'axe de la colonne : le côté le plus mince du volant.
        static Vector3 AxeColonne(Transform volant)
        {
            var filtre = volant.GetComponent<MeshFilter>();
            if (!filtre || !filtre.sharedMesh) return Vector3.up;
            var taille = filtre.sharedMesh.bounds.size;
            if (taille.x <= taille.y && taille.x <= taille.z) return Vector3.right;
            return taille.y <= taille.z ? Vector3.up : Vector3.forward;
        }

        protected override void Conduire()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // Garé et au repos : rien ne bouge, personne aux commandes, collé au sol, pièces déjà posées dans cet état → rien à refaire
            // (la première image au repos passe quand même par tout le calcul : dernière pose, verticale remise à −2).
            if (piecesAuRepos && vitesse == 0f && braquage == 0f && !EstConduite && Pilote == null && corps.isGrounded && verticale == -2f) return;

            bool gaz = false, frein = false, recul = false;
            float tourner = 0f;
            float partGaz = 1f, partFrein = 1f;   // le clavier : tout ou rien ; un pilote dose
            var clavier = Keyboard.current;
            if (AuVolant && clavier != null)
            {
                // Touches physiques : ZQSD sur AZERTY, WASD sur QWERTY. Espace : frein.
                gaz = clavier.wKey.isPressed;
                recul = clavier.sKey.isPressed;
                frein = clavier.spaceKey.isPressed;
                if (clavier.dKey.isPressed) tourner += 1f;
                if (clavier.aKey.isPressed) tourner -= 1f;
            }
            // Un PNJ au volant (2026-11-16, Benjamin : « vraie conduite ») : ses pédales et son volant à la place du clavier, avec la
            // même voiture (poussée, freinage, braquage). Le joueur au volant passe toujours avant.
            else if (!EstConduite && !Immobilise && Pilote != null && Pilote.Commandes(this, out float g, out float f, out float t))
            {
                gaz = g > 0.01f;
                recul = g < -0.01f;
                frein = f > 0.01f;
                partGaz = Mathf.Clamp01(Mathf.Abs(g));
                partFrein = Mathf.Clamp01(f);
                tourner = Mathf.Clamp(t, -1f, 1f);
            }

            float vMax = vitesseMaxKmh * KmhVersMs * FacteurMoteur, vMaxArriere = vitesseMaxArriereKmh * KmhVersMs;
            float freinage = freinageKmh * KmhVersMs * dt * (frein ? partFrein : 1f);
            if (frein || (gaz && vitesse < -0.1f) || (recul && vitesse > 0.1f))
                vitesse = Mathf.MoveTowards(vitesse, 0f, freinage);          // S en avançant (ou Z en reculant) freine d'abord
            else if (gaz)
                vitesse = Mathf.MoveTowards(vitesse, vMax, Poussee(vitesse, vMax) * partGaz * dt);
            else if (recul)
                vitesse = Mathf.MoveTowards(vitesse, -vMaxArriere, Poussee(-vitesse, vMaxArriere) * partGaz * dt);
            else
                vitesse = Mathf.MoveTowards(vitesse, 0f, ralentissementKmh * KmhVersMs * dt);

            // Braquage des roues : moins sec en allant vite.
            float part = Mathf.Lerp(1f, braquageAVitesseMax, Mathf.Clamp01(Mathf.Abs(vitesse) / vMax));
            braquage = Mathf.MoveTowards(braquage, tourner * braquageMax * part, vitesseBraquage * dt);

            // Il tourne autour de son essieu arrière, comme une vraie voiture : pas à l'arrêt.
            float lacet = vitesse / empattement * Mathf.Tan(braquage * Mathf.Deg2Rad) * Mathf.Rad2Deg;
            transform.Rotate(0f, lacet * dt, 0f);

            // Pesanteur : collé au sol, il tombe s'il quitte le sol.
            verticale = corps.isGrounded ? -2f : verticale - 9.81f * dt;
            if (Mathf.Abs(vitesse) > 0.01f || !corps.isGrounded)
            {
                Vector3 avant = transform.position;
                corps.Move(transform.forward * vitesse * dt + Vector3.up * verticale * dt);
                // Contre un mur, il perd sa vitesse au lieu de pousser dans le vide.
                float reelle = Vector3.Dot(transform.position - avant, transform.forward) / dt;
                if (Mathf.Abs(reelle) < Mathf.Abs(vitesse) - 0.5f) vitesse = reelle;
            }

            AnimerPieces(dt);
        }

        // Pied au plancher : fort au départ, de moins en moins près de la vitesse max.
        float Poussee(float vitesseDansCeSens, float max)
        {
            float r = Mathf.Clamp01(vitesseDansCeSens / max);
            return accelerationKmh * KmhVersMs * FacteurMoteur * (1f - 0.7f * r * r);
        }

        void AnimerPieces(float dt)
        {
            // à l'arrêt (vitesse et braquage nuls), cette pose est celle qui restera tant que rien ne bouge
            piecesAuRepos = vitesse == 0f && braquage == 0f;
            for (int i = 0; i < pivotsBraquage.Length; i++)
                if (pivotsBraquage[i])
                    pivotsBraquage[i].localRotation = Quaternion.AngleAxis(braquage, axesPivots[i]) * departPivots[i];

            tourRoues = Mathf.Repeat(tourRoues + vitesse / rayonRoue * Mathf.Rad2Deg * dt, 360f);
            for (int i = 0; i < roues.Length; i++)
                if (roues[i])
                    roues[i].localRotation = Quaternion.AngleAxis(tourRoues, axesRoues[i]) * departRoues[i];

            if (volant)
                volant.localRotation = departVolant * Quaternion.AngleAxis(braquage * rapportVolant * (inverserVolant ? -1f : 1f), axeVolant);
        }
    }
}
