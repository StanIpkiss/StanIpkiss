using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // « Quel véhicule ramener ? » (2026-11-14, Benjamin : « une option où le joueur peut ramener son véhicule au magasin, s'il l'a perdu ;
    // l'option se trouve dans le dialogue du vendeur ; le joueur précise quelle voiture ») : ouverte par l'action de dialogue « Ramener un
    // de ses véhicules au magasin » (PontYarn.RamenerVehicule). Une ligne par véhicule du joueur (VehiculesDuJoueur : son nom, à quelle
    // distance il est) ; un clic : il est ramené sur la place de retrait du magasin (déjà prise : à côté). Grisé : impossible maintenant
    // (on est dedans, remorque attelée). Même style que les commerces (papier crème, sons, survol, fondu). [E] / Échap : fermer.
    public class MenuRappelVehicule : MenuFlottant
    {
        static MenuRappelVehicule instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        static readonly Color Encre = StyleRanch.Encre, Brun = StyleRanch.Brun;
        static readonly Color Fond = new Color(0.975f, 0.955f, 0.915f), FondBas = new Color(0.945f, 0.915f, 0.86f), Filet = new Color(0.62f, 0.5f, 0.38f);
        static readonly Color Trait = new Color(0.45f, 0.29f, 0.18f, 0.22f);
        // Un véhicule à moins de cette distance (m) de la place de retrait est déjà au magasin (les places d'à côté comprises).
        const float DejaAuMagasin = 20f;
        const float L = 620f, HauteurLigne = 64f, Ecart = 12f, Haut = 120f, PartEcran = 0.85f, DureeApparition = 0.22f, GrossiBouton = 1.02f;

        Transform place;
        RectTransform cadre, carte;
        CanvasGroup groupe;
        float apparition, hauteur;
        int survolAvant = -1;

        class Ligne
        {
            public RectTransform zone;
            public Image fond;
            public GameObject vehicule;
            public string nom, refus;
        }
        readonly List<Ligne> lignes = new List<Ligne>();

        // « place » : où le ramener (la place de retrait du magasin).
        public static void Ouvrir(Mains mains, Transform place)
        {
            var menu = Obtenir(ref instance);
            if (!menu || !mains || !place) return;
            menu.place = place;
            menu.OuvrirPour(mains);
            menu.apparition = Time.unscaledTime;
            menu.survolAvant = -1;
            menu.Remplir();
            SonsInterface.Sons.pancartes.prise.Jouer();
        }

        protected override void Construire(RectTransform racine)
        {
            FabriqueUI.Etirer(Panneau);
            Panneau.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.3f);
            cadre = FabriqueUI.Rect("Rappel", Panneau);
            cadre.anchorMin = cadre.anchorMax = cadre.pivot = new Vector2(0.5f, 0.5f);
            cadre.anchoredPosition = Vector2.zero;
            groupe = cadre.gameObject.AddComponent<CanvasGroup>();
        }

        void Remplir()
        {
            if (carte) Destroy(carte.gameObject);
            lignes.Clear();
            var vehicules = VehiculesDuJoueur.Tous();
            int n = Mathf.Max(1, vehicules.Count);
            hauteur = Haut + n * (HauteurLigne + Ecart) + 24f;
            cadre.sizeDelta = new Vector2(L, hauteur);
            carte = FabriqueUI.Rect("Carte", cadre);
            Case(carte, 0f, 0f, L, hauteur);
            Case(StyleRanch.Arrondi(carte, "Ombre", new Color(0f, 0f, 0f, 0.3f), 2f).rectTransform, 0f, 6f, L, hauteur);
            Case(StyleRanch.Surface(carte, "Fond", TexturesCommerce.Papier(L, hauteur, 12f, Fond, FondBas, Filet)).rectTransform, 0f, 0f, L, hauteur);
            var titre = Ecrire(carte, "Quel véhicule ramener ?", 30, Encre, StyleRanch.Titre, TextAlignmentOptions.Center);
            Case(titre.rectTransform, 30f, 32f, L - 60f, 46f);
            Case(FabriqueUI.Panneau(carte, "Trait", Trait).rectTransform, 40f, 98f, L - 80f, 1.5f);
            if (vehicules.Count == 0)
            {
                Case(Ecrire(carte, "Aucun véhicule", 22, Brun, StyleRanch.Moyenne, TextAlignmentOptions.Center).rectTransform, 40f, Haut, L - 80f, HauteurLigne);
                return;
            }
            for (int i = 0; i < vehicules.Count; i++)
            {
                var (vehicule, nom) = vehicules[i];
                // déjà au magasin (sur la place de retrait ou garé à côté) : rien à ramener (Benjamin, 2026-11-14)
                bool dejaLa = vehicule && Vector3.Distance(vehicule.transform.position, place.position) < DejaAuMagasin;
                var l = new Ligne { vehicule = vehicule, nom = nom, refus = dejaLa ? "Déjà au magasin" : VehiculesDuJoueur.Refus(vehicule) };
                float y = Haut + i * (HauteurLigne + Ecart), largeur = L - 100f;
                l.zone = FabriqueUI.Rect(nom, carte);
                Case(l.zone, 50f, y, largeur, HauteurLigne);
                StyleRanch.Centrer(l.zone);
                l.fond = StyleRanch.Surface(l.zone, "Fond", StyleRanch.Relief(largeur, HauteurLigne, 9f, Fond, FondBas, Filet, 0.06f));
                FabriqueUI.Etirer(l.fond.rectTransform);
                var texteNom = Ecrire(l.zone, nom, 23, l.refus == null ? Encre : new Color(Encre.r, Encre.g, Encre.b, 0.4f), StyleRanch.Grasse, TextAlignmentOptions.MidlineLeft);
                Case(texteNom.rectTransform, 22f, 0f, largeur - 230f, HauteurLigne);
                // à droite : à quelle distance il est, ou pourquoi on ne peut pas
                string detail = l.refus ?? Distance(vehicule.transform.position);
                Case(Ecrire(l.zone, detail, 18, Brun, StyleRanch.Moyenne, TextAlignmentOptions.MidlineRight).rectTransform, largeur - 220f, 0f, 200f, HauteurLigne);
                lignes.Add(l);
            }
        }

        string Distance(Vector3 position)
        {
            float d = place ? Vector3.Distance(position, place.position) : 0f;
            return d >= 1000f ? $"{d / 1000f:0.0} km" : $"{Mathf.RoundToInt(d)} m";
        }

        protected override bool Rafraichir()
        {
            if (!place || !Mains) return false;
            Apparaitre();
            int survol = -1;
            Ligne choisie = null;
            for (int i = 0; i < lignes.Count; i++)
            {
                var l = lignes[i];
                bool dessus = SousLaSouris(l.zone);
                if (dessus) { survol = i; choisie = l; }
                StyleRanch.Approcher(l.fond, dessus && l.refus == null ? StyleRanch.Survol : Color.white);
                StyleRanch.Grossir(l.zone, dessus && l.refus == null, GrossiBouton);
            }
            if (survol >= 0 && survol != survolAvant) SonsInterface.Sons.commun.survol.Jouer();
            survolAvant = survol;
            var souris = UnityEngine.InputSystem.Mouse.current;
            if (choisie == null || souris == null || !souris.leftButton.wasPressedThisFrame || Time.unscaledTime - apparition < 0.1f) return true;
            if (choisie.refus != null || !choisie.vehicule) { SonsInterface.Sons.commun.refus.Jouer(); return true; }
            SonsInterface.Sons.commun.clic.Jouer();
            ProprietesJoueur.GarerSurPlace(choisie.vehicule, place);
            Mains.Inventaire.Annoncer($"{choisie.nom} : ramené au magasin");
            return false;   // ramené : la fenêtre se ferme
        }

        void Apparaitre()
        {
            var ecran = Panneau.rect.size;
            if (ecran.x <= 0f || ecran.y <= 0f) return;
            float s = Mathf.Min(1f, ecran.x * PartEcran / L, ecran.y * PartEcran / Mathf.Max(1f, hauteur));
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime - apparition) / DureeApparition));
            cadre.localScale = Vector3.one * s * Mathf.Lerp(0.96f, 1f, t);
            groupe.alpha = t;
        }

        protected override void Fermer()
        {
            SonsInterface.Sons.pancartes.raccrochage.Jouer();
            base.Fermer();
        }

        static bool SousLaSouris(RectTransform rect)
        {
            var souris = UnityEngine.InputSystem.Mouse.current;
            if (souris == null || !rect || !rect.gameObject.activeInHierarchy) return false;
            var canvas = rect.GetComponentInParent<Canvas>();
            var racine = canvas ? canvas.rootCanvas : null;
            var cam = racine && racine.renderMode != RenderMode.ScreenSpaceOverlay ? racine.worldCamera : null;
            return RectTransformUtility.RectangleContainsScreenPoint(rect, souris.position.ReadValue(), cam);
        }

        static void Case(RectTransform r, float x, float y, float largeur, float hauteur)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(largeur, hauteur);
        }

        static TMP_Text Ecrire(Transform parent, string texte, int taille, Color couleur, TMP_FontAsset police, TextAlignmentOptions alignement)
        {
            var t = FabriqueUI.Texte(parent, "Texte", "", taille, TextAnchor.MiddleCenter, couleur);
            if (police) t.font = police;
            if (police == StyleRanch.Titre) t.fontStyle = FontStyles.Bold;
            t.alignment = alignement;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
            t.margin = Vector4.zero;
            t.text = string.IsNullOrEmpty(texte) ? "" : Langue.T(texte);
            return t;
        }
    }
}
