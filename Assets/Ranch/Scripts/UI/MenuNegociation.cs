using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // L'ÉCRAN DE LA NÉGOCIATION : MARCHANDER (refait le 2026-12-18, Benjamin : « sentir l'enjeu », « vraiment sentir la négociation » ; avant, une
    // grille de cartes − / + : « t'as juste changé de carte », « pas fan » ; Docs/NegociationBoucherie.md). Ouvert depuis son dialogue.
    //  - Le commerçant reste en vrai devant le joueur (la caméra se tourne vers lui) ; il dit oui ou non de la tête, et s'agace.
    //  - Un petit bloc en bas : son nom et sa fidélité ; SA DEMANDE (les bêtes, le délai) ; SON OFFRE (prix, bêtes, jour) ; TA DEMANDE : le nombre
    //    de bêtes, le prix et le jour de livraison (2026-12-18, Benjamin : « reprendre comme avant… choisir les jours… le nombre de bêtes ») ;
    //    ACCEPTER, DEMANDER, PARTIR.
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

        protected override bool Flouter => false;

        // ───── couleurs : le cuir et le papier des commerces (MenuBoucher) ─────
        static readonly Color Encre = StyleRanch.Encre, Brun = StyleRanch.Brun, Creme = StyleRanch.Creme, CremeClair = StyleRanch.CremeClair;
        static readonly Color Cuir1 = new Color(0.36f, 0.22f, 0.14f), Cuir2 = new Color(0.24f, 0.15f, 0.1f), BordCuir = new Color(0.14f, 0.09f, 0.06f);
        static readonly Color Papier1 = new Color(0.975f, 0.955f, 0.915f), Papier2 = new Color(0.93f, 0.89f, 0.82f), Filet = new Color(0.62f, 0.5f, 0.38f);
        static readonly Color Dore = new Color(0.9f, 0.68f, 0.28f), DoreBas = new Color(0.78f, 0.55f, 0.18f);
        static readonly Color Vert = new Color(0.66f, 0.86f, 0.45f), RougeClair = new Color(1f, 0.55f, 0.42f);
        static readonly Color[] CouleursNiveaux = { new Color(0.62f, 0.25f, 0.2f), new Color(0.8f, 0.52f, 0.2f), new Color(0.68f, 0.63f, 0.25f), new Color(0.42f, 0.6f, 0.25f) };
        const string RougeTexte = "#8F2B28";

        const float LargeurBas = 780f, HauteurBas = 272f, BasDuBloc = 28f, EcartBulle = 12f, HauteurBouton = 40f, YBoutons = 216f;
        const float HauteurCartes = 120f;
        const float LargeurBarre = 360f, XBarre = LargeurBas - 20f - LargeurBarre;
        const float LargeurBouton = 236f;
        const float DureeApparition = 0.25f;
        // Le commerçant dans l'image : sa tête au-dessus du milieu (tangente de l'angle), le bas étant pris par le bloc.
        const float HauteurTete = 0.15f;

        NegociationCommercant commercant;
        Negociation nego;
        SigneDeTete signe;
        Transform tete;
        float apparition, placeCurseur, paroleDepuis;
        int taDemande, tesBetes, tonJour;
        TMP_Text sesConditions, tesBetesTexte;
        Button moinsBetes, plusBetes;
        readonly List<(Button bouton, TMP_Text texte, Image cadre)> jours = new List<(Button, TMP_Text, Image)>();

        CanvasGroup groupe;
        RectTransform bas, jeu, resultat, curseur, bulle;
        TMP_Text nom, parole, demande, pretes, sonPrixTitre, sonPrix, taDemandeTexte, texteAccepter, texteDemander, resTitre, resGain, resDetail, resFidelite, texteSuite;
        Button boutonAccepter, boutonDemander, moins, plus;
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
            demande = Ecrire(jeu, 16, CremeClair, StyleRanch.Courante, TextAlignmentOptions.MidlineLeft, 20f, 52f, 520f, 26f);
            Reduire(demande, 13f);
            pretes = Ecrire(jeu, 15, Creme, StyleRanch.Grasse, TextAlignmentOptions.MidlineRight, LargeurBas - 20f - 210f, 52f, 210f, 26f);

            // son offre (à gauche) : son prix, et pour quoi ; ta demande (à droite) : les bêtes, le prix, le jour
            var sien = Plaque("Son prix", jeu, 250f, HauteurCartes, 8f, Papier1, Papier2, Filet);
            Case(sien, 20f, 84f, 250f, HauteurCartes);
            sonPrixTitre = Ecrire(sien, 15, Brun, StyleRanch.Grasse, TextAlignmentOptions.Center, 0f, 4f, 250f, 22f);
            sonPrix = Ecrire(sien, 26, Encre, StyleRanch.Titre, TextAlignmentOptions.Center, 0f, 26f, 250f, 40f);
            sesConditions = Ecrire(sien, 15, Brun, StyleRanch.Courante, TextAlignmentOptions.Center, 10f, 68f, 230f, 44f);
            Reduire(sesConditions, 12f);
            float lt = LargeurBas - 40f - 262f;
            var tien = Plaque("Ton prix", jeu, lt, HauteurCartes, 8f, Papier1, Papier2, Filet);
            Case(tien, 282f, 84f, lt, HauteurCartes);
            const float LargeurBetes = 176f;
            Ecrire(tien, 15, Brun, StyleRanch.Grasse, TextAlignmentOptions.Center, 0f, 4f, LargeurBetes, 22f).text = Langue.T("Bêtes");
            tesBetesTexte = Ecrire(tien, 26, Encre, StyleRanch.Titre, TextAlignmentOptions.Center, 52f, 26f, LargeurBetes - 104f, 40f);
            moinsBetes = PasBetes(tien, 10f, "−", -1);
            plusBetes = PasBetes(tien, LargeurBetes - 50f, "+", 1);
            float xp = LargeurBetes, lp = lt - LargeurBetes;
            Ecrire(tien, 15, Brun, StyleRanch.Grasse, TextAlignmentOptions.Center, xp, 4f, lp, 22f).text = Langue.T("Ta demande");
            taDemandeTexte = Ecrire(tien, 26, Encre, StyleRanch.Titre, TextAlignmentOptions.Center, xp + 56f, 26f, lp - 112f, 40f);
            moins = Pas(tien, xp + 10f, "−", -10);
            plus = Pas(tien, xp + lp - 50f, "+", 10);
            // le jour de livraison : un bouton par délai
            float lj = (lt - 20f - 8f * 2f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                int d = i;
                var cadre = StyleRanch.Arrondi(tien, "Choisi", Dore, 8f);
                Case(cadre.rectTransform, 10f + i * (lj + 8f) - 3f, 73f, lj + 6f, 40f);
                var (b, t) = Bouton(tien, lj, 34f, false, "", true);
                Case((RectTransform)b.transform, 10f + i * (lj + 8f), 76f, lj, 34f);
                t.fontSize = 15;
                Reduire(t, 12f);
                b.onClick.AddListener(() => { tonJour = d; Ecrire(); });
                jours.Add((b, t, cadre));
            }

            (boutonAccepter, texteAccepter) = Bouton(jeu, LargeurBouton, HauteurBouton, false, "");
            Case((RectTransform)boutonAccepter.transform, 20f, YBoutons, LargeurBouton, HauteurBouton);
            boutonAccepter.onClick.AddListener(() => { commercant.AccepterSonOffre(); Repondre(0); });
            (boutonDemander, texteDemander) = Bouton(jeu, LargeurBouton, HauteurBouton, true, "");
            Case((RectTransform)boutonDemander.transform, (LargeurBas - LargeurBouton) / 2f, YBoutons, LargeurBouton, HauteurBouton);
            boutonDemander.onClick.AddListener(() => { int avant = nego.Agacement; commercant.DemanderPlus(new Negociation.Offre { prix = taDemande, nombre = tesBetes, delai = tonJour }); Repondre(avant); });
            var (partir, _) = Bouton(jeu, LargeurBouton, HauteurBouton, false, "Partir");
            Case((RectTransform)partir.transform, LargeurBas - 20f - LargeurBouton, YBoutons, LargeurBouton, HauteurBouton);
            partir.onClick.AddListener(() => { commercant.Partir(); Repondre(nego.Agacement); });

            // ───── le résultat ─────
            resultat = FabriqueUI.Rect("Résultat", bas);
            FabriqueUI.Etirer(resultat);
            resTitre = Ecrire(resultat, 18, CremeClair, StyleRanch.Titre, TextAlignmentOptions.Center, 20f, 52f, LargeurBas - 40f, 28f);
            Reduire(resTitre, 14f);
            resGain = Ecrire(resultat, 28, Dore, StyleRanch.Titre, TextAlignmentOptions.Center, 20f, 80f, LargeurBas - 40f, 38f);
            resDetail = Ecrire(resultat, 15, StyleRanch.CremeSombre, StyleRanch.Courante, TextAlignmentOptions.Center, 20f, 116f, LargeurBas - 40f, 22f);
            resFidelite = Ecrire(resultat, 17, CremeClair, StyleRanch.Grasse, TextAlignmentOptions.Center, 20f, 136f, LargeurBas - 40f, 24f);
            var (suite, libelle) = Bouton(resultat, 190f, HauteurBouton, true, "");
            Case((RectTransform)suite.transform, LargeurBas / 2f - 95f, YBoutons + 4f, 190f, HauteurBouton - 6f);
            suite.onClick.AddListener(Fermer);
            texteSuite = libelle;
        }

        // − ou + sur ton prix : un clic, ou appuyé longtemps pour aller vite.
        Button Pas(RectTransform parent, float x, string texte, int pas)
        {
            var (b, _) = Bouton(parent, 40f, 36f, false, texte, true);
            Case((RectTransform)b.transform, x, 28f, 40f, 36f);
            b.gameObject.AddComponent<BoutonMaintenu>().Action = () => { taDemande = Mathf.Clamp(taDemande + pas, PrixMin, PrixMax); Ecrire(); };
            return b;
        }

        // − ou + sur le nombre de bêtes : jamais moins qu'il en veut.
        Button PasBetes(RectTransform parent, float x, string texte, int pas)
        {
            var (b, _) = Bouton(parent, 40f, 36f, false, texte, true);
            Case((RectTransform)b.transform, x, 28f, 40f, 36f);
            b.gameObject.AddComponent<BoutonMaintenu>().Action = () => { tesBetes = Mathf.Clamp(tesBetes + pas, BetesMin, BetesMax); Ecrire(); };
            return b;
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
            demande.text = string.Format(Langue.T("Il veut {0} bêtes d'au moins {1} kg, à livrer avant {2}."), d.nombre, nego.PoidsMin.ToString("0"), commercant.Quand(d.delai));
            taDemande = Mathf.Clamp(taDemande, PrixMin, PrixMax);
            tesBetes = Mathf.Clamp(tesBetes, BetesMin, BetesMax);
            tonJour = Mathf.Clamp(tonJour, 0, jours.Count - 1);
            Ecrire();
        }

        // Les prix et les boutons (à chaque geste, et les bêtes prêtes qui grandissent pendant ce temps).
        void Ecrire()
        {
            sonPrix.text = Negociation.Dollars(nego.SonPrix);
            sonPrixTitre.text = Langue.T(nego.DernierPrix ? "Son dernier prix" : "Son prix");
            sonPrixTitre.color = nego.DernierPrix ? new Color(0.56f, 0.17f, 0.16f) : Brun;
            var sa = nego.SaProposition;
            sesConditions.text = string.Format(Langue.T("{0} bêtes, livrées avant {1}"), sa.nombre, commercant.Quand(sa.delai));
            taDemandeTexte.text = Negociation.Dollars(taDemande);
            moins.interactable = taDemande > PrixMin;
            plus.interactable = taDemande < PrixMax;
            tesBetesTexte.text = tesBetes.ToString();
            moinsBetes.interactable = tesBetes > BetesMin;
            plusBetes.interactable = tesBetes < BetesMax;
            for (int i = 0; i < jours.Count; i++)
            {
                jours[i].texte.text = commercant.Quand(i);
                jours[i].cadre.enabled = i == tonJour;
                jours[i].texte.color = i == tonJour ? Color.white : new Color(CremeClair.r, CremeClair.g, CremeClair.b, 0.7f);
            }
            texteAccepter.text = string.Format(Langue.T("Accepter {0}"), Negociation.Dollars(nego.SonPrix));
            texteDemander.text = string.Format(Langue.T("Demander {0}"), Negociation.Dollars(taDemande));
            // on ne promet que les bêtes qu'on aura, pour le jour choisi
            int n = commercant.Pretes(tonJour);
            pretes.text = string.Format(Langue.T("Tes bêtes prêtes : {0}"), n);
            pretes.color = n >= tesBetes ? Vert : RougeClair;
            boutonDemander.interactable = n >= tesBetes;
            boutonAccepter.interactable = commercant.Pretes(sa.delai) >= sa.nombre;
        }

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
                : string.Format(Langue.T("{0} bêtes d'au moins {3} kg à {1}, à livrer avant {2}"), o.nombre, Negociation.Dollars(o.prix), commercant.Quand(o.delai), nego.PoidsMin.ToString("0"));
            resGain.text = vente ? Langue.T($"{Negociation.Dollars(o.Total)} à la livraison") : "";   // payé quand tout est livré
            resDetail.text = vente && o.prix > nego.Demande.prix ? Langue.T($"Son offre de départ : {Negociation.Dollars(nego.Demande.Total)}") : "";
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
