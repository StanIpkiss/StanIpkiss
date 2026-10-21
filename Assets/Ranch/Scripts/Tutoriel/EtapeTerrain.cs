using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La suite du tutoriel (carte principale), 1re étape : Stanley dit à John d'acheter le terrain, en visant la pancarte
    // « À VENDRE » ([E], voir PanneauTerrain). C'est la première étape de la suite : elle ne commence que si la carte s'est
    // ouverte à la fin du tutoriel (« seulementApresLeTutoriel »). Au début, John n'a plus rien dans son inventaire (il va
    // tout racheter). Réussie quand le terrain est acheté : la clôture se forme alors. [F9] : le terrain est acheté d'office.
    public class EtapeTerrain : EtapeAvecStanley
    {
        [Header("Le terrain")]
        [Tooltip("La pancarte « À VENDRE » où l'on achète le terrain : la boussole y mène.")]
        [SerializeField] PanneauTerrain panneau;
        [Tooltip("Euros donnés à John au tout début de l'étape (110 : de quoi acheter le terrain puis tout le reste).")]
        [SerializeField, Min(0)] int argentRecu = 110;

        protected override void Debloquer()
        {
            // Tout est permis dans la carte (les restrictions du tutoriel de la ferme ne la suivent pas).
            ActionsJoueur.ToutPermettre();
            ViderLInventaire();
            if (argentRecu > 0)
            {
                // Un prêt (hors du bilan de la journée) : de l'argent pour démarrer, pas un gain.
                Argent.Preter(argentRecu);
                mains.Inventaire.Annoncer($"Tu reçois {argentRecu} €");
            }
            // Assez d'argent pour le terrain : si John en a moins quand même, on lui prête la différence.
            if (panneau && !panneau.Achete)
            {
                int manque = panneau.Prix - Argent.Solde;
                if (manque > 0) Argent.Preter(manque);
            }
        }

        // John repart de zéro : l'inventaire est vidé (les objets restent cachés dans la scène : ils servent de modèles aux achats).
        void ViderLInventaire()
        {
            var inventaire = mains.Inventaire;
            // Le seau de départ est en main : on le range d'abord (sinon il resterait visible dans la main, sans case).
            if (inventaire.CaseEnMain >= 0) inventaire.Choisir(inventaire.CaseEnMain);
            foreach (var objet in new List<IObjetInventaire>(inventaire.Cases))
            {
                if (objet == null) continue;
                inventaire.Retirer(objet);
                objet.Ranger();
            }
        }

        protected override bool Reussie() => panneau && panneau.Achete;

        protected override string Mission => "Acheter le terrain [E]";

        protected override Vector3 But => panneau ? panneau.transform.position : joueur.transform.position;

        protected override void Passer()
        {
            if (panneau) panneau.AcheterGratuitement();
        }
    }
}
