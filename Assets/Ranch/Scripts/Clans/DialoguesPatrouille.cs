using Yarn.Unity;

namespace Ranch
{
    // Ce que les dialogues peuvent vérifier et faire avec le chef d'une patrouille des Hill (cartes Si… / Faire… de « Ranch > Dialogues »,
    // catégorie « La patrouille des clans » ; 2026-12-03). Le PNJ est celui à qui l'on parle. Dialogue : « PatrouilleOeufs » (Systèmes).
    public static class DialoguesPatrouille
    {
        static PatrouilleClan EnCours
        {
            get
            {
                var homme = PontYarn.PnjObjetEnCours ? PontYarn.PnjObjetEnCours.GetComponentInParent<HommeDeMain>() : null;
                return homme ? PatrouilleClan.De(homme) : null;
            }
        }

        [YarnFunction("patrouille_demande"), ConditionDialogue("La patrouille réclame les œufs du joueur (ni donnés, ni bagarre)", Categorie = "La patrouille des clans")]
        public static bool Demande() => EnCours && EnCours.Demande;

        [YarnCommand("patrouille_donner_oeufs"), ActionDialogue("Donner tous ses œufs : ils les prennent et s'en vont", Categorie = "La patrouille des clans",
            Visible = "patrouille_demande")]
        public static void Donner()
        {
            if (EnCours) EnCours.Donner();
        }

        // (2026-12-03, Benjamin : « tenez, prenez un panier, 2 paniers, 3 paniers ; c'est lui qui choisit ») : les paniers les plus remplis
        [YarnFunction("patrouille_peut_donner_1"), ConditionDialogue("Le joueur a au moins 1 panier avec des œufs", Categorie = "La patrouille des clans")]
        public static bool PeutDonner1() => PatrouilleClan.PeutDonnerPaniers(1);
        [YarnFunction("patrouille_peut_donner_2"), ConditionDialogue("Le joueur a au moins 2 paniers avec des œufs", Categorie = "La patrouille des clans")]
        public static bool PeutDonner2() => PatrouilleClan.PeutDonnerPaniers(2);
        [YarnFunction("patrouille_peut_donner_3"), ConditionDialogue("Le joueur a au moins 3 paniers avec des œufs", Categorie = "La patrouille des clans")]
        public static bool PeutDonner3() => PatrouilleClan.PeutDonnerPaniers(3);

        [YarnCommand("patrouille_donner_1"), ActionDialogue("Donner 1 panier (le plus rempli) : ils reprennent leur tournée", Categorie = "La patrouille des clans",
            Visible = "patrouille_demande", Possible = "patrouille_peut_donner_1")]
        public static void Donner1() { if (EnCours) EnCours.DonnerPaniers(1); }
        [YarnCommand("patrouille_donner_2"), ActionDialogue("Donner 2 paniers (les plus remplis) : ils reprennent leur tournée", Categorie = "La patrouille des clans",
            Visible = "patrouille_demande", Possible = "patrouille_peut_donner_2")]
        public static void Donner2() { if (EnCours) EnCours.DonnerPaniers(2); }
        [YarnCommand("patrouille_donner_3"), ActionDialogue("Donner 3 paniers (les plus remplis) : ils reprennent leur tournée", Categorie = "La patrouille des clans",
            Visible = "patrouille_demande", Possible = "patrouille_peut_donner_3")]
        public static void Donner3() { if (EnCours) EnCours.DonnerPaniers(3); }

        // (2026-12-03, Benjamin : « s'il refuse, le clan le suit : une course-poursuite »)
        [YarnCommand("patrouille_refuser"), ActionDialogue("Refuser : à la fin de la conversation, ils lui courent après (s'il les sème, c'est bon ; attrapé : la bagarre)",
            Categorie = "La patrouille des clans", Visible = "patrouille_demande")]
        public static void Refuser() { if (EnCours) EnCours.Refuser(); }

        [YarnCommand("patrouille_se_battre"), ActionDialogue("Se battre (les quatre, dès la fin de la conversation)", Categorie = "La patrouille des clans",
            Visible = "patrouille_demande")]
        public static void SeBattre()
        {
            if (EnCours) EnCours.Provoquer();
        }
    }
}
