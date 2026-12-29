using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Le voisin écrit quand ses hommes ont fini d'ouvrir un morceau (essai « Le ranch qui grandit », 2026-12-29). La clé : « voisin_fini|nom|morceau|bottes ».
    public static class MessagesVoisin
    {
        const string Prefixe = "voisin_fini|";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Declarer() =>
            TelephoneJoueur.Declarer(new TelephoneJoueur.SorteMessage { prefixe = Prefixe, contact = cle => cle.Split('|')[1], bulles = Bulles });

        public static void Envoyer(string voisin, string morceau, int bottes) => TelephoneJoueur.Recevoir($"{Prefixe}{voisin}|{morceau}|{bottes}");

        static void Bulles(string cle, List<string> bulles)
        {
            var p = cle.Split('|');
            string morceau = Langue.T(p[2]);
            bulles.Add(string.Format(Langue.T("C'est ouvert : {0}. Ton bois est sur le tas."), morceau));
            bulles.Add(p[3] == "1" ? Langue.T("Mes gars ramènent la botte. Merci pour les bêtes.") : string.Format(Langue.T("Mes gars ramènent les {0} bottes. Merci pour les bêtes."), p[3]));
        }
    }
}
