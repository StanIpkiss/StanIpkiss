using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // UNE PHRASE COURTE D'UN PNJ, EN BAS DE L'ÉCRAN (2026-11-30, Benjamin : pendant qu'on les tient en joue, « il faudrait qu'ils dialoguent,
    // un échange » ; choisi : des phrases courtes à l'écran, SANS choix ni souris : le jeu continue). Le nom (or clair) et la phrase
    // (traduite), quelques secondes, puis elle s'efface. Une nouvelle phrase remplace la précédente. Son canvas à lui, créé à la première.
    public static class SousTitre
    {
        static Canvas canvas;
        static CanvasGroup groupe;
        static TMP_Text texte;
        static Suivi suivi;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() { canvas = null; groupe = null; texte = null; suivi = null; }

        // « qui » dit « phrase » (le français : traduite ici), pendant « duree » secondes (0 : selon sa longueur).
        public static void Dire(string qui, string phrase, float duree = 0f)
        {
            if (string.IsNullOrEmpty(phrase)) return;
            // (2026-11-30, « il y a plein de dialogues à l'écran ») : jamais par-dessus une conversation
            if (MenuDialogue.Ouverte) return;
            if (!canvas) Creer();
            string traduite = Langue.T(phrase);
            texte.text = string.IsNullOrEmpty(qui) ? traduite : $"<color=#E8CF8F>{qui}</color>   {traduite}";
            if (duree <= 0f) duree = Mathf.Clamp(1.6f + traduite.Length / 18f, 2f, 5f);
            suivi.fin = Time.unscaledTime + duree;
            groupe.alpha = 1f;
        }

        // Une conversation commence : la phrase en cours disparaît tout de suite.
        public static void Effacer()
        {
            if (groupe) groupe.alpha = 0f;
            if (suivi) suivi.fin = 0f;
        }

        static void Creer()
        {
            var objet = new GameObject("Sous-titres (canvas)", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            canvas = objet.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32;
            var mise = objet.GetComponent<CanvasScaler>();
            mise.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            mise.referenceResolution = new Vector2(1920f, 1080f);
            mise.matchWidthOrHeight = 0.5f;
            groupe = objet.GetComponent<CanvasGroup>();
            groupe.alpha = 0f;
            groupe.blocksRaycasts = groupe.interactable = false;
            texte = FabriqueUI.Texte(objet.transform, "Phrase", "", 26, TextAnchor.MiddleCenter, new Color(0.97f, 0.96f, 0.93f));
            texte.font = StyleRanch.Moyenne;
            texte.richText = true;
            texte.raycastTarget = false;
            FabriqueUI.Placer(texte.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 210f), new Vector2(1100f, 60f));
            FabriqueUI.Contourer(texte, new Color(0f, 0f, 0f, 0.85f));
            suivi = objet.AddComponent<Suivi>();
        }

        // Le fondu de sortie.
        class Suivi : MonoBehaviour
        {
            public float fin;
            void Update()
            {
                if (groupe && Time.unscaledTime > fin) groupe.alpha = Mathf.MoveTowards(groupe.alpha, 0f, Time.unscaledDeltaTime * 3f);
            }
        }
    }
}
