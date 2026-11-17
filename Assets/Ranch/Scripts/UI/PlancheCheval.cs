using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // La fiche d'un cheval écrite sur la pancarte tenue en main (voir FichePancarte, FicheCheval) : ses soins en petites jauges, sa fatigue, puis la section ÉDUCATION,
    // avec ses onglets (Compétition, et plus tard Particulier et Centre équestre) et, pour l'onglet ouvert, le niveau de chaque compétition, une ligne chacune.
    // La souris est libre : une ligne qui a son mini-jeu se survole et se clique pour lancer sa séance (ou l'abandonner) ; ce qui n'existe pas encore est grisé.
    // [E] ou Échap raccroche la pancarte.
    // La lecture (planche qui se lève et flotte, caméra en plongée, interface cachée) est la même que pour toutes les pancartes : voir Pancarte et FichePancarte.
    // Ici, seulement la fiche et la souris libre.
    // Depuis le 2026-11-05 (Benjamin : à l'horizontale, comme son image), elle flotte devant la caméra, feuille de papier sur planchette, la caméra plongée comme pour toute pancarte, et la planche 3D s'efface : seul le choix du cheval reste écrit dessus.
    // Les lignes sont testées à la souris par leur place à l'écran, sans EventSystem.
    // Son style (Benjamin, 2026-11-05) vient de StyleRanch : à gauche, la carte du cheval (sa photo dans un décor, PortraitCheval, et ses jauges) ; à droite, les cartes de spécialisation et les compétences en boutons.
    // Tard dans l'image : la photo du cheval pose ses os après l'Animator et les gestes calculés (LateUpdate).
    [DefaultExecutionOrder(1000)]
    public class PlancheCheval : MonoBehaviour
    {
        // Le choix du cheval, lui, reste écrit sur la planche.
        const float Largeur = 300f;
        static readonly Color Encre = StyleRanch.Encre;
        static readonly Color EncreClaire = new Color(Encre.r, Encre.g, Encre.b, 0.55f);
        static readonly Color EncreDescription = Encre;
        static readonly Color CremeSurBrun = StyleRanch.Creme;
        static readonly Color Orange = new Color(0.9f, 0.55f, 0.15f);
        static readonly Color Rouge = new Color(0.8f, 0.2f, 0.12f);
        static readonly Color Alerte = new Color(0.65f, 0.25f, 0.05f);
        static readonly string[] NomsJauges = { "Soif", "Faim", "Santé", "Propreté", "Fatigue" };
        static readonly string[] IconesJauges = { "Icone_Soif", "Icone_Faim", "Icone_Sante", "Icone_Proprete", "Icone_Fatigue" };
        const int JaugeFatigue = 4;
        static readonly string[] NomsOnglets = { "Compétition", "Particulier", "Centre équestre" };
        static readonly string[] CartesOnglets = { "Carte_Competition", "Carte_Particulier", "Carte_CentreEquestre" };
        static readonly string[] IconesOnglets = { "Icone_Trophee", "Icone_Chapeau", "Icone_Barriere" };
        // Comme sur sa référence : l'ouverte est la plus sombre.
        static readonly Color CarteOuverte = new Color(0.66f, 0.52f, 0.43f);
        // Un contour léger (Benjamin : le tout blanc était trop fort).
        static readonly Color ContourCarteOuverte = new Color(1f, 0.98f, 0.93f, 0.7f), ContourCarte = new Color(1f, 0.98f, 0.93f, 0.35f);
        // L'hexagone de chaque compétence, dans l'ordre des lignes.
        static readonly string[] Hexagones = { "Hex_Saut", "Hex_ArretGlisse", "Hex_Sprint", "Hex_Desensibilisation", "Hex_Corde", "Hex_Troupeau" };
        // Les onglets qui s'ouvrent (les autres arrivent plus tard).
        const int OngletCompetition = 0, OngletParticulier = 1;
        static bool OngletOuvrable(int i) => i == OngletCompetition || i == OngletParticulier;
        int ongletOuvert = OngletCompetition;
        readonly Image[] fondsOnglets = new Image[3], cadresOnglets = new Image[3], pastilles = new Image[3];
        readonly TMP_Text[] nomsOnglets = new TMP_Text[3];
        RectTransform contenuCompetition, contenuParticulier;
        const int NombreCompetences = 3;
        // Trois lignes de plus, dans l'onglet Particulier : la désensibilisation, tenir la corde, diriger le troupeau.
        const int LigneDesensibilisation = NombreCompetences, LigneCorde = NombreCompetences + 1, LigneTroupeau = NombreCompetences + 2, NombreLignes = NombreCompetences + 3;

        RectTransform racine;
        VolPancarte vol;
        TMP_Text titre, identite, message;
        Image sexe;
        readonly TMP_Text[] valeurs = new TMP_Text[NomsJauges.Length];
        readonly Image[] remplissages = new Image[NomsJauges.Length];
        PortraitCheval portrait;
        RawImage vuePortrait;
        float hauteurPanneau;
        readonly RectTransform[] lignes = new RectTransform[NombreLignes];
        readonly Image[] fonds = new Image[NombreLignes];
        readonly TMP_Text[] noms = new TMP_Text[NombreLignes], pourcents = new TMP_Text[NombreLignes];
        readonly Image[] niveaux = new Image[NombreLignes];
        readonly TMP_Text[] degres = new TMP_Text[NombreLignes];
        // À quoi sert la compétence, en une phrase (demandé par Benjamin, 2026-11-05 : ce qu'elle apporte, jamais une touche).
        readonly TMP_Text[] descriptions = new TMP_Text[NombreLignes];
        // Une compétence maîtrisée : sa coche, et elle ne se clique plus.
        readonly Image[] coches = new Image[NombreLignes];
        readonly bool[] finies = new bool[NombreLignes];
        static readonly Color MaitriseeFond = new Color(0.86f, 0.96f, 0.74f);
        // De combien grossit ce qu'on survole : légèrement.
        const float GrossiLigne = 1.015f, GrossiCarte = 1.04f, GrossiBouton = 1.05f;

        // Ce qui est sous la souris (une ligne, 100 + une carte, 200 + Oui ou Non, 300 + un nom) : son survol sonne une fois, à l'arrivée.
        int survolImage = -1, survolAvant = -1;

        void SignalerSurvol(int dessus)
        {
            if (dessus >= 0 && dessus != survolAvant) SonsInterface.Sons.commun.survol.Jouer();
            survolAvant = dessus;
        }

        // La question avant de changer de spécialisation : par-dessus la fiche, Oui / Non à la souris.
        RectTransform confirmation;
        TMP_Text texteConfirmation;
        Image fondOui, fondNon;
        System.Action siOui;
        bool QuestionOuverte => confirmation && confirmation.gameObject.activeSelf;

        Cheval cheval;
        BoxCheval box;
        IEnclos rond;
        Pancarte fiche;
        Mains mains;
        Camera camera;
        float finMessage;
        int frameOuverture;

        // Le choix du cheval (pancarte du rond, plusieurs chevaux dedans) : leurs noms, une ligne chacun, qui se cliquent.
        const int ChoixMax = 8;
        RectTransform choix;
        readonly RectTransform[] lignesChoix = new RectTransform[ChoixMax];
        readonly Image[] fondsChoix = new Image[ChoixMax];
        readonly TMP_Text[] nomsChoix = new TMP_Text[ChoixMax];
        readonly System.Collections.Generic.List<Cheval> aChoisir = new System.Collections.Generic.List<Cheval>();
        TMP_Text texteSource;

        bool ChoixOuvert => choix && choix.gameObject.activeSelf;
        public bool EstOuverte => (racine && racine.gameObject.activeSelf && !vol.Rentre) || ChoixOuvert;

        // La pancarte du rond : un seul cheval dedans, sa fiche tout de suite ; plusieurs, d'abord le choix (leurs noms).
        public void MontrerRond(System.Collections.Generic.List<Cheval> chevaux, IEnclos leRond, Pancarte pancarte, TMP_Text texte)
        {
            if (chevaux.Count == 1)
            {
                Montrer(chevaux[0], null, pancarte, texte, leRond);
                return;
            }
            if (!choix) ConstruireChoix(texte);
            texteSource = texte;
            rond = leRond;
            box = null;
            fiche = pancarte;
            cheval = null;
            if (!mains) mains = FindAnyObjectByType<Mains>();
            camera = mains && mains.CameraJoueur ? mains.CameraJoueur.GetComponent<Camera>() : Camera.main;
            aChoisir.Clear();
            aChoisir.AddRange(chevaux);
            texte.gameObject.SetActive(false);
            if (racine) racine.gameObject.SetActive(false);
            choix.gameObject.SetActive(true);
            for (int i = 0; i < ChoixMax; i++)
            {
                bool la = i < aChoisir.Count;
                lignesChoix[i].gameObject.SetActive(la);
                if (la) nomsChoix[i].text = Langue.T(string.IsNullOrEmpty(aChoisir[i].Nom) ? $"Cheval {i + 1}" : aChoisir[i].Nom);
            }
            frameOuverture = Time.frameCount;
            Souris(true);
        }

        void ConstruireChoix(TMP_Text texte)
        {
            var haut = new Vector2(0.5f, 1f);
            var gauche = new Vector2(0f, 1f);
            choix = FabriqueUI.Rect("ChoixCheval", texte.transform.parent);
            FabriqueUI.Etirer(choix);
            Ecrire("Titre", choix, haut, new Vector2(0f, -8f), new Vector2(284f, 30f), 24, TextAnchor.UpperCenter, Encre, true).text = Langue.T("Chevaux");
            var trait = FabriqueUI.Panneau(choix, "Soulignement", EncreClaire);
            FabriqueUI.Placer(trait.rectTransform, haut, new Vector2(0f, -42f), new Vector2(272f, 2f));
            for (int i = 0; i < ChoixMax; i++)
            {
                var fond = FabriqueUI.Panneau(choix, $"Cheval{i}", new Color(0.14f, 0.08f, 0.03f, 0.1f));
                FabriqueUI.Placer(fond.rectTransform, haut, new Vector2(0f, -52f - 36f * i), new Vector2(Largeur - 28f, 32f));
                fondsChoix[i] = fond;
                lignesChoix[i] = fond.rectTransform;
                nomsChoix[i] = Ecrire("Nom", fond.transform, gauche, new Vector2(12f, 0f), new Vector2(Largeur - 52f, 32f), 18, TextAnchor.MiddleLeft, Encre, true);
            }
            choix.gameObject.SetActive(false);
        }

        // Le choix : la ligne survolée s'éclaire ; un clic ouvre la fiche de ce cheval.
        void SuivreChoix()
        {
            int survole = -1;
            for (int i = 0; i < aChoisir.Count && i < ChoixMax; i++)
            {
                bool dessus = aChoisir[i] && SousLaSouris(lignesChoix[i]);
                if (dessus) survole = i;
                StyleRanch.Approcher(fondsChoix[i], dessus ? StyleRanch.Survol : new Color(0.14f, 0.08f, 0.03f, 0.1f));
            }
            SignalerSurvol(survole < 0 ? -1 : 300 + survole);
            var souris = Mouse.current;
            if (survole < 0 || souris == null || !souris.leftButton.wasPressedThisFrame) return;
            SonsInterface.Sons.commun.clic.Jouer();
            choix.gameObject.SetActive(false);
            Montrer(aChoisir[survole], null, fiche, texteSource, rond);
        }

        // Montre la fiche de ce cheval à la place du texte de la pancarte ; la souris est libérée et la planche recentrée. `leRond` : ouverte depuis la pancarte
        // du rond (elle se raccroche si le cheval en sort), sinon depuis le box.
        public void Montrer(Cheval source, BoxCheval boite, Pancarte pancarte, TMP_Text texte, IEnclos leRond = null)
        {
            var chrono = System.Diagnostics.Stopwatch.StartNew();
            Preparer();
            if (choix) choix.gameObject.SetActive(false);
            cheval = source;
            box = boite;
            rond = leRond;
            fiche = pancarte;
            texteSource = texte;   // à remontrer si la fiche doit se fermer seule (FermerSansPancarte)
            if (!mains) mains = FindAnyObjectByType<Mains>();
            camera = mains && mains.CameraJoueur ? mains.CameraJoueur.GetComponent<Camera>() : Camera.main;
            message.text = "";
            finMessage = 0f;
            confirmation.gameObject.SetActive(false);
            texte.gameObject.SetActive(false);
            PlacerFiche();
            racine.gameObject.SetActive(true);
            MontrerPlanche(false);
            frameOuverture = Time.frameCount;
            Souris(true);
            sexe.sprite = StyleRanch.Image(cheval.Sexe == SexeCheval.Jument ? "Icone_Femelle" : "Icone_Male");
            identite.text = "·  " + cheval.Age;
            portrait.Montrer(cheval, camera);
            // Une image fixe remplit le haut de la carte, sans se déformer.
            if (portrait.EstFixe)
            {
                vuePortrait.rectTransform.sizeDelta = new Vector2(vuePortrait.rectTransform.sizeDelta.x, hauteurPanneau);
                float rapport = (vuePortrait.rectTransform.sizeDelta.x / hauteurPanneau) / (vuePortrait.texture.width / (float)vuePortrait.texture.height);
                vuePortrait.uvRect = rapport < 1f ? new Rect((1f - rapport) / 2f, 0f, rapport, 1f) : new Rect(0f, 0f, 1f, 1f);
            }
            OublierAffichage();
            Rafraichir();
            if (chrono.ElapsedMilliseconds > 8) Debug.Log($"Ranch : fiche du cheval ouverte en {chrono.ElapsedMilliseconds} ms.");
        }

        // Tout ce qui est long, fait au chargement de la scène (FichePancarte) et pas au moment de prendre la pancarte : les lettres des polices, les images, les textes. Une fois.
        public void Preparer()
        {
            if (racine) return;
            var chrono = System.Diagnostics.Stopwatch.StartNew();
            StyleRanch.PrechaufferPolices();
            long polices = chrono.ElapsedMilliseconds;
            Construire();
            racine.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
            racine.gameObject.SetActive(false);
            Debug.Log($"Ranch : fiche du cheval préparée en {chrono.ElapsedMilliseconds} ms (polices : {polices} ms).");
        }

        void LateUpdate() => portrait?.Suivre();

        void OnDestroy()
        {
            portrait?.Detruire();
            if (racine) Destroy(racine.gameObject);
        }

        // La planche 3D : cachée pendant que la fiche est à l'écran. Elle reste active : c'est elle qui porte ce script.
        Renderer[] rendusPlanche;

        void MontrerPlanche(bool visible)
        {
            if (rendusPlanche == null) rendusPlanche = GetComponentsInChildren<Renderer>(true);
            foreach (var rendu in rendusPlanche)
                if (rendu) rendu.enabled = visible;
        }

        // `fini` : appelé quand la fiche est revenue sur son panneau.
        public void Cacher(TMP_Text texte, System.Action fini = null)
        {
            bool ouverte = EstOuverte;
            portrait?.Cacher();
            if (choix) choix.gameObject.SetActive(false);
            if (texte) texte.gameObject.SetActive(true);
            MontrerPlanche(true);
            if (ouverte) Souris(false);
            cheval = null;
            aChoisir.Clear();
            if (racine && racine.gameObject.activeSelf && !vol.Rentre) vol.Rentrer(fini);
            else fini?.Invoke();
        }

        // Sans pancarte (détruite pendant la lecture) : la fiche se cache d'elle-même comme si on la raccrochait (FichePancarte.Cacher : la
        // planche baissée, l'interface rendue), la souris est reverrouillée et le regard rendu (c'est d'habitude FicheCheval qui le rend, une
        // fois la caméra revenue ; elle n'est plus là). Audit 2026-11-17.
        void FermerSansPancarte()
        {
            var tenue = GetComponentInParent<FichePancarte>(true);
            if (tenue) tenue.Cacher();
            else Cacher(texteSource);
            if (mains) mains.Joueur.RegardBloque = false;
        }

        // La souris libre pendant qu'on lit (le regard est figé) ; à la fin, elle est reverrouillée (FicheCheval la reverrouille encore quelques images).
        void Souris(bool libre)
        {
            if (!mains) return;
            // Le regard est libéré par FicheCheval, une fois la caméra revenue.
            if (libre) mains.Joueur.RegardBloque = true;
            Cursor.lockState = libre ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = libre;
        }

        // ───── Le dessin ─────

        TMP_Text Ecrire(string nom, Transform parent, Vector2 ancre, Vector2 position, Vector2 taille, int corps, TextAnchor alignement, Color couleur, bool gras = false)
        {
            var texte = FabriqueUI.Texte(parent, nom, "", corps, alignement, couleur);
            FabriqueUI.Placer(texte.rectTransform, ancre, position, taille);
            texte.textWrappingMode = TextWrappingModes.NoWrap;
            var police = gras ? StyleRanch.Grasse : StyleRanch.Courante;
            if (police) texte.font = police;
            return texte;
        }

        // Un titre, dans la police des titres.
        TMP_Text EcrireTitre(string nom, Transform parent, Vector2 ancre, Vector2 position, Vector2 taille, int corps, TextAnchor alignement, Color couleur)
        {
            var texte = Ecrire(nom, parent, ancre, position, taille, corps, alignement, couleur);
            if (StyleRanch.Titre) texte.font = StyleRanch.Titre;
            return texte;
        }

        // Une barre, avec les images de Benjamin : une rainure avec ses graduations (longue ou courte, pour qu'elles ne s'étirent pas), et un remplissage bombé qui s'allonge.
        Image Barre(string nom, Transform parent, Vector2 ancre, Vector2 position, Vector2 taille, bool surFondSombre = false)
        {
            var fond = surFondSombre ? StyleRanch.Tranchee(parent, "Forme_Arrondie", new Vector4(44f, 44f, 44f, 44f), 6f)
                                     : StyleRanch.Surface(parent, nom, StyleRanch.Image(taille.x / taille.y > RapportBarreLongue ? "Barre_Vide_Longue" : "Barre_Vide_Courte"));
            if (surFondSombre) fond.color = new Color(1f, 1f, 1f, 0.2f);
            FabriqueUI.Placer(fond.rectTransform, ancre, position, taille);
            float retrait = taille.y * PartRebordBarre;
            var interieur = FabriqueUI.Rect("Interieur", fond.transform);
            FabriqueUI.Etirer(interieur, retrait);
            var rempli = StyleRanch.Surface(interieur, "Remplissage", StyleRanch.SpriteTranche("Barre_Verte", BordRemplissage));
            rempli.type = Image.Type.Sliced;
            rempli.pixelsPerUnitMultiplier = HauteurImageRemplissage / (taille.y - retrait * 2f);
            rempli.rectTransform.anchorMin = Vector2.zero;
            rempli.rectTransform.anchorMax = new Vector2(0f, 1f);
            rempli.rectTransform.offsetMin = rempli.rectTransform.offsetMax = Vector2.zero;
            return rempli;
        }

        const float RapportBarreLongue = 20f, PartRebordBarre = 0.17f, HauteurImageRemplissage = 96f;
        static readonly Vector4 BordRemplissage = new Vector4(48f, 0f, 48f, 0f);

        // Tout va bien : `bonne` (verte, crème pour les jauges du cheval) ; sinon l'image orange, teintée pour une jauge au plus bas.
        static void Remplir(Image rempli, float part, Color couleur, string bonne = "Barre_Verte")
        {
            rempli.sprite = StyleRanch.SpriteTranche(couleur == StyleRanch.Vert ? bonne : "Barre_Orange", BordRemplissage);
            rempli.color = couleur == Rouge ? new Color(1f, 0.45f, 0.38f) : Color.white;
            rempli.enabled = part > 0f;
            rempli.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(part), 1f);
            rempli.rectTransform.offsetMin = rempli.rectTransform.offsetMax = Vector2.zero;
        }


        // La fiche, à l'horizontale comme son image (Benjamin, 2026-11-05), une feuille sur sa planchette : un objet qui flotte devant la caméra, pas un menu à plat.
        const float LargeurFiche = 1400f, HauteurFiche = 820f;
        // Où elle flotte devant la caméra, qui plonge comme pour toute pancarte (Benjamin : pas de plein écran) : sa distance, ses degrés, la part de l'écran qu'elle occupe au plus.
        const float DistanceFiche = 0.43f, InclinaisonFiche = 6f, PartEcran = 0.88f;

        // Tenue devant la caméra, à une taille calculée pour tenir à l'écran ; elle y arrive depuis le panneau (VolPancarte).
        void PlacerFiche()
        {
            racine.GetComponent<Canvas>().worldCamera = camera;
            racine.SetParent(camera.transform, false);
            float hauteurVue = 2f * DistanceFiche * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float echelle = Mathf.Min(hauteurVue * PartEcran / HauteurFiche, hauteurVue * camera.aspect * PartEcran / LargeurFiche);
            vol.Aller(camera.transform, fiche ? fiche.transform : null, DistanceFiche, InclinaisonFiche, echelle, LargeurFiche);
        }

        void Construire()
        {
            var gauche = new Vector2(0f, 1f);
            var centre = new Vector2(0.5f, 0.5f);
            var ecran = new GameObject("Fiche du cheval", typeof(Canvas)) { layer = LayerMask.NameToLayer("UI") };
            ecran.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            racine = (RectTransform)ecran.transform;
            racine.sizeDelta = new Vector2(LargeurFiche, HauteurFiche);
            vol = ecran.AddComponent<VolPancarte>();

            // La planchette, sa pile de feuilles (une seule image) et sa pince (Benjamin, 2026-11-05 : du papier, avec du relief et du détail).
            FabriqueUI.Etirer(StyleRanch.Surface(racine, "Planchette", StyleRanch.Image("Planchette")).rectTransform);
            var page = racine;
            var pince = StyleRanch.Surface(racine, "Pince", StyleRanch.Image("Pince"));
            FabriqueUI.Placer(pince.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(320f, 73f));

            // À gauche : la carte du cheval, comme son image de référence : le cheval dans son décor, qui se fond dans le brun, son nom et ses jauges écrits clair par-dessus.
            const float XCarte = 60f, YCarte = 92f, LargeurCarteCheval = 410f, HauteurCarteCheval = 674f, HauteurPhoto = 454f;
            var carteCheval = StyleRanch.Surface(page, "Panneau_Cheval", StyleRanch.Image("Panneau_Cheval"));
            FabriqueUI.Placer(carteCheval.rectTransform, gauche, new Vector2(XCarte, -YCarte), new Vector2(LargeurCarteCheval, HauteurCarteCheval));
            var vue = FabriqueUI.Rect("Portrait", carteCheval.transform).gameObject.AddComponent<RawImage>();
            FabriqueUI.Placer(vue.rectTransform, gauche, new Vector2(3f, -3f), new Vector2(LargeurCarteCheval - 6f, HauteurPhoto));
            vue.color = Color.white;
            vue.raycastTarget = false;
            portrait = new PortraitCheval(vue);
            vuePortrait = vue;
            hauteurPanneau = HauteurPhoto;
            // Le bas du cheval se fond dans le brun : la même image, posée par-dessus lui.
            FabriqueUI.Etirer(StyleRanch.Surface(carteCheval.transform, "Fondu", StyleRanch.Image("Panneau_Cheval_Fondu")).rectTransform);
            // Son contour blanc, fin et discret comme sur sa référence, par-dessus le cheval.
            FabriqueUI.Etirer(StyleRanch.Surface(carteCheval.transform, "Contour_Lumineux", StyleRanch.Image("Contour_Lumineux")).rectTransform);

            titre = EcrireTitre("Titre", carteCheval.transform, gauche, new Vector2(30f, -324f), new Vector2(350f, 56f), 42, TextAnchor.MiddleLeft, Color.white);
            sexe = StyleRanch.Dessin(carteCheval.transform, "Icone_Male", StyleRanch.Creme);
            FabriqueUI.Placer(sexe.rectTransform, gauche, new Vector2(30f, -380f), new Vector2(24f, 24f));
            identite = Ecrire("Identite", carteCheval.transform, gauche, new Vector2(62f, -378f), new Vector2(318f, 28f), 23, TextAnchor.MiddleLeft, StyleRanch.Creme);
            titre.enableAutoSizing = true;
            titre.fontSizeMin = 22f;
            titre.fontSizeMax = 42f;
            const float YJauges = 412f, PasJauge = 50f;
            var filetJauge = new Color(StyleRanch.Creme.r, StyleRanch.Creme.g, StyleRanch.Creme.b, 0.18f);
            for (int i = 0; i < NomsJauges.Length; i++)
            {
                float y = YJauges + PasJauge * i;
                var ligne = FabriqueUI.Panneau(carteCheval.transform, $"Filet{i}", filetJauge);
                FabriqueUI.Placer(ligne.rectTransform, gauche, new Vector2(30f, -y), new Vector2(350f, 1.5f));
                var icone = StyleRanch.Dessin(carteCheval.transform, IconesJauges[i], StyleRanch.Creme);
                FabriqueUI.Placer(icone.rectTransform, gauche, new Vector2(30f, -y - 11f), new Vector2(28f, 28f));
                Ecrire($"Nom{i}", carteCheval.transform, gauche, new Vector2(68f, -y), new Vector2(112f, 50f), 24, TextAnchor.MiddleLeft, StyleRanch.Creme).text = Langue.T(NomsJauges[i]);
                remplissages[i] = Barre($"Jauge{i}", carteCheval.transform, gauche, new Vector2(182f, -y - 17.5f), new Vector2(150f, 15f), true);
                valeurs[i] = Ecrire($"Valeur{i}", carteCheval.transform, gauche, new Vector2(336f, -y), new Vector2(46f, 50f), 24, TextAnchor.MiddleRight, StyleRanch.CremeClair, true);
            }

            // À droite : le titre et son bandeau, les spécialisations, les compétences.
            const float XDroite = 500f, LargeurDroite = 840f;
            EcrireTitre("Section", page, gauche, new Vector2(XDroite, -92f), new Vector2(340f, 60f), 46, TextAnchor.MiddleLeft, Encre).text = Langue.T("Éducation");
            // Sa petite phrase, demandée par Benjamin (2026-11-05, d'après son image) : à quoi sert la page, jamais une touche.
            var sousTitre = Ecrire("SousTitre", page, gauche, new Vector2(XDroite, -152f), new Vector2(LargeurDroite, 30f), 24, TextAnchor.MiddleLeft, EncreDescription);
            if (StyleRanch.Moyenne) sousTitre.font = StyleRanch.Moyenne;
            sousTitre.text = Langue.T("Sert à développer les différentes compétences du cheval.");
            var bandeau = StyleRanch.Surface(page, "Bandeau_Titre", StyleRanch.Image("Bandeau_Titre"));
            FabriqueUI.Placer(bandeau.rectTransform, gauche, new Vector2(XDroite + LargeurDroite - 470f, -82f), new Vector2(470f, 67f));

            const float YCartes = 196f, HauteurCarte = 200f, Ecart = 14f;
            float largeurCarte = (LargeurDroite - Ecart * 2f) / 3f;
            for (int i = 0; i < NomsOnglets.Length; i++)
            {
                float x = XDroite + (largeurCarte + Ecart) * i;
                var filet = StyleRanch.Tranchee(page, "Forme_Arrondie", new Vector4(44f, 44f, 44f, 44f), 2f);
                FabriqueUI.Placer(filet.rectTransform, gauche, new Vector2(x, -YCartes), new Vector2(largeurCarte, HauteurCarte));
                StyleRanch.Centrer(filet.rectTransform);
                cadresOnglets[i] = filet;
                var carte = StyleRanch.Surface(filet.transform, $"Onglet{i}", StyleRanch.Image(CartesOnglets[i]));
                FabriqueUI.Etirer(carte.rectTransform, 2f);
                var nom = EcrireTitre("Nom", carte.transform, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(largeurCarte - 12f, 46f), 28, TextAnchor.MiddleCenter, Color.white);
                var icone = StyleRanch.Dessin(carte.transform, IconesOnglets[i], Color.white);
                FabriqueUI.Placer(icone.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(92f, 92f));
                nom.text = Langue.T(NomsOnglets[i]);
                fondsOnglets[i] = carte;
                nomsOnglets[i] = nom;
                pastilles[i] = StyleRanch.Surface(filet.transform, "Pastille_Coche", StyleRanch.Image("Pastille_Coche"));
                FabriqueUI.Placer(pastilles[i].rectTransform, new Vector2(1f, 1f), new Vector2(-10f, -10f), new Vector2(38f, 38f));
            }
            contenuCompetition = FabriqueUI.Rect("Competition", page);
            FabriqueUI.Etirer(contenuCompetition);
            contenuParticulier = FabriqueUI.Rect("Particulier", page);
            FabriqueUI.Etirer(contenuParticulier);

            // Les compétences d'un onglet : de vrais boutons bombés (ses images), posés sur la feuille.
            const float YLignes = 412f, PasLigne = 125f, HauteurLigne = 104f;
            for (int i = 0; i < NombreCompetences; i++)
                ConstruireLigne(i, contenuCompetition, XDroite, YLignes + PasLigne * i, LargeurDroite, HauteurLigne);
            for (int i = 0; i < NombreLignes - NombreCompetences; i++)
                ConstruireLigne(NombreCompetences + i, contenuParticulier, XDroite, YLignes + PasLigne * i, LargeurDroite, HauteurLigne);

            // Un refus s'écrit en bandeau, en bas de la colonne.
            var fondMessage = StyleRanch.Tranchee(page, "Bouton_Brun", BordBouton, 2.8f);
            FabriqueUI.Placer(fondMessage.rectTransform, gauche, new Vector2(XDroite, -(HauteurFiche - 110f)), new Vector2(LargeurDroite, 56f));
            message = Ecrire("Message", fondMessage.transform, centre, Vector2.zero, new Vector2(LargeurDroite - 30f, 50f), 25, TextAnchor.MiddleCenter, CremeSurBrun, true);
            ConstruireConfirmation();
            ecran.SetActive(false);
        }

        // L'ombre de la seconde feuille, seule à en avoir une (Benjamin : aucune sur les boutons) : elle commence 40 unités à l'intérieur de son image.
        static void PoserOmbre(Transform parent, Vector2 position, Vector2 taille)
        {
            var ombre = StyleRanch.Tranchee(parent, "Ombre_Douce", new Vector4(72f, 72f, 72f, 72f));
            FabriqueUI.Placer(ombre.rectTransform, new Vector2(0f, 1f), position + new Vector2(-40f, 37f), taille + new Vector2(80f, 80f));
        }

        // Le bord des boutons, dans leurs images (gauche, bas, droite, haut).
        static readonly Vector4 BordBouton = new Vector4(44f, 44f, 44f, 44f);

        // Par-dessus tout le reste de la fiche (construite en dernier) : une seconde feuille, posée sur la première.
        void ConstruireConfirmation()
        {
            var centre = new Vector2(0.5f, 0.5f);
            var voile = FabriqueUI.Panneau(racine, "Confirmation", new Color(0f, 0f, 0f, 0.4f));
            confirmation = voile.rectTransform;
            FabriqueUI.Etirer(confirmation);
            PoserOmbre(confirmation, new Vector2((LargeurFiche - 760f) / 2f, -(HauteurFiche - 500f) / 2f), new Vector2(760f, 500f));
            var fond = StyleRanch.Surface(confirmation, "Feuille", StyleRanch.Feuille(760f, 500f, 5f, new Color(0.975f, 0.93f, 0.84f)));
            FabriqueUI.Placer(fond.rectTransform, centre, Vector2.zero, new Vector2(760f, 500f));
            texteConfirmation = Ecrire("Question", fond.transform, new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(640f, 260f), 30, TextAnchor.UpperCenter, Encre, true);
            texteConfirmation.textWrappingMode = TextWrappingModes.Normal;
            fondOui = BoutonConfirmation(fond.transform, "Oui", "Bouton_Brun", -170f, CremeSurBrun);
            fondNon = BoutonConfirmation(fond.transform, "Non", "Bouton_Creme", 170f, Encre);
            confirmation.gameObject.SetActive(false);
        }

        Image BoutonConfirmation(Transform parent, string nom, string image, float x, Color couleur)
        {
            var fond = StyleRanch.Tranchee(parent, image, BordBouton, 2.2f);
            FabriqueUI.Placer(fond.rectTransform, new Vector2(0.5f, 0f), new Vector2(x, 54f), new Vector2(280f, 76f));
            StyleRanch.Centrer(fond.rectTransform);
            Ecrire("Nom", fond.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, 76f), 32, TextAnchor.MiddleCenter, couleur, true).text = Langue.T(nom);
            return fond;
        }

        // Changer de spécialisation efface les compétences de l'autre (et arrête la séance en cours) : la question d'abord. Une autre séance en cours (Benjamin, 2026-11-05) : la question aussi.
        // Vrai : elle est posée, `faire` attend la réponse ; faux : rien à perdre, on continue.
        bool Demander(EducationCheval.Specialisation voulue, System.Action faire)
        {
            var education = cheval.Education;
            string quittee = education.SpecialisationQuittee(voulue);
            if (quittee == null)
            {
                if (!education.EnSeance) return false;
                texteConfirmation.text = Langue.T("Êtes-vous sûr de vouloir commencer une nouvelle compétence ?") + "\n\n" + Langue.T("La séance en cours sera abandonnée.");
                siOui = () =>
                {
                    education.AnnulerSeance();
                    faire();
                };
                confirmation.gameObject.SetActive(true);
                return true;
            }
            texteConfirmation.text = Langue.T("Êtes-vous sûr de vouloir changer de spécialisation ?") + "\n\n" +
                                     Langue.T($"Spécialisation actuelle : {quittee}") + "\n\n" +
                                     Langue.T("Toutes les compétences de votre cheval seront supprimées.");
            siOui = () =>
            {
                education.ChangerDeSpecialisation(voulue);
                faire();
            };
            confirmation.gameObject.SetActive(true);
            return true;
        }

        void RepondreQuestion()
        {
            foreach (var bouton in new[] { fondOui, fondNon })
            {
                bool survole = SousLaSouris(bouton.rectTransform);
                if (survole) survolImage = bouton == fondOui ? 200 : 201;
                StyleRanch.Approcher(bouton, survole ? new Color(0.8f, 0.8f, 0.8f) : Color.white);
                StyleRanch.Grossir(bouton.rectTransform, survole, GrossiBouton);
            }
            var souris = Mouse.current;
            if (souris == null || !souris.leftButton.wasPressedThisFrame) return;
            bool oui = SousLaSouris(fondOui.rectTransform);
            if (!oui && !SousLaSouris(fondNon.rectTransform)) return;
            SonsInterface.Sons.commun.clic.Jouer();
            confirmation.gameObject.SetActive(false);
            if (oui) siOui?.Invoke();
        }

        void ConstruireLigne(int i, Transform parent, float x, float y, float largeur, float hauteur)
        {
            var gauche = new Vector2(0f, 1f);
            var droite = new Vector2(1f, 1f);
            const float XTexte = 118f, MargeDroite = 26f;
            float largeurTexte = largeur - XTexte - MargeDroite;
            var fond = StyleRanch.Tranchee(parent, "Bouton_Creme", BordBouton, 2f);
            FabriqueUI.Placer(fond.rectTransform, gauche, new Vector2(x, -y), new Vector2(largeur, hauteur));
            StyleRanch.Centrer(fond.rectTransform);
            fonds[i] = fond;
            lignes[i] = fond.rectTransform;
            var hexagone = StyleRanch.Dessin(fond.transform, Hexagones[i], Color.white);
            FabriqueUI.Placer(hexagone.rectTransform, gauche, new Vector2(16f, -(hauteur - 88f) / 2f), new Vector2(88f, 88f));
            // Comme sa référence : le nom et la phrase à gauche ; le pourcentage et une barre courte à droite.
            const float LargeurBarre = 210f;
            float largeurPhrase = largeurTexte - LargeurBarre - 24f;
            noms[i] = EcrireTitre("Nom", fond.transform, gauche, new Vector2(XTexte, -11f), new Vector2(largeurPhrase, 36f), 25, TextAnchor.MiddleLeft, Encre);
            pourcents[i] = Ecrire("Pourcent", fond.transform, droite, new Vector2(-MargeDroite, -16f), new Vector2(LargeurBarre, 34f), 25, TextAnchor.MiddleRight, Encre, true);
            coches[i] = FabriqueUI.Panneau(fond.transform, "Coche", StyleRanch.Vert);
            coches[i].sprite = StyleRanch.Coche();
            coches[i].preserveAspect = true;
            FabriqueUI.Placer(coches[i].rectTransform, droite, new Vector2(-MargeDroite, -14f), new Vector2(36f, 36f));
            coches[i].enabled = false;
            niveaux[i] = Barre("Niveau", fond.transform, droite, new Vector2(-MargeDroite, -56.5f), new Vector2(LargeurBarre, 15f));
            descriptions[i] = Ecrire("Description", fond.transform, gauche, new Vector2(XTexte, -45f), new Vector2(largeurPhrase, 54f), 21, TextAnchor.UpperLeft, EncreDescription);
            descriptions[i].textWrappingMode = TextWrappingModes.Normal;
            if (StyleRanch.Moyenne) descriptions[i].font = StyleRanch.Moyenne;
            // Le degré (« maladroit ») a été retiré (Benjamin, 2026-11-05). Reste, à la place de la description, l'étiquette d'une séance en cours : sa largeur suit le texte (AfficherLigne).
            var etiquette = StyleRanch.Tranchee(fond.transform, "Bouton_Miel", BordBouton, 3.4f);
            FabriqueUI.Placer(etiquette.rectTransform, new Vector2(0f, 1f), new Vector2(XTexte, -50f), new Vector2(130f, 40f));
            degres[i] = Ecrire("Degre", etiquette.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130f, 40f), 22, TextAnchor.MiddleCenter, Encre, true);
            FabriqueUI.Etirer(degres[i].rectTransform);
        }

        // ───── La vie de la fiche ─────

        static Color CouleurJauge(float valeur) => valeur <= 20f ? Rouge : valeur <= 50f ? Orange : StyleRanch.Vert;

        void Update()
        {
            if (!EstOuverte) return;
            var clavier = Keyboard.current;
            // la pancarte détruite pendant la lecture (bâtiment supprimé…) : plus personne pour la raccrocher, la fiche se ferme seule
            if (!fiche)
            {
                FermerSansPancarte();
                return;
            }
            if (Time.frameCount != frameOuverture && clavier != null && (clavier.eKey.wasPressedThisFrame || clavier.escapeKey.wasPressedThisFrame))
            {
                fiche.Remettre();
                return;
            }
            if (ChoixOuvert)
            {
                SuivreChoix();
                return;
            }
            // Le cheval est parti du box ou du rond (ou monté) : la fiche se raccroche.
            if (!cheval || cheval.EnSelle || (box && !box.Contient(cheval.transform.position)) || (rond != null && !rond.Contient(cheval.transform.position)))
            {
                fiche.Remettre();
                return;
            }
            Rafraichir();
            if (QuestionOuverte) RepondreQuestion();
            else Cliquer();
            SignalerSurvol(survolImage);
        }

        // Ce que la fiche montre déjà : un texte ou une barre n'est réécrit que si sa valeur (ou la langue) change ; la souris, elle, se suit à chaque image.
        readonly float[] soins = new float[5];
        readonly float[] soinsAffiches = new float[5];
        readonly float[] niveauxAffiches = new float[NombreLignes];
        readonly bool[] enSeanceAffichee = new bool[NombreLignes];
        readonly string[] texteSeanceAffiche = new string[NombreLignes];
        CodeLangue langueAffichee;
        bool langueNeuve;
        string titreAffiche;

        // À l'ouverture : rien n'est encore écrit, tout est à écrire à la première image.
        void OublierAffichage()
        {
            for (int i = 0; i < soinsAffiches.Length; i++) soinsAffiches[i] = float.NaN;
            for (int i = 0; i < NombreLignes; i++)
            {
                niveauxAffiches[i] = float.NaN;
                enSeanceAffichee[i] = false;
                texteSeanceAffiche[i] = null;
            }
            langueAffichee = (CodeLangue)(-1);
            titreAffiche = null;
        }

        void Rafraichir()
        {
            survolImage = -1;
            var langue = Langue.Actuelle;
            langueNeuve = langue != langueAffichee;
            langueAffichee = langue;
            var education = cheval.GetComponent<EducationCheval>();
            string leTitre = education && education.EstDeCompetition ? "Cheval de compétition" : "Cheval";
            if (langueNeuve || leTitre != titreAffiche)
            {
                titreAffiche = leTitre;
                titre.text = Langue.T(leTitre);
            }
            soins[0] = cheval.Soif;
            soins[1] = cheval.Faim;
            soins[2] = cheval.Sante;
            soins[3] = cheval.Proprete;
            soins[4] = education ? education.Fatigue : 0f;
            for (int i = 0; i < soins.Length; i++)
            {
                if (soins[i] == soinsAffiches[i]) continue;
                soinsAffiches[i] = soins[i];
                // La fatigue se lit à l'envers : pleine, c'est mauvais.
                Remplir(remplissages[i], soins[i] / 100f, CouleurJauge(i == JaugeFatigue ? 100f - soins[i] : soins[i]), "Barre_Creme");
                valeurs[i].text = soins[i].ToString("0");
            }

            // Les cartes : l'ouverte est plus sombre, avec sa pastille et un fin contour clair ; les autres à peine ternies ; celles qui ne s'ouvrent pas encore, plus sombres.
            for (int i = 0; i < NomsOnglets.Length; i++)
            {
                bool ouvert = i == ongletOuvert, ouvrable = OngletOuvrable(i);
                bool dessus = ouvrable && !ouvert && SousLaSouris(cadresOnglets[i].rectTransform);
                if (dessus && !QuestionOuverte) survolImage = 100 + i;
                float lumiere = dessus ? 1f : ouvrable ? 0.96f : 0.78f;
                StyleRanch.Approcher(fondsOnglets[i], ouvert ? CarteOuverte : new Color(lumiere, lumiere, lumiere));
                StyleRanch.Approcher(cadresOnglets[i], ouvert || dessus ? ContourCarteOuverte : ContourCarte);
                StyleRanch.Grossir(cadresOnglets[i].rectTransform, dessus, GrossiCarte);
                nomsOnglets[i].color = new Color(1f, 1f, 1f, ouvrable ? 1f : 0.55f);
                pastilles[i].enabled = ouvert;
            }
            contenuCompetition.gameObject.SetActive(ongletOuvert == OngletCompetition);
            contenuParticulier.gameObject.SetActive(ongletOuvert == OngletParticulier);
            for (int i = 0; i < NombreCompetences; i++)
            {
                var c = (CompetenceCompetition)i;
                bool enSeance = education && education.EnSeancePour(c);
                AfficherLigne(i, EducationCheval.Nom(c), education ? education.Niveau(c) : 0f, education && education.Acquise(c), enSeance,
                              enSeance ? $"Séance en cours : manche {education.Essais + 1}/{education.EssaisParSeance}" : null);
                if (langueNeuve) descriptions[i].text = Langue.T(EducationCheval.Description(c));
            }
            if (langueNeuve)
            {
                descriptions[LigneDesensibilisation].text = Langue.T(EducationCheval.DescriptionDesensibilisation);
                descriptions[LigneCorde].text = Langue.T(EducationCheval.DescriptionCorde);
                descriptions[LigneTroupeau].text = Langue.T(EducationCheval.DescriptionTroupeau);
            }
            bool desensibilisation = education && education.EnDesensibilisation;
            AfficherLigne(LigneDesensibilisation, EducationCheval.NomDesensibilisation, education ? education.NiveauDesensibilisation : 0f,
                          education && education.DesensibilisationAcquise, desensibilisation, desensibilisation ? "Séance en cours" : null);
            bool corde = education && education.EnCorde;
            AfficherLigne(LigneCorde, EducationCheval.NomCorde, education ? education.NiveauCorde : 0f, education && education.CordeAcquise, corde, corde ? "Séance en cours" : null);
            bool troupeau = education && education.EnTroupeau;
            AfficherLigne(LigneTroupeau, EducationCheval.NomTroupeau, education ? education.NiveauTroupeau : 0f, education && education.TroupeauAcquis, troupeau, troupeau ? "Séance en cours" : null);
            // Un message (un refus) s'efface après son temps ; sinon rien n'est écrit (aucune aide à l'écran : la ligne survolée s'éclaire, c'est tout).
            if (finMessage > 0f && Time.time >= finMessage)
            {
                message.text = "";
                finMessage = 0f;
            }
            message.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(message.text));
        }

        void AfficherLigne(int i, string nom, float niveau, bool acquise, bool enSeance, string texteSeance)
        {
            if (langueNeuve) noms[i].text = Langue.T(nom);
            noms[i].color = Encre;
            pourcents[i].color = Encre;
            var etiquette = (RectTransform)degres[i].transform.parent;
            etiquette.gameObject.SetActive(enSeance);
            // l'étiquette de séance : son texte et sa largeur seulement quand elle apparaît, ou que son texte (ou la langue) change
            if (enSeance && (!enSeanceAffichee[i] || texteSeance != texteSeanceAffiche[i] || langueNeuve))
            {
                degres[i].text = Langue.T(texteSeance);
                etiquette.sizeDelta = new Vector2(degres[i].preferredWidth + 34f, etiquette.sizeDelta.y);
            }
            enSeanceAffichee[i] = enSeance;
            texteSeanceAffiche[i] = texteSeance;
            // Le texte d'une séance en cours est long : il prend la place de la description.
            descriptions[i].enabled = !enSeance;
            if (niveau != niveauxAffiches[i])
            {
                niveauxAffiches[i] = niveau;
                pourcents[i].text = $"{niveau:0} %";
                Remplir(niveaux[i], niveau / 100f, StyleRanch.Vert);
            }
            // Maîtrisée, elle est finie : une coche, une teinte verte, plus de survol ni de clic (une séance lancée quand même, par le débogage, reste à abandonner).
            bool finie = acquise && !enSeance;
            finies[i] = finie;
            coches[i].enabled = finie;
            pourcents[i].enabled = !finie;
            bool survolee = Cliquable(i);
            if (survolee && !QuestionOuverte && lignes[i].gameObject.activeInHierarchy) survolImage = i;
            StyleRanch.Approcher(fonds[i], finie ? MaitriseeFond : survolee ? StyleRanch.Survol : Color.white);
            StyleRanch.Grossir(lignes[i], survolee, GrossiLigne);
        }

        // La ligne sous la souris, si elle peut encore se cliquer.
        bool Cliquable(int i) => !finies[i] && SousLaSouris(lignes[i]);

        bool SousLaSouris(RectTransform rect)
        {
            var souris = Mouse.current;
            if (souris == null) return false;
            return camera && RectTransformUtility.RectangleContainsScreenPoint(rect, souris.position.ReadValue(), camera);
        }

        void Cliquer()
        {
            var souris = Mouse.current;
            if (souris == null || !souris.leftButton.wasPressedThisFrame) return;
            for (int i = 0; i < NomsOnglets.Length; i++)
            {
                if (!SousLaSouris(cadresOnglets[i].rectTransform)) continue;
                if (!OngletOuvrable(i)) SonsInterface.Sons.commun.refus.Jouer();
                else if (i != ongletOuvert)
                {
                    SonsInterface.Sons.commun.onglet.JouerOu(SonsInterface.Sons.commun.clic);
                    ongletOuvert = i;
                }
                return;
            }
            int debut = ongletOuvert == OngletCompetition ? 0 : NombreCompetences, fin = ongletOuvert == OngletCompetition ? NombreCompetences : NombreLignes;
            for (int i = debut; i < fin; i++)
            {
                if (finies[i] && SousLaSouris(lignes[i]))
                {
                    SonsInterface.Sons.commun.refus.Jouer();
                    return;
                }
                if (Cliquable(i)) SonsInterface.Sons.commun.clic.Jouer();
            }
            if (ongletOuvert == OngletCompetition)
                for (int i = 0; i < NombreCompetences; i++)
                    if (Cliquable(i)) Choisir((CompetenceCompetition)i);
            if (ongletOuvert != OngletParticulier) return;
            if (Cliquable(LigneDesensibilisation)) ChoisirDesensibilisation();
            else if (Cliquable(LigneCorde)) ChoisirCorde();
            else if (Cliquable(LigneTroupeau)) ChoisirTroupeau();
        }

        // Lancer la séance « Diriger le troupeau » (les ballons et l'enclos apparaissent dans la carrière), ou abandonner celle qui est en cours.
        void ChoisirTroupeau()
        {
            var education = cheval.Education;
            if (education.EnTroupeau)
            {
                education.AnnulerSeance();
                Dire("Séance abandonnée", 3f);
                return;
            }
            if (Demander(EducationCheval.Specialisation.Particulier, ChoisirTroupeau)) return;
            if (!education.DemarrerTroupeau(out string refus))
            {
                Refuser(refus);
                return;
            }
            if (fiche) fiche.Remettre();
        }

        // Lancer la séance « Tenir la corde » (le faux taureau apparaît dans la carrière), ou abandonner celle qui est en cours.
        void ChoisirCorde()
        {
            var education = cheval.Education;
            if (education.EnCorde)
            {
                education.AnnulerSeance();
                Dire("Séance abandonnée", 3f);
                return;
            }
            if (Demander(EducationCheval.Specialisation.Particulier, ChoisirCorde)) return;
            if (!education.DemarrerCorde(mains, out string refus))
            {
                Refuser(refus);
                return;
            }
            if (fiche) fiche.Remettre();
        }

        // Lancer la séance de désensibilisation (les objets apparaissent dans la carrière), ou abandonner celle qui est en cours.
        void ChoisirDesensibilisation()
        {
            var education = cheval.Education;
            if (education.EnDesensibilisation)
            {
                education.AnnulerSeance();
                Dire("Séance abandonnée", 3f);
                return;
            }
            if (Demander(EducationCheval.Specialisation.Particulier, ChoisirDesensibilisation)) return;
            if (!education.DemarrerDesensibilisation(out string refus))
            {
                Refuser(refus);
                return;
            }
            if (fiche) fiche.Remettre();
        }

        void Refuser(string raison)
        {
            SonsInterface.Sons.commun.refus.Jouer();
            Dire(raison, 4f);
        }

        void Dire(string texte, float duree)
        {
            message.color = Alerte;
            message.text = Langue.T(texte);
            finMessage = Time.time + duree;
        }

        // Lancer une séance (la fiche se raccroche : on peut monter), ou abandonner celle qui est en cours.
        void Choisir(CompetenceCompetition c)
        {
            var education = cheval.GetComponent<EducationCheval>();
            if (!education) education = cheval.gameObject.AddComponent<EducationCheval>();
            if (education.EnSeancePour(c))
            {
                education.AnnulerSeance();
                Dire("Séance abandonnée", 3f);
                return;
            }
            if (Demander(EducationCheval.Specialisation.Competition, () => Choisir(c))) return;
            if (!education.DemarrerSeance(c, out string refus))
            {
                Refuser(refus);
                return;
            }
            // La séance s'écrit en objectif, à gauche (EducationCheval) : plus de phrase d'aide (« Monte le cheval et rends-toi sur la piste… »).
            if (fiche) fiche.Remettre();
        }
    }
}
