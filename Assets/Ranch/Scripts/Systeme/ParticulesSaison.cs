using UnityEngine;

namespace Ranch
{
    // Un système de particules qui ne tourne qu'en une saison (les feuilles d'automne) : à la fin de la saison, il cesse d'émettre et ce qui est en l'air finit de tomber.
    [RequireComponent(typeof(ParticleSystem))]
    public class ParticulesSaison : MonoBehaviour
    {
        [SerializeField] SaisonDuJeu saison = SaisonDuJeu.Automne;

        ParticleSystem particules;

        void Awake() => particules = GetComponent<ParticleSystem>();

        void Update()
        {
            bool actif = Saison.Actuelle == saison;
            if (actif && !particules.isEmitting) particules.Play();
            else if (!actif && particules.isEmitting) particules.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
