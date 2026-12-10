using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Les OBJECTIFS du joueur (Benjamin, 2026-10-30, exception voulue à « aucun texte d'aide ») : chaque objectif s'écrit en PHRASE COURTE à GAUCHE, AU MILIEU de
    // l'écran, avec une CASE carrée. Fait : la case se COCHE, le texte passe en VERT, puis la ligne s'efface. Un objectif dit quoi faire, jamais quelle touche.
    //  - Objectifs.Ajouter(clé, texte) : l'affiche (ou change son texte) ; Objectifs.Cocher(clé) : fait ; Objectifs.Retirer(clé) : il ne compte plus (effacé
    //    sans être coché).
    // Créé tout seul à la première demande (un canvas par-dessus le jeu) ; non sauvegardé.
    public class Objectifs : MonoBehaviour
    {
        const float Hauteur = 34f, HauteurDetail = 22f, TempsVert = 1.4f, TempsRouge = 2.5f, TempsFondu = 0.5f, TempsApparition = 0.25f;
        static readonly Color Blanc = new Color(1f, 1f, 1f, 0.95f), Vert = new Color(0.45f, 0.95f, 0.45f, 1f), Rouge = new Color(1f, 0.35f, 0.3f, 1f);

        class Ligne
        {
            public string cle;
            public RectTransform rect;
            public CanvasGroup groupe;
            public TextMeshProUGUI texte;
            // (2026-12-10, Benjamin : « il y a trop d'informations » sur une ligne ; choisi : « court + petite ligne grise ») le détail,
            // plus petit et en gris, sous la phrase (vide : pas de 2e ligne)
            public TextMeshProUGUI detail;
            public float HauteurLigne => detail && detail.text.Length > 0 ? Hauteur + HauteurDetail : Hauteur;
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

        public static bool Suivie(string cle) => !cachees.Contains(cle);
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
            public string cle, texte;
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
                Vector3? lieu = l.cible ? l.cible.position : l.point;
                taches.Add(new Tache { cle = l.cle, texte = l.texte.text, suivie = Suivie(l.cle), aUnLieu = lieu.HasValue, lieu = lieu ?? Vector3.zero });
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

        // Avec un détail : une petite ligne grise sous la phrase (les exigences d'une mission de bêtes).
        public static void Ajouter(string cle, string texte, string detail)
        {
            var ligne = Instance.Trouver(cle);
            if (ligne == null || ligne.faite) ligne = Instance.Creer(cle);
            ligne.texte.text = Langue.T(texte);
            string d = string.IsNullOrEmpty(detail) ? "" : Langue.T(detail);
            if (ligne.detail.text != d) ligne.detail.text = d;
        }

        public static void Cocher(string cle)
        {
            if (!instance) return;
            var ligne = instance.Trouver(cle);
            if (ligne == null || ligne.faite) return;
            ligne.faite = true;
            ligne.coche.SetActive(true);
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
            ligne.texte.text = Langue.T(raison);
            ligne.detail.text = "";
            ligne.texte.color = Rouge;
            ligne.croix.SetActive(true);
            ligne.faite = true;
            ligne.finVert = Time.time + TempsRouge;
        }

        // Pour le banc : l'objectif est-il affiché (et pas encore effacé), coché ?
        public static bool Affiche(string cle) => instance && instance.Trouver(cle) != null;
        public static bool Coche(string cle) => instance && instance.Trouver(cle) is Ligne l && l.coche.activeSelf;
        public static string Texte(string cle) => instance && instance.Trouver(cle) is Ligne l ? l.texte.text : null;
        public static bool Rate(string cle) => instance && instance.Trouver(cle) is Ligne l && l.croix.activeSelf;

        // ───── Les lignes ─────

        Ligne Trouver(string cle)
        {
            for (int i = lignes.Count - 1; i >= 0; i--)
                if (lignes[i].cle == cle) return lignes[i];
            return null;
        }

        Ligne Creer(string cle)
        {
            var rect = FabriqueUI.Rect("Objectif " + cle, liste);
            var groupe = rect.gameObject.AddComponent<CanvasGroup>();
            // La case : un cadre blanc, un fond sombre, et la coche (deux traits verts) cachée.
            var cadre = FabriqueUI.Panneau(rect, "Case", Blanc);
            FabriqueUI.Placer(cadre.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -Hauteur / 2f), new Vector2(24f, 24f));
            cadre.rectTransform.pivot = new Vector2(0f, 0.5f);
            var fond = FabriqueUI.Panneau(cadre.transform, "Fond", new Color(0.08f, 0.08f, 0.08f, 0.85f));
            FabriqueUI.Etirer(fond.rectTransform, 3f);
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
            var texte = FabriqueUI.Texte(rect, "Texte", "", 24, TextAnchor.MiddleLeft, Blanc);
            FabriqueUI.Placer(texte.rectTransform, new Vector2(0f, 1f), new Vector2(36f, -Hauteur / 2f), new Vector2(560f, Hauteur));
            texte.rectTransform.pivot = new Vector2(0f, 0.5f);
            texte.textWrappingMode = TextWrappingModes.NoWrap;
            texte.fontStyle = FontStyles.Bold;
            FabriqueUI.Contourer(texte, new Color(0f, 0f, 0f, 0.8f));
            // le détail : sous la phrase, aligné sur elle, plus petit, gris
            var detail = FabriqueUI.Texte(rect, "Detail", "", 18, TextAnchor.UpperLeft, new Color(0.8f, 0.8f, 0.8f, 0.95f));
            detail.rectTransform.anchorMin = detail.rectTransform.anchorMax = new Vector2(0f, 1f);
            detail.rectTransform.pivot = new Vector2(0f, 1f);
            detail.rectTransform.anchoredPosition = new Vector2(36f, -Hauteur + 4f);
            detail.rectTransform.sizeDelta = new Vector2(560f, HauteurDetail);
            detail.textWrappingMode = TextWrappingModes.NoWrap;
            FabriqueUI.Contourer(detail, new Color(0f, 0f, 0f, 0.8f));
            var ligne = new Ligne { cle = cle, rect = rect, groupe = groupe, texte = texte, detail = detail, coche = coche, croix = croix, debut = Time.time };
            groupe.alpha = 0f;
            lignes.Add(ligne);
            return ligne;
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

        void Update()
        {
            // Les lignes, de haut en bas, centrées au milieu de l'écran ; apparition et effacement en fondu.
            for (int i = lignes.Count - 1; i >= 0; i--)
            {
                var l = lignes[i];
                if (l.faite && l.finFondu < 0f && Time.time >= l.finVert) l.finFondu = Time.time + TempsFondu;
                float alpha = Mathf.Clamp01((Time.time - l.debut) / TempsApparition);
                if (l.finFondu > 0f) alpha = Mathf.Min(alpha, Mathf.Clamp01((l.finFondu - Time.time) / TempsFondu));
                // Une tâche que le joueur ne suit pas (éteinte dans le téléphone) : pas écrite à gauche.
                if (!Suivie(l.cle)) alpha = 0f;
                l.groupe.alpha = alpha;
                if (l.finFondu > 0f && Time.time >= l.finFondu)
                {
                    Destroy(l.rect.gameObject);
                    lignes.RemoveAt(i);
                }
            }
            // Seules les tâches suivies prennent une place (les autres ne laissent pas de trou).
            // (2026-12-10) chaque ligne a sa hauteur (plus haute avec son détail) : empilées depuis le haut, l'ensemble centré
            float total = 0f;
            foreach (var l in lignes) if (Suivie(l.cle)) total += l.HauteurLigne;
            float y = total / 2f;   // le haut de la première ligne
            for (int i = 0; i < lignes.Count; i++)
            {
                var r = lignes[i].rect;
                float h = lignes[i].HauteurLigne;
                r.anchorMin = r.anchorMax = new Vector2(0f, 0.5f);
                r.pivot = new Vector2(0f, 1f);
                r.sizeDelta = new Vector2(600f, h);
                if (!Suivie(lignes[i].cle)) continue;
                r.anchoredPosition = Vector2.Lerp(r.anchoredPosition, new Vector2(0f, y), 1f - Mathf.Exp(-12f * Time.deltaTime));
                y -= h;
            }
        }
    }
}
