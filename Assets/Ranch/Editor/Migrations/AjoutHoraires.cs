using UnityEditor;

namespace Ranch.Editeur
{
    // Migration : les heures d'ouverture (HorairesOuverture) sur tous les commerçants des scènes générées
    // (voir DonnerHorairesAuxCommercants). Des horaires déjà posés ne sont jamais touchés.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Ajouter les horaires aux commerçants")]
        public static void AjouterHorairesAuxScenes() =>
            ModifierScenesGenerees("horaires des commerçants (composant HorairesOuverture : ouverture, fermeture, ouvert à minuit)",
                _ => DonnerHorairesAuxCommercants());
    }
}
