using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Le KIT UI de la cabine d'essayage (2026-11-12, dessiné pour Benjamin : crème, brun, olive, liserés fins, coins arrondis) :
    // Resources/Interface/Cabine/<nom>.png, importés en Sprites 9-slice (ImportKitCabine). Les pièces sont dessinées à 2× : posées avec
    // Finesse 2, leurs coins gardent la bonne taille à l'écran. Une pièce absente : rien ne change (l'appelant garde son dessin).
    public static class KitCabine
    {
        const string Dossier = "Interface/Cabine/";
        public const float Finesse = 2f;

        static readonly Dictionary<string, Sprite> charges = new Dictionary<string, Sprite>();

        public static Sprite S(string nom)
        {
            if (string.IsNullOrEmpty(nom)) return null;
            if (charges.TryGetValue(nom, out var s) && s) return s;
            s = Resources.Load<Sprite>(Dossier + nom);
            if (s) charges[nom] = s;
            return s;
        }

        // Le kit est-il là ? (le fond de l'interface sert de témoin)
        public static bool Present => S(Fond);

        // Pose une pièce sur une image (étirée en 9-slice si elle a des bordures, couleur blanche) ; faux si la pièce manque.
        public static bool Poser(Image image, string nom, float finesse = Finesse)
        {
            var sprite = S(nom);
            if (!image || !sprite) return false;
            image.sprite = sprite;
            image.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = finesse;
            image.fillCenter = true;
            image.color = Color.white;
            return true;
        }

        // Pose une pièce à une hauteur voulue à l'écran (ses bords suivent : la finesse vient de la hauteur de l'image).
        public static bool PoserALaHauteur(Image image, string nom, float hauteurEcran)
        {
            var sprite = S(nom);
            return sprite && Poser(image, nom, Mathf.Max(0.1f, sprite.rect.height / Mathf.Max(1f, hauteurEcran)));
        }

        // La largeur à l'écran du bord gauche d'une pièce posée à cette hauteur (pour placer un texte après l'icône dessinée dedans).
        public static float BordGauche(string nom, float hauteurEcran)
        {
            var sprite = S(nom);
            return sprite ? sprite.border.x * hauteurEcran / sprite.rect.height : 0f;
        }

        // Les images d'un bouton selon son état (survol, appuyé, désactivé), à la place des teintes.
        public static void Etats(Button bouton, string survol, string appuye, string desactive)
        {
            if (!bouton) return;
            bouton.transition = Selectable.Transition.SpriteSwap;
            bouton.spriteState = new SpriteState
            {
                highlightedSprite = S(survol),
                pressedSprite = S(appuye),
                selectedSprite = null,
                disabledSprite = S(desactive),
            };
        }

        // ───── les pièces (noms du kit) ─────
        public const string Fond = "34_cadre_fond_interface";
        public const string OngletNormal = "01_onglet_creme_normal", OngletSurvol = "02_onglet_creme_survol", OngletChoisi = "03_onglet_brun_selectionne", OngletGris = "04_onglet_grise_desactive";
        public const string AcheterNormal = "05_acheter_vert_normal", AcheterSurvol = "06_acheter_vert_survol", AcheterAppuye = "07_acheter_vert_presse", AcheterGris = "08_acheter_grise_desactive";
        public const string TerminerNormal = "09_terminer_brun_normal", TerminerSurvol = "10_terminer_brun_survol", TerminerAppuye = "11_terminer_brun_presse";
        public const string PetitCreme = "12_petit_bouton_creme", PetitBrun = "13_petit_bouton_brune", PetitSurvol = "14_petit_bouton_hover", PetitGris = "15_petit_bouton_disabled";
        public const string CadreNormal = "16_cadre_vetement_normal", CadreSurvol = "17_cadre_vetement_survol", CadreSelection = "18_cadre_vetement_selection_or",
            CadrePorte = "19_cadre_vetement_equipe_or", CadrePossede = "20_cadre_vetement_possede_vert", CadreVerrouille = "21_cadre_vetement_verrouille";
        public const string CarteNormale = "22_carte_vetement_normal", CarteSurvol = "23_carte_vetement_survol", CarteSelection = "24_carte_vetement_selection", CarteIndisponible = "25_carte_vetement_indisponible";
        // les étiquettes de prix avec leur icône (Benjamin, 2026-11-12) : crème au repos, brune sur le vêtement porté
        public const string EtiquettePrixCreme = "52_prix_creme_etiquette", EtiquettePrixBrune = "51_prix_brun_etiquette";
        public const string PrixCreme = "26_pastille_prix_creme", PrixBrun = "27_pastille_prix_brune", PrixDore = "28_pastille_prix_doree", PrixGris = "29_pastille_prix_disabled";
        public const string CouleurNormale = "33_couleur_vide", CouleurSurvol = "31_couleur_survol", CouleurChoisie = "32_couleur_selection_sable";
        public const string BordCouleurVide = "48_bordure_pastille_couleur_vide", BordCouleurChoisie = "49_bordure_pastille_couleur_selectionnee";
        public const string SeparateurHorizontal = "46_separateur_horizontal";
        public const string BadgeSelection = "42_badge_rond_selection", BadgeNeutre = "43_badge_rond_neutre";
    }
}
