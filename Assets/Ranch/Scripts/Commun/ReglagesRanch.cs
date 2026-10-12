using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Comment le joueur incline le seau dans les mini-jeux des points d'eau.
    public enum ModeInclinaison
    {
        Souris,          // souris gauche/droite
        ToucheMaintenue, // touche enfoncée : la souris oriente (hauteur figée) ; relâchée : la souris règle la hauteur
    }

    // Le niveau de la qualité d'élevage d'une bête, du pire au meilleur (seuils dans les réglages).
    public enum NiveauElevage { Mauvais, Moyen, Bon, Excellent }

    // Un niveau de terrain : sa taille fixe le nombre max de bêtes. L'agence vend un terrain par niveau.
    [System.Serializable]
    public class NiveauTerrain
    {
        public string nom;
        [Tooltip("Dimensions en mètres (X, Z).")]
        public Vector2 taille;
        [Tooltip("Nombre max de bêtes : au-delà, on ne peut plus y lâcher de bête et les vaches n'y tombent plus pleines.")]
        public int maxBetes;
        [Tooltip("Prix à l'agence foncière.")]
        public int prix;

        public NiveauTerrain(string nom, Vector2 taille, int maxBetes, int prix)
        {
            this.nom = nom;
            this.taille = taille;
            this.maxBetes = maxBetes;
            this.prix = prix;
        }
    }

    // Toutes les valeurs d'équilibrage au même endroit : on règle le prototype
    // depuis un seul asset, sans toucher au code ni fouiller la scène.
    // Attention : modifier cet asset pendant le Play est conservé après l'arrêt
    // (c'est voulu, pour garder les bons réglages trouvés en jouant).
    [CreateAssetMenu(menuName = "Ranch/Réglages", fileName = "ReglagesRanch")]
    public class ReglagesRanch : ScriptableObject
    {
        [Section("Bœuf — besoins")]
        [Tooltip("Secondes pour que la jauge de soif passe de pleine (100) à vide.")]
        [Min(1f)] public float secondesSoifPleineAVide = 120f;
        [Tooltip("Secondes pour que la jauge de faim passe de pleine (100) à vide.")]
        [Min(1f)] public float secondesFaimPleineAVide = 90f;
        [Tooltip("Multiplie le poids pris en mangeant. La bête grossit selon ce qu'elle mange : si la faim baisse " +
                 "moins vite, elle mange moins ; monter ce multiplicateur d'autant garde la même vitesse de croissance.")]
        [Min(0f)] public float multiplicateurPrisePoids = 1f;
        [Tooltip("Perte de santé par minute si Soif OU Faim est à 0.")]
        public float perteSanteParMinute = 2f;
        [Tooltip("Gain de santé par minute si Soif ET Faim sont au-dessus du seuil « bien nourri ».")]
        public float gainSanteParMinute = 0.5f;
        [Tooltip("Au-dessus de ce seuil (Soif et Faim), la bête grossit et guérit.")]
        public float seuilBienNourri = 50f;

        [Section("Bœuf — valeurs de départ")]
        public float poidsDepart = 250f;
        public float soifDepart = 80f;
        public float faimDepart = 80f;
        public float santeDepart = 100f;

        [Section("Reproduction (durées en minutes)")]
        [Tooltip("Durée pendant laquelle la vache est pleine avant de mettre bas.")]
        public float minutesGestation = 30f;
        [Tooltip("Repos de la vache après une naissance, avant de pouvoir être pleine à nouveau.")]
        public float minutesReposApresNaissance = 20f;
        [Tooltip("Âge auquel un veau devient adulte (et peut se reproduire).")]
        public float minutesCroissance = 50f;
        public float poidsNaissance = 60f;
        [Tooltip("Un veau prend ce multiple du gain de poids de sa nourriture (il grandit plus vite qu'un adulte).")]
        public float multiplicateurCroissanceVeau = 3f;
        [Tooltip("Secondes réelles pour qu'une bête vieillisse d'un mois (âge affiché en mois).")]
        [Min(1f)] public float secondesParMois = 60f;

        [Section("Bœuf — comportement")]
        [Tooltip("En dessous, la bête va à l'abreuvoir. S'il est vide, elle l'attend devant.")]
        public float seuilSoif = 60f;
        [Tooltip("Quand on verse de l'eau, les bêtes en dessous de ce seuil accourent boire.")]
        public float seuilAppelEau = 85f;
        [Tooltip("En dessous, la bête broute (si le pâturage a de l'herbe).")]
        public float seuilFaim = 60f;
        [Tooltip("Mètres par seconde quand elle flâne.")]
        public float vitesseErrance = 0.8f;
        [Tooltip("Mètres par seconde quand elle va boire.")]
        public float vitesseVersAbreuvoir = 1.6f;
        [Tooltip("Pause aléatoire entre deux déplacements (secondes, min/max).")]
        public Vector2 pauseErrance = new Vector2(2f, 6f);
        [Tooltip("Mètres par seconde quand le joueur la mène au licol.")]
        public float vitesseBeteMenee = 4f;
        [Tooltip("Points de Soif regagnés par seconde réelle en buvant.")]
        public float soifRegagneeParSeconde = 15f;
        [Tooltip("Points de Faim regagnés par seconde réelle en broutant.")]
        public float faimRegagneeParSeconde = 8f;
        [Tooltip("Barrière du pâturage ouverte : chance (0 à 1), chaque fois qu'une bête choisit où flâner, qu'elle aille " +
                 "s'échapper par là (0,15 = environ une fois sur sept).")]
        [Range(0f, 1f)] public float chanceEvasion = 0.15f;
        [Tooltip("Une bête échappée erre à cette distance (m) au plus de l'endroit où elle est sortie.")]
        [Min(1f)] public float rayonEchappee = 6f;

        // Les contenances et temps de remplissage sont sur chaque prefab (Seau, Abreuvoir…, Citerne, QuadFoin…).
        [Section("Eau")]
        public float eauDepartAbreuvoir = 50f;
        [Tooltip("Unités d'eau retirées de l'abreuvoir pour 1 point de Soif.")]
        public float eauParPointDeSoif = 0.2f;

        [Section("Seau")]
        [Tooltip("Coché : le seau est déjà plein au lancement.")]
        public bool seauPleinAuDepart = false;
        [Tooltip("Touche pour poser le seau au sol (on le reprend en le regardant + [E]).")]
        public Key toucheLacherSeau = Key.G;

        [Section("Mini-jeux des points d'eau")]
        [Tooltip("Vitesse à laquelle la souris déplace l'outil (seau, fourche). 1 = normal, 2 = deux fois plus rapide.")]
        [Min(0.1f)] public float sensibiliteDeplacement = 1f;
        [Tooltip("Souris gauche/droite, ou touche à maintenir enfoncée.")]
        public ModeInclinaison modeInclinaison = ModeInclinaison.Souris;
        [Tooltip("Vitesse à laquelle la souris incline le seau. 1 = normal, 2 = deux fois plus rapide.")]
        [Min(0.1f)] public float sensibiliteInclinaison = 1f;
        [Tooltip("Vitesse d'inclinaison à la molette. 1 = normal (6° par cran), 2 = deux fois plus rapide.")]
        [Min(0.1f)] public float sensibiliteMolette = 1f;
        [Tooltip("Mode Touche : touche à maintenir pour orienter le seau à la souris.")]
        public Key toucheInclinaison = Key.R;

        [Section("Chien")]
        [Tooltip("Touche pour envoyer le chien mener le troupeau au pâturage regardé.")]
        public Key toucheChien = Key.C;
        [Tooltip("Distance max à laquelle on peut désigner un pâturage au chien (m).")]
        public float porteeOrdreChien = 40f;
        [Tooltip("Vitesse de course du chien (m/s).")]
        public float vitesseChien = 6f;
        [Tooltip("Vitesse des bêtes poussées par le chien (m/s).")]
        public float vitesseConduite = 2.2f;

        [Section("Foin")]
        [Tooltip("Foin qu'on prend en une fourchée.")]
        public float capaciteFourche = 20f;
        [Tooltip("Minutes pendant lesquelles un râtelier plein nourrit UNE bête (deux bêtes : moitié moins). " +
                 "Ne change pas ce que la nourriture apporte à la bête.")]
        [Min(0.1f)] public float minutesRatelierPourUneBete = 3f;
        [Tooltip("Quand on dépose du foin, les bêtes en dessous de ce seuil de Faim accourent.")]
        public float seuilAppelNourriture = 85f;

        [Section("Nourriture (chaque nourriture est un asset : Assets/Ranch/Nourritures)")]
        [Tooltip("Quantité en stock dans la grange au début de la partie.")]
        public float stockDepart = 200f;

        [Section("Tutoriel")]
        public int argentDepartTutoriel = 20;
        [Tooltip("Foin dans le stock de la grange au début du tutoriel (de quoi remplir une brouette).")]
        public float stockDepartTutoriel = 60f;
        [Tooltip("Prix d'un stock de foin au magasin d'alimentation pendant le tutoriel.")]
        public int prixFoinTutoriel = 20;
        [Tooltip("Prix du veau si on le vend tout de suite.")]
        public int prixVeauVenteMaintenant = 450;
        [Tooltip("Prix du veau si on attend qu'il grossisse.")]
        public int prixVeauVenteApres = 650;
        public int prixParcelleTutoriel = 400;
        [Tooltip("Prix d'un jeune veau chez le marchand de bêtes pendant le tutoriel.")]
        public int prixJeuneVeauTutoriel = 150;
        [Tooltip("Touche pour passer à l'étape suivante du tutoriel.")]
        public Key touchePasserEtape = Key.F9;

        [Section("Journée (heures de 0 à 24)")]
        [Tooltip("Minutes réelles pour une journée complète de 24 h.")]
        [Min(1f)] public float minutesParJour = 15f;
        [Tooltip("Heure au début de la partie.")]
        [Range(0f, 24f)] public float heureDepart = 7f;
        [Tooltip("Heure à laquelle on se réveille après avoir dormi.")]
        [Range(0f, 24f)] public float heureReveil = 6f;
        [Tooltip("Le soleil passe l'horizon à l'est.")]
        [Range(0f, 24f)] public float heureLeverSoleil = 6f;
        [Tooltip("Le soleil passe l'horizon à l'ouest.")]
        [Range(0f, 24f)] public float heureCoucherSoleil = 20f;

        [Section("Sauvegarde")]
        [Tooltip("Décoché : la partie repart à zéro à chaque Play (rien n'est lu ni écrit).")]
        public bool sauvegardeActive = true;
        [Tooltip("Touche pour sauvegarder la partie (elle est rechargée au lancement suivant).")]
        public Key toucheSauvegarde = Key.F5;

        [Section("Argent")]
        [Tooltip("Argent du joueur au début de la partie.")]
        public int argentDepart = 0;

        [Section("Terrains")]
        [Tooltip("Nombre max de terrains (pâturages) de la propriété au niveau 1, celui de départ compris.")]
        [Min(1)] public int terrainsMaxNiveau1 = 2;
        [Tooltip("Les niveaux de terrain, du plus petit au plus grand. Un pâturage prend le niveau le plus haut dont la " +
                 "taille tient dans la sienne. Max de bêtes et prix s'appliquent tout de suite ; après avoir changé une " +
                 "taille ou ajouté un niveau, reconstruire les scènes (menu Ranch).")]
        public NiveauTerrain[] niveauxTerrain =
        {
            new NiveauTerrain("Niveau 1", new Vector2(12f, 10f), 3, 300),
            new NiveauTerrain("Niveau 2", new Vector2(18f, 14f), 6, 600),
            new NiveauTerrain("Niveau 3", new Vector2(20f, 16f), 8, 900),
            new NiveauTerrain("Niveau 4", new Vector2(26f, 20f), 12, 1400),
            new NiveauTerrain("Niveau 5", new Vector2(32f, 24f), 18, 2200),
        };

        // Le niveau (1 à 5) d'un pâturage de cette taille : le plus haut dont la taille y tient.
        public int NiveauPourTaille(Vector2 taille)
        {
            int niveau = 1;
            for (int i = 0; i < niveauxTerrain.Length; i++)
                if (niveauxTerrain[i].taille.x <= taille.x + 0.01f && niveauxTerrain[i].taille.y <= taille.y + 0.01f) niveau = i + 1;
            return niveau;
        }

        public NiveauTerrain Niveau(int niveau) => niveauxTerrain[Mathf.Clamp(niveau, 1, niveauxTerrain.Length) - 1];

        [Section("Matériel d'eau (magasin)")]
        public int prixSeau = 50;
        [Tooltip("La bonbonne remplace le seau : même geste, plus d'eau.")]
        public int prixBonbonne = 600;
        public int prixCiterne = 10000;
        [Tooltip("Abreuvoir simple acheté en plus (même contenance que celui offert avec le pâturage).")]
        public int prixAbreuvoirSimple = 300;
        [Tooltip("Abreuvoir double : un bac plus grand (plus d'eau, plus de places).")]
        [UnityEngine.Serialization.FormerlySerializedAs("prixAbreuvoir")]
        public int prixAbreuvoirDouble = 550;
        [Tooltip("Abreuvoir relié à sa citerne (un tuyau et un robinet au-dessus du bac), à remplir à la voiture citerne.")]
        public int prixAbreuvoirSource = 3000;

        [Section("Matériel de foin (magasin)")]
        public int prixBrouette = 50;
        [Tooltip("La brouette moyenne remplace la brouette simple.")]
        public int prixBrouetteMoyenne = 150;
        public int prixQuad = 3500;
        public int prixGrandRatelier = 250;

        [Section("Achat de bêtes (marché)")]
        public int prixVeauFemelle = 300;
        public int prixVeauMale = 500;
        [Tooltip("Vache adulte (reproductrice).")]
        public int prixVacheAdulte = 2000;
        [Tooltip("Taureau adulte (reproducteur).")]
        public int prixTaureauAdulte = 3100;

        [Section("Poules (magasin d'alimentation)")]
        [Tooltip("Les sacs de graines vendus (prefabs Prefabs/Objets/SacGraines…) : contenance et prix se règlent sur chaque prefab.")]
        public SacGraines[] sacsGraines = new SacGraines[0];

        [Tooltip("Prix auquel le magasin d'alimentation rachète un œuf.")]
        [Min(0)] public int prixOeuf = 5;

        // Le prefab du sac de ce type (null s'il n'y en a pas).
        public SacGraines SacDeType(TypeObjet type) => System.Array.Find(sacsGraines, s => s && s.Type == type);

        [Section("Achat de foin (marchand)")]
        [Tooltip("Prix d'un stock de foin chez le marchand.")]
        public int prixStockFoin = 10;
        [Tooltip("Quantité d'un stock acheté (200 = une benne pleine).")]
        public float foinParAchat = 200f;

        [Section("Véhicules (conduite)")]
        [Tooltip("Vitesse max (m/s).")]
        public float vitesseCamionnette = 12f;
        [Tooltip("Vitesse de braquage (degrés par seconde).")]
        public float vitesseRotationCamionnette = 70f;

        // Les prix sont sur chaque acheteur (abattoir, boucher) : chacun a ses tarifs et ses exigences.
        [Section("Qualité d'élevage et vente")]
        // Qualité = moitié jauges (soif, faim, santé en moyenne sur toute la vie de la bête),
        // moitié nourriture (note moyenne de ce qu'elle a mangé). Chaque minute de soin compte.
        [Tooltip("Note d'une nourriture de qualité faible dans la qualité d'élevage (0-100).")]
        public float noteNourritureFaible = 40f;
        [Tooltip("Note d'une nourriture moyenne (dont l'herbe).")]
        public float noteNourritureMoyenne = 70f;
        [Tooltip("Note d'une nourriture de qualité.")]
        public float noteNourritureElevee = 100f;
        [Tooltip("Qualité moyenne (0-100) au-dessus de laquelle l'élevage est jugé « excellent ».")]
        public float qualiteElevageExcellent = 90f;
        [Tooltip("Qualité moyenne (0-100) à partir de laquelle l'élevage est jugé « bon ».")]
        public float qualiteElevageBon = 70f;
        [Tooltip("Qualité moyenne (0-100) au-dessus de laquelle l'élevage est jugé « moyen ».")]
        public float qualiteElevageMoyen = 50f;
        [Tooltip("Une bête ne peut être vendue que si elle est à moins de cette distance de l'acheteur (m).")]
        public float rayonVente = 100f;

        [Section("Herbe")]
        [Tooltip("Coché : l'herbe ne repousse que dans un pâturage sans bêtes (il faut alterner).")]
        public bool repousseSeulementSansBetes = true;
        public float herbeMax = 100f;
        public float herbeDepart = 100f;
        [Tooltip("Minutes réelles pour qu'un pâturage plein soit brouté jusqu'à la terre nue (avec le nombre de bêtes ci-dessous).")]
        [Min(0.1f)] public float minutesEpuisementHerbe = 9f;
        [Tooltip("Nombre de bêtes pour lequel la durée d'épuisement est calculée (plus de bêtes = plus vite).")]
        [Min(1)] public int betesReference = 3;
        [Tooltip("Minutes réelles pour qu'un pâturage sans bêtes repousse de la terre nue à plein.")]
        [Min(0.1f)] public float minutesRepousseHerbe = 13f;

        [Tooltip("Herbe en bon état (au-dessus de la moitié).")]
        public Color couleurHerbeRiche = new Color(0.25f, 0.6f, 0.2f);
        [Tooltip("Herbe abîmée (quand il en reste peu).")]
        public Color couleurHerbeAbimee = new Color(0.7f, 0.45f, 0.18f);
        [Tooltip("Plus d'herbe : terre nue.")]
        public Color couleurSolNu = new Color(0.42f, 0.35f, 0.25f);

        public NiveauElevage NiveauElevageDe(Animal b) =>
            b.Qualite > qualiteElevageExcellent ? NiveauElevage.Excellent : b.Qualite >= qualiteElevageBon ? NiveauElevage.Bon
            : b.Qualite > qualiteElevageMoyen ? NiveauElevage.Moyen : NiveauElevage.Mauvais;

        public static string NomNiveau(NiveauElevage niveau) =>
            niveau == NiveauElevage.Excellent ? "excellent" : niveau == NiveauElevage.Bon ? "bon"
            : niveau == NiveauElevage.Moyen ? "moyen" : "mauvais";

        public string QualiteElevage(Animal b) => NomNiveau(NiveauElevageDe(b));

        // Les durées ci-dessus, converties en valeurs utilisées par le jeu.
        public float BaisseSoifParMinute => 100f * 60f / Mathf.Max(1f, secondesSoifPleineAVide);
        public float BaisseFaimParMinute => 100f * 60f / Mathf.Max(1f, secondesFaimPleineAVide);
        // Foin retiré du râtelier par point de faim regagné : un râtelier plein couvre la faim d'une bête pendant la durée voulue.
        public float FoinRatelierParPointDeFaim(float contenanceRatelier) =>
            contenanceRatelier / (BaisseFaimParMinute * Mathf.Max(0.1f, minutesRatelierPourUneBete));

        public float NoteNourriture(Nourriture n) =>
            n.qualite == QualiteNourriture.Faible ? noteNourritureFaible
            : n.qualite == QualiteNourriture.Elevee ? noteNourritureElevee : noteNourritureMoyenne;
        // Herbe que chaque bête use par minute, qu'elle ait faim ou non.
        public float ConsommationHerbeParBeteParMinute => herbeMax / (Mathf.Max(0.01f, minutesEpuisementHerbe) * betesReference);
        public float RepousseHerbeParMinute => herbeMax / Mathf.Max(0.01f, minutesRepousseHerbe);
    }
}
