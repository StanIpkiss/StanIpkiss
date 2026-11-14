using UnityEngine;

namespace Ranch
{
    // Un véhicule EXPOSÉ à vendre, garé sur le parking d'un concessionnaire (2026-11-14, Beckwood Trucks) : on le voit, on ne peut pas
    // s'en servir (monter, atteler, remplir…) tant qu'il n'est pas acheté. Acheté (Boutique), ce composant est retiré : le véhicule est au
    // joueur, là où il est garé. Interaction ne propose rien sur un véhicule en vitrine (VehiculeEnVitrine.Bloque).
    [DisallowMultipleComponent]
    public class VehiculeEnVitrine : MonoBehaviour
    {
        // La cible visée appartient-elle à un véhicule encore en vitrine ?
        public static bool Bloque(IInteractif cible) =>
            cible is Component c && c && c.GetComponentInParent<VehiculeEnVitrine>(true);
    }
}
