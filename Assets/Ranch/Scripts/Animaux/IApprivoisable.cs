namespace Ranch
{
    // Une espèce qui peut être sauvage (BeteSauvage, case « Sauvage ») sait ce qu'elle devient d'un état à l'autre.
    public interface IApprivoisable
    {
        // Maîtrisée au lasso : un bœuf devient une bête du ranch menée au lasso, un cheval se laisse monter…
        // Retourne ce qui reste au bout de la corde (null : la corde revient).
        ICibleLasso Apprivoiser(Mains mains);
        // Devenue sauvage (case cochée en jeu, pour tester) : elle quitte le joueur et ce qui la tenait (pâturage, selle…).
        void DevenirSauvage();
    }
}
