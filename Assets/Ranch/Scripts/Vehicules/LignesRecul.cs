using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Les lignes au sol sur l'image de la caméra de recul (CameraRecul) : les deux bords de l'arrière, et en travers 1 m (rouge), 3 m
    // (orange), 6 m (vert). Dessinées sur l'image, en miroir comme elle.
    // (CanvasRenderer obligatoire : sans lui, une erreur à chaque image arrête le dessin de TOUTE l'interface, colonne d'actions comprise)
    [RequireComponent(typeof(CanvasRenderer))]
    public class LignesRecul : MaskableGraphic
    {
        static readonly float[] Distances = { 0.2f, 1f, 3f, 6f };
        static readonly Color[] Couleurs = { new Color(1f, 0.22f, 0.16f, 0.95f), new Color(1f, 0.22f, 0.16f, 0.95f), new Color(1f, 0.65f, 0.15f, 0.95f), new Color(0.3f, 0.9f, 0.35f, 0.95f) };
        const float Epaisseur = 4f;

        readonly List<(Vector2 a, Vector2 b, Color c)> traits = new List<(Vector2, Vector2, Color)>();

        public void Tracer(Camera vue, Transform porteur, Vector3 arriere, float demi)
        {
            traits.Clear();
            var rect = rectTransform.rect;
            bool Point(float cote, float d, out Vector2 p)
            {
                var v = vue.WorldToViewportPoint(porteur.TransformPoint(arriere + new Vector3(cote * demi, 0.03f, -d)));
                p = new Vector2(rect.xMin + (1f - v.x) * rect.width, rect.yMin + v.y * rect.height);
                return v.z > 0.05f;
            }
            for (int i = 1; i < Distances.Length; i++)
            {
                bool gauche = Point(-1f, Distances[i], out var g), droite = Point(1f, Distances[i], out var d);
                if (gauche && droite) traits.Add((g, d, Couleurs[i]));
                if (gauche && Point(-1f, Distances[i - 1], out var g0)) traits.Add((g0, g, Couleurs[i]));
                if (droite && Point(1f, Distances[i - 1], out var d0)) traits.Add((d0, d, Couleurs[i]));
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (var (a, b, c) in traits)
            {
                Vector2 sens = (b - a).normalized, cote = new Vector2(-sens.y, sens.x) * (Epaisseur / 2f);
                int n = vh.currentVertCount;
                vh.AddVert(a - cote, c, Vector4.zero);
                vh.AddVert(a + cote, c, Vector4.zero);
                vh.AddVert(b + cote, c, Vector4.zero);
                vh.AddVert(b - cote, c, Vector4.zero);
                vh.AddTriangle(n, n + 1, n + 2);
                vh.AddTriangle(n, n + 2, n + 3);
            }
        }
    }
}
