using System.Collections;
using UnityEngine;

namespace Ranch
{
    // Une voiture conduite par le tutoriel (celle qui dépose John, celle des Hill) : elle suit un chemin de points de
    // la scène, posée sur le terrain.
    public static class TrajetVoiture
    {
        // La voiture au premier point, tournée vers le second.
        public static void PlacerAuDepart(Transform voiture, Transform[] chemin)
        {
            voiture.gameObject.SetActive(true);
            Vector3 sens = chemin.Length > 1 ? chemin[1].position - chemin[0].position : chemin[0].forward;
            sens.y = 0f;
            voiture.SetPositionAndRotation(chemin[0].position, Quaternion.LookRotation(sens));
        }

        // La voiture roule droit devant elle et tourne vers le point suivant (sans dépasser son virage, en degrés par
        // seconde) : elle prend les coins en douceur, et ralentit quand le point n'est pas devant elle (un demi-tour :
        // lancée, elle tournerait autour du point sans jamais l'atteindre). « sArreter » : elle freine pour s'arrêter
        // pile au dernier point ; sinon le trajet finit en passant le dernier point. « lancee » : elle part à pleine
        // vitesse (elle arrive de loin) ; sinon elle part arrêtée et accélère.
        public static IEnumerator Conduire(Transform voiture, Transform[] chemin, bool sArreter, float vitesseMax, float virage, float freinage)
            => Conduire(voiture, chemin, sArreter, vitesseMax, virage, freinage, lancee: sArreter);

        public static IEnumerator Conduire(Transform voiture, Transform[] chemin, bool sArreter, float vitesseMax, float virage, float freinage, bool lancee)
        {
            int cible = 1;
            float vitesse = lancee ? vitesseMax : 0f;
            while (cible < chemin.Length)
            {
                Vector3 vers = chemin[cible].position - voiture.position;
                vers.y = 0f;
                bool dernier = cible == chemin.Length - 1;
                float distance = vers.magnitude;
                if (dernier && sArreter && (distance < 0.25f || Vector3.Dot(vers, voiture.forward) < 0f)) break;
                if (!dernier && distance < 3f)
                {
                    cible++;
                    continue;
                }
                if (dernier && !sArreter && distance < 3f) break;

                // Au départ, elle accélère ; à l'arrivée, elle freine juste assez pour s'arrêter au point.
                float voulue = dernier && sArreter ? Mathf.Min(vitesseMax, Mathf.Sqrt(2f * freinage * distance) + 0.3f) : vitesseMax;
                // Le point est de côté ou derrière : elle ralentit (jusqu'au pas) pour tourner court.
                float devant = Vector3.Dot(voiture.forward, vers / Mathf.Max(distance, 0.001f));
                voulue = Mathf.Max(Mathf.Min(voulue, 1.5f), voulue * Mathf.Clamp01((devant + 0.2f) / 1.2f));
                vitesse = Mathf.MoveTowards(vitesse, voulue, (voulue < vitesse ? freinage * 3f : 3f) * Time.deltaTime);

                voiture.rotation = Quaternion.RotateTowards(voiture.rotation, Quaternion.LookRotation(vers), virage * Time.deltaTime);
                Vector3 position = voiture.position + voiture.forward * vitesse * Time.deltaTime;
                position = AuSol(position, chemin[cible].position.y);
                voiture.position = position;
                yield return null;
            }
        }

        // Le sol sous ce point : celui que John touche vraiment. Le relief du terrain donne la hauteur, mais là où le terrain
        // est troué ou n'est pas ce qu'on foule (le domaine des Hill est posé plus bas que le relief), un rayon lancé de
        // juste au-dessus du relief vers le bas trouve le vrai sol. Les personnages et les bêtes ne comptent pas (leur
        // capsule n'est pas le sol). Sans terrain : la hauteur donnée.
        public static float HauteurSol(Vector3 point, float parDefaut)
        {
            var terrain = Terrain.activeTerrain;
            if (!terrain) return parDefaut;
            float relief = terrain.SampleHeight(point) + terrain.transform.position.y;
            // Sans allocation (appelé à chaque image par chaque personnage qui marche) : un tampon réutilisé.
            int nombre = Physics.RaycastNonAlloc(new Vector3(point.x, relief + 0.3f, point.z), Vector3.down, impactsSol, 200f, ~0, QueryTriggerInteraction.Ignore);
            float plusPres = float.PositiveInfinity, hauteur = relief;
            for (int i = 0; i < nombre; i++)
            {
                var touche = impactsSol[i];
                if (touche.collider is CharacterController || touche.collider is CapsuleCollider) continue;
                if (touche.distance >= plusPres) continue;
                plusPres = touche.distance;
                hauteur = touche.point.y;
            }
            return hauteur;
        }

        static readonly RaycastHit[] impactsSol = new RaycastHit[32];

        // Ce point, posé sur le sol (même chose que HauteurSol, pour le motif « position.y = HauteurSol(position, …) »).
        public static Vector3 AuSol(Vector3 point, float parDefaut)
        {
            point.y = HauteurSol(point, parDefaut);
            return point;
        }
    }
}
