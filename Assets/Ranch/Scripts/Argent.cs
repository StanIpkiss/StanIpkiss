using UnityEngine;

namespace Ranch
{
    // Le porte-monnaie du joueur : alimenté par les ventes de bêtes, dépensé chez le marchand.
    // Somme de départ : ReglagesRanch (argentDepart). En Play, le solde se modifie aussi ici.
    // Il compte aussi l'argent gagné (moins l'argent dépensé) depuis le début de la journée.
    public class Argent : MonoBehaviour
    {
        [SerializeField] ReglagesRanch reglages;
        [Tooltip("Si 0 ou plus : remplace l'argent de départ des réglages pour cette scène (bac à sable).")]
        [SerializeField] int argentDepartScene = -1;
        [Tooltip("Argent actuel du joueur (modifiable en Play pour tester).")]
        [SerializeField] int solde;

        int bilanJournee;

        public int Solde => solde;
        public int BilanJournee => bilanJournee;

        // Dans Awake : prêt avant le Start de tous ceux qui paient ou encaissent.
        void Awake()
        {
            solde = argentDepartScene >= 0 ? argentDepartScene : reglages.argentDepart;
        }

        public void Restaurer(int montant, int bilan = 0)
        {
            solde = montant;
            bilanJournee = bilan;
        }

        public void Ajouter(int montant)
        {
            solde += montant;
            bilanJournee += montant;
        }

        // Un prêt (Walt dans le tutoriel) : de l'argent en plus, mais pas gagné, donc hors du bilan de la journée.
        public void Preter(int montant) => solde += montant;

        // Retourne faux (et ne dépense rien) s'il n'y a pas assez.
        public bool Depenser(int montant)
        {
            if (solde < montant) return false;
            solde -= montant;
            bilanJournee -= montant;
            return true;
        }

        // Fin de la journée : ce qu'elle a rapporté, et le compte repart à zéro pour la suivante.
        public int FinirJournee()
        {
            int bilan = bilanJournee;
            bilanJournee = 0;
            return bilan;
        }
    }
}
