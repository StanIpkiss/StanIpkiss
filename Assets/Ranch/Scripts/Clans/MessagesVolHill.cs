using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UN EMPLOYÉ PRÉVIENT : LES HILL VOLENT DES BÊTES (VolsDesHill, 2026-11-25 ; déclaré ici depuis l'audit du 2026-12-02, plus dans
    // TelephoneJoueur). Clé : « vol_hill|nom|jour|loyal|bêtes » (loyal : il appelle pendant le vol ; sinon il raconte après).
    public static class MessagesVolHill
    {
        const string Prefixe = "vol_hill|";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Declarer() =>
            TelephoneJoueur.Declarer(new TelephoneJoueur.SorteMessage { prefixe = Prefixe, contact = Contact, bulles = Bulles });

        public static string Cle(string employe, int jour, bool loyal, int betes) => $"{Prefixe}{employe}|{jour}|{(loyal ? 1 : 0)}|{betes}";

        static string Contact(string cle) => cle.Substring(Prefixe.Length).Split('|')[0];

        static void Bulles(string cle, List<string> bulles)
        {
            var v = cle.Substring(Prefixe.Length).Split('|');
            if (v.Length < 4) return;
            bool une = v[3] == "1";
            if (v[2] == "1")
            {
                bulles.Add(Langue.T("Les Hill sont là !"));
                bulles.Add(Langue.T(une ? "Ils sont venus voler une de tes bêtes. Viens vite." : "Ils sont venus voler tes bêtes. Viens vite."));
            }
            else bulles.Add(Langue.T(une ? "Les Hill sont venus voler une bête." : "Les Hill sont venus voler des bêtes."));
        }
    }
}
