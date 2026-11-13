using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Une BOUTIQUE RÉGLABLE (2026-11-11, Benjamin : « j'ai peur de tout mettre dans le general store : un vendeur qui vend spécialement
    // les choses des chevaux », et d'accord pour « un seul script réglé dans l'inspecteur ») : sur le PNJ qui vend (avec VendeurMenu),
    // la liste de ce qu'il vend, chaque article avec sa catégorie (les catégories à gauche de l'interface des commerces, MenuCommerce).
    // Pas de code par boutique : la sellerie, la quincaillerie… ne diffèrent que par leur liste.
    //  - prix : celui des réglages (ReglagesRanch.PrixObjet), ou celui de l'article s'il en a un (≥ 0) ;
    //  - image et modèle : remplis tout seuls dans l'éditeur (le prefab de l'objet dans Prefabs/Objets ; l'image de l'objet tenu) ;
    //  - description : celle de l'article, sinon une phrase par défaut ;
    //  - le terrain (facultatif) : tant que la pancarte « À VENDRE » n'est pas achetée, tout est grisé ; pendant le tutoriel (une étape
    //    d'achat en cours), « Pas maintenant ».
    // Ce qu'on achète va dans l'inventaire (une case par exemplaire).
    public class Boutique : MenuMagasin
    {
        [System.Serializable]
        public class Article
        {
            public TypeObjet objet;
            [Tooltip("La catégorie (à gauche du menu) : « Transport », « Utilitaire », « Sellerie »…")]
            public string categorie = "Divers";
            [Tooltip("Prix à part (-1 : celui des réglages, ReglagesRanch).")]
            public int prix = -1;
            [Tooltip("Vide : une phrase par défaut.")]
            [TextArea(1, 3)] public string description;
            [Tooltip("Rempli tout seul dans l'éditeur (l'image de l'objet).")]
            public Sprite image;
            [Tooltip("Rempli tout seul dans l'éditeur : le prefab copié à l'achat (objets tenus, brouette) quand la scène n'en a pas à copier.")]
            public GameObject modele;
        }

        [SerializeField] string titreBoutique = "Boutique";
        [SerializeField] List<Article> articles = new List<Article>();

        [Tooltip("Facultatif : la pancarte « À VENDRE » du terrain du joueur ; tant qu'il n'est pas acheté, la boutique est grisée.")]
        [SerializeField] PanneauTerrain terrain;

        protected override string Titre => titreBoutique;

        Mains Joueur => mains ? mains : (mains = FindAnyObjectByType<Mains>());

        protected override List<Produit> Produits()
        {
            var liste = new List<Produit>();
            bool restreint = EtapeAchat.Restreint(out _) || EtapeVendreOeufs.Restreint;
            string refusCommun = terrain && !terrain.Achete ? "Achète d'abord ton terrain" : restreint ? "Pas maintenant" : null;
            foreach (var a in articles)
            {
                if (a == null) continue;
                var article = a;
                int prix = article.prix >= 0 ? article.prix : reglages ? reglages.PrixObjet(article.objet) : 0;
                liste.Add(new Produit
                {
                    groupe = string.IsNullOrEmpty(article.categorie) ? "Divers" : article.categorie,
                    nom = ObjetAPoser.Nom(article.objet),
                    image = article.image ? article.image : Joueur ? Joueur.Inventaire.ImageDe(article.objet) : null,
                    prix = prix,
                    description = string.IsNullOrEmpty(article.description) ? DescriptionParDefaut(article.objet) : article.description,
                    caracteristiques = Caracteristiques(article.objet, article.modele, reglages),
                    versInventaire = true,
                    refus = refusCommun ?? (prix <= 0 ? "Pas encore disponible" : null),
                    donnerOuEchoue = () => Donner(article),
                });
            }
            return liste;
        }

        bool Donner(Article article)
        {
            var m = Joueur;
            if (!m) return false;
            IObjetInventaire objet = m.Inventaire.Nouveau(article.objet);
            if (objet == null || (objet is Object o && !o)) objet = DepuisModele(article);
            if (objet == null)
            {
                Debug.LogWarning($"Ranch : la boutique « {titreBoutique} » n'a pas pu créer « {ObjetAPoser.Nom(article.objet)} » (pas de modèle) : l'achat est rendu.", this);
                return false;
            }
            m.Inventaire.Ajouter(objet);
            return true;
        }

        // Le prefab de l'article, copié (la scène n'a pas d'exemplaire à copier : la carte principale n'a pas de brouette…).
        static IObjetInventaire DepuisModele(Article article)
        {
            if (!article.modele) return null;
            if (article.modele.TryGetComponent(out Brouette brouette)) return brouette.Copier(article.objet == TypeObjet.BrouetteMoyenne);
            if (article.modele.TryGetComponent(out ObjetTenu tenu))
            {
                var copie = Instantiate(tenu);
                copie.name = tenu.name;
                copie.Ranger();
                return copie;
            }
            return null;
        }

        // Les CARACTÉRISTIQUES d'un objet (2026-11-11, Benjamin : « les détails du produit, le stock max », puis « plus lisible, avec des
        // icônes ; pas « contenance » mais 65 L », puis « une icône générale, comme le stock », pas l'objet : Stock, Règle, Poids, Cases) : une icône et une valeur courte, lues sur un exemplaire de la scène, sinon sur son
        // modèle (prefab). Pour toutes les boutiques.
        public static List<Caracteristique> Caracteristiques(TypeObjet type, GameObject modele, ReglagesRanch r)
        {
            T Exemplaire<T>(System.Func<T, bool> bon = null) where T : Component
            {
                foreach (var x in FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (x && (bon == null || bon(x))) return x;
                return modele ? modele.GetComponent<T>() : null;
            }
            var liste = new List<Caracteristique>();
            void Ajouter(Sprite icone, string nom, string valeur) => liste.Add(new Caracteristique { icone = icone, nom = nom, valeur = valeur });
            switch (type)
            {
                case TypeObjet.Seau:
                case TypeObjet.Bonbonne:
                    var recipient = Exemplaire<Recipient>(x => x.Type == type);
                    if (recipient) Ajouter(IconesBoucher.Stock(), "Stock max", $"{recipient.Capacite:0} L");
                    break;
                case TypeObjet.Panier:
                    var panier = Exemplaire<Panier>();
                    if (panier) Ajouter(IconesBoucher.Stock(), "Stock max", string.Format(Langue.T("{0} œufs"), panier.Contenance));
                    break;
                case TypeObjet.Brouette:
                case TypeObjet.BrouetteMoyenne:
                    var brouette = Exemplaire<Brouette>();
                    if (brouette) Ajouter(IconesBoucher.Stock(), "Stock max", $"{(type == TypeObjet.BrouetteMoyenne ? brouette.ContenanceMoyenne : brouette.ContenanceSimple):0}");
                    break;
                case TypeObjet.Lasso:
                    var lasso = Exemplaire<Lasso>();
                    if (lasso) Ajouter(IconesBoucher.Regle(), "Longueur", $"{lasso.LongueurCorde:0} m");
                    break;
                case TypeObjet.SacGraines5:
                case TypeObjet.SacGraines10:
                case TypeObjet.SacGraines20:
                    var sac = r ? r.SacDeType(type) : null;
                    if (sac) Ajouter(IconesBoucher.Poids(), "Poids", $"{sac.Contenance:0} kg");
                    break;
                case TypeObjet.CoffrePetit:
                case TypeObjet.Coffre:
                case TypeObjet.CoffreGrand:
                    var coffre = r ? r.CoffreDeRang(ReglagesRanch.RangCoffre(type)) : null;
                    if (coffre) Ajouter(IconesBoucher.Cases(), "Emplacements", $"{coffre.NombreCases}");
                    break;
            }
            return liste;
        }

        // Les mêmes, en une ligne de texte (l'ancien panneau des magasins).
        public static string Details(List<Caracteristique> caracteristiques) =>
            caracteristiques == null ? "" : string.Join(" · ", caracteristiques.ConvertAll(c => c.valeur));

        static string DescriptionParDefaut(TypeObjet type) => type switch
        {
            TypeObjet.Seau => "Pour apporter l'eau de la source à l'abreuvoir.",
            TypeObjet.Bonbonne => "Même geste que le seau, avec plus d'eau à chaque aller-retour.",
            TypeObjet.Panier => "Pour ramasser les œufs des nids.",
            TypeObjet.Brouette or TypeObjet.BrouetteMoyenne => "Charge-la à la fourche, puis vide-la dans un râtelier.",
            TypeObjet.Lasso => "Pour attraper les bêtes.",
            TypeObjet.Selle => "Pour monter le cheval.",
            TypeObjet.Licol => "Pour tenir et mener le cheval.",
            TypeObjet.Longe => "Pour mener le cheval au bout d'une corde.",
            TypeObjet.Brosse => "Pour brosser le cheval.",
            TypeObjet.TuyauArrosage => "Pour laver le cheval.",
            _ => "",
        };

#if UNITY_EDITOR
        // Pour les outils de l'éditeur (la commande qui crée la sellerie).
        public void Regler(string titre, ReglagesRanch lesReglages, List<Article> lesArticles)
        {
            titreBoutique = titre;
            reglages = lesReglages;
            articles = lesArticles;
            OnValidate();
        }

        // L'image et le modèle de chaque article, trouvés tout seuls (jamais écrasés s'ils sont déjà remplis).
        void OnValidate()
        {
            if (articles == null) return;
            foreach (var article in articles)
            {
                if (article == null || (article.image && article.modele)) continue;
                var prefab = PrefabDe(article.objet);
                if (!prefab) continue;
                if (!article.modele) article.modele = prefab;
                if (!article.image && prefab.TryGetComponent(out ObjetTenu tenu) && tenu.Image) article.image = tenu.Image;
            }
        }

        static GameObject PrefabDe(TypeObjet type)
        {
            if (type == TypeObjet.Brouette || type == TypeObjet.BrouetteMoyenne)
                return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Objets/Brouette.prefab");
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Ranch/Prefabs/Objets" }))
            {
                var go = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                if (go && go.TryGetComponent(out ObjetTenu tenu) && tenu.Type == type) return go;
            }
            return null;
        }
#endif
    }
}
