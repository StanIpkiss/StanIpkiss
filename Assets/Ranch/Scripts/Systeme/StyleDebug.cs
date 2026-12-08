#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

namespace Ranch
{
    // L'APPARENCE DU DEBUG [F8] (2026-12-08, Benjamin : « c'est la même chose, améliore le design ») : le gris d'Unity par défaut remplacé
    // par les couleurs et les polices du jeu (StyleRanch : crème, brun, or ; Source Sans 3, Merriweather pour le titre). Fond brun sombre,
    // onglets plats (celui ouvert en or), une carte par section, boutons plats qui s'éclairent au survol. Construit une fois, au premier
    // dessin (une copie du skin d'Unity, modifiée) ; tous les onglets en profitent, même ceux dessinés par d'autres scripts.
    static class StyleDebug
    {
        public static readonly Color Fond = new Color(0.11f, 0.085f, 0.065f, 0.97f);
        public static readonly Color Carte = new Color(0.18f, 0.135f, 0.1f, 1f);
        public static readonly Color EnTete = new Color(0.25f, 0.18f, 0.125f, 1f);
        public static readonly Color Bouton = new Color(0.34f, 0.24f, 0.165f, 1f);
        public static readonly Color BoutonSurvol = new Color(0.46f, 0.32f, 0.21f, 1f);
        public static readonly Color Texte = StyleRanch.Creme;
        public static readonly Color TexteDoux = new Color(0.74f, 0.66f, 0.56f);
        public static readonly Color VertTexte = new Color(0.58f, 0.86f, 0.46f);
        public static readonly Color RougeTexte = new Color(0.96f, 0.52f, 0.44f);

        static GUISkin skin;
        public static GUIStyle Titre, Onglet, SousOnglet, Section, CarteStyle, Vert, Rouge, Badge, Doux, Fermer;

        public static GUISkin Skin
        {
            get
            {
                if (!skin) Construire();
                return skin;
            }
        }

        static Font Police(string nom) => Resources.Load<Font>("Polices/" + nom);

        static Texture2D Uni(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        // Un bouton plat : son fond au repos, au survol, appuyé, et une fois choisi (onglet ouvert).
        static GUIStyle Plat(GUIStyle s, Color fond, Color survol, Color choisi, Color texte, Color texteChoisi)
        {
            Texture2D f = Uni(fond), sv = Uni(survol), ch = Uni(choisi);
            s.border = new RectOffset(0, 0, 0, 0);
            s.normal.background = f; s.normal.textColor = texte;
            s.hover.background = sv; s.hover.textColor = texte;
            s.active.background = ch; s.active.textColor = texteChoisi;
            s.focused.background = f; s.focused.textColor = texte;
            s.onNormal.background = ch; s.onNormal.textColor = texteChoisi;
            s.onHover.background = ch; s.onHover.textColor = texteChoisi;
            s.onActive.background = ch; s.onActive.textColor = texteChoisi;
            s.onFocused.background = ch; s.onFocused.textColor = texteChoisi;
            return s;
        }

        static void Construire()
        {
            skin = Object.Instantiate(GUI.skin);
            skin.hideFlags = HideFlags.HideAndDontSave;
            Font courante = Police("SourceSans3-Regular"), grasse = Police("SourceSans3-Bold"), titre = Police("Merriweather-Bold");
            skin.font = courante;

            skin.window = new GUIStyle(skin.window) { padding = new RectOffset(14, 14, 10, 12), border = new RectOffset(0, 0, 0, 0), contentOffset = Vector2.zero };
            skin.window.normal.background = skin.window.onNormal.background = Uni(Fond);

            skin.label = new GUIStyle(skin.label) { font = courante, fontSize = 14, wordWrap = true, richText = true, padding = new RectOffset(2, 2, 2, 2) };
            skin.label.normal.textColor = Texte;

            skin.button = Plat(new GUIStyle(skin.button)
            {
                font = grasse, fontSize = 13, alignment = TextAnchor.MiddleCenter, wordWrap = false,
                padding = new RectOffset(10, 10, 5, 5), margin = new RectOffset(3, 3, 3, 3)
            }, Bouton, BoutonSurvol, StyleRanch.Or, Texte, StyleRanch.Encre);

            skin.toggle = new GUIStyle(skin.toggle) { font = courante, fontSize = 14 };
            skin.toggle.normal.textColor = skin.toggle.hover.textColor = skin.toggle.onNormal.textColor = skin.toggle.onHover.textColor = Texte;

            skin.textField = new GUIStyle(skin.textField) { font = courante, fontSize = 14, padding = new RectOffset(6, 6, 4, 4), border = new RectOffset(0, 0, 0, 0) };
            skin.textField.normal.background = skin.textField.hover.background = Uni(Carte);
            skin.textField.focused.background = skin.textField.onFocused.background = Uni(EnTete);
            skin.textField.normal.textColor = skin.textField.hover.textColor = skin.textField.focused.textColor = Texte;

            skin.verticalScrollbar = new GUIStyle(skin.verticalScrollbar) { fixedWidth = 10f, border = new RectOffset(0, 0, 0, 0), margin = new RectOffset(4, 0, 0, 0) };
            skin.verticalScrollbar.normal.background = Uni(Carte);
            skin.verticalScrollbarThumb = new GUIStyle(skin.verticalScrollbarThumb) { fixedWidth = 10f, border = new RectOffset(0, 0, 0, 0) };
            skin.verticalScrollbarThumb.normal.background = Uni(Bouton);
            skin.verticalScrollbarUpButton = new GUIStyle { fixedHeight = 0f };
            skin.verticalScrollbarDownButton = new GUIStyle { fixedHeight = 0f };
            skin.scrollView = new GUIStyle(skin.scrollView);
            skin.scrollView.normal.background = null;

            Titre = new GUIStyle(skin.label) { font = titre, fontSize = 18, wordWrap = false };
            Titre.normal.textColor = StyleRanch.OrClair;

            Onglet = Plat(new GUIStyle(skin.button) { fontSize = 14, fixedHeight = 32f, margin = new RectOffset(0, 2, 0, 0) },
                Carte, EnTete, StyleRanch.Or, Texte, StyleRanch.Encre);
            SousOnglet = Plat(new GUIStyle(skin.button) { fontSize = 13, fixedHeight = 26f, margin = new RectOffset(0, 2, 4, 0) },
                Carte, EnTete, StyleRanch.OrClair, TexteDoux, StyleRanch.Encre);

            Section = Plat(new GUIStyle(skin.button)
            {
                fontSize = 14, alignment = TextAnchor.MiddleLeft, fixedHeight = 30f,
                padding = new RectOffset(12, 12, 4, 4), margin = new RectOffset(0, 0, 10, 0)
            }, EnTete, BoutonSurvol, EnTete, StyleRanch.OrClair, StyleRanch.OrClair);

            CarteStyle = new GUIStyle { padding = new RectOffset(12, 12, 8, 10), margin = new RectOffset(0, 0, 0, 0) };
            CarteStyle.normal.background = Uni(Carte);

            Vert = new GUIStyle(skin.label);
            Vert.normal.textColor = VertTexte;
            Rouge = new GUIStyle(skin.label);
            Rouge.normal.textColor = RougeTexte;
            Doux = new GUIStyle(skin.label) { fontSize = 13 };
            Doux.normal.textColor = TexteDoux;

            Badge = new GUIStyle(skin.label) { font = grasse, fontSize = 12, wordWrap = false, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(8, 8, 3, 3), margin = new RectOffset(4, 4, 6, 0) };
            Badge.normal.background = Uni(new Color(0.62f, 0.2f, 0.16f));
            Badge.normal.textColor = Color.white;

            Fermer = Plat(new GUIStyle(skin.button) { fontSize = 15, fixedWidth = 32f, fixedHeight = 28f },
                Carte, new Color(0.62f, 0.2f, 0.16f), new Color(0.62f, 0.2f, 0.16f), Texte, Color.white);
        }
    }
}
#endif
