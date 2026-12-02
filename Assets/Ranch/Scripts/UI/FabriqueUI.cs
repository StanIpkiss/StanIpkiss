using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Petites briques d'UI créées par code par le constructeur de scène.
    // Les textes sont en TextMeshPro : nets à toutes les tailles (le texte « legacy » devenait flou en petit).
    public static class FabriqueUI
    {
        // Pour que la souris agisse sur ce canvas (clic, glisser-déposer) : un GraphicRaycaster dessus et un EventSystem
        // dans la scène (avec le module du nouvel Input System). Ajoutés s'ils manquent.
        public static void AssurerClics(Canvas canvas)
        {
            if (canvas && !canvas.GetComponent<GraphicRaycaster>()) canvas.gameObject.AddComponent<GraphicRaycaster>();
            if (UnityEngine.EventSystems.EventSystem.current || Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>()) return;
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        }

        public static RectTransform Rect(string nom, Transform parent)
        {
            var go = new GameObject(nom, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        // Ancre, pivot et position au même point : suffit pour un HUD simple.
        public static void Placer(RectTransform rect, Vector2 ancre, Vector2 position, Vector2 taille)
        {
            rect.anchorMin = ancre;
            rect.anchorMax = ancre;
            rect.pivot = ancre;
            rect.anchoredPosition = position;
            rect.sizeDelta = taille;
        }

        public static void Etirer(RectTransform rect, float marge = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(marge, marge);
            rect.offsetMax = new Vector2(-marge, -marge);
        }

        public static TextMeshProUGUI Texte(Transform parent, string nom, string contenu, int taille, TextAnchor alignement, Color couleur)
        {
            var texte = Rect(nom, parent).gameObject.AddComponent<TextMeshProUGUI>();
            texte.text = Langue.T(contenu);
            texte.fontSize = taille;
            texte.alignment = Alignement(alignement);
            texte.color = couleur;
            texte.richText = true;
            texte.raycastTarget = false;
            texte.textWrappingMode = TextWrappingModes.Normal;
            texte.overflowMode = TextOverflowModes.Overflow;
            return texte;
        }

        // Un texte centré, dans cette police (null : celle par défaut), posé à cette place et cette taille depuis le centre de son parent
        // (audit 2026-12-02 : recopié dans ChoixAmenagement et SignatureContrat).
        public static TextMeshProUGUI TexteCentre(RectTransform parent, string nom, string contenu, int taille, Color couleur, TMP_FontAsset police, Vector2 position, Vector2 dimension)
        {
            var t = Texte(parent, nom, contenu, taille, TextAnchor.MiddleCenter, couleur);
            if (police) t.font = police;
            Placer(t.rectTransform, new Vector2(0.5f, 0.5f), position, dimension);
            return t;
        }

        // Une ligne de texte des menus de commerce (sans retour à la ligne, sans marge, pas cliquable) ; les titres (StyleRanch.Titre) en gras ;
        // traduite par Langue.T sauf « traduire » faux (audit 2026-12-02 : recopié dans MenuBoucher, MenuCommerce, CarteAgenceFox,
        // MenuRappelVehicule).
        public static TMP_Text Ligne(Transform parent, string texte, int taille, Color couleur, TMP_FontAsset police, TextAlignmentOptions alignement, bool traduire = true)
        {
            var t = Texte(parent, "Texte", "", taille, TextAnchor.MiddleCenter, couleur);
            if (police) t.font = police;
            if (police == StyleRanch.Titre) t.fontStyle = FontStyles.Bold;   // les titres plus gras (Benjamin, 2026-11-10)
            t.alignment = alignement;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
            t.margin = Vector4.zero;
            t.text = !traduire ? texte : string.IsNullOrEmpty(texte) ? "" : Langue.T(texte);
            return t;
        }

        // Un contour sombre autour des lettres (lisible sur n'importe quel fond).
        public static void Contourer(TMP_Text texte, Color couleur, float epaisseur = 0.2f)
        {
            // (2026-11-29 : sans matériau de police, TMP plante dans outlineWidth : l'achat au marché s'arrêtait là ; le texte reste sans contour)
            if (!texte || !texte.font || !texte.fontSharedMaterial) return;
            texte.outlineWidth = epaisseur;
            texte.outlineColor = couleur;
        }

        public static TextAlignmentOptions Alignement(TextAnchor ancre) => ancre switch
        {
            TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft,
            TextAnchor.UpperCenter => TextAlignmentOptions.Top,
            TextAnchor.UpperRight => TextAlignmentOptions.TopRight,
            TextAnchor.MiddleLeft => TextAlignmentOptions.Left,
            TextAnchor.MiddleRight => TextAlignmentOptions.Right,
            TextAnchor.LowerLeft => TextAlignmentOptions.BottomLeft,
            TextAnchor.LowerCenter => TextAlignmentOptions.Bottom,
            TextAnchor.LowerRight => TextAlignmentOptions.BottomRight,
            _ => TextAlignmentOptions.Center,
        };

        public static Image Panneau(Transform parent, string nom, Color couleur)
        {
            var image = Rect(nom, parent).gameObject.AddComponent<Image>();
            image.color = couleur;
            image.raycastTarget = false;
            return image;
        }

        public static Button Bouton(Transform parent, string nom, string libelle, int taille, Color couleur)
        {
            var image = Panneau(parent, nom, couleur);
            image.raycastTarget = true;
            var bouton = image.gameObject.AddComponent<Button>();
            bouton.targetGraphic = image;
            Etirer(Texte(image.transform, "Libelle", libelle, taille, TextAnchor.MiddleCenter, Color.white).rectTransform);
            return bouton;
        }
    }
}
