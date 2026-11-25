using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Des traits dessinés dans l'interface, par-dessus la vue (2026-11-22, PC du ranch : contours des choses à choisir, trajet d'un employé) :
    // pleins ou en pointillés qui avancent (« décalage » qui grandit avec le temps), chacun sa couleur et son épaisseur, en points de
    // l'interface (pixels du canvas). On les redonne à chaque image : Vider(), puis Ligne(...) / Contour(...), le maillage se refait seul.
    [RequireComponent(typeof(CanvasRenderer))]
    public class TraceurUI : MaskableGraphic
    {
        struct Trait
        {
            public Vector2 a, b;
            public Color couleur;
            public float epaisseur, tiret, vide, decalage;
        }

        readonly List<Trait> traits = new List<Trait>();

        public static TraceurUI Creer(Transform parent, string nom)
        {
            var rect = FabriqueUI.Rect(nom, parent);
            FabriqueUI.Etirer(rect);
            var traceur = rect.gameObject.AddComponent<TraceurUI>();
            traceur.raycastTarget = false;
            return traceur;
        }

        public void Vider()
        {
            if (traits.Count == 0) return;
            traits.Clear();
            SetVerticesDirty();
        }

        // Un segment ; « tiret » 0 : plein. Le pointillé commence à « decalage » le long du segment (en points).
        public void Segment(Vector2 a, Vector2 b, Color couleur, float epaisseur, float tiret = 0f, float vide = 0f, float decalage = 0f)
        {
            traits.Add(new Trait { a = a, b = b, couleur = couleur, epaisseur = epaisseur, tiret = tiret, vide = vide, decalage = decalage });
            SetVerticesDirty();
        }

        // Une suite de points (fermée si « boucle »), le pointillé continu d'un segment à l'autre.
        public void Ligne(IList<Vector2> points, bool boucle, Color couleur, float epaisseur, float tiret = 0f, float vide = 0f, float decalage = 0f)
        {
            if (points == null || points.Count < 2) return;
            float parcouru = decalage;
            int n = boucle ? points.Count : points.Count - 1;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = points[i], b = points[(i + 1) % points.Count];
                Segment(a, b, couleur, epaisseur, tiret, vide, parcouru);
                parcouru += Vector2.Distance(a, b);
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (var t in traits)
            {
                Vector2 d = t.b - t.a;
                float longueur = d.magnitude;
                if (longueur < 0.01f) continue;
                Vector2 sens = d / longueur;
                if (t.tiret <= 0f)
                {
                    Rectangle(vh, t.a, t.b, sens, t.epaisseur, t.couleur);
                    continue;
                }
                // les tirets, calés sur le décalage : ils avancent quand il grandit
                float pas = t.tiret + t.vide;
                float debut = -Mathf.Repeat(t.decalage, pas);
                for (float s = debut; s < longueur; s += pas)
                {
                    float s0 = Mathf.Max(0f, s), s1 = Mathf.Min(longueur, s + t.tiret);
                    if (s1 > s0) Rectangle(vh, t.a + sens * s0, t.a + sens * s1, sens, t.epaisseur, t.couleur);
                }
            }
        }

        static void Rectangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 sens, float epaisseur, Color couleur)
        {
            Vector2 n = new Vector2(-sens.y, sens.x) * (epaisseur * 0.5f);
            // les bouts un peu prolongés : les tirets courts paraissent ronds, les angles se ferment
            Vector2 bout = sens * (epaisseur * 0.35f);
            int i = vh.currentVertCount;
            var v = UIVertex.simpleVert;
            v.color = couleur;
            v.position = a - bout - n; vh.AddVert(v);
            v.position = a - bout + n; vh.AddVert(v);
            v.position = b + bout + n; vh.AddVert(v);
            v.position = b + bout - n; vh.AddVert(v);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
