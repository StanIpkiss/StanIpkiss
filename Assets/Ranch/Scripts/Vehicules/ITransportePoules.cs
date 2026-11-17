using UnityEngine;

namespace Ranch
{
    // Un véhicule qui transporte des poules (la benne du pick-up, la remorque) : la poule tenue dans les bras s'y met avec [E]
    // (voir Interaction) ; elle s'y tient immobile, et on la reprend en la visant. La benne du pick-up : BennePoules.cs.
    public interface ITransportePoules
    {
        // Le corps du véhicule : les poules ne le gênent pas, et il ne les gêne pas.
        Collider CorpsDuVehicule { get; }
        // Une poule reprise dans les bras (ou détruite) : sa place se libère.
        void RetirerPoule(Poule poule);
    }
}
