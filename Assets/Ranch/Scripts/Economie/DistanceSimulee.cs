using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LA DISTANCE D'UN LIEU DANS UNE SCÈNE D'ESSAI (2026-12-07, la scène de la progression) : la scène est petite (tous les clients à quelques
    // dizaines de mètres), mais les commandes classent leurs missions par la distance au ranch (moins de 250 m : 1★, jusqu'à 500 m : 2★,
    // au-delà : 3★) et en tirent le délai et le prix. Posé sur un lieu (un bâtiment, une maison, un acheteur), il dit « ce lieu compte
    // comme s'il était à X m du ranch » : les commandes d'œufs et de bêtes prennent ce chiffre au lieu de la vraie distance.
    // Il n'y en a dans aucune scène du jeu : la carte principale garde ses vraies distances.
    public class DistanceSimulee : MonoBehaviour
    {
        [Tooltip("La distance au ranch que ce lieu compte (m) : moins de 250 m = missions 1★, de 250 à 500 m = 2★, plus = 3★.")]
        [SerializeField, Min(0f)] float metres = 300f;

        static readonly List<DistanceSimulee> toutes = new List<DistanceSimulee>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => toutes.Clear();

        // Vrai s'il y en a dans la scène (sinon personne n'en cherche : rien ne change sur la carte).
        public static bool Actives => toutes.Count > 0;

        void OnEnable() { if (!toutes.Contains(this)) toutes.Add(this); }
        void OnDisable() => toutes.Remove(this);

        // La distance simulée de ce lieu (sur lui ou un de ses parents) ; faux : pas de distance simulée.
        public static bool De(Transform lieu, out float metres)
        {
            metres = 0f;
            if (!Actives || !lieu) return false;
            var d = lieu.GetComponentInParent<DistanceSimulee>();
            if (!d) return false;
            metres = d.metres;
            return true;
        }
    }
}
