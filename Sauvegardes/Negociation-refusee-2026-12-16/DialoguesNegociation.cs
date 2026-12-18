using UnityEngine;
using Yarn.Unity;

namespace Ranch
{
    // Ce que le dialogue du boucher peut lire et faire pour la négociation (2026-12-16, NegociationBoucherie ; cartes de « Ranch > Dialogues »,
    // catégorie « Négocier un client »). Dialogue : « NegociationBoucher ».
    public static class DialoguesNegociation
    {
        static NegociationBoucherie N => NegociationBoucherie.Instance;
        static int quantite = 2, prix;   // ce que le joueur est en train de proposer

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() { quantite = 2; prix = 0; }

        [YarnFunction("nego_etat"), SelonDialogue("Selon la négociation avec ce commerçant…", "hill=Fourni par les Hill, pas de contrat", "fache=Promesse ratée : il ne négocie plus",
            "doit=Contrat : des bêtes encore à livrer", "tenu=Contrat : la semaine est livrée", "tout=Le joueur fournit tout, semaine livrée")]
        public static string Etat()
        {
            if (!N) return "hill";
            if (N.Fache) return "fache";
            if (N.Promis <= 0) return "hill";
            if (N.Reste > 0) return "doit";
            return N.PartHill == 0 ? "tout" : "tenu";
        }

        [YarnCommand("nego_quantite"), ActionDialogue("Proposer … bêtes par semaine", "bêtes", Categorie = "Négocier un client")]
        public static void Quantite(float betes) => quantite = Mathf.RoundToInt(betes);

        [YarnCommand("nego_prix"), ActionDialogue("Proposer le prix n° … (1 = le moins cher)", "n°", Categorie = "Négocier un client")]
        public static void Prix(float numero) => prix = Mathf.RoundToInt(numero) - 1;

        [YarnFunction("nego_accepte"), ConditionDialogue("Le commerçant accepte la quantité et le prix proposés", Categorie = "Négocier un client")]
        public static bool Accepte()
        {
            bool oui = N && N.Accepte(quantite, prix);
            if (N) NegociationBoucherie.Noter($"le joueur propose {quantite} bêtes par semaine à {N.PrixPropose(prix)} $ : {(oui ? "accepté" : $"refusé (il en veut au moins {N.MinimumPour(prix)})")}");
            return oui;
        }

        [YarnCommand("nego_conclure"), ActionDialogue("Marché conclu (la quantité et le prix proposés)", Categorie = "Négocier un client")]
        public static void Conclure() { if (N) N.Conclure(quantite, prix); }

        [YarnFunction("nego_mot_quantite"), MotDialogue("NegoQuantite", "négociation : les bêtes par semaine proposées")]
        public static int MotQuantite() => quantite;
        [YarnFunction("nego_mot_prix"), MotDialogue("NegoPrix", "négociation : le prix proposé ($)")]
        public static int MotPrix() => N ? N.PrixPropose(prix) : 0;
        [YarnFunction("nego_mot_minimum"), MotDialogue("NegoMinimum", "négociation : ce qu'il veut au moins par semaine à ce prix")]
        public static int MotMinimum() => N ? N.MinimumPour(prix) : 0;
        [YarnFunction("nego_mot_prix1"), MotDialogue("NegoPrix1", "négociation : le 1er prix possible (le moins cher)")]
        public static int MotPrix1() => N ? N.PrixPropose(0) : 0;
        [YarnFunction("nego_mot_prix2"), MotDialogue("NegoPrix2", "négociation : le 2e prix possible")]
        public static int MotPrix2() => N ? N.PrixPropose(1) : 0;
        [YarnFunction("nego_mot_prix3"), MotDialogue("NegoPrix3", "négociation : le 3e prix possible")]
        public static int MotPrix3() => N ? N.PrixPropose(2) : 0;
        [YarnFunction("nego_mot_prix4"), MotDialogue("NegoPrix4", "négociation : le 4e prix possible (le plus cher)")]
        public static int MotPrix4() => N ? N.PrixPropose(3) : 0;
        [YarnFunction("nego_mot_prix_hill"), MotDialogue("NegoPrixHill", "négociation : le prix d'une bête des Hill ($)")]
        public static int MotPrixHill() => N ? N.PrixHill : 0;
        [YarnFunction("nego_mot_part_hill"), MotDialogue("NegoPartHill", "négociation : les bêtes que les Hill lui livrent par semaine")]
        public static int MotPartHill() => N ? N.PartHill : 0;
        [YarnFunction("nego_mot_reste"), MotDialogue("NegoReste", "négociation : les bêtes que le joueur doit encore livrer cette semaine")]
        public static int MotReste() => N ? N.Reste : 0;
    }
}
