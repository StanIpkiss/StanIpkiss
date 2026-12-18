using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // Une conversation avec un personnage : un rectangle en bas de l'écran, avec son nom, sa réplique et les réponses
    // du joueur (un clic ; les touches du clavier ne choisissent pas). Une réponse donne la réplique suivante du personnage puis
    // disparaît de la liste ; une réponse sans suite (« Au revoir ») referme la conversation, comme [E] ou Échap.
    public class MenuDialogue : MenuFlottant
    {
        const float Largeur = 760f;

        static MenuDialogue instance;

        TMP_Text nom, replique;
        RectTransform reponses;
        // possible faux : le choix est montré GRISÉ et ne se clique pas (2026-11-13, Benjamin : « si le joueur ne peut pas faire l'action, rends
        // le choix gris » ; ex. payer la banque sans assez d'argent).
        readonly List<(string texte, Func<string> suite, bool possible)> choix = new List<(string, Func<string>, bool)>();
        readonly List<Button> boutons = new List<Button>();

        // La scène reste nette : on voit à qui l'on parle.
        protected override bool Flouter => false;

        // « suite » : ce que le personnage répond à cette réponse (null : la conversation se termine).
        public static void Ouvrir(Mains mains, string qui, string texte, params (string texte, Func<string> suite)[] reponses)
        {
            var liste = new (string, Func<string>, bool)[reponses.Length];
            for (int i = 0; i < liste.Length; i++) liste[i] = (reponses[i].texte, reponses[i].suite, true);
            var menu = Obtenir(ref instance);
            if (menu) menu.Montrer(mains, qui, texte, liste);
        }

        // La conversation se referme d'elle-même dans « secondes » (2026-11-09, PNJ : « Au revoir ! » reste 2 s puis disparaît, le
        // joueur reprend la main) ; les réponses restantes disparaissent tout de suite. À appeler depuis la « suite » d'une réponse.
        public static void FermerDans(float secondes)
        {
            if (!instance) return;
            instance.fermetureDans = secondes;
            instance.choix.Clear();
            instance.RefaireReponses();
        }

        // Ferme la conversation tout de suite (une réponse qui ouvre autre chose : un menu, un essayage…).
        // Le son de fermeture attend l'image suivante : si un autre menu s'est ouvert à la place (le commerce joue « prise » dans la même image),
        // il ne sonne pas, les deux se couvraient ; sinon (fin de conversation, joueur parti) il sonne comme d'habitude.
        public static void FermerMaintenant()
        {
            if (!Ouverte) return;
            instance.sansSonDeFermeture = true;
            instance.Fermer();
            instance.sansSonDeFermeture = false;
            instance.sonFermetureApres = Time.frameCount;
        }

        bool sansSonDeFermeture;
        int sonFermetureApres = -1;

        protected override void Update()
        {
            base.Update();
            if (sonFermetureApres < 0 || Time.frameCount <= sonFermetureApres) return;
            sonFermetureApres = -1;
            bool autreMenu = Mains && (Mains.MenuOuvert || Mains.MiniJeuEnCours);
            if (!EstOuvert && !autreMenu) SonsInterface.Fermeture();
        }

        float fermetureDans = -1f;

        // Pour un dialogue piloté par un autre système (Yarn Spinner, PNJ) : la réplique et les choix sont remplacés à chaque appel ;
        // un choix appelle quandChoisi(son numéro) sans rien fermer (c'est le pilote qui décide la suite). Sans choix : la réplique seule.
        // possibles (facultatif, un par choix) : faux = choix grisé, pas cliquable.
        public static void Afficher(Mains mains, string qui, string texte, string[] lesChoix, Action<int> quandChoisi, bool[] possibles = null)
        {
            var menu = Obtenir(ref instance);
            if (!menu) return;
            var liste = new (string, Func<string>, bool)[lesChoix?.Length ?? 0];
            for (int i = 0; i < liste.Length; i++) liste[i] = (lesChoix[i], null, possibles == null || i >= possibles.Length || possibles[i]);
            if (menu.EstOuvert || menu.enPause)
            {
                menu.nom.text = Langue.T(qui);
                menu.PoserReplique(texte);
                menu.fermetureDans = -1f;
                menu.choix.Clear();
                menu.choix.AddRange(liste);
                menu.RefaireReponses();
                menu.Regler(mains, liste.Length > 0);
            }
            else menu.Montrer(mains, qui, texte, liste);
            menu.choisiAilleurs = quandChoisi;
        }

        // La conversation est-elle en cours (à l'écran, ou cachée le temps que le joueur revienne) ? (fermée par [E] ou Échap : le pilote
        // doit s'arrêter)
        public static bool Ouverte => instance && (instance.EstOuvert || instance.enPause);

        // ───── LE JEU LIBRE PENDANT UN DIALOGUE SANS CHOIX (2026-11-30, Benjamin : « quand le joueur ne peut pas choisir, qu'il puisse se
        // déplacer, que ça ne bloque pas le gameplay ; quand il y a des questions qu'il peut choisir, là on bloque ; s'il s'éloigne de
        // l'interlocuteur, le dialogue disparaît, quand il se rapproche, il réapparaît ») ─────
        // Des choix à l'écran : BLOQUÉ (la souris libre pour cliquer, le regard arrêté, l'interface du jeu cachée, [E] / Échap ferment).
        // Une réplique seule : LIBRE (le rectangle reste, le joueur marche, regarde, frappe ; [E] sert au jeu). Pause : caché (joueur loin).
        bool bloque, enPause;

        // Bloque-t-elle le jeu en ce moment (des choix à l'écran) ?
        public static bool Bloque => instance && instance.bloque && instance.EstOuvert;

        protected override bool ToucheFerme => bloque;

        // (2026-11-30, 2e version, Benjamin : « qu'on arrête de bloquer la caméra ; quand le joueur s'éloigne, le dialogue disparaît, quand il
        // revient, il réapparaît ; et les touches 1, 2, 3, 4 pour choisir les réponses ») : PLUS JAMAIS BLOQUÉ, même avec des choix ; les
        // réponses se choisissent au clavier ([1]…[9], ChoixAuClavier). « bloquer » n'est plus utilisé (gardé si on veut y revenir).
        void Regler(Mains mains, bool bloquer)
        {
            if (bloque) { Relacher(); bloque = false; }
            if (!EstOuvert && !enPause) AfficherSansBloquer(mains);
            CacherInterface(false);
            Panneau.anchoredPosition = new Vector2(0f, HautLibre);
        }

        // Le rectangle : au-dessus de la barre d'inventaire (de 18 à 94 px), le jeu restant libre.
        const float HautLibre = 108f;

        // Des réponses à l'écran : les chiffres [1]…[9] les choisissent (l'inventaire ne les lit pas pendant ce temps).
        public static bool ChoixAuClavier => instance && instance.EstOuvert && instance.choix.Count > 0;

        static readonly UnityEngine.InputSystem.Key[] ChiffresHaut =
        {
            UnityEngine.InputSystem.Key.Digit1, UnityEngine.InputSystem.Key.Digit2, UnityEngine.InputSystem.Key.Digit3,
            UnityEngine.InputSystem.Key.Digit4, UnityEngine.InputSystem.Key.Digit5, UnityEngine.InputSystem.Key.Digit6,
            UnityEngine.InputSystem.Key.Digit7, UnityEngine.InputSystem.Key.Digit8, UnityEngine.InputSystem.Key.Digit9,
        };
        static readonly UnityEngine.InputSystem.Key[] ChiffresPave =
        {
            UnityEngine.InputSystem.Key.Numpad1, UnityEngine.InputSystem.Key.Numpad2, UnityEngine.InputSystem.Key.Numpad3,
            UnityEngine.InputSystem.Key.Numpad4, UnityEngine.InputSystem.Key.Numpad5, UnityEngine.InputSystem.Key.Numpad6,
            UnityEngine.InputSystem.Key.Numpad7, UnityEngine.InputSystem.Key.Numpad8, UnityEngine.InputSystem.Key.Numpad9,
        };

        // [1]…[9] : la réponse de ce numéro (grisée : son de refus).
        void LireChiffres()
        {
            var clavier = Keyboard.current;
            if (clavier == null || choix.Count == 0) return;
            for (int i = 0; i < choix.Count && i < 9; i++)
            {
                if (!clavier[ChiffresHaut[i]].wasPressedThisFrame && !clavier[ChiffresPave[i]].wasPressedThisFrame) continue;
                if (!choix[i].possible) { SonsInterface.Sons.commun.refus.Jouer(); return; }
                SonsInterface.Sons.commun.clic.Jouer();
                Choisir(i);
                return;
            }
        }

        // Le joueur s'éloigne (vrai) ou revient (faux) pendant une réplique sans choix : le rectangle se cache ou réapparaît ; la conversation
        // continue (Ouverte reste vrai). Sans effet quand des choix bloquent (il ne peut pas bouger).
        public static void Pause(bool loin)
        {
            if (!instance) return;
            if (loin && instance.EstOuvert) { instance.Panneau.gameObject.SetActive(false); instance.enPause = true; }
            else if (!loin && instance.enPause) { instance.Panneau.gameObject.SetActive(true); instance.enPause = false; }
        }

        Action<int> choisiAilleurs;

        // Le style (2026-11-10, Benjamin : « le marron, je trouve pas ça joli ; des bordures, blanc, quelque chose de sobre ») : un fond
        // anthracite neutre bien arrondi, UNE bordure blanche, le nom en Merriweather souligné d'un trait blanc uni, la réplique en
        // Source Sans 3 ; les réponses : lignes arrondies cerclées de blanc, numéro dans une pastille or clair, survol or clair, en fondu.
        static readonly Color Fond = new Color(0.075f, 0.08f, 0.09f, 0.9f);
        static readonly Color Blanc = new Color(0.97f, 0.97f, 0.96f);
        const float VitesseFondu = 5f;
        // Les coins du cadre (px) ; les réponses, un peu moins arrondies.
        const float RayonCadre = 26f, RayonReponse = 14f;
        // La couleur des réponses (2026-11-10, Benjamin : « un peu plus de couleurs sur les choix, en restant cohérent ») : l'or clair
        // des interfaces du ranch (StyleRanch.OrClair) pour la pastille du numéro et le survol.
        static Color Accent => StyleRanch.OrClair;

        CanvasGroup groupeReponses;

        // Un rectangle arrondi dessiné par code, à étirer : plein (trait = 0) ou seulement son contour (trait en pixels). Rayon en pixels
        // à l'écran (finesse 1). Gardé par forme.
        static readonly Dictionary<Vector3, Sprite> formes = new Dictionary<Vector3, Sprite>();

        static Sprite Forme(float rayon, float trait)
        {
            var cle = new Vector3(rayon, trait, 0f);
            if (formes.TryGetValue(cle, out var deja) && deja) return deja;
            int t = Mathf.CeilToInt(rayon * 2f + 8f);
            var pixels = new Color32[t * t];
            float demi = t / 2f - 1f - rayon;
            for (int y = 0; y < t; y++)
                for (int x = 0; x < t; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - t / 2f) - demi, qy = Mathf.Abs(y + 0.5f - t / 2f) - demi;
                    float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - rayon;
                    float a = trait <= 0f ? Mathf.Clamp01(0.5f - d) : Mathf.Clamp01(trait / 2f + 0.5f - Mathf.Abs(d + trait / 2f));
                    pixels[y * t + x] = new Color(1f, 1f, 1f, a);
                }
            var texture = new Texture2D(t, t, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply();
            float coin = rayon + 2f;
            return formes[cle] = Sprite.Create(texture, new Rect(0f, 0f, t, t), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(coin, coin, coin, coin));
        }

        static Image Arrondi(Transform parent, string nom, Color couleur, float rayon, float trait = 0f)
        {
            var image = FabriqueUI.Panneau(parent, nom, couleur);
            Habiller(image, rayon, trait);
            return image;
        }

        static void Habiller(Image image, float rayon, float trait = 0f)
        {
            image.sprite = Forme(rayon, trait);
            image.type = Image.Type.Sliced;
            image.fillCenter = trait <= 0f;
            image.pixelsPerUnitMultiplier = 1f;
        }

        static void Decor(Graphic g, float marge)
        {
            g.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var r = g.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(marge, marge);
            r.offsetMax = new Vector2(-marge, -marge);
        }

        // Pendant une conversation, l'interface du joueur (inventaire, argent, viseur…) est cachée (2026-11-10, Benjamin : « tu laisses que
        // l'interface des dialogues ») : InterfaceJeu.Masquer coupe tout son canvas ; la conversation a donc son propre canvas, par-dessus.
        bool interfaceCachee;

        void CacherInterface(bool cacher)
        {
            if (interfaceCachee == cacher) return;
            interfaceCachee = cacher;
            InterfaceJeu.Masquer(cacher);
        }

        protected override void Fermer()
        {
            if ((EstOuvert || enPause) && !sansSonDeFermeture) SonsInterface.Fermeture();
            if (signe) signe.enabled = false;   // le signe de la suite ne doit pas revenir à la prochaine conversation
            enPause = false;
            suiteMontree = suiteDemandee = false;
            if (indiceSuite) indiceSuite.SetActive(false);
            if (bloque)
            {
                bloque = false;
                base.Fermer();   // rend la souris, le regard, les mains
            }
            else Panneau.gameObject.SetActive(false);   // affiché sans bloquer : rien à rendre (un autre menu ouvert entre-temps garde sa souris)
            CacherInterface(false);
        }

        void OnDestroy() => CacherInterface(false);

        static void SonPropreCanvas(RectTransform racine)
        {
            var source = racine.GetComponentInParent<Canvas>();
            if (!source) return;
            source = source.rootCanvas;
            var objet = new GameObject("Dialogue (canvas)", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = objet.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = source.sortingOrder + 10;
            var mise = objet.GetComponent<CanvasScaler>();
            var miseSource = source.GetComponent<CanvasScaler>();
            if (miseSource)
            {
                mise.uiScaleMode = miseSource.uiScaleMode;
                mise.referenceResolution = miseSource.referenceResolution;
                mise.screenMatchMode = miseSource.screenMatchMode;
                mise.matchWidthOrHeight = miseSource.matchWidthOrHeight;
                mise.scaleFactor = miseSource.scaleFactor;
            }
            FabriqueUI.AssurerClics(canvas);
            racine.SetParent(objet.transform, false);
            FabriqueUI.Etirer(racine);
        }

        protected override void Construire(RectTransform racine)
        {
            SonPropreCanvas(racine);
            FabriqueUI.Placer(Panneau, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(Largeur, 0f));
            var fond = Panneau.GetComponent<Image>();
            if (fond)
            {
                Habiller(fond, RayonCadre);
                fond.color = Fond;
            }
            // une seule bordure blanche, bien arrondie, un peu en retrait du bord
            Decor(Arrondi(Panneau, "Bordure", new Color(1f, 1f, 1f, 0.9f), RayonCadre - 6f, 2f), 6f);

            var pile = Panneau.gameObject.AddComponent<VerticalLayoutGroup>();
            pile.padding = new RectOffset(30, 30, 22, 24);
            pile.spacing = 8f;
            pile.childControlWidth = pile.childControlHeight = true;
            pile.childForceExpandWidth = true;
            pile.childForceExpandHeight = false;
            Panneau.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            nom = FabriqueUI.Texte(Panneau, "Nom", "", 21, TextAnchor.MiddleLeft, Blanc);
            nom.font = StyleRanch.Titre;
            nom.characterSpacing = 1.5f;
            // un trait blanc uni sous le nom, sur toute la largeur
            var trait = FabriqueUI.Panneau(Panneau, "Trait", new Color(1f, 1f, 1f, 0.9f));
            var ligne = trait.gameObject.AddComponent<LayoutElement>();
            ligne.minHeight = ligne.preferredHeight = 1.5f;

            replique = FabriqueUI.Texte(Panneau, "Replique", "", 21, TextAnchor.UpperLeft, Blanc);
            replique.font = StyleRanch.Moyenne;
            replique.lineSpacing = 6f;

            reponses = FabriqueUI.Rect("Reponses", Panneau);
            groupeReponses = reponses.gameObject.AddComponent<CanvasGroup>();
            var liste = reponses.gameObject.AddComponent<VerticalLayoutGroup>();
            liste.padding = new RectOffset(0, 0, 10, 0);
            liste.spacing = 6f;
            liste.childControlWidth = liste.childControlHeight = true;
            liste.childForceExpandWidth = true;
            liste.childForceExpandHeight = false;

            // le signe de la suite : une petite pastille or clair qui respire en bas à droite tant que le PNJ attend le clic (aucun texte)
            signe = Arrondi(Panneau, "Suite", Accent, 5f);
            signe.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            signe.rectTransform.anchorMin = signe.rectTransform.anchorMax = signe.rectTransform.pivot = new Vector2(1f, 0f);
            signe.rectTransform.sizeDelta = new Vector2(10f, 10f);
            signe.rectTransform.anchoredPosition = new Vector2(-22f, 20f);
            signe.enabled = false;

            // « [E] Suivant » en haut à droite, à hauteur du nom (2026-11-30, demandé par Benjamin : « pour passer les dialogues, appuyer sur
            // E, et le marquer dans l'interface, genre E suivant » ; exception à la règle « aucun texte d'aide », accordée par lui)
            var indice = FabriqueUI.Rect("Suite (E)", Panneau);
            indice.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            indice.anchorMin = indice.anchorMax = indice.pivot = new Vector2(1f, 1f);
            indice.sizeDelta = new Vector2(150f, 28f);
            indice.anchoredPosition = new Vector2(-24f, -22f);
            var touche = Arrondi(indice, "Touche", new Color(0.12f, 0.12f, 0.13f, 0.95f), 6f);
            touche.rectTransform.anchorMin = touche.rectTransform.anchorMax = touche.rectTransform.pivot = new Vector2(1f, 0.5f);
            touche.rectTransform.sizeDelta = new Vector2(28f, 28f);
            touche.rectTransform.anchoredPosition = Vector2.zero;
            Decor(Arrondi(touche.transform, "Bord", new Color(1f, 1f, 1f, 0.85f), 6f, 1.5f), 0f);
            var lettre = FabriqueUI.Texte(touche.transform, "E", "E", 16, TextAnchor.MiddleCenter, Blanc);
            lettre.font = StyleRanch.Grasse;
            FabriqueUI.Etirer(lettre.rectTransform);
            var mot = FabriqueUI.Texte(indice, "Suivant", "Suivant", 16, TextAnchor.MiddleRight, new Color(1f, 1f, 1f, 0.8f));
            mot.font = StyleRanch.Courante;
            FabriqueUI.Etirer(mot.rectTransform);
            mot.margin = new Vector4(0f, 0f, 38f, 0f);
            foreach (var g in indice.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            indiceSuite = indice.gameObject;
            indiceSuite.SetActive(false);
        }

        Image signe;
        GameObject indiceSuite;
        bool suiteMontree, suiteDemandee;
        int imageSuite;

        // Une réplique seule attend : « [E] Suivant » s'affiche ; [E] la fait passer (PresentateurDialogueRanch). Faux : caché.
        public static void MontrerSuite(bool montrer)
        {
            if (!instance) return;
            instance.suiteMontree = montrer;
            instance.suiteDemandee = false;
            instance.imageSuite = Time.frameCount;
        }

        // [E] a été appuyé pour passer la réplique (une fois : remis à faux).
        public static bool SuiteDemandee()
        {
            if (!instance || !instance.suiteDemandee) return false;
            instance.suiteDemandee = false;
            return true;
        }

        // « [E] Suivant » est à l'écran ([E] sert alors au dialogue, pas au monde : Interaction le laisse).
        public static bool SuiteAffichee => instance && instance.suiteMontree && instance.EstOuvert && instance.choix.Count == 0;

        // Un geste à regarder à la place du rectangle (RemiseArgent : les liasses dans la main) : à redemander à CHAQUE image ; le rectangle
        // s'efface, ses touches attendent, puis il revient.
        public static void Effacer() => imageEffacee = Time.frameCount;
        static int imageEffacee = -10;
        CanvasGroup groupePanneau;

        // Le PNJ a fini sa phrase et attend le clic gauche (PresentateurDialogueRanch, 2026-11-11).
        public static void SigneSuite(bool montrer)
        {
            if (instance && instance.signe) instance.signe.enabled = montrer;
        }

        // Sans texte : pas de ligne vide entre le nom et les choix.
        void PoserReplique(string texte)
        {
            replique.text = Langue.T(texte);
            replique.gameObject.SetActive(!string.IsNullOrEmpty(texte));
        }

        void Montrer(Mains mains, string qui, string texte, (string, Func<string>, bool)[] liste)
        {
            nom.text = Langue.T(qui);
            PoserReplique(texte);
            fermetureDans = -1f;
            choisiAilleurs = null;   // un dialogue ordinaire (Ouvrir) ; Afficher le remet juste après
            choix.Clear();
            choix.AddRange(liste);
            if (signe) signe.enabled = false;   // une conversation neuve : le pilote rallume le signe quand la phrase est finie
            RefaireReponses();
            if (!EstOuvert && !enPause) { SonsInterface.Ouverture(); SousTitre.Effacer(); }   // (une seule parole à l'écran)
            // le jeu reste libre (2026-11-30)
            Regler(mains, liste.Length > 0);
        }

        // Une ligne par réponse : son numéro, puis son texte ; elle s'éclaire sous la souris.
        void RefaireReponses()
        {
            // des réponses qui arrivent (il n'y en avait pas) : en fondu
            if (groupeReponses && boutons.Count == 0 && choix.Count > 0) groupeReponses.alpha = 0f;
            foreach (var b in boutons) Destroy(b.gameObject);
            boutons.Clear();
            for (int i = 0; i < choix.Count; i++)
            {
                int index = i;
                var bouton = FabriqueUI.Bouton(reponses, $"Reponse{i + 1}", "", 19, Blanc);
                var image = (Image)bouton.targetGraphic;
                Habiller(image, RayonReponse);
                image.color = Color.white;
                // au repos : à peine teintée ; survolée : l'or clair, comme les boutons des autres interfaces
                bouton.colors = new ColorBlock
                {
                    normalColor = new Color(1f, 1f, 1f, 0.05f),
                    highlightedColor = new Color(Accent.r, Accent.g, Accent.b, 0.28f),
                    pressedColor = new Color(Accent.r, Accent.g, Accent.b, 0.42f),
                    selectedColor = new Color(1f, 1f, 1f, 0.05f),
                    disabledColor = new Color(1f, 1f, 1f, 0.02f),
                    colorMultiplier = 1f,
                    fadeDuration = 0.1f,
                };
                Decor(Arrondi(bouton.transform, "Bord", new Color(1f, 1f, 1f, 0.3f), RayonReponse, 1.5f), 0f);
                bouton.gameObject.AddComponent<LayoutElement>().minHeight = 42f;
                // le numéro dans une pastille or clair, à gauche (un repère seulement : les touches du clavier ne choisissent pas,
                // Benjamin 2026-11-10 ; on clique)
                var pastille = Arrondi(bouton.transform, "Pastille", Accent, 13f);
                pastille.rectTransform.anchorMin = pastille.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                pastille.rectTransform.pivot = new Vector2(0f, 0.5f);
                pastille.rectTransform.sizeDelta = new Vector2(26f, 26f);
                pastille.rectTransform.anchoredPosition = new Vector2(10f, 0f);
                var numero = FabriqueUI.Texte(pastille.transform, "Numero", (i + 1).ToString(), 15, TextAnchor.MiddleCenter, new Color(0.12f, 0.11f, 0.1f));
                numero.font = StyleRanch.Grasse;
                FabriqueUI.Etirer(numero.rectTransform);
                var libelle = bouton.transform.Find("Libelle").GetComponent<TMP_Text>();
                libelle.font = StyleRanch.Courante;
                libelle.alignment = TextAlignmentOptions.Left;
                libelle.margin = new Vector4(50f, 0f, 16f, 0f);
                libelle.text = Langue.T(choix[i].texte);
                boutons.Add(bouton);
                // impossible : grisé (texte, pastille, bord éteints), ni survol ni clic ; un clic dessus joue le son de refus
                if (!choix[i].possible)
                {
                    bouton.interactable = false;
                    libelle.color = new Color(1f, 1f, 1f, 0.35f);
                    pastille.color = new Color(0.55f, 0.55f, 0.55f, 0.45f);
                    numero.color = new Color(0.12f, 0.11f, 0.1f, 0.6f);
                    var bord = bouton.transform.Find("Bord");
                    if (bord) bord.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
                    var refus = bouton.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
                    var clicRefuse = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerClick };
                    clicRefuse.callback.AddListener(_ => SonsInterface.Sons.commun.refus.Jouer());
                    refus.triggers.Add(clicRefuse);
                    continue;
                }
                bouton.onClick.AddListener(() => Choisir(index));
                // ses sons (Benjamin, 2026-11-11 : « dans une interface, toujours les sons qui vont avec ») : survol, clic
                bouton.onClick.AddListener(() => SonsInterface.Sons.commun.clic.Jouer());
                var declencheur = bouton.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
                var entree = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter };
                entree.callback.AddListener(_ => SonsInterface.Sons.commun.survol.Jouer());
                declencheur.triggers.Add(entree);
            }
        }

        void Choisir(int index)
        {
            if (index < 0 || index >= choix.Count || !choix[index].possible) return;
            if (choisiAilleurs != null) { choisiAilleurs(index); return; }   // piloté ailleurs (Yarn Spinner)
            var suite = choix[index].suite;
            if (suite == null)
            {
                Fermer();
                return;
            }
            PoserReplique(suite());
            choix.RemoveAt(index);
            RefaireReponses();
        }

        protected override bool Rafraichir()
        {
            if (fermetureDans >= 0f)
            {
                fermetureDans -= Time.unscaledDeltaTime;
                if (fermetureDans < 0f) return false;   // faux : MenuFlottant referme la conversation
            }
            if (signe && signe.enabled)
            {
                float respire = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
                signe.color = new Color(Accent.r, Accent.g, Accent.b, Mathf.Lerp(0.35f, 1f, respire));
                signe.rectTransform.anchoredPosition = new Vector2(-22f, 18f + 3f * respire);
            }
            if (groupeReponses && groupeReponses.alpha < 1f)
                groupeReponses.alpha = Mathf.MoveTowards(groupeReponses.alpha, 1f, VitesseFondu * Time.unscaledDeltaTime);
            bool efface = Time.frameCount - imageEffacee is >= 0 and <= 1;
            if (!groupePanneau && efface) groupePanneau = Panneau.gameObject.AddComponent<CanvasGroup>();
            if (groupePanneau) groupePanneau.alpha = Mathf.MoveTowards(groupePanneau.alpha, efface ? 0f : 1f, VitesseFondu * Time.unscaledDeltaTime);
            if (efface) return true;
            // (2026-11-30) les touches [1]…[9] choisissent la réponse : le jeu n'est plus bloqué, il n'y a plus de souris pour cliquer
            // (avant, Benjamin 2026-11-10 : « on clique, les touches ne choisissent pas »)
            LireChiffres();
            // « [E] Suivant » : [E] fait passer la réplique (pas l'image où elle est apparue : le [E] qui a lancé la conversation)
            bool suite = SuiteAffichee;
            if (indiceSuite && indiceSuite.activeSelf != suite) indiceSuite.SetActive(suite);
            var clavier = Keyboard.current;
            if (suite && clavier != null && clavier.eKey.wasPressedThisFrame && Time.frameCount > imageSuite + 1)
            {
                suiteDemandee = true;
                SonsInterface.Sons.commun.clic.Jouer();
            }
            return true;
        }
    }
}
