using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un PNJ au volant qui suit des POINTS donnés (pas le réseau routier) : le pick-up des voleurs de bêtes, qui roule à travers champs. La
    // vraie voiture (VehiculeAMoteur : poussée, freinage, braquage) reçoit ses pédales et son volant. Il freine si le joueur est devant.
    public class PiloteTrajet : MonoBehaviour, IPiloteVehicule
    {
        readonly List<Vector3> points = new List<Vector3>();
        int index;
        float vitesseVoulue = 6f;
        VehiculeAMoteur vehicule;

        public bool Arrive { get; private set; } = true;
        public bool Bloque { get; private set; }

        public static PiloteTrajet De(VehiculeAMoteur v)
        {
            var p = v.GetComponent<PiloteTrajet>();
            if (!p) p = v.gameObject.AddComponent<PiloteTrajet>();
            p.vehicule = v;
            return p;
        }

        public void Aller(IEnumerable<Vector3> trajet, float vitesse)
        {
            points.Clear();
            points.AddRange(trajet);
            index = 0;
            vitesseVoulue = vitesse;
            Arrive = points.Count == 0;
            vehicule.Pilote = this;
        }

        static Vector3 Plat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up);

        public bool Commandes(VehiculeAMoteur v, out float gaz, out float frein, out float tourner)
        {
            gaz = tourner = 0f;
            frein = 1f;
            Bloque = false;
            if (Arrive) return true;
            var t = v.transform;
            // (un point passé de côté, tout près derrière lui : au suivant, il ne tourne pas autour)
            while (index < points.Count - 1 && (Plat(points[index] - t.position).magnitude is var d && (d < 4f || (d < 8f && Vector3.Dot(Plat(points[index] - t.position), t.forward) < 0f)))) index++;
            var vers = Plat(points[index] - t.position);
            bool dernier = index == points.Count - 1;
            float distance = vers.magnitude;
            float devant = Vector3.Dot(vers, t.forward);
            if (dernier && (distance < 0.6f || devant < 0f))
            {
                Arrive = true;
                return true;
            }
            float angle = Vector3.SignedAngle(Plat(t.forward), vers, Vector3.up);
            tourner = Mathf.Clamp(angle / Mathf.Max(5f, v.BraquagePossible), -1f, 1f);
            float voulue = Mathf.Lerp(vitesseVoulue, 2.2f, Mathf.Clamp01(Mathf.Abs(angle) / 45f));
            if (dernier) voulue = Mathf.Min(voulue, Mathf.Sqrt(Mathf.Max(0f, distance - 0.4f) * 2f * 1.8f) + 0.4f);
            // le joueur devant le capot : il s'arrête
            var joueur = Joueur.Actuel;
            if (joueur)
            {
                var local = t.InverseTransformPoint(joueur.transform.position);
                if (local.z > 1.5f && local.z < 7f && Mathf.Abs(local.x) < 1.6f) { voulue = 0f; Bloque = true; }
            }
            if (v.Vitesse > voulue + 0.3f) { frein = Mathf.Clamp01((v.Vitesse - voulue) / 3f + 0.15f); return true; }
            frein = 0f;
            gaz = Mathf.Clamp01((voulue - v.Vitesse) / 2f);
            return true;
        }
    }
}
