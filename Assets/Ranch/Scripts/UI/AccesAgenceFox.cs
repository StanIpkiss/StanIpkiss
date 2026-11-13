using UnityEngine;

namespace Ranch
{
    // La « boutique » de la SECRÉTAIRE des Fox (prefab SecretaireFox, 2026-11-12, Benjamin : « la carte ne s'ouvre plus à la porte ; un
    // personnage pour avoir un dialogue et ouvrir la carte ») : ouvre la carte de l'agence la plus proche d'elle (MenuAgenceFox, sur
    // l'accueil de l'agence, qui garde la carte dessinée et les réglages). Sur son prefab avec VendeurMenu : sans dialogue, [E] ouvre la
    // carte ; avec un dialogue (sa fiche), elle parle, et la carte s'ouvre par « Ouvrir sa boutique » ou « Ouvrir la carte de l'agence ».
    public class AccesAgenceFox : MenuPnj
    {
        protected override bool OuvrirAilleurs(HorairesOuverture horairesDuCommerce)
        {
            MenuAgenceFox.OuvrirLaPlusProche(transform.position, mains);
            return true;
        }

        protected override bool Rafraichir() => false;
    }
}
