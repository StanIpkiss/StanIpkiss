using UnityEngine;

namespace Ranch
{
    // Un PNJ qui vend quelque chose (terrains, bêtes) : [E] ouvre son menu.
    public class VendeurMenu : MonoBehaviour, IInteractif
    {
        [SerializeField] MenuPnj menu;
        [Tooltip("Texte de l'invite quand on le regarde.")]
        [SerializeField] string invite = "Acheter";

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = true;
            return invite;
        }

        public void Interagir(Mains mains) => menu.Ouvrir(mains, GetComponentInParent<HorairesOuverture>());
    }
}
