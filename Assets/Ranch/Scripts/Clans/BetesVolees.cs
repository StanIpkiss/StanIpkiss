using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les bêtes volées par les Hill (2026-12-18, Benjamin : la marque sert à récupérer une bête volée ; « seulement les clients fidèles me le
    // signalent ») : une bête emmenée qui porte ta MARQUE n'est pas perdue ; les Hill la revendent, elle attend dans l'enclos d'un acheteur
    // `ReglagesRanch.joursBeteVoleeEnVente` jours (Bovin.Voler), et tu la reprends avec [E] (Bovin.Reprendre). Si cet acheteur est un
    // commerçant FIDÈLE, il t'écrit au téléphone ; sinon personne ne te prévient. Une bête sans marque est perdue, comme avant.
    public static class BetesVolees
    {
        const string Prefixe = "vol|";
        static int numero;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Declarer()
        {
            numero = 0;
            TelephoneJoueur.Declarer(new TelephoneJoueur.SorteMessage { prefixe = Prefixe, contact = cle => cle.Split('|')[1], bulles = Bulles });
        }

        // Emmenée par les Hill : marquée, elle part dans l'enclos d'un acheteur (vrai) ; sinon faux (elle est perdue). « vers » : cet acheteur-là
        // (l'essai : Sam) ; null : au hasard.
        public static bool Revendre(Bovin b, NegociationCommercant vers = null)
        {
            if (!b || !b.Marquee || b.Volee) return false;
            NegociationCommercant chez = null;
            EnclosVente enclos = null;
            // d'abord un commerçant qui a un enclos de vente (au hasard), sinon n'importe quel enclos de vente
            var commercants = new List<NegociationCommercant>();
            foreach (var c in NegociationCommercant.Tous) if (c && c.Enclos) commercants.Add(c);
            if (vers && vers.Enclos) { commercants.Clear(); commercants.Add(vers); }
            if (commercants.Count > 0)
            {
                chez = commercants[Random.Range(0, commercants.Count)];
                enclos = chez.Enclos;
            }
            else
            {
                var tous = Object.FindObjectsByType<EnclosVente>(FindObjectsSortMode.None);
                if (tous.Length > 0) enclos = tous[Random.Range(0, tous.Length)];
            }
            if (!enclos) return false;
            int jours = ReglagesRanch.Charges ? ReglagesRanch.Charges.joursBeteVoleeEnVente : 2;
            int aujourdhui = Temps.Horloge ? Temps.Horloge.Jour : 1;
            b.Voler(enclos, aujourdhui + jours);
            string qui = chez ? chez.Nom : enclos.name;
            Noter($"{b.NomEtPoids} (marquée) revendue par les Hill chez {qui} : elle y reste jusqu'au jour {aujourdhui + jours}");
            if (chez && chez.Fidele)
            {
                TelephoneJoueur.Recevoir($"{Prefixe}{chez.Nom}|{++numero}|{b.Nom}");
                Noter($"{chez.Nom} est fidèle : il prévient le joueur au téléphone");
            }
            else if (chez) Noter($"{chez.Nom} n'est pas fidèle : personne ne prévient le joueur");
            return true;
        }

        static void Bulles(string cle, List<string> bulles)
        {
            var v = cle.Split('|');
            if (v.Length < 4) return;
            var chez = NegociationCommercant.DeNom(v[1]);
            if (chez && chez.Abattoir) bulles.Add(Langue.T($"Les Hill ont livré à l'abattoir une bête qui porte ta marque : {v[3]}. Va la chercher vite."));
            else bulles.Add(Langue.T($"Les Hill viennent de me livrer une bête qui porte ta marque : {v[3]}. Elle est dans mon enclos, viens la chercher vite."));
        }

        // Le journal de l'essai (Logs/Tests/marquage.txt, avec le marquage) et la console.
        public static void Noter(string quoi) => MarqueFer.Noter($"vol : {quoi}");
    }
}
