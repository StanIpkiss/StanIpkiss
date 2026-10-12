using UnityEngine;

namespace Ranch
{
    // La voiture citerne : un véhicule (voir Vehicule) qui porte une cuve (voir Citerne), un tuyau
    // (voir TuyauCiterne) et une pompe (voir BoutonPompe). On ne part pas avec le tuyau déroulé.
    public class VoitureCiterne : Vehicule
    {
        [SerializeField] TuyauCiterne tuyau;

        protected override string Refus(Mains mains)
        {
            if (tuyau && tuyau.Sorti) return "Range d'abord le tuyau de la citerne";
            return base.Refus(mains);
        }
    }
}
