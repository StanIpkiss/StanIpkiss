using System.IO;
using UnityEditor;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch.Editeur
{
    // Les panneaux des magasins (liste à gauche, fiche du produit à droite), la fiche de l'acheteur
    // dans le même style, et les images des produits : une photo de chaque objet du jeu, prise à la
    // construction de la scène (Genere/Icones).
    public static partial class ConstructeurScene
    {
        const int CoucheIcone = 31;
        static readonly Color FondIcone = new Color(0.86f, 0.8f, 0.68f);
        static readonly Color FondPanneau = new Color(0.1f, 0.08f, 0.06f, 0.96f);
        static readonly Color FondZone = new Color(0.16f, 0.13f, 0.1f);
        static readonly Color OrUI = new Color(1f, 0.85f, 0.4f);
        static readonly string[] NomsImagesBetes = { "VeauFemelle", "VeauMale", "Vache", "Taureau" };

        static void ConstruireMagasin(Transform canvas, MenuMagasin menu, string nom)
        {
            var panneau = FabriqueUI.Panneau(canvas, nom, FondPanneau);
            panneau.raycastTarget = true;
            FabriqueUI.Placer(panneau.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 700f));
            var titre = FabriqueUI.Texte(panneau.transform, "Titre", "", 28, TextAnchor.MiddleCenter, Color.white);
            titre.fontStyle = FontStyles.Bold;
            FabriqueUI.Placer(titre.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(900f, 40f));
            var aide = FabriqueUI.Texte(panneau.transform, "Aide", "Clic : voir un produit · Molette : défiler · [E] ou Échap : fermer",
                18, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.75f));
            FabriqueUI.Placer(aide.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(900f, 24f));

            // La liste qui défile (molette ou barre à droite).
            var zoneListe = FabriqueUI.Panneau(panneau.transform, "Liste", FondZone);
            zoneListe.raycastTarget = true;
            FabriqueUI.Placer(zoneListe.rectTransform, new Vector2(0f, 1f), new Vector2(20f, -70f), new Vector2(440f, 590f));
            var vue = FabriqueUI.Rect("Vue", zoneListe.transform);
            FabriqueUI.Etirer(vue);
            vue.offsetMax = new Vector2(-14f, 0f);
            vue.gameObject.AddComponent<RectMask2D>();
            var contenu = FabriqueUI.Rect("Contenu", vue);
            contenu.anchorMin = new Vector2(0f, 1f);
            contenu.anchorMax = Vector2.one;
            contenu.pivot = new Vector2(0.5f, 1f);
            contenu.sizeDelta = Vector2.zero;
            var pile = contenu.gameObject.AddComponent<VerticalLayoutGroup>();
            pile.padding = new RectOffset(8, 8, 6, 8);
            pile.spacing = 4f;
            pile.childControlWidth = pile.childControlHeight = true;
            pile.childForceExpandWidth = true;
            pile.childForceExpandHeight = false;
            contenu.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var barre = FabriqueUI.Panneau(zoneListe.transform, "Barre", new Color(0f, 0f, 0f, 0.3f));
            barre.raycastTarget = true;
            barre.rectTransform.anchorMin = new Vector2(1f, 0f);
            barre.rectTransform.anchorMax = Vector2.one;
            barre.rectTransform.pivot = new Vector2(1f, 0.5f);
            barre.rectTransform.sizeDelta = new Vector2(10f, 0f);
            var glissiere = FabriqueUI.Rect("Glissiere", barre.transform);
            FabriqueUI.Etirer(glissiere);
            var poignee = FabriqueUI.Panneau(glissiere, "Poignee", new Color(OrUI.r, OrUI.g, OrUI.b, 0.7f));
            poignee.raycastTarget = true;
            FabriqueUI.Etirer(poignee.rectTransform);
            var defilement = barre.gameObject.AddComponent<Scrollbar>();
            defilement.handleRect = poignee.rectTransform;
            defilement.targetGraphic = poignee;
            defilement.direction = Scrollbar.Direction.BottomToTop;

            var defile = zoneListe.gameObject.AddComponent<ScrollRect>();
            defile.viewport = vue;
            defile.content = contenu;
            defile.horizontal = false;
            defile.movementType = ScrollRect.MovementType.Clamped;
            defile.scrollSensitivity = 30f;
            defile.verticalScrollbar = defilement;
            defile.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            // Les modèles : un titre de groupe et une ligne produit (image, nom, état, prix).
            var groupe = FabriqueUI.Texte(contenu, "Groupe", "", 19, TextAnchor.LowerLeft, OrUI);
            groupe.fontStyle = FontStyles.Bold;
            groupe.gameObject.AddComponent<LayoutElement>().preferredHeight = 30f;
            var ligne = FabriqueUI.Bouton(contenu, "Produit", "", 20, new Color(0.24f, 0.2f, 0.15f));
            Object.DestroyImmediate(ligne.transform.Find("Libelle").gameObject);
            ligne.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;
            var icone = FabriqueUI.Panneau(ligne.transform, "Image", Color.white);
            icone.preserveAspect = true;
            FabriqueUI.Placer(icone.rectTransform, new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(54f, 54f));
            var nomProduit = FabriqueUI.Texte(ligne.transform, "Nom", "", 20, TextAnchor.UpperLeft, Color.white);
            nomProduit.fontStyle = FontStyles.Bold;
            FabriqueUI.Placer(nomProduit.rectTransform, new Vector2(0f, 1f), new Vector2(72f, -8f), new Vector2(240f, 26f));
            var etat = FabriqueUI.Texte(ligne.transform, "Etat", "", 18, TextAnchor.LowerLeft, new Color(1f, 1f, 1f, 0.8f));
            FabriqueUI.Placer(etat.rectTransform, new Vector2(0f, 0f), new Vector2(72f, 6f), new Vector2(240f, 24f));
            // Une seule ligne : un texte long (raison, contenance comparée) rétrécit au lieu de passer à la ligne.
            foreach (var texte in new[] { nomProduit, etat })
            {
                texte.enableAutoSizing = true;
                texte.fontSizeMin = 14;
                texte.fontSizeMax = texte.fontSize;
                texte.textWrappingMode = TextWrappingModes.NoWrap;
                texte.overflowMode = TextOverflowModes.Ellipsis;
            }
            var prix = FabriqueUI.Texte(ligne.transform, "Prix", "", 20, TextAnchor.MiddleRight, OrUI);
            prix.fontStyle = FontStyles.Bold;
            FabriqueUI.Placer(prix.rectTransform, new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(100f, 30f));

            // La fiche du produit choisi.
            var fiche = FabriqueUI.Panneau(panneau.transform, "Fiche", FondZone);
            FabriqueUI.Placer(fiche.rectTransform, new Vector2(1f, 1f), new Vector2(-20f, -70f), new Vector2(500f, 590f));
            ConstruireFiche(fiche.transform, out var grandeImage, out var texteNom, out var textePrix, out var texteDetails, out var texteDescription,
                out var acheter, new Color(0.3f, 0.45f, 0.2f));
            // La quantité, entre la description et le bouton : − 2 +   (tu peux en prendre 4).
            texteDescription.rectTransform.sizeDelta = new Vector2(440f, 76f);
            var texteQuantite = FabriqueUI.Texte(fiche.transform, "Quantite", "", 19, TextAnchor.MiddleCenter, Color.white);
            FabriqueUI.Placer(texteQuantite.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -466f), new Vector2(330f, 40f));
            var moins = FabriqueUI.Bouton(fiche.transform, "Moins", "−", 26, new Color(0.24f, 0.2f, 0.15f));
            FabriqueUI.Placer((RectTransform)moins.transform, new Vector2(0.5f, 1f), new Vector2(-195f, -466f), new Vector2(44f, 40f));
            var plus = FabriqueUI.Bouton(fiche.transform, "Plus", "+", 26, new Color(0.24f, 0.2f, 0.15f));
            FabriqueUI.Placer((RectTransform)plus.transform, new Vector2(0.5f, 1f), new Vector2(195f, -466f), new Vector2(44f, 40f));

            Lier(menu, "texteQuantite", texteQuantite);
            Lier(menu, "boutonMoins", moins);
            Lier(menu, "boutonPlus", plus);
            Lier(menu, "panneau", panneau.gameObject);
            Lier(menu, "texteTitre", titre);
            Lier(menu, "liste", contenu);
            Lier(menu, "modeleLigne", ligne);
            Lier(menu, "modeleGroupe", groupe);
            Lier(menu, "grandeImage", grandeImage);
            Lier(menu, "texteNom", texteNom);
            Lier(menu, "textePrix", textePrix);
            Lier(menu, "texteDetails", texteDetails);
            Lier(menu, "texteDescription", texteDescription);
            Lier(menu, "boutonAcheter", acheter);
        }

        // Une fiche produit (500 × 590) : grande image, nom, prix, détails, description, et le bouton en bas.
        static void ConstruireFiche(Transform fiche, out Image grandeImage, out TMP_Text texteNom, out TMP_Text textePrix, out TMP_Text texteDetails,
            out TMP_Text texteDescription, out Button bouton, Color couleurBouton)
        {
            grandeImage = FabriqueUI.Panneau(fiche, "Image", Color.white);
            grandeImage.preserveAspect = true;
            FabriqueUI.Placer(grandeImage.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(240f, 240f));
            texteNom = FabriqueUI.Texte(fiche, "Nom", "", 26, TextAnchor.MiddleCenter, Color.white);
            texteNom.fontStyle = FontStyles.Bold;
            FabriqueUI.Placer(texteNom.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -266f), new Vector2(460f, 36f));
            textePrix = FabriqueUI.Texte(fiche, "Prix", "", 26, TextAnchor.MiddleCenter, OrUI);
            textePrix.fontStyle = FontStyles.Bold;
            FabriqueUI.Placer(textePrix.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -304f), new Vector2(460f, 34f));
            texteDetails = FabriqueUI.Texte(fiche, "Details", "", 19, TextAnchor.MiddleCenter, new Color(0.75f, 0.9f, 1f));
            FabriqueUI.Placer(texteDetails.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -344f), new Vector2(460f, 28f));
            texteDescription = FabriqueUI.Texte(fiche, "Description", "", 19, TextAnchor.UpperCenter, new Color(1f, 1f, 1f, 0.85f));
            FabriqueUI.Placer(texteDescription.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -384f), new Vector2(440f, 110f));
            bouton = FabriqueUI.Bouton(fiche, "Bouton", "", 22, couleurBouton);
            FabriqueUI.Placer((RectTransform)bouton.transform, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(340f, 58f));
        }

        // La fiche de l'acheteur (abattoir, boucher) : en haut l'image de la bête, son nom et le prix (ou « Refusée ») ;
        // au milieu le tableau de ses caractéristiques (et, chez le boucher, une colonne par palier, en vert ou rouge) ;
        // en bas « Vendre ». Remontée au-dessus de la barre d'inventaire.
        static void ConstruireFicheVente(Transform canvas, MenuVente menu)
        {
            var panneau = FabriqueUI.Panneau(canvas, "MenuVente", FondPanneau);
            panneau.raycastTarget = true;
            FabriqueUI.Placer(panneau.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 45f), new Vector2(560f, 620f));
            var titre = FabriqueUI.Texte(panneau.transform, "Titre", "", 28, TextAnchor.MiddleCenter, Color.white);
            titre.fontStyle = FontStyles.Bold;
            FabriqueUI.Placer(titre.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(520f, 40f));
            var aide = FabriqueUI.Texte(panneau.transform, "Aide", "[E] ou Échap : fermer", 18, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.75f));
            FabriqueUI.Placer(aide.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(520f, 24f));
            var fiche = FabriqueUI.Panneau(panneau.transform, "Fiche", FondZone);
            FabriqueUI.Placer(fiche.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(520f, 510f));
            var f = fiche.transform;
            Vector2 hautGauche = new Vector2(0f, 1f);

            var grandeImage = FabriqueUI.Panneau(f, "Image", Color.white);
            grandeImage.preserveAspect = true;
            FabriqueUI.Placer(grandeImage.rectTransform, hautGauche, new Vector2(16f, -16f), new Vector2(150f, 150f));
            var texteNom = FabriqueUI.Texte(f, "Nom", "", 28, TextAnchor.UpperLeft, Color.white);
            texteNom.fontStyle = FontStyles.Bold;
            FabriqueUI.Placer(texteNom.rectTransform, hautGauche, new Vector2(184f, -22f), new Vector2(320f, 74f));
            var textePrix = FabriqueUI.Texte(f, "Prix", "", 32, TextAnchor.UpperLeft, OrUI);
            textePrix.fontStyle = FontStyles.Bold;
            FabriqueUI.Placer(textePrix.rectTransform, hautGauche, new Vector2(184f, -108f), new Vector2(320f, 44f));
            // Le tableau : colonnes alignées par des balises <pos> (voir Acheteur.Ligne).
            var texteFiche = FabriqueUI.Texte(f, "Tableau", "", 20, TextAnchor.UpperLeft, Color.white);
            texteFiche.lineSpacing = 12f;
            FabriqueUI.Placer(texteFiche.rectTransform, hautGauche, new Vector2(22f, -190f), new Vector2(476f, 236f));
            var vendre = FabriqueUI.Bouton(f, "Bouton", "", 22, new Color(0.6f, 0.35f, 0.15f));
            FabriqueUI.Placer((RectTransform)vendre.transform, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(340f, 58f));
            // Désactivé (bête refusée) : nettement grisé, pour ne pas avoir l'air cliquable.
            var couleurs = vendre.colors;
            couleurs.disabledColor = new Color(0.4f, 0.4f, 0.4f, 0.55f);
            vendre.colors = couleurs;

            Lier(menu, "texteTitre", titre);
            Lier(menu, "panneau", panneau.gameObject);
            Lier(menu, "grandeImage", grandeImage);
            Lier(menu, "texteNom", texteNom);
            Lier(menu, "texteFiche", texteFiche);
            Lier(menu, "textePrix", textePrix);
            Lier(menu, "boutonVendre", vendre);
            LierImages(menu, "images", ImagesBetes());
        }

        static void LierImages(Object cible, string champ, Object[] images)
        {
            Regler(cible, champ, p =>
            {
                p.arraySize = images.Length;
                for (int i = 0; i < images.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = images[i];
            });
        }

        // Les objets que le joueur porte (seau, bonbonne, brouette) : photographiés avec le joueur, ils servent
        // à l'inventaire et au magasin.
        static void PhotographierObjetsPortes(Seau seau, Bonbonne bonbonne, Brouette brouette)
        {
            Photographier(seau.gameObject, "Seau");
            if (bonbonne) Photographier(bonbonne.gameObject, "Bonbonne");
            if (brouette) Photographier(brouette.gameObject, "Brouette");
        }

        static Sprite Icone(string nom) => AssetDatabase.LoadAssetAtPath<Sprite>($"{DossierGenere}/Icones/{nom}.png");

        // Les images des produits du matériel : photos des objets de la scène (le seau, la bonbonne et la
        // brouette sont déjà photographiés avec le joueur).
        static void ConstruireImagesMateriel(MenuMateriel menu, GameObject citerne, GameObject quad, Paturage paturage)
        {
            Lier(menu, "imageSeau", Icone("Seau"));
            Lier(menu, "imageBonbonne", Icone("Bonbonne"));
            Lier(menu, "imageBrouette", Icone("Brouette"));
            Lier(menu, "imageCiterne", Photographier(citerne, "VoitureCiterne"));
            Lier(menu, "imageQuad", Photographier(quad, "Quad"));
            var inventaire = Object.FindAnyObjectByType<InventaireJoueur>();
            // Chaque sorte d'abreuvoir photographiée depuis son prefab (on voit la taille du double, le tuyau de la source).
            Sprite PhotoAbreuvoir(GenreAbreuvoir genre)
            {
                var prefab = TrouverPrefab(NomPrefabAbreuvoir(genre));
                return prefab ? Photographier(prefab, NomPrefabAbreuvoir(genre)) : null;
            }
            foreach (var (champ, image) in new[]
            {
                ("imageAbreuvoir", PhotoAbreuvoir(GenreAbreuvoir.Simple)),
                ("imageAbreuvoirDouble", PhotoAbreuvoir(GenreAbreuvoir.Double)),
                ("imageAbreuvoirSource", PhotoAbreuvoir(GenreAbreuvoir.Source)),
                ("imageRatelier", Photographier(paturage.Ratelier.gameObject, "Ratelier")),
            })
            {
                Lier(menu, champ, image);
                Lier(inventaire, champ, image);
            }
        }

        // La pose des objets tenus en main (abreuvoirs, râteliers), avec son contour au sol. Chaque sorte
        // d'abreuvoir a son prefab (simple, double, relié à la source) : c'est lui qui est posé.
        static void ConstruirePoseObjets(Materiaux m, ReglagesRanch reglages, Mains mains, InterfaceJeu interfaceJeu, Interaction interaction)
        {
            // Celle du prefab Joueur s'il en a une (sinon il y en aurait deux, dont une sans ses liens).
            var pose = mains.GetComponent<PoseObjets>();
            if (!pose) pose = mains.gameObject.AddComponent<PoseObjets>();
            Lier(pose, "reglages", reglages);
            Lier(pose, "modeleSimple", ModeleAbreuvoir(m, reglages, GenreAbreuvoir.Simple));
            Lier(pose, "modeleDouble", ModeleAbreuvoir(m, reglages, GenreAbreuvoir.Double));
            Lier(pose, "modeleSource", ModeleAbreuvoir(m, reglages, GenreAbreuvoir.Source));
            Lier(pose, "mains", mains);
            Lier(pose, "interfaceJeu", interfaceJeu);
            var objetContour = new GameObject("ContourPose");
            var contour = objetContour.AddComponent<LineRenderer>();
            contour.sharedMaterial = Materiau("ContourPose", Color.white, nonEclaire: true);
            contour.useWorldSpace = true;
            contour.widthMultiplier = 0.2f;
            contour.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Lier(pose, "contour", contour);
            Lier(interaction, "pose", pose);
        }

        // La barre d'inventaire du joueur : 6 cases en bas au centre, chacune avec son numéro (touche).
        static void ConstruireInventaireJoueur(Materiaux m, ReglagesRanch reglages, Transform canvas, Mains mains, InterfaceJeu interfaceJeu)
        {
            var brouette = Object.FindAnyObjectByType<Brouette>();
            var seau = Object.FindAnyObjectByType<Seau>(FindObjectsInactive.Include);
            var bonbonne = Object.FindAnyObjectByType<Bonbonne>(FindObjectsInactive.Include);
            PhotographierObjetsPortes(seau, bonbonne, brouette);
            const float cote = 76f, ecart = 8f;
            int n = InventaireJoueur.NombreCases;
            var barre = FabriqueUI.Rect("Inventaire", canvas);
            FabriqueUI.Placer(barre, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(n * cote + (n - 1) * ecart, cote));
            var fonds = new Image[n];
            var images = new Image[n];
            for (int i = 0; i < n; i++)
            {
                fonds[i] = FabriqueUI.Panneau(barre, $"Case{i + 1}", new Color(0.05f, 0.05f, 0.05f, 0.55f));
                FabriqueUI.Placer(fonds[i].rectTransform, new Vector2(0f, 0.5f), new Vector2(i * (cote + ecart), 0f), new Vector2(cote, cote));
                images[i] = FabriqueUI.Panneau(fonds[i].transform, "Image", Color.white);
                images[i].preserveAspect = true;
                FabriqueUI.Etirer(images[i].rectTransform, 6f);
                images[i].enabled = false;
                var numero = FabriqueUI.Texte(fonds[i].transform, "Touche", (i + 1).ToString(), 18, TextAnchor.UpperLeft, Color.white);
                numero.fontStyle = FontStyles.Bold;
                FabriqueUI.Etirer(numero.rectTransform, 4f);
                FabriqueUI.Contourer(numero, new Color(0f, 0f, 0f, 0.9f));
            }

            // Le nom de l'objet en main, juste au-dessus de la barre.
            var texteEnMain = FabriqueUI.Texte(barre, "EnMain", "", 20, TextAnchor.LowerCenter, Color.white);
            FabriqueUI.Placer(texteEnMain.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 30f), new Vector2(600f, 28f));
            texteEnMain.rectTransform.pivot = new Vector2(0.5f, 0f);
            FabriqueUI.Contourer(texteEnMain, new Color(0f, 0f, 0f, 0.9f));

            // Celui du prefab Joueur s'il en a un (sinon il y en aurait deux, dont un sans ses liens).
            var inventaire = mains.GetComponent<InventaireJoueur>();
            if (!inventaire) inventaire = mains.gameObject.AddComponent<InventaireJoueur>();
            Lier(inventaire, "mains", mains);
            Lier(inventaire, "reglages", reglages);
            Lier(inventaire, "modeleSeau", seau);
            Lier(inventaire, "modeleBonbonne", bonbonne);
            if (brouette) Lier(inventaire, "modeleBrouette", brouette);
            Lier(inventaire, "texteEnMain", texteEnMain);
            Lier(inventaire, "interfaceJeu", interfaceJeu);
            Lier(inventaire, "barre", barre.gameObject);
            LierImages(inventaire, "fondsCases", fonds);
            LierImages(inventaire, "imagesCases", images);
            Lier(inventaire, "imageSeau", Icone("Seau"));
            Lier(inventaire, "imageBonbonne", Icone("Bonbonne"));
            if (brouette) Lier(inventaire, "imageBrouette", Icone("Brouette"));
            Lier(mains, "inventaire", inventaire);
        }

        // Les bêtes, depuis le modèle (avant d'en faire un prefab) : veau femelle, veau mâle, vache, taureau.
        // Même cadrage pour toutes : un veau paraît petit à côté d'un adulte.
        static void PhotographierBetes(GameObject modele, ReglagesRanch reglages)
        {
            float rayonAdulte = Rayon(modele);
            var bete = modele.GetComponent<Bovin>();
            float echelleVeau = Mathf.Sqrt(bete.PoidsNaissance / Mathf.Max(1f, bete.PoidsDepart));
            for (int i = 0; i < NomsImagesBetes.Length; i++)
            {
                bool veau = i < 2, male = i % 2 == 1;
                Photographier(modele, NomsImagesBetes[i], copie =>
                {
                    copie.transform.Find("Tete/CorneGauche").gameObject.SetActive(male);
                    copie.transform.Find("Tete/CorneDroite").gameObject.SetActive(male);
                    copie.transform.Find("Pis").gameObject.SetActive(!male);
                    if (veau) copie.transform.localScale = Vector3.one * echelleVeau;
                }, rayonAdulte, cadreAuSol: true);
            }
        }

        static Sprite[] ImagesBetes()
        {
            var images = new Sprite[NomsImagesBetes.Length];
            for (int i = 0; i < images.Length; i++)
                images[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{DossierGenere}/Icones/{NomsImagesBetes[i]}.png");
            return images;
        }

        // Les terrains, un par niveau, cadrés comme le plus grand : on voit la différence de taille.
        static Sprite[] PhotographierTerrains(Paturage[] modeles)
        {
            float rayon = 0f;
            foreach (var modele in modeles) rayon = Mathf.Max(rayon, Rayon(modele.gameObject));
            var images = new Sprite[modeles.Length];
            for (int i = 0; i < modeles.Length; i++)
                images[i] = Photographier(modeles[i].gameObject, $"Terrain{i + 1}", null, rayon * 0.8f, cadreAuSol: true);
            return images;
        }

        // Un stock de foin : trois bottes empilées.
        static Sprite PhotographierFoin(Materiaux m, Material foin)
        {
            var bottes = Vide("Bottes", null, Vector3.zero);
            Bloc(PrimitiveType.Cube, "Botte", bottes, new Vector3(-0.32f, 0.2f, 0f), new Vector3(0.6f, 0.4f, 0.9f), foin, false);
            Bloc(PrimitiveType.Cube, "Botte", bottes, new Vector3(0.32f, 0.2f, 0f), new Vector3(0.6f, 0.4f, 0.9f), foin, false);
            Bloc(PrimitiveType.Cube, "Botte", bottes, new Vector3(0f, 0.6f, 0f), new Vector3(0.6f, 0.4f, 0.9f), foin, false);
            foreach (float x in new[] { -0.32f, 0.32f })
                Bloc(PrimitiveType.Cube, "Ficelle", bottes, new Vector3(x, 0.2f, 0f), new Vector3(0.61f, 0.41f, 0.04f), m.corde, false);
            Bloc(PrimitiveType.Cube, "Ficelle", bottes, new Vector3(0f, 0.6f, 0f), new Vector3(0.61f, 0.41f, 0.04f), m.corde, false);
            var image = Photographier(bottes.gameObject, "Foin");
            Object.DestroyImmediate(bottes.gameObject);
            return image;
        }

        // Les bornes des parties visibles (une copie dans la scène : un prefab hors scène n'a pas de bornes).
        static Bounds Bornes(GameObject objet)
        {
            // Les maillages posés et les maillages animés (la poule du marché est animée : sans eux, aucune borne).
            var rendus = new System.Collections.Generic.List<Renderer>(objet.GetComponentsInChildren<MeshRenderer>());
            rendus.AddRange(objet.GetComponentsInChildren<SkinnedMeshRenderer>());
            if (rendus.Count == 0) return new Bounds(objet.transform.position + Vector3.up * 0.5f, Vector3.one);
            var bornes = rendus[0].bounds;
            foreach (var rendu in rendus) bornes.Encapsulate(rendu.bounds);
            return bornes;
        }

        static float Rayon(GameObject modele)
        {
            var copie = Object.Instantiate(modele);
            copie.SetActive(true);
            float rayon = Bornes(copie).extents.magnitude;
            Object.DestroyImmediate(copie);
            return rayon;
        }

        // Une copie de l'objet, isolée loin sous la carte sur sa propre couche, vue de trois quarts
        // par une caméra orthographique cadrée sur ses bornes (ou sur « rayonCadre », pour comparer
        // des tailles) ; l'image devient un sprite de Genere/Icones.
        static Sprite Photographier(GameObject modele, string nom, System.Action<GameObject> preparer = null, float rayonCadre = 0f,
            bool cadreAuSol = false)
        {
            const int taille = 256;
            CreerDossier(DossierGenere, "Icones");
            var copie = Object.Instantiate(modele);
            copie.SetActive(true);
            copie.transform.SetPositionAndRotation(new Vector3(0f, -500f, 0f), Quaternion.identity);
            copie.transform.localScale = modele.transform.lossyScale;
            preparer?.Invoke(copie);
            foreach (var t in copie.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = CoucheIcone;
            var bornes = Bornes(copie);
            float rayon = Mathf.Max(0.25f, rayonCadre > 0f ? rayonCadre : bornes.extents.magnitude);
            // Cadré sur un rayon commun, l'objet est posé en bas de l'image (au sol), pas flottant au milieu.
            Vector3 centre = cadreAuSol && rayonCadre > 0f ? new Vector3(bornes.center.x, -500f + rayon * 0.55f, bornes.center.z) : bornes.center;

            var camera = new GameObject("CameraIcone").AddComponent<Camera>();
            camera.cullingMask = 1 << CoucheIcone;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = FondIcone;
            camera.orthographic = true;
            camera.orthographicSize = rayon;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = rayon * 10f;
            camera.transform.position = centre + new Vector3(-1f, 0.8f, 1.2f).normalized * rayon * 4f;
            camera.transform.LookAt(centre);
            var rendu2D = RenderTexture.GetTemporary(taille, taille, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
            camera.targetTexture = rendu2D;
            camera.Render();
            RenderTexture.active = rendu2D;
            var image = new Texture2D(taille, taille, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, taille, taille), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(rendu2D);

            string chemin = $"{DossierGenere}/Icones/{nom}.png";
            File.WriteAllBytes(chemin, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(copie);

            AssetDatabase.ImportAsset(chemin, ImportAssetOptions.ForceUpdate);
            var importeur = (TextureImporter)AssetImporter.GetAtPath(chemin);
            importeur.textureType = TextureImporterType.Sprite;
            importeur.spriteImportMode = SpriteImportMode.Single;
            importeur.mipmapEnabled = false;
            importeur.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(chemin);
        }
    }
}
