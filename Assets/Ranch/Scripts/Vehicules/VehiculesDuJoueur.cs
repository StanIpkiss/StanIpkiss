using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les VÉHICULES DU JOUEUR (2026-11-14, Benjamin : « une option pour ramener son véhicule au magasin, s'il l'a perdu ; le joueur précise
    // quelle voiture ») : ceux qu'il a achetés (Boutique, chacun avec son nom : « Voiture citerne », « Voiture citerne 2 »…) et son pick-up
    // (la Camionnette de la scène, « Ton pick-up »). Pas encore sauvegardés (la carte principale n'a pas de sauvegarde).
    public static class VehiculesDuJoueur
    {
        static readonly List<(GameObject vehicule, string nom)> achetes = new List<(GameObject, string)>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => achetes.Clear();

        public static void Ajouter(GameObject vehicule, string nom)
        {
            if (!vehicule) return;
            achetes.RemoveAll(v => !v.vehicule);
            string unique = string.IsNullOrWhiteSpace(nom) ? vehicule.name : nom;
            int n = 2;
            while (achetes.Exists(v => v.nom == unique)) unique = $"{nom} {n++}";
            achetes.Add((vehicule, unique));
        }

        // Tous, son pick-up d'abord.
        public static List<(GameObject vehicule, string nom)> Tous()
        {
            achetes.RemoveAll(v => !v.vehicule);
            var liste = new List<(GameObject, string)>();
            foreach (var pickUp in Object.FindObjectsByType<Camionnette>(FindObjectsSortMode.None))
                if (pickUp && !pickUp.GetComponentInParent<VehiculeEnVitrine>() && !achetes.Exists(v => v.vehicule == pickUp.gameObject))
                    liste.Add((pickUp.gameObject, "Ton pick-up"));
            liste.AddRange(achetes);
            return liste;
        }

        public static bool Aucun => Tous().Count == 0;

        // Pourquoi on ne peut pas le ramener maintenant (null : on peut) : on est dedans, une remorque attelée.
        public static string Refus(GameObject vehicule)
        {
            if (!vehicule) return "Introuvable";
            var conduit = vehicule.GetComponentInChildren<Vehicule>();
            if (conduit && conduit.EstConduite) return "Tu es dedans";
            var remorque = vehicule.GetComponentInChildren<Remorque>();
            if (remorque && remorque.Accrochee) return "Accrochée au pick-up";
            if (vehicule.GetComponentInChildren<Camionnette>() is Camionnette c && c.RemorqueAccrochee) return "Une remorque y est accrochée";
            return null;
        }
    }
}
