using UnityEngine;

namespace Ranch
{
    // ÉVITER UN OBSTACLE EN ROULANT (2026-12-03, Benjamin : « dès qu'il y a un obstacle sur la route, une personne, il s'arrête, il ne bouge
    // plus et attend : il faut que l'IA prenne des initiatives, qu'elle dévie l'obstacle ») : quelque chose devant (une personne, une
    // voiture, un poteau) : on cherche, de chaque côté, une direction libre (des boîtes de la largeur de la voiture, sur `portee` m), d'abord
    // de peu (20°) puis plus franchement (35°, 50°) ; le côté le plus proche de la direction voulue d'abord. Utilisé par PiloteVehicule et
    // PiloteTrajet quand ils sont en mode « éviter » (les voitures des Hill).
    public static class EvitementVehicule
    {
        static readonly Collider[] touches = new Collider[24];
        static readonly float[] Angles = { 20f, -20f, 35f, -35f, 50f, -50f };

        // L'angle (degrés, autour de Y, depuis l'avant de la voiture) d'une direction libre ; NaN : aucune. « prefere » : le côté à essayer
        // d'abord (le signe de l'angle vers où il veut aller).
        public static float DirectionLibre(Transform voiture, float avant, float demiLargeur, float portee, float prefere)
        {
            foreach (float a0 in Angles)
            {
                float a = prefere < 0f ? -a0 : a0;
                if (Libre(voiture, Quaternion.Euler(0f, a, 0f) * Plat(voiture.forward), avant, demiLargeur, portee)) return a;
            }
            return float.NaN;
        }

        static Vector3 Plat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward; }

        static bool Libre(Transform voiture, Vector3 dir, float avant, float demiLargeur, float portee)
        {
            var demi = new Vector3(demiLargeur, 0.8f, 0.9f);
            var rot = Quaternion.LookRotation(dir);
            for (float d = avant * 0.6f; d <= avant + portee; d += 1.6f)
            {
                Vector3 c = voiture.position + dir * d;
                c.y = TrajetVoiture.HauteurSol(c, voiture.position.y) + 1.05f;
                int n = Physics.OverlapBoxNonAlloc(c, demi, touches, rot, ~0, QueryTriggerInteraction.Ignore);
                for (int k = 0; k < n; k++)
                {
                    var col = touches[k];
                    if (!col || col is TerrainCollider || col.transform.IsChildOf(voiture) || col.GetComponent<SolMarchable>()) continue;
                    // (un petit objet libre qu'on pousse : pas un obstacle)
                    if (col.attachedRigidbody && !col.attachedRigidbody.isKinematic && col.bounds.size.y < 0.6f) continue;
                    return false;
                }
            }
            return true;
        }
    }
}
