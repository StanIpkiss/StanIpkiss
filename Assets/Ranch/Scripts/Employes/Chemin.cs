using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Le chemin d'un PNJ à pied, autour des murs, clôtures, bâtiments et objets posés. Tout droit si rien ne gêne ;
    // sinon une grille au sol (cases de Pas mètres, autour du départ et du but) explorée en A*, puis lissée : il va
    // tout droit d'un point à un autre tant que rien ne gêne. Un obstacle est un collider solide à hauteur du corps,
    // sauf ce qui bouge (animaux, joueur, employés, objets lâchés) et ce qu'on demande d'ignorer (lui-même, sa brouette).
    public static class Chemin
    {
        const float Pas = 0.5f;
        // La grille déborde de tant de mètres autour du départ et du but (pour contourner un grand bâtiment).
        const float Marge = 15f;
        const int CasesMax = 250000, ExplorationMax = 40000, LissageMax = 40;
        // Le corps : de BasDuCorps (on enjambe ce qui est plus bas) à HautDuCorps au-dessus des pieds.
        const float BasDuCorps = 0.3f, HautDuCorps = 1.8f;
        // But dans un obstacle (contre un bac, une brouette) : on s'arrête à la case libre la plus proche, à tant de mètres
        // au plus, et on finit tout droit.
        const float ArriveeProche = 1.2f;

        // Vrai le temps d'une recherche : les grandes bêtes (chevaux, bovins) barrent aussi le passage, là où elles sont maintenant
        // (2026-11-25, Benjamin : les employés passaient à travers). À remettre à faux tout de suite après.
        public static bool BetesGenent;

        // Une grande bête à cet endroit (null : aucune ; une poule ne compte pas).
        public static Animal BeteA(Vector3 pied, float rayon)
        {
            Corps(pied, rayon, out var bas, out var haut);
            int n = Physics.OverlapCapsuleNonAlloc(bas, haut, rayon, touches, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (GrandeBete(touches[i]) is { } bete) return bete;
            return null;
        }

        static Animal GrandeBete(Collider c)
        {
            var a = c ? c.GetComponentInParent<Animal>() : null;
            return a && !(a is Poule) ? a : null;
        }

        static readonly Collider[] touches = new Collider[32];
        static readonly RaycastHit[] impacts = new RaycastHit[32];
        static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 };
        static readonly int[] DZ = { 0, 0, 1, -1, 1, -1, 1, -1 };

        // Le chemin de « depart » à « but » (les points où tourner, « but » compris), pour un corps de ce rayon. Faux :
        // pas de chemin trouvé (but enfermé, trop loin).
        public static bool Trouver(Vector3 depart, Vector3 but, float rayon, Transform[] ignores, List<Vector3> chemin)
            => Trouver(depart, but, rayon, ignores, chemin, null);

        // Avec un COÛT par endroit (2026-11-16, Benjamin : « les PNJ marchent sur les trottoirs ; ils peuvent marcher sur l'herbe, mais
        // en priorité les trottoirs ») : 1 = le meilleur sol (trottoir), plus = moins voulu (herbe, chaussée). Le chemin le moins cher
        // gagne ; les raccourcis en ligne droite ne passent jamais par un endroit plus cher que ceux qu'ils remplacent. Sans coût : comme
        // avant (employés).
        // Marqueur du Profiler (2026-12-08, « Mesurer les saccades ») : une recherche se voit sous son nom, avec qui l'a demandée.
        static readonly Unity.Profiling.ProfilerMarker MarqueTrouver = new Unity.Profiling.ProfilerMarker("Chemin.Trouver");

        public static bool Trouver(Vector3 depart, Vector3 but, float rayon, Transform[] ignores, List<Vector3> chemin, System.Func<Vector3, float> cout)
        {
            using (MarqueTrouver.Auto()) return TrouverMesure(depart, but, rayon, ignores, chemin, cout);
        }

        static bool TrouverMesure(Vector3 depart, Vector3 but, float rayon, Transform[] ignores, List<Vector3> chemin, System.Func<Vector3, float> cout)
        {
            chemin.Clear();
            float y = depart.y;
            but.y = y;
            float CoutIci(Vector3 p) => cout != null ? Mathf.Max(1f, cout(p)) : 1f;
            // le plus cher le long d'un segment (tous les mètres)
            float PireSur(Vector3 a, Vector3 b)
            {
                if (cout == null) return 1f;
                float l = Vector3.Distance(a, b), pire = 1f;
                int n = Mathf.Max(1, Mathf.CeilToInt(l));
                for (int i = 0; i <= n; i++) pire = Mathf.Max(pire, CoutIci(Vector3.Lerp(a, b, (float)i / n)));
                return pire;
            }
            if (LigneLibre(depart, but, rayon, ignores) && PireSur(depart, but) <= Mathf.Max(CoutIci(depart), CoutIci(but)) + 0.01f)
            {
                chemin.Add(but);
                return true;
            }

            Vector3 min = Vector3.Min(depart, but) - new Vector3(Marge, 0f, Marge);
            Vector3 max = Vector3.Max(depart, but) + new Vector3(Marge, 0f, Marge);
            int nx = Mathf.CeilToInt((max.x - min.x) / Pas) + 1, nz = Mathf.CeilToInt((max.z - min.z) / Pas) + 1;
            if ((long)nx * nz > CasesMax) return false;
            int n = nx * nz;

            Vector3 Centre(int c) => new Vector3(min.x + (c % nx) * Pas, y, min.z + (c / nx) * Pas);
            int Case(Vector3 p) => Mathf.Clamp(Mathf.RoundToInt((p.x - min.x) / Pas), 0, nx - 1)
                                   + Mathf.Clamp(Mathf.RoundToInt((p.z - min.z) / Pas), 0, nz - 1) * nx;
            // (2026-12-08, les saccades) les tableaux de la grille sont gardés d'une recherche à l'autre (jusqu'à 3,5 Mo à chaque fois avant)
            Preparer(n);
            var etat = bEtat;
            var coutCase = bCout;
            var cumule = bCumule;
            var parent = bParent;
            var ferme = bFerme;
            // 0 : pas encore regardée, 1 : libre, 2 : obstacle.
            bool EstLibre(int c)
            {
                if (etat[c] == 0) etat[c] = (sbyte)(Libre(Centre(c), rayon, ignores) ? 1 : 2);
                return etat[c] == 1;
            }
            float Estimation(int c)
            {
                float dx = Mathf.Abs(Centre(c).x - but.x), dz = Mathf.Abs(Centre(c).z - but.z);
                return Mathf.Max(dx, dz) + 0.4142f * Mathf.Min(dx, dz);
            }

            // coutCase : le coût du sol de chaque case (0 : pas encore lu)
            float CoutCase(int c) => coutCase[c] > 0f ? coutCase[c] : coutCase[c] = CoutIci(Centre(c));
            for (int i = 0; i < n; i++) cumule[i] = float.MaxValue;
            int debut = Case(depart), fin = Case(but);
            etat[debut] = 1;
            bool finBouchee = !EstLibre(fin);
            cumule[debut] = 0f;
            parent[debut] = -1;
            var tas = bTas;
            tas.Vider();
            // avec un coût, l'estimation est gonflée (× 1,5, sous le coût de l'herbe) : beaucoup moins de cases explorées, le trottoir
            // gagne toujours (sinon un long trajet atteint la limite d'exploration et échoue)
            float poids = cout != null ? 1.5f : 1f;
            tas.Ajouter(debut, Estimation(debut) * poids);
            int trouve = -1, explorees = 0;
            while (tas.Nombre > 0 && explorees++ < ExplorationMax)
            {
                int c = tas.Retirer();
                if (ferme[c]) continue;
                ferme[c] = true;
                if (c == fin || (finBouchee && Estimation(c) <= ArriveeProche))
                {
                    trouve = c;
                    break;
                }
                int cx = c % nx, cz = c / nx;
                for (int k = 0; k < 8; k++)
                {
                    int x = cx + DX[k], z = cz + DZ[k];
                    if (x < 0 || z < 0 || x >= nx || z >= nz) continue;
                    int v = x + z * nx;
                    if (ferme[v] || !EstLibre(v)) continue;
                    bool diagonale = DX[k] != 0 && DZ[k] != 0;
                    // En diagonale, pas en coupant un coin.
                    if (diagonale && (!EstLibre(x + cz * nx) || !EstLibre(cx + z * nx))) continue;
                    float g = cumule[c] + (diagonale ? 1.4142f : 1f) * Pas * CoutCase(v);
                    if (g >= cumule[v]) continue;
                    cumule[v] = g;
                    parent[v] = c;
                    tas.Ajouter(v, g + Estimation(v) * poids);
                }
            }
            if (trouve < 0) return false;

            // Les cases du chemin, du départ au but.
            var points = bPoints;
            points.Clear();
            for (int c = trouve; c >= 0 && c != debut; c = parent[c]) points.Add(Centre(c));
            points.Add(depart);
            points.Reverse();
            points.Add(but);

            // Lissé : de chaque point, tout droit jusqu'au plus loin qu'on voit sans obstacle (et, avec un coût, sans passer par un
            // endroit plus cher que ceux du morceau de chemin qu'on remplace : il ne coupe pas à travers l'herbe pour quitter le trottoir).
            bool SansPire(int i, int j)
            {
                if (cout == null) return true;
                float pireChemin = 1f;
                for (int k = i; k < j; k++) pireChemin = Mathf.Max(pireChemin, PireSur(points[k], points[k + 1]));
                return PireSur(points[i], points[j]) <= pireChemin + 0.01f;
            }
            for (int i = 0; i < points.Count - 1;)
            {
                int j = Mathf.Min(points.Count - 1, i + LissageMax);
                while (j > i + 1 && (!LigneLibre(points[i], points[j], rayon, ignores) || !SansPire(i, j))) j--;
                chemin.Add(points[j]);
                i = j;
            }
            return true;
        }

        static sbyte[] bEtat = new sbyte[0];
        static float[] bCout = new float[0], bCumule = new float[0];
        static int[] bParent = new int[0];
        static bool[] bFerme = new bool[0];
        static readonly Tas bTas = new Tas();
        static readonly List<Vector3> bPoints = new List<Vector3>();

        static void Preparer(int n)
        {
            if (bEtat.Length < n)
            {
                int taille = Mathf.Min(CasesMax, Mathf.Max(n, bEtat.Length * 2));
                bEtat = new sbyte[taille];
                bCout = new float[taille];
                bCumule = new float[taille];
                bParent = new int[taille];
                bFerme = new bool[taille];
            }
            System.Array.Clear(bEtat, 0, n);
            System.Array.Clear(bCout, 0, n);
            System.Array.Clear(bFerme, 0, n);
        }

        // Un corps de ce rayon, debout à « pied », ne touche aucun obstacle.
        public static bool Libre(Vector3 pied, float rayon, Transform[] ignores)
        {
            Corps(pied, rayon, out var bas, out var haut);
            int n = Physics.OverlapCapsuleNonAlloc(bas, haut, rayon, touches, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (Gene(touches[i], ignores)) return false;
            return true;
        }

        // On va de « a » à « b » tout droit sans toucher d'obstacle (ce qui touche déjà au départ ne compte pas).
        static bool LigneLibre(Vector3 a, Vector3 b, float rayon, Transform[] ignores)
        {
            Vector3 ecart = b - a;
            ecart.y = 0f;
            float longueur = ecart.magnitude;
            if (longueur < 0.01f) return true;
            Corps(a, rayon, out var bas, out var haut);
            int n = Physics.CapsuleCastNonAlloc(bas, haut, rayon * 0.95f, ecart / longueur, impacts, longueur, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var impact = impacts[i];
                if (impact.distance <= 0f && impact.point == Vector3.zero) continue;
                if (Gene(impact.collider, ignores)) return false;
            }
            return true;
        }

        static void Corps(Vector3 pied, float rayon, out Vector3 bas, out Vector3 haut)
        {
            bas = pied + Vector3.up * (BasDuCorps + rayon);
            haut = pied + Vector3.up * Mathf.Max(BasDuCorps + rayon, HautDuCorps - rayon);
        }

        // Ce collider barre le passage : solide et immobile (pas le sol, ni ce qui bouge ou se pousse).
        public static bool Gene(Collider c, Transform[] ignores)
        {
            if (!c || c is TerrainCollider) return false;
            if (BetesGenent && GrandeBete(c)) return true;
            if (c is CharacterController) return false;
            if (!SolideFixe(c)) return false;
            if (ignores != null)
                foreach (var ignore in ignores)
                    if (ignore && c.transform.IsChildOf(ignore)) return false;
            return true;
        }

        // Solide et immobile, sans compter « ignores » : pas un sol (route, trottoir : on marche dessus), pas ce qui bouge ou se pousse
        // (corps physique libre, bête, joueur, employé, homme de main des clans : 2026-12-08, ils se barraient la route entre eux et chaque
        // « suis le chef » devenait une longue recherche). Retenu le temps d'une image (une recherche regarde des milliers de fois les
        // mêmes colliders) ; 2026-12-09 : gardé 1,5 s au lieu d'une image (un collider ne change pas de nature en si peu de temps, et chaque
        // image refaisait ses GetComponentInParent).
        const float DureeSolides = 1.5f;
        static readonly Dictionary<Collider, bool> solides = new Dictionary<Collider, bool>();
        static float finSolides = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OublierLesSolides()
        {
            solides.Clear();
            finSolides = -1f;
        }

        static bool SolideFixe(Collider c)
        {
            if (!Application.isPlaying || Time.unscaledTime >= finSolides || finSolides - Time.unscaledTime > DureeSolides)
            {
                solides.Clear();
                finSolides = Time.unscaledTime + DureeSolides;
            }
            if (solides.TryGetValue(c, out bool connu)) return connu;
            bool solide = !c.TryGetComponent<SolMarchable>(out _)
                          && !(c.attachedRigidbody && !c.attachedRigidbody.isKinematic)
                          && !c.GetComponentInParent<Animal>() && !c.GetComponentInParent<Joueur>() && !c.GetComponentInParent<Employe>()
                          && !c.GetComponentInParent<HommeDeMain>();
            solides[c] = solide;
            return solide;
        }

        // Une file à priorité (tas binaire) : la case la moins chère d'abord.
        public class Tas
        {
            readonly List<(int c, float f)> elements = new List<(int, float)>();
            public int Nombre => elements.Count;
            public void Vider() => elements.Clear();

            public void Ajouter(int c, float f)
            {
                elements.Add((c, f));
                int i = elements.Count - 1;
                while (i > 0)
                {
                    int p = (i - 1) / 2;
                    if (elements[p].f <= elements[i].f) break;
                    (elements[p], elements[i]) = (elements[i], elements[p]);
                    i = p;
                }
            }

            public int Retirer()
            {
                int premier = elements[0].c;
                int dernier = elements.Count - 1;
                elements[0] = elements[dernier];
                elements.RemoveAt(dernier);
                int i = 0;
                while (true)
                {
                    int g = 2 * i + 1, d = g + 1, m = i;
                    if (g < elements.Count && elements[g].f < elements[m].f) m = g;
                    if (d < elements.Count && elements[d].f < elements[m].f) m = d;
                    if (m == i) break;
                    (elements[m], elements[i]) = (elements[i], elements[m]);
                    i = m;
                }
                return premier;
            }
        }
    }
}
