using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UNE PLACE SUR LE BAS-CÔTÉ pour un PNJ qui attend (2026-12-21, Benjamin : « qu'ils se garent pour ne pas gêner… faut qu'il sache l'espace où il se
    // situe »). Il MESURE son attelage (véhicule et remorque), puis cherche à droite de sa voie, au plus près de là où il va, un endroit où il tient en entier :
    // hors de la chaussée, pas sur la propriété du joueur, sur du sol plat, sans rien qui touche, ni sur la place, ni sur le chemin pour y entrer et en sortir.
    public class PlaceBasCote
    {
        public Vector3 Centre { get; private set; }
        public readonly List<Vector3> Entree = new List<Vector3>(), Sortie = new List<Vector3>();
        // Ce qui a empêché de se garer (pour le journal).
        public static string Refus { get; private set; } = "";

        const float Rampe = 20f, Droit = 16f, RampeSortie = 16f, Depart = 4f, Marge = 0.4f;
        // Ce qu'il lui faut devant lui pour s'y garer, et entre la place et son virage pour revenir sur sa voie (m).
        public const float PourEntrer = Rampe + Droit + 2f, PourSortir = Depart + RampeSortie + 2f;

        // « a » → « b » : la ligne droite de sa voie ; « b » : là où il tourne. Null : aucune place.
        public static PlaceBasCote Chercher(Vehicule v, Vector3 a, Vector3 b, Renderer chaussee)
        {
            Vector3 dir = Vector3.ProjectOnPlane(b - a, Vector3.up);
            float longueur = dir.magnitude;
            dir /= Mathf.Max(0.01f, longueur);
            Vector3 droite = Vector3.Cross(Vector3.up, dir);
            var taille = Mesurer(v);
            Physics.SyncTransforms();
            float debut = Mathf.Max(0f, Vector3.Dot(v.transform.position - a, dir) + PourEntrer);
            Refus = "plus assez de route devant pour se garer";
            for (float s = longueur - PourSortir; s >= debut; s -= 3f)
                for (float cote = taille.xMax + 1f; cote <= 9f; cote += 0.25f)
                {
                    var place = Essayer(v, a, dir, droite, s, cote, taille, chaussee, out bool tropPres);
                    if (place != null) return place;
                    if (!tropPres) break;   // (quelque chose gêne ici : plus loin sur le côté, il faudrait passer dessus)
                }
            return null;
        }

        static PlaceBasCote Essayer(Vehicule v, Vector3 a, Vector3 dir, Vector3 droite, float s, float cote, Rect taille, Renderer chaussee, out bool tropPres)
        {
            Vector3 P(float le, float lat) => a + dir * le + droite * lat;
            var place = new PlaceBasCote { Centre = P(s, cote) };
            tropPres = true;
            foreach (var coin in Coins(place.Centre, dir, taille, Marge))
                if (SurLaChaussee(coin, chaussee) || (!chaussee && cote - taille.xMax < 2.5f)) { Refus = "la chaussée"; return null; }
            tropPres = false;
            float sol = float.NaN;
            foreach (var coin in Coins(place.Centre, dir, taille, Marge))
            {
                foreach (var z in ZoneRanch.Toutes) if (ZoneRanch.EstAuJoueur(z) && z.Contient(coin)) { Refus = "la propriété du joueur"; return null; }
                if (!Physics.Raycast(new Vector3(coin.x, v.transform.position.y + 3f, coin.z), Vector3.down, out var touche, 6f, ~0, QueryTriggerInteraction.Ignore)) { Refus = "pas de sol"; return null; }
                if (float.IsNaN(sol)) sol = touche.point.y;
                if (Mathf.Abs(touche.point.y - sol) > 0.5f) { Refus = $"le sol n'est pas plat ({touche.collider.name})"; return null; }
            }
            if (!Libre(v, place.Centre, dir, taille, Marge)) return null;
            Vector3 quitte = P(s - Droit - Rampe, 0f), garee = P(s - Droit, cote), repart = P(s + Depart, cote), voie = P(s + Depart + RampeSortie, 0f);
            if (!CheminLibre(v, quitte, garee, taille) || !CheminLibre(v, garee, place.Centre, taille) || !CheminLibre(v, repart, voie, taille)) return null;
            Tracer(place.Entree, quitte, garee);
            Tracer(place.Entree, garee, place.Centre);
            place.Sortie.Add(repart);
            Tracer(place.Sortie, repart, voie);
            return place;
        }

        static void Tracer(List<Vector3> points, Vector3 de, Vector3 a)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(de, a) / 3f));
            for (int i = 1; i <= n; i++) points.Add(Vector3.Lerp(de, a, i / (float)n));
        }

        // Toute sa longueur, tous les 2 m, tournée comme il roule : la remorque balaie large.
        static bool CheminLibre(Vehicule v, Vector3 de, Vector3 a, Rect taille)
        {
            Vector3 dir = Vector3.ProjectOnPlane(a - de, Vector3.up).normalized;
            int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(de, a) / 2f));
            for (int i = 0; i <= n; i++) if (!Libre(v, Vector3.Lerp(de, a, i / (float)n), dir, taille, 0.1f)) return false;
            return true;
        }

        static readonly Collider[] touches = new Collider[32];
        static bool Libre(Vehicule v, Vector3 centre, Vector3 dir, Rect taille, float marge)
        {
            var rot = Quaternion.LookRotation(dir);
            Vector3 milieu = centre + rot * new Vector3(taille.center.x, 0f, taille.center.y);
            milieu.y = v.transform.position.y + 1.3f;
            int n = Physics.OverlapBoxNonAlloc(milieu, new Vector3(taille.width / 2f + marge, 0.95f, taille.height / 2f + marge), touches, rot, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = touches[i];
                if (c is TerrainCollider || c.transform.IsChildOf(v.transform) || c.GetComponent<SolMarchable>()) continue;
                Refus = $"« {c.name} » en ({c.bounds.center.x:0};{c.bounds.center.z:0})";
                return false;
            }
            return true;
        }

        static IEnumerable<Vector3> Coins(Vector3 centre, Vector3 dir, Rect r, float marge)
        {
            var rot = Quaternion.LookRotation(dir);
            for (int i = 0; i < 4; i++)
                yield return centre + rot * new Vector3((i & 1) == 0 ? r.xMin - marge : r.xMax + marge, 0f, (i & 2) == 0 ? r.yMin - marge : r.yMax + marge);
        }

        static bool SurLaChaussee(Vector3 p, Renderer chaussee)
        {
            if (!chaussee) return false;
            Vector3 l = chaussee.transform.InverseTransformPoint(p);
            var b = chaussee.localBounds;
            return Mathf.Abs(l.x - b.center.x) <= b.extents.x && Mathf.Abs(l.z - b.center.z) <= b.extents.z;
        }

        // Garé pour de vrai : aucun coin de l'attelage ne dépasse sur la chaussée.
        public static bool HorsDeLaRoute(Vehicule v, Renderer chaussee)
        {
            foreach (var coin in Coins(v.transform.position, Vector3.ProjectOnPlane(v.transform.forward, Vector3.up), Mesurer(v), 0f)) if (SurLaChaussee(coin, chaussee)) return false;
            return true;
        }

        public static string Taille(Vehicule v) { var r = Mesurer(v); return $"attelage de {r.height:0.0} × {r.width:0.0} m"; }

        // Le véhicule et ce qu'il tire, vus du dessus, dans son repère (x : largeur, y : longueur).
        public static Rect Mesurer(Vehicule v, bool avecCeQuIlTire = true)
        {
            float x0 = -1f, x1 = 1f, z0 = -2f, z1 = 2f;
            foreach (var rendu in v.GetComponentsInChildren<MeshRenderer>())
            {
                if (rendu.GetComponentInParent<Animal>() || rendu.GetComponentInParent<CorpsPnj>()) continue;
                if (!avecCeQuIlTire && rendu.GetComponentInParent<Remorque>()) continue;
                var b = rendu.localBounds;
                var m = v.transform.worldToLocalMatrix * rendu.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f)));
                    x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x);
                    z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z);
                }
            }
            return Rect.MinMaxRect(x0, z0, x1, z1);
        }
    }
}
