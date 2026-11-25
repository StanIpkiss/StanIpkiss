using UnityEngine;

namespace Ranch
{
    // Un véhicule EXPOSÉ à vendre, garé sur le parking d'un concessionnaire (2026-11-14, Beckwood Trucks) : on le voit, on ne peut pas
    // s'en servir (monter, atteler, remplir…) tant qu'il n'est pas acheté. Acheté (Boutique), ce composant est retiré : le véhicule est au
    // joueur, là où il est garé. Interaction ne propose rien sur un véhicule en vitrine (VehiculeEnVitrine.Bloque).
    [DisallowMultipleComponent]
    public class VehiculeEnVitrine : MonoBehaviour
    {
        // La dernière cible interrogée et sa réponse (Bloque est appelée chaque image sur la même cible visée). Un composant de vitrine
        // n'est jamais ajouté en jeu (seulement retiré à l'achat) : « pas en vitrine » reste vrai ; « en vitrine » est revérifié dès que
        // le composant a disparu.
        static Component derniereCible;
        static VehiculeEnVitrine derniereVitrine;
        static bool derniereSansVitrine;

        // La cible visée appartient-elle à un véhicule encore en vitrine ?
        public static bool Bloque(IInteractif cible)
        {
            if (!(cible is Component c) || !c || c is Bovin) return false;   // (une bête chargée dans une remorque : on peut toujours la prendre)
            if (derniereCible == c && (derniereSansVitrine || derniereVitrine)) return !derniereSansVitrine;
            derniereCible = c;
            derniereVitrine = c.GetComponentInParent<VehiculeEnVitrine>(true);
            derniereSansVitrine = !derniereVitrine;
            return derniereVitrine;
        }
    }
}
