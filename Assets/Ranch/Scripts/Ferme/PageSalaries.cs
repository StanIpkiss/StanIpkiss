using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // La page « Salariés » du PC (l'onglet à côté du stock, voir PosteDeGestion) : d'abord les salariés en colonne ; un
    // clic sur l'un d'eux ouvre sa configuration : ce qu'il fait, son rôle, ce qu'on lui confie, son matériel, son
    // salaire, et « Renvoyer » (après confirmation) à côté de « Retour » (à la liste).
    // Soigneur : ses stocks (au plus ReglagesRanch.stocksMaxSoigneur). Un clic sur une zone (ici ou sur la vue) y
    // amène la caméra ; on y choisit ses stocks (ici ou en cliquant dessus). « ← Vue du ranch » revient à tout le ranch.
    // Ramasseur : ses poulaillers (au plus ReglagesRanch.poulaillersMaxRamasseur), un clic ajoute ou retire.
    // Sur la vue du ciel, ce qu'on lui a confié est entouré en vert (ce qui est sous la souris en blanc), avec son
    // visage au-dessus. Elle n'est pas dans la scène : le PC la crée à sa première ouverture.
    public class PageSalaries : MonoBehaviour
    {
        static readonly Color FondPanneau = new Color(0.1f, 0.08f, 0.06f, 0.92f);
        static readonly Color CouleurBouton = new Color(0.24f, 0.2f, 0.15f);
        static readonly Color CouleurChoisi = new Color(0.3f, 0.45f, 0.2f);
        static readonly Color CouleurRenvoyer = new Color(0.55f, 0.2f, 0.15f);
        static readonly Color Or = new Color(1f, 0.85f, 0.4f);
        static readonly Color Gris = new Color(0.75f, 0.85f, 1f);
        static readonly Color ContourZone = new Color(0.3f, 0.9f, 0.3f);
        static readonly Color ContourSurvol = Color.white;

        GameObject panneau;
        TMP_Text titre, vide, etat, titreZones, infos, texteConfirmation;
        RectTransform liste, grilleZones;
        GameObject detail, boutons, confirmation;
        TMP_Text titreMateriel, texteOeufs;
        // Le bouton « Payer » de chaque ligne de la liste.
        readonly Dictionary<Employe, (Button bouton, TMP_Text libelle)> boutonsPayer = new Dictionary<Employe, (Button, TMP_Text)>();
        readonly List<(RoleEmploye role, Button bouton)> boutonsRoles = new List<(RoleEmploye, Button)>();
        // Vrai : on a cliqué « Renvoyer », on attend la confirmation.
        bool confirmer;

        // Le matériel du soigneur : une ligne par besoin ; un clic ouvre le choix (liste, et sur la vue du ciel).
        enum Besoin { Source, Brouette, Reserve }
        GameObject blocLignes, blocChoix;
        TMP_Text titreChoix, choixVide;
        RectTransform listeChoix;
        readonly List<(Besoin besoin, Button bouton, TMP_Text libelle)> lignesBesoins = new List<(Besoin, Button, TMP_Text)>();
        // Le besoin dont on choisit la chose à donner (null : aucun choix en cours), et ses choix possibles.
        Besoin? besoinEnChoix;
        readonly List<(Component chose, Button bouton, TMP_Text libelle)> boutonsChoix = new List<(Component, Button, TMP_Text)>();

        // Le PC : amener la caméra au-dessus de ces points (ce qu'on peut choisir), à cette taille de vue.
        public System.Action<Vector3, float> CadrerSurPoint;
        readonly List<(Employe employe, Button bouton, TMP_Text libelle)> lignes = new List<(Employe, Button, TMP_Text)>();
        readonly List<(Component zone, Button bouton, TMP_Text libelle)> boutonsZones = new List<(Component, Button, TMP_Text)>();
        readonly List<LineRenderer> contours = new List<LineRenderer>();
        Material materiauContour;
        Mains mains;

        // Le salarié dont on règle les ordres (null : aucun salarié).
        public Employe Choisi { get; private set; }

        // La zone où la caméra est venue (soigneur : on y choisit ses stocks ; null : tout le ranch). Le PC la tient à
        // jour ; « Cadrer » et « QuitterCadrage » lui demandent d'y aller ou d'en revenir.
        public Component ZoneCadree { get; set; }
        public System.Action<Component> Cadrer;
        public System.Action QuitterCadrage;

        RectTransform listeStocks, listeCadrage;
        GameObject blocCadrage;
        TMP_Text titreCadrage;
        (Button bouton, TMP_Text libelle) boutonChoisirEntretien, boutonVueRanch;
        // Vrai : on choisit ce qu'il entretient (la liste de tout ce qui peut l'être, et les clics sur la vue).
        bool choixEntretien;
        public bool EnChoixEntretien => choixEntretien;

        void OuvrirEntretien()
        {
            besoinEnChoix = null;
            choixEntretien = true;
        }

        public void FermerEntretien()
        {
            choixEntretien = false;
            QuitterCadrage?.Invoke();
        }
        readonly List<(Component stock, Button bouton, TMP_Text libelle)> boutonsStocks = new List<(Component, Button, TMP_Text)>();
        readonly List<(Component stock, Button bouton, TMP_Text libelle)> boutonsStocksZone = new List<(Component, Button, TMP_Text)>();

        public static PageSalaries Creer(Transform canvas, Material materiauContour)
        {
            var page = new GameObject("PageSalaries").AddComponent<PageSalaries>();
            page.materiauContour = materiauContour;
            page.Construire(canvas);
            return page;
        }

        // Le panneau à gauche (à la place du stock), avec sa liste qui défile.
        void Construire(Transform canvas)
        {
            var fond = FabriqueUI.Panneau(canvas, "Salaries", FondPanneau);
            fond.raycastTarget = true;
            FabriqueUI.Placer(fond.rectTransform, new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(440f, 660f));
            panneau = fond.gameObject;
            titre = FabriqueUI.Texte(fond.transform, "Titre", "", 24, TextAnchor.MiddleCenter, Color.white);
            titre.fontStyle = FontStyles.Bold;
            FabriqueUI.Placer(titre.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(410f, 40f));

            var vue = FabriqueUI.Rect("Vue", fond.transform);
            FabriqueUI.Etirer(vue, 10f);
            vue.offsetMax = new Vector2(-10f, -58f);
            vue.gameObject.AddComponent<RectMask2D>();
            vue.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);
            var contenu = Pile("Contenu", vue, 8f);
            contenu.anchorMin = new Vector2(0f, 1f);
            contenu.anchorMax = Vector2.one;
            contenu.pivot = new Vector2(0.5f, 1f);
            contenu.sizeDelta = Vector2.zero;
            contenu.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var defile = vue.gameObject.AddComponent<ScrollRect>();
            defile.viewport = vue;
            defile.content = contenu;
            defile.horizontal = false;
            defile.movementType = ScrollRect.MovementType.Clamped;
            defile.scrollSensitivity = 30f;

            vide = Texte(contenu, "Vide", 17, new Color(1f, 1f, 1f, 0.7f), 40f, TextAnchor.UpperCenter);
            vide.text = Langue.T("Aucun salarié");
            liste = Pile("Liste", contenu, 4f);

            var bloc = Pile("Detail", contenu, 6f);
            detail = bloc.gameObject;
            etat = Texte(bloc, "Etat", 16, Gris, 40f);
            Texte(bloc, "TitreRole", 18, Or, 26f, gras: true).text = Langue.T("Rôle");
            // Un bouton par rôle : un clic le donne, un second le retire.
            var roles = Rangee("Roles", bloc);
            foreach (var role in new[] { RoleEmploye.Soigneur, RoleEmploye.Ramasseur })
            {
                var (bouton, libelle) = Bouton(roles, role.ToString(), 17, 40f);
                libelle.text = Langue.T(NomDuRole(role));
                bouton.onClick.AddListener(() =>
                {
                    Choisi.Role = Choisi.Role == role ? RoleEmploye.Aucun : role;
                    choixEntretien = false;
                    QuitterCadrage?.Invoke();
                });
                boutonsRoles.Add((role, bouton));
            }
            titreZones = Texte(bloc, "TitreZones", 18, Or, 26f, gras: true);
            // Ce qu'il entretient (soigneur : abreuvoirs, râteliers, mangeoires ; ramasseur : poulaillers) ; ✕ le retire.
            listeStocks = Pile("Entretien", bloc, 4f);
            listeStocks.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 0);
            boutonChoisirEntretien = Bouton(bloc, "ChoisirEntretien", 17, 38f);
            boutonChoisirEntretien.bouton.onClick.AddListener(OuvrirEntretien);
            // Le choix : « ← Retour », où l'on regarde (tout le ranch, ou une zone si la caméra y est), puis tout ce qu'il
            // peut entretenir : un clic coche ou décoche (aussi sur la vue ; un clic sur un terrain y amène la caméra).
            var cadrage = Pile("Choisir", bloc, 4f);
            cadrage.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 0);
            blocCadrage = cadrage.gameObject;
            var retourEntretien = Bouton(cadrage, "RetourEntretien", 17, 38f);
            retourEntretien.libelle.text = Langue.T("← Retour");
            retourEntretien.bouton.onClick.AddListener(FermerEntretien);
            titreCadrage = Texte(cadrage, "Ou", 17, Color.white, 26f, gras: true);
            listeCadrage = Pile("Possibles", cadrage, 4f);
            listeCadrage.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 0);
            boutonVueRanch = Bouton(cadrage, "VueRanch", 17, 38f);
            boutonVueRanch.libelle.text = Langue.T("Voir tout le ranch");
            boutonVueRanch.bouton.onClick.AddListener(() => QuitterCadrage?.Invoke());
            grilleZones = FabriqueUI.Rect("Zones", bloc);
            var grille = grilleZones.gameObject.AddComponent<GridLayoutGroup>();
            grille.cellSize = new Vector2(199f, 38f);
            grille.spacing = new Vector2(6f, 6f);
            grille.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grille.constraintCount = 2;
            titreMateriel = Texte(bloc, "TitreMateriel", 18, Or, 26f, gras: true);
            titreMateriel.text = Langue.T("Matériel");
            // Soigneur : une ligne par besoin (ce qu'on lui a donné) ; un clic montre les choix possibles.
            var lignesMateriel = Pile("Besoins", bloc, 4f);
            lignesMateriel.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 0);
            blocLignes = lignesMateriel.gameObject;
            foreach (Besoin besoin in System.Enum.GetValues(typeof(Besoin)))
            {
                var (bouton, libelle) = Bouton(lignesMateriel, besoin.ToString(), 17, 40f);
                libelle.alignment = TextAlignmentOptions.Left;
                bouton.onClick.AddListener(() => OuvrirChoix(besoin));
                lignesBesoins.Add((besoin, bouton, libelle));
            }
            // Le choix pour un besoin : « ← Retour », puis un bouton par choix possible.
            var choixMateriel = Pile("Choix", bloc, 4f);
            choixMateriel.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 0);
            blocChoix = choixMateriel.gameObject;
            var retourChoix = Bouton(choixMateriel, "RetourChoix", 17, 38f);
            retourChoix.libelle.text = Langue.T("← Retour");
            retourChoix.bouton.onClick.AddListener(AnnulerChoix);
            titreChoix = Texte(choixMateriel, "TitreChoix", 17, Color.white, 26f, gras: true);
            listeChoix = Pile("Possibles", choixMateriel, 4f);
            listeChoix.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 0);
            choixVide = Texte(choixMateriel, "ChoixVide", 15, Gris, 22f);
            // Ramasseur : son panier, et ceux qui l'attendent dans les coffres de ses poulaillers.
            texteOeufs = Texte(bloc, "Paniers", 17, Color.white, 52f);
            infos = Texte(bloc, "Infos", 15, Gris, 40f);
            // En bas : « Renvoyer » et « Retour » (à la liste) côte à côte.
            var actions = Rangee("Actions", bloc);
            boutons = actions.gameObject;
            var retour = Bouton(actions, "Retour", 17, 40f, CouleurChoisi);
            retour.libelle.text = Langue.T("Retour");
            retour.bouton.onClick.AddListener(() => Choisir(null));
            var renvoyer = Bouton(actions, "Renvoyer", 17, 40f, CouleurRenvoyer);
            renvoyer.libelle.text = Langue.T("Renvoyer");
            renvoyer.bouton.onClick.AddListener(() => confirmer = true);

            // La confirmation, à la place de ces boutons : la question, puis « Oui, le renvoyer » et « Annuler ».
            var question = Pile("Confirmation", bloc, 6f);
            confirmation = question.gameObject;
            texteConfirmation = Texte(question, "Question", 17, Color.white, 44f, TextAnchor.MiddleCenter);
            var choix = Rangee("Choix", question);
            var oui = Bouton(choix, "Oui", 17, 40f, CouleurRenvoyer);
            oui.libelle.text = Langue.T("Oui, le renvoyer");
            oui.bouton.onClick.AddListener(() =>
            {
                Choisi.Renvoyer();
                Choisir(null);
            });
            var non = Bouton(choix, "Non", 17, 40f);
            non.libelle.text = Langue.T("Annuler");
            non.bouton.onClick.AddListener(() => confirmer = false);
            panneau.SetActive(false);
        }

        void Choisir(Employe employe)
        {
            besoinEnChoix = null;
            choixEntretien = false;
            if (Choisi != employe) QuitterCadrage?.Invoke();
            Choisi = employe;
            confirmer = false;
        }

        // Une rangée de boutons côte à côte, de même largeur.
        static RectTransform Rangee(string nom, Transform parent)
        {
            var rect = FabriqueUI.Rect(nom, parent);
            rect.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
            var cote = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            cote.spacing = 8f;
            cote.childControlWidth = cote.childControlHeight = true;
            cote.childForceExpandWidth = cote.childForceExpandHeight = true;
            return rect;
        }

        static RectTransform Pile(string nom, Transform parent, float espace)
        {
            var rect = FabriqueUI.Rect(nom, parent);
            var pile = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            pile.spacing = espace;
            pile.padding = new RectOffset(4, 4, 4, 4);
            pile.childControlWidth = pile.childControlHeight = true;
            pile.childForceExpandWidth = true;
            pile.childForceExpandHeight = false;
            return rect;
        }

        static TMP_Text Texte(Transform parent, string nom, int taille, Color couleur, float hauteur, TextAnchor alignement = TextAnchor.MiddleLeft,
            bool gras = false)
        {
            var texte = FabriqueUI.Texte(parent, nom, "", taille, alignement, couleur);
            if (gras) texte.fontStyle = FontStyles.Bold;
            texte.gameObject.AddComponent<LayoutElement>().preferredHeight = hauteur;
            return texte;
        }

        static (Button bouton, TMP_Text libelle) Bouton(Transform parent, string nom, int taille, float hauteur, Color? couleur = null)
        {
            var bouton = FabriqueUI.Bouton(parent, nom, "", taille, couleur ?? CouleurBouton);
            bouton.gameObject.AddComponent<LayoutElement>().preferredHeight = hauteur;
            var libelle = bouton.GetComponentInChildren<TMP_Text>();
            libelle.enableAutoSizing = true;
            libelle.fontSizeMin = 12;
            libelle.fontSizeMax = taille;
            libelle.margin = new Vector4(10f, 0f, 10f, 0f);
            return (bouton, libelle);
        }

        public void Montrer(bool visible, Mains mainsDuJoueur)
        {
            mains = mainsDuJoueur;
            panneau.SetActive(visible);
            if (!visible) foreach (var contour in contours) contour.enabled = false;
        }

        static List<Employe> Salaries()
        {
            var salaries = new List<Employe>();
            foreach (var employe in Employe.Tous) if (employe.Recrute) salaries.Add(employe);
            return salaries;
        }

        static List<Component> ZonesPossibles()
        {
            var zones = new List<Component>();
            foreach (var paturage in Paturage.Tous) zones.Add(paturage);
            foreach (var poulailler in Poulailler.Tous) zones.Add(poulailler);
            return zones;
        }

        // Chaque image tant que la page est ouverte ; « survolee » : l'enclos sous la souris sur la vue (ou null).
        public void Rafraichir(Component survolee)
        {
            var salaries = Salaries();
            if (Choisi && !Choisi.Recrute) Choisir(null);
            // La liste, ou la configuration du salarié choisi.
            titre.text = Langue.T(Choisi ? $"{Choisi.Nom}    <size=18><color=#FFD966>{Choisi.Salaire} €/jour</color></size>"
                : salaries.Count == 0 ? "Tes salariés" : $"Tes salariés ({salaries.Count})");
            vide.gameObject.SetActive(!Choisi && salaries.Count == 0);
            liste.gameObject.SetActive(!Choisi);
            detail.SetActive(Choisi);

            if (!MemesEmployes(salaries)) RefaireLignes(salaries);
            foreach (var (employe, _, libelle) in lignes)
            {
                libelle.text = Langue.T($"<b>{employe.Nom}</b>    <color=#FFD966>{employe.Salaire} €/jour</color>\n" +
                               $"<size=15>{NomDuRole(employe.Role)}</size>");
                // Sa paie du jour : sans elle, il ne fait rien.
                if (!boutonsPayer.TryGetValue(employe, out var payer)) continue;
                bool paye = employe.PayeAujourdhui;
                payer.bouton.interactable = !paye && Argent.Solde >= employe.Salaire;
                payer.libelle.text = Langue.T(paye ? "Payé" : $"Payer {employe.Salaire} €");
            }

            var zones = ZonesPossibles();
            if (!MemesZones(zones)) RefaireZones(zones);
            if (Choisi)
            {
                etat.text = Langue.T(Capitaliser(Choisi.Activite));
                foreach (var (role, bouton) in boutonsRoles)
                    bouton.image.color = Choisi.Role == role ? CouleurChoisi : CouleurBouton;
                bool soigneur = Choisi.Role == RoleEmploye.Soigneur, ramasseur = Choisi.Role == RoleEmploye.Ramasseur;
                bool entretient = soigneur || ramasseur;
                if (!entretient) choixEntretien = false;
                titreZones.gameObject.SetActive(entretient);
                titreZones.text = Langue.T(soigneur ? $"À entretenir ({Choisi.Stocks.Count}/{Choisi.StocksMax})"
                    : $"Poulaillers ({Choisi.Zones.Count}/{Choisi.ZonesMax})");
                // Ce qu'il entretient, et le bouton pour le choisir ; ou, pendant le choix, tout ce qui peut l'être.
                listeStocks.gameObject.SetActive(entretient && !choixEntretien);
                boutonChoisirEntretien.bouton.gameObject.SetActive(entretient && !choixEntretien);
                boutonChoisirEntretien.libelle.text = Langue.T(soigneur ? "+ Choisir quoi entretenir" : "+ Choisir les poulaillers");
                blocCadrage.SetActive(entretient && choixEntretien);
                grilleZones.gameObject.SetActive(false);
                if (entretient) RafraichirEntretien(soigneur);
                foreach (var (zone, bouton, _) in boutonsZones)
                {
                    // Soigneur : la zone en vert s'il y a des stocks (un clic y amène la caméra) ; ramasseur : ses poulaillers.
                    bool verte = soigneur ? ADesStocksDans(Choisi, zone) : Choisi.SOccupeDe(zone);
                    bouton.image.color = verte ? CouleurChoisi : CouleurBouton;
                    bouton.interactable = soigneur || verte || (!Choisi.ZonesPleines && Choisi.ZoneUtile(zone));
                }
                // Le soigneur n'a de matériel à recevoir qu'une fois qu'on lui a confié quelque chose à entretenir.
                titreMateriel.gameObject.SetActive(ramasseur || (soigneur && Choisi.Stocks.Count > 0));
                if (!soigneur) besoinEnChoix = null;
                blocLignes.SetActive(soigneur && !besoinEnChoix.HasValue);
                blocChoix.SetActive(soigneur && besoinEnChoix.HasValue);
                texteOeufs.gameObject.SetActive(ramasseur);
                if (soigneur) RafraichirMateriel();
                if (ramasseur)
                {
                    int paniers = Choisi.PaniersDisponibles;
                    texteOeufs.text = Langue.T((Choisi.Panier ? "Porte un panier" : "Pas de panier") + "\n" +
                                      (paniers == 0 ? "Aucun panier dans les coffres de ses poulaillers" : $"Paniers dans les coffres : {paniers}"));
                }
                infos.text = Langue.T($"Travaille {Choisi.Horaires}");
                boutons.SetActive(!confirmer);
                confirmation.SetActive(confirmer);
                texteConfirmation.text = Langue.T($"Es-tu sûr de vouloir renvoyer {Choisi.Nom} ?\n<size=14><color=#C0D8FF>Son matériel retournera dans l'armoire.</color></size>");
            }
            Entourer(survolee);
        }

        bool MemesEmployes(List<Employe> salaries)
        {
            if (salaries.Count != lignes.Count) return false;
            for (int i = 0; i < salaries.Count; i++) if (lignes[i].employe != salaries[i]) return false;
            return true;
        }

        void RefaireLignes(List<Employe> salaries)
        {
            foreach (var (_, bouton, _) in lignes) Destroy(bouton.gameObject);
            lignes.Clear();
            boutonsPayer.Clear();
            foreach (var employe in salaries)
            {
                // Deux lignes : son nom et son salaire, puis son rôle ; à droite, le bouton pour le payer.
                var (bouton, libelle) = Bouton(liste, employe.Nom, 18, 58f);
                libelle.alignment = TextAlignmentOptions.Left;
                libelle.enableAutoSizing = false;
                libelle.textWrappingMode = TextWrappingModes.NoWrap;
                libelle.overflowMode = TextOverflowModes.Ellipsis;
                libelle.margin = new Vector4(10f, 0f, 130f, 0f);
                bouton.onClick.AddListener(() => Choisir(employe));
                var payer = FabriqueUI.Bouton(bouton.transform, "Payer", "", 15, CouleurChoisi);
                FabriqueUI.Placer((RectTransform)payer.transform, new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(118f, 40f));
                var couleurs = payer.colors;
                couleurs.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
                payer.colors = couleurs;
                payer.onClick.AddListener(() => employe.Payer());
                lignes.Add((employe, bouton, libelle));
                boutonsPayer[employe] = (payer, payer.GetComponentInChildren<TMP_Text>());
            }
        }

        // ───── Le matériel du soigneur : une ligne par besoin, et le choix d'une chose à lui donner ─────

        static string NomDuBesoin(Besoin besoin) => besoin switch
        {
            Besoin.Source => "Source",
            Besoin.Brouette => "Brouette",
            _ => "Réserve",
        };

        // Vrai si ce qu'il entretient en a besoin : la source et la réserve (son seau) pour l'eau, la brouette pour le
        // foin, la réserve (les sacs) pour les graines.
        bool Utile(Besoin besoin) => besoin switch
        {
            Besoin.Source => Choisi.EntretientDeLEau,
            Besoin.Brouette => Choisi.EntretientDuFoin,
            _ => Choisi.EntretientDeLEau || Choisi.EntretientDesGraines,
        };

        // Ce qu'il a pour ce besoin, en quelques mots.
        string Valeur(Besoin besoin)
        {
            switch (besoin)
            {
                case Besoin.Source: return Choisi.Source ? NomDeChose(Choisi.Source) : "Aucune";
                case Besoin.Brouette: return Choisi.Brouette ? NomDeChose(Choisi.Brouette) : "Aucune";
                default: return Choisi.Reserve ? NomDeChose(Choisi.Reserve) + EtatDe(Choisi.Reserve) : "Aucune";
            }
        }

        // Ce qu'on peut lui donner pour ce besoin (une source, une brouette, une réserve : une armoire ou un coffre, où il
        // prend les objets dont il a besoin, comme son seau ou les sacs de graines).
        static List<Component> Possibles(Besoin besoin)
        {
            var liste = new List<Component>();
            switch (besoin)
            {
                case Besoin.Source: foreach (var s in FindObjectsByType<Source>(FindObjectsSortMode.InstanceID)) liste.Add(s); break;
                case Besoin.Brouette: foreach (var b in Brouette.Toutes) liste.Add(b); break;
                default: foreach (var r in Stockage.Tous) liste.Add(r); break;
            }
            return liste;
        }

        // Ce qu'on lui a donné pour ce besoin (null : rien).
        Component Donne(Besoin besoin) => besoin switch
        {
            Besoin.Source => Choisi.Source,
            Besoin.Brouette => Choisi.Brouette,
            _ => Choisi.Reserve,
        };

        void RafraichirMateriel()
        {
            // Seulement les lignes dont il a besoin pour ce qu'il entretient.
            foreach (var (besoin, bouton, libelle) in lignesBesoins)
            {
                bouton.gameObject.SetActive(Utile(besoin));
                libelle.text = Langue.T($"<b>{NomDuBesoin(besoin)}</b>    {Valeur(besoin)}    <color=#C0D8FF>›</color>");
            }
            if (besoinEnChoix.HasValue && !Utile(besoinEnChoix.Value)) AnnulerChoix();
            if (besoinEnChoix.HasValue) RafraichirChoix(besoinEnChoix.Value);
        }

        void OuvrirChoix(Besoin besoin)
        {
            if (choixEntretien) FermerEntretien();
            besoinEnChoix = besoin;
            // La caméra au-dessus de ce qu'on peut choisir (pour un seau : l'armoire où il est).
            var points = new List<Vector3>();
            foreach (var chose in Possibles(besoin)) points.Add(PositionSurLaVue(chose));
            if (points.Count == 0) return;
            var bornes = new Bounds(points[0], Vector3.zero);
            foreach (var p in points) bornes.Encapsulate(p);
            CadrerSurPoint?.Invoke(bornes.center, Mathf.Max(bornes.size.x, bornes.size.z, 8f));
        }

        public bool EnChoix => besoinEnChoix.HasValue;

        public void AnnulerChoix()
        {
            if (!besoinEnChoix.HasValue) return;
            besoinEnChoix = null;
            QuitterCadrage?.Invoke();
        }

        // On lui donne cette chose pour le besoin en cours, puis retour aux lignes du matériel.
        public void Donner(Component chose)
        {
            if (!besoinEnChoix.HasValue || !Choisi || !chose) return;
            switch (besoinEnChoix.Value)
            {
                case Besoin.Source: Choisi.DonnerSource(chose as Source); break;
                case Besoin.Brouette: Choisi.DonnerBrouette(chose as Brouette); break;
                default: Choisi.DonnerReserve(chose as Stockage); break;
            }
            AnnulerChoix();
        }

        // Ce qu'on vise sur la vue, si c'est une des choses qu'on peut choisir (null : rien).
        public Component PossibleSous(Collider collider)
        {
            if (!besoinEnChoix.HasValue || !collider) return null;
            foreach (var chose in Possibles(besoinEnChoix.Value))
            {
                // Un seau est dans l'armoire : viser l'armoire le choisit.
                Transform t = chose is Recipient r && ArmoireDe(r) is { } armoire ? armoire.transform : chose.transform;
                if (collider.transform.IsChildOf(t)) return chose;
            }
            return null;
        }

        void RafraichirChoix(Besoin besoin)
        {
            titreChoix.text = Langue.T(NomDuBesoin(besoin));
            // Seulement les choses possibles : « Aucune » n'est pas un choix, c'est ce qu'il a tant qu'on ne lui a rien donné.
            var possibles = Possibles(besoin);
            bool memes = boutonsChoix.Count == possibles.Count;
            for (int i = 0; memes && i < possibles.Count; i++) memes = boutonsChoix[i].chose == possibles[i];
            if (!memes)
            {
                foreach (var (_, bouton, _) in boutonsChoix) Destroy(bouton.gameObject);
                boutonsChoix.Clear();
                foreach (var chose in possibles)
                {
                    var (bouton, libelle) = Bouton(listeChoix, "Possible", 16, 36f);
                    bouton.onClick.AddListener(() => Donner(chose));
                    boutonsChoix.Add((chose, bouton, libelle));
                }
            }
            var donne = Donne(besoin);
            foreach (var (chose, bouton, libelle) in boutonsChoix)
            {
                libelle.text = Langue.T(NomDeChose(chose) + EtatDe(chose));
                bouton.image.color = chose == donne ? CouleurChoisi : CouleurBouton;
            }
            choixVide.gameObject.SetActive(possibles.Count == 0);
            choixVide.text = Langue.T("Rien au ranch");
        }

        // Où est une chose qu'on peut choisir, sur la vue (un seau : son armoire).
        static Vector3 PositionSurLaVue(Component chose) =>
            chose is Recipient r && ArmoireDe(r) is { } armoire ? armoire.transform.position : chose.transform.position;

        static Armoire ArmoireDe(Recipient r)
        {
            foreach (var armoire in Armoire.Toutes) if (armoire.CaseDe(r) >= 0) return armoire;
            return null;
        }

        // « Seau », « Brouette 1 », « Source 2 », « Armoire », « Coffre · le terrain niveau 1 » (numérotés s'il y en a
        // plusieurs).
        public static string NomDeChose(Component chose)
        {
            switch (chose)
            {
                case Brouette b: return NomDeBrouette(b);
                case Recipient r: return Capitaliser(r.Nom.StartsWith("le ") || r.Nom.StartsWith("la ") ? r.Nom.Substring(3) : r.Nom);
                case Source s: return Numerote("Source", s, FindObjectsByType<Source>(FindObjectsSortMode.InstanceID));
                case Armoire a: return Numerote("Armoire", a, FindObjectsByType<Armoire>(FindObjectsSortMode.InstanceID));
                case Stockage st:
                    Component zone = st.GetComponentInParent<Poulailler>();
                    if (!zone) zone = st.GetComponentInParent<Paturage>();
                    return zone ? $"{st.Nom} · {Employe.NomDeZone(zone)}" : st.Nom;
                default: return chose ? chose.name : "";
            }
        }

        static string Numerote<T>(string nom, T chose, T[] toutes) where T : Component =>
            toutes.Length <= 1 ? nom : $"{nom} {System.Array.IndexOf(toutes, chose) + 1}";

        // Ce qui peut gêner (une brouette dans tes mains, prise par un autre salarié…), en fin de bouton.
        string EtatDe(Component chose)
        {
            // Une réserve : vide, ou combien d'objets elle contient.
            if (chose is Stockage reserve)
            {
                int objets = reserve.Occupees;
                return objets == 0 ? " · vide" : objets == 1 ? " · 1 objet" : $" · {objets} objets";
            }
            if (chose is Brouette b)
            {
                var proprietaire = Employe.AQuiEst(b);
                string ou = b.Employe ? $" · poussée par {b.Employe.Nom}" : b.PousseeParLeJoueur || !b.gameObject.activeInHierarchy ? " · chez toi" : "";
                return ou + (proprietaire && proprietaire != Choisi ? $" · à {proprietaire.Nom}" : "");
            }
            var autres = new List<string>();
            foreach (var e in Salaries())
                if (e != Choisi && e.Source == chose) autres.Add(e.Nom);
            return autres.Count > 0 ? $" · {string.Join(", ", autres)}" : "";
        }

        // « Brouette 1 », « Brouette moyenne 2 » : numérotées dans l'ordre du ranch.
        public static string NomDeBrouette(Brouette b)
        {
            int numero = 1;
            foreach (var autre in Brouette.Toutes)
            {
                if (autre == b) break;
                numero++;
            }
            return $"{(b.EstMoyenne ? "Brouette moyenne" : "Brouette")} {numero}";
        }

        bool MemesZones(List<Component> zones)
        {
            if (zones.Count != boutonsZones.Count) return false;
            for (int i = 0; i < zones.Count; i++) if (boutonsZones[i].zone != zones[i]) return false;
            return true;
        }

        void RefaireZones(List<Component> zones)
        {
            foreach (var (_, bouton, _) in boutonsZones) Destroy(bouton.gameObject);
            boutonsZones.Clear();
            foreach (var zone in zones)
            {
                var bouton = FabriqueUI.Bouton(grilleZones, "Zone", Employe.NomDeZone(zone), 15, CouleurBouton);
                var libelle = bouton.GetComponentInChildren<TMP_Text>();
                libelle.enableAutoSizing = true;
                libelle.fontSizeMin = 11;
                libelle.fontSizeMax = 15;
                libelle.margin = new Vector4(6f, 0f, 6f, 0f);
                bouton.onClick.AddListener(() =>
                {
                    if (!Choisi) return;
                    if (Choisi.Role == RoleEmploye.Soigneur) Cadrer?.Invoke(zone);
                    else Choisi.BasculerZone(zone);
                });
                boutonsZones.Add((zone, bouton, libelle));
            }
        }

        static bool ADesStocksDans(Employe employe, Component zone)
        {
            foreach (var stock in employe.Stocks) if (stock && Employe.ZoneDe(stock.transform.position) == zone) return true;
            return false;
        }

        // Ce qu'il entretient (soigneur : ses abreuvoirs, râteliers, mangeoires ; ramasseur : ses poulaillers), chacun
        // avec ✕ pour le lui retirer ; pendant le choix, tout ce qu'il peut entretenir (une zone seulement si la caméra
        // y est), coché en vert, grisé quand il en a déjà le maximum.
        void RafraichirEntretien(bool soigneur)
        {
            var confies = new List<Component>(soigneur ? Choisi.Stocks : Choisi.Zones);
            RefaireSiChange(boutonsStocks, confies, listeStocks, chose => Basculer(chose, soigneur));
            foreach (var (chose, bouton, libelle) in boutonsStocks)
            {
                if (!chose) continue;
                libelle.text = Langue.T((soigneur ? Employe.NomDeStock(chose, avecZone: true) : Employe.NomDeZone(chose)) + "    <color=#FFB0A0>✕</color>");
                bouton.image.color = CouleurChoisi;
            }
            if (!choixEntretien) return;

            titreCadrage.text = Langue.T(ZoneCadree ? Employe.NomDeZone(ZoneCadree) : "Tout le ranch");
            boutonVueRanch.bouton.gameObject.SetActive(ZoneCadree);
            var possibles = new List<Component>();
            if (soigneur)
            {
                if (ZoneCadree) possibles.AddRange(Employe.StocksDe(ZoneCadree));
                else foreach (var zone in ZonesPossibles()) possibles.AddRange(Employe.StocksDe(zone));
            }
            else foreach (var poulailler in Poulailler.Tous) possibles.Add(poulailler);
            RefaireSiChange(boutonsStocksZone, possibles, listeCadrage, chose => Basculer(chose, soigneur));
            foreach (var (chose, bouton, libelle) in boutonsStocksZone)
            {
                if (!chose) continue;
                bool coche = soigneur ? Choisi.SOccupeDuStock(chose) : Choisi.SOccupeDe(chose);
                var autres = new List<string>();
                foreach (var e in Salaries())
                    if (e != Choisi && (soigneur ? e.SOccupeDuStock(chose) : e.SOccupeDe(chose))) autres.Add(e.Nom);
                string nom = soigneur ? Employe.NomDeStock(chose, avecZone: !ZoneCadree) : Employe.NomDeZone(chose);
                libelle.text = Langue.T(nom + (autres.Count > 0 ? $" · {string.Join(", ", autres)}" : ""));
                bouton.image.color = coche ? CouleurChoisi : CouleurBouton;
                bouton.interactable = coche || !(soigneur ? Choisi.StocksPleins : Choisi.ZonesPleines);
            }
        }

        // Coche ou décoche une chose à entretenir (un stock pour le soigneur, un poulailler pour le ramasseur).
        void Basculer(Component chose, bool soigneur)
        {
            if (soigneur) Choisi.BasculerStock(chose);
            else Choisi.BasculerZone(chose);
        }

        // Refait les boutons d'une liste de stocks si elle a changé.
        void RefaireSiChange(List<(Component stock, Button bouton, TMP_Text libelle)> boutons, List<Component> stocks, RectTransform parent,
            System.Action<Component> clic)
        {
            bool memes = boutons.Count == stocks.Count;
            for (int i = 0; memes && i < stocks.Count; i++) memes = boutons[i].stock == stocks[i];
            if (memes) return;
            foreach (var (_, bouton, _) in boutons) Destroy(bouton.gameObject);
            boutons.Clear();
            foreach (var stock in stocks)
            {
                var (bouton, libelle) = Bouton(parent, "Stock", 16, 36f);
                bouton.onClick.AddListener(() => { if (Choisi && stock) clic(stock); });
                boutons.Add((stock, bouton, libelle));
            }
        }

        static readonly Color ContourCadrage = new Color(1f, 1f, 1f, 0.5f);

        // Sur la vue du ciel : ce qui est confié au salarié choisi en vert (ses stocks, ou ses poulaillers), ce qui est
        // sous la souris (zone ou stock) en blanc, et la zone où est la caméra en blanc léger.
        void Entourer(Component survole)
        {
            int n = 0;
            // Un choix de matériel : tout ce qu'on peut choisir est entouré, ce qu'il a déjà en vert, ce qui est sous la
            // souris en blanc (un seau : son armoire).
            if (Choisi && besoinEnChoix.HasValue)
            {
                var donne = Donne(besoinEnChoix.Value);
                foreach (var chose in Possibles(besoinEnChoix.Value))
                {
                    Component surLaVue = chose is Recipient r && ArmoireDe(r) is { } armoire ? armoire : chose;
                    Tracer(n++, surLaVue, chose == donne ? ContourZone : chose == survole ? ContourSurvol : ContourCadrage);
                }
                for (int i = n; i < contours.Count; i++) contours[i].enabled = false;
                return;
            }
            // Le choix de ce qu'il entretient : ce qu'on peut cocher est entouré (soigneur sur tout le ranch : les zones ;
            // caméra sur une zone : ses stocks ; ramasseur : les poulaillers), ce qu'il a déjà en vert.
            if (Choisi && choixEntretien)
            {
                var possibles = new List<Component>();
                if (Choisi.Role == RoleEmploye.Soigneur)
                {
                    if (ZoneCadree) possibles.AddRange(Employe.StocksDe(ZoneCadree));
                    else possibles.AddRange(ZonesPossibles());
                }
                else possibles.AddRange(Poulailler.Tous);
                foreach (var chose in possibles)
                {
                    if (!chose) continue;
                    bool coche = Choisi.SOccupeDuStock(chose) || Choisi.SOccupeDe(chose);
                    Tracer(n++, chose, coche ? ContourZone : chose == survole ? ContourSurvol : ContourCadrage);
                }
                for (int i = n; i < contours.Count; i++) contours[i].enabled = false;
                return;
            }
            if (Choisi)
            {
                if (Choisi.Role == RoleEmploye.Soigneur)
                {
                    foreach (var stock in Choisi.Stocks) if (stock) Tracer(n++, stock, stock == survole ? ContourSurvol : ContourZone);
                }
                else
                    foreach (var zone in Choisi.Zones) if (zone) Tracer(n++, zone, zone == survole ? ContourSurvol : ContourZone);
            }
            if (survole && !(Choisi && (Choisi.SOccupeDe(survole) || Choisi.SOccupeDuStock(survole)))) Tracer(n++, survole, ContourSurvol);
            for (int i = n; i < contours.Count; i++) contours[i].enabled = false;
        }

        // Les coins d'une zone (son enclos) ou d'un stock (la boîte de ses meshes, un peu agrandie), au sol.
        static Vector3[] CoinsDe(Component chose)
        {
            if (chose is Paturage || chose is Poulailler) return Employe.Coins(chose);
            var t = chose.transform;
            var forme = Abreuvoir.BoiteDesMeshes(t);
            float x0 = forme.min.x - 0.15f, x1 = forme.max.x + 0.15f, z0 = forme.min.z - 0.15f, z1 = forme.max.z + 0.15f;
            return new[] { t.TransformPoint(x0, 0f, z0), t.TransformPoint(x1, 0f, z0), t.TransformPoint(x1, 0f, z1), t.TransformPoint(x0, 0f, z1) };
        }

        void Tracer(int index, Component zone, Color couleur)
        {
            while (contours.Count <= index)
            {
                var ligne = new GameObject("ContourZoneSalarie").AddComponent<LineRenderer>();
                ligne.transform.SetParent(transform, false);
                if (materiauContour) ligne.material = new Material(materiauContour);
                ligne.useWorldSpace = true;
                ligne.loop = true;
                ligne.widthMultiplier = 0.3f;
                ligne.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                contours.Add(ligne);
            }
            var contour = contours[index];
            var coins = CoinsDe(zone);
            bool enclos = zone is Paturage || zone is Poulailler;
            for (int i = 0; i < coins.Length; i++) coins[i].y = enclos ? 0.45f : 0.6f;
            // Un trait fin, de la même épaisseur à l'écran quelle que soit la hauteur de la caméra.
            contour.widthMultiplier = hauteurVue * (enclos ? 0.006f : 0.0035f);
            contour.positionCount = coins.Length;
            contour.SetPositions(coins);
            contour.material.color = couleur;
            contour.enabled = true;
        }

        // ───── Les visages sur la vue du ciel ─────

        const float TailleVisage = 44f;
        // La hauteur de la caméra de la vue du ciel (pour l'épaisseur des traits).
        float hauteurVue = 30f;
        static readonly Color CadreVisage = new Color(1f, 1f, 1f, 0.85f);
        static readonly Color FondVisage = new Color(0.86f, 0.8f, 0.68f);
        RectTransform conteneurVisages;
        readonly List<(RectTransform cadre, Image photo, TMP_Text initiale)> visages = new List<(RectTransform, Image, TMP_Text)>();

        // Un seul visage par salarié, au-dessus de lui (là où il est en ce moment).
        // Sous les panneaux du PC, et sans bloquer la souris. « camera » null : tout est caché. Cachés aussi pendant qu'on
        // règle un salarié de près (caméra sur une zone, choix de matériel) : ses traits verts suffisent, et on y voit clair.
        public void AfficherVisages(Camera camera)
        {
            if (!conteneurVisages)
            {
                conteneurVisages = FabriqueUI.Rect("VisagesSalaries", panneau.transform.parent);
                FabriqueUI.Etirer(conteneurVisages);
                conteneurVisages.SetAsFirstSibling();
            }
            if (camera) hauteurVue = camera.transform.position.y;
            int n = 0;
            bool reglageDePres = panneau.activeSelf && (ZoneCadree || besoinEnChoix.HasValue || choixEntretien);
            if (camera && !reglageDePres)
            {
                var canvas = (RectTransform)conteneurVisages.parent;
                foreach (var e in Salaries())
                {
                    Vector3 ecran = camera.WorldToScreenPoint(e.transform.position);
                    if (ecran.z <= 0f) continue;
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, ecran, null, out var point);
                    MontrerVisage(n++, e, point + new Vector2(0f, TailleVisage * 0.7f));
                }
            }
            for (int i = n; i < visages.Count; i++) visages[i].cadre.gameObject.SetActive(false);
        }

        void MontrerVisage(int index, Employe e, Vector2 position)
        {
            var (cadre, photo, initiale) = Visage(index);
            cadre.localPosition = position;
            photo.sprite = e.Visage;
            photo.enabled = e.Visage;
            initiale.text = e.Visage ? "" : e.Nom.Substring(0, 1);
        }

        // Un cadre blanc, la photo dedans (ou l'initiale s'il n'a pas de photo).
        (RectTransform cadre, Image photo, TMP_Text initiale) Visage(int index)
        {
            while (visages.Count <= index)
            {
                var cadre = FabriqueUI.Panneau(conteneurVisages, "Visage", CadreVisage);
                cadre.rectTransform.sizeDelta = new Vector2(TailleVisage, TailleVisage);
                var fond = FabriqueUI.Panneau(cadre.transform, "Fond", FondVisage);
                FabriqueUI.Etirer(fond.rectTransform, 3f);
                var photo = FabriqueUI.Panneau(cadre.transform, "Photo", Color.white);
                photo.preserveAspect = true;
                FabriqueUI.Etirer(photo.rectTransform, 3f);
                var initiale = FabriqueUI.Texte(cadre.transform, "Initiale", "", 28, TextAnchor.MiddleCenter, new Color(0.2f, 0.15f, 0.1f));
                initiale.fontStyle = FontStyles.Bold;
                FabriqueUI.Etirer(initiale.rectTransform);
                visages.Add((cadre.rectTransform, photo, initiale));
            }
            var visage = visages[index];
            visage.cadre.gameObject.SetActive(true);
            return visage;
        }

        static string NomDuRole(RoleEmploye role) => role switch
        {
            RoleEmploye.Soigneur => "Soigneur",
            RoleEmploye.Ramasseur => "Ramasseur",
            _ => "Aucun rôle assigné",
        };

        static string Capitaliser(string texte) => string.IsNullOrEmpty(texte) ? texte : char.ToUpper(texte[0]) + texte.Substring(1);
    }
}
