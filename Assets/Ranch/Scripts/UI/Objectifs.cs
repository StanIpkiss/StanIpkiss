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
        const float Hauteur = 34f, TempsVert = 1.4f, TempsRouge = 2.5f, TempsFondu = 0.5f, TempsApparition = 0.25f;
        static readonly Color Blanc = new Color(1f, 1f, 1f, 0.95f), Vert = new Color(0.45f, 0.95f, 0.45f, 1f), Rouge = new Color(1f, 0.35f, 0.3f, 1f);

        class Ligne
        {
            public string cle;
            public RectTransform rect;
            public CanvasGroup groupe;
            public TextMeshProUGUI texte;
            public GameObject coche, croix;
            public float debut, finVert = -1f, finFondu = -1f;
            public bool faite;
        }

        static Objectifs instance;
        readonly List<Ligne> lignes = new List<Ligne>();
        RectTransform liste;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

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

        public static void Ajouter(string cle, string texte)
        {
            var ligne = Instance.Trouver(cle);
            if (ligne == null || ligne.faite) ligne = Instance.Creer(cle);
            ligne.texte.text = Langue.T(texte);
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
            FabriqueUI.Placer(cadre.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(24f, 24f));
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
            FabriqueUI.Placer(texte.rectTransform, new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(560f, Hauteur));
            texte.rectTransform.pivot = new Vector2(0f, 0.5f);
            texte.textWrappingMode = TextWrappingModes.NoWrap;
            texte.fontStyle = FontStyles.Bold;
            FabriqueUI.Contourer(texte, new Color(0f, 0f, 0f, 0.8f));
            var ligne = new Ligne { cle = cle, rect = rect, groupe = groupe, texte = texte, coche = coche, croix = croix, debut = Time.time };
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
                l.groupe.alpha = alpha;
                if (l.finFondu > 0f && Time.time >= l.finFondu)
                {
                    Destroy(l.rect.gameObject);
                    lignes.RemoveAt(i);
                }
            }
            float haut = (lignes.Count - 1) * Hauteur / 2f;
            for (int i = 0; i < lignes.Count; i++)
            {
                var r = lignes[i].rect;
                r.anchorMin = r.anchorMax = new Vector2(0f, 0.5f);
                r.pivot = new Vector2(0f, 0.5f);
                r.sizeDelta = new Vector2(600f, Hauteur);
                r.anchoredPosition = Vector2.Lerp(r.anchoredPosition, new Vector2(0f, haut - i * Hauteur), 1f - Mathf.Exp(-12f * Time.deltaTime));
            }
        }
    }
}
