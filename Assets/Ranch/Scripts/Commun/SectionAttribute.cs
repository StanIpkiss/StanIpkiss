using UnityEngine;

namespace Ranch
{
    // Début d'une section repliable dans l'Inspector (remplace [Header]).
    // Dessinée par ReglagesRanchEditeur : tous les champs suivants, jusqu'à la
    // prochaine section, se replient sous ce titre.
    public class SectionAttribute : PropertyAttribute
    {
        public readonly string titre;

        public SectionAttribute(string titre)
        {
            this.titre = titre;
        }
    }
}
