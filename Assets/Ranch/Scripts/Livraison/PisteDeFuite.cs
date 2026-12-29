using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LES TRACES DU JOUEUR (2026-12-27) : par où il est passé, un point tous les 3 m. Les Hill qui ne le voient plus les suivent : ils tournent où il a
    // tourné, sur n'importe quelle carte, sans réseau routier.
    public class PisteDeFuite
    {
        const float Pas = 3f;
        const int Longueur = 160;   // (480 m)
        readonly List<Vector3> points = new List<Vector3>();

        public void Effacer() => points.Clear();

        public void Marquer(Vector3 p)
        {
            if (points.Count > 0 && Plat(points[points.Count - 1] - p).sqrMagnitude < Pas * Pas) return;
            points.Add(p);
            if (points.Count > Longueur) points.RemoveAt(0);
        }

        // Le point à « loin » mètres devant celui qui suit, le long des traces. Faux : il est au bout, ou trop loin d'elles.
        public bool Devant(Vector3 suiveur, float loin, out Vector3 point)
        {
            point = suiveur;
            int proche = -1;
            float d = 45f * 45f;
            // (la trace la plus récente passe avant : un aller-retour sur la même route ne le renvoie pas en arrière)
            for (int i = points.Count - 1; i >= 0; i--)
            {
                float e = Plat(points[i] - suiveur).sqrMagnitude;
                if (e < d * 0.8f) { d = e; proche = i; }
            }
            if (proche < 0 || proche >= points.Count - 1) return false;
            float l = 0f;
            for (int i = proche + 1; i < points.Count; i++)
            {
                l += Plat(points[i] - points[i - 1]).magnitude;
                point = points[i];
                if (l >= loin) break;
            }
            return true;
        }

        // En remontant les traces : le premier endroit, à « loin » mètres au moins du bout, qui convient ; et dans quel sens il roulait.
        public bool EnArriere(float loin, System.Func<Vector3, Quaternion, bool> convient, out Vector3 point, out Quaternion sens)
        {
            float l = 0f;
            for (int i = points.Count - 2; i > 0; i--)
            {
                l += Plat(points[i + 1] - points[i]).magnitude;
                if (l < loin) continue;
                point = points[i];
                sens = Quaternion.LookRotation(Plat(points[i + 1] - points[i - 1]));
                if (convient(point, sens)) return true;
            }
            point = default;
            sens = Quaternion.identity;
            return false;
        }

        static Vector3 Plat(Vector3 v) { v.y = 0f; return v; }
    }
}
