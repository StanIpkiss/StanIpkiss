using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La petite boutique de la suite du tutoriel (carte principale) : un seul marchand vend tout ce qu'il faut pour
    // démarrer les poules : une poule, un sac de graines de 5 kg, un panier et un seau. Le terrain s'achète à la pancarte « À VENDRE » (PanneauTerrain) :
    // tant qu'il n'est pas acheté, la boutique est grisée (« Achète d'abord ton terrain »). Les prix viennent des réglages
    // (sac, panier, seau) et du prefab de la poule.
    // Les étapes du tutoriel (EtapeTerrain, EtapeAchat) lisent ce qui a été acheté ; « Offrir » donne un objet sans le faire
    // payer, pour passer l'étape avec [F9].
    public class MenuBoutiqueTutoriel : MenuMagasin
    {
        // (2026-12-03, boucle des clans : BoucleClans) les Reed font varier le prix de leur foin chaque semaine ; 1 sans la boucle
        public static float FacteurPrixFoin = 1f;

        // Ajoutés à la fin : l'ordre est enregistré dans les scènes (champ « vend »).
        public enum Objet { Poule, Sac, Panier, Seau, Oeuf, Bonbonne, Brouette, Poulailler, Foin }

        [Header("Le terrain")]
        [Tooltip("La pancarte « À VENDRE » : on y achète le terrain (pas ici). Tant qu'il n'est pas acheté, la boutique est grisée.")]
        [SerializeField] PanneauTerrain terrain;

        [Header("Ce que vend ce magasin")]
        [Tooltip("Les objets en vente ici (vide : tout). Le tutoriel a deux magasins : les aliments (poule, sac) et le matériel (panier, seau).")]
        [SerializeField] Objet[] vend;
        [SerializeField] string titreMagasin = "Boutique";

        [Header("La poule")]
        [Tooltip("Prefab de la poule (Prefabs/Animaux/Poule) : sans lui, la boutique ne vend pas de poule.")]
        [SerializeField] Poule modelePoule;
        [SerializeField] Sprite imagePoule;
        [Tooltip("Où une poule offerte ([F9]) apparaît : le poulailler du terrain.")]
        [SerializeField] Poulailler poulailler;

        [Header("La brouette")]
        [Tooltip("Le modèle des brouettes vendues (prefab Prefabs/Objets/Brouette) : la carte n'a pas de brouette à copier. Rempli tout seul dans l'éditeur.")]
        [SerializeField] Brouette modeleBrouette;
        [Tooltip("Le panier (prefab Prefabs/Objets/Panier) : son image dans la boutique quand la carte n'a pas de panier. Rempli tout seul dans l'éditeur.")]
        [SerializeField] Panier modelePanier;

#if UNITY_EDITOR
        void OnValidate()
        {
            if (!modeleBrouette) modeleBrouette = UnityEditor.AssetDatabase.LoadAssetAtPath<Brouette>("Assets/Ranch/Prefabs/Objets/Brouette.prefab");
            if (!modelePanier) modelePanier = UnityEditor.AssetDatabase.LoadAssetAtPath<Panier>("Assets/Ranch/Prefabs/Objets/Panier.prefab");
            // la quincaillerie s'appelle « Quincaillerie » (2026-11-11, Benjamin : « au lieu de Matériel, mets Quincaillerie »)
            if (titreMagasin == "Matériel") titreMagasin = "Quincaillerie";
        }
#endif

        // Le terrain est à John : acheté à sa pancarte, ou DONNÉ par Stanley (2026-11-17 : la pancarte n'existe plus dans la carte, la
        // boutique répondait « Achète d'abord ton terrain » pour toujours). Sans étape du terrain dans la scène : pas de restriction.
        // (2026-11-17) Plus de condition : dans le tutoriel, John achète en ville AVANT que Stanley lui donne le terrain ; dans la carte
        // principale, le terrain est déjà à lui.
        public bool TerrainAchete => true;

        protected override string Titre => titreMagasin;

        // Cet objet est-il en vente ici ?
        // La bonbonne et la brouette (2026-11-11) : vendues là où l'on vend le seau (la quincaillerie), sans rien à régler sur le PNJ.
        // Les poulaillers (2026-11-18, Benjamin : « mets-le dans Reed Feed ») : vendus là où l'on vend la poule (chez Reed), de même.
        // Un magasin d'alimentation (poules, graines ; Reed) : la carte du téléphone le classe ainsi (audit 2026-12-02 : plus par son titre).
        public bool VendDeLaNourriture => Vendu(Objet.Poule) || Vendu(Objet.Sac);
        // Il rachète les œufs du joueur (la patrouille des Hill vient se poster devant : PatrouillesClans, 2026-12-03).
        public bool AcheteLesOeufs => Vendu(Objet.Oeuf);

        bool Vendu(Objet objet) => vend == null || vend.Length == 0 || System.Array.IndexOf(vend, objet) >= 0
                                   || ((objet == Objet.Bonbonne || objet == Objet.Brouette) && System.Array.IndexOf(vend, Objet.Seau) >= 0)
                                   || ((objet == Objet.Poulailler || objet == Objet.Foin) && System.Array.IndexOf(vend, Objet.Poule) >= 0);

        Mains Joueur => mains ? mains : (mains = FindAnyObjectByType<Mains>());

        protected override List<Produit> Produits()
        {
            var liste = new List<Produit>();
            // Tant que le terrain n'est pas acheté, le reste est grisé ; pendant le tutoriel, seul ce que l'étape en cours demande s'achète,
            // et un seul exemplaire (sans cela, prendre une chose avant l'heure ferait sauter la consigne).
            bool restreint = EtapeAchat.Restreint(out var permis) || EtapeVendreOeufs.Restreint;
            string RefusDe(Objet objet) => !TerrainAchete ? "Achète d'abord ton terrain"
                : restreint && permis != objet ? "Pas maintenant"
                : restreint && DejaPris(objet) ? "Tu l'as déjà" : null;
            int limite = restreint ? 1 : 99;
            if (modelePoule && Vendu(Objet.Poule)) liste.Add(ProduitPoule(RefusDe(Objet.Poule)));
            var sac = SacDe5Kg();
            if (sac && Vendu(Objet.Sac))
                liste.Add(new Produit
                {
                    groupe = "Matériel",
                    nom = sac.NomProduit,
                    image = sac.Image,
                    prix = reglages.PrixSac(sac),
                    details = $"{sac.Contenance:0} kg de graines",
                    caracteristiques = Boutique.Caracteristiques(TypeObjet.SacGraines5, null, reglages),
                    description = "Pour nourrir les poules.",   // sans mode d'emploi (règle « aucun texte d'aide », audit 2026-11-17)
                    versInventaire = true,
                    limite = limite,
                    refus = RefusDe(Objet.Sac),
                    donnerOuEchoue = () => Donner(Objet.Sac),
                });
            // leur catégorie (2026-11-11, l'interface des commerces : les groupes = les catégories à gauche ; Benjamin : « une catégorie
            // Transport : seau, panier »)
            if (Vendu(Objet.Panier)) liste.Add(ProduitObjet("Transport", "Panier", Objet.Panier, reglages.prixPanier, "Pour ramasser les œufs des nids.", RefusDe(Objet.Panier), limite,
                Panier.Tous.Count > 0 ? Panier.Tous[0].Image : modelePanier ? modelePanier.Image : null));
            if (Vendu(Objet.Seau)) liste.Add(ProduitObjet("Transport", "Seau", Objet.Seau, reglages.prixSeau, "Pour apporter l'eau de la source à l'abreuvoir.", RefusDe(Objet.Seau), limite,
                Joueur ? Joueur.Inventaire.ImageSeau : null));
            // 2026-11-11 (Benjamin : « ajoute la bonbonne ; une autre catégorie Utilitaire avec la brouette »)
            if (Vendu(Objet.Bonbonne)) liste.Add(ProduitObjet("Transport", ObjetAPoser.Nom(TypeObjet.Bonbonne), Objet.Bonbonne, reglages.prixBonbonne,
                "Même geste que le seau, avec plus d'eau à chaque aller-retour.", RefusDe(Objet.Bonbonne), limite,
                Joueur ? Joueur.Inventaire.ImageDe(TypeObjet.Bonbonne) : null));
            if (Vendu(Objet.Brouette)) liste.Add(ProduitObjet("Utilitaire", ObjetAPoser.Nom(TypeObjet.Brouette), Objet.Brouette, reglages.prixBrouette,
                "Pour porter le foin jusqu'aux râteliers.", RefusDe(Objet.Brouette), limite,
                Joueur ? Joueur.Inventaire.ImageDe(TypeObjet.Brouette) : null));
            if (Vendu(Objet.Poulailler)) AjouterPoulaillers(liste, RefusDe(Objet.Poulailler));
            if (Vendu(Objet.Foin) && reglages.foinVendu && !restreint) AjouterFoin(liste);
            // Le rachat des œufs des paniers (chez Reed) : pendant le tutoriel, seulement à l'étape de la vente.
            if (Vendu(Objet.Oeuf) && Joueur)
            {
                int oeufs = OeufsAVendre(out var imagePanier);
                bool ferme = restreint && !EtapeVendreOeufs.VenteOuverte;
                liste.Add(new Produit
                {
                    groupe = "Vendre",
                    nom = "Œuf",
                    image = imagePanier,
                    prix = reglages.prixOeuf,
                    vente = true,
                    limite = oeufs,
                    refus = !TerrainAchete ? "Achète d'abord ton terrain" : ferme ? "Pas maintenant" : null,
                    details = oeufs > 0 ? $"{oeufs} œuf{(oeufs > 1 ? "s" : "")} dans tes paniers" : "Aucun œuf dans tes paniers",
                    description = "Le marchand rachète les œufs des paniers de ton inventaire.",
                    donner = RetirerUnOeuf,
                });
            }
            return liste;
        }

        // ───── Les poulaillers (2026-11-18) : petit, moyen, grand ─────
        // Achetés, ils vont dans le stock de Ton terrain (ZoneRanch.RecevoirPoulailler) et s'installent depuis son PC, comme à l'ancienne
        // agence foncière (MenuTerrains) ; mais sans « où l'envoyer ? » (l'interface des commerces ne sait pas faire ce choix : la boutique
        // repasserait à l'ancien panneau) : la propriété du joueur (« Zone de ton terrain », sinon la première).
        static readonly string[] NomsPoulaillers = { "Petit poulailler", "Poulailler moyen", "Grand poulailler" };

        void AjouterPoulaillers(List<Produit> liste, string refus)
        {
            var zone = ZoneDuJoueur();
            for (int rang = 1; rang <= NomsPoulaillers.Length; rang++)
            {
                int r = rang;
                var modele = Propriete.ModeleDePoulailler(r);
                if (!modele) continue;
                var deplacable = modele.GetComponent<Deplacable>();
                string nom = NomsPoulaillers[r - 1];
                liste.Add(new Produit
                {
                    groupe = "Poulaillers",
                    nom = nom,
                    image = deplacable ? deplacable.Image : null,
                    prix = reglages.PrixPoulailler(r),
                    limite = 99,
                    refus = refus ?? (zone ? null : "Aucune propriété où l'installer"),
                    details = $"{modele.MaxPoules} poules au plus · {modele.NombreDeNids} nids",
                    description = "Un enclos avec sa cabane, ses nids, sa mangeoire, son abreuvoir et son coffre.",
                    annonce = zone ? $"{nom} : livré à {zone.Nom}" : null,
                    donnerOuEchoue = () =>
                    {
                        var z = ZoneDuJoueur();
                        if (!z) return false;
                        z.RecevoirPoulailler(r);
                        return true;
                    },
                });
            }
        }

        // ───── Le foin (2026-11-29, Benjamin : « le foin chez Reed Feed ») ─────
        // Un stock (ReglagesRanch.foinParAchat, prixStockFoin, foinVendu) livré au STOCK DU PC d'une propriété du joueur (2026-12-07 ; avant :
        // droit dans sa grange) : la carte principale n'a pas de tas à charger à la fourche. Sauvé avec la propriété (ProprieteSauvee.foinEnAttente).
        void AjouterFoin(List<Produit> liste)
        {
            var grange = GrangeDuJoueur();
            var zone = ZoneDuJoueur();
            // la grange elle-même (2026-11-29, Benjamin : « réponse B ») : livrée au stock du terrain, posée depuis le PC, vide
            if (reglages.modeleGrange)
                liste.Add(new Produit
                {
                    groupe = "Foin",
                    nom = "Grange",
                    image = reglages.imageGrange,
                    prix = reglages.prixGrange,
                    limite = 99,
                    refus = zone ? null : "Aucune propriété où l'installer",
                    details = $"Stock : {reglages.modeleGrange.CapacitePlace:0}",
                    description = "Le stock de foin, avec la place de la brouette.",
                    annonce = zone ? $"Grange : livré à {zone.Nom}" : null,
                    donnerOuEchoue = () =>
                    {
                        var z = ZoneDuJoueur();
                        if (!z) return false;
                        z.RecevoirGrange();
                        return true;
                    },
                });
            AjouterFourche(liste);
            // (2026-12-07, Benjamin : « quand on va acheter du foin, il va dans le PC du terrain ; après on a juste à le mettre ») : plus
            // livré droit dans la grange. Après « Oui », « Où envoyer … ? » (ses propriétés, comme les bêtes du marché) ; le stock attend au
            // PC (ZoneRanch.RecevoirFoin), et un clic sur une de ses granges l'y verse. On peut donc en acheter sans grange, ou grange pleine.
            float stock = reglages.foinParAchat;
            var terrains = ZoneRanch.DuJoueurToutes();
            if (terrains.Count == 0 && zone) terrains.Add(zone);
            AjouterStockFoin(liste, reglages.foinVendu, reglages.prixStockFoin, terrains, grange, stock, "Livré au stock du PC de ton terrain.");
            // (2026-12-17, Benjamin : « ajouter du foin moyen et du foin de qualité »)
            if (reglages.foinQualiteVendu)
                AjouterStockFoin(liste, reglages.foinQualiteVendu, reglages.prixStockFoinQualite, terrains, grange, stock, "Les bêtes grossissent plus vite, mais il s'abîme vite.");
        }

        // (2026-12-22, Benjamin : « des prix accessibles… tout ce qui est pour le pâturage, chez Reed Feed ») une fourche de plus, dans l'inventaire (chaque pâturage
        // acheté a déjà la sienne) ; le foin acheté se met en botte sur un pâturage, depuis le PC (PosteDeGestion.MettreBotte).
        void AjouterFourche(List<Produit> liste)
        {
            Sprite image = null;
            if (reglages.modelesObjetsTenus != null)
                foreach (var o in reglages.modelesObjetsTenus) if (o && o.Type == TypeObjet.Fourche) image = o.Image;
            liste.Add(new Produit
            {
                groupe = "Foin",
                nom = "Fourche",
                image = image,
                prix = reglages.prixFourche,
                limite = 99,
                description = "Pour le foin et le fumier.",
                versInventaire = true,
                donnerOuEchoue = () =>
                {
                    var fourche = Joueur ? Joueur.Inventaire.Nouveau(TypeObjet.Fourche) : null;
                    if (fourche == null) return false;
                    Joueur.Inventaire.Ajouter(fourche);
                    return true;
                },
            });
        }

        void AjouterStockFoin(List<Produit> liste, Nourriture foin, int prixStock, List<ZoneRanch> terrains, Grange grange, float stock, string description)
        {
            var lieux = new List<Destination>();
            foreach (var z in terrains) lieux.Add(new Destination { nom = z.Nom, annonce = $"Stock de {foin.Nom} : livré à {z.Nom}" });
            var cibles = new List<ZoneRanch>(terrains);
            liste.Add(new Produit
            {
                groupe = "Foin",
                nom = $"Stock de {foin.Nom}",
                prix = Mathf.RoundToInt(prixStock * FacteurPrixFoin),
                limite = 99,
                refus = cibles.Count > 0 ? null : "Aucune propriété où l'installer",
                details = grange ? $"Quantité : {stock:0} · dans ta grange : {grange.Contenu.quantite:0}" : $"Quantité : {stock:0}",
                description = description,
                annonce = cibles.Count > 0 ? $"Stock de {foin.Nom} : livré à {cibles[0].Nom}" : null,
                livraisons = lieux,
                questionLivraison = "Où envoyer {0} ?",
                demanderLieu = true,
                livrerA = lieu => { if (lieu >= 0 && lieu < cibles.Count && cibles[lieu]) cibles[lieu].RecevoirFoin(foin, stock); },
                donnerOuEchoue = () =>
                {
                    if (cibles.Count == 0 || !cibles[0]) return false;
                    cibles[0].RecevoirFoin(foin, stock);
                    return true;
                },
            });
        }

        // La grange du joueur : dans la propriété de son PC, sinon dans une autre de ses propriétés. Null : aucune.
        static Grange GrangeDuJoueur()
        {
            var principale = ZoneRanch.DuJoueur();
            Grange ailleurs = null;
            foreach (var g in FindObjectsByType<Grange>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!g) continue;
                if (principale && principale.Contient(g.transform.position)) return g;
                if (!ailleurs)
                    foreach (var z in ZoneRanch.Toutes)
                        if (z && z.Contient(g.transform.position) && ZoneRanch.EstAuJoueur(z)) { ailleurs = g; break; }
            }
            return ailleurs;
        }

        // La propriété dont le PC montrera le poulailler (la zone du PC de Ton terrain : ZoneRanch.DuJoueur).
        static ZoneRanch ZoneDuJoueur() => ZoneRanch.DuJoueur();

        // Les œufs de tous les paniers de l'inventaire (et l'image d'un panier, pour la fiche).
        int OeufsAVendre(out Sprite imagePanier)
        {
            int total = 0;
            imagePanier = null;
            foreach (var objet in Joueur.Inventaire.Cases)
                if (objet is Panier panier)
                {
                    total += panier.Oeufs;
                    if (!imagePanier) imagePanier = panier.Image;
                }
            return total;
        }

        void RetirerUnOeuf()
        {
            foreach (var objet in Joueur.Inventaire.Cases)
                if (objet is Panier panier && panier.RetirerOeuf())
                {
                    EtapeVendreOeufs.NoterOeufVendu();
                    return;
                }
        }

        // les détails (contenance…) : Boutique.Details, comme toutes les boutiques
        Produit ProduitObjet(string groupe, string nom, Objet objet, int prix, string description, string refus, int limite, Sprite image) => new Produit
        {
            groupe = groupe, nom = nom, image = image, prix = prix, description = description,
            caracteristiques = Boutique.Caracteristiques(TypeDe(objet), objet == Objet.Panier && modelePanier ? modelePanier.gameObject
                                                    : objet == Objet.Brouette && modeleBrouette ? modeleBrouette.gameObject : null, reglages),
            versInventaire = true, limite = limite, refus = refus, donnerOuEchoue = () => Donner(objet),
        };

        Produit ProduitPoule(string refusTerrain) => new Produit
        {
            groupe = "Animaux",
            nom = "Poule",
            image = imagePoule,
            prix = modelePoule.PrixAchat,
            limite = 1,
            details = "Adulte · pond des œufs, mange des graines",
            description = "Une poule adulte : elle pond dans un poulailler, à condition d'avoir à manger et à boire.",
            refus = refusTerrain ?? RefusPoule(),
            donnerOuEchoue = () =>
            {
                bool donnee = Donner(Objet.Poule);
                if (donnee) Fermer();
                return donnee;
            },
        };

        static TypeObjet TypeDe(Objet objet) => objet switch
        {
            Objet.Panier => TypeObjet.Panier,
            Objet.Bonbonne => TypeObjet.Bonbonne,
            Objet.Brouette => TypeObjet.Brouette,
            Objet.Sac => TypeObjet.SacGraines5,
            _ => TypeObjet.Seau,
        };

        // L'objet est déjà pris (l'étape ne s'est pas encore terminée) : pas de deuxième exemplaire.
        bool DejaPris(Objet objet)
        {
            var m = Joueur;
            if (!m) return false;
            if (objet == Objet.Poule) return m.PouleTenue != null || EtapeAchat.PouleDejaAchetee;
            foreach (var pris in m.Inventaire.Cases)
                if ((objet == Objet.Sac && pris is SacGraines) || (objet == Objet.Panier && pris is Panier) || (objet == Objet.Seau && pris is Seau)
                    || (objet == Objet.Bonbonne && pris is Bonbonne) || (objet == Objet.Brouette && pris is Brouette)) return true;
            return false;
        }

        string RefusPoule()
        {
            var m = Joueur;
            if (!m) return null;
            if (m.PouleTenue) return "Tu tiens déjà une poule";
            if (m.BeteMenee) return $"Tu mènes déjà {m.BeteMenee.Nom}";
            if (m.Brouette) return m.LibererBrouette;
            if (m.Pancarte) return "Remets d'abord la pancarte";
            if (m.Inventaire.EnMain != null) return "Range d'abord ce que tu tiens";
            return null;
        }

        SacGraines SacDe5Kg()
        {
            foreach (var sac in reglages.sacsGraines)
                if (sac && sac.Type == TypeObjet.SacGraines5) return sac;
            return null;
        }

        // Donne l'objet au joueur : dans l'inventaire, ou dans les bras pour la poule.
        // Faux : rien n'a pu être donné (le joueur, un modèle ou la case manque) : l'achat est rendu.
        bool Donner(Objet objet)
        {
            var m = Joueur;
            if (!m) return false;
            if (objet == Objet.Poule)
            {
                if (!modelePoule) return false;
                var poule = Instantiate(modelePoule, m.transform.position, Quaternion.identity);
                poule.Interagir(m);
                return true;
            }
            var voulu = objet switch
            {
                Objet.Sac => m.Inventaire.Nouveau(TypeObjet.SacGraines5),
                Objet.Panier => m.Inventaire.Nouveau(TypeObjet.Panier) ?? (modelePanier ? modelePanier.Copier() : null),   // la carte n'a pas de panier à copier
                Objet.Bonbonne => m.Inventaire.Nouveau(TypeObjet.Bonbonne),
                // la carte n'a pas de brouette à copier : le modèle de la boutique (le prefab)
                Objet.Brouette => m.Inventaire.NouvelleBrouette(false) ?? (modeleBrouette ? modeleBrouette.Copier(false) : null),
                _ => m.Inventaire.Nouveau(TypeObjet.Seau),
            };
            if (voulu == null)
            {
                Debug.LogWarning($"Ranch : la boutique n'a pas pu créer « {objet} » (le modèle manque dans la scène) : l'achat est rendu.", this);
                return false;
            }
            m.Inventaire.Ajouter(voulu);
            return true;
        }

        // ───── Pour passer une étape avec [F9] : sans payer ─────

        // Un objet offert. La poule apparaît directement dans le poulailler du terrain.
        public void Offrir(Objet objet)
        {
            if (objet == Objet.Poule && modelePoule && poulailler)
            {
                var poule = Instantiate(modelePoule, poulailler.transform.position + Vector3.up * 0.1f, Quaternion.identity);
                poule.name = "Poule";
                return;
            }
            Donner(objet);
        }
    }
}
