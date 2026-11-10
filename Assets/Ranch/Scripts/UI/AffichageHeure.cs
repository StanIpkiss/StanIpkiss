using TMPro;
using UnityEngine;

namespace Ranch
{
    // PROVISOIRE : l'heure du ranch en bas à gauche de l'écran. Pour la retirer, supprimer l'objet « Heure »
    // de l'interface (et ce script).
    public class AffichageHeure : MonoBehaviour
    {
        [SerializeField] Temps temps;
        [SerializeField] TMP_Text texte;

        int minuteAffichee = -1;

        void Update()
        {
            // Le texte n'est refait que quand la minute change.
            int minute = Mathf.FloorToInt(temps.Heure * 60f);
            if (minute == minuteAffichee) return;
            minuteAffichee = minute;
            texte.text = Langue.T(temps.HeureAffichee);
        }
    }
}
