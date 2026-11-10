using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Le repère du cheval à calmer au clic gauche (SeanceDesensibilisation) : un anneau sous le viseur, qui se remplit à mesure qu'il se calme, et en son centre une souris dont le
    // bouton gauche clignote (dessinée par code, comme les icônes de la roue). Aucun texte. Demandé à chaque image ; sans demande, il s'efface. Créé tout seul à la première
    // demande, comme RepereApaiser.
    public class RepereCalme : MonoBehaviour
    {
        const float Taille = 110f, PartDuTrou = 0.72f, TempsFondu = 0.12f, HauteurSousViseur = -130f, LargeurSouris = 38f, HauteurSouris = 57f, VitesseClignotement = 8f;
        static readonly Color Tendu = new Color(0.95f, 0.45f, 0.15f), Calme = new Color(0.4f, 0.9f, 0.4f);

        static RepereCalme instance;
        CanvasGroup groupe;
        Image anneau, corpsSouris, boutonGauche;
        float derniereDemande = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        // Une image : `calme` de 0 à 1 ; `souris` faux : l'anneau seul, un temps qui s'écoule (le cheval qui tient la corde).
        public static void Montrer(float calme, bool souris = true)
        {
            if (!instance) Creer();
            instance.derniereDemande = Time.unscaledTime;
            instance.anneau.fillAmount = calme;
            instance.anneau.color = Color.Lerp(Tendu, Calme, calme);
            instance.corpsSouris.enabled = instance.boutonGauche.enabled = souris;
        }

        static void Creer()
        {
            var o = new GameObject("RepereCalme", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            var canvas = o.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 44;
            var scaler = o.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            instance = o.AddComponent<RepereCalme>();
            instance.groupe = o.GetComponent<CanvasGroup>();
            instance.groupe.alpha = 0f;
            instance.groupe.interactable = instance.groupe.blocksRaycasts = false;

            var racine = FabriqueUI.Rect("Racine", o.transform);
            FabriqueUI.Placer(racine, new Vector2(0.5f, 0.5f), new Vector2(0f, HauteurSousViseur), new Vector2(Taille, Taille));
            var piste = Forme(racine, "Piste");
            piste.color = new Color(0f, 0f, 0f, 0.5f);
            instance.anneau = Forme(racine, "Anneau");
            instance.anneau.type = Image.Type.Filled;
            instance.anneau.fillMethod = Image.FillMethod.Radial360;
            instance.anneau.fillOrigin = (int)Image.Origin360.Top;

            // Au centre du trou de l'anneau (79 de diamètre) : la souris, et son bouton gauche par-dessus.
            var taille = new Vector2(LargeurSouris, HauteurSouris);
            instance.corpsSouris = FormeSouris(racine, "Souris", taille, false);
            instance.boutonGauche = FormeSouris(racine, "BoutonGauche", taille, true);
        }

        static Image FormeSouris(Transform parent, string nom, Vector2 taille, bool bouton)
        {
            var o = new GameObject(nom, typeof(RectTransform), typeof(Image));
            o.transform.SetParent(parent, false);
            FabriqueUI.Placer((RectTransform)o.transform, new Vector2(0.5f, 0.5f), Vector2.zero, taille);
            var image = o.GetComponent<Image>();
            image.sprite = DessinerSouris(bouton);
            image.raycastTarget = false;
            return image;
        }

        // La souris, en blanc sur transparent : `bouton` faux, son contour et ses séparations ; vrai, le bouton gauche plein. Une forme nette : la distance au bord donne l'alpha.
        static Sprite DessinerSouris(bool bouton)
        {
            const int L = 64, H = 96;
            const float Trait = 5f, Separation = H * 0.58f;
            float cx = L / 2f, cy = H / 2f, rayon = cx - 2f;
            var texture = new Texture2D(L, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[L * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < L; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    // La distance au bord du corps (un rectangle à coins très ronds) : négative dedans.
                    float qx = Mathf.Abs(px - cx) - (cx - 2f - rayon), qy = Mathf.Abs(py - cy) - (cy - 2f - rayon);
                    float bord = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - rayon;
                    float alpha;
                    if (bouton) alpha = Mathf.Min(Mathf.Clamp01(-bord - Trait + 0.5f), Mathf.Clamp01(cx - Trait / 2f - px + 0.5f), Mathf.Clamp01(py - Separation - Trait / 2f + 0.5f));
                    else
                    {
                        float contour = Mathf.Clamp01(Trait / 2f + 0.5f - Mathf.Abs(bord + Trait / 2f));
                        float horizontale = Mathf.Clamp01(Trait / 2f + 0.5f - Mathf.Abs(py - Separation));
                        float verticale = py > Separation ? Mathf.Clamp01(Trait / 2f + 0.5f - Mathf.Abs(px - cx)) : 0f;
                        alpha = Mathf.Max(contour, Mathf.Max(horizontale, verticale) * Mathf.Clamp01(0.5f - bord));
                    }
                    pixels[y * L + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, L, H), new Vector2(0.5f, 0.5f));
        }

        static Image Forme(Transform parent, string nom)
        {
            var o = new GameObject(nom, typeof(RectTransform), typeof(Image));
            o.transform.SetParent(parent, false);
            FabriqueUI.Etirer((RectTransform)o.transform);
            var image = o.GetComponent<Image>();
            image.sprite = IconesRoue.Anneau(PartDuTrou);
            image.raycastTarget = false;
            return image;
        }

        void Update()
        {
            bool visible = Time.unscaledTime - derniereDemande < 0.15f && !InterfaceJeu.EstMasquee;
            groupe.alpha = Mathf.MoveTowards(groupe.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime / TempsFondu);
            // Invisible : on ne touche plus la couleur du bouton (chaque écriture reconstruirait le canvas, même à l'alpha 0). Elle est recalculée dès qu'il réapparaît.
            if (!visible && groupe.alpha <= 0f) return;
            // Le bouton clignote au rythme à tenir.
            var couleur = Tendu;
            couleur.a = Mathf.PingPong(Time.unscaledTime * VitesseClignotement, 1f);
            boutonGauche.color = couleur;
        }
    }
}
