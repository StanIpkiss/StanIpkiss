using Yarn.Unity;

namespace Ranch
{
    // LA MISE sur le comptoir d'un commerçant dans un DIALOGUE (ProblemeMise).
    public static class DialoguesMise
    {
        static ProblemeMise M => PontYarn.PnjObjetEnCours ? PontYarn.PnjObjetEnCours.GetComponentInParent<ProblemeMise>() : null;

        [YarnFunction("mise_etat"), SelonDialogue("Selon où en est la mise avec ce commerçant…", "inconnu=Rien de posé", "attend=Il attend ses bêtes", "livre=Toutes les bêtes sont livrées", "perdue=Délai loupé, il n'a pas encore pris l'argent", "demain=Perdue aujourd'hui : on peut refaire demain", "regle=Gagnée (ou pas de mise)")]
        public static string Etat() => M ? M.EtatMise : "regle";

        [YarnFunction("mise_possible"), ConditionDialogue("Le joueur a de quoi miser (au moins la plus petite somme)", Categorie = "Commerce")]
        public static bool Possible() => M && M.PeutMiser(0);

        // (la conversation s'arrête : le reste se passe au comptoir, MenuMise)
        [YarnCommand("mise_montrer"), ActionDialogue("Montrer son argent et choisir la somme (l'écran de la mise)", Termine = true, Categorie = "Commerce", Possible = "mise_possible")]
        public static void Montrer()
        {
            var mise = M;
            var mains = PontYarn.MainsEnCours;
            if (!mise || !mains || !mise.PeutMiser(0)) return;
            MenuDialogue.FermerMaintenant();
            MenuMise.Ouvrir(mise, mains);
        }

        [YarnCommand("mise_perdue"), ActionDialogue("Il prend la mise perdue sur son comptoir", Categorie = "Commerce")]
        public static void Perdue() { if (M) M.Garder(); }
    }
}
