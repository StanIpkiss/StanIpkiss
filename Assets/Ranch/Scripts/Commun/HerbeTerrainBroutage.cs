using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // L'herbe de la carte se broute et repousse (2026-10-28, Benjamin : « une fois consommée, la partie disparaît, puis elle repousse au bout de X temps »).
    // La nourriture, ce sont les brins (détails du terrain) : une case du terrain a toute son herbe (1), rien (0), ou, broutée, ce qui a repoussé :
    // la part du temps de repousse écoulé (ReglagesRanch.joursRepousseHerbeCarte, en jours de jeu). Les brins reviennent peu à peu (clairsemés, puis
    // denses). L'horloge de l'herbe suit Temps.MinutesEcoulees : la nuit sautée en dormant ne compte pas (comme l'herbe des pâturages).
    public static partial class HerbeTerrain
    {
        // L'horloge de l'herbe (minutes) et, par terrain, l'heure à laquelle chaque case a été broutée ; la part d'herbe affichée.
        static float horloge;
        static readonly Dictionary<TerrainData, Dictionary<Vector2Int, float>> mangees = new Dictionary<TerrainData, Dictionary<Vector2Int, float>>();
        static readonly Dictionary<TerrainData, Dictionary<Vector2Int, float>> affichees = new Dictionary<TerrainData, Dictionary<Vector2Int, float>>();
        static Repousse moteur;
        // Les brins ne sont réécrits que par paliers (20 sur toute la repousse) et pas plus de `CasesParPassage` cases par passage.
        const float Palier = 0.05f, IntervallePassage = 1f;
        const int CasesParPassage = 96;

        static void ReinitialiserBroutage()
        {
            horloge = 0f;
            mangees.Clear();
            affichees.Clear();
            if (moteur) UnityEngine.Object.Destroy(moteur.gameObject);
            moteur = null;
        }

        // Où en est l'herbe de cette case : 1 entière, moins pendant qu'elle repousse.
        public static float PartRepoussee(TerrainData d, Vector2Int c) =>
            affichees.TryGetValue(d, out var vues) && vues.TryGetValue(c, out float part) ? part : 1f;

        static float MinutesRepousse => ReglagesRanch.Charges ? Mathf.Max(0.01f, ReglagesRanch.Charges.MinutesRepousseHerbeCarte) : 15f;

        // Le terrain sous ce point (qui le couvre en X/Z et dont le sol y est le plus près en hauteur), s'il a de l'herbe (des couches de détails).
        static Terrain TerrainSous(Vector3 p)
        {
            Terrain meilleur = null;
            float ecart = float.MaxValue;
            foreach (var t in Terrain.activeTerrains)
            {
                var d = t ? t.terrainData : null;
                if (!d || d.detailWidth == 0) continue;
                Vector3 o = t.transform.position;
                if (p.x < o.x || p.x > o.x + d.size.x || p.z < o.z || p.z > o.z + d.size.z) continue;
                // (en dernier : detailPrototypes recopie tout le tableau à chaque lecture)
                if (d.detailPrototypes.Length == 0) continue;
                float e = Mathf.Abs(t.SampleHeight(p) + o.y - p.y);
                if (e < ecart)
                {
                    ecart = e;
                    meilleur = t;
                }
            }
            return meilleur;
        }

        // Part d'herbe (0 à 1) dans ce rayon : la moyenne de ses cases (sans herbe 0, entière 1, broutée : ce qui a repoussé). 0 hors d'un terrain.
        public static float Herbe(Vector3 point, float rayon)
        {
            var t = TerrainSous(point);
            if (!t) return 0f;
            var zone = Zone(t, point, rayon);
            var parts = Parts(t, zone);
            float somme = 0f;
            int n = 0;
            foreach (var c in CasesDansLeRayon(t, zone, point, rayon))
            {
                somme += parts[c.y - zone.yMin, c.x - zone.xMin];
                n++;
            }
            return n > 0 ? somme / n : 0f;
        }

        // Une bête broute ici : les brins de ce rayon disparaissent et repartent de zéro. Rend la part d'herbe qu'il y avait.
        public static float Brouter(Vector3 point, float rayon)
        {
            var t = TerrainSous(point);
            if (!t) return 0f;
            var d = t.terrainData;
            var zone = Zone(t, point, rayon);
            var parts = Parts(t, zone);
            var cases = new List<Vector2Int>();
            float somme = 0f;
            int n = 0;
            foreach (var c in CasesDansLeRayon(t, zone, point, rayon))
            {
                float part = parts[c.y - zone.yMin, c.x - zone.xMin];
                somme += part;
                n++;
                if (part > 0f) cases.Add(c);
            }
            if (cases.Count > 0)
            {
                Vider(d, cases);
                if (!mangees.TryGetValue(d, out var deCeTerrain)) mangees[d] = deCeTerrain = new Dictionary<Vector2Int, float>();
                if (!affichees.TryGetValue(d, out var vues)) affichees[d] = vues = new Dictionary<Vector2Int, float>();
                foreach (var c in cases)
                {
                    deCeTerrain[c] = horloge;
                    vues[c] = 0f;
                }
                Demarrer();
            }
            return n > 0 ? somme / n : 0f;
        }

        // La touffe la plus proche (à moins de `rayonMax`) où une bouchée de `rayonBouchee` a au moins `minimum` d'herbe. Faux s'il n'y en a pas.
        // `corps`, `distanceMinCorps` : les touffes plus près que cela de ce point (sous le ventre de la bête) ne comptent pas.
        public static bool ChercherHerbe(Vector3 depuis, float rayonMax, float rayonBouchee, float minimum, out Vector3 point,
            Vector3 corps = default, float distanceMinCorps = 0f)
        {
            point = depuis;
            var t = TerrainSous(depuis);
            if (!t) return false;
            var d = t.terrainData;
            float cx = d.size.x / d.detailWidth, cz = d.size.z / d.detailHeight;
            var zone = Zone(t, depuis, rayonMax + rayonBouchee);
            var parts = Parts(t, zone);
            int ri = Mathf.Max(0, Mathf.CeilToInt(rayonBouchee / cx - 0.5f)), rj = Mathf.Max(0, Mathf.CeilToInt(rayonBouchee / cz - 0.5f));
            Vector3 o = t.transform.position;
            float meilleur = float.MaxValue;
            bool trouve = false;
            for (int j = zone.yMin; j < zone.yMax; j++)
                for (int i = zone.xMin; i < zone.xMax; i++)
                {
                    float x = o.x + (i + 0.5f) * cx, z = o.z + (j + 0.5f) * cz;
                    float dist2 = (x - depuis.x) * (x - depuis.x) + (z - depuis.z) * (z - depuis.z);
                    if (dist2 > rayonMax * rayonMax || dist2 >= meilleur) continue;
                    if (distanceMinCorps > 0f && (x - corps.x) * (x - corps.x) + (z - corps.z) * (z - corps.z) < distanceMinCorps * distanceMinCorps) continue;
                    // la bouchée autour de cette case
                    float somme = 0f;
                    int n = 0;
                    for (int b = -rj; b <= rj; b++)
                        for (int a = -ri; a <= ri; a++)
                        {
                            int ii = i + a - zone.xMin, jj = j + b - zone.yMin;
                            if (ii < 0 || jj < 0 || ii >= zone.width || jj >= zone.height) continue;
                            somme += parts[jj, ii];
                            n++;
                        }
                    if (n == 0 || somme / n < minimum) continue;
                    meilleur = dist2;
                    point = new Vector3(x, t.SampleHeight(new Vector3(x, 0f, z)) + o.y, z);
                    trouve = true;
                }
            return trouve;
        }

        // Les cases (indices de détails) d'un carré qui couvre ce rayon, bornées au terrain.
        static RectInt Zone(Terrain t, Vector3 p, float rayon)
        {
            var d = t.terrainData;
            Vector3 o = t.transform.position;
            float cx = d.size.x / d.detailWidth, cz = d.size.z / d.detailHeight;
            int i0 = Mathf.Clamp(Mathf.FloorToInt((p.x - rayon - o.x) / cx), 0, d.detailWidth - 1);
            int i1 = Mathf.Clamp(Mathf.FloorToInt((p.x + rayon - o.x) / cx), 0, d.detailWidth - 1);
            int j0 = Mathf.Clamp(Mathf.FloorToInt((p.z - rayon - o.z) / cz), 0, d.detailHeight - 1);
            int j1 = Mathf.Clamp(Mathf.FloorToInt((p.z + rayon - o.z) / cz), 0, d.detailHeight - 1);
            return new RectInt(i0, j0, i1 - i0 + 1, j1 - j0 + 1);
        }

        // Les cases de la zone dont le centre est dans le rayon ; au moins celle qui contient le point.
        static IEnumerable<Vector2Int> CasesDansLeRayon(Terrain t, RectInt zone, Vector3 p, float rayon)
        {
            var d = t.terrainData;
            Vector3 o = t.transform.position;
            float cx = d.size.x / d.detailWidth, cz = d.size.z / d.detailHeight;
            bool une = false;
            for (int j = zone.yMin; j < zone.yMax; j++)
                for (int i = zone.xMin; i < zone.xMax; i++)
                {
                    float x = o.x + (i + 0.5f) * cx - p.x, z = o.z + (j + 0.5f) * cz - p.z;
                    if (x * x + z * z > rayon * rayon) continue;
                    une = true;
                    yield return new Vector2Int(i, j);
                }
            if (!une)
                yield return new Vector2Int(Mathf.Clamp(Mathf.FloorToInt((p.x - o.x) / cx), 0, d.detailWidth - 1),
                                            Mathf.Clamp(Mathf.FloorToInt((p.z - o.z) / cz), 0, d.detailHeight - 1));
        }

        // La part d'herbe de chaque case de la zone : [j, i] relatifs à la zone.
        static float[,] Parts(Terrain t, RectInt zone)
        {
            var d = t.terrainData;
            var parts = new float[zone.height, zone.width];
            // (lu une fois : detailPrototypes recopie tout le tableau à chaque lecture)
            int nombreCouches = d.detailPrototypes.Length;
            for (int l = 0; l < nombreCouches; l++)
            {
                var couche = d.GetDetailLayer(zone.xMin, zone.yMin, zone.width, zone.height, l);
                for (int j = 0; j < zone.height; j++)
                    for (int i = 0; i < zone.width; i++)
                        if (couche[j, i] > 0) parts[j, i] = 1f;
            }
            mangees.TryGetValue(d, out var deCeTerrain);
            degagees.TryGetValue(d, out var sousBatiments);
            originaux.TryGetValue(d, out var origines);
            float duree = MinutesRepousse;
            for (int j = 0; j < zone.height; j++)
                for (int i = 0; i < zone.width; i++)
                {
                    var c = new Vector2Int(zone.xMin + i, zone.yMin + j);
                    if (sousBatiments != null && sousBatiments.Contains(c)) parts[j, i] = 0f;
                    else if (deCeTerrain != null && deCeTerrain.TryGetValue(c, out float depuis))
                        parts[j, i] = origines != null && origines.TryGetValue(c, out var v) && Array.Exists(v, x => x > 0)
                            ? Mathf.Clamp01((horloge - depuis) / duree) : 0f;
                }
            return parts;
        }

        static void OublierMangee(TerrainData d, Vector2Int c)
        {
            if (mangees.TryGetValue(d, out var m)) m.Remove(c);
            if (affichees.TryGetValue(d, out var a)) a.Remove(c);
        }

        static void Demarrer()
        {
            if (moteur) return;
            var objet = new GameObject("Herbe de la carte (repousse)") { hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave };
            moteur = objet.AddComponent<Repousse>();
        }

        // Fait avancer l'horloge de l'herbe et réécrit peu à peu les brins des cases qui repoussent.
        class Repousse : MonoBehaviour
        {
            float prochain;
            readonly List<Vector2Int> finies = new List<Vector2Int>();

            void Update()
            {
                horloge += Temps.MinutesEcoulees;
                if (Time.time < prochain) return;
                prochain = Time.time + IntervallePassage;
                float duree = MinutesRepousse;
                int ecrites = 0;
                foreach (var terrain in mangees)
                {
                    var d = terrain.Key;
                    if (!d || !originaux.TryGetValue(d, out var origines) || !affichees.TryGetValue(d, out var vues)) continue;
                    finies.Clear();
                    foreach (var entree in terrain.Value)
                    {
                        if (ecrites >= CasesParPassage) break;
                        float part = Mathf.Clamp01((horloge - entree.Value) / duree);
                        vues.TryGetValue(entree.Key, out float vue);
                        if (part < 1f && part - vue < Palier) continue;
                        if (!origines.TryGetValue(entree.Key, out var v)) { finies.Add(entree.Key); continue; }
                        for (int l = 0; l < v.Length; l++)
                            d.SetDetailLayer(entree.Key.x, entree.Key.y, l, new int[,] { { Mathf.RoundToInt(v[l] * part) } });
                        vues[entree.Key] = part;
                        Signaler(d, entree.Key.x, entree.Key.y, entree.Key.x, entree.Key.y);
                        ecrites++;
                        if (part >= 1f) finies.Add(entree.Key);
                    }
                    // Revenue entière : la case redevient comme à l'origine (plus rien à remettre à la fermeture du jeu).
                    foreach (var c in finies)
                    {
                        terrain.Value.Remove(c);
                        vues.Remove(c);
                        origines.Remove(c);
                    }
                }
            }
        }

        // ───── Sauvegarde ─────

        [Serializable]
        public struct CaseBroutee
        {
            public string terrain;   // nom de l'objet du terrain
            public int i, j;
            public float age;        // minutes de repousse déjà écoulées
        }

        public static List<CaseBroutee> Sauver()
        {
            var liste = new List<CaseBroutee>();
            foreach (var t in Terrain.activeTerrains)
            {
                if (!t || !t.terrainData || !mangees.TryGetValue(t.terrainData, out var deCeTerrain)) continue;
                foreach (var entree in deCeTerrain)
                    liste.Add(new CaseBroutee { terrain = t.name, i = entree.Key.x, j = entree.Key.y, age = horloge - entree.Value });
            }
            return liste;
        }

        // Au chargement d'une partie : l'herbe broutée de cette session repousse d'un coup, puis celle de la partie est remise (vide, puis repoussée
        // de son âge). Une sauvegarde sans herbe broutée (ancienne) : toute l'herbe est entière.
        public static void RestaurerBroutage(List<CaseBroutee> cases)
        {
            foreach (var terrain in mangees)
            {
                if (!terrain.Key || !originaux.TryGetValue(terrain.Key, out var origines)) continue;
                foreach (var c in terrain.Value.Keys)
                {
                    if (!origines.TryGetValue(c, out var v)) continue;
                    for (int l = 0; l < v.Length; l++) terrain.Key.SetDetailLayer(c.x, c.y, l, new int[,] { { v[l] } });
                    origines.Remove(c);
                    Signaler(terrain.Key, c.x, c.y, c.x, c.y);
                }
            }
            mangees.Clear();
            affichees.Clear();
            if (cases == null || cases.Count == 0) return;
            var parNom = new Dictionary<string, Terrain>();
            foreach (var t in Terrain.activeTerrains)
                if (t && t.terrainData) parNom[t.name] = t;
            var parTerrain = new Dictionary<TerrainData, List<CaseBroutee>>();
            foreach (var c in cases)
            {
                if (c.terrain == null || !parNom.TryGetValue(c.terrain, out var t)) continue;
                if (!parTerrain.TryGetValue(t.terrainData, out var l)) parTerrain[t.terrainData] = l = new List<CaseBroutee>();
                l.Add(c);
            }
            foreach (var entree in parTerrain)
            {
                var d = entree.Key;
                var lesCases = entree.Value.ConvertAll(c => new Vector2Int(c.i, c.j));
                degagees.TryGetValue(d, out var sousBatiments);
                lesCases.RemoveAll(c => c.x < 0 || c.y < 0 || c.x >= d.detailWidth || c.y >= d.detailHeight || (sousBatiments != null && sousBatiments.Contains(c)));
                Vider(d, lesCases);
                mangees[d] = new Dictionary<Vector2Int, float>();
                affichees[d] = new Dictionary<Vector2Int, float>();
                foreach (var c in entree.Value)
                {
                    var k = new Vector2Int(c.i, c.j);
                    if (!lesCases.Contains(k)) continue;
                    mangees[d][k] = horloge - c.age;
                    affichees[d][k] = 0f;
                }
            }
            Demarrer();
        }
    }
}
