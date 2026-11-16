using UnityEngine;

namespace Ranch
{
    // Un SOL : on marche et on roule dessus, ce n'est pas un obstacle (2026-11-16, Benjamin : « ajoute des collisions au pack de route,
    // les PNJ traversent les routes, les trottoirs »). Posé avec le collider des rubans et jonctions de route : le chemin à pied (Chemin)
    // ne le prend pas pour un mur, même dans une rue en pente (sa grille est à la hauteur du départ) ; les pieds, eux, s'y posent.
    public class SolMarchable : MonoBehaviour
    {
    }
}
