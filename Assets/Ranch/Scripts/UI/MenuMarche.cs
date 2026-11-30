using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Le marché aux bêtes : veaux et adultes (reproducteurs), prix dans ReglagesRanch.
    // La bête achetée apparaît devant l'étal, déjà au licol du joueur.
    public class MenuMarche : MenuMagasin
    {
        static readonly (string nom, Bovin.Sexe sexe, bool veau, string description)[] Offres =
        {
            ("Veau femelle", Bovin.Sexe.Vache, true, "Une jeune femelle. Adulte et bien nourrie, elle fera des veaux avec un taureau du même pâturage."),
            ("Veau mâle", Bovin.Sexe.Taureau, true, "Un jeune mâle. Engraissé, un taureau se vend plus cher au kilo qu'une vache."),
            ("Vache adulte", Bovin.Sexe.Vache, false, "Une reproductrice, prête à faire des veaux avec un taureau adulte du même pâturage."),
            ("Taureau adulte", Bovin.Sexe.Taureau, false, "Un reproducteur : il féconde les vaches adultes de son pâturage. Le plus cher au kilo à la vente."),
        };

        [Tooltip("Prefab de la bête.")]
        [SerializeField] Bovin modele;
        [Tooltip("Où apparaît la bête achetée.")]
        [SerializeField] Transform pointArrivee;
        [Tooltip("Une image par offre : veau femelle, veau mâle, vache adulte, taureau adulte.")]
        [SerializeField] Sprite[] images;
        [Tooltip("Prefab de la poule (Prefabs/Animaux/Poule) : sans lui, le marché ne vend pas de poule.")]
        [SerializeField] Poule modelePoule;
        [SerializeField] Sprite imagePoule;

        int prixVeauImpose = -1;

        // Le tutoriel fixe le prix des veaux (jeune veau : 150 €).
        public void ImposerPrixVeaux(int prix) => prixVeauImpose = prix;

        // La dernière bête achetée (le tutoriel la suit jusqu'au ranch).
        public Bovin DerniereAchetee { get; private set; }

        // Le prix est sur le prefab de la bête (Vache ou Taureau).
        int Prix(int offre)
        {
            var (_, sexe, veau, _) = Offres[offre];
            if (veau && prixVeauImpose >= 0) return prixVeauImpose;
            var bete = ModeleDe(sexe);
            return veau ? bete.PrixAchatVeau : bete.PrixAchatAdulte;
        }

        protected override string Titre => "Marché aux bêtes";

        // Le prefab du bon sexe (Vache ou Taureau, avec ses réglages), sinon le prefab Bovin.
        Bovin ModeleDe(Bovin.Sexe sexe) => modele.ModelePour(sexe) ?? modele;

        string DetailsBete(Bovin.Sexe sexe, bool veau)
        {
            var bete = ModeleDe(sexe);
            return veau ? $"{bete.PoidsNaissance:0} kg · adulte en {bete.MinutesCroissance:0} min" : $"{bete.PoidsDepart:0} kg · adulte";
        }

        // Raison pour laquelle on ne peut pas acheter (null : on peut).
        string Refus()
        {
            if (mains.BeteMenee) return $"Tu mènes déjà {mains.BeteMenee.Nom}";
            if (mains.Brouette) return mains.LibererBrouette;
            if (mains.Recipient.EnMain) return mains.LibererRecipient;
            if (mains.Pancarte) return "Remets d'abord la pancarte";
            return null;
        }

        protected override List<Produit> Produits()
        {
            var r = reglages;
            var liste = new List<Produit>();
            // 2026-11-29 (Benjamin : « la bête va dans le stock, puis le PC ») : achetée, elle attend dans le stock du terrain du joueur
            // (ZoneRanch.RecevoirBete) ; depuis le PC, il clique sur le pâturage où la mettre. Le tutoriel (prix des veaux imposé) garde
            // l'ancien geste : la bête devant l'étal, au licol (ses étapes la suivent jusqu'au ranch).
            // (2026-11-29, ensuite : « il faut une fenêtre qui dit où les envoyer, et les options ce sont mes terrains ») : après « Oui »,
            // « Où envoyer … ? » avec un bouton par propriété du joueur (ZoneRanch.DuJoueurToutes) ; la bête va dans le stock de celle-là.
            bool tutoriel = prixVeauImpose >= 0;
            var terrains = tutoriel ? new List<ZoneRanch>() : ZoneRanch.DuJoueurToutes();
            for (int i = 0; i < Offres.Length; i++)
            {
                var (nom, sexe, veau, description) = Offres[i];
                if (terrains.Count > 0)
                {
                    var lieux = new List<Destination>();
                    foreach (var z in terrains) lieux.Add(new Destination { nom = z.Nom, annonce = $"{nom} : livré à {z.Nom}" });
                    var cibles = new List<ZoneRanch>(terrains);
                    liste.Add(new Produit
                    {
                        groupe = veau ? "Veaux" : "Adultes (reproducteurs)",
                        nom = nom,
                        image = i < images.Length ? images[i] : null,
                        prix = Prix(i),
                        limite = 99,
                        details = DetailsBete(sexe, veau),
                        description = description,
                        livraisons = lieux,
                        questionLivraison = "Où envoyer {0} ?",
                        demanderLieu = true,
                        livrerA = lieu => { if (lieu >= 0 && lieu < cibles.Count && cibles[lieu]) cibles[lieu].RecevoirBete(sexe, veau); },
                        donnerOuEchoue = () =>
                        {
                            if (!cibles[0]) return false;
                            cibles[0].RecevoirBete(sexe, veau);
                            return true;
                        },
                    });
                    continue;
                }
                liste.Add(new Produit
                {
                    groupe = veau ? "Veaux" : "Adultes (reproducteurs)",
                    nom = nom,
                    image = i < images.Length ? images[i] : null,
                    prix = Prix(i),
                    refus = Refus(),
                    // Une seule bête au licol à la fois.
                    limite = 1,
                    details = DetailsBete(sexe, veau),
                    description = description + " Achetée, la bête apparaît devant l'étal et te suit au licol.",
                    donner = () =>
                    {
                        var bete = Instantiate(ModeleDe(sexe), pointArrivee.position, pointArrivee.rotation);
                        bete.PreparerAchat(sexe, veau, mains);
                        DerniereAchetee = bete;
                        Fermer();
                    },
                });
            }
            if (modelePoule) liste.Add(ProduitPoule());
            return liste;
        }

        // Une poule adulte (prix sur le prefab de la poule) : elle arrive dans les bras du joueur.
        Produit ProduitPoule() => new Produit
        {
            groupe = "Poules",
            nom = "Poule",
            image = imagePoule,
            prix = modelePoule.PrixAchat,
            refus = RefusPoule(),
            limite = 1,
            details = "Adulte · pond des œufs, mange des graines",
            // ce qu'elle est, sans mode d'emploi ni touche (règle « aucun texte d'aide », audit 2026-11-17)
            description = "Une poule adulte : elle pond des œufs dans un poulailler, à condition d'avoir à manger et à boire.",
            donner = () =>
            {
                var poule = Instantiate(modelePoule, pointArrivee.position, pointArrivee.rotation);
                poule.Interagir(mains);
                Fermer();
            },
        };

        string RefusPoule()
        {
            if (mains.PouleTenue) return "Tu tiens déjà une poule";
            if (mains.Inventaire.EnMain != null) return "Range d'abord ce que tu tiens";
            return Refus();
        }
    }
}
