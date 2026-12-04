using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // L'ÉCRAN du téléphone (2026-11-18, tranche jouable étape 2), en bas à droite quand John le sort (TelephoneJoueur) : assez grand pour
    // se lire, le téléphone lui-même étant dans sa main. INTERACTIF (Benjamin : « rendre le téléphone interagissable ») : on clique.
    //  - l'ACCUEIL : l'heure et des icônes simples : « Tâches » et « Contacts » (une pastille rouge sur Contacts : un message non lu) ;
    //  - TÂCHES : les objectifs en cours (ceux d'Objectifs : un vrai but, comme « Payer la banque : 1 600 $ avant dimanche »), chacun avec
    //    son interrupteur « suivie » (écrite à gauche de l'écran et marquée sur la boussole, ou seulement dans le téléphone) ;
    //  - CONTACTS : Stanley (sa pastille s'il a écrit) ; un clic ouvre sa CONVERSATION : ses messages en bulles (lus à l'ouverture).
    //  - la flèche en haut à gauche revient en arrière.
    // Rangé, avec un message non lu : une petite icône verte bat en bas à droite (une image, pas de texte d'aide).
    // Créé tout seul (un canvas par-dessus le jeu) ; polices et formes de StyleRanch ; sons de l'interface (survol, clic).
    public class EcranTelephone : MonoBehaviour
    {
        enum Page { Accueil, Taches, Contacts, Conversation, Carte, Commandes, Reputation }

        const float Largeur = 330f, Hauteur = 560f, Marge = 40f, DureeFondu = 0.2f;
        // (2026-12-02) la page Carte : le téléphone passe à l'HORIZONTALE, au milieu de l'écran, en grand (Benjamin : « il faut que le
        // téléphone se mette horizontal et qu'on voie la map sur le téléphone, au milieu de l'écran ») : l'écran est retourné (largeur et
        // hauteur échangées) et agrandi de `AgrandiCarte` ; il tourne d'un quart de tour en venant du coin (DureeTourner).
        const float AgrandiCarte = 2.6f, DureeTourner = 0.35f;
        static readonly Color CouleurCarte = new Color(0.36f, 0.7f, 0.42f, 1f);
        // (2026-12-03) l'appli des commandes d'œufs (CommandesOeufs) : couleur coquille
        static readonly Color CouleurCommandes = new Color(0.86f, 0.62f, 0.34f, 1f), Etoile = new Color(1f, 0.8f, 0.25f, 1f), EtoileVide = new Color(1f, 1f, 1f, 0.18f);
        Image pastilleCommandes;
        int signatureCommandes = -1;
        // (2026-12-04) l'appli Réputation : la renommée et le respect des trois clans ; violet, une étoile d'or
        static readonly Color CouleurReputation = new Color(0.42f, 0.32f, 0.62f, 1f), Rail = new Color(0f, 0f, 0f, 0.55f);
        int signatureReputation = -1;
        CarteTelephone carte;
        Image coque;
        float horizontal;      // 0 : debout dans le coin ; 1 : couché au milieu
        bool veutHorizontal;

        // Le téléphone tenu se couche avec l'écran (Telephone) : 0 à 1, adouci.
        public static float Horizontal => instance && instance.visible && instance.page == Page.Carte ? Mathf.SmoothStep(0f, 1f, instance.horizontal) : 0f;
        static readonly Color Fond = new Color(0.07f, 0.08f, 0.09f, 0.97f), FondHaut = new Color(0.13f, 0.14f, 0.16f, 0.97f);
        static readonly Color Bord = new Color(0.02f, 0.02f, 0.02f, 1f), Blanc = new Color(1f, 1f, 1f, 0.95f), Gris = new Color(1f, 1f, 1f, 0.55f);
        static readonly Color Vert = new Color(0.3f, 0.78f, 0.45f, 1f), Rouge = new Color(0.9f, 0.27f, 0.25f, 1f);
        static readonly Color CouleurTaches = new Color(0.93f, 0.66f, 0.24f, 1f), CouleurContacts = new Color(0.27f, 0.62f, 0.85f, 1f);
        static readonly Color Bulle = new Color(0.22f, 0.24f, 0.27f, 1f), Ligne = new Color(1f, 1f, 1f, 0.06f);

        static EcranTelephone instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        CanvasGroup groupe;
        RectTransform panneau, barre;
        TextMeshProUGUI heure, titre;
        Image icone, pastilleContacts;
        readonly Dictionary<Page, RectTransform> pages = new Dictionary<Page, RectTransform>();
        readonly List<LigneTache> lignesTaches = new List<LigneTache>();
        readonly List<Objectifs.Tache> taches = new List<Objectifs.Tache>();
        readonly List<string> bulles = new List<string>();
        readonly Dictionary<string, Image> pastillesContacts = new Dictionary<string, Image>();
        float montre;
        bool visible, notifie;
        Page page;
        string contact;
        int bullesAffichees = -1;
        Temps temps;

        static EcranTelephone Instance
        {
            get
            {
                if (instance) return instance;
                var o = new GameObject("Téléphone (écran)", typeof(Canvas), typeof(CanvasScaler));
                var canvas = o.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 44;
                var scaler = o.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                FabriqueUI.AssurerClics(canvas);
                instance = o.AddComponent<EcranTelephone>();
                instance.Construire();
                return instance;
            }
        }

        // ───── Ce que TelephoneJoueur demande ─────

        // Sorti : l'accueil, ou directement la conversation d'un contact (un message non lu).
        public static void Ouvrir(string conversation)
        {
            var e = Instance;
            e.visible = true;
            if (string.IsNullOrEmpty(conversation)) e.Aller(Page.Accueil);
            else e.OuvrirConversation(conversation);
        }
        public static void OuvrirContacts()
        {
            Instance.visible = true;
            Instance.Aller(Page.Contacts);
        }
        public static void Fermer() { if (instance) instance.visible = false; }
        // Rangé, un message non lu : l'icône qui bat.
        public static void Notifier(bool oui) { if (oui || instance) Instance.notifie = oui; }

        // ───── Navigation ─────

        void Aller(Page p)
        {
            page = p;
            // la carte : l'écran couché et agrandi (il tourne en venant du coin : Update) ; ailleurs, debout, sa taille normale
            var taille = p == Page.Carte ? new Vector2(Hauteur, Largeur) * AgrandiCarte : new Vector2(Largeur, Hauteur);
            veutHorizontal = p == Page.Carte;
            if (p != Page.Carte) horizontal = 0f;
            if (panneau.sizeDelta != taille)
            {
                panneau.sizeDelta = taille;
                coque.sprite = StyleRanch.Relief(taille.x, taille.y, 38f, FondHaut, Fond, Bord, 0.18f);
                titre.rectTransform.sizeDelta = new Vector2(taille.x - 120f, 44f);
                heure.rectTransform.sizeDelta = new Vector2(taille.x - 40f, 30f);
            }
            foreach (var kv in pages) kv.Value.gameObject.SetActive(kv.Key == p);
            barre.gameObject.SetActive(p != Page.Accueil);
            titre.text = p == Page.Taches ? Langue.T("Tâches") : p == Page.Contacts ? Langue.T("Contacts") : p == Page.Conversation ? contact
                : p == Page.Carte ? Langue.T("Carte") : p == Page.Commandes ? Langue.T("Commandes") : p == Page.Reputation ? Langue.T("Réputation") : "";
            if (p == Page.Commandes) { signatureCommandes = -1; CommandesOeufs.OffresVues(); }
            if (p == Page.Reputation) signatureReputation = -1;
            bullesAffichees = -1;
            if (p == Page.Contacts) RemplirContacts();
            if (p == Page.Carte && carte)
            {
                Canvas.ForceUpdateCanvases();   // (la page à sa nouvelle taille avant la mise en page de la carte)
                carte.Ouvrir();
            }
        }

        void OuvrirConversation(string qui)
        {
            contact = qui;
            Aller(Page.Conversation);
        }

        void Retour()
        {
            if (page == Page.Carte) { veutHorizontal = false; return; }   // il se redresse, puis l'accueil (Update)
            if (page == Page.Conversation) Aller(Page.Contacts);
            else Aller(Page.Accueil);
        }

        // ───── Construction ─────

        void Construire()
        {
            panneau = FabriqueUI.Rect("Téléphone", transform);
            // (2026-12-02) placé par son centre (Update : dans le coin debout, au milieu couché pour la carte)
            FabriqueUI.Placer(panneau, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Largeur, Hauteur));
            groupe = panneau.gameObject.AddComponent<CanvasGroup>();
            groupe.alpha = 0f;
            groupe.blocksRaycasts = false;
            coque = panneau.gameObject.AddComponent<Image>();
            coque.sprite = StyleRanch.Relief(Largeur, Hauteur, 38f, FondHaut, Fond, Bord, 0.18f);

            heure = FabriqueUI.Texte(panneau, "Heure", "", 20, TextAnchor.MiddleCenter, Blanc);
            heure.font = StyleRanch.Moyenne;
            FabriqueUI.Placer(heure.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(Largeur - 40f, 30f));

            // La barre de titre (toutes les pages sauf l'accueil) : la flèche de retour et le titre.
            barre = FabriqueUI.Rect("Barre", panneau);
            barre.anchorMin = new Vector2(0f, 1f);
            barre.anchorMax = new Vector2(1f, 1f);
            barre.pivot = new Vector2(0.5f, 1f);
            barre.anchoredPosition = new Vector2(0f, -52f);
            barre.sizeDelta = new Vector2(0f, 44f);
            var retour = Bouton(barre, "Retour", Color.clear, 0f, 0f);
            FabriqueUI.Placer((RectTransform)retour.transform, new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(44f, 44f));
            Trait(retour.transform, new Vector2(-2f, 5f), new Vector2(16f, 3.5f), 45f, Blanc);
            Trait(retour.transform, new Vector2(-2f, -5f), new Vector2(16f, 3.5f), -45f, Blanc);
            retour.onClick.AddListener(Retour);
            titre = FabriqueUI.Texte(barre, "Titre", "", 26, TextAnchor.MiddleCenter, Blanc);
            titre.font = StyleRanch.Titre;
            FabriqueUI.Placer(titre.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Largeur - 120f, 44f));

            ConstruireAccueil();
            pages[Page.Taches] = NouvellePage("Tâches", -104f);
            ConstruireContacts();
            pages[Page.Conversation] = NouvellePage("Conversation", -104f);
            pages[Page.Carte] = NouvellePage("Carte", -104f);
            pages[Page.Commandes] = NouvellePage("Commandes", -104f);
            pages[Page.Reputation] = NouvellePage("Réputation", -104f);
            carte = pages[Page.Carte].gameObject.AddComponent<CarteTelephone>();
            carte.Construire(pages[Page.Carte]);
            Aller(Page.Accueil);

            // L'icône d'un message non lu, téléphone rangé : une bulle blanche sur un carré vert.
            icone = FabriqueUI.Panneau(transform, "Message", Vert);
            icone.sprite = StyleRanch.Relief(56f, 56f, 16f, Color.white, new Color(0.85f, 0.85f, 0.85f), new Color(0f, 0f, 0f, 0.5f), 0.3f);
            FabriqueUI.Placer(icone.rectTransform, new Vector2(1f, 0f), new Vector2(-Marge - 8f, Marge + 8f), new Vector2(56f, 56f));
            var bulleIcone = FabriqueUI.Panneau(icone.transform, "Bulle", Blanc);
            bulleIcone.sprite = StyleRanch.Relief(30f, 22f, 8f, Color.white, Color.white, Color.white, 0f);
            FabriqueUI.Placer(bulleIcone.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(30f, 22f));
            icone.gameObject.SetActive(false);
        }

        // Une page : sous la barre de titre (haut), dans le panneau.
        RectTransform NouvellePage(string nom, float haut)
        {
            var r = FabriqueUI.Rect(nom, panneau);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(20f, 26f);
            r.offsetMax = new Vector2(-20f, haut);
            return r;
        }

        void ConstruireAccueil()
        {
            var accueil = NouvellePage("Accueil", -70f);
            pages[Page.Accueil] = accueil;
            // Tâches : une liste cochée (trois cases et trois lignes blanches).
            var taches = Application(accueil, "Tâches", CouleurTaches, new Vector2(-62f, -20f));
            for (int i = 0; i < 3; i++)
            {
                float y = 18f - i * 18f;
                var c = FabriqueUI.Panneau(taches.transform, "Case", Blanc);
                FabriqueUI.Placer(c.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-22f, y), new Vector2(10f, 10f));
                var l = FabriqueUI.Panneau(taches.transform, "Ligne", Blanc);
                FabriqueUI.Placer(l.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(8f, y), new Vector2(34f, 5f));
            }
            taches.onClick.AddListener(() => Aller(Page.Taches));
            // Contacts : une silhouette (la tête, les épaules).
            var contacts = Application(accueil, "Contacts", CouleurContacts, new Vector2(62f, -20f));
            var tete = FabriqueUI.Panneau(contacts.transform, "Tete", Blanc);
            tete.sprite = StyleRanch.Relief(26f, 26f, 13f, Color.white, Color.white, Color.white, 0f);
            FabriqueUI.Placer(tete.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(26f, 26f));
            var epaules = FabriqueUI.Panneau(contacts.transform, "Epaules", Blanc);
            epaules.sprite = StyleRanch.Relief(46f, 22f, 11f, Color.white, Color.white, Color.white, 0f);
            FabriqueUI.Placer(epaules.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -16f), new Vector2(46f, 22f));
            pastilleContacts = Pastille(contacts.transform, new Vector2(42f, 42f));
            contacts.onClick.AddListener(() => Aller(Page.Contacts));
            // Carte (2026-12-02) : un pli de carte (trois bandes) et une épingle.
            var appCarte = Application(accueil, "Carte", CouleurCarte, new Vector2(-62f, -170f));
            for (int i = 0; i < 3; i++)
            {
                var bande = FabriqueUI.Panneau(appCarte.transform, "Pli", new Color(1f, 1f, 1f, i == 1 ? 0.75f : 0.95f));
                FabriqueUI.Placer(bande.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-18f + i * 18f, -4f), new Vector2(16f, 40f));
            }
            var epingle = FabriqueUI.Panneau(appCarte.transform, "Epingle", Rouge);
            epingle.sprite = StyleRanch.Relief(18f, 18f, 9f, Color.white, new Color(0.85f, 0.85f, 0.85f), new Color(0f, 0f, 0f, 0.5f), 0.3f);
            FabriqueUI.Placer(epingle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(8f, 18f), new Vector2(18f, 18f));
            appCarte.onClick.AddListener(() => Aller(Page.Carte));
            // Commandes (2026-12-03) : un œuf (blanc) dans une caisse
            var appCommandes = Application(accueil, "Commandes", CouleurCommandes, new Vector2(62f, -170f));
            var caisse = FabriqueUI.Panneau(appCommandes.transform, "Caisse", new Color(0.45f, 0.28f, 0.14f, 1f));
            caisse.sprite = StyleRanch.Relief(50f, 22f, 4f, Color.white, new Color(0.85f, 0.85f, 0.85f), new Color(0f, 0f, 0f, 0.4f), 0.2f);
            FabriqueUI.Placer(caisse.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(50f, 22f));
            for (int i = 0; i < 3; i++)
            {
                var oeuf = FabriqueUI.Panneau(appCommandes.transform, "Oeuf", new Color(0.98f, 0.95f, 0.88f, 1f));
                oeuf.sprite = StyleRanch.Relief(16f, 21f, 8f, Color.white, new Color(0.9f, 0.88f, 0.84f), new Color(0f, 0f, 0f, 0.35f), 0.3f);
                FabriqueUI.Placer(oeuf.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-16f + i * 16f, 4f + (i == 1 ? 3f : 0f)), new Vector2(16f, 21f));
                oeuf.transform.SetSiblingIndex(caisse.transform.GetSiblingIndex());
            }
            pastilleCommandes = Pastille(appCommandes.transform, new Vector2(42f, 42f));
            appCommandes.onClick.AddListener(() => Aller(Page.Commandes));
            // Réputation (2026-12-04, Benjamin : « une icône avec les infos de la renommée et le respect des clans ») : une étoile d'or
            var appReputation = Application(accueil, "Réputation", CouleurReputation, new Vector2(-62f, -320f));
            var etoile = FabriqueUI.Panneau(appReputation.transform, "Etoile", StyleRanch.Or);
            etoile.sprite = IconesBoucher.Etoile();
            etoile.preserveAspect = true;
            FabriqueUI.Placer(etoile.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(58f, 58f));
            appReputation.onClick.AddListener(() => Aller(Page.Reputation));
        }

        // Une icône d'application : un carré arrondi coloré (cliquable) et son nom dessous.
        Button Application(Transform parent, string nom, Color couleur, Vector2 position)
        {
            const float cote = 96f;
            var bouton = Bouton(parent, nom, couleur, cote, 24f);
            FabriqueUI.Placer((RectTransform)bouton.transform, new Vector2(0.5f, 1f), position, new Vector2(cote, cote));
            var nomApp = FabriqueUI.Texte(bouton.transform, "Nom", nom, 18, TextAnchor.UpperCenter, Blanc);
            nomApp.font = StyleRanch.Moyenne;
            FabriqueUI.Placer(nomApp.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -30f), new Vector2(130f, 26f));
            nomApp.rectTransform.pivot = new Vector2(0.5f, 1f);
            return bouton;
        }

        void ConstruireContacts()
        {
            pages[Page.Contacts] = NouvellePage("Contacts", -104f);
            RemplirContacts();
        }

        // Les contacts du moment (les employés arrivent et partent) ; nombreux : les lignes se serrent.
        readonly List<string> contactsAffiches = new List<string>();

        static bool Memes(List<string> a, List<string> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
            return true;
        }

        void RemplirContacts()
        {
            var contacts = TelephoneJoueur.Contacts;
            if (Memes(contacts, contactsAffiches)) return;
            contactsAffiches.Clear();
            contactsAffiches.AddRange(contacts);
            pastillesContacts.Clear();
            var liste = pages[Page.Contacts];
            for (int i = liste.childCount - 1; i >= 0; i--) Destroy(liste.GetChild(i).gameObject);
            float pas = Mathf.Min(70f, (Hauteur - 130f) / Mathf.Max(1, contactsAffiches.Count));
            for (int i = 0; i < contactsAffiches.Count; i++)
            {
                string qui = contactsAffiches[i];
                var ligne = Bouton(liste, qui, Ligne, 0f, 14f);
                var r = (RectTransform)ligne.transform;
                r.anchorMin = new Vector2(0f, 1f);
                r.anchorMax = new Vector2(1f, 1f);
                r.pivot = new Vector2(0.5f, 1f);
                r.anchoredPosition = new Vector2(0f, -i * pas);
                r.sizeDelta = new Vector2(0f, pas - 8f);
                // L'avatar : un rond et l'initiale.
                var avatar = FabriqueUI.Panneau(ligne.transform, "Avatar", CouleurContacts);
                avatar.sprite = StyleRanch.Relief(44f, 44f, 22f, Color.white, new Color(0.85f, 0.85f, 0.85f), new Color(0f, 0f, 0f, 0.4f), 0.2f);
                FabriqueUI.Placer(avatar.rectTransform, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(44f, 44f));
                var initiale = FabriqueUI.Texte(avatar.transform, "Initiale", qui.Substring(0, 1), 22, TextAnchor.MiddleCenter, Blanc);
                initiale.font = StyleRanch.Grasse;
                FabriqueUI.Etirer(initiale.rectTransform);
                var nom = FabriqueUI.Texte(ligne.transform, "Nom", qui, 22, TextAnchor.MiddleLeft, Blanc);
                nom.font = StyleRanch.Moyenne;
                nom.rectTransform.anchorMin = Vector2.zero;
                nom.rectTransform.anchorMax = Vector2.one;
                nom.rectTransform.offsetMin = new Vector2(66f, 0f);
                nom.rectTransform.offsetMax = new Vector2(-40f, 0f);
                var p = Pastille(ligne.transform, Vector2.zero);
                FabriqueUI.Placer(p.rectTransform, new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(16f, 16f));
                pastillesContacts[qui] = p;
                ligne.onClick.AddListener(() => OuvrirConversation(qui));
            }
        }

        // Un bouton arrondi (survol et clic de l'interface).
        static Button Bouton(Transform parent, string nom, Color couleur, float cote, float rayon)
        {
            var image = FabriqueUI.Panneau(parent, nom, couleur);
            image.raycastTarget = true;
            if (rayon > 0f) image.sprite = StyleRanch.Relief(cote > 0f ? cote : 290f, cote > 0f ? cote : 62f, rayon, Color.white,
                new Color(0.88f, 0.88f, 0.88f), new Color(0f, 0f, 0f, 0.35f), 0.25f);
            var bouton = image.gameObject.AddComponent<Button>();
            bouton.targetGraphic = image;
            var couleurs = bouton.colors;
            couleurs.normalColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            couleurs.highlightedColor = couleurs.selectedColor = Color.white;
            couleurs.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            bouton.colors = couleurs;
            SonsInterface.Brancher(bouton);
            return bouton;
        }

        // Une pastille rouge (un message non lu), cachée au départ.
        static Image Pastille(Transform parent, Vector2 position)
        {
            var p = FabriqueUI.Panneau(parent, "Pastille", Rouge);
            p.sprite = StyleRanch.Relief(22f, 22f, 11f, Color.white, Color.white, new Color(0f, 0f, 0f, 0.5f), 0.2f);
            FabriqueUI.Placer(p.rectTransform, new Vector2(0.5f, 0.5f), position, new Vector2(22f, 22f));
            p.gameObject.SetActive(false);
            return p;
        }

        static void Trait(Transform parent, Vector2 position, Vector2 taille, float angle, Color couleur)
        {
            var trait = FabriqueUI.Panneau(parent, "Trait", couleur);
            var r = trait.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = position;
            r.sizeDelta = taille;
            r.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        // ───── Chaque image ─────

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            montre = Mathf.MoveTowards(montre, visible ? 1f : 0f, dt / DureeFondu);
            groupe.alpha = montre;
            groupe.blocksRaycasts = groupe.interactable = visible;
            // la place : debout dans le coin en bas à droite ; pour la carte, il tourne d'un quart de tour jusqu'au milieu, en grand
            var ecran = ((RectTransform)transform).rect.size;
            var coin = new Vector2(ecran.x / 2f - Marge - Largeur / 2f, -ecran.y / 2f + Marge + Hauteur / 2f);
            float monte = (1f - Mathf.SmoothStep(0f, 1f, montre)) * 60f;
            if (page == Page.Carte)
            {
                horizontal = Mathf.MoveTowards(horizontal, veutHorizontal ? 1f : 0f, dt / DureeTourner);
                if (!veutHorizontal && horizontal <= 0f) Aller(Page.Accueil);   // redressé : l'accueil
            }
            if (page == Page.Carte)
            {
                float t = Mathf.SmoothStep(0f, 1f, horizontal);
                panneau.anchoredPosition = Vector2.Lerp(coin, Vector2.zero, t) - new Vector2(0f, monte);
                panneau.localRotation = Quaternion.Euler(0f, 0f, 90f * (1f - t));
                panneau.localScale = Vector3.one * Mathf.Lerp(1f / AgrandiCarte, 1f, t);
            }
            else
            {
                panneau.anchoredPosition = coin - new Vector2(0f, monte);
                panneau.localRotation = Quaternion.identity;
                panneau.localScale = Vector3.one;
            }

            bool iconeVue = notifie && montre < 0.01f;
            if (icone.gameObject.activeSelf != iconeVue) icone.gameObject.SetActive(iconeVue);
            if (iconeVue) icone.rectTransform.localScale = Vector3.one * (1f + 0.1f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)));
            if (montre <= 0f) return;

            if (!temps) temps = FindAnyObjectByType<Temps>();
            // Le jour de la semaine et l'heure (2026-11-18, Benjamin : « ajoute quel jour on est dans la barre en haut ») : « Mercredi · 14:20 ».
            if (temps)
            {
                string jour = Langue.T(Temps.NomDuJour(temps.Jour));
                if (jour.Length > 0) jour = char.ToUpper(jour[0]) + jour.Substring(1);
                string texte = $"{jour}  ·  {Langue.T(temps.HeureAffichee)}";
                if (heure.text != texte) heure.text = texte;
            }
            else heure.text = "";
            bool offre = CommandesOeufs.NouvelleOffre;
            if (pastilleCommandes && pastilleCommandes.gameObject.activeSelf != offre) pastilleCommandes.gameObject.SetActive(offre);
            bool nonLu = TelephoneJoueur.UnMessageNonLu;
            if (pastilleContacts.gameObject.activeSelf != nonLu) pastilleContacts.gameObject.SetActive(nonLu);
            foreach (var kv in pastillesContacts)
            {
                bool p = TelephoneJoueur.NonLu(kv.Key);
                if (kv.Value.gameObject.activeSelf != p) kv.Value.gameObject.SetActive(p);
            }
            // un employé embauché ou parti, l'écran ouvert : sa ligne ; sa conversation ouverte se ferme
            if (page == Page.Contacts) RemplirContacts();
            else if (page == Page.Conversation && !TelephoneJoueur.Contacts.Contains(contact)) Aller(Page.Contacts);
            if (page == Page.Taches) MettreAJourTaches();
            else if (page == Page.Conversation) MettreAJourConversation();
            else if (page == Page.Carte && carte) carte.MettreAJour();
            else if (page == Page.Commandes) MettreAJourCommandes();
            else if (page == Page.Reputation) MettreAJourReputation();
        }

        // ───── L'appli Réputation (2026-12-04, Benjamin : « une icône dans le téléphone avec les infos de la renommée et le respect des
        // clans ») : en haut la RENOMMÉE (toute la ville : son palier, sa valeur sur 100, le rail en or avec un trait par palier, le palier
        // suivant et combien il manque) ; dessous le RESPECT de chaque clan (son nom dans sa couleur, son palier et sa valeur de −100 à
        // +100, le rail rempli depuis le milieu). Refaite quand une valeur change (au point près). ─────
        void MettreAJourReputation()
        {
            float renommee = Renommee.ValeurDe(null);
            float plafond = PlafondRenommee.Valeur;
            int signature = Mathf.RoundToInt(renommee) * 1009 + Mathf.RoundToInt(plafond);
            foreach (var clan in Clans.Tous) signature = signature * 211 + Mathf.RoundToInt(StatutSocial.ValeurDe(null, clan)) + 100;
            if (signature == signatureReputation) return;
            signatureReputation = signature;
            var page = pages[Page.Reputation];
            for (int i = page.childCount - 1; i >= 0; i--) Destroy(page.GetChild(i).gameObject);

            // LA RENOMMÉE
            TexteEn(page, Langue.T("Renommée"), 22, StyleRanch.Or, StyleRanch.Titre, 0f, TextAnchor.UpperLeft);
            TexteEn(page, $"{renommee:0} / 100", 20, Blanc, StyleRanch.Grasse, 0f, TextAnchor.UpperRight);
            int palier = Renommee.PalierDe(renommee);
            TexteEn(page, Langue.T(Renommee.NomPalier(palier)), 24, Blanc, StyleRanch.Grasse, -30f, TextAnchor.UpperLeft);
            var rail = RailEn(page, -84f, 12f);
            Remplir(rail, 0f, renommee / Renommee.Maximum, StyleRanch.Or);
            foreach (float s in Renommee.Seuils) Trait(rail, s / Renommee.Maximum, StyleRanch.Creme);
            // (2026-12-04) le PLAFOND (ce qu'il possède : PlafondRenommee) : au-delà, le rail est grisé ; un cadenas à la limite
            if (plafond < Renommee.Maximum - 0.01f)
            {
                Remplir(rail, plafond / Renommee.Maximum, 1f, new Color(0.55f, 0.55f, 0.55f, 0.55f));
                var cadenas = BarreRenommee.Cadenas(rail, 20f, StyleRanch.CremeClair);
                cadenas.anchorMin = cadenas.anchorMax = new Vector2(plafond / Renommee.Maximum, 1f);
                cadenas.pivot = new Vector2(0.5f, 0f);
                cadenas.anchoredPosition = new Vector2(0f, 3f);
            }
            var seuils = Renommee.Seuils;
            if (palier < seuils.Length && palier < Renommee.Paliers.Length - 1)
                TexteEn(page, string.Format(Langue.T("Prochain palier : {0} à {1} (encore {2})"), Langue.T(Renommee.NomPalier(palier + 1)),
                    seuils[palier].ToString("0"), Mathf.CeilToInt(seuils[palier] - renommee)), 17, Gris, StyleRanch.Moyenne, -104f, TextAnchor.UpperLeft);

            // LE RESPECT DES CLANS
            var separation = FabriqueUI.Panneau(page, "Separation", Ligne);
            Haut(separation.rectTransform, -138f, 2f);
            TexteEn(page, Langue.T("Clans"), 22, Blanc, StyleRanch.Titre, -150f, TextAnchor.UpperLeft);
            float y = -190f;
            foreach (var clan in Clans.Tous)
            {
                float v = StatutSocial.ValeurDe(null, clan);
                TexteEn(page, Clans.Nom(clan), 20, Clans.Couleur(clan), StyleRanch.Grasse, y, TextAnchor.UpperLeft);
                TexteEn(page, $"{Clans.NomPalier(Clans.PalierDe(v))} · {(v > 0f ? "+" : "")}{v:0}", 18, Blanc, StyleRanch.Moyenne, y + 1f, TextAnchor.UpperRight);
                var railClan = RailEn(page, y - 34f, 10f);
                float part = Mathf.Clamp(v, -100f, 100f) / 200f;
                Remplir(railClan, Mathf.Min(0.5f, 0.5f + part), Mathf.Max(0.5f, 0.5f + part), Clans.Couleur(clan));
                Trait(railClan, 0.5f, StyleRanch.Creme);
                y -= 72f;
            }
        }

        // Un texte d'une ligne en haut de la page, à cette hauteur, aligné à gauche ou à droite.
        static TextMeshProUGUI TexteEn(RectTransform page, string texte, int taille, Color couleur, TMP_FontAsset police, float y, TextAnchor alignement)
        {
            var t = FabriqueUI.Texte(page, "Texte", "", taille, alignement, couleur);
            t.text = texte;   // (déjà traduit)
            t.font = police;
            Haut(t.rectTransform, y, taille + 8f);
            return t;
        }

        // Un rail (fond sombre) sur toute la largeur de la page, à cette hauteur.
        static RectTransform RailEn(RectTransform page, float y, float epaisseur)
        {
            var fond = FabriqueUI.Panneau(page, "Rail", Rail);
            Haut(fond.rectTransform, y, epaisseur);
            return fond.rectTransform;
        }

        // Le rail rempli de `de` à `a` (0 à 1 de sa longueur).
        static void Remplir(RectTransform rail, float de, float a, Color couleur)
        {
            if (a - de <= 0.001f) return;
            var r = FabriqueUI.Panneau(rail, "Rempli", couleur).rectTransform;
            r.anchorMin = new Vector2(Mathf.Clamp01(de), 0f);
            r.anchorMax = new Vector2(Mathf.Clamp01(a), 1f);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        // Un petit trait vertical sur le rail, à cet endroit (0 à 1) : un palier, le milieu.
        static void Trait(RectTransform rail, float ou, Color couleur)
        {
            var r = FabriqueUI.Panneau(rail, "Trait", couleur).rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(Mathf.Clamp01(ou), 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = new Vector2(2f, rail.sizeDelta.y + 6f);
        }

        // Sur toute la largeur de la page, en haut, à cette hauteur.
        static void Haut(RectTransform r, float y, float hauteur)
        {
            r.anchorMin = new Vector2(0f, 1f);
            r.anchorMax = new Vector2(1f, 1f);
            r.pivot = new Vector2(0.5f, 1f);
            r.anchoredPosition = new Vector2(0f, y);
            r.sizeDelta = new Vector2(0f, hauteur);
        }

        // ───── L'appli Commandes (2026-12-03, Benjamin : « il faut du jeu dans la vente » ; validé : les commandes, la renommée, les
        // étoiles) : une carte par offre ou commande : le client et ses étoiles, la quantité, le prix de l'œuf et le total, l'heure ; une
        // offre : « Accepter » (vert) / « Refuser » ; acceptée : ce qui reste à livrer. Refaite quand quelque chose change. ─────
        void MettreAJourCommandes()
        {
            var liste = CommandesOeufs.Commandes;
            int signature = liste.Count * 7919;
            foreach (var c in liste) signature = signature * 31 + c.id * 13 + c.livres * 7 + (c.acceptee ? 1 : 0) + c.Etoiles * 3;
            if (signature == signatureCommandes) return;
            signatureCommandes = signature;
            // (2026-12-04 : une offre de chaque niveau en permanence, plus les commandes acceptées : plus de 3 cartes, la page défile à
            // la molette ; les commandes acceptées d'abord, puis les offres de 1★ à 3★)
            var page = ContenuDefilant(pages[Page.Commandes]);
            for (int i = page.childCount - 1; i >= 0; i--) Destroy(page.GetChild(i).gameObject);
            var triee = new List<CommandesOeufs.Commande>(liste);
            triee.Sort((a, b) => a.acceptee != b.acceptee ? (a.acceptee ? -1 : 1) : a.Etoiles != b.Etoiles ? a.Etoiles.CompareTo(b.Etoiles) : a.id.CompareTo(b.id));
            if (liste.Count == 0)
            {
                page.sizeDelta = new Vector2(0f, 60f);
                var vide = FabriqueUI.Texte(page, "Vide", Langue.T("Aucune commande"), 20, TextAnchor.UpperCenter, Gris);
                vide.font = StyleRanch.Courante;
                FabriqueUI.Placer(vide.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(280f, 30f));
                return;
            }
            float y = 0f;
            foreach (var c in triee)
            {
                float h = c.acceptee ? 92f : 118f;   // (acceptée : pas de boutons, plus petite)
                var carte = FabriqueUI.Panneau(page, "Commande", c.acceptee ? new Color(0.18f, 0.24f, 0.2f, 1f) : Bulle);
                carte.sprite = StyleRanch.Relief(290f, h, 14f, Color.white, Color.white, Color.white, 0f);
                var r = carte.rectTransform;
                r.anchorMin = new Vector2(0f, 1f); r.anchorMax = new Vector2(1f, 1f); r.pivot = new Vector2(0.5f, 1f);
                r.anchoredPosition = new Vector2(0f, -y);
                r.sizeDelta = new Vector2(0f, h);
                // le client et les étoiles de la mission (2026-12-04 : 1★ facile … 3★ dure)
                var nom = FabriqueUI.Texte(r, "Client", Langue.T(c.client), 21, TextAnchor.UpperLeft, Blanc);
                nom.font = StyleRanch.Grasse;
                FabriqueUI.Placer(nom.rectTransform, new Vector2(0f, 1f), new Vector2(12f, -8f), new Vector2(190f, 26f));
                nom.rectTransform.pivot = new Vector2(0f, 1f);
                int etoiles = c.Etoiles;
                for (int k = 0; k < 3; k++)
                {
                    var e = FabriqueUI.Panneau(r, "Etoile", k < etoiles ? Etoile : EtoileVide);
                    e.sprite = IconesBoucher.Etoile();
                    e.preserveAspect = true;
                    FabriqueUI.Placer(e.rectTransform, new Vector2(1f, 1f), new Vector2(-14f - (2 - k) * 22f, -10f), new Vector2(20f, 20f));
                    e.rectTransform.pivot = new Vector2(1f, 1f);
                }
                // (2026-12-04, Benjamin : « je ne veux pas que le joueur soit notifié des Hill dans les missions » : plus d'icône des Hill)
                // la quantité, le prix, le total
                var detail = FabriqueUI.Texte(r, "Detail", string.Format(Langue.T("{0} œufs · {1} $ l'œuf · {2} $"), c.quantite, c.prixOeuf.ToString("0.#"), c.Total),
                    18, TextAnchor.UpperLeft, Blanc);
                detail.font = StyleRanch.Courante;
                FabriqueUI.Placer(detail.rectTransform, new Vector2(0f, 1f), new Vector2(12f, -38f), new Vector2(270f, 24f));
                detail.rectTransform.pivot = new Vector2(0f, 1f);
                // l'heure : à accepter avant / à livrer avant
                string quand = c.acceptee
                    ? string.Format(Langue.T("Livré {0}/{1} · avant {2}"), c.livres, c.quantite, Temps.FormatHeure(c.echeance % 24f))
                    : string.Format(Langue.T("Livrer en {0} h · répondre avant {1}"), c.delai.ToString("0.#"), Temps.FormatHeure(c.offreJusqua % 24f));
                var heureTexte = FabriqueUI.Texte(r, "Heure", quand, 17, TextAnchor.UpperLeft, c.acceptee ? Vert : Gris);
                heureTexte.font = StyleRanch.Moyenne;
                FabriqueUI.Placer(heureTexte.rectTransform, new Vector2(0f, 1f), new Vector2(12f, -62f), new Vector2(270f, 22f));
                heureTexte.rectTransform.pivot = new Vector2(0f, 1f);
                if (!c.acceptee)
                {
                    int id = c.id;
                    var accepter = Bouton(r, "Accepter", Vert, 0f, 10f);
                    FabriqueUI.Placer((RectTransform)accepter.transform, new Vector2(1f, 0f), new Vector2(-12f, 10f), new Vector2(110f, 30f));
                    ((RectTransform)accepter.transform).pivot = new Vector2(1f, 0f);
                    var ta = FabriqueUI.Texte(accepter.transform, "Texte", Langue.T("Accepter"), 17, TextAnchor.MiddleCenter, Blanc);
                    ta.font = StyleRanch.Grasse; FabriqueUI.Etirer(ta.rectTransform);
                    accepter.onClick.AddListener(() => { CommandesOeufs.Accepter(id); signatureCommandes = -1; });
                    var refuser = Bouton(r, "Refuser", new Color(0.35f, 0.36f, 0.38f, 1f), 0f, 10f);
                    FabriqueUI.Placer((RectTransform)refuser.transform, new Vector2(1f, 0f), new Vector2(-130f, 10f), new Vector2(100f, 30f));
                    ((RectTransform)refuser.transform).pivot = new Vector2(1f, 0f);
                    var tr = FabriqueUI.Texte(refuser.transform, "Texte", Langue.T("Refuser"), 17, TextAnchor.MiddleCenter, Blanc);
                    tr.font = StyleRanch.Grasse; FabriqueUI.Etirer(tr.rectTransform);
                    refuser.onClick.AddListener(() => { CommandesOeufs.Refuser(id); signatureCommandes = -1; });
                }
                y += h + 10f;
            }
            page.sizeDelta = new Vector2(0f, y);
        }

        // Le contenu d'une page qui défile à la molette (fait une fois : la page masque ce qui dépasse).
        static RectTransform ContenuDefilant(RectTransform page)
        {
            var defile = page.GetComponent<ScrollRect>();
            if (defile && defile.content) return defile.content;
            for (int i = page.childCount - 1; i >= 0; i--) Destroy(page.GetChild(i).gameObject);
            if (!page.GetComponent<RectMask2D>()) page.gameObject.AddComponent<RectMask2D>();
            var contenu = FabriqueUI.Rect("Contenu", page);
            contenu.anchorMin = new Vector2(0f, 1f);
            contenu.anchorMax = new Vector2(1f, 1f);
            contenu.pivot = new Vector2(0.5f, 1f);
            contenu.anchoredPosition = Vector2.zero;
            contenu.sizeDelta = Vector2.zero;
            defile = page.gameObject.AddComponent<ScrollRect>();
            defile.content = contenu;
            defile.viewport = page;
            defile.horizontal = false;
            defile.vertical = true;
            defile.movementType = ScrollRect.MovementType.Clamped;
            defile.scrollSensitivity = 30f;
            defile.inertia = false;
            return contenu;
        }

        // Une ligne par tâche en cours : sa phrase (sur deux lignes au besoin) et, à droite, l'interrupteur « suivie » (Benjamin : « que le
        // joueur puisse gérer ses tâches comme bon lui semble ») : allumé (vert), la tâche est écrite à gauche de l'écran et marquée sur la
        // boussole ; éteint (gris), elle n'est plus que dans le téléphone. Un clic sur la ligne bascule.
        void MettreAJourTaches()
        {
            Objectifs.Taches(taches);
            var liste = pages[Page.Taches];
            while (lignesTaches.Count < taches.Count) lignesTaches.Add(CreerTache(liste, lignesTaches.Count));
            float y = 0f;
            for (int i = 0; i < lignesTaches.Count; i++)
            {
                bool vue = i < taches.Count;
                var l = lignesTaches[i];
                if (l.ligne.activeSelf != vue) l.ligne.SetActive(vue);
                if (!vue) continue;
                var t = taches[i];
                l.cle = t.cle;
                if (l.texte.text != t.texte) l.texte.text = t.texte;
                l.texte.color = t.suivie ? Blanc : Gris;
                l.fondInterrupteur.color = t.suivie ? Vert : new Color(0.35f, 0.36f, 0.38f, 1f);
                var bouton = l.bouton.rectTransform;
                bouton.anchoredPosition = Vector2.Lerp(bouton.anchoredPosition, new Vector2(t.suivie ? 9f : -9f, 0f), 1f - Mathf.Exp(-20f * Time.unscaledDeltaTime));
                float h = Mathf.Max(34f, l.texte.preferredHeight + 6f);
                var r = (RectTransform)l.ligne.transform;
                r.anchoredPosition = new Vector2(0f, -y);
                r.sizeDelta = new Vector2(0f, h);
                y += h + 12f;
            }
        }

        class LigneTache
        {
            public GameObject ligne;
            public TextMeshProUGUI texte;
            public Image fondInterrupteur, bouton;
            public string cle;
        }

        LigneTache CreerTache(Transform liste, int i)
        {
            var l = new LigneTache();
            var clic = Bouton(liste, "Tâche " + i, Color.clear, 0f, 0f);
            var r = (RectTransform)clic.transform;
            r.anchorMin = new Vector2(0f, 1f);
            r.anchorMax = new Vector2(1f, 1f);
            r.pivot = new Vector2(0.5f, 1f);
            l.ligne = r.gameObject;
            l.texte = FabriqueUI.Texte(r, "Texte", "", 21, TextAnchor.UpperLeft, Blanc);
            l.texte.font = StyleRanch.Grasse;
            l.texte.rectTransform.anchorMin = Vector2.zero;
            l.texte.rectTransform.anchorMax = Vector2.one;
            l.texte.rectTransform.offsetMin = Vector2.zero;
            l.texte.rectTransform.offsetMax = new Vector2(-56f, -3f);
            // L'interrupteur : une pilule et son bouton rond (à droite : allumé).
            l.fondInterrupteur = FabriqueUI.Panneau(r, "Interrupteur", Vert);
            l.fondInterrupteur.sprite = StyleRanch.Relief(44f, 26f, 13f, Color.white, new Color(0.9f, 0.9f, 0.9f), new Color(0f, 0f, 0f, 0.4f), 0.15f);
            FabriqueUI.Placer(l.fondInterrupteur.rectTransform, new Vector2(1f, 1f), new Vector2(0f, -4f), new Vector2(44f, 26f));
            l.bouton = FabriqueUI.Panneau(l.fondInterrupteur.transform, "Bouton", Color.white);
            l.bouton.sprite = StyleRanch.Relief(20f, 20f, 10f, Color.white, new Color(0.88f, 0.88f, 0.88f), new Color(0f, 0f, 0f, 0.3f), 0.3f);
            FabriqueUI.Placer(l.bouton.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(9f, 0f), new Vector2(20f, 20f));
            clic.onClick.AddListener(() =>
            {
                if (string.IsNullOrEmpty(l.cle)) return;
                Objectifs.Suivre(l.cle, !Objectifs.Suivie(l.cle));
            });
            return l;
        }

        // Les bulles du contact (refaites quand leur nombre change) ; ouverte, la conversation est lue.
        void MettreAJourConversation()
        {
            TelephoneJoueur.MarquerLu(contact);
            TelephoneJoueur.Bulles(contact, bulles);
            if (bulles.Count == bullesAffichees) return;
            bullesAffichees = bulles.Count;
            var liste = pages[Page.Conversation];
            for (int i = liste.childCount - 1; i >= 0; i--) Destroy(liste.GetChild(i).gameObject);
            float y = 0f;
            foreach (var texte in bulles)
            {
                var fond = FabriqueUI.Panneau(liste, "Bulle", Bulle);
                var r = fond.rectTransform;
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
                var t = FabriqueUI.Texte(r, "Texte", "", 20, TextAnchor.UpperLeft, Blanc);
                t.font = StyleRanch.Courante;
                t.text = texte;   // (déjà traduit)
                const float largeurMax = 236f, marge = 12f;
                t.rectTransform.anchorMin = t.rectTransform.anchorMax = t.rectTransform.pivot = new Vector2(0f, 1f);
                t.rectTransform.anchoredPosition = new Vector2(marge, -marge * 0.7f);
                Vector2 taille = t.GetPreferredValues(texte, largeurMax - 2f * marge, 0f);
                float largeur = Mathf.Min(largeurMax - 2f * marge, taille.x);
                t.rectTransform.sizeDelta = new Vector2(largeur, taille.y);
                r.anchoredPosition = new Vector2(0f, -y);
                r.sizeDelta = new Vector2(Mathf.Round(largeur + 2f * marge), Mathf.Round(taille.y + marge * 1.4f));
                // La forme arrondie à la taille de la bulle (les coins ne s'étirent pas).
                fond.sprite = StyleRanch.Relief(r.sizeDelta.x, r.sizeDelta.y, 14f, Color.white, Color.white, Color.white, 0f);
                y += r.sizeDelta.y + 10f;
            }
        }
    }
}
