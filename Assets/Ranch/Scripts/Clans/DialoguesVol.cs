using UnityEngine;
using Yarn.Unity;

namespace Ranch
{
    // Ce que les dialogues peuvent vérifier et faire avec un homme des Hill venu voler des bêtes (cartes Si… / Faire… de « Ranch > Dialogues »,
    // catégorie « Le vol de bêtes » ; 2026-11-25, Benjamin : « il n'y a aucun dialogue, je ne peux pas leur parler, ou vice versa »). Le PNJ est
    // celui à qui l'on parle. Dialogue : « VolHill » (catégorie Systèmes de l'éditeur).
    public static class DialoguesVol
    {
        static VolDeBetes EnCours
        {
            get
            {
                var homme = PontYarn.PnjObjetEnCours ? PontYarn.PnjObjetEnCours.GetComponentInParent<HommeDeMain>() : null;
                return homme ? VolDeBetes.De(homme) : null;
            }
        }

        [YarnFunction("vol_en_cours"), ConditionDialogue("Ils sont en train de voler (ni payés, ni laissés tranquilles)", Categorie = "Le vol de bêtes")]
        public static bool VolEnCours() => EnCours && EnCours.PeutNegocier;

        [YarnFunction("prix_vol"), MotDialogue("PrixVol", "ce qu'ils demandent pour repartir sans les bêtes")]
        public static string PrixVol() => EnCours ? $"{EnCours.Prix} $" : "";

        [YarnFunction("peut_payer_voleurs"), ConditionDialogue("Le joueur a de quoi les payer", Categorie = "Le vol de bêtes")]
        public static bool PeutPayer() => EnCours && EnCours.PeutNegocier && Argent.Solde >= EnCours.Prix;

        [YarnCommand("payer_voleurs"), ActionDialogue("Les payer : ils rendent les bêtes et repartent", Categorie = "Le vol de bêtes",
            Possible = "peut_payer_voleurs", Visible = "vol_en_cours")]
        public static void Payer()
        {
            if (EnCours) EnCours.Payer();
        }

        [YarnCommand("laisser_faire_voleurs"), ActionDialogue("Les laisser faire : ils ne s'occupent plus du joueur (sauf s'il les frappe ou reprend une bête)",
            Categorie = "Le vol de bêtes", Visible = "vol_en_cours")]
        public static void LaisserFaire()
        {
            if (EnCours) EnCours.LaisserFaire();
        }

        [YarnCommand("voleurs_se_battent"), ActionDialogue("Ils se battent (les deux, dès la fin de la conversation)", Categorie = "Le vol de bêtes",
            Visible = "vol_en_cours")]
        public static void SeBattre()
        {
            if (EnCours) EnCours.Provoquer();
        }
    }
}
