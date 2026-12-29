using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UN HOMME QUI N'A RIEN À MANGER L'ÉCRIT AU TÉLÉPHONE (essai du ranch dans la forêt, 2026-12-29, Benjamin : « j'ai aucun feedback […] quand mes employés, ils ont faim ») :
    // un message par jour pour tout le ranch, du premier qui a faim. La clé : « ranch_faim|nom|jour ». Seulement dans la scène d'essai (EmployeForet).
    public static class MessagesFaim
    {
        const string Prefixe = "ranch_faim|";
        static int dernierJour = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Declarer()
        {
            dernierJour = -1;
            TelephoneJoueur.Declarer(new TelephoneJoueur.SorteMessage { prefixe = Prefixe, contact = cle => cle.Split('|')[1], bulles = Bulles });
        }

        public static void Envoyer(Employe homme, int jour)
        {
            if (dernierJour == jour) return;
            dernierJour = jour;
            TelephoneJoueur.Recevoir($"{Prefixe}{homme.Nom}|{jour}");
            if (ForetRanch.Actuelle) ForetRanch.Actuelle.Noter($"{homme.Nom} écrit qu'il n'a rien à manger");
        }

        static void Bulles(string cle, List<string> bulles)
        {
            bulles.Add(Langue.T("Y a plus rien à manger au ranch."));
            bulles.Add(Langue.T("Sans œufs au garde-manger, on peut pas travailler."));
        }
    }
}
