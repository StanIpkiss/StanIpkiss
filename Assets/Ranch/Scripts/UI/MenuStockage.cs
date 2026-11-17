using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ranch
{
    // Le menu d'un rangement (coffre, armoire…) : son nom et ses cases, au milieu de l'écran, la scène floutée derrière
    // (voir MenuFlottant). On fait glisser un objet d'une case à une autre : du rangement vers l'inventaire, de
    // l'inventaire vers le rangement, ou pour les réorganiser (lâché sur une case occupée, les deux objets s'échangent).
    // Un clic sur un objet du rangement le reprend dans la première case libre de l'inventaire.
    public class MenuStockage : MenuFlottant
    {
        const float Cote = 76f, Ecart = 8f, Marge = 14f;
        // Le titre en haut du panneau, puis un petit espace avant les cases.
        const float HauteurTitre = 30f, EspaceSousTitre = 8f;
        // Opaque : le cadre blanc, dessous, ne se voit que sur le bord (même teinte qu'avant sur le panneau).
        static readonly Color FondCase = new Color(0.07f, 0.06f, 0.05f, 1f);
        static readonly Color BordCase = new Color(1f, 1f, 1f, 0.3f);
        const float EpaisseurBord = 2f;
        static readonly Color ImageEstompee = new Color(1f, 1f, 1f, 0.3f);

        static MenuStockage instance;

        RectTransform rangee;
        TMP_Text titre;
        Image glisse;
        readonly List<CaseGlissable> casesStockage = new List<CaseGlissable>();
        readonly List<Image> imagesStockage = new List<Image>();

        Stockage stockage;
        InventaireJoueur Inventaire => Mains.Inventaire;
        // La case dont on fait glisser l'objet (null : rien ne glisse).
        CaseGlissable depart;

        public static void Ouvrir(Stockage stockage, Mains mains)
        {
            var menu = Obtenir(ref instance);
            if (menu) menu.Montrer(stockage, mains);
        }

        // Le titre, la rangée de cases et l'image qui suit la souris pendant un glisser.
        protected override void Construire(RectTransform racine)
        {
            titre = FabriqueUI.Texte(Panneau, "Titre", "", 24, TextAnchor.MiddleCenter, Color.white);
            titre.fontStyle = FontStyles.Bold;
            rangee = FabriqueUI.Rect("Cases", Panneau);

            glisse = FabriqueUI.Panneau(racine, "ObjetGlisse", Color.white);
            glisse.preserveAspect = true;
            glisse.rectTransform.sizeDelta = new Vector2(Cote - 10f, Cote - 10f);
            glisse.gameObject.SetActive(false);
        }

        static float Longueur(int cases) => cases * Cote + Mathf.Max(0, cases - 1) * Ecart;

        // Une case par place du rangement (refaites si le nombre change d'un rangement à l'autre), en lignes de
        // « parLigne » cases au plus, chaque ligne centrée (la dernière aussi, même incomplète). Le panneau prend
        // juste la place du titre et des cases.
        void PreparerCases(int nombre, int parLigne)
        {
            int colonnes = Mathf.Clamp(parLigne, 1, nombre);
            int lignes = Mathf.CeilToInt(nombre / (float)colonnes);
            var tailleCases = new Vector2(Longueur(colonnes), Longueur(lignes));
            var taille = new Vector2(tailleCases.x + 2f * Marge, Marge + HauteurTitre + EspaceSousTitre + tailleCases.y + Marge);
            FabriqueUI.Placer(Panneau, new Vector2(0.5f, 0.5f), Vector2.zero, taille);
            FabriqueUI.Placer(titre.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -Marge), new Vector2(taille.x, HauteurTitre));
            FabriqueUI.Placer(rangee, new Vector2(0.5f, 0f), new Vector2(0f, Marge), tailleCases);

            if (casesStockage.Count != nombre)
            {
                foreach (var c in casesStockage) Destroy(c.gameObject);
                casesStockage.Clear();
                imagesStockage.Clear();
                for (int i = 0; i < nombre; i++) CreerCase(i);
            }
            for (int i = 0; i < nombre; i++)
            {
                int ligne = i / colonnes, dansLaLigne = Mathf.Min(colonnes, nombre - ligne * colonnes);
                float decalage = (tailleCases.x - Longueur(dansLaLigne)) / 2f;
                FabriqueUI.Placer((RectTransform)casesStockage[i].transform, new Vector2(0f, 1f),
                    new Vector2(decalage + (i % colonnes) * (Cote + Ecart), -ligne * (Cote + Ecart)), new Vector2(Cote, Cote));
            }
        }

        // Une case : un léger cadre blanc (pour bien la voir sur le panneau sombre), son fond, puis l'image de l'objet.
        void CreerCase(int i)
        {
            var fond = FabriqueUI.Panneau(rangee, $"Case{i + 1}", BordCase);
            fond.raycastTarget = true;
            FabriqueUI.Etirer(FabriqueUI.Panneau(fond.transform, "Fond", FondCase).rectTransform, EpaisseurBord);
            var image = FabriqueUI.Panneau(fond.transform, "Image", Color.white);
            image.preserveAspect = true;
            FabriqueUI.Etirer(image.rectTransform, 6f);
            var c = fond.gameObject.AddComponent<CaseGlissable>();
            c.menu = this;
            c.duStockage = true;
            c.index = i;
            casesStockage.Add(c);
            imagesStockage.Add(image);
        }

        void Montrer(Stockage aOuvrir, Mains mains)
        {
            if (!EstOuvert) SonsInterface.Ouverture();
            stockage = aOuvrir;
            OuvrirPour(mains);
            PreparerCases(stockage.NombreCases, stockage.CasesParLigne);
            titre.text = Langue.T(stockage.Nom);
            // Les cases de la barre d'inventaire deviennent des cases où glisser.
            for (int i = 0; i < InventaireJoueur.NombreCases; i++)
            {
                var fond = Inventaire.FondDeCase(i);
                var c = fond.GetComponent<CaseGlissable>();
                if (!c) c = fond.gameObject.AddComponent<CaseGlissable>();
                c.menu = this;
                c.duStockage = false;
                c.index = i;
                fond.raycastTarget = true;
            }
            glisse.transform.SetAsLastSibling();
            stockage.Ouvert = true;
        }

        protected override void Fermer()
        {
            if (EstOuvert) SonsInterface.Fermeture();
            Finir();
            for (int i = 0; i < InventaireJoueur.NombreCases; i++) Inventaire.FondDeCase(i).raycastTarget = false;
            if (stockage) stockage.Ouvert = false;
            stockage = null;
            base.Fermer();
        }

        protected override bool Rafraichir()
        {
            if (!stockage || !stockage.isActiveAndEnabled) return false;
            for (int i = 0; i < casesStockage.Count; i++)
            {
                var objet = stockage.Case(i);
                imagesStockage[i].sprite = Inventaire.Image(objet);
                imagesStockage[i].enabled = objet != null;
                imagesStockage[i].color = depart && depart.duStockage && depart.index == i ? ImageEstompee : Color.white;
            }
            return true;
        }

        // ───── Glisser-déposer ─────

        IObjetInventaire Objet(CaseGlissable c) => c.duStockage ? stockage.Case(c.index) : Inventaire.Cases[c.index];

        IObjetInventaire Remplacer(CaseGlissable c, IObjetInventaire objet) =>
            c.duStockage ? stockage.Remplacer(c.index, objet) : Inventaire.Remplacer(c.index, objet);

        public void Commencer(CaseGlissable c, PointerEventData evenement)
        {
            if (!EstOuvert || evenement.button != PointerEventData.InputButton.Left) return;
            var objet = Objet(c);
            if (objet == null) return;
            depart = c;
            SonsInterface.Sons.commun.clic.Jouer();   // l'objet pris
            glisse.sprite = Inventaire.Image(objet);
            glisse.gameObject.SetActive(true);
            glisse.transform.position = evenement.position;
            if (!c.duStockage) Inventaire.ImageDeCase(c.index).color = ImageEstompee;
        }

        public void Glisser(PointerEventData evenement)
        {
            if (depart) glisse.transform.position = evenement.position;
        }

        // Lâché sur une case : l'objet y va ; s'il y en avait un, il prend la place de départ.
        public void Deposer(CaseGlissable arrivee)
        {
            if (!depart || !EstOuvert || arrivee == depart) return;
            var objet = Objet(depart);
            if (objet == null) return;
            var deplace = Remplacer(arrivee, objet);
            Remplacer(depart, deplace);
            SonsInterface.Sons.commun.clic.Jouer();   // l'objet posé
        }

        // Un clic sur un objet du rangement : il va dans la première case libre de l'inventaire (la plus à gauche).
        public void Cliquer(CaseGlissable c, PointerEventData evenement)
        {
            if (!EstOuvert || depart || !c.duStockage || evenement.button != PointerEventData.InputButton.Left) return;
            var objet = stockage.Case(c.index);
            if (objet == null) return;
            if (!Inventaire.APlace)
            {
                SonsInterface.Sons.commun.refus.Jouer();
                Inventaire.Annoncer("Inventaire plein");
                return;
            }
            SonsInterface.Sons.commun.clic.Jouer();
            stockage.Remplacer(c.index, null);
            Inventaire.Ajouter(objet, eclairer: false);
        }

        // Fin du glisser (lâché n'importe où) : l'image disparaît, la case de départ redevient normale.
        public void Finir()
        {
            if (depart && !depart.duStockage && Mains) Inventaire.ImageDeCase(depart.index).color = Color.white;
            depart = null;
            if (glisse) glisse.gameObject.SetActive(false);
        }
    }
}
