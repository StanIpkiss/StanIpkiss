using UnityEngine;

namespace Ranch
{
    // L'ÉTAL DE TA BOUCHERIE (2026-12-02, prototype du marché de la viande : MarcheViande, Docs/MarcheViande.md) : devant sa porte, côté rue.
    // Une bête menée au licol, [E] « Mettre … à l'étal » : sa viande (poids × rendement) entre dans le stock de ta boucherie, qui la vend au
    // détail à ses clients. Les morceaux posés dessus montrent le stock (MarcheViande les allume).
    public class EtalViande : MonoBehaviour, IInteractif
    {
        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            var marche = MarcheViande.Instance;
            var bete = mains ? mains.BeteMenee : null;
            if (!marche || !bete) return null;
            peutAgir = true;
            return $"Mettre {bete.Nom} à l'étal ({marche.KgDe(bete):0} kg de viande)";
        }

        public void Interagir(Mains mains)
        {
            var marche = MarcheViande.Instance;
            var bete = mains ? mains.BeteMenee : null;
            if (marche && bete) marche.MettreALEtal(bete);
        }
    }
}
