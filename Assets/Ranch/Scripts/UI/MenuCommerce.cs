using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // L'interface des COMMERCES qui vendent des objets (2026-11-11, Benjamin : « pour le marchand de matériel, s'inspirer des autres
    // interfaces, mais avec des catégories sur la gauche en colonne » ; trois colonnes). Même style que le menu du boucher (MenuBoucher :
    // cadre papier crème, en-tête de boutique, cartes claires, bouton vert à pièce « € », sons, survol, apparition en fondu, question
    // Oui / Non, petite animation à l'achat). Ouverte par un MenuMagasin dont la case « Menu Commerce » est cochée : ses produits, ses prix,
    // ses refus et son achat (MenuMagasin.Catalogue, AcheterDepuis).
    //  - à GAUCHE, les RAYONS : un par groupe de produits (dans l'ordre du magasin) ; un clic en choisit un (trait doré) ;
    //  - au MILIEU, les produits du rayon : image, nom, ce qu'il contient (ou pourquoi on ne peut pas le prendre, grisé), prix ;
    //  - à DROITE, la fiche du produit choisi : grande image, nom, détails, description, quantité (− / +), et « Acheter » avec le total.
    // Aucune phrase d'aide aux commandes. Mise en page à 1300 × 760, au milieu de l'écran (85 % au plus).
    public class MenuCommerce : MenuFlottant
    {
        static MenuCommerce instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        public static void Ouvrir(MenuMagasin magasin, Mains mains, HorairesOuverture horaires)
        {
            var menu = Obtenir(ref instance);
            if (!menu || !magasin || !mains) return;
            ProprietesJoueur.Invalider();   // les habitations mémorisées sont relues à chaque ouverture, quel que soit l'appelant
            menu.magasin = magasin;
            menu.horaires = horaires;
            menu.rayon = null;
            menu.choisi = null;
            menu.quantite = 1;
            menu.FermerConfirmation();
            menu.OuvrirPour(mains);
            menu.apparition = Time.unscaledTime;
            menu.survolAvant = -1;
            menu.prochainCalcul = 0f;
            SonsInterface.Sons.pancartes.prise.Jouer();
            menu.Rafraichir();
        }

        // Le magasin demande à fermer (une poule achetée : elle arrive dans les bras).
        public static void FermerMaintenant()
        {
            if (instance && instance.EstOuvert) instance.Fermer();
        }

        // ───── couleurs : celles du menu du boucher ─────
        static readonly Color Encre = StyleRanch.Encre, Brun = StyleRanch.Brun;
        static readonly Color Fond = new Color(0.975f, 0.955f, 0.915f), FondBas = new Color(0.945f, 0.915f, 0.86f), Filet = new Color(0.62f, 0.5f, 0.38f);
        static readonly Color Trait = new Color(0.45f, 0.29f, 0.18f, 0.22f);
        static readonly Color Panneau1 = new Color(0.27f, 0.18f, 0.13f);
        static readonly Color VertOk = new Color(0.33f, 0.52f, 0.25f), Gris = new Color(0.52f, 0.48f, 0.44f);
        static readonly Color OrPalier = new Color(0.72f, 0.53f, 0.2f), Dore = new Color(0.86f, 0.66f, 0.3f);
        static readonly Color Carte1 = new Color(0.995f, 0.985f, 0.96f), Carte2 = new Color(0.975f, 0.955f, 0.915f);
        static readonly Color FondImage = new Color(0.93f, 0.9f, 0.84f);
        // les cartes (catégories, produits) : au repos, survolée, choisie ; leur bordure au survol
        static readonly Color CarteRepos = new Color(1f, 0.99f, 0.97f, 0.85f), CarteSurvol = new Color(1f, 0.97f, 0.9f, 1f), CarteChoisie = new Color(0.99f, 0.93f, 0.8f, 1f);
        static readonly Color BordSurvol = new Color(0.45f, 0.29f, 0.18f, 0.45f);

        const float L = 1300f, H = 760f, PartEcran = 0.85f;
        const float YHaut = 140f, HauteurCol = 580f;
        const float XRayons = 40f, LargeurRayons = 260f;
        const float XProduits = 320f, LargeurProduits = 520f;
        const float XFiche = 860f, LargeurFiche = 400f;
        const float HauteurRayon = 52f, HauteurProduit = 86f, LargeurBarre = 8f;
        const float GrossiLigne = 1.01f, GrossiBouton = 1.02f, DureeApparition = 0.22f;
        const float IntervalleCalcul = 0.25f;
        const int SurvolAcheter = 1000, SurvolMoins = 1001, SurvolPlus = 1002;

        MenuMagasin magasin;
        HorairesOuverture horaires;
        List<MenuMagasin.Produit> produits = new List<MenuMagasin.Produit>();
        float prochainCalcul;
        string rayon;
        string choisi;   // le nom du produit choisi (les produits sont recalculés quelques fois par seconde)
        int quantite = 1;
        float apparition;
        int survolAvant = -1, survolImage = -1;

        RectTransform cadre, listeRayons, listeProduits, zoneAcheter, zoneMoins, zonePlus, animations;
        CanvasGroup groupe;
        TMP_Text boutique, titreBoutique, monogramme;
        Image grandeImage, fondAcheter, fondMoins, fondPlus;
        TMP_Text nomFiche, detailsFiche, descriptionFiche, quantiteFiche, libelleAcheter, prixAcheter;

        class Rayon
        {
            public string groupe;
            public RectTransform rect;
            public Image fond, accent, bord;
            public TMP_Text nom, nombre;
        }

        class Ligne
        {
            public MenuMagasin.Produit produit;
            public RectTransform rect;
            public Image fond, accent, image, iconeEtat, bord;
            public TMP_Text nom, etat, prix;
        }

        readonly List<Rayon> rayons = new List<Rayon>();
        readonly List<Ligne> lignes = new List<Ligne>();
        // Les listes dérivées des produits (groupes, produits du rayon) ne sont refaites que quand les produits sont recalculés ou que le
        // rayon change ; les textes ne sont réécrits que si ce qu'ils disent change (le survol, lui, reste suivi à chaque image).
        readonly List<string> groupes = new List<string>();
        readonly List<MenuMagasin.Produit> duRayon = new List<MenuMagasin.Produit>();
        string rayonAffiche, choisiAffiche;
        int quantiteAffichee = -1;
        bool limiteAffichee;
        CodeLangue langueAffichee;

        protected override void Construire(RectTransform racine)
        {
            FabriqueUI.Etirer(Panneau);
            Panneau.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.3f);

            cadre = FabriqueUI.Rect("Commerce", Panneau);
            cadre.anchorMin = cadre.anchorMax = cadre.pivot = new Vector2(0.5f, 0.5f);
            cadre.anchoredPosition = Vector2.zero;
            cadre.sizeDelta = new Vector2(L, H);
            groupe = cadre.gameObject.AddComponent<CanvasGroup>();

            Case(StyleRanch.Arrondi(cadre, "Ombre large", new Color(0f, 0f, 0f, 0.18f), 1.2f).rectTransform, -6f, 4f, L + 12f, H + 14f);
            Case(StyleRanch.Arrondi(cadre, "Ombre", new Color(0f, 0f, 0f, 0.28f), 1.6f).rectTransform, 0f, 4f, L, H);
            Case(StyleRanch.Surface(cadre, "Fond", TexturesCommerce.Papier(L, H, 12f, Fond, FondBas, Filet)).rectTransform, 0f, 0f, L, H);

            // l'en-tête : l'emblème (médaillon brun cerclé d'or, l'initiale de la boutique), « MAGASIN » en petites capitales, son nom en grand
            var embleme = FabriqueUI.Panneau(cadre, "Embleme", OrPalier);
            embleme.sprite = IconesDessinees.Cercle();
            Case(embleme.rectTransform, 40f, 24f, 92f, 92f);
            var disque = FabriqueUI.Panneau(embleme.rectTransform, "Disque", Panneau1);
            disque.sprite = IconesDessinees.Cercle();
            Case(disque.rectTransform, 4f, 4f, 84f, 84f);
            var anneau = FabriqueUI.Panneau(disque.rectTransform, "Anneau", new Color(OrPalier.r, OrPalier.g, OrPalier.b, 0.7f));
            anneau.sprite = IconesDessinees.Anneau(0.9f);
            Case(anneau.rectTransform, 6f, 6f, 72f, 72f);
            monogramme = Ecrire(disque.rectTransform, "", 44, Dore, StyleRanch.Titre, TextAlignmentOptions.Center);
            Case(monogramme.rectTransform, 0f, 0f, 84f, 84f);
            boutique = Ecrire(cadre, "", 16, Brun, StyleRanch.Grasse, TextAlignmentOptions.MidlineLeft);
            boutique.characterSpacing = 6f;
            Case(boutique.rectTransform, 152f, 36f, 700f, 22f);
            titreBoutique = Ecrire(cadre, "", 44, Encre, StyleRanch.Titre, TextAlignmentOptions.MidlineLeft);
            Case(titreBoutique.rectTransform, 150f, 58f, 1080f, 54f);
            titreBoutique.enableAutoSizing = true;
            titreBoutique.fontSizeMin = 28f;
            titreBoutique.fontSizeMax = 44f;
            Case(FabriqueUI.Panneau(cadre, "Frise", Trait).rectTransform, 40f, 131f, L - 80f, 1.5f);

            ConstruireRayons();
            ConstruireProduits();
            ConstruireFiche();
            ConstruireConfirmation();
            animations = FabriqueUI.Rect("Animations", cadre);
            Case(animations, 0f, 0f, L, H);
        }

        // ───── les trois cartes ─────

        RectTransform Carte(string nom, float x, float largeur)
        {
            Case(StyleRanch.Arrondi(cadre, "Ombre", new Color(0.35f, 0.22f, 0.12f, 0.16f), 2f).rectTransform, x + 1f, YHaut + 3f, largeur, HauteurCol);
            var carte = StyleRanch.Surface(cadre, nom, TexturesCommerce.Papier(largeur, HauteurCol, 10f, Carte1, Carte2, Filet));
            Case(carte.rectTransform, x, YHaut, largeur, HauteurCol);
            return carte.rectTransform;
        }

        void ConstruireRayons()
        {
            // les catégories, sans titre au-dessus (Benjamin, 2026-11-11 : « enlève Rayons »)
            var c = Carte("Rayons", XRayons, LargeurRayons);
            listeRayons = FabriqueUI.Rect("Liste", c);
            Case(listeRayons, 12f, 12f, LargeurRayons - 24f, HauteurCol - 24f);
        }

        void ConstruireProduits()
        {
            var c = Carte("Produits", XProduits, LargeurProduits);
            // la liste qui défile (une barre fine à droite, seulement s'il y a plus de produits que de place)
            var zone = FabriqueUI.Rect("Produits", c);
            Case(zone, 12f, 12f, LargeurProduits - 24f, HauteurCol - 24f);
            var defile = zone.gameObject.AddComponent<ScrollRect>();
            defile.horizontal = false;
            defile.movementType = ScrollRect.MovementType.Clamped;
            defile.scrollSensitivity = 40f;
            var vue = FabriqueUI.Rect("Vue", zone);
            FabriqueUI.Etirer(vue);
            vue.offsetMax = new Vector2(-LargeurBarre - 4f, 0f);
            vue.gameObject.AddComponent<RectMask2D>();
            vue.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            vueProduits = vue;
            listeProduits = FabriqueUI.Rect("Contenu", vue);
            listeProduits.anchorMin = new Vector2(0f, 1f); listeProduits.anchorMax = new Vector2(1f, 1f); listeProduits.pivot = new Vector2(0.5f, 1f);
            listeProduits.anchoredPosition = Vector2.zero;
            listeProduits.sizeDelta = Vector2.zero;
            defile.viewport = vue;
            defile.content = listeProduits;

            var rail = StyleRanch.Arrondi(zone, "Barre", new Color(Brun.r, Brun.g, Brun.b, 0.12f), 6f);
            rail.raycastTarget = true;
            var rr = rail.rectTransform;
            rr.anchorMin = new Vector2(1f, 0f); rr.anchorMax = new Vector2(1f, 1f); rr.pivot = new Vector2(1f, 0.5f);
            rr.sizeDelta = new Vector2(LargeurBarre, -8f);
            rr.anchoredPosition = Vector2.zero;
            var glissiere = FabriqueUI.Rect("Glissiere", rr);
            FabriqueUI.Etirer(glissiere);
            var poignee = StyleRanch.Arrondi(glissiere, "Poignee", Color.white, 6f);
            poignee.raycastTarget = true;
            FabriqueUI.Etirer(poignee.rectTransform);
            var barre = rail.gameObject.AddComponent<Scrollbar>();
            barre.direction = Scrollbar.Direction.BottomToTop;
            barre.handleRect = poignee.rectTransform;
            barre.targetGraphic = poignee;
            var teintes = barre.colors;
            teintes.normalColor = new Color(Brun.r, Brun.g, Brun.b, 0.55f);
            teintes.highlightedColor = new Color(Brun.r, Brun.g, Brun.b, 0.8f);
            teintes.pressedColor = Brun;
            teintes.selectedColor = teintes.normalColor;
            teintes.fadeDuration = 0.08f;
            barre.colors = teintes;
            defile.verticalScrollbar = barre;
            defile.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }

        void ConstruireFiche()
        {
            var c = Carte("Fiche", XFiche, LargeurFiche);
            // la grande image, centrée, sans cadre ni fond (Benjamin, 2026-11-11 : « recentre l'image, enlève cette couleur autour ») : son
            // propre fond de couleur est découpé (SansFond)
            grandeImage = Icone(c, null, Color.white);
            // des filets pour séparer l'image, le texte et l'achat (Benjamin, 2026-11-11 : « aucune séparation »)
            Case(FabriqueUI.Panneau(c, "Separation image", Trait).rectTransform, 24f, 214f, LargeurFiche - 48f, 1.5f);
            Centre(grandeImage, LargeurFiche / 2f, 14f + 98f, 196f);   // par son centre : « proportions gardées » s'aligne sur le pivot

            nomFiche = Ecrire(c, "", 30, Encre, StyleRanch.Titre, TextAlignmentOptions.MidlineLeft);
            Case(nomFiche.rectTransform, 24f, 222f, LargeurFiche - 48f, 40f);
            nomFiche.enableAutoSizing = true;
            nomFiche.fontSizeMin = 20f;
            nomFiche.fontSizeMax = 30f;
            // la phrase du produit sous son nom (Benjamin, 2026-11-11), puis le titre « Caractéristiques » (gros, gras, orangé) et une ligne par
            // caractéristique : son icône, ce que c'est (Eau, Œufs…), sa valeur en gras à droite
            descriptionFiche = Ecrire(c, "", 18, Brun, StyleRanch.Courante, TextAlignmentOptions.TopLeft);
            descriptionFiche.textWrappingMode = TextWrappingModes.Normal;
            descriptionFiche.lineSpacing = 2f;
            Case(descriptionFiche.rectTransform, 24f, 264f, LargeurFiche - 48f, 50f);
            descriptionFiche.enableAutoSizing = true;
            descriptionFiche.fontSizeMin = 13f;
            descriptionFiche.fontSizeMax = 18f;
            titreCaracteristiques = Ecrire(c, "Caractéristiques", 24, Orange, StyleRanch.Titre, TextAlignmentOptions.MidlineLeft);
            Case(titreCaracteristiques.rectTransform, 24f, 320f, LargeurFiche - 48f, 30f);
            traitCaracteristiques = FabriqueUI.Panneau(c, "Trait", new Color(Orange.r, Orange.g, Orange.b, 0.45f));
            Case(traitCaracteristiques.rectTransform, 24f, 352f, LargeurFiche - 48f, 1.5f);
            pastilles = FabriqueUI.Rect("Caracteristiques", c);
            Case(pastilles, 24f, 358f, LargeurFiche - 48f, 72f);
            // sans caractéristiques : la ligne de détails (texte), à la même place
            detailsFiche = Ecrire(c, "", 18, Brun, StyleRanch.Grasse, TextAlignmentOptions.MidlineLeft);
            Case(detailsFiche.rectTransform, 25f, 362f, LargeurFiche - 48f, 26f);
            detailsFiche.enableAutoSizing = true;
            detailsFiche.fontSizeMin = 13f;
            detailsFiche.fontSizeMax = 18f;

            // la quantité : − n +, plus petits (Benjamin, 2026-11-11) ; à droite, « Inventaire plein » quand c'est lui qui limite
            const float Bouton = 34f, HauteurAchat = 56f;
            float yQuantite = HauteurCol - 16f - HauteurAchat - 12f - Bouton;
            zoneMoins = PetitBouton(c, "Moins", "−", 24f, yQuantite, Bouton, out fondMoins);
            quantiteFiche = Ecrire(c, "", 22, Encre, StyleRanch.Grasse, TextAlignmentOptions.Center);
            Case(quantiteFiche.rectTransform, 24f + Bouton + 4f, yQuantite, 52f, Bouton);
            zonePlus = PetitBouton(c, "Plus", "+", 24f + Bouton + 4f + 52f + 4f, yQuantite, Bouton, out fondPlus);
            limiteQuantite = Ecrire(c, "", 16, RougeLimite, StyleRanch.Grasse, TextAlignmentOptions.MidlineLeft);
            Case(limiteQuantite.rectTransform, 24f + 2f * Bouton + 64f + 12f, yQuantite, LargeurFiche - 48f - (2f * Bouton + 64f + 12f), Bouton);

            // « Acheter » : vert, moins haut, sans pièce (Benjamin, 2026-11-11 : « trop gros, enlève l'icône euro ») ; le total à droite
            // étroit et centré (Benjamin, 2026-11-11 : « recentre-le, ça fait bizarre ce grand espace entre Acheter et le prix »)
            const float la = 290f;
            zoneAcheter = FabriqueUI.Rect("Acheter", c);
            Case(zoneAcheter, (LargeurFiche - la) / 2f, HauteurCol - 16f - HauteurAchat, la, HauteurAchat);
            StyleRanch.Centrer(zoneAcheter);
            fondAcheter = StyleRanch.Surface(zoneAcheter, "Fond", TexturesCommerce.Vert(la, HauteurAchat, 8f));
            FabriqueUI.Etirer(fondAcheter.rectTransform);
            libelleAcheter = Ecrire(zoneAcheter, "", 22, Color.white, StyleRanch.Grasse, TextAlignmentOptions.MidlineLeft);
            Case(libelleAcheter.rectTransform, 20f, 0f, la - 20f - 128f, HauteurAchat);
            libelleAcheter.enableAutoSizing = true;
            libelleAcheter.fontSizeMin = 14f;
            libelleAcheter.fontSizeMax = 22f;
            separationAcheter = FabriqueUI.Panneau(zoneAcheter, "Separation", new Color(1f, 1f, 1f, 0.35f));
            Case(separationAcheter.rectTransform, la - 124f, 14f, 1.5f, HauteurAchat - 28f);
            prixAcheter = Ecrire(zoneAcheter, "", 24, Color.white, StyleRanch.Grasse, TextAlignmentOptions.Center);
            Case(prixAcheter.rectTransform, la - 120f, 0f, 110f, HauteurAchat);
            prixAcheter.enableAutoSizing = true;
            prixAcheter.fontSizeMin = 14f;
            prixAcheter.fontSizeMax = 24f;
        }

        static readonly Color RougeLimite = new Color(0.7f, 0.25f, 0.18f);
        TMP_Text limiteQuantite;
        float eclatLimite = -10f;

        RectTransform pastilles;
        string pastillesPour;
        Image separationAcheter;

        static readonly Color Orange = new Color(0.8f, 0.45f, 0.14f);
        TMP_Text titreCaracteristiques;
        Image traitCaracteristiques;
        const float HauteurCaracteristique = 34f;

        // Les caractéristiques de la fiche, refaites quand le produit (ou ses valeurs) change.
        void Pastilles(MenuMagasin.Produit p)
        {
            if (!pastilles) return;   // un menu construit avant cette version (Play rapide) : rien
            var liste = p?.caracteristiques;
            string cle = p == null ? "" : p.nom + "|" + (liste == null ? "" : string.Join("|", liste.ConvertAll(x => x.valeur)));
            bool avec = liste != null && liste.Count > 0;
            bool details = !avec && p != null && !string.IsNullOrEmpty(p.details);
            detailsFiche.gameObject.SetActive(details);
            titreCaracteristiques.gameObject.SetActive(avec || details);
            traitCaracteristiques.gameObject.SetActive(avec || details);
            if (cle == pastillesPour) return;
            pastillesPour = cle;
            foreach (Transform t in pastilles) Destroy(t.gameObject);
            if (!avec) return;
            float largeur = LargeurFiche - 48f;
            for (int i = 0; i < liste.Count; i++)
            {
                var car = liste[i];
                float y = i * HauteurCaracteristique;
                if (i % 2 == 1) Case(StyleRanch.Arrondi(pastilles, "Rayure", new Color(Brun.r, Brun.g, Brun.b, 0.05f), 3f).rectTransform, 0f, y + 2f, largeur, HauteurCaracteristique - 4f);
                Centre(Icone(pastilles, car.icone, Orange), 16f, y + HauteurCaracteristique / 2f, 22f);
                var quoi = Ecrire(pastilles, "", 19, Brun, StyleRanch.Moyenne, TextAlignmentOptions.MidlineLeft);
                quoi.text = Langue.T(car.nom ?? "");
                Case(quoi.rectTransform, 38f, y, largeur - 38f - 120f, HauteurCaracteristique);
                var valeur = Ecrire(pastilles, "", 21, Encre, StyleRanch.Grasse, TextAlignmentOptions.MidlineRight);
                valeur.text = car.valeur;
                Case(valeur.rectTransform, largeur - 130f, y, 122f, HauteurCaracteristique);
            }
        }

        RectTransform PetitBouton(RectTransform parent, string nom, string signe, float x, float y, float taille, out Image fond)
        {
            var zone = FabriqueUI.Rect(nom, parent);
            Case(zone, x, y, taille, taille);
            StyleRanch.Centrer(zone);
            fond = StyleRanch.Surface(zone, "Fond", StyleRanch.Relief(taille, taille, 7f, Fond, FondBas, Filet, 0.06f));
            FabriqueUI.Etirer(fond.rectTransform);
            Case(Ecrire(zone, signe, 22, Encre, StyleRanch.Grasse, TextAlignmentOptions.Center).rectTransform, 0f, -1f, taille, taille);
            return zone;
        }

        // ───── les rayons (un par groupe, dans l'ordre du magasin) et les lignes de produits ─────

        // Refait la liste des groupes (rangée dans « groupes ») ; appelée seulement quand les produits sont recalculés.
        void ActualiserGroupes()
        {
            groupes.Clear();
            foreach (var p in produits) if (!groupes.Contains(p.groupe ?? "")) groupes.Add(p.groupe ?? "");
        }

        void RemplirRayons(List<string> groupes)
        {
            bool memes = groupes.Count == rayons.Count;
            for (int i = 0; memes && i < groupes.Count; i++) memes = rayons[i].groupe == groupes[i];
            if (memes) return;
            foreach (var r in rayons) if (r.rect) Destroy(r.rect.gameObject);
            rayons.Clear();
            float largeur = LargeurRayons - 24f;
            for (int i = 0; i < groupes.Count; i++)
            {
                var r = new Rayon { groupe = groupes[i] };
                r.rect = FabriqueUI.Rect("Rayon", listeRayons);
                Case(r.rect, 0f, i * (HauteurRayon + 4f), largeur, HauteurRayon);
                StyleRanch.Centrer(r.rect);
                // une carte : fond clair et bordure fine (Benjamin, 2026-11-11 : « aucune séparation ; ajoute des bordures »)
                r.fond = StyleRanch.Arrondi(r.rect, "Fond", CarteRepos, 3f);
                FabriqueUI.Etirer(r.fond.rectTransform);
                r.bord = StyleRanch.Filet(r.rect, "Bord", Trait, 3f);
                FabriqueUI.Etirer(r.bord.rectTransform);
                r.accent = FabriqueUI.Panneau(r.rect, "Accent", OrPalier);
                Case(r.accent.rectTransform, 0f, 9f, 3f, HauteurRayon - 18f);
                r.nom = Ecrire(r.rect, "", 20, Encre, StyleRanch.Grasse, TextAlignmentOptions.MidlineLeft);
                Case(r.nom.rectTransform, 16f, 0f, largeur - 16f - 44f, HauteurRayon);
                r.nom.enableAutoSizing = true;
                r.nom.fontSizeMin = 14f;
                r.nom.fontSizeMax = 20f;
                r.nombre = Ecrire(r.rect, "", 16, Brun, StyleRanch.Moyenne, TextAlignmentOptions.MidlineRight);
                Case(r.nombre.rectTransform, largeur - 44f, 0f, 32f, HauteurRayon);
                rayons.Add(r);
            }
        }

        void RemplirProduits(List<MenuMagasin.Produit> duRayon)
        {
            bool memes = duRayon.Count == lignes.Count;
            for (int i = 0; memes && i < duRayon.Count; i++) memes = lignes[i].produit != null && lignes[i].produit.nom == duRayon[i].nom;
            if (!memes)
            {
                foreach (var l in lignes) if (l.rect) Destroy(l.rect.gameObject);
                lignes.Clear();
                float largeur = LargeurProduits - 24f - LargeurBarre - 4f;
                for (int i = 0; i < duRayon.Count; i++)
                {
                    var l = new Ligne();
                    l.rect = FabriqueUI.Rect("Produit", listeProduits);
                    Case(l.rect, 0f, i * (HauteurProduit + 6f), largeur, HauteurProduit);
                    StyleRanch.Centrer(l.rect);
                    l.fond = StyleRanch.Arrondi(l.rect, "Fond", CarteRepos, 3f);
                    FabriqueUI.Etirer(l.fond.rectTransform);
                    l.bord = StyleRanch.Filet(l.rect, "Bord", Trait, 3f);
                    FabriqueUI.Etirer(l.bord.rectTransform);
                    l.accent = FabriqueUI.Panneau(l.rect, "Accent", OrPalier);
                    Case(l.accent.rectTransform, 0f, 12f, 3f, HauteurProduit - 24f);
                    var cadreImage = StyleRanch.Arrondi(l.rect, "Cadre image", FondImage, 3f);
                    Case(cadreImage.rectTransform, 14f, 9f, 68f, 68f);
                    l.image = Icone(cadreImage.rectTransform, null, Color.white);
                    Centre(l.image, 34f, 34f, 58f);
                    l.nom = Ecrire(l.rect, "", 22, Encre, StyleRanch.Grasse, TextAlignmentOptions.MidlineLeft);
                    Case(l.nom.rectTransform, 96f, 14f, largeur - 96f - 120f, 30f);
                    l.nom.enableAutoSizing = true;
                    l.nom.fontSizeMin = 15f;
                    l.nom.fontSizeMax = 22f;
                    l.iconeEtat = Icone(l.rect, null, Brun);
                    Centre(l.iconeEtat, 97f + 9f, 58f, 18f);
                    l.etat = Ecrire(l.rect, "", 16, Brun, StyleRanch.Moyenne, TextAlignmentOptions.MidlineLeft);
                    Case(l.etat.rectTransform, 97f, 46f, largeur - 96f - 120f, 24f);
                    l.etat.enableAutoSizing = true;
                    l.etat.fontSizeMin = 12f;
                    l.etat.fontSizeMax = 16f;
                    l.prix = Ecrire(l.rect, "", 24, Encre, StyleRanch.Grasse, TextAlignmentOptions.MidlineRight);
                    Case(l.prix.rectTransform, largeur - 120f, 0f, 104f, HauteurProduit);
                    lignes.Add(l);
                }
                listeProduits.sizeDelta = new Vector2(0f, duRayon.Count * (HauteurProduit + 6f));
            }
            for (int i = 0; i < duRayon.Count; i++) lignes[i].produit = duRayon[i];
        }

        // ───── chaque image ─────

        protected override bool Rafraichir()
        {
            if (!magasin || !Mains || (horaires && !horaires.Ouvert)) return false;
            Animer();
            bool recalcule = false;
            if (Time.unscaledTime >= prochainCalcul)
            {
                produits = magasin.Catalogue();
                prochainCalcul = Time.unscaledTime + IntervalleCalcul;
                recalcule = true;
            }
            if (produits.Count == 0) return false;
            Apparaitre();

            // Les listes dérivées (groupes, produits du rayon) ne changent que si les produits sont recalculés ou si le rayon change.
            if (recalcule || groupes.Count == 0) ActualiserGroupes();
            if (rayon == null || !groupes.Contains(rayon)) rayon = groupes[0];
            var langue = Langue.Actuelle;
            bool listeSale = recalcule || rayon != rayonAffiche;
            if (listeSale)
            {
                RemplirRayons(groupes);
                duRayon.Clear();
                foreach (var p in produits) if ((p.groupe ?? "") == rayon) duRayon.Add(p);
                if (choisi == null || !duRayon.Exists(p => p.nom == choisi)) { choisi = duRayon.Count > 0 ? duRayon[0].nom : null; quantite = 1; }
                RemplirProduits(duRayon);
            }
            // Les textes ne sont réécrits que si les produits, le rayon, le produit choisi ou la langue ont changé.
            bool sale = listeSale || choisi != choisiAffiche || langue != langueAffichee;
            rayonAffiche = rayon;
            choisiAffiche = choisi;
            langueAffichee = langue;
            if (sale)
            {
                string titre = Langue.T(magasin.TitreAffiche);
                titreBoutique.text = titre;
                monogramme.text = string.IsNullOrEmpty(titre) ? "" : titre.Substring(0, 1).ToUpperInvariant();
                boutique.text = Langue.T("Magasin").ToUpperInvariant();
            }
            survolImage = -1;
            bool question = ConfirmationOuverte;

            for (int i = 0; i < rayons.Count; i++)
            {
                var r = rayons[i];
                bool estChoisi = r.groupe == rayon, dessus = !question && !estChoisi && SousLaSouris(r.rect);
                if (dessus) survolImage = 100 + i;
                StyleRanch.Approcher(r.fond, estChoisi ? CarteChoisie : dessus ? CarteSurvol : CarteRepos);
                StyleRanch.Approcher(r.bord, estChoisi ? OrPalier : dessus ? BordSurvol : Trait);
                StyleRanch.Grossir(r.rect, dessus, GrossiLigne);
                if (!sale) continue;
                r.accent.enabled = estChoisi;
                r.nom.text = Langue.T(string.IsNullOrEmpty(r.groupe) ? "Divers" : r.groupe);
                int nombre = 0;
                foreach (var p in produits) if ((p.groupe ?? "") == r.groupe) nombre++;
                r.nombre.text = nombre.ToString();
            }

            MenuMagasin.Produit fiche = null;
            for (int i = 0; i < lignes.Count; i++)
            {
                var l = lignes[i];
                var p = l.produit;
                bool estChoisi = p.nom == choisi, dessus = !question && !estChoisi && SurProduit(l.rect), grise = p.refus != null;
                if (estChoisi) fiche = p;
                if (dessus) survolImage = 200 + i;
                StyleRanch.Approcher(l.fond, estChoisi ? CarteChoisie : dessus ? CarteSurvol : CarteRepos);
                StyleRanch.Approcher(l.bord, estChoisi ? OrPalier : dessus ? BordSurvol : Trait);
                StyleRanch.Grossir(l.rect, dessus, GrossiLigne);
                if (!sale) continue;
                l.accent.enabled = estChoisi;
                l.image.sprite = SansFond(p.image);
                l.image.enabled = p.image;
                l.image.color = grise ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
                l.nom.text = Langue.T(p.nom);
                l.nom.color = grise ? Gris : Encre;
                // la première caractéristique (icône + valeur), sinon ses détails ; ou pourquoi on ne peut pas le prendre
                var premiere = p.refus == null && p.caracteristiques != null && p.caracteristiques.Count > 0 ? p.caracteristiques[0] : null;
                l.iconeEtat.enabled = premiere != null && premiere.icone;
                if (premiere != null && premiere.icone) l.iconeEtat.sprite = premiere.icone;
                l.etat.rectTransform.anchoredPosition = new Vector2(premiere != null ? 97f + 26f : 97f, -46f);
                l.etat.text = premiere != null ? string.Join("   ", p.caracteristiques.ConvertAll(x => x.valeur)) : Langue.T(p.refus ?? p.details ?? "");
                l.etat.color = grise ? Gris : Brun;
                // rien sous le nom (selle, licol…) : le nom au milieu de la ligne
                bool sousLeNom = !string.IsNullOrEmpty(l.etat.text);
                l.nom.rectTransform.anchoredPosition = new Vector2(96f, sousLeNom ? -14f : -(HauteurProduit - 30f) / 2f);
                l.prix.text = p.prixTexte != null ? Langue.T(p.prixTexte) : (p.vente ? "+" : "") + Prix(p.prix);
                l.prix.color = grise ? Gris : p.vente ? VertOk : Encre;
            }

            // la fiche
            bool possible = fiche != null && fiche.refus == null && fiche.destinations == null;
            if (fiche != null)
            {
                if (sale)
                {
                    grandeImage.sprite = SansFond(fiche.image);
                    grandeImage.enabled = fiche.image;
                    nomFiche.text = Langue.T(fiche.nom);
                    detailsFiche.text = Langue.T(fiche.details ?? "");
                    Pastilles(fiche);
                    descriptionFiche.text = Langue.T(fiche.description ?? "");
                }
                quantite = Mathf.Clamp(quantite, 1, Mathf.Max(1, fiche.max));
            }
            // la quantité, le bouton « Acheter » et son total : seulement si les produits ou la quantité ont changé
            bool ficheSale = sale || quantite != quantiteAffichee;
            quantiteAffichee = quantite;
            if (ficheSale) quantiteFiche.text = possible ? quantite.ToString() : "";
            bool moins = possible && quantite > 1, plus = possible && fiche.max > quantite;
            zoneMoins.gameObject.SetActive(possible);
            zonePlus.gameObject.SetActive(possible);
            bool surMoins = !question && moins && SousLaSouris(zoneMoins), surPlus = !question && plus && SousLaSouris(zonePlus);
            if (surMoins) survolImage = SurvolMoins;
            if (surPlus) survolImage = SurvolPlus;
            // au maximum (ou à 1) : le bouton est gris, son signe aussi, et il ne répond plus (Benjamin, 2026-11-11)
            StyleRanch.Approcher(fondMoins, !moins ? new Color(0.78f, 0.76f, 0.73f, 0.55f) : surMoins ? StyleRanch.Survol : Color.white);
            StyleRanch.Approcher(fondPlus, !plus ? new Color(0.78f, 0.76f, 0.73f, 0.55f) : surPlus ? StyleRanch.Survol : Color.white);
            var signeMoins = zoneMoins.GetComponentInChildren<TMP_Text>();
            var signePlus = zonePlus.GetComponentInChildren<TMP_Text>();
            if (signeMoins) signeMoins.color = moins ? Encre : new Color(Gris.r, Gris.g, Gris.b, 0.6f);
            if (signePlus) signePlus.color = plus ? Encre : new Color(Gris.r, Gris.g, Gris.b, 0.6f);
            StyleRanch.Grossir(zoneMoins, surMoins, GrossiBouton);
            StyleRanch.Grossir(zonePlus, surPlus, GrossiBouton);

            bool surAcheter = !question && SousLaSouris(zoneAcheter);
            if (surAcheter && possible) survolImage = SurvolAcheter;
            StyleRanch.Approcher(fondAcheter, !possible ? new Color(0.6f, 0.58f, 0.55f, 0.7f) : surAcheter ? Color.white : new Color(0.92f, 0.92f, 0.92f));
            StyleRanch.Grossir(zoneAcheter, surAcheter && possible, GrossiBouton);
            libelleAcheter.color = possible ? Color.white : new Color(1f, 1f, 1f, 0.75f);
            prixAcheter.color = libelleAcheter.color;
            if (ficheSale)
            {
                string verbe = fiche?.verbe ?? (fiche != null && fiche.vente ? "Vendre" : "Acheter");
                libelleAcheter.text = fiche == null ? "" : !possible ? Langue.T(fiche.refus ?? "Plus disponible") : Langue.T(verbe);
                // pas possible : ni pièce, ni trait, ni prix ; la raison au milieu du bouton (Benjamin, 2026-11-11 : « il y a un trait »)
                if (separationAcheter) separationAcheter.enabled = possible;
                prixAcheter.enabled = possible;
                float la = zoneAcheter.sizeDelta.x;
                libelleAcheter.alignment = possible ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
                float ha = zoneAcheter.sizeDelta.y;
                Case(libelleAcheter.rectTransform, possible ? 20f : 12f, 0f, possible ? la - 20f - 128f : la - 24f, ha);
                prixAcheter.text = !possible ? "—" : fiche.prixTexte != null ? Langue.T(fiche.prixTexte) : (fiche.vente ? "+" : "") + Prix(fiche.prix * quantite);
            }
            // au maximum à cause de l'inventaire : « Inventaire plein » à côté de la quantité ; il clignote quand on appuie sur +
            bool inventaireMax = possible && fiche.versInventaire && !fiche.vente && quantite >= fiche.max && Mains && fiche.max >= Mains.Inventaire.CasesLibres;
            if (limiteQuantite)
            {
                if (inventaireMax != limiteAffichee || sale)
                {
                    limiteAffichee = inventaireMax;
                    limiteQuantite.text = inventaireMax ? Langue.T("Inventaire plein") : "";
                }
                float eclat = Mathf.Clamp01(1f - (Time.unscaledTime - eclatLimite) / 0.5f);
                limiteQuantite.rectTransform.localScale = Vector3.one * (1f + 0.15f * eclat);
                limiteQuantite.color = Color.Lerp(RougeLimite, new Color(0.9f, 0.2f, 0.1f), eclat);
            }

            if (question)
            {
                survolImage = -1;
                if (LivraisonOuverte) SuivreLivraison();
                else SuivreConfirmation();
                SignalerSurvol(survolImage);
                return true;
            }
            SignalerSurvol(survolImage);
            Cliquer(fiche, possible, moins, plus);
            return true;
        }

        void Cliquer(MenuMagasin.Produit fiche, bool possible, bool moins, bool plus)
        {
            var souris = UnityEngine.InputSystem.Mouse.current;
            if (souris == null || !souris.leftButton.wasPressedThisFrame || Time.unscaledTime - apparition < 0.1f) return;
            foreach (var r in rayons)
            {
                if (!SousLaSouris(r.rect) || r.groupe == rayon) continue;
                // le son de l'onglet s'il en a un, sinon le clic (Benjamin, 2026-11-11 : « pas de bruit de clic sur les catégories »)
                var onglet = SonsInterface.Sons.commun.onglet;
                if (onglet != null && onglet.clip) onglet.Jouer();
                else SonsInterface.Sons.commun.clic.Jouer();
                rayon = r.groupe;
                choisi = null;
                quantite = 1;
                return;
            }
            foreach (var l in lignes)
            {
                if (!SurProduit(l.rect) || l.produit.nom == choisi) continue;
                SonsInterface.Sons.commun.clic.Jouer();
                choisi = l.produit.nom;
                quantite = 1;
                return;
            }
            if (SousLaSouris(zoneMoins) && zoneMoins.gameObject.activeInHierarchy)
            {
                if (moins) { quantite--; SonsInterface.Sons.commun.clic.Jouer(); }
                return;
            }
            if (SousLaSouris(zonePlus) && zonePlus.gameObject.activeInHierarchy)
            {
                if (plus) { quantite++; SonsInterface.Sons.commun.clic.Jouer(); }
                return;
            }
            if (!SousLaSouris(zoneAcheter) || fiche == null) return;
            if (!possible) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            SonsInterface.Sons.commun.clic.Jouer();
            OuvrirConfirmation(fiche);
        }

        // ───── « Acheter … ? » Oui / Non ─────

        RectTransform confirmation, carteOui, carteNon;
        Image fondOui, fondNon;
        TMP_Text question, detailQuestion;
        string aAcheter;
        int quantiteAAcheter;
        bool ConfirmationOuverte => (confirmation && confirmation.gameObject.activeSelf) || LivraisonOuverte;

        void ConstruireConfirmation()
        {
            confirmation = FabriqueUI.Rect("Confirmation", cadre);
            Case(confirmation, 0f, 0f, L, H);
            FabriqueUI.Etirer(StyleRanch.Arrondi(confirmation, "Voile", new Color(0.1f, 0.06f, 0.04f, 0.45f), 1.6f).rectTransform);
            const float lc = 580f, hc = 290f;
            float x = (L - lc) / 2f, y = (H - hc) / 2f;
            Case(StyleRanch.Arrondi(confirmation, "Ombre", new Color(0f, 0f, 0f, 0.3f), 2f).rectTransform, x, y + 6f, lc, hc);
            var carte = StyleRanch.Surface(confirmation, "Carte", TexturesCommerce.Papier(lc, hc, 12f, Fond, FondBas, Filet));
            Case(carte.rectTransform, x, y, lc, hc);
            var c = carte.rectTransform;
            question = Ecrire(c, "", 30, Encre, StyleRanch.Titre, TextAlignmentOptions.Center);
            Case(question.rectTransform, 30f, 36f, lc - 60f, 46f);
            question.enableAutoSizing = true;
            question.fontSizeMin = 20f;
            question.fontSizeMax = 30f;
            detailQuestion = Ecrire(c, "", 22, Brun, StyleRanch.Moyenne, TextAlignmentOptions.Center);
            Case(detailQuestion.rectTransform, 30f, 92f, lc - 60f, 30f);
            Case(FabriqueUI.Panneau(c, "Trait", Trait).rectTransform, 40f, 150f, lc - 80f, 1.5f);
            (carteOui, fondOui) = BoutonQuestion(c, "Oui", 50f, 186f, true);
            (carteNon, fondNon) = BoutonQuestion(c, "Non", lc - 50f - 220f, 186f, false);
            confirmation.gameObject.SetActive(false);
        }

        (RectTransform, Image) BoutonQuestion(RectTransform parent, string texte, float x, float y, bool principal)
        {
            var zone = FabriqueUI.Rect(texte, parent);
            Case(zone, x, y, 220f, 64f);
            StyleRanch.Centrer(zone);
            var fond = principal
                ? StyleRanch.Surface(zone, "Fond", TexturesCommerce.Vert(220f, 64f, 9f))
                : StyleRanch.Surface(zone, "Fond", StyleRanch.Relief(220f, 64f, 9f, Fond, FondBas, Filet, 0.06f));
            FabriqueUI.Etirer(fond.rectTransform);
            Case(Ecrire(zone, texte, 24, principal ? Color.white : Encre, StyleRanch.Grasse, TextAlignmentOptions.Center).rectTransform, 0f, 0f, 220f, 64f);
            return (zone, fond);
        }

        void OuvrirConfirmation(MenuMagasin.Produit produit)
        {
            aAcheter = produit.nom;
            quantiteAAcheter = quantite;
            string nom = Langue.T(produit.nom);
            string quoi = quantite > 1 ? $"{quantite} × {nom}" : nom;
            question.text = string.Format(Langue.T(produit.vente ? "Vendre {0} ?" : "Acheter {0} ?"), quoi);
            detailQuestion.text = string.Format(Langue.T(produit.vente ? "Il vous en donne {0}." : "Vous payez {0}."), Prix(produit.prix * quantite));
            if (produit.question != null) question.text = string.Format(Langue.T(produit.question), Langue.T(produit.prixTexte ?? quoi));
            if (produit.detailQuestion != null) detailQuestion.text = Langue.T(produit.detailQuestion);
            confirmation.gameObject.SetActive(true);
            confirmation.SetAsLastSibling();
            animations.SetAsLastSibling();
        }

        void FermerConfirmation()
        {
            aAcheter = null;
            if (confirmation) confirmation.gameObject.SetActive(false);
            FermerLivraison();
        }

        // ───── « Où récupérer … ? » (2026-11-14, Benjamin, les véhicules de Beckwood Trucks) ─────
        // Après « Oui », pour un produit qui a des livraisons (MenuMagasin.Produit.livraisons) : « Au magasin » (le premier lieu) et, s'il a
        // des habitations, « Choisir mon ranch » : la CARTE (la même que l'agence des Fox) avec SEULEMENT ses habitations ; un clic sur
        // l'une paie et livre là. [E] / Échap : rien n'est acheté.

        RectTransform livraison, carteRanchs, imageRanchs;
        RawImage fondRanchs;
        Rect zoneRanchs, fenetreRanchs;
        TMP_Text nomRanchSurvole;
        readonly List<(RectTransform zone, Image fond, int lieu)> choixLivraison = new List<(RectTransform, Image, int)>();
        readonly List<(RectTransform marque, Vector3 position, int lieu, string nom)> marquesRanchs = new List<(RectTransform, Vector3, int, string)>();
        string aLivrer;
        int quantiteALivrer;
        bool LivraisonOuverte => (livraison && livraison.gameObject.activeSelf) || CarteRanchsOuverte;
        bool CarteRanchsOuverte => carteRanchs && carteRanchs.gameObject.activeSelf;
        const int ChoisirSurLaCarte = -1;

        void OuvrirLivraison(MenuMagasin.Produit produit, string nom, int combien)
        {
            FermerLivraison();
            aLivrer = nom;
            quantiteALivrer = combien;
            livraison = FabriqueUI.Rect("Livraison", cadre);
            Case(livraison, 0f, 0f, L, H);
            FabriqueUI.Etirer(StyleRanch.Arrondi(livraison, "Voile", new Color(0.1f, 0.06f, 0.04f, 0.45f), 1.6f).rectTransform);
            bool ranchs = produit.livraisons.Exists(d => d.surCarte);
            // un bouton par lieu qui n'est pas sur la carte (« Au magasin » ; les terrains du joueur pour les bêtes du marché), puis « Choisir mon ranch »
            var boutons = new List<int>();
            for (int i = 0; i < produit.livraisons.Count; i++) if (!produit.livraisons[i].surCarte) boutons.Add(i);
            int n = boutons.Count + (ranchs ? 1 : 0);
            const float lc = 580f, hb = 64f, ecart = 14f, haut = 120f;
            float hc = haut + n * (hb + ecart) + 24f;
            float x = (L - lc) / 2f, y = (H - hc) / 2f;
            Case(StyleRanch.Arrondi(livraison, "Ombre", new Color(0f, 0f, 0f, 0.3f), 2f).rectTransform, x, y + 6f, lc, hc);
            var carte = StyleRanch.Surface(livraison, "Carte", TexturesCommerce.Papier(lc, hc, 12f, Fond, FondBas, Filet));
            Case(carte.rectTransform, x, y, lc, hc);
            var c = carte.rectTransform;
            var titre = Ecrire(c, string.Format(Langue.T(string.IsNullOrEmpty(produit.questionLivraison) ? "Où récupérer {0} ?" : produit.questionLivraison), Langue.T(nom)), 30, Encre, StyleRanch.Titre, TextAlignmentOptions.Center);
            Case(titre.rectTransform, 30f, 32f, lc - 60f, 46f);
            titre.enableAutoSizing = true;
            titre.fontSizeMin = 20f;
            titre.fontSizeMax = 30f;
            Case(FabriqueUI.Panneau(c, "Trait", Trait).rectTransform, 40f, 98f, lc - 80f, 1.5f);
            choixLivraison.Clear();
            for (int k = 0; k < boutons.Count; k++)
                choixLivraison.Add(BoutonLivraison(c, produit.livraisons[boutons[k]].nom, boutons[k], 50f, haut + k * (hb + ecart), lc - 100f, hb));
            if (ranchs) choixLivraison.Add(BoutonLivraison(c, "Choisir mon ranch", ChoisirSurLaCarte, 50f, haut + boutons.Count * (hb + ecart), lc - 100f, hb));
            livraison.SetAsLastSibling();
            animations.SetAsLastSibling();
        }

        (RectTransform, Image, int) BoutonLivraison(RectTransform parent, string texte, int lieu, float x, float y, float largeur, float hauteur)
        {
            var zone = FabriqueUI.Rect(texte, parent);
            Case(zone, x, y, largeur, hauteur);
            StyleRanch.Centrer(zone);
            var fond = StyleRanch.Surface(zone, "Fond", StyleRanch.Relief(largeur, hauteur, 9f, Fond, FondBas, Filet, 0.06f));
            FabriqueUI.Etirer(fond.rectTransform);
            Case(Ecrire(zone, Langue.T(texte), 24, Encre, StyleRanch.Grasse, TextAlignmentOptions.Center).rectTransform, 0f, 0f, largeur, hauteur);
            return (zone, fond, lieu);
        }

        void FermerLivraison()
        {
            aLivrer = null;
            choixLivraison.Clear();
            marquesRanchs.Clear();
            if (livraison) Destroy(livraison.gameObject);
            if (carteRanchs) Destroy(carteRanchs.gameObject);
            livraison = carteRanchs = null;
        }

        void SuivreLivraison()
        {
            if (CarteRanchsOuverte) { SuivreCarteRanchs(); return; }
            int sur = -1;
            for (int i = 0; i < choixLivraison.Count; i++)
            {
                var (zone, fond, _) = choixLivraison[i];
                bool dessus = zone && SousLaSouris(zone);
                if (dessus) { sur = i; survolImage = 3000 + i; }
                StyleRanch.Approcher(fond, dessus ? StyleRanch.Survol : Color.white);
                StyleRanch.Grossir(zone, dessus, GrossiBouton);
            }
            var souris = UnityEngine.InputSystem.Mouse.current;
            if (souris == null || !souris.leftButton.wasPressedThisFrame || sur < 0) return;
            int lieu = choixLivraison[sur].lieu;
            if (lieu == ChoisirSurLaCarte)
            {
                SonsInterface.Sons.commun.clic.Jouer();
                OuvrirCarteRanchs();
                return;
            }
            Livrer(lieu);
        }

        // Paie et livre au lieu « lieu » (index des livraisons du produit : 0 = au magasin).
        void Livrer(int lieu)
        {
            string nom = aLivrer;
            int combien = quantiteALivrer;
            FermerLivraison();
            var produit = magasin ? magasin.Catalogue().Find(p => p.nom == nom) : null;
            if (produit == null || produit.refus != null) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            int faits = magasin.AcheterDepuis(produit, combien, lieu);
            if (faits <= 0) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            MenuBoucher.JouerSonVente();
            AnimerAchat(produit, faits);
            if (produit.livraisons != null && lieu < produit.livraisons.Count && produit.livraisons[lieu].annonce != null)
                Mains.Inventaire.Annoncer(produit.livraisons[lieu].annonce);
            quantite = 1;
            prochainCalcul = 0f;
        }

        // ── la carte : seulement ses habitations ──

        void OuvrirCarteRanchs()
        {
            var produit = magasin ? magasin.Catalogue().Find(p => p.nom == aLivrer) : null;
            if (produit == null || produit.livraisons == null) return;
            if (livraison) livraison.gameObject.SetActive(false);
            carteRanchs = FabriqueUI.Rect("Choisir mon ranch", cadre);
            Case(carteRanchs, 0f, 0f, L, H);
            FabriqueUI.Etirer(StyleRanch.Arrondi(carteRanchs, "Voile", new Color(0.1f, 0.06f, 0.04f, 0.45f), 1.6f).rectTransform);
            const float lc = 700f, hc = 720f, cote = 600f;
            float x = (L - lc) / 2f, y = (H - hc) / 2f;
            Case(StyleRanch.Arrondi(carteRanchs, "Ombre", new Color(0f, 0f, 0f, 0.3f), 2f).rectTransform, x, y + 6f, lc, hc);
            var carte = StyleRanch.Surface(carteRanchs, "Carte", TexturesCommerce.Papier(lc, hc, 12f, Fond, FondBas, Filet));
            Case(carte.rectTransform, x, y, lc, hc);
            var c = carte.rectTransform;
            var titre = Ecrire(c, Langue.T("Choisir mon ranch"), 30, Encre, StyleRanch.Titre, TextAlignmentOptions.Center);
            Case(titre.rectTransform, 30f, 24f, lc - 60f, 46f);
            Case(FabriqueUI.Panneau(c, "Trait", Trait).rectTransform, 40f, 80f, lc - 80f, 1.5f);
            // le dessin de la carte (celui de l'agence des Fox), cadré sur ses habitations
            Case(StyleRanch.Arrondi(c, "Passe-partout", new Color(0.35f, 0.27f, 0.2f), 2f).rectTransform, (lc - cote) / 2f - 3f, 100f - 3f, cote + 6f, cote + 6f);
            imageRanchs = FabriqueUI.Rect("Image", c);
            Case(imageRanchs, (lc - cote) / 2f, 100f, cote, cote);
            fondRanchs = imageRanchs.gameObject.AddComponent<RawImage>();
            fondRanchs.raycastTarget = false;
            imageRanchs.gameObject.AddComponent<RectMask2D>();
            var voile = FabriqueUI.Panneau(imageRanchs, "Voile", new Color(0.97f, 0.94f, 0.88f, 0.32f));
            FabriqueUI.Etirer(voile.rectTransform);
            PreparerFondRanchs(produit);

            marquesRanchs.Clear();
            for (int i = 0; i < produit.livraisons.Count; i++)
            {
                var d = produit.livraisons[i];
                if (!d.surCarte) continue;
                var marque = FabriqueUI.Rect(d.nom, imageRanchs);
                marque.anchorMin = marque.anchorMax = new Vector2(0f, 0f);
                marque.pivot = new Vector2(0.5f, 0.5f);
                marque.sizeDelta = new Vector2(46f, 46f);
                var ombre = FabriqueUI.Panneau(marque, "Ombre", new Color(0f, 0f, 0f, 0.3f));
                ombre.sprite = IconesDessinees.Cercle();
                FabriqueUI.Etirer(ombre.rectTransform, -2f);
                ombre.rectTransform.anchoredPosition = new Vector2(0f, -2f);
                var anneau = FabriqueUI.Panneau(marque, "Anneau", new Color(0.95f, 0.74f, 0.3f));
                anneau.sprite = IconesDessinees.Cercle();
                FabriqueUI.Etirer(anneau.rectTransform);
                var fond = FabriqueUI.Panneau(marque, "Fond", new Color(0.14f, 0.09f, 0.06f));
                fond.sprite = IconesDessinees.Cercle();
                FabriqueUI.Etirer(fond.rectTransform, 3f);
                var dessin = FabriqueUI.Panneau(marque, "Maison", new Color(0.95f, 0.74f, 0.3f));
                dessin.sprite = IconesCarte.De(IconesCarte.Forme.Maison);
                dessin.preserveAspect = true;
                FabriqueUI.Etirer(dessin.rectTransform, 10f);
                marquesRanchs.Add((marque, d.position, i, d.nom));
            }
            // le nom de l'habitation survolée, sous la carte
            nomRanchSurvole = Ecrire(c, "", 24, Brun, StyleRanch.Grasse, TextAlignmentOptions.Center);
            Case(nomRanchSurvole.rectTransform, 30f, 100f + cote + 2f, lc - 60f, hc - cote - 110f);
            carteRanchs.SetAsLastSibling();
            animations.SetAsLastSibling();
        }

        // La carte dessinée (d'avance par l'agence, sinon dessinée maintenant) et la fenêtre qui montre toutes ses habitations.
        void PreparerFondRanchs(MenuMagasin.Produit produit)
        {
            var agence = FindAnyObjectByType<MenuAgenceFox>(FindObjectsInactive.Include);
            Texture texture = null;
            if (agence && agence.CarteDAvance) { texture = agence.CarteDAvance; zoneRanchs = agence.ZoneDAvance; }
            else if (CarteDessinee.Prete) { texture = CarteDessinee.Texture; zoneRanchs = CarteDessinee.Zone; }
            else
            {
                zoneRanchs = agence ? agence.ZoneComplete() : new Rect(-450f, -450f, 900f, 900f);
                if (!CarteDessinee.EnCours) StartCoroutine(CarteDessinee.Dessiner(zoneRanchs));
            }
            fondRanchs.texture = texture;
            fondRanchs.color = texture ? Color.white : new Color(0.9f, 0.86f, 0.78f);
            // la fenêtre : un carré autour de ses habitations (au moins 300 m, 120 m de marge)
            bool premier = true;
            Rect boite = default;
            foreach (var d in produit.livraisons)
            {
                if (!d.surCarte) continue;
                var p = new Vector2(d.position.x, d.position.z);
                if (premier) { boite = new Rect(p, Vector2.zero); premier = false; }
                else boite = Rect.MinMaxRect(Mathf.Min(boite.xMin, p.x), Mathf.Min(boite.yMin, p.y), Mathf.Max(boite.xMax, p.x), Mathf.Max(boite.yMax, p.y));
            }
            float cote = Mathf.Max(300f, Mathf.Max(boite.width, boite.height) + 240f);
            var centre = boite.center;
            float w = Mathf.Min(1f, cote / Mathf.Max(1f, zoneRanchs.width)), h = Mathf.Min(1f, cote / Mathf.Max(1f, zoneRanchs.height));
            float u = (centre.x - zoneRanchs.xMin) / zoneRanchs.width - w / 2f, v = (centre.y - zoneRanchs.yMin) / zoneRanchs.height - h / 2f;
            fenetreRanchs = new Rect(Mathf.Clamp(u, 0f, 1f - w), Mathf.Clamp(v, 0f, 1f - h), w, h);
            fondRanchs.uvRect = fenetreRanchs;
        }

        void SuivreCarteRanchs()
        {
            // la carte dessinée arrive (dessin en cours à l'ouverture)
            if (!fondRanchs.texture && CarteDessinee.Prete)
            {
                fondRanchs.texture = CarteDessinee.Texture;
                fondRanchs.color = Color.white;
            }
            float cote = imageRanchs.rect.width;
            int sur = -1;
            for (int i = 0; i < marquesRanchs.Count; i++)
            {
                var (marque, position, _, _) = marquesRanchs[i];
                float u = (position.x - zoneRanchs.xMin) / zoneRanchs.width, v = (position.z - zoneRanchs.yMin) / zoneRanchs.height;
                marque.anchoredPosition = new Vector2((u - fenetreRanchs.xMin) / fenetreRanchs.width * cote, (v - fenetreRanchs.yMin) / fenetreRanchs.height * cote);
                bool dessus = SousLaSouris(marque);
                if (dessus) { sur = i; survolImage = 4000 + i; }
                StyleRanch.Grossir(marque, dessus, 1.2f);
            }
            nomRanchSurvole.text = sur >= 0 ? Langue.T(marquesRanchs[sur].nom) : "";
            var souris = UnityEngine.InputSystem.Mouse.current;
            if (souris == null || !souris.leftButton.wasPressedThisFrame || sur < 0) return;
            Livrer(marquesRanchs[sur].lieu);
        }

        void SuivreConfirmation()
        {
            bool surOui = SousLaSouris(carteOui), surNon = SousLaSouris(carteNon);
            if (surOui) survolImage = 2000;
            if (surNon) survolImage = 2001;
            StyleRanch.Approcher(fondOui, surOui ? Color.white : new Color(0.88f, 0.88f, 0.88f));
            StyleRanch.Approcher(fondNon, surNon ? StyleRanch.Survol : Color.white);
            StyleRanch.Grossir(carteOui, surOui, GrossiBouton);
            StyleRanch.Grossir(carteNon, surNon, GrossiBouton);
            var souris = UnityEngine.InputSystem.Mouse.current;
            if (souris == null || !souris.leftButton.wasPressedThisFrame) return;
            if (surNon) { SonsInterface.Sons.commun.clic.Jouer(); FermerConfirmation(); }
            else if (surOui) Conclure();
        }

        // [E] ou Échap pendant la question : on revient en arrière (le menu reste ouvert).
        protected override void Update()
        {
            var clavier = UnityEngine.InputSystem.Keyboard.current;
            if (EstOuvert && ConfirmationOuverte && clavier != null && (clavier.eKey.wasPressedThisFrame || clavier.escapeKey.wasPressedThisFrame))
            {
                SonsInterface.Sons.commun.clic.Jouer();
                FermerConfirmation();
                return;
            }
            base.Update();
        }

        // ───── l'achat conclu : le son de la transaction, le prix qui s'envole, l'objet qui saute ─────

        void Conclure()
        {
            string nom = aAcheter;
            int combien = quantiteAAcheter;
            FermerConfirmation();
            var produit = magasin ? magasin.Catalogue().Find(p => p.nom == nom) : null;
            if (produit == null || produit.refus != null) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            // plusieurs lieux où le récupérer (ici, ses propriétés) : on demande d'abord où
            if (!produit.vente && produit.livraisons != null && (produit.livraisons.Count > 1 || (produit.demanderLieu && produit.livraisons.Count > 0)) && produit.livrerA != null)
            {
                SonsInterface.Sons.commun.clic.Jouer();
                OuvrirLivraison(produit, nom, combien);
                return;
            }
            int faits = magasin.AcheterDepuis(produit, combien);
            if (faits <= 0) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            MenuBoucher.JouerSonVente();
            AnimerAchat(produit, faits);
            if (produit.versInventaire && !produit.vente)
                Mains.Inventaire.Annoncer($"{(faits > 1 ? $"{faits} × " : "")}{produit.nom} : dans ton inventaire");
            else if (produit.annonce != null && !produit.vente)
                Mains.Inventaire.Annoncer(produit.annonce);
            quantite = 1;
            prochainCalcul = 0f;   // les prix, refus et quantités : tout de suite
        }

        class Eclat
        {
            public Graphic graphique;
            public Vector2 position, vitesse;
            public float debut, duree, rotation;
            public bool texte, objet;
        }
        readonly List<Eclat> eclats = new List<Eclat>();

        void AnimerAchat(MenuMagasin.Produit produit, int nombre)
        {
            Vector2 bouton = new Vector2(XFiche + LargeurFiche / 2f, -(YHaut + HauteurCol - 16f - 28f));
            var montant = Ecrire(animations, (produit.vente ? "+" : "−") + (produit.prixTexte != null ? Langue.T(produit.prixTexte) : Prix(produit.prix * nombre)), 44, produit.vente ? OrPalier : Brun,
                StyleRanch.Grasse, TextAlignmentOptions.Center);
            FabriqueUI.Contourer(montant, new Color(1f, 0.97f, 0.9f, 0.9f), 0.2f);
            var r = montant.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(360f, 70f);
            eclats.Add(new Eclat { graphique = montant, position = bouton, vitesse = new Vector2(0f, 95f), debut = Time.unscaledTime, duree = 1.25f, texte = true });
            // (plus d'image de l'objet qui saute : retirée à la demande de Benjamin, 2026-11-11)
            var hasard = new System.Random(produit.prix * 31 + nombre);
            for (int i = 0; i < 10; i++)
            {
                var piece = FabriqueUI.Panneau(animations, "Piece", i % 3 == 0 ? Dore : OrPalier);
                piece.sprite = IconesDessinees.Cercle();
                piece.raycastTarget = false;
                float taille = 12f + (float)hasard.NextDouble() * 10f;
                piece.rectTransform.anchorMin = piece.rectTransform.anchorMax = new Vector2(0f, 1f);
                piece.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                piece.rectTransform.sizeDelta = new Vector2(taille, taille * 0.8f);
                float angle = Mathf.Lerp(40f, 140f, (float)hasard.NextDouble()) * Mathf.Deg2Rad;
                float vitesse = 240f + (float)hasard.NextDouble() * 220f;
                eclats.Add(new Eclat
                {
                    graphique = piece, position = bouton + new Vector2(((float)hasard.NextDouble() - 0.5f) * 80f, 0f),
                    vitesse = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * vitesse, debut = Time.unscaledTime,
                    duree = 0.75f + (float)hasard.NextDouble() * 0.3f, rotation = ((float)hasard.NextDouble() - 0.5f) * 720f,
                });
            }
            fondAcheter.color = Color.white;
            animations.SetAsLastSibling();
        }

        void Animer()
        {
            float maintenant = Time.unscaledTime;
            for (int i = eclats.Count - 1; i >= 0; i--)
            {
                var e = eclats[i];
                float t = maintenant - e.debut;
                if (t >= e.duree || !e.graphique)
                {
                    if (e.graphique) Destroy(e.graphique.gameObject);
                    eclats.RemoveAt(i);
                    continue;
                }
                var r = e.graphique.rectTransform;
                var c = e.graphique.color;
                if (e.texte)
                {
                    float pop = t < 0.18f ? Mathf.Lerp(0.6f, 1.15f, t / 0.18f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((t - 0.18f) / 0.15f));
                    r.localScale = Vector3.one * pop;
                    r.anchoredPosition = e.position + new Vector2(0f, e.vitesse.y * (1f - Mathf.Exp(-t * 2.2f)) / 2.2f * 1.6f);
                    c.a = 1f - Mathf.Clamp01((t - e.duree + 0.45f) / 0.45f);
                }
                else if (e.objet)
                {
                    // un saut : grossit, monte un peu, retombe en rapetissant, s'efface
                    float u = t / e.duree;
                    r.localScale = Vector3.one * (u < 0.3f ? Mathf.Lerp(0.8f, 1.25f, u / 0.3f) : Mathf.Lerp(1.25f, 0.5f, (u - 0.3f) / 0.7f));
                    r.anchoredPosition = e.position + new Vector2(0f, Mathf.Sin(u * Mathf.PI) * 60f);
                    c.a = 1f - Mathf.Clamp01((u - 0.55f) / 0.45f);
                }
                else
                {
                    r.anchoredPosition = e.position + e.vitesse * t + new Vector2(0f, -0.5f * 1100f * t * t);
                    r.localRotation = Quaternion.Euler(0f, 0f, e.rotation * t);
                    c.a = 1f - Mathf.Clamp01((t - e.duree * 0.55f) / (e.duree * 0.45f));
                }
                e.graphique.color = c;
            }
        }

        // ───── l'image d'un produit sans son fond de couleur ─────
        // Les images des objets (celles de l'inventaire) ont un fond uni (un carré beige) : on le rend transparent, en partant des bords
        // (remplissage : seul le fond qui touche le bord part, pas une couleur pareille au milieu de l'objet), bord adouci. Une copie par
        // image, gardée ; une image déjà transparente sur ses bords reste telle quelle.
        static readonly Dictionary<Sprite, Sprite> sansFond = new Dictionary<Sprite, Sprite>();

        // (MenuMagasin, en avance) détoure l'image maintenant, pour que l'ouverture du menu ne le fasse pas.
        public static void PreparerImage(Sprite sprite) => SansFond(sprite);
        public static bool ImagePrete(Sprite sprite) => sprite && sansFond.TryGetValue(sprite, out var s) && s;

        static Sprite SansFond(Sprite sprite)
        {
            if (!sprite) return null;
            if (sansFond.TryGetValue(sprite, out var deja) && deja) return deja;
            Sprite resultat = sprite;
            try { resultat = Decouper(sprite) ?? sprite; }
            catch (System.Exception e) { Debug.LogWarning($"Ranch : fond de l'image « {sprite.name} » non retiré : {e.Message}"); }
            sansFond[sprite] = resultat;
            return resultat;
        }

        static Sprite Decouper(Sprite sprite)
        {
            var source = sprite.texture;
            var zone = sprite.textureRect;
            int l = Mathf.RoundToInt(zone.width), h = Mathf.RoundToInt(zone.height);
            if (l < 4 || h < 4) return null;
            // lisible même si la texture ne l'est pas : recopiée par la carte graphique
            // (2026-12-08) seulement la zone de l'image, pixel pour pixel (pas toute la texture)
            var rt = RenderTexture.GetTemporary(l, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(source, rt, new Vector2((float)l / source.width, (float)h / source.height),
                new Vector2(zone.x / source.width, zone.y / source.height));
            var avant = RenderTexture.active;
            RenderTexture.active = rt;
            var lu = new Texture2D(l, h, TextureFormat.RGBA32, false);
            lu.ReadPixels(new Rect(0, 0, l, h), 0, 0);
            lu.Apply();
            RenderTexture.active = avant;
            RenderTexture.ReleaseTemporary(rt);

            var px = lu.GetPixels32();
            Color32 fond = px[0];
            if (fond.a < 128) { Object.Destroy(lu); return null; }   // déjà transparente
            const float Proche = 0.13f, Doux = 0.07f;
            float Ecart(Color32 c) => Mathf.Sqrt(((c.r - fond.r) * (c.r - fond.r) + (c.g - fond.g) * (c.g - fond.g) + (c.b - fond.b) * (c.b - fond.b)) / 3f) / 255f;
            var vu = new bool[px.Length];
            var file = new Queue<int>();
            void Essayer(int i)
            {
                if (vu[i]) return;
                vu[i] = true;
                if (Ecart(px[i]) < Proche + Doux) file.Enqueue(i);
            }
            for (int x = 0; x < l; x++) { Essayer(x); Essayer((h - 1) * l + x); }
            for (int y = 0; y < h; y++) { Essayer(y * l); Essayer(y * l + l - 1); }
            while (file.Count > 0)
            {
                int i = file.Dequeue();
                float e = Ecart(px[i]);
                var c = px[i];
                c.a = (byte)Mathf.RoundToInt(c.a * Mathf.Clamp01((e - Proche) / Doux));
                px[i] = c;
                if (e >= Proche) continue;   // bord adouci : on ne passe pas au-delà
                int x = i % l, y = i / l;
                if (x > 0) Essayer(i - 1);
                if (x < l - 1) Essayer(i + 1);
                if (y > 0) Essayer(i - l);
                if (y < h - 1) Essayer(i + l);
            }
            lu.SetPixels32(px);
            lu.Apply();
            lu.filterMode = source.filterMode;
            // FullRect : pas de contour calculé (une Image d'interface dessine le rectangle de toute façon)
            return Sprite.Create(lu, new Rect(0, 0, l, h), new Vector2(0.5f, 0.5f), sprite.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        // ───── outils ─────

        void SignalerSurvol(int dessus)
        {
            if (dessus >= 0 && dessus != survolAvant) SonsInterface.Sons.commun.survol.Jouer();
            survolAvant = dessus;
        }

        bool SousLaSouris(RectTransform rect)
        {
            var souris = UnityEngine.InputSystem.Mouse.current;
            if (souris == null || !rect || !rect.gameObject.activeInHierarchy) return false;
            var canvas = rect.GetComponentInParent<Canvas>();
            var racine = canvas ? canvas.rootCanvas : null;
            var cam = racine && racine.renderMode != RenderMode.ScreenSpaceOverlay ? racine.worldCamera : null;
            return RectTransformUtility.RectangleContainsScreenPoint(rect, souris.position.ReadValue(), cam);
        }

        // La fenêtre de la liste des produits qui défile (son RectMask2D) : une ligne défilée hors du cadre n'est ni survolée ni cliquable.
        RectTransform vueProduits;

        bool SurProduit(RectTransform ligne) => SousLaSouris(vueProduits) && SousLaSouris(ligne);

        void Apparaitre()
        {
            var ecran = Panneau.rect.size;
            if (ecran.x <= 0f || ecran.y <= 0f) return;
            float s = Mathf.Min(1f, ecran.x * PartEcran / L, ecran.y * PartEcran / H);
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime - apparition) / DureeApparition));
            cadre.localScale = Vector3.one * s * Mathf.Lerp(0.96f, 1f, t);
            groupe.alpha = t;
        }

        protected override void Fermer()
        {
            SonsInterface.Sons.pancartes.raccrochage.Jouer();
            FermerConfirmation();
            foreach (var e in eclats) if (e.graphique) Destroy(e.graphique.gameObject);
            eclats.Clear();
            foreach (var l in lignes) if (l.rect) Destroy(l.rect.gameObject);
            lignes.Clear();
            foreach (var r in rayons) if (r.rect) Destroy(r.rect.gameObject);
            rayons.Clear();
            base.Fermer();
        }

        static string Prix(int prix)
        {
            string s = Mathf.Abs(prix).ToString();
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (i > 0 && (s.Length - i) % 3 == 0) sb.Append(' ');
                sb.Append(s[i]);
            }
            return (prix < 0 ? "-" : "") + sb + " €";
        }

        static void Case(RectTransform r, float x, float y, float largeur, float hauteur)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(largeur, hauteur);
        }

        static void Centre(Graphic g, float x, float y, float taille)
        {
            var r = g.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(taille, taille);
        }

        static Image Icone(Transform parent, Sprite sprite, Color couleur)
        {
            var image = FabriqueUI.Panneau(parent, "Icone", couleur);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        static TMP_Text Ecrire(Transform parent, string texte, int taille, Color couleur, TMP_FontAsset police, TextAlignmentOptions alignement) =>
            FabriqueUI.Ligne(parent, texte, taille, couleur, police, alignement);
    }
}
