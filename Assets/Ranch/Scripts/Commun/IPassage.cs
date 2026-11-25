namespace Ranch
{
    // Ce qui ferme l'entrée d'un enclos et qu'un employé peut ouvrir et refermer : la barrière d'un pâturage ou d'un poulailler (Barriere),
    // la porte d'un box (PorteBox).
    public interface IPassage
    {
        bool Ouverte { get; }
        void Ouvrir();
        void Fermer();
    }
}
