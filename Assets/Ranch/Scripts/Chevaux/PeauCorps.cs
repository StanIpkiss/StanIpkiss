using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La peau du cheval telle qu'elle est posée à cette image (corps du modèle animé, maillage lisible) : pour que ce qui touche le cheval (la crinière)
    // le touche vraiment, là où est la peau. Chaque sommet du corps est placé comme le fait l'animation (une fois par image) ; un point se compare aux
    // triangles proches de lui (choisis une fois, à la pose de départ) : distance signée (négative = dans le corps), point de la peau, normale.
    public class PeauCorps
    {
        readonly SkinnedMeshRenderer peau;
        readonly Vector3[] repos, monde;
        readonly BoneWeight[] poids;
        readonly int[] triangles;
        Matrix4x4[] matrices;
        int image = -1;

        public static PeauCorps De(SkinnedMeshRenderer corps) =>
            corps && corps.sharedMesh && corps.sharedMesh.isReadable ? new PeauCorps(corps) : null;

        PeauCorps(SkinnedMeshRenderer corps)
        {
            peau = corps;
            var m = corps.sharedMesh;
            repos = m.vertices;
            poids = m.boneWeights;
            triangles = m.triangles;
            monde = new Vector3[repos.Length];
            // Les morphologies (blend shapes « Athletique », « Robuste » : MorphologieCheval) : leurs décalages, appliqués quand leurs poids changent.
            if (m.blendShapeCount > 0)
            {
                base_ = (Vector3[])repos.Clone();
                decalages = new Vector3[m.blendShapeCount][];
                poidsFormes = new float[m.blendShapeCount];
                for (int f = 0; f < m.blendShapeCount; f++)
                {
                    decalages[f] = new Vector3[repos.Length];
                    m.GetBlendShapeFrameVertices(f, m.GetBlendShapeFrameCount(f) - 1, decalages[f], null, null);
                }
            }
        }

        readonly Vector3[] base_;
        readonly Vector3[][] decalages;
        readonly float[] poidsFormes;

        // La peau de repos suit les poids des morphologies (recalculée seulement quand ils ont changé).
        void SuivreFormes()
        {
            if (decalages == null) return;
            bool change = false;
            for (int f = 0; f < decalages.Length; f++)
            {
                float w = peau.GetBlendShapeWeight(f) / 100f;
                if (w != poidsFormes[f]) { poidsFormes[f] = w; change = true; }
            }
            if (!change) return;
            for (int i = 0; i < repos.Length; i++)
            {
                Vector3 p = base_[i];
                for (int f = 0; f < decalages.Length; f++)
                    if (poidsFormes[f] != 0f) p += decalages[f][i] * poidsFormes[f];
                repos[i] = p;
            }
        }

        // Les seuls sommets à replacer à chaque image (null : tous).
        int[] utiles;

        // Le corps posé à cette image (une fois par image).
        public void MettreAJour()
        {
            if (image == Time.frameCount) return;
            image = Time.frameCount;
            SuivreFormes();
            MechesPelage.Matrices(peau, peau.sharedMesh.bindposes, ref matrices);
            if (utiles != null)
                foreach (int i in utiles) monde[i] = MechesPelage.Placer(repos[i], poids[i], matrices);
            else
                for (int i = 0; i < repos.Length; i++) monde[i] = MechesPelage.Placer(repos[i], poids[i], matrices);
        }

        // On ne regardera plus que ces triangles (indices comme ceux de Voisins) : seuls leurs sommets sont replacés ensuite (la crinière n'a pas besoin
        // de tout le corps : bien moins de calcul).
        public void Restreindre(IEnumerable<int> lesTriangles)
        {
            image = -1;
            if (lesTriangles == null)
            {
                utiles = null;   // de nouveau tout le corps (avant de rechoisir des voisins)
                return;
            }
            var garde = new HashSet<int>();
            foreach (int t in lesTriangles)
            {
                garde.Add(triangles[t]);
                garde.Add(triangles[t + 1]);
                garde.Add(triangles[t + 2]);
            }
            utiles = new int[garde.Count];
            garde.CopyTo(utiles);
        }

        // Les sommets (monde) de cette image (après MettreAJour) : sert aussi à suivre un autre maillage du cheval (la crinière, au banc d'essai).
        public Vector3[] Sommets
        {
            get
            {
                MettreAJour();
                return monde;
            }
        }

        // Les triangles dont un sommet est à moins de `rayon` (m) de ce point, à cette image : les seuls à regarder ensuite pour lui.
        public int[] Voisins(Vector3 point, float rayon)
        {
            MettreAJour();
            var liste = new List<int>();
            float r2 = rayon * rayon;
            for (int t = 0; t < triangles.Length; t += 3)
                if ((monde[triangles[t]] - point).sqrMagnitude < r2 || (monde[triangles[t + 1]] - point).sqrMagnitude < r2 || (monde[triangles[t + 2]] - point).sqrMagnitude < r2)
                    liste.Add(t);
            return liste.ToArray();
        }

        // Parmi ces triangles, les `combien` dont le centre est le plus près du point (pour ne comparer ensuite qu'eux : bien moins de calcul).
        public int[] Proches(Vector3 p, int[] parmi, int combien)
        {
            MettreAJour();
            if (parmi.Length <= combien) return parmi;
            var cles = new float[parmi.Length];
            var copie = (int[])parmi.Clone();
            for (int i = 0; i < parmi.Length; i++)
            {
                int t = parmi[i];
                cles[i] = ((monde[triangles[t]] + monde[triangles[t + 1]] + monde[triangles[t + 2]]) / 3f - p).sqrMagnitude;
            }
            System.Array.Sort(cles, copie);
            var garde = new int[combien];
            System.Array.Copy(copie, garde, combien);
            return garde;
        }

        // Distance signée du point à la peau parmi ces triangles (négative : dans le corps), le point de la peau le plus proche et la normale (vers l'extérieur).
        // Faux s'il n'y a aucun triangle.
        public bool Distance(Vector3 p, int[] voisins, out float distance, out Vector3 surface, out Vector3 normale)
        {
            MettreAJour();
            distance = float.MaxValue;
            surface = p;
            normale = Vector3.up;
            float meilleur = float.MaxValue;
            // Le signe : de quel côté de la peau est le point (les facettes du corps sont tournées vers l'extérieur). Quand le plus proche est sur une arête
            // ou un sommet (facettes low poly), toutes les facettes qui le touchent comptent : la normale d'une seule se trompait de côté sur une crête.
            Vector3 somme = Vector3.zero;
            foreach (int t in voisins)
            {
                Vector3 a = monde[triangles[t]], b = monde[triangles[t + 1]], c = monde[triangles[t + 2]];
                Vector3 q = PlusProcheTriangle(p, a, b, c);
                float d2 = (p - q).sqrMagnitude;
                if (d2 > meilleur + 1e-8f) continue;
                Vector3 n = Vector3.Cross(b - a, c - a);
                n = n.sqrMagnitude > 1e-14f ? n.normalized : Vector3.zero;
                if (d2 < meilleur - 1e-8f || (q - surface).sqrMagnitude > 1e-8f) somme = n;   // plus proche que tout : on repart de lui
                else somme += n;                                                            // aussi proche, au même point : sa normale compte
                if (d2 < meilleur) { meilleur = d2; surface = q; }
            }
            if (meilleur == float.MaxValue) return false;
            float d = Mathf.Sqrt(meilleur);
            if (somme.sqrMagnitude > 1e-10f) normale = somme.normalized;
            distance = Vector3.Dot(p - surface, normale) < 0f ? -d : d;
            return true;
        }

        // Le point d'un triangle le plus proche de p (Ericson, Real-Time Collision Detection, 5.1.5).
        static Vector3 PlusProcheTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a, ac = c - a, ap = p - a;
            float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f) return a;
            Vector3 bp = p - b;
            float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0f && d4 <= d3) return b;
            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));
            Vector3 cp = p - c;
            float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0f && d5 <= d6) return c;
            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));
            float va = d3 * d6 - d5 * d4;
            if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
            float denom = 1f / (va + vb + vc);
            return a + ab * (vb * denom) + ac * (vc * denom);
        }
    }
}
