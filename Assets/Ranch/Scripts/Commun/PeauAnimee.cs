using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les sommets d'un maillage animé (SkinnedMeshRenderer) dans leur pose de l'image, en coordonnées du monde, calculés à la main depuis les os : matrice de
    // l'os × pose de liaison × poids. Sert quand BakeMesh trompe : selon les échelles des parents, son résultat est ou n'est pas déjà à l'échelle (le 2026-10-29,
    // sur le cheval de BacASable, le maillage « cuit » de la peau était déjà dans le monde, et la tête cherchée 2,8 fois trop loin : mini-jeu du licol).
    public static class PeauAnimee
    {
        // Les sommets (et normales) du monde ; « garder » : seulement ceux dont l'os principal le veut (null : tous). Les indices gardés vont dans « indices ».
        public static void Sommets(SkinnedMeshRenderer rendu, List<Vector3> sommets, List<Vector3> normales, System.Func<Transform, bool> garder = null,
            List<int> indices = null)
        {
            sommets.Clear();
            normales?.Clear();
            indices?.Clear();
            var mesh = rendu ? rendu.sharedMesh : null;
            if (!mesh) return;
            var os = rendu.bones;
            var liaisons = mesh.bindposes;
            var poids = mesh.boneWeights;
            var vs = mesh.vertices;
            var ns = normales != null ? mesh.normals : null;
            if (os.Length == 0 || poids.Length != vs.Length) return;
            var matrices = new Matrix4x4[os.Length];
            for (int b = 0; b < os.Length; b++) matrices[b] = os[b] ? os[b].localToWorldMatrix * liaisons[b] : Matrix4x4.zero;
            for (int k = 0; k < vs.Length; k++)
            {
                var w = poids[k];
                if (garder != null && !(w.boneIndex0 < os.Length && os[w.boneIndex0] && garder(os[w.boneIndex0]))) continue;
                Vector3 p = Vector3.zero, n = Vector3.zero;
                Ajouter(matrices, w.boneIndex0, w.weight0, vs[k], ns != null ? ns[k] : Vector3.zero, ref p, ref n);
                Ajouter(matrices, w.boneIndex1, w.weight1, vs[k], ns != null ? ns[k] : Vector3.zero, ref p, ref n);
                Ajouter(matrices, w.boneIndex2, w.weight2, vs[k], ns != null ? ns[k] : Vector3.zero, ref p, ref n);
                Ajouter(matrices, w.boneIndex3, w.weight3, vs[k], ns != null ? ns[k] : Vector3.zero, ref p, ref n);
                sommets.Add(p);
                normales?.Add(n.normalized);
                indices?.Add(k);
            }
        }

        static void Ajouter(Matrix4x4[] matrices, int b, float w, Vector3 v, Vector3 n, ref Vector3 p, ref Vector3 normale)
        {
            if (w <= 0f || b < 0 || b >= matrices.Length) return;
            p += matrices[b].MultiplyPoint3x4(v) * w;
            normale += matrices[b].MultiplyVector(n) * w;
        }
    }
}
