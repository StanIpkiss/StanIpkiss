using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // LE CONTRAT À SIGNER (2026-12-17, Benjamin : « j'aimerais une autre interface pour comprendre que c'est important et que c'est un contrat, là on
    // dirait qu'on négocie juste » ; Docs/NegociationBoucherie.md « Le contrat »). Ouvert par MenuNegociation quand le client est fidèle.
    //  - Une grande feuille de papier à droite, le client en vrai à gauche, avec ce qu'il dit et sa patience dessous.
    //  - Sur la feuille : les bêtes par semaine, les jours de livraison, le prix, le total. On les règle et on propose (les règles : Negociation).
    //  - D'accord : les valeurs ne bougent plus, il SIGNE ; le joueur TRACE la sienne à la souris sur sa ligne (dorée), et la feuille est tamponnée.
    //    Le contrat ne commence qu'à la signature du joueur ; écran fermé avant : la feuille l'attend, déjà signée par le client.
    public class MenuContrat : MenuFlottant
    {
        static MenuContrat instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        public static bool Affiche => instance && instance.EstOuvert;
        public static bool Avec(Transform t) => t && Affiche && instance.commercant
            && (t.IsChildOf(instance.commercant.transform) || instance.commercant.transform.IsChildOf(t));

        const string Joueur = "John";
        const float Largeur = 620f, Hauteur = 820f, MargeDroite = 50f;
        const float CentreClient = 0.29f;      // où se tient le client dans l'image (de gauche à droite)
        const float HauteurTete = 0.15f, DureeApparition = 0.35f;

        static readonly Color Encre = StyleRanch.Encre, Gris = new Color(0.48f, 0.36f, 0.26f), Filet = new Color(0.62f, 0.5f, 0.38f);
        static readonly Color Papier = new Color(0.965f, 0.937f, 0.878f), Bande = new Color(0.914f, 0.863f, 0.765f), Plume = new Color(0.11f, 0.17f, 0.34f);
        static readonly Color Cuir = new Color(0.45f, 0.28f, 0.18f), CaseClaire = new Color(0.94f, 0.9f, 0.83f), Tampon = new Color(0.66f, 0.2f, 0.17f);
        static readonly Color Dore = new Color(0.9f, 0.68f, 0.28f), Eteint = new Color(0.16f, 0.1f, 0.07f, 0.9f);
        const string Vert = "#3D7024", Rouge = "#8F2B28";

        NegociationCommercant commercant;
        Negociation nego;
        Negociation.Offre offre;
        SigneDeTete signe;
        Transform tete;
        float apparition, tamponDepuis;
        bool signeParJoueur, tamponne;

        CanvasGroup groupe;
        RectTransform feuille, gauche, bulle, plaque, reglages, fige, tampon;
        TMP_Text entre, betes, betesDetail, betesTaureaux, quiPaye, prix, prixDetail, total, livraisons, livraisonsDetail, nomClient, pied, nomPlaque, parole;
        Button moinsBetes, plusBetes, moinsTaureaux, plusTaureaux, moinsPrix, plusPrix, accepter, proposer, signer, recommencer, partir;
        TMP_Text textePartir;
        SignatureDessinee saSignature;
        SignatureALaMain maSignature;
        Image aSigner;      // sa ligne, dorée tant qu'il n'a pas commencé
        TMP_Text croix;
        readonly List<Image> patience = new List<Image>();
        readonly List<(Button bouton, Image fond, TMP_Text nom, TMP_Text jours, TMP_Text part)> choix = new List<(Button, Image, TMP_Text, TMP_Text, TMP_Text)>();

        protected override bool Flouter => false;

        bool Accord => nego.Fin == Negociation.Issue.Accord;
        int PrixMin => Mathf.Max(50, nego.Demande.prix - 200);
        int PrixMax => nego.PrixMaxDit ? nego.PrixMax : nego.Demande.prix + 700;   // (son maximum, une fois qu'il l'a dit)
        int[] Fois => commercant.ReglesContrat.delais;

        public static void Ouvrir(NegociationCommercant commercant, Mains mains)
        {
            var menu = Obtenir(ref instance);
            if (!menu || !commercant || !mains || menu.EstOuvert) return;
            var nego = commercant.Demander();
            if (nego == null || !nego.Contrat) return;
            menu.commercant = commercant;
            menu.nego = nego;
            menu.offre = menu.Accord ? nego.Conclu : nego.Demande;
            menu.signe = SigneDeTete.De(commercant.transform);
            menu.tete = MenuNegociation.TeteDe(commercant.transform);
            menu.signeParJoueur = menu.tamponne = false;
            menu.OuvrirPour(mains);
            InterfaceJeu.Masquer(true);
            SonsInterface.Ouverture();
            menu.apparition = Time.unscaledTime;
            string nom = commercant.Nom;
            menu.entre.text = string.Format(Langue.T("entre {0} et {1}"), $"<b>{nom}</b>", $"<b>{Joueur}</b>");
            menu.quiPaye.text = string.Format(Langue.T("{0} paye chaque bête"), nom);
            menu.nomClient.text = menu.nomPlaque.text = nom;
            menu.saSignature.Effacer(nom);
            menu.maSignature.Effacer();
            if (menu.Accord) menu.saSignature.Signer(true);   // il avait déjà signé
            menu.MettreEnPage();
            menu.Montrer();
        }

        // ───── Construire ─────

        protected override void Construire(RectTransform racine)
        {
            FabriqueUI.Etirer(Panneau);
            Panneau.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.12f);
            groupe = Panneau.gameObject.AddComponent<CanvasGroup>();

            // la feuille
            var image = FabriqueUI.Panneau(Panneau, "Contrat", Color.white);
            image.sprite = StyleRanch.Feuille(Largeur, Hauteur, 4f, Papier);
            var ombre = image.gameObject.AddComponent<Shadow>();
            ombre.effectColor = new Color(0f, 0f, 0f, 0.4f);
            ombre.effectDistance = new Vector2(5f, -7f);
            feuille = image.rectTransform;
            FabriqueUI.Placer(feuille, new Vector2(1f, 0.5f), new Vector2(-MargeDroite, 0f), new Vector2(Largeur, Hauteur));
            Cadre(feuille, 14f, 14f, 592f, 792f, 2f, Filet);
            Cadre(feuille, 20f, 20f, 580f, 780f, 1f, Filet);

            var titre = Ecrire(feuille, 46, Encre, StyleRanch.Titre, 40f, 40f, 540f, 56f);
            titre.text = Langue.T("CONTRAT");
            titre.characterSpacing = 16f;
            entre = Ecrire(feuille, 19, Encre, StyleRanch.Courante, 40f, 100f, 540f, 26f);
            Trait(feuille, 190f, 138f, 240f, 2f, Filet);

            Ecrire(feuille, 18, Encre, StyleRanch.Courante, 40f, 154f, 540f, 24f).text = string.Format(Langue.T("Chaque semaine, {0} livre"), Joueur);
            betes = Ecrire(feuille, 30, Encre, StyleRanch.Titre, 170f, 182f, 280f, 44f);
            betesTaureaux = Ecrire(feuille, 24, Encre, StyleRanch.Titre, 164f, 218f, 292f, 34f);
            Reduire(betesTaureaux, 18f);
            betesDetail = Ecrire(feuille, 16, Gris, StyleRanch.Courante, 40f, 228f, 540f, 22f);
            Reduire(betesDetail, 13f);

            quiPaye = Ecrire(feuille, 18, Encre, StyleRanch.Courante, 40f, 354f, 540f, 24f);
            prix = Ecrire(feuille, 30, Encre, StyleRanch.Titre, 170f, 382f, 280f, 44f);
            prixDetail = Ecrire(feuille, 16, Gris, StyleRanch.Courante, 40f, 428f, 540f, 22f);

            Trait(feuille, 40f, 462f, 540f, 60f, Bande);
            total = Ecrire(feuille, 28, Encre, StyleRanch.Titre, 40f, 462f, 540f, 60f);
            Ecrire(feuille, 17, Encre, StyleRanch.Courante, 40f, 532f, 540f, 24f).text = string.Format(Langue.T("Valable tant que {0} livre à l'heure."), Joueur);

            // les signatures
            saSignature = Signature(60f);
            Trait(feuille, 340f, 660f, 220f, 2f, Encre);
            aSigner = FabriqueUI.Panneau(feuille, "À signer", Dore);
            Case(aSigner.rectTransform, 340f, 562f, 220f, 98f);
            croix = Ecrire(feuille, 21, Tampon, StyleRanch.Grasse, 342f, 634f, 22f, 26f);
            croix.text = "×";
            maSignature = FabriqueUI.Rect("Ma signature", feuille).gameObject.AddComponent<SignatureALaMain>();
            maSignature.color = Plume;
            Case(maSignature.rectTransform, 340f, 562f, 220f, 98f);
            nomClient = Ecrire(feuille, 17, Encre, StyleRanch.Courante, 60f, 666f, 220f, 24f);
            Ecrire(feuille, 17, Encre, StyleRanch.Courante, 340f, 666f, 220f, 24f).text = Joueur;

            // ce qui se règle (pendant qu'on discute)
            reglages = FabriqueUI.Rect("Réglages", feuille);
            FabriqueUI.Etirer(reglages);
            moinsBetes = Pas(120f, 186f, "−", () => ChangerBetes(-1));
            plusBetes = Pas(460f, 186f, "+", () => ChangerBetes(1));
            // (un taureau s'échange contre une vache, comme dans une vente)
            moinsTaureaux = Pas(120f, 217f, "−", () => offre.taureaux--);
            plusTaureaux = Pas(460f, 217f, "+", () => offre.taureaux++);
            moinsPrix = Pas(120f, 386f, "−", () => offre.prix = Mathf.Max(PrixMin, offre.prix - 10));
            plusPrix = Pas(460f, 386f, "+", () => offre.prix = Mathf.Min(PrixMax, offre.prix + 10));
            for (int i = 0; i < 3; i++) Choix(i);
            accepter = Bouton(reglages, 60f, 734f, 244f, false, "Accepter ses conditions", () => { commercant.AccepterSonOffre(); Repondre(); }).Item1;
            proposer = Bouton(reglages, 316f, 734f, 244f, true, "Proposer les miennes", () => { commercant.Proposer(offre); Repondre(); }).Item1;

            // ce qui est écrit pour de bon
            fige = FabriqueUI.Rect("Écrit", feuille);
            FabriqueUI.Etirer(fige);
            livraisons = Ecrire(fige, 19, Encre, StyleRanch.Grasse, 40f, 274f, 540f, 26f);
            livraisonsDetail = Ecrire(fige, 16, Gris, StyleRanch.Courante, 40f, 304f, 540f, 22f);

            signer = Bouton(feuille, 316f, 734f, 244f, true, "Signer", Signer).Item1;
            recommencer = Bouton(feuille, 60f, 734f, 244f, false, "Recommencer", () => maSignature.Effacer()).Item1;
            pied = Ecrire(feuille, 17, Encre, StyleRanch.Grasse, 40f, 704f, 540f, 24f);
            (partir, textePartir) = Bouton(feuille, 210f, 740f, 200f, true, "", Fermer);

            // le tampon
            tampon = FabriqueUI.Rect("Tampon", feuille);
            Case(tampon, 400f, 376f, 180f, 58f);
            tampon.pivot = new Vector2(0.5f, 0.5f);
            tampon.anchoredPosition = new Vector2(492f, -405f);
            tampon.localRotation = Quaternion.Euler(0f, 0f, 12f);
            Cadre(tampon, 0f, 0f, 180f, 58f, 4f, Tampon);
            var mot = Ecrire(tampon, 33, Tampon, StyleRanch.Titre, 8f, 0f, 164f, 58f);
            mot.text = Langue.T("SIGNÉ");
            Reduire(mot, 18f);

            // le client : ce qu'il dit, son nom et sa patience
            gauche = FabriqueUI.Rect("Client", Panneau);
            gauche.anchorMin = gauche.anchorMax = new Vector2(CentreClient, 0f);
            gauche.pivot = new Vector2(0.5f, 0f);
            gauche.anchoredPosition = new Vector2(0f, 40f);
            gauche.sizeDelta = Vector2.zero;
            var fondPlaque = FabriqueUI.Panneau(gauche, "Plaque", Color.white);
            StyleRanch.PoserRelief(fondPlaque, 400f, 44f, 8f, new Color(0.36f, 0.22f, 0.14f), new Color(0.24f, 0.15f, 0.1f), new Color(0.14f, 0.09f, 0.06f), 0.12f);
            plaque = fondPlaque.rectTransform;
            FabriqueUI.Placer(plaque, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(400f, 44f));
            nomPlaque = Ecrire(plaque, 19, StyleRanch.CremeClair, StyleRanch.Titre, 16f, 0f, 190f, 44f, TextAlignmentOptions.MidlineLeft);
            Reduire(nomPlaque, 14f);
            Ecrire(plaque, 15, StyleRanch.Creme, StyleRanch.Courante, 200f, 0f, 90f, 44f, TextAlignmentOptions.MidlineRight).text = Langue.T("Sa patience");
            var fondBulle = StyleRanch.Arrondi(gauche, "Bulle", StyleRanch.CremeClair, 2f);
            bulle = fondBulle.rectTransform;
            FabriqueUI.Placer(bulle, new Vector2(0.5f, 0f), new Vector2(0f, 56f), new Vector2(400f, 44f));
            parole = FabriqueUI.Texte(bulle, "Parole", "", 19, TextAnchor.MiddleCenter, Encre);
            if (StyleRanch.Courante) parole.font = StyleRanch.Courante;
            FabriqueUI.Etirer(parole.rectTransform);
        }

        static void Case(RectTransform r, float x, float y, float largeur, float hauteur) => MenuNegociation.Case(r, x, y, largeur, hauteur);
        static void Reduire(TMP_Text t, float mini) => MenuNegociation.Reduire(t, mini);
        static TMP_Text Ecrire(Transform parent, int taille, Color couleur, TMP_FontAsset police, float x, float y, float l, float h, TextAlignmentOptions alignement = TextAlignmentOptions.Center) =>
            MenuNegociation.Ecrire(parent, taille, couleur, police, alignement, x, y, l, h);

        static void Trait(Transform parent, float x, float y, float l, float h, Color couleur) => Case(FabriqueUI.Panneau(parent, "Trait", couleur).rectTransform, x, y, l, h);

        static void Cadre(Transform parent, float x, float y, float l, float h, float e, Color couleur)
        {
            Trait(parent, x, y, l, e, couleur);
            Trait(parent, x, y + h - e, l, e, couleur);
            Trait(parent, x, y + e, e, h - 2f * e, couleur);
            Trait(parent, x + l - e, y + e, e, h - 2f * e, couleur);
        }

        SignatureDessinee Signature(float x)
        {
            Trait(feuille, x, 660f, 220f, 2f, Encre);
            var s = FabriqueUI.Rect("Signature", feuille).gameObject.AddComponent<SignatureDessinee>();
            s.color = Plume;
            s.raycastTarget = false;
            Case(s.rectTransform, x, 572f, 220f, 86f);
            return s;
        }

        static (Button, TMP_Text) Bouton(Transform parent, float x, float y, float largeur, bool principal, string texte, System.Action clic)
        {
            var (b, t) = MenuNegociation.Bouton(parent, largeur, 44f, principal, texte);
            Case((RectTransform)b.transform, x, y, largeur, 44f);
            b.onClick.AddListener(() => clic());
            return (b, t);
        }

        // − ou + : un clic, ou appuyé longtemps pour aller vite.
        Button Pas(float x, float y, string texte, System.Action changer)
        {
            var (b, _) = MenuNegociation.Bouton(reglages, 40f, 36f, false, texte, true);
            Case((RectTransform)b.transform, x, y, 40f, 36f);
            b.gameObject.AddComponent<BoutonMaintenu>().Action = () => { changer(); MettreAJour(); };
            return b;
        }

        void Choix(int i)
        {
            const float L = 172f, H = 76f;
            var zone = FabriqueUI.Rect("Livraisons", reglages);
            Case(zone, 40f + i * 184f, 262f, L, H);
            var fond = zone.gameObject.AddComponent<Image>();
            StyleRanch.PoserRelief(fond, L, H, 6f, Color.white, new Color(0.96f, 0.96f, 0.96f), new Color(0.7f, 0.7f, 0.7f), 0.1f);
            var b = zone.gameObject.AddComponent<Button>();
            b.targetGraphic = fond;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            SonsInterface.Brancher(b);
            b.onClick.AddListener(() => { offre.delai = i; MettreAJour(); });
            var jours = Ecrire(zone, 15, Encre, StyleRanch.Courante, 4f, 28f, L - 8f, 20f);
            Reduire(jours, 12f);
            choix.Add((b, fond, Ecrire(zone, 17, Encre, StyleRanch.Grasse, 4f, 4f, L - 8f, 24f), jours, Ecrire(zone, 15, Encre, StyleRanch.Courante, 4f, 50f, L - 8f, 20f)));
        }

        // ───── Montrer ─────

        // Des vaches ET des taureaux : deux lignes à la place d'une, et les livraisons un peu plus bas.
        void MettreEnPage()
        {
            bool deux = nego.Melange;
            betesTaureaux.gameObject.SetActive(deux);
            moinsTaureaux.gameObject.SetActive(deux);
            plusTaureaux.gameObject.SetActive(deux);
            betes.fontSize = betes.fontSizeMax = deux ? 24f : 30f;
            betes.enableAutoSizing = deux;
            betes.fontSizeMin = 18f;
            Case(betes.rectTransform, deux ? 164f : 170f, deux ? 180f : 182f, deux ? 292f : 280f, deux ? 34f : 44f);
            Case((RectTransform)moinsBetes.transform, 120f, deux ? 179f : 186f, 40f, 36f);
            Case((RectTransform)plusBetes.transform, 460f, deux ? 179f : 186f, 40f, 36f);
            Case(betesDetail.rectTransform, 40f, deux ? 255f : 228f, 540f, 22f);
            for (int i = 0; i < choix.Count; i++) Case((RectTransform)choix[i].bouton.transform, 40f + i * 184f, deux ? 280f : 262f, 172f, 76f);
            Case(livraisons.rectTransform, 40f, deux ? 290f : 274f, 540f, 26f);
            Case(livraisonsDetail.rectTransform, 40f, deux ? 318f : 304f, 540f, 22f);
            Case(quiPaye.rectTransform, 40f, deux ? 359f : 354f, 540f, 24f);
        }

        void ChangerBetes(int pas)
        {
            offre.nombre = Mathf.Max(nego.Melange ? offre.taureaux + 1 : 1, offre.nombre + pas);
            if (nego.QueDesTaureaux) offre.taureaux = offre.nombre;
        }

        static string Combien(int n, string seul, string plusieurs) => $"{n} {Langue.T(n > 1 ? plusieurs : seul)}";
        static string Petit(string texte) => $"  <size=16>{texte}</size>";

        static string NomLivraisons(int fois) => Langue.T(fois > 1 ? $"{fois} livraisons" : "1 livraison");

        static string ALaFois(Negociation.Offre o, int fois)
        {
            int nombre = o.nombre;
            // (les mêmes à chaque livraison : on les dit)
            if (o.sexes && nombre % fois == 0 && o.taureaux % fois == 0)
            {
                string v = Combien(o.Vaches / fois, "vache", "vaches"), t = Combien(o.taureaux / fois, "taureau", "taureaux");
                return o.taureaux == 0 ? v : o.Vaches == 0 ? t : $"{v}, {t}";
            }
            int petite = nombre / fois, grande = NegociationCommercant.PartMax(nombre, fois);
            return petite == grande ? string.Format(Langue.T("{0} bêtes à la fois"), grande) : string.Format(Langue.T("{0} ou {1} à la fois"), petite, grande);
        }

        // Toute la feuille, selon où on en est.
        void Montrer()
        {
            bool enCours = nego.Fin == Negociation.Issue.EnCours;
            reglages.gameObject.SetActive(enCours);
            fige.gameObject.SetActive(!enCours);
            Plumer(false);    // (Rafraichir : quand il a fini de signer)
            tampon.gameObject.SetActive(false);
            partir.gameObject.SetActive(nego.Fin == Negociation.Issue.Non);
            textePartir.text = Langue.T("Partir");
            pied.text = nego.Fin == Negociation.Issue.Non ? Langue.T("Pas de contrat aujourd'hui") : "";
            MenuNegociation.EcrireBulle(bulle, parole, nego.Parole);
            int max = nego.PatienceMax;
            while (patience.Count < max)
            {
                var rond = FabriqueUI.Panneau(plaque, "Essai", Dore);
                rond.sprite = IconesDessinees.Cercle();
                patience.Add(rond);
            }
            for (int i = 0; i < patience.Count; i++)
            {
                patience[i].gameObject.SetActive(i < max);
                Case(patience[i].rectTransform, 300f + i * 18f, 15f, 14f, 14f);
                patience[i].color = i < nego.Patience ? Dore : Eteint;
            }
            if (signe) signe.Agacement(Accord ? 0f : 1f - nego.Patience / (float)max);
            MettreAJour();
        }

        // Les valeurs (à chaque geste, et les bêtes prêtes qui grandissent pendant ce temps).
        void MettreAJour()
        {
            bool enCours = nego.Fin == Negociation.Issue.EnCours;
            bool deux = nego.Melange;
            if (deux)
            {
                betes.text = Combien(offre.Vaches, "vache", "vaches") + Petit(string.Format(Langue.T("d'au moins {0} kg"), offre.poids));
                betesTaureaux.text = Combien(offre.taureaux, "taureau", "taureaux") + Petit(string.Format(Langue.T("d'au moins {0} kg"), offre.poidsTaureau));
            }
            else betes.text = !offre.sexes ? Combien(offre.nombre, "bête", "bêtes") : nego.QueDesTaureaux ? Combien(offre.nombre, "taureau", "taureaux") : Combien(offre.nombre, "vache", "vaches");
            prix.text = Negociation.Dollars(offre.prix) + (deux ? Petit(Langue.T("la vache")) : "");
            string leTaureau = deux ? string.Format(Langue.T("{0} le taureau"), $"<b>{Negociation.Dollars(offre.prix + offre.plusTaureau)}</b>") : "";
            total.text = string.Format(Langue.T("{0} par semaine"), Negociation.Dollars(offre.Total));
            string poids = string.Format(Langue.T("d'au moins {0} kg"), nego.QueDesTaureaux ? offre.poidsTaureau.ToString() : nego.PoidsMin.ToString("0"));
            int fois = Fois[offre.delai];
            if (!enCours)
            {
                betesDetail.text = deux ? "" : poids;
                prixDetail.text = leTaureau;
                livraisons.text = $"{NomLivraisons(fois)} : {NegociationCommercant.JoursEnClair(fois)}";
                livraisonsDetail.text = ALaFois(offre, fois);
                return;
            }
            int vachesPretes = offre.sexes ? commercant.PretesDe(Bovin.Sexe.Vache, 0f, offre.poids) : 0, taureauxPrets = offre.sexes ? commercant.PretesDe(Bovin.Sexe.Taureau, 0f, offre.poidsTaureau) : 0;
            int deja = !offre.sexes ? commercant.PretesMaintenant : nego.QueDesTaureaux ? taureauxPrets : vachesPretes, places = commercant.PlacesEnclos;
            bool Tient(int nombre, int d) => NegociationCommercant.PartMax(nombre, Fois[d]) <= places;
            // ce qu'il demande (et son maximum, une fois qu'il l'a dit) ; les bêtes prêtes, vertes s'il y a de quoi faire une livraison
            string lui = nego.PlafondDit ? string.Format(Langue.T("il en demande {0} à {1}"), nego.Demande.nombre, nego.Plafond) : string.Format(Langue.T("il en demande {0}"), nego.Demande.nombre);
            string pretes = string.Format(Langue.T("Prêtes maintenant : {0}"), deux ? $"{Combien(vachesPretes, "vache", "vaches")}, {Combien(taureauxPrets, "taureau", "taureaux")}" : deja.ToString());
            if (deux)
            {
                bool assez = vachesPretes >= NegociationCommercant.PartMax(offre.Vaches, fois) && taureauxPrets >= NegociationCommercant.PartMax(offre.taureaux, fois);
                betesDetail.text = $"{lui}  ·  <color={(assez ? Vert : Rouge)}><b>{pretes}</b></color>";
            }
            else betesDetail.text = $"{poids}  ·  {lui}  ·  <color={(deja >= NegociationCommercant.PartMax(offre.nombre, fois) ? Vert : Rouge)}><b>{pretes}</b></color>";
            prixDetail.text = nego.PrixMaxDit ? string.Format(Langue.T("il propose {0}, {1} au plus"), Negociation.Dollars(nego.Demande.prix), Negociation.Dollars(nego.PrixMax))
                : string.Format(Langue.T("il propose {0}"), Negociation.Dollars(nego.Demande.prix));
            if (deux) prixDetail.text = $"{leTaureau}  ·  {prixDetail.text}";
            moinsTaureaux.interactable = deux && offre.taureaux > nego.TaureauxMin;
            plusTaureaux.interactable = deux && offre.taureaux < nego.TaureauxMax && offre.Vaches > 1;
            moinsBetes.interactable = offre.nombre > (deux ? offre.taureaux + 1 : 1);
            plusBetes.interactable = Tient(offre.nombre + 1, offre.delai) && (!nego.PlafondDit || offre.nombre < nego.Plafond);
            moinsPrix.interactable = offre.prix > PrixMin;
            plusPrix.interactable = offre.prix < PrixMax;
            proposer.interactable = Tient(offre.nombre, offre.delai);
            for (int i = 0; i < choix.Count; i++)
            {
                var c = choix[i];
                bool existe = i < Fois.Length, choisi = i == offre.delai;
                c.bouton.gameObject.SetActive(existe);
                if (!existe) continue;
                c.bouton.interactable = Tient(offre.nombre, i);
                c.fond.color = choisi ? Cuir : CaseClaire;
                c.nom.color = c.jours.color = c.part.color = choisi ? StyleRanch.CremeClair : Encre;
                c.nom.text = NomLivraisons(Fois[i]);
                c.jours.text = NegociationCommercant.JoursEnClair(Fois[i]);
                c.part.text = ALaFois(offre, Fois[i]);
            }
        }

        // Il vient de répondre.
        void Repondre()
        {
            if (signe) { if (Accord) signe.Oui(); else signe.Non(); }
            if (Accord)
            {
                offre = nego.Conclu;   // (ses conditions à lui, si on les a acceptées)
                saSignature.Signer();
            }
            else SonsInterface.Sons.commun.refus.Jouer();
            Montrer();
        }

        void Signer()
        {
            if (signeParJoueur || !commercant.Signer()) return;
            signeParJoueur = true;
            Plumer(false);
        }

        // Au joueur de signer : sa ligne dorée respire jusqu'au premier trait ; les boutons viennent une fois la signature tracée.
        void Plumer(bool oui)
        {
            maSignature.Ouverte = oui;
            bool attend = oui && maSignature.Vide, tracee = oui && maSignature.Tracee;
            croix.gameObject.SetActive(attend);
            aSigner.gameObject.SetActive(oui);
            aSigner.color = new Color(Dore.r, Dore.g, Dore.b, attend ? 0.28f + 0.14f * Mathf.Sin(Time.unscaledTime * 4f) : 0.12f);
            signer.gameObject.SetActive(tracee);
            recommencer.gameObject.SetActive(tracee);
        }

        void Tamponner()
        {
            tamponne = true;
            tamponDepuis = Time.unscaledTime;
            tampon.gameObject.SetActive(true);
            SonsInterface.Sons.commun.clic.Jouer();
            if (commercant.ALivrer != null) pied.text = commercant.ALivrer.offre.sexes
                ? string.Format(Langue.T("Première livraison : {0}, avant {1}"), CommandesCommercant.Betes(commercant.ALivrer.offre, false), commercant.AvantQuand)
                : string.Format(Langue.T("Première livraison : {0} bêtes, avant {1}"), commercant.ALivrer.offre.nombre, commercant.AvantQuand);
            textePartir.text = Langue.T("C'est parti");
            partir.gameObject.SetActive(true);
        }

        // ───── Chaque image ─────

        protected override bool Rafraichir()
        {
            if (!commercant || nego == null) return false;
            // la feuille monte du bas, et se pose
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime - apparition) / DureeApparition));
            groupe.alpha = t;
            float e = Mathf.Min(1f, (Panneau.rect.height - 40f) / Hauteur, Panneau.rect.width / 1440f);   // écran étroit : tout rapetisse un peu
            feuille.localScale = gauche.localScale = Vector3.one * e;
            feuille.anchoredPosition = new Vector2(-MargeDroite * e, (1f - t) * -160f);
            feuille.localRotation = Quaternion.Euler(0f, 0f, (1f - t) * -4f);

            if (nego.Fin == Negociation.Issue.EnCours) MettreAJour();
            else if (Accord && !signeParJoueur) Plumer(saSignature.Finie);
            else if (signeParJoueur && !tamponne) Tamponner();
            if (tamponne) tampon.localScale = Vector3.one * Mathf.Lerp(1.9f, 1f, Mathf.Clamp01((Time.unscaledTime - tamponDepuis) / 0.14f));
            return true;
        }

        // La caméra se tourne vers lui, et le garde à gauche de la feuille.
        void LateUpdate()
        {
            if (!EstOuvert || !tete || !Mains || !Mains.CameraJoueur) return;
            var cam = Mains.CameraJoueur;
            var vers = tete.position - cam.position;
            float loin = new Vector2(vers.x, vers.z).magnitude;
            if (loin < 0.3f) return;
            var vue = cam.GetComponent<Camera>();
            float demi = vue ? Mathf.Tan(vue.fieldOfView * 0.5f * Mathf.Deg2Rad) * vue.aspect : 1f;
            float cote = Mathf.Atan((1f - 2f * CentreClient) * demi) * Mathf.Rad2Deg;
            var voulue = Quaternion.AngleAxis(cote, Vector3.up) * Quaternion.LookRotation(vers + Vector3.down * (loin * HauteurTete));
            cam.rotation = Quaternion.Slerp(cam.rotation, voulue, 1f - Mathf.Exp(-7f * Time.unscaledDeltaTime));
        }

        protected override void Fermer()
        {
            if (Mains && Mains.Joueur) Mains.Joueur.ReprendreRegard();
            InterfaceJeu.Masquer(false);
            SonsInterface.Fermeture();
            if (signe) signe.Agacement(0f);
            base.Fermer();
        }

        void OnDestroy() { if (EstOuvert) InterfaceJeu.Masquer(false); }
    }
}
