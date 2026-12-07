using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // L'appli du PC du ranch (2026-11-22, maquette validée par Benjamin « PC du ranch » ; Docs/Ferme.md) : en plein écran, sans vue du
    // ranch. En haut : le nom de la propriété, le jour et l'heure, l'argent, « Fermer ». À gauche : les deux catégories.
    // - STOCK : ce que le joueur possède et peut poser, en cartes (image, nom, catégorie, quantité, « Poser »), filtrées par catégorie ;
    //   « Réorganiser le ranch » ouvre la vue iso pour déplacer ou ranger ce qui est déjà posé.
    // - SALARIÉS : ce qu'il reste à payer aujourd'hui (« Tout payer »), puis une carte par salarié : son état, sa loyauté, ses tâches,
    //   « Payer » et « Gérer » (la vue iso et ses tâches : VueTachesPC).
    // Pendant la vue iso, la barre du haut et les catégories restent ; le fond de l'appli disparaît et laisse voir le ranch.
    // Créée par code par le PC (PosteDeGestion) à sa première ouverture.
    public class EcranPC : MonoBehaviour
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
        enum Onglet { Stock, Salaries }
        Onglet onglet;
        (Button bouton, Image fond, Image icone, TMP_Text nom) ongletStock, ongletSalaries;
        GameObject pageStock, pageSalaries;
        public VueTachesPC Taches { get; private set; }

        // la vue iso : le bouton retour, et le bandeau du haut (poser, réorganiser)
        Button boutonRetour;
        TMP_Text libelleRetour;
        GameObject bandeau;
        TMP_Text texteBandeau;
        Button boutonRanger, boutonAnnulerPose;
        TMP_Text libelleRanger;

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
            fermer.bouton.onClick.AddListener(() => poste.Fermer());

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
            ongletStock = Onglet_(pileCote, "Stock", IconesBoucher.Stock(), Onglet.Stock);
            ongletSalaries = Onglet_(pileCote, "Salariés", IconesBoucher.Bovin(), Onglet.Salaries);
            ongletSalaries.icone.sprite = IconesDessinees.Main();

            pageStock = ConstruireStock(contenu);
            pageSalaries = ConstruireSalaries(contenu);

            // la vue iso : le bouton retour en haut à gauche, le bandeau en haut au milieu
            var retour = KitPC.Bouton(contenu, "Retour", "← Stock", KitPC.Carte, 16f, 42f, 170f);
            boutonRetour = retour.bouton;
            libelleRetour = retour.libelle;
            FabriqueUI.Placer((RectTransform)boutonRetour.transform, new Vector2(0f, 1f), new Vector2(18f, -16f), new Vector2(170f, 42f));
            boutonRetour.onClick.AddListener(RetourDepuisVue);

            var fondBandeau = KitPC.Panneau(contenu, "Bandeau", KitPC.Carte, KitPC.Filet);
            bandeau = fondBandeau.gameObject;
            var rb = fondBandeau.rectTransform;
            FabriqueUI.Placer(rb, new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(560f, 50f));
            var ligneBandeau = KitPC.Rangee(fondBandeau.transform, "Ligne", 12f);
            FabriqueUI.Etirer(ligneBandeau);
            ligneBandeau.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(20, 7, 6, 6);
            texteBandeau = KitPC.Texte(ligneBandeau, "Texte", "", 17f, KitPC.Encre, StyleRanch.Grasse);
            KitPC.Taille(texteBandeau, -1f, 38f, true);
            var ranger = KitPC.Bouton(ligneBandeau, "Ranger", "Ranger", KitPC.Carte, 15f, 38f, 230f);
            boutonRanger = ranger.bouton;
            libelleRanger = ranger.libelle;
            boutonRanger.onClick.AddListener(() => poste.Ranger());
            var annuler = KitPC.Bouton(ligneBandeau, "Annuler", "Annuler", KitPC.Carte, 15f, 38f, 120f);
            boutonAnnulerPose = annuler.bouton;
            boutonAnnulerPose.onClick.AddListener(RetourDepuisVue);

            Taches = VueTachesPC.Creer(contenu, poste);
            // le retour reste par-dessus la vue des tâches
            boutonRetour.transform.SetAsLastSibling();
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
                if (poste.Mode != PosteDeGestion.ModePC.Ecran) RetourDepuisVue();
                onglet = cible;
                groupe.alpha = Mathf.Min(groupe.alpha, 0.6f);
            });
            return (bouton, fond, image, libelle);
        }

        // Une page qui défile : son contenu, une pile verticale avec ses marges.
        static RectTransform PageQuiDefile(Transform parent, string nom, out GameObject page)
        {
            var vue = FabriqueUI.Rect(nom, parent);
            FabriqueUI.Etirer(vue);
            page = vue.gameObject;
            vue.gameObject.AddComponent<RectMask2D>();
            vue.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);
            var pile = KitPC.Pile(vue, "Pile", 16f, new RectOffset(30, 30, 24, 30));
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

        // ───── STOCK ─────

        TMP_Text sousStock, stockVide;
        RectTransform filtres, grilleStock;
        string filtre = "Tout";
        string formeStock, formeFiltres;
        readonly List<(Button bouton, string categorie)> boutonsFiltres = new List<(Button, string)>();

        // Les choses du stock regroupées par nom (même image, même description), avec leur nombre.
        class Groupe
        {
            public string nom, description, categorie;
            public Sprite image;
            public readonly List<PosteDeGestion.EntreeStock> entrees = new List<PosteDeGestion.EntreeStock>();
        }

        GameObject ConstruireStock(Transform parent)
        {
            var pile = PageQuiDefile(parent, "Stock", out var page);
            var (sous, droite) = Entete(pile, "Stock");
            sousStock = sous;
            var reorganiser = KitPC.Bouton(droite, "Reorganiser", "Réorganiser le ranch", KitPC.Carte, 15f, 40f, 220f);
            reorganiser.bouton.onClick.AddListener(() => poste.Reorganiser());
            filtres = KitPC.Rangee(pile, "Filtres", 8f, 34f);
            stockVide = KitPC.Texte(pile, "Vide", "Ton stock est vide", 18f, KitPC.Brun, StyleRanch.Grasse, TextAlignmentOptions.Left, 40f);
            grilleStock = FabriqueUI.Rect("Grille", pile);
            var grille = grilleStock.gameObject.AddComponent<GridLayoutGroup>();
            grille.cellSize = new Vector2(214f, 272f);
            grille.spacing = new Vector2(16f, 16f);
            grilleStock.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return page;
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
            return groupes;
        }

        void RafraichirStock()
        {
            var groupes = Groupes();
            int total = 0;
            var categories = new List<string> { "Tout" };
            foreach (var g in groupes)
            {
                total += g.entrees.Count;
                if (!categories.Contains(g.categorie)) categories.Add(g.categorie);
            }
            if (!categories.Contains(filtre)) filtre = "Tout";
            KitPC.Ecrire(sousStock, total == 0 ? "" : total == 1 ? "1 objet à poser" : $"{total} objets à poser");
            KitPC.Montrer(stockVide, total == 0);

            // les filtres, une puce par catégorie présente
            string forme = string.Join("|", categories);
            if (forme != formeFiltres)
            {
                formeFiltres = forme;
                foreach (var (b, _) in boutonsFiltres) Destroy(b.gameObject);
                boutonsFiltres.Clear();
                foreach (var c in categories)
                {
                    var (b, _) = KitPC.Bouton(filtres, "Filtre", c, KitPC.Carte, 14f, 32f, Mathf.Max(70f, c.Length * 9f + 34f));
                    string categorie = c;
                    b.onClick.AddListener(() => filtre = categorie);
                    boutonsFiltres.Add((b, c));
                }
            }
            foreach (var (b, c) in boutonsFiltres) KitPC.Teinter(b, c == filtre ? KitPC.Encre : KitPC.Carte);
            KitPC.Montrer(filtres, total > 0);

            // les cartes : refaites seulement si le stock ou le filtre change
            var montres = groupes.FindAll(g => filtre == "Tout" || g.categorie == filtre);
            var cle = new System.Text.StringBuilder(filtre);
            // (2026-12-07 : la description aussi : un stock de foin dont la quantité baisse garde le même nom et le même nombre)
            foreach (var g in montres) cle.Append('|').Append(g.nom).Append('×').Append(g.entrees.Count).Append(':').Append(g.description);
            if (cle.ToString() == formeStock) return;
            formeStock = cle.ToString();
            for (int i = grilleStock.childCount - 1; i >= 0; i--) Destroy(grilleStock.GetChild(i).gameObject);
            foreach (var g in montres) CarteStock(g);
        }

        void CarteStock(Groupe g)
        {
            var carte = KitPC.Panneau(grilleStock, "Objet", KitPC.Carte, KitPC.Filet);
            var pile = KitPC.Pile(carte.transform, "Pile", 7f, new RectOffset(12, 12, 12, 12));
            FabriqueUI.Etirer(pile);
            var vignette = StyleRanch.Arrondi(pile, "Vignette", KitPC.Beige, 3f);
            KitPC.Taille(vignette, -1f, 112f);
            var image = FabriqueUI.Panneau(vignette.transform, "Image", Color.white);
            image.sprite = g.image;
            image.enabled = g.image;
            image.preserveAspect = true;
            FabriqueUI.Etirer(image.rectTransform, 8f);
            var nom = KitPC.Texte(pile, "Nom", g.nom, 16.5f, KitPC.Encre, StyleRanch.Grasse, TextAlignmentOptions.Left, 22f);
            nom.textWrappingMode = TextWrappingModes.NoWrap;
            nom.overflowMode = TextOverflowModes.Ellipsis;
            var description = KitPC.Texte(pile, "Description", g.description, 13f, KitPC.Brun, null, TextAlignmentOptions.TopLeft, 34f);
            description.overflowMode = TextOverflowModes.Ellipsis;
            var ligne = KitPC.Rangee(pile, "Ligne", 6f, 22f);
            var cat = KitPC.Texte(ligne, "Categorie", g.categorie, 13f, KitPC.Brun, StyleRanch.Grasse);
            KitPC.Taille(cat, -1f, 22f, true);
            var pastille = StyleRanch.Arrondi(ligne, "Quantite", KitPC.Encre, 4f);
            KitPC.Taille(pastille, 46f, 22f);
            var qte = KitPC.Texte(pastille.transform, "Texte", $"× {g.entrees.Count}", 13f, Color.white, StyleRanch.Grasse, TextAlignmentOptions.Center);
            FabriqueUI.Etirer(qte.rectTransform);
            var poser = KitPC.Bouton(pile, "Poser", "Poser", KitPC.Vert, 15f, 36f);
            var premiere = g.entrees[0];
            poser.bouton.onClick.AddListener(() => poste.PoserDepuisStock(premiere));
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
            KitPC.Montrer(bandeauPaie, salaries.Count > 0);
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
            KitPC.Ecrire(c.salaire, $"{e.Salaire} $ / jour");
            // son état, en couleur : vert au travail, orange s'il attend quelque chose
            bool pret = false;
            foreach (var t in e.Taches) pret |= t.Complete;
            string etat = !e.PayeAujourdhui ? "Attend sa paie" : e.Rale ? "Râle aujourd'hui" : !pret ? "Attend une tâche"
                : !e.EnService ? "Hors service" : "Au travail";
            bool bien = etat == "Au travail";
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
            KitPC.Montrer(c.actions, !c.confirmer);
            KitPC.Montrer(c.confirmation, c.confirmer);
        }

        // ───── Ouvrir, fermer, chaque image ─────

        public void Ouvrir()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            groupe.alpha = 0f;
            Taches.Cacher();
            Rafraichir();
        }

        public void Fermer()
        {
            Taches.Cacher();
            gameObject.SetActive(false);
        }

        // Vrai si l'appli a perdu ses morceaux (scripts recompilés pendant le Play : les références rangées par paires ne survivent pas
        // au rechargement) ; le PC la reconstruit alors (2026-11-22 : « pour gérer l'employé j'ai aucune interface »).
        public bool Cassee => !ongletStock.fond || !ongletSalaries.fond || !Taches || !Taches.Entiere || !visages;

        // Le bouton retour de la vue iso (et Échap) : retour à la page d'où l'on vient.
        public void RetourDepuisVue()
        {
            onglet = poste.Mode == PosteDeGestion.ModePC.Taches ? Onglet.Salaries : onglet;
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

            bool surStock = (appli ? onglet : mode == PosteDeGestion.ModePC.Taches ? Onglet.Salaries : Onglet.Stock) == Onglet.Stock;
            Colorer(ongletStock, surStock);
            Colorer(ongletSalaries, !surStock);

            // le fond et les pages seulement dans l'appli ; la vue iso montre le ranch
            if (fondContenu.enabled != appli) fondContenu.enabled = appli;
            bool vue = !appli && imageVue.texture;
            if (imageVue.enabled != vue) imageVue.enabled = vue;
            visages.Rafraichir(vue && !poste.EnApproche);
            KitPC.Montrer(pageStock, appli && onglet == Onglet.Stock);
            KitPC.Montrer(pageSalaries, appli && onglet == Onglet.Salaries);
            if (appli && onglet == Onglet.Stock) RafraichirStock();
            if (appli && onglet == Onglet.Salaries) RafraichirSalaries();

            KitPC.Montrer(boutonRetour, !appli);
            KitPC.Ecrire(libelleRetour, mode == PosteDeGestion.ModePC.Taches ? "← Salariés" : "← Stock");
            bool bandeauVisible = mode == PosteDeGestion.ModePC.Poser || mode == PosteDeGestion.ModePC.Reorganiser;
            KitPC.Montrer(bandeau, bandeauVisible);
            if (bandeauVisible) RafraichirBandeau(mode);
            if (mode == PosteDeGestion.ModePC.Taches) Taches.Rafraichir();
        }

        void RafraichirBandeau(PosteDeGestion.ModePC mode)
        {
            bool pose = mode == PosteDeGestion.ModePC.Poser;
            KitPC.Montrer(boutonAnnulerPose, pose);
            KitPC.Montrer(boutonRanger, !pose);
            if (pose)
            {
                string nom = poste.NomTenu;
                KitPC.Ecrire(texteBandeau, string.IsNullOrEmpty(nom) ? "Poser" : $"Poser : {nom}");
                return;
            }
            // réorganiser : le bouton range ce qu'on tient, ou active le rangement au prochain clic
            string refus = poste.RefusRanger;
            KitPC.Ecrire(texteBandeau, poste.TientUnElementPose ? $"Déplacer : {poste.NomTenu}" : "Réorganiser");
            KitPC.Ecrire(libelleRanger, poste.TientUnElementPose ? (refus == null ? "Ranger dans le stock" : refus) : "Ranger un élément");
            boutonRanger.interactable = refus == null;
            KitPC.Teinter(boutonRanger, poste.ModeRanger ? KitPC.Or : KitPC.Carte);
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
