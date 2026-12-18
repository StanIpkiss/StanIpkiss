using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ranch
{
    // Le porte-monnaie du joueur : alimenté par les ventes, dépensé dans les magasins. Ce n'est pas un objet de la
    // scène : tout le monde l'utilise directement (Argent.Solde, Argent.Depenser…).
    // Sommes de départ : ReglagesRanch, section Argent (partie, tutoriel, bac à sable), lues au premier usage de la partie.
    // Il compte aussi l'argent gagné (moins l'argent dépensé) depuis le début de la journée.
    public static class Argent
    {
        static int solde, bilanJournee;
        // Ce qui reste de l'argent prêté (Preter) : le dépenser n'est pas une perte du bilan, puisqu'il n'y est jamais entré.
        static int pretRestant;
        static bool pret;

        // À chaque Play, la partie repart de la somme de départ (même sans rechargement du code).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Vider() => pret = false;

        static void Preparer()
        {
            if (pret) return;
            bilanJournee = 0;
            pretRestant = 0;
            var reglages = ReglagesRanch.Charges;
            if (!reglages)
            {
                // Pas prête : on réessaiera au prochain appel (les réglages peuvent ne pas être encore chargés).
                Debug.LogError("Ranch : pas de ReglagesRanch chargé, l'argent de départ est à 0.");
                solde = 0;
                return;
            }
            pret = true;
            solde = SceneManager.GetActiveScene().name == ScenesRanch.BacASable ? reglages.argentDepartBacASable : reglages.argentDepart;
        }

        // Combien de fois le solde a été REMPLACÉ (partie chargée) : ce n'est pas un gain (l'affichage ne le fête pas).
        public static int Remplacements { get; private set; }

        public static int Solde { get { Preparer(); return solde; } }
        public static int BilanJournee { get { Preparer(); return bilanJournee; } }
        // Ce qui reste de l'argent prêté (gardé par la sauvegarde : 2026-11-17, audit — le prêt de Walt dans le tutoriel était oublié
        // au passage dans la carte, et sa dépense pesait alors sur le bilan).
        public static int PretRestant { get { Preparer(); return pretRestant; } }

        // Sauvegarde rechargée, début du tutoriel : le solde est remplacé. « resteDuPret » : ce qui reste du prêt (0 : aucun, comme
        // dans une sauvegarde d'avant le 2026-11-17).
        public static void Restaurer(int montant, int bilan = 0, int resteDuPret = 0)
        {
            pret = true;
            Remplacements++;
            solde = montant;
            bilanJournee = bilan;
            pretRestant = Mathf.Max(0, resteDuPret);
        }

        public static void Ajouter(int montant)
        {
            Preparer();
            solde += montant;
            bilanJournee += montant;
        }

        // Un prêt (Walt dans le tutoriel) : de l'argent en plus, mais pas gagné, donc hors du bilan de la journée.
        public static void Preter(int montant)
        {
            Preparer();
            solde += montant;
            pretRestant += montant;
        }

        // Rend un achat qui n'a pas pu être livré : le solde et le bilan reviennent comme avant la dépense.
        public static void Rembourser(int montant)
        {
            Preparer();
            solde += montant;
            bilanJournee += montant;
        }

        // Retourne faux (et ne dépense rien) s'il n'y a pas assez.
        public static bool Depenser(int montant)
        {
            Preparer();
            if (solde < montant) return false;
            solde -= montant;
            // D'abord l'argent prêté (hors bilan), puis le reste, qui pèse sur le bilan.
            int surLePret = Mathf.Min(pretRestant, montant);
            pretRestant -= surLePret;
            bilanJournee -= montant - surLePret;
            return true;
        }

        // Fin de la journée : ce qu'elle a rapporté, et le compte repart à zéro pour la suivante.
        public static int FinirJournee()
        {
            Preparer();
            int bilan = bilanJournee;
            bilanJournee = 0;
            return bilan;
        }
    }
}
