using UnityEngine;

namespace Ranch
{
    // Là où l'on attrape le tuyau de la citerne : son support (rangé) ou son bout (posé au sol, dans la source ou la citerne d'un abreuvoir).
    public class PoigneeTuyau : MonoBehaviour, IInteractif
    {
        [SerializeField] TuyauCiterne tuyau;
        [Tooltip("Coché : le support sur la citerne (on y prend le tuyau rangé). Décoché : le bout du tuyau.")]
        [SerializeField] bool support;

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (support && tuyau.Sorti)
                return tuyau.DansSource ? "Le tuyau est dans la source"
                    : tuyau.AbreuvoirBranche ? "Le tuyau est dans la citerne de l'abreuvoir" : "Le tuyau est sorti";
            string refus = tuyau.Refus(mains);
            if (refus != null) return refus;
            peutAgir = true;
            if (support) return "Prendre le tuyau";
            return tuyau.DansSource ? "Sortir le tuyau de la source"
                : tuyau.AbreuvoirBranche ? "Sortir le tuyau de la citerne" : "Reprendre le tuyau";
        }

        public void Interagir(Mains mains) => tuyau.Prendre(mains);
    }
}
