using TMPro;
using UnityEngine;

namespace Ranch
{
    // Un texte de la vitrine des améliorations (scène d'essai). La scène ne garde que les MOTS : le texte lui-même est créé quand elle s'ouvre (dans
    // l'éditeur comme en Play) et n'est jamais enregistré (2026-11-25 : enregistré, il gardait une police fabriquée en mémoire, cassée à la
    // réouverture). En Play, les polices du projet (StyleRanch) ; dans l'éditeur, celle de TextMesh Pro.
    [ExecuteAlways]
    public class EtiquetteVitrine : MonoBehaviour
    {
        [SerializeField] string contenu;
        [SerializeField] bool titre;
        [SerializeField] Vector2 taille = Vector2.one;
        [SerializeField] float tailleMax = 2f;
        [SerializeField] Color couleur = Color.white;

        public string Contenu => contenu;
        GameObject cree;

        void OnEnable() => Refaire();
        void OnDisable() => Effacer();

        public void Refaire()
        {
            Effacer();
            if (string.IsNullOrEmpty(contenu)) return;
            cree = new GameObject("Texte (créé à l'ouverture)") { hideFlags = HideFlags.DontSave | HideFlags.NotEditable };
            cree.transform.SetParent(transform, false);
            var texte = cree.AddComponent<TextMeshPro>();
            var police = Application.isPlaying ? (titre ? StyleRanch.Titre : StyleRanch.Grasse) : null;
            if (police) texte.font = police;
            texte.rectTransform.sizeDelta = taille;
            texte.color = couleur;
            texte.alignment = TextAlignmentOptions.Center;
            texte.textWrappingMode = TextWrappingModes.NoWrap;
            texte.enableAutoSizing = true;
            texte.fontSizeMin = 0.3f;
            texte.fontSizeMax = tailleMax;
            texte.text = contenu;
        }

        void Effacer()
        {
            if (!cree) return;
            if (Application.isPlaying) Destroy(cree);
            else DestroyImmediate(cree);
            cree = null;
        }
    }
}
