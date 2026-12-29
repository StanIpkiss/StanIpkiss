using UnityEngine;

namespace Ranch
{
    // LES ROUES SUR LA ROUTE (2026-11-16, Benjamin : « les roues du pick-up ne touchent pas la route, fais attention »).
    // Le corps du véhicule est un CharacterController (une capsule) : il flotte de son « skin width » (8 cm) au-dessus du sol et ne
    // s'incline jamais (pente, bombé de la chaussée, bord de trottoir : des roues en l'air). On ne touche pas à ce corps (il fait les
    // collisions) : c'est le MODÈLE visible qu'on pose, chaque image, après l'animation des roues :
    //  - un rayon sous chaque roue trouve le sol (route, trottoir, terrain ; pas le véhicule lui-même) ;
    //  - le modèle descend ou monte de l'écart moyen, s'incline (tangage : avant / arrière, roulis : gauche / droite) pour que les roues
    //    touchent, en douceur, dans des bornes (decalageMax, inclinaisonMax).
    // Posé tout seul par VehiculeAMoteur sur ses roues (roues, rayonRoue).
    [DefaultExecutionOrder(500)]
    public class RouesAuSol : MonoBehaviour
    {
        [Tooltip("Vitesse à laquelle le modèle rejoint le sol (plus haut : plus raide).")]
        [SerializeField] float douceur = 14f;
        [Tooltip("Il ne descend ni ne monte de plus de ça (m).")]
        [SerializeField] float decalageMax = 0.5f;
        [Tooltip("Il ne penche pas de plus de ça (degrés).")]
        [SerializeField] float inclinaisonMax = 12f;

        [Header("Lecture (en Play)")]
        [SerializeField] float ecartMoyen;
        [SerializeField] float tangage, roulis;

        Transform[] roues;
        float rayon;
        Transform modele;
        Vector3 positionBase;
        Quaternion rotationBase;
        float decalage, tangageLisse, roulisLisse;
        readonly RaycastHit[] impacts = new RaycastHit[12];
        // Veille quand garé : pose déjà au point, véhicule immobile depuis la dernière mesure
        bool stable;
        Vector3 dernierePosition;
        Quaternion derniereRotation;
        float prochaineMesure;

        public void Regler(Transform[] lesRoues, float rayonRoue)
        {
            stable = false;
            roues = lesRoues;
            rayon = rayonRoue;
            modele = null;
            if (roues == null || roues.Length == 0 || !roues[0]) return;
            // le modèle : l'enfant direct du véhicule qui porte les roues
            var t = roues[0];
            while (t.parent && t.parent != transform) t = t.parent;
            if (t.parent != transform || t == transform) return;
            modele = t;
            positionBase = modele.localPosition;
            rotationBase = modele.localRotation;
        }

        void OnEnable() => stable = false;

        // (2026-12-27, PareChocs) UN CHOC FAIT BASCULER LA CAISSE sur ses roues : un ressort, en plus de la pente. « dv » : de combien sa vitesse a changé
        // d'un coup (m/s, repère du véhicule) ; freiné net, il plonge du nez ; poussé à droite, il penche à gauche. La cabine suit (Corriger).
        const float RaideurChoc = 11f, AmortiChoc = 0.35f, BasculeMax = 7f;
        float chocTangage, chocRoulis, vitesseChocTangage, vitesseChocRoulis;
        bool secoue;

        public void Cogner(Vector3 dv)
        {
            vitesseChocTangage = Mathf.Clamp(vitesseChocTangage + dv.z * 13f, -110f, 110f);
            vitesseChocRoulis = Mathf.Clamp(vitesseChocRoulis + dv.x * 22f, -110f, 110f);
            secoue = true;
            stable = false;
        }

        void Osciller()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.04f);
            vitesseChocTangage += (-chocTangage * RaideurChoc * RaideurChoc - vitesseChocTangage * 2f * AmortiChoc * RaideurChoc) * dt;
            vitesseChocRoulis += (-chocRoulis * RaideurChoc * RaideurChoc - vitesseChocRoulis * 2f * AmortiChoc * RaideurChoc) * dt;
            chocTangage = Mathf.Clamp(chocTangage + vitesseChocTangage * dt, -BasculeMax, BasculeMax);
            chocRoulis = Mathf.Clamp(chocRoulis + vitesseChocRoulis * dt, -BasculeMax, BasculeMax);
            if (Mathf.Abs(chocTangage) + Mathf.Abs(chocRoulis) > 0.02f || Mathf.Abs(vitesseChocTangage) + Mathf.Abs(vitesseChocRoulis) > 0.3f) return;
            chocTangage = chocRoulis = vitesseChocTangage = vitesseChocRoulis = 0f;
            secoue = false;
        }

        Quaternion Inclinaison => Quaternion.AngleAxis(-tangageLisse - chocTangage, Vector3.right) * Quaternion.AngleAxis(roulisLisse + chocRoulis, Vector3.forward);

        // La pente seule, sans la bascule d'un choc.
        Quaternion Pente => Quaternion.AngleAxis(-tangageLisse, Vector3.right) * Quaternion.AngleAxis(roulisLisse, Vector3.forward);
        // La même, dans le monde : le regard du conducteur la suit (Vehicule).
        public Quaternion PenteMonde => transform.rotation * Pente * Quaternion.Inverse(transform.rotation);

        int imagePosee = -1;

        void LateUpdate() => Poser();

        // Une fois par image. Le véhicule du joueur l'appelle plus tôt : la carrosserie prend sa pente AVANT qu'on y place la caméra.
        public void Poser()
        {
            if (imagePosee == Time.frameCount) return;
            imagePosee = Time.frameCount;
            if (!modele || roues == null) return;
            if (secoue) { Osciller(); stable = false; }
            // Garé : le véhicule n'a pas bougé et le lissage a fini de converger → la pose est déjà la bonne, on ne la refait pas
            // (ni le rayon par roue). Une mesure de contrôle 4 fois par seconde, au cas où le sol bougerait (bête sous une roue…).
            if (stable && Time.time < prochaineMesure
                && transform.position.Equals(dernierePosition) && transform.rotation.Equals(derniereRotation)) return;
            dernierePosition = transform.position;
            derniereRotation = transform.rotation;
            prochaineMesure = Time.time + 0.25f;
            stable = false;
            // la pose d'origine, puis la mesure (sans jamais mesurer une pose déjà corrigée)
            modele.localPosition = positionBase;
            modele.localRotation = rotationBase;
            float avant = 0f, arriere = 0f, gauche = 0f, droite = 0f, somme = 0f;
            int nAvant = 0, nArriere = 0, nGauche = 0, nDroite = 0, n = 0;
            float empattement = 0.1f, voie = 0.1f;
            float zMin = float.MaxValue, zMax = float.MinValue, xMin = float.MaxValue, xMax = float.MinValue;
            foreach (var roue in roues)
            {
                if (!roue) continue;
                Vector3 local = transform.InverseTransformPoint(roue.position);
                if (!Sol(roue.position, out float sol)) continue;
                float ecart = sol - (roue.position.y - rayon);   // + : le sol est plus haut que le bas de la roue
                somme += ecart; n++;
                if (local.z >= 0f) { avant += ecart; nAvant++; } else { arriere += ecart; nArriere++; }
                if (local.x >= 0f) { droite += ecart; nDroite++; } else { gauche += ecart; nGauche++; }
                zMin = Mathf.Min(zMin, local.z); zMax = Mathf.Max(zMax, local.z);
                xMin = Mathf.Min(xMin, local.x); xMax = Mathf.Max(xMax, local.x);
            }
            if (n == 0) return;
            empattement = Mathf.Max(0.5f, zMax - zMin);
            voie = Mathf.Max(0.5f, xMax - xMin);
            float moyen = somme / n;
            float voulu = Mathf.Clamp(moyen, -decalageMax, decalageMax);
            float pente = nAvant > 0 && nArriere > 0 ? Mathf.Atan2(avant / nAvant - arriere / nArriere, empattement) * Mathf.Rad2Deg : 0f;
            float travers = nDroite > 0 && nGauche > 0 ? Mathf.Atan2(droite / nDroite - gauche / nGauche, voie) * Mathf.Rad2Deg : 0f;
            pente = Mathf.Clamp(pente, -inclinaisonMax, inclinaisonMax);
            travers = Mathf.Clamp(travers, -inclinaisonMax, inclinaisonMax);
            float k = 1f - Mathf.Exp(-douceur * Time.deltaTime);
            decalage = Mathf.Lerp(decalage, voulu, k);
            tangageLisse = Mathf.Lerp(tangageLisse, pente, k);
            roulisLisse = Mathf.Lerp(roulisLisse, travers, k);
            // convergé : plus d'écart visible (0,1 mm, 0,001°) entre la pose lissée et la pose voulue
            stable = Mathf.Abs(decalage - voulu) < 0.0001f && Mathf.Abs(tangageLisse - pente) < 0.001f && Mathf.Abs(roulisLisse - travers) < 0.001f;
            ecartMoyen = moyen; tangage = tangageLisse; roulis = roulisLisse;
            // l'avant plus haut : le nez se lève (rotation négative autour de la droite) ; la droite plus haute : rotation autour de l'avant
            var inclinaison = Inclinaison;
            modele.localPosition = positionBase + Vector3.up * decalage;
            modele.localRotation = inclinaison * rotationBase;
        }

        // Le modèle posé (pour y accrocher ce qui doit suivre la carrosserie : les repères du conducteur PNJ).
        public Transform Modele => modele;

        // Ce point du véhicule, déplacé comme la carrosserie (descente et inclinaison autour de l'origine du modèle) : la place du joueur
        // au volant suit la cabine (2026-11-16, Benjamin : la caméra « mal placée dans la cabine » une fois la carrosserie posée).
        public Vector3 Corriger(Vector3 pointMonde)
        {
            if (!modele) return pointMonde;
            Vector3 local = transform.InverseTransformPoint(pointMonde);
            var inclinaison = Inclinaison;
            Vector3 corrige = positionBase + inclinaison * (local - positionBase) + Vector3.up * decalage;
            return transform.TransformPoint(corrige);
        }

        // Les yeux du conducteur, « hauteur » m au-dessus de sa place : ils restent au même endroit de la cabine quelle que soit la pente.
        // La bascule d'un choc ne les emporte pas : sa tête a son propre mouvement (CabineSecouee).
        public Vector3 CorrigerYeux(Vector3 placeMonde, float hauteur)
        {
            if (!modele) return placeMonde + Vector3.up * hauteur;
            Vector3 place = transform.InverseTransformPoint(placeMonde) - positionBase, yeux = place + Vector3.up * hauteur;
            return transform.TransformPoint(positionBase + Pente * yeux + (Inclinaison * place - Pente * place) + Vector3.up * decalage);
        }

        // Le sol sous ce point (le plus haut sous lui, sauf le véhicule lui-même et ce qu'il transporte).
        bool Sol(Vector3 p, out float hauteur)
        {
            hauteur = 0f;
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 1f, Vector3.down, impacts, 2.6f, ~0, QueryTriggerInteraction.Ignore);
            bool trouve = false;
            for (int i = 0; i < n; i++)
            {
                var c = impacts[i].collider;
                if (!c || c.transform.IsChildOf(transform) || c is CharacterController) continue;
                if (c.attachedRigidbody && !c.attachedRigidbody.isKinematic && impacts[i].point.y > p.y) continue;   // (un corps renversé, plus haut que l'essieu : on ne monte pas dessus)
                if (!trouve || impacts[i].point.y > hauteur) { hauteur = impacts[i].point.y; trouve = true; }
            }
            return trouve;
        }
    }
}
