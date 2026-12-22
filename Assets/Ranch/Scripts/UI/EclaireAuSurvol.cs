using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ranch
{
    // Un bouton du téléphone sous la souris (2026-12-22, Benjamin : « il faudrait que tu rajoutes le survol pour les boutons, parce qu'on n'arrive pas à voir
    // ce qui est interagissable ») : un voile clair et un contour blanc, et les petits boutons grossissent un peu. Posé par EcranTelephone.Bouton
    // (tous les boutons du téléphone), jamais dans une scène.
    public class EclaireAuSurvol : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        const float Voile = 0.14f, Contour = 2f, Grossi = 1.05f, PetitBouton = 150f;
        [System.NonSerialized] public Button bouton;
        [System.NonSerialized] public float rayon = 12f;
        Image contour, voile;
        bool dessus;

        public static void Poser(Button bouton, float rayon)
        {
            var s = bouton.gameObject.AddComponent<EclaireAuSurvol>();
            s.bouton = bouton;
            if (rayon > 0f) s.rayon = rayon;
        }

        public void OnPointerEnter(PointerEventData _) => Montrer(true);
        public void OnPointerExit(PointerEventData _) => Montrer(false);
        void OnDisable() => Montrer(false);

        void Montrer(bool oui)
        {
            dessus = oui && bouton && bouton.IsInteractable();
            var r = (RectTransform)transform;
            if (dessus && !voile)
            {
                // (sous ce que le bouton contient : les textes et les têtes restent nets)
                var taille = r.rect.size;
                voile = FabriqueUI.Panneau(transform, "Survol", new Color(1f, 1f, 1f, Voile));
                voile.sprite = StyleRanch.Relief(taille.x, taille.y, rayon, Color.white, Color.white, Color.white, 0f);
                FabriqueUI.Etirer(voile.rectTransform);
                voile.transform.SetAsFirstSibling();
                contour = FabriqueUI.Panneau(transform, "Contour", new Color(1f, 1f, 1f, 0.85f));
                contour.sprite = Cadre(rayon);
                contour.type = Image.Type.Sliced;
                contour.pixelsPerUnitMultiplier = 2f;
                FabriqueUI.Etirer(contour.rectTransform);
            }
            if (!voile) return;
            voile.enabled = contour.enabled = dessus;
            if (r.rect.width <= PetitBouton) r.localScale = Vector3.one * (dessus ? Grossi : 1f);
        }

        // Un cadre arrondi vide au milieu, étirable, dessiné une fois par rayon (deux pixels par unité).
        static readonly System.Collections.Generic.Dictionary<int, Sprite> cadres = new System.Collections.Generic.Dictionary<int, Sprite>();
        static Sprite Cadre(float rayon)
        {
            int r = Mathf.Max(4, Mathf.RoundToInt(rayon * 2f)), cote = r * 2 + 2;
            if (cadres.TryGetValue(r, out var deja) && deja) return deja;
            var pixels = new Color32[cote * cote];
            float demi = cote / 2f, trait = Contour * 2f;
            for (int y = 0; y < cote; y++)
                for (int x = 0; x < cote; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - demi) - (demi - r)), dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - demi) - (demi - r));
                    float bord = r - Mathf.Sqrt(dx * dx + dy * dy);   // la distance au bord, vers l'intérieur
                    float a = Mathf.Clamp01(bord) * Mathf.Clamp01(trait - bord);
                    pixels[y * cote + x] = new Color32(255, 255, 255, (byte)(255f * a));
                }
            var texture = new Texture2D(cote, cote, TextureFormat.RGBA32, false) { name = "Cadre du survol", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            texture.SetPixels32(pixels);
            texture.Apply();
            return cadres[r] = Sprite.Create(texture, new Rect(0f, 0f, cote, cote), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * r);
        }
    }
}
