using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Le menu du BOUCHER (2026-11-10). Ouvert depuis son dialogue (action « Ouvrir son menu de vente des bêtes ») ou par [E] s'il n'a pas
    // de dialogue, quand une bête est amenée ; créé tout seul (MenuFlottant).
    // Style des COMMERCES (Benjamin, 2026-11-10 : « pas de pancarte, juste une UI avec un cadre, très simple, sans le bois ; reprendre
    // l'identité des boutons, mais plus pro, pas trop cartoon ») : un cadre crème au milieu de l'écran, filet fin et ombre douce ; les
    // couleurs et polices du jeu (StyleRanch : crème, brun, encre ; Merriweather / Source Sans 3) ; des surfaces plates à peine dégradées,
    // coins légèrement arrondis, pastilles fines ; pas d'images bombées. Les sons et le comportement de la fiche du cheval : survol (un peu
    // plus clair, à peine plus grand, son « survol » à l'arrivée), clic (« clic », « refus »), sons de pancarte à l'ouverture et à la
    // fermeture, apparition en fondu.
    //  - à GAUCHE, un panneau brun : la photo de la bête choisie (fondue dans le brun), son nom, puis TES BÊTES, une ligne chacune avec le
    //    verdict du boucher (dernier palier en or, les autres en vert, « Refusée » en gris) ; un clic la choisit (trait doré à gauche) ;
    //  - à DROITE, le TABLEAU DE COMPARAISON : Santé / Poids / Âge / Qualité / Prix ; « Ta bête », puis une colonne par palier (ce qu'il
    //    demande : pastille verte cochée ou rouge barrée) ; la ligne Prix met en avant le palier atteint ;
    //  - en bas à droite, « Vendre au boucher » et le prix (grisé « Il n'en veut pas »).
    // Mise en page à 1300 × 760, au milieu de l'écran (85 % au plus). Placement depuis le coin haut gauche (Case, y vers le bas), les
    // icônes par leur centre (Centre).
    public class MenuBoucher : MenuFlottant
    {
        static MenuBoucher instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        public static void Ouvrir(Acheteur boucher, Mains mains)
        {
            var menu = Obtenir(ref instance);
            if (!menu || !boucher || !mains) return;
            menu.boucher = boucher;
            menu.horaires = boucher.GetComponentInParent<HorairesOuverture>();
            menu.choisie = null;
            menu.palierChoisi = -1;
            menu.essai = null;
            menu.apercu = false;
            menu.fermerA = -1f;
            menu.FermerConfirmation();
            menu.OuvrirPour(mains);
            menu.ConstruireTableau();
            menu.apparition = Time.unscaledTime;
            menu.survolAvant = -1;
            SonsInterface.Sons.pancartes.prise.Jouer();
            menu.Rafraichir();
        }

        // L'essai du menu sans amener de bête (« Ranch > Essais > Menu du boucher ») : ces bêtes-là ; celles qui restent partent à la fermeture.
        List<Bovin> essai;

        public static void OuvrirEssai(Acheteur boucher, Mains mains, List<Bovin> betes)
        {
            Ouvrir(boucher, mains);
            if (!instance) return;
            instance.essai = betes;
            instance.Rafraichir();
        }

        // L'APERÇU dans la scène d'essai (« Ranch > Essais > Scène d'essai du menu du boucher », 2026-11-10, Benjamin : « c'est long de lancer
        // le jeu pour tester l'interface ») : sans joueur, ces bêtes-là, la caméra de la scène pour les photos.
        bool apercu;
        Camera cameraApercu;
        public static bool ApercuOuvert => instance && instance.apercu && instance.EstOuvert;

        public static void OuvrirApercu(Acheteur boucher, List<Bovin> betes, Camera camera)
        {
            var menu = Obtenir(ref instance);
            if (!menu || !boucher) return;
            menu.boucher = boucher;
            menu.horaires = null;
            menu.choisie = null;
            menu.palierChoisi = -1;
            menu.essai = betes;
            menu.apercu = true;
            menu.cameraApercu = camera;
            menu.fermerA = -1f;
            menu.FermerConfirmation();
            menu.OuvrirSansJoueur();
            menu.ConstruireTableau();
            menu.apparition = Time.unscaledTime;
            menu.survolAvant = -1;
            SonsInterface.Sons.pancartes.prise.Jouer();
            menu.Rafraichir();
        }

        List<Bovin> Betes()
        {
            if (essai == null) return boucher.BetesApportees(Mains);
            essai.RemoveAll(b => !b);
            return essai;
        }

        // ───── couleurs : celles du jeu, posées à plat ─────
        static readonly Color Encre = StyleRanch.Encre, Brun = StyleRanch.Brun, Creme = StyleRanch.Creme, CremeClair = StyleRanch.CremeClair;
        static readonly Color Fond = new Color(0.975f, 0.955f, 0.915f), FondBas = new Color(0.945f, 0.915f, 0.86f), Filet = new Color(0.62f, 0.5f, 0.38f);
        static readonly Color Rayure = new Color(0.45f, 0.29f, 0.18f, 0.055f), Trait = new Color(0.45f, 0.29f, 0.18f, 0.22f);
        static readonly Color Panneau1 = new Color(0.27f, 0.18f, 0.13f), Panneau2 = new Color(0.21f, 0.14f, 0.1f), BordPanneau = new Color(0.14f, 0.09f, 0.06f);
        static readonly Color Bouton1 = new Color(0.4f, 0.26f, 0.17f), Bouton2 = new Color(0.31f, 0.2f, 0.13f);
        static readonly Color VertOk = new Color(0.33f, 0.52f, 0.25f), RougeNon = new Color(0.7f, 0.25f, 0.18f), Gris = new Color(0.52f, 0.48f, 0.44f);
        static readonly Color OrPalier = new Color(0.72f, 0.53f, 0.2f), Dore = new Color(0.86f, 0.66f, 0.3f);
        static readonly Color PastilleVerte = new Color(0.87f, 0.92f, 0.82f), PastilleRouge = new Color(0.97f, 0.87f, 0.84f);

        const float L = 1300f, H = 760f, PartEcran = 0.85f;
        const float XGauche = 40f, YHaut = 140f, LargeurGauche = 400f, HauteurGauche = 580f, HauteurPhoto = 250f;
        const float XDroite = 470f, LargeurDroite = 790f;
        const float GrossiLigne = 1.01f, GrossiBouton = 1.02f, DureeApparition = 0.22f;
        const int SurvolVendre = 1000;

        Acheteur boucher;   // le boucher, ou un autre acheteur (l'abattoir : un seul palier)
        HorairesOuverture horaires;
        Bovin choisie;
        float apparition;
        int survolAvant = -1, survolImage = -1;

        RectTransform cadre, liste, tableau, zoneVendre;
        CanvasGroup groupe;
        TMP_Text nom, description, libelleVendre, prixVendre, euroVendre, boutique, titreBoutique, texteTampon;
        RectTransform tampon;
        Image cadreTampon;
        CanvasGroup groupeTampon;
        Bovin tamponPour;
        float tamponDebut;
        Image fondVendre, iconeVendre;
        RawImage photo;
        PortraitBete portrait;

        class Ligne
        {
            public Bovin bete;
            public RectTransform rect;
            public Image fond, accent, pastille;
            public TMP_Text nom, verdict;
        }
        readonly List<Ligne> lignes = new List<Ligne>();

        readonly List<TMP_Text> valeursBete = new List<TMP_Text>();
        readonly List<(Image fond, Image marque, TMP_Text texte)[]> cases = new List<(Image, Image, TMP_Text)[]>();
        readonly List<(Image fond, Image bord, TMP_Text texte)> prixPaliers = new List<(Image, Image, TMP_Text)>();

        protected override void Construire(RectTransform racine)
        {
            FabriqueUI.Etirer(Panneau);
            Panneau.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.3f);

            cadre = FabriqueUI.Rect("Boucher", Panneau);
            cadre.anchorMin = cadre.anchorMax = cadre.pivot = new Vector2(0.5f, 0.5f);
            cadre.anchoredPosition = Vector2.zero;
            cadre.sizeDelta = new Vector2(L, H);
            groupe = cadre.gameObject.AddComponent<CanvasGroup>();

            // le cadre : une ombre douce, la surface crème à peine dégradée, un filet fin
            Case(StyleRanch.Arrondi(cadre, "Ombre large", new Color(0f, 0f, 0f, 0.18f), 1.2f).rectTransform, -6f, 4f, L + 12f, H + 14f);
            Case(StyleRanch.Arrondi(cadre, "Ombre", new Color(0f, 0f, 0f, 0.28f), 1.6f).rectTransform, 0f, 4f, L, H);
            Case(StyleRanch.Surface(cadre, "Fond", TexturesCommerce.Papier(L, H, 12f, Fond, FondBas, Filet)).rectTransform, 0f, 0f, L, H);

            // l'en-tête de boutique (Benjamin, 2026-11-10 : « trop simple », puis « la photo du boucher, on ne voit rien : mets le nom de la
            // boucherie ») : l'emblème de la boutique (un médaillon brun cerclé d'or, les couperets), « BOUCHER » en petites capitales, le
            // NOM DE LA BOUCHERIE en grand, sa phrase ; le schéma des morceaux du bœuf en filigrane à droite ; une frise avec les couperets
            Case(StyleRanch.Surface(cadre, "Decoupe", IconesBoucher.Decoupe()).rectTransform, L - 40f - 236f, 4f, 236f, 148f);
            cadre.Find("Decoupe").GetComponent<Image>().preserveAspect = true;
            cadre.Find("Decoupe").GetComponent<Image>().color = new Color(Brun.r, Brun.g, Brun.b, 0.62f);   // assez visible (Benjamin : « on ne voit pas trop la vache »)
            var embleme = FabriqueUI.Panneau(cadre, "Embleme", OrPalier);
            embleme.sprite = IconesDessinees.Cercle();
            Case(embleme.rectTransform, 40f, 24f, 92f, 92f);
            var disque = FabriqueUI.Panneau(embleme.rectTransform, "Disque", Panneau1);
            disque.sprite = IconesDessinees.Cercle();
            Case(disque.rectTransform, 4f, 4f, 84f, 84f);
            var anneau = FabriqueUI.Panneau(disque.rectTransform, "Anneau", new Color(OrPalier.r, OrPalier.g, OrPalier.b, 0.7f));
            anneau.sprite = IconesDessinees.Anneau(0.9f);
            Case(anneau.rectTransform, 6f, 6f, 72f, 72f);
            Centre(Icone(disque.rectTransform, IconesBoucher.Couperets(), Dore), 42f, 42f, 46f);
            boutique = Ecrire(cadre, "", 16, Brun, StyleRanch.Grasse, TextAlignmentOptions.MidlineLeft);
            boutique.characterSpacing = 6f;
            Case(boutique.rectTransform, 152f, 36f, 700f, 22f);
            titreBoutique = Ecrire(cadre, "", 44, Encre, StyleRanch.Titre, TextAlignmentOptions.MidlineLeft);
            Case(titreBoutique.rectTransform, 150f, 58f, 760f, 54f);
            titreBoutique.enableAutoSizing = true;
            titreBoutique.fontSizeMin = 28f;
            titreBoutique.fontSizeMax = 44f;
            float milieu = L / 2f;
            Case(FabriqueUI.Panneau(cadre, "Frise gauche", Trait).rectTransform, 40f, 131f, milieu - 40f - 34f, 1.5f);
            Case(FabriqueUI.Panneau(cadre, "Frise droite", Trait).rectTransform, milieu + 34f, 131f, L - 40f - milieu - 34f, 1.5f);
            Centre(Icone(cadre, IconesBoucher.Couperets(), new Color(Brun.r, Brun.g, Brun.b, 0.55f)), milieu, 131.5f, 30f);

            ConstruireGauche();
            ConstruireDroite();
            ConstruireConfirmation();
            animations = FabriqueUI.Rect("Animations", cadre);
            Case(animations, 0f, 0f, L, H);
        }

        // ───── « Vendre ? » : la question avant la vente (Benjamin, 2026-11-10 : « s'il est sûr de vouloir vendre ») ─────

        RectTransform confirmation, carteOui, carteNon, animations;
        Image fondOui, fondNon;
        TMP_Text questionVente, detailVente;
        Bovin aVendre;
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
            questionVente = Ecrire(c, "", 30, Encre, StyleRanch.Titre, TextAlignmentOptions.Center);
            Case(questionVente.rectTransform, 30f, 36f, lc - 60f, 46f);
            questionVente.enableAutoSizing = true;
            questionVente.fontSizeMin = 20f;
            questionVente.fontSizeMax = 30f;
            detailVente = Ecrire(c, "", 22, Brun, StyleRanch.Moyenne, TextAlignmentOptions.Center);
            Case(detailVente.rectTransform, 30f, 92f, lc - 60f, 30f);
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

        void OuvrirConfirmation(Bovin bete)
        {
            aVendre = bete;
            questionVente.text = string.Format(Langue.T("Vendre {0} ?"), NomDe(bete));
            int j = PalierDeVente(bete);
            string palier = boucher.PrixEstImpose(bete) || j < 0 ? Verdict(bete).texte : Langue.T(boucher.LesPaliers[j].nom);
            detailVente.text = string.Format(Langue.T(boucher.PhraseDonne), Prix(PrixDeVente(bete))) + "  ·  " + palier;
            confirmation.gameObject.SetActive(true);
            confirmation.SetAsLastSibling();
            animations.SetAsLastSibling();
        }

        void FermerConfirmation()
        {
            aVendre = null;
            confirmation.gameObject.SetActive(false);
        }

        // La question ouverte : survol et clic de Oui / Non. Vrai si elle a pris le clic.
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

        // ───── la vente conclue : le son de la transaction, une animation, puis la bête part ─────

        float fermerA = -1f;

        void Conclure()
        {
            var bete = aVendre;
            FermerConfirmation();
            if (!boucher || !bete || boucher.RefusPour(bete) != null) return;
            int prix = PrixDeVente(bete);
            int j = PalierDeVente(bete);
            var paliers = boucher.LesPaliers;
            JouerSonVente();
            AnimerVente(prix);
            boucher.Vendre(bete, prix, j >= 0 && j < paliers.Length ? paliers[j] : null);   // au palier choisi (la commande : elle compte pour elle)
            essai?.Remove(bete);
            choisie = null;
            palierChoisi = -1;
            if (Betes().Count == 0) fermerA = Time.unscaledTime + 1.3f;   // la dernière : le menu se ferme après l'animation
        }

        internal static void JouerSonVente()   // aussi l'achat dans MenuCommerce
        {
            var son = SonsInterface.Sons.commerces.vente;
            if (son.clip) { son.Jouer(); return; }
            if (sonFabrique == null || !sonFabrique.clip) sonFabrique = new SonInterface { clip = FabriquerSonVente(), volume = 0.55f, variation = 0.02f };
            sonFabrique.Jouer();
        }

        static SonInterface sonFabrique;

        // Le son de vente par défaut : trois pièces qui tintent, puis une note claire qui s'éteint (un petit accord).
        static AudioClip FabriquerSonVente()
        {
            const int frequence = 44100;
            const float duree = 0.75f;
            int n = Mathf.CeilToInt(duree * frequence);
            var donnees = new float[n];
            var hasard = new System.Random(7);
            (float debut, float hauteur)[] pieces = { (0f, 3150f), (0.055f, 3720f), (0.115f, 4380f) };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)frequence, v = 0f;
                foreach (var (debut, hauteur) in pieces)
                {
                    float u = t - debut;
                    if (u < 0f) continue;
                    float env = Mathf.Exp(-u * 38f);
                    v += env * (Mathf.Sin(2f * Mathf.PI * hauteur * u) * 0.5f + Mathf.Sin(2f * Mathf.PI * hauteur * 1.51f * u) * 0.2f);
                    if (u < 0.006f) v += ((float)hasard.NextDouble() * 2f - 1f) * 0.25f * (1f - u / 0.006f);
                }
                float w = t - 0.16f;
                if (w > 0f)
                {
                    float env = Mathf.Exp(-w * 6.5f) * Mathf.Clamp01(w / 0.008f);
                    v += env * 0.32f * (Mathf.Sin(2f * Mathf.PI * 1046.5f * w) + 0.7f * Mathf.Sin(2f * Mathf.PI * 1318.5f * w) + 0.5f * Mathf.Sin(2f * Mathf.PI * 1568f * w));
                }
                donnees[i] = Mathf.Clamp(v * 0.55f, -1f, 1f);
            }
            var clip = AudioClip.Create("Vente (fabriqué)", n, 1, frequence, false);
            clip.SetData(donnees, 0);
            return clip;
        }

        // Le gain qui monte au-dessus du bouton, des pièces qui jaillissent, le bouton qui s'éclaire.
        class Eclat
        {
            public Graphic graphique;
            public Vector2 position, vitesse;
            public float debut, duree, rotation;
            public bool texte;
        }
        readonly List<Eclat> eclats = new List<Eclat>();

        void AnimerVente(int prix)
        {
            Vector2 depart = new Vector2(XDroite + LargeurDroite - 106f, -(YHaut + HauteurGauche - 38f));
            var gain = Ecrire(animations, "+" + Prix(prix), 46, OrPalier, StyleRanch.Grasse, TextAlignmentOptions.Center);
            FabriqueUI.Contourer(gain, new Color(0.2f, 0.12f, 0.06f, 0.85f), 0.22f);
            var r = gain.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(360f, 70f);
            eclats.Add(new Eclat { graphique = gain, position = depart, vitesse = new Vector2(0f, 95f), debut = Time.unscaledTime, duree = 1.25f, texte = true });
            var hasard = new System.Random(prix);
            for (int i = 0; i < 16; i++)
            {
                var piece = FabriqueUI.Panneau(animations, "Piece", i % 3 == 0 ? Dore : OrPalier);
                piece.sprite = IconesDessinees.Cercle();
                piece.raycastTarget = false;
                float taille = 12f + (float)hasard.NextDouble() * 12f;
                piece.rectTransform.anchorMin = piece.rectTransform.anchorMax = new Vector2(0f, 1f);
                piece.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                piece.rectTransform.sizeDelta = new Vector2(taille, taille * 0.8f);
                float angle = Mathf.Lerp(35f, 145f, (float)hasard.NextDouble()) * Mathf.Deg2Rad;
                float vitesse = 280f + (float)hasard.NextDouble() * 260f;
                eclats.Add(new Eclat
                {
                    graphique = piece, position = depart + new Vector2(((float)hasard.NextDouble() - 0.5f) * 80f, 0f),
                    vitesse = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * vitesse, debut = Time.unscaledTime,
                    duree = 0.8f + (float)hasard.NextDouble() * 0.35f, rotation = ((float)hasard.NextDouble() - 0.5f) * 720f,
                });
            }
            fondVendre.color = Color.white;   // l'éclair du bouton (il revient tout seul à sa teinte)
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
                    // il jaillit (un peu trop grand, puis à sa taille), monte doucement, s'efface à la fin
                    float pop = t < 0.18f ? Mathf.Lerp(0.6f, 1.15f, t / 0.18f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((t - 0.18f) / 0.15f));
                    r.localScale = Vector3.one * pop;
                    r.anchoredPosition = e.position + new Vector2(0f, e.vitesse.y * (1f - Mathf.Exp(-t * 2.2f)) / 2.2f * 1.6f);
                    c.a = 1f - Mathf.Clamp01((t - e.duree + 0.45f) / 0.45f);
                }
                else
                {
                    // une pièce : lancée, retombe, tourne, s'efface
                    r.anchoredPosition = e.position + e.vitesse * t + new Vector2(0f, -0.5f * 1100f * t * t);
                    r.localRotation = Quaternion.Euler(0f, 0f, e.rotation * t);
                    c.a = 1f - Mathf.Clamp01((t - e.duree * 0.55f) / (e.duree * 0.45f));
                }
                e.graphique.color = c;
            }
        }

        // ───── à gauche : une carte claire (Benjamin, 2026-11-10 : « enlève ce marron du cadre de la bête, refais comme avant ») ─────

        static readonly Color Carte1 = new Color(0.995f, 0.985f, 0.96f), Carte2 = new Color(0.975f, 0.955f, 0.915f);

        void ConstruireGauche()
        {
            Case(StyleRanch.Arrondi(cadre, "Ombre", new Color(0.35f, 0.22f, 0.12f, 0.16f), 2f).rectTransform, XGauche + 1f, YHaut + 3f, LargeurGauche, HauteurGauche);
            var panneau = StyleRanch.Surface(cadre, "Carte", TexturesCommerce.Papier(LargeurGauche, HauteurGauche, 10f, Carte1, Carte2, Filet));
            Case(panneau.rectTransform, XGauche, YHaut, LargeurGauche, HauteurGauche);
            var c = panneau.rectTransform;

            // la photo, fondue dans la carte par le bas
            var cadrePhoto = FabriqueUI.Rect("Photo", c);
            Case(cadrePhoto, 6f, 6f, LargeurGauche - 12f, HauteurPhoto);
            cadrePhoto.gameObject.AddComponent<RectMask2D>();
            var decor = new GameObject("Decor", typeof(RectTransform)).AddComponent<RawImage>();
            decor.transform.SetParent(cadrePhoto, false);
            decor.texture = PortraitBete.Decor();
            decor.uvRect = new Rect(0.12f, 0.08f, 0.76f, 0.92f);
            decor.raycastTarget = false;
            FabriqueUI.Etirer(decor.rectTransform);
            photo = new GameObject("Bete", typeof(RectTransform)).AddComponent<RawImage>();
            photo.transform.SetParent(cadrePhoto, false);
            photo.raycastTarget = false;
            float hp = HauteurPhoto + 10f, lp = hp * PortraitBete.LargeurPhoto / PortraitBete.HauteurPhoto;
            Case(photo.rectTransform, (LargeurGauche - 12f - lp) / 2f, -4f, lp, hp);
            photo.enabled = false;
            portrait = new PortraitBete(photo);
            // pas de voile (Benjamin, 2026-11-10 : « enlève cet effet blanc de fumée ») : la photo nette, un fin filet autour
            FabriqueUI.Etirer(StyleRanch.Filet(cadrePhoto, "Filet", Trait, 2f).rectTransform);

            // le tampon du verdict, de travers sur le coin de la photo (Benjamin, 2026-11-10) : il se pose d'un coup à chaque bête choisie
            tampon = FabriqueUI.Rect("Tampon", c);
            tampon.anchorMin = tampon.anchorMax = new Vector2(0f, 1f);
            tampon.pivot = new Vector2(0.5f, 0.5f);
            tampon.anchoredPosition = new Vector2(LargeurGauche - 118f, -200f);
            tampon.sizeDelta = new Vector2(210f, 64f);
            tampon.localRotation = Quaternion.Euler(0f, 0f, 9f);
            groupeTampon = tampon.gameObject.AddComponent<CanvasGroup>();
            // posé sur une étiquette de papier crème (Benjamin : « pas visible » sur l'herbe de la photo), avec sa petite ombre
            var ombreEtiquette = StyleRanch.Arrondi(tampon, "Ombre", new Color(0f, 0f, 0f, 0.28f), 3f);
            Case(ombreEtiquette.rectTransform, 1f, 4f, 208f, 62f);
            var etiquette = StyleRanch.Surface(tampon, "Etiquette", TexturesCommerce.Papier(210f, 64f, 6f, Carte1, Carte2, Filet));
            FabriqueUI.Etirer(etiquette.rectTransform);
            cadreTampon = StyleRanch.Surface(tampon, "Cadre", TexturesCommerce.Tampon(210f, 64f));
            FabriqueUI.Etirer(cadreTampon.rectTransform);
            texteTampon = Ecrire(tampon, "", 27, VertOk, StyleRanch.Titre, TextAlignmentOptions.Center);
            texteTampon.characterSpacing = 4f;
            FabriqueUI.Etirer(texteTampon.rectTransform);

            nom = Ecrire(c, "", 34, Encre, StyleRanch.Titre, TextAlignmentOptions.MidlineLeft);
            Case(nom.rectTransform, 24f, 214f, LargeurGauche - 48f, 40f);
            nom.enableAutoSizing = true;
            nom.fontSizeMin = 20f;
            nom.fontSizeMax = 34f;
            description = Ecrire(c, "", 20, Brun, StyleRanch.Moyenne, TextAlignmentOptions.MidlineLeft);
            Case(description.rectTransform, 25f, 254f, LargeurGauche - 48f, 24f);
            // pas de nom sur la photo (Benjamin, 2026-11-10 : « ça sert à rien », la liste le dit) : seul le tampon reste
            nom.gameObject.SetActive(false);
            description.gameObject.SetActive(false);

            var titreListe = Ecrire(c, "TES BÊTES", 16, Brun, StyleRanch.Grasse, TextAlignmentOptions.MidlineLeft);
            titreListe.characterSpacing = 6f;
            Case(titreListe.rectTransform, 24f, 290f, 200f, 22f);
            Case(FabriqueUI.Panneau(c, "Trait", Trait).rectTransform, 24f, 316f, LargeurGauche - 48f, 1.5f);

            var zone = FabriqueUI.Rect("Tes betes", c);
            Case(zone, 12f, 322f, LargeurGauche - 24f, HauteurGauche - 322f - 12f);
            var defile = zone.gameObject.AddComponent<ScrollRect>();
            defile.horizontal = false;
            defile.movementType = ScrollRect.MovementType.Clamped;
            defile.scrollSensitivity = 40f;
            var vue = FabriqueUI.Rect("Vue", zone);
            FabriqueUI.Etirer(vue);
            vue.offsetMax = new Vector2(-LargeurBarre - 4f, 0f);   // la place de la barre, à droite
            vue.gameObject.AddComponent<RectMask2D>();
            vue.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            vueBetes = vue;
            liste = FabriqueUI.Rect("Contenu", vue);
            liste.anchorMin = new Vector2(0f, 1f); liste.anchorMax = new Vector2(1f, 1f); liste.pivot = new Vector2(0.5f, 1f);
            liste.anchoredPosition = Vector2.zero;
            liste.sizeDelta = Vector2.zero;
            defile.viewport = vue;
            defile.content = liste;

            // la barre de défilement, à droite des bêtes (Benjamin, 2026-11-10 : « pour voir qu'on peut monter et descendre ») : un rail fin,
            // une poignée brune qu'on attrape à la souris ; elle n'apparaît que s'il y a plus de bêtes que de place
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

        const float LargeurBarre = 8f;

        const float HauteurLigne = 48f;

        // La fenêtre de la liste qui défile (son RectMask2D) : une ligne défilée hors du cadre n'est ni survolée ni cliquable.
        RectTransform vueBetes;

        bool SurLigne(RectTransform ligne) => SousLaSouris(vueBetes) && SousLaSouris(ligne);

        // Vrai si la liste a été refaite (ses textes sont alors à réécrire).
        bool RemplirListe(List<Bovin> betes)
        {
            bool memes = betes.Count == lignes.Count;
            for (int i = 0; memes && i < betes.Count; i++) memes = lignes[i].bete == betes[i];
            if (memes) return false;
            foreach (var l in lignes) if (l.rect) Destroy(l.rect.gameObject);
            lignes.Clear();
            float largeur = LargeurGauche - 24f - LargeurBarre - 4f;   // la barre de défilement à côté
            for (int i = 0; i < betes.Count; i++)
            {
                var l = new Ligne { bete = betes[i] };
                l.rect = FabriqueUI.Rect("Ligne", liste);
                Case(l.rect, 0f, i * (HauteurLigne + 4f), largeur, HauteurLigne);
                StyleRanch.Centrer(l.rect);
                l.fond = StyleRanch.Arrondi(l.rect, "Fond", new Color(Brun.r, Brun.g, Brun.b, 0f), 3f);
                FabriqueUI.Etirer(l.fond.rectTransform);
                l.accent = FabriqueUI.Panneau(l.rect, "Accent", OrPalier);
                Case(l.accent.rectTransform, 0f, 8f, 3f, HauteurLigne - 16f);
                Centre(Icone(l.rect, IconesBoucher.Bovin(), Brun), 30f, HauteurLigne / 2f, 24f);
                l.nom = Ecrire(l.rect, "", 22, Encre, StyleRanch.Grasse, TextAlignmentOptions.MidlineLeft);
                Case(l.nom.rectTransform, 54f, 0f, 190f, HauteurLigne);
                l.pastille = StyleRanch.Arrondi(l.rect, "Verdict", VertOk, 1.5f);
                Case(l.pastille.rectTransform, largeur - 12f - 108f, 11f, 108f, 26f);
                l.verdict = Ecrire(l.pastille.rectTransform, "", 16, Color.white, StyleRanch.Grasse, TextAlignmentOptions.Center);
                Case(l.verdict.rectTransform, 0f, 0f, 108f, 26f);
                lignes.Add(l);
            }
            liste.sizeDelta = new Vector2(0f, betes.Count * (HauteurLigne + 4f));
            return true;
        }

        // ───── à droite : le tableau, « Vendre » ─────

        void ConstruireDroite()
        {
            tableau = FabriqueUI.Rect("Tableau", cadre);
            Case(tableau, XDroite, YHaut, LargeurDroite, 480f);

            zoneVendre = FabriqueUI.Rect("Vendre", cadre);
            Case(zoneVendre, XDroite, YHaut + HauteurGauche - 76f, LargeurDroite, 76f);
            StyleRanch.Centrer(zoneVendre);
            // le bouton de vente : vert, avec une pièce « € » (Benjamin, 2026-11-10 : « qu'on comprenne vraiment que c'est vendre », puis « vert »)
            fondVendre = StyleRanch.Surface(zoneVendre, "Fond", TexturesCommerce.Vert(LargeurDroite, 76f, 9f));
            FabriqueUI.Etirer(fondVendre.rectTransform);
            iconeVendre = Icone(zoneVendre, TexturesCommerce.Piece(), Color.white);
            Centre(iconeVendre, 50f, 38f, 50f);
            euroVendre = Ecrire(iconeVendre.rectTransform, "€", 28, new Color(0.45f, 0.29f, 0.09f), StyleRanch.Grasse, TextAlignmentOptions.Center);
            FabriqueUI.Etirer(euroVendre.rectTransform);
            libelleVendre = Ecrire(zoneVendre, "", 30, Color.white, StyleRanch.Grasse, TextAlignmentOptions.MidlineLeft);
            Case(libelleVendre.rectTransform, 92f, 0f, 460f, 76f);
            Case(FabriqueUI.Panneau(zoneVendre, "Separation", new Color(1f, 1f, 1f, 0.35f)).rectTransform, LargeurDroite - 200f, 18f, 1.5f, 40f);
            prixVendre = Ecrire(zoneVendre, "", 32, Color.white, StyleRanch.Grasse, TextAlignmentOptions.Center);
            Case(prixVendre.rectTransform, LargeurDroite - 196f, 0f, 180f, 76f);
        }

        // critère | Ta bête | palier 1 | palier 2…  (4 lignes de critères, puis le prix) ; refait à chaque ouverture.
        void ConstruireTableau()
        {
            prochainTexte = 0f;   // le tableau neuf est vide : ses textes sont à écrire tout de suite
            foreach (Transform t in tableau) Destroy(t.gameObject);
            valeursBete.Clear();
            cases.Clear();
            prixPaliers.Clear();
            var paliers = boucher.LesPaliers;
            const float colCritere = 210f, colBete = 150f, entete = 46f, hLigne = 56f, pas = 62f;
            float colPalier = (LargeurDroite - colCritere - colBete) / Mathf.Max(1, paliers.Length);

            // l'en-tête : « Ta bête », puis chaque palier, souligné de sa couleur
            var titreBete = Ecrire(tableau, "TA BÊTE", 16, Brun, StyleRanch.Grasse, TextAlignmentOptions.Center);
            titreBete.characterSpacing = 6f;
            Case(titreBete.rectTransform, colCritere, 0f, colBete, entete);
            for (int j = 0; j < paliers.Length; j++)
            {
                float x = colCritere + colBete + j * colPalier;
                bool dernier = j == paliers.Length - 1;
                Centre(Icone(tableau, j == 0 ? IconesBoucher.Medaille() : IconesBoucher.Couronne(), dernier ? OrPalier : VertOk), x + colPalier / 2f - 66f, entete / 2f, 22f);
                Case(Reduire(Ecrire(tableau, paliers[j].nom, 26, Encre, StyleRanch.Titre, TextAlignmentOptions.MidlineLeft), 14f).rectTransform, x + colPalier / 2f - 50f, 0f, colPalier / 2f + 40f, entete);
                Case(FabriqueUI.Panneau(tableau, "Souligne", dernier ? OrPalier : VertOk).rectTransform, x + 12f, entete - 3f, colPalier - 24f, 2.5f);
            }

            var icones = new Sprite[] { IconesBoucher.Coeur(), IconesBoucher.Poids(), IconesBoucher.Calendrier(), IconesBoucher.Etoile() };
            var libelles = new[] { "Santé", "Poids", "Âge", "Qualité" };
            for (int k = 0; k < 5; k++)
            {
                bool prix = k == 4;
                float y = entete + 12f + k * pas + (prix ? 14f : 0f);
                var ligne = FabriqueUI.Rect(prix ? "Prix" : libelles[k], tableau);
                Case(ligne, 0f, y, LargeurDroite, hLigne);
                if (k % 2 == 0 && !prix) FabriqueUI.Etirer(StyleRanch.Arrondi(ligne, "Rayure", Rayure, 3f).rectTransform);
                if (prix) Case(FabriqueUI.Panneau(tableau, "Trait", Trait).rectTransform, 0f, y - 10f, LargeurDroite, 1.5f);
                Centre(Icone(ligne, prix ? IconesBoucher.Steak() : icones[k], Brun), 26f, hLigne / 2f, 24f);
                Case(Ecrire(ligne, prix ? "Prix" : libelles[k], 24, Encre, StyleRanch.Grasse, TextAlignmentOptions.MidlineLeft).rectTransform, 52f, 0f, colCritere - 52f, hLigne);
                if (!prix)
                {
                    var valeur = Ecrire(ligne, "", 25, Encre, StyleRanch.Grasse, TextAlignmentOptions.Center);
                    Case(valeur.rectTransform, colCritere, 0f, colBete, hLigne);
                    valeursBete.Add(valeur);
                }
                var rang = new (Image, Image, TMP_Text)[paliers.Length];
                for (int j = 0; j < paliers.Length; j++)
                {
                    float x = colCritere + colBete + j * colPalier;
                    var fond = StyleRanch.Arrondi(ligne, "Case", PastilleVerte, 2f);
                    Case(fond.rectTransform, x + 10f, 7f, colPalier - 20f, hLigne - 14f);
                    if (prix)
                    {
                        // un prix se clique (s'il est atteint) : la vente se fait à ce palier (Benjamin, 2026-11-10 : « qu'il puisse choisir »)
                        StyleRanch.Centrer(fond.rectTransform);
                        var bord = StyleRanch.Filet(fond.rectTransform, "Bord", Trait, 2f);
                        FabriqueUI.Etirer(bord.rectTransform);
                        var texte = Reduire(Ecrire(fond.rectTransform, "", 26, Encre, StyleRanch.Grasse, TextAlignmentOptions.Center), 16f);
                        Case(texte.rectTransform, 0f, 0f, colPalier - 20f, hLigne - 14f);
                        prixPaliers.Add((fond, bord, texte));
                        continue;
                    }
                    var marque = Icone(fond.rectTransform, IconesBoucher.Coche(), VertOk);
                    Centre(marque, 22f, (hLigne - 14f) / 2f, 20f);
                    var t = Reduire(Ecrire(fond.rectTransform, "", 23, Encre, StyleRanch.Grasse, TextAlignmentOptions.MidlineLeft), 14f);
                    Case(t.rectTransform, 42f, 0f, colPalier - 20f - 48f, hLigne - 14f);
                    rang[j] = (fond, marque, t);
                }
                if (!prix) cases.Add(rang);
            }
        }

        // ───── chaque image ─────

        // Les textes dérivés de la bête sont réécrits au plus tous les IntervalleTextes (ou plus tôt si ce qu'ils disent change).
        const float IntervalleTextes = 0.25f;
        float prochainTexte;
        Bovin choisieAffichee;
        int palierAffiche = -2;
        CodeLangue langueAffichee;
        bool prendAffiche;
        int venduAffiche = -2, atteintsAffiches = -1;

        protected override bool Rafraichir()
        {
            if (!boucher || (!Mains && !apercu) || (essai == null && horaires && !horaires.Ouvert)) return false;
            Animer();
            var betes = Betes();
            if (betes.Count == 0) return fermerA > 0f && Time.unscaledTime < fermerA;   // la dernière vendue : l'animation finit, puis il se ferme
            Apparaitre();
            // une commande de bêtes acceptée ou finie pendant que le menu est ouvert : sa colonne arrive ou s'en va
            if (boucher.LesPaliers.Length != prixPaliers.Count) ConstruireTableau();
            if (!choisie || !betes.Contains(choisie)) choisie = betes[0];
            bool listeRefaite = RemplirListe(betes);
            survolImage = -1;
            var reglages = boucher.Reglages;
            var bete = choisie;
            bool prend = boucher.RefusPour(bete) == null;

            // Les textes tirés de la bête (verdicts, exigences, prix) se réécrivent au plus 4 fois par seconde, et tout de suite quand la
            // bête choisie, le palier choisi, la langue, la liste ou « il en veut / n'en veut pas » changent ; le survol reste à chaque image.
            // Un seuil franchi (palier de vente, paliers atteints) réécrit aussi tout de suite : les coches suivent le prix sans décalage.
            var paliers = boucher.LesPaliers;
            int vendu = PalierDeVente(bete);
            int atteints = 0;
            for (int j = 0; j < paliers.Length && j < 31; j++)
                if (boucher.PalierAtteint(bete, paliers[j])) atteints |= 1 << j;
            var langue = Langue.Actuelle;
            bool texteSale = listeRefaite || Time.unscaledTime >= prochainTexte || bete != choisieAffichee || palierChoisi != palierAffiche
                || langue != langueAffichee || prend != prendAffiche || vendu != venduAffiche || atteints != atteintsAffiches;
            if (texteSale)
            {
                prochainTexte = Time.unscaledTime + IntervalleTextes;
                choisieAffichee = bete;
                palierAffiche = palierChoisi;
                langueAffichee = langue;
                prendAffiche = prend;
                venduAffiche = vendu;
                atteintsAffiches = atteints;
            }

            for (int i = 0; i < lignes.Count; i++)
            {
                var l = lignes[i];
                if (!l.bete) continue;
                if (texteSale)
                {
                    var (texteVerdict, couleur, _) = Verdict(l.bete);
                    l.nom.text = NomDe(l.bete);
                    l.verdict.text = texteVerdict;
                    l.pastille.color = couleur;
                }
                bool estChoisie = l.bete == choisie, dessus = !estChoisie && SurLigne(l.rect);
                if (dessus) survolImage = i;
                StyleRanch.Approcher(l.fond, new Color(Brun.r, Brun.g, Brun.b, estChoisie ? 0.11f : dessus ? 0.055f : 0f));
                StyleRanch.Grossir(l.rect, dessus, GrossiLigne);
                l.accent.enabled = estChoisie;
                l.nom.color = Encre;
            }

            if (texteSale)
            {
                boutique.text = Langue.T(boucher.Titre).ToUpperInvariant();
                titreBoutique.text = Langue.T(boucher.NomBoutique);
            }
            Tamponner(bete);
            if (texteSale)
            {
                nom.text = NomDe(bete);
                description.text = string.IsNullOrEmpty(bete.Nom) ? "" : TypeDe(bete);
                valeursBete[0].text = $"{bete.Sante:0} / 100";
                valeursBete[1].text = $"{bete.Poids:0} kg";
                valeursBete[2].text = $"{bete.AgeMois:0} {Langue.T("mois")}";
                valeursBete[3].text = reglages ? Majuscule(Langue.T(reglages.QualiteElevage(bete))) : $"{bete.Qualite:0}";
            }

            for (int j = 0; j < paliers.Length && j < prixPaliers.Count; j++)
            {
                var p = paliers[j];
                if (texteSale)
                {
                    // ce qu'il demande (le boucher : ses seuils ; l'abattoir : « Tout poids »…), dit par l'acheteur
                    Remplir(cases[0][j], Langue.T(boucher.TexteExigence(0, p)), boucher.SanteRemplie(bete, p));
                    Remplir(cases[1][j], Langue.T(boucher.TexteExigence(1, p)), boucher.PoidsRempli(bete, p));
                    Remplir(cases[2][j], Langue.T(boucher.TexteExigence(2, p)), boucher.AgeRempli(bete, p));
                    Remplir(cases[3][j], Majuscule(Langue.T(boucher.TexteExigence(3, p))), boucher.QualiteRemplie(bete, p));
                }
                // le palier de la vente : plein ; un autre palier atteint : clair, cliquable ; pas atteint : juste un filet
                var (fond, bord, texte) = prixPaliers[j];
                Color sienne = j == paliers.Length - 1 ? OrPalier : VertOk;
                bool cePalier = j == vendu, possible = boucher.PalierAtteint(bete, p);
                bool dessus = possible && !cePalier && !ConfirmationOuverte && SousLaSouris(fond.rectTransform);
                if (dessus) survolImage = 3000 + j;
                StyleRanch.Approcher(fond, cePalier ? sienne : possible ? new Color(sienne.r, sienne.g, sienne.b, dessus ? 0.3f : 0.16f) : new Color(1f, 1f, 1f, 0f));
                StyleRanch.Grossir(fond.rectTransform, dessus, GrossiBouton);
                bord.enabled = !cePalier;
                bord.color = possible ? new Color(sienne.r, sienne.g, sienne.b, 0.7f) : Trait;
                texte.color = cePalier ? Color.white : possible ? Color.Lerp(sienne, Encre, 0.35f) : new Color(Brun.r, Brun.g, Brun.b, 0.6f);
                if (texteSale) texte.text = Prix(boucher.PrixAuPalier(bete, p));
            }

            bool surVendre = SousLaSouris(zoneVendre);
            if (surVendre && prend) survolImage = SurvolVendre;
            // doré, un peu plus vif sous la souris ; grisé (et sans sa pièce) s'il n'en veut pas
            StyleRanch.Approcher(fondVendre, !prend ? new Color(0.6f, 0.58f, 0.55f, 0.7f) : surVendre ? Color.white : new Color(0.92f, 0.92f, 0.92f));
            StyleRanch.Grossir(zoneVendre, surVendre && prend, GrossiBouton);
            iconeVendre.enabled = prend;
            euroVendre.enabled = prend;
            libelleVendre.color = prend ? Color.white : new Color(1f, 1f, 1f, 0.75f);
            prixVendre.color = libelleVendre.color;
            if (texteSale)
            {
                libelleVendre.text = Langue.T(prend ? boucher.BoutonVendre : "Il n'en veut pas");
                prixVendre.text = prend ? Prix(PrixDeVente(bete)) : "—";
            }

            if (ConfirmationOuverte)
            {
                // la question par-dessus : seuls Oui et Non répondent
                survolImage = -1;
                SuivreConfirmation();
                SignalerSurvol(survolImage);
                return true;
            }
            SignalerSurvol(survolImage);
            if (Cliquer(prend)) return true;   // une autre bête choisie, ou la question posée : la suite à l'image prochaine
            // la photo de la bête
            var camera = apercu ? cameraApercu : Mains.CameraJoueur ? Mains.CameraJoueur.GetComponent<Camera>() : null;
            portrait.Montrer(bete, camera);
            portrait.Suivre();
            return true;
        }

        // Le tampon : la couleur et le mot du verdict ; il se pose d'un coup (trop grand, puis à sa taille) quand on change de bête.
        void Tamponner(Bovin bete)
        {
            if (bete != tamponPour)
            {
                tamponPour = bete;
                tamponDebut = Time.unscaledTime;
                var (texte, couleur, _) = Verdict(bete);
                if (couleur == Gris) couleur = RougeNon;   // refusée : à l'encre rouge
                texteTampon.text = texte.ToUpper();
                texteTampon.color = new Color(couleur.r, couleur.g, couleur.b, 0.88f);
                cadreTampon.color = new Color(couleur.r, couleur.g, couleur.b, 0.88f);
            }
            float t = Time.unscaledTime - tamponDebut - 0.05f;
            float echelle = t < 0.14f ? Mathf.Lerp(1.9f, 0.94f, Mathf.Clamp01(t / 0.14f)) : Mathf.Lerp(0.94f, 1f, Mathf.Clamp01((t - 0.14f) / 0.1f));
            tampon.localScale = Vector3.one * echelle;
            groupeTampon.alpha = Mathf.Clamp01(t / 0.08f);
        }

        // ───── le palier de la vente : le plus haut atteint, ou celui que le joueur a cliqué (s'il l'atteint) ─────

        int palierChoisi = -1;

        int PalierDeVente(Bovin bete)
        {
            var paliers = boucher.LesPaliers;
            if (!bete) return -1;
            if (palierChoisi >= 0 && palierChoisi < paliers.Length && boucher.PalierAtteint(bete, paliers[palierChoisi])) return palierChoisi;
            int plusHaut = -1;
            for (int j = 0; j < paliers.Length; j++) if (boucher.PalierAtteint(bete, paliers[j])) plusHaut = j;
            return plusHaut;
        }

        int PrixDeVente(Bovin bete)
        {
            if (boucher.PrixEstImpose(bete)) return boucher.Prix(bete);
            int j = PalierDeVente(bete);
            return j >= 0 ? boucher.PrixAuPalier(bete, boucher.LesPaliers[j]) : 0;
        }

        // Vrai si la bête choisie a changé ou a été vendue.
        bool Cliquer(bool prend)
        {
            var souris = UnityEngine.InputSystem.Mouse.current;
            if (souris == null || !souris.leftButton.wasPressedThisFrame || Time.unscaledTime - apparition < 0.1f) return false;
            foreach (var l in lignes)
            {
                if (!l.bete || !SurLigne(l.rect)) continue;
                if (l.bete == choisie) return false;
                SonsInterface.Sons.commun.clic.Jouer();
                choisie = l.bete;
                palierChoisi = -1;
                return true;
            }
            // un prix de palier : la vente se fera à ce palier (s'il est atteint)
            var paliers = boucher.LesPaliers;
            for (int j = 0; j < prixPaliers.Count && j < paliers.Length; j++)
            {
                if (!SousLaSouris(prixPaliers[j].fond.rectTransform)) continue;
                if (!choisie || !boucher.PalierAtteint(choisie, paliers[j]) || boucher.PrixEstImpose(choisie)) { SonsInterface.Sons.commun.refus.Jouer(); return false; }
                if (j != PalierDeVente(choisie)) SonsInterface.Sons.commun.clic.Jouer();
                palierChoisi = j;
                return false;
            }
            if (!SousLaSouris(zoneVendre)) return false;
            if (!prend) { SonsInterface.Sons.commun.refus.Jouer(); return false; }
            SonsInterface.Sons.commun.clic.Jouer();
            OuvrirConfirmation(choisie);   // d'abord la question : « Vendre … ? » Oui / Non
            return true;
        }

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

        // La taille à l'écran (85 % au plus) et l'apparition : un fondu, le cadre qui grossit un peu jusqu'à sa place.
        void Apparaitre()
        {
            var ecran = Panneau.rect.size;
            if (ecran.x <= 0f || ecran.y <= 0f) return;
            float s = Mathf.Min(1f, ecran.x * PartEcran / L, ecran.y * PartEcran / H);
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime - apparition) / DureeApparition));
            cadre.localScale = Vector3.one * s * Mathf.Lerp(0.96f, 1f, t);
            groupe.alpha = t;
        }

        (string texte, Color couleur, int prix) Verdict(Bovin bete)
        {
            var paliers = boucher.LesPaliers;
            if (boucher.PrixEstImpose(bete)) return (Langue.T("Prix proposé"), VertOk, boucher.Prix(bete));
            int atteint = -1;
            for (int j = 0; j < paliers.Length; j++) if (boucher.PalierAtteint(bete, paliers[j])) atteint = j;
            if (atteint < 0) return (Langue.T("Refusée"), Gris, 0);
            return (Langue.T(paliers[atteint].nom), atteint == paliers.Length - 1 ? OrPalier : VertOk, boucher.Prix(bete));
        }

        static string NomDe(Bovin bete) => string.IsNullOrEmpty(bete.Nom) ? TypeDe(bete) : bete.Nom;

        // Ce qu'elle est, simplement (pas la description de sa fiche, qui parle aussi de pâturage, de gestation…).
        static string TypeDe(Bovin bete) => Langue.T(!bete.EstAdulte
            ? (bete.SexeBete == Bovin.Sexe.Taureau ? "Veau mâle" : "Veau femelle")
            : bete.SexeBete == Bovin.Sexe.Taureau ? "Taureau" : "Vache");

        static void Remplir((Image fond, Image marque, TMP_Text texte) caseTableau, string texte, bool remplie)
        {
            caseTableau.fond.color = remplie ? PastilleVerte : PastilleRouge;
            caseTableau.marque.sprite = remplie ? IconesBoucher.Coche() : IconesBoucher.Croix();
            caseTableau.marque.color = remplie ? VertOk : RougeNon;
            caseTableau.texte.text = texte;
        }

        static string Majuscule(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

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

        void Vendre()
        {
            if (!boucher || !choisie || boucher.RefusPour(choisie) != null) return;
            var bete = choisie;
            boucher.Vendre(bete);
            essai?.Remove(bete);
            choisie = null;
            if (Betes().Count == 0) Fermer();
        }

        protected override void Fermer()
        {
            SonsInterface.Sons.pancartes.raccrochage.Jouer();
            FermerConfirmation();
            foreach (var e in eclats) if (e.graphique) Destroy(e.graphique.gameObject);
            eclats.Clear();
            fermerA = -1f;
            portrait?.Oublier();
            tamponPour = null;
            foreach (var l in lignes) if (l.rect) Destroy(l.rect.gameObject);
            lignes.Clear();
            if (essai != null)
            {
                foreach (var b in essai) if (b) Destroy(b.gameObject);
                essai = null;
            }
            base.Fermer();
        }

        // Le menu détruit (scène changée, fin du Play) : la photo rend sa texture de prise, sa caméra et ses photos.
        void OnDestroy() => portrait?.Detruire();

        // ───── placement ─────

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

        // Un texte de case qui rapetisse s'il ne tient pas (jusqu'à `mini`) : avec une colonne « Commande » de plus, les cases sont étroites.
        static TMP_Text Reduire(TMP_Text t, float mini)
        {
            t.fontSizeMax = t.fontSize;
            t.fontSizeMin = mini;
            t.enableAutoSizing = true;
            return t;
        }

        static TMP_Text Ecrire(Transform parent, string texte, int taille, Color couleur, TMP_FontAsset police, TextAlignmentOptions alignement) =>
            FabriqueUI.Ligne(parent, texte, taille, couleur, police, alignement);
    }
}
