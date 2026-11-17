using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Ce que le joueur voit du COMBAT (Docs/Combat.md, 2026-11-14) : des images, pas de texte.
    //  - sa VIE : une barre rouge en bas au centre, seulement quand elle n'est pas pleine (elle s'efface une fois remontée) ;
    //  - un COUP pris : le bord de l'écran rougit un instant ;
    //  - K.O. : l'écran s'assombrit, puis s'éclaircit quand il se relève.
    // Créé tout seul (un canvas par-dessus le jeu), comme RepereSprint ; caché avec l'interface.
    public class EcranCombat : MonoBehaviour
    {
        const float LargeurBarre = 300f, HauteurBarre = 10f;

        static EcranCombat instance;
        CanvasGroup groupeBarre;
        RectTransform remplissage;
        Image rouge, noir;
        float finRouge = -1f, alphaBarre;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        public static void Coup()
        {
            Instance.finRouge = Time.unscaledTime + 0.35f;
        }


        public static void Suivre(Vie vie)
        {
            if (!vie) return;
            var e = Instance;
            float part = Mathf.Clamp01(vie.Part);
            // Tout est fini et invisible (vie pleine, barre à 0, ni voile noir ni bord rouge, valeurs finales déjà écrites) : rien à réécrire.
            // Un coup, un K.O. ou une perte de vie relancent tout au prochain appel.
            if (part >= 0.999f && e.alphaBarre <= 0f && e.groupeBarre.alpha <= 0f && !vie.EstKO
                && e.noir.color.a <= 0f && e.rouge.color.a <= 0f && Time.unscaledTime >= e.finRouge) return;
            e.remplissage.sizeDelta = new Vector2(LargeurBarre * part, 0f);
            bool montrer = part < 0.999f;
            e.alphaBarre = Mathf.MoveTowards(e.alphaBarre, montrer ? 1f : 0f, Time.unscaledDeltaTime / 0.4f);
            bool cachee = InterfaceJeu.EstMasquee;
            e.groupeBarre.alpha = cachee ? 0f : e.alphaBarre;
            var n = e.noir.color;
            float voulu = vie.EstKO ? 0.85f : 0f;
            n.a = Mathf.MoveTowards(n.a, voulu, Time.unscaledDeltaTime / (voulu > n.a ? 0.6f : 1.2f));
            e.noir.color = n;
            var r = e.rouge.color;
            r.a = Time.unscaledTime < e.finRouge ? 0.35f * ((e.finRouge - Time.unscaledTime) / 0.35f) : 0f;
            e.rouge.color = r;
        }

        static EcranCombat Instance
        {
            get
            {
                if (instance) return instance;
                var o = new GameObject("Combat (écran)", typeof(Canvas), typeof(CanvasScaler));
                var canvas = o.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 42;
                var scaler = o.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                instance = o.AddComponent<EcranCombat>();
                instance.Construire(o.transform);
                return instance;
            }
        }

        void Construire(Transform racine)
        {
            // le bord rouge (un coup) et le voile noir (K.O.), sur tout l'écran
            rouge = FabriqueUI.Panneau(racine, "Coup", new Color(0.7f, 0f, 0f, 0f));
            FabriqueUI.Etirer(rouge.rectTransform, 0f);
            rouge.raycastTarget = false;
            noir = FabriqueUI.Panneau(racine, "KO", new Color(0f, 0f, 0f, 0f));
            FabriqueUI.Etirer(noir.rectTransform, 0f);
            noir.raycastTarget = false;

            // la barre de vie, en bas au centre
            var bloc = FabriqueUI.Rect("Vie", racine);
            FabriqueUI.Placer(bloc, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(LargeurBarre, HauteurBarre));
            groupeBarre = bloc.gameObject.AddComponent<CanvasGroup>();
            groupeBarre.alpha = 0f;
            groupeBarre.blocksRaycasts = false;
            var fond = FabriqueUI.Panneau(bloc, "Fond", new Color(0f, 0f, 0f, 0.6f));
            FabriqueUI.Etirer(fond.rectTransform, 0f);
            fond.raycastTarget = false;
            var rempli = FabriqueUI.Panneau(fond.transform, "Rempli", new Color(0.8f, 0.15f, 0.12f, 1f));
            rempli.raycastTarget = false;
            remplissage = rempli.rectTransform;
            remplissage.anchorMin = new Vector2(0f, 0f);
            remplissage.anchorMax = new Vector2(0f, 1f);
            remplissage.pivot = new Vector2(0f, 0.5f);
            remplissage.anchoredPosition = Vector2.zero;
        }
    }
}
