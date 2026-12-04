namespace Ranch
{
    // UNE GRANGE ACHETÉE chez Reed (2026-11-29, Benjamin : « réponse B ») : livrée au stock de la propriété du joueur, posée depuis son PC
    // comme un poulailler, VIDE (Grange.Achetee : pas de stock de départ) ; sauvée avec sa place et son stock. Le bâtiment acheté
    // (BatimentAchete, sa ligne dans la table) ; la grange elle-même reste le composant Grange, à côté.
    public class GrangeAchetee : BatimentAchete
    {
        public override TypeBatiment Type => TypeBatiment.Grange;

        public override string RefusRanger()
        {
            var grange = GetComponentInChildren<Grange>(true);   // (sur l'enfant « Stock » du prefab)
            return grange && !grange.Contenu.Vide ? "il y a du foin dedans" : null;
        }
    }
}
