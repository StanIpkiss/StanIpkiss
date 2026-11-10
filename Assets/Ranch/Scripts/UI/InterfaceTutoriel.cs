using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // L'affichage du tutoriel : l'objectif en haut à gauche, la réplique du personnage en bas,
    // et l'écran de fin.
    public class InterfaceTutoriel : MonoBehaviour
    {
        [SerializeField] TMP_Text texteObjectif;
        [SerializeField] GameObject panneauDialogue;
        [SerializeField] TMP_Text texteDialogue;
        [Tooltip("Écran noir plein écran (fin).")]
        [SerializeField] CanvasGroup ecranNoir;
        [SerializeField] TMP_Text texteEcranNoir;

        void Awake()
        {
            Objectif(null);
            Dire(null, null);
            ecranNoir.alpha = 0f;
            ecranNoir.gameObject.SetActive(false);
        }

        public void Objectif(string texte)
        {
            texteObjectif.gameObject.SetActive(!string.IsNullOrEmpty(texte));
            texteObjectif.text = Langue.T($"<b>Objectif</b>\n{texte}");
        }

        public void Dire(string qui, string texte)
        {
            panneauDialogue.SetActive(!string.IsNullOrEmpty(texte));
            texteDialogue.text = Langue.T($"<b>{qui} :</b> {texte}");
        }

        public void Fin(string texte)
        {
            Objectif(null);
            Dire(null, null);
            texteEcranNoir.text = Langue.T(texte);
            ecranNoir.alpha = 1f;
            ecranNoir.gameObject.SetActive(true);
        }
    }
}
