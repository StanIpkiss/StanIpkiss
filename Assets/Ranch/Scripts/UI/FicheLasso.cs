using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // La bête prise au lasso (2026-12-17, Benjamin : « quand on prend une bête, ça affiche son poids et sa qualité ») : son nom, son poids,
    // sa qualité, sous le viseur, tant qu'elle est au bout de la corde. Demandé à chaque image par le Lasso ; sans demande, il s'efface.
    // Créé tout seul à la première demande (comme RepereCalme).
    public class FicheLasso : MonoBehaviour
    {
        const float HauteurSousViseur = -200f, TempsFondu = 0.15f;

        static FicheLasso instance;
        CanvasGroup groupe;
        TMP_Text nom, poids, qualite;
        Bovin montree;
        int poidsMontre = -1, vouluMontre;
        bool bonneMontree;
        Image verdict;   // une livraison est promise : coche verte, ou croix rouge (2026-12-21, « un feedback si on se trompe de bête »)
        string qualiteMontree;
        float derniereDemande = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        public static void Montrer(Bovin bete)
        {
            var reglages = ReglagesRanch.Charges;
            if (!bete || !reglages) return;
            if (!instance) Creer();
            instance.derniereDemande = Time.unscaledTime;
            // (arrondi en dessous, comme dans la colonne : « 500 kg » veut dire qu'elle les a)
            int kilos = Mathf.FloorToInt(bete.Poids);
            // (2026-12-30, « je n'ai aucun feedback des races ») une bête de race : sa race, et si elle est prête à croiser, à la place de la qualité
            bool prete = false;
            string niveau = bete.Race ? bete.EtatPourCroiser(out prete) : reglages.QualiteElevage(bete);
            bool demandee = NegociationCommercant.Convient(bete, out bool bonne, out int voulu, out _);
            if (!demandee) voulu = -1;
            if (bete == instance.montree && kilos == instance.poidsMontre && niveau == instance.qualiteMontree && voulu == instance.vouluMontre && bonne == instance.bonneMontree) return;
            instance.vouluMontre = voulu;
            instance.bonneMontree = bonne;
            instance.montree = bete;
            instance.poidsMontre = kilos;
            instance.qualiteMontree = niveau;
            instance.nom.text = !bete.Race ? bete.Nom
                : $"{bete.Nom} · {Langue.T(!bete.EstAdulte ? "Veau" : bete.SexeBete == Bovin.Sexe.Vache ? "Vache" : "Taureau")} · {bete.Race.nom}";
            instance.poids.text = demandee ? RepereMauvaiseBete.Texte(bete, voulu) : Langue.T($"{kilos} kg");
            var couleur = bonne ? RepereMauvaiseBete.VertClair : RepereMauvaiseBete.Rouge;
            instance.poids.color = demandee ? couleur : Color.white;
            instance.verdict.gameObject.SetActive(demandee);
            instance.verdict.sprite = bonne ? IconesBoucher.Coche() : IconesBoucher.Croix();
            instance.verdict.color = couleur;
            instance.qualite.text = Langue.T(bete.Race ? niveau : $"Qualité : {niveau}");
            instance.qualite.color = !bete.Race ? Color.white : prete ? RepereMauvaiseBete.VertClair : RepereMauvaiseBete.Rouge;
        }

        static void Creer()
        {
            var o = new GameObject("FicheLasso", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            var canvas = o.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 44;
            var mise = o.GetComponent<CanvasScaler>();
            mise.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            mise.referenceResolution = new Vector2(1600f, 900f);
            mise.matchWidthOrHeight = 0.5f;
            instance = o.AddComponent<FicheLasso>();
            instance.groupe = o.GetComponent<CanvasGroup>();
            instance.groupe.alpha = 0f;
            instance.groupe.interactable = instance.groupe.blocksRaycasts = false;

            // le cadre épouse son contenu : le nom, puis le poids et la qualité sur une ligne
            var cadre = StyleRanch.Arrondi(o.transform, "Cadre", new Color(0.08f, 0.08f, 0.09f, 0.72f), 3f).rectTransform;
            FabriqueUI.Placer(cadre, new Vector2(0.5f, 0.5f), new Vector2(0f, HauteurSousViseur), new Vector2(260f, 72f));
            var pile = cadre.gameObject.AddComponent<VerticalLayoutGroup>();
            pile.padding = new RectOffset(20, 20, 9, 10);
            pile.spacing = 3f;
            Ranger(pile);
            var taille = cadre.gameObject.AddComponent<ContentSizeFitter>();
            taille.horizontalFit = taille.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            instance.nom = FabriqueUI.Ligne(cadre, "", 21, StyleRanch.CremeClair, StyleRanch.Titre, TextAlignmentOptions.Center, false);
            var ligne = FabriqueUI.Rect("Chiffres", cadre).gameObject.AddComponent<HorizontalLayoutGroup>();
            ligne.spacing = 7f;
            Ranger(ligne);
            Icone(ligne.transform, IconesBoucher.Poids());
            instance.poids = FabriqueUI.Ligne(ligne.transform, "", 20, Color.white, StyleRanch.Grasse, TextAlignmentOptions.Left, false);
            instance.verdict = Icone(ligne.transform, IconesBoucher.Croix());
            FabriqueUI.Rect("Espace", ligne.transform).gameObject.AddComponent<LayoutElement>().preferredWidth = 10f;
            Icone(ligne.transform, IconesBoucher.Etoile());
            instance.qualite = FabriqueUI.Ligne(ligne.transform, "", 20, Color.white, StyleRanch.Grasse, TextAlignmentOptions.Left, false);
        }

        static void Ranger(HorizontalOrVerticalLayoutGroup groupe)
        {
            groupe.childAlignment = TextAnchor.MiddleCenter;
            groupe.childControlWidth = groupe.childControlHeight = true;
            groupe.childForceExpandWidth = groupe.childForceExpandHeight = false;
        }

        static Image Icone(Transform parent, Sprite dessin)
        {
            var image = FabriqueUI.Panneau(parent, "Icone", StyleRanch.OrClair);
            image.sprite = dessin;
            image.preserveAspect = true;
            var place = image.gameObject.AddComponent<LayoutElement>();
            place.preferredWidth = place.preferredHeight = 20f;
            return image;
        }

        void Update()
        {
            bool visible = Time.unscaledTime - derniereDemande < 0.15f && !InterfaceJeu.EstMasquee;
            groupe.alpha = Mathf.MoveTowards(groupe.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime / TempsFondu);
        }
    }
}
