using UnityEngine;

namespace Ranch
{
    // Le lit du joueur : [E] pour dormir jusqu'au matin du jour suivant. L'écran de la nuit montre
    // l'argent gagné dans la journée qui se termine. On ne se couche pas les mains prises (bête, brouette…).
    public class Lit : MonoBehaviour, IInteractif
    {
        [SerializeField] Temps temps;
        [SerializeField] Argent argent;
        [SerializeField] MenuBilanJournee bilan;

        void Awake()
        {
            if (!temps) temps = FindAnyObjectByType<Temps>();
            if (!argent) argent = FindAnyObjectByType<Argent>();
            if (!bilan) bilan = FindAnyObjectByType<MenuBilanJournee>(FindObjectsInactive.Include);
            if (!temps || !argent || !bilan)
                Debug.LogError($"Ranch : le lit n'a pas trouvé {(!temps ? "l'horloge (Temps) " : "")}{(!argent ? "l'argent " : "")}" +
                               $"{(!bilan ? "l'écran du bilan (MenuBilanJournee)" : "")} : on ne peut pas y dormir.", this);
        }

        bool Pret => temps && argent && bilan;

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (!Pret) return "Le lit n'est pas branché (voir la console)";
            if (mains.BeteMenee) return $"Les mains sont prises par le licol de {mains.BeteMenee.Nom}";
            if (mains.Brouette) return "Lâche la brouette avant de dormir";
            if (mains.Pancarte) return "Remets la pancarte sur son poteau avant de dormir";
            if (mains.Tuyau) return "Range le tuyau de la citerne avant de dormir";
            peutAgir = true;
            return $"Dormir jusqu'au matin (il est {temps.HeureAffichee})";
        }

        public void Interagir(Mains mains)
        {
            if (!Pret) return;
            // L'écran s'ouvre d'abord : s'il échoue, la journée n'a pas changé.
            int gagne = argent.BilanJournee;
            bilan.Ouvrir(gagne, temps.JoursEcoules + 1, mains);
            argent.FinirJournee();
            temps.Dormir();
        }
    }
}
