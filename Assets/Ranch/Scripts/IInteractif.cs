namespace Ranch
{
    // Contrat commun de tout ce qu'on peut viser et utiliser avec [E].
    // On passe les mains du joueur : ce qu'il tient (seau, foin) décide de ce qu'il peut faire.
    public interface IInteractif
    {
        // Texte affiché au centre de l'écran. peutAgir = false : on informe
        // (« Il te faut le seau ») sans proposer la touche.
        string Decrire(Mains mains, out bool peutAgir);

        void Interagir(Mains mains);
    }
}
