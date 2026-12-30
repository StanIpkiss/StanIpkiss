using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // L'inventaire du joueur : 6 cases, choisies avec les touches 1 à 6. L'objet de la case choisie est
    // dans les mains ; la même touche le range (mains libres), une autre touche range celui-ci et sort
    // l'autre. Prendre un objet dans le monde ([E]) le met dans une case libre, en main ; le poser ou
    // le lâcher ([G]) libère sa case. Ce qu'on achète arrive dans une case libre (elle s'éclaire).
    public class InventaireJoueur : MonoBehaviour
    {
        public const int NombreCases = 6;
        static readonly Key[] Touches = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6 };
        static readonly Key[] TouchesPave = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6 };

        [SerializeField] Mains mains;
        [SerializeField] InterfaceJeu interfaceJeu;
        [Tooltip("Pour rappeler la touche qui pose ce qu'on tient.")]
        [SerializeField] ReglagesRanch reglages;
        [Tooltip("Le seau de départ : modèle des seaux achetés.")]
        [SerializeField] Seau modeleSeau;
        [Tooltip("Une bonbonne cachée, prête : modèle des bonbonnes achetées.")]
        [SerializeField] Bonbonne modeleBonbonne;
        [Tooltip("La brouette de départ : modèle des brouettes achetées (facultatif).")]
        [SerializeField] Brouette modeleBrouette;

        [Header("Interface")]
        [Tooltip("La barre des cases, en bas de l'écran (cachée pendant un geste, au PC ou en conduisant ; visible dans les magasins).")]
        [SerializeField] GameObject barre;
        [Tooltip("Le fond de chaque case (éclairé sur la case en main).")]
        [SerializeField] Image[] fondsCases;
        [Tooltip("L'image de l'objet de chaque case.")]
        [SerializeField] Image[] imagesCases;

        [Header("Images des objets")]
        [SerializeField] Sprite imageSeau;
        [SerializeField] Sprite imageBonbonne;
        [SerializeField] Sprite imageBrouette;
        [SerializeField] Sprite imageAbreuvoir;
        [SerializeField] Sprite imageAbreuvoirDouble;
        [SerializeField] Sprite imageAbreuvoirSource;
        [SerializeField] Sprite imageRatelier;

        // Débogage : le contenu des cases se choisit dans l'inspecteur, au lancement et en jeu.
        [System.Serializable]
        public struct CaseDebogage
        {
            public bool occupee;
            [Tooltip("Un terrain ne va pas dans l'inventaire : la case reste vide.")]
            public TypeObjet objet;
            [Tooltip("Eau dans le seau ou la bonbonne, graines dans un sac, œufs dans un panier (0 = vide, 1 = plein).")]
            [Range(0f, 1f)] public float remplissage;
        }

        // Débogage (inventaire, rangements) : remplit l'objet à cette part de sa contenance (0 = vide, 1 = plein) : l'eau
        // d'un seau ou d'une bonbonne, les graines d'un sac, les œufs d'un panier. Sans effet sur le reste.
        public static void Remplir(IObjetInventaire objet, float part)
        {
            switch (objet)
            {
                case Recipient recipient: recipient.RestaurerEau(part * recipient.Capacite); break;
                case SacGraines sac: sac.RestaurerQuantite(part * sac.Contenance); break;
                case Panier panier: panier.RestaurerOeufs(Mathf.RoundToInt(part * panier.Contenance)); break;
            }
        }

        [Header("Débogage")]
        [Tooltip("Remplace l'inventaire par les cases ci-dessous (aussi en jeu, à chaque modification).")]
        [SerializeField] bool deboguerCases;
        [SerializeField] CaseDebogage[] casesDebogage = new CaseDebogage[NombreCases];
        bool debogageAAppliquer;

        static readonly Color FondCase = new Color(0.05f, 0.05f, 0.05f, 0.55f);
        static readonly Color FondCaseEnMain = new Color(0.55f, 0.45f, 0.2f, 0.85f);
        static readonly Color FondCaseNouvelle = new Color(0.3f, 0.75f, 0.3f, 0.9f);

        readonly IObjetInventaire[] cases = new IObjetInventaire[NombreCases];
        readonly float[] finEclat = new float[NombreCases];
        int caseEnMain = -1;

        public IObjetInventaire EnMain => caseEnMain >= 0 ? cases[caseEnMain] : null;

#if UNITY_EDITOR
        // ───── LE JOURNAL DE L'OBJET EN MAIN (2026-12-04, Benjamin : « parfois mon panier disparaît quand je veux récupérer les œufs ; je
        // ne le voyais pas dans mes mains ») : Logs/Tests/objet_en_main.txt. Une ligne quand l'objet en main change, et quand un objet en
        // main N'EST PLUS VISIBLE (caché, plus « en main », accroché ailleurs, aucun rendu, hors de l'image), avec son dernier mouvement et
        // qui l'a fait (ObjetTenu.DerniereAction) ; une ligne quand il redevient visible. ─────
        string etatEnMain;
        object dernierEnMain;
        bool journalEnMainOuvert;

        void SurveillerObjetEnMain()
        {
            var objet = EnMain;
            if (!ReferenceEquals(objet, dernierEnMain))
            {
                // (2026-12-08, Benjamin : « quand je veux prendre les œufs, le panier disparaît » ; le journal montrait « panier → rien » sans
                // dire pourquoi) : ce qui a quitté la main dit son dernier mouvement et qui l'a fait, s'il est encore dans une case, ou détruit
                string pourquoi = "";
                if (dernierEnMain is ObjetTenu parti)
                    pourquoi = !parti ? " | l'ancien objet a été DÉTRUIT"
                        : $" | l'ancien est {(System.Array.IndexOf(cases, dernierEnMain) is int k && k >= 0 ? $"dans la case {k + 1}" : "SORTI DE L'INVENTAIRE")}, son dernier mouvement : {parti.DerniereAction}";
                else if (dernierEnMain != null && System.Array.IndexOf(cases, dernierEnMain) < 0) pourquoi = " | l'ancien est SORTI DE L'INVENTAIRE";
                NoterEnMain($"en main : {NomPour(dernierEnMain)} → {NomPour(objet)} (case {caseEnMain + 1}){pourquoi}");
                dernierEnMain = objet;
                etatEnMain = null;
            }
            // le début et la fin d'un mini-jeu (le ramassage des œufs…), avec l'état de l'objet en main et ce qui le cache à la caméra
            bool miniJeu = mains.MiniJeuEnCours;
            if (miniJeu != miniJeuNote)
            {
                miniJeuNote = miniJeu;
                NoterEnMain($"{(miniJeu ? "DÉBUT" : "fin")} d'un mini-jeu | en main : {NomPour(objet)} (case {caseEnMain + 1}){(objet is ObjetTenu t0 && t0 ? $", {VueDe(t0)}" : "")}");
            }
            var o = objet as ObjetTenu;
            string probleme = null;
            if (objet is ObjetTenu detruit && !detruit) probleme = "DÉTRUIT (toujours dans sa case)";
            else if (o)
            {
                var rendus = o.GetComponentsInChildren<Renderer>(false);
                int actifs = 0;
                foreach (var r in rendus) if (r.enabled) actifs++;
                var cam = mains.PointDeTenue ? mains.PointDeTenue.GetComponentInParent<Camera>() : null;
                if (!cam) cam = Camera.main;
                Vector3 ecran = cam ? cam.WorldToViewportPoint(o.transform.position) : new Vector3(0.5f, 0.5f, 1f);
                if (!o.gameObject.activeInHierarchy) probleme = "CACHÉ (inactif)";
                else if (!o.EnMain) probleme = "PLUS « EN MAIN » (rangé, posé ou porté ailleurs)";
                else if (o.transform.parent != mains.PointDeTenue) probleme = $"ACCROCHÉ AILLEURS que le point de tenue (parent « {(o.transform.parent ? o.transform.parent.name : "aucun")} »)";
                else if (actifs == 0) probleme = $"AUCUN RENDU ACTIF ({rendus.Length} rendus)";
                else if (ecran.z < 0.05f || ecran.x < 0f || ecran.x > 1f || ecran.y < 0f || ecran.y > 1f) probleme = $"HORS DE L'IMAGE (écran {ecran.x:0.00}, {ecran.y:0.00}, profondeur {ecran.z:0.00})";
                else if (o.transform.lossyScale.x < 0.5f || o.transform.lossyScale.x > 2f) probleme = $"MAUVAISE TAILLE (échelle {o.transform.lossyScale.x:0.###})";
                // (au ramassage : la paille, le nid, un mur…)
                else if (mains.MiniJeuEnCours && Devant(o, cam) is string devant) probleme = $"CACHÉ DERRIÈRE « {devant} »";
            }
            string etat = probleme ?? "";
            if (etat == (etatEnMain ?? "")) return;
            bool premier = etatEnMain == null;
            etatEnMain = etat;
            if (!o) { if (probleme != null) NoterEnMain($"objet en main {probleme} | mini-jeu {mains.MiniJeuEnCours}"); return; }
            if (probleme == null) { if (!premier) NoterEnMain($"{o.Nom} : de nouveau visible en main"); return; }
            Vector3 local = o.transform.localPosition;
            NoterEnMain($"{o.Nom} {probleme} | actif {o.gameObject.activeInHierarchy}, en main {o.EnMain}, position locale ({local.x:0.00}, {local.y:0.00}, {local.z:0.00}), " +
                        $"point de tenue {(mains.PointDeTenue ? mains.PointDeTenue.localPosition.ToString("F2") : "aucun")} | mini-jeu {mains.MiniJeuEnCours}, " +
                        $"véhicule {(mains.Vehicule ? "oui" : "non")}, monture {(mains.Monture ? "oui" : "non")} | joueur ({transform.position.x:0},{transform.position.z:0}) " +
                        $"| DERNIER MOUVEMENT : {o.DerniereAction}");
        }

        bool miniJeuNote;

        // Ce qui est entre la caméra et le centre de l'objet tenu (un mur, la paille du nid…) ; null : rien, on le voit.
        static string Devant(ObjetTenu o, Camera cam)
        {
            if (!cam) return null;
            var rendus = o.GetComponentsInChildren<Renderer>(false);
            if (rendus.Length == 0) return null;
            var bornes = rendus[0].bounds;
            foreach (var r in rendus) bornes.Encapsulate(r.bounds);
            Vector3 depart = cam.transform.position, vers = bornes.center - depart;
            foreach (var impact in Physics.RaycastAll(depart, vers.normalized, vers.magnitude, ~0, QueryTriggerInteraction.Ignore))
            {
                if (impact.collider.transform.IsChildOf(o.transform) || impact.collider.transform.IsChildOf(cam.transform.root)) continue;
                return $"{impact.collider.name}, à {impact.distance:0.00} m de la caméra ; le centre de l'objet à {vers.magnitude:0.00} m";
            }
            return null;
        }

        // Où est l'objet pour la caméra (pour le journal) : sa place, sa taille, ce qui le cache.
        string VueDe(ObjetTenu o)
        {
            var cam = mains.PointDeTenue ? mains.PointDeTenue.GetComponentInParent<Camera>() : null;
            if (!cam) cam = Camera.main;
            Vector3 ecran = cam ? cam.WorldToViewportPoint(o.transform.position) : Vector3.zero;
            return $"actif {o.gameObject.activeInHierarchy}, en main {o.EnMain}, parent « {(o.transform.parent ? o.transform.parent.name : "aucun")} », " +
                   $"échelle {o.transform.lossyScale.x:0.###}, écran ({ecran.x:0.00}, {ecran.y:0.00}, profondeur {ecran.z:0.00}), " +
                   $"caché par : {Devant(o, cam) ?? "rien"} | dernier mouvement : {o.DerniereAction}";
        }

        static string NomPour(object o) => o == null ? "rien" : o is Panier p ? $"panier ({p.Oeufs} œufs)" : o is IObjetInventaire i ? i.Type.ToString() : o.ToString();

        void NoterEnMain(string quoi)
        {
            const string Journal = "Logs/Tests/objet_en_main.txt";
            string ligne = $"[{Time.timeSinceLevelLoad:0.00} s] {quoi}";
            try
            {
                if (!journalEnMainOuvert)
                {
                    journalEnMainOuvert = true;
                    System.IO.Directory.CreateDirectory("Logs/Tests");
                    System.IO.File.WriteAllText(Journal, $"Objet en main — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");
                }
                System.IO.File.AppendAllText(Journal, ligne + "\n");
            }
            catch (System.Exception) { }
            if (ligne.Contains("DERNIER MOUVEMENT")) Debug.LogWarning("Ranch : objet en main : " + ligne, this);
        }
#endif
        Key toucheLacher => reglages ? reglages.toucheLacherSeau : Key.G;
        public int CaseEnMain => caseEnMain;
        public IReadOnlyList<IObjetInventaire> Cases => cases;
        public int CasesLibres
        {
            get
            {
                int n = 0;
                foreach (var objet in cases) if (objet == null) n++;
                return n;
            }
        }
        public bool APlace => CasesLibres > 0;
        public bool Contient(IObjetInventaire objet) => System.Array.IndexOf(cases, objet) >= 0;

        // La touche de la case d'un objet (pour les messages : « Range le seau [1] »).
        public string Touche(IObjetInventaire objet) => (System.Array.IndexOf(cases, objet) + 1).ToString();

        // Le joueur a-t-il un objet de ce type, dans l'inventaire, dans un rangement (coffre…) ou posé dans le monde ?
        public bool Possede(TypeObjet type)
        {
            foreach (var objet in cases) if (objet != null && objet.Type == type) return true;
            foreach (var stockage in Stockage.Tous) if (stockage.Contient(type)) return true;
            foreach (var employe in Employe.Tous) if (employe.Seau && employe.Seau.Type == type) return true;
            foreach (var recipient in Recipient.Tous) if (recipient.Type == type && recipient.EstPose) return true;
            foreach (var brouette in Brouette.Toutes) if (brouette.Type == type && brouette.gameObject.activeSelf) return true;
            return false;
        }

        void Awake()
        {
            // Les modèles servent à créer les objets achetés : sans eux, l'achat (ou le chargement) échoue.
            if (!modeleSeau) Debug.LogError("Ranch : InventaireJoueur n'a pas de modèle de seau. " +
                                            "Menu « Ranch > Mettre à jour les prefabs et les scènes ».", this);
            var r = reglages ? reglages : ReglagesRanch.Charges;
            if (!modeleBonbonne && !(r && r.modeleBonbonne)) Debug.LogError("Ranch : InventaireJoueur n'a pas de modèle de bonbonne. " +
                                                "Menu « Ranch > Mettre à jour les prefabs et les scènes ».", this);
            RetrouverBarre();
        }

        // Liens vers la barre perdus dans la scène (réglage du prefab Joueur qui ne s'applique plus) : on la retrouve
        // dans l'interface (l'objet « Inventaire » et ses cases Case1…Case6) plutôt que de lancer une erreur à chaque image.
        void RetrouverBarre()
        {
            if (!interfaceJeu) interfaceJeu = FindAnyObjectByType<InterfaceJeu>(FindObjectsInactive.Include);
            bool casesOk = fondsCases != null && fondsCases.Length == NombreCases && System.Array.TrueForAll(fondsCases, f => f)
                           && imagesCases != null && imagesCases.Length == NombreCases && System.Array.TrueForAll(imagesCases, i => i);
            if (barre && casesOk) return;

            Transform trouvee = barre ? barre.transform : null;
            if (!trouvee)
                foreach (var rect in FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (rect.name == "Inventaire" && rect.Find("Case1")) { trouvee = rect; break; }
            if (!trouvee)
            {
                Debug.LogError("Ranch : InventaireJoueur ne trouve pas la barre d'inventaire (objet « Inventaire » avec Case1…Case6 " +
                               "dans l'interface) : reconstruis la scène (menu Ranch).", this);
                enabled = false;
                return;
            }
            barre = trouvee.gameObject;
            fondsCases = new Image[NombreCases];
            imagesCases = new Image[NombreCases];
            for (int i = 0; i < NombreCases; i++)
            {
                var fond = trouvee.Find($"Case{i + 1}");
                fondsCases[i] = fond ? fond.GetComponent<Image>() : null;
                var image = fond ? fond.Find("Image") : null;
                imagesCases[i] = image ? image.GetComponent<Image>() : null;
            }
            Debug.LogWarning("Ranch : InventaireJoueur avait perdu ses liens vers la barre d'inventaire (dans la scène) : " +
                             "retrouvés au lancement.", this);
        }

        void Start()
        {
            // Au départ, le seau est en main : il occupe la première case.
            if (mains.Recipient && mains.Recipient.EnMain && !Contient(mains.Recipient))
            {
                cases[0] = mains.Recipient;
                caseEnMain = 0;
            }
            debogageAAppliquer = deboguerCases;
        }

        // Le tutoriel décide de ce que le joueur a : les cases de débogage ne s'appliquent pas pendant cette partie
        // (le réglage du prefab n'est pas modifié). Vrai si elles étaient cochées.
        public bool IgnorerDebogage()
        {
            bool etaitCoche = deboguerCases;
            deboguerCases = false;
            debogageAAppliquer = false;
            return etaitCoche;
        }

        // Modifié dans l'inspecteur : appliqué à la prochaine image (créer des objets ici est interdit).
        void OnValidate()
        {
            if (casesDebogage == null || casesDebogage.Length != NombreCases)
                System.Array.Resize(ref casesDebogage, NombreCases);
            if (Application.isPlaying && deboguerCases) debogageAAppliquer = true;
        }

        // Chaque case garde son objet s'il est déjà du bon type, sinon en reçoit un neuf.
        // Les objets retirés sont simplement rangés (cachés).
        void AppliquerDebogage()
        {
            debogageAAppliquer = false;
            var nouvelles = new IObjetInventaire[NombreCases];
            for (int i = 0; i < NombreCases; i++)
            {
                var voulu = casesDebogage[i];
                if (!voulu.occupee) continue;
                var actuel = cases[i];
                if (voulu.objet == TypeObjet.Terrain)
                    Debug.LogWarning("Inventaire (débogage) : un terrain ne va pas dans l'inventaire (il s'installe depuis le PC).");
                else if (actuel != null && actuel.Type == voulu.objet)
                    nouvelles[i] = actuel;
                else if ((voulu.objet == TypeObjet.Brouette || voulu.objet == TypeObjet.BrouetteMoyenne) && !NouvelleBrouettePossible)
                    Debug.LogWarning("Inventaire (débogage) : pas de brouette modèle dans cette scène.");
                else
                    nouvelles[i] = Nouveau(voulu.objet);
                if (nouvelles[i] != null) Remplir(nouvelles[i], voulu.remplissage);
            }
            int enMain = caseEnMain;
            RangerEnMain();
            foreach (var objet in cases)
                if (objet != null && System.Array.IndexOf(nouvelles, objet) < 0) objet.Ranger();
            Restaurer(nouvelles, enMain);
        }

        void Update()
        {
#if UNITY_EDITOR
            SurveillerObjetEnMain();
#endif
            if (debogageAAppliquer && !mains.Occupe) AppliquerDebogage();
            // À cheval, l'inventaire reste ouvert (prendre le lasso en selle) ; au volant, non.
            bool libre = !mains.Occupe && !mains.Vehicule;
            // Pas encore expliqué dans le tutoriel (ActionsJoueur) : ni barre ni touches.
            barre.SetActive(ActionsJoueur.Inventaire && !mains.Vehicule && (libre || mains.MenuOuvert));
            if (libre && !mains.MenuOuvert && ActionsJoueur.Inventaire) LireTouches();
            for (int i = 0; i < NombreCases; i++)
            {
                fondsCases[i].color = Time.time < finEclat[i] ? FondCaseNouvelle : i == caseEnMain ? FondCaseEnMain : FondCase;
                imagesCases[i].sprite = Image(cases[i]);
                imagesCases[i].enabled = cases[i] != null;
                if (fondsCases[i]) MettreCompteurDeLaCase(i);
            }
        }

        // Le compteur de chaque case de la barre, sans rien chercher ni fabriquer à chaque image : la pastille est cherchée une fois par case
        // (Transform.Find), son texte et les nombres affichés sont gardés ; le texte « 3/10 » n'est refait que si le nombre change.
        // Même résultat que MettreCompteur (utilisé par MenuStockage, qui garde sa version).
        readonly Transform[] blocsCompteur = new Transform[NombreCases];
        readonly TextMeshProUGUI[] textesCompteur = new TextMeshProUGUI[NombreCases];
        readonly bool[] blocCherche = new bool[NombreCases];
        readonly int[] oeufsAffiches = FabriquerMoinsUn();
        readonly int[] contenancesAffichees = FabriquerMoinsUn();

        static int[] FabriquerMoinsUn()
        {
            var t = new int[NombreCases];
            for (int i = 0; i < t.Length; i++) t[i] = -1;
            return t;
        }

        void MettreCompteurDeLaCase(int i)
        {
            var caseFond = fondsCases[i].transform;
            var panier = cases[i] as Panier;
            var bloc = blocsCompteur[i];
            if (!bloc && !blocCherche[i])
            {
                blocCherche[i] = true;
                bloc = blocsCompteur[i] = caseFond.Find(NomCompteur);
            }
            if (panier == null)
            {
                if (bloc && bloc.gameObject.activeSelf) bloc.gameObject.SetActive(false);
                return;
            }
            if (!bloc)
            {
                bloc = blocsCompteur[i] = CreerCompteur(caseFond);
                textesCompteur[i] = null;
                oeufsAffiches[i] = contenancesAffichees[i] = -1;
            }
            if (!bloc.gameObject.activeSelf) bloc.gameObject.SetActive(true);
            if (bloc.GetSiblingIndex() != caseFond.childCount - 1) bloc.SetAsLastSibling();   // (par-dessus l'icône)
            int oeufs = panier.Oeufs, contenance = panier.Contenance;
            if (oeufs == oeufsAffiches[i] && contenance == contenancesAffichees[i]) return;
            var t = textesCompteur[i];
            if (!t) t = textesCompteur[i] = bloc.GetComponentInChildren<TextMeshProUGUI>(true);
            if (!t) return;
            string texte = $"{oeufs}/{contenance}";
            if (t.text != texte) t.text = texte;
            oeufsAffiches[i] = oeufs;
            contenancesAffichees[i] = contenance;
        }

        // ───── Le compteur d'une case (2026-12-03, Benjamin : « le nombre d'œufs du panier sur son icône, genre x/x ») : au centre de la
        // case, taille 23 (Benjamin), sur une PASTILLE foncée en travers de la case (« on ne voit rien » : le chiffre se perdait dans le dessin
        // du panier) ; créé à la première utilisation ; caché pour les autres objets. Un nombre trop long se réduit (jusqu'à 14).
        // Partout où un objet est dans une case : la barre d'inventaire, les coffres et rangements (MenuStockage). ─────
        static readonly Color FondCompteur = new Color(0.12f, 0.08f, 0.05f, 0.82f);
        const string NomCompteur = "Compteur";

        // Ce que la case affiche par-dessus l'icône de cet objet (null : rien) : les œufs d'un panier.
        public static string TexteCompteur(IObjetInventaire objet) => objet is Panier panier ? $"{panier.Oeufs}/{panier.Contenance}" : null;

        public static void MettreCompteur(Transform caseFond, IObjetInventaire objet)
        {
            if (!caseFond) return;
            string texte = TexteCompteur(objet);
            var bloc = caseFond.Find(NomCompteur);
            if (!bloc)
            {
                if (texte == null) return;
                bloc = CreerCompteur(caseFond);
            }
            bool montre = texte != null;
            if (bloc.gameObject.activeSelf != montre) bloc.gameObject.SetActive(montre);
            if (!montre) return;
            if (bloc.GetSiblingIndex() != caseFond.childCount - 1) bloc.SetAsLastSibling();   // (par-dessus l'icône)
            var t = bloc.GetComponentInChildren<TextMeshProUGUI>(true);
            if (t && t.text != texte) t.text = texte;
        }

        static Transform CreerCompteur(Transform caseFond)
        {
            // la pastille : toute la largeur de la case, 30 de haut, au centre
            var pastille = new GameObject(NomCompteur, typeof(RectTransform));
            var rect = (RectTransform)pastille.transform;
            rect.SetParent(caseFond, false);
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(-4f, 30f);
            rect.anchoredPosition = Vector2.zero;
            var fond = pastille.AddComponent<Image>();
            fond.color = FondCompteur;
            fond.raycastTarget = false;
            var objet = new GameObject("Texte", typeof(RectTransform));
            var rectTexte = (RectTransform)objet.transform;
            rectTexte.SetParent(rect, false);
            rectTexte.anchorMin = Vector2.zero;
            rectTexte.anchorMax = Vector2.one;
            rectTexte.offsetMin = new Vector2(2f, 0f);
            rectTexte.offsetMax = new Vector2(-2f, 0f);
            var t = objet.AddComponent<TextMeshProUGUI>();
            t.font = StyleRanch.Grasse;
            t.enableAutoSizing = true;
            t.fontSizeMax = 23f;
            t.fontSizeMin = 14f;
            t.fontSize = 23f;
            t.alignment = TextAlignmentOptions.Center;
            t.color = Color.white;
            t.raycastTarget = false;
            return rect;
        }

        // L'image du seau (pour les boutiques).
        public Sprite ImageSeau => imageSeau;
        // L'image d'un objet de ce type (pour les boutiques : bonbonne, brouette…).
        public Sprite ImageDe(TypeObjet type) => Image(new ObjetAPoser(type, 0));

        // Les objets tenus (panier, sacs) portent leur image (prise sur leur prefab).
        public Sprite Image(IObjetInventaire objet) => objet is ObjetTenu tenu ? tenu.Image : objet is ObjetTransportable affaire ? affaire.Image : objet?.Type switch
        {
            TypeObjet.Seau => imageSeau,
            TypeObjet.Bonbonne => imageBonbonne,
            TypeObjet.Brouette or TypeObjet.BrouetteMoyenne => imageBrouette,
            TypeObjet.AbreuvoirSimple => imageAbreuvoir,
            TypeObjet.AbreuvoirDouble => imageAbreuvoirDouble ? imageAbreuvoirDouble : imageAbreuvoir,
            TypeObjet.AbreuvoirSource => imageAbreuvoirSource ? imageAbreuvoirSource : imageAbreuvoir,
            TypeObjet.GrandRatelier => imageRatelier,
            TypeObjet.AbreuvoirPouleSimple or TypeObjet.AbreuvoirPouleMoyen or TypeObjet.AbreuvoirPouleGrand =>
                reglages ? reglages.ImageAbreuvoirPoule(ReglagesRanch.RangAbreuvoirPoule(objet.Type)) : null,
            TypeObjet.MangeoireSimple or TypeObjet.MangeoireMoyenne or TypeObjet.MangeoireGrande =>
                reglages ? reglages.ImageMangeoire(ReglagesRanch.RangMangeoire(objet.Type)) : null,
            TypeObjet.CoffrePetit or TypeObjet.Coffre or TypeObjet.CoffreGrand =>
                reglages ? reglages.ImageCoffre(ReglagesRanch.RangCoffre(objet.Type)) : null,
            TypeObjet.Poule => reglages ? reglages.imagePoule : null,
            _ => null,
        };

        void LireTouches()
        {
            var clavier = Keyboard.current;
            if (clavier == null) return;
            // (2026-11-30) des réponses de dialogue à l'écran : les chiffres choisissent la réponse, pas la case
            if (MenuDialogue.ChoixAuClavier) return;
            for (int i = 0; i < NombreCases; i++)
                if (clavier[Touches[i]].wasPressedThisFrame || clavier[TouchesPave[i]].wasPressedThisFrame)
                {
                    Choisir(i);
                    return;
                }
        }

        // La touche d'une case : la même range l'objet en main, une autre sort celui de sa case.
        public void Choisir(int index)
        {
            if (mains.Pancarte) return;
            if (mains.PouleTenue)
            {
                interfaceJeu.AfficherMessage("Les mains sont prises par la poule : pose-la d'abord");
                return;
            }
            if (mains.Tuyau)
            {
                interfaceJeu.AfficherMessage("Les mains sont prises par le tuyau de la citerne");
                return;
            }
            if (mains.Porte)
            {
                interfaceJeu.AfficherMessage($"Les mains sont prises par {mains.Porte.Nom}");
                return;
            }
            if (index == caseEnMain)
            {
                RangerEnMain();
                return;
            }
            if (cases[index] != null && cases[index] is not Lasso && mains.BeteMenee)   // (le lasso : pour en prendre une autre, 2026-12-17)
            {
                interfaceJeu.AfficherMessage($"Les mains sont prises par le licol de {mains.BeteMenee.Nom}");
                return;
            }
            RangerEnMain();
            if (cases[index] == null) return;
            caseEnMain = index;
            cases[index].Sortir(mains);
        }

        void RangerEnMain()
        {
            if (caseEnMain < 0) return;
            cases[caseEnMain]?.Ranger();   // (une case « en main » déjà vide : rien à ranger ; erreur vue le 2026-11-28 au débogage de l'inventaire)
            caseEnMain = -1;
        }

        // Prend un objet du monde : ce qu'on tenait est rangé, l'objet va dans une case libre, en main.
        public bool Prendre(IObjetInventaire objet)
        {
            int libre = System.Array.IndexOf(cases, null);
            if (libre < 0 || objet.Type == TypeObjet.Terrain) return false;
            RangerEnMain();
            cases[libre] = objet;
            caseEnMain = libre;
            objet.Sortir(mains);
            return true;
        }

        // Un objet acheté : rangé dans la première case libre, qui s'éclaire un moment (sauf « eclairer » faux : objet
        // repris d'un coffre). Faux si l'inventaire est plein.
        // Un terrain n'y va jamais : il attend dans une propriété (voir ZoneRanch).
        public bool Ajouter(IObjetInventaire objet, bool eclairer = true)
        {
            int libre = System.Array.IndexOf(cases, null);
            if (objet == null || libre < 0 || objet.Type == TypeObjet.Terrain) return false;
            cases[libre] = objet;
            objet.Ranger();
            if (eclairer) finEclat[libre] = Time.time + 1.5f;
            return true;
        }

        // Menu d'un rangement (MenuStockage) : met cet objet (ou rien) dans la case i et rend celui qui y était.
        // Celui qu'on avait en main est d'abord rangé.
        public IObjetInventaire Remplacer(int i, IObjetInventaire objet)
        {
            if (i == caseEnMain) RangerEnMain();
            var ancien = cases[i];
            cases[i] = objet;
            objet?.Ranger();
            return ancien;
        }

        // Les cases de la barre : le menu d'un rangement s'en sert pour le glisser-déposer.
        public Image FondDeCase(int i) => fondsCases[i];
        public Image ImageDeCase(int i) => imagesCases[i];

        // L'objet est posé, lâché ou installé dans le monde : sa case se libère.
        public void Retirer(IObjetInventaire objet)
        {
            int index = System.Array.IndexOf(cases, objet);
            if (index < 0) return;
            cases[index] = null;
            if (caseEnMain == index) caseEnMain = -1;
        }

        // (rien pendant le chargement d'une sauvegarde : les étapes du tutoriel passées d'office ne s'annoncent pas)
        public void Annoncer(string message)
        {
            if (!Sauvegarde.Reprise) interfaceJeu.AfficherMessage(message);
        }
        public void Annoncer(string message, float secondes)
        {
            if (!Sauvegarde.Reprise) interfaceJeu.AfficherMessage(message, secondes);
        }

        // ───── Les objets achetés : un nouvel exemplaire, sur le modèle de départ ─────

        // Null si le modèle manque (signalé au lancement).
        public Recipient NouveauRecipient(TypeObjet type)
        {
            if (type == TypeObjet.Bonbonne && !modeleBonbonne) PreparerModeleBonbonne();
            Recipient modele = type == TypeObjet.Bonbonne ? modeleBonbonne : modeleSeau;
            return modele ? modele.Copier() : null;
        }

        // (2026-12-08, Benjamin : « la bonbonne, je peux pas l'acheter, elle ne va pas dans mon inventaire ») : le prefab Joueur n'a pas de
        // bonbonne cachée (modeleBonbonne vide), l'achat était rendu. Sa bonbonne cachée, prête, est alors faite une fois depuis le prefab
        // des réglages (Prefabs/Objets/Bonbonne), au point de tenue des mains comme le seau de départ.
        void PreparerModeleBonbonne()
        {
            var r = reglages ? reglages : ReglagesRanch.Charges;
            if (!r || !r.modeleBonbonne) return;
            var parent = mains ? mains.PointDeTenue : modeleSeau ? modeleSeau.transform.parent : null;
            var cachee = Instantiate(r.modeleBonbonne, parent);
            cachee.name = r.modeleBonbonne.name;
            cachee.Ranger();
            modeleBonbonne = cachee;
        }

        bool NouvelleBrouettePossible
        {
            get
            {
                var r = reglages ? reglages : ReglagesRanch.Charges;
                return modeleBrouette || (r && r.modeleBrouette) || Brouette.Toutes.Count > 0;
            }
        }

        // (2026-12-04) le modèle du joueur, sinon celui des réglages (prefab Objets/Brouette : la carte principale n'a pas de brouette de
        // départ ; sans lui, une brouette sauvée n'était pas recréée au chargement), sinon une brouette de la scène.
        public Brouette NouvelleBrouette(bool moyenne)
        {
            var r = reglages ? reglages : ReglagesRanch.Charges;
            var modele = modeleBrouette ? modeleBrouette : r && r.modeleBrouette ? r.modeleBrouette : null;
            if (!modele) foreach (var b in Brouette.Toutes) if (b) { modele = b; break; }
            return modele ? modele.Copier(moyenne) : null;
        }

        // Un objet neuf copié d'un objet de la scène (posé, rangé ou en main). Null s'il n'y en a aucun : poser son prefab dans la scène.
        // (Dans l'éditeur, pour le débogage : son prefab, cherché par son nom dans Assets/Ranch/Prefabs.)
        T NouveauDepuisLaScene<T>(System.Collections.Generic.IReadOnlyList<T> dansLaScene, string nomPrefab, System.Func<T, T> copier, string absent)
            where T : Component
        {
            if (dansLaScene.Count > 0) return copier(dansLaScene[0]);
#if UNITY_EDITOR
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Prefab " + nomPrefab, new[] { "Assets/Ranch/Prefabs" }))
            {
                var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                if (prefab) return copier(prefab);
            }
#endif
            Debug.LogWarning(absent, this);
            return null;
        }

        // Un panier vide (poser le prefab Prefabs/Objets/Panier dans la scène s'il n'y en a aucun).
        public Panier NouveauPanier() => NouveauDepuisLaScene(Panier.Tous, "Panier", p => p.Copier(),
            "Ranch : aucun panier dans la scène pour en créer un autre (pose le prefab Prefabs/Objets/Panier).");

        // Une cigarette neuve (prefab Prefabs/Objets/Cigarette, créé par « Ranch > Créer le prefab de la cigarette »).
        public Cigarette NouvelleCigarette() => NouveauDepuisLaScene(Cigarette.Toutes, "Cigarette", c => c.Copier(),
            "Ranch : aucune cigarette dans la scène pour en créer une autre (pose le prefab Prefabs/Objets/Cigarette, créé par le menu « Ranch > Créer le prefab de la cigarette »).");

        // Un lasso neuf (prefab Prefabs/Objets/Lasso, posé par « Ranch > Mettre à jour les prefabs et les scènes »).
        public Lasso NouveauLasso() => NouveauDepuisLaScene(Lasso.Tous, "Lasso", l => l.Copier(),
            "Ranch : aucun lasso dans la scène pour en créer un autre (pose le prefab Prefabs/Objets/Lasso, avec « Ranch > Mettre à jour les prefabs et les scènes »).");

        // Un pistolet neuf, chargeur plein (prefab Prefabs/Objets/Pistolet, « Créer le prefab du pistolet » ; ou ReglagesRanch.prefabPistolet
        // dans un jeu construit, où l'on ne cherche pas dans les dossiers).
        public Pistolet NouveauPistolet()
        {
            if (reglages && reglages.prefabPistolet) return reglages.prefabPistolet.Copier();
            return NouveauDepuisLaScene(Pistolet.Tous, "Pistolet", p => p.Copier(),
                "Ranch : aucun pistolet pour en créer un (Outils et debug › « Créer le prefab du pistolet »).");
        }

        // Un sac de graines neuf de ce type : le prefab des réglages, sinon un sac de ce type déjà dans la scène,
        // sinon (dans l'éditeur seulement, pour le débogage) son prefab dans Assets/Ranch/Prefabs. Null s'il n'y en a pas.
        public SacGraines NouveauSac(TypeObjet type)
        {
            var modele = reglages ? reglages.SacDeType(type) : null;
            if (!modele)
                foreach (var sac in SacGraines.Tous)
                    if (sac.Type == type) { modele = sac; break; }
#if UNITY_EDITOR
            if (!modele)
                foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Prefab SacGraines", new[] { "Assets/Ranch/Prefabs" }))
                {
                    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<SacGraines>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                    if (prefab && prefab.Type == type) { modele = prefab; break; }
                }
#endif
            if (modele) return modele.Nouveau();
            Debug.LogWarning($"Ranch : aucun sac « {ObjetAPoser.Nom(type)} » trouvé : lance « Ranch > Mettre à jour les prefabs et les scènes » " +
                             "(elle crée les sacs de graines et les met dans les réglages).", this);
            return null;
        }

        public IObjetInventaire Nouveau(TypeObjet type, int niveau = 0) => type switch
        {
            TypeObjet.Seau or TypeObjet.Bonbonne => NouveauRecipient(type),
            TypeObjet.Brouette => NouvelleBrouette(false),
            TypeObjet.BrouetteMoyenne => NouvelleBrouette(true),
            TypeObjet.Panier => NouveauPanier(),
            TypeObjet.SacGraines5 or TypeObjet.SacGraines10 or TypeObjet.SacGraines20 => NouveauSac(type),
            TypeObjet.Cigarette => NouvelleCigarette(),
            TypeObjet.Lasso => NouveauLasso(),
            TypeObjet.Selle or TypeObjet.TuyauArrosage or TypeObjet.Brosse or TypeObjet.Licol or TypeObjet.Longe or TypeObjet.Fourche or TypeObjet.FerAMarquer or TypeObjet.Faux or TypeObjet.Marteau => NouvelObjetTenu(type),
            TypeObjet.Pistolet => NouveauPistolet(),
            _ => new ObjetAPoser(type, niveau),
        };

        // Un objet tenu neuf de ce type (selle, tuyau, brosse, licol, longe ; avant le 2026-10-30, ils devenaient de simples « objets à poser » et ne
        // marchaient pas, par exemple depuis les cases de débogage) : dans l'éditeur, son prefab (Assets/Ranch/Prefabs, un ObjetTenu de ce type) ; sinon un
        // exemplaire libre de la scène (posé par terre, pas sur un cheval ni attaché), copié. Rangé ; null s'il n'y en a aucun.
        ObjetTenu NouvelObjetTenu(TypeObjet type)
        {
            ObjetTenu modele = null;
            // (audit 2026-12-02) d'abord les modèles des réglages (ReglagesRanch.modelesObjetsTenus) : hors de l'éditeur, il n'y a pas
            // d'AssetDatabase, et un achat dépendait d'un exemplaire posé dans la scène
            var r = ReglagesRanch.Charges;
            if (r && r.modelesObjetsTenus != null)
                foreach (var m in r.modelesObjetsTenus) if (m && m.Type == type) { modele = m; break; }
#if UNITY_EDITOR
            if (!modele)
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Ranch/Prefabs/Objets" }))
            {
                var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<ObjetTenu>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                if (prefab && prefab.Type == type) { modele = prefab; break; }
            }
#endif
            if (!modele)
                foreach (var o in FindObjectsByType<ObjetTenu>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (o.Type == type && o.EstPose && !(o is Longe longe && longe.Cheval) && !(o is Selle selle && selle.Porteur)) { modele = o; break; }
            if (!modele)
            {
                Debug.LogWarning($"Ranch : aucun modèle de « {ObjetAPoser.Nom(type)} » (ni prefab dans Assets/Ranch/Prefabs/Objets, ni exemplaire posé dans la scène).", this);
                return null;
            }
            var copie = Instantiate(modele);
            copie.name = modele.name;
            copie.Ranger();
            return copie;
        }

        // Sauvegarde : remplace tout le contenu (les objets sont déjà prêts, rangés).
        // AU VOLANT, LES MAINS SONT LIBRES (2026-11-16, Benjamin : « revenu dans la save, le joueur a un objet dans la main ») : l'objet
        // tenu est rangé en montant et repris en descendant. La sauvegarde garde sa case (CaseASauver).
        int caseAvantVehicule = -1;
        public int CaseASauver => caseEnMain >= 0 ? caseEnMain : caseAvantVehicule;

        public void RangerPourMonter()
        {
            if (caseEnMain < 0) return;
            caseAvantVehicule = caseEnMain;
            RangerEnMain();
        }

        public void ReprendreEnDescendant()
        {
            int c = caseAvantVehicule;
            caseAvantVehicule = -1;
            if (c < 0 || caseEnMain >= 0 || cases[c] == null) return;
            caseEnMain = c;
            cases[c].Sortir(mains);
        }

        public void Restaurer(IObjetInventaire[] objets, int enMain)
        {
            caseAvantVehicule = -1;
            RangerEnMain();
            for (int i = 0; i < NombreCases; i++) cases[i] = i < objets.Length ? objets[i] : null;
            foreach (var objet in cases) objet?.Ranger();
            if (enMain >= 0 && enMain < NombreCases && cases[enMain] != null)
            {
                caseEnMain = enMain;
                cases[enMain].Sortir(mains);
            }
        }
    }
}
