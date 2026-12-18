using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // UNE SIGNATURE À L'ENCRE (2026-12-17, le contrat : MenuContrat) : dessinée d'après le nom (les majuscules et les « l, d, h… » montent, les
    // « g, j, y… » descendent, puis un trait dessous), toujours la même pour le même nom. « Signer » : la plume la trace.
    [RequireComponent(typeof(CanvasRenderer))]
    public class SignatureDessinee : MaskableGraphic
    {
        const float Epaisseur = 2.4f, Duree = 1.1f;

        readonly List<Vector2> points = new List<Vector2>();   // de 0 à 1 dans le cadre (y vers le bas)
        float trace;      // de 0 (rien) à 1 (toute la signature)
        bool signe;

        public bool Finie => trace >= 1f;

        public void Effacer(string nom)
        {
            Calculer(nom);
            signe = false;
            trace = 0f;
            SetVerticesDirty();
        }

        public void Signer(bool toutDeSuite = false)
        {
            signe = true;
            if (toutDeSuite) trace = 1f;
            SetVerticesDirty();
        }

        void Update()
        {
            if (!signe || Finie) return;
            trace = Mathf.Min(1f, trace + Time.unscaledDeltaTime / Duree);
            SetVerticesDirty();
        }

        static float Hauteur(char c) => char.IsUpper(c) ? 1f : "bdfhklt".IndexOf(c) >= 0 ? 0.75f : "gjpqy".IndexOf(c) >= 0 ? -0.5f : c == ' ' ? 0.05f : 0.34f;

        void Calculer(string nom)
        {
            points.Clear();
            int n = Mathf.Max(1, nom.Length);
            const int Pas = 18;
            for (int i = 0; i <= n * Pas; i++)
            {
                float k = i / (float)Pas, t = k / n, th = k * 2f * Mathf.PI;
                float a = Hauteur(nom.Length == 0 ? 'a' : nom[Mathf.Min((int)k, n - 1)]);
                points.Add(new Vector2(0.08f + 0.78f * t + 0.36f / (n + 3) * Mathf.Sin(th) * (Mathf.Abs(a) + 0.3f),
                    0.66f - 0.6f * a * (0.5f - 0.5f * Mathf.Cos(th)) - 0.08f * t));
            }
            // le trait dessous : il revient, puis repart
            var fin = points[points.Count - 1];
            for (int i = 1; i <= 20; i++)
            {
                float t = i / 20f;
                points.Add(new Vector2(Mathf.Lerp(fin.x, 0.12f, t) + 0.12f * Mathf.Sin(t * Mathf.PI), Mathf.Lerp(fin.y, 0.88f, Mathf.Sin(t * Mathf.PI / 2f))));
            }
            for (int i = 1; i <= 12; i++) points.Add(new Vector2(0.12f + 0.84f * i / 12f, 0.88f - 0.14f * i / 12f));
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            int total = points.Count;
            float jusqua = trace * (total - 1);
            if (total < 2 || jusqua <= 0f) return;
            var r = rectTransform.rect;
            Vector2 P(int i) => new Vector2(r.xMin + points[i].x * r.width, r.yMax - points[i].y * r.height);
            for (int i = 0; i < total - 1 && i < jusqua; i++)
            {
                var a = P(i);
                Segment(vh, a, Vector2.Lerp(a, P(i + 1), jusqua - i), color);
            }
        }

        // Un bout de trait d'encre ; chaque bout dépasse un peu : pas de trou dans les virages.
        internal static void Segment(VertexHelper vh, Vector2 a, Vector2 b, Color couleur)
        {
            var d = (b - a).normalized;
            a -= d * (Epaisseur * 0.25f);
            b += d * (Epaisseur * 0.25f);
            var cote = new Vector2(-d.y, d.x) * (Epaisseur * 0.5f);
            int v = vh.currentVertCount;
            vh.AddVert(a + cote, couleur, Vector2.zero);
            vh.AddVert(b + cote, couleur, Vector2.zero);
            vh.AddVert(b - cote, couleur, Vector2.zero);
            vh.AddVert(a - cote, couleur, Vector2.zero);
            vh.AddTriangle(v, v + 1, v + 2);
            vh.AddTriangle(v, v + 2, v + 3);
        }
    }
}
