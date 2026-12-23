using UnityEngine;

namespace Ranch
{
    // POUR QUI EST CETTE BÊTE ? (2026-12-22, Benjamin : « si on a 2 clients à la fois, il faudrait qu'on choisisse à qui on les livre » ; « celles qui vont pas,
    // elles ne rentrent pas dans l'enclos ») : au grand abattoir, chaque bête livrée est à UN commerçant (Bovin.Pour) et ne compte que pour lui.
    // Qui la lui donne : AbattoirCentral.Repartir. Ici : ce que ce commerçant en dit.
    public partial class NegociationCommercant
    {
        public enum Refus { Aucun, Legere, PasDemandee, EnTrop, Personne }

        // La première bête, celle de son problème (Sam, la partie d'avant).
        ProblemeBetesMaigres PremiereBete => Probleme is ProblemeBetesMaigres p && p.Accepte && !p.Regle && !p.Remise ? p : null;
        bool VenteOuverte => ALivrer != null && !ALivrer.recue;

        // Il a quelque chose à recevoir (même si son compte est déjà dans l'enclos).
        public bool ARecevoir => VenteOuverte || PremiereBete;
        // Il lui manque encore des bêtes.
        public bool AttendDesBetes => ARecevoir && Manquent > 0;
        public int Manquent => (VenteOuverte ? ALivrer.offre.nombre : 1) - Attribuees(null, out _);
        // Son échéance, pour les ranger (sans délai : en dernier).
        public float Presse => VenteOuverte ? ALivrer.echeance : float.MaxValue;
        // Comme on l'appelle dans une phrase : « Sam Miller », « le gérant du supermarché ».
        public string Appele => designation.Length > 0 ? designation : Nom;

        // Les bêtes déjà à lui (sauf celle-ci), et combien de taureaux.
        int Attribuees(Bovin sauf, out int taureaux)
        {
            int n = 0;
            taureaux = 0;
            foreach (var b in Bovin.Toutes)
            {
                if (!b || b == sauf || b.Pour != this) continue;
                n++;
                if (b.SexeBete == Bovin.Sexe.Taureau) taureaux++;
            }
            return n;
        }

        // Prendrait-il cette bête, en plus de celles qu'il a déjà ?
        public Refus Juge(Bovin b)
        {
            if (!ARecevoir) return Refus.Personne;
            int deja = Attribuees(b, out int taureaux);
            if (!VenteOuverte)
                return !b.EstAdulte || b.Poids < PremiereBete.PoidsMin ? Refus.Legere : deja > 0 ? Refus.EnTrop : Refus.Aucun;
            var o = ALivrer.offre;
            if (!ALivrer.VeutSexe(b)) return Refus.PasDemandee;
            if (!b.EstAdulte || !ALivrer.Veut(b)) return Refus.Legere;
            bool taureau = b.SexeBete == Bovin.Sexe.Taureau;
            bool plein = !o.sexes ? deja >= o.nombre : taureau ? taureaux >= o.taureaux : deja - taureaux >= o.Vaches;
            return plein ? Refus.EnTrop : Refus.Aucun;
        }
    }
}
