using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // LES BALLES DU PISTOLET À L'ÉCRAN (2026-11-30) : tant que l'arme est en main, une rangée de petites barrettes en bas à droite, une par
    // balle du chargeur (pleine : blanche ; tirée : à peine visible) ; pendant le rechargement, un trait qui se remplit dessous. Des images,
    // aucun texte (règle du 2026-10-28). Son canvas à lui, créé à la première demande.
    public static class EcranArme
    {
        static Canvas canvas;
        static RectTransform rangee;
        static Image barreRecharge, fondRecharge;
        static readonly List<Image> balles = new List<Image>();
        static readonly Color Pleine = new Color(0.97f, 0.96f, 0.92f, 0.95f), Vide = new Color(1f, 1f, 1f, 0.16f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() { canvas = null; rangee = null; barreRecharge = fondRecharge = null; balles.Clear(); }

        public static void Montrer(int restantes, int chargeur, float partRecharge)
        {
            if (!canvas) Creer();
            if (!canvas) return;
            canvas.enabled = true;
            while (balles.Count < chargeur)
            {
                var b = FabriqueUI.Panneau(rangee, $"Balle{balles.Count + 1}", Pleine);
                b.raycastTarget = false;
                b.gameObject.AddComponent<LayoutElement>().preferredWidth = 7f;
                balles.Add(b);
            }
            for (int i = 0; i < balles.Count; i++)
            {
                balles[i].gameObject.SetActive(i < chargeur);
                balles[i].color = i < restantes ? Pleine : Vide;
            }
            bool recharge = partRecharge > 0f;
            fondRecharge.enabled = barreRecharge.enabled = recharge;
            if (recharge) barreRecharge.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(partRecharge), 1f);
        }

        // Plus haut de tant (un autre écran occupe le même coin : EcranRemorque).
        static float monte;
        public static void Monter(float de)
        {
            monte = de;
            if (!canvas) return;
            FabriqueUI.Placer(rangee, new Vector2(1f, 0f), new Vector2(-150f, 120f + de), new Vector2(110f, 24f));
            FabriqueUI.Placer(fondRecharge.rectTransform, new Vector2(1f, 0f), new Vector2(-150f, 108f + de), new Vector2(110f, 3f));
        }

        public static void Cacher()
        {
            if (canvas) canvas.enabled = false;
        }

        static void Creer()
        {
            balles.Clear();   // (une scène neuve : celles de l'ancienne sont détruites avec son canvas)
            var objet = new GameObject("Balles (canvas)", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvas = objet.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;
            var mise = objet.GetComponent<CanvasScaler>();
            mise.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            mise.referenceResolution = new Vector2(1920f, 1080f);
            mise.matchWidthOrHeight = 0.5f;

            rangee = FabriqueUI.Rect("Balles", objet.transform);
            FabriqueUI.Placer(rangee, new Vector2(1f, 0f), new Vector2(-150f, 120f), new Vector2(110f, 24f));
            var ligne = rangee.gameObject.AddComponent<HorizontalLayoutGroup>();
            ligne.spacing = 5f;
            ligne.childAlignment = TextAnchor.LowerRight;
            ligne.childControlWidth = ligne.childControlHeight = true;
            ligne.childForceExpandWidth = false;
            ligne.childForceExpandHeight = true;

            fondRecharge = FabriqueUI.Panneau(objet.transform, "Recharge", new Color(1f, 1f, 1f, 0.15f));
            fondRecharge.raycastTarget = false;
            FabriqueUI.Placer(fondRecharge.rectTransform, new Vector2(1f, 0f), new Vector2(-150f, 108f), new Vector2(110f, 3f));
            barreRecharge = FabriqueUI.Panneau(fondRecharge.transform, "Rempli", Pleine);
            barreRecharge.raycastTarget = false;
            var r = barreRecharge.rectTransform;
            Monter(monte);
            r.anchorMin = Vector2.zero;
            r.anchorMax = new Vector2(0f, 1f);
            r.offsetMin = r.offsetMax = Vector2.zero;
            fondRecharge.enabled = barreRecharge.enabled = false;
        }
    }
}
