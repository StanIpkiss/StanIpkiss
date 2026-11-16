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

        // Le panneau d'état (une action avec des jauges, survolée) : à droite de la roue ; largeur d'une colonne (une jauge), marges, hauteur, diamètre et épaisseur d'un anneau.
        const float EcartPanneau = 28f, LargeurColonne = 112f, MargePanneau = 22f, HautPanneau = 192f, TailleAnneau = 88f, PartDuTrouJauge = 0.84f;

        static readonly Color FondPanneau = new Color(0.09f, 0.08f, 0.07f, 0.94f);
        static readonly Color BordPanneau = new Color(0.62f, 0.5f, 0.32f, 0.55f);
        static readonly Color Filet = new Color(1f, 1f, 1f, 0.1f);
        static readonly Color Creme = new Color(0.93f, 0.88f, 0.78f);

        static RoueActions instance;
        public static bool EstOuverte => instance && instance.ouverte;

        RectTransform racine, centre, point, panneau;
        TextMeshProUGUI libelle, titrePanneau;
        ActionRoue actionPanneau;
        readonly List<(JaugeRoue jauge, Image anneau, TextMeshProUGUI pourcent)> jaugesPanneau = new List<(JaugeRoue, Image, TextMeshProUGUI)>();
        readonly List<GameObject> objetsPanneau = new List<GameObject>();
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

            // Le panneau d'état : un cadre arrondi au bord doré, le titre, un filet ; ses jauges sont posées à chaque nouvelle action survolée (ConstruirePanneau).
            var bord = FabriqueUI.Panneau(centre, "Etat", BordPanneau);
            bord.sprite = IconesRoue.Arrondi();
            bord.type = Image.Type.Sliced;
            panneau = bord.rectTransform;
            panneau.anchorMin = panneau.anchorMax = new Vector2(0.5f, 0.5f);
            panneau.pivot = new Vector2(0f, 0.5f);
            panneau.anchoredPosition = new Vector2(RayonExterieur + EcartPanneau, 0f);
            var fondPanneau = FabriqueUI.Panneau(panneau, "Fond", FondPanneau);
            fondPanneau.sprite = IconesRoue.Arrondi();
            fondPanneau.type = Image.Type.Sliced;
            FabriqueUI.Etirer(fondPanneau.rectTransform, 1.5f);

            titrePanneau = FabriqueUI.Texte(panneau, "Titre", "", 28, TextAnchor.MiddleLeft, Color.white);
            titrePanneau.fontStyle = FontStyles.Bold;
            titrePanneau.textWrappingMode = TextWrappingModes.NoWrap;
            titrePanneau.overflowMode = TextOverflowModes.Ellipsis;
            var rectTitre = titrePanneau.rectTransform;
            rectTitre.anchorMin = new Vector2(0f, 1f);
            rectTitre.anchorMax = new Vector2(1f, 1f);
            rectTitre.pivot = new Vector2(0.5f, 1f);
            rectTitre.anchoredPosition = new Vector2(0f, -16f);
            rectTitre.sizeDelta = new Vector2(-2f * MargePanneau, 40f);

            var filet = FabriqueUI.Panneau(panneau, "Filet", new Color(BordPanneau.r, BordPanneau.g, BordPanneau.b, 0.4f)).rectTransform;
            filet.anchorMin = new Vector2(0f, 1f);
            filet.anchorMax = new Vector2(1f, 1f);
            filet.pivot = new Vector2(0.5f, 1f);
            filet.anchoredPosition = new Vector2(0f, -66f);
            filet.sizeDelta = new Vector2(-2f * MargePanneau, 1.5f);
            panneau.gameObject.SetActive(false);
        }

        // Les jauges de cette action, côte à côte : pour chacune un anneau (le fond, puis la part remplie), son image et son pourcentage au centre (pas de nom : l'image
        // suffit, demande de Benjamin) ; un filet vertical entre deux jauges.
        void ConstruirePanneau(ActionRoue action)
        {
            actionPanneau = action;
            foreach (var o in objetsPanneau) Destroy(o);
            objetsPanneau.Clear();
            jaugesPanneau.Clear();
            int n = action.jauges.Count;
            panneau.sizeDelta = new Vector2(2f * MargePanneau + n * LargeurColonne, HautPanneau);
            titrePanneau.text = Langue.T(action.titre);

            // Hauteur du centre des anneaux, depuis le bas du panneau.
            const float CentreAnneau = 64f;
            for (int i = 0; i < n; i++)
            {
                var jauge = action.jauges[i];
                float x = MargePanneau + (i + 0.5f) * LargeurColonne;

                var fond = FabriqueUI.Panneau(panneau, "Fond " + jauge.nom, new Color(1f, 1f, 1f, 0.1f));
                fond.sprite = IconesRoue.Anneau(PartDuTrouJauge);
                PlacerDansPanneau(fond.rectTransform, new Vector2(x, CentreAnneau), new Vector2(TailleAnneau, TailleAnneau));

                var anneau = FabriqueUI.Panneau(panneau, "Anneau " + jauge.nom, Color.white);
                anneau.sprite = IconesRoue.Anneau(PartDuTrouJauge);
                anneau.type = Image.Type.Filled;
                anneau.fillMethod = Image.FillMethod.Radial360;
                anneau.fillOrigin = (int)Image.Origin360.Top;
                anneau.fillClockwise = true;
                PlacerDansPanneau(anneau.rectTransform, new Vector2(x, CentreAnneau), new Vector2(TailleAnneau, TailleAnneau));

                var icone = FabriqueUI.Panneau(panneau, "Image " + jauge.nom, Creme);
                icone.sprite = jauge.icone;
                icone.preserveAspect = true;
                icone.enabled = jauge.icone;
                PlacerDansPanneau(icone.rectTransform, new Vector2(x, CentreAnneau + 13f), new Vector2(30f, 30f));

                var pourcent = FabriqueUI.Texte(panneau, "Pourcent " + jauge.nom, "", 17, TextAnchor.MiddleCenter, Color.white);
                pourcent.fontStyle = FontStyles.Bold;
                PlacerDansPanneau(pourcent.rectTransform, new Vector2(x, CentreAnneau - 15f), new Vector2(64f, 24f));

                objetsPanneau.Add(fond.gameObject);
                objetsPanneau.Add(anneau.gameObject);
                objetsPanneau.Add(icone.gameObject);
                objetsPanneau.Add(pourcent.gameObject);
                jaugesPanneau.Add((jauge, anneau, pourcent));

                if (i == 0) continue;
                var separation = FabriqueUI.Panneau(panneau, "Separation", Filet);
                PlacerDansPanneau(separation.rectTransform, new Vector2(MargePanneau + i * LargeurColonne, (CentreAnneau + TailleAnneau / 2f + 18f) / 2f), new Vector2(1.5f, CentreAnneau + TailleAnneau / 2f - 18f));
                objetsPanneau.Add(separation.gameObject);
            }
        }

        // Centré en « position » (depuis le coin bas gauche du panneau).
        static void PlacerDansPanneau(RectTransform rect, Vector2 position, Vector2 taille)
        {
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = taille;
        }

        // Les jauges suivent l'état en direct (le cheval boit pendant qu'on regarde). Mêmes couleurs que les fiches : rouge ≤ 20, orange ≤ seuil, vert au-dessus.
        void RafraichirPanneau()
        {
            foreach (var (jauge, anneau, pourcent) in jaugesPanneau)
            {
                float valeur = Mathf.Clamp(jauge.valeur != null ? jauge.valeur() : 0f, 0f, 100f);
                anneau.fillAmount = valeur / 100f;
                anneau.color = CouleursTexte.Vers(valeur <= 20f ? CouleursTexte.Danger : valeur <= jauge.seuil ? CouleursTexte.Attention : CouleursTexte.Ok);
                pourcent.text = $"{valeur:0} %";
            }
        }

        void Demarrer(Mains pourMains, List<ActionRoue> pourActions, Key pourTouche)
        {
            mains = pourMains;
            actions = pourActions;
            touche = pourTouche;
            curseur = Vector2.zero;
            choisi = -1;
            frameOuverture = Time.frameCount;
            actionPanneau = null;
            panneau.gameObject.SetActive(false);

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
                libelle.text = Langue.T(action.possible || string.IsNullOrEmpty(action.raison) ? $"<b>{action.nom}</b>" : $"<b>{action.nom}</b>\n<size=70%>{action.raison}</size>");
                libelle.color = action.possible ? Color.white : new Color(0.75f, 0.75f, 0.75f);
            }
            else libelle.text = "";

            // Une action d'état survolée : son panneau de jauges, à droite de la roue.
            var etat = choisi >= 0 && actions[choisi].jauges != null && actions[choisi].jauges.Count > 0 ? actions[choisi] : null;
            panneau.gameObject.SetActive(etat != null);
            if (etat != null)
            {
                if (etat != actionPanneau) ConstruirePanneau(etat);
                RafraichirPanneau();
            }
            // Le reste de l'interface (invite au centre, consigne, fiche) se tait : la roue est seule à écrire.
            if (interfaceJeu)
            {
                interfaceJeu.AfficherInvite(null, false);
                interfaceJeu.AfficherConsigne(null);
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

    // Les images de la roue qui n'existent pas en fichier, dessinées par code : un disque, des anneaux, un cadre arrondi, une main (pour caresser), des barres (l'état)
    // et les images des jauges (goutte, assiette et couverts, croix, étincelles).
    public static class IconesRoue
    {
        static Sprite cercle, main, arrondi, barres, goutte, assiette, croix, etincelles, eclair;
        static readonly Dictionary<int, Sprite> anneaux = new Dictionary<int, Sprite>();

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
            int cle = Mathf.RoundToInt(partDuTrou * 1000f);
            if (anneaux.TryGetValue(cle, out var dejaFait) && dejaFait) return dejaFait;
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
            return anneaux[cle] = Fabriquer(pixels, T);
        }

        // Un rectangle aux coins arrondis, à étirer (Image « Sliced ») : le cadre du panneau d'état.
        public static Sprite Arrondi()
        {
            if (arrondi) return arrondi;
            const int T = 48;
            const float Rayon = 12f;
            var pixels = new Color32[T * T];
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float d = DistBoite(new Vector2(x + 0.5f, y + 0.5f), new Vector2(T / 2f, T / 2f), new Vector2(T / 2f - 0.5f, T / 2f - 0.5f), Rayon);
                    pixels[y * T + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
                }
            return arrondi = Fabriquer(pixels, T, new Vector4(Rayon + 2f, Rayon + 2f, Rayon + 2f, Rayon + 2f));
        }

        // L'état : quatre barres de plus en plus hautes, crème.
        public static Sprite Barres()
        {
            if (barres) return barres;
            return barres = Dessiner(new Color(0.93f, 0.88f, 0.78f), p =>
            {
                for (int i = 0; i < 4; i++)
                {
                    float haut = 34f + i * 22f;
                    if (DistBoite(p, new Vector2(25f + i * 26f, 18f + haut / 2f), new Vector2(9f, haut / 2f), 3f) <= 0f) return true;
                }
                return false;
            });
        }

        // La soif : une goutte, la pointe en haut (un disque et le cône tangent qui monte jusqu'à la pointe).
        public static Sprite Goutte()
        {
            if (goutte) return goutte;
            const float Cx = 64f, Cy = 50f, R = 32f, Pointe = 118f;
            float d = Pointe - Cy, pente = R / Mathf.Sqrt(d * d - R * R), basCone = Cy + R * R / d;
            return goutte = Dessiner(Color.white, p =>
                (p - new Vector2(Cx, Cy)).sqrMagnitude <= R * R
                || (p.y >= basCone && p.y <= Pointe && Mathf.Abs(p.x - Cx) <= (Pointe - p.y) * pente));
        }

        // La faim : une assiette vue de dessus (le bord, un creux, le fond), une fourchette à gauche et un couteau à droite. Traits épais : l'image est petite à l'écran.
        public static Sprite Assiette()
        {
            if (assiette) return assiette;
            return assiette = Dessiner(Color.white, p =>
            {
                float r = Vector2.Distance(p, new Vector2(66f, 64f));
                if ((r >= 26f && r <= 36f) || r <= 18f) return true;
                // La fourchette : le manche, la base, deux dents.
                if (DistCapsule(p, new Vector2(15f, 12f), new Vector2(15f, 74f), 5f) <= 0f) return true;
                if (DistBoite(p, new Vector2(15f, 80f), new Vector2(11f, 7f), 4f) <= 0f) return true;
                if (DistCapsule(p, new Vector2(8f, 82f), new Vector2(8f, 114f), 3.5f) <= 0f || DistCapsule(p, new Vector2(22f, 82f), new Vector2(22f, 114f), 3.5f) <= 0f) return true;
                // Le couteau : le manche, la lame arrondie au bout, plus large d'un côté.
                if (DistCapsule(p, new Vector2(115f, 12f), new Vector2(115f, 62f), 5f) <= 0f) return true;
                return DistBoite(p, new Vector2(117f, 88f), new Vector2(7f, 28f), 6f) <= 0f;
            });
        }

        // La santé : une croix aux bouts arrondis.
        public static Sprite Croix()
        {
            if (croix) return croix;
            var c = new Vector2(64f, 64f);
            return croix = Dessiner(Color.white, p =>
                DistBoite(p, c, new Vector2(17f, 50f), 6f) <= 0f || DistBoite(p, c, new Vector2(50f, 17f), 6f) <= 0f);
        }

        // La propreté : trois étoiles à quatre branches (une grande, deux petites).
        public static Sprite Etincelles()
        {
            if (etincelles) return etincelles;
            return etincelles = Dessiner(Color.white, p =>
                DansEtoile(p, new Vector2(54f, 56f), 46f) || DansEtoile(p, new Vector2(100f, 102f), 20f) || DansEtoile(p, new Vector2(102f, 24f), 14f));
        }

        // L'endurance du cheval : un éclair (deux traits épais en zigzag, la pointe en bas).
        public static Sprite Eclair()
        {
            if (eclair) return eclair;
            var forme = new[] { new Vector2(80f, 124f), new Vector2(30f, 60f), new Vector2(62f, 60f), new Vector2(44f, 4f),
                                new Vector2(100f, 74f), new Vector2(68f, 74f), new Vector2(92f, 124f) };
            return eclair = Dessiner(Color.white, p => DansPolygone(p, forme));
        }

        // Le point est-il dans le polygone (règle du nombre de croisements) ?
        static bool DansPolygone(Vector2 p, Vector2[] sommets)
        {
            bool dedans = false;
            for (int i = 0, j = sommets.Length - 1; i < sommets.Length; j = i++)
                if ((sommets[i].y > p.y) != (sommets[j].y > p.y)
                    && p.x < (sommets[j].x - sommets[i].x) * (p.y - sommets[i].y) / (sommets[j].y - sommets[i].y) + sommets[i].x)
                    dedans = !dedans;
            return dedans;
        }

        // Une image de 128 × 128 d'une seule couleur : la forme (« dedans », en pixels depuis le coin bas gauche), adoucie en 4 × 4 points par pixel.
        static Sprite Dessiner(Color couleur, System.Func<Vector2, bool> dedans)
        {
            const int T = 128, S = 4;
            var pixels = new Color32[T * T];
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    int compte = 0;
                    for (int sy = 0; sy < S; sy++)
                        for (int sx = 0; sx < S; sx++)
                            if (dedans(new Vector2(x + (sx + 0.5f) / S, y + (sy + 0.5f) / S))) compte++;
                    var c = couleur;
                    c.a = compte / (float)(S * S);
                    pixels[y * T + x] = c;
                }
            return Fabriquer(pixels, T);
        }

        // « angle » en degrés : le grand axe (vertical à 0) penche vers la gauche quand l'angle est positif.
        static bool DansEllipse(Vector2 p, Vector2 centre, float demiLargeur, float demiHauteur, float angle)
        {
            float a = angle * Mathf.Deg2Rad, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            Vector2 q = p - centre;
            float x = q.x * cos + q.y * sin, y = -q.x * sin + q.y * cos;
            return (x * x) / (demiLargeur * demiLargeur) + (y * y) / (demiHauteur * demiHauteur) <= 1f;
        }

        // Une étoile à quatre branches fines (la courbe √|x| + √|y| = √rayon).
        static bool DansEtoile(Vector2 p, Vector2 centre, float rayon) =>
            Mathf.Sqrt(Mathf.Abs(p.x - centre.x)) + Mathf.Sqrt(Mathf.Abs(p.y - centre.y)) <= Mathf.Sqrt(rayon);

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

        // « bords » : les marges qui ne s'étirent pas (Image « Sliced »).
        static Sprite Fabriquer(Color32[] pixels, int taille, Vector4 bords = default)
        {
            var texture = new Texture2D(taille, taille, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, taille, taille), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, bords);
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
