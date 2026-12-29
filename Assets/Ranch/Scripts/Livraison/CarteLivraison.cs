using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LES ROUTES D'UNE LIVRAISON (2026-12-27) : les carrefours et ce qui les relie, les angles où les Hill peuvent se poster, les poubelles. Remplie par
    // le générateur de la scène d'essai. Dit le chemin d'un point à un autre, et où poster les Hill (PlacementHill).
    public class CarteLivraison : MonoBehaviour
    {
        [Serializable]
        public class Poste
        {
            [Tooltip("Où se gare leur pick-up, et vers où il regarde.")]
            public Transform place;
            [Tooltip("Le carrefour qu'il surveille (-1 : il est au milieu d'une route).")]
            public int carrefour;
            [Tooltip("La route au milieu de laquelle il est embusqué : son rang dans la liste (-1 : à un carrefour).")]
            public int route;
            [Tooltip("Pour le journal.")]
            public string nom;
        }

        [SerializeField] Transform[] carrefours = new Transform[0];
        [Tooltip("Les routes : deux carrefours reliés.")]
        [SerializeField] Vector2Int[] routes = new Vector2Int[0];
        [SerializeField] Poste[] postes = new Poste[0];
        [SerializeField] PoubelleHill[] poubelles = new PoubelleHill[0];
        [Tooltip("Le carrefour du départ et celui de l'abattoir.")]
        [SerializeField] int depart, abattoir;

        static Vector3 Plat(Vector3 v) { v.y = 0f; return v; }
        Vector3 Point(int i) => carrefours[i].position;

        static float DistanceSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = Plat(b - a), ap = Plat(p - a);
            return (ap - ab * Mathf.Clamp01(Vector3.Dot(ap, ab) / Mathf.Max(0.01f, ab.sqrMagnitude))).magnitude;
        }

        // (le plan de la fenêtre d'essai)
        public IEnumerable<(Vector3 a, Vector3 b)> Troncons() { foreach (var r in routes) yield return (Point(r.x), Point(r.y)); }
        public Vector3 Ranch => Point(depart);
        public Vector3 Abattoir => Point(abattoir);

        public int CarrefourLePlusProche(Vector3 p, out float distance)
        {
            int i = PlusProche(p);
            distance = Plat(Point(i) - p).magnitude;
            return i;
        }

        // Le plus court chemin entre deux carrefours, sans passer par « sauf » ; null : fermé.
        List<int> Chemin(int de, int a, int sauf = -1)
        {
            var avant = new Dictionary<int, int>();
            var cout = new Dictionary<int, float> { [de] = 0f };
            var aVoir = new List<int> { de };
            while (aVoir.Count > 0)
            {
                int ici = aVoir[0];
                foreach (int k in aVoir) if (cout[k] < cout[ici]) ici = k;
                aVoir.Remove(ici);
                if (ici == a) break;
                foreach (var r in routes)
                {
                    int la = r.x == ici ? r.y : r.y == ici ? r.x : -1;
                    if (la < 0 || la == sauf) continue;
                    float c = cout[ici] + Plat(Point(la) - Point(ici)).magnitude;
                    if (cout.TryGetValue(la, out float deja) && deja <= c) continue;
                    cout[la] = c;
                    avant[la] = ici;
                    if (!aVoir.Contains(la)) aVoir.Add(la);
                }
            }
            if (!cout.ContainsKey(a)) return null;
            var chemin = new List<int> { a };
            while (chemin[0] != de) chemin.Insert(0, avant[chemin[0]]);
            return chemin;
        }

        // La route de John jusqu'à l'abattoir, sans demi-tour : il est entre « de » et « vers » (PiloteDevant). Faux : il rentre au ranch, ou ça n'y mène pas.
        // « retour » : l'inverse, de l'abattoir au ranch.
        // « droit » : 1, il file tout droit au prochain carrefour ; -1, il va y tourner ; 0, on ne sait pas (tout droit, si ça n'allonge presque pas).
        public bool RouteVersLAbattoir(int de, int vers, List<int> parOu, List<Vector3> points, int droit = 0, bool retour = false)
        {
            int but = retour ? depart : abattoir, dOu = retour ? abattoir : depart;
            parOu.Clear();
            points.Clear();
            var suite = vers == dOu ? null : Chemin(vers, but, de);
            if (suite != null && vers != but)
            {
                float court = droit != 0 ? float.MaxValue : Longueur(suite) + 30f;
                foreach (var r in routes)
                {
                    int n = r.x == vers ? r.y : r.y == vers ? r.x : -1;
                    if (n < 0 || n == de || n == dOu || (Vector3.Angle(Plat(Point(vers) - Point(de)), Plat(Point(n) - Point(vers))) < 35f) != (droit >= 0)) continue;
                    var par = Chemin(n, but, vers);
                    if (par == null) continue;
                    float l = Plat(Point(n) - Point(vers)).magnitude;
                    l += Longueur(par);
                    if (l >= court) continue;
                    court = l;
                    suite = par;
                    suite.Insert(0, vers);
                }
            }
            if (suite == null) return false;
            parOu.Add(de);
            parOu.AddRange(suite);
            foreach (int i in parOu) points.Add(Point(i));
            return true;
        }

        float Longueur(List<int> par)
        {
            float l = 0f;
            for (int i = 1; i < par.Count; i++) l += Plat(Point(par[i]) - Point(par[i - 1])).magnitude;
            return l;
        }

        // Il est au carrefour « ici », venu de « de » : vers lequel il tourne, d'après son capot. Faux : il n'a pas encore choisi.
        public bool OuIlTourne(Vector3 p, Vector3 avant, int de, int ici, out int vers)
        {
            vers = -1;
            Vector3 venu = Plat(Point(ici) - Point(de)).normalized, la = Plat(p - Point(ici));
            float braque = Vector3.SignedAngle(venu, avant, Vector3.up), mieux = float.MaxValue;
            bool tourne = Mathf.Abs(braque) > 16f;
            if (la.magnitude > 18f || (!tourne && Vector3.Dot(la, venu) < 1f)) return false;
            foreach (var r in routes)
            {
                int n = r.x == ici ? r.y : r.y == ici ? r.x : -1;
                if (n < 0 || n == de) continue;
                // (dès qu'il braque : une rue de ce côté-là, plus celle d'en face)
                float cote = Vector3.SignedAngle(venu, Plat(Point(n) - Point(ici)), Vector3.up);
                if (tourne ? cote * braque < 0f || Mathf.Abs(cote) < 35f : Mathf.Abs(cote) > 35f) continue;
                float angle = Mathf.Abs(cote - braque);
                if (angle < mieux) { mieux = angle; vers = n; }
            }
            return vers >= 0;
        }

        // À la sortie du ranch, au bord de la route, à droite, l'une derrière l'autre : là où l'escorte attend. « place » 0 : la plus près du carrefour.
        public void PlaceDAttente(int place, out Vector3 p, out Vector3 sens)
        {
            int sortie = SortieDuRanch;
            sens = sortie < 0 ? Vector3.forward : Plat(Point(sortie) - Point(depart)).normalized;
            p = Point(depart) + sens * (31f - 10f * place) + new Vector3(sens.z, 0f, -sens.x) * 6.5f;
        }

        // L'escorte rentre avec lui : où elle se range à droite pour le laisser passer, puis par où elle fait demi-tour jusqu'à sa place d'attente.
        public Vector3 RetourAuRanch(out Vector3 demiTour)
        {
            PlaceDAttente(0, out var p, out var sens);
            Vector3 droite = new Vector3(sens.z, 0f, -sens.x);
            demiTour = -sens * 3f - droite * 10f;   // (à partir de sa place : de l'autre côté de la route)
            return p - sens * 5f - droite * 12f;
        }

        // Encore chez lui (« retour » : encore en ville), le capot vers la sortie : il prendra cette route-là (PiloteDevant).
        public bool SortDuRanch(Vector3 p, Vector3 avant, out int de, out int vers, bool retour = false)
        {
            de = retour ? abattoir : depart;
            vers = Sortie(de);
            if (vers < 0) return false;
            Vector3 sens = Plat(Point(vers) - Point(de)).normalized;
            return Plat(p - Point(de)).magnitude < 45f && Vector3.Dot(p - Point(vers), sens) < 0f && Vector3.Dot(avant, sens) > 0.3f;
        }

        int PlusProche(Vector3 p)
        {
            int mieux = 0;
            for (int i = 1; i < carrefours.Length; i++)
                if (Plat(Point(i) - p).sqrMagnitude < Plat(Point(mieux) - p).sqrMagnitude) mieux = i;
            return mieux;
        }

        // Par la route jusqu'à ce point (les Hill qui rentrent à leur poste).
        public List<Vector3> Itineraire(Vector3 de, Vector3 a)
        {
            var points = new List<Vector3>();
            if (carrefours.Length > 0)
            {
                var chemin = Chemin(PlusProche(de), PlusProche(a));
                if (chemin != null) foreach (int i in chemin) points.Add(Point(i));
            }
            points.Add(a);
            // (déjà sur la route entre les deux premiers : pas de demi-tour jusqu'au premier)
            if (points.Count > 1)
            {
                Vector3 bout = Plat(points[1] - points[0]);
                float loin = DistanceSegment(de, points[0], points[1]), part = Vector3.Dot(Plat(de - points[0]), bout) / Mathf.Max(0.01f, bout.sqrMagnitude);
                if (loin < 9f || (loin < 14f && part > 0.15f)) points.RemoveAt(0);   // (embusqué dans un trou de haie : il est à 9 m du milieu)
            }
            return points;
        }

        // Le carrefour le plus loin d'ici (les Hill qui s'en vont) : ni les cours, ni la sortie du ranch.
        public Vector3 AuLoin(Vector3 dIci)
        {
            int mieux = -1, sortie = SortieDuRanch;
            for (int i = 0; i < carrefours.Length; i++)
                if (i != depart && i != abattoir && i != sortie && (mieux < 0 || Plat(Point(i) - dIci).sqrMagnitude > Plat(Point(mieux) - dIci).sqrMagnitude)) mieux = i;
            return mieux < 0 ? dIci : Point(mieux);
        }

        // ───── Ils viennent à lui : lui couper la route ─────

        public const float VitessePresse = 1.7f;   // fois leur vitesse de tournée (45 : 76 km/h) quand ils viennent à lui
        const float DAvance = 2f;                  // s : ils y sont avant lui

        // Lequel de ces groupes peut lui barrer la route le plus tôt (-1 : aucun). Avant (2026-12-27) ils roulaient vers l'endroit où il était, moins vite que
        // lui : ils arrivaient derrière, ou jamais (« j'avais l'impression qu'il y avait beaucoup moins d'ennemis »). « actuel » : celui qui vient déjà.
        public int QuiPeutVenir(IReadOnlyList<Vector3> groupes, int actuel, Vector3 lui, Vector3 avant, float saVitesse, float vitesse)
        {
            int mieux = -1;
            float tot = float.MaxValue;
            for (int i = 0; i < groupes.Count; i++)
            {
                Couper(groupes[i], lui, avant, saVitesse, vitesse, out float dans);
                if (i == actuel) dans -= 6f;   // (ils n'échangent pas sans arrêt)
                if (dans < tot) { tot = dans; mieux = i; }
            }
            return mieux;
        }

        // Le chemin d'un groupe jusqu'au premier carrefour de sa route où il est avant lui ; de là, droit vers lui, de face. « dans » : quand ils se
        // rencontrent (s) ; s'il ne peut être nulle part avant lui, il le suit, et c'est beaucoup plus long.
        public List<Vector3> Couper(Vector3 groupe, Vector3 lui, Vector3 avant, float saVitesse, float vitesse, out float dans)
        {
            saVitesse = Mathf.Clamp(saVitesse, 12f, 17f);
            int ici = SurQuelleRoute(lui, avant, out _, out int vers) ? vers : PlusProche(lui);
            var sien = Chemin(ici, abattoir);
            float faitParLui = 0f;
            Vector3 la = lui;
            if (sien != null)
                for (int i = 0; i < sien.Count - 1; i++)   // (pas dans la cour de l'abattoir)
                {
                    Vector3 k = Point(sien[i]);
                    // déjà sur sa route, devant lui : à sa rencontre
                    float entre = DistanceSegment(groupe, la, k), jusquaLui = faitParLui + Plat(groupe - la).magnitude;
                    if (entre < 13f) { dans = jusquaLui / (saVitesse + vitesse); return Itineraire(groupe, lui); }
                    faitParLui += Plat(k - la).magnitude;
                    la = k;
                    var chemin = Itineraire(groupe, k);
                    float aEux = Longueur(groupe, chemin) / vitesse, aLui = faitParLui / saVitesse;
                    if (aEux + DAvance > aLui) continue;
                    dans = aEux + (aLui - aEux) * saVitesse / (saVitesse + vitesse);
                    return chemin;
                }
            var derriere = Itineraire(groupe, lui);
            dans = 100f + Longueur(groupe, derriere) / vitesse;
            return derriere;
        }

        static float Longueur(Vector3 de, List<Vector3> points)
        {
            float l = 0f;
            foreach (var p in points) { l += Plat(p - de).magnitude; de = p; }
            return l;
        }

        // ───── Où ils se postent : PlacementHill ─────

        // Ce qu'ils retiennent d'une livraison à l'autre, même quand on relance le jeu (un essai : hors de la sauvegarde).
        const string ClePostes = "livraison_postes", CleRoute = "livraison_route";
        const int Memoire = 4;

        static List<int[]> PostesDAvant()
        {
            var liste = new List<int[]>();
            foreach (string l in PlayerPrefs.GetString(ClePostes, "").Split('|')) if (l.Length > 0) liste.Add(Nombres(l));
            return liste;
        }

        static int[] Nombres(string texte)
        {
            var liste = new List<int>();
            foreach (string mot in texte.Split(',')) if (int.TryParse(mot, out int i)) liste.Add(i);
            return liste.ToArray();
        }

        // Par où il est passé cette fois : la prochaine fois, ils y pensent.
        public void RetenirRoute(ICollection<int> passages)
        {
            if (passages.Count > 0) PlayerPrefs.SetString(CleRoute, string.Join(",", passages));
        }

        // Le point du calcul : un carrefour, ou le milieu d'une route (à la suite des carrefours).
        int Lieu(Poste p) => p.route >= 0 ? carrefours.Length + p.route : p.carrefour;
        Vector3 PointDuLieu(int l) => l < carrefours.Length ? Point(l) : (Point(routes[l - carrefours.Length].x) + Point(routes[l - carrefours.Length].y)) / 2f;

        // (le plan de la fenêtre d'essai) Où ils étaient la fois d'avant.
        public List<Vector3> PlacesDAvant()
        {
            var liste = new List<Vector3>();
            var avant = PostesDAvant();
            if (avant.Count > 1) foreach (int l in avant[1]) if (l < carrefours.Length + routes.Length) liste.Add(PointDuLieu(l));
            return liste;
        }

        // « n » groupes, chacun sa route, jamais aux mêmes endroits que les dernières fois. « bilan » : pour le journal.
        public List<Poste> TirerPostes(int n, out string bilan)
        {
            // les carrefours, et les milieux de route où l'on peut s'embusquer
            var points = new Vector3[carrefours.Length + routes.Length];
            for (int i = 0; i < points.Length; i++) points[i] = PointDuLieu(i);
            var possibles = new List<int>();
            foreach (var p in postes) if (p.place && !possibles.Contains(Lieu(p))) possibles.Add(Lieu(p));
            var troncons = new List<Vector2Int>();
            for (int r = 0; r < routes.Length; r++)
            {
                int milieu = carrefours.Length + r;
                troncons.Add(new Vector2Int(routes[r].x, milieu));
                troncons.Add(new Vector2Int(milieu, routes[r].y));
            }
            var passe = new List<int>(Nombres(PlayerPrefs.GetString(CleRoute, "")));
            for (int r = 0; r < routes.Length; r++) if (passe.Contains(routes[r].x) && passe.Contains(routes[r].y)) passe.Add(carrefours.Length + r);
            var avant = PostesDAvant();
            var pris = PlacementHill.Tirer(new PlacementHill.Reseau(points, troncons), depart, abattoir, possibles, n, avant,
                passe, () => UnityEngine.Random.value, out bilan);
            var choisis = new List<Poste>();
            foreach (int c in pris)
            {
                // (l'angle du carrefour, au hasard)
                var ici = Array.FindAll(postes, p => p.place && Lieu(p) == c);
                choisis.Add(ici[UnityEngine.Random.Range(0, ici.Length)]);
            }
            if (pris.Count > 0)
            {
                avant.Insert(0, pris.ToArray());
                if (avant.Count > Memoire) avant.RemoveRange(Memoire, avant.Count - Memoire);
                PlayerPrefs.SetString(ClePostes, string.Join("|", avant.ConvertAll(a => string.Join(",", a))));
            }
            return choisis;
        }

        // ───── Ceux qui roulent : TourneeHill ─────

        PlacementHill.Reseau reseauRoutes;
        int SortieDuRanch => Sortie(depart);
        int Sortie(int bout) { foreach (var r in routes) if (r.x == bout) return r.y; else if (r.y == bout) return r.x; return -1; }

        public TourneeHill NouvelleTournee(Vector3 p, Vector3 sens, Func<Vector3> livreur, float attrait)
        {
            if (reseauRoutes == null) reseauRoutes = new PlacementHill.Reseau(Array.ConvertAll(carrefours, c => c.position), routes);
            return new TourneeHill(reseauRoutes, new[] { depart, abattoir }, SortieDuRanch, p, sens, Time.time, () => UnityEngine.Random.value, livreur, abattoir, attrait);
        }

        // ───── Le barrage : PlacementBarrage ─────

        public PlacementBarrage NouveauBarrage()
        {
            if (reseauRoutes == null) reseauRoutes = new PlacementHill.Reseau(Array.ConvertAll(carrefours, c => c.position), routes);
            return new PlacementBarrage(reseauRoutes, depart, abattoir, () => UnityEngine.Random.value);
        }

        // Quelque part sur cette route, avant ou après le trou de la haie : les haies serrent des deux côtés.
        public Vector3 PlaceDuBarrage(PlacementBarrage.Lieu l, out Vector3 sens)
        {
            Vector3 a = Point(l.de), b = Point(l.vers);
            sens = Plat(b - a).normalized;
            float m = UnityEngine.Random.Range(38f, 54f), longueur = Plat(b - a).magnitude;
            return a + sens * (UnityEngine.Random.value < 0.5f ? m : longueur - m);
        }

        // Sur quelle route il est, et dans quel sens. Faux : à un carrefour, ou dans un champ.
        public bool SurQuelleRoute(Vector3 p, Vector3 avant, out int de, out int vers)
        {
            de = vers = -1;
            foreach (var r in routes)
            {
                Vector3 a = Point(r.x), b = Point(r.y);
                if (DistanceSegment(p, a, b) > 12f || Plat(p - a).magnitude < 17f || Plat(p - b).magnitude < 17f) continue;
                bool versB = Vector3.Dot(avant, b - a) >= 0f;
                de = versB ? r.x : r.y;
                vers = versB ? r.y : r.x;
                return true;
            }
            return false;
        }

        // Sur cette route, « loin » mètres plus loin, à « bord » mètres à droite de son milieu (une voiture de John qui laisse passer l'autre).
        public bool AuBordDroit(Vector3 p, Vector3 avant, float loin, float bord, out Vector3 point)
        {
            point = p;
            if (!SurQuelleRoute(p, avant, out int de, out int vers)) return false;
            Vector3 a = Point(de), sens = Plat(Point(vers) - a).normalized;
            point = a + sens * (Vector3.Dot(p - a, sens) + loin) + new Vector3(sens.z, 0f, -sens.x) * bord;
            return true;
        }

        // Où commence la tournée d'un groupe tiré à cette place : au milieu de sa route, ou d'une de celles de son carrefour, sur sa droite. Pas vers le ranch.
        public void DebutDeTournee(Poste poste, out Vector3 p, out Vector3 sens)
        {
            var siennes = new List<Vector2Int>();
            if (poste.route >= 0) siennes.Add(routes[poste.route]);
            else foreach (var r in routes)
                if ((r.x == poste.carrefour || r.y == poste.carrefour) && r.x != depart && r.y != depart && r.x != abattoir && r.y != abattoir && r.x != SortieDuRanch && r.y != SortieDuRanch) siennes.Add(r);
            var route = siennes.Count > 0 ? siennes[UnityEngine.Random.Range(0, siennes.Count)] : new Vector2Int(poste.carrefour, SortieDuRanch);
            Vector3 a = Point(route.x), b = Point(route.y);
            bool versB = route.y != SortieDuRanch && (route.x == SortieDuRanch || UnityEngine.Random.value < 0.5f);
            sens = Plat(versB ? b - a : a - b).normalized;
            p = (a + b) / 2f + new Vector3(sens.z, 0f, -sens.x) * TourneeHill.Droite;
        }

        public PoubelleHill PoubelleLaPlusProche(Vector3 p)
        {
            PoubelleHill mieux = null;
            foreach (var b in poubelles)
                if (b && (!mieux || Plat(b.transform.position - p).sqrMagnitude < Plat(mieux.transform.position - p).sqrMagnitude)) mieux = b;
            return mieux;
        }
    }
}
