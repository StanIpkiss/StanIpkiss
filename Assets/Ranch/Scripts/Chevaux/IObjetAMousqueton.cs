namespace Ranch
{
    // Un objet qu'on accroche au cheval par un mousqueton, à la souris (MiniJeuMousqueton) : le licol, la longe. Ses réglages du geste, dans son inspecteur.
    public interface IObjetAMousqueton
    {
        // Distance (m) de la caméra à la tête, sur le côté.
        float DistanceCamera { get; }
        // Rayon (pixels à 1080 de haut) autour d'un mousqueton où un clic le saisit.
        float RayonSaisie { get; }
        // Distance (m) du mousqueton à son anneau où il se clipse en le lâchant.
        float RayonClip { get; }
        // Largeur (m) de la sangle ou de la corde : la boule du mousqueton et son cerne en suivent la taille.
        float LargeurSangle { get; }
        // Distance (m) minimale entre la peau et ce qui est dessiné ou tenu : rien n'entre dans la tête.
        float MargeTete { get; }
        // Secondes pour que la caméra passe d'un côté de la tête à l'autre.
        float DureeChangementCote { get; }
        float VolumeClip { get; }
    }
}
