using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // LA SIGNATURE D'UN CONTRAT (2026-11-29, Benjamin, l'achat d'un commerce : « A et B » : le joueur trace lui-même sa signature, puis une
    // courte scène). Une feuille de contrat devant lui (style des fiches : papier, Merriweather + Source Sans 3) ; il trace sa signature à
    // la souris sur la ligne « Signature » (bouton gauche maintenu) ; « Effacer » : il recommence ; « Valider » (allumé quand il y a assez
    // d'encre) : la signature est faite ; Échap ou [E] : il renonce (rien n'est acheté). Aucun texte d'aide : la ligne et les boutons suffisent.
    public class SignatureContrat : MonoBehaviour
    {
        const int Largeur = 640, Hauteur = 170;          // la zone d'encre (pixels de sa texture)
        const float EncreMin = 260f;                     // longueur tracée (pixels de la zone) pour que ça compte
        static readonly Color Encre = new Color(0.08f, 0.12f, 0.32f, 1f);
        static readonly Color Papier = new Color(0.97f, 0.94f, 0.86f);
        static readonly Color Brun = new Color(0.28f, 0.2f, 0.13f);

        static SignatureContrat ouverte;
        public static bool Ouverte => ouverte;

        Mains mains;
        System.Action signe, abandonne;
        RectTransform zone;
        Texture2D encre;
        Color32[] pixels;
        bool sale, finie;
        Vector2? dernier;
        float longueur, finA;
        int frameOuverture;

        public static void Ouvrir(Mains mains, string commerce, int prix, System.Action signe, System.Action abandonne)
        {
            if (ouverte) Destroy(ouverte.gameObject);
            var objet = new GameObject("Signature du contrat");
            var s = objet.AddComponent<SignatureContrat>();
            s.mains = mains;
            s.signe = signe;
            s.abandonne = abandonne;
            s.Construire(commerce, prix);
            ouverte = s;
        }

        void Construire(string commerce, int prix)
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

            var voile = FabriqueUI.Panneau(transform, "Voile", new Color(0.08f, 0.05f, 0.03f, 0.55f));
            FabriqueUI.Etirer(voile.rectTransform);

            const float lf = 820f, hf = 900f;
            var feuille = StyleRanch.Surface(transform, "Contrat", StyleRanch.Feuille(lf, hf, 6f, Papier));
            FabriqueUI.Placer(feuille.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(lf, hf));
            var f = feuille.rectTransform;

            Ecrire(f, "Titre", Langue.T("Acte de vente"), 46, StyleRanch.Titre, new Vector2(0f, 360f), new Vector2(lf - 120f, 70f));
            Ecrire(f, "Agence", Langue.T("Agence des Fox · Beckwood"), 22, StyleRanch.Moyenne, new Vector2(0f, 305f), new Vector2(lf - 120f, 36f));
            string corps = string.Format(Langue.T("Le commerce « {0} » est vendu, avec ses murs, son fonds et sa caisse, au prix de {1} $."), Langue.T(commerce), Dette.Montant(prix))
                           + "\n\n" + Langue.T("L'acheteur en devient le seul propriétaire à la signature de cet acte.");
            var texte = Ecrire(f, "Corps", corps, 27, StyleRanch.Courante, new Vector2(0f, 120f), new Vector2(lf - 140f, 280f));
            texte.alignment = TextAlignmentOptions.TopLeft;

            // la ligne de signature et la zone d'encre au-dessus
            Ecrire(f, "Signature", Langue.T("Signature"), 22, StyleRanch.Grasse, new Vector2(-lf / 2f + 140f, -330f), new Vector2(200f, 32f)).alignment = TextAlignmentOptions.Left;
            var ligne = FabriqueUI.Panneau(f, "Ligne", Brun);
            FabriqueUI.Placer(ligne.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -305f), new Vector2(Largeur, 2.5f));

            // (2026-11-29, Benjamin : « une petite case où on fait la signature : on n'arrive pas à voir où signer ») : la case, un fond un
            // peu plus foncé que le papier, bordée de brun, juste sous l'encre
            var centreCase = new Vector2(0f, -305f + Hauteur / 2f - 12f);
            var bord = FabriqueUI.Panneau(f, "Case (bord)", Brun);
            FabriqueUI.Placer(bord.rectTransform, new Vector2(0.5f, 0.5f), centreCase, new Vector2(Largeur + 8f, Hauteur + 8f));
            var fond = FabriqueUI.Panneau(f, "Case", new Color(0.93f, 0.89f, 0.79f));
            FabriqueUI.Placer(fond.rectTransform, new Vector2(0.5f, 0.5f), centreCase, new Vector2(Largeur, Hauteur));
            ligne.transform.SetAsLastSibling();   // la ligne par-dessus le fond de la case

            encre = new Texture2D(Largeur, Hauteur, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            pixels = new Color32[Largeur * Hauteur];
            encre.SetPixels32(pixels);
            encre.Apply();
            var image = new GameObject("Encre", typeof(RectTransform), typeof(RawImage));
            image.transform.SetParent(f, false);
            zone = (RectTransform)image.transform;
            FabriqueUI.Placer(zone, new Vector2(0.5f, 0.5f), new Vector2(0f, -305f + Hauteur / 2f - 12f), new Vector2(Largeur, Hauteur));
            var raw = image.GetComponent<RawImage>();
            raw.texture = encre;
            raw.raycastTarget = false;

            // (2026-11-29, Benjamin : « on peut annuler la signature et recommencer ; une fois fini, on valide ») : Effacer et Valider
            effacer = Bouton(f, "Effacer", Langue.T("Effacer"), new Color(0.45f, 0.33f, 0.22f), new Vector2(-170f, -395f));
            effacer.onClick.AddListener(Effacer);
            valider = Bouton(f, "Valider", Langue.T("Valider"), new Color(0.26f, 0.42f, 0.2f), new Vector2(170f, -395f));
            valider.onClick.AddListener(Valider);
            valider.interactable = false;
            FabriqueUI.AssurerClics(canvas);

            mains.MiniJeuEnCours = true;
            mains.MenuOuvert = true;
            mains.Joueur.RegardBloque = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            InterfaceJeu.Masquer(true);
            SonsInterface.Ouverture();
        }

        Button effacer, valider;

        static Button Bouton(RectTransform parent, string nom, string libelle, Color couleur, Vector2 position)
        {
            var b = FabriqueUI.Bouton(parent, nom, libelle, 26, couleur);
            FabriqueUI.Placer((RectTransform)b.transform, new Vector2(0.5f, 0.5f), position, new Vector2(260f, 62f));
            var texte = b.GetComponentInChildren<TextMeshProUGUI>();
            if (texte && StyleRanch.Grasse) texte.font = StyleRanch.Grasse;
            var couleurs = b.colors;
            couleurs.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.45f);
            b.colors = couleurs;
            SonsInterface.Brancher(b);   // survol, clic, refus quand il est grisé
            return b;
        }

        // Tout l'encre partie : on recommence.
        void Effacer()
        {
            if (finie) return;
            System.Array.Clear(pixels, 0, pixels.Length);
            longueur = 0f;
            dernier = null;
            sale = true;
            if (valider) valider.interactable = false;
        }

        void Valider()
        {
            if (finie || longueur < EncreMin) return;
            finie = true;
            finA = Time.unscaledTime + 0.4f;
            if (effacer) effacer.interactable = false;
            if (valider) valider.interactable = false;
        }

        static TextMeshProUGUI Ecrire(RectTransform parent, string nom, string contenu, int taille, TMP_FontAsset police, Vector2 position, Vector2 dimension)
        {
            var t = FabriqueUI.Texte(parent, nom, contenu, taille, TextAnchor.MiddleCenter, Brun);
            if (police) t.font = police;
            FabriqueUI.Placer(t.rectTransform, new Vector2(0.5f, 0.5f), position, dimension);
            return t;
        }

        void Update()
        {
            var souris = Mouse.current;
            var clavier = Keyboard.current;
            if (finie)
            {
                if (Time.unscaledTime >= finA) Terminer(true);
                return;
            }
            if (clavier != null && Time.frameCount != frameOuverture && (clavier.escapeKey.wasPressedThisFrame || clavier.eKey.wasPressedThisFrame))
            {
                Terminer(false);
                return;
            }
            if (souris == null) return;
            Vector2 ecran = souris.position.ReadValue();
            bool dedans = RectTransformUtility.ScreenPointToLocalPointInRectangle(zone, ecran, null, out var local);
            // dans la texture : (0,0) en bas à gauche
            Vector2 p = new Vector2(local.x / zone.rect.width * Largeur + Largeur / 2f, local.y / zone.rect.height * Hauteur + Hauteur / 2f);
            if (souris.leftButton.isPressed && dedans && p.x >= 0 && p.y >= 0 && p.x < Largeur && p.y < Hauteur)
            {
                if (dernier.HasValue)
                {
                    float d = Vector2.Distance(dernier.Value, p);
                    longueur += d;
                    int pas = Mathf.Max(1, Mathf.CeilToInt(d / 1.5f));
                    for (int i = 1; i <= pas; i++) Point(Vector2.Lerp(dernier.Value, p, i / (float)pas));
                }
                else Point(p);
                dernier = p;
            }
            else dernier = null;
            // assez d'encre : « Valider » s'allume (c'est le joueur qui décide que c'est fini)
            if (valider && !valider.interactable && longueur >= EncreMin) valider.interactable = true;
            if (sale)
            {
                encre.SetPixels32(pixels);
                encre.Apply();
                sale = false;
            }
        }

        // Une goutte d'encre (un disque de 2,2 px de rayon, bords adoucis).
        void Point(Vector2 c)
        {
            const float r = 2.2f;
            int x0 = Mathf.FloorToInt(c.x - r - 1), x1 = Mathf.CeilToInt(c.x + r + 1);
            int y0 = Mathf.FloorToInt(c.y - r - 1), y1 = Mathf.CeilToInt(c.y + r + 1);
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(Hauteur - 1, y1); y++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(Largeur - 1, x1); x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                    float a = Mathf.Clamp01(r + 0.5f - d);
                    if (a <= 0f) continue;
                    int i = x + y * Largeur;
                    byte alpha = (byte)Mathf.Max(pixels[i].a, Mathf.RoundToInt(a * 255f));
                    pixels[i] = new Color32((byte)(Encre.r * 255), (byte)(Encre.g * 255), (byte)(Encre.b * 255), alpha);
                }
            sale = true;
        }

        void Terminer(bool ok)
        {
            if (ouverte == this) ouverte = null;
            if (mains)
            {
                mains.MiniJeuEnCours = false;
                mains.MenuOuvert = false;
                mains.Joueur.RegardBloque = false;
            }
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            InterfaceJeu.Masquer(false);
            if (!ok) SonsInterface.Fermeture();
            var fait = ok ? signe : abandonne;
            Destroy(gameObject);
            if (encre) Destroy(encre);
            fait?.Invoke();
        }
    }
}
