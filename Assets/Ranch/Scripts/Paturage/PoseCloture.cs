using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // POSER CONTRE UNE CLÔTURE, au PC (2026-12-22 ; Benjamin : « améliorer la façon de placer les éléments, côte à côte, pour que ça matche ») :
    // un pâturage tenu près d'un autre se colle à lui (flanc contre flanc les devants alignés, dos à dos, ou en équerre) ; plus loin, il est libre.
    // Que de la géométrie : le PC (PosteDeGestion) dit si la place « tient » et pose.
    public static class PoseCloture
    {
        struct Essai { public Vector3 position; public float score; }

        static readonly Vector2[] cotes = { Vector2.right, Vector2.left, Vector2.up, Vector2.down };   // (le dernier : le devant)

        // « libre » : où la souris le mettrait. Rend la meilleure place collée où il tient (faux : aucune, il reste libre).
        public static bool Coller(PaturageCloture modele, Deplacable soi, Vector3 libre, float angle, float aimant, Func<Vector3, bool> tient, out Vector3 colle)
        {
            colle = libre;
            var essais = new List<Essai>();
            foreach (var p in PaturageCloture.Tous)
            {
                if (soi && p.gameObject == soi.gameObject) continue;
                float ecart = Mathf.DeltaAngle(p.transform.eulerAngles.y, angle);
                int quart = Mathf.RoundToInt(ecart / 90f);
                if (Mathf.Abs(ecart - quart * 90f) > 1f) continue;   // (dans l'axe l'un de l'autre seulement)
                Vector3 l3 = p.transform.InverseTransformPoint(libre), f3 = Quaternion.Euler(0f, quart * 90f, 0f) * Vector3.back;
                Vector2 l = new Vector2(l3.x, l3.z), devant = new Vector2(f3.x, f3.z);
                Vector2 dp = p.Taille / 2f, dm = quart % 2 != 0 ? new Vector2(modele.Taille.y, modele.Taille.x) / 2f : modele.Taille / 2f;
                for (int c = 0; c < 3; c++)
                {
                    Vector2 s = cotes[c];
                    if (Vector2.Dot(devant, s) < -0.5f) continue;   // (jamais son devant contre une clôture)
                    bool flanc = c < 2;
                    float voulu = flanc ? dp.x + dm.x : dp.y + dm.y, manque = Vector2.Dot(l, s) - voulu;
                    if (manque > aimant || manque < -2f * aimant) continue;
                    float long_ = flanc ? l.y : l.x, a = flanc ? dp.y : dp.x, b = flanc ? dm.y : dm.x;
                    if (Mathf.Abs(long_) > a + b - 1f) continue;
                    // les bords alignés s'ils sont proches (même sens : les devants) ; sinon il glisse le long de la clôture
                    float bord = b - a;
                    if (!(flanc && quart == 0) && Mathf.Abs(long_ - (a - b)) < Mathf.Abs(long_ - bord)) bord = a - b;
                    float decale = Mathf.Abs(long_ - bord);
                    bool aligne = decale <= aimant;
                    float place = aligne ? bord : long_;
                    Vector2 local = flanc ? new Vector2(s.x * voulu, place) : new Vector2(place, voulu);
                    Vector3 position = p.transform.TransformPoint(new Vector3(local.x, 0f, local.y));
                    position.y = libre.y;
                    essais.Add(new Essai { position = position, score = Mathf.Abs(manque) + (aligne ? 0.3f * decale : aimant) });
                }
            }
            essais.Sort((x, y) => x.score.CompareTo(y.score));
            foreach (var e in essais)
                if (tient(e.position)) { colle = e.position; return true; }
            return false;
        }
    }
}
