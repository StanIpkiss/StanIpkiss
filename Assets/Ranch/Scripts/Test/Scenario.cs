#if UNITY_EDITOR
using System.Collections;

namespace Ranch.Tests
{
    // Un scénario de test automatique (voir Docs/Tests.md) : une classe qui hérite de Scenario, rangée dans Scripts/Test/Scenarios/, est trouvée toute seule.
    // `Jouer` s'exécute en Play, dans un monde vide que le scénario remplit avec le Banc (sol, prefabs, caméras, touches simulées), et
    // note ce qu'il mesure et ce qu'il vérifie : tout finit dans le rapport (Logs/Tests/derniere/).
    public abstract class Scenario
    {
        public virtual string Nom => GetType().Name;
        // Ce que le scénario vérifie, en une phrase (écrit dans le rapport).
        public abstract string Description { get; }
        // Durée maximale (secondes de jeu) avant d'être déclaré bloqué.
        public virtual float DureeMax => 60f;
        public abstract IEnumerator Jouer(Banc banc);
    }
}
#endif
