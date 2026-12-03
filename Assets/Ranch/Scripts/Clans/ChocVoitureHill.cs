using UnityEngine;

namespace Ranch
{
    // Sur la voiture d'une patrouille des Hill (posé par PatrouilleClan.Lancer, 2026-12-03, Benjamin : « quand je tape dans la voiture, ils
    // essaient de m'écraser ; il faut qu'ils descendent et m'attaquent ») : un choc du joueur ou de SA voiture (au-delà de 1,5 m/s) prévient
    // la patrouille (PatrouilleClan.Percutee).
    public class ChocVoitureHill : MonoBehaviour
    {
        public PatrouilleClan patrouille;
        float dernier;

        void OnCollisionEnter(Collision choc)
        {
            if (!patrouille || Time.time - dernier < 1f || choc.relativeVelocity.magnitude < 1.5f) return;
            var joueur = Joueur.Actuel;
            if (!joueur) return;
            var mains = joueur.GetComponent<Mains>();
            var c = choc.collider;
            bool duJoueur = c.GetComponentInParent<Joueur>() || (mains && mains.Vehicule && c.transform.IsChildOf(mains.Vehicule.transform));
            if (!duJoueur) return;
            dernier = Time.time;
            patrouille.Percutee(choc.relativeVelocity.magnitude);
        }
    }
}
