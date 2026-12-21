using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // L'ÉCRAN DE LA NÉGOCIATION : MARCHANDER (refait le 2026-12-18, Benjamin : « sentir l'enjeu », « vraiment sentir la négociation » ; avant, une
    // grille de cartes − / + : « t'as juste changé de carte », « pas fan » ; Docs/NegociationBoucherie.md). Ouvert depuis son dialogue.
    //  - Le commerçant reste en vrai devant le joueur (la caméra se tourne vers lui) ; il dit oui ou non de la tête, et s'agace.
    //  - Un petit bloc en bas : son nom et sa fidélité, puis UN TABLEAU (2026-12-21, Benjamin : « vraiment pas lisible, il y en a partout ») : une ligne
    //    par sujet (les bêtes, le jour, le prix, le total), « Il veut » à côté de « Tu proposes ». Chaque chiffre n'est écrit qu'une fois. PARTIR,
    //    ACCEPTER sous sa colonne, DEMANDER sous la tienne.
    //  - Son maximum est caché : on le lit dans sa boutique (sa vitrine vide : il est pressé) et dans ses réponses.
    //  - Le contrat d'un client fidèle a sa propre feuille (MenuContrat).
    // [E] ou Échap : l'écran se ferme, la négociation reste où elle en est.
    public class MenuNegociation : MenuFlottant
    {
        static MenuNegociation instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        // (le contrat compris : MenuContrat)
        public static bool Affichee => Ouverte || MenuContrat.Affiche;
        static bool Ouverte => instance && instance.EstOuvert;

        // Est-ce avec CE PNJ que le joueur négocie en ce moment ? (DialoguePnj.Parle : il reste là, tourné vers le joueur)
        public static bool Avec(Transform t) => MenuContrat.Avec(t) || (t && Ouverte && instance.commercant
            && (t.IsChildOf(instance.commercant.transform) || instance.commercant.transform.IsChildOf(t)));

        public static void Ouvrir(NegociationCommercant commercant, Mains mains, bool grosse = false)
        {
            if (commercant && !grosse && commercant.PeutContrat) { MenuContrat.Ouvrir(commercant, mains); return; }   // fidèle : le contrat
            var menu = Obtenir(ref instance);
            if (!menu || !commercant || !mains || menu.EstOuvert) return;
            var nego = commercant.Demander(grosse);
            if (nego == null) return;
            menu.commercant = commercant;
            menu.nego = nego;
            menu.taDemande = Mathf.Max(nego.SonPrix + 100, nego.TaDemande);
            menu.tesBetes = nego.SaProposition.nombre > 0 ? nego.SaProposition.nombre : nego.Demande.nombre;
            menu.tesTaureaux = nego.SaProposition.taureaux;
            menu.tonJour = nego.SaProposition.delai;
            menu.signe = SigneDeTete.De(commercant.transform);
            menu.tete = TeteDe(commercant.transform);
            menu.OuvrirPour(mains);
            InterfaceJeu.Masquer(true);
            SonsInterface.Ouverture();
            menu.apparition = Time.unscaledTime;
            menu.placeCurseur = commercant.PlaceSurLaBarre;
            menu.nom.text = commercant.Nom;
            menu.Montrer();
        }

        // (l'essai : l'écran se ferme avant de rouvrir sur une autre commande)
        public static void FermerMaintenant() { if (Ouverte) instance.Fermer(); }

        protected override bool Flouter => false;

        // ───── couleurs : le cuir et le papier des commerces (MenuBoucher) ─────
        static readonly Color Encre = StyleRanch.Encre, Brun = StyleRanch.Brun, Creme = StyleRanch.Creme, CremeClair = StyleRanch.CremeClair;
        static readonly Color Cuir1 = new Color(0.36f, 0.22f, 0.14f), Cuir2 = new Color(0.24f, 0.15f, 0.1f), BordCuir = new Color(0.14f, 0.09f, 0.06f);
        static readonly Color Papier1 = new Color(0.975f, 0.955f, 0.915f), Papier2 = new Color(0.93f, 0.89f, 0.82f), Filet = new Color(0.62f, 0.5f, 0.38f);
        static readonly Color Dore = new Color(0.9f, 0.68f, 0.28f), DoreBas = new Color(0.78f, 0.55f, 0.18f);
        static readonly Color Vert = new Color(0.66f, 0.86f, 0.45f), RougeClair = new Color(1f, 0.55f, 0.42f);
        static readonly Color[] CouleursNiveaux = { new Color(0.62f, 0.25f, 0.2f), new Color(0.8f, 0.52f, 0.2f), new Color(0.68f, 0.63f, 0.25f), new Color(0.42f, 0.6f, 0.25f) };
        const string RougeTexte = "#8F2B28";

        const float LargeurBas = 820f, HauteurBas = 326f, BasDuBloc = 28f, EcartBulle = 12f, HauteurBouton = 40f, YBoutons = 272f;
        const float LargeurBarre = 360f, XBarre = LargeurBas - 20f - LargeurBarre;
        // le tableau : le sujet, sa colonne, la tienne ; quatre lignes serrées, ou trois plus aérées (la même hauteur)
        const float YTableau = 56f, HauteurTableau = 206f, YLignes = 28f, HauteurLignes = 144f;
        const float XSien = 276f, LargeurSien = 160f, XAs = 438f, LargeurAs = 90f, XTien = 534f, LargeurTien = 248f;
        const float DureeApparition = 0.25f;
        // Le commerçant dans l'image : sa tête au-dessus du milieu (tangente de l'angle), le bas étant pris par le bloc.
        const float HauteurTete = 0.15f;

        NegociationCommercant commercant;
        Negociation nego;
        SigneDeTete signe;
        Transform tete;
        float apparition, placeCurseur, paroleDepuis;
        int taDemande, tesBetes, tesTaureaux, tonJour;
        // Une ligne du tableau : le sujet (et un détail à sa droite), ce qu'il veut, ce que tu proposes avec − et +.
        class Ligne
        {
            public RectTransform zone;
            public TMP_Text sujet, detail, sien, asTu, tien;
            public Button moins, plus;
        }
        Ligne premiere, seconde, jour, prix, total;   // premiere : les vaches (ou les bêtes, ou les taureaux s'il ne veut que ça) ; seconde : les taureaux

        CanvasGroup groupe;
        RectTransform bas, jeu, resultat, curseur, bulle;
        TMP_Text nom, parole, resTitre, resGain, resDetail, resFidelite, texteSuite;
        Button boutonAccepter, boutonDemander;
        readonly List<TMP_Text> niveaux = new List<TMP_Text>();

        internal static Transform TeteDe(Transform pnj)
        {
            var a = pnj.GetComponentInChildren<Animator>();
            return a && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Head) : null;
        }

        // ───── Construire ─────

        protected override void Construire(RectTransform racine)
        {
            FabriqueUI.Etirer(Panneau);
            Panneau.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.12f);
            groupe = Panneau.gameObject.AddComponent<CanvasGroup>();

            bas = Plaque("Table", Panneau, LargeurBas, HauteurBas, 12f, Cuir1, Cuir2, BordCuir);
            FabriqueUI.Placer(bas, new Vector2(0.5f, 0f), new Vector2(0f, BasDuBloc), new Vector2(LargeurBas, HauteurBas));

            // la première ligne : son nom, sa fidélité
            nom = Ecrire(bas, 20, CremeClair, StyleRanch.Titre, TextAlignmentOptions.MidlineLeft, 20f, 6f, 300f, 44f);
            Reduire(nom, 14f);
            float part = LargeurBarre / NegociationCommercant.NomsNiveaux.Length;
            for (int i = 0; i < NegociationCommercant.NomsNiveaux.Length; i++)
            {
                var segment = StyleRanch.Arrondi(bas, "Niveau", CouleursNiveaux[i], 8f);
                Case(segment.rectTransform, XBarre + i * part + 1f, 14f, part - 2f, 8f);
                niveaux.Add(Ecrire(bas, 15, Creme, StyleRanch.Courante, TextAlignmentOptions.Center, XBarre + i * part, 26f, part, 22f));
            }
            var c = StyleRanch.Arrondi(bas, "Curseur", Color.white, 8f);
            curseur = c.rectTransform;
            Case(curseur, XBarre, 9f, 7f, 18f);
            curseur.pivot = new Vector2(0.5f, 1f);
            var contour = c.gameObject.AddComponent<Outline>();
            contour.effectColor = new Color(0.12f, 0.07f, 0.04f, 0.9f);
            contour.effectDistance = new Vector2(1f, -1f);

            // ce qu'il dit, au-dessus du bloc
            var fondBulle = StyleRanch.Arrondi(Panneau, "Bulle", CremeClair, 2f);
            bulle = fondBulle.rectTransform;
            FabriqueUI.Placer(bulle, new Vector2(0.5f, 0f), new Vector2(0f, BasDuBloc + HauteurBas + EcartBulle), new Vector2(400f, 44f));
            parole = FabriqueUI.Texte(bulle, "Parole", "", 19, TextAnchor.MiddleCenter, Encre);
            if (StyleRanch.Courante) parole.font = StyleRanch.Courante;
            FabriqueUI.Etirer(parole.rectTransform);

            // ───── marchander ─────
            jeu = FabriqueUI.Rect("Marchander", bas);
            FabriqueUI.Etirer(jeu);
            var papier = Plaque("Tableau", jeu, LargeurBas - 32f, HauteurTableau, 8f, Papier1, Papier2, Filet);
            Case(papier, 16f, YTableau, LargeurBas - 32f, HauteurTableau);
            // ta colonne, un peu dorée : c'est là qu'on agit
            var tienne = StyleRanch.Arrondi(papier, "Ta colonne", new Color(Dore.r, Dore.g, Dore.b, 0.2f), 6f);
            Case(tienne.rectTransform, XTien - 4f, 4f, LargeurTien + 4f, HauteurTableau - 8f);
            Ecrire(papier, 15, Brun, StyleRanch.Grasse, TextAlignmentOptions.Center, XSien, 5f, LargeurSien, 22f).text = Langue.T("Il veut");
            Ecrire(papier, 15, Brun, StyleRanch.Grasse, TextAlignmentOptions.Center, XAs, 5f, LargeurAs, 22f).text = Langue.T("Tu en as");
            Ecrire(papier, 15, Brun, StyleRanch.Grasse, TextAlignmentOptions.Center, XTien, 5f, LargeurTien, 22f).text = Langue.T("Tu proposes");
            void Bete(int pas, bool taureaux) { if (Changer(pas, taureaux, out int n, out int t)) { tesBetes = n; tesTaureaux = t; } }
            premiere = FaireLigne(papier, pas => Bete(pas, false));
            seconde = FaireLigne(papier, pas => Bete(pas, true));
            jour = FaireLigne(papier, pas => tonJour = Mathf.Clamp(tonJour + pas, 0, commercant.Regles.delais.Length - 1));
            prix = FaireLigne(papier, pas => taDemande = Mathf.Clamp(taDemande + pas * 10, PrixMin, PrixMax));
            total = FaireLigne(papier, null);
            Case(total.zone, 0f, YLignes + HauteurLignes, LargeurBas - 32f, 32f);
            var trait = FabriqueUI.Panneau(papier, "Trait", new Color(Filet.r, Filet.g, Filet.b, 0.7f));
            Case(trait.rectTransform, 12f, YLignes + HauteurLignes, LargeurBas - 56f, 1f);

            // les boutons, chacun sous sa colonne
            var (partir, _) = Bouton(jeu, 150f, HauteurBouton, false, "Partir");
            Case((RectTransform)partir.transform, 16f, YBoutons, 150f, HauteurBouton);
            partir.onClick.AddListener(() => { commercant.Partir(); Repondre(nego.Agacement); });
            (boutonAccepter, _) = Bouton(jeu, LargeurSien, HauteurBouton, false, "Accepter");
            Case((RectTransform)boutonAccepter.transform, 16f + XSien, YBoutons, LargeurSien, HauteurBouton);
            boutonAccepter.onClick.AddListener(() => { commercant.AccepterSonOffre(); Repondre(0); });
            (boutonDemander, _) = Bouton(jeu, LargeurTien, HauteurBouton, true, "Demander");
            Case((RectTransform)boutonDemander.transform, 16f + XTien, YBoutons, LargeurTien, HauteurBouton);
            boutonDemander.onClick.AddListener(() => { int avant = nego.Agacement; commercant.DemanderPlus(new Negociation.Offre { prix = taDemande, nombre = tesBetes, taureaux = tesTaureaux, delai = tonJour }); Repondre(avant); });

            // ───── le résultat ─────
            resultat = FabriqueUI.Rect("Résultat", bas);
            FabriqueUI.Etirer(resultat);
            resTitre = Ecrire(resultat, 18, CremeClair, StyleRanch.Titre, TextAlignmentOptions.Center, 20f, 76f, LargeurBas - 40f, 28f);
            Reduire(resTitre, 14f);
            resGain = Ecrire(resultat, 28, Dore, StyleRanch.Titre, TextAlignmentOptions.Center, 20f, 112f, LargeurBas - 40f, 38f);
            resDetail = Ecrire(resultat, 15, StyleRanch.CremeSombre, StyleRanch.Courante, TextAlignmentOptions.Center, 20f, 156f, LargeurBas - 40f, 22f);
            resFidelite = Ecrire(resultat, 17, CremeClair, StyleRanch.Grasse, TextAlignmentOptions.Center, 20f, 200f, LargeurBas - 40f, 24f);
            var (suite, libelle) = Bouton(resultat, 190f, HauteurBouton, true, "");
            Case((RectTransform)suite.transform, LargeurBas / 2f - 95f, YBoutons, 190f, HauteurBouton);
            suite.onClick.AddListener(Fermer);
            texteSuite = libelle;
        }

        // Une ligne : − et + un clic, ou appuyés longtemps pour aller vite. Sans « changer » : le total, rien à régler.
        Ligne FaireLigne(RectTransform parent, System.Action<int> changer)
        {
            var l = new Ligne { zone = FabriqueUI.Rect("Ligne", parent) };
            Case(l.zone, 0f, 0f, LargeurBas - 32f, 32f);
            l.sujet = Ecrire(l.zone, 17, Encre, StyleRanch.Grasse, TextAlignmentOptions.MidlineLeft, 16f, 0f, 156f, 32f);
            Reduire(l.sujet, 14f);
            l.detail = Ecrire(l.zone, 15, Brun, StyleRanch.Courante, TextAlignmentOptions.MidlineRight, 172f, 0f, 104f, 32f);
            Reduire(l.detail, 13f);
            l.sien = Ecrire(l.zone, 19, Encre, StyleRanch.Grasse, TextAlignmentOptions.Center, XSien, 0f, LargeurSien, 32f);
            Reduire(l.sien, 15f);
            l.asTu = Ecrire(l.zone, 19, Encre, StyleRanch.Grasse, TextAlignmentOptions.Center, XAs, 0f, LargeurAs, 32f);
            l.tien = Ecrire(l.zone, 19, Encre, StyleRanch.Grasse, TextAlignmentOptions.Center, XTien + 42f, 0f, LargeurTien - 84f, 32f);
            Reduire(l.tien, 15f);
            if (changer == null) return l;
            Button Un(float x, string texte, int pas)
            {
                var (b, _) = Bouton(l.zone, 38f, 30f, false, texte, true);
                Case((RectTransform)b.transform, x, 1f, 38f, 30f);
                b.gameObject.AddComponent<BoutonMaintenu>().Action = () => { changer(pas); Ecrire(); };
                return b;
            }
            l.moins = Un(XTien, "−", -1);
            l.plus = Un(XTien + LargeurTien - 42f, "+", 1);
            return l;
        }

        // Une bête de plus ou de moins : jamais moins qu'il en veut (les deux : un taureau en moins, une vache le remplace, et l'inverse). Faux : pas possible.
        bool Changer(int pas, bool taureaux, out int nombre, out int taureau)
        {
            nombre = tesBetes + pas;
            taureau = !nego.Demande.sexes ? 0 : nego.QueDesTaureaux ? nombre : taureaux ? tesTaureaux + pas : tesTaureaux;
            if (nego.Melange && nombre < BetesMin) { nombre++; if (!taureaux) taureau++; }
            if (nombre < BetesMin || nombre > BetesMax || nombre < taureau) return false;
            return !nego.Melange || (taureau >= nego.TaureauxMin && taureau <= nego.TaureauxMax);
        }

        int PrixMin => Mathf.Max(10, nego.Demande.prix - 300);
        int PrixMax => nego.Demande.prix + 1000;
        int BetesMin => nego.Demande.nombre;
        int BetesMax => nego.Demande.nombre + 6;   // au-delà de ce qu'il revend, il le dit (sans s'agacer)

        // ───── Montrer ─────

        void Montrer()
        {
            bool fini = nego.Fin != Negociation.Issue.EnCours;
            jeu.gameObject.SetActive(!fini);
            resultat.gameObject.SetActive(fini);
            Dire(nego.Parole);
            for (int i = 0; i < niveaux.Count; i++)
            {
                niveaux[i].text = Langue.T(NegociationCommercant.NomsNiveaux[i]);
                bool ici = i == commercant.Niveau;
                niveaux[i].color = ici ? Color.white : new Color(Creme.r, Creme.g, Creme.b, 0.55f);
                if (StyleRanch.Grasse && StyleRanch.Courante) niveaux[i].font = ici ? StyleRanch.Grasse : StyleRanch.Courante;
            }
            if (signe) signe.Agacement(nego.Fin == Negociation.Issue.Accord ? 0f : nego.Agacement / (float)Mathf.Max(1, nego.AgacementMax));
            if (fini) { MontrerResultat(); return; }
            var d = nego.Demande;
            string De(string quoi, float kilos) => string.Format(Langue.T(quoi), kilos.ToString("0"));
            premiere.sujet.text = !d.sexes ? De("Bêtes de {0} kg", nego.PoidsMin) : nego.QueDesTaureaux ? De("Taureaux de {0} kg", d.poidsTaureau) : De("Vaches de {0} kg", d.poids);
            seconde.sujet.text = De("Taureaux de {0} kg", d.poidsTaureau);
            jour.sujet.text = Langue.T("À livrer avant");
            prix.sujet.text = Langue.T(!d.sexes ? "Prix par bête" : nego.QueDesTaureaux ? "Prix par taureau" : "Prix par vache");
            prix.detail.text = nego.Melange ? string.Format(Langue.T("taureau +{0}"), Negociation.Dollars(d.plusTaureau)) : "";
            total.sujet.text = Langue.T("Total");
            seconde.zone.gameObject.SetActive(nego.Melange);
            var lignes = nego.Melange ? new[] { premiere, seconde, jour, prix } : new[] { premiere, jour, prix };
            float h = HauteurLignes / lignes.Length;
            for (int i = 0; i < lignes.Length; i++) lignes[i].zone.anchoredPosition = new Vector2(0f, -(YLignes + i * h + (h - 32f) / 2f));
            taDemande = Mathf.Clamp(taDemande, PrixMin, PrixMax);
            tesBetes = Mathf.Clamp(tesBetes, BetesMin, BetesMax);
            tonJour = Mathf.Clamp(tonJour, 0, commercant.Regles.delais.Length - 1);
            Ecrire();
        }

        // Les chiffres et les boutons (à chaque geste, et les bêtes prêtes qui grandissent pendant ce temps). Ta colonne : en clair ce que tu n'as pas changé.
        void Ecrire()
        {
            var sa = nego.SaProposition;
            var ta = nego.Demande;
            ta.prix = taDemande;
            ta.nombre = tesBetes;
            ta.taureaux = !nego.Demande.sexes ? 0 : nego.QueDesTaureaux ? tesBetes : tesTaureaux;
            ta.delai = tonJour;
            void Deux(Ligne l, string sien, string tien)
            {
                l.sien.text = sien;
                l.tien.text = tien;
                l.tien.color = sien == tien ? new Color(Brun.r, Brun.g, Brun.b, 0.75f) : Encre;
            }
            Deux(premiere, (nego.Melange ? sa.Vaches : sa.nombre).ToString(), (nego.Melange ? ta.Vaches : ta.nombre).ToString());
            Deux(seconde, sa.taureaux.ToString(), ta.taureaux.ToString());
            Deux(jour, commercant.Quand(sa.delai), commercant.Quand(tonJour));
            Deux(prix, Negociation.Dollars(sa.prix), Negociation.Dollars(taDemande));
            Deux(total, Negociation.Dollars(sa.Total), Negociation.Dollars(ta.Total));
            total.tien.color = Encre;
            prix.sien.color = nego.DernierPrix ? RougeFonce : Encre;   // (son dernier prix : il l'a dit)

            premiere.moins.interactable = Changer(-1, false, out _, out _);
            premiere.plus.interactable = Changer(1, false, out _, out _);
            seconde.moins.interactable = nego.Melange && Changer(-1, true, out _, out _);
            seconde.plus.interactable = nego.Melange && Changer(1, true, out _, out _);
            jour.moins.interactable = tonJour > 0;
            jour.plus.interactable = tonJour < commercant.Regles.delais.Length - 1;
            prix.moins.interactable = taDemande > PrixMin;
            prix.plus.interactable = taDemande < PrixMax;

            // on ne promet que les bêtes qu'on aura, pour le jour choisi (une commande ambitieuse : on peut promettre celle qui manque, en orange)
            float minutes = commercant.MinutesPour(tonJour);
            bool assez = commercant.AuraDeQuoi(ta, nego.ManquePermis);
            void Pretes(Ligne l, int n, int voulues)
            {
                l.asTu.text = n.ToString();
                l.asTu.color = n >= voulues ? VertFonce : assez ? OrangeFonce : RougeFonce;
            }
            int Taureaux() => commercant.PretesDe(Bovin.Sexe.Taureau, minutes, ta.poidsTaureau);
            if (!ta.sexes) Pretes(premiere, commercant.Pretes(tonJour), ta.nombre);
            else if (nego.QueDesTaureaux) Pretes(premiere, Taureaux(), ta.nombre);
            else Pretes(premiere, commercant.PretesDe(Bovin.Sexe.Vache, minutes, ta.poids), ta.Vaches);
            if (nego.Melange) Pretes(seconde, Taureaux(), ta.taureaux);
            boutonDemander.interactable = assez;
            boutonAccepter.interactable = commercant.AuraDeQuoi(sa, nego.ManquePermis);
        }
        static readonly Color VertFonce = new Color(0.27f, 0.45f, 0.14f), OrangeFonce = new Color(0.72f, 0.4f, 0.05f), RougeFonce = new Color(0.56f, 0.17f, 0.16f);

        void Dire(string texte)
        {
            EcrireBulle(bulle, parole, texte);
            paroleDepuis = Time.unscaledTime;
        }

        // Ce que dit le commerçant, la bulle à la taille du texte.
        internal static void EcrireBulle(RectTransform bulle, TMP_Text parole, string texte)
        {
            parole.text = texte.Replace("<b>", $"<nobr><color={RougeTexte}><b>").Replace("</b>", "</b></color></nobr>");   // « 850 $ » ne se coupe pas
            // une ligne si elle tient, sinon des lignes à peu près égales
            float long1 = parole.GetPreferredValues(parole.text, 4000f, 100f).x;
            int lignes = Mathf.CeilToInt(long1 / 600f);
            float large = Mathf.Min(644f, lignes > 1 ? long1 / lignes * 1.2f + 44f : long1 + 44f);
            bulle.sizeDelta = new Vector2(large, parole.GetPreferredValues(parole.text, large - 40f, 1000f).y + 22f);
            parole.rectTransform.offsetMin = new Vector2(20f, 6f);
            parole.rectTransform.offsetMax = new Vector2(-20f, -6f);
        }

        // Il vient de répondre : son signe de tête, le son, l'écran.
        void Repondre(int agacementAvant)
        {
            bool oui = nego.Fin == Negociation.Issue.Accord || nego.Fin == Negociation.Issue.PrixDeDepart;
            if (signe) { if (oui) signe.Oui(); else if (nego.Agacement > agacementAvant || nego.Fin == Negociation.Issue.Non) signe.Non(); }
            if (nego.Agacement > agacementAvant || nego.Fin == Negociation.Issue.Non) SonsInterface.Sons.commun.refus.Jouer();
            Montrer();
        }

        void MontrerResultat()
        {
            bool vente = nego.Fin == Negociation.Issue.Accord || nego.Fin == Negociation.Issue.PrixDeDepart;
            var o = nego.Conclu;
            float g = commercant.DernierGain;
            resTitre.text = !vente ? Langue.T("Pas de vente aujourd'hui")
                : o.sexes ? string.Format(Langue.T("{0}, à livrer avant {1}"), CommandesCommercant.Betes(o, true), commercant.Quand(o.delai))
                : string.Format(Langue.T("{0} bêtes d'au moins {3} kg à {1}, à livrer avant {2}"), o.nombre, Negociation.Dollars(o.prix), commercant.Quand(o.delai), nego.PoidsMin.ToString("0"));
            resGain.text = vente ? Langue.T($"{Negociation.Dollars(o.Total)} à la livraison") : "";   // payé quand tout est livré
            resDetail.text = vente && o.prix > nego.Demande.prix && o.nombre == nego.Demande.nombre && o.taureaux == nego.Demande.taureaux ? Langue.T($"Son offre de départ : {Negociation.Dollars(nego.Demande.Total)}") : "";
            bool fermee = nego.Fin == Negociation.Issue.Parti && nego.Demande.nombre == 0;   // (rien à négocier aujourd'hui)
            resFidelite.text = fermee ? "" : Langue.T(g >= 1f ? "Sa fidélité monte" : g > 0f ? "Sa fidélité monte un peu" : g < 0f ? "Sa fidélité descend" : "Sa fidélité ne bouge pas");
            resFidelite.color = g > 0f ? Vert : g < 0f ? RougeClair : StyleRanch.CremeSombre;
            texteSuite.text = Langue.T(vente ? "C'est parti" : "Partir");
        }

        // ───── Chaque image ─────

        protected override bool Rafraichir()
        {
            if (!commercant || nego == null) return false;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime - apparition) / DureeApparition));
            groupe.alpha = t;
            bas.anchoredPosition = new Vector2(0f, BasDuBloc - (1f - t) * 50f);
            // l'écran étroit : tout rapetisse un peu
            float e = Mathf.Min(1f, Panneau.rect.width / (LargeurBas + 40f));
            bas.localScale = Vector3.one * e;
            bulle.anchoredPosition = new Vector2(0f, BasDuBloc + HauteurBas * e + EcartBulle);
            float saut = Mathf.Clamp01((Time.unscaledTime - paroleDepuis) / 0.18f);
            bulle.localScale = Vector3.one * e * Mathf.Lerp(0.9f, 1f, Mathf.SmoothStep(0f, 1f, saut));

            placeCurseur = Mathf.Lerp(placeCurseur, commercant.PlaceSurLaBarre, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
            curseur.anchoredPosition = new Vector2(XBarre + 4f + placeCurseur * (LargeurBarre - 8f), curseur.anchoredPosition.y);

            if (nego.Fin == Negociation.Issue.EnCours) Ecrire();
            return true;
        }

        // La caméra se tourne vers lui, et le garde au-dessus du bloc.
        void LateUpdate()
        {
            if (!EstOuvert || !tete || !Mains || !Mains.CameraJoueur) return;
            var cam = Mains.CameraJoueur;
            var vers = tete.position - cam.position;
            float loin = new Vector2(vers.x, vers.z).magnitude;
            if (loin < 0.3f) return;
            var voulue = Quaternion.LookRotation(vers + Vector3.down * (loin * HauteurTete));
            cam.rotation = Quaternion.Slerp(cam.rotation, voulue, 1f - Mathf.Exp(-7f * Time.unscaledDeltaTime));
        }

        protected override void Fermer()
        {
            if (Mains && Mains.Joueur) Mains.Joueur.ReprendreRegard();   // il repart de là où la caméra regarde, sans saut
            InterfaceJeu.Masquer(false);
            SonsInterface.Fermeture();
            if (signe) signe.Agacement(0f);
            base.Fermer();
        }

        // Détruit encore ouvert (scène changée) : l'interface du jeu revient.
        void OnDestroy() { if (EstOuvert) InterfaceJeu.Masquer(false); }

        // ───── Briques ─────

        internal static RectTransform Plaque(string nom, Transform parent, float largeur, float hauteur, float rayon, Color haut, Color bas, Color bord)
        {
            var ombre = StyleRanch.Arrondi(parent, "Ombre", Color.clear, 2f);
            ombre.gameObject.name = nom;
            var image = FabriqueUI.Panneau(ombre.transform, "Fond", Color.white);
            StyleRanch.PoserRelief(image, largeur, hauteur, rayon, haut, bas, bord, 0.12f);
            FabriqueUI.Etirer(image.rectTransform);
            return ombre.rectTransform;
        }

        internal static (Button, TMP_Text) Bouton(Transform parent, float largeur, float hauteur, bool principal, string texte, bool sombre = false)
        {
            var zone = FabriqueUI.Rect("Bouton", parent);
            var fond = zone.gameObject.AddComponent<Image>();
            StyleRanch.PoserRelief(fond, largeur, hauteur, 6f, principal ? Dore : sombre ? new Color(0.45f, 0.29f, 0.19f) : Papier1,
                principal ? DoreBas : sombre ? new Color(0.34f, 0.21f, 0.14f) : Papier2, principal ? new Color(0.45f, 0.3f, 0.1f) : BordCuir, 0.15f);
            var b = zone.gameObject.AddComponent<Button>();
            b.targetGraphic = fond;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            var couleurs = b.colors;
            couleurs.normalColor = new Color(0.93f, 0.93f, 0.93f);
            couleurs.highlightedColor = couleurs.selectedColor = Color.white;
            couleurs.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            couleurs.disabledColor = new Color(1f, 1f, 1f, 0.35f);
            b.colors = couleurs;
            SonsInterface.Brancher(b);
            var t = Ecrire(zone, sombre ? 21 : 16, sombre ? CremeClair : Encre, StyleRanch.Grasse, TextAlignmentOptions.Center, 0f, 0f, largeur, hauteur);
            t.text = Langue.T(texte);
            return (b, t);
        }

        internal static TMP_Text Ecrire(Transform parent, int taille, Color couleur, TMP_FontAsset police, TextAlignmentOptions alignement, float x, float y, float largeur, float hauteur)
        {
            var t = FabriqueUI.Ligne(parent, "", taille, couleur, police, alignement);
            Case(t.rectTransform, x, y, largeur, hauteur);
            return t;
        }

        internal static void Reduire(TMP_Text t, float mini)
        {
            t.fontSizeMax = t.fontSize;
            t.fontSizeMin = mini;
            t.enableAutoSizing = true;
        }

        internal static void Case(RectTransform r, float x, float y, float largeur, float hauteur)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(largeur, hauteur);
        }
    }
}
