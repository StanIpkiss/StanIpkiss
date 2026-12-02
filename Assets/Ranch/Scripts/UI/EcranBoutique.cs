using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // L'ÉCRAN DU PC D'UNE BOUTIQUE (PCBoutique) : il ne gère QUE ce commerce. Fait d'après la MAQUETTE VALIDÉE par Benjamin le 2026-11-29
    // (https://claude.ai/artifact/Wtt4fPbv6Eb9aTjVRsY7VH, « on va rester sur ça, j'aime bien »), dans le style du PC du ranch (KitPC) :
    //  - en haut : le nom de la boutique, « Ton argent : … $ » (le porte-monnaie du joueur, pas la caisse), « Fermer » ;
    //  - à gauche, trois catégories séparées :
    //    · BOUTIQUE : « Cette semaine » (recette, salaires, bénéfice) ; « En ce moment » (dans la caisse, employés n / max, salaires à payer) ;
    //    · EMPLOYÉS : « Salaires à payer » + « Tout payer » ; une ligne par employé (nom, ce qu'il fait, salaire, à payer, Payer, Renvoyer :
    //      un 2e clic confirme) ; une place libre → « Recruter » (ouvre Recrutement) ;
    //    · RECRUTEMENT : les places libres ; une ligne par candidat (salaire demandé, « Vend » Moyen / Bien / Très bien, Embaucher).
    // Échap, [E] ou « Fermer » : on quitte.
    public class EcranBoutique : MonoBehaviour
    {
        const float L = 1200f, H = 720f, Haut = 64f, Gauche = 150f;

        static EcranBoutique ouvert;
        public static bool Ouvert => ouvert;

        enum Onglet { Boutique, Employes, Recrutement }

        Mains mains;
        CommerceAVendre commerce;
        int frameOuverture;
        float prochain;
        Onglet onglet = Onglet.Boutique;

        TMP_Text titre, argent;
        readonly List<(Onglet quoi, Button bouton, TMP_Text texte)> onglets = new List<(Onglet, Button, TMP_Text)>();
        GameObject pageBoutique, pageEmployes, pageRecrutement;
        // Boutique
        TMP_Text sousBoutique, recette, hausseFox, salaires, benefice, caisse, nombreEmployes, aPayer;
        // Employés
        TMP_Text sousEmployes, aPayerTotal;
        Button toutPayer;
        RectTransform listeEmployes;
        class Ligne
        {
            public CommerceAVendre.EmployeBoutique employe;
            public GameObject racine;
            public TMP_Text etat, salaire, du, loyaute, libelleRenvoyer, libelleArme, libelleAuto;
            public Button payer, renvoyer, arme, auto;
            public bool confirmer;
        }
        // la bulle d'un bouton grisé (« Doit être loyal minimum 60 ») et la fenêtre « Arme de … »
        RectTransform bulle;
        TMP_Text texteBulle;
        GameObject fenetreArme;
        TMP_Text titreArme;
        RectTransform contenuArme;
        readonly List<Ligne> lignes = new List<Ligne>();
        readonly List<GameObject> placesLibres = new List<GameObject>();
        // Recrutement
        TMP_Text sousRecrutement, aucunePlace;
        readonly List<(GameObject ligne, Button embaucher, CandidatCommerce candidat)> candidats = new List<(GameObject, Button, CandidatCommerce)>();

        public static void Ouvrir(Mains mains, CommerceAVendre commerce)
        {
            if (ouvert) Destroy(ouvert.gameObject);
            var objet = new GameObject("PC de la boutique");
            var e = objet.AddComponent<EcranBoutique>();
            e.mains = mains;
            e.commerce = commerce;
            e.Construire();
            ouvert = e;
            commerce.Noter("PC de la boutique ouvert");
        }

        // ───── La construction ─────

        void Construire()
        {
            frameOuverture = Time.frameCount;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 400;
            var echelle = gameObject.AddComponent<CanvasScaler>();
            echelle.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            echelle.referenceResolution = new Vector2(1920f, 1080f);
            echelle.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            FabriqueUI.AssurerClics(canvas);

            var voile = FabriqueUI.Panneau(transform, "Voile", new Color(0.05f, 0.04f, 0.03f, 0.6f));
            FabriqueUI.Etirer(voile.rectTransform);
            var ecran = KitPC.Panneau(transform, "Écran", KitPC.Papier, KitPC.Filet);
            FabriqueUI.Placer(ecran.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(L, H));
            var racine = ecran.rectTransform;

            // en haut : le nom, ton argent, Fermer
            var haut = FabriqueUI.Panneau(racine, "Haut", KitPC.Carte);
            Bande(haut.rectTransform, true, Haut);
            var trait = FabriqueUI.Panneau(haut.transform, "Trait", KitPC.Filet);
            trait.rectTransform.anchorMin = Vector2.zero;
            trait.rectTransform.anchorMax = new Vector2(1f, 0f);
            trait.rectTransform.sizeDelta = new Vector2(0f, 1.5f);
            var rangee = KitPC.Rangee(haut.transform, "Rangee", 24f);
            FabriqueUI.Etirer(rangee);
            rangee.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(28, 20, 0, 0);
            titre = KitPC.Texte(rangee, "Titre", "", 21f, KitPC.Encre, StyleRanch.Titre);
            KitPC.Taille(titre, -1f, Haut, true);
            argent = KitPC.Texte(rangee, "Argent", "", 17f, KitPC.Brun, StyleRanch.Grasse);
            var (fermer, _) = KitPC.Bouton(rangee, "Fermer", "Fermer", KitPC.Papier, 15f, 40f, 110f);
            fermer.onClick.AddListener(() => Fermer(true));

            // à gauche : les trois catégories
            var cote = FabriqueUI.Panneau(racine, "Categories", KitPC.Barre);
            var rc = cote.rectTransform;
            rc.anchorMin = Vector2.zero;
            rc.anchorMax = new Vector2(0f, 1f);
            rc.pivot = new Vector2(0f, 0.5f);
            rc.offsetMin = Vector2.zero;
            rc.offsetMax = new Vector2(Gauche, -Haut);
            var pileCote = KitPC.Pile(cote.transform, "Onglets", 10f, new RectOffset(12, 12, 16, 0));
            FabriqueUI.Etirer(pileCote);
            AjouterOnglet(pileCote, "Boutique", Onglet.Boutique);
            AjouterOnglet(pileCote, "Employés", Onglet.Employes);
            AjouterOnglet(pileCote, "Recrutement", Onglet.Recrutement);

            pageBoutique = ConstruireBoutique(racine);
            pageEmployes = ConstruireEmployes(racine);
            pageRecrutement = ConstruireRecrutement(racine);
            ConstruireBulleEtFenetre();

            mains.MiniJeuEnCours = true;
            mains.MenuOuvert = true;
            mains.Joueur.RegardBloque = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            InterfaceJeu.Masquer(true);
            SonsInterface.Ouverture();
            Rafraichir();
        }

        static void Bande(RectTransform r, bool enHaut, float hauteur)
        {
            r.anchorMin = new Vector2(0f, enHaut ? 1f : 0f);
            r.anchorMax = new Vector2(1f, enHaut ? 1f : 0f);
            r.pivot = new Vector2(0.5f, enHaut ? 1f : 0f);
            r.sizeDelta = new Vector2(0f, hauteur);
            r.anchoredPosition = Vector2.zero;
        }

        void AjouterOnglet(Transform parent, string nom, Onglet quoi)
        {
            var bouton = FabriqueUI.Bouton(parent, nom, "", 16, KitPC.Barre);
            KitPC.Taille(bouton, -1f, 64f);
            bouton.image.sprite = IconesDessinees.Arrondi();
            bouton.image.type = Image.Type.Sliced;
            bouton.image.pixelsPerUnitMultiplier = 2.4f;
            var texte = bouton.GetComponentInChildren<TMP_Text>();
            texte.font = StyleRanch.Grasse;
            texte.fontSize = 16f;
            texte.alignment = TextAlignmentOptions.Center;
            texte.text = Langue.T(nom);
            SonsInterface.Brancher(bouton);
            bouton.onClick.AddListener(() => onglet = quoi);
            onglets.Add((quoi, bouton, texte));
        }

        // Une page : à droite de la barre, sous le haut ; une pile avec ses marges, son titre et sa précision.
        RectTransform Page(Transform racine, string nom, out GameObject page, out TMP_Text sous)
        {
            var zone = FabriqueUI.Rect(nom, racine);
            FabriqueUI.Etirer(zone);
            zone.offsetMin = new Vector2(Gauche, 0f);
            zone.offsetMax = new Vector2(0f, -Haut);
            page = zone.gameObject;
            var pile = KitPC.Pile(zone, "Pile", 18f, new RectOffset(32, 32, 26, 26));
            pile.anchorMin = new Vector2(0f, 1f);
            pile.anchorMax = Vector2.one;
            pile.pivot = new Vector2(0.5f, 1f);
            pile.sizeDelta = Vector2.zero;
            pile.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var entete = KitPC.Rangee(pile, "Entete", 16f, 44f);
            KitPC.Texte(entete, "Titre", nom, 30f, KitPC.Encre, StyleRanch.Titre);
            sous = KitPC.Texte(entete, "Sous", "", 16f, KitPC.Brun, StyleRanch.Grasse);
            KitPC.Taille(sous, -1f, -1f, true);
            return pile;
        }

        // Une case chiffrée (« Recette 400 $ ») ; « couleur » : son fond.
        static TMP_Text Case(Transform parent, string rubrique, Color fond, Color encre)
        {
            var c = KitPC.Panneau(parent, rubrique, fond, KitPC.Filet);
            var pile = KitPC.Pile(c.transform, "Pile", 2f, new RectOffset(20, 20, 14, 14));
            FabriqueUI.Etirer(pile);
            KitPC.Texte(pile, "Rubrique", rubrique, 14f, encre == KitPC.Encre ? KitPC.Brun : encre, StyleRanch.Grasse, TextAlignmentOptions.Left, 20f);
            return KitPC.Texte(pile, "Valeur", "", 28f, encre, StyleRanch.Titre, TextAlignmentOptions.Left, 38f);
        }

        static RectTransform Grille(Transform parent, string nom, int colonnes, float hauteur)
        {
            var g = FabriqueUI.Rect(nom, parent);
            var grille = g.gameObject.AddComponent<GridLayoutGroup>();
            grille.cellSize = new Vector2((L - Gauche - 64f - 14f * (colonnes - 1)) / colonnes, hauteur);
            grille.spacing = new Vector2(14f, 14f);
            grille.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grille.constraintCount = colonnes;
            KitPC.Taille(g, -1f, hauteur);
            return g;
        }

        GameObject ConstruireBoutique(Transform racine)
        {
            var pile = Page(racine, "Boutique", out var page, out sousBoutique);
            KitPC.Rubrique(pile, "Cette semaine", 20f);
            var semaine = Grille(pile, "Semaine", 4, 90f);
            recette = Case(semaine, "Recette", KitPC.Carte, KitPC.Encre);
            // ce que les fournisseurs prennent en plus quand les Fox attaquent (MoteurClans, étape 2)
            hausseFox = Case(semaine, "Hausse des Fox", KitPC.Carte, KitPC.Rouge);
            salaires = Case(semaine, "Salaires", KitPC.Carte, KitPC.Rouge);
            benefice = Case(semaine, "Bénéfice", KitPC.VertClair, KitPC.Vert);
            KitPC.Rubrique(pile, "En ce moment", 20f);
            var moment = Grille(pile, "Moment", 3, 90f);
            caisse = Case(moment, "Dans la caisse", KitPC.Carte, KitPC.Encre);
            nombreEmployes = Case(moment, "Employés", KitPC.Carte, KitPC.Encre);
            aPayer = Case(moment, "Salaires à payer", KitPC.OrangeClair, KitPC.Orange);
            return page;
        }

        GameObject ConstruireEmployes(Transform racine)
        {
            var pile = Page(racine, "Employés", out var page, out sousEmployes);
            var bandeau = KitPC.Panneau(pile, "Paie", KitPC.Carte, KitPC.Filet);
            KitPC.Taille(bandeau, -1f, 78f);
            var ligne = KitPC.Rangee(bandeau.transform, "Ligne", 16f);
            FabriqueUI.Etirer(ligne);
            ligne.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(20, 16, 8, 8);
            var colonne = KitPC.Pile(ligne, "Somme", 0f);
            KitPC.Rubrique(colonne, "Salaires à payer", 20f);
            aPayerTotal = KitPC.Texte(colonne, "Montant", "", 26f, KitPC.Encre, StyleRanch.Titre, TextAlignmentOptions.Left, 34f);
            KitPC.Taille(colonne, -1f, -1f, true);
            (toutPayer, _) = KitPC.Bouton(ligne, "ToutPayer", "Tout payer", KitPC.Vert, 16f, 44f, 160f);
            toutPayer.onClick.AddListener(() => { foreach (var e in new List<CommerceAVendre.EmployeBoutique>(commerce.Equipe)) commerce.PayerSalaire(e); });
            listeEmployes = KitPC.Pile(pile, "Liste", 12f);
            return page;
        }

        GameObject ConstruireRecrutement(Transform racine)
        {
            var pile = Page(racine, "Recrutement", out var page, out sousRecrutement);
            aucunePlace = KitPC.Texte(pile, "Aucune", "Aucune place libre", 18f, KitPC.Brun, StyleRanch.Grasse, TextAlignmentOptions.Left, 36f);
            var liste = ReglagesRanch.Charges ? ReglagesRanch.Charges.candidatsCommerce : new CandidatCommerce[0];
            foreach (var c in liste)
            {
                if (c == null) continue;
                // (2026-12-01, validé) son CARACTÈRE (tiré de sa fiche) et « Loyal » sous son nom s'il arrive déjà assez fidèle pour être armé ;
                // son salaire en découle (CommerceAVendre.SalaireDe)
                // (2026-12-01, Benjamin : « "Loyal" n'est pas du tout lisible ; au lieu de "Vend", ce que le PNJ est ») : une colonne
                // « Loyauté » à la place de « Vend » (sa vente ne s'affiche plus ; elle compte toujours dans la recette et le salaire)
                var rangee = LigneDePersonne(pile, c.nom, out _);
                bool loyal = CommerceAVendre.CandidatLoyal(c);
                Colonne(rangee, "Salaire demandé", $"{Dette.Montant(Mathf.Max(1, Mathf.RoundToInt(CommerceAVendre.SalaireDe(c) / 7f)))} $ / jour", KitPC.Or, 180f);
                Colonne(rangee, "Loyauté", loyal ? "Loyal" : "Pas loyal", loyal ? KitPC.Vert : KitPC.Brun, 120f);
                var caractere = CommerceAVendre.CaractereDe(c);
                Colonne(rangee, "Caractère", caractere == CommerceAVendre.ProfilEmploye.Peureux ? "Peureux" : caractere == CommerceAVendre.ProfilEmploye.Courageux ? "Courageux" : "Prudent",
                    caractere == CommerceAVendre.ProfilEmploye.Peureux ? KitPC.Orange : caractere == CommerceAVendre.ProfilEmploye.Courageux ? KitPC.Vert : KitPC.Encre, 120f);
                var (embaucher, _) = KitPC.Bouton(rangee, "Embaucher", "Embaucher", KitPC.Vert, 16f, 44f, 150f);
                var candidat = c;
                embaucher.onClick.AddListener(() => commerce.Embaucher(candidat));
                candidats.Add((rangee.parent.gameObject, embaucher, c));
            }
            return page;
        }

        static string Vend(float qualite) => qualite >= 1.15f ? "Très bien" : qualite >= 0.95f ? "Bien" : "Moyen";

        // Une ligne : pastille, nom (et en dessous, ce qu'il fait), puis ce qu'on y ajoute. Rend la rangée intérieure.
        static RectTransform LigneDePersonne(Transform parent, string nom, out TMP_Text sous)
        {
            var fond = KitPC.Panneau(parent, nom, KitPC.Carte, KitPC.Filet);
            KitPC.Taille(fond, -1f, 88f);
            var rangee = KitPC.Rangee(fond.transform, "Rangee", 18f);
            FabriqueUI.Etirer(rangee);
            rangee.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(20, 20, 0, 0);
            var pastille = KitPC.Avatar(rangee, 56f);
            pastille.photo.enabled = false;
            pastille.initiale.text = string.IsNullOrEmpty(nom) ? "?" : nom.Substring(0, 1);
            float teinte = Mathf.Abs((nom ?? "").GetHashCode() % 1000) / 1000f;
            pastille.fond.color = Color.HSVToRGB(Mathf.Lerp(0.02f, 0.3f, teinte), 0.45f, 0.5f);
            var noms = KitPC.Pile(rangee, "Noms", 0f);
            KitPC.Taille(noms, -1f, -1f, true);
            KitPC.Texte(noms, "Nom", nom, 20f, KitPC.Encre, StyleRanch.Titre, TextAlignmentOptions.Left, 28f);
            sous = KitPC.Texte(noms, "Sous", "", 15f, KitPC.Brun, StyleRanch.Grasse, TextAlignmentOptions.Left, 20f);
            return rangee;
        }

        static TMP_Text Colonne(Transform parent, string rubrique, string valeur, Color couleur, float largeur)
        {
            var col = KitPC.Pile(parent, rubrique, 0f);
            KitPC.Taille(col, largeur, -1f);
            KitPC.Texte(col, "Rubrique", rubrique, 13.5f, KitPC.Brun, StyleRanch.Grasse, TextAlignmentOptions.Left, 18f);
            return KitPC.Texte(col, "Valeur", valeur, 18f, couleur, StyleRanch.Grasse, TextAlignmentOptions.Left, 24f);
        }

        Ligne LigneDe(CommerceAVendre.EmployeBoutique e)
        {
            var l = new Ligne { employe = e };
            var rangee = LigneDePersonne(listeEmployes, e.nom, out l.etat);
            l.racine = rangee.parent.gameObject;
            l.salaire = Colonne(rangee, "Salaire", "", KitPC.Or, 170f);
            l.du = Colonne(rangee, "À payer", "", KitPC.Orange, 90f);
            l.loyaute = Colonne(rangee, "Loyauté", "", KitPC.Encre, 80f);
            // LE BOUTON « ARME » (2026-11-30, 2e version, Benjamin : « l'UI de l'arme ne va pas du tout ; un bouton Arme ; en dessous de 60
            // de loyauté, grisé, avec un pop-up "Doit être loyal minimum 60" ; quand on clique, on choisit l'arme et on la lui met ») : grisé,
            // son survol montre la bulle ; sinon un clic ouvre la fenêtre « Arme de … » (ses armes à lui donner, ou la sienne à reprendre)
            (l.arme, l.libelleArme) = KitPC.Bouton(rangee, "Arme", "Arme", KitPC.Brun, 15f, 44f, 120f);
            l.arme.onClick.AddListener(() => OuvrirFenetreArme(e));
            var survol = l.arme.gameObject.AddComponent<SurvolBouton>();
            survol.entre = () => { if (!l.arme.interactable) MontrerBulle(l.arme.transform as RectTransform, $"Doit être loyal minimum {CommerceAVendre.SeuilArmer:0}"); };
            survol.sort = CacherBulle;
            (l.payer, _) = KitPC.Bouton(rangee, "Payer", "Payer", KitPC.Vert, 16f, 44f, 110f);
            l.payer.onClick.AddListener(() => commerce.PayerSalaire(e));
            // (2026-12-01) la paie automatique : chaque jour, sans passer au PC
            (l.auto, l.libelleAuto) = KitPC.Bouton(rangee, "Paie auto", "Paie auto", KitPC.Papier, 14f, 44f, 130f);
            l.auto.onClick.AddListener(() => commerce.BasculerPayeAuto(e));
            (l.renvoyer, l.libelleRenvoyer) = KitPC.Bouton(rangee, "Renvoyer", "Renvoyer", KitPC.Rouge, 16f, 44f, 130f);
            l.renvoyer.onClick.AddListener(() =>
            {
                if (!l.confirmer) { l.confirmer = true; return; }   // un 2e clic confirme
                l.confirmer = false;
                commerce.Renvoyer(e);
            });
            return l;
        }

        // ───── La bulle d'un bouton grisé, la fenêtre « Arme de … » (2026-11-30) ─────

        // Le survol d'un bouton (même grisé : un bouton inactif reçoit encore le survol).
        class SurvolBouton : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
        {
            public System.Action entre, sort;
            public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => entre?.Invoke();
            public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) => sort?.Invoke();
            void OnDisable() => sort?.Invoke();
        }

        void ConstruireBulleEtFenetre()
        {
            // la bulle : un petit cartouche sombre au-dessus du bouton
            var fondBulle = KitPC.Panneau(transform, "Bulle", KitPC.Barre);
            fondBulle.raycastTarget = false;
            bulle = fondBulle.rectTransform;
            bulle.pivot = new Vector2(0.5f, 0f);
            bulle.sizeDelta = new Vector2(300f, 40f);
            texteBulle = KitPC.Texte(bulle, "Texte", "", 15f, new Color(0.973f, 0.953f, 0.918f), StyleRanch.Grasse, TextAlignmentOptions.Center);
            texteBulle.raycastTarget = false;
            FabriqueUI.Etirer(texteBulle.rectTransform, 8f);
            bulle.gameObject.SetActive(false);

            // la fenêtre : un voile qui bloque l'écran derrière, et un panneau au milieu
            fenetreArme = FabriqueUI.Rect("Fenêtre Arme", transform).gameObject;
            FabriqueUI.Etirer(fenetreArme.transform as RectTransform);
            var voile = FabriqueUI.Panneau(fenetreArme.transform, "Voile", new Color(0.05f, 0.04f, 0.03f, 0.45f));
            FabriqueUI.Etirer(voile.rectTransform);
            var panneau = KitPC.Panneau(fenetreArme.transform, "Panneau", KitPC.Papier, KitPC.Filet);
            FabriqueUI.Placer(panneau.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 380f));
            var pile = KitPC.Pile(panneau.transform, "Pile", 14f, new RectOffset(28, 28, 24, 24));
            FabriqueUI.Etirer(pile);
            var rangeeTitre = KitPC.Rangee(pile, "Titre", 12f, 40f);
            titreArme = KitPC.Texte(rangeeTitre, "Titre", "", 21f, KitPC.Encre, StyleRanch.Titre);
            KitPC.Taille(titreArme, -1f, 40f, true);
            var (fermer, _) = KitPC.Bouton(rangeeTitre, "Fermer", "Fermer", KitPC.Papier, 15f, 38f, 110f);
            fermer.onClick.AddListener(FermerFenetreArme);
            contenuArme = KitPC.Pile(pile, "Contenu", 10f);
            fenetreArme.SetActive(false);
        }

        void MontrerBulle(RectTransform au, string texte)
        {
            if (!bulle || !au) return;
            KitPC.Ecrire(texteBulle, texte);
            bulle.gameObject.SetActive(true);
            bulle.SetAsLastSibling();
            // au-dessus du bouton (ses coins en coordonnées du canvas)
            var coins = new Vector3[4];
            au.GetWorldCorners(coins);
            Vector3 hautMilieu = (coins[1] + coins[2]) * 0.5f;
            bulle.position = hautMilieu + Vector3.up * 6f * transform.lossyScale.y;
        }

        void CacherBulle() { if (bulle) bulle.gameObject.SetActive(false); }

        // La fenêtre « Arme de … » : armé, son arme et « Reprendre » ; sinon, les armes de l'inventaire du joueur, chacune avec « Donner ».
        void OuvrirFenetreArme(CommerceAVendre.EmployeBoutique e)
        {
            if (e == null || (!e.arme && !commerce.PeutRecevoirArme(e))) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            CacherBulle();
            for (int i = contenuArme.childCount - 1; i >= 0; i--) Destroy(contenuArme.GetChild(i).gameObject);
            KitPC.Ecrire(titreArme, $"Arme de {e.nom}");
            if (e.arme)
            {
                KitPC.Rubrique(contenuArme, "Son arme");
                var modele = ReglagesRanch.Charges ? ReglagesRanch.Charges.prefabPistolet : null;
                // (audit 2026-12-02 : plus de note « Elle revient dans ton inventaire. » : aucun texte qui explique une interaction, règle du 2026-10-28)
                LigneArme(modele ? modele.Image : null, "Pistolet", "Reprendre", () => { if (commerce.ReprendreArme(e, mains)) FermerFenetreArme(); });
            }
            else
            {
                KitPC.Rubrique(contenuArme, "Tes armes");
                var armes = CommerceAVendre.ArmesDuJoueur(mains);
                if (armes.Count == 0) KitPC.Texte(contenuArme, "Aucune", "Aucune arme dans ton inventaire.", 16f, KitPC.Rouge, StyleRanch.Grasse, TextAlignmentOptions.Left, 30f);
                foreach (var arme in armes)
                {
                    var a = arme;
                    LigneArme(a.Image, "Pistolet", "Donner", () => { if (commerce.DonnerArme(e, a, mains)) FermerFenetreArme(); });
                }
            }
            fenetreArme.SetActive(true);
            fenetreArme.transform.SetAsLastSibling();
            SonsInterface.Ouverture();
        }

        // Une arme : son image, son nom, un bouton.
        void LigneArme(Sprite image, string nom, string action, UnityEngine.Events.UnityAction agir)
        {
            var fond = KitPC.Panneau(contenuArme, "Arme", KitPC.Carte, KitPC.Filet);
            KitPC.Taille(fond, -1f, 64f);
            var rangee = KitPC.Rangee(fond.transform, "Rangee", 16f);
            FabriqueUI.Etirer(rangee);
            rangee.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(14, 14, 0, 0);
            var cadre = FabriqueUI.Rect("Image", rangee);
            KitPC.Taille(cadre, 52f, 52f);
            if (image)
            {
                var img = cadre.gameObject.AddComponent<Image>();
                img.sprite = image;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
            KitPC.Taille(KitPC.Texte(rangee, "Nom", nom, 18f, KitPC.Encre, StyleRanch.Grasse), -1f, 30f, true);
            var (bouton, _) = KitPC.Bouton(rangee, action, action, KitPC.Vert, 15f, 40f, 130f);
            bouton.onClick.AddListener(agir);
        }

        void FermerFenetreArme()
        {
            if (fenetreArme && fenetreArme.activeSelf) { fenetreArme.SetActive(false); SonsInterface.Fermeture(); }
        }

        GameObject PlaceLibre()
        {
            var fond = KitPC.Panneau(listeEmployes, "PlaceLibre", KitPC.Beige, KitPC.Filet);
            KitPC.Taille(fond, -1f, 76f);
            var rangee = KitPC.Rangee(fond.transform, "Rangee", 18f);
            FabriqueUI.Etirer(rangee);
            rangee.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(22, 20, 0, 0);
            KitPC.Taille(KitPC.Texte(rangee, "Texte", "Place libre", 17f, KitPC.Brun, StyleRanch.Grasse), -1f, 30f, true);
            var (recruter, _) = KitPC.Bouton(rangee, "Recruter", "Recruter", KitPC.Papier, 16f, 44f, 140f);
            recruter.onClick.AddListener(() => onglet = Onglet.Recrutement);
            return fond.gameObject;
        }

        // ───── Chaque image (quelques fois par seconde) ─────

        void Rafraichir()
        {
            if (!commerce) { Fermer(false); return; }
            var equipe = commerce.Equipe;
            // (2026-12-02) plus le nom de l'ancienne enseigne (« Barber ») : ce que le joueur en a fait (« Bar »)
            string nomBoutique = Langue.T(commerce.NomAffiche);
            KitPC.Ecrire(titre, nomBoutique);
            KitPC.Ecrire(argent, $"Ton argent : {Dette.Montant(Argent.Solde)} $");
            foreach (var (quoi, bouton, texte) in onglets)
            {
                bool actif = quoi == onglet;
                KitPC.Teinter(bouton, actif ? KitPC.Papier : new Color(0.3f, 0.227f, 0.16f));
                var ct = actif ? KitPC.Encre : new Color(0.953f, 0.902f, 0.827f);
                if (texte.color != ct) texte.color = ct;
            }
            KitPC.Montrer(pageBoutique, onglet == Onglet.Boutique);
            KitPC.Montrer(pageEmployes, onglet == Onglet.Employes);
            KitPC.Montrer(pageRecrutement, onglet == Onglet.Recrutement);

            int r = commerce.RecetteParSemaine, s = commerce.SalairesParSemaine, du = commerce.SalairesDus;
            int places = commerce.AAmenager ? 0 : Mathf.Max(0, commerce.employesMax - equipe.Count);

            // Boutique
            string quoiBoutique = commerce.localVide ? (commerce.Type != null ? commerce.Type.nom : "Local vide") : commerce.nomCommerce;
            KitPC.Ecrire(sousBoutique, $"{quoiBoutique} · quartier : {Clans.Nom(commerce.clanDuQuartier)}");
            // pendant une hausse des Fox, le pourcentage en rouge à côté de la recette (Benjamin : « qu'on voie sur le PC qu'il y a −30 % »)
            float pctFox = MoteurClans.HausseFox;
            KitPC.Ecrire(recette, pctFox > 0f && r > 0
                ? $"{Dette.Montant(r)} $ <size=60%><color=#{ColorUtility.ToHtmlStringRGB(KitPC.Rouge)}>−{Mathf.RoundToInt(pctFox * 100f)} %</color></size>"
                : $"{Dette.Montant(r)} $");
            KitPC.Ecrire(salaires, s > 0 ? $"− {Dette.Montant(s)} $" : "0 $");
            int h = commerce.HausseFoxParSemaine;
            KitPC.Ecrire(hausseFox, h > 0 ? $"− {Dette.Montant(h)} $" : "0 $");
            KitPC.Ecrire(benefice, $"{Dette.Montant(r - h - s)} $");
            KitPC.Ecrire(caisse, $"{Dette.Montant(commerce.Caisse ? Mathf.FloorToInt(commerce.Caisse.Argent) : 0)} $");
            KitPC.Ecrire(nombreEmployes, $"{equipe.Count} / {commerce.employesMax}");
            KitPC.Ecrire(aPayer, $"{Dette.Montant(du)} $");

            // Employés
            KitPC.Ecrire(sousEmployes, $"{equipe.Count} / {commerce.employesMax}");
            KitPC.Ecrire(aPayerTotal, $"{Dette.Montant(du)} $");
            toutPayer.interactable = du > 0 && Argent.Solde >= du;
            bool memes = lignes.Count == equipe.Count && placesLibres.Count == places;
            for (int i = 0; memes && i < equipe.Count; i++) memes = lignes[i].employe == equipe[i];
            if (!memes)
            {
                foreach (var l in lignes) Destroy(l.racine);
                foreach (var p in placesLibres) Destroy(p);
                lignes.Clear();
                placesLibres.Clear();
                foreach (var e in equipe) lignes.Add(LigneDe(e));
                for (int i = 0; i < places; i++) placesLibres.Add(PlaceLibre());
            }
            foreach (var l in lignes)
            {
                var e = l.employe;
                KitPC.Ecrire(l.etat, (e.enRoute ? "En route" : "Au comptoir") + (e.arme ? " · armé" : ""));
                KitPC.Ecrire(l.loyaute, $"{e.loyaute:0}");
                var cl = e.loyaute >= CommerceAVendre.SeuilArmer ? KitPC.Vert : e.loyaute < 25f ? KitPC.Rouge : KitPC.Encre;
                if (l.loyaute.color != cl) l.loyaute.color = cl;
                l.arme.interactable = e.arme || CommerceAVendre.AssezLoyal(e);
                KitPC.Ecrire(l.libelleArme, e.arme ? "Armé" : "Arme");
                KitPC.Ecrire(l.salaire, $"{Dette.Montant(e.SalaireJour)} $ / jour");
                KitPC.Ecrire(l.libelleAuto, e.payeAuto ? "Paie auto : oui" : "Paie auto : non");
                KitPC.Teinter(l.auto, e.payeAuto ? KitPC.VertClair : KitPC.Papier);
                KitPC.Ecrire(l.du, $"{Dette.Montant(e.Du)} $");
                l.payer.interactable = e.Du > 0 && Argent.Solde >= e.Du;
                l.renvoyer.interactable = commerce.PeutRenvoyer(e);
                KitPC.Ecrire(l.libelleRenvoyer, l.confirmer ? "Sûr ?" : "Renvoyer");
            }

            // Recrutement
            KitPC.Ecrire(sousRecrutement, commerce.AAmenager ? "Local vide" : places == 1 ? "1 place libre" : $"{places} places libres");
            KitPC.Montrer(aucunePlace, places == 0);
            foreach (var (ligne, embaucher, c) in candidats)
            {
                KitPC.Montrer(ligne, places > 0 && !CommerceAVendre.DejaEmploye(c));
                embaucher.interactable = commerce.PeutEmbaucher(c);
            }
        }

        void Update()
        {
            var clavier = Keyboard.current;
            if (clavier != null && Time.frameCount != frameOuverture && (clavier.escapeKey.wasPressedThisFrame || clavier.eKey.wasPressedThisFrame))
            {
                // la fenêtre « Arme de … » ouverte : elle se ferme d'abord
                if (fenetreArme && fenetreArme.activeSelf) { FermerFenetreArme(); return; }
                Fermer(true);
                return;
            }
            if (Time.unscaledTime >= prochain)
            {
                prochain = Time.unscaledTime + 0.15f;
                Rafraichir();
            }
        }

        void Fermer(bool son)
        {
            if (ouvert == this) ouvert = null;
            if (mains)
            {
                mains.MiniJeuEnCours = false;
                mains.MenuOuvert = false;
                mains.Joueur.RegardBloque = false;
            }
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            InterfaceJeu.Masquer(false);
            if (son) SonsInterface.Fermeture();
            Destroy(gameObject);
        }
    }
}
