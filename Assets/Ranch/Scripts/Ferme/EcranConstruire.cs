using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // CONSTRUIRE, AU PC (essai du ranch dans la forêt, 2026-12-29 ; Benjamin : « ce qui va être le cœur du gameplay, ça va être la construction […] il faut que le menu soit
    // très propre […] on peut copier le ranch »). La page « Ranch » du PC, avec les mêmes briques (KitPC) :
    //  - à gauche, à la place du stock : le bois, les hommes et leurs lits, les œufs, puis une carte par construction (image, ce qu'elle apporte, son prix en troncs,
    //    « Poser » ; grisée avec ce qui manque) ;
    //  - un clic sur un morceau de forêt ou un chantier : son menu, à côté de lui, comme celui d'un bâtiment. L'avancement, et chaque homme avec « Envoyer » / « Retirer ».
    public partial class EcranPC
    {
        // (dans la forêt, ses hommes mangent ; ils se paient aussi dans « Le ranch qui grandit »)
        bool PaieDuJour => !poste.Foret || poste.Foret.Reglages.hommesPayes;

        // ───── La colonne : ce qu'on a, puis ce qu'on peut construire ─────

        RectTransform cartesConstruire;
        TMP_Text valeurBois, valeurHommes, valeurOeufs, valeurFoin;
        readonly List<CarteConstruction> cartesPosables = new List<CarteConstruction>();

        class CarteConstruction
        {
            public ConstructionRanch construction;
            public TMP_Text prix;
            public Button poser;
        }

        void ConstruireCartes(Transform liste)
        {
            cartesPosables.Clear();
            cartesConstruire = KitPC.Pile(liste, "Construire", 8f);
            var reserve = KitPC.Panneau(cartesConstruire, "Reserve", KitPC.Carte, KitPC.Filet);
            bool avecFoin = poste.Foret.Reglages.foretAuVoisin;
            KitPC.Taille(reserve, -1f, avecFoin ? 118f : 92f);
            var pile = KitPC.Pile(reserve.transform, "Pile", 2f, new RectOffset(12, 12, 8, 8));
            FabriqueUI.Etirer(pile);
            valeurBois = LigneReserve(pile, "Troncs");
            valeurHommes = LigneReserve(pile, "Hommes");
            valeurOeufs = LigneReserve(pile, "Œufs");
            valeurFoin = avecFoin ? LigneReserve(pile, "Foin") : null;
            foreach (var c in poste.Foret.Reglages.constructions) if (c) cartesPosables.Add(CarteDe(c));
        }

        static TMP_Text LigneReserve(Transform pile, string nom)
        {
            var ligne = KitPC.Rangee(pile, nom, 8f, 24f);
            KitPC.Taille(KitPC.Texte(ligne, "Nom", nom, 14f, KitPC.Brun, StyleRanch.Grasse), -1f, 24f, true);
            return KitPC.Texte(ligne, "Valeur", "", 15.5f, KitPC.Encre, StyleRanch.Grasse, TextAlignmentOptions.Right);
        }

        CarteConstruction CarteDe(ConstructionRanch c)
        {
            var carte = KitPC.Panneau(cartesConstruire, c.titre, KitPC.Carte, KitPC.Filet);
            KitPC.Taille(carte, -1f, 128f);
            var pile = KitPC.Pile(carte.transform, "Pile", 7f, new RectOffset(10, 10, 10, 10));
            FabriqueUI.Etirer(pile);

            var haut = KitPC.Rangee(pile, "Haut", 11f, 66f);
            var vignette = StyleRanch.Arrondi(haut, "Vignette", KitPC.Beige, 3f);
            KitPC.Taille(vignette, 66f, 66f);
            var image = FabriqueUI.Panneau(vignette.transform, "Image", Color.white);
            image.sprite = c.image;
            image.enabled = c.image;
            image.preserveAspect = true;
            FabriqueUI.Etirer(image.rectTransform, 4f);
            var textes = KitPC.Pile(haut, "Textes", 1f);
            KitPC.Taille(textes, -1f, -1f, true);
            KitPC.Texte(textes, "Nom", c.titre, 17f, KitPC.Encre, StyleRanch.Titre, TextAlignmentOptions.Left, 25f).textWrappingMode = TextWrappingModes.NoWrap;
            KitPC.Texte(textes, "Description", c.description, 13f, KitPC.Brun, null, TextAlignmentOptions.TopLeft, 36f);

            var bas = KitPC.Rangee(pile, "Bas", 8f, 34f);
            var prix = KitPC.Texte(bas, "Prix", "", 14f, KitPC.Encre, StyleRanch.Grasse);
            prix.textWrappingMode = TextWrappingModes.NoWrap;
            KitPC.Taille(prix, -1f, 34f, true);
            var (poser, _) = KitPC.Bouton(bas, "Poser", "Poser", KitPC.Vert, 14.5f, 34f, 92f);
            poser.onClick.AddListener(() => poste.PrendreConstruction(c));
            return new CarteConstruction { construction = c, prix = prix, poser = poser };
        }

        void RafraichirCartes()
        {
            var foret = poste.Foret;
            KitPC.Ecrire(sousStock, "");
            KitPC.Ecrire(valeurBois, $"{foret.Troncs}");
            KitPC.Ecrire(valeurHommes, $"{foret.Hommes.Count} / {foret.Lits} lits");
            KitPC.Ecrire(valeurOeufs, $"{foret.GardeManger.Oeufs} · {foret.OeufsParJour} mangés par jour");
            Colorer(valeurOeufs, foret.GardeManger.Oeufs < foret.OeufsParJour ? KitPC.Orange : KitPC.Encre);
            if (valeurFoin)
            {
                int bottes = Mathf.FloorToInt((TasDeFoin.Stock(foret.Zone) + 0.5f) / foret.Reglages.poidsBotte);
                KitPC.Ecrire(valeurFoin, bottes == 1 ? "1 botte" : $"{bottes} bottes");
            }
            foreach (var c in cartesPosables)
            {
                int manque = c.construction.troncs - foret.Troncs, dollars = c.construction.prix;
                bool assez = foret.Assez(c.construction);
                string prix = dollars <= 0 ? $"{c.construction.troncs} troncs" : c.construction.troncs <= 0 ? $"{dollars} $" : $"{dollars} $ · {c.construction.troncs} troncs";
                KitPC.Ecrire(c.prix, assez ? prix : manque > 0 ? (manque == 1 ? "Il manque 1 tronc" : $"Il manque {manque} troncs") : $"Il manque {dollars - Argent.Solde} $");
                Colorer(c.prix, assez ? KitPC.Encre : KitPC.Rouge);
                if (c.poser.interactable != assez) c.poser.interactable = assez;
            }
        }

        static void Colorer(TMP_Text t, Color couleur) { if (t.color != couleur) t.color = couleur; }

        // ───── Le menu d'un morceau de forêt ou d'un chantier : qui y va ─────

        RectTransform cadreTravail;
        TMP_Text titreTravail, detailTravail, aucunHomme;
        Image jaugeTravail;
        readonly List<LigneHomme> lignesHommes = new List<LigneHomme>();

        class LigneHomme
        {
            public GameObject racine;
            public (Image fond, Image photo, TMP_Text initiale) avatar;
            public TMP_Text nom, etat, libelle;
            public Button bouton;
            public Employe homme;
        }

        void ConstruireMenuTravail(Transform parent)
        {
            lignesHommes.Clear();
            var fond = KitPC.Panneau(parent, "MenuTravail", KitPC.Carte, KitPC.Filet);
            fond.raycastTarget = true;
            cadreTravail = fond.rectTransform;
            cadreTravail.anchorMin = cadreTravail.anchorMax = new Vector2(0.5f, 0.5f);
            cadreTravail.pivot = new Vector2(0f, 1f);
            var pile = fond.gameObject.AddComponent<VerticalLayoutGroup>();
            pile.spacing = 6f;
            pile.padding = new RectOffset(14, 14, 12, 14);
            pile.childControlWidth = pile.childControlHeight = true;
            pile.childForceExpandWidth = true;
            pile.childForceExpandHeight = false;
            fond.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            cadreTravail.sizeDelta = new Vector2(300f, 10f);

            titreTravail = KitPC.Texte(cadreTravail, "Titre", "", 19f, KitPC.Encre, StyleRanch.Titre, TextAlignmentOptions.Left, 26f);
            titreTravail.textWrappingMode = TextWrappingModes.NoWrap;
            titreTravail.overflowMode = TextOverflowModes.Ellipsis;
            detailTravail = KitPC.Texte(cadreTravail, "Detail", "", 13.5f, KitPC.Brun, StyleRanch.Grasse, TextAlignmentOptions.Left, 20f);
            jaugeTravail = KitPC.Jauge(cadreTravail, 8f).rempli;
            KitPC.Rubrique(cadreTravail, "Qui y va", 24f);
            aucunHomme = KitPC.Texte(cadreTravail, "Aucun", "Aucun homme au ranch", 13.5f, KitPC.Brun, StyleRanch.Grasse, TextAlignmentOptions.Left, 24f);
            var (retour, _) = KitPC.Bouton(cadreTravail, "Retour", "Retour", KitPC.Carte, 15f, 38f);
            retour.onClick.AddListener(() => poste.FermerMenu());
            cadreTravail.gameObject.SetActive(false);
        }

        LigneHomme LigneDe(int i)
        {
            while (lignesHommes.Count <= i)
            {
                var l = new LigneHomme();
                var rangee = KitPC.Rangee(cadreTravail, "Homme", 9f, 38f);
                l.racine = rangee.gameObject;
                rangee.SetSiblingIndex(cadreTravail.childCount - 2);   // (« Retour » reste en bas)
                l.avatar = KitPC.Avatar(rangee, 34f);
                var textes = KitPC.Pile(rangee, "Textes", 0f);
                KitPC.Taille(textes, -1f, -1f, true);
                l.nom = KitPC.Texte(textes, "Nom", "", 15f, KitPC.Encre, StyleRanch.Grasse, TextAlignmentOptions.Left, 20f);
                l.etat = KitPC.Texte(textes, "Etat", "", 12f, KitPC.Brun, null, TextAlignmentOptions.Left, 16f);
                l.etat.textWrappingMode = TextWrappingModes.NoWrap;
                l.etat.overflowMode = TextOverflowModes.Ellipsis;
                (l.bouton, l.libelle) = KitPC.Bouton(rangee, "Envoyer", "Envoyer", KitPC.Vert, 13.5f, 32f, 86f);
                l.bouton.onClick.AddListener(() => poste.Envoyer(l.homme, l.homme && l.homme.Travail != poste.TravailDuMenu));
                lignesHommes.Add(l);
            }
            return lignesHommes[i];
        }

        void RafraichirMenuTravail(bool vue)
        {
            var t = poste.TravailDuMenu;
            bool visible = vue && t && !t.Fini && poste.QuestionVente == null && !poste.EnTrainDePoser;
            KitPC.Montrer(cadreTravail, visible);
            if (!visible) return;
            KitPC.Ecrire(titreTravail, Majuscule(Langue.T(t.Nom)));
            KitPC.Ecrire(detailTravail, t.Detail);
            KitPC.Remplir(jaugeTravail, t.Avancement, KitPC.Vert);
            var hommes = poste.Foret ? poste.Foret.Hommes : null;
            int n = hommes?.Count ?? 0;
            KitPC.Montrer(aucunHomme, n == 0);
            for (int i = 0; i < n; i++)
            {
                var l = LigneDe(i);
                var e = l.homme = hommes[i];
                KitPC.Montrer(l.racine, true);
                KitPC.Avatar(l.avatar, e);
                KitPC.Ecrire(l.nom, e.Nom);
                bool ici = e.Travail == t;
                KitPC.Ecrire(l.etat, ici && e.TientSonOutil ? "Y travaille" : e.EtatAuRanch);
                Colorer(l.etat, !e.AMange || e.AttendSaPaie ? KitPC.Orange : ici ? KitPC.Vert : KitPC.Brun);
                KitPC.Ecrire(l.libelle, ici ? "Retirer" : "Envoyer");
                KitPC.Teinter(l.bouton, ici ? KitPC.Papier : KitPC.Vert);
            }
            for (int i = n; i < lignesHommes.Count; i++) KitPC.Montrer(lignesHommes[i].racine, false);
            PlacerMenu();
        }
    }
}
