using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // L'APPLI CONTRATS du téléphone (2026-12-22, Benjamin : « une icône avec tous nos contrats » ; sa maquette « idée 1 » validée : « j'aime beaucoup » ;
    // Docs/Telephone.md) : on consulte seulement.
    //  - la SEMAINE : sept colonnes, la tête de chaque commerçant posée sur ses jours de livraison (coche verte : livré ; croix rouge : manqué) ;
    //    un clic sur un jour : dessous, qui on livre et combien de bêtes. Plus rien à livrer cette semaine : la suivante ;
    //  - un clic sur un commerçant : son CONTRAT (sa tête en grand, une ligne par sorte de bête : combien, quel poids, quel prix ; le total par semaine).
    // Rester épuré : « ça fait trop surchargé, il y a trop d'infos ».
    // Les têtes : Resources/Telephone/Portraits/<nom>.png (faites par l'éditeur : PortraitsCommercants) ; sans photo, un rond et sa lettre.
    public partial class EcranTelephone
    {
        static readonly Color CouleurContrats = new Color(0.24f, 0.56f, 0.55f, 1f), VertLivre = new Color(0.3f, 0.78f, 0.45f, 1f), JourVide = new Color(1f, 1f, 1f, 0.05f), JourPlein = new Color(0.25f, 0.27f, 0.31f, 1f);
        const float LargeurJour = 38f, HauteurJour = 112f, EcartJours = 4f, TeteJour = 30f, TeteLigne = 52f, HauteurLigne = 68f, TeteContrat = 120f;

        int signatureContrats, jourContrats;   // jourContrats : le jour choisi (jour absolu du jeu ; 0 : pas encore)
        NegociationCommercant contratOuvert;

        // Une feuille signée : trois lignes et un trait de signature.
        void ConstruireAppliContrats(Transform accueil)
        {
            var app = Application(accueil, "Contrats", CouleurContrats, new Vector2(62f, -320f));
            var feuille = FabriqueUI.Panneau(app.transform, "Feuille", Blanc);
            feuille.sprite = StyleRanch.Relief(44f, 56f, 5f, Color.white, new Color(0.92f, 0.92f, 0.9f), new Color(0f, 0f, 0f, 0.3f), 0.2f);
            FabriqueUI.Placer(feuille.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 56f));
            var encre = new Color(0.35f, 0.38f, 0.42f, 1f);
            for (int i = 0; i < 3; i++) Trait(feuille.transform, new Vector2(i == 2 ? -5f : 0f, 17f - i * 9f), new Vector2(i == 2 ? 20f : 30f, 3.5f), 0f, encre);
            Trait(feuille.transform, new Vector2(4f, -15f), new Vector2(11f, 3.5f), 40f, CouleurContrats);
            Trait(feuille.transform, new Vector2(11f, -15f), new Vector2(11f, 3.5f), -40f, CouleurContrats);
            app.onClick.AddListener(() => { jourContrats = 0; Aller(Page.Contrats); });
        }

        // Essai (TelephoneJoueur.EssaiContrats) : directement sur la semaine.
        public static void OuvrirContrats()
        {
            Instance.visible = true;
            Instance.jourContrats = 0;
            Instance.Aller(Page.Contrats);
        }

        // Essai (TelephoneJoueur.EssaiTaches) : directement sur les tâches.
        public static void OuvrirTaches()
        {
            Instance.visible = true;
            Instance.Aller(Page.Taches);
        }

        // Le lundi de la semaine montrée : celle-ci, ou la suivante s'il n'y a plus rien à livrer (ni rien aujourd'hui).
        static int LundiMontre()
        {
            int aujourdhui = Temps.JourActuel, lundi = aujourdhui - (aujourdhui - 1) % 7;
            foreach (var c in NegociationCommercant.Tous)
                for (int j = lundi; c && j < lundi + 7; j++)
                {
                    var etat = c.CeJour(j, out _);
                    if (etat == NegociationCommercant.EtatJour.Prevue || j == aujourdhui && etat != NegociationCommercant.EtatJour.Rien) return lundi;
                }
            return lundi + 7;
        }

        // Refaite seulement quand quelque chose change.
        void MettreAJourContrats()
        {
            int lundi = LundiMontre(), signature = (lundi * 31 + jourContrats) * 31 + Temps.JourActuel;
            bool unContrat = false;
            foreach (var c in NegociationCommercant.Tous)
            {
                if (!c || c.Contrat == null) continue;
                unContrat = true;
                signature = signature * 31 + c.GetInstanceID();
                for (int j = lundi; j < lundi + 7; j++) signature = signature * 31 + (int)c.CeJour(j, out var o) * 10000 + o.nombre * 100 + o.taureaux;
            }
            signature = signature * 2 + (unContrat ? 1 : 0);
            if (signature == signatureContrats) return;
            var page = pages[Page.Contrats];
            for (int i = page.childCount - 1; i >= 0; i--) Destroy(page.GetChild(i).gameObject);

            // le jour choisi : la prochaine livraison au départ
            var ceJour = new List<(NegociationCommercant c, NegociationCommercant.EtatJour etat, Negociation.Offre betes)>[7];
            int prochain = -1, premier = -1;
            for (int i = 0; i < 7; i++)
            {
                ceJour[i] = new List<(NegociationCommercant, NegociationCommercant.EtatJour, Negociation.Offre)>();
                foreach (var c in NegociationCommercant.Tous)
                {
                    if (!c) continue;
                    var etat = c.CeJour(lundi + i, out var n);
                    if (etat == NegociationCommercant.EtatJour.Rien) continue;
                    ceJour[i].Add((c, etat, n));
                    if (premier < 0) premier = i;
                    if (prochain < 0 && etat == NegociationCommercant.EtatJour.Prevue) prochain = i;
                }
            }
            int choisi = jourContrats - lundi;
            if (choisi < 0 || choisi > 6 || ceJour[choisi].Count == 0) choisi = prochain >= 0 ? prochain : premier;
            // (la signature avec le jour demandé : la page n'est pas refaite à l'image suivante)
            signatureContrats = signature;

            for (int i = 0; i < 7; i++) Jour(page, i, lundi + i, ceJour[i], i == choisi);
            if (!unContrat) TexteEn(page, Langue.T("Aucun contrat"), 20, Gris, StyleRanch.Moyenne, -HauteurJour - 34f, TextAnchor.UpperCenter);
            if (choisi < 0) return;

            string nom = Langue.T(lundi + choisi == Temps.JourActuel ? "Aujourd'hui" : Temps.NomDuJour(lundi + choisi) + (lundi > Temps.JourActuel ? " prochain" : ""));
            TexteEn(page, char.ToUpper(nom[0]) + nom.Substring(1), 21, Blanc, StyleRanch.Grasse, -HauteurJour - 26f, TextAnchor.UpperLeft);
            float y = -HauteurJour - 68f;
            foreach (var (c, etat, n) in ceJour[choisi])
            {
                LigneCommercant(page, c, etat, n, y);
                y -= HauteurLigne + 8f;
            }
        }

        // Une colonne de la semaine : sa lettre, et la tête de ceux qu'on livre ce jour-là. Aujourd'hui (2026-12-22, Benjamin : « il faudrait le jour qui soit
        // surligné, qu'on comprenne quel jour on est ») : sa lettre sur une pastille blanche, sa colonne éclaircie, et une FLÈCHE au-dessus qui
        // pointe dessus (« une flèche qui pointe vers le jour, juste au-dessus ») ; en blanc, le doré est REFUSÉ (« le orange je suis pas fan, en blanc brillant ») ; le contour blanc reste le jour CHOISI.
        void Jour(RectTransform page, int i, int jour, List<(NegociationCommercant c, NegociationCommercant.EtatJour etat, Negociation.Offre betes)> livraisons, bool choisi)
        {
            float x = i * (LargeurJour + EcartJours);
            bool plein = livraisons.Count > 0, aujourdhui = jour == Temps.JourActuel;
            if (choisi) Colonne(FabriqueUI.Panneau(page, "Choisi", Color.white), x - 2f, 2f, LargeurJour + 4f, HauteurJour + 4f, 11f);
            Image fond;
            if (plein)
            {
                var bouton = Bouton(page, "Jour", JourPlein, 0f, 0f);
                bouton.onClick.AddListener(() => jourContrats = jour);
                fond = (Image)bouton.targetGraphic;
            }
            else fond = FabriqueUI.Panneau(page, "Jour vide", JourVide);
            Colonne(fond, x, 0f, LargeurJour, HauteurJour, 10f);
            if (aujourdhui)
            {
                var fleche = FabriqueUI.Panneau(page, "Flèche", Color.white);
                fleche.sprite = IconesBoucher.FlecheBas();
                var f = fleche.rectTransform;
                f.anchorMin = f.anchorMax = new Vector2(0f, 1f);
                f.pivot = new Vector2(0.5f, 0f);
                f.anchoredPosition = new Vector2(x + LargeurJour / 2f, 2f);
                f.sizeDelta = new Vector2(24f, 24f);
                fond.color = plein ? Color.Lerp(JourPlein, Color.white, 0.18f) : new Color(1f, 1f, 1f, 0.18f);
                var pastille = FabriqueUI.Panneau(fond.transform, "Aujourd'hui", Color.white);
                pastille.sprite = StyleRanch.Relief(28f, 24f, 8f, Color.white, Color.white, Color.white, 0f);
                FabriqueUI.Placer(pastille.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(28f, 24f));
            }
            var lettre = FabriqueUI.Texte(fond.transform, "Lettre", "", 16, TextAnchor.MiddleCenter, plein ? Blanc : Gris);
            lettre.text = Langue.T(Temps.NomDuJour(jour)).Substring(0, 1).ToUpper();
            lettre.font = plein || aujourdhui ? StyleRanch.Grasse : StyleRanch.Moyenne;
            if (aujourdhui) lettre.color = new Color(0.08f, 0.09f, 0.1f, 1f);
            Haut(lettre.rectTransform, -8f, 20f);
            // (deux têtes l'une sous l'autre ; plus : elles se recouvrent un peu)
            float pas = livraisons.Count > 2 ? (HauteurJour - 35f - TeteJour - 6f) / (livraisons.Count - 1) : TeteJour + 7f;
            for (int k = 0; k < livraisons.Count; k++)
            {
                var tete = Tete(fond.transform, livraisons[k].c, TeteJour);
                FabriqueUI.Placer(tete, new Vector2(0.5f, 1f), new Vector2(0f, -35f - k * pas), new Vector2(TeteJour, TeteJour));
                Marque(tete, livraisons[k].etat, 16f);
            }
        }

        static void Colonne(Image image, float x, float y, float largeur, float hauteur, float rayon)
        {
            image.sprite = StyleRanch.Relief(largeur, hauteur, rayon, Color.white, Color.white, Color.white, 0f);
            var r = image.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(largeur, hauteur);
        }

        // Livré : une coche verte ; manqué : une croix rouge ; prévu : rien.
        static void Marque(RectTransform tete, NegociationCommercant.EtatJour etat, float cote)
        {
            if (etat != NegociationCommercant.EtatJour.Livree && etat != NegociationCommercant.EtatJour.Manquee) return;
            bool livre = etat == NegociationCommercant.EtatJour.Livree;
            var rond = FabriqueUI.Panneau(tete, "Marque", livre ? VertLivre : Rouge);
            rond.sprite = StyleRanch.Relief(cote, cote, cote / 2f, Color.white, Color.white, Color.white, 0f);
            FabriqueUI.Placer(rond.rectTransform, new Vector2(1f, 0f), new Vector2(4f, -3f), new Vector2(cote, cote));
            var encre = livre ? new Color(0.06f, 0.14f, 0.09f, 1f) : Color.white;
            if (livre)
            {
                Trait(rond.transform, new Vector2(-2.8f, -1f), new Vector2(5f, 2f), -45f, encre);
                Trait(rond.transform, new Vector2(1.4f, 0.3f), new Vector2(8.5f, 2f), 50f, encre);
            }
            else
            {
                Trait(rond.transform, Vector2.zero, new Vector2(9f, 2f), 45f, encre);
                Trait(rond.transform, Vector2.zero, new Vector2(9f, 2f), -45f, encre);
            }
        }

        // Sous la semaine : sa tête, son nom, combien de bêtes ; un clic : son contrat.
        void LigneCommercant(RectTransform page, NegociationCommercant c, NegociationCommercant.EtatJour etat, Negociation.Offre betes, float y)
        {
            var ligne = Bouton(page, "Commerçant", JourPlein, 0f, 0f);
            Colonne((Image)ligne.targetGraphic, 0f, y, page.rect.width, HauteurLigne, 12f);
            ligne.onClick.AddListener(() => { contratOuvert = c; Aller(Page.Contrat); });
            var tete = Tete(ligne.transform, c, TeteLigne);
            FabriqueUI.Placer(tete, new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(TeteLigne, TeteLigne));
            // (« Gérant du supermarché » tient sur deux lignes)
            var nom = FabriqueUI.Texte(ligne.transform, "Nom", "", 19, TextAnchor.MiddleLeft, Blanc);
            nom.text = Langue.T(c.Nom);
            nom.font = StyleRanch.Moyenne;
            nom.textWrappingMode = TextWrappingModes.Normal;
            Remplit(nom.rectTransform, TeteLigne + 20f, 104f);
            var combien = FabriqueUI.Texte(ligne.transform, "Bêtes", "", betes.sexes && betes.taureaux > 0 && betes.Vaches > 0 ? 19 : 21, TextAnchor.MiddleRight,
                etat == NegociationCommercant.EtatJour.Livree ? VertLivre : etat == NegociationCommercant.EtatJour.Manquee ? Rouge : Blanc);
            // (des vaches et des taureaux : l'un sous l'autre)
            combien.text = !betes.sexes ? Betes(betes.nombre, "bête") : betes.taureaux == 0 ? Betes(betes.nombre, "vache") : betes.Vaches == 0 ? Betes(betes.nombre, "taureau")
                : $"{Betes(betes.Vaches, "vache")}\n{Betes(betes.taureaux, "taureau")}";
            combien.font = StyleRanch.Grasse;
            combien.textWrappingMode = TextWrappingModes.NoWrap;
            Remplit(combien.rectTransform, TeteLigne + 20f, 12f);
        }

        static string Betes(int n, string mot) => $"{n} {Langue.T(n <= 1 ? mot : mot == "taureau" ? "taureaux" : mot + "s")}";

        static void Remplit(RectTransform r, float gauche, float droite)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(gauche, 0f);
            r.offsetMax = new Vector2(-droite, 0f);
        }

        // ───── Le contrat d'un commerçant : sa tête, quatre cases ─────

        void RemplirContrat()
        {
            var page = pages[Page.Contrat];
            for (int i = page.childCount - 1; i >= 0; i--) Destroy(page.GetChild(i).gameObject);
            var c = contratOuvert;
            if (!c || c.Contrat == null) return;
            var tete = Tete(page, c, TeteContrat);
            FabriqueUI.Placer(tete, new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(TeteContrat, TeteContrat));
            float y = -14f - TeteContrat - 26f;
            var o = c.Contrat.ParSemaine;
            bool deux = o.sexes && o.taureaux > 0 && o.Vaches > 0;
            string poids = $"{o.poids} kg", prix = Negociation.Dollars(o.prix);
            if (!o.sexes) LigneContrat(page, ref y, Betes(o.nombre, "bête"), poids, prix);
            else
            {
                if (o.Vaches > 0) LigneContrat(page, ref y, Betes(o.Vaches, "vache"), poids, prix);
                if (o.taureaux > 0) LigneContrat(page, ref y, Betes(o.taureaux, "taureau"), $"{o.poidsTaureau} kg", Negociation.Dollars(o.prix + (deux ? o.plusTaureau : 0)));
            }
            y -= 12f;
            TexteEn(page, Negociation.Dollars(o.Total), 28, Etoile, StyleRanch.Grasse, y, TextAnchor.UpperCenter);
            TexteEn(page, Langue.T("par semaine"), 17, new Color(1f, 1f, 1f, 0.8f), StyleRanch.Courante, y - 36f, TextAnchor.UpperCenter);
        }

        // Une sorte de bête : combien par semaine, quel poids au moins, quel prix pièce.
        static void LigneContrat(RectTransform page, ref float y, string combien, string poids, string prix)
        {
            const float Haute = 60f;
            var fond = FabriqueUI.Panneau(page, "Ligne", JourPlein);
            Colonne(fond, 0f, y, page.rect.width, Haute, 14f);
            var petit = new Color(1f, 1f, 1f, 0.8f);
            void Colonnes(float de, float a, string valeur, string quoi)
            {
                void Texte(string texte, int taille, Color couleur, TMP_FontAsset police, float haut)
                {
                    var t = FabriqueUI.Texte(fond.transform, "Texte", "", taille, TextAnchor.UpperCenter, couleur);
                    t.text = texte;
                    t.font = police;
                    t.textWrappingMode = TextWrappingModes.NoWrap;
                    var r = t.rectTransform;
                    r.anchorMin = new Vector2(de, 1f);
                    r.anchorMax = new Vector2(a, 1f);
                    r.pivot = new Vector2(0.5f, 1f);
                    r.anchoredPosition = new Vector2(0f, haut);
                    r.sizeDelta = new Vector2(0f, taille + 6f);
                }
                Texte(valeur, 19, Blanc, StyleRanch.Grasse, -8f);
                Texte(Langue.T(quoi), 15, petit, StyleRanch.Courante, -33f);
            }
            Colonnes(0f, 0.38f, combien, "par semaine");
            Colonnes(0.38f, 0.67f, poids, "au moins");
            Colonnes(0.67f, 1f, prix, "pièce");
            y -= Haute + 8f;
        }

        // ───── Sa tête, dans un rond ─────

        static readonly Dictionary<string, Texture2D> tetes = new Dictionary<string, Texture2D>();
        public const string DossierPortraits = "Telephone/Portraits/";

        static RectTransform Tete(Transform parent, NegociationCommercant c, float cote)
        {
            string nom = c.Nom;
            if (!tetes.TryGetValue(nom, out var photo) || !photo) tetes[nom] = photo = Resources.Load<Texture2D>(DossierPortraits + nom);
            if (photo)
            {
                var image = FabriqueUI.Rect("Tête", parent).gameObject.AddComponent<RawImage>();
                image.texture = photo;
                image.raycastTarget = false;
                return image.rectTransform;
            }
            var rond = FabriqueUI.Panneau(parent, "Tête", CouleurContacts);
            rond.sprite = StyleRanch.Relief(cote, cote, cote / 2f, Color.white, new Color(0.85f, 0.85f, 0.85f), new Color(0f, 0f, 0f, 0.4f), 0.2f);
            var lettre = FabriqueUI.Texte(rond.transform, "Initiale", nom.Length > 0 ? nom.Substring(0, 1) : "", Mathf.RoundToInt(cote * 0.5f), TextAnchor.MiddleCenter, Blanc);
            lettre.font = StyleRanch.Grasse;
            FabriqueUI.Etirer(lettre.rectTransform);
            return rond.rectTransform;
        }
    }
}
