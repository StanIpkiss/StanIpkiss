namespace Ranch.Editeur
{
    public static partial class ConstructeurScene
    {
        // Distance (m) hors de la zone jouable finale de la carte principale (celle des passes de relief : carré du milieu, coins du sud,
        // désert, vallée de l'ouest, nord des Fox) : positive dehors, négative dedans. Les murs invisibles sont 18 m plus loin que le bord.
        // Pour les outils hors des passes (2026-12-08 : comparaison du rendu, faux arbres des collines « là où le joueur ne peut pas aller »).
        internal static float DistanceHorsZoneJouable(float x, float z) => HorsZoneFinale(x, z);
    }
}
