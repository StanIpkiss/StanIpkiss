using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // LE REPÈRE DE LA PERSONNE VISÉE (2026-11-30, maquette validée par Benjamin : l'option B, « à la touche » ; Docs/Armes.md) : quand le
    // joueur vise quelqu'un avec un objet qui propose des options sur lui (l'arme), son NOM et un petit LOSANGE or au-dessus de sa tête,
    // et une touche « E » discrète à droite du viseur (il y a des options ; [E] ouvre la colonne, ChoixActions). Aucun texte d'aide.
    // Son canvas à lui, créé à la première demande ; Montrer chaque image, Cacher sinon.
    public static class MarqueCible
    {
        static Canvas canvas;
        static RectTransform repere, touche;
        static TMP_Text nom;
        static CanvasGroup groupe;
        static Suivi suivi;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() { canvas = null; repere = touche = null; nom = null; groupe = null; suivi = null; }

        // Au-dessus de « tete » (un point du monde), le nom ; la touche E près du viseur si « toucheE » (cachée quand la colonne est ouverte).
        public static void Montrer(Vector3 tete, string leNom, bool toucheE, Camera vue)
        {
            if (!canvas) Creer();
            if (!canvas || !vue) return;
            canvas.enabled = true;
            suivi.vu = Time.frameCount;
            Vector3 ecran = vue.WorldToScreenPoint(tete);
            bool devant = ecran.z > 0f;
            repere.gameObject.SetActive(devant);
            if (devant)
            {
                var echelle = canvas.transform.localScale.x > 0f ? canvas.transform.localScale.x : 1f;
                repere.anchoredPosition = new Vector2(ecran.x, ecran.y) / echelle;
            }
            if (nom.text != leNom) nom.text = leNom;
            touche.gameObject.SetActive(toucheE);
        }

        public static void Cacher()
        {
            if (canvas) canvas.enabled = false;
        }

        static void Creer()
        {
            var objet = new GameObject("Repère de la personne visée (canvas)", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            canvas = objet.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 45;
            var mise = objet.GetComponent<CanvasScaler>();
            mise.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            mise.referenceResolution = new Vector2(1920f, 1080f);
            mise.matchWidthOrHeight = 0.5f;
            groupe = objet.GetComponent<CanvasGroup>();
            groupe.blocksRaycasts = groupe.interactable = false;

            // au-dessus de la tête : le nom, puis le losange
            repere = FabriqueUI.Rect("Repère", objet.transform);
            repere.anchorMin = repere.anchorMax = Vector2.zero;
            repere.pivot = new Vector2(0.5f, 0f);
            repere.sizeDelta = new Vector2(320f, 56f);
            nom = FabriqueUI.Texte(repere, "Nom", "", 24, TextAnchor.UpperCenter, new Color(0.97f, 0.97f, 0.96f));
            nom.font = StyleRanch.Titre;
            nom.characterSpacing = 1.5f;
            nom.raycastTarget = false;
            FabriqueUI.Placer(nom.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(320f, 32f));
            FabriqueUI.Contourer(nom, new Color(0f, 0f, 0f, 0.85f));
            var losange = FabriqueUI.Panneau(repere, "Losange", StyleRanch.OrClair);
            losange.raycastTarget = false;
            FabriqueUI.Placer(losange.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(15f, 15f));
            losange.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            // la touche E, discrète, à droite du viseur (là où s'ouvrira la colonne)
            touche = FabriqueUI.Rect("Touche E", objet.transform);
            touche.anchorMin = touche.anchorMax = new Vector2(0.5f, 0.5f);
            touche.pivot = new Vector2(0f, 0.5f);
            touche.sizeDelta = new Vector2(44f, 44f);
            touche.anchoredPosition = new Vector2(42f, 0f);
            var bord = FabriqueUI.Panneau(touche, "Bord", new Color(1f, 1f, 1f, 0.75f));
            bord.raycastTarget = false;
            FabriqueUI.Etirer(bord.rectTransform);
            var fond = FabriqueUI.Panneau(touche, "Fond", new Color(0.075f, 0.08f, 0.09f, 0.85f));
            fond.raycastTarget = false;
            FabriqueUI.Etirer(fond.rectTransform, 2f);
            var lettre = FabriqueUI.Texte(touche, "E", "E", 24, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.85f));
            lettre.font = StyleRanch.Grasse;
            lettre.raycastTarget = false;
            FabriqueUI.Etirer(lettre.rectTransform);

            suivi = objet.AddComponent<Suivi>();
        }

        // Plus montré depuis une image (l'arme rangée, un autre écran) : caché.
        class Suivi : MonoBehaviour
        {
            public int vu;
            void LateUpdate()
            {
                if (canvas && canvas.enabled && Time.frameCount > vu + 1) canvas.enabled = false;
            }
        }
    }
}
