using UnityEngine;

namespace Cartographe
{
    // Un objet posé par le Cartographe (fenêtre Window > Cartographe). Son identifiant est celui de carte.json :
    // c'est par lui qu'on en parle dans les retours à Claude. Verrouillé : tu l'as validé, carte.json ne peut plus
    // le déplacer ni le remplacer.
    public class ElementCarte : MonoBehaviour
    {
        public string id;
        public string type;
        public string etiquette;
        [TextArea] public string note;
        [Tooltip("Validé : carte.json ne peut plus le déplacer ni le remplacer.")]
        public bool verrouille;
    }
}
