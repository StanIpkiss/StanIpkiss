using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // L'appli du PC du ranch (2026-11-22, maquette validée par Benjamin « PC du ranch » ; Docs/Ferme.md). En haut : le nom de la
    // propriété, le jour et l'heure, l'argent, « Fermer ». À gauche : les deux catégories.
    // - RANCH (2026-12-08, Benjamin : « un seul endroit où on peut organiser le terrain », plan validé) : la vue iso du ranch, toujours ;
    //   le STOCK en colonne à gauche (Poser / Prendre, et « Vendre X $ » pour ce qui est acheté et pas posé) ; un clic sur un élément
    //   posé ouvre SON MENU à côté de lui : Déplacer, Ranger au stock, Vendre +X $ (grisés avec la raison quand c'est impossible).
    // - SALARIÉS : ce qu'il reste à payer aujourd'hui (« Tout payer »), puis une carte par salarié : son état, sa loyauté, ses tâches,
    //   « Payer » et « Gérer » (la vue iso et ses tâches : VueTachesPC).
    // - LIVRAISON (2026-12-28, seulement dans la boucle complète) : son convoi, ses hommes, leurs armes (PageLivraison).
    // Créée par code par le PC (PosteDeGestion) à sa première ouverture.
    public partial class EcranPC : MonoBehaviour
    {
        const float HauteurHaut = 58f, LargeurCote = 96f, DureeFondu = 0.2f;
        // La taille de l'écran de l'appli, en points (16:10 environ, comme la dalle du moniteur : 54 × 34 cm). Plus petite = tout paraît
        // plus gros sur le moniteur (2026-11-22, Benjamin : « grossir un peu l'interface » : 1430 × 900 → 1144 × 720, +25 %).
        const float LargeurEcran = 1144f, HauteurEcran = 720f;

        PosteDeGestion poste;
        RectTransform racine, contenu;
        CanvasGroup groupe;
        Image fondContenu;
        RawImage imageVue;
        VisagesPC visages;
        TMP_Text titre, jourHeure, argent;
        enum Onglet { Ranch, Salaries, Livraison }
        (Button bouton, Image fond, Image icone, TMP_Text nom) ongletRanch, ongletSalaries, ongletLivraison;
        PageLivraison pageLivraison;
        bool surLivraison;   // (le mode Écran montre les salariés, ou la livraison)
        GameObject colonneStock, pageSalaries;
        // (2026-12-08) la confirmation d'une vente : « Vendre … pour … $ ? » Oui / Non
        GameObject fenetreVente;
        TMP_Text questionVente;
        public VueTachesPC Taches { get; private set; }

        // la vue iso : le bouton retour (tâches d'un salarié), et le bandeau du haut (pendant qu'on pose ou déplace)
        Button boutonRetour;
        GameObject bandeau;
        TMP_Text texteBandeau;

        public static EcranPC Creer(Transform canvas, PosteDeGestion poste)
        {
            var objet = new GameObject("EcranPC", typeof(RectTransform));
            objet.layer = LayerMask.NameToLayer("UI");
            var ecran = objet.AddComponent<EcranPC>();
            ecran.poste = poste;
            ecran.Construire(canvas);
            return ecran;
        }

        // ───── La construction ─────

        void Construire(Transform canvas)
        {
            racine = (RectTransform)transform;
            racine.SetParent(canvas, false);
            // une taille fixe, comme un vrai écran (aux proportions de la dalle du moniteur), mise à l'échelle sur elle (PlacerSurLeMoniteur)
            racine.anchorMin = racine.anchorMax = racine.pivot = new Vector2(0.5f, 0.5f);
            racine.sizeDelta = new Vector2(LargeurEcran, HauteurEcran);
            groupe = gameObject.AddComponent<CanvasGroup>();

            // le fond des pages (caché pendant la vue iso)
            contenu = FabriqueUI.Rect("Contenu", racine);
            FabriqueUI.Etirer(contenu);
            contenu.offsetMin = new Vector2(LargeurCote, 0f);
            contenu.offsetMax = new Vector2(0f, -HauteurHaut);
            fondContenu = contenu.gameObject.AddComponent<Image>();
            fondContenu.color = KitPC.Papier;
            // l'image de la vue iso (la caméra de la vue y dessine), au fond : les panneaux passent par-dessus
            imageVue = FabriqueUI.Rect("Vue", contenu).gameObject.AddComponent<RawImage>();
            FabriqueUI.Etirer(imageVue.rectTransform);
            imageVue.raycastTarget = false;
            imageVue.enabled = false;
            // qui s'occupe de quoi, sur la vue (sous les panneaux)
            visages = VisagesPC.Creer(contenu, poste);

            // la barre du haut
            var haut = FabriqueUI.Panneau(racine, "Haut", KitPC.Carte);
            haut.raycastTarget = true;
            var rh = haut.rectTransform;
            rh.anchorMin = new Vector2(0f, 1f);
            rh.anchorMax = Vector2.one;
            rh.pivot = new Vector2(0.5f, 1f);
            rh.sizeDelta = new Vector2(0f, HauteurHaut);
            rh.anchoredPosition = Vector2.zero;
            var trait = FabriqueUI.Panneau(haut.transform, "Trait", KitPC.Filet);
            trait.rectTransform.anchorMin = Vector2.zero;
            trait.rectTransform.anchorMax = new Vector2(1f, 0f);
            trait.rectTransform.sizeDelta = new Vector2(0f, 1.5f);
            var rangee = KitPC.Rangee(haut.transform, "Rangee", 26f);
            FabriqueUI.Etirer(rangee);
            rangee.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(24, 18, 0, 0);
            titre = KitPC.Texte(rangee, "Titre", "", 21f, KitPC.Encre, StyleRanch.Titre);
            KitPC.Taille(titre, -1f, HauteurHaut, true);
            jourHeure = KitPC.Texte(rangee, "Jour", "", 16f, KitPC.Brun, StyleRanch.Grasse);
            argent = KitPC.Texte(rangee, "Argent", "", 16f, KitPC.Brun, StyleRanch.Grasse);
            var fermer = KitPC.Bouton(rangee, "Fermer", "Fermer", KitPC.Papier, 15f, 38f, 110f);
            fermer.bouton.onClick.AddListener(() => { if (!Retenir()) poste.Fermer(); });

            // la barre de gauche : les deux catégories
            var cote = FabriqueUI.Panneau(racine, "Categories", KitPC.Barre);
            cote.raycastTarget = true;
            var rc = cote.rectTransform;
            rc.anchorMin = Vector2.zero;
            rc.anchorMax = new Vector2(0f, 1f);
            rc.pivot = new Vector2(0f, 0.5f);
            rc.offsetMin = Vector2.zero;
            rc.offsetMax = new Vector2(LargeurCote, -HauteurHaut);
            var pileCote = KitPC.Pile(cote.transform, "Onglets", 10f, new RectOffset(10, 10, 16, 0));
            FabriqueUI.Etirer(pileCote);
            ongletRanch = Onglet_(pileCote, "Ranch", IconesBoucher.Stock(), Onglet.Ranch);
            ongletSalaries = Onglet_(pileCote, "Salariés", IconesBoucher.Bovin(), Onglet.Salaries);
            ongletSalaries.icone.sprite = IconesDessinees.Main();
            ongletLivraison = Onglet_(pileCote, "Livraison", IconesBoucher.Bovin(), Onglet.Livraison);

            pageSalaries = ConstruireSalaries(contenu);
            if (PageLivraison.Disponible) pageLivraison = PageLivraison.Creer(contenu, poste);
            colonneStock = ConstruireColonneStock(contenu);

            // la vue iso : le bouton retour en haut à gauche (tâches d'un salarié), le bandeau en haut au milieu
            var retour = KitPC.Bouton(contenu, "Retour", "← Salariés", KitPC.Carte, 16f, 42f, 170f);
            boutonRetour = retour.bouton;
            FabriqueUI.Placer((RectTransform)boutonRetour.transform, new Vector2(0f, 1f), new Vector2(18f, -16f), new Vector2(170f, 42f));
            boutonRetour.onClick.AddListener(RetourDepuisVue);

            var fondBandeau = KitPC.Panneau(contenu, "Bandeau", KitPC.Carte, KitPC.Filet);
            fondBandeau.raycastTarget = true;
            bandeau = fondBandeau.gameObject;
            var rb = fondBandeau.rectTransform;
            // au milieu de la vue qui reste à droite de la colonne du stock
            FabriqueUI.Placer(rb, new Vector2(0.5f, 1f), new Vector2(LargeurColonne * 0.5f, -14f), new Vector2(460f, 50f));
            var ligneBandeau = KitPC.Rangee(fondBandeau.transform, "Ligne", 12f);
            FabriqueUI.Etirer(ligneBandeau);
            ligneBandeau.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(20, 7, 6, 6);
            texteBandeau = KitPC.Texte(ligneBandeau, "Texte", "", 17f, KitPC.Encre, StyleRanch.Grasse);
            texteBandeau.textWrappingMode = TextWrappingModes.NoWrap;
            texteBandeau.overflowMode = TextOverflowModes.Ellipsis;
            KitPC.Taille(texteBandeau, -1f, 38f, true);
            var annuler = KitPC.Bouton(ligneBandeau, "Annuler", "Retour", KitPC.Carte, 15f, 38f, 120f);
            annuler.bouton.onClick.AddListener(() => poste.AnnulerPose());

            ConstruireTouches(contenu);
            ConstruireMenu(contenu);
            ConstruireMenuTravail(contenu);
            Taches = VueTachesPC.Creer(contenu, poste);
            // le retour reste par-dessus la vue des tâches
            boutonRetour.transform.SetAsLastSibling();
            ConstruireFenetreVente();
            gameObject.SetActive(false);
        }

        (Button, Image, Image, TMP_Text) Onglet_(Transform parent, string nom, Sprite icone, Onglet cible)
        {
            var bouton = FabriqueUI.Bouton(parent, nom, "", 13, KitPC.Barre);
            KitPC.Taille(bouton, -1f, 76f);
            var fond = bouton.image;
            fond.sprite = IconesDessinees.Arrondi();
            fond.type = Image.Type.Sliced;
            fond.pixelsPerUnitMultiplier = 2.4f;
            var libelle = bouton.GetComponentInChildren<TMP_Text>();
            libelle.font = StyleRanch.Grasse;
            libelle.fontSize = 14f;
            libelle.alignment = TextAlignmentOptions.Bottom;
            libelle.margin = new Vector4(0f, 0f, 0f, 9f);
            libelle.text = Langue.T(nom);
            var image = FabriqueUI.Panneau(bouton.transform, "Icone", Color.white);
            image.sprite = icone;
            image.preserveAspect = true;
            FabriqueUI.Placer(image.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(30f, 30f));
            var couleurs = bouton.colors;
            couleurs.highlightedColor = new Color(1.25f, 1.2f, 1.15f);
            bouton.colors = couleurs;
            SonsInterface.Brancher(bouton);
            bouton.onClick.AddListener(() =>
            {
                Taches.Cacher();
                surLivraison = cible == Onglet.Livraison;
                // « Ranch » : la vue du ranch et son stock (2026-12-08) ; « Salariés » : la page des salariés (le mode Écran)
                if (cible == Onglet.Ranch)
                {
                    if (poste.Mode == PosteDeGestion.ModePC.Taches) poste.RevenirEcran();
                    poste.OuvrirRanch();
                }
                else if (poste.Mode != PosteDeGestion.ModePC.Ecran) poste.RevenirEcran();
                groupe.alpha = Mathf.Min(groupe.alpha, 0.6f);
            });
            return (bouton, fond, image, libelle);
        }

        // Une page qui défile : son contenu, une pile verticale avec ses marges.
        static RectTransform PageQuiDefile(Transform parent, string nom, out GameObject page, RectOffset marges = null, float espace = 16f)
        {
            var vue = FabriqueUI.Rect(nom, parent);
            FabriqueUI.Etirer(vue);
            page = vue.gameObject;
            vue.gameObject.AddComponent<RectMask2D>();
            vue.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);
            var pile = KitPC.Pile(vue, "Pile", espace, marges ?? new RectOffset(30, 30, 24, 30));
            pile.anchorMin = new Vector2(0f, 1f);
            pile.anchorMax = Vector2.one;
            pile.pivot = new Vector2(0.5f, 1f);
            pile.sizeDelta = Vector2.zero;
            pile.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var defile = vue.gameObject.AddComponent<ScrollRect>();
            defile.viewport = vue;
            defile.content = pile;
            defile.horizontal = false;
            defile.movementType = ScrollRect.MovementType.Clamped;
            defile.scrollSensitivity = 35f;
            return pile;
        }

        // L'en-tête d'une page : son titre, une précision, et à droite un bouton (facultatif).
        static (TMP_Text sous, RectTransform droite) Entete(Transform pile, string nom)
        {
            var ligne = KitPC.Rangee(pile, "Entete", 16f, 44f);
            var t = KitPC.Texte(ligne, "Titre", nom, 30f, KitPC.Encre, StyleRanch.Titre);
            var sous = KitPC.Texte(ligne, "Sous", "", 16f, KitPC.Brun, StyleRanch.Grasse);
            KitPC.Taille(sous, -1f, -1f, true);
            var droite = KitPC.Rangee(ligne, "Droite", 10f);
            return (sous, droite);
        }

        // ───── RANCH : la colonne du stock (2026-12-08) ─────

        // La largeur de la colonne du stock, à gauche de la vue (PosteDeGestion.PartColonneStock : la part de la vue qu'elle cache).
        const float LargeurColonne = 282f;

        TMP_Text sousStock, stockVide;
        RectTransform listeStock;
        string formeStock;

        // Les choses du stock regroupées par nom (même image, même description), avec leur nombre.
        class Groupe
        {
            public string nom, description, categorie;
            public Sprite image;
            public readonly List<PosteDeGestion.EntreeStock> entrees = new List<PosteDeGestion.EntreeStock>();
        }

        GameObject ConstruireColonneStock(Transform parent)
        {
            var fond = KitPC.Panneau(parent, "ColonneStock", KitPC.Papier, KitPC.Filet);
            fond.raycastTarget = true;
            var r = fond.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 0.5f);
            r.offsetMin = Vector2.zero;
            r.offsetMax = new Vector2(LargeurColonne, 0f);

            var tete = KitPC.Rangee(fond.transform, "Tete", 10f);
            FabriqueUI.Placer(tete, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(LargeurColonne - 32f, 44f));
            KitPC.Taille(KitPC.Texte(tete, "Titre", poste.Foret ? "Construire" : "Stock", 24f, KitPC.Encre, StyleRanch.Titre), -1f, 44f);
            sousStock = KitPC.Texte(tete, "Sous", "", 14f, KitPC.Brun, StyleRanch.Grasse, TextAlignmentOptions.Right);
            KitPC.Taille(sousStock, -1f, 44f, true);

            var zone = FabriqueUI.Rect("Liste", fond.transform);
            FabriqueUI.Etirer(zone);
            zone.offsetMax = new Vector2(0f, -56f);
            var pile = PageQuiDefile(zone, "Defile", out _, new RectOffset(12, 12, 4, 16), 8f);
            listeStock = pile;
            if (poste.Foret) ConstruireCartes(pile);   // (EcranConstruire : les constructions d'abord, le stock dessous)
            stockVide = KitPC.Texte(pile, "Vide", "Ton stock est vide", 16f, KitPC.Brun, StyleRanch.Grasse, TextAlignmentOptions.Left, 34f);
            return fond.gameObject;
        }

        List<Groupe> Groupes()
        {
            var groupes = new List<Groupe>();
            foreach (var entree in poste.Stock())
            {
                poste.Decrire(entree, out var nom, out var description, out var image, out var categorie);
                var g = groupes.Find(x => x.nom == nom);
                if (g == null) groupes.Add(g = new Groupe { nom = nom, description = description, image = image, categorie = categorie });
                g.entrees.Add(entree);
            }
            // rangés par catégorie (dans l'ordre où elles arrivent), chacune sous son titre
            var categories = new List<string>();
            foreach (var g in groupes) if (!categories.Contains(g.categorie)) categories.Add(g.categorie);
            groupes.Sort((a, b) => categories.IndexOf(a.categorie).CompareTo(categories.IndexOf(b.categorie)));
            return groupes;
        }

        void RafraichirStock()
        {
            var groupes = Groupes();
            int total = 0;
            foreach (var g in groupes) total += g.entrees.Count;
            if (poste.Foret) RafraichirCartes();
            else KitPC.Ecrire(sousStock, total == 0 ? "" : total == 1 ? "1 à poser" : $"{total} à poser");
            KitPC.Montrer(stockVide, total == 0 && !poste.Foret);

            // les lignes : refaites seulement si le stock change
            // (2026-12-07 : la description aussi : un stock de foin dont la quantité baisse garde le même nom et le même nombre)
            var cle = new System.Text.StringBuilder();
            foreach (var g in groupes) cle.Append('|').Append(g.nom).Append('×').Append(g.entrees.Count).Append(':').Append(g.description);
            if (cle.ToString() == formeStock) return;
            formeStock = cle.ToString();
            for (int i = listeStock.childCount - 1; i >= 0; i--)
                if (listeStock.GetChild(i) != stockVide.transform && listeStock.GetChild(i) != cartesConstruire) Destroy(listeStock.GetChild(i).gameObject);
            string categorie = null;
            foreach (var g in groupes)
            {
                if (g.categorie != categorie)
                {
                    categorie = g.categorie;
                    KitPC.Rubrique(listeStock, categorie, 24f);
                }
                LigneStock(g);
            }
        }

        // Une chose du stock : image, nom × nombre, description ; « Poser » (ou « Prendre »), et « Vendre X $ » si elle se revend.
        void LigneStock(Groupe g)
        {
            var carte = KitPC.Panneau(listeStock, "Objet", KitPC.Carte, KitPC.Filet);
            var pile = KitPC.Pile(carte.transform, "Pile", 6f, new RectOffset(10, 10, 9, 10));
            FabriqueUI.Etirer(pile);
            KitPC.Taille(carte, -1f, 118f);

            var haut = KitPC.Rangee(pile, "Haut", 10f, 54f);
            var vignette = StyleRanch.Arrondi(haut, "Vignette", KitPC.Beige, 3f);
            KitPC.Taille(vignette, 54f, 54f);
            var image = FabriqueUI.Panneau(vignette.transform, "Image", Color.white);
            image.sprite = g.image;
            image.enabled = g.image;
            image.preserveAspect = true;
            FabriqueUI.Etirer(image.rectTransform, 5f);
            var textes = KitPC.Pile(haut, "Textes", 0f);
            KitPC.Taille(textes, -1f, -1f, true);
            var nom = KitPC.Texte(textes, "Nom", g.entrees.Count > 1 ? $"{Langue.T(g.nom)} × {g.entrees.Count}" : g.nom, 15f, KitPC.Encre,
                StyleRanch.Grasse, TextAlignmentOptions.Left, 22f);
            nom.textWrappingMode = TextWrappingModes.NoWrap;
            nom.overflowMode = TextOverflowModes.Ellipsis;
            var description = KitPC.Texte(textes, "Description", g.description, 12.5f, KitPC.Brun, null, TextAlignmentOptions.TopLeft, 32f);
            description.overflowMode = TextOverflowModes.Ellipsis;

            var premiere = g.entrees[0];
            int prixVente = Revente.PrixEnStock(premiere);
            var boutons = KitPC.Rangee(pile, "Boutons", 6f, 34f, true);
            var poser = KitPC.Bouton(boutons, "Poser", premiere.objet > 0 ? "Prendre" : "Poser", KitPC.Vert, 14.5f, 34f);
            poser.bouton.onClick.AddListener(() => poste.PoserDepuisStock(premiere));
            if (prixVente > 0)
            {
                var vendre = KitPC.Bouton(boutons, "Vendre", $"Vendre {prixVente} $", KitPC.Or, 14f, 34f);
                vendre.bouton.onClick.AddListener(() => poste.ProposerVente(premiere));
            }
        }

        // ───── RANCH : les touches, en bas de la vue (2026-12-22, Benjamin : « qu'il y ait des touches, qu'on comprenne à l'écran comment
        // orienter l'objet ») : bouger dans la vue, toujours ; au-dessus, ce qu'on peut faire de ce qu'on tient. ─────

        enum BoutonSouris { Gauche, Droit, Molette }
        GameObject touchesVue, touchesPose, toucheTourner;
        TMP_Text lettreTourner;

        void ConstruireTouches(Transform parent)
        {
            touchesVue = BarreTouches(parent, "TouchesVue", 12f, 40f, 22f);
            Souris(Touche(touchesVue.transform, "Déplacer la vue", 14f), BoutonSouris.Gauche, true, 0.85f);
            Souris(Touche(touchesVue.transform, "Tourner la vue", 14f), BoutonSouris.Droit, true, 0.85f);
            Souris(Touche(touchesVue.transform, "Zoomer", 14f), BoutonSouris.Molette, false, 0.85f);

            touchesPose = BarreTouches(parent, "TouchesPose", 60f, 52f, 28f);
            Souris(Touche(touchesPose.transform, "Poser", 17f), BoutonSouris.Gauche, false, 1f);
            var tourner = Touche(touchesPose.transform, "Tourner", 17f);
            toucheTourner = tourner.gameObject;
            var carre = KitPC.Panneau(tourner, "Touche", KitPC.Papier, KitPC.Encre, 2.4f);
            KitPC.Taille(carre, 34f, 34f);
            carre.transform.SetAsFirstSibling();
            lettreTourner = KitPC.Texte(carre.transform, "Lettre", "", 19f, KitPC.Encre, StyleRanch.Grasse, TextAlignmentOptions.Center);
            FabriqueUI.Etirer(lettreTourner.rectTransform);
            Souris(Touche(touchesPose.transform, "Annuler", 17f), BoutonSouris.Droit, false, 1f);
        }

        // Une barre à la largeur de ce qu'elle contient, au milieu de la vue qui reste à droite du stock. Elle n'arrête pas la souris.
        static GameObject BarreTouches(Transform parent, string nom, float bas, float hauteur, float espace)
        {
            var fond = KitPC.Panneau(parent, nom, KitPC.Carte, KitPC.Filet);
            fond.raycastTarget = false;
            FabriqueUI.Placer(fond.rectTransform, new Vector2(0.5f, 0f), new Vector2(LargeurColonne * 0.5f, bas), new Vector2(100f, hauteur));
            var rangee = fond.gameObject.AddComponent<HorizontalLayoutGroup>();
            rangee.spacing = espace;
            rangee.padding = new RectOffset(18, 18, 0, 0);
            rangee.childAlignment = TextAnchor.MiddleCenter;
            rangee.childControlWidth = rangee.childControlHeight = true;
            rangee.childForceExpandWidth = rangee.childForceExpandHeight = false;
            fond.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            return fond.gameObject;
        }

        // Une touche et ce qu'elle fait (le dessin de la touche s'ajoute devant).
        static RectTransform Touche(Transform barre, string effet, float taille)
        {
            var ligne = KitPC.Rangee(barre, effet, 8f);
            KitPC.Texte(ligne, "Effet", effet, taille, KitPC.Encre, StyleRanch.Grasse).textWrappingMode = TextWrappingModes.NoWrap;
            return ligne;
        }

        // Une petite souris, le bouton à utiliser en couleur ; « glisser » : une flèche de chaque côté (bouton maintenu, on bouge la souris).
        static void Souris(RectTransform ligne, BoutonSouris bouton, bool glisser, float echelle)
        {
            const float L = 22f, H = 32f;
            float cote = glisser ? 12f : 0f;
            var place = FabriqueUI.Rect("Souris", ligne);
            place.SetAsFirstSibling();
            KitPC.Taille(place, (L + cote * 2f) * echelle, H * echelle);
            var corps = KitPC.Panneau(place, "Corps", KitPC.Papier, KitPC.Encre, 1.6f);
            corps.raycastTarget = false;
            var milieu = new Vector2(0.5f, 0.5f);
            FabriqueUI.Placer(corps.rectTransform, milieu, Vector2.zero, new Vector2(L, H));
            corps.rectTransform.localScale = Vector3.one * echelle;
            if (bouton != BoutonSouris.Molette)
            {
                var clic = StyleRanch.Arrondi(corps.transform, "Bouton", KitPC.Vert, 5f);
                clic.raycastTarget = false;
                FabriqueUI.Placer(clic.rectTransform, milieu, new Vector2(bouton == BoutonSouris.Gauche ? -4.7f : 4.7f, 6.5f), new Vector2(7.5f, 12f));
            }
            var molette = StyleRanch.Arrondi(corps.transform, "Molette", bouton == BoutonSouris.Molette ? KitPC.Vert : KitPC.Encre, 7f);
            molette.raycastTarget = false;
            FabriqueUI.Placer(molette.rectTransform, milieu, new Vector2(0f, 6.5f), bouton == BoutonSouris.Molette ? new Vector2(6f, 12f) : new Vector2(1.5f, 12f));
            if (!glisser) return;
            for (int sens = -1; sens <= 1; sens += 2)
            {
                var fleche = KitPC.Texte(corps.transform, "Fleche", sens < 0 ? "‹" : "›", 20f, KitPC.Vert, StyleRanch.Grasse, TextAlignmentOptions.Center);
                FabriqueUI.Placer(fleche.rectTransform, milieu, new Vector2(sens * (L * 0.5f + 7f), 1f), new Vector2(12f, 28f));
            }
        }

        void RafraichirTouches(bool ranch)
        {
            KitPC.Montrer(touchesVue, ranch);
            bool pose = ranch && poste.EnTrainDePoser;
            KitPC.Montrer(touchesPose, pose);
            if (!pose) return;
            KitPC.Montrer(toucheTourner, poste.PeutTourner);
            KitPC.Ecrire(lettreTourner, poste.ToucheTourner);
        }

        // ───── RANCH : le menu d'un élément posé (2026-12-08) ─────

        RectTransform menu;
        TMP_Text titreMenu, detailMenu, refusRanger, refusVendre;
        Button boutonRanger, boutonVendre;
        TMP_Text libelleVendre;

        void ConstruireMenu(Transform parent)
        {
            var fond = KitPC.Panneau(parent, "MenuElement", KitPC.Carte, KitPC.Filet);
            fond.raycastTarget = true;
            menu = fond.rectTransform;
            menu.anchorMin = menu.anchorMax = new Vector2(0.5f, 0.5f);
            menu.pivot = new Vector2(0f, 1f);
            var pile = fond.gameObject.AddComponent<VerticalLayoutGroup>();
            pile.spacing = 6f;
            pile.padding = new RectOffset(14, 14, 12, 14);
            pile.childControlWidth = pile.childControlHeight = true;
            pile.childForceExpandWidth = true;
            pile.childForceExpandHeight = false;
            var taille = fond.gameObject.AddComponent<ContentSizeFitter>();
            taille.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            menu.sizeDelta = new Vector2(250f, 10f);

            titreMenu = KitPC.Texte(menu, "Titre", "", 19f, KitPC.Encre, StyleRanch.Titre, TextAlignmentOptions.Left, 26f);
            titreMenu.textWrappingMode = TextWrappingModes.NoWrap;
            titreMenu.overflowMode = TextOverflowModes.Ellipsis;
            detailMenu = KitPC.Texte(menu, "Detail", "", 13.5f, KitPC.Brun, StyleRanch.Grasse, TextAlignmentOptions.Left, 20f);
            detailMenu.textWrappingMode = TextWrappingModes.NoWrap;
            detailMenu.overflowMode = TextOverflowModes.Ellipsis;

            var deplacer = KitPC.Bouton(menu, "Deplacer", "Déplacer", KitPC.Vert, 15f, 38f);
            deplacer.bouton.onClick.AddListener(() => poste.DeplacerDepuisMenu());
            var ranger = KitPC.Bouton(menu, "Ranger", "Ranger au stock", KitPC.Papier, 15f, 38f);
            boutonRanger = ranger.bouton;
            boutonRanger.onClick.AddListener(() => poste.RangerDepuisMenu());
            refusRanger = KitPC.Texte(menu, "RefusRanger", "", 12.5f, KitPC.Rouge, StyleRanch.Grasse, TextAlignmentOptions.Left, 18f);
            var vendre = KitPC.Bouton(menu, "Vendre", "", KitPC.Or, 15f, 38f);
            boutonVendre = vendre.bouton;
            libelleVendre = vendre.libelle;
            boutonVendre.onClick.AddListener(() => poste.VendreDepuisMenu());
            refusVendre = KitPC.Texte(menu, "RefusVendre", "", 12.5f, KitPC.Rouge, StyleRanch.Grasse, TextAlignmentOptions.Left, 18f);
            // (2026-12-08, Benjamin : « on peut pas faire retour quand on sélectionne un objet »)
            var retour = KitPC.Bouton(menu, "Retour", "Retour", KitPC.Carte, 15f, 38f);
            retour.bouton.onClick.AddListener(() => poste.FermerMenu());
            menu.gameObject.SetActive(false);
        }

        static string Majuscule(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        void RafraichirMenu(bool vue)
        {
            var e = poste.ElementDuMenu;
            bool visible = vue && e && poste.QuestionVente == null && !poste.EnTrainDePoser;
            KitPC.Montrer(menu, visible);
            if (!visible) return;

            KitPC.Ecrire(titreMenu, Majuscule(Langue.T(e.Nom)));
            var paturage = e.GetComponent<Paturage>();
            var poulailler = e.GetComponent<Poulailler>();
            string detail = paturage ? $"{ZoneRanch.BetesDans(paturage)} / {paturage.CapaciteBetes} bêtes"
                : poulailler ? (poulailler.NombreDePoules == 1 ? "1 poule dedans" : $"{poulailler.NombreDePoules} poules dedans")
                : e.Description;
            KitPC.Ecrire(detailMenu, detail ?? "");
            KitPC.Montrer(detailMenu, !string.IsNullOrEmpty(detail));

            // ranger : grisé avec sa raison
            string refusR = ZoneRanch.RefusStock(e);
            boutonRanger.interactable = refusR == null;
            KitPC.Ecrire(refusRanger, refusR == null ? "" : Majuscule(Langue.T(refusR)));
            KitPC.Montrer(refusRanger, refusR != null);
            // vendre : son prix, ou grisé avec sa raison
            int prix = Revente.Prix(e, out var refusV);
            boutonVendre.interactable = refusV == null;
            KitPC.Ecrire(libelleVendre, prix > 0 ? $"Vendre +{prix} $" : "Vendre");
            KitPC.Ecrire(refusVendre, refusV ?? "");
            KitPC.Montrer(refusVendre, refusV != null);
            // (l'essai du ranch dans la forêt : on déplace, rien ne se range ni ne se vend)
            KitPC.Montrer(boutonRanger, !poste.Foret);
            KitPC.Montrer(boutonVendre, !poste.Foret);
            if (poste.Foret) { KitPC.Montrer(refusRanger, false); KitPC.Montrer(refusVendre, false); }

            PlacerMenu();
        }

        // La souris est sur le menu de l'élément.
        public bool SurLeMenu(Vector2 souris) => (menu.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(menu, souris, null))
                                                 || (cadreTravail.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(cadreTravail, souris, null));

        // À droite de l'élément (à gauche s'il n'y a pas la place), sans sortir de la vue ni passer sous la colonne du stock. Le PC le rappelle
        // après avoir bougé la caméra : le menu suit son élément.
        public void PlacerMenu()
        {
            if (menu.gameObject.activeSelf && poste.ElementDuMenu) PlacerPresDe(menu, poste.PlaceDuMenu);
            else if (cadreTravail.gameObject.activeSelf && poste.TravailDuMenu) PlacerPresDe(cadreTravail, poste.PlaceDuMenu);
        }

        void PlacerPresDe(RectTransform menu, Rect place)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(contenu, place.min, null, out var bas);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(contenu, place.max, null, out var haut);
            var cadre = contenu.rect;
            var t = menu.rect.size;
            float gauche = cadre.xMin + LargeurColonne + 10f, droite = cadre.xMax - t.x - 10f;
            float x = haut.x + 14f;
            if (x > droite && bas.x - 14f - t.x >= gauche) x = bas.x - 14f - t.x;
            x = Mathf.Clamp(x, gauche, droite);
            float y = Mathf.Clamp((bas.y + haut.y + t.y) * 0.5f, cadre.yMin + t.y + 10f, cadre.yMax - 10f);
            // (ancré au milieu de la zone des pages : sa position se compte depuis ce milieu)
            var voulue = new Vector2(x, y) - cadre.center;
            if (menu.anchoredPosition != voulue) menu.anchoredPosition = voulue;
        }

        // ───── SALARIÉS ─────

        TMP_Text sousSalaries, aPayer, salariesVide;
        Button toutPayer;
        RectTransform grilleSalaries;
        GameObject bandeauPaie;
        readonly List<CarteSalarie> cartes = new List<CarteSalarie>();

        class CarteSalarie
        {
            public Employe employe;
            public GameObject racine;
            public (Image fond, Image photo, TMP_Text initiale) avatar;
            public TMP_Text nom, salaire, etat, loyaute, taches;
            public Image fondEtat, jaugeLoyaute;
            public RectTransform puces;
            public Button payer;
            public TMP_Text libellePayer;
            // « Renvoyer » (à gauche de « Payer ») ; un clic le remplace par la confirmation
            public GameObject actions, confirmation;
            public bool confirmer;
            public string formePuces;
        }

        GameObject ConstruireSalaries(Transform parent)
        {
            var pile = PageQuiDefile(parent, "Salaries", out var page);
            var (sous, _) = Entete(pile, "Salariés");
            sousSalaries = sous;

            var bandeau = KitPC.Panneau(pile, "Paie", KitPC.Carte, KitPC.Filet);
            bandeauPaie = bandeau.gameObject;
            KitPC.Taille(bandeau, -1f, 76f);
            var ligne = KitPC.Rangee(bandeau.transform, "Ligne", 16f);
            FabriqueUI.Etirer(ligne);
            ligne.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(20, 16, 8, 8);
            var colonne = KitPC.Pile(ligne, "Somme", 0f);
            KitPC.Rubrique(colonne, "À payer aujourd'hui", 20f);
            aPayer = KitPC.Texte(colonne, "Montant", "", 26f, KitPC.Encre, StyleRanch.Titre, TextAlignmentOptions.Left, 34f);
            KitPC.Taille(colonne, -1f, -1f, true);
            var (tout, _) = KitPC.Bouton(ligne, "ToutPayer", "Tout payer", KitPC.Vert, 16f, 42f, 160f);
            toutPayer = tout;
            toutPayer.onClick.AddListener(() =>
            {
                foreach (var e in Employe.Tous) if (e.Recrute && !e.PayeAujourdhui) e.Payer();
            });

            salariesVide = KitPC.Texte(pile, "Vide", "Aucun salarié", 18f, KitPC.Brun, StyleRanch.Grasse, TextAlignmentOptions.Left, 40f);
            grilleSalaries = FabriqueUI.Rect("Grille", pile);
            var grille = grilleSalaries.gameObject.AddComponent<GridLayoutGroup>();
            grille.cellSize = new Vector2(360f, 236f);
            grille.spacing = new Vector2(16f, 16f);
            grilleSalaries.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return page;
        }

        static List<Employe> Salaries()
        {
            var liste = new List<Employe>();
            foreach (var e in Employe.Tous) if (e && e.Recrute) liste.Add(e);
            return liste;
        }

        void RafraichirSalaries()
        {
            var salaries = Salaries();
            int reste = 0;
            foreach (var e in salaries) if (!e.PayeAujourdhui) reste += e.Salaire;
            KitPC.Ecrire(sousSalaries, salaries.Count == 0 ? "" : salaries.Count == 1 ? "1 employé" : $"{salaries.Count} employés");
            KitPC.Ecrire(aPayer, $"{reste} $");
            toutPayer.interactable = reste > 0 && Argent.Solde >= reste;
            KitPC.Montrer(bandeauPaie, salaries.Count > 0 && PaieDuJour);
            KitPC.Montrer(salariesVide, salaries.Count == 0);

            bool memes = salaries.Count == cartes.Count;
            for (int i = 0; memes && i < salaries.Count; i++) memes = cartes[i].employe == salaries[i];
            if (!memes)
            {
                foreach (var c in cartes) Destroy(c.racine);
                cartes.Clear();
                foreach (var e in salaries) cartes.Add(CarteDe(e));
            }
            foreach (var c in cartes) RemplirCarte(c);
        }

        CarteSalarie CarteDe(Employe e)
        {
            var c = new CarteSalarie { employe = e };
            var carte = KitPC.Panneau(grilleSalaries, "Salarie", KitPC.Carte, KitPC.Filet);
            c.racine = carte.gameObject;
            var pile = KitPC.Pile(carte.transform, "Pile", 11f, new RectOffset(16, 16, 15, 15));
            FabriqueUI.Etirer(pile);

            var tete = KitPC.Rangee(pile, "Tete", 12f, 50f);
            c.avatar = KitPC.Avatar(tete, 50f);
            var noms = KitPC.Pile(tete, "Noms", 0f);
            KitPC.Taille(noms, -1f, -1f, true);
            c.nom = KitPC.Texte(noms, "Nom", e.Nom, 20f, KitPC.Encre, StyleRanch.Titre, TextAlignmentOptions.Left, 26f);
            c.salaire = KitPC.Texte(noms, "Salaire", "", 14.5f, KitPC.Or, StyleRanch.Grasse, TextAlignmentOptions.Left, 20f);
            c.fondEtat = StyleRanch.Arrondi(tete, "Etat", KitPC.VertClair, 4f);
            KitPC.Taille(c.fondEtat, 150f, 26f);
            c.etat = KitPC.Texte(c.fondEtat.transform, "Texte", "", 13f, KitPC.Vert, StyleRanch.Grasse, TextAlignmentOptions.Center);
            FabriqueUI.Etirer(c.etat.rectTransform);
            c.etat.margin = new Vector4(6f, 0f, 6f, 0f);
            c.etat.enableAutoSizing = true;
            c.etat.fontSizeMin = 10f;
            c.etat.fontSizeMax = 13f;

            // sa loyauté
            var ligneLoyaute = KitPC.Rangee(pile, "Loyaute", 8f, 18f);
            KitPC.Taille(KitPC.Texte(ligneLoyaute, "Nom", "Loyauté", 13.5f, KitPC.Brun, StyleRanch.Grasse), -1f, 18f, true);
            c.loyaute = KitPC.Texte(ligneLoyaute, "Valeur", "", 13.5f, KitPC.Encre, StyleRanch.Grasse, TextAlignmentOptions.Right);
            var (_, rempli) = KitPC.Jauge(pile, 8f);
            c.jaugeLoyaute = rempli;

            // ses tâches, en puces
            var ligneTaches = KitPC.Rangee(pile, "Taches", 8f, 18f);
            KitPC.Taille(KitPC.Texte(ligneTaches, "Nom", "Tâches", 13.5f, KitPC.Brun, StyleRanch.Grasse), -1f, 18f, true);
            c.taches = KitPC.Texte(ligneTaches, "Valeur", "", 13.5f, KitPC.Encre, StyleRanch.Grasse, TextAlignmentOptions.Right);
            c.puces = KitPC.Rangee(pile, "Puces", 6f, 26f);

            // en bas : Renvoyer, Payer, Gérer (2026-11-22, Benjamin : « Renvoyer » dans Salariés, à gauche de « Payer »)
            var actions = KitPC.Rangee(pile, "Actions", 8f, 40f, true);
            c.actions = actions.gameObject;
            var (renvoyer, _) = KitPC.Bouton(actions, "Renvoyer", "Renvoyer", KitPC.Rouge, 15f, 40f);
            renvoyer.onClick.AddListener(() => c.confirmer = true);
            var (payer, libelle) = KitPC.Bouton(actions, "Payer", "", KitPC.Vert, 15f, 40f);
            c.payer = payer;
            c.libellePayer = libelle;
            payer.onClick.AddListener(() => e.Payer());
            var (gerer, _) = KitPC.Bouton(actions, "Gerer", "Gérer", KitPC.Brun, 15f, 40f);
            gerer.onClick.AddListener(() => { poste.GererEmploye(e); Taches.Montrer(e); });
            // la confirmation, à la place des boutons
            var confirmation = KitPC.Rangee(pile, "Confirmation", 8f, 40f, true);
            c.confirmation = confirmation.gameObject;
            var (oui, _) = KitPC.Bouton(confirmation, "Oui", "Oui, le renvoyer", KitPC.Rouge, 15f, 40f);
            oui.onClick.AddListener(() => { c.confirmer = false; e.Renvoyer(); });
            var (non, _) = KitPC.Bouton(confirmation, "Non", "Annuler", KitPC.Carte, 15f, 40f);
            non.onClick.AddListener(() => c.confirmer = false);
            c.confirmation.SetActive(false);
            return c;
        }

        void RemplirCarte(CarteSalarie c)
        {
            var e = c.employe;
            KitPC.Avatar(c.avatar, e);
            KitPC.Ecrire(c.salaire, !poste.Foret ? $"{e.Salaire} $ / jour" : PaieDuJour ? $"{e.Salaire} $ et {poste.Foret.Reglages.oeufsParRepas} œufs par jour" : $"Mange {poste.Foret.Reglages.oeufsParRepas} œufs par jour");
            // son état, en couleur : vert au travail, orange s'il attend quelque chose
            bool pret = false;
            foreach (var t in e.Taches) pret |= t.Complete;
            string etat = e.EnLivraison ? "En livraison" : !e.PayeAujourdhui ? "Attend sa paie" : e.Rale ? "Râle aujourd'hui" : !pret ? "Attend une tâche"
                : !e.EnService ? "Hors service" : "Au travail";
            bool bien = etat == "Au travail" || e.EnLivraison;
            if (poste.Foret) { etat = e.EtatAuRanch; bien = e.TientSonOutil || etat == "À sa tâche"; }
            KitPC.Ecrire(c.etat, etat);
            var couleurTexte = bien ? KitPC.Vert : e.Rale ? KitPC.Rouge : KitPC.Orange;
            if (c.etat.color != couleurTexte) c.etat.color = couleurTexte;
            var couleurFond = bien ? KitPC.VertClair : KitPC.OrangeClair;
            if (c.fondEtat.color != couleurFond) c.fondEtat.color = couleurFond;

            KitPC.Ecrire(c.loyaute, e.LoyauteVerrouillee ? $"{e.Loyaute:0} · loyal" : $"{e.Loyaute:0}");
            KitPC.Remplir(c.jaugeLoyaute, e.Loyaute / 100f, e.Loyaute < 25f ? KitPC.Rouge : e.Loyaute < 50f ? KitPC.Orange : KitPC.Vert);

            // une tâche du PC = une zone et ses choses à faire (2026-11-27)
            int pretes = 0;
            var mots = new List<string>();
            for (int i = 0; i < e.TachesMax; i++)
            {
                bool prete = e.TacheComplete(i);
                if (prete) pretes++;
                mots.Add(prete ? e.NomDeTache(i) : e.ZoneDeTache(i) ? "À compléter" : "Libre");
            }
            KitPC.Ecrire(c.taches, $"{pretes} / {e.TachesMax}");
            string forme = string.Join("|", mots);
            if (forme != c.formePuces)
            {
                c.formePuces = forme;
                for (int i = c.puces.childCount - 1; i >= 0; i--) Destroy(c.puces.GetChild(i).gameObject);
                foreach (var mot in mots)
                {
                    bool pleine = mot != "Libre" && mot != "À compléter";
                    var puce = KitPC.Panneau(c.puces, "Puce", pleine ? KitPC.VertClair : KitPC.Carte, KitPC.Filet, 3f);
                    var texte = KitPC.Texte(puce.transform, "Texte", mot, 12.5f, pleine ? KitPC.Encre : KitPC.Brun, StyleRanch.Grasse, TextAlignmentOptions.Center);
                    FabriqueUI.Etirer(texte.rectTransform);
                    texte.margin = new Vector4(9f, 0f, 9f, 0f);
                    KitPC.Taille(puce, texte.GetPreferredValues(Langue.T(mot)).x + 20f, 26f);
                }
            }

            bool paye = e.PayeAujourdhui;
            c.payer.interactable = !paye && Argent.Solde >= e.Salaire;
            KitPC.Ecrire(c.libellePayer, paye ? "Payé" : $"Payer {e.Salaire} $");
            KitPC.Teinter(c.payer, paye ? KitPC.Carte : KitPC.Vert);
            KitPC.Montrer(c.payer, PaieDuJour);
            KitPC.Montrer(c.actions, !c.confirmer);
            KitPC.Montrer(c.confirmation, c.confirmer);
        }

        // ───── VENDRE : la confirmation (2026-12-08) ─────

        void ConstruireFenetreVente()
        {
            var fond = KitPC.Panneau(contenu, "Vente", KitPC.Carte, KitPC.Filet);
            fenetreVente = fond.gameObject;
            FabriqueUI.Placer(fond.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 170f));
            var pile = KitPC.Pile(fond.transform, "Pile", 18f, new RectOffset(26, 26, 24, 22));
            FabriqueUI.Etirer(pile);
            questionVente = KitPC.Texte(pile, "Question", "", 22f, KitPC.Encre, StyleRanch.Titre, TextAlignmentOptions.Center, 64f);
            questionVente.enableAutoSizing = true;
            questionVente.fontSizeMin = 15f;
            questionVente.fontSizeMax = 22f;
            var ligne = KitPC.Rangee(pile, "Boutons", 14f, 46f, true);
            var (oui, _) = KitPC.Bouton(ligne, "Oui", "Oui, vendre", KitPC.Vert, 17f, 46f);
            oui.onClick.AddListener(() => poste.ConfirmerVente());
            var (non, _) = KitPC.Bouton(ligne, "Non", "Non", KitPC.Carte, 17f, 46f);
            non.onClick.AddListener(() => poste.AnnulerVente());
            fenetreVente.SetActive(false);
        }

        // ───── Ouvrir, fermer, chaque image ─────

        public void Ouvrir()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            groupe.alpha = 0f;
            Taches.Cacher();
            surLivraison = false;
            if (pageLivraison) pageLivraison.Ouvrir();
            Rafraichir();
        }

        // Ses bêtes sont dans la remorque : le PC s'ouvre sur la livraison à préparer.
        public bool MontrerLaLivraison()
        {
            if (!PageLivraison.Disponible || LivraisonProtegee.Actuelle.BetesChargees == 0) return false;
            return surLivraison = true;
        }

        // Il veut fermer le PC : pas tout de suite, la livraison a une question à lui poser (PageLivraison.Retenir).
        public bool Retenir() => pageLivraison && pageLivraison.Retenir();

        public void Fermer()
        {
            Taches.Cacher();
            if (pageLivraison) pageLivraison.Fermer();
            gameObject.SetActive(false);
        }

        // Vrai si l'appli a perdu ses morceaux (scripts recompilés pendant le Play : les références rangées par paires ne survivent pas
        // au rechargement) ; le PC la reconstruit alors (2026-11-22 : « pour gérer l'employé j'ai aucune interface »).
        public bool Cassee => !ongletRanch.fond || !ongletSalaries.fond || !ongletLivraison.fond || (PageLivraison.Disponible && (!pageLivraison || !pageLivraison.Entiere)) || !colonneStock || !menu || !cadreTravail || !fenetreVente || !Taches || !Taches.Entiere || !visages;

        // Le bouton retour des tâches d'un salarié (et Échap) : retour à la page des salariés.
        public void RetourDepuisVue()
        {
            Taches.Cacher();
            poste.RevenirEcran();
        }

        Temps temps;

        // L'appli posée sur la dalle du moniteur (sans dalle : la plus grande possible au milieu de l'écran du jeu).
        void PlacerSurLeMoniteur()
        {
            var canvas = (RectTransform)racine.parent;
            var c = canvas.GetComponentInParent<Canvas>();
            float facteur = c ? c.scaleFactor : 1f;
            Vector2 centre;
            float echelle;
            if (poste.RectDuMoniteur(out var r))
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, r.center, null, out centre);
                echelle = Mathf.Min(r.width / facteur / LargeurEcran, r.height / facteur / HauteurEcran);
            }
            else
            {
                centre = canvas.rect.center;
                echelle = Mathf.Min(canvas.rect.width / LargeurEcran, canvas.rect.height / HauteurEcran);
            }
            racine.localPosition = new Vector3(centre.x, centre.y, 0f);
            racine.localScale = new Vector3(echelle, echelle, 1f);
        }

        // L'image où la caméra de la vue iso dessine.
        public void MontrerVue(RenderTexture image) => imageVue.texture = image;

        // La zone des pages (sous la barre du haut, à droite des catégories), en pixels de l'écran du jeu : là où se dessine la vue iso.
        public Rect ContenuEcran()
        {
            var coins = new Vector3[4];
            contenu.GetWorldCorners(coins);
            return Rect.MinMaxRect(coins[0].x, coins[0].y, coins[2].x, coins[2].y);
        }

        public void Rafraichir()
        {
            PlacerSurLeMoniteur();
            // pendant que la caméra s'approche du moniteur, l'appli attend ; puis elle s'allume en fondu
            if (poste.EnApproche) groupe.alpha = 0f;
            else if (groupe.alpha < 1f) groupe.alpha = Mathf.Min(1f, groupe.alpha + Time.unscaledDeltaTime / DureeFondu);
            var mode = poste.Mode;
            bool appli = mode == PosteDeGestion.ModePC.Ecran;

            if (!temps) temps = FindAnyObjectByType<Temps>();
            KitPC.Ecrire(titre, poste.Zone ? $"Ranch · {poste.Zone.Nom}" : "Ranch");
            KitPC.Ecrire(jourHeure, temps ? $"Jour {temps.Jour} · {Temps.FormatHeure(temps.Heure)}" : "");
            KitPC.Ecrire(argent, $"Argent {Argent.Solde} $");

            // Écran = la page des salariés, Tâches = la vue d'un salarié ; tout le reste = le ranch
            bool ranch = mode != PosteDeGestion.ModePC.Ecran && mode != PosteDeGestion.ModePC.Taches;
            Colorer(ongletRanch, ranch);
            bool livraison = appli && surLivraison && PageLivraison.Disponible;
            Colorer(ongletSalaries, !ranch && !livraison);
            Colorer(ongletLivraison, livraison);
            KitPC.Montrer(ongletLivraison.bouton, PageLivraison.Disponible);

            // le fond et la page seulement dans l'appli ; la vue iso montre le ranch
            if (fondContenu.enabled != appli) fondContenu.enabled = appli;
            bool vue = !appli && imageVue.texture;
            if (imageVue.enabled != vue) imageVue.enabled = vue;
            visages.Rafraichir(vue && !poste.EnApproche);
            KitPC.Montrer(pageSalaries, appli && !livraison);
            if (appli && !livraison) RafraichirSalaries();
            if (pageLivraison) KitPC.Montrer(pageLivraison, livraison);
            if (livraison) pageLivraison.Rafraichir();
            KitPC.Montrer(colonneStock, ranch);
            if (ranch) RafraichirStock();
            RafraichirMenu(ranch);
            RafraichirMenuTravail(ranch);
            RafraichirTouches(ranch);

            KitPC.Montrer(boutonRetour, mode == PosteDeGestion.ModePC.Taches);
            // le bandeau seulement pendant qu'on pose ou déplace quelque chose
            bool bandeauVisible = ranch && poste.EnTrainDePoser;
            KitPC.Montrer(bandeau, bandeauVisible);
            if (bandeauVisible)
            {
                string nom = poste.NomTenu;
                KitPC.Ecrire(texteBandeau, poste.TientUnElementPose ? $"Déplacer : {nom}" : string.IsNullOrEmpty(nom) ? "Poser" : $"Poser : {nom}");
            }
            if (mode == PosteDeGestion.ModePC.Taches) Taches.Rafraichir();

            // la confirmation d'une vente, par-dessus tout
            string question = poste.QuestionVente;
            KitPC.Montrer(fenetreVente, question != null);
            if (question != null)
            {
                fenetreVente.transform.SetAsLastSibling();
                KitPC.Ecrire(questionVente, question);
            }
        }

        static void Colorer((Button bouton, Image fond, Image icone, TMP_Text nom) o, bool choisi)
        {
            var fond = choisi ? KitPC.Papier : KitPC.Barre;
            if (o.fond.color != fond) o.fond.color = fond;
            var encre = choisi ? KitPC.Encre : new Color(0.84f, 0.76f, 0.66f);
            if (o.nom.color != encre) o.nom.color = encre;
            if (o.icone.color != encre) o.icone.color = encre;
        }
    }
}
