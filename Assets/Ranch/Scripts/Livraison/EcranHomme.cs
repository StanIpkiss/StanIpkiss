using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // SON HOMME DE MAIN EST TOUCHÉ (2026-12-27, après le 18e essai, Benjamin : « on doit avoir un feedback quand il est touché », « on a l'occasion de faire
    // attention, et après, ensuite, de livrer ») : à gauche de la remorque, son buste et ce qu'il lui reste de vie. Rien tant qu'il va bien ; touché, il
    // apparaît, sursaute et rougit ; remis (Vie remonte quand on ne lui tire plus dessus), il s'efface. Mort : la barre vide, en sombre.
    public class EcranHomme : MonoBehaviour
    {
        const float Largeur = 104f, Hauteur = 84f;
        static readonly Color Blanc = new Color(1f, 0.97f, 0.9f, 1f), Orange = new Color(1f, 0.6f, 0.1f, 1f), Rouge = new Color(1f, 0.2f, 0.12f, 1f);
        static Sprite buste;

        Vie vie;
        RectTransform cadre, image, reste, perdu;
        Image dessin, remplissage, fond;
        CanvasGroup visible;
        float choc, traine = 1f, attendTraine;

        public static EcranHomme Creer(Vie v)
        {
            var e = EcranRemorque.CreerCanvas("Homme de main de la livraison (écran)", 34).gameObject.AddComponent<EcranHomme>();
            e.vie = v;
            e.Construire();
            v.Touche += e.Toucher;
            return e;
        }

        void OnDestroy() { if (vie) vie.Touche -= Toucher; }

        void Construire()
        {
            cadre = FabriqueUI.Rect("Homme", transform);
            FabriqueUI.Placer(cadre, new Vector2(1f, 0f), new Vector2(-28f - 206f - 10f, 28f), new Vector2(Largeur, Hauteur));
            visible = cadre.gameObject.AddComponent<CanvasGroup>();
            visible.blocksRaycasts = false;
            visible.alpha = 0f;
            fond = StyleRanch.Arrondi(cadre, "Fond", new Color(0.1f, 0.07f, 0.05f, 0.62f), 3f);
            FabriqueUI.Etirer(fond.rectTransform, 0f);
            dessin = FabriqueUI.Panneau(cadre, "Dessin", Blanc);
            dessin.sprite = Buste();
            image = dessin.rectTransform;
            FabriqueUI.Placer(image, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(92f, 52f));
            image.pivot = new Vector2(0.5f, 0.5f);
            image.anchoredPosition = new Vector2(0f, -34f);
            var barre = FabriqueUI.Panneau(cadre, "Barre", new Color(0f, 0f, 0f, 0.6f));
            FabriqueUI.Placer(barre.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(Largeur - 24f, 9f));
            perdu = EcranRemorque.Bande(barre.transform, "Ce qu'il vient de perdre", Rouge).rectTransform;
            remplissage = EcranRemorque.Bande(barre.transform, "Vie", Blanc);
            reste = remplissage.rectTransform;
        }

        void Toucher(float degats, Transform par)
        {
            choc = 1f;
            attendTraine = Time.time + 0.45f;
        }

        void Update()
        {
            if (!vie) return;
            float dt = Time.deltaTime, part = vie.Part;
            bool mort = vie.EstKO || vie.Mort;
            choc = Mathf.MoveTowards(choc, 0f, dt * 1.6f);
            float voulu = InterfaceJeu.EstMasquee ? 0f : mort && choc <= 0f ? 0.45f : mort || part < 0.995f || choc > 0f ? 1f : 0f;
            visible.alpha = InterfaceJeu.EstMasquee ? 0f : Mathf.MoveTowards(visible.alpha, voulu, dt * (voulu > visible.alpha ? 8f : 1.2f));

            var sienne = part > 0.5f ? Color.Lerp(Orange, Blanc, (part - 0.5f) * 2f) : Color.Lerp(Rouge, Orange, part * 2f);
            dessin.color = Color.Lerp(sienne, Rouge, choc);
            remplissage.color = sienne;
            reste.localScale = new Vector3(part, 1f, 1f);
            if (Time.time > attendTraine) traine = Mathf.MoveTowards(traine, part, dt * 0.5f);
            traine = Mathf.Max(traine, part);
            perdu.localScale = new Vector3(traine, 1f, 1f);
            fond.color = Color.Lerp(new Color(0.1f, 0.07f, 0.05f, 0.62f), new Color(0.45f, 0.05f, 0.03f, 0.8f), choc);
            image.localRotation = Quaternion.Euler(0f, 0f, (Mathf.PerlinNoise(Time.time * 26f, 0.5f) - 0.5f) * choc * 22f);
            cadre.localScale = Vector3.one * (1f + choc * 0.18f);
        }

        // Une tête et des épaules, en blanc.
        static Sprite Buste()
        {
            if (buste) return buste;
            return buste = EcranRemorque.Dessiner((x, y) => Mathf.Min(EcranRemorque.Rond(x, y, 92f, 72f, 23f),
                Mathf.Max(EcranRemorque.Boite(x, y, 92f, 8f, 46f, 35f, 28f), 4f - y)));
        }
    }
}
