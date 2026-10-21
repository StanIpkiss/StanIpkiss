using System;
using System.Collections.Generic;
using UnityEngine; // seulement pour les attributs de l'inspecteur

namespace Ranch.Editeur.Simulation
{
    public enum TypeAchat
    {
        Bonbonne, VoitureCiterne, BrouetteMoyenne, Quad, AbreuvoirPaturage, AbreuvoirDouble, GrandRatelier,
        AbreuvoirPoule, MangeoirePoule, Panier, Terrain, VeauFemelle, VeauMale, VacheAdulte, TaureauAdulte, Soigneur, Ramasseur,
    }

    public enum TaillePoulailler { Petit, Moyen, Grand }

    public enum SexeVeaux { Femelles, Males, Alterner }

    // Ce que le simulateur fait jouer : la situation de départ, la durée de chaque geste du joueur, et les stratégies
    // comparées. Réglé dans la fenêtre du simulateur (asset ParametresSimulateur).
    [Serializable]
    public class ParametresSimulation
    {
        [Header("Simulation")]
        [Tooltip("Minutes de jeu simulées par partie (temps réel, nuits sautées).")]
        [Min(1f)] public float minutesSimulees = 180f;
        [Tooltip("Parties jouées par stratégie : les durées des gestes et le sexe des veaux varient, on en tire médiane, min et max.")]
        [Min(1)] public int partiesParStrategie = 20;
        [Tooltip("Variation au hasard de la durée de chaque geste (0,15 = ±15 %).")]
        [Range(0f, 0.5f)] public float variationGestes = 0.15f;
        [Tooltip("Même graine = mêmes résultats.")]
        public int graine = 1;

        [Header("Départ")]
        [Tooltip("-1 : l'argent de départ des réglages (Argent Depart).")]
        public int argentDepart = -1;
        public List<PoulaillerDepart> poulaillers = new List<PoulaillerDepart> { new PoulaillerDepart() };
        public List<PaturageDepart> paturages = new List<PaturageDepart> { new PaturageDepart() };
        [Tooltip("Paniers que le joueur a au départ.")]
        [Min(0)] public int paniers = 1;
        [Tooltip("Coché : abreuvoirs, mangeoires et râteliers pleins au départ.")]
        public bool stocksPleinsAuDepart = true;
        [Tooltip("Le foin du stock de la grange au départ et celui qu'on achète au marchand.")]
        public FoinAchete foin = FoinAchete.Moyen;

        [Header("Durée des gestes du joueur (secondes)")]
        [Tooltip("Aller-retour à pied entre la source et un poulailler.")]
        public float trajetSourcePoulailler = 40f;
        [Tooltip("Aller-retour à pied entre la source et l'abreuvoir d'un pâturage.")]
        public float trajetSourcePaturage = 50f;
        [Tooltip("Mini-jeux de l'eau : se placer, viser, ouvrir le bouchon… (en plus du temps de remplissage et de versement).")]
        public float gestesEau = 15f;
        [Tooltip("Aller-retour à pied jusqu'à un poulailler (graines, œufs).")]
        public float trajetPoulailler = 20f;
        [Tooltip("Remplir une mangeoire : s'installer et couper le sac (en plus du versement).")]
        public float gestesGraines = 12f;
        [Tooltip("Dégager et déposer un œuf dans le panier.")]
        public float parOeuf = 4f;
        [Tooltip("Aller-retour en ville (camionnette) : magasins, vente des œufs.")]
        public float trajetVille = 150f;
        [Tooltip("Temps passé dans les magasins par passage.")]
        public float tempsMagasins = 30f;
        [Tooltip("Foin chargé à la fourche par seconde (tas → benne, grange → brouette).")]
        public float fourcheKgParSeconde = 6f;
        [Tooltip("Aller-retour entre la grange et un râtelier (brouette ou quad).")]
        public float trajetGrangeRatelier = 45f;
        [Tooltip("Mener une bête au boucher ou à l'abattoir et revenir.")]
        public float venteBete = 180f;
        [Tooltip("Aller chercher une bête au marché et la mener au pâturage.")]
        public float achatBete = 180f;
        [Tooltip("Voiture citerne : aller-retour source ↔ pâturages et manœuvres (en plus du pompage).")]
        public float trajetCiterne = 120f;
        [Tooltip("Mener une bête au licol d'un pâturage à l'autre (rotation, quand l'herbe manque).")]
        public float deplacerUneBete = 40f;
        [Tooltip("Installer un terrain au PC après l'avoir acheté.")]
        public float installerTerrain = 60f;
        [Tooltip("Un employé met ce multiple du temps du joueur pour le même geste (il marche moins vite).")]
        [Min(0.1f)] public float facteurEmploye = 1.3f;

        [Header("Habitudes du joueur")]
        [Tooltip("Il remplit un abreuvoir en dessous de cette part.")]
        [Range(0f, 1f)] public float seuilEau = 0.4f;
        [Tooltip("Il remplit une mangeoire en dessous de cette part.")]
        [Range(0f, 1f)] public float seuilGraines = 0.3f;
        [Tooltip("Il remplit un râtelier en dessous de cette part (seulement quand l'herbe va manquer).")]
        [Range(0f, 1f)] public float seuilRatelier = 0.3f;
        [Tooltip("Herbe (0–100) en dessous de laquelle il commence à apporter du foin.")]
        public float seuilHerbe = 30f;
        [Tooltip("Il va ramasser quand un poulailler a au moins ce nombre d'œufs.")]
        [Min(1)] public int oeufsPourRamasser = 4;
        [Tooltip("Graines qu'il garde d'avance (minutes de consommation de toutes ses poules) : il en rachète quand il lui en " +
                 "reste moins du tiers.")]
        public float minutesDeGraines = 45f;
        [Tooltip("Sacs de graines achetés au plus par passage en ville.")]
        [Min(1)] public int sacsParPassage = 3;

        [Header("Stratégies comparées")]
        public List<Strategie> strategies = StrategiesParDefaut();

        public static List<Strategie> StrategiesParDefaut() => new List<Strategie>
        {
            new Strategie
            {
                nom = "Poules seulement",
                plan = new List<Achat>
                {
                    new Achat(TypeAchat.Panier), new Achat(TypeAchat.Panier), new Achat(TypeAchat.MangeoirePoule, 1),
                    new Achat(TypeAchat.AbreuvoirPoule, 1), new Achat(TypeAchat.Ramasseur), new Achat(TypeAchat.Soigneur),
                },
            },
            new Strategie
            {
                nom = "Veaux pour le boucher",
                racheterVeaux = true,
                economiserPourLePlan = false,
                plan = new List<Achat>
                {
                    new Achat(TypeAchat.Panier), new Achat(TypeAchat.Panier), new Achat(TypeAchat.VeauMale), new Achat(TypeAchat.Terrain, 1),
                    new Achat(TypeAchat.BrouetteMoyenne), new Achat(TypeAchat.Bonbonne), new Achat(TypeAchat.GrandRatelier), new Achat(TypeAchat.Quad),
                },
            },
            new Strategie
            {
                nom = "Élevage (vache + taureau)",
                veauxDuPlanGardes = true,
                plan = new List<Achat>
                {
                    new Achat(TypeAchat.Panier), new Achat(TypeAchat.Panier), new Achat(TypeAchat.VeauFemelle), new Achat(TypeAchat.VeauMale),
                    new Achat(TypeAchat.Terrain, 1), new Achat(TypeAchat.BrouetteMoyenne), new Achat(TypeAchat.Bonbonne), new Achat(TypeAchat.GrandRatelier),
                    new Achat(TypeAchat.Soigneur), new Achat(TypeAchat.Quad), new Achat(TypeAchat.VoitureCiterne),
                },
            },
        };
    }

    [Serializable]
    public class PoulaillerDepart
    {
        public TaillePoulailler taille = TaillePoulailler.Moyen;
        [Min(0)] public int poules = 4;
    }

    [Serializable]
    public class PaturageDepart
    {
        [Range(1, 5)] public int niveau = 1;
        [Min(0)] public int vaches, taureaux, veauxFemelles, veauxMales;
    }

    [Serializable]
    public class Strategie
    {
        public string nom = "Stratégie";
        [Tooltip("Achetés dans cet ordre, chacun dès que l'argent le permet (en gardant la réserve).")]
        public List<Achat> plan = new List<Achat>();
        [Tooltip("Coché : dès qu'un pâturage a de la place, il rachète un veau.")]
        public bool racheterVeaux;
        [Tooltip("Le sexe des veaux rachetés.")]
        public SexeVeaux veauxRachetes = SexeVeaux.Alterner;
        [Tooltip("Coché : les veaux ne sont rachetés que si l'achat suivant du plan reste payable.")]
        public bool economiserPourLePlan = true;
        [Tooltip("Coché : les vaches et taureaux adultes achetés, et les femelles nées, sont gardés pour la reproduction.")]
        public bool garderReproducteurs = true;
        [Tooltip("Coché : les veaux achetés par le plan sont gardés pour la reproduction (les veaux rachetés ensuite sont vendus).")]
        public bool veauxDuPlanGardes;
        [Tooltip("Coché : quand l'herbe manque, il mène le troupeau dans un pâturage vide et vert (l'herbe ne repousse que sans bêtes).")]
        public bool rotationPaturages = true;
        [Tooltip("Une bête que le boucher ne prendra plus est vendue à l'abattoir dès qu'elle atteint cette part de son poids max.")]
        [Range(0.3f, 1f)] public float partPoidsAbattoir = 0.8f;
        [Tooltip("Argent qu'il garde toujours de côté (graines, foin, salaires).")]
        [Min(0)] public int reserve = 60;
    }

    [Serializable]
    public class Achat
    {
        public TypeAchat quoi;
        [Tooltip("Terrain : son niveau (1 à 5). Abreuvoir ou mangeoire de poulailler : 0 simple, 1 moyen, 2 grand.")]
        public int rang;
        [Tooltip("Équipement : dans quel poulailler ou pâturage (0 = le premier).")]
        public int ou;

        public Achat() { }
        public Achat(TypeAchat quoi, int rang = 0, int ou = 0)
        {
            this.quoi = quoi;
            this.rang = rang;
            this.ou = ou;
        }

        public string Nom => quoi switch
        {
            TypeAchat.Terrain => $"Terrain niveau {rang}",
            TypeAchat.AbreuvoirPoule => $"Abreuvoir de poulailler {Taille(rang)}",
            TypeAchat.MangeoirePoule => $"Mangeoire {Taille(rang)}",
            TypeAchat.VoitureCiterne => "Voiture citerne",
            TypeAchat.BrouetteMoyenne => "Brouette moyenne",
            TypeAchat.AbreuvoirPaturage => "Abreuvoir simple (pâturage)",
            TypeAchat.AbreuvoirDouble => "Abreuvoir double",
            TypeAchat.GrandRatelier => "Grand râtelier",
            TypeAchat.VeauFemelle => "Veau femelle",
            TypeAchat.VeauMale => "Veau mâle",
            TypeAchat.VacheAdulte => "Vache adulte",
            TypeAchat.TaureauAdulte => "Taureau adulte",
            TypeAchat.Soigneur => "Embauche : soigneur",
            TypeAchat.Ramasseur => "Embauche : ramasseur",
            _ => quoi.ToString(),
        };

        static string Taille(int rang) => rang == 0 ? "simple" : rang == 1 ? "moyen" : "grand";
    }
}
