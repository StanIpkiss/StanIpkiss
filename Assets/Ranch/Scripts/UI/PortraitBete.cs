using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // La photo d'une bête pour le menu du boucher (2026-11-10, Benjamin : « le même principe que les chevaux ») : la VRAIE bête, en
    // entier, de trois quarts, prise à l'ouverture et détourée, posée sur un petit décor de pâturage (Decor, dessiné par code). Comme
    // PortraitCheval : le temps de la prise, ses rendus passent sur une couche à part, la seule que voit la caméra de la photo (le joueur
    // la voit toujours) ; la caméra filme quelques images puis s'éteint, la photo reste. Une photo par bête et par ouverture du menu
    // (gardée tant que le menu vit : repasser sur une bête déjà vue ne refait rien).
    public class PortraitBete
    {
        const int Couche = PortraitCheval.Couche;
        const int Largeur = 1280, Hauteur = 760;          // la prise, deux fois plus grande que la photo (contour adouci à la réduction)
        public const int LargeurPhoto = Largeur / 2, HauteurPhoto = Hauteur / 2;
        const float ChampDeVision = 24f;
        const int ImagesDePrise = 3;
        static readonly Color Fond = new Color(1f, 0f, 1f);
        const int ToleranceFond = 14;

        readonly RawImage image;
        readonly Dictionary<Transform, Texture2D> photos = new Dictionary<Transform, Texture2D>();
        readonly List<(GameObject objet, int couche)> rendus = new List<(GameObject, int)>();
        Camera filmeur, cameraJoueur;
        RenderTexture cible;
        Texture2D brute;
        int masqueJoueur, imagesRestantes;
        Transform enPrise, montree;
        // Vrai : le visage en gros plan, de face (le portrait du boucher dans l'en-tête), au lieu de la bête entière de trois quarts.
        public bool Visage;

        public PortraitBete(RawImage image) => this.image = image;

        // Une prise en cours (sa caméra filme) : une autre photo attend (elles partagent la couche de la prise).
        public bool EnPrise => imagesRestantes > 0;

        public void Montrer(Bovin bete, Camera joueur) => Montrer(bete ? bete.transform : null, joueur);

        public void Montrer(Transform bete, Camera joueur)
        {
            if (!bete) { image.enabled = false; return; }
            if (bete == montree && (image.enabled || enPrise == bete)) return;
            Cacher();
            montree = bete;
            if (photos.TryGetValue(bete, out var deja) && deja)
            {
                image.texture = deja;
                image.enabled = true;
                return;
            }
            image.enabled = false;
            enPrise = bete;
            var boite = new Bounds(bete.position, Vector3.zero);
            bool premier = true;
            foreach (var rendu in bete.GetComponentsInChildren<Renderer>())
            {
                if (!rendu.enabled || rendu is ParticleSystemRenderer) continue;
                rendus.Add((rendu.gameObject, rendu.gameObject.layer));
                rendu.gameObject.layer = Couche;
                if (premier) { boite = rendu.bounds; premier = false; }
                else boite.Encapsulate(rendu.bounds);
            }
            cameraJoueur = joueur;
            if (cameraJoueur)
            {
                masqueJoueur = cameraJoueur.cullingMask;
                cameraJoueur.cullingMask |= 1 << Couche;
            }
            if (!cible) cible = new RenderTexture(Largeur, Hauteur, 24, RenderTextureFormat.ARGB32) { name = "Photo de la bête" };
            if (!filmeur)
            {
                filmeur = new GameObject("Camera de la photo de la bete").AddComponent<Camera>();
                filmeur.clearFlags = CameraClearFlags.SolidColor;
                filmeur.backgroundColor = Fond;
                filmeur.allowHDR = false;
                filmeur.allowMSAA = false;
                filmeur.cullingMask = 1 << Couche;
                filmeur.fieldOfView = ChampDeVision;
                filmeur.nearClipPlane = 0.1f;
                filmeur.farClipPlane = 60f;
                filmeur.targetTexture = cible;
                filmeur.depth = -10f;
            }
            Transform t = bete;
            if (Visage)
            {
                // le visage, de face, un peu de trois quarts : le haut de la silhouette (tête et épaules)
                Vector3 tete = new Vector3(boite.center.x, boite.max.y - boite.size.y * 0.13f, boite.center.z);
                float r = Mathf.Max(0.15f, boite.size.y * 0.17f);
                Vector3 face = (t.forward * 0.94f + t.right * 0.34f).normalized;
                filmeur.transform.position = tete + face * (r / Mathf.Sin(ChampDeVision * 0.5f * Mathf.Deg2Rad));
                filmeur.transform.LookAt(tete);
                filmeur.gameObject.SetActive(true);
                imagesRestantes = ImagesDePrise;
                return;
            }
            // de trois quarts, côté gauche de la bête, un peu au-dessus : toute la bête dans le cadre
            Vector3 cote = (-t.right * 0.82f + t.forward * 0.57f).normalized;
            float rayon = Mathf.Max(0.5f, boite.extents.magnitude);
            float distance = rayon / Mathf.Sin(ChampDeVision * 0.5f * Mathf.Deg2Rad) * 0.82f;
            filmeur.transform.position = boite.center + cote * distance + Vector3.up * rayon * 0.25f;
            filmeur.transform.LookAt(boite.center + Vector3.down * rayon * 0.05f);
            filmeur.gameObject.SetActive(true);
            imagesRestantes = ImagesDePrise;
        }

        // Chaque image tant que le menu est ouvert : la prise faite, tout revient comme avant.
        public void Suivre()
        {
            if (imagesRestantes <= 0) return;
            if (!enPrise) { Cacher(); return; }
            if (--imagesRestantes > 0) return;
            if (!brute) brute = new Texture2D(Largeur, Hauteur, TextureFormat.RGBA32, false);
            var avant = RenderTexture.active;
            RenderTexture.active = cible;
            brute.ReadPixels(new Rect(0f, 0f, Largeur, Hauteur), 0, 0, false);
            RenderTexture.active = avant;
            var photo = new Texture2D(LargeurPhoto, HauteurPhoto, TextureFormat.RGBA32, false)
                { name = "Photo de " + enPrise.name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            photo.SetPixels32(Reduire(brute.GetPixels32()));
            photo.Apply();
            photos[enPrise] = photo;
            if (montree == enPrise)
            {
                image.texture = photo;
                image.enabled = true;
            }
            Cacher();
        }

        // Le fond (la couleur d'un coin) s'efface ; chaque pixel de la photo fait la moyenne de quatre pixels de la prise.
        static Color32[] Reduire(Color32[] pixels)
        {
            var sortie = new Color32[LargeurPhoto * HauteurPhoto];
            Color32 fond = pixels[0];
            for (int y = 0; y < HauteurPhoto; y++)
                for (int x = 0; x < LargeurPhoto; x++)
                {
                    int r = 0, v = 0, b = 0, restes = 0;
                    for (int dy = 0; dy < 2; dy++)
                        for (int dx = 0; dx < 2; dx++)
                        {
                            Color32 p = pixels[(y * 2 + dy) * Largeur + x * 2 + dx];
                            if (System.Math.Abs(p.r - fond.r) <= ToleranceFond && System.Math.Abs(p.g - fond.g) <= ToleranceFond && System.Math.Abs(p.b - fond.b) <= ToleranceFond) continue;
                            r += p.r; v += p.g; b += p.b; restes++;
                        }
                    sortie[y * LargeurPhoto + x] = restes > 0 ? new Color32((byte)(r / restes), (byte)(v / restes), (byte)(b / restes), (byte)(255 * restes / 4)) : default;
                }
            return sortie;
        }

        void Cacher()
        {
            foreach (var (objet, couche) in rendus)
                if (objet) objet.layer = couche;
            rendus.Clear();
            if (cameraJoueur) cameraJoueur.cullingMask = masqueJoueur;
            cameraJoueur = null;
            if (filmeur) filmeur.gameObject.SetActive(false);
            imagesRestantes = 0;
            enPrise = null;
        }

        // À la fermeture du menu : les couches remises, les photos oubliées (une bête vendue ou qui a grossi aura une nouvelle photo).
        public void Oublier()
        {
            Cacher();
            foreach (var p in photos.Values) if (p) Object.Destroy(p);
            photos.Clear();
            montree = null;
            if (image) image.enabled = false;   // déjà détruite avec le menu (Detruire depuis OnDestroy)
        }

        // Le menu détruit (changement de scène, fin du Play) : tout ce que la photo a créé est rendu (sinon la mémoire de la carte graphique reste prise).
        public void Detruire()
        {
            Oublier();
            if (filmeur)
            {
                filmeur.targetTexture = null;
                Object.Destroy(filmeur.gameObject);
            }
            filmeur = null;
            if (cible)
            {
                cible.Release();
                Object.Destroy(cible);
            }
            cible = null;
            if (brute) Object.Destroy(brute);
            brute = null;
        }

        // ───── le décor de la photo : un ciel, des collines, un pré (dessiné une fois) ─────

        static Texture2D decor;

        public static Texture2D Decor()
        {
            if (decor) return decor;
            const int l = 320, h = 190;
            var pixels = new Color32[l * h];
            Color ciel = new Color(0.76f, 0.87f, 0.96f), horizon = new Color(0.94f, 0.95f, 0.9f);
            // plus clair et plus vert (Benjamin, 2026-11-10)
            Color loin = new Color(0.66f, 0.75f, 0.7f), colline = new Color(0.55f, 0.72f, 0.4f), pre = new Color(0.58f, 0.76f, 0.38f), preBas = new Color(0.44f, 0.63f, 0.29f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < l; x++)
                {
                    float u = x / (float)l, v = y / (float)h;
                    Color c = Color.Lerp(horizon, ciel, Mathf.InverseLerp(0.5f, 1f, v));
                    float montagnes = 0.58f + 0.1f * Mathf.Sin(u * 7.1f + 1.3f) + 0.05f * Mathf.Sin(u * 17.3f);
                    if (v < montagnes) c = Color.Lerp(loin, horizon, 0.25f);
                    float collines = 0.44f + 0.05f * Mathf.Sin(u * 4.3f + 0.4f) + 0.02f * Mathf.Sin(u * 11.7f);
                    if (v < collines) c = colline;
                    if (v < 0.32f) c = Color.Lerp(preBas, pre, v / 0.32f);
                    pixels[y * l + x] = c;
                }
            decor = new Texture2D(l, h, TextureFormat.RGBA32, false) { name = "Décor de la photo", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            decor.SetPixels32(pixels);
            decor.Apply();
            return decor;
        }
    }
}
