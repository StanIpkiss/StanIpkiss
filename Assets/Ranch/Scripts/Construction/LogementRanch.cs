using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un bâtiment où dorment des hommes (essai du ranch dans la forêt, 2026-12-29) : ses lits comptent dans ceux du ranch. Posé en jeu par le chantier fini.
    public class LogementRanch : MonoBehaviour
    {
        static readonly List<LogementRanch> tous = new List<LogementRanch>();
        public static IReadOnlyList<LogementRanch> Tous => tous;
        public int Lits { get; set; }
        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);
    }
}
