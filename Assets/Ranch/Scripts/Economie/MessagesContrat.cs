using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // CE QU'ÉCRIT UN CLIENT SOUS CONTRAT (2026-12-17, ContratCommercant) : il veut plus ou moins de bêtes cette fois (on répond dans la conversation),
    // une livraison a manqué, le contrat est fini. Clé : « contrat|nom|n°|sorte|nombre|avant|prix|prix d'avant ». Seuls ses trois derniers
    // messages restent affichés (la conversation ne défile pas).
    public static class MessagesContrat
    {
        const string Prefixe = "contrat|";
        const int Gardes = 3;
        static int numero;
        static readonly List<string> envoyes = new List<string>();
        static readonly Dictionary<string, bool> reponses = new Dictionary<string, bool>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Declarer()
        {
            numero = 0;
            envoyes.Clear();
            reponses.Clear();
            TelephoneJoueur.Declarer(new TelephoneJoueur.SorteMessage { prefixe = Prefixe, contact = NomDe, bulles = Bulles, reponses = ReponsesPour });
            TelephoneJoueur.DeclarerContacts(30, NegociationCommercant.AjouterContacts);
        }

        // La sauvegarde (avec les contrats) : ce qu'ils ont écrit, et ce qu'on a répondu.
        [System.Serializable]
        class Sauve { public int numero; public List<string> envoyes, oui, non; }

        public static string Sauver()
        {
            var s = new Sauve { numero = numero, envoyes = envoyes, oui = new List<string>(), non = new List<string>() };
            foreach (var r in reponses) (r.Value ? s.oui : s.non).Add(r.Key);
            return JsonUtility.ToJson(s);
        }

        public static void Restaurer(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            var s = JsonUtility.FromJson<Sauve>(json);
            numero = s.numero;
            envoyes.Clear();
            reponses.Clear();
            if (s.envoyes != null) envoyes.AddRange(s.envoyes);
            if (s.oui != null) foreach (var c in s.oui) reponses[c] = true;
            if (s.non != null) foreach (var c in s.non) reponses[c] = false;
            TelephoneJoueur.MessageChange();
        }

        static string NomDe(string cle) => cle.Split('|')[1];

        public static string Envoyer(NegociationCommercant qui, string sorte, int nombre = 0, int avant = 0, int prix = 0, int prixAvant = 0)
        {
            string cle = $"{Prefixe}{qui.Nom}|{++numero}|{sorte}|{nombre}|{avant}|{prix}|{prixAvant}";
            envoyes.Add(cle);
            TelephoneJoueur.Recevoir(cle);
            return cle;
        }

        public static void NoterReponse(string cle, bool oui)
        {
            reponses[cle] = oui;
            TelephoneJoueur.MessageChange();
        }

        static (System.Action oui, System.Action non)? ReponsesPour(string contact)
        {
            var c = NegociationCommercant.DeNom(contact);
            if (!c || !c.AttendUneReponse) return null;
            return (() => c.Repondre(true), () => c.Repondre(false));
        }

        static bool Recent(string cle)
        {
            string nom = NomDe(cle);
            int apres = 0;
            for (int i = envoyes.Count - 1; i >= 0 && envoyes[i] != cle; i--) if (NomDe(envoyes[i]) == nom) apres++;
            return apres < Gardes;
        }

        static void Bulles(string cle, List<string> bulles)
        {
            var v = cle.Split('|');
            if (v.Length < 8 || !Recent(cle)) return;
            if (!int.TryParse(v[6], out int prix) || !int.TryParse(v[7], out int prixAvant)) return;
            switch (v[3])
            {
                case "plus":
                    bulles.Add(Langue.T($"Cette fois, il m'en faut {v[4]} au lieu de {v[5]}. Je te paye {Negociation.Dollars(prix)} pièce au lieu de {Negociation.Dollars(prixAvant)}. Tu peux ?"));
                    break;
                case "moins":
                    bulles.Add(Langue.T($"C'est dur en ce moment. Cette fois, je peux n'en prendre que {v[4]} au lieu de {v[5]} ?"));
                    break;
                case "plusvaches":
                    bulles.Add(Langue.T($"Cette fois, il me faut {v[4]} vaches au lieu de {v[5]}. Je te paye {Negociation.Dollars(prix)} la vache au lieu de {Negociation.Dollars(prixAvant)}. Tu peux ?"));
                    break;
                case "moinsvaches":
                    bulles.Add(Langue.T($"C'est dur en ce moment. Pour les vaches, je peux n'en prendre que {v[4]} au lieu de {v[5]} cette fois ?"));
                    break;
                case "retard":
                    bulles.Add(Langue.T("Je n'ai pas eu mes bêtes. Ne me laisse pas tomber, sinon on arrête le contrat."));
                    break;
                case "rompu":
                    bulles.Add(Langue.T("Je ne peux plus compter sur toi. Le contrat, c'est fini."));
                    break;
            }
            if (reponses.TryGetValue(cle, out bool oui)) bulles.Add(TelephoneJoueur.DeMoi + Langue.T(oui ? "D'accord." : "Non, on garde ce qui est prévu."));
        }
    }
}
