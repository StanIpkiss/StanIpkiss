using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // « QUE DEVIENT CE LOCAL ? » (2026-11-29, Benjamin : choix B, « commence par la liste : un garage, etc., on choisit ») : la fenêtre du
    // choix d'un local vide acheté (CommerceAVendre.localVide). Une carte par type (ReglagesRanch.typesCommerce) : son nom, ce que coûte
    // l'installation, ce qu'il rapporte par semaine, son avantage. On clique une carte (elle se marque), puis « Ouvrir » (grisé s'il n'a
    // pas de quoi payer l'installation) ; Échap ou [E] : il ferme sans rien choisir. Sons : survol, clic, refus, ouverture, fermeture.
    // Plus tard : la même chose depuis l'appli « Commerces » du PC.
    public class ChoixAmenagement : MonoBehaviour
    {
        static readonly Color Papier = new Color(0.97f, 0.94f, 0.86f);
        static readonly Color Brun = new Color(0.28f, 0.2f, 0.13f);
        static readonly Color Carte = new Color(0.93f, 0.89f, 0.79f);
        static readonly Color CarteChoisie = new Color(0.84f, 0.9f, 0.72f);

        static ChoixAmenagement ouvert;
        public static bool Ouvert => ouvert;

        Mains mains;
        CommerceAVendre commerce;
        readonly List<(Image fond, TypeCommerce type)> cartes = new List<(Image, TypeCommerce)>();
        TypeCommerce choisi;
        Button ouvrir;
        TextMeshProUGUI texteOuvrir;
        int frameOuverture;

        public static void Ouvrir(Mains mains, CommerceAVendre commerce)
        {
            if (ouvert) Destroy(ouvert.gameObject);
            var objet = new GameObject("Choix : que devient ce local ?");
            var c = objet.AddComponent<ChoixAmenagement>();
            c.mains = mains;
            c.commerce = commerce;
            c.Construire();
            ouvert = c;
            commerce.Noter("choix de ce que devient le local : ouvert");
        }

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

            var voile = FabriqueUI.Panneau(transform, "Voile", new Color(0.08f, 0.05f, 0.03f, 0.55f));
            FabriqueUI.Etirer(voile.rectTransform);

            var types = ReglagesRanch.Charges ? ReglagesRanch.Charges.typesCommerce : new TypeCommerce[0];
            int n = Mathf.Max(1, types.Length);
            const float lc = 330f, hc = 330f, ecart = 26f;
            float lf = Mathf.Max(820f, n * lc + (n - 1) * ecart + 120f), hf = 640f;
            var feuille = StyleRanch.Surface(transform, "Feuille", StyleRanch.Feuille(lf, hf, 6f, Papier));
            FabriqueUI.Placer(feuille.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(lf, hf));
            var f = feuille.rectTransform;

            Ecrire(f, "Titre", Langue.T("Que devient ce local ?"), 44, StyleRanch.Titre, new Vector2(0f, 255f), new Vector2(lf - 100f, 64f));
            Ecrire(f, "Nom", Langue.T(commerce.nomCommerce), 24, StyleRanch.Moyenne, new Vector2(0f, 205f), new Vector2(lf - 100f, 34f));

            float x0 = -(n - 1) * (lc + ecart) / 2f;
            for (int i = 0; i < types.Length; i++)
            {
                var t = types[i];
                if (t == null) continue;
                var zone = FabriqueUI.Bouton(f, t.nom, "", 1, Carte);
                var rect = (RectTransform)zone.transform;
                FabriqueUI.Placer(rect, new Vector2(0.5f, 0.5f), new Vector2(x0 + i * (lc + ecart), 10f), new Vector2(lc, hc));
                var fond = zone.GetComponent<Image>();
                var lignes = $"<size=34><b>{Langue.T(t.nom)}</b></size>\n\n"
                             + (Achat ? string.Format(Langue.T("Prix : {0} $"), Dette.Montant(commerce.PrixDe(t, mains)))
                                      : string.Format(Langue.T("Installation : {0} $"), Dette.Montant(t.coutInstallation))) + "\n"
                             + string.Format(Langue.T("Rapporte : {0} $ par semaine"), Dette.Montant(t.recetteParSemaine)) + "\n\n"
                             + $"<i>{Langue.T(t.avantage)}</i>";
                var texte = zone.GetComponentInChildren<TextMeshProUGUI>();
                texte.text = lignes;
                texte.fontSize = 24;
                texte.color = Brun;
                if (StyleRanch.Courante) texte.font = StyleRanch.Courante;
                texte.enableWordWrapping = true;
                texte.margin = new Vector4(18f, 18f, 18f, 18f);
                SonsInterface.Brancher(zone);
                var type = t;
                zone.onClick.AddListener(() => Choisir(type));
                cartes.Add((fond, t));
            }

            ouvrir = FabriqueUI.Bouton(f, "Ouvrir", Langue.T(Achat ? "Acheter" : "Ouvrir"), 28, new Color(0.26f, 0.42f, 0.2f));
            FabriqueUI.Placer((RectTransform)ouvrir.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -245f), new Vector2(360f, 66f));
            texteOuvrir = ouvrir.GetComponentInChildren<TextMeshProUGUI>();
            if (texteOuvrir && StyleRanch.Grasse) texteOuvrir.font = StyleRanch.Grasse;
            var couleurs = ouvrir.colors;
            couleurs.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.45f);
            ouvrir.colors = couleurs;
            SonsInterface.Brancher(ouvrir, false);
            ouvrir.onClick.AddListener(Valider);
            ouvrir.interactable = false;

            mains.MiniJeuEnCours = true;
            mains.MenuOuvert = true;
            mains.Joueur.RegardBloque = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            InterfaceJeu.Masquer(true);
            SonsInterface.Ouverture();
        }

        static TextMeshProUGUI Ecrire(RectTransform parent, string nom, string contenu, int taille, TMP_FontAsset police, Vector2 position, Vector2 dimension)
        {
            var t = FabriqueUI.Texte(parent, nom, contenu, taille, TextAnchor.MiddleCenter, Brun);
            if (police) t.font = police;
            FabriqueUI.Placer(t.rectTransform, new Vector2(0.5f, 0.5f), position, dimension);
            return t;
        }

        void Choisir(TypeCommerce t)
        {
            choisi = t;
            foreach (var (fond, type) in cartes) if (fond) fond.color = type == t ? CarteChoisie : Carte;
            Rafraichir();
        }

        // (2026-12-01) LE CHOIX À L'ACHAT : ouvert par l'agent des Fox quand on prend un local vide (« Je le prends ») : chaque choix a UN
        // seul prix (le local compris) ; « Acheter : … $ » → la signature. Sinon (un local acheté sans choix, partie d'avant) : l'aménagement.
        bool Achat => commerce && !commerce.Achete;
        bool Possible(TypeCommerce t) => t != null && (Achat ? commerce.PeutAcheter(t, mains) : commerce.PeutAmenager(t));

        void Rafraichir()
        {
            if (!ouvrir) return;
            ouvrir.interactable = Possible(choisi);
            if (texteOuvrir)
                texteOuvrir.text = choisi == null ? Langue.T(Achat ? "Acheter" : "Ouvrir")
                    : Achat ? string.Format(Langue.T("Acheter : {0} $"), Dette.Montant(commerce.PrixDe(choisi, mains)))
                            : string.Format(Langue.T("Ouvrir : {0} $"), Dette.Montant(choisi.coutInstallation));
        }

        void Valider()
        {
            if (!Possible(choisi)) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            var t = choisi;
            bool achat = Achat;
            Fermer(false);
            if (achat) commerce.LancerAchat(mains, t);
            else commerce.Amenager(t, mains);
        }

        void Update()
        {
            var clavier = Keyboard.current;
            if (clavier != null && Time.frameCount != frameOuverture && (clavier.escapeKey.wasPressedThisFrame || clavier.eKey.wasPressedThisFrame))
            {
                commerce.Noter("choix fermé sans rien choisir");
                Fermer(true);
                return;
            }
            Rafraichir();   // l'argent peut changer (bouton d'essai)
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
