using UnityEngine;

namespace Ranch
{
    // Ce qu'un lasso peut attraper : un bœuf du ranch (mené ensuite comme au licol), un taureau sauvage (qui se débat
    // avant d'être maîtrisé)… Le lasso s'en sert sans savoir ce que c'est.
    public interface ICibleLasso
    {
        Transform transform { get; }
        string Nom { get; }
        // Libre d'être attrapée maintenant (pas déjà menée, ni dans une benne…).
        bool PeutEtreAttrapee { get; }
        // La boucle s'est refermée sur elle : vrai si elle est prise.
        bool Attraper(Mains mains, Lasso lasso);
        // Toujours au bout de ce lasso ? Faux : lâchée, vendue, libérée… la corde revient.
        bool TenueAuLasso(Mains mains, Lasso lasso);
        // Clic droit : on lui enlève le lasso.
        void EnleverLeLasso(Mains mains);
    }
}
