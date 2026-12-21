using Yarn.Unity;

namespace Ranch
{
    // Ce que le dialogue « BougeDeLa » peut vérifier (Agacement ; cartes « Si… » de Ranch > Dialogues, « Le joueur bloque quelqu'un »).
    public static class DialoguesAgacement
    {
        static Agacement EnCours => PontYarn.PnjObjetEnCours ? PontYarn.PnjObjetEnCours.GetComponentInParent<Agacement>() : null;

        [YarnFunction("bloque_insiste"), ConditionDialogue("Il l'a déjà demandé : le joueur n'a pas bougé", Categorie = "Le joueur bloque quelqu'un")]
        public static bool Insiste() => EnCours && EnCours.Insiste;

        [YarnFunction("bloque_vehicule"), ConditionDialogue("C'est le véhicule ou la remorque du joueur qui bloque", Categorie = "Le joueur bloque quelqu'un")]
        public static bool ParVehicule() => EnCours && EnCours.ParVehicule;

        [YarnFunction("bloque_plus"), ConditionDialogue("Le joueur vient de s'écarter", Categorie = "Le joueur bloque quelqu'un")]
        public static bool Soulage() => EnCours && EnCours.Soulage;
    }
}
