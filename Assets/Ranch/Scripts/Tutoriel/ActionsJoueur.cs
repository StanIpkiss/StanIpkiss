using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les actions de base du joueur, que le tutoriel débloque une à une à mesure que Stanley les explique. Hors
    // tutoriel, tout est permis. Le joueur marche et regarde toujours ; ce qui peut être bloqué :
    // - Interagir : [E] sur les objets (sauf ceux permis un par un, comme la barrière de la ferme) ;
    // - Inventaire : les touches 1 à 6 (la barre est cachée tant qu'il est bloqué) ;
    // - Poser : [G] (poser ce qu'on tient) et la pose des objets à installer.
    public static class ActionsJoueur
    {
        public static bool Interagir { get; set; } = true;
        public static bool Inventaire { get; set; } = true;
        public static bool Poser { get; set; } = true;

        static readonly HashSet<Object> permis = new HashSet<Object>();

        // Cet objet peut être utilisé avec [E] même quand Interagir est bloqué.
        public static void Permettre(Object objet)
        {
            if (objet) permis.Add(objet);
        }

        public static bool PeutUtiliser(IInteractif cible) =>
            Interagir || (cible is Component composant && (permis.Contains(composant) || permis.Contains(composant.gameObject)));

        public static void ToutBloquer()
        {
            Interagir = Inventaire = Poser = false;
            permis.Clear();
        }

        public static void ToutPermettre()
        {
            Interagir = Inventaire = Poser = true;
            permis.Clear();
        }

        // Au lancement du jeu (et à chaque Play dans l'éditeur) : tout est permis.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reinitialiser() => ToutPermettre();
    }
}
