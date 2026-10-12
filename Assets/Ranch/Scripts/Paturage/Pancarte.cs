using UnityEngine;

namespace Ranch
{
    // La pancarte à l'entrée d'un pâturage. [E] : on la prend en main ; elle apparaît devant
    // le joueur, verticale, avec les bêtes de l'enclos écrites dessus (FichePancarte). Le joueur
    // ne bouge plus tant qu'il la lit ; [E] la remet sur son poteau (voir Interaction).
    public class Pancarte : MonoBehaviour, IInteractif
    {
        [SerializeField] Paturage paturage;
        [Tooltip("Le panneau sur le poteau, caché pendant qu'on le tient.")]
        [SerializeField] Transform panneau;
        [SerializeField] FichePancarte fiche;

        Mains porteur;

        void Awake()
        {
            if (!fiche) fiche = FindAnyObjectByType<FichePancarte>(FindObjectsInactive.Include);
        }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (mains.Recipient.EnMain) return mains.LibererRecipient;
            if (mains.Brouette) return mains.LibererBrouette;
            if (mains.BeteMenee) return $"Les mains sont prises par le licol de {mains.BeteMenee.Nom}";
            peutAgir = true;
            return $"Prendre la pancarte ({paturage.Occupants} / {paturage.CapaciteBetes} bêtes)";
        }

        public void Interagir(Mains mains)
        {
            porteur = mains;
            mains.Pancarte = this;
            panneau.gameObject.SetActive(false);
            fiche.Afficher(paturage);
        }

        public void Remettre()
        {
            if (!porteur) return;
            porteur.Pancarte = null;
            porteur = null;
            panneau.gameObject.SetActive(true);
            fiche.Cacher();
        }
    }
}
