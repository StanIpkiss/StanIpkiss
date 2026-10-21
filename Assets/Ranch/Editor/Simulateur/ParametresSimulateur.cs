using UnityEngine;

namespace Ranch.Editeur.Simulation
{
    // L'asset qui garde les paramètres du simulateur d'économie (départ, durée des gestes, stratégies), réglé dans la
    // fenêtre « Ranch > Simulateur d'économie ». Les valeurs du jeu, elles, sont relues à chaque lancement.
    public class ParametresSimulateur : ScriptableObject
    {
        public ParametresSimulation parametres = new ParametresSimulation();
    }
}
