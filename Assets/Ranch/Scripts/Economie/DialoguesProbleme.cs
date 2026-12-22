using Yarn.Unity;

namespace Ranch
{
    // Le PROBLÈME d'un commerçant dans un DIALOGUE (ProblemeCommercant) : où il en est, l'accepter, le régler. Pour tout PNJ qui en a un.
    public static class DialoguesProbleme
    {
        static ProblemeCommercant P => PontYarn.PnjObjetEnCours ? PontYarn.PnjObjetEnCours.GetComponentInParent<ProblemeCommercant>() : null;

        [YarnFunction("probleme_etat"), SelonDialogue("Selon où en est le problème de ce commerçant…", "inconnu=On n'en a pas parlé", "cherche=Le joueur s'en occupe", "presque=C'est là, mais pas assez bien", "fait=Ce qu'il voulait est là", "regle=Réglé (ou pas de problème)")]
        public static string Etat() => P ? P.Etat : "regle";

        [YarnCommand("probleme_accepter"), ActionDialogue("S'occuper de son problème (l'objectif s'affiche)", Categorie = "Commerce")]
        public static void Accepter() { if (P) P.Accepter(); }

        [YarnFunction("probleme_fait"), ConditionDialogue("Ce qu'il voulait pour son problème est là", Categorie = "Commerce")]
        public static bool Fait() => P && P.Fait;

        [YarnCommand("probleme_regler"), ActionDialogue("Régler son problème : il accepte de négocier (pas d'argent)", Categorie = "Commerce", Possible = "probleme_fait")]
        public static void Regler() { if (P) P.Regler(); }

        [YarnFunction("probleme_mot_demande"), MotDialogue("ProblemeDemande", "problème du commerçant : le chiffre qu'il demande (les kilos de la bête, ou le nombre de bêtes)")]
        public static int MotDemande() => P ? P.Demande : 0;

        [YarnFunction("probleme_mot_hill"), MotDialogue("ProblemeHill", "problème du supermarché : les bêtes que les Hill lui livrent")]
        public static int MotHill() => P is ProblemeNombreImpose n ? n.DesHill : 0;

        [YarnFunction("probleme_mot_prix"), MotDialogue("ProblemePrix", "problème du supermarché : ce qu'il paye par bête")]
        public static string MotPrix() => P is ProblemeNombreImpose n ? Negociation.Dollars(n.Prix) : "";

        [YarnFunction("probleme_mot_manque"), MotDialogue("ProblemeManque", "problème du commerçant : ce qu'il manque (les kilos)")]
        public static int MotManque() => P ? P.Manque : 0;
    }
}
