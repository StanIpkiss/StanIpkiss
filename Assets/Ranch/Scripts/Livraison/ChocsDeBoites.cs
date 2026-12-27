using UnityEngine;

namespace Ranch
{
    // DEUX VÉHICULES QUI SE TOUCHENT, vus de dessus (2026-12-27) : du calcul pur, sans Unity autour. Chacun est une boîte tournée ; x : l'est, y : le nord
    // (z du monde). Les tours sont ceux d'Unity : positifs vers la droite, en radians par seconde.
    public static class ChocsDeBoites
    {
        public struct Boite
        {
            public Vector2 centre, avant, droite;
            public float demiLargeur, demiLongueur;

            public Boite(Vector3 milieu, Vector3 versAvant, float largeur, float longueur)
            {
                centre = new Vector2(milieu.x, milieu.z);
                avant = new Vector2(versAvant.x, versAvant.z).normalized;
                droite = new Vector2(avant.y, -avant.x);
                demiLargeur = largeur;
                demiLongueur = longueur;
            }

            public bool Contient(Vector2 p)
            {
                Vector2 r = p - centre;
                return Mathf.Abs(Vector2.Dot(r, droite)) <= demiLargeur + 0.05f && Mathf.Abs(Vector2.Dot(r, avant)) <= demiLongueur + 0.05f;
            }

            public Vector2 Coin(int i) => centre + droite * (demiLargeur * ((i & 1) == 0 ? -1f : 1f)) + avant * (demiLongueur * ((i & 2) == 0 ? -1f : 1f));
            public float Etendue(Vector2 axe) => Mathf.Abs(Vector2.Dot(droite, axe)) * demiLargeur + Mathf.Abs(Vector2.Dot(avant, axe)) * demiLongueur;
        }

        // Se touchent-elles ? « sens » : de a vers b ; « profondeur » : de combien elles se rentrent dedans ; « point » : où.
        public static bool Toucher(in Boite a, in Boite b, out Vector2 sens, out float profondeur, out Vector2 point)
        {
            sens = point = Vector2.zero;
            profondeur = float.MaxValue;
            Vector2 d = b.centre - a.centre;
            for (int i = 0; i < 4; i++)
            {
                Vector2 axe = i == 0 ? a.droite : i == 1 ? a.avant : i == 2 ? b.droite : b.avant;
                float ecart = Vector2.Dot(d, axe), dedans = a.Etendue(axe) + b.Etendue(axe) - Mathf.Abs(ecart);
                if (dedans <= 0f) return false;
                if (dedans >= profondeur) continue;
                profondeur = dedans;
                sens = ecart >= 0f ? axe : -axe;
            }
            int n = 0;
            for (int i = 0; i < 4; i++)
            {
                if (b.Contient(a.Coin(i))) { point += a.Coin(i); n++; }
                if (a.Contient(b.Coin(i))) { point += b.Coin(i); n++; }
            }
            point = n > 0 ? point / n : (a.centre + b.centre) / 2f;
            return true;
        }

        // La vitesse d'un point d'un véhicule qui avance et tourne.
        public static Vector2 VitesseAuPoint(Vector2 vitesse, float tour, Vector2 centre, Vector2 point) => vitesse + tour * new Vector2(point.y - centre.y, centre.x - point.x);

        // Le tour que donne une poussée « dv » reçue en ce point.
        public static float Tour(Vector2 dv, Vector2 centre, Vector2 point, float inertie) => ((point.y - centre.y) * dv.x - (point.x - centre.x) * dv.y) / inertie;

        // L'élan échangé quand ils se rapprochent de « vitesse » m/s : chacun change de élan / sa masse. « rebond » : 0 (ils restent collés) à 1.
        public static float Elan(float vitesse, float masseA, float masseB, float rebond) => (1f + rebond) * vitesse / (1f / masseA + 1f / masseB);
    }
}
