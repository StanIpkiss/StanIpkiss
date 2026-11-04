namespace Ranch
{
    // Les couleurs des textes enrichis (<color=…>) de l'interface, au même endroit pour toutes les fiches.
    public static class CouleursTexte
    {
        public const string Ok = "#8EE07A";        // vert : rempli, profite
        public const string Manque = "#FF7A6A";    // rouge clair : exigence manquée, refus
        public const string Danger = "#FF5A4A";    // rouge : jauge au plus bas
        public const string Attention = "#FFB347"; // orange : ne profite plus
        public const string Libelle = "#C8BBA8";   // beige : libellés, détails
        public const string Or = "#FFD966";        // or : prix, palier atteint

        // La même couleur pour une image (les anneaux des jauges).
        public static UnityEngine.Color Vers(string html) => UnityEngine.ColorUtility.TryParseHtmlString(html, out var couleur) ? couleur : UnityEngine.Color.white;
    }
}
