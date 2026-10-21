using UnityEngine;

namespace Ranch
{
    // La suite du tutoriel (carte principale), 2e étape : regarder le PC de la maison (la vue du ciel où l'on gère le ranch : déplacer ses
    // éléments, organiser, embaucher). Réussie quand John a ouvert le PC ([E]) puis l'a refermé. [F9] la passe.
    public class EtapeRegarderPC : EtapeAvecStanley
    {
        [Header("Le PC")]
        [Tooltip("Le PC de la maison du terrain.")]
        [SerializeField] PosteDeGestion poste;

        protected override void Debloquer() => ActionsJoueur.ToutPermettre();

        protected override bool Reussie() => poste && poste.AEteOuvert && !poste.Ouvert;

        protected override string Mission => poste && poste.Ouvert
            ? "Fermer le PC [E]"
            : "Regarder le PC [E]";

        protected override Vector3 But => poste ? poste.transform.position : joueur.transform.position;
    }
}
