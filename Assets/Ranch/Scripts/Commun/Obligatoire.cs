using System;

namespace Ranch
{
    // Un lien qui doit être rempli (dans la scène ou le prefab) : le vérificateur du projet (Ranch > Outils > Vérifier le projet) signale
    // ceux qui sont vides. À mettre sur un [SerializeField] dont le script ne peut pas se passer.
    [AttributeUsage(AttributeTargets.Field)]
    public class ObligatoireAttribute : Attribute { }
}
