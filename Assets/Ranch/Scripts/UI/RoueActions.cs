using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // La roue d'actions : ouverte par un appui long sur [E] sur ce qui propose plusieurs actions (IActionsRoue : le cheval). Une vraie roue circulaire : un anneau
    // découpé en parts égales, une part par action, séparées par un petit vide, chacune avec son image. Tant que [E] est tenu, la souris (sans curseur : la vue est
    // figée) pousse un point vers la part voulue, qui s'éclaire et dont le nom s'écrit au centre ; relâcher [E] la fait. Une action impossible est grisée (la raison
    // s'écrit au centre et s'affiche si on la choisit). Échap, ou relâcher sans rien choisir, referme sans rien faire. Elle se crée toute seule sur l'interface du jeu,
    // à sa première ouverture.
    public class RoueActions : MonoBehaviour
    {
        // Rayon extérieur de l'anneau, part du rayon que prend le trou central, jeu entre deux parts (degrés), taille d'une image, zone morte du point, vitesse du point.
        const float RayonExterieur = 230f, PartDuTrou = 0.46f, EspaceEntreParts = 3f, TailleImage = 84f, ZoneMorte = 35f, Sensibilite = 0.8f;
        const float RayonTrou = RayonExterieur * PartDuTrou;

        static readonly Color PartNormale = new Color(0.12f, 0.1f, 0.08f, 0.88f);
        static readonly Color PartChoisie = new Color(0.55f, 0.4f, 0.18f, 0.97f);
        static readonly Color PartGrise = new Color(0.22f, 0.22f, 0.22f, 0.6f);
        static readonly Color PartGriseChoisie = new Color(0.34f, 0.34f, 0.34f, 0.8f);

        static RoueActions instance;
        public static bool EstOuverte => instance && instance.ouverte;

        RectTransform racine, centre, point;
        TextMeshProUGUI libelle;
        readonly List<Image> parts = new List<Image>();
        readonly List<Image> icones = new List<Image>();
        readonly List<GameObject> objets = new List<GameObject>();
        readonly List<Vector2> directions = new List<Vector2>();
        List<ActionRoue> actions;
        Mains mains;
        InterfaceJeu interfaceJeu;
        Key touche;
        Vector2 curseur;
        int choisi = -1, frameOuverture;
        bool ouverte;

        // Ouvre la roue pour ces actions ; « touche » est celle qui est tenue (la roue se ferme quand on la relâche).
        public static void Ouvrir(Mains mains, List<ActionRoue> actions, Key touche)
        {
            if (actions == null || actions.Count == 0 || !mains) return;
            var roue = Obtenir();
            if (roue) roue.Demarrer(mains, actions, touche);
        }

        static RoueActions Obtenir()
        {
            if (instance) return instance;
            var interfaceJeu = FindAnyObjectByType<InterfaceJeu>();
            var canvas = interfaceJeu ? interfaceJeu.GetComponentInParent<Canvas>() : null;
            if (!canvas)
            {
                Debug.LogError("Ranch : pas d'interface de jeu (InterfaceJeu sur un Canvas) dans la scène : la roue d'actions ne peut pas s'ouvrir.");
                return null;
            }
            var racine = FabriqueUI.Rect("RoueActions", canvas.rootCanvas.transform);
            FabriqueUI.Etirer(racine);
            instance = racine.gameObject.AddComponent<RoueActions>();
            instance.racine = racine;
            instance.interfaceJeu = interfaceJeu;
            instance.Construire();
            racine.gameObject.SetActive(false);
            return instance;
        }

        void Construire()
        {
            // Un voile léger derrière, pour détacher la roue de la scène.
            var voile = FabriqueUI.Panneau(racine, "Voile", new Color(0f, 0f, 0f, 0.3f));
            FabriqueUI.Etirer(voile.rectTransform);
            centre = FabriqueUI.Rect("Centre", racine);
            FabriqueUI.Placer(centre, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // Le fond du trou central : un disque sombre où s'écrit le nom de l'action.
            var fond = FabriqueUI.Panneau(centre, "Fond", new Color(0.06f, 0.05f, 0.04f, 0.75f));
            fond.sprite = IconesRoue.Cercle();
            FabriqueUI.Placer(fond.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RayonTrou * 2f - 14f, RayonTrou * 2f - 14f));

            // Un seul texte (le nom, et sous lui la raison d'une action impossible) qui se réduit pour tenir dans le trou : rien ne se chevauche.
            libelle = FabriqueUI.Texte(centre, "Libelle", "", 30, TextAnchor.MiddleCenter, Color.white);
            libelle.enableAutoSizing = true;
            libelle.fontSizeMin = 13f;
            libelle.fontSizeMax = 30f;
            libelle.overflowMode = TextOverflowModes.Truncate;
            FabriqueUI.Placer(libelle.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RayonTrou * 2f - 44f, RayonTrou * 2f - 70f));

            // Le point que pousse la souris, dans le trou.
            var p = FabriqueUI.Panneau(centre, "Point", new Color(1f, 1f, 1f, 0.9f));
            p.sprite = IconesRoue.Cercle();
            point = p.rectTransform;
            FabriqueUI.Placer(point, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12f, 12f));
        }

        void Demarrer(Mains pourMains, List<ActionRoue> pourActions, Key pourTouche)
        {
            mains = pourMains;
            actions = pourActions;
            touche = pourTouche;
            curseur = Vector2.zero;
            choisi = -1;
            frameOuverture = Time.frameCount;

            foreach (var o in objets) Destroy(o);
            objets.Clear();
            parts.Clear();
            icones.Clear();
            directions.Clear();
            int n = actions.Count;
            // Deux parts : à gauche et à droite ; sinon la première en haut, puis dans le sens des aiguilles d'une montre.
            float depart = n == 2 ? 180f : 90f;
            float balayage = 360f / n;
            for (int i = 0; i < n; i++)
            {
                // Angle du milieu de la part (mathématique, depuis la droite) et angle de son début (dans le sens horaire depuis le haut).
                float milieu = depart - i * balayage;
                float debutHoraire = 90f - milieu - balayage / 2f + EspaceEntreParts / 2f;
                float angle = milieu * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                directions.Add(direction);

                // La part : l'anneau, rempli d'un seul secteur (Image « remplie » en rayon), tourné à sa place.
                var part = FabriqueUI.Panneau(centre, "Part " + actions[i].nom, PartNormale);
                part.sprite = IconesRoue.Anneau(PartDuTrou);
                part.type = Image.Type.Filled;
                part.fillMethod = Image.FillMethod.Radial360;
                part.fillOrigin = (int)Image.Origin360.Top;
                part.fillClockwise = true;
                part.fillAmount = (balayage - EspaceEntreParts) / 360f;
                FabriqueUI.Placer(part.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RayonExterieur * 2f, RayonExterieur * 2f));
                part.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -debutHoraire);
                part.rectTransform.SetAsFirstSibling();
                objets.Add(part.gameObject);
                parts.Add(part);

                // Son image, au milieu de la part.
                var icone = FabriqueUI.Panneau(centre, "Image " + actions[i].nom, Color.white);
                icone.sprite = actions[i].icone;
                icone.preserveAspect = true;
                FabriqueUI.Placer(icone.rectTransform, new Vector2(0.5f, 0.5f), direction * (RayonExterieur + RayonTrou) * 0.5f, new Vector2(TailleImage, TailleImage));
                objets.Add(icone.gameObject);
                icones.Add(icone);
                if (!actions[i].icone)
                {
                    icone.enabled = false;
                    var nom = FabriqueUI.Texte(icone.transform, "Nom", actions[i].nom, 20, TextAnchor.MiddleCenter, Color.white);
                    FabriqueUI.Etirer(nom.rectTransform, 0f);
                }
            }
            point.SetAsLastSibling();
            racine.gameObject.SetActive(true);
            racine.SetAsLastSibling();
            ouverte = true;
            mains.MiniJeuEnCours = true;
            mains.Joueur.RegardBloque = true;
            Rafraichir();
        }

        void Update()
        {
            if (!ouverte) return;
            var clavier = Keyboard.current;
            if (clavier == null || clavier.escapeKey.wasPressedThisFrame)
            {
                Fermer();
                return;
            }
            Rafraichir();
            // Relâcher la touche : on fait l'action choisie (une impossible dit pourquoi).
            if (Time.frameCount != frameOuverture && !clavier[touche].isPressed)
            {
                var action = choisi >= 0 && choisi < actions.Count ? actions[choisi] : null;
                Fermer();
                if (action == null) return;
                if (action.possible) action.agir?.Invoke();
                else if (interfaceJeu && !string.IsNullOrEmpty(action.raison)) interfaceJeu.AfficherMessage(action.raison);
            }
        }

        void Rafraichir()
        {
            var souris = Mouse.current;
            if (souris != null) curseur += souris.delta.ReadValue() * Sensibilite;
            // Le point reste dans le trou ; la part voulue est celle vers laquelle il pousse.
            float limite = RayonTrou - 12f;
            if (curseur.magnitude > limite) curseur = curseur.normalized * limite;
            point.anchoredPosition = curseur;

            choisi = -1;
            if (curseur.magnitude > ZoneMorte)
            {
                float meilleur = -2f;
                Vector2 vers = curseur.normalized;
                for (int i = 0; i < directions.Count; i++)
                {
                    float proche = Vector2.Dot(vers, directions[i]);
                    if (proche > meilleur)
                    {
                        meilleur = proche;
                        choisi = i;
                    }
                }
            }
            for (int i = 0; i < parts.Count; i++)
            {
                bool possible = actions[i].possible, vise = i == choisi;
                parts[i].color = possible ? (vise ? PartChoisie : PartNormale) : (vise ? PartGriseChoisie : PartGrise);
                icones[i].color = possible ? Color.white : new Color(0.5f, 0.5f, 0.5f, 0.5f);
                icones[i].rectTransform.localScale = Vector3.one * (vise ? 1.18f : 1f);
            }
            if (choisi >= 0)
            {
                var action = actions[choisi];
                libelle.text = action.possible || string.IsNullOrEmpty(action.raison) ? $"<b>{action.nom}</b>" : $"<b>{action.nom}</b>\n<size=70%>{action.raison}</size>";
                libelle.color = action.possible ? Color.white : new Color(0.75f, 0.75f, 0.75f);
            }
            else libelle.text = "";
            // Le reste de l'interface (invite au centre, consigne, fiche) se tait : la roue est seule à écrire.
            if (interfaceJeu)
            {
                interfaceJeu.AfficherInvite(null, false);
                interfaceJeu.AfficherConsigne(null);
                interfaceJeu.AfficherInspection(null);
            }
        }

        void Fermer()
        {
            ouverte = false;
            racine.gameObject.SetActive(false);
            if (mains)
            {
                mains.MiniJeuEnCours = false;
                if (mains.Joueur) mains.Joueur.RegardBloque = false;
            }
        }
    }

    // Les images de la roue qui n'existent pas en fichier : un disque, un anneau et une main (pour caresser), dessinés par code.
    public static class IconesRoue
    {
        static Sprite cercle, anneau, main;
        static float anneauPartDuTrou;

        public static Sprite Cercle()
        {
            if (cercle) return cercle;
            const int T = 128;
            var pixels = new Color32[T * T];
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(T / 2f, T / 2f)) - (T / 2f - 1f);
                    pixels[y * T + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
                }
            return cercle = Fabriquer(pixels, T);
        }

        // Un anneau : plein entre « partDuTrou » (du rayon extérieur) et le bord. Les parts de la roue en sont des secteurs.
        public static Sprite Anneau(float partDuTrou)
        {
            if (anneau && Mathf.Approximately(anneauPartDuTrou, partDuTrou)) return anneau;
            const int T = 256;
            var pixels = new Color32[T * T];
            float rext = T / 2f - 1f, rint = rext * partDuTrou;
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(T / 2f, T / 2f));
                    float alpha = Mathf.Clamp01(0.5f - (r - rext)) * Mathf.Clamp01(0.5f + (r - rint));
                    pixels[y * T + x] = new Color(1f, 1f, 1f, alpha);
                }
            anneauPartDuTrou = partDuTrou;
            return anneau = Fabriquer(pixels, T);
        }

        // Une main ouverte, vue de face (la paume, quatre doigts, le pouce), couleur peau avec un contour brun.
        public static Sprite Main()
        {
            if (main) return main;
            const int T = 128;
            var pixels = new Color32[T * T];
            var peau = new Color(0.96f, 0.8f, 0.64f);
            var contour = new Color(0.42f, 0.26f, 0.15f);
            float[] doigtsX = { 41.5f, 54f, 66.5f, 79f };
            float[] doigtsHaut = { 100f, 110f, 106f, 94f };
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = DistBoite(p, new Vector2(60f, 44f), new Vector2(24f, 20f), 10f);
                    for (int i = 0; i < 4; i++)
                        d = Mathf.Min(d, DistCapsule(p, new Vector2(doigtsX[i], 56f), new Vector2(doigtsX[i], doigtsHaut[i]), 5.6f));
                    d = Mathf.Min(d, DistCapsule(p, new Vector2(38f, 38f), new Vector2(18f, 62f), 7.5f));
                    var couleur = d > -3.2f ? contour : peau;
                    couleur.a = Mathf.Clamp01(0.5f - d);
                    pixels[y * T + x] = couleur;
                }
            return main = Fabriquer(pixels, T);
        }

        static Sprite Fabriquer(Color32[] pixels, int taille)
        {
            var texture = new Texture2D(taille, taille, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, taille, taille), new Vector2(0.5f, 0.5f), 100f);
        }

        static float DistBoite(Vector2 p, Vector2 centre, Vector2 demi, float arrondi)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x - centre.x), Mathf.Abs(p.y - centre.y)) - (demi - Vector2.one * arrondi);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - arrondi;
        }

        static float DistCapsule(Vector2 p, Vector2 a, Vector2 b, float rayon)
        {
            Vector2 ab = b - a, ap = p - a;
            float t = Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude);
            return (ap - ab * t).magnitude - rayon;
        }
    }
}
