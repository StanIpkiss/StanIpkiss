using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE CORPS D'UNE BÊTE DE RACE (prototype du 2026-12-30, Docs/Croisement.md) : une copie de son maillage avec
    //  - deux déformations calculées depuis ses os : « Grosse » (le ventre et les flancs s'arrondissent) et « Maigre » (le ventre se creuse, le dos ressort) ;
    //  - son pelage dans une matière à part, dont chaque facette prend une des trois couleurs de la race (corps, tête, dessous) et un ton au hasard.
    // Les modèles de Blender ne sont pas touchés. Une copie par modèle, partagée par toutes les bêtes.
    public static class FormeRace
    {
        public const int Tons = 8, Zones = 4;   // (les lignes de l'image : corps, tête, dessous, et une de reste)
        public const int Corps = 0, Tete = 1, Dessous = 2;
        public const string Grosse = "Grosse", Maigre = "Maigre";
        // L'image des modèles : sous cette hauteur, c'est le pelage (au-dessus : le museau, les sabots, les cornes, le pis).
        const float HautDuPelage = 0.25f;

        // Le tronc se déforme, les pattes et la tête non.
        static readonly Dictionary<string, float> Tronc = new Dictionary<string, float>
        {
            ["Dos"] = 1f, ["Bassin"] = 1f, ["Poitrail"] = 1f, ["Cou"] = 0.55f, ["Cou2"] = 0.25f,
            ["Haut_AV.L"] = 0.6f, ["Haut_AV.R"] = 0.6f, ["Haut_AR.L"] = 0.75f, ["Haut_AR.R"] = 0.75f,
        };

        static readonly Dictionary<Mesh, Mesh> faits = new Dictionary<Mesh, Mesh>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => faits.Clear();

        // Null : ce modèle ne s'y prête pas (illisible, ou un autre squelette) ; la bête garde alors son corps d'origine.
        public static Mesh Pour(SkinnedMeshRenderer peau, ReglagesCroisement reglages)
        {
            var source = peau.sharedMesh;
            if (!source) return null;
            if (faits.TryGetValue(source, out var fait) && (fait || !Application.isPlaying)) return fait;
            Mesh copie = null;
            if (!source.isReadable) Debug.LogWarning($"Ranch : le modèle {source.name} n'est pas lisible (Read/Write) : pas de robe ni de forme de race.", peau);
            else copie = Construire(source, peau.bones, reglages);
            faits[source] = copie;
            return copie;
        }

        static Mesh Construire(Mesh source, Transform[] os, ReglagesCroisement reglages)
        {
            var noms = new string[os.Length];
            var places = new Dictionary<string, Vector3>();
            var poses = source.bindposes;
            for (int i = 0; i < os.Length; i++)
            {
                noms[i] = os[i] ? os[i].name : "";
                if (i < poses.Length) places[noms[i]] = poses[i].inverse.MultiplyPoint3x4(Vector3.zero);
            }
            foreach (var nom in new[] { "Sabot_AV.L", "Sabot_AV.R", "Sabot_AR.L", "Sabot_AR.R", "Haut_AV.L", "Haut_AV.R", "Haut_AR.L", "Haut_AR.R", "Tete", "Bassin" })
                if (!places.ContainsKey(nom))
                {
                    Debug.LogWarning($"Ranch : le modèle {source.name} n'a pas l'os « {nom} » : pas de robe ni de forme de race.");
                    return null;
                }

            // Ses axes, d'après ses os : de côté, vers le haut, vers la tête.
            Vector3 cote = (places["Sabot_AV.R"] - places["Sabot_AV.L"]).normalized;
            Vector3 haut = (places["Haut_AV.L"] + places["Haut_AV.R"] + places["Haut_AR.L"] + places["Haut_AR.R"]
                          - places["Sabot_AV.L"] - places["Sabot_AV.R"] - places["Sabot_AR.L"] - places["Sabot_AR.R"]) / 4f;
            haut = Vector3.ProjectOnPlane(haut, cote).normalized;
            Vector3 avant = Vector3.Cross(cote, haut).normalized;
            if (Vector3.Dot(places["Tete"] - places["Bassin"], avant) < 0f) avant = -avant;
            float milieu = Vector3.Dot(places["Sabot_AV.R"] + places["Sabot_AV.L"], cote) / 2f;

            var sommets = source.vertices;
            var poids = source.boneWeights;
            if (poids.Length != sommets.Length) return null;
            var tronc = new float[sommets.Length];
            float h0 = float.MaxValue, h1 = float.MinValue, s0 = float.MaxValue, s1 = float.MinValue, large = 0.0001f;
            for (int i = 0; i < sommets.Length; i++)
            {
                float franc = 0f, t = 0f;
                Parcourir(poids[i], noms, (nom, p) =>
                {
                    if (Tronc.TryGetValue(nom, out float force)) t += force * p;
                    if (nom == "Dos" || nom == "Bassin" || nom == "Poitrail") franc += p;
                });
                tronc[i] = t;
                if (franc <= 0.6f) continue;
                float h = Vector3.Dot(sommets[i], haut), s = Vector3.Dot(sommets[i], avant);
                h0 = Mathf.Min(h0, h); h1 = Mathf.Max(h1, h);
                s0 = Mathf.Min(s0, s); s1 = Mathf.Max(s1, s);
                large = Mathf.Max(large, Mathf.Abs(Vector3.Dot(sommets[i], cote) - milieu));
            }
            if (h1 <= h0 || s1 <= s0) return null;

            float hauteur = h1 - h0, ventre = (h0 + h1) / 2f;
            Vector3[] Deformer(bool grosse, float force)
            {
                var deltas = new Vector3[sommets.Length];
                for (int i = 0; i < sommets.Length; i++)
                {
                    if (tronc[i] <= 0f) continue;
                    float h = Vector3.Dot(sommets[i], haut), l = Vector3.Dot(sommets[i], cote) - milieu;
                    float bosse = Mathf.Sin(Mathf.PI * Mathf.Clamp01((Vector3.Dot(sommets[i], avant) - s0) / (s1 - s0)));   // (le milieu du corps)
                    float bas = Mathf.Clamp01((ventre - h) / (ventre - h0)), dessus = Mathf.Clamp01((h - ventre) / (h1 - ventre)), flanc = Mathf.Min(1f, Mathf.Abs(l) / large);
                    float dl = grosse ? l * (0.22f + 0.5f * bosse) * (1f - 0.3f * dessus) : -l * (0.24f + 0.24f * bosse);
                    float dh = grosse ? hauteur * (-bas * (0.06f + 0.26f * bosse) + dessus * flanc * 0.07f)
                                      : hauteur * (bas * (0.05f + 0.27f * bosse) - dessus * flanc * 0.13f);
                    deltas[i] = (cote * dl + haut * dh) * (tronc[i] * force);
                }
                return deltas;
            }

            var copie = Object.Instantiate(source);
            copie.name = source.name + " (race)";
            var triangles = source.triangles;
            var normales = Facettes(sommets, null, triangles);
            foreach (var (nom, grosse, force) in new[] { (Grosse, true, reglages.formeGrosse), (Maigre, false, reglages.formeMaigre) })
            {
                var deltas = Deformer(grosse, force);
                var tournees = Facettes(sommets, deltas, triangles);
                for (int i = 0; i < tournees.Length; i++) tournees[i] -= normales[i];
                copie.AddBlendShapeFrame(nom, 100f, deltas, tournees, null);
            }
            Peindre(copie, source, sommets, poids, noms, haut, normales);
            return copie;
        }

        static void Parcourir(BoneWeight w, string[] noms, System.Action<string, float> faire)
        {
            if (w.weight0 > 0f) faire(noms[w.boneIndex0], w.weight0);
            if (w.weight1 > 0f) faire(noms[w.boneIndex1], w.weight1);
            if (w.weight2 > 0f) faire(noms[w.boneIndex2], w.weight2);
            if (w.weight3 > 0f) faire(noms[w.boneIndex3], w.weight3);
        }

        // La normale de chaque sommet d'après ses facettes (les modèles ont des facettes plates : une seule par sommet).
        static Vector3[] Facettes(Vector3[] sommets, Vector3[] deltas, int[] triangles)
        {
            var normales = new Vector3[sommets.Length];
            Vector3 P(int i) => deltas == null ? sommets[i] : sommets[i] + deltas[i];
            for (int t = 0; t < triangles.Length; t += 3)
            {
                int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
                Vector3 n = Vector3.Cross(P(b) - P(a), P(c) - P(a));
                normales[a] += n; normales[b] += n; normales[c] += n;
            }
            for (int i = 0; i < normales.Length; i++) normales[i] = normales[i].normalized;
            return normales;
        }

        // Le pelage dans un morceau à part (le dernier) ; chaque facette vise la couleur de sa zone, dans un ton au hasard.
        static void Peindre(Mesh copie, Mesh source, Vector3[] sommets, BoneWeight[] poids, string[] noms, Vector3 haut, Vector3[] normales)
        {
            var uv = source.uv;
            if (uv.Length != sommets.Length) return;
            var premiers = source.GetTriangles(0);
            var pelage = new List<int>();
            var reste = new List<int>();
            for (int t = 0; t < premiers.Length; t += 3)
            {
                bool poil = (uv[premiers[t]].y + uv[premiers[t + 1]].y + uv[premiers[t + 2]].y) / 3f < HautDuPelage;
                for (int k = 0; k < 3; k++) (poil ? pelage : reste).Add(premiers[t + k]);
            }
            if (pelage.Count == 0) return;

            // les triangles d'une même facette partagent des sommets : ils prennent la même couleur
            var chef = new int[sommets.Length];
            for (int i = 0; i < chef.Length; i++) chef[i] = i;
            int Chef(int i) { while (chef[i] != i) i = chef[i] = chef[chef[i]]; return i; }
            for (int t = 0; t < pelage.Count; t += 3)
            {
                chef[Chef(pelage[t + 1])] = Chef(pelage[t]);
                chef[Chef(pelage[t + 2])] = Chef(pelage[t]);
            }
            var parts = new Dictionary<int, (Vector3 zones, float dehors)>();
            var vus = new HashSet<int>();
            foreach (int i in pelage)
            {
                if (!vus.Add(i)) continue;
                var zones = Vector3.zero;
                Parcourir(poids[i], noms, (nom, p) =>
                {
                    if (nom == "Tete" || nom == "Machoire") zones.y += p;
                    else if (nom.StartsWith("Bas_") || nom.StartsWith("Milieu_") || nom.StartsWith("Sabot_") || nom == "Queue4" || nom.StartsWith("Pis") || nom.StartsWith("Trayon")) zones.z += p;
                    else zones.x += p;
                });
                parts.TryGetValue(Chef(i), out var avant);
                parts[Chef(i)] = (avant.zones + zones, avant.dehors + Vector3.Dot(normales[i], haut) * (zones.x + zones.y + zones.z));
            }
            foreach (int i in vus)
            {
                int c = Chef(i);
                var (z, dehors) = parts[c];
                int zone = z.y > z.x && z.y >= z.z ? Tete : z.z > z.x ? Dessous : Corps;
                if (zone == Corps && dehors < -0.35f * (z.x + z.y + z.z)) zone = Dessous;   // (le ventre)
                int ton = (int)((uint)(c * 7919) % Tons);
                uv[i] = new Vector2((ton + 0.5f) / Tons, (zone + 0.5f) / Zones);
            }
            copie.uv = uv;
            copie.subMeshCount = source.subMeshCount + 1;
            copie.SetTriangles(reste, 0, false);
            copie.SetTriangles(pelage, copie.subMeshCount - 1, false);
        }
    }
}
