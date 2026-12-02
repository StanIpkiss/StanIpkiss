using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LES EMPLOYÉS DANS LES CONTACTS DU TÉLÉPHONE (2026-11-25, Benjamin : « au moment d'un recrutement le joueur a le contact de l'employé ;
    // quand il démissionne ou est viré, il n'a plus son contact ») : chaque employé recruté, tant qu'il travaille pour lui (déclaré ici depuis
    // l'audit du 2026-12-02, plus dans TelephoneJoueur).
    public static class ContactsEmployes
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Declarer() => TelephoneJoueur.DeclarerContacts(20, Ajouter);

        static void Ajouter(List<string> liste)
        {
            foreach (var e in Employe.Tous)
                if (e && e.Recrute && !string.IsNullOrEmpty(e.Nom)) liste.Add(e.Nom);
        }
    }
}
