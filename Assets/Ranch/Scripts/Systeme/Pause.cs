using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La pause du jeu (Time.timeScale), partagée : chaque écran qui met en pause la demande et la libère.
    // Le jeu ne repart que quand plus personne ne la demande (deux pauses ne se marchent pas dessus).
    public static class Pause
    {
        static readonly HashSet<Object> demandeurs = new HashSet<Object>();

        public static bool Active => demandeurs.Count > 0;

        public static void Demander(Object demandeur)
        {
            demandeurs.Add(demandeur);
            Appliquer();
        }

        public static void Liberer(Object demandeur)
        {
            if (demandeurs.Remove(demandeur)) Appliquer();
        }

        static void Appliquer() => Time.timeScale = demandeurs.Count > 0 ? 0f : 1f;

        // Chaque Play repart sans pause (les statiques survivent entre deux Play dans l'éditeur).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reinitialiser()
        {
            demandeurs.Clear();
            Time.timeScale = 1f;
        }
    }
}
