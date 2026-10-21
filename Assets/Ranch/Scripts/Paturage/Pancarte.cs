using UnityEngine;

namespace Ranch
{
    // La pancarte accrochée à la clôture d'un pâturage ou au grillage d'un poulailler. [E] : on la prend en main ; elle
    // apparaît devant le joueur, verticale, avec ses bêtes (ou ses poules) écrites dessus (FichePancarte). Le joueur
    // ne bouge plus tant qu'il la lit ; [E] la raccroche (voir Interaction).
    public class Pancarte : MonoBehaviour, IInteractif
    {
        [Tooltip("Le pâturage de la pancarte (vide pour un poulailler).")]
        [SerializeField] Paturage paturage;
        [Tooltip("Le poulailler de la pancarte (vide pour un pâturage).")]
        [SerializeField] Poulailler poulailler;
        [Tooltip("Le panneau accroché, caché pendant qu'on le tient.")]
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
            if (!fiche) return null;
            peutAgir = true;
            return poulailler
                ? $"Prendre la pancarte ({poulailler.NombreDePoules} / {poulailler.MaxPoules} poules)"
                : $"Prendre la pancarte ({paturage.Occupants} / {paturage.CapaciteBetes} bêtes)";
        }

        public void Interagir(Mains mains)
        {
            porteur = mains;
            mains.Pancarte = this;
            panneau.gameObject.SetActive(false);
            if (poulailler) fiche.Afficher(poulailler);
            else fiche.Afficher(paturage);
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
