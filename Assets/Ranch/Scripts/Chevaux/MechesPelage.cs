using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les mèches du pelage non brossé (maillage « Pelage » du FBX du cheval), lues une fois par maillage (tous les chevaux le partagent).
    // Une mèche : 3 triangles sur 5 points (2 à la racine, 2 au milieu, la pointe : voir pelage_nonbrosse.py côté Blender) ; son tirage
    // est dans UV0.x, sa zone dans UV1.y (10 + zone de Pelage). Les points d'une mèche sont dédoublés par ses normales plates : on les
    // regroupe par triangle et par position. Le maillage doit être lisible (Read/Write à l'import du FBX) : sinon, rien (null).
    public class MechesPelage
    {
        public int Nombre => racines.Length;
        public readonly int[][] sommets;        // les sommets de chaque mèche
        public readonly Vector3[] racines;      // milieu des deux points de la racine (repère du maillage)
        public readonly Vector3[] normales;     // vers l'extérieur de la peau (moyenne des normales de ses sommets)
        public readonly float[] longueurs;      // de la racine à la pointe (repère du maillage)
        public readonly float[] tirages;        // la mèche se voit tant que le désordre de sa zone dépasse son tirage
        public readonly int[] zones;            // zone de Pelage (0 encolure, 1 dos, 2 flancs, 3 croupe)
        public readonly BoneWeight[] poids;     // les os de la mèche (les mêmes pour tous ses points)
        public readonly Vector3[] positions;    // tous les sommets du maillage, au repos

        static readonly Dictionary<Mesh, MechesPelage> deja = new Dictionary<Mesh, MechesPelage>();

        public static MechesPelage De(Mesh maillage)
        {
            if (!maillage || !maillage.isReadable) return null;
            if (deja.TryGetValue(maillage, out var connues)) return connues;
            return deja[maillage] = new MechesPelage(maillage);
        }

        MechesPelage(Mesh maillage)
        {
            positions = maillage.vertices;
            var normalesSommets = maillage.normals;
            var poidsSommets = maillage.boneWeights;
            var uv0 = new List<Vector2>();
            var uv1 = new List<Vector2>();
            maillage.GetUVs(0, uv0);
            maillage.GetUVs(1, uv1);
            int n = positions.Length;

            // Une mèche = les sommets reliés par un triangle ou posés au même endroit.
            var parent = new int[n];
            for (int i = 0; i < n; i++) parent[i] = i;
            int Chef(int i)
            {
                while (parent[i] != i) i = parent[i] = parent[parent[i]];
                return i;
            }
            void Unir(int a, int b)
            {
                a = Chef(a);
                b = Chef(b);
                if (a != b) parent[a] = b;
            }
            var triangles = maillage.triangles;
            for (int t = 0; t < triangles.Length; t += 3)
            {
                Unir(triangles[t], triangles[t + 1]);
                Unir(triangles[t + 1], triangles[t + 2]);
            }
            var parPosition = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < n; i++)
            {
                var cle = Cle(positions[i]);
                if (parPosition.TryGetValue(cle, out int autre)) Unir(i, autre);
                else parPosition[cle] = i;
            }
            var groupes = new Dictionary<int, List<int>>();
            for (int i = 0; i < n; i++)
            {
                int chef = Chef(i);
                if (!groupes.TryGetValue(chef, out var liste)) groupes[chef] = liste = new List<int>();
                liste.Add(i);
            }

            int m = groupes.Count;
            sommets = new int[m][];
            racines = new Vector3[m];
            normales = new Vector3[m];
            longueurs = new float[m];
            tirages = new float[m];
            zones = new int[m];
            poids = new BoneWeight[m];
            int k = 0;
            var points = new List<Vector3>();
            foreach (var liste in groupes.Values)
            {
                sommets[k] = liste.ToArray();
                int premier = liste[0];
                // Les points distincts de la mèche : la pointe est celle qui est le plus loin des autres ; la racine, le milieu des deux points les plus loin de la pointe.
                points.Clear();
                var vus = new HashSet<Vector3Int>();
                Vector3 normale = Vector3.zero;
                foreach (int s in liste)
                {
                    if (vus.Add(Cle(positions[s]))) points.Add(positions[s]);
                    if (normalesSommets.Length == n) normale += normalesSommets[s];
                }
                Vector3 pointe = points[0];
                float plusLoin = -1f;
                foreach (var p in points)
                {
                    float somme = 0f;
                    foreach (var q in points) somme += (p - q).magnitude;
                    if (somme > plusLoin) { plusLoin = somme; pointe = p; }
                }
                points.Sort((a, b) => (b - pointe).sqrMagnitude.CompareTo((a - pointe).sqrMagnitude));
                Vector3 racine = points.Count >= 2 ? (points[0] + points[1]) * 0.5f : points[0];
                racines[k] = racine;
                longueurs[k] = (pointe - racine).magnitude;
                normales[k] = normale.sqrMagnitude > 1e-12f ? normale.normalized : Vector3.up;
                tirages[k] = premier < uv0.Count ? uv0[premier].x : 0.5f;
                zones[k] = premier < uv1.Count ? Mathf.Clamp(Mathf.RoundToInt(uv1[premier].y - 10f), 0, Pelage.Zones - 1) : Pelage.Flancs;
                poids[k] = poidsSommets.Length == n ? poidsSommets[premier] : default;
                k++;
            }
        }

        // Deux sommets au même endroit (au centième de millimètre).
        static Vector3Int Cle(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 1e5f), Mathf.RoundToInt(p.y * 1e5f), Mathf.RoundToInt(p.z * 1e5f));

        // ───── Placer un point du maillage dans le monde, comme le fait l'animation (skinning) ─────

        // Les matrices de peau du moment : chaque os × sa pose de liaison.
        public static void Matrices(SkinnedMeshRenderer rendu, Matrix4x4[] liaisons, ref Matrix4x4[] sortie)
        {
            var os = rendu.bones;
            if (sortie == null || sortie.Length != os.Length) sortie = new Matrix4x4[os.Length];
            for (int i = 0; i < os.Length; i++)
                sortie[i] = os[i] && i < liaisons.Length ? os[i].localToWorldMatrix * liaisons[i] : rendu.transform.localToWorldMatrix;
        }

        public static Vector3 Placer(Vector3 p, BoneWeight w, Matrix4x4[] m) =>
            m[w.boneIndex0].MultiplyPoint3x4(p) * w.weight0 + m[w.boneIndex1].MultiplyPoint3x4(p) * w.weight1 +
            m[w.boneIndex2].MultiplyPoint3x4(p) * w.weight2 + m[w.boneIndex3].MultiplyPoint3x4(p) * w.weight3;

        public static Vector3 Tourner(Vector3 v, BoneWeight w, Matrix4x4[] m) =>
            m[w.boneIndex0].MultiplyVector(v) * w.weight0 + m[w.boneIndex1].MultiplyVector(v) * w.weight1 +
            m[w.boneIndex2].MultiplyVector(v) * w.weight2 + m[w.boneIndex3].MultiplyVector(v) * w.weight3;
    }
}
