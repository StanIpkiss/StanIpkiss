using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Les briques du PC du ranch (2026-11-22, maquette validée par Benjamin « PC du ranch ») : papier crème, encre brune, Merriweather pour
    // les titres, Source Sans 3 pour le reste, boutons arrondis (survol miel, léger grossissement, sons). Utilisé par EcranPC et VueTachesPC.
    public static class KitPC
    {
        public static readonly Color Papier = new Color(0.973f, 0.953f, 0.918f);
        public static readonly Color Carte = new Color(1f, 0.992f, 0.973f);
        public static readonly Color Encre = new Color(0.2f, 0.125f, 0.06f);
        public static readonly Color Brun = new Color(0.45f, 0.286f, 0.18f);
        public static readonly Color Filet = new Color(0.847f, 0.784f, 0.698f);
        public static readonly Color Or = new Color(0.69f, 0.49f, 0.165f);
        public static readonly Color Vert = new Color(0.333f, 0.498f, 0.227f);
        public static readonly Color VertClair = new Color(0.89f, 0.93f, 0.847f);
        public static readonly Color Orange = new Color(0.79f, 0.478f, 0.118f);
        public static readonly Color OrangeClair = new Color(0.984f, 0.933f, 0.867f);
        public static readonly Color Rouge = new Color(0.7f, 0.25f, 0.18f);
        public static readonly Color Barre = new Color(0.227f, 0.165f, 0.114f);
        public static readonly Color Beige = new Color(0.937f, 0.902f, 0.839f);

        // Un panneau arrondi, avec un fin filet (null : sans filet).
        public static Image Panneau(Transform parent, string nom, Color couleur, Color? filet = null, float finesse = 2f)
        {
            var fond = StyleRanch.Arrondi(parent, nom, couleur, finesse);
            if (filet.HasValue)
            {
                var bord = StyleRanch.Filet(fond.transform, "Filet", filet.Value, finesse);
                FabriqueUI.Etirer(bord.rectTransform);
                bord.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            }
            return fond;
        }

        public static TMP_Text Texte(Transform parent, string nom, string texte, float taille, Color couleur, TMP_FontAsset police = null,
            TextAlignmentOptions alignement = TextAlignmentOptions.Left, float hauteur = -1f)
        {
            var t = FabriqueUI.Texte(parent, nom, "", Mathf.RoundToInt(taille), TextAnchor.MiddleLeft, couleur);
            t.fontSize = taille;
            t.font = police ? police : StyleRanch.Moyenne;
            if (police == StyleRanch.Titre) t.fontStyle = FontStyles.Bold;
            t.alignment = alignement;
            t.text = Langue.T(texte);
            if (hauteur > 0f) t.gameObject.AddComponent<LayoutElement>().preferredHeight = hauteur;
            return t;
        }

        // Un titre de rubrique (« TÂCHES », « TRAJET ») : petites capitales brunes espacées.
        public static TMP_Text Rubrique(Transform parent, string texte, float hauteur = 20f)
        {
            var t = Texte(parent, "Rubrique", texte, 13f, Brun, StyleRanch.Grasse, TextAlignmentOptions.Left, hauteur);
            t.fontStyle = FontStyles.UpperCase;
            t.characterSpacing = 6f;
            return t;
        }

        // Une pile verticale (ou une rangée) qui place ses enfants, sans les étirer en hauteur.
        public static RectTransform Pile(Transform parent, string nom, float espace, RectOffset marges = null)
        {
            var rect = FabriqueUI.Rect(nom, parent);
            var pile = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            pile.spacing = espace;
            pile.padding = marges ?? new RectOffset(0, 0, 0, 0);
            pile.childControlWidth = pile.childControlHeight = true;
            pile.childForceExpandWidth = true;
            pile.childForceExpandHeight = false;
            return rect;
        }

        public static RectTransform Rangee(Transform parent, string nom, float espace, float hauteur = -1f, bool etirer = false)
        {
            var rect = FabriqueUI.Rect(nom, parent);
            var rangee = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            rangee.spacing = espace;
            rangee.childAlignment = TextAnchor.MiddleLeft;
            rangee.childControlWidth = rangee.childControlHeight = true;
            rangee.childForceExpandWidth = etirer;
            rangee.childForceExpandHeight = false;
            if (hauteur > 0f) rect.gameObject.AddComponent<LayoutElement>().preferredHeight = hauteur;
            return rect;
        }

        // Un élément de mise en page de taille donnée (-1 : libre), qui prend la place restante si « souple ».
        public static LayoutElement Taille(Component c, float largeur = -1f, float hauteur = -1f, bool souple = false)
        {
            // (pas de « ?? » : dans l'éditeur, un composant absent n'est pas un vrai null)
            var e = c.GetComponent<LayoutElement>();
            if (!e) e = c.gameObject.AddComponent<LayoutElement>();
            if (largeur > 0f) e.preferredWidth = largeur;
            if (hauteur > 0f) e.preferredHeight = hauteur;
            if (souple) e.flexibleWidth = 1f;
            return e;
        }

        // Un bouton : sa couleur de fond, son texte (encre sur le clair, blanc sur le foncé). Survol, sons, grossissement.
        public static (Button bouton, TMP_Text libelle) Bouton(Transform parent, string nom, string texte, Color couleur, float taille = 15f,
            float hauteur = 38f, float largeur = -1f)
        {
            var bouton = FabriqueUI.Bouton(parent, nom, "", Mathf.RoundToInt(taille), couleur);
            var libelle = bouton.GetComponentInChildren<TMP_Text>();
            libelle.font = StyleRanch.Grasse;
            libelle.fontSize = taille;
            libelle.margin = new Vector4(12f, 0f, 12f, 0f);
            libelle.textWrappingMode = TextWrappingModes.NoWrap;
            libelle.overflowMode = TextOverflowModes.Ellipsis;
            libelle.text = Langue.T(texte);
            Taille(bouton, largeur, hauteur);
            Habiller(bouton, couleur);
            return (bouton, libelle);
        }

        public static void Habiller(Button bouton, Color couleur)
        {
            var image = bouton.image;
            image.sprite = IconesDessinees.Arrondi();
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2.4f;
            var bord = StyleRanch.Filet(bouton.transform, "Filet", new Color(Brun.r, Brun.g, Brun.b, 0.28f), 2.4f);
            FabriqueUI.Etirer(bord.rectTransform);
            bord.transform.SetAsFirstSibling();
            var couleurs = bouton.colors;
            couleurs.normalColor = Color.white;
            couleurs.highlightedColor = StyleRanch.Survol;
            couleurs.selectedColor = Color.white;
            couleurs.pressedColor = new Color(0.88f, 0.84f, 0.78f);
            couleurs.disabledColor = new Color(0.82f, 0.8f, 0.77f, 0.55f);
            couleurs.fadeDuration = 0.08f;
            bouton.colors = couleurs;
            var navigation = bouton.navigation;
            navigation.mode = Navigation.Mode.None;
            bouton.navigation = navigation;
            Teinter(bouton, couleur);
            SonsInterface.Brancher(bouton);
            GrossiAuSurvol.Poser(bouton, 1.015f);
        }

        // La couleur d'un bouton, et celle de son texte.
        public static void Teinter(Button bouton, Color couleur)
        {
            if (bouton.image.color != couleur) bouton.image.color = couleur;
            var libelle = bouton.transform.Find("Libelle");
            if (libelle && libelle.TryGetComponent<TMP_Text>(out var texte))
            {
                var voulue = couleur.grayscale > 0.6f ? Encre : Color.white;
                if (texte.color != voulue) texte.color = voulue;
            }
        }

        // Un texte qu'on réécrit à chaque image : seulement s'il a changé (sinon TextMesh Pro refait son maillage pour rien).
        public static void Ecrire(TMP_Text t, string texte)
        {
            var traduit = Langue.T(texte);
            if (t.text != traduit) t.text = traduit;
        }

        public static void Montrer(Component c, bool visible)
        {
            if (c && c.gameObject.activeSelf != visible) c.gameObject.SetActive(visible);
        }

        public static void Montrer(GameObject o, bool visible)
        {
            if (o && o.activeSelf != visible) o.SetActive(visible);
        }

        // Une jauge : un rail clair et sa part remplie (0 à 1).
        public static (Image rail, Image rempli) Jauge(Transform parent, float hauteur = 8f)
        {
            var rail = StyleRanch.Arrondi(parent, "Jauge", new Color(0.918f, 0.875f, 0.804f), 4f);
            Taille(rail, -1f, hauteur);
            var rempli = StyleRanch.Arrondi(rail.transform, "Rempli", Vert, 4f);
            FabriqueUI.Etirer(rempli.rectTransform);
            return (rail, rempli);
        }

        public static void Remplir(Image rempli, float part, Color couleur)
        {
            var r = rempli.rectTransform;
            var max = new Vector2(Mathf.Clamp01(part), 1f);
            if (r.anchorMax != max) r.anchorMax = max;
            if (rempli.color != couleur) rempli.color = couleur;
        }

        // La pastille ronde d'un salarié : sa photo, sinon son initiale sur sa couleur.
        public static (Image fond, Image photo, TMP_Text initiale) Avatar(Transform parent, float taille)
        {
            var fond = FabriqueUI.Panneau(parent, "Avatar", Brun);
            fond.sprite = IconesDessinees.Cercle();
            Taille(fond, taille, taille);
            var photo = FabriqueUI.Panneau(fond.transform, "Photo", Color.white);
            photo.sprite = null;
            photo.preserveAspect = true;
            FabriqueUI.Etirer(photo.rectTransform, taille * 0.06f);
            var initiale = Texte(fond.transform, "Initiale", "", taille * 0.42f, Color.white, StyleRanch.Titre, TextAlignmentOptions.Center);
            FabriqueUI.Etirer(initiale.rectTransform);
            return (fond, photo, initiale);
        }

        public static void Avatar((Image fond, Image photo, TMP_Text initiale) a, Employe e)
        {
            a.photo.sprite = e.Visage;
            a.photo.enabled = e.Visage;
            var nom = e.Visage ? "" : e.Nom.Substring(0, 1);
            if (a.initiale.text != nom) a.initiale.text = nom;
            // une couleur par salarié, tirée de son nom
            float teinte = Mathf.Abs(e.Nom.GetHashCode() % 1000) / 1000f;
            var c = Color.HSVToRGB(Mathf.Lerp(0.02f, 0.3f, teinte), 0.45f, 0.5f);
            if (a.fond.color != c) a.fond.color = c;
        }
    }
}
