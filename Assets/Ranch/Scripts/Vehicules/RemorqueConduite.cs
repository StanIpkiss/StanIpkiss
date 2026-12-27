using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LA REMORQUE VIT SUR LA ROUTE (2026-12-17, Benjamin : « améliorer la conduite avec la remorque car elle est trop statique ») :
    //  - elle penche dans les virages, plonge au freinage, tangue un peu en roulant, et se balance avant de se calmer (un ressort) ; pleine,
    //    elle penche plus et plus lentement ;
    //  - ses roues tournent et restent au sol : seule la caisse (et les bêtes dedans) bouge ;
    //  - elle pèse : le véhicule reprend et freine moins fort, selon la remorque et ses bêtes (VehiculeAMoteur.ChargeTiree).
    // Comment elle pivote sur l'attelage : Pivoter (Remorque.cs). À l'arrêt, tout revient à zéro.
    public partial class Remorque
    {
        [Header("Conduite : la caisse bouge, la remorque pèse")]
        [Tooltip("De combien elle penche dans un virage (degrés par m/s² de côté). 0 : jamais.")]
        [SerializeField, Min(0f)] float pencheVirage = 1.1f;
        [Tooltip("Penchée au plus (degrés).")]
        [SerializeField, Range(0f, 15f)] float pencheMax = 5f;
        [Tooltip("De combien l'arrière se lève au freinage et s'écrase à l'accélération (m par m/s²).")]
        [SerializeField, Min(0f)] float plongeFreinage = 0.008f;
        [Tooltip("Les cahots de la route en roulant (1 : normal, 0 : aucun).")]
        [SerializeField, Range(0f, 3f)] float cahots = 1f;
        [Tooltip("Balancements par seconde, vide (pleine : plus lent).")]
        [SerializeField, Range(0.3f, 4f)] float balancement = 1.2f;
        [Tooltip("À quelle vitesse elle se calme (bas : elle se balance longtemps ; 1 : pas de balancement).")]
        [SerializeField, Range(0.05f, 1f)] float amorti = 0.3f;
        [Tooltip("Poids de la remorque vide (kg). 0 : selon ses places.")]
        [SerializeField, Min(0f)] float poidsVide;

        float penche, vitessePenche, leve, vitesseLeve;
        float parcouru, vitesseRoute, accelRoute, accelCote, dernierCap;
        Vector3 dernierLieu;
        bool suivie;
        float plusGrandAngle, plusGrandePenche, distanceTrajet;   // (la console, à chaque arrêt)

        struct RoueTiree { public Transform t; public Vector3 place; public Quaternion rotation; public float rayon; }
        List<RoueTiree> rouesTirees;

        // Tout ce qu'elle pèse (tonnes) : elle, ses bêtes, ses chevaux.
        public float Tonnes
        {
            get
            {
                float kg = poidsVide > 0f ? poidsVide : 500f + 300f * placesBetes.Length;
                foreach (var b in betes) if (b) kg += b.Poids;
                foreach (var c in chevaux) if (c) kg += 500f;
                return kg / 1000f;
            }
        }

        // 0 : vide, 1 : pleine.
        float Remplie
        {
            get
            {
                int n = 0;
                for (int i = 0; i < betes.Length; i++) if (betes[i] || chevaux[i]) n++;
                return betes.Length > 0 ? n / (float)betes.Length : 0f;
            }
        }

        void ChercherRoues()
        {
            rouesTirees = new List<RoueTiree>();
            foreach (Transform t in transform)
            {
                if (!t.name.StartsWith("Roue")) continue;
                rouesTirees.Add(new RoueTiree { t = t, place = t.localPosition, rotation = t.localRotation, rayon = Mathf.Max(0.1f, t.localScale.x / 2f) });
                // une barre claire sur la jante (blockout) : un cylindre uni, on ne le voit pas tourner
                var jante = GameObject.CreatePrimitive(PrimitiveType.Cube);
                DestroyImmediate(jante.GetComponent<Collider>());
                jante.name = "Jante";
                jante.transform.SetParent(t, false);
                jante.transform.localScale = new Vector3(0.62f, 2.06f, 0.16f);
                jante.GetComponent<Renderer>().material.color = new Color(0.62f, 0.63f, 0.65f);
            }
        }

        // Pose la remorque : « place » et « rotation » (repère du véhicule) sont celles de ses roues au sol ; la caisse bouge par-dessus.
        void Rouler(Vector3 place, Quaternion rotation)
        {
            if (rouesTirees == null) ChercherRoues();
            var t = transform;
            t.localPosition = place;
            t.localRotation = rotation;
            Mesurer();
            Balancer();

            float roulant = Mathf.Clamp01(Mathf.Abs(vitesseRoute) / 12f) * cahots;
            float roulis = penche + (Mathf.PerlinNoise(parcouru * 0.22f, 3.1f) - 0.5f) * 2f * roulant;
            float hausse = leve + (Mathf.PerlinNoise(parcouru * 0.3f, 8.7f) - 0.5f) * 0.05f * roulant;
            // l'attelage ne bouge pas : l'arrière monte, l'avant s'incline autour de lui
            Vector3 p = place + Vector3.up * hausse;
            Quaternion r = rotation * Quaternion.Euler(Mathf.Atan2(hausse, longueurBras) * Mathf.Rad2Deg, 0f, roulis);
            t.localPosition = p;
            t.localRotation = r;

            var inverse = Quaternion.Inverse(r);
            foreach (var roue in rouesTirees)
            {
                if (!roue.t) continue;
                roue.t.localPosition = inverse * (place + rotation * roue.place - p);
                roue.t.localRotation = inverse * rotation * Quaternion.AngleAxis(Mathf.Repeat(parcouru / roue.rayon * Mathf.Rad2Deg, 360f), Vector3.right) * roue.rotation;
            }
            if (tracteur is VehiculeAMoteur moteur) { moteur.ChargeTiree = Tonnes; moteur.RemorqueTiree = this; }
        }

        // La caisse d'un camion (CamionBetail) : fixée à lui ; la carrosserie entière penche et plonge (moins qu'une remorque : on est dedans), ses
        // roues sont celles du véhicule, la direction aussi.
        void RoulerEnCamion()
        {
            if (!Accrochee) return;
            Mesurer();
            Balancer();
            if (carrosserie)
            {
                carrosserie.localPosition = Vector3.up * (leve * 0.5f);
                carrosserie.localRotation = Quaternion.Euler(leve * 0.5f / 8f * Mathf.Rad2Deg, 0f, penche * 0.5f);
            }
            if (camion is VehiculeAMoteur moteur) moteur.ChargeTiree = Tonnes;
        }

        // Sa vitesse et ses accélérations, d'après son essieu.
        void Mesurer()
        {
            float dt = Time.deltaTime, cap = transform.eulerAngles.y;
            Vector3 lieu = transform.position, pas = Vector3.ProjectOnPlane(lieu - dernierLieu, Vector3.up);
            float tourne = Mathf.DeltaAngle(dernierCap, cap) * Mathf.Deg2Rad;
            bool suite = suivie && dt > 0f && pas.sqrMagnitude < 9f;   // (pas déplacée d'un coup)
            dernierLieu = lieu;
            dernierCap = cap;
            suivie = true;
            if (!suite) { vitesseRoute = accelRoute = accelCote = 0f; return; }
            float avance = Vector3.Dot(pas, transform.forward), v = avance / dt, k = 1f - Mathf.Exp(-8f * dt);
            parcouru += avance;
            accelRoute = Mathf.Lerp(accelRoute, Mathf.Clamp((v - vitesseRoute) / dt, -10f, 10f), k);
            accelCote = Mathf.Lerp(accelCote, Mathf.Clamp(v * tourne / dt, -10f, 10f), k);
            vitesseRoute = v;
            Trajet(Mathf.Abs(avance));
        }

        void Balancer()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.04f), pleine = Remplie;
            float raideur = balancement * Mathf.PI * 2f / (1f + 0.35f * pleine), frein = 2f * amorti * raideur;
            // vers l'extérieur du virage ; l'arrière se lève quand on freine
            float versPenche = Mathf.Clamp(accelCote * pencheVirage * (1f + 0.4f * pleine), -pencheMax, pencheMax);
            float versLeve = Mathf.Clamp(-accelRoute * plongeFreinage, -0.08f, 0.08f);
            vitessePenche += ((versPenche - penche) * raideur * raideur - vitessePenche * frein) * dt;
            penche += vitessePenche * dt;
            vitesseLeve += ((versLeve - leve) * raideur * raideur - vitesseLeve * frein) * dt;
            leve += vitesseLeve * dt;
            if (Mathf.Abs(vitesseRoute) > 0.02f || Mathf.Abs(penche) > 0.03f || Mathf.Abs(vitessePenche) > 0.05f || Mathf.Abs(leve) > 0.001f || Mathf.Abs(vitesseLeve) > 0.002f) return;
            penche = vitessePenche = leve = vitesseLeve = 0f;
        }

        void Trajet(float avance)
        {
            distanceTrajet += avance;
            plusGrandAngle = Mathf.Max(plusGrandAngle, Mathf.Abs(angle));
            plusGrandePenche = Mathf.Max(plusGrandePenche, Mathf.Abs(penche));
            if (Mathf.Abs(vitesseRoute) > 0.02f || distanceTrajet < 8f) return;
            Debug.Log($"Ranch : remorque {name} ({Tonnes:0.0} t) : {distanceTrajet:0} m ; angle max {plusGrandAngle:0}° (limite {pliageMax:0}°), penchée max {plusGrandePenche:0.0}°.", this);
            distanceTrajet = plusGrandAngle = plusGrandePenche = 0f;
        }

        // (2026-12-18, le chargement « satisfaisant ») : une bête pose son poids dans la caisse (un pas sur la rampe, puis tout son poids à sa
        // place) : l'arrière se tasse et la caisse penche de son côté, puis le ressort la ramène (Balancer). « x » : son côté (repère du van).
        [Tooltip("De combien (m) l'arrière se tasse quand une bête de 600 kg pose tout son poids dans la caisse. 0 : jamais.")]
        [SerializeField, Min(0f)] float tassementBete = 0.05f;
        [Tooltip("De combien (degrés) la caisse penche du côté où la bête se pose (600 kg).")]
        [SerializeField, Min(0f)] float pencheBete = 1.5f;

        public void Encaisser(float x, float kg)
        {
            if (kg <= 0f) return;
            float force = Mathf.Clamp(kg / 600f, 0f, 2f);
            float raideur = balancement * Mathf.PI * 2f / (1f + 0.35f * Remplie);
            // une vitesse donnée au ressort : il descend d'à peu près « tassement », puis rebondit en se calmant
            vitesseLeve -= tassementBete * force * raideur;
            if (Mathf.Abs(x) > 0.2f) vitessePenche += -Mathf.Sign(x) * pencheBete * force * raideur;
        }

        public float VitesseRoute => Accrochee ? vitesseRoute : 0f;

        // (2026-12-27, Carambolages) Un véhicule lui rentre dedans : la caisse penche (« cote » : de combien elle est poussée vers la droite, m/s) et son
        // arrière chasse (« tourne » : degrés par seconde, + : vers la droite) ; ses roues la remettent en ligne en roulant.
        float chasse;
        public void Cogner(float cote, float tourne)
        {
            vitessePenche += Mathf.Clamp(cote * 9f, -45f, 45f);
            chasse = Mathf.Clamp(chasse + tourne, -32f, 32f);
        }
        void Chasser()
        {
            if (chasse == 0f) return;
            angle += chasse * Time.deltaTime;
            chasse = Mathf.MoveTowards(chasse, 0f, 90f * Time.deltaTime);
        }
        // Son arrière touche les pneus du quai : le véhicule ne recule plus.
        public void Buter() { if (Accrochee && tracteur is VehiculeAMoteur moteur) moteur.Buter(); }

        // Décrochée, ou accrochée à l'instant : la caisse droite, les roues à leur place, le véhicule ne tire plus rien.
        void CaisseAuRepos()
        {
            penche = vitessePenche = leve = vitesseLeve = 0f;
            suivie = false;
            if (rouesTirees != null)
                foreach (var roue in rouesTirees) if (roue.t) roue.t.SetLocalPositionAndRotation(roue.place, roue.rotation);
            if (tracteur is VehiculeAMoteur moteur) { moteur.ChargeTiree = 0f; moteur.RemorqueTiree = null; }
        }
    }
}
