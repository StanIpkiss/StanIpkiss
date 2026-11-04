using UnityEngine;

namespace Ranch
{
    // Un enclos où se travaille un cheval (le rond de débourrage, la carrière) : sa pancarte (PancarteRond) y cherche les chevaux, et la fiche se raccroche
    // quand le cheval en sort.
    public interface IEnclos
    {
        // Ce point (au sol) est dans l'enclos.
        bool Contient(Vector3 point);
    }
}
