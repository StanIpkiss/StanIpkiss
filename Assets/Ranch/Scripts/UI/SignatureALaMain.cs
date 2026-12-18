using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ranch
{
    // LA SIGNATURE DU JOUEUR (2026-12-17, Benjamin : « laisse le joueur signer ») : il la trace lui-même à la souris, clic gauche appuyé, en
    // autant de traits qu'il veut ; elle reste dans son cadre (MenuContrat).
    [RequireComponent(typeof(CanvasRenderer))]
    public class SignatureALaMain : MaskableGraphic, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler
    {
        const float PasMin = 1.5f, LongueurMin = 60f;   // (un simple clic n'est pas une signature)
        const int PointsMax = 3000;

        readonly List<List<Vector2>> traits = new List<List<Vector2>>();
        float longueur;
        int nombre;

        // Le joueur a-t-il la plume en main ?
        public bool Ouverte { get => raycastTarget; set => raycastTarget = value; }
        public bool Vide => nombre == 0;
        public bool Tracee => longueur >= LongueurMin;

        public void Effacer()
        {
            traits.Clear();
            longueur = 0f;
            nombre = 0;
            SetVerticesDirty();
        }

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;   // l'encre part tout de suite

        public void OnPointerDown(PointerEventData e)
        {
            if (!Ouverte || e.button != PointerEventData.InputButton.Left) return;
            traits.Add(new List<Vector2>());
            Ajouter(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (Ouverte && e.button == PointerEventData.InputButton.Left && traits.Count > 0) Ajouter(e);
        }

        void Ajouter(PointerEventData e)
        {
            if (nombre >= PointsMax || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, e.position, e.pressEventCamera, out var p)) return;
            var r = rectTransform.rect;
            p = new Vector2(Mathf.Clamp(p.x, r.xMin + 2f, r.xMax - 2f), Mathf.Clamp(p.y, r.yMin + 2f, r.yMax - 2f));
            var trait = traits[traits.Count - 1];
            if (trait.Count > 0)
            {
                float d = Vector2.Distance(trait[trait.Count - 1], p);
                if (d < PasMin) return;
                longueur += d;
            }
            trait.Add(p);
            nombre++;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (var t in traits)
            {
                if (t.Count == 1) SignatureDessinee.Segment(vh, t[0] - Vector2.right, t[0] + Vector2.right, color);   // un point
                for (int i = 0; i + 1 < t.Count; i++) SignatureDessinee.Segment(vh, t[i], t[i + 1], color);
            }
        }
    }
}
