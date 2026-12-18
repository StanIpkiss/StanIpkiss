using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LES MESSAGES DES EMPLOYÉS DE BOUTIQUE dans le téléphone (le racket, 2026-11-29, Benjamin : « les messages, je t'ai dit que ça va dans le
    // téléphone… je veux un message dans les messages des contacts » ; déclarés ici depuis l'audit du 2026-12-02, plus dans TelephoneJoueur).
    // Clé : « boutique|nom|numéro|sorte|clan|montant » ; sorte : « arrivent » (le clan est là), « caisse » (ils ont vidé la caisse), « part »
    // (la part de la semaine prise), « arme » (il les a fait partir, arme en main), « fournisseurs » (la hausse des Fox : le montant est le
    // pourcentage). Le numéro rend chaque message unique (un racket peut revenir le même jour). Contacts : chaque employé d'une boutique du
    // joueur (pas en route ; le commerçant d'origine compris).
    public static class MessagesBoutique
    {
        const string Prefixe = "boutique|";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Declarer()
        {
            TelephoneJoueur.Declarer(new TelephoneJoueur.SorteMessage { prefixe = Prefixe, contact = Contact, bulles = Bulles });
            TelephoneJoueur.DeclarerContacts(30, Contacts);
        }

        public static bool Envoyer(string employe, string sorte, Clan clan, int montant = 0)
        {
            if (string.IsNullOrEmpty(employe)) return false;
            return TelephoneJoueur.Recevoir($"{Prefixe}{employe}|{TelephoneJoueur.MessagesRecus().Length}|{sorte}|{clan}|{montant}");
        }

        static string Contact(string cle) => cle.Substring(Prefixe.Length).Split('|')[0];

        static void Bulles(string cle, List<string> bulles)
        {
            var v = cle.Substring(Prefixe.Length).Split('|');
            if (v.Length < 5) return;
            string clan = v[3];
            string montant = int.TryParse(v[4], out int m) ? Dette.Montant(m) : v[4];
            switch (v[2])
            {
                case "arrivent": bulles.Add(Langue.T($"Patron, les {clan} sont là, à la boutique. Viens vite.")); break;
                case "caisse": bulles.Add(Langue.T($"Les {clan} ont vidé la caisse de la boutique : {montant} $ de perdus.")); break;
                case "part": bulles.Add(Langue.T($"Les {clan} sont passés prendre leur part : {montant} $ pris dans la caisse de la boutique.")); break;
                case "arme": bulles.Add(Langue.T($"Les {clan} sont venus à la boutique. Je les ai fait partir.")); break;
                case "fournisseurs": bulles.Add(Langue.T($"Les {clan} ont parlé à nos fournisseurs : ils nous font payer {montant} % plus cher.")); break;
            }
        }

        static void Contacts(List<string> liste)
        {
            foreach (var c in CommerceAVendre.Tous)
                if (c && c.Achete)
                    foreach (var e in c.Equipe)
                        if (!e.enRoute && !string.IsNullOrEmpty(e.nom)) liste.Add(e.nom);
        }
    }
}
