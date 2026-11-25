using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // La barre de LOYAUTÉ d'un employé (2026-11-23, Benjamin : « faut plus de feedback, là on ne voit pas sa loyauté »), sur le modèle de
    // la barre de Renommée : « Loyauté de Earl », un rail de 0 à 100 rempli jusqu'au curseur (rouge s'il peut démissionner, orange s'il peut
    // râler, vert sinon, or quand elle est verrouillée), trois repères aux seuils des réglages (démission 25, râle 50, verrou 80), et l'écart
    // (« −15 », « +5 ») au-dessus du curseur pendant qu'il glisse de l'ancienne valeur à la nouvelle. Elle apparaît :
    //  - quand sa loyauté change (prime, journée pas payée, essai) ;
    //  - à l'embauche (sa loyauté de départ ; après une négociation, la baisse depuis son trait) ;
    //  - quand le joueur parle à un employé.
    // Montrée par un dialogue, elle reste tant que la conversation est ouverte (l'interface du joueur est alors cachée). Créée toute seule.
    public class BarreLoyaute : MonoBehaviour
    {
        const float Largeur = 520f, HauteurRail = 10f, TempsGlisse = 0.9f, TempsApparition = 0.25f, TempsFondu = 0.5f, Y = -340f;
        static readonly Color Vert = new Color(0.45f, 0.95f, 0.45f, 1f), Rouge = new Color(1f, 0.38f, 0.32f, 1f);
        static readonly Color RempliRouge = new Color(0.85f, 0.3f, 0.22f), RempliOrange = new Color(0.9f, 0.58f, 0.18f), RempliVert = new Color(0.4f, 0.72f, 0.3f);

        static BarreLoyaute instance;
        CanvasGroup groupe;
        RectTransform remplissage, curseur;
        Image rempliImage;
        TextMeshProUGUI titre, ecartTexte;
        readonly RectTransform[] traits = new RectTransform[3];
        readonly TextMeshProUGUI[] noms = new TextMeshProUGUI[3];
        float depart, arrivee, affichee, debutGlisse, apparue = -10f, fin = -10f, ecartCumule;
        bool verrouillee, forcee;
        RectTransform bloc;
        GameObject fondDialogue;
        // Montrée par une conversation en ce moment (BarreRenommee se met alors à côté).
        public static bool PendantUnDialogue => instance && instance.forcee && Time.unscaledTime < instance.fin;
        Employe employeAffiche;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        // Sa loyauté passe de « avant » à « apres ». « pendantUnDialogue » : elle reste tant que la conversation est ouverte.
        public static void Montrer(Employe e, float avant, float apres, bool pendantUnDialogue = false)
        {
            if (!e) return;
            var b = Instance;
            float t = Time.unscaledTime;
            bool visible = t < b.fin && b.employeAffiche == e;
            b.depart = visible ? b.affichee : avant;
            b.ecartCumule = visible ? b.ecartCumule + (apres - avant) : apres - avant;
            b.arrivee = apres;
            b.debutGlisse = t + (visible ? 0f : TempsApparition);
            if (!visible) b.apparue = t;
            float duree = ReglagesRanch.Charges ? ReglagesRanch.Charges.dureeBarreStatut : 3.5f;
            b.fin = t + Mathf.Max(duree, TempsApparition + TempsGlisse + 0.5f);
            b.employeAffiche = e;
            b.verrouillee = e.LoyauteVerrouillee;
            b.forcee = pendantUnDialogue || (visible && b.forcee);
            b.pointsEcrits = -1;   // le titre (avec ses points) se réécrit
            bool ecart = Mathf.Abs(b.ecartCumule) >= 0.5f;
            b.ecartTexte.text = ecart ? (b.ecartCumule > 0f ? "+" : "") + b.ecartCumule.ToString("0") : "";
            b.ecartTexte.color = b.ecartCumule >= 0f ? Vert : Rouge;
            b.PlacerTraits();
        }

        // Le titre : « Loyauté de Dale  50 / 100 » ; les points suivent le curseur pendant qu'il glisse (réécrit seulement s'ils changent).
        int pointsEcrits = -1;

        void EcrireTitre()
        {
            int points = Mathf.RoundToInt(affichee);
            if (points == pointsEcrits || !employeAffiche) return;
            pointsEcrits = points;
            titre.text = Langue.T($"Loyauté de {employeAffiche.Nom}") + $"  <color=#F0C56B>{points} / 100</color>" +
                         (verrouillee ? "  <size=16>" + Langue.T("loyal") + "</size>" : "");
        }

        static BarreLoyaute Instance
        {
            get
            {
                if (instance) return instance;
                var o = new GameObject("Loyauté", typeof(Canvas), typeof(CanvasScaler));
                var canvas = o.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 44;
                var scaler = o.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                instance = o.AddComponent<BarreLoyaute>();
                instance.Construire(o.transform);
                return instance;
            }
        }

        void Construire(Transform racine)
        {
            bloc = FabriqueUI.Rect("Barre", racine);
            FabriqueUI.Placer(bloc, new Vector2(0.5f, 1f), new Vector2(0f, Y), new Vector2(Largeur, 70f));
            groupe = bloc.gameObject.AddComponent<CanvasGroup>();
            groupe.alpha = 0f;
            groupe.blocksRaycasts = false;

            fondDialogue = BarreRenommee.FondDialogue(bloc);
            titre = FabriqueUI.Texte(bloc, "Titre", "", 22, TextAnchor.MiddleCenter, StyleRanch.Creme);
            titre.font = StyleRanch.Titre;
            FabriqueUI.Placer(titre.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(Largeur, 30f));
            titre.textWrappingMode = TextWrappingModes.NoWrap;
            FabriqueUI.Contourer(titre, new Color(0f, 0f, 0f, 0.85f));

            var fond = FabriqueUI.Panneau(bloc, "Rail", new Color(0f, 0f, 0f, 0.6f));
            var rail = fond.rectTransform;
            FabriqueUI.Placer(rail, new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(Largeur, HauteurRail));
            fond.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.5f);
            rempliImage = FabriqueUI.Panneau(rail, "Rempli", RempliVert);
            remplissage = rempliImage.rectTransform;
            remplissage.anchorMin = new Vector2(0f, 0f);
            remplissage.anchorMax = new Vector2(0f, 1f);
            remplissage.pivot = new Vector2(0f, 0.5f);
            remplissage.anchoredPosition = Vector2.zero;

            // les trois repères : démission possible, râle, verrou
            // (« Verrou » → « Loyal » : 2026-11-23, Benjamin : « faut marquer loyal » ; à partir de là, elle ne baisse plus)
            string[] mots = { "Démission", "Râle", "Loyal" };
            for (int i = 0; i < 3; i++)
            {
                var trait = FabriqueUI.Panneau(rail, "Seuil", StyleRanch.Creme);
                traits[i] = trait.rectTransform;
                traits[i].anchorMin = traits[i].anchorMax = new Vector2(0f, 0.5f);
                traits[i].sizeDelta = new Vector2(2f, HauteurRail + 6f);
                var t = FabriqueUI.Texte(bloc, "Nom", Langue.T(mots[i]), 15, TextAnchor.UpperCenter, new Color(1f, 1f, 1f, 0.75f));
                t.font = StyleRanch.Courante;
                t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                t.rectTransform.pivot = new Vector2(0.5f, 1f);
                t.rectTransform.sizeDelta = new Vector2(120f, 22f);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                FabriqueUI.Contourer(t, new Color(0f, 0f, 0f, 0.8f));
                noms[i] = t;
            }

            curseur = FabriqueUI.Rect("Curseur", rail);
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
            PlacerTraits();
        }

        // Les repères d'après les seuils des réglages.
        void PlacerTraits()
        {
            var r = ReglagesRanch.Charges;
            float[] seuils = { r ? r.seuilDemissionPossible : 25f, r ? r.seuilRaleLoyaute : 50f, r ? r.seuilVerrouLoyaute : 80f };
            for (int i = 0; i < 3; i++)
            {
                traits[i].anchoredPosition = new Vector2(X(seuils[i]), 0f);
                noms[i].rectTransform.anchoredPosition = new Vector2(X(seuils[i]), -14f);
            }
        }

        static float X(float v) => Largeur * Mathf.Clamp01(v / 100f);

        void Update()
        {
            float t = Time.unscaledTime;
            if (t >= fin && groupe.alpha <= 0f) return;
            // montrée par un dialogue : elle reste tant que la conversation est ouverte
            if (forcee && MenuDialogue.Ouverte) fin = Mathf.Max(fin, t + TempsFondu + 0.2f);
            // pendant une conversation : tout en haut, à droite de la Renommée si elle est là aussi (sinon au milieu), sur un fond sombre
            bloc.anchoredPosition = forcee ? new Vector2(BarreRenommee.PendantUnDialogue ? BarreRenommee.EcartDialogue : 0f, BarreRenommee.HautDialogue) : new Vector2(0f, Y);
            if (fondDialogue.activeSelf != forcee) fondDialogue.SetActive(forcee);
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - debutGlisse) / TempsGlisse));
            affichee = Mathf.Lerp(depart, arrivee, k);
            EcrireTitre();
            float x = X(affichee);
            remplissage.sizeDelta = new Vector2(x, 0f);
            curseur.anchoredPosition = new Vector2(x, 0f);
            var r = ReglagesRanch.Charges;
            rempliImage.color = verrouillee ? StyleRanch.Or
                : affichee <= (r ? r.seuilDemissionPossible : 25f) ? RempliRouge
                : affichee <= (r ? r.seuilRaleLoyaute : 50f) ? RempliOrange : RempliVert;

            float alpha = Mathf.Clamp01((t - apparue) / TempsApparition) * Mathf.Clamp01((fin - t) / TempsFondu);
            bool cachee = (InterfaceJeu.EstMasquee && !forcee) || (r && r.masquerInterface);
            groupe.alpha = cachee ? 0f : alpha;
        }
    }
}
