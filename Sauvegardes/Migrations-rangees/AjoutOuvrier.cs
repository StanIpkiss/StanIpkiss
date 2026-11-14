using System.Collections.Generic;
using UnityEditor;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer : une scène qui a déjà un employé est laissée telle quelle) : crée le prefab
    // Employes/Ouvrier s'il n'existe pas et en pose un dans le niveau 1 et le bac à sable, à quelques pas devant le point
    // de départ du joueur, et dans la carte principale, en ville devant le diner (on peut ensuite le déplacer : là où il
    // est posé, c'est chez lui). Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        public static void AjouterOuvrier()
        {
            var reglages = ChargerOuCreerReglages();
            ModifierScenesGenerees("ouvrier à embaucher ajouté", chemin =>
            {
                var faits = new List<string>();
                if (chemin != CheminNiveau1 && chemin != CheminBacASable && chemin != CheminCartePrincipale) return faits;
                if (UnityEngine.Object.FindAnyObjectByType<Employe>(UnityEngine.FindObjectsInactive.Include)) return faits;
                if (chemin == CheminCartePrincipale) AjouterOuvrierEnVille(reglages);
                else AjouterOuvrierPresDuJoueur(reglages);
                if (UnityEngine.Object.FindAnyObjectByType<Employe>(UnityEngine.FindObjectsInactive.Include)) faits.Add("ouvrier posé");
                return faits;
            });
        }
    }
}
