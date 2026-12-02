using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LES MESSAGES DE LA BANQUE : une échéance manquée (Dette.NotifierRetards, 2026-11-18, Benjamin : « je n'ai aucun feedback de la dette ! ») ;
    // déclarés ici depuis l'audit du 2026-12-02, plus dans TelephoneJoueur. Les chiffres sont dans la clé (sauvée avec les messages) :
    // « banque_retard|semaine|manqué|pénalité|à payer|jour limite ». Le contact « Hill National Bank » est toujours dans le téléphone.
    public static class MessagesBanque
    {
        public const string Contact = "Hill National Bank";
        const string Prefixe = "banque_retard|";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Declarer()
        {
            TelephoneJoueur.Declarer(new TelephoneJoueur.SorteMessage { prefixe = Prefixe, contact = _ => Contact, bulles = Bulles });
            TelephoneJoueur.DeclarerContacts(10, liste => liste.Add(Contact));
        }

        public static string CleRetard(int semaine, int manque, int penalite, int aPayer, int jourLimite) =>
            $"{Prefixe}{semaine}|{manque}|{penalite}|{aPayer}|{jourLimite}";

        static void Bulles(string cle, List<string> bulles)
        {
            var v = cle.Substring(Prefixe.Length).Split('|');
            if (v.Length < 5 || !int.TryParse(v[1], out int manque) || !int.TryParse(v[2], out int penalite)
                || !int.TryParse(v[3], out int aPayer) || !int.TryParse(v[4], out int jour)) return;
            bulles.Add(Langue.T($"Votre échéance n'a pas été payée : {Dette.Montant(manque)} $ manquants."));
            bulles.Add(Langue.T($"Pénalité de retard : {Dette.Montant(penalite)} $, ajoutée à votre dette."));
            bulles.Add(Langue.T($"À payer avant {Temps.NomDuJour(jour)} : {Dette.Montant(aPayer)} $."));
        }
    }
}
