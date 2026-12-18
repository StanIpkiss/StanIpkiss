using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ranch
{
    // Un bouton − ou + qu'on peut garder appuyé : il recommence tout seul, de plus en plus vite (le prix du contrat va de 10 en 10).
    [RequireComponent(typeof(Button))]
    public class BoutonMaintenu : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        const float Attente = 0.4f, Debut = 0.12f, Fin = 0.035f;

        public System.Action Action;
        Button bouton;
        bool appuye;
        float depuis, prochain;

        void Awake() => bouton = GetComponent<Button>();
        void OnDisable() => appuye = false;

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || !bouton.interactable) return;
            appuye = true;
            depuis = Time.unscaledTime;
            prochain = depuis + Attente;
            Action?.Invoke();
        }

        public void OnPointerUp(PointerEventData e) => appuye = false;
        public void OnPointerExit(PointerEventData e) => appuye = false;

        void Update()
        {
            if (!appuye || Time.unscaledTime < prochain) return;
            if (!bouton.interactable) { appuye = false; return; }
            prochain = Time.unscaledTime + Mathf.Lerp(Debut, Fin, (Time.unscaledTime - depuis - Attente) / 1.5f);
            Action?.Invoke();
        }
    }
}
