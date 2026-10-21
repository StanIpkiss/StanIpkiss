using UnityEngine;

namespace Ranch
{
    // Le tutoriel et les horaires des magasins : s'il est trop tard (le magasin est fermé), la consigne devient « Aller dormir » : le lit
    // fait passer la nuit, et le matin les magasins sont ouverts (voir EtapeAchat et EtapeVendreOeufs).
    public static class HorairesTutoriel
    {
        public const string ConsigneDormir = "Aller dormir [E]";

        // Ce marchand est-il fermé à cette heure ?
        public static bool Ferme(Transform vendeur)
        {
            var horaires = vendeur ? vendeur.GetComponentInParent<HorairesOuverture>() : null;
            return horaires && !horaires.Ouvert;
        }

        // Où se trouve le lit (null : aucun dans la scène).
        public static Vector3? PositionDuLit()
        {
            var lit = Object.FindFirstObjectByType<Lit>();
            return lit ? lit.transform.position : (Vector3?)null;
        }
    }
}
