using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les sommets d'un maillage animé (SkinnedMeshRenderer) dans leur pose de l'image, en coordonnées du monde, calculés à la main depuis les os : matrice de
    // l'os × pose de liaison × poids. Sert quand BakeMesh trompe : selon les échelles des parents, son résultat est ou n'est pas déjà à l'échelle (le 2026-10-29,
    // sur le cheval de BacASable, le maillage « cuit » de la peau était déjà dans le monde, et la tête cherchée 2,8 fois trop loin : mini-jeu du licol).
    // Comme le rendu (et BakeMesh) : les blend shapes d'abord (morphologies Athlétique / Robuste du cheval, 2026-11-17), puis les os.
    // Attention à l'heure de l'appel : MorphologieCheval repose les poids dans son LateUpdate (l'Animator les remet à 0) ; appelé dans Update, on lit ceux
    // de l'image d'avant, ceux qu'on voit à l'écran.
    public static class PeauAnimee
    {
        // Ce qui ne change pas d'une image à l'autre pour un maillage, lu une seule fois (Mesh.vertices, boneWeights… allouent à chaque lecture).
        // On suppose que les sommets du maillage ne sont pas réécrits en jeu (les copies de PelageModele ne changent que les couleurs et les mèches).
        sealed class Donnees
        {
            public Vector3[] sommets, normales;
            public byte[] osParSommet;
            public int[] debut;           // le premier poids de chaque sommet dans « poids »
            public BoneWeight1[] poids;   // triés du plus fort au plus faible pour chaque sommet (GetAllBoneWeights)
            public Matrix4x4[] liaisons;
            public Forme[] formes;        // une par blend shape, lue la première fois qu'elle a un poids
        }

        // Une blend shape : ses images (frames), chacune avec son poids et ses écarts de sommets et de normales.
        sealed class Forme
        {
            public float[] poidsImages;
            public Vector3[][] ecartsSommets, ecartsNormales;
        }

        // Par maillage. Les maillages détruits sont retirés à chaque nouveau venu. Play rapide : le dictionnaire est vidé à chaque Play.
        static readonly Dictionary<Mesh, Donnees> cache = new Dictionary<Mesh, Donnees>();
        static readonly List<Mesh> morts = new List<Mesh>();
        // Tampons réutilisés (une seule tâche à la fois : le fil principal).
        static Matrix4x4[] matrices = new Matrix4x4[0];
        static Vector3[] tamponSommets = new Vector3[0], tamponNormales = new Vector3[0], tamponTangentes = new Vector3[0];

        // Les sommets (et normales) du monde ; « garder » : seulement ceux dont l'os principal le veut (null : tous). Les indices gardés vont dans « indices ».
        public static void Sommets(SkinnedMeshRenderer rendu, List<Vector3> sommets, List<Vector3> normales, System.Func<Transform, bool> garder = null,
            List<int> indices = null)
        {
            sommets.Clear();
            normales?.Clear();
            indices?.Clear();
            var mesh = rendu ? rendu.sharedMesh : null;
            if (!mesh) return;
            var d = Lire(mesh);
            if (d == null) return;
            var os = rendu.bones;
            int nbOs = Mathf.Min(os.Length, d.liaisons.Length);
            if (nbOs == 0) return;
            int n = d.sommets.Length;
            var vs = d.sommets;
            var ns = normales != null && d.normales.Length == n ? d.normales : null;

            // Les blend shapes, ajoutées aux sommets de repos (comme le GPU avant le skinning).
            bool deforme = false;
            for (int f = 0; f < d.formes.Length; f++)
            {
                float w = rendu.GetBlendShapeWeight(f);
                if (w == 0f) continue;
                if (!deforme)
                {
                    deforme = true;
                    if (tamponSommets.Length < n) tamponSommets = new Vector3[n];
                    System.Array.Copy(d.sommets, tamponSommets, n);
                    vs = tamponSommets;
                    if (ns != null)
                    {
                        if (tamponNormales.Length < n) tamponNormales = new Vector3[n];
                        System.Array.Copy(d.normales, tamponNormales, n);
                        ns = tamponNormales;
                    }
                }
                AjouterForme(LireForme(mesh, d, f), w, n, vs, ns);
            }

            if (matrices.Length < nbOs) matrices = new Matrix4x4[nbOs];
            for (int b = 0; b < nbOs; b++) matrices[b] = os[b] ? os[b].localToWorldMatrix * d.liaisons[b] : Matrix4x4.zero;

            // Autant d'os par sommet que le rendu (réglage du rendu, sinon celui de la qualité) ; les poids gardés sont remis à 1 au total.
            int limite = rendu.quality == SkinQuality.Auto ? (int)QualitySettings.skinWeights : (int)rendu.quality;
            if (limite <= 0) limite = 255;

            for (int k = 0; k < n; k++)
            {
                int debut = d.debut[k], nb = Mathf.Min(d.osParSommet[k], limite);
                if (garder != null)
                {
                    int principal = d.osParSommet[k] > 0 ? d.poids[debut].boneIndex : -1;
                    if (!(principal >= 0 && principal < nbOs && os[principal] && garder(os[principal]))) continue;
                }
                float total = 0f;
                for (int j = 0; j < nb; j++) total += d.poids[debut + j].weight;
                float echelle = nb < d.osParSommet[k] && total > 0f ? 1f / total : 1f;
                Vector3 p = Vector3.zero, normale = Vector3.zero;
                Vector3 v = vs[k], nv = ns != null ? ns[k] : Vector3.zero;
                for (int j = 0; j < nb; j++)
                {
                    var bw = d.poids[debut + j];
                    float w = bw.weight * echelle;
                    if (w <= 0f || bw.boneIndex < 0 || bw.boneIndex >= nbOs) continue;
                    p += matrices[bw.boneIndex].MultiplyPoint3x4(v) * w;
                    if (ns != null) normale += matrices[bw.boneIndex].MultiplyVector(nv) * w;
                }
                sommets.Add(p);
                normales?.Add(normale.normalized);
                indices?.Add(k);
            }
        }

        // Les données du maillage, lues une fois (null : pas de peau).
        static Donnees Lire(Mesh mesh)
        {
            // (null gardé : ce maillage n'a pas de poids d'os, inutile de le relire à chaque appel.)
            if (cache.TryGetValue(mesh, out var d) && (d == null || (d.sommets.Length == mesh.vertexCount && d.formes.Length == mesh.blendShapeCount))) return d;
            if (!mesh.isReadable) return null;

            // Un nouveau venu : on oublie les maillages détruits depuis.
            morts.Clear();
            foreach (var m in cache.Keys) if (!m) morts.Add(m);
            foreach (var m in morts) cache.Remove(m);
            morts.Clear();

            var parSommet = mesh.GetBonesPerVertex();
            var tous = mesh.GetAllBoneWeights();
            d = new Donnees
            {
                sommets = mesh.vertices,
                normales = mesh.normals,
                liaisons = mesh.bindposes,
                osParSommet = parSommet.ToArray(),
                poids = tous.ToArray(),
                formes = new Forme[mesh.blendShapeCount],
            };
            if (d.osParSommet.Length != d.sommets.Length) d = null;   // pas de poids d'os : rien à animer
            else
            {
                d.debut = new int[d.osParSommet.Length];
                int i = 0;
                for (int k = 0; k < d.debut.Length; k++)
                {
                    d.debut[k] = i;
                    i += d.osParSommet[k];
                }
                if (i > d.poids.Length) d = null;
            }
            cache[mesh] = d;
            return d;
        }

        static Forme LireForme(Mesh mesh, Donnees d, int f)
        {
            if (d.formes[f] != null) return d.formes[f];
            int n = d.sommets.Length, c = mesh.GetBlendShapeFrameCount(f);
            var forme = new Forme { poidsImages = new float[c], ecartsSommets = new Vector3[c][], ecartsNormales = new Vector3[c][] };
            if (tamponTangentes.Length != n) tamponTangentes = new Vector3[n];
            for (int k = 0; k < c; k++)
            {
                forme.poidsImages[k] = mesh.GetBlendShapeFrameWeight(f, k);
                forme.ecartsSommets[k] = new Vector3[n];
                forme.ecartsNormales[k] = new Vector3[n];
                mesh.GetBlendShapeFrameVertices(f, k, forme.ecartsSommets[k], forme.ecartsNormales[k], tamponTangentes);
            }
            return d.formes[f] = forme;
        }

        // Ajoute une blend shape de poids « w » comme Unity : une seule image (ou sous la première) : ses écarts × w / son poids ; plusieurs : entre les deux
        // images qui encadrent w, au prorata (au-delà de la dernière, prolongé par les deux dernières).
        static void AjouterForme(Forme forme, float w, int n, Vector3[] vs, Vector3[] ns)
        {
            int c = forme.poidsImages.Length;
            if (c == 0) return;
            int a, b;
            float ta, tb;
            if (c == 1 || w <= forme.poidsImages[0])
            {
                a = b = 0;
                ta = Mathf.Approximately(forme.poidsImages[0], 0f) ? 0f : w / forme.poidsImages[0];
                tb = 0f;
            }
            else
            {
                int k = 1;
                while (k < c - 1 && w > forme.poidsImages[k]) k++;
                a = k - 1;
                b = k;
                float ecart = forme.poidsImages[b] - forme.poidsImages[a];
                tb = Mathf.Approximately(ecart, 0f) ? 1f : (w - forme.poidsImages[a]) / ecart;
                ta = 1f - tb;
            }
            var sa = forme.ecartsSommets[a];
            var sb = forme.ecartsSommets[b];
            for (int i = 0; i < n; i++) vs[i] += sa[i] * ta + sb[i] * tb;
            if (ns == null) return;
            var na = forme.ecartsNormales[a];
            var nb = forme.ecartsNormales[b];
            for (int i = 0; i < n; i++) ns[i] += na[i] * ta + nb[i] * tb;
        }
    }
}
