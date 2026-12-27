using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // LA REMORQUE À L'ÉCRAN PENDANT LA LIVRAISON (2026-12-27, Benjamin : « il faut qu'on ait un feedback à l'écran », puis « que la remorque ait son
    // propre pourcentage de dégâts, et pas chaque bête », puis « mets-la à 100 % et on réduit ») : en bas à droite, une remorque, son état, une barre pleine
    // qui se vide. Rien ne bouge quand on roule bien. En danger, elle tremble et vire à l'orange ; abîmée, elle rougit et ce qu'elle vient de perdre reste
    // un instant en rouge sur la barre ; un choc la fait sursauter. (La secousse dans la cabine : CabineSecouee.)
    // Elle seule : une jauge du pick-up a été essayée et refusée (« je suis pas trop fan que tu mettes une jauge du véhicule »).
    public class EcranRemorque : MonoBehaviour
    {
        const float Largeur = 206f, Hauteur = 84f;
        static readonly Color Blanc = new Color(1f, 0.97f, 0.9f, 1f), Orange = new Color(1f, 0.6f, 0.1f, 1f), Rouge = new Color(1f, 0.2f, 0.12f, 1f);
        static Sprite silhouette;

        DegatsRemorque degats;
        RectTransform cadre, image, reste, perdu;
        Image dessin, remplissage, fond;
        TextMeshProUGUI chiffre;
        CanvasGroup visible;
        float choc, abime, traine = 1f, attendTraine;
        int montre = -1;

        public static EcranRemorque Creer(DegatsRemorque d)
        {
            var e = CreerCanvas("Remorque de la livraison (écran)", 34).gameObject.AddComponent<EcranRemorque>();
            e.degats = d;
            EcranArme.Monter(26f);   // (les balles du pistolet, au même coin : au-dessus)
            e.Construire();
            d.Abimee += e.Abimer;
            return e;
        }

        // Un canvas à lui, dessiné pour 1600 × 900.
        public static Canvas CreerCanvas(string nom, int ordre)
        {
            var o = new GameObject(nom, typeof(Canvas), typeof(CanvasScaler));
            var canvas = o.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = ordre;
            var echelle = o.GetComponent<CanvasScaler>();
            echelle.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            echelle.referenceResolution = new Vector2(1600f, 900f);
            echelle.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        void OnDestroy()
        {
            if (degats) degats.Abimee -= Abimer;
            EcranArme.Monter(0f);
        }

        void Construire()
        {
            cadre = FabriqueUI.Rect("Remorque", transform);
            FabriqueUI.Placer(cadre, new Vector2(1f, 0f), new Vector2(-28f, 28f), new Vector2(Largeur, Hauteur));
            visible = cadre.gameObject.AddComponent<CanvasGroup>();
            visible.blocksRaycasts = false;
            fond = StyleRanch.Arrondi(cadre, "Fond", new Color(0.1f, 0.07f, 0.05f, 0.62f), 3f);
            FabriqueUI.Etirer(fond.rectTransform, 0f);
            dessin = FabriqueUI.Panneau(cadre, "Dessin", Blanc);
            dessin.sprite = Silhouette();
            image = dessin.rectTransform;
            FabriqueUI.Placer(image, new Vector2(0f, 1f), new Vector2(12f, -8f), new Vector2(92f, 52f));
            image.pivot = new Vector2(0.5f, 0.5f);
            image.anchoredPosition = new Vector2(58f, -34f);
            chiffre = FabriqueUI.TexteCentre(cadre, "Pourcentage", "", 27, Blanc, StyleRanch.Grasse, new Vector2(48f, 8f), new Vector2(96f, 40f));
            var barre = FabriqueUI.Panneau(cadre, "Barre", new Color(0f, 0f, 0f, 0.6f));
            FabriqueUI.Placer(barre.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(Largeur - 24f, 9f));
            perdu = Bande(barre.transform, "Ce qu'elle vient de perdre", Rouge).rectTransform;
            remplissage = Bande(barre.transform, "État", Blanc);
            reste = remplissage.rectTransform;
        }

        public static Image Bande(Transform barre, string nom, Color couleur)
        {
            var bande = FabriqueUI.Panneau(barre, nom, couleur);
            var r = bande.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(1.5f, 1.5f);
            r.offsetMax = new Vector2(-1.5f, -1.5f);
            r.pivot = new Vector2(0f, 0.5f);
            return bande;
        }

        void Abimer(float points)
        {
            attendTraine = Time.time + 0.45f;
            if (points > 0.5f) choc = Mathf.Max(choc, Mathf.Lerp(0.45f, 1f, points / 12f));
        }

        void Update()
        {
            if (!degats) return;
            float dt = Time.deltaTime, sien = degats.Etat, part = sien / 100f;
            visible.alpha = InterfaceJeu.EstMasquee ? 0f : 1f;
            choc = Mathf.MoveTowards(choc, 0f, dt * 2f);
            abime = Mathf.MoveTowards(abime, 0f, dt * 2.5f);

            // blanche tant qu'elle va bien, orange à la moitié, rouge vers la fin
            var sienne = part > 0.5f ? Color.Lerp(Orange, Blanc, (part - 0.5f) * 2f) : Color.Lerp(Rouge, Orange, part * 2f);
            var couleur = Color.Lerp(sienne, Rouge, Mathf.Max(abime * 0.9f, choc));
            dessin.color = chiffre.color = couleur;
            remplissage.color = sienne;
            reste.localScale = new Vector3(part, 1f, 1f);
            if (Time.time > attendTraine) traine = Mathf.MoveTowards(traine, part, dt * 0.5f);
            perdu.localScale = new Vector3(Mathf.Max(traine, part), 1f, 1f);
            fond.color = Color.Lerp(new Color(0.1f, 0.07f, 0.05f, 0.62f), new Color(0.45f, 0.05f, 0.03f, 0.8f), choc);

            float t = Time.time * 26f, force = abime * 3f + choc * 9f;
            image.localRotation = Quaternion.Euler(0f, 0f, (Mathf.PerlinNoise(t, 0.5f) - 0.5f) * force * 2f);
            cadre.localScale = Vector3.one * (1f + choc * 0.12f);
            int entier = Mathf.RoundToInt(sien);
            if (entier == montre) return;
            if (entier < montre) abime = 1f;   // rouge seulement quand le chiffre baisse (« il devient rouge, mais ça ne descend pas »)
            montre = entier;
            chiffre.text = $"{entier} %";
        }

        // Une remorque à bétail de profil, en blanc : la caisse et ses ouvertures, deux roues, le timon.
        static Sprite Silhouette()
        {
            if (silhouette) return silhouette;
            return silhouette = Dessiner((x, y) =>
                {
                    float d = Boite(x, y, 80f, 62f, 72f, 36f, 9f);                                             // la caisse
                    for (int k = 0; k < 3; k++) d = Mathf.Max(d, -Boite(x, y, 34f + k * 46f, 74f, 17f, 7f, 4f));   // les ouvertures
                    d = Mathf.Max(d, -Boite(x, y, 80f, 48f, 64f, 1.6f, 1f));                                   // une planche
                    d = Mathf.Max(d, -Mathf.Min(Rond(x, y, 62f, 20f, 21f), Rond(x, y, 104f, 20f, 21f)));       // le tour des roues
                    d = Mathf.Min(d, Mathf.Min(Mathf.Max(Rond(x, y, 62f, 20f, 16f), -Rond(x, y, 62f, 20f, 6f)), Mathf.Max(Rond(x, y, 104f, 20f, 16f), -Rond(x, y, 104f, 20f, 6f))));
                    d = Mathf.Min(d, Boite(x, y, 164f, 31f, 17f, 3.2f, 2f));                                   // le timon
                    return d;
                });
        }

        public static float Boite(float x, float y, float cx, float cy, float dx, float dy, float r)
        {
            float ax = Mathf.Abs(x - cx) - dx + r, ay = Mathf.Abs(y - cy) - dy + r;
            return new Vector2(Mathf.Max(ax, 0f), Mathf.Max(ay, 0f)).magnitude + Mathf.Min(Mathf.Max(ax, ay), 0f) - r;
        }
        public static float Rond(float x, float y, float cx, float cy, float r) => new Vector2(x - cx, y - cy).magnitude - r;

        // « forme » : à quelle distance du bord est ce point (négatif : dedans).
        public static Sprite Dessiner(System.Func<float, float, float> forme)
        {
            const int L = 184, H = 104;
            var pixels = new Color32[L * H];
            for (int j = 0; j < H; j++)
                for (int i = 0; i < L; i++) pixels[j * L + i] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - forme(i + 0.5f, j + 0.5f)));
            var texture = new Texture2D(L, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, L, H), new Vector2(0.5f, 0.5f));
        }
    }
}
