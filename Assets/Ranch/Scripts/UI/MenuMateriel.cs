using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Le magasin de matériel du ranch. Ce qu'on achète arrive dans l'inventaire du joueur, sauf les
    // véhicules : ils apparaissent garés devant le magasin (un seul exemplaire de chacun).
    // Eau : seau (40), bonbonne (65), voiture citerne (120, après une bonbonne).
    // Foin : brouette simple (80), brouette moyenne (110), quad avec remorque (400, après une brouette moyenne).
    // Pâturages : abreuvoirs simple, double et relié à la source (posés où l'on veut), grand râtelier (installé sur place).
    public class MenuMateriel : MenuMagasin
    {
        [Tooltip("La voiture citerne, garée devant le magasin, cachée jusqu'à l'achat.")]
        [SerializeField] GameObject voitureCiterne;
        [Tooltip("Le quad et sa remorque, garés devant le magasin, cachés jusqu'à l'achat.")]
        [SerializeField] GameObject quad;

        [Header("Images des produits")]
        [SerializeField] Sprite imageSeau;
        [SerializeField] Sprite imageBonbonne;
        [SerializeField] Sprite imageCiterne;
        [SerializeField] Sprite imageBrouette;
        [SerializeField] Sprite imageQuad;
        [SerializeField] Sprite imageAbreuvoir;
        [SerializeField] Sprite imageAbreuvoirDouble;
        [SerializeField] Sprite imageAbreuvoirSource;
        [SerializeField] Sprite imageRatelier;

        protected override string Titre => "Matériel du ranch";

        // Un objet de l'inventaire, acheté à l'unité.
        Produit Objet(string groupe, TypeObjet type, Sprite image, int prix, string details, string description, string refus = null, int limite = 99) =>
            new Produit
            {
                groupe = groupe, nom = ObjetAPoser.Nom(type), image = image, prix = prix, details = details,
                description = description, refus = refus, limite = limite, versInventaire = true,
                donner = () => mains.Inventaire.Ajouter(mains.Inventaire.Nouveau(type)),
            };

        // Un véhicule : un seul ; acheté, il apparaît garé devant le magasin.
        Produit Vehicule(string groupe, string nom, GameObject vehicule, Sprite image, int prix, string details, string description,
            TypeObjet requis, string manque) =>
            new Produit
            {
                groupe = groupe, nom = nom, image = image, prix = prix, details = details, limite = 1,
                description = description + " Acheté, il t'attend garé juste devant le magasin.",
                refus = vehicule.activeSelf ? "Possédé" : !mains.Inventaire.Possede(requis) ? manque : null,
                donner = () => vehicule.SetActive(true),
                annonce = $"{nom} : garé devant le magasin",
            };

        // Les contenances viennent des objets eux-mêmes (réglées sur leurs prefabs).
        static string Contenance(float valeur) => valeur > 0f ? $"Contenance : {valeur:0}" : "";

        protected override List<Produit> Produits()
        {
            var r = reglages;
            var seau = FindAnyObjectByType<Seau>(FindObjectsInactive.Include);
            var bonbonne = FindAnyObjectByType<Bonbonne>(FindObjectsInactive.Include);
            var brouette = FindAnyObjectByType<Brouette>(FindObjectsInactive.Include);
            var ratelier = FindAnyObjectByType<Ratelier>(FindObjectsInactive.Include);
            var pose = FindAnyObjectByType<PoseObjets>(FindObjectsInactive.Include);
            var cuve = voitureCiterne ? voitureCiterne.GetComponentInChildren<Citerne>(true) : null;
            var remorqueQuad = quad ? quad.GetComponentInChildren<QuadFoin>(true) : null;
            Abreuvoir simple = pose ? pose.Modele(GenreAbreuvoir.Simple) : null,
                double_ = pose ? pose.Modele(GenreAbreuvoir.Double) : null,
                source = pose ? pose.Modele(GenreAbreuvoir.Source) : null;

            const string eau = "Transport de l'eau", foin = "Transport du foin", paturages = "Pour les pâturages";
            const string aInstaller = " Va dans ton inventaire : prends-le en main et vise le râtelier d'un pâturage pour l'installer [E].";
            const string aPoser = " Va dans ton inventaire : prends-le en main et pose-le où tu veux dans un pâturage [E] ([R] pour le tourner).";
            return new List<Produit>
            {
                Objet(eau, TypeObjet.Seau, imageSeau, r.prixSeau, Contenance(seau ? seau.Capacite : 0f),
                    "Remplis-le à la source, puis vide-le dans un abreuvoir. Avec plusieurs seaux, tu portes plus d'eau à chaque voyage."),
                Objet(eau, TypeObjet.Bonbonne, imageBonbonne, r.prixBonbonne,
                    bonbonne && seau ? $"Contenance : {bonbonne.Capacite:0} (seau : {seau.Capacite:0})" : "",
                    "Même geste que le seau, avec plus d'eau à chaque aller-retour à pied."),
                Vehicule(eau, "Voiture citerne", voitureCiterne, imageCiterne, r.prixCiterne, Contenance(cuve ? cuve.Capacite : 0f),
                    "Une voiture avec une grosse cuve. Remplis-la à la source avec son tuyau et sa pompe, puis vide-la dans les abreuvoirs.",
                    TypeObjet.Bonbonne, "Achète d'abord une bonbonne"),
                Objet(foin, TypeObjet.Brouette, imageBrouette, r.prixBrouette, Contenance(brouette ? brouette.ContenanceSimple : 0f),
                    "Charge-la à la fourche au stock de la grange, puis vide-la dans un râtelier."),
                Objet(foin, TypeObjet.BrouetteMoyenne, imageBrouette, r.prixBrouetteMoyenne,
                    brouette ? $"Contenance : {brouette.ContenanceMoyenne:0} (brouette simple : {brouette.ContenanceSimple:0})" : "",
                    "Une caisse plus grande : moins d'allers-retours entre la grange et les râteliers."),
                Vehicule(foin, "Quad avec remorque", quad, imageQuad, r.prixQuad, Contenance(remorqueQuad ? remorqueQuad.Capacite : 0f),
                    "Gare la remorque près du stock de la grange et appuie sur [E] : elle se charge toute seule. Près d'un râtelier, [E] la vide dedans.",
                    TypeObjet.BrouetteMoyenne, "Achète d'abord une brouette moyenne"),
                Objet(paturages, TypeObjet.AbreuvoirSimple, imageAbreuvoir, r.prixAbreuvoirSimple, Contenance(simple ? simple.Capacite : 0f),
                    "Le même bac que celui offert avec chaque pâturage : un abreuvoir de plus, moins d'attente au bac." + aPoser),
                Objet(paturages, TypeObjet.AbreuvoirDouble, imageAbreuvoirDouble, r.prixAbreuvoirDouble,
                    double_ && simple ? $"Contenance : {double_.Capacite:0} (simple : {simple.Capacite:0})" : "",
                    "Un bac plus grand : plus d'eau entre deux passages, et plus de bêtes boivent en même temps." + aPoser),
                Objet(paturages, TypeObjet.AbreuvoirSource, imageAbreuvoirSource, r.prixAbreuvoirSource,
                    source ? $"Citerne : {source.CapaciteCiterne:0} · bac : {source.Capacite:0}" : "",
                    "Un bac relié à sa propre citerne, qui le remplit toute seule. Remplis la citerne à la voiture citerne : elle tient très longtemps entre deux passages." + aPoser),
                Objet(paturages, TypeObjet.GrandRatelier, imageRatelier, r.prixGrandRatelier,
                    ratelier ? $"Contenance : {ratelier.ContenanceGrand:0} (petit : {ratelier.ContenancePetit:0})" : "",
                    "Remplace le petit râtelier d'un pâturage : plus de foin entre deux passages." + aInstaller),
                AbreuvoirPoule(TypeObjet.AbreuvoirPouleSimple),
                AbreuvoirPoule(TypeObjet.AbreuvoirPouleMoyen),
                AbreuvoirPoule(TypeObjet.AbreuvoirPouleGrand),
                Mangeoire(TypeObjet.MangeoireSimple),
                Mangeoire(TypeObjet.MangeoireMoyenne),
                Mangeoire(TypeObjet.MangeoireGrande),
                ProduitPanier(),
                ProduitLasso(),
                ProduitCoffre(TypeObjet.CoffrePetit),
                ProduitCoffre(TypeObjet.Coffre),
                ProduitCoffre(TypeObjet.CoffreGrand),
            };
        }

        // Un coffre de plus : posé où l'on veut dans la propriété (autour d'un poulailler, par exemple).
        Produit ProduitCoffre(TypeObjet type)
        {
            int rang = ReglagesRanch.RangCoffre(type);
            var modele = reglages.CoffreDeRang(rang);
            return Objet("Rangements", type, reglages.ImageCoffre(rang), reglages.PrixCoffre(rang),
                modele ? $"{modele.NombreCases} cases" : "",
                "Un coffre à poser où tu veux dans ta propriété, au bord d'un poulailler par exemple : range-y paniers, seaux et sacs. " +
                "Va dans ton inventaire : prends-le en main et pose-le [E] ([R] pour le tourner) ; tu peux le déplacer ensuite depuis le PC.",
                refus: modele ? null : "Pas encore disponible");
        }

        // Le panier : son image et sa contenance viennent d'un panier de la scène (le modèle des paniers achetés).
        Produit ProduitPanier()
        {
            var modele = Panier.Tous.Count > 0 ? Panier.Tous[0] : null;
            return Objet("Pour les poulaillers", TypeObjet.Panier, modele ? modele.Image : null, reglages.prixPanier,
                modele ? $"Contenance : {modele.Contenance} œufs" : "",
                "Pour ramasser les œufs des nids : prends-le en main et vise un nid [E].");
        }

        // Le lasso : son image et sa longueur de corde viennent d'un lasso de la scène (le modèle des lassos achetés).
        Produit ProduitLasso()
        {
            var modele = Lasso.Tous.Count > 0 ? Lasso.Tous[0] : null;
            return Objet("Pour les bêtes", TypeObjet.Lasso, modele ? modele.Image : null, reglages.prixLasso,
                modele ? $"Corde : {modele.LongueurCorde:0} m" : "",
                "Pour attraper les bêtes.");
        }

        // Une mangeoire de poulailler (réglages : prefab, image et prix par taille) : posée en plus dans un enclos.
        Produit Mangeoire(TypeObjet type)
        {
            int rang = ReglagesRanch.RangMangeoire(type);
            var modele = reglages.MangeoireDeRang(rang);
            return Objet("Pour les poulaillers", type, reglages.ImageMangeoire(rang), reglages.PrixMangeoire(rang),
                modele ? $"Stock de graines : {modele.Contenance:0} kg" : "",
                "Une mangeoire de plus dans un poulailler : plus de graines entre deux sacs, et plus de poules mangent en même temps. " +
                "Va dans ton inventaire : prends-la en main et pose-la où il y a de la place dans l'enclos [E] ([R] pour la tourner).",
                refus: modele ? null : "Pas encore disponible");
        }

        // Un abreuvoir de poulailler (réglages : prefab, image et prix par taille) : posé en plus dans un enclos.
        Produit AbreuvoirPoule(TypeObjet type)
        {
            int rang = ReglagesRanch.RangAbreuvoirPoule(type);
            var modele = reglages.AbreuvoirPoule(rang);
            return Objet("Pour les poulaillers", type, reglages.ImageAbreuvoirPoule(rang), reglages.PrixAbreuvoirPoule(rang),
                modele ? $"Stock d'eau : {modele.Capacite:0}" : "",
                "Un abreuvoir de plus dans un poulailler : plus d'eau entre deux passages au seau, et plus de poules boivent en même temps. " +
                "Va dans ton inventaire : prends-le en main et pose-le où il y a de la place dans l'enclos [E] ([R] pour le tourner).",
                refus: modele ? null : "Pas encore disponible");
        }
    }
}
