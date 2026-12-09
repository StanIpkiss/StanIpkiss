using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // LE COMPTEUR D'IMAGES PAR SECONDE (2026-12-09, Benjamin : « est-ce que tu pourras me mettre un compteur de FPS, pour que je puisse
    // voir ? », pendant la chasse aux saccades). En haut à gauche, petit : les images par seconde, le temps moyen d'une image et la PIRE
    // image de la dernière seconde (une saccade s'y voit : « max 95 ms »). Vert à 50 i/s et plus, orange à 30, rouge en dessous.
    // Seulement dans l'éditeur et les versions de développement (jamais dans le jeu final) ; [F7] le cache ou le remontre (gardé d'une
    // partie à l'autre). Mis à jour 4 fois par seconde (il ne coûte presque rien).
    public class CompteurFps : MonoBehaviour
    {
        const float Rafraichir = 0.25f;
        const string CleVisible = "Ranch.CompteurFps.Visible";
        static readonly Color Vert = new Color(0.45f, 0.9f, 0.5f), Orange = new Color(1f, 0.72f, 0.3f), Rouge = new Color(1f, 0.38f, 0.33f);

        // Une note écrite après les chiffres (la mesure des saccades : « mesure 12 / 60 s ») ; NoteJusqua > 0 : elle s'efface à cette heure.
        public static string Note;
        public static float NoteJusqua = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Brancher() => PoseAutomatique.Abonner<CompteurFps>("Compteur d'images par seconde", scene => Debug.isDebugBuild);

        TextMeshProUGUI texte;
        GameObject racine;
        int images;
        float duree, pire, pireSeconde, debutSeconde, prochainAffichage;

        void Start()
        {
            var canvasObjet = new GameObject("Compteur FPS (écran)", typeof(Canvas), typeof(CanvasScaler));
            canvasObjet.transform.SetParent(transform, false);
            var canvas = canvasObjet.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = canvasObjet.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            racine = canvasObjet;
            texte = FabriqueUI.Texte(canvasObjet.transform, "Texte", "", 18, TextAnchor.UpperLeft, Vert);
            if (StyleRanch.Grasse) texte.font = StyleRanch.Grasse;
            texte.raycastTarget = false;
            texte.textWrappingMode = TextWrappingModes.NoWrap;
            FabriqueUI.Contourer(texte, Color.black);
            FabriqueUI.Placer(texte.rectTransform, new Vector2(0f, 1f), new Vector2(12f, -8f), new Vector2(560f, 26f));
            racine.SetActive(PlayerPrefs.GetInt(CleVisible, 1) == 1);
            debutSeconde = Time.unscaledTime;
        }

        void Update()
        {
            var clavier = Keyboard.current;
            if (clavier != null && clavier.f7Key.wasPressedThisFrame && racine)
            {
                racine.SetActive(!racine.activeSelf);
                PlayerPrefs.SetInt(CleVisible, racine.activeSelf ? 1 : 0);
            }
            // (2026-12-09) [F6] : le téléphone coupé / remis, pour voir s'il fait baisser les FPS
            if (clavier != null && clavier.f6Key.wasPressedThisFrame) TelephoneJoueur.CouperPourEssai(!TelephoneJoueur.CoupePourEssai);
            float dt = Time.unscaledDeltaTime;
            images++;
            duree += dt;
            pireSeconde = Mathf.Max(pireSeconde, dt);
            // la pire image : celle de la dernière seconde complète (elle reste affichée une seconde)
            if (Time.unscaledTime - debutSeconde >= 1f)
            {
                pire = pireSeconde;
                pireSeconde = 0f;
                debutSeconde = Time.unscaledTime;
            }
            if (Time.unscaledTime < prochainAffichage || !texte || !racine.activeSelf) return;
            prochainAffichage = Time.unscaledTime + Rafraichir;
            float moyenne = images > 0 ? duree / images : 0f;
            float fps = moyenne > 0f ? 1f / moyenne : 0f;
            if (NoteJusqua > 0f && Time.unscaledTime > NoteJusqua) { Note = null; NoteJusqua = -1f; }
            texte.text = $"{fps:0} FPS  ·  {moyenne * 1000f:0.0} ms  ·  max {Mathf.Max(pire, pireSeconde) * 1000f:0} ms"
                         + (TelephoneJoueur.CoupePourEssai ? "  ·  téléphone et missions coupés" : "")
                         + (string.IsNullOrEmpty(Note) ? "" : $"  ·  {Note}");
            texte.color = fps >= 50f ? Vert : fps >= 30f ? Orange : Rouge;
            images = 0;
            duree = 0f;
        }
    }
}
