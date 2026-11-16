using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Le repère du sprint (CourseSprint), en haut au centre. Le rond : gris (aller à la ligne), rouge (le feu), puis sombre pendant la course, avec l'ordre dedans, en toutes lettres
    // (Benjamin, 2026-11-04 : pas, trot, galop). L'anneau qui se vide : le temps pour répondre ; mot vert : l'allure est bonne, à tenir. Au-dessus, les tours ;
    // en dessous, les chances (rouges une fois perdues), puis le chrono rouge hors de la piste. Le rond clignote rouge à une erreur. Créé tout seul à la première demande (un canvas par-dessus le jeu), comme Objectifs.
    public class RepereSprint : MonoBehaviour
    {
        const float Taille = 96f, DureeErreur = 0.45f;
        const int TailleMot = 22, TailleChrono = 40;
        static readonly string[] Mots = { "Pas", "Trot", "Galop" };
        static readonly Color Rouge = new Color(1f, 0.25f, 0.2f), Vert = new Color(0.4f, 0.95f, 0.4f), Gris = new Color(1f, 1f, 1f, 0.35f), Sombre = new Color(0f, 0f, 0f, 0.6f);

        static RepereSprint instance;
        CanvasGroup groupe;
        Image rond, anneau;
        Image[] tours, chances;
        TextMeshProUGUI mot, chrono;
        float derniereDemande = -1f, finErreur;
        int erreursVues;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        // `feu` -1 : aller à la ligne, 0 : rouge, 1 : la course ; `ordre` 0 pas, 1 trot, 2 galop ; `temps` 1 à 0 ; `tenu` : l'allure demandée est atteinte.
        public static void Montrer(int feu, int ordre, float temps, bool tenu, int toursFaits, int toursTotal, int erreurs, int chancesTotal, float horsPiste = -1f)
        {
            if (!instance) Creer(toursTotal, chancesTotal);
            instance.derniereDemande = Time.unscaledTime;
            bool course = feu > 0;
            if (erreurs > instance.erreursVues) instance.finErreur = Time.unscaledTime + DureeErreur;
            instance.erreursVues = erreurs;
            bool flash = Time.unscaledTime < instance.finErreur;
            instance.rond.color = flash ? Rouge : feu < 0 ? Gris : feu == 0 ? Rouge : Sombre;
            instance.anneau.enabled = course;
            instance.anneau.fillAmount = temps;
            instance.mot.enabled = course;
            instance.mot.text = Langue.T(Mots[ordre]);
            instance.mot.color = tenu ? Vert : Color.white;
            instance.chrono.enabled = horsPiste >= 0f;
            if (horsPiste >= 0f) instance.chrono.text = horsPiste.ToString("0.0");
            for (int i = 0; i < instance.tours.Length; i++)
            {
                instance.tours[i].enabled = course;
                instance.tours[i].color = i < toursFaits ? Vert : Gris;
            }
            for (int i = 0; i < instance.chances.Length; i++)
            {
                instance.chances[i].enabled = course;
                instance.chances[i].color = i < erreurs ? Rouge : Color.white;
            }
        }

        static Image Creer(string nom, Transform parent, Sprite sprite, Vector2 position, Vector2 taille)
        {
            var o = new GameObject(nom, typeof(RectTransform), typeof(Image));
            o.transform.SetParent(parent, false);
            FabriqueUI.Placer((RectTransform)o.transform, new Vector2(0.5f, 0.5f), position, taille);
            var image = o.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        // Une rangée de petits points, centrée.
        static Image[] Points(string nom, Transform parent, int nombre, float y)
        {
            const float Pas = 16f, Point = 10f;
            var points = new Image[nombre];
            for (int i = 0; i < nombre; i++)
                points[i] = Creer(nom, parent, IconesDessinees.Cercle(), new Vector2((i - (nombre - 1) / 2f) * Pas, y), new Vector2(Point, Point));
            return points;
        }

        static void Creer(int nombreTours, int nombreChances)
        {
            var o = new GameObject("RepereSprint", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            var canvas = o.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 44;
            var scaler = o.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            instance = o.AddComponent<RepereSprint>();
            instance.groupe = o.GetComponent<CanvasGroup>();
            instance.groupe.alpha = 0f;
            instance.groupe.interactable = instance.groupe.blocksRaycasts = false;
            var racine = FabriqueUI.Rect("Repere", o.transform);
            FabriqueUI.Placer(racine, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(Taille, Taille));
            instance.rond = Creer("Rond", racine, IconesDessinees.Cercle(), Vector2.zero, new Vector2(Taille, Taille));
            instance.anneau = Creer("Anneau", racine, IconesDessinees.Anneau(0.85f), Vector2.zero, new Vector2(Taille, Taille));
            instance.anneau.color = Color.white;
            instance.anneau.type = Image.Type.Filled;
            instance.anneau.fillMethod = Image.FillMethod.Radial360;
            instance.anneau.fillOrigin = (int)Image.Origin360.Top;
            instance.mot = FabriqueUI.Texte(racine, "Ordre", Mots[0], TailleMot, TextAnchor.MiddleCenter, Color.white);
            FabriqueUI.Etirer(instance.mot.rectTransform);
            instance.mot.raycastTarget = false;
            instance.chrono = FabriqueUI.Texte(racine, "Chrono", "", TailleChrono, TextAnchor.MiddleCenter, Rouge);
            FabriqueUI.Placer(instance.chrono.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -Taille * 0.5f - 52f), new Vector2(160f, 60f));
            FabriqueUI.Contourer(instance.chrono, Color.black);
            instance.chrono.raycastTarget = false;
            instance.tours = Points("Tour", racine, nombreTours, Taille * 0.5f + 14f);
            instance.chances = Points("Chance", racine, nombreChances, -Taille * 0.5f - 14f);
        }

        void Update()
        {
            bool visible = Time.unscaledTime - derniereDemande < 0.15f && !InterfaceJeu.EstMasquee;
            groupe.alpha = Mathf.MoveTowards(groupe.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime / 0.2f);
        }
    }
}
