using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // « UN FEEDBACK SI ON SE TROMPE DE BÊTE » (2026-12-21, Benjamin : « si on emmène une bête qui n'est pas demandée ») : une livraison est promise, et une bête
    // trop légère (ou trop jeune) est emmenée (menée, choisie) ou posée dans l'enclos : une croix rouge et son poids sur ce qu'il
    // faut, « 437 kg, min. 500 kg », au-dessus d'elle. Une bonne bête : rien. Au lasso, c'est FicheLasso qui le dit.
    // Dans la remorque : rien (2026-12-23, Benjamin : « je trouve pas ça intuitif de le mettre comme ça, là » : elles flottaient sous le toit, on ne savait pas à qui).
    // Ce qui est demandé : NegociationCommercant.Convient. Créé tout seul au premier commerçant (NegociationCommercant).
    public class RepereMauvaiseBete : MonoBehaviour
    {
        const float Portee = 30f, Hauteur = 2.3f;
        public static readonly Color Rouge = new Color(0.93f, 0.33f, 0.25f), VertClair = new Color(0.56f, 0.82f, 0.36f);

        class Etiquette { public RectTransform cadre; public TMP_Text texte; public int kilos = -1, voulu = -1; }

        static RepereMauvaiseBete instance;
        readonly List<Etiquette> etiquettes = new List<Etiquette>();
        readonly List<(Bovin bete, int voulu)> mauvaises = new List<(Bovin, int)>();
        Canvas canvas;
        float prochainRegard;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        public static void Preparer()
        {
            if (instance) return;
            var o = new GameObject("RepereMauvaiseBete", typeof(Canvas), typeof(CanvasScaler));
            instance = o.AddComponent<RepereMauvaiseBete>();
            instance.canvas = o.GetComponent<Canvas>();
            instance.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            instance.canvas.sortingOrder = 43;
            var mise = o.GetComponent<CanvasScaler>();
            mise.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            mise.referenceResolution = new Vector2(1600f, 900f);
            mise.matchWidthOrHeight = 0.5f;
        }

        void Regarder()
        {
            mauvaises.Clear();
            foreach (var b in Bovin.Toutes)
            {
                if (!b || !b.AuJoueur || b.Sauvage || !NegociationCommercant.Convient(b, out bool bonne, out int voulu, out var enclos) || bonne) continue;
                if (b.Transportee || b.DansLeCheminDuVan) continue;
                if (b.AvecLeJoueur || b.Choisie || (enclos && enclos.Contient(b.transform.position))) mauvaises.Add((b, voulu));
            }
        }

        void LateUpdate()
        {
            if (Time.time >= prochainRegard) { prochainRegard = Time.time + 0.2f; Regarder(); }
            var camera = Camera.main;
            int n = 0;
            if (camera && !InterfaceJeu.EstMasquee)
                foreach (var (bete, voulu) in mauvaises)
                {
                    if (!bete) continue;
                    Vector3 p = bete.transform.position + Vector3.up * Hauteur;
                    if ((p - camera.transform.position).sqrMagnitude > Portee * Portee) continue;
                    Vector3 ecran = camera.WorldToScreenPoint(p);
                    if (ecran.z < 0.5f) continue;
                    if (n == etiquettes.Count) etiquettes.Add(Creer());
                    var e = etiquettes[n++];
                    e.cadre.gameObject.SetActive(true);
                    e.cadre.position = new Vector3(ecran.x, ecran.y, 0f);
                    int kilos = Mathf.FloorToInt(bete.Poids);
                    if (kilos == e.kilos && voulu == e.voulu) continue;
                    e.kilos = kilos;
                    e.voulu = voulu;
                    e.texte.text = Texte(bete, voulu);
                }
            for (int i = n; i < etiquettes.Count; i++) if (etiquettes[i].cadre.gameObject.activeSelf) etiquettes[i].cadre.gameObject.SetActive(false);
        }

        // (« voulu » à 0 : on ne demande pas de vache, ou pas de taureau, en ce moment)
        // (2026-12-21, Benjamin : « comment son poids actuel peut être plus grand que son poids maximum ? » : « 512 / 500 kg » se lisait comme une jauge) :
        // assez lourde, son poids seul ; trop légère, son poids puis, plus petit, le minimum demandé.
        public static string Texte(Bovin b, int voulu) => voulu > 0
            ? $"{Mathf.FloorToInt(b.Poids)} kg" + (b.Poids >= voulu ? "" : $"  <size=78%>{string.Format(Langue.T("min. {0} kg"), voulu)}</size>")
            : Langue.T(b.SexeBete == Bovin.Sexe.Taureau ? "Taureau" : "Vache");

        Etiquette Creer()
        {
            var cadre = StyleRanch.Arrondi(transform, "Mauvaise bête", new Color(0.08f, 0.08f, 0.09f, 0.78f), 3f).rectTransform;
            FabriqueUI.Placer(cadre, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140f, 32f));
            var ligne = cadre.gameObject.AddComponent<HorizontalLayoutGroup>();
            ligne.padding = new RectOffset(10, 12, 4, 5);
            ligne.spacing = 7f;
            ligne.childAlignment = TextAnchor.MiddleCenter;
            ligne.childControlWidth = ligne.childControlHeight = true;
            ligne.childForceExpandWidth = ligne.childForceExpandHeight = false;
            var taille = cadre.gameObject.AddComponent<ContentSizeFitter>();
            taille.horizontalFit = taille.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var croix = FabriqueUI.Panneau(cadre, "Croix", Rouge);
            croix.sprite = IconesBoucher.Croix();
            croix.preserveAspect = true;
            var place = croix.gameObject.AddComponent<LayoutElement>();
            place.preferredWidth = place.preferredHeight = 18f;
            return new Etiquette { cadre = cadre, texte = FabriqueUI.Ligne(cadre, "", 18, Rouge, StyleRanch.Grasse, TextAlignmentOptions.Left, false) };
        }
    }
}
