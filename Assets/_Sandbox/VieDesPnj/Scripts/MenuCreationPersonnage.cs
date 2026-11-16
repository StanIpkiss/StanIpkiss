using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Le menu de création d'un personnage, « comme dans les Sims » (2026-11-09, demande de Benjamin ; d'abord pour lui, plus tard pour
    // acheter des vêtements). Le personnage à gauche (la caméra tourne autour), à droite une feuille de papier :
    //   nom ; onglets Tête, Cheveux, Barbe, Lunettes, Chapeau, Haut, Pantalon, Chaussures, Corps ;
    //   la grille des pièces de l'onglet (vignettes du catalogue, « Aucun ») ; les pastilles de couleur de l'onglet (peau sur Tête,
    //   cheveux sur Cheveux et Barbe, la liste du vêtement et « Origine » sur les vêtements) ; sur Corps, les curseurs de la morphologie ;
    //   « Hasard » (une nouvelle base), « Terminer » (enregistre la fiche dans l'éditeur).
    // Il modifie une fiche (ProfilPnj) : le personnage qui la porte se rhabille aussitôt. Aucune phrase d'aide (règle du projet) ;
    // les libellés passent par Langue.T (FabriqueUI.Texte). Polices et couleurs : StyleRanch.
    public class MenuCreationPersonnage : MonoBehaviour
    {
        [SerializeField] ProfilPnj fiche;

        enum Onglet { Tete, Cheveux, Barbe, Lunettes, Chapeau, Haut, Pantalon, Chaussures, Corps }

        static readonly (Onglet onglet, string libelle)[] Onglets =
        {
            (Onglet.Tete, "Tête"), (Onglet.Cheveux, "Cheveux"), (Onglet.Barbe, "Barbe"), (Onglet.Lunettes, "Lunettes"), (Onglet.Chapeau, "Chapeau"),
            (Onglet.Haut, "Haut"), (Onglet.Pantalon, "Pantalon"), (Onglet.Chaussures, "Chaussures"), (Onglet.Corps, "Corps"),
        };

        // Cabine d'essayage (CabineEssayage) : seulement les vêtements d'une boutique, pas de nom, pas de liste de fiches, pas de
        // hasard ; « Terminer » appelle quandTermine.
        [HideInInspector] public bool essayage;
        public System.Action quandTermine;
        // La cabine (essayage) : les prix, ce que le joueur possède, l'achat (2026-11-11, Benjamin : « il n'y a pas de bouton pour acheter »).
        public CabineEssayage Cabine { get; set; }
        // L'ARMOIRE du joueur (2026-11-11) : seulement les vêtements qu'il possède (GardeRobe), sans prix ni caisse.
        [HideInInspector] public bool garderobe;
        TMPro.TMP_Text texteAPayer, texteArgent;
        RectTransform pastilleArgent;
        Image fondArgent;
        float argentAffiche, trembleArgent;
        // Le KIT UI de la cabine (2026-11-12, Resources/Interface/Cabine, KitCabine) : ses images remplacent les formes dessinées par code.
        bool kit;
        readonly Dictionary<Image, Image> cartesTuiles = new Dictionary<Image, Image>();   // la vignette → son fond de carte (kit)
        readonly Dictionary<Image, (Image fond, TMP_Text texte)> prixTuiles = new Dictionary<Image, (Image, TMP_Text)>();   // l'étiquette de prix (kit)
        Image boutonAcheter;
        float flashAcheter;
        static readonly Onglet[] OngletsEssayage = { Onglet.Lunettes, Onglet.Chapeau, Onglet.Haut, Onglet.Pantalon, Onglet.Chaussures };

        // La cabine et l'armoire : jusqu'au milieu de l'écran environ (Benjamin, 2026-11-11 : « trop collé à droite ; à gauche, on voit le
        // personnage ») ; le créateur garde sa feuille.
        float LargeurFeuille => essayage ? 920f : 720f;
        Onglet onglet = Onglet.Tete;
        Canvas canvas;

        void OnDestroy()
        {
            if (canvas) Destroy(canvas.gameObject);
        }
        RectTransform grille, couleurs, curseurs;
        TMP_InputField champNom;
        readonly List<(Image fond, Onglet onglet)> boutonsOnglets = new List<(Image, Onglet)>();
        readonly List<(Image cadre, GameObject piece)> tuiles = new List<(Image, GameObject)>();
        readonly List<(Image cadre, Color couleur, bool origine)> pastilles = new List<(Image, Color, bool)>();
        readonly List<(Slider curseur, System.Func<float> lire)> sliders = new List<(Slider, System.Func<float>)>();
        Image boutonTerminer;
        float flashTerminer;

        public ProfilPnj Fiche { get => fiche; set { fiche = value; Remplir(); } }

        [Tooltip("Le personnage de la scène qui porte la fiche (sinon le premier trouvé).")]
        [SerializeField] ApparencePnj personnage;

        public ApparencePnj Personnage { set => personnage = value; }

        TMP_Dropdown listeFiches;
        readonly List<ProfilPnj> fiches = new List<ProfilPnj>();

        void Start()
        {
            if (!personnage) personnage = FindAnyObjectByType<ApparencePnj>();
            if (essayage) onglet = OngletsEssayage[0];
#if UNITY_EDITOR
            // Play suffit : la fiche sélectionnée dans le projet, sinon la dernière modifiée, sinon une nouvelle.
            if (!essayage)
            {
                if (UnityEditor.Selection.activeObject is ProfilPnj choisie) fiche = choisie;
                if (!fiche) fiche = DerniereFiche();
                if (!fiche) fiche = NouvelleFiche();
            }
#endif
            if (!fiche || !fiche.catalogue) { Debug.LogWarning("Créateur : pas de fiche (ou pas de catalogue).", this); enabled = false; return; }
            if (personnage) personnage.Profil = fiche;
            Construire();
            Remplir();
        }

        void Choisir(ProfilPnj f)
        {
            if (!f) return;
            fiche = f;
            if (personnage) personnage.Profil = fiche;
            Remplir();
        }

#if UNITY_EDITOR
        const string DossierFiches = ProfilPnj.Dossier;

        static List<ProfilPnj> FichesDuProjet()
        {
            var liste = new List<ProfilPnj>();
            if (!UnityEditor.AssetDatabase.IsValidFolder(DossierFiches)) return liste;
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:ProfilPnj", new[] { DossierFiches }))
            {
                var f = UnityEditor.AssetDatabase.LoadAssetAtPath<ProfilPnj>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                if (f) liste.Add(f);
            }
            liste.Sort((a, b) => string.Compare(a.nom, b.nom, System.StringComparison.CurrentCultureIgnoreCase));
            return liste;
        }

        static ProfilPnj DerniereFiche()
        {
            ProfilPnj plusRecente = null;
            var date = System.DateTime.MinValue;
            foreach (var f in FichesDuProjet())
            {
                var d = System.IO.File.GetLastWriteTime(UnityEditor.AssetDatabase.GetAssetPath(f));
                if (d > date) { date = d; plusRecente = f; }
            }
            return plusRecente;
        }

        ProfilPnj NouvelleFiche()
        {
            var catalogue = fiche ? fiche.catalogue : UnityEditor.AssetDatabase.LoadAssetAtPath<CataloguePiecesPnj>("Assets/_Sandbox/VieDesPnj/CataloguePiecesPnj.asset");
            if (!catalogue) return null;
            if (!UnityEditor.AssetDatabase.IsValidFolder(DossierFiches)) UnityEditor.AssetDatabase.CreateFolder("Assets/Ranch", "CreatorPersonnages");
            string chemin = UnityEditor.AssetDatabase.GenerateUniqueAssetPath($"{DossierFiches}/Personnage.asset");
            var f = ScriptableObject.CreateInstance<ProfilPnj>();
            f.catalogue = catalogue;
            f.nom = System.IO.Path.GetFileNameWithoutExtension(chemin);
            f.TirerAuHasard(Random.Range(1, int.MaxValue));
            UnityEditor.AssetDatabase.CreateAsset(f, chemin);
            UnityEditor.AssetDatabase.SaveAssets();
            return f;
        }

        void RemplirListeFiches()
        {
            if (!listeFiches) return;
            fiches.Clear();
            fiches.AddRange(FichesDuProjet());
            listeFiches.ClearOptions();
            listeFiches.AddOptions(fiches.ConvertAll(f => f.nom));
            listeFiches.SetValueWithoutNotify(Mathf.Max(0, fiches.IndexOf(fiche)));
            listeFiches.RefreshShownValue();
        }
        // « Pour : » — le PNJ (prefab de Prefabs/NPC) qui porte ce personnage ; « Terminer » y met son apparence (HabillagePrefab).
        TMP_Dropdown listePorteurs;
        readonly List<GameObject> porteurs = new List<GameObject>();

        void RemplirPorteurs()
        {
            if (!listePorteurs) return;
            porteurs.Clear();
            porteurs.Add(null);
            porteurs.AddRange(HabillagePrefab.Porteurs());
            listePorteurs.ClearOptions();
            listePorteurs.AddOptions(porteurs.ConvertAll(p => p ? p.name : Langue.T("Personne")));
            listePorteurs.SetValueWithoutNotify(Mathf.Max(0, porteurs.IndexOf(fiche.porteur)));
            listePorteurs.RefreshShownValue();
        }

        void ChoisirPorteur(int i)
        {
            if (!fiche || i < 0 || i >= porteurs.Count) return;
            fiche.porteur = porteurs[i];
            UnityEditor.EditorUtility.SetDirty(fiche);
        }
#else
        void RemplirListeFiches() { }
        void RemplirPorteurs() { }
#endif

        void Update()
        {
            if (essayage && Cabine && boutonAcheter)
            {
                int total = Cabine.APayer;
                bool possible = total > 0 && Argent.Solde >= total;
                // le total à payer dans le bouton (Benjamin, 2026-11-11 : « mets le prix à payer juste à côté d'Acheter »)
                var libelleAcheter = boutonAcheter.GetComponentInChildren<TMP_Text>();
                libelleAcheter.text = total > 0 ? $"{Langue.T("Acheter")}  ·  {total} €" : Langue.T("Acheter");
                if (texteArgent)
                {
                    // le montant descend (ou monte) en comptant ; rouge si l'argent ne suffit pas ; un petit tremblement après un refus
                    float ecart = Mathf.Abs(Argent.Solde - argentAffiche);
                    argentAffiche = Mathf.MoveTowards(argentAffiche, Argent.Solde, Mathf.Max(ecart * 4f, 30f) * Time.unscaledDeltaTime);
                    texteArgent.text = $"{Mathf.RoundToInt(argentAffiche)} €";
                    bool manque = total > 0 && !possible;
                    texteArgent.color = manque ? new Color(0.7f, 0.2f, 0.14f) : StyleRanch.Encre;
                    if (fondArgent) fondArgent.color = manque ? new Color(1f, 0.8f, 0.76f) : kit ? Color.white : StyleRanch.OrClair;
                    trembleArgent = Mathf.Max(0f, trembleArgent - Time.unscaledDeltaTime);
                    if (pastilleArgent) pastilleArgent.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 70f) * 5f * (trembleArgent / 0.4f), 0f);
                }
                if (flashAcheter > 0f) flashAcheter -= Time.unscaledDeltaTime;
                if (kit)
                {
                    // les images du kit : vert (son survol, son appui) si c'est possible, grisé sinon ; un éclair clair à l'achat
                    var voulue = KitCabine.S(possible ? KitCabine.AcheterNormal : KitCabine.AcheterGris);
                    if (voulue && boutonAcheter.sprite != voulue) boutonAcheter.sprite = voulue;
                    var b = boutonAcheter.GetComponent<Button>();
                    if (b) b.transition = possible ? Selectable.Transition.SpriteSwap : Selectable.Transition.None;
                    boutonAcheter.color = flashAcheter > 0f ? Color.Lerp(Color.white, new Color(1.3f, 1.3f, 1.3f), flashAcheter / 0.5f) : Color.white;
                }
                else boutonAcheter.color = flashAcheter > 0f ? Color.Lerp(StyleRanch.Vert, Color.white, flashAcheter / 0.5f)
                                     : possible ? StyleRanch.Vert : new Color(0.62f, 0.62f, 0.58f);
                boutonAcheter.GetComponentInChildren<TMP_Text>().color = possible ? StyleRanch.CremeClair : new Color(1f, 1f, 1f, 0.7f);
            }
            if (flashTerminer > 0f && boutonTerminer && !kit)
            {
                flashTerminer -= Time.unscaledDeltaTime;
                boutonTerminer.color = Color.Lerp(StyleRanch.Brun, StyleRanch.Vert, Mathf.Clamp01(flashTerminer / 0.6f));
            }
        }

        // ───── construction de la feuille ─────

        void Construire()
        {
            canvas = new GameObject(essayage ? "Cabine d'essayage" : "Menu de création", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;   // au-dessus de l'interface du jeu
            var mise = canvas.GetComponent<CanvasScaler>();
            mise.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            mise.referenceResolution = new Vector2(1920f, 1080f);
            mise.matchWidthOrHeight = 0.5f;
            FabriqueUI.AssurerClics(canvas);

            var feuille = StyleRanch.Arrondi(canvas.transform, "Feuille", StyleRanch.Creme, 1.5f);
            var rf = feuille.rectTransform;
            rf.anchorMin = new Vector2(1f, 0f); rf.anchorMax = new Vector2(1f, 1f); rf.pivot = new Vector2(1f, 0.5f);
            rf.sizeDelta = new Vector2(LargeurFeuille, -60f);
            rf.anchoredPosition = new Vector2(-30f, 0f);
            var colonne = FabriqueUI.Rect("Colonne", rf);
            FabriqueUI.Etirer(colonne, 28f);
            var pile = colonne.gameObject.AddComponent<VerticalLayoutGroup>();
            pile.spacing = 14f;
            pile.childControlWidth = true; pile.childControlHeight = true;
            pile.childForceExpandWidth = true; pile.childForceExpandHeight = false;

            if (essayage)
            {
                // la cabine et l'armoire (2026-11-11, maquette de Benjamin) : une bordure fine, une flèche de retour en haut à gauche, le
                // titre au milieu entre deux filets ; avec le kit (2026-11-12) : son grand fond, ses boutons, ses cartes
                kit = KitCabine.Present;
                if (kit) KitCabine.Poser(feuille, KitCabine.Fond);
                else FabriqueUI.Etirer(StyleRanch.Filet(rf, "Bordure", new Color(StyleRanch.Brun.r, StyleRanch.Brun.g, StyleRanch.Brun.b, 0.35f), 2f).rectTransform, 8f);
                pile.spacing = 16f;
                var entete = FabriqueUI.Rect("Entete", colonne);
                Hauteur(entete.gameObject, 64f);
                var retour = FabriqueUI.Panneau(entete, "Retour", StyleRanch.Brun);
                retour.sprite = IconesDessinees.Cercle();
                retour.raycastTarget = true;
                var rr = retour.rectTransform;
                rr.anchorMin = rr.anchorMax = rr.pivot = new Vector2(0f, 0.5f);
                rr.sizeDelta = new Vector2(52f, 52f);
                rr.anchoredPosition = Vector2.zero;
                var boutonRetour = retour.gameObject.AddComponent<Button>();
                boutonRetour.targetGraphic = retour;
                boutonRetour.onClick.AddListener(Terminer);
                Sonoriser(boutonRetour);
                if (kit && KitCabine.Poser(retour, KitCabine.PetitBrun)) KitCabine.Etats(boutonRetour, KitCabine.PetitBrun, KitCabine.PetitBrun, KitCabine.PetitGris);
                var fleche = FabriqueUI.Panneau(retour.transform, "Fleche", StyleRanch.CremeClair);
                fleche.sprite = IconesBoucher.FlecheGauche();
                fleche.preserveAspect = true;
                FabriqueUI.Etirer(fleche.rectTransform, 12f);
                var titre = FabriqueUI.Texte(entete, "Titre", garderobe ? "Garde-robe" : "Cabine d'essayage", 40, TextAnchor.MiddleCenter, StyleRanch.Encre);
                titre.font = StyleRanch.Titre;
                titre.fontStyle = FontStyles.Bold;
                FabriqueUI.Etirer(titre.rectTransform);
                // l'argent du joueur (Benjamin, 2026-11-11 : « pas fan de la case ton argent ») : une pastille dorée à droite du titre,
                // une pièce et le montant ; rouge et un petit tremblement s'il ne peut pas payer ; après un achat, le montant descend en comptant
                if (!garderobe)
                {
                    var pastille = StyleRanch.Arrondi(entete, "Argent", StyleRanch.OrClair, 1.2f);
                    pastilleArgent = pastille.rectTransform;
                    pastilleArgent.anchorMin = pastilleArgent.anchorMax = pastilleArgent.pivot = new Vector2(1f, 0.5f);
                    pastilleArgent.sizeDelta = new Vector2(176f, 46f);
                    pastilleArgent.anchoredPosition = Vector2.zero;
                    fondArgent = pastille;
                    if (!(kit && KitCabine.Poser(pastille, KitCabine.PrixDore)))
                        FabriqueUI.Etirer(StyleRanch.Filet(pastille.transform, "Bord", new Color(StyleRanch.Brun.r, StyleRanch.Brun.g, StyleRanch.Brun.b, 0.35f), 1.6f).rectTransform);
                    var piece = FabriqueUI.Panneau(pastille.transform, "Piece", Color.white);
                    piece.sprite = TexturesCommerce.Piece();
                    piece.preserveAspect = true;
                    FabriqueUI.Placer(piece.rectTransform, new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(32f, 32f));
                    var euro = FabriqueUI.Texte(piece.transform, "Euro", "€", 18, TextAnchor.MiddleCenter, new Color(0.45f, 0.29f, 0.09f));
                    euro.font = StyleRanch.Grasse;
                    FabriqueUI.Etirer(euro.rectTransform);
                    texteArgent = FabriqueUI.Texte(pastille.transform, "Montant", "", 24, TextAnchor.MiddleRight, StyleRanch.Encre);
                    texteArgent.font = StyleRanch.Grasse;
                    FabriqueUI.Placer(texteArgent.rectTransform, new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(124f, 40f));
                    argentAffiche = Argent.Solde;
                }
                foreach (float cote in new[] { -1f, 1f })
                {
                    var filet = FabriqueUI.Panneau(entete, "Filet", new Color(StyleRanch.Brun.r, StyleRanch.Brun.g, StyleRanch.Brun.b, 0.4f));
                    var rfi = filet.rectTransform;
                    rfi.anchorMin = rfi.anchorMax = rfi.pivot = new Vector2(0.5f, 0.5f);
                    rfi.sizeDelta = new Vector2(46f, 2f);
                    rfi.anchoredPosition = new Vector2(cote * 222f, 0f);
                }
            }
            else
            {
                var titre = FabriqueUI.Texte(colonne, "Titre", "Créer un personnage", 40, TextAnchor.MiddleLeft, StyleRanch.Encre);
                titre.font = StyleRanch.Titre;
                Hauteur(titre.gameObject, 54f);
            }

#if UNITY_EDITOR
            if (!essayage)
            {
            // tes personnages (les fiches du projet) et « Nouveau » : dans l'éditeur seulement (l'outil de Benjamin)
            var ligneFiches = FabriqueUI.Rect("Personnages", colonne);
            Hauteur(ligneFiches.gameObject, 48f);
            var dd = TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources());
            var rdd = (RectTransform)dd.transform;
            rdd.SetParent(ligneFiches, false);
            rdd.anchorMin = Vector2.zero; rdd.anchorMax = Vector2.one;
            rdd.offsetMin = Vector2.zero; rdd.offsetMax = new Vector2(-190f, 0f);
            foreach (var image in dd.GetComponentsInChildren<Image>(true)) if (image.gameObject == dd) image.color = StyleRanch.CremeClair;
            foreach (var t in dd.GetComponentsInChildren<TMP_Text>(true)) { t.font = StyleRanch.Courante; t.fontSize = 24; t.color = StyleRanch.Encre; }
            listeFiches = dd.GetComponent<TMP_Dropdown>();
            listeFiches.onValueChanged.AddListener(i => { if (i >= 0 && i < fiches.Count) Choisir(fiches[i]); });
            var nouveau = BoutonTexte(ligneFiches, "Nouveau", 24, () => { var f = NouvelleFiche(); if (f) Choisir(f); });
            var rn = nouveau.rectTransform;
            rn.anchorMin = new Vector2(1f, 0f); rn.anchorMax = new Vector2(1f, 1f); rn.pivot = new Vector2(1f, 0.5f);
            rn.sizeDelta = new Vector2(176f, 0f); rn.anchoredPosition = Vector2.zero;
            }
#endif

            // le nom (pas en cabine d'essayage)
            if (!essayage)
            {
                var ligneNom = FabriqueUI.Rect("Nom", colonne);
                Hauteur(ligneNom.gameObject, 48f);
                var libelleNom = FabriqueUI.Texte(ligneNom, "Libelle", "Nom", 24, TextAnchor.MiddleLeft, StyleRanch.Brun);
                libelleNom.font = StyleRanch.Moyenne;
                FabriqueUI.Placer(libelleNom.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(110f, 48f));
                champNom = ChampTexte(ligneNom);
            }

#if UNITY_EDITOR
            // pour qui : le PNJ qui porte ce personnage (« Terminer » y met son apparence)
            if (!essayage)
            {
                var lignePour = FabriqueUI.Rect("Pour", colonne);
                Hauteur(lignePour.gameObject, 48f);
                var libellePour = FabriqueUI.Texte(lignePour, "Libelle", "Pour", 24, TextAnchor.MiddleLeft, StyleRanch.Brun);
                libellePour.font = StyleRanch.Moyenne;
                FabriqueUI.Placer(libellePour.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(110f, 48f));
                var dp = TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources());
                var rdp = (RectTransform)dp.transform;
                rdp.SetParent(lignePour, false);
                rdp.anchorMin = Vector2.zero; rdp.anchorMax = Vector2.one;
                rdp.offsetMin = new Vector2(120f, 2f); rdp.offsetMax = new Vector2(0f, -2f);
                foreach (var image in dp.GetComponentsInChildren<Image>(true)) if (image.gameObject == dp) image.color = StyleRanch.CremeClair;
                foreach (var t in dp.GetComponentsInChildren<TMP_Text>(true)) { t.font = StyleRanch.Courante; t.fontSize = 24; t.color = StyleRanch.Encre; }
                listePorteurs = dp.GetComponent<TMP_Dropdown>();
                listePorteurs.onValueChanged.AddListener(ChoisirPorteur);
            }
#endif

            // les onglets, sur deux rangées (une seule en cabine d'essayage)
            var rangOnglets = FabriqueUI.Rect("Onglets", colonne);
            Hauteur(rangOnglets.gameObject, essayage ? 46f : 2 * 46f + 8f);
            var grilleOnglets = rangOnglets.gameObject.AddComponent<GridLayoutGroup>();
            grilleOnglets.cellSize = new Vector2((LargeurFeuille - 56f - 4 * 8f) / 5f, 46f);
            grilleOnglets.spacing = new Vector2(8f, 8f);
            foreach (var (o, libelle) in Onglets)
            {
                if (essayage && System.Array.IndexOf(OngletsEssayage, o) < 0) continue;
                var b = essayage ? BoutonOnglet(rangOnglets, libelle, IconeDe(o), () => { onglet = o; Remplir(); })
                                 : BoutonTexte(rangOnglets, libelle, 22, () => { onglet = o; Remplir(); });
                boutonsOnglets.Add((b, o));
            }

            // la grille des pièces (défilante)
            var zone = FabriqueUI.Rect("Pieces", colonne);
            var elementZone = zone.gameObject.AddComponent<LayoutElement>();
            elementZone.flexibleHeight = 1f;
            elementZone.minHeight = 260f;
            var defile = zone.gameObject.AddComponent<ScrollRect>();
            defile.horizontal = false;
            defile.movementType = ScrollRect.MovementType.Clamped;
            defile.scrollSensitivity = 40f;
            var vue = FabriqueUI.Rect("Vue", zone);
            FabriqueUI.Etirer(vue);
            vue.gameObject.AddComponent<RectMask2D>();
            var fondVue = vue.gameObject.AddComponent<Image>();
            fondVue.color = new Color(0f, 0f, 0f, 0f);   // pour attraper la molette
            grille = FabriqueUI.Rect("Contenu", vue);
            grille.anchorMin = new Vector2(0f, 1f); grille.anchorMax = new Vector2(1f, 1f); grille.pivot = new Vector2(0.5f, 1f);
            grille.sizeDelta = Vector2.zero;
            var g = grille.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = essayage ? new Vector2(156f, 156f) : new Vector2(122f, 122f);   // cabine : 5 vignettes par ligne, plus grandes
            g.spacing = new Vector2(10f, 10f);
            grille.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            defile.viewport = vue;
            defile.content = grille;

            // les curseurs du corps (à la place de la grille sur l'onglet Corps)
            curseurs = FabriqueUI.Rect("Curseurs", zone);
            FabriqueUI.Etirer(curseurs);
            var pileCurseurs = curseurs.gameObject.AddComponent<VerticalLayoutGroup>();
            pileCurseurs.spacing = 18f;
            pileCurseurs.childControlWidth = true; pileCurseurs.childControlHeight = true;
            pileCurseurs.childForceExpandWidth = true; pileCurseurs.childForceExpandHeight = false;
            Curseur("Taille", 0.85f, 1.15f, () => fiche.taille, v => fiche.taille = v);
            Curseur("Corpulence", -1f, 1f, () => fiche.corpulence, v => fiche.corpulence = v);
            Curseur("Carrure", -1f, 1f, () => fiche.carrure, v => fiche.carrure = v);
            Curseur("Muscle", 0f, 1f, () => fiche.muscle, v => fiche.muscle = v);
            Curseur("Taille de la tête", 0.9f, 1.1f, () => fiche.tailleTete, v => fiche.tailleTete = v);

            // les pastilles de couleur de l'onglet
            if (essayage)
            {
                // les couleurs, sans cadre (Benjamin : « la petite barre rectangulaire, enlève-la »)
                couleurs = FabriqueUI.Rect("Couleurs", colonne);
                Hauteur(couleurs.gameObject, 48f);
                var gcc = couleurs.gameObject.AddComponent<GridLayoutGroup>();
                gcc.cellSize = new Vector2(44f, 44f);   // 12 pastilles sur une ligne
                gcc.spacing = new Vector2(7f, 7f);
                gcc.childAlignment = TextAnchor.MiddleLeft;
            }
            else
            {
                couleurs = FabriqueUI.Rect("Couleurs", colonne);
                Hauteur(couleurs.gameObject, 2 * 46f + 8f);
                var gc = couleurs.gameObject.AddComponent<GridLayoutGroup>();
                gc.cellSize = new Vector2(46f, 46f);
                gc.spacing = new Vector2(8f, 8f);
            }

            // en bas : Hasard, Terminer (cabine : Acheter, Terminer)
            var bas = FabriqueUI.Rect("Boutons", colonne);
            Hauteur(bas.gameObject, 56f);
            var ligne = bas.gameObject.AddComponent<HorizontalLayoutGroup>();
            ligne.spacing = 14f;
            ligne.childControlWidth = true; ligne.childControlHeight = true; ligne.childForceExpandWidth = true;
            // la cabine d'une boutique (2026-11-11, Benjamin) : « Retour » à gauche (on part : le non payé est retiré), « Acheter » à droite,
            // plus de « Terminer » ; le créateur : Hasard, Terminer ; l'armoire : Terminer
            if (essayage && !garderobe)
            {
                // « Acheter » sur toute la largeur (Benjamin, maquette) ; on sort par la flèche en haut à gauche
                Hauteur(bas.gameObject, 58f);
                boutonAcheter = BoutonTexte(bas, "Acheter", 28, Acheter);
                if (kit && KitCabine.Poser(boutonAcheter, KitCabine.AcheterNormal))
                    KitCabine.Etats(boutonAcheter.GetComponent<Button>(), KitCabine.AcheterSurvol, KitCabine.AcheterAppuye, KitCabine.AcheterGris);
                var sac = FabriqueUI.Panneau(boutonAcheter.transform, "Sac", StyleRanch.CremeClair);
                sac.sprite = IconesBoucher.Sac();
                sac.preserveAspect = true;
                var rs = sac.rectTransform;
                rs.anchorMin = rs.anchorMax = rs.pivot = new Vector2(0.5f, 0.5f);
                rs.sizeDelta = new Vector2(32f, 32f);
                rs.anchoredPosition = new Vector2(-150f, 0f);
            }
            else
            {
                if (!essayage) BoutonTexte(bas, "Hasard", 26, () => { fiche.TirerAuHasard(Random.Range(1, int.MaxValue)); Remplir(); });
                boutonTerminer = BoutonTexte(bas, "Terminer", 26, Terminer);
                if (essayage && kit && KitCabine.Poser(boutonTerminer, KitCabine.TerminerNormal))
                    KitCabine.Etats(boutonTerminer.GetComponent<Button>(), KitCabine.TerminerSurvol, KitCabine.TerminerAppuye, KitCabine.TerminerNormal);
            }
        }

        // ───── contenu de l'onglet ─────

        void Remplir()
        {
            if (!grille || !fiche) return;
            var cat = fiche.catalogue;
            if (champNom && champNom.text != fiche.nom) champNom.SetTextWithoutNotify(fiche.nom);
            RemplirListeFiches();
            RemplirPorteurs();
            foreach (var (fond, o) in boutonsOnglets)
            {
                bool choisi = o == onglet;
                if (kit && iconesOnglets.ContainsKey(fond))
                {
                    // le kit : l'onglet brun choisi, crème sinon (son survol : crème liseré)
                    KitCabine.Poser(fond, choisi ? KitCabine.OngletChoisi : KitCabine.OngletNormal);
                    var b = fond.GetComponent<Button>();
                    if (b) KitCabine.Etats(b, choisi ? KitCabine.OngletChoisi : KitCabine.OngletSurvol, KitCabine.OngletChoisi, KitCabine.OngletGris);
                }
                else fond.color = choisi ? StyleRanch.Brun : essayage ? StyleRanch.CremeClair : StyleRanch.CremeSombre;
                fond.GetComponentInChildren<TMP_Text>().color = choisi ? StyleRanch.CremeClair : StyleRanch.Encre;
                if (iconesOnglets.TryGetValue(fond, out var icone)) icone.color = choisi ? StyleRanch.CremeClair : StyleRanch.Brun;
                if (bordsOnglets.TryGetValue(fond, out var bord)) bord.enabled = !choisi && !kit;
            }

            Vider(grille);
            Vider(couleurs);
            tuiles.Clear();
            bordsTuiles.Clear();
            prixTuiles.Clear();
            pastilles.Clear();
            bool corps = onglet == Onglet.Corps;
            grille.parent.parent.GetComponent<ScrollRect>().enabled = !corps;
            grille.parent.gameObject.SetActive(!corps);
            curseurs.gameObject.SetActive(corps);
            if (corps)
            {
                foreach (var (s, lire) in sliders) s.SetValueWithoutNotify(lire());
                return;
            }

            var emplacement = EmplacementDe(onglet);
            if (emplacement != CataloguePiecesPnj.Emplacement.Tete) Tuile(null, cat);   // « Aucun »
            // l'armoire : seulement ce qu'il possède ; la boutique : tout le catalogue
            var pieces = garderobe ? GardeRobe.Possedes(cat, emplacement).ToArray() : cat.PiecesDe(emplacement) ?? new GameObject[0];
            foreach (var piece in pieces) Tuile(piece, cat);
            MarquerTuiles();

            // les couleurs de l'onglet
            switch (onglet)
            {
                case Onglet.Tete:
                    for (int i = 0; i < (cat.peaux?.Length ?? 0); i++)
                    {
                        int n = i;
                        Pastille(cat.peaux[i], false, () => { fiche.peau = n; fiche.Toucher(); MarquerPastilles(); });
                    }
                    break;
                case Onglet.Cheveux:
                case Onglet.Barbe:
                    foreach (var c in cat.couleursCheveux ?? new Color[0])
                    {
                        var couleur = c;
                        Pastille(c, false, () => { fiche.couleurCheveux = couleur; fiche.Toucher(); MarquerPastilles(); });
                    }
                    break;
                case Onglet.Chapeau:
                case Onglet.Haut:
                case Onglet.Pantalon:
                case Onglet.Chaussures:
                    var piece = fiche.PieceDe(emplacement);
                    if (!piece) break;
                    // un vêtement possédé = une pièce DANS UNE COULEUR (2026-11-11) : l'armoire ne montre que ses couleurs à lui ; la
                    // boutique les montre toutes, une coche sur celles qu'il a déjà
                    bool vendu = essayage && !garderobe;
                    if (!garderobe || CabineEssayage.Possede(cat, piece, Color.clear))
                        Pastille(Color.clear, true, () => { fiche.MettreCouleurVetement(emplacement, Color.clear); MarquerPastilles(); },
                            vendu && CabineEssayage.Possede(cat, piece, Color.clear));
                    // un chapeau de cowboy : ses coloris feutre + ornements (pastille coupée en deux, 2026-11-12)
                    bool cowboy = cat.EstCowboy(piece);
                    var liste = cowboy
                        ? System.Array.ConvertAll(cat.colorisCowboy ?? new CataloguePiecesPnj.ColorisCowboy[0], k => k.feutre)
                        : ListeCouleurs(cat, emplacement) ?? new Color[0];
                    foreach (var c in liste)
                    {
                        var couleur = new Color(c.r, c.g, c.b, 1f);
                        bool aLui = CabineEssayage.Possede(cat, piece, couleur);
                        if (garderobe && !aLui) continue;
                        Pastille(c, false, () => { fiche.MettreCouleurVetement(emplacement, couleur); MarquerPastilles(); }, vendu && aLui,
                            cowboy ? cat.OrnementCowboy(couleur) : Color.clear);
                    }
                    break;
            }
            MarquerPastilles();
        }

        void Tuile(GameObject piece, CataloguePiecesPnj cat)
        {
            var cadre = StyleRanch.Arrondi(grille, piece ? piece.name : "Aucun", StyleRanch.CremeClair, 2f);
            cadre.raycastTarget = true;
            var bouton = cadre.gameObject.AddComponent<Button>();
            bouton.targetGraphic = cadre;
            Sonoriser(bouton);
            if (essayage && kit && KitCabine.Poser(cadre, KitCabine.CarteNormale))
                KitCabine.Etats(bouton, KitCabine.CarteSurvol, KitCabine.CarteSelection, KitCabine.CarteIndisponible);
            var image = piece ? cat.VignetteDe(piece) : null;
            if (image)
            {
                var vignette = FabriqueUI.Panneau(cadre.transform, "Vignette", Color.white);
                vignette.sprite = image;
                vignette.preserveAspect = true;
                FabriqueUI.Etirer(vignette.rectTransform, 8f);
                if (essayage && !garderobe && piece) vignette.rectTransform.offsetMin = new Vector2(10f, kit ? 52f : 34f);   // la place de l'étiquette
            }
            else
            {
                var texte = FabriqueUI.Texte(cadre.transform, "Libelle", piece ? piece.name : "Aucun", 20, TextAnchor.MiddleCenter, StyleRanch.Encre);
                texte.font = StyleRanch.Moyenne;
                FabriqueUI.Etirer(texte.rectTransform, 6f);
            }
            // la carte (cabine, armoire) : une bordure fine, dorée sur le vêtement porté (MarquerTuiles)
            if (essayage)
            {
                Image bord;
                if (kit && KitCabine.S(KitCabine.CadreNormal))
                {
                    // le cadre du kit, par-dessus la vignette (son centre est transparent)
                    bord = FabriqueUI.Panneau(cadre.transform, "Cadre", Color.white);
                    KitCabine.Poser(bord, KitCabine.CadreNormal);
                    bord.raycastTarget = false;
                }
                else bord = StyleRanch.Filet(cadre.transform, "Bord", BordCarte, 2.5f);
                FabriqueUI.Etirer(bord.rectTransform);
                bordsTuiles[cadre] = bord;
            }
            // cabine (maquette de Benjamin) : l'étiquette de prix en bas, et une coche verte dans le coin s'il l'a déjà (dans au moins une couleur)
            if (essayage && !garderobe && piece)
            {
                var etiquette = StyleRanch.Arrondi(cadre.transform, "Prix", new Color(0.93f, 0.88f, 0.8f), 3f);
                var re = etiquette.rectTransform;
                re.anchorMin = re.anchorMax = re.pivot = new Vector2(0.5f, 0f);
                re.anchoredPosition = new Vector2(0f, 6f);
                var prix = FabriqueUI.Texte(etiquette.transform, "Montant", $"{CabineEssayage.Prix(cat, piece)} €", kit ? 21 : 17, TextAnchor.MiddleCenter, StyleRanch.Encre);
                prix.font = StyleRanch.Grasse;
                // l'étiquette de Benjamin (2026-11-12) : son icône est dessinée dedans, le prix s'écrit après elle
                const float HauteurPrix = 44f, LargeurPrix = 144f;   // plus grandes (Benjamin, 2026-11-12)
                if (kit && KitCabine.PoserALaHauteur(etiquette, KitCabine.EtiquettePrixCreme, HauteurPrix))
                {
                    re.sizeDelta = new Vector2(LargeurPrix, HauteurPrix);
                    float apresIcone = KitCabine.BordGauche(KitCabine.EtiquettePrixCreme, HauteurPrix);
                    FabriqueUI.Placer(prix.rectTransform, new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(LargeurPrix - apresIcone - 12f, HauteurPrix));
                    prixTuiles[cadre] = (etiquette, prix);
                }
                else
                {
                    re.sizeDelta = new Vector2(86f, 26f);
                    var tag = FabriqueUI.Panneau(etiquette.transform, "Etiquette", StyleRanch.Brun);
                    tag.sprite = IconesBoucher.Etiquette();
                    tag.preserveAspect = true;
                    FabriqueUI.Placer(tag.rectTransform, new Vector2(0f, 0.5f), new Vector2(7f, 0f), new Vector2(18f, 18f));
                    FabriqueUI.Placer(prix.rectTransform, new Vector2(1f, 0.5f), new Vector2(-6f, 0f), new Vector2(58f, 26f));
                }
                if (CabineEssayage.PossedeUneCouleur(cat, piece))
                {
                    var rond = FabriqueUI.Panneau(cadre.transform, "A lui", StyleRanch.Vert);
                    rond.sprite = IconesDessinees.Cercle();
                    var rr = rond.rectTransform;
                    rr.anchorMin = rr.anchorMax = rr.pivot = new Vector2(1f, 1f);
                    rr.sizeDelta = new Vector2(26f, 26f);
                    rr.anchoredPosition = new Vector2(-5f, -5f);
                    var coche = FabriqueUI.Panneau(rond.transform, "Coche", StyleRanch.CremeClair);
                    coche.sprite = IconesBoucher.Coche();
                    coche.preserveAspect = true;
                    FabriqueUI.Etirer(coche.rectTransform, 5f);
                }
            }
            var emplacement = EmplacementDe(onglet);
            bouton.onClick.AddListener(() =>
            {
                fiche.Mettre(emplacement, piece);
                // l'armoire : le vêtement dans une couleur qu'il possède (pas une couleur jamais achetée)
                if (garderobe && piece && emplacement != CataloguePiecesPnj.Emplacement.Lunettes
                    && !CabineEssayage.Possede(cat, piece, fiche.CouleurVetement(emplacement)))
                {
                    var siennes = GardeRobe.CouleursPossedees(cat, piece);
                    if (siennes.Count > 0) fiche.MettreCouleurVetement(emplacement, siennes[0]);
                }
                MarquerTuiles();
                if (onglet == Onglet.Chapeau || onglet == Onglet.Haut || onglet == Onglet.Pantalon || onglet == Onglet.Chaussures) Remplir();
            });
            tuiles.Add((cadre, piece));
        }

        void MarquerTuiles()
        {
            var actuelle = fiche.PieceDe(EmplacementDe(onglet));
            foreach (var (cadre, piece) in tuiles)
            {
                if (bordsTuiles.TryGetValue(cadre, out var bord))
                {
                    if (kit)
                    {
                        // le kit : la carte sélectionnée sous le vêtement porté, son cadre or ; un vêtement à lui : cadre vert ; sinon simple
                        bool porte = piece == actuelle;
                        bool aLui = piece && !garderobe && CabineEssayage.PossedeUneCouleur(fiche.catalogue, piece);
                        KitCabine.Poser(cadre, porte ? KitCabine.CarteSelection : KitCabine.CarteNormale);
                        KitCabine.Poser(bord, porte ? KitCabine.CadrePorte : aLui ? KitCabine.CadrePossede : KitCabine.CadreNormal);
                        // l'étiquette de prix : brune (prix clair) sur le vêtement porté, crème sinon
                        if (prixTuiles.TryGetValue(cadre, out var etiquette))
                        {
                            KitCabine.PoserALaHauteur(etiquette.fond, porte ? KitCabine.EtiquettePrixBrune : KitCabine.EtiquettePrixCreme, etiquette.fond.rectTransform.sizeDelta.y);
                            etiquette.texte.color = porte ? StyleRanch.CremeClair : StyleRanch.Encre;
                        }
                        continue;
                    }
                    // cabine, armoire : la carte reste claire, sa bordure devient dorée
                    cadre.color = piece == actuelle ? new Color(1f, 0.96f, 0.86f) : StyleRanch.CremeClair;
                    bord.color = piece == actuelle ? StyleRanch.Or : BordCarte;
                }
                else cadre.color = piece == actuelle ? StyleRanch.Or : StyleRanch.CremeClair;
            }
        }

        // moitie : une deuxième couleur (ornements d'un chapeau de cowboy) dans le triangle du bas à gauche, coupé en diagonale.
        void Pastille(Color couleur, bool origine, UnityEngine.Events.UnityAction action, bool aLui = false, Color moitie = default)
        {
            var cadre = StyleRanch.Arrondi(couleurs, "Pastille", StyleRanch.CremeSombre, 1f);
            cadre.raycastTarget = true;
            var bouton = cadre.gameObject.AddComponent<Button>();
            bouton.targetGraphic = cadre;
            Sonoriser(bouton);
            bouton.onClick.AddListener(action);
            if (essayage && kit && KitCabine.Poser(cadre, KitCabine.CouleurNormale, 2.4f))
                KitCabine.Etats(bouton, KitCabine.CouleurSurvol, KitCabine.CouleurChoisie, KitCabine.CouleurNormale);
            var dedans = StyleRanch.Arrondi(cadre.transform, "Couleur", origine ? StyleRanch.CremeClair : new Color(couleur.r, couleur.g, couleur.b, 1f), 1f);
            FabriqueUI.Etirer(dedans.rectTransform, essayage && kit ? 8f : 5f);
            if (!origine && moitie.a > 0f)
            {
                // le carré de l'ornement tourne de 45° autour du coin bas-droit : il couvre le triangle du bas à gauche ; le masque
                // (la forme arrondie de la pastille) coupe ce qui dépasse
                dedans.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                var demi = FabriqueUI.Panneau(dedans.transform, "Ornement", new Color(moitie.r, moitie.g, moitie.b, 1f));
                demi.raycastTarget = false;
                FabriqueUI.Etirer(demi.rectTransform);
                demi.rectTransform.pivot = new Vector2(1f, 0f);
                demi.rectTransform.offsetMin = Vector2.zero;
                demi.rectTransform.offsetMax = Vector2.zero;
                demi.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            if (origine)
            {
                // « couleur d'origine » : une petite croix dessinée, pas de texte
                var trait = FabriqueUI.Panneau(dedans.transform, "Trait", StyleRanch.Brun);
                FabriqueUI.Placer(trait.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 4f));
                trait.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                trait.rectTransform.anchoredPosition = Vector2.zero;
                trait.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            if (aLui)
            {
                // déjà à lui dans cette couleur : une petite coche verte dans le coin
                var rond = StyleRanch.Arrondi(cadre.transform, "A lui", StyleRanch.Vert, 1f);
                var rr = rond.rectTransform;
                rr.anchorMin = rr.anchorMax = rr.pivot = new Vector2(1f, 1f);
                rr.sizeDelta = new Vector2(18f, 18f);
                rr.anchoredPosition = new Vector2(3f, 3f);
                var coche = FabriqueUI.Panneau(rond.transform, "Coche", StyleRanch.CremeClair);
                coche.sprite = IconesBoucher.Coche();
                coche.preserveAspect = true;
                FabriqueUI.Etirer(coche.rectTransform, 2f);
            }
            pastilles.Add((cadre, couleur, origine));
        }

        void MarquerPastilles()
        {
            foreach (var (cadre, couleur, origine) in pastilles)
            {
                bool choisie;
                switch (onglet)
                {
                    case Onglet.Tete: choisie = fiche.peau >= 0 && Proche(fiche.Peau(), couleur); break;
                    case Onglet.Cheveux:
                    case Onglet.Barbe: choisie = Proche(fiche.couleurCheveux, couleur); break;
                    default:
                        var c = fiche.CouleurVetement(EmplacementDe(onglet));
                        choisie = origine ? c.a <= 0f : c.a > 0f && Proche(c, couleur);
                        break;
                }
                if (essayage && kit) KitCabine.Poser(cadre, choisie ? KitCabine.CouleurChoisie : KitCabine.CouleurNormale, 2.4f);
                else cadre.color = choisie ? StyleRanch.Or : StyleRanch.CremeSombre;
            }
        }

        void Acheter()
        {
            if (!Cabine) return;
            if (!Cabine.Acheter())
            {
                SonsInterface.Sons.commun.refus.Jouer();
                if (Cabine.APayer > Argent.Solde) trembleArgent = 0.4f;   // c'est l'argent qui manque : la pastille le montre
                return;
            }
            MenuBoucher.JouerSonVente();
            flashAcheter = 0.5f;
            Remplir();   // les vignettes : coches
        }

        void Terminer()
        {
            flashTerminer = 0.6f;
            if (essayage) { quandTermine?.Invoke(); return; }   // la cabine se referme (la fiche d'essai n'est pas un asset)
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(fiche);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(fiche);
            HabillagePrefab.Appliquer(fiche);   // « Pour : » choisi : son apparence va dans le prefab de ce PNJ
#endif
        }

        // ───── petites briques ─────

        static CataloguePiecesPnj.Emplacement EmplacementDe(Onglet o) => o switch
        {
            Onglet.Tete => CataloguePiecesPnj.Emplacement.Tete,
            Onglet.Cheveux => CataloguePiecesPnj.Emplacement.Cheveux,
            Onglet.Barbe => CataloguePiecesPnj.Emplacement.Barbe,
            Onglet.Lunettes => CataloguePiecesPnj.Emplacement.Lunettes,
            Onglet.Chapeau => CataloguePiecesPnj.Emplacement.Chapeau,
            Onglet.Haut => CataloguePiecesPnj.Emplacement.Haut,
            Onglet.Pantalon => CataloguePiecesPnj.Emplacement.Pantalon,
            Onglet.Chaussures => CataloguePiecesPnj.Emplacement.Chaussures,
            _ => CataloguePiecesPnj.Emplacement.Aucun,
        };

        static Color[] ListeCouleurs(CataloguePiecesPnj cat, CataloguePiecesPnj.Emplacement e) => e switch
        {
            CataloguePiecesPnj.Emplacement.Haut => cat.couleursHauts,
            CataloguePiecesPnj.Emplacement.Pantalon => cat.couleursPantalons,
            CataloguePiecesPnj.Emplacement.Chaussures => cat.couleursChaussures,
            CataloguePiecesPnj.Emplacement.Chapeau => cat.couleursChapeaux,
            _ => null,
        };

        static bool Proche(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.01f;

        static void Vider(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject);
        }

        static void Hauteur(GameObject go, float h)
        {
            var e = go.GetComponent<LayoutElement>();
            if (!e) e = go.AddComponent<LayoutElement>();
            e.minHeight = h;
            e.preferredHeight = h;
            e.flexibleHeight = 0f;   // une rangée fixe ne prend jamais la place vide (seule la grille s'étire)
        }

        // Les SONS de chaque bouton (2026-11-11, Benjamin : « dans un commerce, une interface : toujours les sons qui vont avec ») : le son
        // de survol quand la souris arrive dessus, le clic quand on clique.
        static void Sonoriser(Button bouton)
        {
            bouton.onClick.AddListener(() => SonsInterface.Sons.commun.clic.Jouer());
            var declencheur = bouton.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var entree = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter };
            entree.callback.AddListener(_ => SonsInterface.Sons.commun.survol.Jouer());
            declencheur.triggers.Add(entree);
        }

        // ───── les briques de la cabine (maquette de Benjamin, 2026-11-11) ─────

        static Sprite IconeDe(Onglet o) => o switch
        {
            Onglet.Lunettes => IconesBoucher.Lunettes(),
            Onglet.Chapeau => IconesBoucher.Chapeau(),
            Onglet.Haut => IconesBoucher.Haut(),
            Onglet.Pantalon => IconesBoucher.Pantalon(),
            Onglet.Chaussures => IconesBoucher.Botte(),
            _ => null,
        };

        static readonly Color BordCarte = new Color(0.45f, 0.29f, 0.18f, 0.28f);
        readonly Dictionary<Image, Image> iconesOnglets = new Dictionary<Image, Image>();
        readonly Dictionary<Image, Image> bordsTuiles = new Dictionary<Image, Image>();
        readonly Dictionary<Image, Image> bordsOnglets = new Dictionary<Image, Image>();

        // Un cadre clair à bordure fine, dans la colonne.
        static Image Cadre(Transform parent, string nom, float hauteur)
        {
            var cadre = StyleRanch.Arrondi(parent, nom, StyleRanch.CremeClair, 2f);
            Hauteur(cadre.gameObject, hauteur);
            FabriqueUI.Etirer(StyleRanch.Filet(cadre.transform, "Bord", BordCarte, 2.5f).rectTransform);
            return cadre;
        }

        // Un encadré de la caisse : son icône, son libellé, sa valeur (en gras, à droite).
        static TMP_Text Encadre(Transform parent, string libelle, Sprite icone, int taille)
        {
            var cadre = StyleRanch.Arrondi(parent, libelle, StyleRanch.CremeClair, 2f);
            FabriqueUI.Etirer(StyleRanch.Filet(cadre.transform, "Bord", BordCarte, 2.5f).rectTransform);
            var image = FabriqueUI.Panneau(cadre.transform, "Icone", StyleRanch.Brun);
            image.sprite = icone;
            image.preserveAspect = true;
            FabriqueUI.Placer(image.rectTransform, new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(30f, 30f));
            var texte = FabriqueUI.Texte(cadre.transform, "Libelle", libelle, 21, TextAnchor.MiddleLeft, StyleRanch.Brun);
            texte.font = StyleRanch.Moyenne;
            FabriqueUI.Placer(texte.rectTransform, new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(150f, 50f));
            var valeur = FabriqueUI.Texte(cadre.transform, "Valeur", "", taille, TextAnchor.MiddleRight, StyleRanch.Encre);
            valeur.font = StyleRanch.Grasse;
            FabriqueUI.Placer(valeur.rectTransform, new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(130f, 50f));
            return valeur;
        }

        // Un onglet de la cabine : une icône et son nom, sur une carte claire bordée (l'onglet choisi : brun, texte clair).
        Image BoutonOnglet(Transform parent, string libelle, Sprite icone, UnityEngine.Events.UnityAction action)
        {
            var fond = StyleRanch.Arrondi(parent, libelle, StyleRanch.CremeClair, 2f);
            fond.raycastTarget = true;
            var bouton = fond.gameObject.AddComponent<Button>();
            bouton.targetGraphic = fond;
            Sonoriser(bouton);
            bouton.onClick.AddListener(action);
            var bord = StyleRanch.Filet(fond.transform, "Bord", BordCarte, 2.5f);
            FabriqueUI.Etirer(bord.rectTransform);
            if (kit && KitCabine.Poser(fond, KitCabine.OngletNormal))
            {
                bord.enabled = false;
                KitCabine.Etats(bouton, KitCabine.OngletSurvol, KitCabine.OngletChoisi, KitCabine.OngletGris);
            }
            var image = FabriqueUI.Panneau(fond.transform, "Icone", StyleRanch.Brun);
            image.sprite = icone;
            image.preserveAspect = true;
            FabriqueUI.Placer(image.rectTransform, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(26f, 26f));
            var texte = FabriqueUI.Texte(fond.transform, "Libelle", libelle, 19, TextAnchor.MiddleLeft, StyleRanch.Encre);
            texte.font = StyleRanch.Moyenne;
            FabriqueUI.Placer(texte.rectTransform, new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(84f, 40f));
            texte.enableAutoSizing = true;
            texte.fontSizeMin = 13f;
            texte.fontSizeMax = 19f;
            iconesOnglets[fond] = image;
            bordsOnglets[fond] = bord;
            return fond;
        }

        Image BoutonTexte(Transform parent, string libelle, int taille, UnityEngine.Events.UnityAction action)
        {
            var fond = StyleRanch.Arrondi(parent, libelle, StyleRanch.Brun, 2f);
            fond.raycastTarget = true;
            var bouton = fond.gameObject.AddComponent<Button>();
            bouton.targetGraphic = fond;
            Sonoriser(bouton);
            bouton.onClick.AddListener(action);
            var texte = FabriqueUI.Texte(fond.transform, "Libelle", libelle, taille, TextAnchor.MiddleCenter, StyleRanch.CremeClair);
            texte.font = StyleRanch.Moyenne;
            FabriqueUI.Etirer(texte.rectTransform, 4f);
            return fond;
        }

        TMP_InputField ChampTexte(RectTransform parent)
        {
            var go = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            go.name = "Champ";
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 0f); rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(120f, 2f); rect.offsetMax = new Vector2(0f, -2f);
            go.GetComponent<Image>().color = StyleRanch.CremeClair;
            var champ = go.GetComponent<TMP_InputField>();
            foreach (var t in go.GetComponentsInChildren<TMP_Text>(true))
            {
                t.font = StyleRanch.Courante;
                t.fontSize = 24;
                t.color = StyleRanch.Encre;
            }
            if (champ.placeholder is TMP_Text indice) indice.text = "";   // pas de texte d'aide
            champ.characterLimit = 40;
            champ.onValueChanged.AddListener(v => { fiche.nom = v; });
            champ.onEndEdit.AddListener(_ => RemplirListeFiches());   // le nouveau nom dans la liste des personnages
            return champ;
        }

        void Curseur(string libelle, float min, float max, System.Func<float> lire, System.Action<float> ecrire)
        {
            var ligne = FabriqueUI.Rect(libelle, curseurs);
            Hauteur(ligne.gameObject, 44f);
            var texte = FabriqueUI.Texte(ligne, "Libelle", libelle, 22, TextAnchor.MiddleLeft, StyleRanch.Encre);
            texte.font = StyleRanch.Moyenne;
            FabriqueUI.Placer(texte.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(230f, 44f));
            var go = DefaultControls.CreateSlider(new DefaultControls.Resources());
            var rect = (RectTransform)go.transform;
            rect.SetParent(ligne, false);
            rect.anchorMin = new Vector2(0f, 0.5f); rect.anchorMax = new Vector2(1f, 0.5f);
            rect.offsetMin = new Vector2(240f, -10f); rect.offsetMax = new Vector2(-10f, 10f);
            foreach (var image in go.GetComponentsInChildren<Image>(true))
                image.color = image.name == "Handle" ? StyleRanch.Brun : image.name == "Fill" ? StyleRanch.Or : StyleRanch.CremeSombre;
            var slider = go.GetComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.SetValueWithoutNotify(lire());
            slider.onValueChanged.AddListener(v => { ecrire(v); fiche.Toucher(); });
            sliders.Add((slider, lire));
        }
    }
}
