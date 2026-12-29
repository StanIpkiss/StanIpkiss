using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Genre = Ranch.ArmoireLivraison.Genre;
using Homme = Ranch.EquipeLivraison.Homme;
using Place = Ranch.EquipeLivraison.Place;

namespace Ranch
{
    // LA PAGE « LIVRAISON » DU PC (2026-12-28, Benjamin : « l'idée, c'est qu'on puisse organiser la livraison […] comment on gère nos hommes de main »).
    // Septième version, d'après son idée (« on rentre dans la voiture et on a les sièges […] on peut cliquer sur les sièges ») et sa maquette validée (« j'aime
    // beaucoup »). TOUT SE FAIT DANS LA VUE 3D (SceneConvoi), une chose à la fois, avec une seule barre d'images en bas quand il y a un choix à faire :
    //  1. LA VOITURE : clic sur celle de devant ou de derrière (une bulle « pick-up + » s'il n'y en a pas) : la barre montre le garage. Il valide (la coche) : on
    //     entre dedans (« une fois qu'on a validé, on va dedans et là, on peut choisir les hommes de main »). La sienne ne se change pas : on entre tout de suite ;
    //  2. LES HOMMES : une bulle « quelqu'un + » sur chaque siège vide ; clic : la barre montre les hommes libres ;
    //  3. LES ARMES : à côté de chaque tête, UNE BULLE avec ce qu'il porte ; une arme grisée et un « + » : il n'a rien. Clic sur lui ou sur sa bulle : la barre
    //     montre les armes. Lui aussi a sa bulle (« il me dit que je suis armé, on voit rien »), qui ne se clique pas.
    //  4. « C'EST PRÊT » : une voiture sans conducteur ? On lui demande s'il veut en ajouter un (Retenir). C'est lui qui décide : personne ne change de siège tout seul.
    // DES SYMBOLES, PAS DES PHRASES (« les phrases, je suis pas fan, c'est pas intuitif, il faudrait plus de symboles ») : un « + » vert ajoute exactement ce qui est
    // dessiné dans sa bulle ; la coche valide ; la croix enlève. Sous la souris : un trait blanc, fin, autour de l'homme ou de la voiture, et lui seul.
    // Refusés, ne pas les remettre : tout à la fois, panneau à onglets, phrases d'explication, surbrillances permanentes, ronds au sol,
    // glisser-déposer, plaques avec un nom et un bouton écrit (« Choisir une arme », « Changer »), un écran de plus pour les hommes.
    // Appliqué à la fermeture du PC (LivraisonProtegee.AppliquerLEquipe). Seulement dans la boucle complète. Créée par EcranPC.
    public class PageLivraison : MonoBehaviour
    {
        const float L = 1048f, H = 662f;                                      // la zone des pages du PC (EcranPC)
        const float Bord = 20f, BarreL = 836f, BarreH = 104f, BarreY = H - Bord - BarreH, Case = 92f;   // (Case : la hauteur de ce qui se choisit)
        const float ValiderL = 150f, ValiderH = 58f, SiegeL = 290f, SiegeH = 470f;
        static readonly Color Sombre = new Color(0.13f, 0.09f, 0.06f, 0.86f), Choisi = new Color(0.85f, 0.894f, 0.788f);
        const float BulleL = 104f, PetiteBulle = 48f, NomY = 486f;            // (NomY : sous les voitures, tous à la même hauteur)
        static readonly Color Creme = new Color(0.984f, 0.969f, 0.937f), Fantome = new Color(1f, 1f, 1f, 0.38f), Gris = new Color(0.59f, 0.53f, 0.45f), Contour = new Color(1f, 1f, 1f, 0.85f);
        static readonly Genre[] Genres = { Genre.Arme, Genre.Pistolet, Genre.Grenade };
        static readonly string[] Noms = { "Devant", "Avec toi", "Derrière" };   // (-1, 0, 1)

        // Un disque clair et ce qu'il y a dedans. « plus » : on peut l'ajouter ; « croix » : il ne l'a pas.
        class UneBulle { public RectTransform cadre, plus; public Image image; public GameObject croix; public float taille; }

        // Une voiture, dans la vue : là où elle se clique ; son nom ; ceux qui sont dedans (0 : le conducteur, ou celui qui vient avec lui) ; sa bulle s'il n'y en a pas.
        class UneVoiture { public RectTransform zone; public TMP_Text nom; public UneBulle vide; public readonly UneBulle[] places = new UneBulle[2]; }
        class UnSiege { public bool conducteur, dessus; public RectTransform zone; public UneBulle vide, arme; public readonly UneBulle[] autres = new UneBulle[2]; public CanvasGroup voile; }

        // Dans la barre.
        class UnModele { public Button bouton; }
        class UnVisage { public Homme homme; public Button bouton; public (Image fond, Image photo, TMP_Text initiale) tete; public TMP_Text nom; public Image rail, vie, voiture; public CanvasGroup voile; }
        class UneArme { public Button bouton; }

        PosteDeGestion poste;
        SceneConvoi scene;
        RectTransform racine, barre, barreVoitures, barreHommes, barreArmes, valider, retour, alerte, question;
        RawImage vue, contour;
        GameObject coche;
        TMP_Text motValider, nomPlace, nomHomme, titreQuestion;
        Image voitureQuestion;
        int? demande;                                             // la voiture sans conducteur dont on parle
        readonly HashSet<int> refusees = new HashSet<int>();      // celles pour qui il a dit non
        Button retirerVoiture;
        Image rail, vie;
        readonly List<UneVoiture> voitures = new List<UneVoiture>();          // (dans l'ordre de Noms)
        readonly List<UnSiege> sieges = new List<UnSiege>();
        readonly List<UnModele> modeles = new List<UnModele>();
        readonly List<UnVisage> visages = new List<UnVisage>();
        const int VisagesParPage = 7;
        const float SuiteL = 56f, SansPersonne = 220f;
        TMP_Text personne;
        Button suite;
        int premier;   // le premier montré
        readonly List<Homme> aMontrer = new List<Homme>();
        readonly List<UneArme> armes = new List<UneArme>();
        string avant;
        bool pret;   // il a cliqué « C'est prêt » : l'équipe est appelée, même s'il n'a rien changé
        Material trait;

        // Où il en est (-1 : devant, 0 : la sienne, 1 : derrière) : la place dont il choisit la voiture ; la voiture où il est entré ; le siège choisi.
        int? place, dans, dessus;
        Place siege = Place.Ranch, bulleVisee = Place.Ranch;   // (bulleVisee : celle sous la souris, sous une voiture)

        static LivraisonProtegee Mission => LivraisonProtegee.Actuelle;
        public static bool Disponible => Mission && Mission.Boucle && Mission.Equipe != null;
        EquipeLivraison Equipe => Mission.Equipe;
        public bool Entiere => racine && voitures.Count == 3 && sieges.Count == 2 && modeles.Count > 0 && visages.Count > 0 && armes.Count > 0 && barreArmes;

        static Place Siege(int g, bool conducteur) => g == 0 ? (conducteur ? Place.Ranch : Place.ACoteDeToi)   // (Ranch : c'est lui qui conduit)
            : g < 0 ? (conducteur ? Place.DevantVolant : Place.DevantTireur) : conducteur ? Place.DerriereVolant : Place.DerriereTireur;
        bool Roule(int g) => g == 0 || Equipe.AUneVoiture(g < 0);

        public static PageLivraison Creer(Transform parent, PosteDeGestion poste)
        {
            var r = FabriqueUI.Rect("Livraison", parent);
            FabriqueUI.Etirer(r);
            var page = r.gameObject.AddComponent<PageLivraison>();
            page.poste = poste;
            page.racine = r;
            page.Construire();
            r.gameObject.SetActive(false);
            return page;
        }

        // Le coin en haut à gauche en (x, y), y vers le bas.
        static T Poser<T>(T c, float x, float y, float l, float h) where T : Component
        {
            FabriqueUI.Placer((RectTransform)c.transform, new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(l, h));
            return c;
        }

        static void Deplacer(RectTransform r, float x, float y)
        {
            var p = new Vector2(x, -y);
            if ((r.anchoredPosition - p).sqrMagnitude > 0.01f) r.anchoredPosition = p;
        }

        static void Tailler(RectTransform r, float l, float h)
        {
            var t = new Vector2(l, h);
            if (r.sizeDelta != t) r.sizeDelta = t;
        }

        // ───── La construction ─────

        void Construire()
        {
            // la vue 3D, sur toute la page ; un clic à côté : la barre se range
            var fond = FabriqueUI.Panneau(racine, "Fond", Sombre);
            FabriqueUI.Etirer(fond.rectTransform);
            fond.raycastTarget = true;
            PieceConvoi.Poser(fond.gameObject, () => { if (place != null || siege != Place.Ranch) { Ranger(); Clic(); } }, null);
            vue = FabriqueUI.Rect("Convoi", racine).gameObject.AddComponent<RawImage>();
            vue.raycastTarget = false;
            vue.enabled = false;
            Poser(vue, 0f, 0f, L, H);
            contour = FabriqueUI.Rect("Contour", racine).gameObject.AddComponent<RawImage>();
            contour.raycastTarget = false;
            contour.color = Contour;
            contour.enabled = false;
            Poser(contour, 0f, 0f, L, H);
            var shader = Resources.Load<Shader>("Interface/Lisere");
            if (shader)
            {
                trait = new Material(shader) { name = "Contour (page Livraison)" };
                trait.SetVector("_Epaisseur", new Vector4(2f / L, 2f / H, 0f, 0f));
                contour.material = trait;
            }

            for (int g = -1; g <= 1; g++) UneVoitureEn(g);
            UnSiegeEn(true);
            UnSiegeEn(false);

            // la barre du bas : elle monte quand il y a quelque chose à choisir
            var b = Poser(StyleRanch.Arrondi(racine, "Barre", KitPC.Papier, 2f), Bord, H + 20f, BarreL, BarreH);
            b.raycastTarget = true;
            barre = b.rectTransform;
            barreVoitures = Page("Voitures");
            barreHommes = Page("Hommes");
            barreArmes = Page("Armes");
            ConstruireLesVoitures();
            ConstruireLesVisages();
            ConstruireLesArmes();

            var (ok, mot) = KitPC.Bouton(racine, "Valider", "C'est prêt", KitPC.Vert, 20f, ValiderH, ValiderL);
            Poser(ok, L - Bord - ValiderL, H - Bord - ValiderH, ValiderL, ValiderH);
            ok.onClick.AddListener(Valider);
            valider = (RectTransform)ok.transform;
            motValider = mot;
            mot.margin = new Vector4(8f, 0f, 8f, 0f);
            mot.enableAutoSizing = true;
            mot.fontSizeMin = 14f;
            mot.fontSizeMax = 20f;
            var image1 = FabriqueUI.Panneau(ok.transform, "Coche", Color.white);
            image1.sprite = IconesBoucher.Coche();
            image1.preserveAspect = true;
            FabriqueUI.Etirer(image1.rectTransform, 9f);
            coche = image1.gameObject;

            var fleche = KitPC.Bouton(racine, "Retour", "", Sombre, 16f, 50f, 50f).bouton;
            Poser(fleche, 18f, 16f, 50f, 50f);
            fleche.image.sprite = IconesDessinees.Cercle();
            fleche.image.type = Image.Type.Simple;
            SansFilet(fleche);
            var image = FabriqueUI.Panneau(fleche.transform, "Image", new Color(1f, 0.97f, 0.9f));
            image.sprite = IconesBoucher.FlecheGauche();
            FabriqueUI.Etirer(image.rectTransform, 13f);
            fleche.onClick.AddListener(Reculer);
            retour = (RectTransform)fleche.transform;

            ConstruireLaQuestion();

            // (sans son pistolet, personne ne vient avec lui)
            alerte = Poser(StyleRanch.Arrondi(racine, "Alerte", Sombre, 3f), L / 2f - 130f, 20f, 260f, 40f).rectTransform;
            FabriqueUI.Etirer(KitPC.Texte(alerte, "Texte", "Prends d'abord ton pistolet", 16f, StyleRanch.OrClair, StyleRanch.Grasse, TextAlignmentOptions.Center).rectTransform);
        }

        // Au milieu de la page, par-dessus tout : la voiture, ce qui manque, oui ou non.
        void ConstruireLaQuestion()
        {
            const float l = 500f, h = 230f;
            var voile = FabriqueUI.Panneau(racine, "Question", new Color(0.08f, 0.05f, 0.03f, 0.6f));
            FabriqueUI.Etirer(voile.rectTransform);
            voile.raycastTarget = true;
            question = voile.rectTransform;
            var cadre = Poser(StyleRanch.Arrondi(question, "Cadre", KitPC.Papier, 2f), (L - l) / 2f, (H - h) / 2f, l, h).transform;
            voitureQuestion = Poser(FabriqueUI.Panneau(cadre, "Voiture", Color.white), 18f, 24f, 150f, 100f);
            voitureQuestion.preserveAspect = true;
            titreQuestion = Poser(KitPC.Texte(cadre, "Titre", "", 21f, KitPC.Encre, StyleRanch.Titre), 182f, 20f, l - 200f, 62f);
            Poser(KitPC.Texte(cadre, "Texte", "Elle restera au ranch. Ajouter un conducteur ?", 17f, KitPC.Encre, StyleRanch.Moyenne), 182f, 84f, l - 200f, 48f);
            var oui = KitPC.Bouton(cadre, "Oui", "Oui", KitPC.Vert, 19f, 52f, 226f).bouton;
            Poser(oui, 18f, h - 70f, 226f, 52f);
            oui.onClick.AddListener(() =>
            {
                if (!(demande is int g)) return;
                Entrer(g);
                siege = Siege(g, true);
            });
            var non = KitPC.Bouton(cadre, "Non", "Non", KitPC.Beige, 19f, 52f, 226f).bouton;
            Poser(non, l - 244f, h - 70f, 226f, 52f);
            non.onClick.AddListener(() =>
            {
                if (demande is int g) refusees.Add(g);
                demande = null;
                if (!Retenir()) { pret = true; poste.Fermer(); }
            });
        }

        // Il s'en va. Vrai : pas encore, il manque un conducteur, on lui demande. (Le bouton « Fermer » du PC et Échap passent aussi par ici ; une deuxième fois
        // pendant la question : il part.)
        public bool Retenir()
        {
            if (!Disponible || !isActiveAndEnabled || avant == null || demande != null) return false;
            foreach (int g in new[] { -1, 1 })
            {
                if (!Equipe.SansConducteur(g < 0) || refusees.Contains(g)) continue;
                Ranger();
                dans = dessus = null;
                demande = g;
                return true;
            }
            return false;
        }

        RectTransform Page(string nom)
        {
            var r = FabriqueUI.Rect(nom, barre);
            FabriqueUI.Etirer(r);
            return r;
        }

        static void SansFilet(Button b)
        {
            var filet = b.transform.Find("Filet");
            if (filet) filet.gameObject.SetActive(false);
        }

        // Ce qu'il y a sur un bouton ne prend pas la souris.
        static void Muet(Button b)
        {
            foreach (var g in b.GetComponentsInChildren<Graphic>(true)) if (g != b.image) g.raycastTarget = false;
        }

        // Une case de la barre : toute la case se clique. Sans fond, sauf quand elle est choisie.
        static Button UneCase(Transform parent, string nom, float x, float l)
        {
            var b = KitPC.Bouton(parent, nom, "", KitPC.Papier, 14f, Case, l).bouton;
            Poser(b, x, (BarreH - Case) / 2f, l, Case);
            SansFilet(b);
            if (b.TryGetComponent(out GrossiAuSurvol g)) g.echelle = 1.07f;
            return b;
        }

        // Une croix, sous le nom, à gauche de la barre.
        static Button Enlever(Transform parent, Action clic)
        {
            var b = KitPC.Bouton(parent, "Enlever", "", KitPC.Beige, 14f, 38f, 38f).bouton;
            Poser(b, 14f, 54f, 38f, 38f);
            b.image.sprite = IconesDessinees.Cercle();
            b.image.type = Image.Type.Simple;
            SansFilet(b);
            var image = FabriqueUI.Panneau(b.transform, "Image", KitPC.Rouge);
            image.sprite = IconesBoucher.Croix();
            FabriqueUI.Etirer(image.rectTransform, 9f);
            if (b.TryGetComponent(out GrossiAuSurvol g)) g.echelle = 1.15f;
            b.onClick.AddListener(() => clic());
            return b;
        }

        static TMP_Text Titre(Transform parent, float l)
        {
            var t = Poser(KitPC.Texte(parent, "Nom", "", 20f, KitPC.Encre, StyleRanch.Titre), 16f, 12f, l, 32f);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        // « queue » : de quel côté est la tête de celui qui la porte (-1 : à gauche ; 0 : pas de pointe). « clic » null : elle ne se clique pas.
        UneBulle UneBulleEn(float taille, int queue, Action clic, Action<bool> survol)
        {
            var b = new UneBulle { taille = taille };
            b.cadre = Poser(FabriqueUI.Rect("Bulle", racine), 0f, 0f, taille, taille);
            b.cadre.pivot = new Vector2(0.5f, 0.5f);
            if (queue != 0)
            {
                var pointe = AuMilieu(FabriqueUI.Panneau(b.cadre, "Pointe", Creme), queue * taille * 0.46f, 0f, taille * 0.24f);
                pointe.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            var fond = FabriqueUI.Panneau(b.cadre, "Fond", Creme);
            fond.sprite = IconesDessinees.Cercle();
            FabriqueUI.Etirer(fond.rectTransform);
            if (clic != null)
            {
                fond.raycastTarget = true;
                PieceConvoi.Poser(fond.gameObject, clic, survol);
            }
            b.image = FabriqueUI.Panneau(b.cadre, "Image", Color.white);
            b.image.preserveAspect = true;
            AuMilieu(b.image, 0f, 0f, taille * 0.8f);
            b.plus = Pastille(b, KitPC.Vert);
            Croix(b.plus, taille * 0.19f, taille * 0.05f, Color.white);
            var non = Pastille(b, KitPC.Rouge);
            var x = FabriqueUI.Panneau(non, "Croix", Color.white);
            x.sprite = IconesBoucher.Croix();
            FabriqueUI.Etirer(x.rectTransform, taille * 0.07f);
            b.croix = non.gameObject;
            return b;
        }

        static RectTransform AuMilieu(Image image, float x, float y, float taille)
        {
            var r = image.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(taille, taille);
            return r;
        }

        // En bas à droite de la bulle, cerclée de clair.
        static RectTransform Pastille(UneBulle b, Color couleur)
        {
            var bord = FabriqueUI.Panneau(b.cadre, "Pastille", Creme);
            bord.sprite = IconesDessinees.Cercle();
            var r = AuMilieu(bord, b.taille * 0.35f, -b.taille * 0.35f, b.taille * 0.42f);
            var fond = FabriqueUI.Panneau(r, "Fond", couleur);
            fond.sprite = IconesDessinees.Cercle();
            FabriqueUI.Etirer(fond.rectTransform, b.taille * 0.025f);
            return r;
        }

        static void Remplir(UneBulle b, Sprite image, Color teinte, float part, bool plus, bool croix = false)
        {
            if (b.image.sprite != image) b.image.sprite = image;
            if (b.image.enabled != (image != null)) b.image.enabled = image;
            if (b.image.color != teinte) b.image.color = teinte;
            var t = new Vector2(b.taille * part, b.taille * part);
            if (b.image.rectTransform.sizeDelta != t) b.image.rectTransform.sizeDelta = t;
            KitPC.Montrer(b.plus, plus);
            KitPC.Montrer(b.croix, croix);
            // (le « + » respire : on le voit)
            if (plus) b.plus.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.unscaledTime * 4f));
        }

        // Quelqu'un, ou une place à remplir.
        static void Remplir(UneBulle b, Homme h)
        {
            if (h == null) Remplir(b, IconesBoucher.Personne(), Gris, 0.72f, true);
            else Remplir(b, h.photo ? h.photo : IconesBoucher.Personne(), h.photo ? Color.white : Gris, h.photo ? 0.92f : 0.72f, false);
        }

        static void Placer(UneBulle b, float x, float y, bool vise)
        {
            Deplacer(b.cadre, x, y);
            StyleRanch.Grossir(b.cadre, vise, 1.12f);
        }

        static void Croix(Transform rond, float long_, float epais, Color couleur)
        {
            foreach (var trait in new[] { new Vector2(long_, epais), new Vector2(epais, long_) })
            {
                var t = FabriqueUI.Panneau(rond, "Trait", couleur).rectTransform;
                t.anchorMin = t.anchorMax = t.pivot = new Vector2(0.5f, 0.5f);
                t.anchoredPosition = Vector2.zero;
                t.sizeDelta = trait;
            }
        }

        RectTransform Zone(string nom, Action clic, Action<bool> survol)
        {
            var z = Poser(FabriqueUI.Panneau(racine, nom, new Color(0f, 0f, 0f, 0.001f)), 0f, 0f, 100f, 100f);
            z.raycastTarget = true;
            PieceConvoi.Poser(z.gameObject, clic, survol);
            return z.rectTransform;
        }

        void UneVoitureEn(int g)
        {
            var v = new UneVoiture();
            Action clic = () => { ClicVoiture(g); Clic(); };
            Action<bool> survol = oui => { if (oui) dessus = g; else if (dessus == g) dessus = null; };
            v.zone = Zone("Voiture", clic, survol);
            v.nom = Poser(KitPC.Texte(racine, "Nom", Noms[g + 1], 23f, Color.white, StyleRanch.Titre, TextAlignmentOptions.Center), 0f, 0f, 220f, 34f);
            v.nom.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            FabriqueUI.Contourer(v.nom, new Color(0.08f, 0.05f, 0.03f, 0.9f), 0.18f);
            v.vide = UneBulleEn(BulleL, 0, clic, survol);
            for (int i = 0; i < (g == 0 ? 1 : 2); i++)
            {
                var p = Siege(g, g != 0 && i == 0);
                v.places[i] = UneBulleEn(PetiteBulle, 0, () => { if (scene) scene.Toucher(g); Entrer(g); siege = p; Clic(); }, oui => { if (oui) bulleVisee = p; else if (bulleVisee == p) bulleVisee = Place.Ranch; });
            }
            voitures.Add(v);
        }

        void UnSiegeEn(bool conducteur)
        {
            var s = new UnSiege { conducteur = conducteur };
            Action clic = () => { if (dans == null || Siege(dans.Value, s.conducteur) == Place.Ranch) return; siege = Siege(dans.Value, s.conducteur); Clic(); };
            Action<bool> survol = oui => s.dessus = oui;
            s.zone = Zone("Siege", clic, survol);
            s.vide = UneBulleEn(BulleL, 0, clic, survol);
            s.voile = s.vide.cadre.gameObject.AddComponent<CanvasGroup>();
            s.arme = UneBulleEn(BulleL, conducteur ? 1 : -1, clic, survol);
            for (int i = 0; i < 2; i++) s.autres[i] = UneBulleEn(PetiteBulle, 0, clic, survol);
            sieges.Add(s);
        }

        // Le garage : la voiture de cette place.
        void ConstruireLesVoitures()
        {
            nomPlace = Titre(barreVoitures, 140f);
            retirerVoiture = Enlever(barreVoitures, () => { if (place is int g && g != 0) Equipe.MettreVoiture(g < 0, -1); });
            for (int i = 0; i < EquipeLivraison.Garage.Length; i++)
            {
                int modele = i;
                var c = new UnModele { bouton = UneCase(barreVoitures, "Voiture", 0f, 150f) };
                var image = Poser(FabriqueUI.Panneau(c.bouton.transform, "Image", Color.white), 20f, 0f, 110f, 70f);
                image.sprite = ArmoireLivraison.Voiture(i);
                image.enabled = image.sprite;
                image.preserveAspect = true;
                Poser(KitPC.Texte(c.bouton.transform, "Nom", EquipeLivraison.Garage[i].nom, 14f, KitPC.Encre, StyleRanch.Grasse, TextAlignmentOptions.Center), 0f, 68f, 150f, 20f);
                Muet(c.bouton);
                c.bouton.onClick.AddListener(() => { if (place is int g && g != 0) Equipe.MettreVoiture(g < 0, modele); });
                modeles.Add(c);
            }
        }

        // Tous ses hommes : les libres d'abord, puis ceux qui ont déjà un siège, grisés, avec leur voiture en petit.
        void ConstruireLesVisages()
        {
            personne = Poser(KitPC.Texte(barreHommes, "Personne", "Aucun salarié", 18f, KitPC.Brun, StyleRanch.Grasse, TextAlignmentOptions.Center), 0f, 0f, SansPersonne, BarreH);
            // (plus de salariés que de cases : la flèche montre les suivants)
            suite = UneCase(barreHommes, "Suite", 8f + VisagesParPage * 106f, SuiteL);
            var fleche = Poser(FabriqueUI.Panneau(suite.transform, "Image", KitPC.Brun), 12f, (Case - 32f) / 2f, 32f, 32f);
            fleche.sprite = IconesBoucher.FlecheDroite();
            Muet(suite);
            suite.onClick.AddListener(() => premier += VisagesParPage);
            for (int i = 0; i < VisagesParPage; i++)
            {
                var c = new UnVisage { bouton = UneCase(barreHommes, "Homme", 8f + i * 106f, 100f) };
                c.tete = KitPC.Avatar(c.bouton.transform, 64f);
                Poser(c.tete.fond, 18f, 2f, 64f, 64f);
                c.nom = Poser(KitPC.Texte(c.bouton.transform, "Nom", "", 15f, KitPC.Encre, StyleRanch.Grasse, TextAlignmentOptions.Center), 0f, 68f, 100f, 22f);
                (c.rail, c.vie) = KitPC.Jauge(c.bouton.transform, 5f);
                Poser(c.rail, 22f, 63f, 56f, 5f);
                c.voile = c.bouton.gameObject.AddComponent<CanvasGroup>();
                c.voiture = Poser(FabriqueUI.Panneau(c.bouton.transform, "Sa voiture", Color.white), 50f, 0f, 50f, 32f);
                c.voiture.preserveAspect = true;
                c.voiture.raycastTarget = false;
                c.voiture.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;   // (elle reste nette sur la photo grisée)
                Muet(c.bouton);
                c.bouton.onClick.AddListener(() => { if (c.homme != null && siege != Place.Ranch && !Equipe.Existe(c.homme.place)) Equipe.Mettre(c.homme, siege); });
                visages.Add(c);
            }
        }

        // Ce qu'il porte.
        void ConstruireLesArmes()
        {
            nomHomme = Titre(barreArmes, 92f);
            nomHomme.enableAutoSizing = true;
            nomHomme.fontSizeMin = 13f;
            nomHomme.fontSizeMax = 20f;
            (rail, vie) = KitPC.Jauge(barreArmes, 5f);
            Poser(rail, 16f, 44f, 84f, 5f);
            Enlever(barreArmes, () => { var h = Equipe.A(siege); if (h != null) h.place = Place.Ranch; });
            for (int i = 0; i < ArmoireLivraison.Armes.Count; i++)
            {
                int numero = i;
                var a = ArmoireLivraison.Armes[i];
                var c = new UneArme { bouton = UneCase(barreArmes, "Arme", 0f, 87f) };
                var image = Poser(FabriqueUI.Panneau(c.bouton.transform, "Image", Color.white), 7f, 8f, 73f, 52f);
                image.sprite = a.image;
                image.preserveAspect = true;
                Poser(KitPC.Texte(c.bouton.transform, "Nom", a.nom, 13f, KitPC.Encre, StyleRanch.Grasse, TextAlignmentOptions.Center), 0f, 66f, 87f, 20f);
                Muet(c.bouton);
                c.bouton.onClick.AddListener(() => { var h = Equipe.A(siege); if (h != null) Equipe.PrendreOuRendre(h, numero); });
                armes.Add(c);
            }
        }

        // ───── Un clic ─────

        static void Clic() => SonsInterface.Sons.commun.clic.Jouer();

        // Plus rien à choisir : la barre redescend.
        void Ranger()
        {
            place = null;
            siege = Place.Ranch;
        }

        // Quelle voiture à cette place ; la sienne ne se change pas : on entre.
        void ClicVoiture(int g)
        {
            if (scene) scene.Toucher(g);
            if (g == 0) Entrer(g);
            else { Ranger(); place = g; }
        }

        void Entrer(int g)
        {
            Ranger();
            demande = null;
            refusees.Clear();
            dessus = null;
            bulleVisee = Place.Ranch;
            dans = g;
        }

        void Sortir()
        {
            Ranger();
            dans = null;
        }

        void Valider()
        {
            if (dans != null) Sortir();
            else if (place is int g) { if (Roule(g)) Entrer(g); }
            else if (!Retenir()) { pret = true; poste.Fermer(); }
        }

        void Reculer()
        {
            if (place != null || siege != Place.Ranch) Ranger();
            else Sortir();
        }

        // ───── Ouvrir, fermer, chaque image ─────

        // Le PC est ouvert : il est peut-être en train de choisir (LivraisonBoucle.SuivreLesDeparts attend qu'il ait fini).
        public static bool Ouverte { get; private set; }

        public void Ouvrir()
        {
            Ouverte = true;
            Ranger();
            dans = dessus = demande = null;
            refusees.Clear();
            avant = Disponible ? Equipe.Forme : null;
        }

        public void Fermer()
        {
            Ouverte = false;
            Sortir();
            CacherLaScene();
            if (avant != null && Disponible)
            {
                if (Equipe.Forme != avant) Mission.AppliquerLEquipe();
                else if (pret) Mission.AppelerLEquipe();
                if (pret) Mission.MonterPourPartir();
            }
            avant = null;
            pret = false;
        }

        void CacherLaScene() { if (scene) scene.Cacher(Disponible ? Equipe : null); }
        // Elle est à l'écran : les salariés sont appelés en l'ouvrant, puis la liste ne bouge plus.
        public static bool Montree { get; private set; }
        void OnEnable()
        {
            Montree = true;
            if (Disponible) Mission.SuivreLesSalaries();
        }
        void OnDisable() { Montree = false; CacherLaScene(); }   // (un autre onglet)
        void OnDestroy() { Ouverte = false; if (trait) Destroy(trait); if (scene) { CacherLaScene(); Destroy(scene.gameObject); } }

        static readonly Vector3[] coinsVue = new Vector3[4];
        public void Rafraichir()
        {
            // la vue 3D (quand la caméra est arrivée devant l'écran)
            if (!poste.EnApproche)
            {
                if (!scene) scene = SceneConvoi.Creer(Mission, poste.CameraVue, poste.transform.position);
                vue.rectTransform.GetWorldCorners(coinsVue);
                float cote = dans == null || siege == Place.Ranch ? 0f : EquipeLivraison.AuVolant(siege) ? -1f : 1f;
                var vise = Place.Ranch;
                foreach (var s in sieges) if (dans != null && s.dessus) vise = Siege(dans.Value, s.conducteur);
                scene.Montrer(coinsVue[2] - coinsVue[0], Equipe, dans, cote, place, dessus, vise);
                if (vue.texture != scene.Image) vue.texture = scene.Image;
                var sous = scene.Silhouette;
                if (contour.texture != sous) contour.texture = sous;
                if (contour.enabled != (sous && trait)) contour.enabled = sous && trait;
            }
            bool prete = !poste.EnApproche && scene && scene.Prete;
            if (vue.enabled != prete) vue.enabled = prete;

            RafraichirLesVoitures(prete && dans == null && scene.DeLoin);
            RafraichirLesSieges(prete && dans != null && scene.Dedans);
            RafraichirLaBarre();

            KitPC.Montrer(retour, dans != null || place != null);
            KitPC.Montrer(valider, dans != null || place == null || Roule(place.Value));   // (d'abord la voiture)
            bool ok = dans != null || place != null;
            KitPC.Montrer(coche, ok);
            KitPC.Ecrire(motValider, ok ? "" : "C'est prêt");
            float large = ok ? 100f : ValiderL;
            Tailler(valider, large, ValiderH);
            Deplacer(valider, L - Bord - large, H - Bord - ValiderH);
            KitPC.Montrer(question, demande != null);
            if (demande is int q)
            {
                int modele = Equipe.Modele(q < 0);
                var image = modele < 0 ? null : ArmoireLivraison.Voiture(modele);
                if (voitureQuestion.sprite != image) voitureQuestion.sprite = image;
                KitPC.Ecrire(titreQuestion, q < 0 ? "Pas de conducteur dans la voiture de devant" : "Pas de conducteur dans la voiture de derrière");
            }
            KitPC.Montrer(alerte, dans == null && !Mission.ADesArmes);
        }

        // Un point de la vue 3D (de 0 à 1, y vers le haut) : sur la page (le coin en haut à gauche, y vers le bas).
        static Vector2 SurLaPage(Vector2 vue) => new Vector2(vue.x * L, (1f - vue.y) * H);

        void RafraichirLesVoitures(bool la)
        {
            for (int g = -1; g <= 1; g++)
            {
                var v = voitures[g + 1];
                bool ensemble = la && place == null;   // (pas pendant qu'il choisit une voiture)
                KitPC.Montrer(v.nom, ensemble);
                KitPC.Montrer(v.vide.cadre, la && !Roule(g) && (place == null || place == g));
                for (int i = 0; i < 2; i++) if (v.places[i] != null) KitPC.Montrer(v.places[i].cadre, ensemble && Roule(g));
                if (!la) { KitPC.Montrer(v.zone, false); continue; }
                var r = scene.SurImage(g);
                Vector2 haut = SurLaPage(new Vector2(r.xMin, r.yMax)), bas = SurLaPage(new Vector2(r.xMax, r.yMin));
                float milieu = (haut.x + bas.x) / 2f;
                // (de près, les autres voitures sortent de la page : elles ne se cliquent pas par-dessus le menu du PC)
                haut = Vector2.Max(haut, Vector2.zero);
                bas = Vector2.Min(bas, new Vector2(L, H));
                bool assez = bas.x - haut.x > 40f && bas.y - haut.y > 40f;
                KitPC.Montrer(v.zone, assez);
                if (assez)
                {
                    Deplacer(v.zone, haut.x, haut.y);
                    Tailler(v.zone, bas.x - haut.x, bas.y - haut.y);
                }
                Remplir(v.vide, ArmoireLivraison.Voiture(0), Fantome, 0.84f, true);
                Placer(v.vide, milieu, (haut.y + bas.y) / 2f, dessus == g);
                Deplacer(v.nom.rectTransform, milieu, NomY + 8f);
                StyleRanch.Grossir(v.nom.rectTransform, dessus == g, 1.12f);
                for (int i = 0; i < 2; i++)
                {
                    if (v.places[i] == null) continue;
                    var p = Siege(g, g != 0 && i == 0);
                    Remplir(v.places[i], Equipe.A(p));
                    // (le conducteur à droite, comme dans la voiture)
                    Placer(v.places[i], milieu + (g == 0 ? 0f : i == 0 ? 28f : -28f), NomY + 52f, bulleVisee == p);
                }
            }
        }

        void RafraichirLesSieges(bool la)
        {
            foreach (var s in sieges)
            {
                var p = dans == null ? Place.Ranch : Siege(dans.Value, s.conducteur);
                bool lui = la && p == Place.Ranch, existe = la && !lui;
                var h = existe ? Equipe.A(p) : null;
                KitPC.Montrer(s.zone, existe);
                KitPC.Montrer(s.vide.cadre, existe && h == null);
                KitPC.Montrer(s.arme.cadre, lui || h != null);
                if (!la) { foreach (var b in s.autres) KitPC.Montrer(b.cadre, false); continue; }
                Vector2 ou = SurLaPage(scene.Siege(s.conducteur)), tete = SurLaPage(scene.PresDeLaTete(s.conducteur));
                if (existe)
                {
                    Deplacer(s.zone, ou.x - SiegeL / 2f, ou.y - 215f);
                    Tailler(s.zone, SiegeL, SiegeH);
                }
                if (existe && h == null)
                {
                    Remplir(s.vide, null);
                    Placer(s.vide, ou.x, ou.y, s.dessus || siege == p);
                    float voile = siege != Place.Ranch && siege != p ? 0.25f : 1f;   // (il remplit l'autre siège)
                    if (s.voile.alpha != voile) s.voile.alpha = voile;
                }

                // ce qu'il porte : la première en grand, les autres dessous
                int n = 0;
                if (lui)
                {
                    bool arme = Mission.ADesArmes;
                    Remplir(s.arme, ArmoireLivraison.Pistolet?.image, arme ? Color.white : Fantome, 0.74f, false, !arme);
                }
                else if (h != null)
                {
                    foreach (var genre in Genres)
                    {
                        var a = EquipeLivraison.Porte(h, genre);
                        if (a == null) continue;
                        if (n == 0) Remplir(s.arme, a.image, Color.white, genre == Genre.Arme ? 0.84f : 0.74f, false);
                        else Remplir(s.autres[n - 1], a.image, Color.white, 0.76f, false);
                        n++;
                    }
                    if (n == 0) Remplir(s.arme, Exemple(h), Fantome, 0.84f, true);
                }
                Placer(s.arme, tete.x, tete.y, existe && s.dessus);
                for (int i = 0; i < 2; i++)
                {
                    KitPC.Montrer(s.autres[i].cadre, i < n - 1);
                    if (i < n - 1) Placer(s.autres[i], tete.x + (n == 2 ? 0f : i == 0 ? -27f : 27f), tete.y + 82f, s.dessus);
                }
            }
        }

        // Celle qu'on montre en gris à qui n'en a pas : la première qu'il peut prendre.
        static Sprite Exemple(Homme h)
        {
            foreach (var a in ArmoireLivraison.Armes) if (EquipeLivraison.PeutPorter(h, a)) return a.image;
            return null;
        }

        void RafraichirLaBarre()
        {
            var h = siege == Place.Ranch ? null : Equipe.A(siege);
            bool ouverte = place != null || (siege != Place.Ranch && scene && scene.Dedans);   // (d'abord entrer)
            if (ouverte)
            {
                KitPC.Montrer(barreVoitures, place != null);
                KitPC.Montrer(barreHommes, place == null && h == null);
                KitPC.Montrer(barreArmes, place == null && h != null);
                float x = Bord, l = BarreL;
                if (place != null) { RafraichirLeGarage(place.Value); l = 668f; }
                else
                {
                    // juste sous le siège
                    l = h != null ? 122f + RafraichirLesArmes(h) * 89f : RafraichirLesVisages();
                    float milieu = scene && scene.Dedans ? SurLaPage(scene.Siege(EquipeLivraison.AuVolant(siege))).x : L / 2f;
                    x = Mathf.Clamp(milieu - l / 2f, Bord, Mathf.Max(Bord, L - 2f * Bord - 100f - l));
                }
                Tailler(barre, l, BarreH);
                Deplacer(barre, x, -barre.anchoredPosition.y);
            }
            float voulu = ouverte ? BarreY : H + 20f, y = Mathf.Lerp(-barre.anchoredPosition.y, voulu, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            Deplacer(barre, barre.anchoredPosition.x, Mathf.Abs(y - voulu) < 0.5f ? voulu : y);
            KitPC.Montrer(barre, ouverte || y < H);
        }

        // (celle de l'autre place n'y est pas)
        void RafraichirLeGarage(int g)
        {
            KitPC.Ecrire(nomPlace, Noms[g + 1]);
            KitPC.Montrer(retirerVoiture, Roule(g));
            int ici = Equipe.Modele(g < 0), ailleurs = Equipe.Modele(g > 0), rang = 0;
            for (int i = 0; i < modeles.Count; i++)
            {
                KitPC.Montrer(modeles[i].bouton, i != ailleurs);
                if (i == ailleurs) continue;
                Deplacer((RectTransform)modeles[i].bouton.transform, 170f + rang++ * 160f, (BarreH - Case) / 2f);
                KitPC.Teinter(modeles[i].bouton, i == ici ? Choisi : KitPC.Papier);
            }
        }

        // La largeur de la barre. (2026-12-29, Benjamin : « ils sont pas disponibles dans les personnages » : ceux déjà assis ailleurs étaient cachés tant qu'il
        // restait un homme libre.) Déjà assis : « il faut que ça soit grisé, qu'on comprenne qu'on ne peut pas le prendre » ; pour le reprendre, l'enlever de son siège.
        float RafraichirLesVisages()
        {
            aMontrer.Clear();
            foreach (var h in Equipe.Hommes) if (!h.mort && !Equipe.Existe(h.place)) aMontrer.Add(h);
            foreach (var h in Equipe.Hommes) if (!h.mort && Equipe.Existe(h.place)) aMontrer.Add(h);
            if (premier >= aMontrer.Count) premier = 0;
            bool plusieurs = aMontrer.Count > visages.Count;
            KitPC.Montrer(suite, plusieurs);
            KitPC.Montrer(personne, aMontrer.Count == 0);
            int n = 0;
            for (int i = premier; i < aMontrer.Count && n < visages.Count; i++)
            {
                var h = aMontrer[i];
                var c = visages[n++];
                c.homme = h;
                KitPC.Montrer(c.bouton, true);
                if (c.tete.photo.sprite != h.photo) c.tete.photo.sprite = h.photo;
                c.tete.photo.enabled = h.photo;
                string lettre = h.photo ? "" : h.nom.Substring(0, 1);
                if (c.tete.initiale.text != lettre) c.tete.initiale.text = lettre;
                KitPC.Ecrire(c.nom, h.nom);
                bool assis = Equipe.Existe(h.place);
                var saVoiture = !assis ? null : ArmoireLivraison.Voiture(h.place == Place.ACoteDeToi ? 0 : Equipe.Modele(EquipeLivraison.EstDevant(h.place)));
                if (c.voiture.sprite != saVoiture) c.voiture.sprite = saVoiture;
                KitPC.Montrer(c.voiture, saVoiture);
                c.voile.alpha = assis ? 0.35f : 1f;
                if (c.bouton.interactable == assis) c.bouton.interactable = !assis;
                Sante(c.rail, c.vie, h);
            }
            for (int i = n; i < visages.Count; i++) KitPC.Montrer(visages[i].bouton, false);
            return aMontrer.Count == 0 ? SansPersonne : plusieurs ? 18f + visages.Count * 106f + SuiteL : 10f + n * 106f;
        }

        // Les armes, puis le pistolet, puis les grenades ; au volant, les fusils n'y sont pas. Combien.
        int RafraichirLesArmes(Homme h)
        {
            int rang = 0;
            foreach (var genre in Genres)
                for (int i = 0; i < armes.Count; i++)
                {
                    var a = ArmoireLivraison.Armes[i];
                    if (a.genre != genre) continue;
                    bool peut = EquipeLivraison.PeutPorter(h, a);
                    KitPC.Montrer(armes[i].bouton, peut);
                    if (peut) Deplacer((RectTransform)armes[i].bouton.transform, 112f + rang++ * 89f, (BarreH - Case) / 2f);
                }
            KitPC.Ecrire(nomHomme, h.nom);
            Sante(rail, vie, h);
            for (int i = 0; i < armes.Count; i++)
            {
                var a = ArmoireLivraison.Armes[i];
                bool porte = EquipeLivraison.Porte(h, a.genre) == a;
                KitPC.Teinter(armes[i].bouton, porte ? Choisi : KitPC.Papier);
            }
            return rang;
        }

        // Sa vie : seulement s'il est blessé.
        static void Sante(Image rail, Image vie, Homme h)
        {
            float part = h.PartDeVie;
            KitPC.Montrer(rail, part < 0.99f);
            KitPC.Remplir(vie, part, part < 0.35f ? KitPC.Rouge : part < 0.7f ? KitPC.Orange : KitPC.Vert);
        }
    }

    // Ce qui se clique et réagit sous la souris, sans être un bouton : une voiture, un siège, le fond.
    public class PieceConvoi : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        Action clic;
        Action<bool> survol;

        public static void Poser(GameObject o, Action clic, Action<bool> survol)
        {
            var p = o.AddComponent<PieceConvoi>();
            p.clic = clic;
            p.survol = survol;
        }

        public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) clic(); }
        public void OnPointerEnter(PointerEventData e)
        {
            if (survol == null) return;
            survol(true);
            SonsInterface.Sons.commun.survol.Jouer();
        }
        public void OnPointerExit(PointerEventData e) => survol?.Invoke(false);
        void OnDisable() => survol?.Invoke(false);
    }
}
