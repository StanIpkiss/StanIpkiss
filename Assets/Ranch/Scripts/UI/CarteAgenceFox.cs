using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // La CARTE de l'agence des Fox (2026-11-12, Benjamin : « une vraie map en 2D avec tous les reliefs, les routes, les terrains ; on clique
    // sur un terrain pour la superficie et le prix » ; puis « il faut surtout mettre en évidence les terrains à vendre, c'est à ça que sert
    // la carte ; enlève Route commerciale etc. ; mets des icônes (le shérif : une icône de shérif) ; on ne voit pas tout le haut ; qu'on
    // puisse naviguer ; agréable et claire »).
    //  - à GAUCHE, dans un cadre, la CARTE DESSINÉE de la carte principale (CarteDessinee : relief, courbes de niveau, forêts, eau, routes,
    //    bâtiments), ADOUCIE par un voile crème pour que les terrains ressortent ; nord en haut ;
    //  - les TERRAINS À VENDRE, mis en avant : la parcelle (fond orange, gros bord blanc puis orange) et, au-dessus, une ÉTIQUETTE de taille
    //    fixe (nom + prix) avec une pointe vers la parcelle, qui respire doucement ; gris : les Fox refusent ; vert : déjà à lui ; doré :
    //    choisi ; survolé : plus clair ;
    //  - les LIEUX en ICÔNES (IconesCarte : étoile du shérif, blason à l'initiale des clans, clé de l'agence, maison, mairie, voiture de la
    //    casse), leur nom seulement au SURVOL ; les lieux sans intérêt pour l'achat (route commerciale, zone industrielle, école) ne sont pas
    //    montrés ; le joueur : un losange crème ;
    //  - NAVIGUER : molette = zoom (×1 à ×6, autour de la souris) ; glisser (clic gauche, molette ou droit) = déplacer ; un clic sans glisser
    //    choisit un terrain ;
    //  - un BANDEAU en haut et, à DROITE, la FICHE du terrain choisi : nom, taille, surface, prix (et la remise ou la hausse), « Acheter »
    //    (Oui / Non, pièces).
    // Même style que les commerces (papier crème, sons, survol, fondu). Ouverte par MenuAgenceFox (porte de l'agence).
    public class CarteAgenceFox : MenuFlottant
    {
        static CarteAgenceFox instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        public static void Ouvrir(MenuAgenceFox agence, Mains mains)
        {
            var menu = Obtenir(ref instance);
            if (!menu || !agence || !mains) return;
            menu.agence = agence;
            menu.choisi = null;
            menu.FermerConfirmation();
            menu.OuvrirPour(mains);
            menu.apparition = Time.unscaledTime;
            menu.survolAvant = -1;
            menu.Preparer();
            SonsInterface.Sons.pancartes.prise.Jouer();
        }

        // ───── couleurs : celles des commerces ─────
        static readonly Color Encre = StyleRanch.Encre, Brun = StyleRanch.Brun;
        static readonly Color Fond = new Color(0.975f, 0.955f, 0.915f), FondBas = new Color(0.945f, 0.915f, 0.86f), Filet = new Color(0.62f, 0.5f, 0.38f);
        static readonly Color Trait = new Color(0.45f, 0.29f, 0.18f, 0.22f);
        static readonly Color Panneau1 = new Color(0.27f, 0.18f, 0.13f), Sombre = new Color(0.14f, 0.09f, 0.06f);
        static readonly Color OrPalier = new Color(0.72f, 0.53f, 0.2f), Dore = new Color(0.95f, 0.74f, 0.3f), Gris = new Color(0.55f, 0.52f, 0.49f);
        static readonly Color Carte1 = new Color(0.995f, 0.985f, 0.96f), Carte2 = new Color(0.975f, 0.955f, 0.915f);
        static readonly Color OrangeFox = new Color(0.93f, 0.43f, 0.1f), VertAchete = new Color(0.3f, 0.62f, 0.25f);

        const float L = 1500f, H = 860f, PartEcran = 0.92f, DureeApparition = 0.22f;
        const float HauteurBandeau = 104f, Marge = 24f, LargeurFiche = 400f, Bordure = 14f;
        const float GrossiBouton = 1.02f, ZoomMax = 6f, SeuilGlisse = 6f;

        MenuAgenceFox agence;
        TerrainAVendre choisi;
        float apparition;
        int survolAvant = -1;
        Rect zone;
        // La fenêtre de la carte montrée (en part de l'image : (0, 0, 1, 1) = toute la carte).
        Rect fenetre = new Rect(0f, 0f, 1f, 1f);
        float? zoomVoulu;
        // Le glisser : où le bouton a été enfoncé, s'il a bougé assez pour devenir un déplacement.
        Vector2 departAppui;
        bool appuiSurCarte, glisse;

        RectTransform cadre, image, calque, lieux, joueur, bulle, zoneAcheter, animations;
        CanvasGroup groupe;
        RawImage carteImage, photoImage;
        RectTransform photoFiche;
        TMP_Text titre, texteBulle, nomFiche, tailleFiche, surfaceFiche, prixFiche, remiseFiche, libelleAcheter, prixAcheter;
        Image fondAcheter, separationAcheter;

        class Marque
        {
            public TerrainAVendre terrain;
            public RectTransform parcelle, etiquette;
            public Image fond, bordBlanc, bord, fondEtiquette, pointe;
            public TMP_Text nom, prix;
        }
        class Lieu
        {
            public RepereCarte repere;
            public RectTransform rect;
            public string nom;
        }
        readonly List<Marque> marques = new List<Marque>();
        readonly List<Lieu> lieuxMontres = new List<Lieu>();

        // ───── construction ─────

        protected override void Construire(RectTransform racine)
        {
            FabriqueUI.Etirer(Panneau);
            Panneau.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.3f);
            cadre = FabriqueUI.Rect("Agence", Panneau);
            cadre.anchorMin = cadre.anchorMax = cadre.pivot = new Vector2(0.5f, 0.5f);
            cadre.anchoredPosition = Vector2.zero;
            cadre.sizeDelta = new Vector2(L, H);
            groupe = cadre.gameObject.AddComponent<CanvasGroup>();

            Case(StyleRanch.Arrondi(cadre, "Ombre", new Color(0f, 0f, 0f, 0.28f), 1.6f).rectTransform, 0f, 4f, L, H);
            Case(StyleRanch.Surface(cadre, "Fond", TexturesCommerce.Papier(L, H, 12f, Fond, FondBas, Filet)).rectTransform, 0f, 0f, L, H);

            // l'en-tête
            var embleme = FabriqueUI.Panneau(cadre, "Embleme", OrangeFox);
            embleme.sprite = IconesDessinees.Cercle();
            Case(embleme.rectTransform, 36f, 14f, 80f, 80f);
            var disque = FabriqueUI.Panneau(embleme.rectTransform, "Disque", Panneau1);
            disque.sprite = IconesDessinees.Cercle();
            Case(disque.rectTransform, 4f, 4f, 72f, 72f);
            var monogramme = Ecrire(disque.rectTransform, "F", 40, OrangeFox, StyleRanch.Titre, TextAlignmentOptions.Center);
            Case(monogramme.rectTransform, 0f, 0f, 72f, 72f);
            var sur = Ecrire(cadre, "", 15, Brun, StyleRanch.Grasse, TextAlignmentOptions.MidlineLeft);
            sur.characterSpacing = 6f;
            sur.text = Langue.T("Agence immobilière").ToUpperInvariant();
            Case(sur.rectTransform, 134f, 24f, 700f, 22f);
            titre = Ecrire(cadre, "", 40, Encre, StyleRanch.Titre, TextAlignmentOptions.MidlineLeft);
            Case(titre.rectTransform, 132f, 46f, 900f, 50f);
            Case(FabriqueUI.Panneau(cadre, "Frise", Trait).rectTransform, 36f, HauteurBandeau - 4f, L - 72f, 1.5f);

            // la carte, à gauche : un cadre papier, un passe-partout sombre, l'image (coupée à son cadre), le voile, les calques
            float yCartes = HauteurBandeau + Marge * 0.5f, hauteurCartes = H - yCartes - Marge;
            float largeurCarte = L - LargeurFiche - 3f * Marge;
            var carteCadre = Carte("Carte", Marge, yCartes, largeurCarte, hauteurCartes);
            float cote = Mathf.Min(largeurCarte, hauteurCartes) - 2f * Bordure;
            var passe = StyleRanch.Arrondi(carteCadre, "Passe-partout", new Color(0.35f, 0.27f, 0.2f), 2f);
            Case(passe.rectTransform, (largeurCarte - cote) / 2f - 3f, (hauteurCartes - cote) / 2f - 3f, cote + 6f, cote + 6f);
            image = FabriqueUI.Rect("Image", carteCadre);
            Case(image, (largeurCarte - cote) / 2f, (hauteurCartes - cote) / 2f, cote, cote);
            carteImage = image.gameObject.AddComponent<RawImage>();
            carteImage.color = Color.white;
            carteImage.raycastTarget = false;
            image.gameObject.AddComponent<RectMask2D>();
            // le voile : la carte un peu plus pâle, les terrains ressortent
            var voile = FabriqueUI.Panneau(image, "Voile", new Color(0.97f, 0.94f, 0.88f, 0.32f));
            voile.raycastTarget = false;
            FabriqueUI.Etirer(voile.rectTransform);
            lieux = FabriqueUI.Rect("Lieux", image);
            FabriqueUI.Etirer(lieux);
            calque = FabriqueUI.Rect("Terrains", image);
            FabriqueUI.Etirer(calque);
            joueur = FabriqueUI.Rect("Joueur", image);
            joueur.anchorMin = joueur.anchorMax = new Vector2(0f, 0f);
            joueur.sizeDelta = new Vector2(18f, 18f);
            var contour = FabriqueUI.Panneau(joueur, "Contour", StyleRanch.BrunFonce);
            FabriqueUI.Etirer(contour.rectTransform);
            contour.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            FabriqueUI.Etirer(FabriqueUI.Panneau(contour.transform, "Losange", StyleRanch.CremeClair).rectTransform, 3f);
            // le nom d'un lieu survolé : une bulle sombre au-dessus de son icône
            bulle = StyleRanch.Arrondi(image, "Bulle", new Color(Sombre.r, Sombre.g, Sombre.b, 0.92f), 1.2f).rectTransform;
            bulle.GetComponent<Image>().raycastTarget = false;
            bulle.anchorMin = bulle.anchorMax = new Vector2(0f, 0f);
            bulle.pivot = new Vector2(0.5f, 0f);
            texteBulle = Ecrire(bulle, "", 18, Color.white, StyleRanch.Titre, TextAlignmentOptions.Center);
            FabriqueUI.Etirer(texteBulle.rectTransform);
            bulle.gameObject.SetActive(false);
            // le nord
            var nord = Ecrire(image, "N", 22, new Color(0.35f, 0.27f, 0.2f), StyleRanch.Titre, TextAlignmentOptions.Center);
            FabriqueUI.Contourer(nord, new Color(1f, 0.97f, 0.9f, 0.9f), 0.25f);
            var rn = nord.rectTransform;
            rn.anchorMin = rn.anchorMax = new Vector2(1f, 1f);
            rn.pivot = new Vector2(1f, 1f);
            rn.anchoredPosition = new Vector2(-10f, -8f);
            rn.sizeDelta = new Vector2(30f, 30f);

            // la fiche, à droite
            var f = Carte("Fiche", L - Marge - LargeurFiche, yCartes, LargeurFiche, hauteurCartes);
            var sousTitre = Ecrire(f, "", 15, Brun, StyleRanch.Grasse, TextAlignmentOptions.MidlineLeft);
            sousTitre.characterSpacing = 5f;
            sousTitre.text = Langue.T("Terrain").ToUpperInvariant();
            Case(sousTitre.rectTransform, 28f, 24f, LargeurFiche - 56f, 20f);
            nomFiche = Ecrire(f, "", 34, Encre, StyleRanch.Titre, TextAlignmentOptions.MidlineLeft);
            Case(nomFiche.rectTransform, 28f, 44f, LargeurFiche - 56f, 46f);
            Case(FabriqueUI.Panneau(f, "Trait", new Color(OrangeFox.r, OrangeFox.g, OrangeFox.b, 0.45f)).rectTransform, 28f, 98f, LargeurFiche - 56f, 1.5f);
            // la taille à gauche, la surface à droite, sur une ligne
            tailleFiche = Ecrire(f, "", 22, Brun, StyleRanch.Grasse, TextAlignmentOptions.MidlineLeft);
            Case(tailleFiche.rectTransform, 28f, 110f, LargeurFiche - 56f, 32f);
            surfaceFiche = Ecrire(f, "", 20, Brun, StyleRanch.Moyenne, TextAlignmentOptions.MidlineRight);
            Case(surfaceFiche.rectTransform, 28f, 110f, LargeurFiche - 56f, 32f);

            // la PHOTO du terrain, au milieu (2026-11-12, Benjamin : « un aperçu de ce qu'on veut acheter, au milieu, avec le prix en bas ») :
            // prise d'avance dans l'éditeur (TerrainAVendre.photo), dans un cadre sombre à ombre ; sans photo, une maison pâle sur papier
            const float lp = LargeurFiche - 56f, hp = lp * 480f / 768f, yp = 152f;
            Case(StyleRanch.Arrondi(f, "Ombre photo", new Color(0f, 0f, 0f, 0.22f), 1.4f).rectTransform, 28f + 1f, yp + 4f, lp, hp);
            Case(StyleRanch.Arrondi(f, "Cadre photo", new Color(0.3f, 0.22f, 0.16f), 1.4f).rectTransform, 28f - 3f, yp - 3f, lp + 6f, hp + 6f);
            var fondPhoto = FabriqueUI.Panneau(f, "Sans photo", new Color(0.9f, 0.86f, 0.78f));
            fondPhoto.raycastTarget = false;
            Case(fondPhoto.rectTransform, 28f, yp, lp, hp);
            var maisonPale = FabriqueUI.Panneau(fondPhoto.rectTransform, "Maison", new Color(0.62f, 0.5f, 0.38f, 0.45f));
            maisonPale.sprite = IconesCarte.De(IconesCarte.Forme.Maison);
            maisonPale.preserveAspect = true;
            maisonPale.raycastTarget = false;
            FabriqueUI.Etirer(maisonPale.rectTransform, hp * 0.3f);
            photoFiche = FabriqueUI.Rect("Photo", f);
            Case(photoFiche, 28f, yp, lp, hp);
            photoImage = photoFiche.gameObject.AddComponent<RawImage>();
            photoImage.raycastTarget = false;

            // le PRIX, en bas, au-dessus du bouton : « PRIX » en petites capitales, le montant en grand, la remise ou la hausse à droite
            float yPrix = yp + hp + 26f;
            Case(FabriqueUI.Panneau(f, "Trait prix", Trait).rectTransform, 28f, yPrix, LargeurFiche - 56f, 1.5f);
            var titrePrix = Ecrire(f, "", 15, Brun, StyleRanch.Grasse, TextAlignmentOptions.MidlineLeft);
            titrePrix.characterSpacing = 5f;
            titrePrix.text = Langue.T("Prix").ToUpperInvariant();
            Case(titrePrix.rectTransform, 28f, yPrix + 14f, LargeurFiche - 56f, 20f);
            prixFiche = Ecrire(f, "", 52, Encre, StyleRanch.Titre, TextAlignmentOptions.MidlineLeft);
            Case(prixFiche.rectTransform, 28f, yPrix + 34f, LargeurFiche - 56f, 66f);
            remiseFiche = Ecrire(f, "", 20, OrPalier, StyleRanch.Grasse, TextAlignmentOptions.MidlineRight);
            Case(remiseFiche.rectTransform, 28f, yPrix + 34f, LargeurFiche - 56f, 66f);

            const float la = 320f, ha = 60f;
            zoneAcheter = FabriqueUI.Rect("Acheter", f);
            Case(zoneAcheter, (LargeurFiche - la) / 2f, hauteurCartes - 24f - ha, la, ha);
            StyleRanch.Centrer(zoneAcheter);
            fondAcheter = StyleRanch.Surface(zoneAcheter, "Fond", TexturesCommerce.Vert(la, ha, 8f));
            FabriqueUI.Etirer(fondAcheter.rectTransform);
            libelleAcheter = Ecrire(zoneAcheter, "", 22, Color.white, StyleRanch.Grasse, TextAlignmentOptions.MidlineLeft);
            Case(libelleAcheter.rectTransform, 20f, 0f, la - 150f, ha);
            libelleAcheter.enableAutoSizing = true;
            libelleAcheter.fontSizeMin = 14f;
            libelleAcheter.fontSizeMax = 22f;
            separationAcheter = FabriqueUI.Panneau(zoneAcheter, "Separation", new Color(1f, 1f, 1f, 0.35f));
            Case(separationAcheter.rectTransform, la - 140f, 14f, 1.5f, ha - 28f);
            prixAcheter = Ecrire(zoneAcheter, "", 24, Color.white, StyleRanch.Grasse, TextAlignmentOptions.Center);
            Case(prixAcheter.rectTransform, la - 136f, 0f, 126f, ha);
            prixAcheter.enableAutoSizing = true;
            prixAcheter.fontSizeMin = 14f;
            prixAcheter.fontSizeMax = 24f;

            ConstruireConfirmation();
            animations = FabriqueUI.Rect("Animations", cadre);
            Case(animations, 0f, 0f, L, H);
        }

        RectTransform Carte(string nom, float x, float y, float largeur, float hauteur)
        {
            Case(StyleRanch.Arrondi(cadre, "Ombre", new Color(0.35f, 0.22f, 0.12f, 0.16f), 2f).rectTransform, x + 1f, y + 3f, largeur, hauteur);
            var carte = StyleRanch.Surface(cadre, nom, TexturesCommerce.Papier(largeur, hauteur, 10f, Carte1, Carte2, Filet));
            Case(carte.rectTransform, x, y, largeur, hauteur);
            return carte.rectTransform;
        }

        // ───── les lieux montrés, et leur icône ─────

        // L'icône d'un lieu, sa couleur ; faux : ce lieu n'est pas montré sur la carte de l'agence (Benjamin : « Route commerciale etc., ça ne
        // sert à rien »).
        static bool IconeDe(RepereCarte repere, out IconesCarte.Forme forme, out string lettre)
        {
            lettre = null;
            forme = IconesCarte.Forme.Point;
            switch (repere.nom)
            {
                case "Route commerciale":
                case "Zone industrielle":
                case "École et sports":
                    return false;
                case "Bureau du shérif": forme = IconesCarte.Forme.Etoile; return true;
                case "Clan des Hill": lettre = "H"; return true;
                case "Clan des Reed": lettre = "R"; return true;
                case "Clan des Fox": lettre = "F"; return true;
                case "Agence des Fox": forme = IconesCarte.Forme.Cle; return true;
                case "Beckwood": forme = IconesCarte.Forme.Mairie; return true;
                case "Casse auto": forme = IconesCarte.Forme.Voiture; return true;
                case "Résidences":
                case "Hameau du désert":
                case "Ferme de Stanley":
                case "Ranch du fleuve":
                    forme = IconesCarte.Forme.Maison; return true;
                default: return true;
            }
        }

        // ───── ouverture : le dessin de la carte, les lieux et les terrains ─────

        Texture TextureCarte => agence && agence.CarteDAvance ? agence.CarteDAvance : CarteDessinee.Texture;

        void Preparer()
        {
            // la carte dessinée d'avance (instantané) ; sinon dessinée maintenant (une fois par partie)
            if (agence.CarteDAvance) zone = agence.ZoneDAvance;
            else
            {
                zone = agence.ZoneComplete();
                if (!CarteDessinee.EnCours && (!CarteDessinee.Prete || CarteDessinee.Zone != zone)) StartCoroutine(CarteDessinee.Dessiner(zone));
            }
            carteImage.texture = TextureCarte;
            carteImage.color = TextureCarte ? Color.white : new Color(0.9f, 0.86f, 0.78f);
            // au départ : la partie jouable (sans la marge de navigation), centrée ; on peut ensuite aller jusqu'aux bords
            var visible = agence.ZoneCarte();
            float part = Mathf.Clamp01(visible.width / Mathf.Max(1f, zone.width));
            fenetre = new Rect((visible.center.x - zone.xMin) / zone.width - part / 2f, (visible.center.y - zone.yMin) / zone.height - part / 2f, part, part);
            fenetre.x = Mathf.Clamp(fenetre.x, 0f, 1f - part);
            fenetre.y = Mathf.Clamp(fenetre.y, 0f, 1f - part);
            zoomVoulu = null;
            appuiSurCarte = glisse = false;
            carteImage.uvRect = fenetre;

            foreach (var m in marques) if (m.parcelle) { Destroy(m.parcelle.gameObject); Destroy(m.etiquette.gameObject); }
            marques.Clear();
            foreach (var l in lieuxMontres) if (l.rect) Destroy(l.rect.gameObject);
            lieuxMontres.Clear();

            // les lieux : une icône ronde (fond sombre, anneau et dessin dans la couleur du lieu)
            foreach (var repere in FindObjectsByType<RepereCarte>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!repere || string.IsNullOrEmpty(repere.nom) || !IconeDe(repere, out var forme, out string lettre)) continue;
                var l = new Lieu { repere = repere, nom = Langue.T(repere.nom) };
                l.rect = FabriqueUI.Rect(repere.nom, lieux);
                l.rect.anchorMin = l.rect.anchorMax = new Vector2(0f, 0f);
                l.rect.pivot = new Vector2(0.5f, 0.5f);
                l.rect.sizeDelta = new Vector2(34f, 34f);
                var ombre = FabriqueUI.Panneau(l.rect, "Ombre", new Color(0f, 0f, 0f, 0.3f));
                ombre.sprite = IconesDessinees.Cercle();
                ombre.raycastTarget = false;
                FabriqueUI.Etirer(ombre.rectTransform, -2f);
                ombre.rectTransform.anchoredPosition = new Vector2(0f, -2f);
                var anneau = FabriqueUI.Panneau(l.rect, "Anneau", repere.couleur);
                anneau.sprite = IconesDessinees.Cercle();
                anneau.raycastTarget = false;
                FabriqueUI.Etirer(anneau.rectTransform);
                var fondIcone = FabriqueUI.Panneau(l.rect, "Fond", Sombre);
                fondIcone.sprite = IconesDessinees.Cercle();
                fondIcone.raycastTarget = false;
                FabriqueUI.Etirer(fondIcone.rectTransform, 3f);
                if (lettre != null)
                {
                    var t = Ecrire(l.rect, lettre, 18, repere.couleur, StyleRanch.Titre, TextAlignmentOptions.Center);
                    FabriqueUI.Etirer(t.rectTransform);
                }
                else
                {
                    var dessin = FabriqueUI.Panneau(l.rect, "Dessin", repere.couleur);
                    dessin.sprite = IconesCarte.De(forme);
                    dessin.preserveAspect = true;
                    dessin.raycastTarget = false;
                    FabriqueUI.Etirer(dessin.rectTransform, 8f);
                }
                lieuxMontres.Add(l);
            }

            // les terrains à vendre : la parcelle (dans « Terrains ») et son étiquette (au-dessus de tout, taille fixe)
            foreach (var t in TerrainAVendre.Tous)
            {
                if (!t) continue;
                var m = new Marque { terrain = t };
                m.parcelle = FabriqueUI.Rect(t.nomTerrain, calque);
                m.parcelle.anchorMin = m.parcelle.anchorMax = new Vector2(0f, 0f);
                m.parcelle.pivot = new Vector2(0.5f, 0.5f);
                m.fond = FabriqueUI.Panneau(m.parcelle, "Fond", OrangeFox);
                FabriqueUI.Etirer(m.fond.rectTransform);
                m.bordBlanc = StyleRanch.Filet(m.parcelle, "Bord blanc", Color.white, 5f);
                FabriqueUI.Etirer(m.bordBlanc.rectTransform, -2f);
                m.bord = StyleRanch.Filet(m.parcelle, "Bord", OrangeFox, 3f);
                FabriqueUI.Etirer(m.bord.rectTransform);

                m.etiquette = FabriqueUI.Rect("Étiquette " + t.nomTerrain, calque);
                m.etiquette.anchorMin = m.etiquette.anchorMax = new Vector2(0f, 0f);
                m.etiquette.pivot = new Vector2(0.5f, 0f);
                m.etiquette.sizeDelta = new Vector2(132f, 52f);
                var ombreEtiquette = StyleRanch.Arrondi(m.etiquette, "Ombre", new Color(0f, 0f, 0f, 0.3f), 1.4f);
                ombreEtiquette.raycastTarget = false;
                var ro = ombreEtiquette.rectTransform;
                ro.anchorMin = new Vector2(0f, 0f); ro.anchorMax = new Vector2(1f, 1f);
                ro.offsetMin = new Vector2(1f, 7f); ro.offsetMax = new Vector2(1f, -3f);
                m.fondEtiquette = StyleRanch.Arrondi(m.etiquette, "Fond", OrangeFox, 1.4f);
                m.fondEtiquette.raycastTarget = false;
                var rf = m.fondEtiquette.rectTransform;
                rf.anchorMin = new Vector2(0f, 0f); rf.anchorMax = new Vector2(1f, 1f);
                rf.offsetMin = new Vector2(0f, 10f); rf.offsetMax = Vector2.zero;
                // la pointe vers la parcelle : un petit losange sous l'étiquette
                m.pointe = FabriqueUI.Panneau(m.etiquette, "Pointe", OrangeFox);
                m.pointe.raycastTarget = false;
                var rp = m.pointe.rectTransform;
                rp.anchorMin = rp.anchorMax = new Vector2(0.5f, 0f);
                rp.pivot = new Vector2(0.5f, 0.5f);
                rp.anchoredPosition = new Vector2(0f, 11f);
                rp.sizeDelta = new Vector2(14f, 14f);
                rp.localRotation = Quaternion.Euler(0f, 0f, 45f);
                m.nom = Ecrire(m.etiquette, Langue.T(t.nomTerrain), 17, Color.white, StyleRanch.Titre, TextAlignmentOptions.Center);
                Case(m.nom.rectTransform, 0f, 2f, 132f, 21f);
                m.nom.rectTransform.anchorMin = m.nom.rectTransform.anchorMax = m.nom.rectTransform.pivot = new Vector2(0f, 1f);
                m.prix = Ecrire(m.etiquette, "", 15, Color.white, StyleRanch.Grasse, TextAlignmentOptions.Center);
                Case(m.prix.rectTransform, 0f, 22f, 132f, 18f);
                marques.Add(m);
            }
            // l'ordre : lieux, parcelles, étiquettes, joueur, bulle
            foreach (var m in marques) m.etiquette.SetAsLastSibling();
            joueur.SetAsLastSibling();
            bulle.SetAsLastSibling();
            choisi = marques.Find(m => !m.terrain.Achete)?.terrain;
        }

        // Le zoom de départ (la partie jouable remplit le cadre) : le zoom maximal se compte à partir de lui.
        float ZoomDepart => agence ? Mathf.Max(1f, zone.width / Mathf.Max(1f, agence.ZoneCarte().width)) : 1f;

        // Un point du monde → un point de l'image (pixels de l'interface, depuis le coin bas-gauche de l'image), selon la fenêtre (zoom).
        Vector2 VersCarte(Vector3 p)
        {
            float cote = image.rect.width;
            float u = (p.x - zone.xMin) / zone.width, v = (p.z - zone.yMin) / zone.height;
            return new Vector2((u - fenetre.xMin) / fenetre.width * cote, (v - fenetre.yMin) / fenetre.height * cote);
        }

        // Molette : la fenêtre se resserre (ou s'élargit) autour du point sous la souris. Glisser (n'importe quel bouton, au-delà de quelques
        // pixels) : la carte suit la souris. Jamais plus large que la carte, jamais hors de la carte.
        void BougerLaVue()
        {
            var souris = UnityEngine.InputSystem.Mouse.current;
            if (souris == null) return;
            float cote = image.rect.width;
            bool surCarte = SousLaSouris(image);
            Vector2 ecran = souris.position.ReadValue();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(image, ecran, null, out var local);
            // (le pivot de l'image est en haut à gauche : x de 0 à cote, y de -cote à 0)
            Vector2 part = new Vector2(Mathf.Clamp01(local.x / cote), Mathf.Clamp01(1f + local.y / cote));
            if (surCarte)
            {
                float brut = souris.scroll.ReadValue().y;
                float crans = Mathf.Abs(brut) >= 60f ? brut / 120f : brut;
                if (Mathf.Abs(crans) > 0.001f)
                    zoomVoulu = Mathf.Clamp((zoomVoulu ?? 1f / fenetre.width) * Mathf.Pow(1.3f, crans), 1f, ZoomMax * ZoomDepart);
            }
            if (zoomVoulu.HasValue)
            {
                float actuel = 1f / fenetre.width, cible = zoomVoulu.Value;
                float nouveau = Mathf.Abs(cible - actuel) < 0.01f ? cible : Mathf.Lerp(actuel, cible, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                float l = 1f / nouveau;
                Vector2 sous = new Vector2(fenetre.xMin + part.x * fenetre.width, fenetre.yMin + part.y * fenetre.height);
                fenetre = new Rect(sous.x - part.x * l, sous.y - part.y * l, l, l);
                if (Mathf.Approximately(nouveau, cible)) zoomVoulu = null;
            }
            // le glisser : commencé sur la carte, il devient un déplacement au-delà de quelques pixels
            bool appuye = souris.leftButton.isPressed || souris.middleButton.isPressed || souris.rightButton.isPressed;
            bool enfonce = souris.leftButton.wasPressedThisFrame || souris.middleButton.wasPressedThisFrame || souris.rightButton.wasPressedThisFrame;
            if (enfonce && surCarte) { appuiSurCarte = true; glisse = false; departAppui = ecran; }
            if (!appuye) appuiSurCarte = false;
            if (appuiSurCarte)
            {
                if (!glisse && (ecran - departAppui).magnitude > SeuilGlisse) glisse = true;
                if (glisse)
                {
                    Vector2 delta = souris.delta.ReadValue();
                    float echelle = image.lossyScale.x > 0f ? image.lossyScale.x : 1f;
                    fenetre.position -= delta / echelle / cote * fenetre.width;
                }
            }
            fenetre.x = Mathf.Clamp(fenetre.x, 0f, 1f - fenetre.width);
            fenetre.y = Mathf.Clamp(fenetre.y, 0f, 1f - fenetre.height);
            carteImage.uvRect = fenetre;
        }

        // ───── chaque image ─────

        protected override bool Rafraichir()
        {
            if (!agence || !Mains) return false;
            Apparaitre();
            Animer();
            titre.text = Langue.T("Agence des Fox");
            if (carteImage.texture != TextureCarte && TextureCarte)
            {
                carteImage.texture = TextureCarte;
                carteImage.color = Color.white;
            }
            bool question = ConfirmationOuverte;
            int survol = -1;
            float cote = image.rect.width;
            if (!question) BougerLaVue();
            var souris = UnityEngine.InputSystem.Mouse.current;
            bool surCarte = !question && SousLaSouris(image);

            // le joueur
            Vector2 pj = VersCarte(Mains.transform.position);
            joueur.gameObject.SetActive(Dans(pj, cote));
            joueur.anchoredPosition = pj;

            // les lieux, et le nom de celui sous la souris
            Lieu lieuSurvole = null;
            foreach (var l in lieuxMontres)
            {
                if (!l.repere) { l.rect.gameObject.SetActive(false); continue; }
                var p = VersCarte(l.repere.transform.position);
                bool visible = Dans(p, cote);
                l.rect.gameObject.SetActive(visible);
                if (!visible) continue;
                l.rect.anchoredPosition = p;
                bool dessus = surCarte && !glisse && SousLaSouris(l.rect);
                StyleRanch.Grossir(l.rect, dessus, 1.2f);
                if (dessus) lieuSurvole = l;
            }

            // les terrains
            Marque dessous = null;
            float respire = 1f + 0.035f * Mathf.Sin(Time.unscaledTime * 3f);
            for (int i = 0; i < marques.Count; i++)
            {
                var m = marques[i];
                if (!m.terrain) { m.parcelle.gameObject.SetActive(false); m.etiquette.gameObject.SetActive(false); continue; }
                Vector3 c = m.terrain.Centre, demi = new Vector3(m.terrain.taille.x, 0f, m.terrain.taille.y) / 2f;
                Vector2 bas = VersCarte(c - demi), haut = VersCarte(c + demi);
                bool horsCarte = haut.x < 0f || haut.y < 0f || bas.x > cote || bas.y > cote;
                m.parcelle.gameObject.SetActive(!horsCarte);
                m.etiquette.gameObject.SetActive(!horsCarte);
                if (horsCarte) continue;
                m.parcelle.anchoredPosition = (bas + haut) / 2f;
                m.parcelle.sizeDelta = new Vector2(Mathf.Max(14f, haut.x - bas.x), Mathf.Max(14f, haut.y - bas.y));
                m.etiquette.anchoredPosition = new Vector2((bas.x + haut.x) / 2f, Mathf.Max(bas.y, haut.y) + 2f);

                bool estChoisi = m.terrain == choisi;
                bool dessus = surCarte && !glisse && (SousLaSouris(m.parcelle) || SousLaSouris(m.etiquette));
                if (dessus) { dessous = m; if (!estChoisi) survol = i; }
                int prix = agence.Prix(m.terrain, Mains);
                Color teinte = m.terrain.Achete ? VertAchete : prix < 0 ? Gris : OrangeFox;
                Color etiquette = estChoisi ? Dore : dessus ? Color.Lerp(teinte, Color.white, 0.2f) : teinte;
                StyleRanch.Approcher(m.fond, new Color(teinte.r, teinte.g, teinte.b, estChoisi ? 0.55f : dessus ? 0.5f : 0.38f));
                StyleRanch.Approcher(m.bord, estChoisi ? Dore : teinte);
                StyleRanch.Approcher(m.fondEtiquette, etiquette);
                StyleRanch.Approcher(m.pointe, etiquette);
                m.nom.color = estChoisi ? Sombre : Color.white;
                m.prix.color = estChoisi ? Sombre : Color.white;
                m.prix.text = m.terrain.Achete ? Langue.T("Déjà à toi") : prix < 0 ? Langue.T("Refusé") : Prix(prix);
                // les terrains à vendre (pas le choisi) respirent doucement : on les voit tout de suite
                bool vivant = !m.terrain.Achete && prix >= 0 && !estChoisi && !dessus;
                m.etiquette.localScale = Vector3.one * (estChoisi || dessus ? 1.08f : vivant ? respire : 1f);
            }

            // la bulle du lieu survolé (pas sur un terrain)
            bool bulleVisible = lieuSurvole != null && dessous == null;
            bulle.gameObject.SetActive(bulleVisible);
            if (bulleVisible)
            {
                texteBulle.text = lieuSurvole.nom;
                bulle.sizeDelta = new Vector2(texteBulle.GetPreferredValues(lieuSurvole.nom).x + 24f, 32f);
                bulle.anchoredPosition = lieuSurvole.rect.anchoredPosition + new Vector2(0f, 22f);
                if (survol < 0) survol = 3000 + lieuxMontres.IndexOf(lieuSurvole);
            }

            // la fiche
            bool possible = false;
            int prixChoisi = 0;
            if (choisi)
            {
                prixChoisi = agence.Prix(choisi, Mains);
                int baseP = choisi.PrixDeBase(ReglagesRanch.Charges);
                nomFiche.text = Langue.T(choisi.nomTerrain);
                photoImage.texture = choisi.photo;
                photoFiche.gameObject.SetActive(choisi.photo);
                tailleFiche.text = $"{choisi.taille.x:0} × {choisi.taille.y:0} m";
                surfaceFiche.text = $"{Prix(Mathf.RoundToInt(choisi.taille.x * choisi.taille.y)).Replace(" €", "")} m²";
                prixFiche.text = choisi.Achete || prixChoisi < 0 ? "—" : Prix(prixChoisi);
                int ecart = prixChoisi > 0 && baseP > 0 ? Mathf.RoundToInt((prixChoisi - baseP) * 100f / baseP) : 0;
                remiseFiche.text = choisi.Achete || prixChoisi < 0 || ecart == 0 ? "" : (ecart < 0 ? $"−{-ecart} %" : $"+{ecart} %");
                remiseFiche.color = ecart < 0 ? OrPalier : new Color(0.7f, 0.25f, 0.18f);
                string refus = choisi.Achete ? "Déjà à toi" : prixChoisi < 0 ? "Les Fox refusent de te vendre"
                    : Argent.Solde < prixChoisi ? "Pas assez d'argent" : null;
                possible = refus == null;
                libelleAcheter.text = Langue.T(refus ?? "Acheter");
            }
            else
            {
                nomFiche.text = tailleFiche.text = surfaceFiche.text = prixFiche.text = remiseFiche.text = "";
                photoFiche.gameObject.SetActive(false);
                libelleAcheter.text = "";
            }
            separationAcheter.enabled = possible;
            prixAcheter.enabled = possible;
            prixAcheter.text = possible ? Prix(prixChoisi) : "";
            libelleAcheter.alignment = possible ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
            float la = zoneAcheter.sizeDelta.x, ha = zoneAcheter.sizeDelta.y;
            Case(libelleAcheter.rectTransform, possible ? 20f : 12f, 0f, possible ? la - 150f : la - 24f, ha);
            bool surAcheter = !question && choisi && SousLaSouris(zoneAcheter);
            if (surAcheter && possible) survol = 1000;
            StyleRanch.Approcher(fondAcheter, !possible ? new Color(0.6f, 0.58f, 0.55f, 0.7f) : surAcheter ? Color.white : new Color(0.92f, 0.92f, 0.92f));
            StyleRanch.Grossir(zoneAcheter, surAcheter && possible, GrossiBouton);

            if (question)
            {
                SuivreConfirmation(ref survol);
                SignalerSurvol(survol);
                return true;
            }
            SignalerSurvol(survol);

            if (souris != null && Time.unscaledTime - apparition > 0.1f)
            {
                // sur la carte : un terrain se choisit au RELÂCHER du clic gauche, s'il n'y a pas eu de glisser
                if (souris.leftButton.wasReleasedThisFrame && !glisse && dessous != null && dessous.terrain != choisi)
                {
                    SonsInterface.Sons.commun.clic.Jouer();
                    choisi = dessous.terrain;
                }
                else if (souris.leftButton.wasPressedThisFrame && surAcheter && choisi)
                {
                    if (!possible) SonsInterface.Sons.commun.refus.Jouer();
                    else
                    {
                        SonsInterface.Sons.commun.clic.Jouer();
                        OuvrirConfirmation(choisi, prixChoisi);
                    }
                }
                if (souris.leftButton.wasReleasedThisFrame) glisse = false;
            }
            return true;
        }

        static bool Dans(Vector2 p, float cote) => p.x >= 0f && p.y >= 0f && p.x <= cote && p.y <= cote;

        // ───── « Acheter … ? » Oui / Non ─────

        RectTransform confirmation, carteOui, carteNon;
        Image fondOui, fondNon;
        TMP_Text question, detailQuestion;
        TerrainAVendre aAcheter;
        bool ConfirmationOuverte => confirmation && confirmation.gameObject.activeSelf;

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
            var zoneBouton = FabriqueUI.Rect(texte, parent);
            Case(zoneBouton, x, y, 220f, 64f);
            StyleRanch.Centrer(zoneBouton);
            var fond = principal
                ? StyleRanch.Surface(zoneBouton, "Fond", TexturesCommerce.Vert(220f, 64f, 9f))
                : StyleRanch.Surface(zoneBouton, "Fond", StyleRanch.Relief(220f, 64f, 9f, Fond, FondBas, Filet, 0.06f));
            FabriqueUI.Etirer(fond.rectTransform);
            Case(Ecrire(zoneBouton, Langue.T(texte), 24, principal ? Color.white : Encre, StyleRanch.Grasse, TextAlignmentOptions.Center).rectTransform, 0f, 0f, 220f, 64f);
            return (zoneBouton, fond);
        }

        void OuvrirConfirmation(TerrainAVendre terrain, int prix)
        {
            aAcheter = terrain;
            question.text = string.Format(Langue.T("Acheter {0} ?"), Langue.T(terrain.nomTerrain));
            detailQuestion.text = string.Format(Langue.T("Vous payez {0}."), Prix(prix));
            confirmation.gameObject.SetActive(true);
            confirmation.SetAsLastSibling();
            animations.SetAsLastSibling();
        }

        void FermerConfirmation()
        {
            aAcheter = null;
            if (confirmation) confirmation.gameObject.SetActive(false);
        }

        void SuivreConfirmation(ref int survol)
        {
            bool surOui = SousLaSouris(carteOui), surNon = SousLaSouris(carteNon);
            survol = surOui ? 2000 : surNon ? 2001 : -1;
            StyleRanch.Approcher(fondOui, surOui ? Color.white : new Color(0.88f, 0.88f, 0.88f));
            StyleRanch.Approcher(fondNon, surNon ? StyleRanch.Survol : Color.white);
            StyleRanch.Grossir(carteOui, surOui, GrossiBouton);
            StyleRanch.Grossir(carteNon, surNon, GrossiBouton);
            var souris = UnityEngine.InputSystem.Mouse.current;
            if (souris == null || !souris.leftButton.wasPressedThisFrame) return;
            if (surNon) { SonsInterface.Sons.commun.clic.Jouer(); FermerConfirmation(); }
            else if (surOui) Conclure();
        }

        // [E] ou Échap pendant la question : on revient en arrière (la carte reste ouverte).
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

        void Conclure()
        {
            var terrain = aAcheter;
            FermerConfirmation();
            if (!terrain || !agence || !agence.Acheter(terrain, Mains, out int paye)) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            MenuBoucher.JouerSonVente();
            AnimerAchat(paye);
            Mains.Inventaire.Annoncer(Langue.T("Le terrain est à toi"));
        }

        // ───── l'achat : le prix qui s'envole, des pièces qui sautent (comme les commerces) ─────

        class Eclat
        {
            public Graphic graphique;
            public Vector2 position, vitesse;
            public float debut, duree, rotation;
            public bool texte;
        }
        readonly List<Eclat> eclats = new List<Eclat>();

        void AnimerAchat(int prix)
        {
            Vector2 bouton = new Vector2(L - Marge - LargeurFiche / 2f, -(H - Marge - 24f - 30f));
            var montant = Ecrire(animations, "−" + Prix(prix), 44, Brun, StyleRanch.Grasse, TextAlignmentOptions.Center);
            FabriqueUI.Contourer(montant, new Color(1f, 0.97f, 0.9f, 0.9f), 0.2f);
            var r = montant.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(360f, 70f);
            eclats.Add(new Eclat { graphique = montant, position = bouton, vitesse = new Vector2(0f, 95f), debut = Time.unscaledTime, duree = 1.25f, texte = true });
            var hasard = new System.Random(prix);
            for (int i = 0; i < 10; i++)
            {
                var piece = FabriqueUI.Panneau(animations, "Piece", i % 3 == 0 ? Dore : OrPalier);
                piece.sprite = IconesDessinees.Cercle();
                piece.raycastTarget = false;
                float t = 12f + (float)hasard.NextDouble() * 10f;
                piece.rectTransform.anchorMin = piece.rectTransform.anchorMax = new Vector2(0f, 1f);
                piece.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                piece.rectTransform.sizeDelta = new Vector2(t, t * 0.8f);
                float angle = Mathf.Lerp(40f, 140f, (float)hasard.NextDouble()) * Mathf.Deg2Rad;
                float vitesse = 240f + (float)hasard.NextDouble() * 220f;
                eclats.Add(new Eclat
                {
                    graphique = piece, position = bouton + new Vector2(((float)hasard.NextDouble() - 0.5f) * 80f, 0f),
                    vitesse = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * vitesse, debut = Time.unscaledTime,
                    duree = 0.75f + (float)hasard.NextDouble() * 0.3f, rotation = ((float)hasard.NextDouble() - 0.5f) * 720f,
                });
            }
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
                else
                {
                    r.anchoredPosition = e.position + e.vitesse * t + new Vector2(0f, -0.5f * 1100f * t * t);
                    r.localRotation = Quaternion.Euler(0f, 0f, e.rotation * t);
                    c.a = 1f - Mathf.Clamp01((t - e.duree * 0.55f) / (e.duree * 0.45f));
                }
                e.graphique.color = c;
            }
        }

        // ───── outils ─────

        void SignalerSurvol(int dessus)
        {
            if (dessus >= 0 && dessus != survolAvant) SonsInterface.Sons.commun.survol.Jouer();
            survolAvant = dessus;
        }

        static bool SousLaSouris(RectTransform rect)
        {
            var souris = UnityEngine.InputSystem.Mouse.current;
            if (souris == null || !rect || !rect.gameObject.activeInHierarchy) return false;
            var canvas = rect.GetComponentInParent<Canvas>();
            var racine = canvas ? canvas.rootCanvas : null;
            var cam = racine && racine.renderMode != RenderMode.ScreenSpaceOverlay ? racine.worldCamera : null;
            return RectTransformUtility.RectangleContainsScreenPoint(rect, souris.position.ReadValue(), cam);
        }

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
            base.Fermer();
        }

        public static string Prix(int prix)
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

        static TMP_Text Ecrire(Transform parent, string texte, int taille, Color couleur, TMP_FontAsset police, TextAlignmentOptions alignement)
        {
            var t = FabriqueUI.Texte(parent, "Texte", "", taille, TextAnchor.MiddleCenter, couleur);
            if (police) t.font = police;
            if (police == StyleRanch.Titre) t.fontStyle = FontStyles.Bold;
            t.alignment = alignement;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
            t.margin = Vector4.zero;
            t.text = texte;
            return t;
        }

        static void Case(RectTransform r, float x, float y, float largeur, float hauteur)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(largeur, hauteur);
        }
    }
}
