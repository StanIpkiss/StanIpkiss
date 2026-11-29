using UnityEngine;

namespace Ranch
{
    // Un HABITANT des résidences qui attend des œufs des Fox (service « Livrer 6 œufs aux résidences », Docs/ContratFox.md, 2026-11-28).
    // Le prefab (HabitantOeufsFox, Ranch > PNJ ; liste ReglagesRanch > Contrat des Fox > habitantsOeufsFox) est posé par le CONTRAT sur
    // le porche d'une MAISON tirée au hasard du quartier résidentiel (une autre que celles des habitants à faire payer) quand la
    // secrétaire donne les services. Tout se passe dans SON dialogue (cartes « Les Fox ») : le joueur lui donne les ŒUFS (pas le panier,
    // Benjamin : « les œufs dans le panier se vident quand on lui donne ») ; le service compte tout de suite.
    public class ClientOeufsFox : MonoBehaviour
    {
        [Tooltip("Lecture : la maison du contrat où il habite (-1 : pas posé par le contrat, il n'attend rien).")]
        [SerializeField] int maison = -1;

        public int Maison => maison;

        // Attend-il encore ses œufs (posé par le contrat, pas encore livré) ?
        public bool Attend => maison >= 0 && !ContratFox.MaisonLivree(maison);
        public bool ALivraison => maison >= 0 && ContratFox.MaisonLivree(maison);

        public void Habiter(int numeroMaison) => maison = numeroMaison;

        // Le client du PNJ à qui l'on parle (posé sur lui ou sur ce qui le porte).
        public static ClientOeufsFox De(Transform pnj)
        {
            if (!pnj) return null;
            var c = pnj.GetComponentInParent<ClientOeufsFox>();
            if (c) return c;
            var racine = DialoguePnj.RacineDe(pnj);
            return racine ? racine.GetComponentInChildren<ClientOeufsFox>(true) : null;
        }
    }
}
