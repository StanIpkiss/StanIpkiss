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
        [Tooltip("Le nom de l'objet en main, au-dessus de la barre.")]
        [SerializeField] TMP_Text texteEnMain;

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
            [Tooltip("Eau dans le seau ou la bonbonne, graines dans un sac (0 = vide, 1 = plein).")]
            [Range(0f, 1f)] public float remplissage;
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

        // Le joueur a-t-il un objet de ce type, dans l'inventaire ou posé dans le monde ?
        public bool Possede(TypeObjet type)
        {
            foreach (var objet in cases) if (objet != null && objet.Type == type) return true;
            foreach (var recipient in Recipient.Tous) if (recipient.Type == type && recipient.EstPose) return true;
            foreach (var brouette in Brouette.Toutes) if (brouette.Type == type && brouette.gameObject.activeSelf) return true;
            return false;
        }

        void Awake()
        {
            // Les modèles servent à créer les objets achetés : sans eux, l'achat (ou le chargement) échoue.
            if (!modeleSeau) Debug.LogError("Ranch : InventaireJoueur n'a pas de modèle de seau. " +
                                            "Menu « Ranch > Migrations > Réparer les liens du seau et de la bonbonne ».", this);
            if (!modeleBonbonne) Debug.LogError("Ranch : InventaireJoueur n'a pas de modèle de bonbonne. " +
                                                "Menu « Ranch > Migrations > Réparer les liens du seau et de la bonbonne ».", this);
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
                else if ((voulu.objet == TypeObjet.Brouette || voulu.objet == TypeObjet.BrouetteMoyenne) && !modeleBrouette)
                    Debug.LogWarning("Inventaire (débogage) : pas de brouette modèle dans cette scène.");
                else
                    nouvelles[i] = Nouveau(voulu.objet);
                if (nouvelles[i] is Recipient recipient) recipient.RestaurerEau(voulu.remplissage * recipient.Capacite);
                if (nouvelles[i] is SacGraines sac) sac.RestaurerQuantite(voulu.remplissage * sac.Contenance);
            }
            int enMain = caseEnMain;
            RangerEnMain();
            foreach (var objet in cases)
                if (objet != null && System.Array.IndexOf(nouvelles, objet) < 0) objet.Ranger();
            Restaurer(nouvelles, enMain);
        }

        void Update()
        {
            if (debogageAAppliquer && !mains.Occupe) AppliquerDebogage();
            bool libre = !mains.Occupe && !mains.Vehicule;
            barre.SetActive(!mains.Vehicule && (libre || mains.MenuOuvert));
            if (libre && !mains.MenuOuvert) LireTouches();
            for (int i = 0; i < NombreCases; i++)
            {
                fondsCases[i].color = Time.time < finEclat[i] ? FondCaseNouvelle : i == caseEnMain ? FondCaseEnMain : FondCase;
                imagesCases[i].sprite = Image(cases[i]);
                imagesCases[i].enabled = cases[i] != null;
            }
            texteEnMain.text = EnMain switch
            {
                null => "",
                Panier panier => $"Panier {panier.Oeufs}/{panier.Contenance} œufs    [{toucheLacher}] poser",
                SacGraines sac => $"Sac de graines · {sac.Quantite:0.#} / {sac.Contenance:0} kg    [{toucheLacher}] poser",
                Recipient or Brouette => $"{ObjetAPoser.Nom(EnMain)}    [{toucheLacher}] poser",
                _ => ObjetAPoser.Nom(EnMain),
            };
        }

        // Les objets tenus (panier, sacs) portent leur image (prise sur leur prefab).
        public Sprite Image(IObjetInventaire objet) => objet is ObjetTenu tenu ? tenu.Image : objet?.Type switch
        {
            TypeObjet.Seau => imageSeau,
            TypeObjet.Bonbonne => imageBonbonne,
            TypeObjet.Brouette or TypeObjet.BrouetteMoyenne => imageBrouette,
            TypeObjet.AbreuvoirSimple => imageAbreuvoir,
            TypeObjet.AbreuvoirDouble => imageAbreuvoirDouble ? imageAbreuvoirDouble : imageAbreuvoir,
            TypeObjet.AbreuvoirSource => imageAbreuvoirSource ? imageAbreuvoirSource : imageAbreuvoir,
            TypeObjet.GrandRatelier => imageRatelier,
            _ => null,
        };

        void LireTouches()
        {
            var clavier = Keyboard.current;
            if (clavier == null) return;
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
            if (index == caseEnMain)
            {
                RangerEnMain();
                return;
            }
            if (cases[index] != null && mains.BeteMenee)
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
            cases[caseEnMain].Ranger();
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

        // Un objet acheté : rangé dans une case libre, qui s'éclaire un moment. Faux si l'inventaire est plein.
        // Un terrain n'y va jamais : il attend dans une propriété (voir ZoneRanch).
        public bool Ajouter(IObjetInventaire objet)
        {
            int libre = System.Array.IndexOf(cases, null);
            if (objet == null || libre < 0 || objet.Type == TypeObjet.Terrain) return false;
            cases[libre] = objet;
            objet.Ranger();
            finEclat[libre] = Time.time + 1.5f;
            return true;
        }

        // L'objet est posé, lâché ou installé dans le monde : sa case se libère.
        public void Retirer(IObjetInventaire objet)
        {
            int index = System.Array.IndexOf(cases, objet);
            if (index < 0) return;
            cases[index] = null;
            if (caseEnMain == index) caseEnMain = -1;
        }

        public void Annoncer(string message) => interfaceJeu.AfficherMessage(message);

        // ───── Les objets achetés : un nouvel exemplaire, sur le modèle de départ ─────

        // Null si le modèle manque (signalé au lancement).
        public Recipient NouveauRecipient(TypeObjet type)
        {
            Recipient modele = type == TypeObjet.Bonbonne ? modeleBonbonne : modeleSeau;
            return modele ? modele.Copier() : null;
        }

        public Brouette NouvelleBrouette(bool moyenne) => modeleBrouette ? modeleBrouette.Copier(moyenne) : null;

        // Un panier vide, copié d'un panier de la scène (posé, rangé ou en main). Null s'il n'y en a aucun :
        // poser le prefab Prefabs/Objets/Panier dans la scène. (Dans l'éditeur, pour le débogage : son prefab.)
        public Panier NouveauPanier()
        {
            if (Panier.Tous.Count > 0) return Panier.Tous[0].Copier();
#if UNITY_EDITOR
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Prefab Panier", new[] { "Assets/Ranch/Prefabs" }))
            {
                var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<Panier>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                if (prefab) return prefab.Copier();
            }
#endif
            Debug.LogWarning("Ranch : aucun panier dans la scène pour en créer un autre (pose le prefab Prefabs/Objets/Panier).", this);
            return null;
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
            Debug.LogWarning($"Ranch : aucun sac « {ObjetAPoser.Nom(type)} » trouvé : lance « Ranch > Migrations > Ajouter les graines " +
                             "et les mangeoires des poules » (elle crée les sacs et les met dans les réglages).", this);
            return null;
        }

        public IObjetInventaire Nouveau(TypeObjet type, int niveau = 0) => type switch
        {
            TypeObjet.Seau or TypeObjet.Bonbonne => NouveauRecipient(type),
            TypeObjet.Brouette => NouvelleBrouette(false),
            TypeObjet.BrouetteMoyenne => NouvelleBrouette(true),
            TypeObjet.Panier => NouveauPanier(),
            TypeObjet.SacGraines5 or TypeObjet.SacGraines10 or TypeObjet.SacGraines20 => NouveauSac(type),
            _ => new ObjetAPoser(type, niveau),
        };

        // Sauvegarde : remplace tout le contenu (les objets sont déjà prêts, rangés).
        public void Restaurer(IObjetInventaire[] objets, int enMain)
        {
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
