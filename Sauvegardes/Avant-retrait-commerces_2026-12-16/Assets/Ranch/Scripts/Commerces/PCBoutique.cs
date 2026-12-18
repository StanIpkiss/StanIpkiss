using UnityEngine;

namespace Ranch
{
    // Le PETIT PC d'une boutique, sur le comptoir à côté de la caisse (2026-11-29, Benjamin : « un petit PC pour gérer le local lui-même,
    // pas tous les locaux : c'est différent du PC du joueur chez lui ») : [E] ouvre EcranBoutique, qui ne gère QUE ce commerce. Il ne
    // s'allume qu'une fois le commerce au joueur.
    public class PCBoutique : MonoBehaviour, IInteractif
    {
        [SerializeField] CommerceAVendre commerce;

        void Awake() { if (!commerce) commerce = GetComponentInParent<CommerceAVendre>(); }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = commerce && commerce.Achete && !EcranBoutique.Ouvert;
            return commerce && commerce.Achete ? "Gérer la boutique" : null;
        }

        public void Interagir(Mains mains)
        {
            if (commerce && commerce.Achete) EcranBoutique.Ouvrir(mains, commerce);
        }
    }
}
