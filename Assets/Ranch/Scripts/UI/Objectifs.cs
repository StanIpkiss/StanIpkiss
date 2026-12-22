using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Les OBJECTIFS du joueur (Benjamin, 2026-10-30, exception voulue à « aucun texte d'aide ») : chaque objectif s'écrit en PHRASE COURTE à GAUCHE, AU MILIEU de
    // l'écran, avec l'icône de sa catégorie. Fait : une COCHE la remplace, le texte passe en VERT, puis la ligne s'efface. Un objectif dit quoi faire, jamais quelle touche.
    //  - Objectifs.Ajouter(clé, texte) : l'affiche (ou change son texte) ; Objectifs.Cocher(clé) : fait ; Objectifs.Retirer(clé) : il ne compte plus (effacé
    //    sans être coché).
    // Créé tout seul à la première demande (un canvas par-dessus le jeu) ; non sauvegardé.
    public class Objectifs : MonoBehaviour
    {
        const int AEcran = 3;   // combien de tâches au plus à la fois
        const float Hauteur = 38f, CoteIcone = 28f, RetraitTexte = 40f, EcartJour = 22f, TempsVert = 1.4f, TempsRouge = 2.5f, TempsFondu = 0.5f, TempsApparition = 0.25f;
        static readonly Color Blanc = new Color(1f, 1f, 1f, 0.95f), Vert = new Color(0.45f, 0.95f, 0.45f, 1f), Rouge = new Color(1f, 0.35f, 0.3f, 1f);

        class Ligne
        {
            public string cle;
            public RectTransform rect;
            public CanvasGroup groupe;
            public TextMeshProUGUI texte;
            // « Vendredi », « Aujourd'hui 17:00 » : à droite, en doré (vide : pas d'heure limite)
            public TextMeshProUGUI jour;
            // Ce que montre le téléphone : la phrase entière, ses exigences, le jour et l'heure.
            public string phrase = "", detail = "", quand = "";
            public float echeance = SansLimite;
            public int jourQuand = -1, ordre;
            public Categorie categorie;
            public RawImage icone;
            public bool montree;
            public GameObject coche, croix;
            public float debut, finVert = -1f, finFondu = -1f;
            public bool faite;
            // Son lieu (montré sur la boussole quand la tâche est suivie) : un objet qui peut bouger, sinon un point ; aucun : pas de repère.
            public Transform cible;
            public Vector3? point;
        }

        // ───── Les tâches que le joueur SUIT (2026-11-18, Benjamin : « que le joueur puisse gérer ses tâches comme bon lui semble ; chaque
        // tâche doit désigner l'endroit dans la boussole avec l'objectif ») : dans le téléphone (Tâches), chaque tâche s'allume ou s'éteint.
        // Suivie (par défaut) : écrite à gauche et marquée sur la boussole (si elle a un lieu). Éteinte : seulement dans le téléphone. Retenu
        // par la clé (une tâche qui revient, comme l'échéance de chaque semaine, reste éteinte) et SAUVÉ (Sauvegarde.Partie.tachesCachees).
        static readonly HashSet<string> cachees = new HashSet<string>();

        public static bool Suivie(string cle) => !cachees.Contains(cle) && CategorieSuivie(CategorieDe(cle));

        // ───── Les catégories (2026-12-22, Benjamin : « si on a beaucoup de missions, ça devient vite le bordel… il faudrait peut-être catégoriser » ;
        // « par catégorie, désactiver toutes les tâches de la catégorie avec un bouton ») : d'après le début de la clé. Une nouvelle sorte de tâche
        // s'ajoute ici, sinon elle tombe dans « Autres ». Éteinte : gardée avec les tâches cachées (« categorie:… »), donc sauvée. ─────
        public enum Categorie { Ventes, Commandes, Clans, Chevaux, Autres }
        public static readonly string[] NomsCategories = { "Contrats et ventes", "Commandes", "Clans", "Chevaux", "Autres" };
        static readonly (string debut, Categorie categorie)[] Debuts =
        {
            ("vente-negociee:", Categorie.Ventes), ("probleme-commercant", Categorie.Ventes), ("commande_", Categorie.Commandes),
            ("contrat_fox_", Categorie.Clans), ("contrat_reed_", Categorie.Clans), ("dette_", Categorie.Clans), ("reed_", Categorie.Clans), ("demenagement_fox", Categorie.Clans),
            ("seance.", Categorie.Chevaux), ("Rodeo", Categorie.Chevaux),
        };
        public static Categorie CategorieDe(string cle)
        {
            foreach (var (debut, categorie) in Debuts) if (cle.StartsWith(debut, System.StringComparison.Ordinal)) return categorie;
            return Categorie.Autres;
        }
        static readonly string[] ClesCategories = { "categorie:Ventes", "categorie:Commandes", "categorie:Clans", "categorie:Chevaux", "categorie:Autres" };
        public static bool CategorieSuivie(Categorie c) => !cachees.Contains(ClesCategories[(int)c]);
        public static void SuivreCategorie(Categorie c, bool oui) => Suivre(ClesCategories[(int)c], oui);

        // Rallumer UNE tâche d'une catégorie éteinte : elle seule revient, les autres de la catégorie restent éteintes.
        public static void SuivreTache(string cle, bool oui)
        {
            var categorie = CategorieDe(cle);
            if (oui && !CategorieSuivie(categorie))
            {
                if (instance) foreach (var l in instance.lignes) if (CategorieDe(l.cle) == categorie) Suivre(l.cle, false);
                SuivreCategorie(categorie, true);
            }
            Suivre(cle, oui);
        }

        public static void Suivre(string cle, bool oui)
        {
            if (oui) cachees.Remove(cle);
            else cachees.Add(cle);
        }
        public static string[] Cachees() => new List<string>(cachees).ToArray();
        public static void RestaurerCachees(string[] cles)
        {
            cachees.Clear();
            if (cles != null) foreach (var c in cles) if (!string.IsNullOrEmpty(c)) cachees.Add(c);
        }

        // Le lieu d'une tâche (déjà affichée : à appeler après Ajouter).
        public static void Placer(string cle, Vector3 point)
        {
            var l = instance ? instance.Trouver(cle) : null;
            if (l == null) return;
            l.point = point;
            l.cible = null;
        }
        public static void Placer(string cle, Transform cible)
        {
            var l = instance ? instance.Trouver(cle) : null;
            if (l == null) return;
            l.cible = cible;
            l.point = null;
        }

        public struct Tache
        {
            public string cle, texte, detail, quand;
            public Categorie categorie;
            public bool suivie, aUnLieu;
            public Vector3 lieu;
        }

        // Les tâches en cours (ni faites, ni ratées), du plus ancien au plus récent, textes traduits : le téléphone (toutes) et la boussole
        // (les suivies qui ont un lieu). Remplit la liste donnée (vidée d'abord).
        public static void Taches(List<Tache> taches)
        {
            taches.Clear();
            if (!instance) return;
            foreach (var l in instance.lignes)
            {
                if (l.faite) continue;
                ActualiserQuand(l);
                Vector3? lieu = l.cible ? l.cible.position : l.point;
                taches.Add(new Tache { cle = l.cle, texte = l.phrase, detail = l.detail, quand = l.quand, categorie = l.categorie, suivie = Suivie(l.cle), aUnLieu = lieu.HasValue, lieu = lieu ?? Vector3.zero });
            }
        }

        static Objectifs instance;
        readonly List<Ligne> lignes = new List<Ligne>();
        RectTransform liste;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier()
        {
            instance = null;
            cachees.Clear();
        }

        static Objectifs Instance
        {
            get
            {
                if (instance) return instance;
                var o = new GameObject("Objectifs", typeof(Canvas), typeof(CanvasScaler));
                var canvas = o.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 45;
                var scaler = o.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                instance = o.AddComponent<Objectifs>();
                instance.liste = FabriqueUI.Rect("Liste", o.transform);
                // Un peu au-dessus du milieu (Benjamin, 2026-10-30 : « un peu plus haut »).
                FabriqueUI.Placer(instance.liste, new Vector2(0f, 0.5f), new Vector2(40f, 140f), new Vector2(600f, 400f));
                instance.liste.pivot = new Vector2(0f, 0.5f);
                return instance;
            }
        }

        // ───── Ce que le jeu demande ─────

        public static void Ajouter(string cle, string texte) => Ajouter(cle, texte, "");

        // Avec un détail (les exigences : seulement dans le téléphone) et une heure limite (heures du jeu, comme les commandes) : le jour s'écrit tout seul et
        // suit le calendrier ; à l'écran, les plus pressées passent devant.
        public const float SansLimite = float.PositiveInfinity;
        public static void Ajouter(string cle, string texte, string detail, float echeance = SansLimite)
        {
            var ligne = Instance.Trouver(cle);
            if (ligne == null || ligne.faite) ligne = Instance.Creer(cle);
            ligne.detail = string.IsNullOrEmpty(detail) ? "" : Langue.T(detail);
            if (ligne.echeance != echeance) { ligne.echeance = echeance; ligne.jourQuand = -1; }
            ActualiserQuand(ligne);
            string t = Langue.T(texte);
            if (ligne.phrase == t) return;
            ligne.phrase = t;
            ligne.texte.text = Court(t);
        }

        // « Livrer 0/4 vaches à l'abattoir » : à l'écran, « 0/4 vaches à l'abattoir » (l'icône dit le reste).
        static string Court(string phrase)
        {
            string livrer = Langue.T("Livrer") + " ";
            if (phrase.Length <= livrer.Length || !phrase.StartsWith(livrer, System.StringComparison.Ordinal)) return phrase;
            return char.ToUpper(phrase[livrer.Length]) + phrase.Substring(livrer.Length + 1);
        }

        static void ActualiserQuand(Ligne l)
        {
            int aujourdhui = Temps.JourActuel;
            if (l.jourQuand == aujourdhui) return;
            l.jourQuand = aujourdhui;
            if (float.IsInfinity(l.echeance)) { l.quand = l.jour.text = ""; return; }
            int jour = Mathf.FloorToInt(l.echeance / 24f), dans = jour - aujourdhui;
            string nom = Langue.T(dans <= 0 ? "Aujourd'hui" : dans == 1 ? "demain" : dans < 7 ? Temps.NomDuJour(jour) : Temps.NomDuJour(jour) + " prochain");
            nom = char.ToUpper(nom[0]) + nom.Substring(1);
            l.quand = $"{nom} {Temps.FormatHeure(l.echeance % 24f)}";
            l.jour.text = dans <= 0 ? l.quand : nom;
        }

        public static void Cocher(string cle)
        {
            if (!instance) return;
            var ligne = instance.Trouver(cle);
            if (ligne == null || ligne.faite) return;
            ligne.faite = true;
            ligne.coche.SetActive(true);
            ligne.icone.enabled = false;
            ligne.texte.color = Vert;
            ligne.finVert = Time.time + TempsVert;
        }

        public static void Retirer(string cle)
        {
            if (!instance) return;
            var ligne = instance.Trouver(cle);
            // Déjà cochée ou ratée : elle s'efface d'elle-même (sinon on coupait le vert ou le rouge).
            if (ligne == null || ligne.faite) return;
            ligne.faite = true;
            ligne.finVert = Time.time;
        }

        // Raté (Benjamin, 2026-10-30 : « j'ai perdu sans comprendre pourquoi ») : une croix rouge dans la case, le texte en rouge (la raison, en phrase courte),
        // lisible un peu plus longtemps, puis la ligne s'efface.
        public static void Echouer(string cle, string raison)
        {
            var ligne = Instance.Trouver(cle);
            if (ligne == null || ligne.faite) ligne = Instance.Creer(cle);
            ligne.texte.text = ligne.phrase = Langue.T(raison);
            ligne.jour.text = "";
            ligne.texte.color = Rouge;
            ligne.croix.SetActive(true);
            ligne.icone.enabled = false;
            ligne.faite = true;
            ligne.finVert = Time.time + TempsRouge;
        }

        // Pour le banc : l'objectif est-il affiché (et pas encore effacé), coché ?
        public static bool Affiche(string cle) => instance && instance.Trouver(cle) != null;
        public static bool Coche(string cle) => instance && instance.Trouver(cle) is Ligne l && l.coche.activeSelf;
        public static string Texte(string cle) => instance && instance.Trouver(cle) is Ligne l ? l.phrase : null;
        public static bool Rate(string cle) => instance && instance.Trouver(cle) is Ligne l && l.croix.activeSelf;

        // ───── Les lignes ─────

        Ligne Trouver(string cle)
        {
            for (int i = lignes.Count - 1; i >= 0; i--)
                if (lignes[i].cle == cle) return lignes[i];
            return null;
        }

        // Lisible sans fond (2026-12-22, Benjamin : « je suis pas fan de ce carré » : le fond sombre derrière chaque tâche est REFUSÉ) : un contour noir, et
        // les lettres regrossies d'autant (le contour de TMP les mange de l'intérieur : c'est ce qui rendait la petite ligne illisible).
        static void Detacher(TextMeshProUGUI texte)
        {
            FabriqueUI.Contourer(texte, new Color(0f, 0f, 0f, 0.9f), 0.2f);
            if (!texte.font || !texte.fontSharedMaterial) return;
            texte.fontMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, 0.18f);
            texte.UpdateMeshPadding();
        }

        Ligne Creer(string cle)
        {
            var rect = FabriqueUI.Rect("Objectif " + cle, liste);
            var groupe = rect.gameObject.AddComponent<CanvasGroup>();
            // L'icône de la catégorie, de sa couleur ; la coche ou la croix prend sa place.
            var categorie = CategorieDe(cle);
            var icone = Icone(rect, categorie, CoteIcone);
            FabriqueUI.Placer(icone.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(CoteIcone, CoteIcone));
            var ombre = icone.gameObject.AddComponent<Outline>();
            ombre.effectColor = new Color(0f, 0f, 0f, 0.7f);
            ombre.effectDistance = new Vector2(1.2f, 1.2f);
            var cadre = FabriqueUI.Rect("Marque", rect);
            FabriqueUI.Placer(cadre, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(CoteIcone, CoteIcone));
            var coche = new GameObject("Coche", typeof(RectTransform));
            coche.transform.SetParent(cadre.transform, false);
            Trait(coche.transform, new Vector2(-4f, -2f), new Vector2(10f, 4f), -45f, Vert);
            Trait(coche.transform, new Vector2(3f, 1f), new Vector2(18f, 4f), 50f, Vert);
            coche.SetActive(false);
            var croix = new GameObject("Croix", typeof(RectTransform));
            croix.transform.SetParent(cadre.transform, false);
            Trait(croix.transform, Vector2.zero, new Vector2(18f, 4f), 45f, Rouge);
            Trait(croix.transform, Vector2.zero, new Vector2(18f, 4f), -45f, Rouge);
            croix.SetActive(false);
            var texte = Mot(rect, "Texte", 22, Blanc);
            var jour = Mot(rect, "Jour", 20, new Color(1f, 0.83f, 0.35f, 1f));
            var ligne = new Ligne { cle = cle, rect = rect, groupe = groupe, texte = texte, jour = jour, icone = icone, categorie = categorie, coche = coche, croix = croix, debut = Time.time, ordre = ++compte };
            groupe.alpha = 0f;
            lignes.Add(ligne);
            return ligne;
        }

        int compte;

        static TextMeshProUGUI Mot(Transform parent, string nom, int taille, Color couleur)
        {
            var texte = FabriqueUI.Texte(parent, nom, "", taille, TextAnchor.MiddleLeft, couleur);
            texte.font = StyleRanch.Grasse;
            texte.textWrappingMode = TextWrappingModes.NoWrap;
            FabriqueUI.Placer(texte.rectTransform, new Vector2(0f, 0.5f), new Vector2(RetraitTexte, 0f), new Vector2(560f, Hauteur));
            Detacher(texte);
            return texte;
        }

        // Les icônes des catégories (Resources/Telephone/Icones, blanches, teintées) : l'écran et le téléphone.
        static readonly string[] ImagesCategories = { "ventes", "commandes", "clans", "chevaux", "autres" };
        static readonly Color[] CouleursCategories =
        {
            new Color(0.95f, 0.64f, 0.24f), new Color(0.42f, 0.71f, 0.96f), new Color(0.94f, 0.46f, 0.42f), new Color(0.85f, 0.66f, 0.47f), new Color(0.73f, 0.75f, 0.78f),
        };
        public static Color CouleurDe(Categorie c) => CouleursCategories[(int)c];
        public static RawImage Icone(Transform parent, Categorie c, float cote) => Icone(parent, ImagesCategories[(int)c], CouleurDe(c), cote);
        public static RawImage Icone(Transform parent, string nom, Color couleur, float cote)
        {
            var image = FabriqueUI.Rect("Icône", parent).gameObject.AddComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>("Telephone/Icones/" + nom);
            image.color = couleur;
            image.raycastTarget = false;
            image.rectTransform.sizeDelta = new Vector2(cote, cote);
            return image;
        }

        static void Trait(Transform parent, Vector2 position, Vector2 taille, float angle, Color couleur)
        {
            var trait = FabriqueUI.Panneau(parent, "Trait", couleur);
            var r = trait.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = position;
            r.sizeDelta = taille;
            r.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        // ───── Ce qui est à l'écran (2026-12-22, Benjamin : « peut-être limiter le nombre de tâches à l'écran, sinon ça peut vite devenir le bordel ») :
        // AEcran tâches au plus. D'abord ce qu'on est en train de faire (tutoriel, séance, rodéo), puis les plus pressées, puis les plus récentes. Le reste
        // attend dans le téléphone. Une tâche faite garde sa place le temps de sa coche ; un échec se montre toujours. ─────
        readonly List<Ligne> candidates = new List<Ligne>();

        static bool EnCours(string cle) => cle.StartsWith("tutoriel:", System.StringComparison.Ordinal) || cle.StartsWith("seance.", System.StringComparison.Ordinal) || cle == "Rodeo";
        static readonly System.Comparison<Ligne> Urgence = (a, b) =>
        {
            int r = (EnCours(a.cle) ? 0 : 1).CompareTo(EnCours(b.cle) ? 0 : 1);
            if (r == 0) r = a.echeance.CompareTo(b.echeance);
            return r != 0 ? r : b.ordre.CompareTo(a.ordre);
        };

        void Update()
        {
            candidates.Clear();
            int places = AEcran;
            for (int i = lignes.Count - 1; i >= 0; i--)
            {
                var l = lignes[i];
                if (l.faite && l.finFondu < 0f && Time.time >= l.finVert) l.finFondu = Time.time + TempsFondu;
                if (l.finFondu > 0f && Time.time >= l.finFondu)
                {
                    Destroy(l.rect.gameObject);
                    lignes.RemoveAt(i);
                    continue;
                }
                ActualiserQuand(l);
                if (Suivie(l.cle) && (!l.faite || l.montree || l.croix.activeSelf))
                {
                    candidates.Add(l);
                    if (l.faite) places--;
                }
                else l.montree = false;
            }
            candidates.Sort(Urgence);
            int montrees = 0;
            float colonne = 0f;
            foreach (var l in candidates)
            {
                bool avant = l.montree;
                l.montree = l.faite || places-- > 0;
                if (!l.montree) continue;
                if (!avant) l.debut = Time.time;   // (elle apparaît en fondu, déjà à sa place)
                montrees++;
                if (l.jour.text.Length > 0) colonne = Mathf.Max(colonne, l.texte.preferredWidth);
            }
            // Empilées depuis le haut, l'ensemble centré ; les jours alignés dans une colonne, après la phrase la plus longue.
            float y = montrees * Hauteur / 2f;
            foreach (var l in candidates)
            {
                if (!l.montree) continue;
                var r = l.rect;
                r.anchorMin = r.anchorMax = new Vector2(0f, 0.5f);
                r.pivot = new Vector2(0f, 1f);
                r.sizeDelta = new Vector2(600f, Hauteur);
                var place = new Vector2(0f, y);
                r.anchoredPosition = l.debut == Time.time ? place : Vector2.Lerp(r.anchoredPosition, place, 1f - Mathf.Exp(-12f * Time.deltaTime));
                l.jour.rectTransform.anchoredPosition = new Vector2(RetraitTexte + colonne + EcartJour, 0f);
                y -= Hauteur;
            }
            foreach (var l in lignes)
            {
                float alpha = l.montree ? Mathf.Clamp01((Time.time - l.debut) / TempsApparition) : 0f;
                if (l.finFondu > 0f) alpha = Mathf.Min(alpha, Mathf.Clamp01((l.finFondu - Time.time) / TempsFondu));
                l.groupe.alpha = alpha;
            }
        }
    }
}
