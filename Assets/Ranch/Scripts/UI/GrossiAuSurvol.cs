using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ranch
{
    // Un bouton Unity qui grossit un peu sous la souris (StyleRanch.Grossir), comme les boutons des commerces. Posé par code
    // (GrossiAuSurvol.Poser), jamais dans une scène. Grisé : il ne bouge pas. 2026-11-21 : page Salariés du PC.
    public class GrossiAuSurvol : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [System.NonSerialized] public Button bouton;
        [System.NonSerialized] public float echelle = 1.02f;
        bool dessus;

        public static void Poser(Button bouton, float echelle = 1.02f)
        {
            if (!bouton || bouton.GetComponent<GrossiAuSurvol>()) return;
            var g = bouton.gameObject.AddComponent<GrossiAuSurvol>();
            g.bouton = bouton;
            g.echelle = echelle;
        }

        public void OnPointerEnter(PointerEventData _) => dessus = true;
        public void OnPointerExit(PointerEventData _) => dessus = false;

        void OnDisable()
        {
            dessus = false;
            transform.localScale = Vector3.one;
        }

        void Update() => StyleRanch.Grossir((RectTransform)transform, dessus && bouton && bouton.IsInteractable(), echelle);
    }
}
