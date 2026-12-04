using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // La barre de la RENOMMÉE (Docs/Renommee.md ; 2026-11-14, Benjamin : « une interface à l'écran suffit, quelques secondes ; plus tard,
    // ça sera dans le téléphone »). Sous celle du respect des clans (BarreStatutSocial), même style : « Renommée » au-dessus (Merriweather) ;
    // le rail de 0 à 100 se remplit de la gauche jusqu'au curseur, en or ; un trait à chaque palier ; sous le rail, le nom des cinq paliers,
    // celui où il est en or (il grossit un instant quand il en change). Le curseur glisse de l'ancienne valeur à la nouvelle, l'écart au-
    // dessus (+2 en vert, −3 en rouge, cumulé), puis tout s'efface (ReglagesRanch.dureeBarreStatut). Temps réel ; cachée avec l'interface.
    public class BarreRenommee : MonoBehaviour
    {
        const float Largeur = 520f, HauteurRail = 10f, TempsGlisse = 0.9f, TempsApparition = 0.25f, TempsFondu = 0.5f, Y = -235f;
        static readonly Color Vert = new Color(0.45f, 0.95f, 0.45f, 1f), Rouge = new Color(1f, 0.38f, 0.32f, 1f);
        static readonly Color Eteint = new Color(1f, 1f, 1f, 0.45f);

        static BarreRenommee instance;
        CanvasGroup groupe;
        RectTransform remplissage, curseur;
        TextMeshProUGUI ecartTexte;
        TextMeshProUGUI[] noms;
        float depart, arrivee, affichee, debutGlisse, apparue = -10f, fin = -10f, ecartCumule, changePalier = -10f;
        int palierAffiche = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        // Montrée par un dialogue (la négociation d'une embauche, 2026-11-23) : sa valeur, sans écart, visible même si l'interface du
        // joueur est cachée pendant la conversation (pas avec [F1]).
        public static void MontrerPendantUnDialogue(float valeur)
        {
            Montrer(valeur, valeur);
            Instance.forcee = true;
        }

        bool forcee;
        GameObject fondDialogue;
        // Pendant une conversation (2026-11-24, Benjamin : « le placement des interfaces est très mal » : elles tombaient sur le visage du PNJ) :
        // tout en haut de l'écran, la Renommée à gauche et la loyauté (BarreLoyaute) à droite, chacune sur un fond sombre ; seule : au milieu.
        public const float HautDialogue = -45f, EcartDialogue = 300f;
        public static bool PendantUnDialogue => instance && instance.forcee && Time.unscaledTime < instance.fin;

        // Le fond sombre arrondi d'une barre (caché hors conversation).
        public static GameObject FondDialogue(RectTransform bloc)
        {
            var fond = StyleRanch.Arrondi(bloc, "Fond", new Color(0.07f, 0.08f, 0.05f, 0.78f), 1.6f);
            FabriqueUI.Placer(fond.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(Largeur + 60f, 108f));
            fond.gameObject.SetActive(false);
            return fond.gameObject;
        }

        // (2026-12-04) Un gain refusé parce qu'il est AU PLAFOND (ce qu'il possède : PlafondRenommee) : la barre se montre, le curseur ne
        // bouge pas et le cadenas tremble (pas de texte : on voit qu'on bute).
        public static void MontrerBloquee(float valeur)
        {
            Montrer(valeur, valeur);
            Instance.bute = Time.unscaledTime + TempsApparition;
        }

        float bute = -10f;

        public static void Montrer(float avant, float apres)
        {
            var b = Instance;
            b.forcee = false;
            b.bute = -10f;
            float t = Time.unscaledTime;
            bool visible = t < b.fin;
            b.depart = visible ? b.affichee : avant;
            b.ecartCumule = visible ? b.ecartCumule + (apres - avant) : apres - avant;
            b.arrivee = apres;
            b.debutGlisse = t + (visible ? 0f : TempsApparition);
            if (!visible) b.apparue = t;
            float duree = ReglagesRanch.Charges ? ReglagesRanch.Charges.dureeBarreStatut : 3.5f;
            b.fin = t + Mathf.Max(duree, TempsApparition + TempsGlisse + 0.5f);
            bool ecart = !Mathf.Approximately(b.ecartCumule, 0f);
            b.ecartTexte.text = ecart
                ? (b.ecartCumule > 0f ? "+" : "") + b.ecartCumule.ToString(Mathf.Approximately(b.ecartCumule, Mathf.Round(b.ecartCumule)) ? "0" : "0.0")
                : "";
            b.ecartTexte.color = b.ecartCumule >= 0f ? Vert : Rouge;
            if (!visible) b.palierAffiche = Renommee.PalierDe(b.depart);
            b.PlacerTraits();
        }

        static BarreRenommee Instance
        {
            get
            {
                if (instance) return instance;
                var o = new GameObject("Renommée", typeof(Canvas), typeof(CanvasScaler));
                var canvas = o.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 44;
                var scaler = o.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                instance = o.AddComponent<BarreRenommee>();
                instance.Construire(o.transform);
                return instance;
            }
        }

        RectTransform bloc, rail, zoneBloquee, cadenas;
        RectTransform[] traits;

        // Un cadenas dessiné (l'anse : deux montants et un haut ; le corps : un carré arrondi), centré sur son parent, de ce côté.
        public static RectTransform Cadenas(Transform parent, float cote, Color couleur)
        {
            var r = FabriqueUI.Rect("Cadenas", parent);
            r.sizeDelta = new Vector2(cote, cote);
            float e = Mathf.Max(2f, cote * 0.14f);
            void Morceau(Vector2 centre, Vector2 taille, bool arrondi)
            {
                var i = FabriqueUI.Panneau(r, "Morceau", couleur);
                if (arrondi) i.sprite = StyleRanch.Relief(taille.x, taille.y, taille.y * 0.25f, Color.white, Color.white, Color.white, 0f);
                FabriqueUI.Placer(i.rectTransform, new Vector2(0.5f, 0.5f), centre, taille);
            }
            Morceau(new Vector2(-cote * 0.22f, cote * 0.18f), new Vector2(e, cote * 0.36f), false);
            Morceau(new Vector2(cote * 0.22f, cote * 0.18f), new Vector2(e, cote * 0.36f), false);
            Morceau(new Vector2(0f, cote * 0.36f - e * 0.5f + cote * 0.02f), new Vector2(cote * 0.44f + e, e), false);
            Morceau(new Vector2(0f, -cote * 0.17f), new Vector2(cote * 0.78f, cote * 0.56f), true);
            return r;
        }

        void Construire(Transform racine)
        {
            bloc = FabriqueUI.Rect("Barre", racine);
            FabriqueUI.Placer(bloc, new Vector2(0.5f, 1f), new Vector2(0f, Y), new Vector2(Largeur, 70f));
            groupe = bloc.gameObject.AddComponent<CanvasGroup>();
            groupe.alpha = 0f;
            groupe.blocksRaycasts = false;

            fondDialogue = FondDialogue(bloc);
            var titre = FabriqueUI.Texte(bloc, "Titre", Langue.T("Renommée"), 22, TextAnchor.MiddleCenter, StyleRanch.Or);
            titre.font = StyleRanch.Titre;
            FabriqueUI.Placer(titre.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(Largeur, 30f));
            titre.textWrappingMode = TextWrappingModes.NoWrap;
            FabriqueUI.Contourer(titre, new Color(0f, 0f, 0f, 0.85f));

            var fond = FabriqueUI.Panneau(bloc, "Rail", new Color(0f, 0f, 0f, 0.6f));
            rail = fond.rectTransform;
            FabriqueUI.Placer(rail, new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(Largeur, HauteurRail));
            var bord = fond.gameObject.AddComponent<Outline>();
            bord.effectColor = new Color(0f, 0f, 0f, 0.5f);
            var rempli = FabriqueUI.Panneau(rail, "Rempli", StyleRanch.Or);
            remplissage = rempli.rectTransform;
            remplissage.anchorMin = new Vector2(0f, 0f);
            remplissage.anchorMax = new Vector2(0f, 1f);
            remplissage.pivot = new Vector2(0f, 0.5f);
            remplissage.anchoredPosition = Vector2.zero;

            // un trait à chaque palier (placés d'après les seuils des réglages)
            traits = new RectTransform[Renommee.Paliers.Length - 1];
            for (int i = 0; i < traits.Length; i++)
            {
                var trait = FabriqueUI.Panneau(rail, "Palier", StyleRanch.Creme);
                traits[i] = trait.rectTransform;
                traits[i].anchorMin = traits[i].anchorMax = new Vector2(0f, 0.5f);
                traits[i].sizeDelta = new Vector2(2f, HauteurRail + 6f);
            }

            // (2026-12-04) le PLAFOND : au-delà, le rail est grisé ; un cadenas à la limite
            var bloquee = FabriqueUI.Panneau(rail, "AuDelaDuPlafond", new Color(0.55f, 0.55f, 0.55f, 0.55f));
            zoneBloquee = bloquee.rectTransform;
            zoneBloquee.anchorMax = Vector2.one;
            zoneBloquee.offsetMin = zoneBloquee.offsetMax = Vector2.zero;
            cadenas = Cadenas(rail, 22f, StyleRanch.CremeClair);
            cadenas.anchorMin = cadenas.anchorMax = new Vector2(0f, 0.5f);
            cadenas.pivot = new Vector2(0.5f, 0f);

            // le curseur : un losange crème cerclé de brun (comme celui du respect)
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

            // le nom des paliers sous le rail, chacun au milieu de sa part
            noms = new TextMeshProUGUI[Renommee.Paliers.Length];
            for (int i = 0; i < noms.Length; i++)
            {
                var t = FabriqueUI.Texte(bloc, "Palier", Langue.T(Renommee.Paliers[i]), 15, TextAnchor.UpperCenter, Eteint);
                t.font = StyleRanch.Courante;
                t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                t.rectTransform.pivot = new Vector2(0.5f, 1f);
                t.rectTransform.sizeDelta = new Vector2(130f, 22f);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                FabriqueUI.Contourer(t, new Color(0f, 0f, 0f, 0.8f));
                noms[i] = t;
            }
            PlacerTraits();
        }

        // Les traits et les noms des paliers, d'après les seuils du moment (réglables).
        void PlacerTraits()
        {
            float precedent = Renommee.Minimum;
            for (int i = 0; i < noms.Length; i++)
            {
                float seuil = i < traits.Length ? Seuil(i) : Renommee.Maximum;
                if (i < traits.Length) traits[i].anchoredPosition = new Vector2(X(seuil), 0f);
                noms[i].rectTransform.anchoredPosition = new Vector2(X((precedent + seuil) / 2f), -14f);
                precedent = seuil;
            }
            // le plafond du moment (rien au-delà de 100)
            float plafond = PlafondRenommee.Valeur;
            bool limite = plafond < Renommee.Maximum - 0.01f;
            zoneBloquee.gameObject.SetActive(limite);
            cadenas.gameObject.SetActive(limite);
            if (!limite) return;
            zoneBloquee.anchorMin = new Vector2(Mathf.Clamp01(X(plafond) / Largeur), 0f);
            cadenas.anchoredPosition = new Vector2(X(plafond), HauteurRail * 0.5f + 3f);
        }

        static float Seuil(int i)
        {
            var r = ReglagesRanch.Charges;
            var s = r && r.seuilsRenommee != null && i < r.seuilsRenommee.Length ? r.seuilsRenommee[i] : 20f * (i + 1);
            return Mathf.Clamp(s, Renommee.Minimum, Renommee.Maximum);
        }

        static float X(float v) => Largeur * (v - Renommee.Minimum) / (Renommee.Maximum - Renommee.Minimum);

        void Update()
        {
            float t = Time.unscaledTime;
            // Affichage fini et invisible (l'alpha 0 a déjà été écrit) : rien à mettre à jour ; Montrer() relance tout (fin repart dans le futur).
            if (t >= fin && groupe.alpha <= 0f) return;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - debutGlisse) / TempsGlisse));
            affichee = Mathf.Lerp(depart, arrivee, k);
            float x = X(affichee);
            remplissage.sizeDelta = new Vector2(x, 0f);
            curseur.anchoredPosition = new Vector2(x, 0f);
            // au plafond : le cadenas tremble et grossit un instant
            if (cadenas.gameObject.activeSelf)
            {
                float b = Mathf.Clamp01((t - bute) / 0.6f);
                bool tremble = t >= bute && b < 1f;
                cadenas.localRotation = Quaternion.Euler(0f, 0f, tremble ? Mathf.Sin(b * Mathf.PI * 6f) * 14f * (1f - b) : 0f);
                cadenas.localScale = Vector3.one * (tremble ? 1f + 0.35f * Mathf.Sin(b * Mathf.PI) : 1f);
            }

            // le palier où il est : en or ; il grossit un instant quand il change
            int palier = Renommee.PalierDe(affichee);
            if (palier != palierAffiche)
            {
                if (palierAffiche >= 0) changePalier = t;
                palierAffiche = palier;
            }
            float pop = 1f + 0.35f * Mathf.Sin(Mathf.Clamp01((t - changePalier) / 0.6f) * Mathf.PI);
            for (int i = 0; i < noms.Length; i++)
            {
                bool ici = i == palierAffiche;
                noms[i].color = ici ? StyleRanch.Or : Eteint;
                noms[i].fontStyle = ici ? FontStyles.Bold : FontStyles.Normal;
                noms[i].rectTransform.localScale = Vector3.one * (ici ? pop : 1f);
            }

            float alpha = Mathf.Clamp01((t - apparue) / TempsApparition) * Mathf.Clamp01((fin - t) / TempsFondu);
            // montrée par un dialogue : elle reste tant que la conversation est ouverte (2026-11-23, Benjamin : « laisse l'UI renommée au
            // moment de la négo »), puis s'efface
            if (forcee && MenuDialogue.Ouverte) fin = Mathf.Max(fin, t + TempsFondu + 0.2f);
            bloc.anchoredPosition = forcee ? new Vector2(BarreLoyaute.PendantUnDialogue ? -EcartDialogue : 0f, HautDialogue) : new Vector2(0f, Y);
            if (fondDialogue.activeSelf != forcee) fondDialogue.SetActive(forcee);
            bool cachee = (InterfaceJeu.EstMasquee && !forcee) || (ReglagesRanch.Charges && ReglagesRanch.Charges.masquerInterface);
            groupe.alpha = cachee ? 0f : alpha;
        }
    }
}
