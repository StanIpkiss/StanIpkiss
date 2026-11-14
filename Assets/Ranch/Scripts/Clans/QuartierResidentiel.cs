using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Le QUARTIER RÉSIDENTIEL des Fox, lu dans la scène (fait par ConstructeurQuartiers) : le groupe « Quartier résidentiel », un « Lot » par
    // maison. Dans le repère d'un lot : la maison au milieu, façade vers la rue (+Z), sa porte en (−2, 0, 4), le chemin, l'allée du garage
    // en (5, 0, 5,75) avec parfois une voiture garée en (5, 0, 6,8), le trottoir vers z 10,3. Servi aux missions (une maison au hasard).
    public static class QuartierResidentiel
    {
        public const string NomGroupe = "Quartier résidentiel";
        static readonly Vector3 PorteLocale = new Vector3(-2f, 0f, 4f);
        static readonly Vector3 VoitureLocale = new Vector3(5f, 0f, 6.8f);
        static readonly Vector3 TrottoirLocal = new Vector3(0f, 0f, 10.3f);

        // Les maisons, dans l'ordre de la scène (un numéro stable pour la sauvegarde).
        public static List<Transform> Lots()
        {
            var lots = new List<Transform>();
            var quartier = GameObject.Find(NomGroupe);
            if (!quartier) return lots;
            foreach (Transform t in quartier.transform)
                if (t.name.StartsWith("Lot")) lots.Add(t);
            return lots;
        }

        public static Transform Lot(int numero)
        {
            var lots = Lots();
            return numero >= 0 && numero < lots.Count ? lots[numero] : null;
        }

        // Sur le porche, devant la porte d'entrée (la « Porte » de la maison, sinon sa place dans le modèle), au sol.
        public static Vector3 DevantPorte(Transform lot)
        {
            Vector3 porte = lot.TransformPoint(PorteLocale);
            foreach (var t in lot.GetComponentsInChildren<Transform>())
                if (t.name == "Porte") { porte = t.position; break; }
            return AuSol(porte + lot.forward * 0.9f, lot.position.y);
        }

        // Sur le trottoir devant la maison (un promeneur y passe).
        public static Vector3 Trottoir(Transform lot) => AuSol(lot.TransformPoint(TrottoirLocal), lot.position.y);

        // La voiture garée dans l'allée de cette maison (un modèle de décor posé là par le générateur), sinon null.
        public static Transform VoitureGaree(Transform lot)
        {
            var place = lot.TransformPoint(VoitureLocale);
            foreach (Transform enfant in lot)
            {
                if (Vector3.ProjectOnPlane(enfant.position - place, Vector3.up).sqrMagnitude > 0.25f) continue;
                if (enfant.GetComponentInChildren<Renderer>()) return enfant;
            }
            return null;
        }

        public static Vector3 AuSol(Vector3 point, float repli)
        {
            if (Physics.Raycast(point + Vector3.up * 3f, Vector3.down, out var sol, 6f, ~0, QueryTriggerInteraction.Ignore)) point.y = sol.point.y;
            else point.y = repli;
            return point;
        }
    }
}
