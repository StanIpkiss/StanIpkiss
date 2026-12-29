using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Base des magasins (matériel, bêtes, terrains, foin) : à gauche la liste des produits (image, nom,
    // prix), rangés par groupe ; à droite la fiche du produit choisi (grande image, prix, détails,
    // description), la quantité (− / +, jusqu'à ce qu'on peut prendre) et le bouton pour l'acheter.
    // Ce qu'on ne peut pas acheter est grisé, avec la raison. Ce qui va dans l'inventaire du joueur
    // demande une case libre par exemplaire : inventaire plein, pas d'achat.
    public abstract class MenuMagasin : MenuPnj
    {
        [Header("Interface")]
        [SerializeField] TMP_Text texteTitre;
        [Tooltip("Le contenu de la liste qui défile : une ligne par produit, un titre par groupe.")]
        [SerializeField] RectTransform liste;
        [Tooltip("Ligne modèle (cachée), avec ses enfants Image, Nom, Etat et Prix.")]
        [SerializeField] Button modeleLigne;
        [Tooltip("Titre de groupe modèle (caché).")]
        [SerializeField] TMP_Text modeleGroupe;
        [SerializeField] Image grandeImage;
        [SerializeField] TMP_Text texteNom;
        [SerializeField] TMP_Text textePrix;
        [SerializeField] TMP_Text texteDetails;
        [SerializeField] TMP_Text texteDescription;
        [SerializeField] Button boutonAcheter;
        [SerializeField] TMP_Text texteQuantite;
        [SerializeField] Button boutonMoins;
        [SerializeField] Button boutonPlus;

        static readonly Color CouleurLigne = new Color(0.24f, 0.2f, 0.15f);
        static readonly Color CouleurChoisie = new Color(0.3f, 0.45f, 0.2f);
        static readonly Color Or = new Color(1f, 0.85f, 0.4f);

        // L'interface des commerces (2026-11-11, Benjamin : « pour le marchand de matériel, s'inspirer des autres interfaces, avec des
        // catégories sur la gauche en colonne », puis « il remplace l'ancien menu ») : tout magasin s'ouvre dans MenuCommerce (cadre papier
        // comme le boucher ; ses groupes = les rayons à gauche, les produits au milieu, la fiche et « Acheter » à droite) au lieu de son
        // panneau. Même logique d'achat (Catalogue, AcheterDepuis). Seul un magasin dont un produit demande « où l'envoyer ? »
        // (destinations : les bêtes du marché) garde son panneau, tant que MenuCommerce ne sait pas faire ce choix.
        protected override bool OuvrirAilleurs(HorairesOuverture horairesDuCommerce)
        {
            ProprietesJoueur.Invalider();   // les habitations mémorisées sont relues à chaque ouverture d'un commerce
            if (Produits().Exists(p => p.destinations != null)) return false;
            MenuCommerce.Ouvrir(this, mains, horairesDuCommerce);
            return true;
        }

        protected override void FermerAilleurs() => MenuCommerce.FermerMaintenant();

        public string TitreAffiche => Titre;

        // Les produits, prix, refus et quantités possibles, calculés maintenant (pour MenuCommerce).
        public List<Produit> Catalogue()
        {
            var liste = Produits();
            foreach (var produit in liste) Limiter(produit);
            return liste;
        }

        // Achète (ou vend, pour un rachat) « quantite » exemplaires de ce produit, comme le bouton du panneau : combien l'ont été.
        public int AcheterDepuis(Produit produit, int quantite, int livraison = -1)
        {
            if (produit == null || produit.refus != null || produit.destinations != null) return 0;
            // le lieu de livraison choisi (MenuCommerce) : payé, puis livré là
            if (livraison >= 0 && produit.livrerA != null && produit.livraisons != null && livraison < produit.livraisons.Count)
            {
                int livres = 0;
                for (int i = 0; i < Mathf.Clamp(quantite, 1, produit.max); i++)
                {
                    if (!Argent.Depenser(produit.prix)) break;
                    produit.livrerA(livraison);
                    livres++;
                }
                PlaytestTracker.NoterAchat(produit.nom, livres, produit.prix);
                return livres;
            }
            if (produit.donner == null && produit.donnerOuEchoue == null) return 0;
            if (produit.vente)
            {
                int vendus = Mathf.Clamp(quantite, 1, produit.max);
                for (int i = 0; i < vendus; i++)
                {
                    produit.donner();
                    Argent.Ajouter(produit.prix);
                }
                PlaytestTracker.NoterGain(vendus * produit.prix, produit.nom);
                return vendus;
            }
            int achetes = 0;
            for (int i = 0; i < Mathf.Clamp(quantite, 1, produit.max); i++)
            {
                if (!Argent.Depenser(produit.prix)) break;
                if (produit.donnerOuEchoue != null && !produit.donnerOuEchoue())
                {
                    Argent.Rembourser(produit.prix);
                    break;
                }
                if (produit.donnerOuEchoue == null) produit.donner();
                achetes++;
            }
            PlaytestTracker.NoterAchat(produit.nom, achetes, produit.prix);
            return achetes;
        }

        // Une caractéristique d'un produit, pour l'interface des commerces : une icône et une valeur courte (« 65 L », « 12 », « 8 m »).
        public class Caracteristique
        {
            public Sprite icone;
            public string nom;      // ce que c'est : « Eau », « Œufs », « Corde »… (traduit à l'affichage)
            public string valeur;
        }

        public class Produit
        {
            public string groupe, nom, details, description, refus;
            // MenuCommerce les montre en pastilles (icône + valeur) au lieu de « details ».
            public List<Caracteristique> caracteristiques;
            public Sprite image;
            public int prix;
            // Ce que le joueur reçoit pour un exemplaire, une fois payé.
            public Action donner;
            // Variante de « donner » qui peut échouer (le modèle de l'objet manque…) : faux = rien n'est donné, et l'argent est rendu.
            public Func<bool> donnerOuEchoue;
            // Chaque exemplaire prend une case de l'inventaire du joueur.
            public bool versInventaire;
            // Le plus qu'on peut en prendre (hors argent et cases libres).
            public int limite = 99;
            // Calculé : combien le joueur peut en prendre maintenant.
            public int max;
            // Le message à l'achat, quand il ne va pas dans l'inventaire (où le trouver).
            public string annonce;
            // Vrai : c'est le marchand qui achète (le joueur vend, et reçoit le prix). « limite » dit alors combien
            // le joueur en a à vendre ; « donner » retire un exemplaire de chez lui.
            public bool vente;
            // S'il y en a : « Acheter » demande d'abord où l'envoyer (une ligne par destination),
            // et c'est « donnerA » (index de la destination) qui le donne.
            public List<Destination> destinations;
            public Action<int> donnerA;
            // S'il y en a (2026-11-14, Benjamin : les véhicules de Beckwood Trucks) : après « Oui », MenuCommerce demande OÙ le récupérer
            // (ici, au magasin, ou livré dans une de ses propriétés) ; l'achat payé, c'est « livrerA » (index du choix) qui le donne.
            public List<Destination> livraisons;
            public Action<int> livrerA;
            // (2026-11-29, les bêtes du marché : « une fenêtre qui dit où les envoyer, les options ce sont mes terrains ») : la question de
            // ce choix (« {0} » = le produit ; vide : « Où récupérer {0} ? ») ; chaque lieu qui n'est pas « sur la carte » est un bouton ;
            // demanderLieu : la question est posée même s'il n'y a qu'un lieu.
            public string questionLivraison;
            public bool demanderLieu;
            // UN TROC (2026-12-29, le voisin : du foin contre un morceau de forêt ouvert) : ce qu'on donne, écrit à la place du prix (« 3 bottes ») ; le mot du bouton ;
            // la question (« {0} » : ce qu'on donne) et sa deuxième ligne. Son « prix » reste à 0, c'est « donnerOuEchoue » qui prend ce qu'on donne.
            public string prixTexte, verbe, question, detailQuestion;
        }

        public class Destination
        {
            public string nom, details;
            // Le message une fois acheté et envoyé là.
            public string annonce;
            // Un lieu à choisir SUR LA CARTE (une habitation du joueur, 2026-11-14) : sa place dans le monde.
            public bool surCarte;
            public Vector3 position;
        }

        class Ligne
        {
            public Image fond, image;
            public TMP_Text nom, etat, prix;
        }

        List<Produit> produits = new List<Produit>();
        // Les produits (prix, stock, refus) sont recalculés quelques fois par seconde, et tout de suite après un achat.
        const float IntervalleCalcul = 0.25f;
        float prochainCalcul;
        bool aRecalculer = true;
        readonly List<Ligne> lignes = new List<Ligne>();
        readonly List<GameObject> objetsListe = new List<GameObject>();
        string formeAffichee;
        int choisi;
        int quantite = 1;
        // Vrai pendant qu'on choisit où envoyer le produit choisi ; la destination sélectionnée (-1 : aucune).
        bool choixDestination;
        int destinationChoisie = -1;

        protected abstract string Titre { get; }
        protected abstract List<Produit> Produits();

        protected override void Awake()
        {
            base.Awake();
            if (!modeleLigne) return;   // pas d'ancien panneau (Boutique) : seulement l'interface des commerces
            modeleLigne.gameObject.SetActive(false);
            modeleGroupe.gameObject.SetActive(false);
            // les sons de l'ancien panneau (survol, clic, refus grisé ; l'achat : le son de la vente, joué par Acheter)
            SonsInterface.Brancher(boutonAcheter, clic: false);
            SonsInterface.Brancher(boutonMoins);
            SonsInterface.Brancher(boutonPlus);
            boutonAcheter.onClick.AddListener(Acheter);
            boutonMoins.onClick.AddListener(() => quantite--);
            boutonPlus.onClick.AddListener(() => quantite++);
        }

        // (2026-12-08, les saccades : la 1re ouverture d'un commerce figeait le jeu 0,7 s, le détourage de toutes ses images d'un coup)
        // Les images des produits sont détourées en avance, une toutes les 0,1 s, quelques secondes après le chargement : à l'ouverture
        // du menu, elles sont prêtes. Même résultat à l'écran.
        System.Collections.IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(4f + UnityEngine.Random.value * 6f);
            List<Produit> produits = null;
            try { produits = Catalogue(); } catch (Exception) { }
            if (produits == null) yield break;
            foreach (var p in produits)
            {
                if (p == null || !p.image || MenuCommerce.ImagePrete(p.image)) continue;
                MenuCommerce.PreparerImage(p.image);
                yield return new WaitForSecondsRealtime(0.1f);
            }
        }

        void Acheter()
        {
            if (choixDestination)
            {
                // Le bouton valide alors la destination sélectionnée.
                if (destinationChoisie >= 0) EnvoyerVers(destinationChoisie);
                else SonsInterface.Sons.commun.refus.Jouer();
                return;
            }
            if (choisi >= produits.Count) return;
            var produit = produits[choisi];
            if (produit.refus != null) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            if (produit.destinations != null)
            {
                SonsInterface.Sons.commun.clic.Jouer();   // d'abord « Où l'envoyer ? »
                choixDestination = true;
                destinationChoisie = -1;
                return;
            }
            if (produit.donner == null && produit.donnerOuEchoue == null) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            if (produit.vente)
            {
                int vendus = Mathf.Clamp(quantite, 1, produit.max);
                for (int i = 0; i < vendus; i++)
                {
                    produit.donner();
                    Argent.Ajouter(produit.prix);
                }
                MenuBoucher.JouerSonVente();
                PlaytestTracker.NoterGain(vendus * produit.prix, produit.nom);
                mains.Inventaire.Annoncer($"{(vendus > 1 ? $"{vendus} × " : "")}{produit.nom} vendu{(vendus > 1 ? "s" : "")} : +{vendus * produit.prix} €");
                quantite = 1;
                aRecalculer = true;
                return;
            }
            int achetes = 0;
            for (int i = 0; i < Mathf.Clamp(quantite, 1, produit.max); i++)
            {
                if (!Argent.Depenser(produit.prix)) break;
                if (produit.donnerOuEchoue != null && !produit.donnerOuEchoue())
                {
                    Argent.Rembourser(produit.prix);
                    break;
                }
                if (produit.donnerOuEchoue == null) produit.donner();
                achetes++;
            }
            PlaytestTracker.NoterAchat(produit.nom, achetes, produit.prix);
            if (achetes > 0) MenuBoucher.JouerSonVente();   // le son de la transaction, comme MenuCommerce
            else SonsInterface.Sons.commun.refus.Jouer();
            if (achetes > 0 && produit.versInventaire)
                mains.Inventaire.Annoncer($"{(achetes > 1 ? $"{achetes} × " : "")}{produit.nom} : dans ton inventaire");
            else if (achetes > 0 && produit.annonce != null)
                mains.Inventaire.Annoncer(produit.annonce);
            quantite = 1;
            aRecalculer = true;
        }

        // Une destination choisie : on paie et on y envoie chaque exemplaire, puis retour aux produits.
        void EnvoyerVers(int destination)
        {
            choixDestination = false;
            destinationChoisie = -1;
            if (choisi >= produits.Count) return;
            var produit = produits[choisi];
            if (produit.refus != null || produit.donnerA == null || destination >= produit.destinations.Count) return;
            int achetes = 0;
            for (int i = 0; i < Mathf.Clamp(quantite, 1, produit.max); i++)
            {
                if (!Argent.Depenser(produit.prix)) break;
                produit.donnerA(destination);
                achetes++;
            }
            PlaytestTracker.NoterAchat(produit.nom, achetes, produit.prix);
            if (achetes > 0) MenuBoucher.JouerSonVente();
            else SonsInterface.Sons.commun.refus.Jouer();
            if (achetes > 0)
                mains.Inventaire.Annoncer($"{(achetes > 1 ? $"{achetes} × " : "")}{produit.nom} : {produit.destinations[destination].annonce}");
            quantite = 1;
            aRecalculer = true;
        }

        // Combien on peut en prendre, et la raison du refus si c'est zéro.
        void Limiter(Produit produit)
        {
            int max = produit.limite;
            if (produit.versInventaire) max = Mathf.Min(max, mains.Inventaire.CasesLibres);
            if (produit.prix > 0 && !produit.vente) max = Mathf.Min(max, Argent.Solde / produit.prix);
            produit.max = Mathf.Max(0, max);
            if (produit.refus != null || produit.max > 0) return;
            if (produit.vente) produit.refus = "Rien à vendre";
            else if (produit.versInventaire && !mains.Inventaire.APlace) produit.refus = "Inventaire plein";
            else if (Argent.Solde < produit.prix) produit.refus = "Pas assez d'argent";
            else produit.refus = "Plus disponible";
        }

        protected override bool Rafraichir()
        {
            texteTitre.text = Langue.T(Titre);
            if (aRecalculer || Time.unscaledTime >= prochainCalcul)
            {
                produits = Produits();
                foreach (var produit in produits) Limiter(produit);
                prochainCalcul = Time.unscaledTime + IntervalleCalcul;
                aRecalculer = false;
            }
            if (produits.Count == 0) return false;
            choisi = Mathf.Clamp(choisi, 0, produits.Count - 1);
            if (choixDestination && (produits[choisi].refus != null || produits[choisi].destinations == null)) choixDestination = false;
            if (choixDestination) return AfficherDestinations(produits[choisi]);

            // La liste ne se reconstruit que si les groupes ou le nombre de produits changent.
            var forme = new System.Text.StringBuilder();
            foreach (var produit in produits) forme.Append(produit.groupe).Append('|');
            if (forme.ToString() != formeAffichee)
            {
                formeAffichee = forme.ToString();
                Reconstruire();
            }

            for (int i = 0; i < produits.Count; i++)
            {
                var produit = produits[i];
                var ligne = lignes[i];
                bool grise = produit.refus != null;
                ligne.fond.color = i == choisi ? CouleurChoisie : CouleurLigne;
                ligne.image.sprite = produit.image;
                ligne.image.enabled = produit.image;
                ligne.nom.text = Langue.T(produit.nom);
                ligne.etat.text = Langue.T(produit.refus ?? produit.details);
                ligne.prix.text = produit.vente ? $"+{produit.prix} €" : $"{produit.prix} €";
                var teinte = grise ? new Color(1f, 1f, 1f, 0.5f) : Color.white;
                ligne.image.color = teinte;
                ligne.nom.color = teinte;
                ligne.prix.color = grise ? new Color(Or.r, Or.g, Or.b, 0.5f) : Or;
            }

            var fiche = produits[choisi];
            grandeImage.sprite = fiche.image;
            grandeImage.enabled = fiche.image;
            texteNom.text = Langue.T(fiche.nom);
            textePrix.text = Langue.T(fiche.vente ? $"Rachat : {fiche.prix} € pièce" : $"{fiche.prix} €");
            texteDetails.text = Langue.T(fiche.details);
            texteDescription.text = Langue.T(fiche.description);
            quantite = Mathf.Clamp(quantite, 1, Mathf.Max(1, fiche.max));
            bool possible = fiche.refus == null;
            texteQuantite.text = Langue.T(!possible ? "" : fiche.vente
                ? $"Quantité : <b>{quantite}</b>   (tu peux en vendre {fiche.max})"
                : $"Quantité : <b>{quantite}</b>   (tu peux en prendre {fiche.max})");
            boutonMoins.gameObject.SetActive(possible);
            boutonPlus.gameObject.SetActive(possible);
            boutonMoins.interactable = quantite > 1;
            boutonPlus.interactable = quantite < fiche.max;
            boutonAcheter.interactable = possible;
            string verbe = fiche.vente ? "Vendre" : "Acheter";
            boutonAcheter.GetComponentInChildren<TMP_Text>().text = Langue.T(fiche.refus ??
                (quantite > 1 ? $"{verbe} {quantite} · {quantite * fiche.prix} €" : $"{verbe} · {fiche.prix} €"));
            return true;
        }

        // « Où l'envoyer ? » : la liste montre un retour aux produits puis les destinations ; un clic
        // en sélectionne une, et le bouton de la fiche valide (paie et envoie là).
        bool AfficherDestinations(Produit produit)
        {
            var destinations = produit.destinations;
            if (destinationChoisie >= destinations.Count) destinationChoisie = -1;
            string forme = "destinations|" + destinations.Count;
            if (forme != formeAffichee)
            {
                formeAffichee = forme;
                ViderListe();
                AjouterTitre("Où l'envoyer ?");
                AjouterLigne(() => choixDestination = false);
                for (int i = 0; i < destinations.Count; i++)
                {
                    int index = i;
                    AjouterLigne(() => destinationChoisie = index);
                }
            }
            var retour = lignes[0];
            retour.fond.color = CouleurLigne;
            retour.image.enabled = false;
            retour.nom.text = Langue.T("← Retour aux produits");
            retour.nom.color = Color.white;
            retour.etat.text = "";
            retour.prix.text = "";
            for (int i = 0; i < destinations.Count; i++)
            {
                var ligne = lignes[i + 1];
                ligne.fond.color = i == destinationChoisie ? CouleurChoisie : CouleurLigne;
                ligne.image.enabled = false;
                ligne.nom.text = Langue.T(destinations[i].nom);
                ligne.nom.color = Color.white;
                ligne.etat.text = Langue.T(destinations[i].details);
                ligne.prix.text = "";
            }
            grandeImage.sprite = produit.image;
            grandeImage.enabled = produit.image;
            texteNom.text = Langue.T(produit.nom);
            textePrix.text = quantite > 1 ? $"{quantite} × {produit.prix} €" : $"{produit.prix} €";
            texteDetails.text = Langue.T(produit.details);
            bool choisie = destinationChoisie >= 0;
            // pas de mode d'emploi (règle « aucun texte d'aide », audit 2026-11-17) : où il ira, ou sa description
            texteDescription.text = Langue.T(choisie
                ? $"Il sera envoyé à {destinations[destinationChoisie].nom}."
                : produit.description ?? "");
            texteQuantite.text = "";
            boutonMoins.gameObject.SetActive(false);
            boutonPlus.gameObject.SetActive(false);
            boutonAcheter.interactable = choisie;
            boutonAcheter.GetComponentInChildren<TMP_Text>().text = Langue.T(choisie
                ? $"Valider · {Mathf.Max(1, quantite) * produit.prix} €"
                : "Aucune propriété choisie");
            return true;
        }

        void ViderListe()
        {
            foreach (var objet in objetsListe) Destroy(objet);
            objetsListe.Clear();
            lignes.Clear();
        }

        void AjouterTitre(string texte)
        {
            var titre = Instantiate(modeleGroupe, liste);
            titre.gameObject.SetActive(true);
            titre.text = Langue.T(texte);
            objetsListe.Add(titre.gameObject);
        }

        void AjouterLigne(UnityEngine.Events.UnityAction clic)
        {
            var bouton = Instantiate(modeleLigne, liste);
            bouton.gameObject.SetActive(true);
            SonsInterface.Brancher(bouton);   // survol et clic de la ligne
            bouton.onClick.AddListener(clic);
            objetsListe.Add(bouton.gameObject);
            var t = bouton.transform;
            lignes.Add(new Ligne
            {
                fond = bouton.GetComponent<Image>(),
                image = t.Find("Image").GetComponent<Image>(),
                nom = t.Find("Nom").GetComponent<TMP_Text>(),
                etat = t.Find("Etat").GetComponent<TMP_Text>(),
                prix = t.Find("Prix").GetComponent<TMP_Text>(),
            });
        }

        // Une ligne par produit, sous le titre de son groupe (créées à partir des modèles cachés).
        void Reconstruire()
        {
            ViderListe();
            string groupe = null;
            for (int i = 0; i < produits.Count; i++)
            {
                if (produits[i].groupe != groupe)
                {
                    groupe = produits[i].groupe;
                    AjouterTitre(groupe);
                }
                int index = i;
                AjouterLigne(() =>
                {
                    choisi = index;
                    quantite = 1;
                });
            }
        }
    }
}
