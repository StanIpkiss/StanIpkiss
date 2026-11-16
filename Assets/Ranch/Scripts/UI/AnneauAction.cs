using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Un ANNEAU qui se remplit au milieu de l'écran, autour du viseur, pendant une action qui prend du temps (forcer une portière…) : une
    // image, pas de texte (aucun texte d'aide à l'écran). Appeler Montrer chaque image tant que l'action dure ; il s'efface tout seul
    // quand on ne l'appelle plus. Créé tout seul à la première demande (un canvas par-dessus le jeu), comme RepereSprint.
    public class AnneauAction : MonoBehaviour
    {
        const float Taille = 64f;

        static AnneauAction instance;
        CanvasGroup groupe;
        Image fond, anneau;
        float derniereDemande = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        // avancement : 0 à 1.
        public static void Montrer(float avancement)
        {
            if (!instance) Creer();
            instance.derniereDemande = Time.unscaledTime;
            instance.anneau.fillAmount = Mathf.Clamp01(avancement);
        }

        static void Creer()
        {
            var o = new GameObject("AnneauAction", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            var canvas = o.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 43;
            var scaler = o.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            instance = o.AddComponent<AnneauAction>();
            instance.groupe = o.GetComponent<CanvasGroup>();
            instance.groupe.alpha = 0f;
            instance.groupe.interactable = instance.groupe.blocksRaycasts = false;
            instance.fond = Rond("Fond", o.transform, new Color(0f, 0f, 0f, 0.35f));
            instance.anneau = Rond("Anneau", o.transform, Color.white);
            instance.anneau.type = Image.Type.Filled;
            instance.anneau.fillMethod = Image.FillMethod.Radial360;
            instance.anneau.fillOrigin = (int)Image.Origin360.Top;
        }

        static Image Rond(string nom, Transform parent, Color couleur)
        {
            var o = new GameObject(nom, typeof(RectTransform), typeof(Image));
            o.transform.SetParent(parent, false);
            FabriqueUI.Placer((RectTransform)o.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Taille, Taille));
            var image = o.GetComponent<Image>();
            image.sprite = IconesDessinees.Anneau(0.8f);
            image.color = couleur;
            image.raycastTarget = false;
            return image;
        }

        void Update()
        {
            bool visible = Time.unscaledTime - derniereDemande < 0.15f && !InterfaceJeu.EstMasquee;
            groupe.alpha = Mathf.MoveTowards(groupe.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime / 0.15f);
        }
    }
}
