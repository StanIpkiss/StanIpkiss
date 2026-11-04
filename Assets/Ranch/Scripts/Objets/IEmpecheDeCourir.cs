namespace Ranch
{
    // Un objet qui, tenu en main, empêche le joueur de sprinter (Joueur) : la longe (Benjamin, 2026-10-29 : « le joueur ne doit pas pouvoir courir avec la
    // longe en main »). Il marche, il ne court pas.
    public interface IEmpecheDeCourir
    {
        bool EmpecheDeCourir { get; }
    }
}
