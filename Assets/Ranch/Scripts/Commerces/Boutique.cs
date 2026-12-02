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

        // Un VÉHICULE à vendre (2026-11-14, matériel agricole : voiture citerne, quad avec remorque) : garé dans la scène et caché jusqu'à
        // l'achat ; un seul exemplaire (acheté : « Possédé »).
        [System.Serializable]
        public class VehiculeEnVente
        {
            [Tooltip("Le véhicule, garé dans la scène, caché (désactivé) jusqu'à l'achat.")]
            public GameObject vehicule;
            public string nom = "Véhicule";
            public string categorie = "Véhicules";
            [Tooltip("Prix à part (-1 : celui des réglages : voiture citerne, quad).")]
            public int prix = -1;
            [TextArea(1, 3)] public string description;
            public Sprite image;
            [Tooltip("Il faut posséder cet objet pour l'acheter (ex. une bonbonne avant la voiture citerne).")]
            public bool exigeObjet;
            public TypeObjet objetRequis;
            [Tooltip("La raison affichée tant qu'il manque (ex. « Achète d'abord une bonbonne »).")]
            public string sansObjet = "";
        }

        [SerializeField] string titreBoutique = "Boutique";
        [SerializeField] List<Article> articles = new List<Article>();
        [SerializeField] List<VehiculeEnVente> vehicules = new List<VehiculeEnVente>();
        [Tooltip("La place de retrait : un véhicule acheté « au magasin » y est garé (déjà prise : juste à côté). Vide : il reste où il est.")]
        [SerializeField] Transform placeRetrait;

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
            foreach (var v in vehicules)
            {
                if (v == null || !v.vehicule) continue;
                var vente = v;
                int prix = vente.prix >= 0 ? vente.prix : PrixVehicule(vente.vehicule);
                bool manque = vente.exigeObjet && Joueur && !Joueur.Inventaire.Possede(vente.objetRequis);
                // le véhicule du parking RESTE en vitrine : chaque achat en donne un neuf (Benjamin, 2026-11-14 : « le joueur peut acheter
                // plusieurs véhicules, pas qu'un »)
                var livraisons = Livraisons(vente.nom, out var proprietes);
                liste.Add(new Produit
                {
                    groupe = string.IsNullOrEmpty(vente.categorie) ? "Véhicules" : vente.categorie,
                    nom = vente.nom,
                    image = vente.image,
                    prix = prix,
                    description = vente.description,
                    caracteristiques = CaracteristiquesVehicule(vente.vehicule),
                    refus = refusCommun ?? (manque ? (string.IsNullOrEmpty(vente.sansObjet) ? $"Achète d'abord : {ObjetAPoser.Nom(vente.objetRequis)}" : vente.sansObjet)
                        : prix <= 0 ? "Pas encore disponible" : null),
                    donner = () => Donner(vente, null, placeRetrait),
                    annonce = $"{vente.nom} : garé devant le magasin",
                    // où le récupérer (Benjamin, 2026-11-14) : ici, ou livré dans une de ses propriétés
                    livraisons = livraisons,
                    livrerA = i => Donner(vente, i > 0 && i - 1 < proprietes.Count ? proprietes[i - 1] : (ProprietesJoueur.Propriete?)null, placeRetrait),
                });
            }
            return liste;
        }

        // Le véhicule acheté : un NEUF, copie de celui exposé (qui reste en vitrine) ; livré : garé à côté de cette propriété ; au magasin :
        // sur la place de retrait (déjà prise : à côté). Il entre dans la liste des véhicules du joueur (à ramener s'il le perd).
        static void Donner(VehiculeEnVente vente, ProprietesJoueur.Propriete? livraison, Transform placeRetrait)
        {
            var modele = vente.vehicule;
            var neuf = CopierVehicule(vente);
            if (livraison.HasValue) ProprietesJoueur.Livrer(neuf, livraison.Value);
            else if (placeRetrait) ProprietesJoueur.GarerSurPlace(neuf, placeRetrait);
            else ProprietesJoueur.GarerSurPlace(neuf, modele.transform);
            VehiculesDuJoueur.Ajouter(neuf, vente.nom);
        }

        // Un exemplaire neuf du véhicule exposé (qui reste en vitrine), garé provisoirement au-dessus de lui ; même nom que lui (c'est par
        // ce nom que la sauvegarde retrouve son modèle).
        static GameObject CopierVehicule(VehiculeEnVente vente)
        {
            var modele = vente.vehicule;
            var neuf = Instantiate(modele, modele.transform.position + Vector3.up * 50f, modele.transform.rotation);
            neuf.name = modele.name;
            var enVitrine = neuf.GetComponent<VehiculeEnVitrine>();
            if (enVitrine) DestroyImmediate(enVitrine);
            neuf.SetActive(true);
            return neuf;
        }

        // SAUVEGARDE (2026-11-17, audit : les véhicules achetés n'étaient pas sauvés) : recrée un véhicule acheté, par le même chemin que
        // l'achat (copie du modèle exposé dont le nom est « modele »), à sa place sauvée, SANS payer, et le remet dans la liste des véhicules
        // du joueur sous son nom (« nom »). Null : aucun magasin de la scène n'expose ce modèle.
        public static GameObject RecreerVehicule(string modele, string nom, Vector3 position, Quaternion rotation)
        {
            if (string.IsNullOrEmpty(modele)) return null;
            foreach (var boutique in FindObjectsByType<Boutique>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (var vente in boutique.vehicules)
                {
                    if (vente == null || !vente.vehicule || vente.vehicule.name != modele) continue;
                    var neuf = CopierVehicule(vente);
                    PlacerVehicule(neuf, position, rotation);
                    VehiculesDuJoueur.Ajouter(neuf, string.IsNullOrEmpty(nom) ? vente.nom : nom);
                    return neuf;
                }
            return null;
        }

        // Le véhicule posé exactement à cette place (comme ProprietesJoueur le gare : contrôleur coupé, corps physique arrêté).
        static void PlacerVehicule(GameObject vehicule, Vector3 position, Quaternion rotation)
        {
            var controleur = vehicule.GetComponent<CharacterController>();
            if (controleur) controleur.enabled = false;
            vehicule.transform.SetPositionAndRotation(position, rotation);
            if (controleur) controleur.enabled = true;
            if (vehicule.TryGetComponent(out Rigidbody corps))
            {
                corps.position = position;
                corps.rotation = rotation;
                if (!corps.isKinematic) { corps.linearVelocity = Vector3.zero; corps.angularVelocity = Vector3.zero; }
            }
            Physics.SyncTransforms();
        }

        // La place de retrait de ce magasin (où ramener un véhicule perdu), sinon null.
        public Transform PlaceRetrait => placeRetrait;

        // Les choix « où le récupérer » : au magasin (le premier), puis chaque habitation du joueur, à choisir sur la carte (« Choisir mon
        // ranch », MenuCommerce).
        static List<Destination> Livraisons(string nom, out List<ProprietesJoueur.Propriete> proprietes)
        {
            proprietes = ProprietesJoueur.Habitations();
            var liste = new List<Destination> { new Destination { nom = "Au magasin", annonce = $"{nom} : garé devant le magasin" } };
            foreach (var p in proprietes)
                liste.Add(new Destination { nom = p.nom, annonce = $"{nom} : livré à {p.nom}", surCarte = true, position = p.centre });
            return liste;
        }

        // Le prix d'un véhicule dans les réglages : la voiture citerne (sa cuve), le quad (sa remorque à foin).
        int PrixVehicule(GameObject vehicule)
        {
            if (!reglages) return 0;
            if (vehicule.GetComponentInChildren<Citerne>(true)) return reglages.prixCiterne;
            if (vehicule.GetComponentInChildren<QuadFoin>(true)) return reglages.prixQuad;
            if (vehicule.GetComponentInChildren<Remorque>(true)) return reglages.prixRemorqueBetail;
            return 0;
        }

        static List<Caracteristique> CaracteristiquesVehicule(GameObject vehicule)
        {
            var liste = new List<Caracteristique>();
            var cuve = vehicule.GetComponentInChildren<Citerne>(true);
            if (cuve) liste.Add(new Caracteristique { icone = IconesBoucher.Stock(), nom = "Stock max", valeur = $"{cuve.Capacite:0} L" });
            var remorque = vehicule.GetComponentInChildren<QuadFoin>(true);
            if (remorque) liste.Add(new Caracteristique { icone = IconesBoucher.Stock(), nom = "Stock max", valeur = $"{remorque.Capacite:0}" });
            var betail = vehicule.GetComponentInChildren<Remorque>(true);
            if (betail) liste.Add(new Caracteristique { icone = IconesBoucher.Cases(), nom = "Places", valeur = $"{betail.PlacesBetes}" });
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

        // Les exemplaires de la scène déjà trouvés (et le moment où chercher de nouveau quand il n'y en avait pas).
        static readonly Dictionary<(System.Type, int), (Component trouve, float prochaine)> exemplaires = new Dictionary<(System.Type, int), (Component, float)>();
        const float RechercheExemplaire = 5f;

        // Les CARACTÉRISTIQUES d'un objet (2026-11-11, Benjamin : « les détails du produit, le stock max », puis « plus lisible, avec des
        // icônes ; pas « contenance » mais 65 L », puis « une icône générale, comme le stock », pas l'objet : Stock, Règle, Poids, Cases) : une icône et une valeur courte, lues sur un exemplaire de la scène, sinon sur son
        // modèle (prefab). Pour toutes les boutiques.
        public static List<Caracteristique> Caracteristiques(TypeObjet type, GameObject modele, ReglagesRanch r)
        {
            // L'exemplaire trouvé dans la scène est mémorisé (par type, et par TypeObjet pour les récipients) : le menu ouvert redemande les
            // caractéristiques plusieurs fois par seconde. Un exemplaire détruit est cherché de nouveau ; « aucun dans la scène » n'est
            // revérifié qu'après quelques secondes.
            T Exemplaire<T>(System.Func<T, bool> bon = null) where T : Component
            {
                var cle = (typeof(T), bon == null ? -1 : (int)type);
                float maintenant = Time.unscaledTime;
                if (exemplaires.TryGetValue(cle, out var memo))
                {
                    if (memo.trouve) return (T)memo.trouve;
                    // pas d'exemplaire à la dernière recherche, et elle est récente : le modèle (prefab), comme avant
                    if (!memo.trouve && maintenant < memo.prochaine && memo.prochaine < maintenant + RechercheExemplaire * 2f)
                        return modele ? modele.GetComponent<T>() : null;
                }
                foreach (var x in FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (x && (bon == null || bon(x)))
                    {
                        exemplaires[cle] = (x, 0f);
                        return x;
                    }
                exemplaires[cle] = (null, maintenant + RechercheExemplaire);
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
                // le matériel agricole (2026-11-14)
                case TypeObjet.AbreuvoirSimple:
                case TypeObjet.AbreuvoirDouble:
                case TypeObjet.AbreuvoirSource:
                    var pose = Exemplaire<PoseObjets>();
                    var abreuvoir = pose ? pose.Modele(type == TypeObjet.AbreuvoirDouble ? GenreAbreuvoir.Double
                        : type == TypeObjet.AbreuvoirSource ? GenreAbreuvoir.Source : GenreAbreuvoir.Simple) : null;
                    if (abreuvoir) Ajouter(IconesBoucher.Stock(), "Stock max", $"{abreuvoir.Capacite:0} L");
                    if (abreuvoir && abreuvoir.CapaciteCiterne > 0f) Ajouter(IconesBoucher.Stock(), "Citerne", $"{abreuvoir.CapaciteCiterne:0} L");
                    break;
                case TypeObjet.GrandRatelier:
                    var ratelier = Exemplaire<Ratelier>();
                    if (ratelier) Ajouter(IconesBoucher.Stock(), "Stock max", $"{ratelier.ContenanceGrand:0}");
                    break;
                case TypeObjet.AbreuvoirPouleSimple:
                case TypeObjet.AbreuvoirPouleMoyen:
                case TypeObjet.AbreuvoirPouleGrand:
                    var abreuvoirPoule = r ? r.AbreuvoirPoule(ReglagesRanch.RangAbreuvoirPoule(type)) : null;
                    if (abreuvoirPoule) Ajouter(IconesBoucher.Stock(), "Stock max", $"{abreuvoirPoule.Capacite:0} L");
                    break;
                case TypeObjet.MangeoireSimple:
                case TypeObjet.MangeoireMoyenne:
                case TypeObjet.MangeoireGrande:
                    var mangeoire = r ? r.MangeoireDeRang(ReglagesRanch.RangMangeoire(type)) : null;
                    if (mangeoire) Ajouter(IconesBoucher.Poids(), "Stock max", $"{mangeoire.Contenance:0} kg");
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
            TypeObjet.Brouette or TypeObjet.BrouetteMoyenne => "Pour porter le foin jusqu'aux râteliers.",
            TypeObjet.Lasso => "Pour attraper les bêtes.",
            TypeObjet.Selle => "Pour monter le cheval.",
            TypeObjet.Licol => "Pour tenir et mener le cheval.",
            TypeObjet.Longe => "Pour mener le cheval au bout d'une corde.",
            TypeObjet.Brosse => "Pour brosser le cheval.",
            TypeObjet.TuyauArrosage => "Pour laver le cheval.",
            TypeObjet.AbreuvoirSimple => "Le même bac que celui offert avec chaque pâturage : un abreuvoir de plus, moins d'attente au bac.",
            TypeObjet.AbreuvoirDouble => "Un bac plus grand : plus d'eau entre deux passages, et plus de bêtes boivent en même temps.",
            TypeObjet.AbreuvoirSource => "Un bac relié à sa propre citerne, qui le remplit toute seule : elle tient très longtemps entre deux passages.",
            TypeObjet.GrandRatelier => "Remplace le petit râtelier d'un pâturage : plus de foin entre deux passages.",
            TypeObjet.AbreuvoirPouleSimple or TypeObjet.AbreuvoirPouleMoyen or TypeObjet.AbreuvoirPouleGrand =>
                "Un abreuvoir de plus dans un poulailler : plus d'eau entre deux passages au seau, et plus de poules boivent en même temps.",
            TypeObjet.MangeoireSimple or TypeObjet.MangeoireMoyenne or TypeObjet.MangeoireGrande =>
                "Une mangeoire de plus dans un poulailler : plus de graines entre deux sacs, et plus de poules mangent en même temps.",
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

        // Les véhicules à vendre (posés dans la scène par l'outil qui pose le magasin).
        public List<VehiculeEnVente> Vehicules => vehicules;

        // Vend-il cet objet ? (la carte du téléphone classe la boutique par ce qu'elle vend : audit 2026-12-02, plus par son titre)
        public bool Vend(TypeObjet objet)
        {
            foreach (var a in articles) if (a != null && a.objet == objet) return true;
            return false;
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
