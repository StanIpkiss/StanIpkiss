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
        static readonly Color BulleDeMoi = new Color(0.16f, 0.42f, 0.72f, 1f), Bulle = new Color(0.22f, 0.24f, 0.27f, 1f), Ligne = new Color(1f, 1f, 1f, 0.06f);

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
        int bullesAffichees = -1, versionBulles = -1;
        float bullesJusqua;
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
                using (MarqueConstruire.Auto()) instance.Construire();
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
        // (TelephoneJoueur.CouperPourEssai, [F6]) l'écran entier éteint : plus de canvas, plus d'Update
        public static void CouperPourEssai(bool coupe) { if (instance) instance.gameObject.SetActive(!coupe); }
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
                StyleRanch.PoserRelief(coque, taille.x, taille.y, 38f, FondHaut, Fond, Bord, 0.18f);
                titre.rectTransform.sizeDelta = new Vector2(taille.x - 120f, 44f);
                heure.rectTransform.sizeDelta = new Vector2(taille.x - 40f, 30f);
            }
            foreach (var kv in pages) kv.Value.gameObject.SetActive(kv.Key == p);
            barre.gameObject.SetActive(p != Page.Accueil);
            titre.text = p == Page.Taches ? Langue.T("Tâches") : p == Page.Contacts ? Langue.T("Contacts") : p == Page.Conversation ? contact
                : p == Page.Carte ? Langue.T("Carte") : p == Page.Commandes ? Langue.T("Commandes") : p == Page.Reputation ? Langue.T("Réputation") : "";
            if (p == Page.Commandes) { signatureCommandes = -1; CommandesOeufs.OffresVues(); CommandesBetes.OffresVues(); CommandesChevaux.OffresVues(); }
            if (p == Page.Reputation) signatureReputation = -1;
            bullesAffichees = -1;
            versionBulles = -1;
            if (p == Page.Accueil) lettreContacts = null;   // (retour à l'accueil : la prochaine fois, tous les contacts)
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
            StyleRanch.PoserRelief(coque, Largeur, Hauteur, 38f, FondHaut, Fond, Bord, 0.18f);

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
            ConstruireCommandes();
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

        // ───── Les CONTACTS (2026-12-09, Benjamin : « refais bien les contacts : je peux plus cliquer » (21 contacts serrés dans la page, les
        // lignes se chevauchaient) ; « catégoriser avec les lettres de l'alphabet : quand on clique sur une lettre, ça te met tous les contacts
        // de cette lettre » ; « avec une molette, qu'on puisse descendre et monter ») : en haut, « Tous » et les lettres qui ont des contacts ;
        // dessous, une liste qui défile à la molette (comme les commandes), des lignes de taille fixe. « Tous » : rangés sous leur lettre.
        // Le rang et la lettre d'un nom sans son article (« Le motel » : M, « L'abattoir » : A) et sans accents. ─────
        const float HauteurLigneContact = 50f, EcartLignesContacts = 6f, HauteurTitreLettre = 26f;
        const float CoteLettre = 26f, LargeurTous = 54f, EcartLettres = 4f;
        RectTransform lettresContacts, listeContacts;
        string lettreContacts, lettreAffichee;   // null : tous

        void ConstruireContacts()
        {
            var page = NouvellePage("Contacts", -104f);
            pages[Page.Contacts] = page;
            lettresContacts = FabriqueUI.Rect("Lettres", page);
            lettresContacts.anchorMin = new Vector2(0f, 1f);
            lettresContacts.anchorMax = new Vector2(1f, 1f);
            lettresContacts.pivot = new Vector2(0.5f, 1f);
            lettresContacts.anchoredPosition = Vector2.zero;
            lettresContacts.sizeDelta = new Vector2(0f, CoteLettre);
            listeContacts = FabriqueUI.Rect("Liste", page);
            listeContacts.anchorMin = Vector2.zero;
            listeContacts.anchorMax = Vector2.one;
            listeContacts.offsetMin = Vector2.zero;
            listeContacts.offsetMax = new Vector2(0f, -CoteLettre - 10f);
            RemplirContacts();
        }

        static readonly string[] Articles = { "Le ", "La ", "Les ", "L'", "L’", "The " };

        // Le nom pour le rang : sans article, sans accents, en capitales.
        static string CleContact(string nom)
        {
            if (string.IsNullOrEmpty(nom)) return "";
            foreach (var a in Articles)
                if (nom.Length > a.Length && nom.StartsWith(a, System.StringComparison.OrdinalIgnoreCase)) { nom = nom.Substring(a.Length); break; }
            var decompose = nom.Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder(decompose.Length);
            foreach (char c in decompose)
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(c);
            return sb.ToString().Trim().ToUpperInvariant();
        }

        static string LettreContact(string cle) => cle.Length > 0 && char.IsLetter(cle[0]) ? cle.Substring(0, 1) : "#";

        void ChoisirLettre(string lettre)
        {
            lettreContacts = lettre;
            RemplirContacts();
        }

        // Les contacts du moment (les employés arrivent et partent).
        readonly List<string> contactsAffiches = new List<string>();

        static bool Memes(List<string> a, List<string> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
            return true;
        }

        void RemplirContacts()
        {
            if (!listeContacts) return;
            var contacts = TelephoneJoueur.Contacts;
            if (Memes(contacts, contactsAffiches) && lettreAffichee == lettreContacts) return;
            contactsAffiches.Clear();
            contactsAffiches.AddRange(contacts);
            pastillesContacts.Clear();

            // dans l'ordre de l'alphabet ; les lettres qui ont des contacts
            var tries = new List<(string nom, string cle, string lettre)>();
            foreach (var c in contactsAffiches)
            {
                string cle = CleContact(c);
                tries.Add((c, cle, LettreContact(cle)));
            }
            tries.Sort((a, b) => string.CompareOrdinal(a.cle, b.cle) != 0 ? string.CompareOrdinal(a.cle, b.cle) : string.CompareOrdinal(a.nom, b.nom));
            var lettres = new List<string>();
            foreach (var t in tries) if (!lettres.Contains(t.lettre)) lettres.Add(t.lettre);
            if (lettreContacts != null && !lettres.Contains(lettreContacts)) lettreContacts = null;   // (sa lettre n'a plus personne)
            bool autreLettre = lettreAffichee != lettreContacts;
            lettreAffichee = lettreContacts;

            // les lettres : « Tous », puis chaque lettre (à la ligne si elles ne tiennent pas) ; la choisie, en bleu
            for (int i = lettresContacts.childCount - 1; i >= 0; i--) Destroy(lettresContacts.GetChild(i).gameObject);
            float largeur = Largeur - 40f, x = 0f, y = 0f;
            void Puce(string texte, string lettre, float l)
            {
                if (x > 0f && x + l > largeur) { x = 0f; y += CoteLettre + EcartLettres; }
                bool choisie = lettre == lettreContacts;
                var puce = Bouton(lettresContacts, "Lettre " + texte, choisie ? CouleurContacts : Bulle, 0f, 8f);
                var r = (RectTransform)puce.transform;
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
                r.anchoredPosition = new Vector2(x, -y);
                r.sizeDelta = new Vector2(l, CoteLettre);
                var t = FabriqueUI.Texte(puce.transform, "Texte", texte, 16, TextAnchor.MiddleCenter, choisie ? Blanc : Gris);
                t.font = StyleRanch.Grasse;
                FabriqueUI.Etirer(t.rectTransform);
                puce.onClick.AddListener(() => ChoisirLettre(lettre));
                x += l + EcartLettres;
            }
            Puce(Langue.T("Tous"), null, LargeurTous);
            foreach (var l in lettres) Puce(l, l, CoteLettre);
            float hautLettres = y + CoteLettre;
            lettresContacts.sizeDelta = new Vector2(0f, hautLettres);
            listeContacts.offsetMax = new Vector2(0f, -hautLettres - 10f);

            // la liste, qui défile à la molette ; « Tous » : chaque lettre en titre au-dessus de ses contacts
            var contenu = ContenuDefilant(listeContacts);
            for (int i = contenu.childCount - 1; i >= 0; i--) Destroy(contenu.GetChild(i).gameObject);
            float yListe = 0f;
            string titreFait = null;
            foreach (var (qui, _, lettre) in tries)
            {
                if (lettreContacts != null && lettre != lettreContacts) continue;
                if (lettreContacts == null && lettre != titreFait)
                {
                    titreFait = lettre;
                    var titreLettre = FabriqueUI.Texte(contenu, "Titre " + lettre, lettre, 17, TextAnchor.LowerLeft, CouleurContacts);
                    titreLettre.font = StyleRanch.Grasse;
                    var rt = titreLettre.rectTransform;
                    rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 1f);
                    rt.offsetMin = new Vector2(8f, -yListe - (HauteurTitreLettre - 4f));
                    rt.offsetMax = new Vector2(0f, -yListe);
                    yListe += HauteurTitreLettre;
                }
                var ligne = Bouton(contenu, qui, Ligne, 0f, 14f);
                var r = (RectTransform)ligne.transform;
                r.anchorMin = new Vector2(0f, 1f);
                r.anchorMax = new Vector2(1f, 1f);
                r.pivot = new Vector2(0.5f, 1f);
                r.anchoredPosition = new Vector2(0f, -yListe);
                r.sizeDelta = new Vector2(0f, HauteurLigneContact);
                // L'avatar : un rond et la lettre du contact.
                var avatar = FabriqueUI.Panneau(ligne.transform, "Avatar", CouleurContacts);
                avatar.sprite = StyleRanch.Relief(38f, 38f, 19f, Color.white, new Color(0.85f, 0.85f, 0.85f), new Color(0f, 0f, 0f, 0.4f), 0.2f);
                FabriqueUI.Placer(avatar.rectTransform, new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(38f, 38f));
                var initiale = FabriqueUI.Texte(avatar.transform, "Initiale", lettre, 19, TextAnchor.MiddleCenter, Blanc);
                initiale.font = StyleRanch.Grasse;
                FabriqueUI.Etirer(initiale.rectTransform);
                // le nom, sur UNE ligne (trop long : « … ») ; taille fixe (la taille automatique de 21 noms coûtait à l'ouverture)
                var nom = FabriqueUI.Texte(ligne.transform, "Nom", qui, 18, TextAnchor.MiddleLeft, Blanc);
                nom.font = StyleRanch.Moyenne;
                nom.textWrappingMode = TextWrappingModes.NoWrap;
                nom.overflowMode = TextOverflowModes.Ellipsis;
                nom.rectTransform.anchorMin = Vector2.zero;
                nom.rectTransform.anchorMax = Vector2.one;
                nom.rectTransform.offsetMin = new Vector2(56f, 0f);
                nom.rectTransform.offsetMax = new Vector2(-34f, 0f);
                var p = Pastille(ligne.transform, Vector2.zero);
                FabriqueUI.Placer(p.rectTransform, new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(14f, 14f));
                pastillesContacts[qui] = p;
                ligne.onClick.AddListener(() => OuvrirConversation(qui));
                yListe += HauteurLigneContact + EcartLignesContacts;
            }
            contenu.sizeDelta = new Vector2(-LargeurDefilement, yListe);
            if (autreLettre) contenu.anchoredPosition = new Vector2(contenu.anchoredPosition.x, 0f);   // (une autre lettre : en haut de la liste)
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
            else if (heure.text.Length > 0) heure.text = "";
            bool offre = CommandesOeufs.NouvelleOffre || CommandesBetes.NouvelleOffre || CommandesChevaux.NouvelleOffre;
            if (pastilleCommandes && pastilleCommandes.gameObject.activeSelf != offre) pastilleCommandes.gameObject.SetActive(offre);
            using (MarquePastilles.Auto())
            {
                bool nonLu = TelephoneJoueur.UnMessageNonLu;
                if (pastilleContacts.gameObject.activeSelf != nonLu) pastilleContacts.gameObject.SetActive(nonLu);
                foreach (var kv in pastillesContacts)
                {
                    bool p = TelephoneJoueur.NonLu(kv.Key);
                    if (kv.Value.gameObject.activeSelf != p) kv.Value.gameObject.SetActive(p);
                }
            }
            // un employé embauché ou parti, l'écran ouvert : sa ligne ; sa conversation ouverte se ferme
            if (page == Page.Contacts) { using (MarqueContacts.Auto()) RemplirContacts(); }
            else if (page == Page.Conversation && !TelephoneJoueur.Contacts.Contains(contact)) Aller(Page.Contacts);
            if (page == Page.Taches) { using (MarqueTaches.Auto()) MettreAJourTaches(); }
            else if (page == Page.Conversation) { using (MarqueConversation.Auto()) MettreAJourConversation(); }
            else if (page == Page.Carte && carte) { using (MarqueCarte.Auto()) carte.MettreAJour(); }
            else if (page == Page.Commandes) { using (MarqueCommandes.Auto()) MettreAJourCommandes(); }
            else if (page == Page.Reputation) { using (MarqueReputation.Auto()) MettreAJourReputation(); }
        }

        // (2026-12-09, mesure des saccades : `EcranTelephone.Update` 125 à 160 ms à l'ouverture d'une page, 4 fois en 30 s) une étiquette par
        // page pour le Profiler : la mesure dit laquelle coûte (« Telephone.Commandes »…) au lieu de tout mettre sur Update.
        static readonly Unity.Profiling.ProfilerMarker MarquePastilles = new Unity.Profiling.ProfilerMarker("Telephone.Pastilles"),
            MarqueContacts = new Unity.Profiling.ProfilerMarker("Telephone.Contacts"), MarqueTaches = new Unity.Profiling.ProfilerMarker("Telephone.Taches"),
            MarqueConversation = new Unity.Profiling.ProfilerMarker("Telephone.Conversation"), MarqueCarte = new Unity.Profiling.ProfilerMarker("Telephone.Carte"),
            MarqueCommandes = new Unity.Profiling.ProfilerMarker("Telephone.Commandes"), MarqueReputation = new Unity.Profiling.ProfilerMarker("Telephone.Reputation"),
            MarqueConstruire = new Unity.Profiling.ProfilerMarker("Telephone.Construire");

        // ───── L'appli Réputation (2026-12-04, Benjamin : « une icône dans le téléphone avec les infos de la renommée et le respect des
        // clans ») : en haut la RENOMMÉE (toute la ville : son palier, sa valeur sur 100, le rail en or avec un trait par palier, le palier
        // suivant et combien il manque) ; dessous le RESPECT de chaque clan (son nom dans sa couleur, son palier et sa valeur de −100 à
        // +100, le rail rempli depuis le milieu). Refaite quand une valeur change (au point près). ─────
        void MettreAJourReputation()
        {
            float renommee = Renommee.ValeurDe(null);
            int signature = Mathf.RoundToInt(renommee) * 1009;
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
        // (2026-12-07) une carte de l'appli : une commande d'œufs ou de bêtes (CommandesBetes), avec ce qu'elle montre et ses deux boutons
        class CarteCommande
        {
            public bool acceptee;
            public int etoiles, ordre;
            public string client, quoi, total, exigences, quand;            public System.Action accepter, refuser;
        }

        // ───── LES ONGLETS DES PALIERS (2026-12-08, Benjamin : « dans l'icône des missions, fais pour chaque palier, en onglet ; quand tu
        // cliques, tu vérifies toutes les missions de ce palier, et un petit bouton à cocher qui active ou désactive les missions » ;
        // « chaque palier a ses propres missions, pas mélangées » ; les paliers pas atteints : visibles, fermés). Refaits le même jour
        // (« agrandis les onglets, je ne vois pas du tout l'écriture ; quelque chose de plus design, plus beau ») : cinq noms ne tenaient
        // pas dans la largeur du téléphone. En haut, une PISTE comme le rail de la renommée : un rond numéroté par palier sur un rail, le
        // rail en or jusqu'au palier du joueur ; le rond choisi plus grand, couleur de l'appli ; un palier pas atteint : un cadenas ; un point
        // d'or : une offre y attend. Dessous, le NOM du palier choisi en grand (et la renommée qu'il demande) ; la ligne « Recevoir ces
        // missions » et son interrupteur (PaliersMissions.Cocher) ; puis les cartes de CE palier seulement. Un palier pas atteint : un
        // grand cadenas et la renommée qu'il faut. ─────
        const float HautPiste = 50f, HautNom = 36f, HautRecevoir = 34f, HautEntete = HautPiste + HautNom + HautRecevoir + 14f;
        const float RondPalier = 34f, RondChoisi = 42f;
        class OngletPalier
        {
            public RectTransform rond, cadenas;
            public Image fond, point;
            public TextMeshProUGUI numero;
        }
        readonly List<OngletPalier> ongletsPaliers = new List<OngletPalier>();
        RectTransform listeCommandes, verrouCommandes, ligneRecevoir, railAtteint;
        Image fondRecevoir, boutonRecevoir;
        TextMeshProUGUI nomPalierVu, seuilPalierVu;
        int palierVu = -1;   // l'onglet ouvert (-1 : celui du palier du joueur, à la première ouverture)

        // La place d'un palier sur la piste (0 à 1 de la largeur).
        float XPalier(int p) => PaliersMissions.Nombre <= 1 ? 0.5f : 0.1f + 0.8f * p / (PaliersMissions.Nombre - 1);

        void ConstruireCommandes()
        {
            var page = pages[Page.Commandes];
            int n = PaliersMissions.Nombre;
            // le rail, du premier au dernier rond ; en or jusqu'au palier du joueur
            var rail = FabriqueUI.Panneau(page, "Rail", Rail).rectTransform;
            rail.anchorMin = new Vector2(XPalier(0), 1f);
            rail.anchorMax = new Vector2(XPalier(n - 1), 1f);
            rail.pivot = new Vector2(0.5f, 0.5f);
            rail.offsetMin = new Vector2(0f, -HautPiste / 2f - 2f);
            rail.offsetMax = new Vector2(0f, -HautPiste / 2f + 2f);
            railAtteint = FabriqueUI.Panneau(rail, "Atteint", StyleRanch.Or).rectTransform;
            railAtteint.anchorMin = Vector2.zero;
            railAtteint.anchorMax = new Vector2(0f, 1f);
            railAtteint.offsetMin = railAtteint.offsetMax = Vector2.zero;
            for (int i = 0; i < n; i++)
            {
                int palier = i;
                var b = Bouton(page, "Palier " + i, Bulle, 0f, 0f);
                var o = new OngletPalier { fond = (Image)b.targetGraphic, rond = (RectTransform)b.transform };
                o.fond.sprite = StyleRanch.Relief(RondChoisi, RondChoisi, RondChoisi / 2f, Color.white, new Color(0.86f, 0.86f, 0.86f), new Color(0f, 0f, 0f, 0.5f), 0.22f);
                o.rond.anchorMin = o.rond.anchorMax = new Vector2(XPalier(i), 1f);
                o.rond.pivot = new Vector2(0.5f, 0.5f);
                o.rond.anchoredPosition = new Vector2(0f, -HautPiste / 2f);
                o.rond.sizeDelta = new Vector2(RondPalier, RondPalier);
                o.numero = FabriqueUI.Texte(o.rond, "Numero", (i + 1).ToString(), 18, TextAnchor.MiddleCenter, Blanc);
                o.numero.font = StyleRanch.Grasse;
                o.numero.raycastTarget = false;
                FabriqueUI.Etirer(o.numero.rectTransform);
                o.cadenas = BarreRenommee.Cadenas(o.rond, 16f, Gris);
                o.cadenas.anchorMin = o.cadenas.anchorMax = o.cadenas.pivot = new Vector2(0.5f, 0.5f);
                o.cadenas.anchoredPosition = Vector2.zero;
                // le point d'or : une offre attend dans ce palier
                o.point = FabriqueUI.Panneau(o.rond, "Point", Etoile);
                o.point.sprite = StyleRanch.Relief(12f, 12f, 6f, Color.white, Color.white, new Color(0f, 0f, 0f, 0.5f), 0.2f);
                o.point.raycastTarget = false;
                FabriqueUI.Placer(o.point.rectTransform, new Vector2(1f, 1f), new Vector2(3f, 3f), new Vector2(12f, 12f));
                o.point.rectTransform.pivot = new Vector2(1f, 1f);
                b.onClick.AddListener(() => { palierVu = palier; signatureCommandes = -1; });
                ongletsPaliers.Add(o);
            }
            // le nom du palier choisi, en grand ; à droite, la renommée qu'il demande
            nomPalierVu = TexteEn(page, "", 24, Blanc, StyleRanch.Titre, -HautPiste, TextAnchor.MiddleLeft);
            nomPalierVu.rectTransform.sizeDelta = new Vector2(0f, HautNom);
            seuilPalierVu = TexteEn(page, "", 17, Gris, StyleRanch.Moyenne, -HautPiste, TextAnchor.MiddleRight);
            seuilPalierVu.rectTransform.sizeDelta = new Vector2(0f, HautNom);

            // « Recevoir ces missions » et son interrupteur (comme ceux des Tâches) : un clic sur la ligne bascule
            var clic = Bouton(page, "Recevoir", Color.clear, 0f, 0f);
            ligneRecevoir = (RectTransform)clic.transform;
            Haut(ligneRecevoir, -HautPiste - HautNom - 4f, HautRecevoir);
            var texte = FabriqueUI.Texte(ligneRecevoir, "Texte", Langue.T("Recevoir ces missions"), 18, TextAnchor.MiddleLeft, Blanc);
            texte.font = StyleRanch.Moyenne;
            texte.raycastTarget = false;
            FabriqueUI.Etirer(texte.rectTransform);
            texte.rectTransform.offsetMin = new Vector2(4f, 0f);
            texte.rectTransform.offsetMax = new Vector2(-56f, 0f);
            fondRecevoir = FabriqueUI.Panneau(ligneRecevoir, "Interrupteur", Vert);
            fondRecevoir.sprite = StyleRanch.Relief(44f, 26f, 13f, Color.white, new Color(0.9f, 0.9f, 0.9f), new Color(0f, 0f, 0f, 0.4f), 0.15f);
            fondRecevoir.raycastTarget = false;
            FabriqueUI.Placer(fondRecevoir.rectTransform, new Vector2(1f, 0.5f), new Vector2(-26f, 0f), new Vector2(44f, 26f));
            boutonRecevoir = FabriqueUI.Panneau(fondRecevoir.transform, "Bouton", Color.white);
            boutonRecevoir.sprite = StyleRanch.Relief(20f, 20f, 10f, Color.white, new Color(0.88f, 0.88f, 0.88f), new Color(0f, 0f, 0f, 0.3f), 0.3f);
            boutonRecevoir.raycastTarget = false;
            FabriqueUI.Placer(boutonRecevoir.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(9f, 0f), new Vector2(20f, 20f));
            clic.onClick.AddListener(() =>
            {
                if (palierVu < 0 || !PaliersMissions.Atteint(palierVu)) return;
                PaliersMissions.Cocher(palierVu, !PaliersMissions.Coche(palierVu));
                signatureCommandes = -1;
            });

            // un trait fin sépare l'en-tête des cartes
            var separation = FabriqueUI.Panneau(page, "Separation", Ligne);
            Haut(separation.rectTransform, -HautEntete + 7f, 2f);

            // un palier pas encore atteint : un grand cadenas et la renommée qu'il faut
            verrouCommandes = FabriqueUI.Rect("Verrou", page);
            Haut(verrouCommandes, -HautPiste - HautNom - 24f, 120f);
            var grand = BarreRenommee.Cadenas(verrouCommandes, 52f, StyleRanch.CremeClair);
            grand.anchorMin = grand.anchorMax = grand.pivot = new Vector2(0.5f, 1f);
            grand.anchoredPosition = Vector2.zero;
            verrouCommandes.gameObject.SetActive(false);

            // la liste des cartes (elle défile), sous la ligne de l'interrupteur
            listeCommandes = FabriqueUI.Rect("Liste", page);
            listeCommandes.anchorMin = Vector2.zero;
            listeCommandes.anchorMax = Vector2.one;
            listeCommandes.offsetMin = Vector2.zero;
            listeCommandes.offsetMax = new Vector2(0f, -HautEntete);
        }

        // (2026-12-10, Benjamin : mission ratée « avant l'heure fixée » : il avait retenu l'heure pour répondre, pas celle pour livrer)
        // une offre montre son heure de livraison, FIXÉE dès l'offre (Benjamin : « il faut une heure fixe », pas une heure qui avance) ;
        // la même que la carte et l'objectif montreront une fois acceptée. (Offre d'une ancienne partie, sans heure : « Livrer en 2 h ».)
        static string LivrerAvant(float echeance, float delai) => echeance > 0f
            ? string.Format(Langue.T("Livrer avant {0}"), CommandesBetes.Avant(echeance))
            : string.Format(Langue.T("Livrer en {0} h"), delai.ToString("0.#"));

        void MettreAJourCommandes()
        {
            var liste = CommandesOeufs.Commandes;
            var betes = CommandesBetes.Commandes;
            var chevaux = CommandesChevaux.Commandes;
            int palierJoueur = PaliersMissions.DuJoueur;
            if (palierVu < 0) palierVu = palierJoueur;
            bool atteint = PaliersMissions.Atteint(palierVu), coche = PaliersMissions.Coche(palierVu);
            // l'interrupteur glisse (chaque image)
            fondRecevoir.color = coche ? Vert : new Color(0.35f, 0.36f, 0.38f, 1f);
            var bouton = boutonRecevoir.rectTransform;
            bouton.anchoredPosition = Vector2.Lerp(bouton.anchoredPosition, new Vector2(coche ? 9f : -9f, 0f), 1f - Mathf.Exp(-20f * Time.unscaledDeltaTime));

            int signature = (liste.Count + betes.Count * 101) * 7919 + palierVu * 3 + palierJoueur * 17;
            for (int p = 0; p < PaliersMissions.Nombre; p++) signature = signature * 3 + (PaliersMissions.Coche(p) ? 1 : 0);
            foreach (var c in liste) signature = signature * 31 + c.id * 13 + c.livres * 7 + (c.acceptee ? 1 : 0) + c.Etoiles * 3;
            foreach (var c in betes) signature = signature * 37 + c.id * 17 + c.livrees * 11 + (c.acceptee ? 1 : 0) + c.Etoiles * 5;
            foreach (var c in chevaux) signature = signature * 41 + c.id * 19 + (c.acceptee ? 1 : 0) + c.Etoiles * 7;
            if (signature == signatureCommandes) return;
            signatureCommandes = signature;

            // les onglets : celui qui est ouvert (couleur de l'appli), les autres ; fermé : grisé, son cadenas ; un point d'or si une offre y attend
            for (int p = 0; p < ongletsPaliers.Count; p++)
            {
                var o = ongletsPaliers[p];
                bool ouvert = PaliersMissions.Atteint(p), vu = p == palierVu;
                int palier = p;
                bool offre = ouvert && (System.Linq.Enumerable.Any(liste, c => !c.acceptee && c.Palier == palier) || System.Linq.Enumerable.Any(betes, c => !c.acceptee && c.Palier == palier)
                                     || System.Linq.Enumerable.Any(chevaux, c => !c.acceptee && c.Palier == palier));
                // choisi : plus grand, couleur de l'appli ; atteint : gris clair (coupé : plus terne) ; pas atteint : sombre, son cadenas
                o.fond.color = vu ? CouleurCommandes : ouvert ? (PaliersMissions.Coche(p) ? new Color(0.32f, 0.34f, 0.37f, 1f) : Bulle)
                                                             : new Color(0.12f, 0.13f, 0.15f, 1f);
                o.rond.sizeDelta = Vector2.one * (vu ? RondChoisi : RondPalier);
                o.numero.gameObject.SetActive(ouvert);
                o.numero.fontSize = vu ? 21f : 17f;
                o.numero.color = ouvert && !PaliersMissions.Coche(p) && !vu ? Gris : Blanc;
                o.cadenas.gameObject.SetActive(!ouvert);
                o.point.gameObject.SetActive(offre && !vu);
            }
            // le rail en or jusqu'au palier du joueur ; le nom du palier choisi et la renommée qu'il demande
            railAtteint.anchorMax = new Vector2(PaliersMissions.Nombre <= 1 ? 1f : (float)palierJoueur / (PaliersMissions.Nombre - 1), 1f);
            nomPalierVu.text = Langue.T(Renommee.NomPalier(palierVu));
            nomPalierVu.color = atteint ? Blanc : Gris;
            seuilPalierVu.text = palierVu > 0 ? string.Format(Langue.T("Renommée {0}"), PaliersMissions.Seuil(palierVu).ToString("0") + "+") : "";
            seuilPalierVu.color = atteint ? Gris : StyleRanch.Or;
            ligneRecevoir.gameObject.SetActive(atteint);
            verrouCommandes.gameObject.SetActive(!atteint);
            listeCommandes.gameObject.SetActive(atteint);
            if (!atteint) return;   // (la renommée qu'il faut est écrite à côté du nom, en or)

            // (2026-12-04 : une offre de chaque niveau en permanence, plus les commandes acceptées : plus de 3 cartes, la page défile à
            // la molette ; les commandes acceptées d'abord, puis les offres de 1★ à 3★) ; (2026-12-08) celles du palier de l'onglet
            var page = ContenuDefilant(listeCommandes);
            for (int i = page.childCount - 1; i >= 0; i--) Destroy(page.GetChild(i).gameObject);
            var cartes = new List<CarteCommande>();
            foreach (var c in liste)
            {
                if (c.Palier != palierVu) continue;
                int id = c.id;
                cartes.Add(new CarteCommande
                {
                    acceptee = c.acceptee, etoiles = c.Etoiles, ordre = c.id, client = Langue.T(c.client),
                    quoi = string.Format(Langue.T("{0} œufs"), c.quantite), total = Prix(c.Total),
                    // ce qu'il a sur lui / ce qu'il faut encore (acceptée : ce qui reste à livrer)
                    quand = c.acceptee
                        ? string.Format(Langue.T("Livré {0}/{1} · avant {2}"), c.livres, c.quantite, Temps.FormatHeure(c.echeance % 24f))
                        : LivrerAvant(c.echeance, c.delai),
                    accepter = () => CommandesOeufs.Accepter(id), refuser = () => CommandesOeufs.Refuser(id),
                });
            }
            // (2026-12-07) les commandes de bêtes : la sorte de bête et combien, le prix d'une bête et le total ; ce qu'il demande en plus
            // (âge, santé, poids, qualité) sur sa ligne
            foreach (var c in betes)
            {
                if (c.Palier != palierVu) continue;
                int id = c.id;
                var d = CommandesBetes.Demande(c);
                cartes.Add(new CarteCommande
                {
                    acceptee = c.acceptee, etoiles = c.Etoiles, ordre = 100000 + c.id, client = Langue.T(c.client),
                    quoi = c.quantite + " " + CommandesBetes.NomBetes(d, c.quantite), total = Prix(c.Total),
                    exigences = CommandesBetes.Exigences(d),
                    quand = c.acceptee
                        ? string.Format(Langue.T("Livré {0}/{1} · avant {2}"), c.livrees, c.quantite, CommandesBetes.Avant(c.echeance))
                        : LivrerAvant(c.echeance, c.delai),
                    accepter = () => CommandesBetes.Accepter(id), refuser = () => CommandesBetes.Refuser(id),
                });
            }
            // (2026-12-09) les commandes de chevaux : le cheval (sa race s'il en demande une) et ce qu'il paie ; ce qu'il exige sur sa ligne
            foreach (var c in chevaux)
            {
                if (c.Palier != palierVu) continue;
                int id = c.id;
                cartes.Add(new CarteCommande
                {
                    acceptee = c.acceptee, etoiles = c.Etoiles, ordre = 200000 + c.id, client = Langue.T(c.client),
                    quoi = CommandesChevaux.Quoi(c), total = Prix(c.prix),
                    exigences = CommandesChevaux.Exigences(c),
                    quand = c.acceptee
                        ? string.Format(Langue.T("Livré {0}/{1} · avant {2}"), 0, 1, CommandesChevaux.Avant(c.echeance))
                        : CommandesChevaux.Delai(c),
                    accepter = () => CommandesChevaux.Accepter(id), refuser = () => CommandesChevaux.Refuser(id),
                });
            }
            cartes.Sort((a, b) => a.acceptee != b.acceptee ? (a.acceptee ? -1 : 1) : a.etoiles != b.etoiles ? a.etoiles.CompareTo(b.etoiles) : a.ordre.CompareTo(b.ordre));
            if (cartes.Count == 0)
            {
                page.sizeDelta = new Vector2(-LargeurDefilement, 60f);
                var vide = FabriqueUI.Texte(page, "Vide", Langue.T("Aucune commande"), 20, TextAnchor.UpperCenter, Gris);
                vide.font = StyleRanch.Courante;
                FabriqueUI.Placer(vide.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(260f, 30f));
                return;
            }
            // (2026-12-07, Benjamin : « beaucoup trop de texte, on comprend pas, tout est illisible » : les lignes trop longues passaient à la
            // ligne et se chevauchaient) une carte = 4 lignes courtes, chacune sur UNE ligne (le texte rapetisse s'il le faut, sinon « … ») :
            // le client et les étoiles ; ce qu'il veut (gros) et ce que ça paie (gros, à droite) ; pour des bêtes, ce qu'il exige ; le temps
            // (offre : « Livrer en 3,5 h » ; acceptée : ce qui est livré et l'heure limite). Plus le prix à l'unité ni l'heure pour répondre.
            float y = 0f;
            foreach (var c in cartes)
            {
                bool avecExigences = !string.IsNullOrEmpty(c.exigences);
                // (2026-12-10, Benjamin : « on ne comprend pas et c'est coupé » : « 3 jeunes vaches de qu… » à côté du prix) ce qu'il veut
                // prend toute la largeur, sur deux lignes s'il le faut ; le prix descend sur la ligne du temps, à droite
                var carte = FabriqueUI.Panneau(page, "Commande", c.acceptee ? new Color(0.18f, 0.24f, 0.2f, 1f) : Bulle);
                carte.raycastTarget = true;   // la molette, sur la carte : la page défile
                var r = carte.rectTransform;
                r.anchorMin = new Vector2(0f, 1f); r.anchorMax = new Vector2(1f, 1f); r.pivot = new Vector2(0.5f, 1f);
                r.anchoredPosition = new Vector2(0f, -y);
                r.sizeDelta = new Vector2(0f, 100f);
                // ce qu'il veut (toute la largeur) : sa hauteur mesurée, une ou deux lignes
                var quoi = LigneCarte(r, "Quoi", c.quoi, TailleQuoi, TailleQuoi, TextAlignmentOptions.Left, Blanc, StyleRanch.Grasse, 12f, -38f, -12f, 24f);
                quoi.enableAutoSizing = false;
                quoi.textWrappingMode = TextWrappingModes.Normal;
                quoi.alignment = TextAlignmentOptions.TopLeft;
                float largeurQuoi = quoi.rectTransform.rect.width > 10f ? quoi.rectTransform.rect.width : 250f;
                float hQuoi = Mathf.Clamp(Mathf.Ceil(quoi.GetPreferredValues(c.quoi, largeurQuoi, 0f).y) + 2f, 24f, 50f);
                quoi.rectTransform.offsetMin = new Vector2(12f, -38f - hQuoi);
                float yExig = -38f - hQuoi - 4f;
                float yTemps = avecExigences ? yExig - 38f : yExig;
                float bas = -yTemps + 22f;                              // le bas de la dernière ligne de texte
                float h = c.acceptee ? bas + 8f : bas + 48f;            // une offre : ses boutons en dessous
                StyleRanch.PoserRelief(carte, 290f, h, 14f, Color.white, Color.white, Color.white, 0f);
                r.sizeDelta = new Vector2(0f, h);
                // le client et les étoiles de la mission (la difficulté et la récompense)
                LigneCarte(r, "Client", c.client, 19f, 14f, TextAlignmentOptions.Left, Blanc, StyleRanch.Grasse, 12f, -8f, -82f, 24f);
                for (int k = 0; k < 3; k++)
                {
                    var e = FabriqueUI.Panneau(r, "Etoile", k < c.etoiles ? Etoile : EtoileVide);
                    e.sprite = IconesBoucher.Etoile();
                    e.preserveAspect = true;
                    FabriqueUI.Placer(e.rectTransform, new Vector2(1f, 1f), new Vector2(-12f - (2 - k) * 21f, -10f), new Vector2(19f, 19f));
                    e.rectTransform.pivot = new Vector2(1f, 1f);
                }
                if (avecExigences)
                {
                    // (au plus 2 lignes : âge, santé, poids, qualité ne tiennent pas toujours sur une)
                    var exig = LigneCarte(r, "Exigences", c.exigences, 15f, 12f, TextAlignmentOptions.Left, Gris, StyleRanch.Courante, 12f, yExig, -12f, 36f);
                    exig.textWrappingMode = TextWrappingModes.Normal;
                    exig.alignment = TextAlignmentOptions.TopLeft;
                }                // le temps à gauche, ce que ça paie à droite
                LigneCarte(r, "Heure", c.quand, 16f, 12f, TextAlignmentOptions.Left, c.acceptee ? Vert : Blanc, StyleRanch.Moyenne, 12f, yTemps, -112f, 22f);
                var total = LigneCarte(r, "Total", c.total, 20f, 15f, TextAlignmentOptions.Right, Etoile, StyleRanch.Grasse, 0f, yTemps, 0f, 22f);
                total.rectTransform.anchorMin = total.rectTransform.anchorMax = new Vector2(1f, 1f);
                total.rectTransform.pivot = new Vector2(1f, 1f);
                total.rectTransform.anchoredPosition = new Vector2(-12f, yTemps + 2f);
                total.rectTransform.sizeDelta = new Vector2(96f, 26f);
                if (!c.acceptee)
                {
                    var accepterAction = c.accepter;
                    var refuserAction = c.refuser;
                    var accepter = Bouton(r, "Accepter", Vert, 0f, 10f);
                    FabriqueUI.Placer((RectTransform)accepter.transform, new Vector2(1f, 0f), new Vector2(-12f, 10f), new Vector2(124f, 32f));
                    ((RectTransform)accepter.transform).pivot = new Vector2(1f, 0f);
                    var ta = FabriqueUI.Texte(accepter.transform, "Texte", Langue.T("Accepter"), 17, TextAnchor.MiddleCenter, Blanc);
                    ta.font = StyleRanch.Grasse; FabriqueUI.Etirer(ta.rectTransform);
                    accepter.onClick.AddListener(() => { accepterAction(); signatureCommandes = -1; });
                    var refuser = Bouton(r, "Refuser", new Color(0.35f, 0.36f, 0.38f, 1f), 0f, 10f);
                    FabriqueUI.Placer((RectTransform)refuser.transform, new Vector2(0f, 0f), new Vector2(12f, 10f), new Vector2(110f, 32f));
                    ((RectTransform)refuser.transform).pivot = new Vector2(0f, 0f);
                    var tr = FabriqueUI.Texte(refuser.transform, "Texte", Langue.T("Refuser"), 17, TextAnchor.MiddleCenter, Blanc);
                    tr.font = StyleRanch.Grasse; FabriqueUI.Etirer(tr.rectTransform);
                    refuser.onClick.AddListener(() => { refuserAction(); signatureCommandes = -1; });
                }
                y += h + 10f;
            }
            page.sizeDelta = new Vector2(-LargeurDefilement, y);
        }

        // La taille de « ce qu'il veut » sur une carte de commande (2026-12-10 : fixe, sur deux lignes si besoin, plus de « … »).
        const float TailleQuoi = 18f;

        // Une ligne de texte d'une carte : sur UNE ligne, de « gauche » au bord droit moins « droite », en haut à « haut » ; trop longue,
        // elle rapetisse jusqu'à « mini », puis finit par « … ».
        static TextMeshProUGUI LigneCarte(RectTransform carte, string nom, string texte, float taille, float mini, TextAlignmentOptions alignement,
                                          Color couleur, TMP_FontAsset police, float gauche, float haut, float droite, float hauteur)
        {
            var t = FabriqueUI.Texte(carte, nom, texte, Mathf.RoundToInt(taille), TextAnchor.UpperLeft, couleur);
            if (police) t.font = police;
            t.alignment = alignement == TextAlignmentOptions.Right ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.enableAutoSizing = true;
            t.fontSizeMax = taille;
            t.fontSizeMin = mini;
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.offsetMin = new Vector2(gauche, haut - hauteur);
            rt.offsetMax = new Vector2(droite, haut);
            return t;
        }

        static string Prix(int prix)
        {
            string s = Mathf.Abs(prix).ToString();
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (i > 0 && (s.Length - i) % 3 == 0) sb.Append(' ');
                sb.Append(s[i]);
            }
            return (prix < 0 ? "-" : "") + sb + " $";
        }

        // La barre de défilement à droite d'une page qui défile (sa largeur, prise sur celle des cartes).
        const float LargeurDefilement = 10f;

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
            contenu.anchoredPosition = new Vector2(-LargeurDefilement / 2f, 0f);
            contenu.sizeDelta = new Vector2(-LargeurDefilement, 0f);
            // (2026-12-07, Benjamin : « je peux pas défiler les commandes ») la molette n'arrivait que sur les boutons (rien d'autre dans la
            // page ne recevait la souris) : un fond invisible, sous les cartes, la reçoit partout dans la page
            if (!page.GetComponent<Graphic>())
            {
                var fond = page.gameObject.AddComponent<Image>();
                fond.color = Color.clear;
                fond.raycastTarget = true;
            }
            defile = page.gameObject.AddComponent<ScrollRect>();
            defile.content = contenu;
            defile.viewport = page;
            defile.horizontal = false;
            defile.vertical = true;
            defile.movementType = ScrollRect.MovementType.Clamped;
            defile.scrollSensitivity = 30f;
            defile.inertia = false;
            // la barre, à droite (pour voir qu'il y en a d'autres plus bas ; on l'attrape à la souris) ; seulement s'il faut défiler
            var rail = StyleRanch.Arrondi(page, "Barre", new Color(1f, 1f, 1f, 0.08f), 4f);
            rail.raycastTarget = true;
            var rr = rail.rectTransform;
            rr.anchorMin = new Vector2(1f, 0f); rr.anchorMax = new Vector2(1f, 1f); rr.pivot = new Vector2(1f, 0.5f);
            rr.sizeDelta = new Vector2(6f, 0f);
            rr.anchoredPosition = Vector2.zero;
            var glissiere = FabriqueUI.Rect("Glissiere", rr);
            FabriqueUI.Etirer(glissiere);
            var poignee = StyleRanch.Arrondi(glissiere, "Poignee", Color.white, 4f);
            poignee.raycastTarget = true;
            FabriqueUI.Etirer(poignee.rectTransform);
            var barre = rail.gameObject.AddComponent<Scrollbar>();
            barre.direction = Scrollbar.Direction.BottomToTop;
            barre.handleRect = poignee.rectTransform;
            barre.targetGraphic = poignee;
            var teintes = barre.colors;
            teintes.normalColor = new Color(1f, 1f, 1f, 0.35f);
            teintes.highlightedColor = new Color(1f, 1f, 1f, 0.6f);
            teintes.pressedColor = new Color(1f, 1f, 1f, 0.8f);
            teintes.selectedColor = teintes.normalColor;
            teintes.fadeDuration = 0.08f;
            barre.colors = teintes;
            defile.verticalScrollbar = barre;
            defile.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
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

        void BoutonReponse(Transform liste, string nom, Color couleur, float cote, float y, System.Action agir)
        {
            var bouton = Bouton(liste, nom, couleur, 0f, 10f);
            var r = (RectTransform)bouton.transform;
            FabriqueUI.Placer(r, new Vector2(cote, 1f), new Vector2(0f, -y - 4f), new Vector2(124f, 34f));
            var t = FabriqueUI.Texte(r, "Texte", nom, 17, TextAnchor.MiddleCenter, Blanc);
            t.font = StyleRanch.Grasse;
            FabriqueUI.Etirer(t.rectTransform);
            bouton.onClick.AddListener(() => { agir(); bullesJusqua = 0f; });
        }

        // Les bulles du contact (refaites quand elles changent) ; ouverte, la conversation est lue.
        void MettreAJourConversation()
        {
            TelephoneJoueur.MarquerLu(contact);
            // (2026-12-09) les bulles refaites seulement si un message a changé (au plus tard une fois par seconde), plus à chaque image
            if (TelephoneJoueur.Version == versionBulles && Time.unscaledTime < bullesJusqua) return;
            versionBulles = TelephoneJoueur.Version;
            bullesJusqua = Time.unscaledTime + 1f;
            TelephoneJoueur.Bulles(contact, bulles);
            var reponses = TelephoneJoueur.ReponsesDe(contact);
            int signature = (reponses != null ? 1 : 0) + 2 * bulles.Count;
            foreach (var b in bulles) signature = signature * 31 + b.GetHashCode();
            if (signature == -1) signature = 0;   // (−1 : à refaire)
            if (signature == bullesAffichees) return;
            bullesAffichees = signature;
            var liste = pages[Page.Conversation];
            for (int i = liste.childCount - 1; i >= 0; i--) Destroy(liste.GetChild(i).gameObject);
            float y = 0f;
            foreach (var recue in bulles)
            {
                // sa réponse à lui : à droite, en bleu
                bool deMoi = recue.StartsWith(TelephoneJoueur.DeMoi, System.StringComparison.Ordinal);
                string texte = deMoi ? recue.Substring(TelephoneJoueur.DeMoi.Length) : recue;
                var fond = FabriqueUI.Panneau(liste, "Bulle", deMoi ? BulleDeMoi : Bulle);
                var r = fond.rectTransform;
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(deMoi ? 1f : 0f, 1f);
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
                // La forme arrondie, étirée à la taille de la bulle (les coins ne s'étirent pas ; une seule petite texture pour toutes).
                StyleRanch.PoserRelief(fond, r.sizeDelta.x, r.sizeDelta.y, 14f, Color.white, Color.white, Color.white, 0f);
                y += r.sizeDelta.y + 10f;
            }
            if (reponses is { } rep)
            {
                BoutonReponse(liste, "Refuser", new Color(0.35f, 0.36f, 0.38f, 1f), 0f, y, rep.non);
                BoutonReponse(liste, "Accepter", Vert, 1f, y, rep.oui);
            }
        }
    }
}
