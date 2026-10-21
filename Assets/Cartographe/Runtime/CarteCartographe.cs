using UnityEngine;

namespace Cartographe
{
    // La racine d'une carte générée : tout ce que le Cartographe pose est dessous, il ne touche jamais au reste de la
    // scène. Garde le dernier carte.json appliqué : c'est la référence pour ne changer que ce que Claude a changé, et
    // laisser en place ce que tu as déplacé à la main.
    public class CarteCartographe : MonoBehaviour
    {
        public string nom;
        [HideInInspector] public string derniereCarteAppliquee;
    }
}
