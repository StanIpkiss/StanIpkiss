using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Le repère de l'approche d'un cheval sauvage (Benjamin, 2026-11-04, exception voulue à « aucun texte d'aide ») : en bas, à droite de l'inventaire, la touche
    // dans un carré et « Calmer le cheval ». Grisé après un appui, il redevient clair quand on peut appuyer de nouveau. ApprocheSauvage le demande à chaque image tant
    // que le joueur est dans la zone ; sans demande, il s'efface. Créé tout seul à la première demande (un canvas par-dessus le jeu), comme Objectifs.
    public class RepereApaiser : MonoBehaviour
    {
        const float Taille = 54f, Trait = 3f, TempsFondu = 0.2f;
        static readonly Color Clair = new Color(1f, 1f, 1f, 0.95f), Grise = new Color(0.55f, 0.55f, 0.55f, 0.6f);

        static RepereApaiser instance;
        CanvasGroup groupe;
        readonly Image[] cotes = new Image[4];
        TextMeshProUGUI touche, texte;
        float derniereDemande = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        // Une image : `prete` : on peut appuyer (clair) ; sinon, grisé.
        public static void Montrer(string nomTouche, bool prete)
        {
            if (!instance) Creer();
            instance.derniereDemande = Time.unscaledTime;
            instance.touche.text = nomTouche;
            Color couleur = prete ? Clair : Grise;
            instance.touche.color = instance.texte.color = couleur;
            foreach (var cote in instance.cotes) cote.color = couleur;
        }

        static void Creer()
        {
            var o = new GameObject("RepereApaiser", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            var canvas = o.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 44;
            var scaler = o.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            instance = o.AddComponent<RepereApaiser>();
            instance.groupe = o.GetComponent<CanvasGroup>();
            instance.groupe.alpha = 0f;
            instance.groupe.interactable = instance.groupe.blocksRaycasts = false;

            var ligne = FabriqueUI.Rect("Ligne", o.transform);
            // À droite des cases de l'inventaire, à leur hauteur.
            FabriqueUI.Placer(ligne, new Vector2(0.5f, 0f), new Vector2(330f, 74f), new Vector2(Taille, Taille));

            // Le fond et le carré autour de la touche : quatre traits.
            var fond = new GameObject("Fond", typeof(RectTransform), typeof(Image));
            fond.transform.SetParent(ligne, false);
            fond.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.5f);
            fond.GetComponent<Image>().raycastTarget = false;
            FabriqueUI.Placer((RectTransform)fond.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Taille, Taille));
            float bord = (Taille - Trait) / 2f;
            instance.cotes[0] = Cote(ligne, new Vector2(0f, bord), new Vector2(Taille, Trait));
            instance.cotes[1] = Cote(ligne, new Vector2(0f, -bord), new Vector2(Taille, Trait));
            instance.cotes[2] = Cote(ligne, new Vector2(-bord, 0f), new Vector2(Trait, Taille));
            instance.cotes[3] = Cote(ligne, new Vector2(bord, 0f), new Vector2(Trait, Taille));

            instance.touche = FabriqueUI.Texte(ligne, "Touche", "", 28, TextAnchor.MiddleCenter, Clair);
            FabriqueUI.Placer(instance.touche.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Taille, Taille));
            instance.touche.fontStyle = FontStyles.Bold;

            instance.texte = FabriqueUI.Texte(ligne, "Texte", "Calmer le cheval", 24, TextAnchor.MiddleLeft, Clair);
            FabriqueUI.Placer(instance.texte.rectTransform, new Vector2(1f, 0.5f), new Vector2(14f, 0f), new Vector2(260f, Taille));
            instance.texte.rectTransform.pivot = new Vector2(0f, 0.5f);
            instance.texte.textWrappingMode = TextWrappingModes.NoWrap;
            instance.texte.fontStyle = FontStyles.Bold;
            FabriqueUI.Contourer(instance.texte, new Color(0f, 0f, 0f, 0.8f));
        }

        static Image Cote(Transform parent, Vector2 position, Vector2 taille)
        {
            var o = new GameObject("Cote", typeof(RectTransform), typeof(Image));
            o.transform.SetParent(parent, false);
            FabriqueUI.Placer((RectTransform)o.transform, new Vector2(0.5f, 0.5f), position, taille);
            var image = o.GetComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        void Update()
        {
            bool visible = Time.unscaledTime - derniereDemande < 0.15f && !InterfaceJeu.EstMasquee;
            groupe.alpha = Mathf.MoveTowards(groupe.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime / TempsFondu);
        }
    }
}
