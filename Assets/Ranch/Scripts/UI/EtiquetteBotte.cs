using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Le nom d'une grosse botte de l'essai des croisements (Foin, Luzerne, Trèfle), sous le toit de son support ; coché quand elle est dans la mangeoire (Docs/Croisement.md).
    public class EtiquetteBotte
    {
        static readonly Color CarteClaire = new Color32(243, 235, 222, 255), CarteBord = new Color32(211, 195, 171, 255), Encre = new Color32(74, 51, 36, 255), Vert = new Color32(74, 122, 40, 255);

        readonly Image pastille;

        public bool Cochee { set { if (pastille.gameObject.activeSelf != value) pastille.gameObject.SetActive(value); } }

        public EtiquetteBotte(Transform support, Vector3 ou, string nom)
        {
            var toile = new GameObject("Étiquette", typeof(RectTransform), typeof(Canvas));
            toile.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var r = (RectTransform)toile.transform;
            r.SetParent(support, false);
            r.sizeDelta = new Vector2(260f, 128f);
            r.localScale = Vector3.one * 0.0028f;
            r.localPosition = ou;
            Boite(r, 0f, 4f, 260f, 124f, CarteBord, 16f);
            Boite(r, 0f, 0f, 260f, 124f, CarteClaire, 16f);
            var texte = MenuNegociation.Ecrire(r, 56, Encre, StyleRanch.Grasse, TextAlignmentOptions.Center, 14f, 10f, 232f, 104f);
            MenuNegociation.Reduire(texte, 11f);
            texte.text = nom;
            pastille = Boite(r, 238f, -8f, 30f, 30f, Vert, 15f);
            var coche = FabriqueUI.Panneau(pastille.transform, "Icone", CarteClaire);
            coche.sprite = StyleRanch.Coche();
            coche.preserveAspect = true;
            MenuNegociation.Case(coche.rectTransform, 6f, 6f, 18f, 18f);
            Cochee = false;
        }

        internal static Image Boite(Transform parent, float x, float y, float l, float h, Color couleur, float rayon)
        {
            var image = FabriqueUI.Panneau(parent, "Fond", couleur);
            image.sprite = Coins();
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = RayonCoins / Mathf.Max(0.5f, Mathf.Min(rayon, Mathf.Min(l, h) / 2f));
            MenuNegociation.Case(image.rectTransform, x, y, l, h);
            return image;
        }

        // Un carré aux coins très ronds, à étirer : net même sur un grand arrondi.
        const float RayonCoins = 60f;
        static Sprite coins;

        static Sprite Coins()
        {
            if (coins) return coins;
            const int T = 128;
            var pixels = new Color32[T * T];
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float qx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - T / 2f) - (T / 2f - RayonCoins)), qy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - T / 2f) - (T / 2f - RayonCoins));
                    pixels[y * T + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(RayonCoins - Mathf.Sqrt(qx * qx + qy * qy)));
                }
            var texture = new Texture2D(T, T, TextureFormat.RGBA32, true) { name = "Coins du panneau", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            texture.SetPixels32(pixels);
            texture.Apply(true);
            return coins = Sprite.Create(texture, new Rect(0f, 0f, T, T), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect, Vector4.one * (RayonCoins + 2f));
        }
    }
}
