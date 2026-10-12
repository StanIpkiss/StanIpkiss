using UnityEngine;

namespace Ranch
{
    // Les heures d'ouverture d'un commerçant (acheteur de bêtes, magasin, agence…), posées sur lui :
    // fermé, on ne peut pas lui parler (l'invite dit quand il ouvre), et son menu ouvert se referme à la
    // fermeture. Lu par Interaction et par les menus (MenuPnj), pour tous les commerces.
    public class HorairesOuverture : MonoBehaviour
    {
        [Tooltip("Heure d'ouverture.")]
        [Range(0f, 24f)] [SerializeField] float ouverture = 6f;
        [Tooltip("Heure de fermeture. Plus petite que l'ouverture : ouvert la nuit (ex. 18 → 4). Égale : ouvert toute la journée.")]
        [Range(0f, 24f)] [SerializeField] float fermeture = 22f;
        [Tooltip("Ouvert à minuit, quand l'horloge est arrêtée en attendant que le joueur aille dormir.")]
        [SerializeField] bool ouvertAMinuit;
        [SerializeField] Temps temps;

        void Awake()
        {
            if (!temps) temps = FindAnyObjectByType<Temps>();
        }

        public bool Ouvert
        {
            get
            {
                if (!temps) return true;
                float heure = temps.Heure;
                if (temps.Minuit) return ouvertAMinuit;
                if (Mathf.Approximately(ouverture, fermeture)) return true;
                return ouverture < fermeture
                    ? heure >= ouverture && heure < fermeture
                    : heure >= ouverture || heure < fermeture;
            }
        }

        public string Invite => $"Fermé · ouvre à {Temps.FormatHeure(ouverture)}";
    }
}
