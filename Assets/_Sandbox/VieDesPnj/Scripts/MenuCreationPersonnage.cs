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
        static readonly Onglet[] OngletsEssayage = { Onglet.Chapeau, Onglet.Haut, Onglet.Pantalon, Onglet.Chaussures, Onglet.Lunettes };

        const float LargeurFeuille = 720f;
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
            if (!UnityEditor.AssetDatabase.IsValidFolder(DossierFiches)) UnityEditor.AssetDatabase.CreateFolder("Assets/Ranch", "NPC");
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
#else
        void RemplirListeFiches() { }
#endif

        void Update()
        {
            if (flashTerminer > 0f && boutonTerminer)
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

            var titre = FabriqueUI.Texte(colonne, "Titre", essayage ? "Cabine d'essayage" : "Créer un personnage", 40, TextAnchor.MiddleLeft, StyleRanch.Encre);
            titre.font = StyleRanch.Titre;
            Hauteur(titre.gameObject, 54f);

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

            // les onglets, sur deux rangées (une seule en cabine d'essayage)
            var rangOnglets = FabriqueUI.Rect("Onglets", colonne);
            Hauteur(rangOnglets.gameObject, essayage ? 46f : 2 * 46f + 8f);
            var grilleOnglets = rangOnglets.gameObject.AddComponent<GridLayoutGroup>();
            grilleOnglets.cellSize = new Vector2((LargeurFeuille - 56f - 4 * 8f) / 5f, 46f);
            grilleOnglets.spacing = new Vector2(8f, 8f);
            foreach (var (o, libelle) in Onglets)
            {
                if (essayage && System.Array.IndexOf(OngletsEssayage, o) < 0) continue;
                var b = BoutonTexte(rangOnglets, libelle, 22, () => { onglet = o; Remplir(); });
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
            g.cellSize = new Vector2(122f, 122f);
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
            couleurs = FabriqueUI.Rect("Couleurs", colonne);
            Hauteur(couleurs.gameObject, 2 * 46f + 8f);
            var gc = couleurs.gameObject.AddComponent<GridLayoutGroup>();
            gc.cellSize = new Vector2(46f, 46f);
            gc.spacing = new Vector2(8f, 8f);

            // en bas : Hasard, Terminer
            var bas = FabriqueUI.Rect("Boutons", colonne);
            Hauteur(bas.gameObject, 56f);
            var ligne = bas.gameObject.AddComponent<HorizontalLayoutGroup>();
            ligne.spacing = 14f;
            ligne.childControlWidth = true; ligne.childControlHeight = true; ligne.childForceExpandWidth = true;
            if (!essayage) BoutonTexte(bas, "Hasard", 26, () => { fiche.TirerAuHasard(Random.Range(1, int.MaxValue)); Remplir(); });
            boutonTerminer = BoutonTexte(bas, "Terminer", 26, Terminer);
        }

        // ───── contenu de l'onglet ─────

        void Remplir()
        {
            if (!grille || !fiche) return;
            var cat = fiche.catalogue;
            if (champNom && champNom.text != fiche.nom) champNom.SetTextWithoutNotify(fiche.nom);
            RemplirListeFiches();
            foreach (var (fond, o) in boutonsOnglets) fond.color = o == onglet ? StyleRanch.Brun : StyleRanch.CremeSombre;
            foreach (var (fond, o) in boutonsOnglets) fond.GetComponentInChildren<TMP_Text>().color = o == onglet ? StyleRanch.CremeClair : StyleRanch.Encre;

            Vider(grille);
            Vider(couleurs);
            tuiles.Clear();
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
            foreach (var piece in cat.PiecesDe(emplacement) ?? new GameObject[0]) Tuile(piece, cat);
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
                    if (!piece || cat.EstCowboy(piece)) break;   // un chapeau de cowboy garde ses couleurs
                    Pastille(Color.clear, true, () => { fiche.MettreCouleurVetement(emplacement, Color.clear); MarquerPastilles(); });
                    foreach (var c in ListeCouleurs(cat, emplacement) ?? new Color[0])
                    {
                        var couleur = c;
                        Pastille(c, false, () => { fiche.MettreCouleurVetement(emplacement, new Color(couleur.r, couleur.g, couleur.b, 1f)); MarquerPastilles(); });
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
            var image = piece ? cat.VignetteDe(piece) : null;
            if (image)
            {
                var vignette = FabriqueUI.Panneau(cadre.transform, "Vignette", Color.white);
                vignette.sprite = image;
                vignette.preserveAspect = true;
                FabriqueUI.Etirer(vignette.rectTransform, 8f);
            }
            else
            {
                var texte = FabriqueUI.Texte(cadre.transform, "Libelle", piece ? piece.name : "Aucun", 20, TextAnchor.MiddleCenter, StyleRanch.Encre);
                texte.font = StyleRanch.Moyenne;
                FabriqueUI.Etirer(texte.rectTransform, 6f);
            }
            var emplacement = EmplacementDe(onglet);
            bouton.onClick.AddListener(() =>
            {
                fiche.Mettre(emplacement, piece);
                MarquerTuiles();
                if (onglet == Onglet.Chapeau || onglet == Onglet.Haut || onglet == Onglet.Pantalon || onglet == Onglet.Chaussures) Remplir();
            });
            tuiles.Add((cadre, piece));
        }

        void MarquerTuiles()
        {
            var actuelle = fiche.PieceDe(EmplacementDe(onglet));
            foreach (var (cadre, piece) in tuiles) cadre.color = piece == actuelle ? StyleRanch.Or : StyleRanch.CremeClair;
        }

        void Pastille(Color couleur, bool origine, UnityEngine.Events.UnityAction action)
        {
            var cadre = StyleRanch.Arrondi(couleurs, "Pastille", StyleRanch.CremeSombre, 1f);
            cadre.raycastTarget = true;
            var bouton = cadre.gameObject.AddComponent<Button>();
            bouton.targetGraphic = cadre;
            bouton.onClick.AddListener(action);
            var dedans = StyleRanch.Arrondi(cadre.transform, "Couleur", origine ? StyleRanch.CremeClair : new Color(couleur.r, couleur.g, couleur.b, 1f), 1f);
            FabriqueUI.Etirer(dedans.rectTransform, 5f);
            if (origine)
            {
                // « couleur d'origine » : une petite croix dessinée, pas de texte
                var trait = FabriqueUI.Panneau(dedans.transform, "Trait", StyleRanch.Brun);
                FabriqueUI.Placer(trait.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 4f));
                trait.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                trait.rectTransform.anchoredPosition = Vector2.zero;
                trait.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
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
                cadre.color = choisie ? StyleRanch.Or : StyleRanch.CremeSombre;
            }
        }

        void Terminer()
        {
            flashTerminer = 0.6f;
            if (essayage) { quandTermine?.Invoke(); return; }   // la cabine se referme (la fiche d'essai n'est pas un asset)
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(fiche);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(fiche);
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
            var e = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            e.minHeight = h;
            e.preferredHeight = h;
        }

        Image BoutonTexte(Transform parent, string libelle, int taille, UnityEngine.Events.UnityAction action)
        {
            var fond = StyleRanch.Arrondi(parent, libelle, StyleRanch.Brun, 2f);
            fond.raycastTarget = true;
            var bouton = fond.gameObject.AddComponent<Button>();
            bouton.targetGraphic = fond;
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
