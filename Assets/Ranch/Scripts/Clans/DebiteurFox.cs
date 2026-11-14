using UnityEngine;

namespace Ranch
{
    // Un HABITANT qui doit de l'argent aux Fox (service « Faire payer des habitants », Docs/ContratFox.md, 2026-11-13). Le prefab
    // (HabitantDebiteurFox, Ranch > PNJ ; liste ReglagesRanch > Contrat des Fox > habitantsDebiteursFox) est posé par le CONTRAT devant
    // une MAISON tirée au hasard dans le quartier résidentiel (Benjamin : « prends une maison au hasard pour la mission ») quand la
    // secrétaire donne les services. Tout se passe dans SON dialogue (cartes « Les Fox ») : le joueur le fait payer, porte la somme POUR
    // les Fox (pas dans son argent : il ne peut pas la garder) et la remet au patron ; c'est là que le service compte.
    public class DebiteurFox : MonoBehaviour
    {
        [Tooltip("Ce qu'il doit aux Fox ($). Le joueur le récupère et le rapporte au patron.")]
        [SerializeField, Min(0)] int somme = 300;

        [Tooltip("Lecture : la maison du contrat où il habite (-1 : pas posé par le contrat, il ne doit rien).")]
        [SerializeField] int maison = -1;

        public int Somme => somme;
        public int Maison => maison;

        // A-t-il encore une dette envers les Fox (posé par le contrat, pas encore payé) ?
        public bool Doit => maison >= 0 && !ContratFox.MaisonPayee(maison);
        public bool APaye => maison >= 0 && ContratFox.MaisonPayee(maison);

        public void Habiter(int numeroMaison) => maison = numeroMaison;

        // Le débiteur du PNJ à qui l'on parle (posé sur lui ou sur ce qui le porte).
        public static DebiteurFox De(Transform pnj)
        {
            if (!pnj) return null;
            var d = pnj.GetComponentInParent<DebiteurFox>();
            if (d) return d;
            var racine = DialoguePnj.RacineDe(pnj);
            return racine ? racine.GetComponentInChildren<DebiteurFox>(true) : null;
        }
    }
}
