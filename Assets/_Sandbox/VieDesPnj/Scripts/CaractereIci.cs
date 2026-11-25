using UnityEngine;

namespace Ranch
{
    // Le caractère d'UN PNJ posé dans la scène, à la place de celui de sa fiche (un figurant sans fiche, ou un essai : plusieurs PNJ d'une
    // même fiche avec des caractères différents). Voir CaracterePnj.
    public class CaractereIci : MonoBehaviour
    {
        [SerializeField] CaracterePnj caractere = new CaracterePnj();

        [Header("Lecture")]
        [Tooltip("Ses chances, s'il voit un délit.")]
        [SerializeField] string chancesTemoin;

        public CaracterePnj Caractere => caractere;

        public void Regler(int civisme, int peur, int temperament)
        {
            caractere.civisme = civisme;
            caractere.peur = peur;
            caractere.temperament = temperament;
            OnValidate();
        }

        public void ReglerLoyaute(int loyaute) => caractere.loyaute = Mathf.Clamp(loyaute, 0, 100);

        void OnValidate() => chancesTemoin = caractere.TexteChances();
    }
}
