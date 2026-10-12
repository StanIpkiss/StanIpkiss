using UnityEngine;

namespace Ranch
{
    // Ce qui peut recevoir la nourriture lâchée par la fourche (brouette, benne
    // de la camionnette). Une seule nourriture à la fois.
    public interface IReceptacleFoin
    {
        Lot Contenu { get; }
        float CapacitePlace { get; }

        // Le point (foin sur la fourche) est-il au-dessus de l'ouverture ?
        bool EstAuDessus(Vector3 point);

        // Retourne la quantité réellement entrée (0 si autre nourriture ou plein).
        float Recevoir(Nourriture nourriture, float quantite, float age);
    }
}
