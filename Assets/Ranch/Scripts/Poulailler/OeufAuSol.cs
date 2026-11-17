using UnityEngine;

namespace Ranch
{
    // Un œuf pondu par terre (tous les nids étaient pleins) : panier en main, on le vise et [E] : il vient se
    // ranger dans le panier (même arrivée en douceur que depuis un nid). Pas de foin ni de plumes à écarter.
    public class OeufAuSol : MonoBehaviour, IInteractif
    {
        bool ramasse;
        // Déjà en route vers le panier (la sauvegarde ne le garde pas par terre).
        public bool Ramasse => ramasse;

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (ramasse) return "";
            var panier = mains.Inventaire.EnMain as Panier;
            if (!panier) return "Un œuf par terre : il faut un panier pour le ramasser";
            if (panier.Plein) return $"Panier plein ({panier.Oeufs}/{panier.Contenance})";
            peutAgir = true;
            return "Ramasser l'œuf";
        }

        public void Interagir(Mains mains)
        {
            if (!ramasse && mains.Inventaire.EnMain is Panier panier && panier.Recevoir(gameObject)) ramasse = true;
        }
    }
}
