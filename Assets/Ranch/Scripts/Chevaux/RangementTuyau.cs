using UnityEngine;

namespace Ranch
{
    // L'enrouleur du poste de lavage, côté joueur : une grande zone de visée sur tout l'enrouleur.
    //  - Le tuyau est accroché : [E] le prend (comme en visant le pistolet lui-même, qu'on voit à peine).
    //  - Tuyau d'arrosage en main : [E] le range (le pistolet retourne à son crochet, le tuyau s'enroule).
    // Le joueur peut aussi laisser le tuyau par terre ([G]) ; il ne se range jamais tout seul.
    public class RangementTuyau : MonoBehaviour, IInteractif
    {
        PosteLavage poste;

        void Awake() => poste = GetComponentInParent<PosteLavage>();

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (!poste) return null;
            if (mains.Inventaire && mains.Inventaire.EnMain is TuyauArrosage)
            {
                peutAgir = true;
                return "Ranger le tuyau d'arrosage";
            }
            var tuyau = poste.Tuyau;
            return tuyau && tuyau.AuPoste ? tuyau.Decrire(mains, out peutAgir) : null;
        }

        public void Interagir(Mains mains)
        {
            if (!poste) return;
            if (mains.Inventaire && mains.Inventaire.EnMain is TuyauArrosage enMain)
            {
                mains.Inventaire.Retirer(enMain);
                enMain.RemettreAuPoste();
                return;
            }
            var tuyau = poste.Tuyau;
            if (tuyau && tuyau.AuPoste) tuyau.Interagir(mains);
        }
    }
}
