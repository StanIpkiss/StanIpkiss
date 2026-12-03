using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Par où les Hill viennent voler dans CE pâturage (carte principale ; VolsDesHill, Docs/VolDeBetes.md) : la route (ReseauRoutier), puis à
    // travers champs jusqu'à un arrêt près de la barrière, et le retour. Tout est cherché au moment du vol : le joueur pose ses pâturages où
    // il veut.
    //  - l'ARRÊT : le long de la clôture, devant la barrière ; sinon l'endroit dégagé le plus près (40 m au plus) ; assez de place pour le
    //    pick-up et la remorque en ligne ;
    //  - de l'arrêt à la route : une grille au sol (GrilleVehicule), un chemin assez large, sans obstacle ni pente raide ;
    //  - ils naissent sur la route, loin et hors de vue, de préférence en territoire des Hill.
    public class RouteVol
    {
        public ReseauRoutier.Place arrivee, depart;
        public Vector3 naissance, arret;
        public Quaternion sens;
        public List<Vector3> versArret, versRoute;
        public long duree;   // ms de recherche (le journal)

        const float Derriere = 11f, Devant = 5f;   // la place en ligne : la remorque derrière, le nez devant
        const int CandidatsMax = 8;
        const long DureeMax = 400;   // ms : au-delà, on renonce plutôt que de figer le jeu

        public static RouteVol Trouver(Paturage cible, out string refus)
        {
            refus = null;
            var montre = System.Diagnostics.Stopwatch.StartNew();
            var reseau = ReseauRoutier.Charge;
            var barriere = cible ? cible.BarriereDeLaPorte : null;
            if (!reseau) { refus = "pas de réseau routier"; return null; }
            if (!barriere) { refus = "pas de barrière"; return null; }
            Vector3 milieu = barriere.Milieu, dehors = Plat(barriere.VersLExterieur(cible.transform.position)).normalized;
            var grille = new GrilleVehicule(reseau, milieu, 80f);

            var candidats = new List<(Vector3 arret, Vector3 dir)>();
            void Essayer(Vector3 p, Vector3 dir)
            {
                if (candidats.Count >= CandidatsMax || cible.Contient(p)) return;
                for (float s = -Derriere; s <= Devant; s += 1f) if (!grille.Libre(p + dir * s)) return;
                candidats.Add((p, dir));
            }
            Vector3 cote = Vector3.Cross(Vector3.up, dehors);
            foreach (float recul in new[] { 4.5f, 5.5f, 7f, 9f, 12f })
            {
                Essayer(milieu + dehors * recul + cote * 5f, cote);
                Essayer(milieu + dehors * recul - cote * 5f, -cote);
            }
            for (float r = 10f; r <= 40f && candidats.Count < CandidatsMax; r += 5f)
                for (int a = 0; a < 12; a++)
                {
                    Vector3 vers = Quaternion.Euler(0f, a * 30f, 0f) * dehors;
                    if (Vector3.Dot(vers, dehors) < -0.1f) continue;
                    for (int k = 0; k < 8; k++) Essayer(milieu + vers * r, Quaternion.Euler(0f, k * 45f, 0f) * dehors);
                }
            if (candidats.Count == 0) { refus = "aucune place pour s'arrêter près de la barrière"; return null; }

            refus = "aucun chemin assez large entre la route et la barrière";
            int sansRoute = 0;   // (la route ne change guère d'un arrêt à l'autre : deux échecs suffisent)
            foreach (var (arret, dir) in candidats)
            {
                if (montre.ElapsedMilliseconds > DureeMax) { refus += $" (recherche arrêtée à {montre.ElapsedMilliseconds} ms)"; break; }
                var entree = grille.VersLaRoute(arret - dir * Derriere, -dir, out int tEntree);
                if (entree == null) continue;
                var sortie = grille.VersLaRoute(arret + dir * Devant, dir, out int tSortie);
                if (sortie == null) continue;
                entree.Reverse();
                entree.Add(arret);
                var r = new RouteVol { arret = arret, versArret = Lisser(entree), versRoute = Lisser(sortie) };
                if (!r.ChoisirNaissance(reseau, milieu, tEntree, entree[0])) { refus = "pas d'endroit hors de vue d'où venir par la route"; if (++sansRoute >= 2) break; continue; }
                if (!r.ChoisirDepart(reseau, milieu, tSortie)) { refus = "pas de route pour repartir"; continue; }
                refus = null;
                r.duree = montre.ElapsedMilliseconds;
                return r;
            }
            return null;
        }

        static Vector3 Plat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up);

        static ReseauRoutier.Place Place(ReseauRoutier reseau, int t, bool versB, float s)
        {
            s = Mathf.Clamp(s, 2f, Mathf.Max(2f, reseau.troncons[t].longueur - 2f));
            var p = reseau.SurVoie(t, versB, s);
            reseau.SurAxe(t, s, out var dir);
            if (!versB) dir = -dir;
            // (l'accès 5 m avant la place : l'itinéraire y entre en ligne droite, sans revenir en arrière)
            float avant = Mathf.Clamp(s + (versB ? -5f : 5f), 0f, reseau.troncons[t].longueur);
            return new ReseauRoutier.Place { genre = ReseauRoutier.GenrePlace.Rue, position = p, acces = reseau.SurVoie(t, versB, avant), troncon = t, versB = versB, cap = Quaternion.LookRotation(dir).eulerAngles.y };
        }

        static float Longueur(List<Vector3> points)
        {
            float l = 0f;
            for (int i = 1; i < points.Count; i++) l += Plat(points[i] - points[i - 1]).magnitude;
            return l;
        }

        // Un itinéraire possible : sa longueur est d'abord ESTIMÉE (distances entre carrefours), et seuls les meilleurs sont vraiment calculés
        // (2026-11-25 : tout calculer figeait Unity).
        struct Choix { public float note; public ReseauRoutier.Place ici, place; public List<Vector3> suite; }
        const int ItinerairesMax = 12;

        // La distance par la route de chaque carrefour à celui-ci.
        static float[] Distances(ReseauRoutier reseau, int noeud)
        {
            int n = reseau.noeuds.Count;
            var d = new float[n];
            var fait = new bool[n];
            for (int i = 0; i < n; i++) d[i] = float.MaxValue;
            d[noeud] = 0f;
            for (int tour = 0; tour < n; tour++)
            {
                int u = -1;
                for (int i = 0; i < n; i++) if (!fait[i] && d[i] < float.MaxValue && (u < 0 || d[i] < d[u])) u = i;
                if (u < 0) break;
                fait[u] = true;
                foreach (int k in reseau.noeuds[u].troncons)
                {
                    var t = reseau.troncons[k];
                    int v = t.a == u ? t.b : t.a;
                    d[v] = Mathf.Min(d[v], d[u] + t.longueur);
                }
            }
            return d;
        }

        // Ce qui reste à rouler sur ce tronçon, dans ce sens, depuis s ; ce qu'on y a roulé pour arriver à s.
        static float Reste(ReseauRoutier reseau, int t, bool versB, float s) => versB ? reseau.troncons[t].longueur - s : s;
        static float Roule(ReseauRoutier reseau, int t, bool versB, float s) => versB ? s : reseau.troncons[t].longueur - s;
        static int Sortie(ReseauRoutier reseau, int t, bool versB) => versB ? reseau.troncons[t].b : reseau.troncons[t].a;
        static int Entree(ReseauRoutier reseau, int t, bool versB) => versB ? reseau.troncons[t].a : reseau.troncons[t].b;

        // D'où ils arrivent : 130 à 700 m de route, loin du joueur et hors de sa vue.
        bool ChoisirNaissance(ReseauRoutier reseau, Vector3 milieu, int t, Vector3 pointRoute)
        {
            float s = reseau.AbscisseSur(t, pointRoute);
            var places = new[] { Place(reseau, t, true, s - 6f), Place(reseau, t, false, s + 6f) };   // un peu avant de quitter la route
            var joueur = Joueur.Actuel;
            var choix = new List<Choix>();
            var distances = new[] { Distances(reseau, Entree(reseau, t, true)), Distances(reseau, Entree(reseau, t, false)) };
            for (int essai = 0; essai < 120; essai++)
            {
                int k = Random.Range(0, reseau.troncons.Count);
                var tr = reseau.troncons[k];
                if (tr.longueur < 30f || k == t) continue;
                bool versB = Random.value < 0.5f;
                float ou = Random.Range(10f, tr.longueur - 10f);
                var ici = Place(reseau, k, versB, ou);
                if (Plat(ici.position - milieu).magnitude < 110f) continue;
                if (joueur && Plat(ici.position - joueur.transform.position).magnitude < 90f) continue;
                if (HommeDeMain.Vu(ici.position, 250f)) continue;
                for (int p = 0; p < 2; p++)
                {
                    float d = distances[p][Sortie(reseau, k, versB)];
                    if (d == float.MaxValue) continue;
                    float l = Reste(reseau, k, versB, ou) + d + Roule(reseau, t, p == 0, s);
                    if (l < 130f || l > 700f) continue;
                    choix.Add(new Choix { note = Mathf.Abs(l - 180f) - (TerritoireClan.ClanEn(ici.position) == Clan.Hill ? 120f : 0f), ici = ici, place = places[p] });
                }
            }
            choix.Sort((a, b) => a.note.CompareTo(b.note));
            var points = new List<Vector3>();
            for (int i = 0; i < choix.Count && i < ItinerairesMax; i++)
            {
                var c = choix[i];
                if (!Degage(c.ici) || !reseau.Itineraire(c.ici.position, c.ici.Rotation * Vector3.forward, c.place, points, null) || DemiTour(points)) continue;
                arrivee = c.place;
                naissance = c.ici.position + Vector3.up * 0.1f;
                sens = c.ici.Rotation;
                return true;
            }
            return false;
        }

        // Où ils s'en vont : 180 à 900 m de route.
        bool ChoisirDepart(ReseauRoutier reseau, Vector3 milieu, int t)
        {
            // il prend la route d'un côté ou de l'autre : celui d'où il repart sans demi-tour (la route de Ton terrain finit en impasse)
            float s = reseau.AbscisseSur(t, versRoute[versRoute.Count - 1]);
            var choix = new List<Choix>();
            foreach (bool versB in new[] { true, false })
            {
                float sens = versB ? 1f : -1f, bout = s + sens * 16f;
                if (bout < 1f || bout > reseau.troncons[t].longueur - 1f) continue;
                var suite = new List<Vector3>();
                for (float d = 6f; d <= 16f; d += 2.5f) suite.Add(reseau.SurVoie(t, versB, s + sens * d));
                var distances = Distances(reseau, Sortie(reseau, t, versB));
                for (int essai = 0; essai < 60; essai++)
                {
                    int k = Random.Range(0, reseau.troncons.Count);
                    var tr = reseau.troncons[k];
                    if (tr.longueur < 30f || k == t) continue;
                    bool dansCeSens = Random.value < 0.5f;
                    float ou = Random.Range(15f, tr.longueur - 10f);
                    var place = Place(reseau, k, dansCeSens, ou);
                    if (Plat(place.position - milieu).magnitude < 130f) continue;
                    float depuis = distances[Entree(reseau, k, dansCeSens)];
                    if (depuis == float.MaxValue) continue;
                    float l = Reste(reseau, t, versB, s) + depuis + Roule(reseau, k, dansCeSens, ou);
                    if (l < 180f || l > 900f) continue;
                    choix.Add(new Choix { note = Mathf.Abs(l - 350f) - (TerritoireClan.ClanEn(place.position) == Clan.Hill ? 150f : 0f), place = place, suite = suite });
                }
            }
            choix.Sort((a, b) => a.note.CompareTo(b.note));
            var points = new List<Vector3>();
            for (int i = 0; i < choix.Count && i < ItinerairesMax; i++)
            {
                var c = choix[i];
                int n = c.suite.Count;
                if (!reseau.Itineraire(c.suite[n - 1], Plat(c.suite[n - 1] - c.suite[n - 2]), c.place, points, null) || DemiTour(points)) continue;
                depart = c.place;
                versRoute.AddRange(c.suite);
                return true;
            }
            return false;
        }

        // ───── Pour une voiture sans remorque qui va se garer en ville (la patrouille des Hill, 2026-12-03) ─────

        // D'où elle arrive pour aller à « but » : 130 à 700 m de route, loin du joueur et hors de sa vue, de préférence chez les Hill.
        public static bool NaissancePour(ReseauRoutier reseau, ReseauRoutier.Place but, out Vector3 position, out Quaternion sens)
        {
            position = default; sens = Quaternion.identity;
            if (!reseau || but == null) return false;
            var joueur = Joueur.Actuel;
            var choix = new List<Choix>();
            for (int essai = 0; essai < 160; essai++)
            {
                int k = Random.Range(0, reseau.troncons.Count);
                var tr = reseau.troncons[k];
                if (tr.longueur < 30f) continue;
                var ici = Place(reseau, k, Random.value < 0.5f, Random.Range(10f, tr.longueur - 10f));
                float loin = Plat(ici.position - but.position).magnitude;
                if (loin < 130f || loin > 600f) continue;
                if (joueur && Plat(ici.position - joueur.transform.position).magnitude < 90f) continue;
                if (HommeDeMain.Vu(ici.position, 250f)) continue;
                choix.Add(new Choix { note = Mathf.Abs(loin - 220f) - (TerritoireClan.ClanEn(ici.position) == Clan.Hill ? 120f : 0f), ici = ici });
            }
            choix.Sort((a, b) => a.note.CompareTo(b.note));
            var points = new List<Vector3>();
            for (int i = 0; i < choix.Count && i < ItinerairesMax; i++)
            {
                var c = choix[i];
                if (!Degage(c.ici) || !reseau.Itineraire(c.ici.position, c.ici.Rotation * Vector3.forward, but, points, null) || Longueur(points) > 900f) continue;
                position = c.ici.position + Vector3.up * 0.1f;
                sens = c.ici.Rotation;
                return true;
            }
            return false;
        }

        // Une place au bord de la rue la plus proche de « lieu », sur la voie de son côté (la portière côté trottoir).
        public static ReseauRoutier.Place PlaceDeRue(ReseauRoutier reseau, Vector3 lieu)
        {
            if (!reseau || !reseau.PlusProche(lieu, out int t, out _, out float s, out _)) return null;
            var a = Place(reseau, t, true, s);
            var b = Place(reseau, t, false, s);
            return Plat(a.position - lieu).sqrMagnitude <= Plat(b.position - lieu).sqrMagnitude ? a : b;
        }

        // Où elle s'en va depuis « depuis » : une rue à 200-600 m, de préférence chez les Hill (elle disparaît dès qu'on ne la voit plus).
        public static ReseauRoutier.Place DepartDepuis(ReseauRoutier reseau, Vector3 depuis, Vector3 avant)
        {
            if (!reseau) return null;
            var choix = new List<Choix>();
            for (int essai = 0; essai < 120; essai++)
            {
                int k = Random.Range(0, reseau.troncons.Count);
                var tr = reseau.troncons[k];
                if (tr.longueur < 30f) continue;
                var place = Place(reseau, k, Random.value < 0.5f, Random.Range(15f, tr.longueur - 10f));
                float loin = Plat(place.position - depuis).magnitude;
                if (loin < 200f || loin > 600f) continue;
                choix.Add(new Choix { note = Mathf.Abs(loin - 350f) - (TerritoireClan.ClanEn(place.position) == Clan.Hill ? 150f : 0f), place = place });
            }
            choix.Sort((a, b) => a.note.CompareTo(b.note));
            var points = new List<Vector3>();
            for (int i = 0; i < choix.Count && i < ItinerairesMax; i++)
                if (reseau.Itineraire(depuis, avant, choix[i].place, points, null)) return choix[i].place;
            return null;
        }

        // L'itinéraire fait demi-tour quelque part (au bout d'une impasse) : pas avec une remorque.
        static bool DemiTour(List<Vector3> points)
        {
            for (int i = 2; i + 1 < points.Count; i++)
                if (Vector3.Angle(Plat(points[i] - points[i - 1]), Plat(points[i + 1] - points[i])) > 120f) return true;
            return false;
        }

        static bool Degage(ReseauRoutier.Place p)
        {
            foreach (var c in Physics.OverlapBox(p.position + Vector3.up * 1.2f - p.Rotation * Vector3.forward * 3f, new Vector3(1.4f, 0.6f, 8f), p.Rotation, ~0, QueryTriggerInteraction.Ignore))
                if (c && !(c is TerrainCollider) && !c.GetComponent<SolMarchable>()) return false;
            return true;
        }

        // MESURE (2026-11-29, « ils rentrent dans le portail et se bloquent ») : ce que la caisse du pick-up (2,2 m de large, de 0,15 à
        // 2 m du sol) toucherait le long de ces points ; chaque objet une fois, avec où, sa hauteur au-dessus du sol, et si la grille le
        // compte comme obstacle (Gene). Pour le journal du vol.
        public static string ObstaclesLe(List<Vector3> points)
        {
            var vus = new HashSet<Collider>();
            var lignes = new List<string>();
            var tampon = new Collider[32];
            for (int i = 0; i + 1 < points.Count; i++)
            {
                Vector3 a = points[i], b = points[i + 1], dir = Plat(b - a);
                if (dir.sqrMagnitude < 0.01f) continue;
                float sol = TrajetVoiture.HauteurSol(a, a.y);
                var rot = Quaternion.LookRotation(dir);
                int k = Physics.OverlapBoxNonAlloc(new Vector3(a.x, sol + 1.075f, a.z), new Vector3(1.1f, 0.925f, 1.2f), tampon, rot, ~0, QueryTriggerInteraction.Ignore);
                for (int j = 0; j < k; j++)
                {
                    var c = tampon[j];
                    if (!c || c is TerrainCollider || c.GetComponentInParent<VolDeBetes>() || !vus.Add(c)) continue;
                    var bo = c.bounds;
                    lignes.Add($"{Chemin(c.transform)} ({c.GetType().Name}) en ({a.x:0},{a.z:0}) : de {bo.min.y - sol:0.00} à {bo.max.y - sol:0.00} m du sol, "
                               + (Ranch.Chemin.Gene(c, null) ? "obstacle pour la grille" : "IGNORÉ par la grille"));
                    if (lignes.Count >= 20) return string.Join("\n    ", lignes);
                }
            }
            return lignes.Count == 0 ? "rien" : string.Join("\n    ", lignes);
        }

        public static string Chemin(Transform t)
        {
            string s = t.name;
            for (var p = t.parent; p && s.Length < 90; p = p.parent) s = p.name + "/" + s;
            return s;
        }

        // Un point tous les 2 m, les coins arrondis.
        static List<Vector3> Lisser(List<Vector3> points)
        {
            var fins = new List<Vector3>();
            for (int i = 0; i + 1 < points.Count; i++)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(Plat(points[i + 1] - points[i]).magnitude / 2f));
                for (int k = 0; k < n; k++) fins.Add(Vector3.Lerp(points[i], points[i + 1], k / (float)n));
            }
            fins.Add(points[points.Count - 1]);
            for (int tour = 0; tour < 3; tour++)
                for (int i = 1; i + 1 < fins.Count; i++) fins[i] = (fins[i - 1] + fins[i] * 2f + fins[i + 1]) / 4f;
            return fins;
        }
    }

    // Une grille au sol autour d'un point, pour un véhicule large : où il passe, et le chemin jusqu'à la route la plus proche.
    public class GrilleVehicule
    {
        const float Pas = 1f, DemiLargeur = 1.9f, PenteMax = 0.4f;
        readonly Vector3 origine;
        readonly int n;
        readonly float[] hauteurs;
        readonly sbyte[] etats;      // 0 : pas encore regardée, 1 : libre, 2 : obstacle
        readonly int[] route;        // le tronçon de route qui passe dans cette case, + 1
        static readonly Collider[] touches = new Collider[32];
        static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 }, DZ = { 0, 0, 1, -1, 1, -1, 1, -1 };

        // (2026-11-29) ce qui ne compte pas comme obstacle : le véhicule lui-même et ce qu'il tire (pour un détour en roulant)
        readonly Transform[] ignores;

        public GrilleVehicule(ReseauRoutier reseau, Vector3 centre, float rayon, Transform[] ignores = null)
        {
            this.ignores = ignores;
            n = Mathf.CeilToInt(rayon * 2f / Pas) + 1;
            origine = centre - new Vector3(rayon, 0f, rayon);
            hauteurs = new float[n * n];
            etats = new sbyte[n * n];
            route = new int[n * n];
            if (reseau)
            for (int t = 0; t < reseau.troncons.Count; t++)
            {
                var axe = reseau.troncons[t].axe;
                for (int i = 0; i + 1 < axe.Count; i++)
                {
                    int pas = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(axe[i], axe[i + 1]) / Pas));
                    for (int k = 0; k <= pas; k++)
                    {
                        int c = Case(Vector3.Lerp(axe[i], axe[i + 1], k / (float)pas));
                        if (c >= 0) route[c] = t + 1;
                    }
                }
            }
        }

        int Case(Vector3 p)
        {
            int x = Mathf.RoundToInt((p.x - origine.x) / Pas), z = Mathf.RoundToInt((p.z - origine.z) / Pas);
            return x < 0 || z < 0 || x >= n || z >= n ? -1 : x + z * n;
        }

        Vector3 Centre(int c)
        {
            var p = new Vector3(origine.x + c % n * Pas, origine.y, origine.z + c / n * Pas);
            p.y = Hauteur(c, p);
            return p;
        }

        float Hauteur(int c, Vector3 p)
        {
            if (hauteurs[c] == 0f) hauteurs[c] = TrajetVoiture.HauteurSol(p, origine.y);
            return hauteurs[c];
        }

        public bool Libre(Vector3 p)
        {
            int c = Case(p);
            return c >= 0 && Libre(c);
        }

        bool Libre(int c)
        {
            if (etats[c] == 0)
            {
                // de 0,2 à 2 m au-dessus du sol (2026-11-29 : avant, de 0,6 à 1,6 m ; le bas d'un portail ou une lisse basse passait pour
                // libre, le pick-up montait dessus et restait coincé)
                int k = Physics.OverlapBoxNonAlloc(Centre(c) + Vector3.up * 1.1f, new Vector3(DemiLargeur, 0.9f, DemiLargeur), touches, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                etats[c] = 1;
                for (int i = 0; i < k; i++) if (Chemin.Gene(touches[i], ignores)) { etats[c] = 2; break; }
            }
            return etats[c] == 1;
        }

        static Vector3 Plat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up);

        bool SegmentLibre(Vector3 a, Vector3 b)
        {
            int pas = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 0.7f));
            for (int i = 0; i <= pas; i++) if (!Libre(Vector3.Lerp(a, b, i / (float)pas))) return false;
            return true;
        }

        // Le chemin le plus court de « debut » (en partant vers « dir ») jusqu'à « but » (à 2 m près) ; null : aucun. Pour CONTOURNER un
        // obstacle en roulant (PiloteTrajet, 2026-11-29). La case de départ peut toucher l'obstacle : on en part quand même.
        public List<Vector3> Vers(Vector3 debut, Vector3 dir, Vector3 but) => Chercher(debut, dir, but, out _, true);

        // Le chemin le plus court de « debut » (en partant vers « dir ») jusqu'à une route ; null : aucun. Les points, du début à la route.
        public List<Vector3> VersLaRoute(Vector3 debut, Vector3 dir, out int troncon) => Chercher(debut, dir, null, out troncon, false);

        List<Vector3> Chercher(Vector3 debut, Vector3 dir, Vector3? but, out int troncon, bool departToleré)
        {
            troncon = -1;
            int depart = Case(debut);
            if (depart < 0 || (!departToleré && !Libre(depart))) return null;
            int caseBut = but.HasValue ? Case(but.Value) : -1;
            if (but.HasValue && (caseBut < 0 || !Libre(caseBut))) return null;
            var cumul = new Dictionary<int, float> { [depart] = 0f };
            var parent = new Dictionary<int, int>();
            var ferme = new HashSet<int>();
            var tas = new Chemin.Tas();
            tas.Ajouter(depart, 0f);
            int trouve = -1;
            while (tas.Nombre > 0)
            {
                int c = tas.Retirer();
                if (!ferme.Add(c)) continue;
                if (but.HasValue ? (c == caseBut || Plat(Centre(c) - but.Value).magnitude < 2f) : route[c] > 0) { trouve = c; break; }
                int cx = c % n, cz = c / n;
                for (int k = 0; k < 8; k++)
                {
                    int x = cx + DX[k], z = cz + DZ[k];
                    if (x < 0 || z < 0 || x >= n || z >= n) continue;
                    int v = x + z * n;
                    if (ferme.Contains(v)) continue;
                    Vector3 p = Centre(v);
                    Vector3 ecart = Vector3.ProjectOnPlane(p - debut, Vector3.up);
                    // (un détour en roulant : les cases sous le véhicule, tout près de l'obstacle, sont permises pour en sortir)
                    if (!Libre(v) && !(departToleré && ecart.magnitude < 2.5f)) continue;
                    float l = DX[k] != 0 && DZ[k] != 0 ? 1.4142f : 1f;
                    // il ne fait pas demi-tour sur place (un détour peut partir de côté)
                    if (ecart.magnitude < 9f && ecart.magnitude > 0.5f && Vector3.Dot(ecart.normalized, dir) < (departToleré ? -0.05f : 0.35f)) continue;
                    if (Mathf.Abs(p.y - Centre(c).y) > PenteMax * l * Pas) continue;
                    float g = cumul[c] + l * Pas;
                    if (cumul.TryGetValue(v, out float deja) && g >= deja) continue;
                    cumul[v] = g;
                    parent[v] = c;
                    tas.Ajouter(v, g);
                }
            }
            if (trouve < 0) return null;
            troncon = but.HasValue ? -1 : route[trouve] - 1;
            var brut = new List<Vector3>();
            for (int c = trouve; ; c = parent[c])
            {
                brut.Add(Centre(c));
                if (c == depart) break;
            }
            brut.Reverse();
            // tout droit tant que rien ne gêne (les premiers mètres gardent leur direction)
            var chemin = new List<Vector3> { brut[0] };
            for (int i = 0; i < brut.Count - 1;)
            {
                int j = Mathf.Min(brut.Count - 1, i + 25);
                while (j > i + 1 && !SegmentLibre(brut[i], brut[j])) j--;
                chemin.Add(brut[j]);
                i = j;
            }
            return chemin;
        }
    }
}
