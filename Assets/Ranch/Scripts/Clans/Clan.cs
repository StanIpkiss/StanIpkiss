using UnityEngine;

namespace Ranch
{
    // Les clans de Beckwood (Docs/Clans.md). Aucun : terre neutre (2026-11-12, Benjamin : entre les territoires, aucun clan ne domine).
    // Ajouter un clan : à la FIN (valeur enregistrée dans les scènes), et dans Clans ci-dessous.
    public enum Clan { Aucun, Hill, Reed, Fox }

    // Les paliers du statut auprès d'un clan (Docs/ClansMecaniques.md) : ce que le clan fait pour ou contre le joueur.
    public enum Palier { Ennemi, MalVu, Inconnu, Apprecie, Allie }

    // Ce qui est commun aux clans : leur couleur (les mêmes que leurs territoires et leurs repères), leur nom affiché, les paliers.
    public static class Clans
    {
        // -100 à -60 ennemi ; -60 à -20 mal vu ; -20 à +20 inconnu ; +20 à +60 apprécié ; +60 à +100 allié.
        public static Palier PalierDe(float statut) =>
            statut <= -60f ? Palier.Ennemi : statut < -20f ? Palier.MalVu : statut <= 20f ? Palier.Inconnu : statut < 60f ? Palier.Apprecie : Palier.Allie;

        // Le nom affiché d'un palier (traduit).
        public static string NomPalier(Palier p) => Langue.T(p switch
        {
            Palier.Ennemi => "Ennemi",
            Palier.MalVu => "Mal vu",
            Palier.Inconnu => "Inconnu",
            Palier.Apprecie => "Apprécié",
            _ => "Allié",
        });

        public static readonly Clan[] Tous = { Clan.Hill, Clan.Reed, Clan.Fox };

        public static Color Couleur(Clan clan) => clan switch
        {
            Clan.Hill => new Color(0.96f, 0.79f, 0.32f),
            Clan.Reed => new Color(0.6f, 0.85f, 0.5f),
            Clan.Fox => new Color(1f, 0.5f, 0.15f),
            _ => new Color(0.85f, 0.85f, 0.85f),
        };

        public static string Nom(Clan clan) => clan switch
        {
            Clan.Hill => Langue.T("Clan des Hill"),
            Clan.Reed => Langue.T("Clan des Reed"),
            Clan.Fox => Langue.T("Clan des Fox"),
            _ => "",
        };
    }
}
