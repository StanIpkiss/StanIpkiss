namespace Ranch
{
    // Tout ce qui peut aller dans l'inventaire du joueur.
    public enum TypeObjet
    {
        Seau, Bonbonne, Brouette, BrouetteMoyenne,
        AbreuvoirDouble, AbreuvoirSource, GrandRatelier, Terrain,
        // Ajouté à la fin : l'ordre des valeurs est enregistré dans les scènes.
        AbreuvoirSimple,
        Panier,
        SacGraines5, SacGraines10, SacGraines20,
        AbreuvoirPouleSimple, AbreuvoirPouleMoyen, AbreuvoirPouleGrand,
        MangeoireSimple, MangeoireMoyenne, MangeoireGrande,
        Cigarette,
        Lasso,
        Coffre,
        CoffrePetit, CoffreGrand,
        Selle,
        TuyauArrosage,
        Brosse,
        Licol,
        Longe,
        // Une affaire qu'on transporte (carton, meuble : ObjetTransportable), dans le coffre d'un véhicule.
        Affaire,
        // L'arme de poing (2026-11-30, Pistolet).
        Pistolet,
        // Une poule rangée dans le coffre d'un véhicule (2026-12-08, Benjamin : « reprendre le système des slots ») : elle y prend une case.
        Poule,
        // La fourche à fumier (2026-12-16, Fourche).
        Fourche,
        // Le fer à marquer (2026-12-18, FerAMarquer).
        FerAMarquer,
        // Les outils de John au ranch (2026-12-29, OutilDuJoueur) : faucher le foin, monter un chantier.
        Faux,
        Marteau,
    }

    // Un objet de l'inventaire.
    public interface IObjetInventaire
    {
        TypeObjet Type { get; }
        // Le niveau d'un terrain (0 pour le reste).
        int Niveau { get; }
        // Le met dans les mains du joueur.
        void Sortir(Mains mains);
        // Le range : il disparaît du monde, avec ce qu'il contient.
        void Ranger();
    }

    // Un objet à poser ou à installer, qui n'existe dans le monde qu'une fois posé : un abreuvoir (posé
    // où l'on veut dans un pâturage) ou un grand râtelier (installé sur celui d'un pâturage).
    // En main, rien n'est tenu : c'est PoseObjets qui montre où il ira.
    public class ObjetAPoser : IObjetInventaire
    {
        public TypeObjet Type { get; }
        public int Niveau { get; }

        public ObjetAPoser(TypeObjet type, int niveau = 0)
        {
            Type = type;
            Niveau = niveau;
        }

        public void Sortir(Mains mains) { }
        public void Ranger() { }

        public static string Nom(TypeObjet type, int niveau = 0) => type switch
        {
            TypeObjet.Seau => "Seau",
            TypeObjet.Bonbonne => "Bonbonne",
            TypeObjet.Brouette => "Brouette",
            TypeObjet.BrouetteMoyenne => "Brouette moyenne",
            TypeObjet.AbreuvoirSimple => "Abreuvoir simple",
            TypeObjet.AbreuvoirDouble => "Abreuvoir double",
            TypeObjet.AbreuvoirSource => "Abreuvoir relié à la source",
            TypeObjet.GrandRatelier => "Grand râtelier",
            TypeObjet.Panier => "Panier",
            TypeObjet.SacGraines5 => "Sac de graines 5 kg",
            TypeObjet.SacGraines10 => "Sac de graines 10 kg",
            TypeObjet.SacGraines20 => "Sac de graines 20 kg",
            TypeObjet.AbreuvoirPouleSimple => "Abreuvoir simple (poulailler)",
            TypeObjet.AbreuvoirPouleMoyen => "Abreuvoir moyen (poulailler)",
            TypeObjet.AbreuvoirPouleGrand => "Abreuvoir grand (poulailler)",
            TypeObjet.MangeoireSimple => "Mangeoire simple",
            TypeObjet.MangeoireMoyenne => "Mangeoire moyenne",
            TypeObjet.MangeoireGrande => "Mangeoire grande",
            TypeObjet.Cigarette => "Cigarette",
            TypeObjet.Lasso => "Lasso",
            TypeObjet.Selle => "Selle",
            TypeObjet.TuyauArrosage => "Tuyau d'arrosage",
            TypeObjet.Brosse => "Brosse",
            TypeObjet.Licol => "Licol",
            TypeObjet.Longe => "Longe",
            TypeObjet.CoffrePetit => "Petit coffre",
            TypeObjet.Coffre => "Coffre moyen",
            TypeObjet.CoffreGrand => "Grand coffre",
            TypeObjet.Pistolet => "Pistolet",
            TypeObjet.Poule => "Poule",
            TypeObjet.Fourche => "Fourche",
            TypeObjet.FerAMarquer => "Fer à marquer",
            TypeObjet.Faux => "Faux",
            TypeObjet.Marteau => "Marteau",
            _ => $"Pâturage niveau {niveau}",
        };

        public static string Nom(IObjetInventaire objet) => Nom(objet.Type, objet.Niveau);
    }
}
