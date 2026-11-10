using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // La barre du STATUT SOCIAL (2026-11-10, choix de Benjamin : seulement quand il change). En haut, sous la boussole : « Inconnu »
    // à gauche, « Extrêmement connu » à droite, la barre remplie jusqu'au curseur ; le curseur glisse de l'ancienne valeur à la
    // nouvelle, l'écart (+0,5 en vert, -3 en rouge) au-dessus de lui ; puis tout s'efface (ReglagesRanch.dureeBarreStatut).
    // Un nouveau changement pendant qu'elle est là : le curseur repart d'où il est. Temps réel (marche aussi dans un menu en pause).
    // Créée toute seule au premier changement (un canvas par-dessus le jeu) ; cachée avec l'interface ([F1], InterfaceJeu.Masquer).
    public class BarreStatutSocial : MonoBehaviour
    {
        const float Largeur = 520f, HauteurRail = 10f, TempsGlisse = 0.9f, TempsApparition = 0.25f, TempsFondu = 0.5f;
        static readonly Color Vert = new Color(0.45f, 0.95f, 0.45f, 1f), Rouge = new Color(1f, 0.38f, 0.32f, 1f);

        static BarreStatutSocial instance;
        CanvasGroup groupe;
        RectTransform remplissage, curseur;
        TextMeshProUGUI ecartTexte;
        float depart, arrivee, affichee, debutGlisse, apparue = -10f, fin = -10f, ecartCumule;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        public static void Montrer(float avant, float apres)
        {
            var b = Instance;
            float t = Time.unscaledTime;
            bool visible = t < b.fin;
            b.depart = visible ? b.affichee : avant;
            b.ecartCumule = visible ? b.ecartCumule + (apres - avant) : apres - avant;
            b.arrivee = apres;
            b.debutGlisse = t + (visible ? 0f : TempsApparition);
            if (!visible) b.apparue = t;
            float duree = ReglagesRanch.Charges ? ReglagesRanch.Charges.dureeBarreStatut : 3.5f;
            b.fin = t + Mathf.Max(duree, TempsApparition + TempsGlisse + 0.5f);
            b.ecartTexte.text = (b.ecartCumule > 0f ? "+" : "") + b.ecartCumule.ToString(Mathf.Approximately(b.ecartCumule, Mathf.Round(b.ecartCumule)) ? "0" : "0.0");
            b.ecartTexte.color = b.ecartCumule >= 0f ? Vert : Rouge;
        }

        static BarreStatutSocial Instance
        {
            get
            {
                if (instance) return instance;
                var o = new GameObject("Statut social", typeof(Canvas), typeof(CanvasScaler));
                var canvas = o.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 44;
                var scaler = o.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                instance = o.AddComponent<BarreStatutSocial>();
                instance.Construire(o.transform);
                return instance;
            }
        }

        void Construire(Transform racine)
        {
            var bloc = FabriqueUI.Rect("Barre", racine);
            FabriqueUI.Placer(bloc, new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(Largeur, 70f));
            groupe = bloc.gameObject.AddComponent<CanvasGroup>();
            groupe.alpha = 0f;
            groupe.blocksRaycasts = false;

            // le rail : fond sombre, rempli d'or jusqu'au curseur
            var rail = FabriqueUI.Panneau(bloc, "Rail", new Color(0f, 0f, 0f, 0.6f));
            FabriqueUI.Placer(rail.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(Largeur, HauteurRail));
            var bord = rail.gameObject.AddComponent<Outline>();
            bord.effectColor = new Color(0f, 0f, 0f, 0.5f);
            var rempli = FabriqueUI.Panneau(rail.transform, "Rempli", StyleRanch.Or);
            remplissage = rempli.rectTransform;
            remplissage.anchorMin = new Vector2(0f, 0f);
            remplissage.anchorMax = new Vector2(0f, 1f);
            remplissage.pivot = new Vector2(0f, 0.5f);
            remplissage.anchoredPosition = Vector2.zero;

            // le curseur : un losange crème cerclé de brun, au-dessus du rail
            curseur = FabriqueUI.Rect("Curseur", rail.transform);
            curseur.anchorMin = curseur.anchorMax = new Vector2(0f, 0.5f);
            curseur.sizeDelta = new Vector2(18f, 18f);
            var contour = FabriqueUI.Panneau(curseur, "Contour", StyleRanch.BrunFonce);
            FabriqueUI.Etirer(contour.rectTransform, 0f);
            contour.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var losange = FabriqueUI.Panneau(contour.transform, "Losange", StyleRanch.CremeClair);
            FabriqueUI.Etirer(losange.rectTransform, 3f);

            ecartTexte = FabriqueUI.Texte(curseur, "Ecart", "", 20, TextAnchor.MiddleCenter, Vert);
            FabriqueUI.Placer(ecartTexte.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 24f), new Vector2(90f, 26f));
            ecartTexte.font = StyleRanch.Grasse;
            FabriqueUI.Contourer(ecartTexte, new Color(0f, 0f, 0f, 0.8f));

            Bout(bloc, Langue.T("Inconnu"), 0f, TextAnchor.LowerLeft);
            Bout(bloc, Langue.T("Extrêmement connu"), 1f, TextAnchor.LowerRight);
        }

        static void Bout(RectTransform bloc, string texte, float x, TextAnchor alignement)
        {
            var t = FabriqueUI.Texte(bloc, "Bout", texte, 17, alignement, StyleRanch.Creme);
            t.font = StyleRanch.Courante;
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(x, 0.5f);
            t.rectTransform.pivot = new Vector2(x, 1f);
            t.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            t.rectTransform.sizeDelta = new Vector2(240f, 24f);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            FabriqueUI.Contourer(t, new Color(0f, 0f, 0f, 0.8f));
        }

        void Update()
        {
            float t = Time.unscaledTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - debutGlisse) / TempsGlisse));
            affichee = Mathf.Lerp(depart, arrivee, k);
            float x = Largeur * affichee / StatutSocial.Maximum;
            remplissage.sizeDelta = new Vector2(x, 0f);
            curseur.anchoredPosition = new Vector2(x, 0f);

            float alpha = Mathf.Clamp01((t - apparue) / TempsApparition) * Mathf.Clamp01((fin - t) / TempsFondu);
            bool cachee = InterfaceJeu.EstMasquee || (ReglagesRanch.Charges && ReglagesRanch.Charges.masquerInterface);
            groupe.alpha = cachee ? 0f : alpha;
        }
    }
}
