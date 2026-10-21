using UnityEngine;

namespace Ranch
{
    // La suite du tutoriel (carte principale), dernière étape : la fin. Un message sous la boussole quelques secondes (« à toi de jouer »),
    // puis le tutoriel est fini. Plus tard : un dialogue de Stanley.
    public class EtapeFinSuite : EtapeAvecStanley
    {
        [Header("La fin")]
        [Tooltip("Secondes pendant lesquelles le message reste affiché.")]
        [SerializeField, Min(1f)] float duree = 6f;

        float debut;

        protected override void Debloquer()
        {
            debut = Time.time;
        }

        protected override bool Reussie() => Commencee && Time.time - debut >= duree;

        protected override string Mission => "Fin du tutoriel";

        protected override Vector3 But => joueur.transform.position;
    }
}
