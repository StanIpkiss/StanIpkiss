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
        // Les réglages chargés (ceux des objets de la scène) : pour ce qui n'est pas un objet de la scène (Argent).
        public static ReglagesRanch Charges { get; private set; }
        void OnEnable() => Charges = this;

        // Les réglages propres à chaque bête (poids, croissance, faim, soif, foin par minute, gestation) sont sur les
        // prefabs Vache et Taureau (composant Bovin) ; ici, ce que les bovins ont en commun.
        [Section("Bovins — santé et croissance")]
        [Tooltip("Multiplie le poids pris en mangeant. La bête grossit selon ce qu'elle mange : si la faim baisse " +
                 "moins vite, elle mange moins ; monter ce multiplicateur d'autant garde la même vitesse de croissance.")]
        [Min(0f)] public float multiplicateurPrisePoids = 1f;
        [Tooltip("Santé perdue d'un coup, à chaque palier, quand la Soif ou la Faim est à 0 (la bête rougit, chancelle et crie).")]
        [Min(0f)] public float perteSante = 5f;
        [Tooltip("Secondes entre deux pertes de santé si la Soif OU la Faim est à 0.")]
        [Min(1f)] public float secondesPerteUneJaugeVide = 60f;
        [Tooltip("Secondes entre deux pertes de santé si la Soif ET la Faim sont à 0.")]
        [Min(1f)] public float secondesPerteDeuxJaugesVides = 30f;
        [Tooltip("Gain de santé par minute si Soif ET Faim sont au-dessus du seuil « bien nourri ».")]
        public float gainSanteParMinute = 0.5f;
        [Tooltip("Au-dessus de ce seuil (Soif et Faim), la bête grossit et guérit.")]
        public float seuilBienNourri = 50f;

        [Section("Bovins — valeurs de départ")]
        public float soifDepart = 80f;
        public float faimDepart = 80f;
        public float santeDepart = 100f;

        [Section("Veaux")]
        [Tooltip("Un veau prend ce multiple du gain de poids de sa nourriture (il grandit plus vite qu'un adulte).")]
        public float multiplicateurCroissanceVeau = 3f;
        [Tooltip("Secondes réelles pour qu'une bête vieillisse d'un mois (âge affiché en mois).")]
        [Min(1f)] public float secondesParMois = 120f;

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
        [Tooltip("L'écart (m) qu'elles cherchent entre elles quand elles vont se poser quelque part. Plus haut : plus éparpillées ; plus bas : plus groupées. " +
                 "Réduit tout seul si le pâturage est trop petit pour le nombre de bêtes.")]
        [Min(2f)] public float espaceBetes = 7f;
        [Tooltip("De bord à bord (m) : plus près que ça, elles se contournent en marchant, et l'une des deux repart si elles sont arrêtées.")]
        [Min(0.3f)] public float confortBetes = 1.5f;
        [Tooltip("Degrés par seconde au plus quand une bête libre tourne. Plus bas : plus lourd, des virages plus larges.")]
        [Min(20f)] public float virageBetes = 80f;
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

        // Les contenances, temps de remplissage et l'eau au départ sont sur chaque prefab (Seau, Abreuvoir…, Citerne, QuadFoin…).
        [Section("Eau")]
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

        [Section("Rabattage (le joueur oriente les bêtes)")]
        [Tooltip("À pied : à partir de cette allure (m/s), il COURT, et les bêtes partent au trot devant lui. En dessous, il marche : seule celle dont il est tout proche réagit. " +
                 "Le joueur marche à 1,8 et court à 6.")]
        [Min(1f)] public float allurePourPousser = 3f;
        [Tooltip("Mètres que le joueur doit faire en approchant d'une bête, une fois assez près, avant qu'elle parte. Plus haut : plus tranquille ; 0 : au moindre pas.")]
        [Min(0f)] public float pasAvantReaction = 0.5f;
        [Tooltip("En marchant : à moins de cette distance (m, du bord de son corps), une bête s'écarte de quelques pas. Plus haut : elle part de plus loin.")]
        [Min(0f)] public float ecartEnMarchant = 2.5f;
        [Tooltip("À moins de cette distance (m, du bord de son corps), une bête arrêtée tourne la tête vers le joueur.")]
        [Min(0f)] public float distanceRegard = 4.5f;
        [Tooltip("Distance (m) à laquelle les bêtes libres s'écartent d'un joueur à pied qui COURT vers elles.")]
        [Min(1f)] public float rayonFuitePied = 7f;
        [Tooltip("Vitesse d'une bête poussée par un joueur à pied, au plus près de lui (m/s) : plus lente que le pas du joueur, il garde la main.")]
        [Min(0.1f)] public float vitesseTrotPied = 2.8f;
        [Tooltip("Secondes que met une bête à réagir quand le joueur entre dans sa zone (chacune un peu différente).")]
        [Min(0f)] public float delaiReaction = 0.5f;
        [Tooltip("Vitesse des bêtes conduites par le tutoriel d'un pâturage à l'autre (m/s).")]
        public float vitesseConduite = 2.2f;

        [Section("Conduire à cheval les bêtes choisies (vers la remorque)")]
        [Tooltip("L'écart (m) que le groupe garde devant le cheval quand on le pousse : plus petit, on est au milieu d'elles.")]
        [Min(2f)] public float ecartTroupeau = 5.5f;
        [Tooltip("Au-delà de cette distance (m), le cheval ne les pousse plus : on peut tourner autour pour se replacer.")]
        [Min(4f)] public float porteeTroupeau = 14f;
        [Tooltip("La plus grande vitesse du groupe (m/s) : le trot du cheval fait 4, son galop 9.")]
        [Min(1f)] public float vitesseMaxTroupeau = 6f;
        [Tooltip("Degrés par seconde : le groupe tourne avec le cheval. Plus haut : plus vif ; plus bas : plus lourd.")]
        [Min(10f)] public float virageTroupeau = 100f;
        [Tooltip("Dans le pâturage : secondes pendant lesquelles elles continuent d'avancer quand on ne les pousse plus : le temps de tourner son cheval.")]
        [Min(0f)] public float elanTroupeau = 1f;
        [Tooltip("Dans le pâturage : elles suivent leur chemin vers la barrière. 1 : exactement ; plus bas : le cheval les dévie plus, quand il pousse à peu près par là.")]
        [Range(0f, 1f)] public float aideTroupeau = 0.85f;
        [Tooltip("Dehors, c'est le cheval qui les mène. Un coup de pouce vers la rampe quand on les pousse à peu près vers elle (0 : aucun, 1 : elles y vont seules).")]
        [Range(0f, 1f)] public float aideRampe = 0.4f;
        [Tooltip("Ce coup de pouce commence à cette distance (m) de la rampe, de plus en plus fort en approchant.")]
        [Min(3.5f)] public float distanceAideRampe = 8f;
        [Tooltip("À cheval ET à pied : une bête choisie, amenée à cette distance (m, du bord de son corps) de la rampe, monte toute seule. Les autres attendent qu'on les y amène.")]
        [Min(0.5f)] public float rayonMontee = 2.5f;
        [Tooltip("À cheval ET à pied : la remorque doit être près du pâturage : sa rampe à tant de mètres au plus d'une barrière. Plus loin, on ne peut pas choisir de bête " +
                 "(l'action est grisée, « remorque trop loin »).")]
        [Min(5f)] public float distanceMaxRemorque = 25f;
        [Tooltip("À PIED, on pousse les bêtes choisies. Bien placé derrière elles, elles prennent le bon chemin (la barrière, la rampe) : 1, tout droit ; 0, aucune aide, " +
                 "elles s'éloignent juste de toi. Plus bas : plus difficile.")]
        [Range(0f, 1f)] public float aideAPied = 0.6f;
        [Tooltip("À PIED, une bête à la corde : courir ne va pas plus vite que ça (m/s), et elle suit à cette allure. Le joueur marche à 1,8 et court à 6 ; " +
                 "à cheval, le groupe va jusqu'à 6. Plus bas : le cheval fait gagner plus de temps.")]
        [Min(1.8f)] public float allureAvecBete = 3f;
        [Tooltip("À PIED, la longueur de corde (m) entre le joueur et le cou de la bête : au bout, elle ne cède plus, il est retenu. En courant, la bête suit à 5,5-6,3 m : " +
                 "plus court que 7, la corde freine la course.")]
        [Min(3f)] public float longueurCordeAPied = 7.5f;
        [Tooltip("Les derniers mètres avant le bout freinent de plus en plus. Plus petit : la corde est plus sèche, plus dure ; plus grand : plus élastique.")]
        [Range(0.05f, 2f)] public float souplesseCorde = 0.5f;
        [Tooltip("À CHEVAL : la bête est tirée à la distance où elle a été prise ; bloquée, le cheval va au plus à tant de mètres de plus, puis la corde le retient (jamais plus " +
                 "long que le lasso, 16 m). Au galop elle court jusqu'à 5 m derrière sa place : moins de 7, elle freine le galop.")]
        [Min(1f)] public float resteCordeEnSelle = 8f;
        [Tooltip("AU LASSO, à pied et à cheval : secondes de marche entre deux écarts de la bête (elle part à l'opposé, on tire au clic gauche). Plus haut : elle est plus sage.")]
        public Vector2 entreEcarts = new Vector2(10f, 18f);
        [Tooltip("Elle se débat : clics gauches pour qu'elle se calme.")]
        [Range(1, 10)] public int clicsPourCalmer = 3;
        [Tooltip("Elle se débat et on ne clique pas : au bout de tant de secondes, elle se libère du lasso. Très grand : elle ne se libère jamais.")]
        [Min(1f)] public float secondesAvantFuite = 6f;
        [Tooltip("L'écran secoué (degrés) à chaque coup qu'elle donne.")]
        [Range(0f, 8f)] public float secousseLutte = 1.8f;
        [Tooltip("De combien (degrés) chaque coup tourne le regard vers elle.")]
        [Range(0f, 40f)] public float regardLutte = 4f;
        [Tooltip("De combien son corps se débat (secoue la tête, rue, se dresse, se jette en arrière). 0 : pas du tout ; 1 : normal.")]
        [Range(0f, 1.3f)] public float ampleurLutte = 1f;
        [Tooltip("Sa vitesse (m/s) pendant un coup de tête, quand elle part à l'opposé (de côté si la corde est tendue).")]
        [Min(0.2f)] public float vitesseLutte = 2.6f;
        [Tooltip("Sa vitesse (m/s) quand elle vient, tirée par la corde.")]
        [Min(0.5f)] public float vitesseBeteTiree = 2.4f;
        [Tooltip("Les bêtes PAS choisies : à cheval, elles font un pas de côté quand on arrive sur elles à moins de tant (m), sans sortir du pâturage.")]
        [Min(0f)] public float ecartAutresBetes = 3f;
        [Tooltip("Le corps se balance en marchant (degrés). 0 : pas du tout.")]
        [Range(0f, 8f)] public float balancementTroupeau = 2.5f;
        [Tooltip("Volume de leurs sabots sur la terre (0 : aucun son).")]
        [Range(0f, 1f)] public float volumeSabotsTroupeau = 0.6f;
        [Tooltip("La poussière que lèvent les bêtes choisies, et celle sous la remorque quand une bête s'y installe. 1 : normale ; 0 : aucune.")]
        [Range(0f, 3f)] public float poussiereTroupeau = 1f;
        [Tooltip("Volume du « clonk » quand une bête prend sa place dans la remorque, plus aigu à chaque place remplie (0 : aucun son).")]
        [Range(0f, 1f)] public float volumePlacePrise = 0.6f;

        [Section("Foin")]
        [Tooltip("Foin qu'on prend en une fourchée.")]
        public float capaciteFourche = 20f;
        [Tooltip("Quand on dépose du foin, les bêtes en dessous de ce seuil de Faim accourent.")]
        public float seuilAppelNourriture = 85f;

        [Section("Nourriture (chaque nourriture est un asset : Assets/Ranch/Nourritures)")]
        [Tooltip("Quantité en stock dans la grange au début de la partie.")]
        public float stockDepart = 200f;

        [Section("Tutoriel")]
        [Tooltip("Foin dans le stock de la grange au début du tutoriel (de quoi remplir une brouette).")]
        public float stockDepartTutoriel = 60f;
        [Tooltip("Prix d'un stock de foin au magasin d'alimentation pendant le tutoriel.")]
        public int prixFoinTutoriel = 20;
        [Tooltip("Prix du veau si on le vend tout de suite.")]
        public int prixVeauVenteMaintenant = 450;
        [Tooltip("Prix du veau si on attend qu'il grossisse.")]
        public int prixVeauVenteApres = 650;
        [Tooltip("Prix de la parcelle de Walt à l'agence foncière.")]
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

        // (2026-11-08, Benjamin : « dans les réglages du ranch je peux régler les saisons ») Lus par les objets Saison et Vent de la scène
        // (leurs propres champs ne servent plus que sans ces réglages).
        [Section("Saisons et vent")]
        [Tooltip("Jours de jeu pour une saison (voir Saison).")]
        [Min(1)] public int joursParSaison = 7;
        [Tooltip("La saison du premier jour de la partie.")]
        public SaisonDuJeu saisonDeDepart = SaisonDuJeu.Printemps;
        [Tooltip("Durée du passage d'une saison à la suivante (secondes) : la neige arrive et fond, l'herbe et les arbres changent de couleur.")]
        [Min(0.01f)] public float dureeTransitionSaison = 4f;
        [Tooltip("Hors Play : la saison affichée dans l'éditeur (vue Scene : sol, herbe, arbres, pierres).")]
        public SaisonDuJeu saisonDansEditeur = SaisonDuJeu.Ete;
        [Tooltip("Le vent au début de la partie (la touche du jeu ou Vent.Choisir le changent ensuite).")]
        public NiveauVent ventDeDepart = NiveauVent.Moyen;

        // Un réglage changé dans l'inspecteur : l'éditeur montre tout de suite la saison choisie.
        void OnValidate()
        {
            if (!Application.isPlaying) Saison.MontrerDansEditeur(saisonDansEditeur);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += () => { if (this) RemplirModelesPoulailler(); };
#endif
        }

        [Section("Sauvegarde")]
        [Tooltip("Décoché : la partie repart à zéro à chaque Play (rien n'est lu ni écrit).")]
        public bool sauvegardeActive = true;
        [Tooltip("Touche pour sauvegarder la partie (elle est rechargée au lancement suivant).")]
        public Key toucheSauvegarde = Key.F5;
        [Tooltip("Le véhicule de John (prefab Prefabs/Vehicules/PickUp4x4) : créé devant Ton terrain dans la carte de la dette si elle n'a pas de " +
                 "« Pick-up du joueur » (Sauvegarde), puis sauvé à sa place. Rempli tout seul dans l'éditeur.")]
        public Vehicule prefabVehiculeJoueur;

        [Section("Interface")]
        [Tooltip("Coché : toute l'interface du joueur est cachée (argent, heure, inventaire, invites, viseur), pour filmer ou " +
                 "faire des captures. Se coche aussi en Play.")]
        public bool masquerInterface;
        [Tooltip("Touche qui cache ou remontre l'interface en jeu (sans toucher à la case ci-dessus).")]
        public Key toucheMasquerInterface = Key.F1;

        [Section("Téléphone")]
        [Tooltip("Touche pour sortir ou ranger le téléphone (TelephoneJoueur). Sorti, la souris est libre : on clique sur ses icônes.")]
        public Key toucheTelephone = Key.Tab;
        [Tooltip("Le prefab du téléphone (Objets/Telephone, posé par l'outil « Téléphone : préparer »). Vide : une boîte provisoire.")]
        public Telephone prefabTelephone;
        [Tooltip("Le son d'un message reçu. Vide : deux petits bips fabriqués par le jeu.")]
        public AudioClip sonMessage;
        [Tooltip("Volume du son d'un message (0 à 1).")]
        [Range(0f, 1f)] public float volumeMessage = 0.5f;
        [Tooltip("Le message de Stanley, le LENDEMAIN MATIN du tutoriel, quand John se lève (une seule fois dans la partie, sauvé) : ses " +
                 "répliques, dans l'ordre, sont les bulles du message (écrites dans Ranch > Dialogues). Posé par l'outil « Téléphone : préparer ».")]
        public GrapheDialogue messageStanley;
        [Tooltip("Le message de Stanley quand John a acheté son 2e poulailler : il peut embaucher quelqu'un (une seule fois, sauvé). Posé par " +
                 "l'outil « Téléphone : préparer ».")]
        public GrapheDialogue messageRecrutement;
        [Tooltip("Le dialogue du recrutement (« CandidatEmploye ») : celui de tout habitant sans métier, dans la carte (RecrutementPnj). Rempli tout seul s'il est vide.")]
        public GrapheDialogue dialogueRecrutement;
        [Tooltip("Nombre de poulaillers achetés (installés ou au stock) à partir duquel Stanley parle du recrutement.")]
        [Min(1)] public int poulaillersPourRecrutement = 2;
        [Tooltip("Le message de Stanley quand John a son 2e pâturage : « Si tu vois que tu t'en sors pas trop tout seul… » (une seule fois, " +
                 "sauvé ; 2026-11-27). Créé tout seul (StanleyPaturage) ; à réécrire dans Ranch > Dialogues.")]
        public GrapheDialogue messagePaturage;
        [Tooltip("Nombre d'enclos à John, pâturages ET poulaillers ensemble (sur ses terrains ou achetés : installés, à installer ou au stock), " +
                 "à partir duquel Stanley envoie ce message (2026-11-27 : « dès qu'il a 2 choses, pâturage ou poulailler »).")]
        [Min(1)] public int paturagesPourMessage = 2;

        [Section("Debug")]
        [Tooltip("Touche qui montre ou cache les tracés des territoires des clans en jeu (murs colorés et ligne au sol ; TerritoireClan).")]
        public Key toucheTerritoires = Key.F6;

        [Section("Son")]
        [Tooltip("Taille du tampon audio (échantillons), appliquée au lancement du jeu (LatenceAudio) : plus petit, le son part plus vite (256 : ~21 ms ; " +
                 "1024, le réglage d'Unity : jusqu'à 85 ms, le bruit des sabots arrivait après le contact) ; trop petit, le son peut craquer sur une " +
                 "machine lente (monter à 512). 0 : celui du projet (Project Settings > Audio).")]
        [Min(0)] public int tamponAudio = 256;
        [Tooltip("Les sons des menus et des pancartes, par catégorie. Sans clip : le silence.")]
        public SonsDeLInterface sonsInterface = new SonsDeLInterface();

        [Section("Argent")]
        [Tooltip("Argent du joueur au début de la partie (une partie sauvegardée reprend avec son propre argent).")]
        public int argentDepart = 0;
        [Tooltip("Argent du joueur au début du tutoriel.")]
        public int argentDepartTutoriel = 20;
        [Tooltip("Argent du joueur dans le bac à sable (pour tout tester librement).")]
        public int argentDepartBacASable = 100000;

        // (2026-11-13, Benjamin : 4 800 $ en 3 semaines, 1 600 $ par semaine, calculés sur le revenu de son tableau Google ; Docs/Dette.md)
        [Section("Dette envers les Hill (banque)")]
        [Tooltip("Ce que le joueur doit aux Hill au début de la partie (la dette de Stanley).")]
        [Min(0)] public int detteDepart = 3000;
        [Tooltip("L'échéance : ce qu'il doit payer à la banque chaque semaine.")]
        [Min(1)] public int echeanceParSemaine = 1000;
        [Tooltip("Jours de jeu par semaine : l'échéance se paie avant la fin du dernier jour.")]
        [Min(1)] public int joursParSemaine = 7;
        [Tooltip("Échéance manquée : ce qui n'est pas payé passe sur l'échéance suivante, plus cette pénalité (% du montant manqué), ajoutée à la dette.")]
        [Range(0f, 100f)] public float penaliteRetard = 10f;
        [Tooltip("Les scènes où la dette compte (nom exact de la scène). Ailleurs : pas de dette.")]
        public string[] scenesAvecDette = { "CartePrincipale" };
        // Cette scène a la dette (et tout ce qui va avec : clans, commandes, permis…) ; la carte de debug, copie de la carte principale
        // (ScenesRanch.CarteDebug, 2026-12-08), compte comme elle.
        public bool SceneAvecDette(string scene)
        {
            if (scenesAvecDette == null) return false;
            if (System.Array.IndexOf(scenesAvecDette, scene) >= 0) return true;
            return scene == ScenesRanch.CarteDebug && System.Array.IndexOf(scenesAvecDette, ScenesRanch.CartePrincipale) >= 0;
        }

        // (2026-11-12/13, Benjamin : les Fox rachètent la dette contre des services à faire avant une date ; Docs/ContratFox.md)
        [Section("Contrat des Fox (rachat de la dette)")]
        // (2026-11-13, Benjamin : « n'affiche pas 0/6, affiche chaque mission, avec son nom » ; « deux missions pareilles : raccourcis-les,
        // ramener deux bêtes 0 / 2 ») : un objectif par mission, avec son compte si elle est à faire plusieurs fois ; donnés par la secrétaire
        [Tooltip("Les missions que le joueur doit aux Fox après leur rachat de la dette : un objectif chacune (son nom, et « 0 / 2 » si elle est à faire plusieurs fois). La secrétaire les donne toutes.")]
        public ServiceFox[] servicesFox =
        {
            new ServiceFox { nom = "Faire payer des habitants des résidences", genre = GenreServiceFox.Habitant, nombre = 2 },
            new ServiceFox { nom = "Livrer 6 œufs à chaque habitant des résidences", genre = GenreServiceFox.Oeufs, nombre = 3, quantite = 6 },
            // (« Livrer des bêtes aux Fox » retirée le 2026-11-29, Benjamin : « ramener une bête pour les Fox, tu peux supprimer »)
            new ServiceFox { nom = "Aider un locataire à déménager", genre = GenreServiceFox.Demenagement, nombre = 1 },
        };
        [Tooltip("(Plus utilisé depuis le 2026-11-29 : la durée est « Jours Contrat Clans ».)")]
        [Min(1)] public int semainesContratFox = 8;
        // (2026-11-29, Benjamin : le contrat commun des clans : un seul à la fois, la dette rachetée ou effacée à la fin ; « 8 semaines c'est
        // beaucoup trop, 3 jours »)
        [Tooltip("Jours de jeu pour faire tous les services d'un contrat (Fox ou Reed) : date limite.")]
        [Min(1)] public int joursContratClans = 3;
        // (2026-11-29, Benjamin : « il ne gagne pas le même respect que les Fox ; faut que les deux soient pareils, donc les Reed 15 »)
        [Tooltip("Contrat rempli (Fox ou Reed) : statut gagné chez ce clan, au total (raté : la part des services faits).")]
        [Min(0f)] public float gainContratClans = 15f;
        [Tooltip("Annuler un contrat chez son clan (patron des Fox, chef des Reed) : statut perdu chez ce clan.")]
        [Min(0f)] public float perteAnnulerContrat = 10f;
        [Tooltip("Contrat des Reed rempli : statut gagné chez les Reed par service fait.")]
        [Min(0f)] public float gainReedParService = 3f;
        [Tooltip("Contrat des Reed raté à la date : statut perdu chez les Reed par service pas fait.")]
        [Min(0f)] public float perteReedParServiceManque = 10f;
        [Tooltip("À la date limite : statut perdu chez les Fox par service pas fait.")]
        [Min(0f)] public float perteFoxParServiceManque = 10f;
        [Tooltip("Un service fait : statut gagné chez les Fox.")]
        [Min(0f)] public float gainFoxParService = 3f;
        [Tooltip("Un service fait : statut perdu chez les Hill (rivaux des Fox).")]
        [Min(0f)] public float perteHillParServiceFox = 1f;
        [Tooltip("Un service fait : statut perdu chez les Reed (rivaux des Fox).")]
        [Min(0f)] public float perteReedParServiceFox = 1f;
        // (2026-11-13, Benjamin : le rendez-vous avec le patron selon le statut ; entre les deux seuils : seulement s'il y a une affaire, sa dette)
        [Tooltip("Rendez-vous avec le patron des Fox : statut à partir duquel il le reçoit toujours.")]
        [Range(-100f, 100f)] public float statutRendezVousToujours = 20f;
        [Tooltip("Rendez-vous avec le patron des Fox : sous ce statut, il refuse toujours. Entre les deux : seulement s'il y a une affaire (sa dette, pas encore rachetée).")]
        [Range(-100f, 100f)] public float statutRendezVousRefuse = -20f;
        [Tooltip("Les habitants à faire payer (prefabs avec DebiteurFox : Ranch > PNJ > Créer le prefab HabitantDebiteurFox) : posés chacun devant une maison tirée au hasard du quartier résidentiel quand la secrétaire donne les services ; un différent par maison (chacun sa fiche), dans l'ordre.")]
        public GameObject[] habitantsDebiteursFox = new GameObject[0];
        [Tooltip("Les habitants qui attendent des œufs (prefabs avec ClientOeufsFox : Ranch > PNJ > Créer le prefab HabitantOeufsFox) : posés chacun sur le porche d'une maison tirée au hasard (pas celle d'un habitant à faire payer) quand la secrétaire donne les services ; un différent par maison, dans l'ordre.")]
        public GameObject[] habitantsOeufsFox = new GameObject[0];
        // (2026-11-28, Benjamin : le déménagement, mission d'immobilier des Fox, « push sur la carte principale » ; Docs/Demenagement.md)
        [Tooltip("Le locataire qui déménage (prefab, un vrai personnage : LocataireDemenagement) : posé devant son ancienne maison quand la secrétaire donne les services. Rempli tout seul s'il est vide.")]
        public GameObject locataireDemenagement;
        [Tooltip("Ses affaires (prefabs avec ObjetTransportable), une ligne par objet posé : par défaut 6 cartons, un fauteuil, une commode. Remplie toute seule si elle est vide.")]
        public GameObject[] affairesDemenagement = new GameObject[0];

        // (2026-11-14, Benjamin : « les Reed peuvent demander au joueur de voler une voiture pour eux à un résident, et ils effacent la
        // dette » ; ClansMecaniques.md bloc ★ ; Docs/VolReed.md)
        [Header("Les Reed : voler une voiture (effacer la dette)")]
        [Tooltip("Statut gagné chez les Reed quand la voiture arrive à leur casse.")]
        [Range(0f, 100f)] public float gainReedVolVoiture = 5f;
        [Tooltip("Statut perdu chez les Fox si un témoin le voit voler la voiture (leur locataire) et appelle.")]
        [Range(0f, 100f)] public float perteFoxVolVoitureVu = 10f;
        [Tooltip("Temps (s) pour forcer la portière, de jour.")]
        [Min(0.5f)] public float tempsForcerJour = 8f;
        [Tooltip("Temps (s) pour forcer la portière, de nuit (plus discret, plus rapide).")]
        [Min(0.5f)] public float tempsForcerNuit = 4f;
        [Tooltip("Le dialogue du chef des Reed (son titre) : c'est devant lui qu'on ramène la voiture.")]
        public string dialogueChefReed = "ChefDesReed";
        [Tooltip("La place où garer la voiture (l'anneau jaune) : à cette distance (m) devant le chef des Reed.")]
        [Min(2f)] public float distancePlaceChefReed = 7f;
        [Tooltip("Rayon (m) de cette place.")]
        [Min(1.5f)] public float rayonPlaceChefReed = 3.5f;
        [Tooltip("Des habitants qui font leur vie (prefabs avec FlanerPnj et TemoinPnj : Ranch > PNJ > Créer le prefab PromeneurResidences) : quand les Reed confient le vol, un est posé sur le trottoir d'une maison voisine de la voiture (témoin possible).")]
        public GameObject[] temoinsVolReed = new GameObject[0];
        // (2026-11-29, Benjamin : « refaisons les missions des Reed : la seule voiture utilisable c'est le pick-up ; juste prendre la voiture
        // et la ramener aux Reed, pas de vol ni de témoin ») : la voiture posée par la mission ; à changer avec les vrais assets
        [Tooltip("La voiture que les Reed demandent de leur ramener (un prefab de véhicule) : posée dans l'allée d'une maison au hasard. Le pick-up 4x4 pour l'instant (rempli tout seul s'il est vide).")]
        public GameObject voitureMissionReed;
        // (2026-11-29 : les deux autres services du contrat des Reed ; prefabs provisoires, remplis tout seuls)
        [Tooltip("Les caisses d'armes à livrer (prefabs avec ObjetTransportable), une ligne par caisse posée devant le chef des Reed.")]
        public GameObject[] caissesArmesReed = new GameObject[0];
        [Tooltip("L'acheteur des armes (un vrai personnage) : posé devant une maison du quartier au hasard, la zone de dépôt sur sa pelouse.")]
        public GameObject acheteurArmesReed;
        [Tooltip("Les pièces de la casse à ramener (prefabs avec ObjetTransportable), une ligne par pièce posée à la « Casse auto ».")]
        public GameObject[] piecesCasseReed = new GameObject[0];

        // (2026-11-12, Benjamin : « les terres passent par les Fox » ; prix FICTIFS en attendant son tableau de progression)
        [Section("Agence des Fox (terrains à vendre, prix fictifs)")]
        [Tooltip("Prix d'un terrain à vendre au m² (prix de base, avant le statut chez les Fox), si le terrain n'a pas son propre prix.")]
        [Min(0f)] public float prixTerrainFoxParM2 = 1f;
        // (2026-11-12, Benjamin : « il faut quand même qu'il ait la possibilité d'acheter, mais plus cher » : les Fox ne refusent plus
        // jamais ; un ennemi paie le prix fort, sans minuteur — le prix suit le statut, il remonte en refaisant des faveurs aux Fox)
        [Tooltip("Hausse du prix (%) si le joueur est ENNEMI des Fox (statut ≤ -60). Ils lui vendent toujours, mais très cher.")]
        [Range(0f, 400f)] public float hausseFoxEnnemi = 100f;
        // (en % depuis le 2026-11-12, Benjamin : « le joueur n'y gagne pas tellement : à 30 points chez les Fox, -25 % ; à plus de 60, -40 % »)
        [Tooltip("Hausse du prix (%) si le joueur est MAL VU des Fox (-60 à -20).")]
        [Range(0f, 300f)] public float hausseFoxMalVu = 50f;
        [Tooltip("Remise (%) s'il est APPRÉCIÉ des Fox (+20 à +60).")]
        [Range(0f, 100f)] public float remiseFoxApprecie = 25f;
        [Tooltip("Remise (%) s'il est ALLIÉ des Fox (+60 et plus).")]
        [Range(0f, 100f)] public float remiseFoxAllie = 40f;

        // Le prix d'un terrain chez les Fox pour ce statut (ils vendent toujours : un ennemi paie le prix fort).
        public int PrixTerrainFox(int prixDeBase, float statutFox)
        {
            float facteur;
            switch (Clans.PalierDe(statutFox))
            {
                case Palier.Ennemi: facteur = 1f + hausseFoxEnnemi / 100f; break;
                case Palier.MalVu: facteur = 1f + hausseFoxMalVu / 100f; break;
                case Palier.Apprecie: facteur = 1f - remiseFoxApprecie / 100f; break;
                case Palier.Allie: facteur = 1f - remiseFoxAllie / 100f; break;
                default: facteur = 1f; break;
            }
            return Mathf.Max(1, Mathf.RoundToInt(prixDeBase * facteur));
        }

        [Section("Statut social (un par clan : -100 détesté, 0 inconnu, +100 respecté)")]
        [Tooltip("Coché : en entrant dans le territoire d'un clan, la barre montre aussi quelques secondes ce que ce clan pense du joueur " +
                 "(décoché : seule la boussole montre le nom du clan).")]
        public bool barreStatutEnEntrant;
        // (statutParTerrain, statutParBien, prixMinimumBien retirés le 2026-11-12, Benjamin : « il ne faut pas que ce soit automatique » :
        // acheter ne change plus le statut ; seuls les CHOIX du joueur le font, Docs/ClansMecaniques.md § 0 bis)
        [Tooltip("Temps (s) pendant lequel la barre du statut social reste à l'écran après un changement.")]
        public float dureeBarreStatut = 3.5f;

        // (2026-11-14, Benjamin : « le coup de fil dure 5 s ; le joueur peut interagir avec lui : selon son tempérament, il se fait enlever
        // son téléphone, ou il se bat » ; Docs/Loi.md)
        [Section("Témoins (délits)")]
        [Tooltip("Durée (s) du coup de fil d'un témoin : le délit est dénoncé à la fin.")]
        [Min(1f)] public float dureeAppelTemoin = 5f;
        [Tooltip("Le joueur doit être à moins de cette distance (m) pour lui prendre son téléphone ([E]).")]
        [Min(1f)] public float porteePrendreTelephone = 2.5f;
        [Tooltip("Un coup de poing repousse celui qui le prend de cette distance (m).")]
        [Min(0f)] public float reculBagarre = 0.6f;
        // (2026-11-14, Benjamin : « relier la renommée et la mémoire » ; tout est relié dans le monde)
        [Tooltip("Un témoin qui voit un délit fait moins confiance au joueur de tant (sa mémoire, -100 à 100).")]
        [Min(0f)] public float confiancePerdueTemoin = 10f;
        [Tooltip("Un témoin qui fuit a peur du joueur de tant en plus.")]
        [Min(0f)] public float peurGagneeTemoin = 10f;
        [Tooltip("Un PNJ frappé par le joueur : sa peur monte de tant…")]
        [Min(0f)] public float peurFrappe = 15f;
        [Tooltip("… et sa confiance baisse de tant.")]
        [Min(0f)] public float confianceFrappe = 20f;
        [Tooltip("Renommée gagnée quand un délit du joueur est dénoncé (un « coup qui se sait » ; une fois par affaire).")]
        [Min(0f)] public float renommeeDelitDenonce = 1f;
        [Tooltip("Renommée gagnée quand le joueur met un PNJ K.O. (une bagarre gagnée).")]
        [Min(0f)] public float renommeeBagarreGagnee = 1f;

        // (2026-11-14, Benjamin : « le PNJ doit vraiment se battre, donc il faut un système de combat ; le joueur peut attaquer aussi avec ses
        // poings » ; K.O. sans mort, garde au clic droit ; Docs/Combat.md)
        [Section("Armes")]
        [Tooltip("Le prefab du pistolet (Objets/Pistolet, « Créer le prefab du pistolet ») : ses dégâts, son chargeur et sa tenue se règlent dessus.")]
        public Pistolet prefabPistolet;
        // LES ARMES DES PNJ (2026-11-30, Benjamin : « l'employé armé braque les clans et se défend ; arme aussi ceux qui rackettent ; je veux
        // voir une situation où ça dégénère » ; ArmePnj). Valeurs PROPOSÉES, à juger en jeu.
        [Tooltip("PNJ armé : secondes entre deux tirs.")]
        [Min(0.1f)] public float cadenceTirPnj = 0.9f;
        [Tooltip("PNJ armé : il ne tire qu'une fois le bras levé, puis attend encore tant de secondes avant son premier tir.")]
        [Min(0f)] public float delaiPremierTirPnj = 0.4f;
        [Tooltip("PNJ armé : la chance de toucher sa cible de près (3 m) et de loin (25 m).")]
        [Range(0f, 1f)] public float precisionPnjPres = 0.6f, precisionPnjLoin = 0.15f;
        [Tooltip("PNJ armé, une balle qui touche : la chance qu'elle soit dans la tête.")]
        [Range(0f, 1f)] public float chanceTetePnj = 0.1f;
        [Tooltip("Une balle d'un PNJ sur un autre PNJ : vie enlevée au corps (100 = une vie pleine) et à la tête.")]
        [Min(0f)] public float degatsBallePnj = 40f, degatsTetePnj = 100f;
        [Tooltip("Une balle d'un PNJ sur le JOUEUR : vie enlevée. Le joueur tombe K.O. à 0 (il ne meurt pas : pas encore de mort du joueur).")]
        [Min(0f)] public float degatsBalleJoueur = 25f;

        [Section("Quelqu'un que le joueur bloque (Agacement)")]
        [Tooltip("Un véhicule arrêté à cause du joueur : au bout de tant de secondes, quelqu'un descend lui parler.")]
        [Min(0.5f)] public float agacementAvantDescendre = 3f;
        [Tooltip("Après sa première phrase, secondes laissées au joueur pour bouger avant qu'il insiste (plus court s'il est sanguin).")]
        [Min(0.5f)] public float agacementAvantInsister = 5f;
        [Tooltip("Après la deuxième, secondes avant la bagarre.")]
        [Min(0.5f)] public float agacementAvantBagarre = 4f;
        [Tooltip("Bloqué de nouveau avant ce temps (s) : il commence déjà fâché.")]
        [Min(0f)] public float agacementSouvenir = 90f;

        [Section("Combat à mains nues")]
        [Tooltip("Vie qu'enlève un coup de poing du joueur.")]
        [Min(0f)] public float degatsPoingJoueur = 15f;
        [Tooltip("Vie qu'enlève un coup de poing d'un PNJ.")]
        [Min(0f)] public float degatsPoingPnj = 12f;
        [Tooltip("Part des dégâts évitée avec la garde levée (0,7 = il ne prend que 30 %).")]
        [Range(0f, 1f)] public float reductionGarde = 0.7f;
        [Tooltip("Temps (s) entre deux coups de poing du joueur.")]
        [Min(0.1f)] public float cadencePoing = 0.55f;
        [Tooltip("Portée (m) d'un coup de poing.")]
        [Min(0.5f)] public float porteePoing = 1.8f;
        [Tooltip("Temps (s) au sol après un K.O. (on ne meurt pas aux poings).")]
        [Min(1f)] public float dureeKO = 6f;
        [Tooltip("Après ce temps (s) sans prendre de coup, la vie remonte…")]
        [Min(0f)] public float delaiRegenVie = 8f;
        [Tooltip("… de tant par seconde.")]
        [Min(0f)] public float regenVie = 5f;
        // (2026-12-28, Benjamin : la régénération des hommes de main, « beaucoup trop rapide » ; « pareil pour le joueur, un peu plus long »)
        [Tooltip("Le joueur : combien de secondes sans prendre de coup avant que sa vie remonte.")]
        [Min(0f)] public float delaiRegenJoueur = 12f;
        [Tooltip("Le joueur : vie regagnée par seconde.")]
        [Min(0f)] public float regenJoueur = 2.5f;
        [Tooltip("Tes hommes de main : combien de secondes sans être touchés avant que leur vie remonte.")]
        [Min(0f)] public float delaiRegenHommes = 20f;
        [Tooltip("Tes hommes de main : vie regagnée par seconde.")]
        [Min(0f)] public float regenHommes = 1f;

        // (2026-11-14, Benjamin : le joueur « puissant, connu selon ses choix » ; Docs/Renommee.md)
        [Section("Renommée (0 personne, 100 le boss de Beckwood)")]
        [Tooltip("Où commencent les paliers : Un nom, Quelqu'un, Une figure, Le boss (en dessous du premier : Inconnu). Proposés, à régler.")]
        public float[] seuilsRenommee = { 20f, 40f, 60f, 80f };
        [Tooltip("Les missions réussies (œufs, bêtes, chevaux ; une = une) qu'il faut pour gagner de la renommée, par palier du joueur : Inconnu, " +
                 "Un nom, Quelqu'un, Une figure, Le boss (2026-12-10, Benjamin : « au palier 1, 3 missions → +2 ; le palier suivant, 6 » ; " +
                 "avant : chaque mission donnait de la renommée). Plus de gain par mission.")]
        public int[] missionsParPaquet = { 3, 6, 9, 12, 15 };
        [Tooltip("La renommée gagnée à chaque paquet de missions rempli.")]
        [Min(0f)] public float renommeeParPaquet = 2f;

        [Section("Dialogues")]
        [Tooltip("PNJ ordinaires (pas les commerçants, qui attendent le clic) : avant des choix, le PNJ parle d'abord seul : temps de lecture minimum (s) de sa réplique avant que les réponses du joueur apparaissent.")]
        public float lectureMinDialogue = 0.8f;
        [Tooltip("Temps de lecture maximum (s), même pour une très longue réplique.")]
        public float lectureMaxDialogue = 4f;
        [Tooltip("Vitesse de lecture : lettres par seconde ajoutées au minimum (plus haut = les réponses arrivent plus vite).")]
        public float lettresParSecondeDialogue = 25f;
        // (2026-11-13, Benjamin : « il faut que le joueur soit proche du PNJ pour avoir une conversation »)
        [Tooltip("Distance (m) jusqu'à laquelle le joueur peut lancer une conversation avec un PNJ.")]
        [Min(0.5f)] public float distanceConversation = 2.5f;
        [Tooltip("Distance (m) de référence du face-à-face d'un PNJ qui aborde le joueur (le chef du racket lui parle à 1 m de moins).")]
        [Min(1f)] public float distanceFinConversation = 6f;
        // (2026-11-30, Benjamin : « quand le joueur ne peut pas choisir, qu'il puisse se déplacer dans une zone autour de l'interlocuteur ;
        // s'il s'éloigne, le dialogue disparaît, quand il se rapproche, il réapparaît ») ; une réplique sans choix passe toute seule
        // (2026-11-30, Benjamin : « il faut vraiment s'éloigner pour qu'il s'enlève ; 2 mètres, ça suffit ») : remplace distanceZoneDialogue (6 m)
        [Tooltip("Pendant une conversation, le joueur s'éloigne de tant de mètres DE PLUS qu'au début de la conversation : le dialogue se cache (il revient quand il se rapproche).")]
        [Min(0.5f)] public float metresZoneDialogue = 2f;
        [Tooltip("Plus loin que ça (m) : la conversation se termine (on pourra lui reparler).")]
        [Min(2f)] public float distanceAbandonDialogue = 20f;
        [Tooltip("Un coup ou un tir à moins de tant de mètres du joueur : la conversation en cours se termine (2026-11-30).")]
        [Min(0f)] public float distanceCombatDialogue = 25f;
        [Tooltip("Après un combat près du joueur, aucune conversation ne commence pendant tant de secondes.")]
        [Min(0f)] public float secondesSansDialogueApresCombat = 6f;
        [Tooltip("Une réplique sans choix reste au moins ce temps (s) avant la suivante (puis selon sa longueur, jusqu'au maximum de lecture).")]
        [Min(0.5f)] public float lectureRepliqueSeule = 1.8f;

        [Section("Terrains")]
        [Tooltip("Nombre max de terrains (pâturages) de la propriété au niveau 1, celui de départ compris.")]
        [Min(1)] public int terrainsMaxNiveau1 = 2;
        [Tooltip("Les niveaux de terrain, du plus petit au plus grand. Un pâturage prend le niveau le plus haut dont la " +
                 "taille tient dans la sienne. Max de bêtes et prix s'appliquent tout de suite ; après avoir changé une " +
                 "taille ou ajouté un niveau, reconstruire les scènes (menu Ranch).")]
        public NiveauTerrain[] niveauxTerrain =
        {
            new NiveauTerrain("Niveau 1", new Vector2(12f, 10f), 3, 300),
            new NiveauTerrain("Niveau 2", new Vector2(20f, 16f), 8, 1200),
            new NiveauTerrain("Niveau 3", new Vector2(26f, 20f), 12, 2000),
            new NiveauTerrain("Niveau 4", new Vector2(32f, 24f), 18, 2600),
        };

        // Le niveau (1 à 4) d'un pâturage de cette taille : le plus haut dont la taille y tient.
        public int NiveauPourTaille(Vector2 taille)
        {
            int niveau = 1;
            for (int i = 0; i < niveauxTerrain.Length; i++)
                if (niveauxTerrain[i].taille.x <= taille.x + 0.01f && niveauxTerrain[i].taille.y <= taille.y + 0.01f) niveau = i + 1;
            return niveau;
        }

        public NiveauTerrain Niveau(int niveau) => niveauxTerrain[Mathf.Clamp(niveau, 1, niveauxTerrain.Length) - 1];

        [Tooltip("Vendre au PC ce qu'on a acheté (pâturage, poulailler, grange, écurie, carrière, coffre) rapporte cette part de son prix d'achat (2026-12-08, Benjamin : « il récupère la moitié du prix de vente »).")]
        [UnityEngine.Serialization.FormerlySerializedAs("partReventePaturage")]
        [Range(0f, 1f)] public float partRevente = 0.5f;

        [Section("Matériel d'eau (magasin)")]
        public int prixSeau = 50;
        [Tooltip("La bonbonne remplace le seau : même geste, plus d'eau. 35 $ (2026-12-08, Benjamin : « 600 €, je comprends pas pourquoi elle est autant chère, mets-la à environ 35 € »).")]
        public int prixBonbonne = 35;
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

        [Section("Véhicules de travail (Beckwood Trucks)")]
        [Tooltip("La remorque à bétail (elle s'attelle au pick-up). 1 000 € (2026-12-10, Benjamin ; avant 2 500 : trop cher pour entrer dans la vente des bêtes). La voiture citerne et le quad : leurs prix plus haut (eau, foin).")]
        public int prixRemorqueBetail = 1000;

        [Section("Matériel pour les bêtes (magasin)")]
        [Tooltip("Le lasso : attraper une bête (même échappée, même à cheval) et la mener comme au licol.")]
        public int prixLasso = 120;
        [Tooltip("Le panier : ramasser les œufs des nids.")]
        public int prixPanier = 10;

        [Section("Sellerie (matériel des chevaux)")]
        [Tooltip("Prix des objets du cheval vendus en boutique (script Boutique, 2026-11-11).")]
        public int prixSelle = 800;
        public int prixLicol = 40;
        public int prixLonge = 30;
        public int prixBrosse = 15;
        [Tooltip("Le tuyau d'arrosage (lavage du cheval).")]
        public int prixTuyauArrosage = 60;
        [Tooltip("Les modèles des objets tenus achetés (selle, licol, longe, brosse, tuyau : prefabs de Prefabs/Objets), copiés à l'achat. Remplis tout seuls dans l'éditeur.")]
        public ObjetTenu[] modelesObjetsTenus;

        [Section("Vêtements (boutique d'habits, cabine d'essayage)")]
        [Tooltip("Prix des lunettes : du moins cher au plus cher, répartis sur les modèles du catalogue (2026-11-11, Benjamin : 15 à 20 €).")]
        public Vector2Int prixLunettes = new Vector2Int(15, 20);
        [Tooltip("Prix des chapeaux (Benjamin : 40 à 50 €).")]
        public Vector2Int prixChapeaux = new Vector2Int(40, 50);
        [Tooltip("Prix des pantalons (Benjamin : 60 à 70 €).")]
        public Vector2Int prixPantalons = new Vector2Int(60, 70);
        [Tooltip("Prix des hauts (Benjamin : 70 à 80 €).")]
        public Vector2Int prixHauts = new Vector2Int(70, 80);
        [Tooltip("Prix des chaussures (pas encore décidé : 50 à 60 € en attendant).")]
        public Vector2Int prixChaussures = new Vector2Int(50, 60);
        // (gardé pour ne pas perdre la valeur sérialisée ; caché : il ne sert plus)
        [HideInInspector]
        [Tooltip("Ne sert plus depuis le 2026-11-17 : la garde-robe (vêtements achetés, tenue) suit la partie (sauvée avec elle par [F5], " +
                 "les parties [F10] et le passage du tutoriel à la carte).")]
        public bool sauverGardeRobeDansEditeur;

        // La fourchette d'une sorte de vêtement (rang : 0 lunettes, 1 chapeau, 2 pantalon, 3 haut, 4 chaussures).
        public Vector2Int FourchetteVetement(int sorte) => sorte switch
        {
            0 => prixLunettes,
            1 => prixChapeaux,
            2 => prixPantalons,
            3 => prixHauts,
            4 => prixChaussures,
            _ => Vector2Int.zero,
        };

        // Le prix d'un objet de l'inventaire, quel qu'il soit (les boutiques réglables : Boutique) ; 0 : il n'a pas de prix ici
        // (un sac de graines a le sien par prefab, PrixSac).
        public int PrixObjet(TypeObjet type) => type switch
        {
            TypeObjet.Seau => prixSeau,
            TypeObjet.Bonbonne => prixBonbonne,
            TypeObjet.Brouette => prixBrouette,
            TypeObjet.BrouetteMoyenne => prixBrouetteMoyenne,
            TypeObjet.AbreuvoirSimple => prixAbreuvoirSimple,
            TypeObjet.AbreuvoirDouble => prixAbreuvoirDouble,
            TypeObjet.AbreuvoirSource => prixAbreuvoirSource,
            TypeObjet.GrandRatelier => prixGrandRatelier,
            TypeObjet.Lasso => prixLasso,
            TypeObjet.Panier => prixPanier,
            TypeObjet.Selle => prixSelle,
            TypeObjet.Licol => prixLicol,
            TypeObjet.Longe => prixLonge,
            TypeObjet.Brosse => prixBrosse,
            TypeObjet.TuyauArrosage => prixTuyauArrosage,
            TypeObjet.AbreuvoirPouleSimple or TypeObjet.AbreuvoirPouleMoyen or TypeObjet.AbreuvoirPouleGrand => PrixAbreuvoirPoule(RangAbreuvoirPoule(type)),
            TypeObjet.MangeoireSimple or TypeObjet.MangeoireMoyenne or TypeObjet.MangeoireGrande => PrixMangeoire(RangMangeoire(type)),
            TypeObjet.CoffrePetit or TypeObjet.Coffre or TypeObjet.CoffreGrand => PrixCoffre(RangCoffre(type)),
            TypeObjet.SacGraines5 or TypeObjet.SacGraines10 or TypeObjet.SacGraines20 => PrixSac(SacDeType(type)),
            _ => 0,
        };

        // Le prix d'achat d'une bête (veau, adulte, poule) et ses prix au kilo à l'abattoir et chez le boucher sont sur
        // son prefab (Vache, Taureau : composant Bovin ; Poule : composant Poule).

        [Section("Poules (magasin d'alimentation)")]
        [Tooltip("Les sacs de graines vendus (prefabs Prefabs/Objets/SacGraines…) : leur contenance se règle sur chaque prefab.")]
        public SacGraines[] sacsGraines = new SacGraines[0];
        [Tooltip("Leurs prix au magasin d'alimentation, dans le même ordre (5 kg, 10 kg, 20 kg).")]
        public int[] prixSacsGraines = { 20, 30, 40 };

        public int PrixSac(SacGraines sac)
        {
            int rang = System.Array.IndexOf(sacsGraines, sac);
            return rang >= 0 && rang < prixSacsGraines.Length ? prixSacsGraines[rang] : 0;
        }

        [Tooltip("Les poulaillers vendus chez Reed (et à l'agence foncière des anciennes scènes) : petit, moyen, grand (2, 4 et 6 poules). Avec leur mangeoire, leur abreuvoir et leur coffre.")]
        public int[] prixPoulaillers = { 170, 340, 510 };
        public int PrixPoulailler(int rang) => rang >= 1 && rang <= prixPoulaillers.Length ? prixPoulaillers[rang - 1] : 0;
        [Tooltip("Les modèles (prefabs Prefabs/Poulailler/PoulaillerPetit, PoulaillerMoyen, PoulaillerGrand) des poulaillers vendus chez Reed, " +
                 "installés depuis le PC (Propriete.ModeleDePoulailler : quand la scène n'a pas de Propriete). Remplis tout seuls dans l'éditeur.")]
        public Poulailler[] modelesPoulailler;
        [Tooltip("Les modèles (prefabs Prefabs/Paturage/TerrainCloture1 à 4 : râtelier et abreuvoir dans la clôture) des pâturages vendus par le vendeur de pâturages, installés depuis le PC " +
                 "(Propriete.ModeleDeTerrain : quand la scène n'a pas de Propriete, comme la carte principale). Remplis tout seuls dans l'éditeur.")]
        public Paturage[] modelesTerrain;
        [Tooltip("La grange vendue chez Reed (2026-11-29, prix PROVISOIRE, pas validé) : livrée au stock du terrain du joueur, posée depuis son PC, vide.")]
        public int prixGrange = 800;
        [Tooltip("Le modèle de la grange vendue (prefab Prefabs/Ferme/GrangeCompacte, sinon Ferme/Grange ; outil « Grange compacte »). Rempli tout seul dans l'éditeur.")]
        public Grange modeleGrange;
        [Tooltip("Son image au PC et dans la boutique (facultatif).")]
        public Sprite imageGrange;
        [Tooltip("Le modèle des brouettes recréées au chargement d'une partie et achetées (prefab Prefabs/Objets/Brouette), quand la scène n'a " +
                 "pas de brouette à copier (la carte principale). Rempli tout seul dans l'éditeur.")]
        public Brouette modeleBrouette;
        [Tooltip("Le modèle des bonbonnes achetées et recréées au chargement (prefab Prefabs/Objets/Bonbonne), quand le joueur n'a pas de bonbonne " +
                 "cachée prête (le prefab Joueur n'en a pas : 2026-12-08, Benjamin : « je peux pas l'acheter, elle ne va pas dans mon inventaire »).")]
        public Bonbonne modeleBonbonne;
        [Tooltip("Le prefab des bêtes (Prefabs/Animaux/Bovin) : une bête achetée au marché attend dans le stock du terrain, et le PC la crée " +
                 "dans le pâturage choisi. Rempli tout seul dans l'éditeur.")]
        public Bovin modeleBovin;

        // ───── L'ÉLEVEUR DE CHEVAUX (2026-12-02, Docs/BoucleJouable.md : le cheval s'achète chez un éleveur, vit dans une écurie à acheter) ─────
        [Tooltip("L'écurie vendue par l'éleveur (prix FICTIF) : livrée au stock du terrain du joueur, posée depuis son PC ; ses box accueillent les chevaux achetés.")]
        public int prixEcurie = 4000;
        [Tooltip("Le modèle de l'écurie (prefab Prefabs/Chevaux/Ecurie, avec ses box). Rempli tout seul dans l'éditeur.")]
        public GameObject modeleEcurie;
        [Tooltip("La carrière vendue par l'éleveur (prix FICTIF) : livrée au stock, posée depuis le PC ; les séances de dressage s'y font (ou dans la carrière publique).")]
        public int prixCarriere = 2500;
        [Tooltip("Le modèle de la carrière (prefab Prefabs/Chevaux/Carriere). Rempli tout seul dans l'éditeur.")]
        public GameObject modeleCarriere;
        [Tooltip("Le modèle d'un cheval acheté (prefab Prefabs/Chevaux/Cheval). Rempli tout seul dans l'éditeur.")]
        public Cheval modeleCheval;
        [Tooltip("Les chevaux de l'éleveur, par race (prix FICTIFS) : déjà débourrés ; livrés dans un box libre de l'écurie du joueur.")]
        public ChevalEnVente[] chevauxEnVente =
        {
            new ChevalEnVente { race = RaceCheval.QuarterHorse, nom = "Quarter Horse", prix = 2500, description = "Vif et docile, le cheval du ranch." },
            new ChevalEnVente { race = RaceCheval.Paint, nom = "Paint Horse", prix = 2800, description = "Robe tachetée, calme et solide." },
            new ChevalEnVente { race = RaceCheval.Appaloosa, nom = "Appaloosa", prix = 3000, description = "Robuste et endurant, robe mouchetée." },
            new ChevalEnVente { race = RaceCheval.Mustang, nom = "Mustang", prix = 1500, description = "Rustique et courageux, un peu sauvage." },
            new ChevalEnVente { race = RaceCheval.Shire, nom = "Shire", prix = 3500, description = "Un géant de trait, très calme." },
        };
        // LA VENTE D'UN CHEVAL DRESSÉ (2026-12-02, Benjamin : « plusieurs acheteurs selon le profil » ; « le prix monte avec ses compétences
        // dressées et son état ») : AcheteurChevaux. Prix = (base + chaque compétence ACQUISE du profil de l'acheteur) × l'état. FICTIFS.
        [Tooltip("Ce qu'un acheteur paie pour un cheval sans aucune compétence de son profil ($).")]
        [Min(0)] public int prixBaseChevalVendu = 1500;
        [Tooltip("Ce qu'ajoute chaque compétence acquise (à 100 %) du profil de l'acheteur ($).")]
        [Min(0)] public int prixParCompetence = 2000;
        [Tooltip("L'état du cheval multiplie le prix : de ceci (négligé : sale, affamé, emmêlé) à cela (parfaitement tenu).")]
        public Vector2 facteurEtatCheval = new Vector2(0.5f, 1.15f);
        [Tooltip("L'acheteur ne voit que les chevaux à moins de tant de mètres de lui (le joueur les amène).")]
        [Min(5f)] public float rayonAcheteurChevaux = 30f;

        // ───── LA MAISON D'UN TERRAIN ACHETÉ AUX FOX (2026-12-02, Benjamin : « quand j'achète un terrain, aucun lit, ni PC, ni petite cabane ») ─────
        [Tooltip("La petite maison livrée avec un terrain acheté à l'agence des Fox (prefab Prefabs/Ferme/MaisonDepart : lit + PC). Remplie toute seule dans l'éditeur.")]
        public GameObject modeleMaisonTerrain;
        [Tooltip("Distance (m) voulue entre la maison et le bord du terrain côté pancarte (la route) : la place la plus plate et libre est " +
                 "cherchée autour, la pente comptant d'abord.")]
        [Min(4f)] public float reculMaisonTerrain = 10f;
        [Header("Socle sous les bâtiments posés sur une pente")]
        [Tooltip("La couleur du socle (béton) qui comble le côté bas d'un bâtiment posé sur une pente.")]
        public Color couleurSocle = new Color(0.55f, 0.53f, 0.5f);

        // ───── LA BOUCLE DES CLANS (2026-12-03, prototype dans la copie de la carte ; Docs/BoucleClans.md ; chiffres FICTIFS) ─────
        [System.Serializable]
        public class ReglePermis
        {
            public string nom = "Permis";
            [Tooltip("La renommée qu'il faut pour l'obtenir honnêtement, au guichet de la mairie.")]
            [Range(0f, 100f)] public float renommeeRequise = 20f;
            [Tooltip("Son prix officiel ($).")]
            [Min(0)] public int prix = 500;
            [Tooltip("Ce qu'il autorise (affiché au guichet).")]
            public string description = "";
        }
        [Header("Boucle des clans : les permis (mairie, shérif)")]
        [Tooltip("Dans l'ordre : élevage, commerce, grand terrain, vente en gros.")]
        public ReglePermis[] permis =
        {
            new ReglePermis { nom = "Permis d'élevage", renommeeRequise = 20f, prix = 500, description = "Plus de 10 bêtes sur tes terres." },
            new ReglePermis { nom = "Permis de commerce", renommeeRequise = 35f, prix = 2000, description = "Tenir un commerce en ville." },
            new ReglePermis { nom = "Permis de grand terrain", renommeeRequise = 50f, prix = 5000, description = "Posséder un terrain de plus d'un hectare." },
            new ReglePermis { nom = "Permis de vente en gros", renommeeRequise = 70f, prix = 10000, description = "Vendre aux entreprises et aux supermarchés." },
        };
        [Tooltip("Combien de bêtes on a le droit d'avoir sans permis d'élevage.")]
        [Min(0)] public int betesSansPermis = 10;
        [Tooltip("La surface (m²) au-delà de laquelle un terrain est « grand » (permis de grand terrain).")]
        [Min(100f)] public float surfaceGrandTerrain = 10000f;
        [Tooltip("Ce que coûte un permis « arrangé » chez le shérif, en part du prix officiel.")]
        [Range(0.1f, 1f)] public float partPrixCorruption = 0.5f;
        [Tooltip("Tant que ta faveur n'est pas réglée, les Hill prennent cette part de chaque bête vendue.")]
        [Range(0f, 0.5f)] public float partVentesHill = 0.1f;
        [Tooltip("Tant que ta faveur n'est pas réglée : la chance, chaque semaine, que ça se sache.")]
        [Range(0f, 1f)] public float risqueCorruptionParSemaine = 0.15f;
        [Tooltip("La renommée perdue quand la magouille se sait (et les permis arrangés sont retirés).")]
        [Min(0f)] public float perteRenommeeMagouille = 20f;
        [Tooltip("L'amende d'un contrôle du shérif : ce nombre × le prix de chaque permis qui manque.")]
        [Min(0f)] public float amendeFoisPrix = 2f;
        [Tooltip("Tous les combien de jours le shérif contrôle.")]
        [Min(1)] public int joursEntreControles = 2;
        [Header("Boucle des clans : ce que font les clans chaque jour")]
        [Tooltip("Les Fox réservent un terrain tous les tant de jours…")]
        [Min(1)] public int joursEntreReservationsFox = 4;
        [Tooltip("… et l'achètent tant de jours plus tard (si tu ne l'as pas acheté avant).")]
        [Min(1)] public int joursReservationFox = 7;
        [Tooltip("Un terrain des Fox se rachète à l'agence à ce facteur de son prix.")]
        [Min(1f)] public float facteurPrixTerrainFox = 1.5f;
        [Tooltip("Chance, chaque jour, que les Hill amènent leurs bêtes à l'abattoir (le boucher et l'abattoir paient moins ce jour-là).")]
        [Range(0f, 1f)] public float chanceLivraisonHill = 0.3f;
        [Tooltip("Le prix du boucher et de l'abattoir le jour où les Hill livrent.")]
        [Range(0.3f, 1f)] public float prixJourLivraisonHill = 0.75f;
        [Tooltip("Le prix du foin de Reed Feed change chaque semaine entre ces deux facteurs.")]
        public Vector2 facteurFoinReed = new Vector2(0.8f, 1.5f);

        [Header("Patrouilles des clans (carte principale)")]
        [Tooltip("Décoché : les Hill ne patrouillent plus en ville.")]
        public bool patrouillesActives = true;
        [Tooltip("Combien de voitures des Hill tournent en ville en même temps (4 hommes chacune, pris dans « Hommes Patrouille »).")]
        [Range(1, 4)] public int voituresHillEnVille = 2;
        // (2026-12-03, Benjamin : « quand je démarre la journée et que je vais vendre mes œufs, il n'y a personne en ville : il faut qu'ils
        // soient là plus tôt ») : dès 6 h (le réveil), jusqu'à 22 h ; remplace l'ancienne plage 8 h-19 h
        [Tooltip("Chaque jour, les Hill (voitures et à pied) sont en ville de cette heure à celle-ci (de, à) ; le soir, ils s'en vont.")]
        public Vector2 heuresHillEnVille = new Vector2(6f, 22f);
        [Tooltip("La chance qu'ils s'arrêtent devant un commerce où ils passent (devant celui qui rachète les œufs : toujours).")]
        [Range(0f, 1f)] public float chanceArretCommerce = 0.35f;
        [Tooltip("Combien de secondes ils restent devant le commerce (hors conversation et bagarre).")]
        [Min(3f)] public float secondesPatrouille = 20f;
        [Tooltip("Le joueur à pied avec des œufs plus près que ça (m) de l'un d'eux : le chef vient le voir.")]
        [Min(2f)] public float distancePatrouilleVoitOeufs = 9f;
        [Tooltip("En roulant : le joueur à pied avec des œufs, devant ou à côté de leur voiture, plus près que ça (m) : ils s'arrêtent et descendent.")]
        [Min(3f)] public float distanceVoitureVoitOeufs = 14f;
        [Tooltip("Après avoir donné des paniers (ou une bagarre), aucune voiture des Hill n'arrête le joueur pendant ce temps (secondes).")]
        [Min(0f)] public float secondesTranquilleApresPatrouille = 180f;
        [Tooltip("Leur vitesse sur la route (km/h).")]
        [Min(10f)] public float vitessePatrouilleKmh = 45f;
        // ───── LA POURSUITE (2026-12-03, Benjamin : « s'il refuse, le clan le suit : une course-poursuite ; il essaie de les fuir ; s'il est à X
        // mètres, c'est bon, il a réussi à fuir ») ; mesures : le joueur marche à 5 m/s, sprinte à 8 (sans endurance), un PNJ court à 5,2 ─────
        [Tooltip("Pendant la poursuite, les Hill courent à cette vitesse (m/s). Le joueur : 5 en marchant, 8 en sprint.")]
        // (même jour : 8,6 essayé puis retiré, Benjamin : « je parlais de la voiture, pas à pied ; jamais plus vite que le joueur, c'est un
        // mauvais game design ») : moins vite que son sprint
        [Min(1f)] public float vitessePoursuiteHill = 6.8f;
        [Tooltip("Le joueur leur échappe quand le plus proche est à plus de ça (m).")]
        [Min(5f)] public float distanceFuite = 25f;
        [Tooltip("… ou quand aucun ne le voit (un mur, un bâtiment entre eux) pendant ça (s).")]
        [Min(0.5f)] public float secondesHorsDeVueFuite = 3f;
        [Tooltip("Au bout de ça (s), ils abandonnent (le joueur a fui).")]
        [Min(5f)] public float dureeMaxPoursuite = 40f;
        [Tooltip("Ils l'attrapent à moins de ça (m) : la bagarre.")]
        [Min(0.5f)] public float distanceAttrape = 1.6f;
        [Tooltip("Après avoir fui, aucun Hill ne l'arrête pendant ça (s).")]
        [Min(0f)] public float secondesTranquilleApresFuite = 60f;
        // (même jour : « je ne me suis jamais fait poursuivre en voiture ») : il s'enfuit en voiture, ceux d'une voiture des Hill y courent
        // et le prennent en chasse
        // (2026-12-03, Benjamin : « s'il y a un PNJ près de ma portière et que je suis à l'arrêt ou roule très doucement, il peut me sortir de
        // la voiture »)
        [Tooltip("Le joueur au volant roulant moins vite que ça (m/s ; 2,5 ≈ 9 km/h), près d'eux : l'un d'eux va à sa portière et l'en sort.")]
        [Min(0f)] public float vitesseSortieVoiture = 2.5f;
        [Tooltip("Il lui faut ça (s) à la portière (ouverte) pour le sortir ; s'il repart avant, raté.")]
        [Min(0f)] public float secondesSortieVoiture = 1.5f;
        [Tooltip("La voiture des Hill qui le poursuit roule à ça (km/h).")]
        [Min(10f)] public float vitessePoursuiteVoitureKmh = 90f;
        // (même jour, « impossible de les semer, il est carrément sur mon véhicule » ; mesure : eux 23 m/s, lui 19,4 au plus, collés à 4-6 m
        // pendant 15 s) : même moteur que lui ; il les sème en ligne droite, ou en sortant de leur vue
        // (même jour, « réduis un peu plus la vitesse du clan » : 1 → 0,88 ; puis, « il y aura différents véhicules avec différentes
        // vitesses » : option A choisie, leur vitesse SUIT LE VÉHICULE DU JOUEUR, la difficulté reste la même quel qu'il soit)
        [Tooltip("En chasse, leur vitesse max = celle du véhicule que conduit le joueur × ça (0,88 : un peu moins vite que lui, quel que soit son véhicule).")]
        [Range(0.5f, 1.5f)] public float partVitesseJoueurChasse = 0.88f;
        [Tooltip("En voiture, il leur échappe s'il sort de leur vue (un bâtiment entre eux) pendant ça (s).")]
        [Min(0.5f)] public float secondesHorsDeVueVoiture = 3f;
        [Tooltip("En voiture, il leur échappe à plus de ça (m) de leur voiture.")]
        [Min(20f)] public float distanceFuiteVoiture = 70f;
        [Tooltip("En voiture, ils abandonnent au bout de ça (s).")]
        [Min(10f)] public float dureeMaxPoursuiteVoiture = 60f;
        [Tooltip("Les hommes des voitures des Hill, 4 par voiture dans l'ordre (le 1er de chaque groupe de 4 est son chef). Rempli tout seul dans l'éditeur (les hommes des Hill).")]
        public GameObject[] hommesPatrouille = new GameObject[0];
        [Tooltip("Leur voiture (un véhicule qui roule). Rempli tout seul dans l'éditeur (PickUp4x4).")]
        public GameObject voiturePatrouille;

        // ───── LES VENTES PAR PALIER DE RENOMMÉE (2026-12-08, Benjamin : « à chaque palier, on augmente le prix de vente, donc on se fait un
        // peu plus d'argent ; et on augmente les quantités demandées, une bonne progression pour chaque palier » ; « tu es passé de 18 œufs
        // à 42, c'est énorme » ; Docs/VentesParPalier.md) : le palier du JOUEUR (Renommee.PalierDe) règle le prix de TOUT ce qu'il vend
        // (commandes d'œufs et de bêtes, Reed Feed, boucher, abattoir, acheteurs, chevaux) et la taille des missions. Chiffres de départ. ─────
        [System.Serializable]
        public class PalierVente
        {
            [Tooltip("Son nom (le palier de renommée : Inconnu, Un nom, Quelqu'un, Une figure, Le boss).")]
            public string nom = "Palier";
            [Tooltip("Le prix de tout ce que le joueur vend est multiplié par ça (1 = le prix de base).")]
            [Min(0.1f)] public float prix = 1f;
            [Tooltip("Combien d'œufs demande une mission à 1, 2 et 3 étoiles, chez n'importe quel client.")]
            public int[] oeufsParEtoiles = { 6, 9, 12 };
            [Tooltip("PLUS UTILISÉ depuis le 2026-12-10 : le nombre de bêtes d'une mission vient du troupeau du joueur, pas du palier.")]
            [Min(0.1f)] public float betes = 1f;
        }
        [Header("Ventes par palier de renommée")]
        [Tooltip("Un rang par palier de renommée du joueur, dans l'ordre (Inconnu, Un nom, Quelqu'un, Une figure, Le boss).")]
        public PalierVente[] paliersDeVente =
        {
            new PalierVente { nom = "Inconnu", prix = 1f, oeufsParEtoiles = new[] { 6, 9, 12 }, betes = 1f },
            new PalierVente { nom = "Un nom", prix = 1.2f, oeufsParEtoiles = new[] { 9, 15, 21 }, betes = 1f },
            new PalierVente { nom = "Quelqu'un", prix = 1.4f, oeufsParEtoiles = new[] { 15, 24, 33 }, betes = 1.5f },
            new PalierVente { nom = "Une figure", prix = 1.65f, oeufsParEtoiles = new[] { 24, 36, 48 }, betes = 2f },
            new PalierVente { nom = "Le boss", prix = 1.95f, oeufsParEtoiles = new[] { 36, 54, 72 }, betes = 2.5f },
        };

        // Le rang du palier du joueur (sa renommée), ou celui d'une renommée donnée.
        public PalierVente PalierDeVente(float renommee)
        {
            if (paliersDeVente == null || paliersDeVente.Length == 0) return null;
            return paliersDeVente[Mathf.Clamp(Renommee.PalierDe(renommee), 0, paliersDeVente.Length - 1)];
        }
        public PalierVente PalierDeVenteDuJoueur => PalierDeVente(Renommee.ValeurDe(null));
        // Le rang d'un palier donné (0 Inconnu … 4 Le boss) : les missions de ce palier (PaliersMissions, 2026-12-08).
        public PalierVente PalierDeVenteNumero(int palier) =>
            paliersDeVente == null || paliersDeVente.Length == 0 ? null : paliersDeVente[Mathf.Clamp(palier, 0, paliersDeVente.Length - 1)];

        // Le prix d'une vente au palier du joueur (le prix de base × son multiplicateur), ou à un palier donné (une mission de ce palier).
        public float PrixAuPalier(float prixDeBase) => prixDeBase * (PalierDeVenteDuJoueur?.prix ?? 1f);
        public int PrixAuPalier(int prixDeBase) => Mathf.RoundToInt(prixDeBase * (PalierDeVenteDuJoueur?.prix ?? 1f));
        public float PrixAuPalier(float prixDeBase, int palier) => prixDeBase * (PalierDeVenteNumero(palier)?.prix ?? 1f);

        // Combien d'œufs demande une mission à N étoiles, d'un palier donné.
        public int OeufsDeMission(int etoiles, int palier)
        {
            var p = PalierDeVenteNumero(palier);
            if (p == null || p.oeufsParEtoiles == null || p.oeufsParEtoiles.Length == 0) return 6;
            return p.oeufsParEtoiles[Mathf.Clamp(etoiles - 1, 0, p.oeufsParEtoiles.Length - 1)];
        }

        // ───── LES COMMANDES D'ŒUFS (2026-12-03, Benjamin : « vendre, c'est chiant, il faut du jeu » ; validé : les commandes, la renommée,
        // 1 à 3 étoiles par client ; CommandesOeufs, Docs/Commandes.md) : chiffres FICTIFS, à régler en jeu ─────
        [System.Serializable]
        public class ClientOeufs
        {
            [Tooltip("Son nom (dans le téléphone et l'objectif).")]
            public string nom = "Client";
            [Tooltip("Où livrer : le nom (ou un morceau du nom) d'un objet de la carte (« BatimentDiner », « Motel »…) ; « @voisine » : la maison du quartier la plus proche du ranch ; « @quartier » : chaque autre maison du quartier résidentiel (une famille par maison).")]
            public string lieu = "";
            [Tooltip("Il ne commande qu'à partir de cette renommée (les gros clients viennent avec la renommée).")]
            [Range(0f, 100f)] public float renommeeRequise;
            [Tooltip("Son prix de base de l'œuf ($) : × « Prix Par Etoiles » de la mission, × le palier du joueur (« Paliers De Vente »), × la distance, × les Hill. (La quantité ne dépend plus du client : « Paliers De Vente », 2026-12-08.)")]
            [Min(0.5f)] public float prixOeufTroisEtoiles = 8f;
            [Tooltip("(2026-12-04) Il ne commande que si le joueur a CE permis (son nom dans « Permis Vente », acheté au bureau du comté) ET la renommée. Vide : aucun permis.")]
            public string permisRequis = "";
        }
        [Header("Commandes d'œufs")]
        [Tooltip("Les clients qui commandent des œufs (le prix de Reed Feed reste 5 $ l'œuf, sans commande).")]
        public ClientOeufs[] clientsOeufs =
        {
            // (2026-12-07, Benjamin : « plus d'étoiles = plus dur et mieux payé » : 6, 6, 12 → 6, 12, 18 ; sa 1★ et sa 2★ demandaient autant)
            new ClientOeufs { nom = "Mme Parker", lieu = "@voisine", renommeeRequise = 0f, prixOeufTroisEtoiles = 7f },
            new ClientOeufs { nom = "L'épicerie", lieu = "BatimentGeneralStore", renommeeRequise = 0f, prixOeufTroisEtoiles = 7.5f },
            new ClientOeufs { nom = "Le Stockman Diner", lieu = "BatimentDiner", renommeeRequise = 10f, prixOeufTroisEtoiles = 8.5f },
            new ClientOeufs { nom = "Le motel", lieu = "Motel", renommeeRequise = 25f, prixOeufTroisEtoiles = 9f, permisRequis = "Permis de vente alimentaire" },
            new ClientOeufs { nom = "Le fast-food", lieu = "FastFood", renommeeRequise = 25f, prixOeufTroisEtoiles = 9f, permisRequis = "Permis de vente alimentaire" },
            // (la coopérative : supprimée le 2026-12-09, Benjamin : « supprime-la » ; inventée, sans bâtiment dans sa carte)
            // (2026-12-04, Benjamin : « diversifie les endroits, ce sont les mêmes ; le quartier résidentiel… ») : chaque maison du quartier
            // (« @quartier ») et des commerces de la ville
            new ClientOeufs { nom = "Les habitants", lieu = "@quartier", renommeeRequise = 0f, prixOeufTroisEtoiles = 7f },
            new ClientOeufs { nom = "La boulangerie", lieu = "BAKERY", renommeeRequise = 0f, prixOeufTroisEtoiles = 7.5f },
            new ClientOeufs { nom = "Le café", lieu = "CAFE", renommeeRequise = 5f, prixOeufTroisEtoiles = 8f },
            new ClientOeufs { nom = "La supérette", lieu = "GROCERY", renommeeRequise = 10f, prixOeufTroisEtoiles = 7.5f },
            new ClientOeufs { nom = "La pizzeria", lieu = "PIZZA", renommeeRequise = 10f, prixOeufTroisEtoiles = 8f },
            new ClientOeufs { nom = "Le saloon", lieu = "SALOON", renommeeRequise = 10f, prixOeufTroisEtoiles = 8.5f },
            new ClientOeufs { nom = "Le Mint Bar", lieu = "MINT BAR", renommeeRequise = 15f, prixOeufTroisEtoiles = 8.5f },
            new ClientOeufs { nom = "Le Grand Hotel", lieu = "GRAND HOTEL", renommeeRequise = 25f, prixOeufTroisEtoiles = 9.5f, permisRequis = "Permis de vente alimentaire" },
        };
        // LES PERMIS DE VENTE (2026-12-04, Benjamin : « la renommée ne suffit pas pour débloquer les autres paliers : à un moment donné, le
        // joueur va devoir avoir le permis ET la bonne renommée » ; « au bureau du comté ») : vendus par l'employé du bureau du comté
        // (BureauDuComte), au prix officiel, seulement avec la renommée requise.
        [System.Serializable]
        public class PermisVente
        {
            [Tooltip("Son nom (au guichet ; c'est aussi ce qu'écrit « Permis Requis » d'un client).")]
            public string nom = "Permis";
            [Tooltip("Son prix ($).")]
            [Min(0)] public int prix = 500;
            [Tooltip("La renommée qu'il faut pour que le comté le délivre.")]
            [Range(0f, 100f)] public float renommeeRequise = 20f;
            [Tooltip("Ce qu'il permet (affiché au guichet).")]
            public string description = "";
        }
        [Header("Le bureau du comté (permis de vente)")]
        public PermisVente[] permisVente =
        {
            // (2026-12-09, Benjamin : « à chaque permis, on puisse débloquer la possibilité de vendre des bêtes » ; la licence de grossiste
            // supprimée, « elle sert à rien » ; sans permis, la vente directe reste ouverte)
            new PermisVente { nom = "Permis de vente alimentaire", prix = 800, renommeeRequise = 20f, description = "Recevoir des commandes de bêtes, et vendre tes œufs aux restaurants et aux hôtels." },
            // (2026-12-09, Benjamin : « on peut faire aussi le permis pour les chevaux » ; prix et renommée du tableau, onglet « Chevaux »)
            new PermisVente { nom = "Permis pour les chevaux", prix = 1500, renommeeRequise = 40f, description = "Recevoir des commandes de chevaux dressés." },
        };
        [Tooltip("Le bâtiment du bureau du comté : le nom (ou un morceau du nom) d'un objet de la carte ; l'employé se tient devant.")]
        public string lieuBureauComte = "SHERIFF";   // (2026-12-09, Benjamin : « je veux que tu l'ajoutes au bureau du shérif » ; avant : CITY HALL)
        [Tooltip("L'employé du bureau du comté (son menu : MenuBureauComte). Rempli tout seul dans l'éditeur.")]
        public GameObject employeBureauComte;
        [Tooltip("Les commandes arrivent de cette heure à celle-ci (de, à).")]
        public Vector2 heuresCommandes = new Vector2(7f, 18f);
        [Tooltip("Il y a toujours une offre de chaque niveau (1★, 2★, 3★) : quand celle d'un niveau part (acceptée, refusée, pas acceptée à temps), la suivante de ce niveau arrive au bout de tant d'heures du jeu (1 h du jeu = 37,5 s).")]
        [Min(0.25f)] public float heuresEntreCommandes = 1f;
        [Tooltip("Une offre pas acceptée en tant d'heures du jeu s'en va.")]
        [Min(0.25f)] public float heuresPourAccepter = 3f;
        // LES ÉTOILES CLASSENT LA MISSION (2026-12-04, Benjamin : « les missions 3 étoiles où il y a de l'argent++ sont faciles, parfois
        // proches » ; « les étoiles catégorisent les missions ») : ce qui paie, c'est ce qui rend dur (loin, peu de temps, beaucoup
        // d'œufs, les Hill). Chaque tableau : 1★, 2★, 3★. Chiffres fictifs, à régler.
        // (PLUS LU depuis le 2026-12-07, Benjamin : « les étoiles disent simplement la difficulté et la récompense » : tout client donne
        // tous les niveaux ; gardé pour ne pas perdre ses valeurs)
        [Tooltip("PLUS UTILISÉ (2026-12-07) : les étoiles ne dépendent plus de la distance ; chaque client peut donner 1★, 2★ ou 3★.")]
        public float[] distanceMinParEtoiles = { 0f, 250f, 500f };
        // (2026-12-04, Benjamin : « quand le joueur arrive à x renommée, il n'a que les missions niveau 2 et 3 »)
        [Tooltip("À partir de cette renommée, plus de missions 1★ : seulement des 2★ et des 3★ (l'offre 1★ qui attendait s'en va ; une 1★ déjà acceptée se livre). 101 : jamais.")]
        [Range(0f, 101f)] public float renommeeSans1Etoile = 40f;
        [Tooltip("Le temps pour livrer = ces heures (prendre les œufs, charger) + … (1 h du jeu = 37,5 s). 6 / 4 / 3 h (2026-12-10, Benjamin : « très très juste, il faut courir », puis « encore très serrés » ; avant 2 / 1,5 / 1).")]
        public float[] heuresPreparationParEtoiles = { 6f, 4f, 3f };
        [Tooltip("… + le trajet (un aller) × ça : large à 1★, serré à 3★.")]
        public float[] margeTrajetParEtoiles = { 4f, 2.5f, 1.6f };
        [Tooltip("Le trajet estimé : la distance à vol d'oiseau × ça (les routes font des détours).")]
        [Min(1f)] public float detourRoute = 1.4f;
        [Tooltip("Le trajet estimé : la vitesse moyenne du véhicule (km/h).")]
        [Min(5f)] public float vitesseTrajetKmh = 40f;
        [Tooltip("Le prix de l'œuf : × ça selon les étoiles de la mission.")]
        public float[] prixParEtoiles = { 0.75f, 1f, 1.35f };
        [Tooltip("Le prix de l'œuf : + cette part par kilomètre entre le ranch et le client (0,3 : +30 % à 1 km).")]
        [Min(0f)] public float bonusPrixParKm = 0.3f;
        [Tooltip("Le prix de l'œuf : + cette part quand la mission est gardée par les Hill.")]
        [Min(0f)] public float bonusPrixGardee = 0.25f;
        [Tooltip("La chance qu'une mission à 1★, 2★, 3★ soit GARDÉE par des Hill devant chez le client.")]
        public float[] chanceGardeeParEtoiles = { 0f, 0.25f, 0.6f };
        [Tooltip("PLUS UTILISÉ depuis le 2026-12-10 : la renommée vient des paquets de missions (Renommée > Missions Par Paquet).")]
        [Min(0f)] public float renommeeCommandeReussie = 3f;   // (2026-12-04, Benjamin : « on en gagne 3, et si on perd, c'est 2 »)
        [Tooltip("Renommée perdue pour une commande ratée (l'heure passée sans tout livrer).")]
        [Min(0f)] public float renommeeCommandeRatee = 2f;
        // (2026-12-03, Benjamin : « sur certaines commandes, des Hill qui attendent, qui nous gênent ; quelque chose pour les contourner ») :
        // l'entrée de derrière (trouvée toute seule, ou un objet « Livraison arrière » près du bâtiment) et ne pas se faire voir
        [Tooltip("Combien de Hill gardent une livraison (pris dans « Hommes Gardes »).")]
        [Range(1, 4)] public int gardesParCommande = 2;
        [Tooltip("Les Hill qui gardent les livraisons. Rempli tout seul dans l'éditeur (Hoyt, Lyle, Rhett, Zeke, Burl et Cash Hill).")]
        public GameObject[] hommesGardes = new GameObject[0];
        [Tooltip("Accroupi, il doit être à cette part de la distance habituelle pour qu'un Hill le repère (0,5 : deux fois plus près).")]
        [Range(0.1f, 1f)] public float partVueAccroupi = 0.5f;

        // ───── LES COMMANDES DE BÊTES (2026-12-07, Benjamin : des missions de vente de bêtes « comme les œufs », avec « plusieurs
        // acheteurs » ; validés : le parc d'engraissement (des jeunes bêtes, 6-10 mois : vente rapide, moins chère) et les autres ranchs
        // (des reproducteurs : la qualité compte, pas le poids), en plus du boucher et de l'abattoir ; « il faut que ce ne soit pas tout le
        // temps la même chose » : la variété vient de la DEMANDE (quelle bête, combien, quel âge, quelle qualité, quel délai) ;
        // CommandesBetes, Docs/CommandesBetes.md) : chiffres FICTIFS, à régler en jeu ─────
        public enum SexeDemande { Tous, Male, Femelle }

        [System.Serializable]
        public class DemandeBetes
        {
            [Tooltip("Le niveau de la mission (1 facile … 3 dure) : il y a toujours une offre de chaque niveau.")]
            [Range(1, 3)] public int etoiles = 1;
            [Tooltip("Le nom d'UNE bête demandée (« jeune vache », jamais un mot d'éleveur : 2026-12-10, Benjamin « mets des noms explicites »), dans le téléphone et l'objectif.")]
            public string nomUne = "bête";
            [Tooltip("Le nom de PLUSIEURS (« jeunes vaches »).")]
            public string nomPlusieurs = "bêtes";
            [Tooltip("PLUS UTILISÉ depuis le 2026-12-10 : le nombre de bêtes vient du troupeau du joueur (Part Troupeau Par Etoiles).")]
            public Vector2Int quantite = new Vector2Int(1, 1);
            public SexeDemande sexe = SexeDemande.Tous;
            [Tooltip("L'âge en mois (de, à ; 1 mois = « Secondes Par Mois »). 0 à 1000 : tout âge.")]
            public Vector2 ageMois = new Vector2(0f, 1000f);
            [Tooltip("La santé minimum (0 : toute santé).")]
            [Range(0f, 100f)] public float santeMin;
            [Tooltip("Le poids minimum (kg ; 0 : tout poids).")]
            [Min(0f)] public float poidsMin;
            [Tooltip("La qualité d'élevage minimum (0-100 ; « Qualité Élevage Bon » 70, « Excellent » 90 ; 0 : toute qualité).")]
            [Range(0f, 100f)] public float qualiteMin;
            [Tooltip("Ce qu'il paie par bête ($), avant le bonus de distance.")]
            [Min(0)] public int prixParBete = 1000;
        }

        [System.Serializable]
        public class ClientBetes
        {
            [Tooltip("Son nom (téléphone, objectif).")]
            public string nom = "Client";
            [Tooltip("Où livrer : « @abattoir » / « @boucher » (l'enclos de vente de l'acheteur) ; sinon le nom d'un lieu de la carte (un repère RepereCarte, " +
                     "sinon le nom ou un morceau du nom d'un objet) : un enclos de livraison y est posé en jeu, au bord de la route la plus proche " +
                     "(ou à un objet « Livraison des bêtes » posé à la main à moins de 150 m).")]
            public string lieu = "";
            [Tooltip("Il ne commande qu'à partir de cette renommée.")]
            [Range(0f, 100f)] public float renommeeRequise;
            [Tooltip("Il ne commande que si le joueur a CE permis (vide : aucun).")]
            public string permisRequis = "";
            [Tooltip("Ce qu'il peut demander : chaque demande a son niveau (1★ à 3★).")]
            public DemandeBetes[] demandes = new DemandeBetes[0];
            [Tooltip("Le PNJ qui achète à son enclos de livraison (un ranch : son éleveur, composant EleveurAcheteur), posé en jeu à côté de " +
                     "l'enclos. Vide pour le boucher et l'abattoir (ils sont déjà dans la ville). Sans acheteur : pas d'offre de ce client.")]
            public GameObject eleveur;
        }

        // Les éleveurs des ranchs clients (2026-12-07) : le prefab de chacun (créé par Editor/Pnj/EleveursAcheteurs.cs), par nom de client.
        public static readonly (string client, string prefab)[] PrefabsEleveurs =
        {
            ("Le ranch du fleuve", "Assets/Ranch/Prefabs/NPC/PnjEleveurFleuve.prefab"),
            ("Le ranch des Reed", "Assets/Ranch/Prefabs/NPC/PnjEleveurReed.prefab"),
            ("Le parc d'engraissement", "Assets/Ranch/Prefabs/NPC/PnjParcEngraissement.prefab"),   // son gérant (2026-12-07)
        };

        [Header("Commandes de bêtes")]
        [Tooltip("Les clients qui commandent des bêtes (en plus de la vente directe au boucher et à l'abattoir).")]
        // (2026-12-10, Benjamin : « ce n'est pas clair sur la bête qu'on veut vendre ») le nom dit seulement la bête (vache adulte, jeune
        // vache, taureau adulte, veau, vache ou taureau) ; les chiffres (âge, santé, poids, qualité) sont écrits à part, mot et chiffre.
        public ClientBetes[] clientsBetes =
        {
            new ClientBetes
            {
                nom = "L'abattoir", lieu = "@abattoir", permisRequis = "Permis de vente alimentaire", demandes = new[]
                {
                    new DemandeBetes { etoiles = 1, nomUne = "vache ou taureau", nomPlusieurs = "vaches ou taureaux", quantite = new Vector2Int(1, 2), ageMois = new Vector2(4f, 1000f), poidsMin = 350f, prixParBete = 650 },
                    new DemandeBetes { etoiles = 2, nomUne = "vache ou taureau", nomPlusieurs = "vaches ou taureaux", quantite = new Vector2Int(2, 3), ageMois = new Vector2(4f, 1000f), poidsMin = 450f, prixParBete = 750 },
                    // (2026-12-07, Benjamin : « oui, ajoute-les » : chaque client donne chaque niveau)
                    new DemandeBetes { etoiles = 3, nomUne = "vache ou taureau", nomPlusieurs = "vaches ou taureaux", quantite = new Vector2Int(4, 4), ageMois = new Vector2(4f, 1000f), poidsMin = 500f, prixParBete = 800 },
                },
            },
            new ClientBetes
            {
                nom = "La boucherie Miller", lieu = "@boucher", renommeeRequise = 40f, permisRequis = "Permis de vente alimentaire", demandes = new[]
                {
                    new DemandeBetes { etoiles = 2, nomUne = "vache ou taureau", nomPlusieurs = "vaches ou taureaux", quantite = new Vector2Int(1, 1), ageMois = new Vector2(18f, 24f), santeMin = 80f, poidsMin = 500f, qualiteMin = 70f, prixParBete = 1500 },
                    new DemandeBetes { etoiles = 3, nomUne = "vache ou taureau", nomPlusieurs = "vaches ou taureaux", quantite = new Vector2Int(2, 2), ageMois = new Vector2(20f, 22f), santeMin = 90f, poidsMin = 560f, qualiteMin = 90f, prixParBete = 2100 },
                },
            },
            new ClientBetes
            {
                nom = "Le parc d'engraissement", lieu = "Parc d'engraissement", permisRequis = "Permis de vente alimentaire", demandes = new[]
                {
                    new DemandeBetes { etoiles = 1, nomUne = "veau", nomPlusieurs = "veaux", quantite = new Vector2Int(2, 2), ageMois = new Vector2(6f, 10f), prixParBete = 600 },
                    new DemandeBetes { etoiles = 2, nomUne = "veau", nomPlusieurs = "veaux", quantite = new Vector2Int(3, 4), ageMois = new Vector2(6f, 10f), santeMin = 60f, prixParBete = 650 },
                    new DemandeBetes { etoiles = 3, nomUne = "veau", nomPlusieurs = "veaux", quantite = new Vector2Int(5, 6), ageMois = new Vector2(6f, 10f), santeMin = 80f, prixParBete = 750 },
                },
            },
            new ClientBetes
            {
                nom = "Le ranch du fleuve", lieu = "Ranch du fleuve", renommeeRequise = 20f, permisRequis = "Permis de vente alimentaire", demandes = new[]
                {
                    new DemandeBetes { etoiles = 1, nomUne = "vache adulte", nomPlusieurs = "vaches adultes", quantite = new Vector2Int(1, 1), sexe = SexeDemande.Femelle, ageMois = new Vector2(24f, 1000f), prixParBete = 1300 },
                    new DemandeBetes { etoiles = 2, nomUne = "jeune vache", nomPlusieurs = "jeunes vaches", quantite = new Vector2Int(2, 2), sexe = SexeDemande.Femelle, ageMois = new Vector2(12f, 24f), qualiteMin = 50f, prixParBete = 1700 },
                    // (2026-12-07 : 3 200 → 4 000 $ ; la 3★ payait moins que la 2★, 2 génisses à 1 700 $ = 3 400 $)
                    new DemandeBetes { etoiles = 3, nomUne = "taureau adulte", nomPlusieurs = "taureaux adultes", quantite = new Vector2Int(1, 1), sexe = SexeDemande.Male, ageMois = new Vector2(24f, 1000f), santeMin = 80f, qualiteMin = 70f, prixParBete = 4000 },
                },
            },
            new ClientBetes
            {
                nom = "Le ranch des Reed", lieu = "Clan des Reed", permisRequis = "Permis de vente alimentaire", demandes = new[]
                {
                    new DemandeBetes { etoiles = 1, nomUne = "vache", nomPlusieurs = "vaches", quantite = new Vector2Int(1, 1), sexe = SexeDemande.Femelle, ageMois = new Vector2(12f, 1000f), prixParBete = 1100 },
                    new DemandeBetes { etoiles = 2, nomUne = "taureau", nomPlusieurs = "taureaux", quantite = new Vector2Int(1, 1), sexe = SexeDemande.Male, ageMois = new Vector2(18f, 1000f), prixParBete = 2200 },
                    new DemandeBetes { etoiles = 3, nomUne = "jeune vache", nomPlusieurs = "jeunes vaches", quantite = new Vector2Int(2, 2), sexe = SexeDemande.Femelle, ageMois = new Vector2(12f, 24f), qualiteMin = 60f, prixParBete = 1900 },
                },
            },
            // (2026-12-07, Benjamin : « les Hill ne m'achètent jamais les bêtes, ce sont mes rivaux ») : pas de client Hill.
        };
        [Tooltip("L'enclos de livraison posé en jeu chez un client qui n'a pas d'acheteur (les ranchs, le parc d'engraissement). Rempli tout seul dans l'éditeur (Commerces/EnclosVente).")]
        public GameObject enclosLivraisonBetes;
        [Tooltip("Commandes de bêtes : le temps pour livrer = ces heures (trier, charger le van) + …")]
        public float[] heuresPreparationBetesParEtoiles = { 10f, 8f, 6f };
        [Tooltip("… + le trajet (un aller) × ça (une bête par place du van : plusieurs allers pour un gros lot).")]
        public float[] margeTrajetBetesParEtoiles = { 6f, 4f, 3f };
        [Tooltip("Commandes de bêtes : une offre pas acceptée en tant d'heures du jeu s'en va.")]
        [Min(0.25f)] public float heuresPourAccepterBetes = 4f;
        [Tooltip("Commandes de bêtes : la suivante d'un niveau arrive au bout de tant d'heures du jeu.")]
        [Min(0.25f)] public float heuresEntreCommandesBetes = 2f;
        [Tooltip("Le prix d'une bête : + cette part par kilomètre entre le ranch et le client.")]
        [Min(0f)] public float bonusPrixParKmBetes = 0.15f;
        // (2026-12-10, Benjamin : « les missions s'adaptent à ce que le joueur a » ; « un pâturage avec 2 bêtes → entre 2 ou 3 bêtes ») :
        // le nombre de bêtes d'une mission vient de SON TROUPEAU (CommandesBetes.QuantitePourTroupeau), plus du palier ni du client.
        [Tooltip("La part de son troupeau qu'une mission 1★, 2★, 3★ demande (environ un tiers, deux tiers, tout). Au moins 1 bête.")]
        public float[] partTroupeauParEtoiles = { 1f / 3f, 2f / 3f, 1f };
        [Tooltip("Un peu plus, au plus (part de cette quantité), par niveau : la 3★ demande tout le troupeau ou un peu plus, pour pousser à grandir.")]
        public float[] enPlusTroupeauParEtoiles = { 0f, 0f, 0.1f };
        [Tooltip("PLUS UTILISÉ depuis le 2026-12-10 : la renommée vient des paquets de missions (Renommée > Missions Par Paquet).")]
        [Min(0f)] public float renommeeCommandeBetesReussie = 4f;
        [Tooltip("Renommée perdue pour une commande de bêtes ratée.")]
        [Min(0f)] public float renommeeCommandeBetesRatee = 2f;

        // ───── LES COMMANDES DE CHEVAUX (2026-12-09, Benjamin : « plus ça monte, plus c'est précis » ; Docs/Education.md « Missions de
        // chevaux » ; chiffres du tableau Google, onglet « Chevaux ») : CommandesChevaux. 1★ : un cheval avec au moins une compétence,
        // n'importe laquelle ; 2★ : + une précision (sa race, ou une compétence de la spécialité du client) ; 3★ : sa race + toute la
        // spécialité du client (ses 3 compétences) + en pleine forme. Une mission paie toujours plus que l'achat et que la vente directe. ─────
        [System.Serializable]
        public class ClientChevaux
        {
            [Tooltip("Son nom (téléphone, objectif).")]
            public string nom = "Client";
            [Tooltip("Où livrer : « @competition » / « @particulier » (l'acheteur de chevaux de ce profil, posé dans la carte) ; sinon le NOM " +
                     "d'un client des bêtes (« Le ranch du fleuve ») : son éleveur, à l'enclos de livraison de son ranch, achète le cheval.")]
            public string lieu = "";
            [Tooltip("Sa spécialité : les compétences qu'il demande à 2★ et 3★ (compétition : saut, arrêt glissé, sprint ; particulier : " +
                     "désensibilisation, tenir la corde, diriger le troupeau).")]
            public AcheteurChevaux.Profil specialite = AcheteurChevaux.Profil.Particulier;
            [Tooltip("Il ne commande qu'à partir de cette renommée.")]
            [Range(0f, 100f)] public float renommeeRequise;
            [Tooltip("Il ne commande que si le joueur a CE permis (vide : aucun).")]
            public string permisRequis = "Permis pour les chevaux";
        }

        [Header("Commandes de chevaux")]
        [Tooltip("Les clients qui commandent des chevaux (en plus de la vente directe aux acheteurs de chevaux, toujours ouverte).")]
        public ClientChevaux[] clientsChevaux =
        {
            // (2026-12-09, Benjamin : « je garde les ranchs voisins ; le centre équestre à côté de l'école ; et l'acheteur de compète. Pour
            // l'instant. » ; le centre équestre n'existe pas encore dans la carte : il viendra avec lui)
            new ClientChevaux { nom = "Le ranch du fleuve", lieu = "Le ranch du fleuve", specialite = AcheteurChevaux.Profil.Particulier },
            new ClientChevaux { nom = "Le ranch des Reed", lieu = "Le ranch des Reed", specialite = AcheteurChevaux.Profil.Particulier },
            new ClientChevaux { nom = "L'acheteur de compétition", lieu = "@competition", specialite = AcheteurChevaux.Profil.Competition },
        };
        [Tooltip("Le prix d'une mission = la valeur du cheval demandé (le plus haut de son prix chez l'éleveur et de sa vente directe en " +
                 "parfait état) × ça, à 1★, 2★, 3★ (tableau Google, onglet « Chevaux »), × le palier de la mission.")]
        public float[] bonusChevauxParEtoiles = { 1.15f, 1.25f, 1.4f };
        [Tooltip("Le temps pour livrer une fois acceptée (jours du jeu), à 1★, 2★, 3★ (le temps de dresser).")]
        public float[] joursChevauxParEtoiles = { 1f, 3f, 7f };
        [Tooltip("3★ : « en pleine forme » = son état (jauges et pelage brossé, comme chez l'acheteur) au moins à ça (0-1).")]
        [Range(0f, 1f)] public float etatPleineFormeCheval = 0.9f;
        [Tooltip("Commandes de chevaux : une offre pas acceptée en tant d'heures du jeu s'en va.")]
        [Min(0.25f)] public float heuresPourAccepterChevaux = 6f;
        [Tooltip("Commandes de chevaux : la suivante d'un niveau arrive au bout de tant d'heures du jeu.")]
        [Min(0.25f)] public float heuresEntreCommandesChevaux = 3f;
        [Tooltip("PLUS UTILISÉ depuis le 2026-12-10 : la renommée vient des paquets de missions (Renommée > Missions Par Paquet).")]
        [Min(0f)] public float renommeeCommandeChevauxReussie = 4f;
        [Tooltip("Renommée perdue pour une commande de cheval ratée.")]
        [Min(0f)] public float renommeeCommandeChevauxRatee = 2f;
        // (2026-12-03, Benjamin : « la ville est vide ; des petits groupes, pas tous au même endroit ») : 4 groupes, chacun son quartier
        // (même jour : « je vois encore très peu de gens du clan des Hill » ; journal : 4 groupes de 2 sur 240 × 120 m) : 6 groupes de 3
        [Tooltip("Combien de petits groupes de Hill MARCHENT en ville en même temps (pris dans « Hommes A Pied ») ; chacun a son quartier.")]
        [Range(0, 8)] public int nombreGroupesHillAPied = 6;
        [Tooltip("Combien d'hommes par groupe à pied.")]
        [Range(1, 4)] public int hommesParGroupeAPied = 3;
        [Tooltip("Les hommes des Hill à pied, par groupes dans l'ordre (le 1er de chaque groupe est le chef). Rempli tout seul dans l'éditeur (18 Hill : Cody, Wyatt, Travis… Emmett Hill).")]
        public GameObject[] hommesAPied = new GameObject[0];
        [Tooltip("La ville des groupes à pied : les commerces à moins de ça (m) de celui qui rachète les œufs.")]
        [Min(30f)] public float rayonVilleAPied = 140f;
        [Tooltip("Le quartier d'un groupe à pied : il marche à moins de ça (m) de son point de départ.")]
        [Min(15f)] public float rayonQuartierAPied = 55f;
        [Tooltip("Le groupe à pied du quartier de Reed Feed TIENT la boutique ce temps-là (s) à chaque passage de sa ronde, puis repart pour un tour.")]
        [Min(5f)] public float secondesGardeHill = 45f;

#if UNITY_EDITOR
        // Les modèles des poulaillers, remplis une fois depuis leurs prefabs (2026-11-18 : vendus chez Reed dans la carte principale).
        // Aussi (2026-11-29) les modèles des pâturages et le foin vendu chez Reed.
        public void RemplirModelesPoulailler()
        {
            if (!prefabVehiculeJoueur)
            {
                prefabVehiculeJoueur = UnityEditor.AssetDatabase.LoadAssetAtPath<Vehicule>("Assets/Ranch/Prefabs/Vehicules/PickUp4x4.prefab");
                if (prefabVehiculeJoueur) UnityEditor.EditorUtility.SetDirty(this);
            }
            // (2026-12-03) la patrouille des Hill : leur voiture et quatre de leurs hommes (le chef du racket en premier)
            if (!voiturePatrouille)
            {
                voiturePatrouille = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Vehicules/PickUp4x4.prefab");
                if (voiturePatrouille) UnityEditor.EditorUtility.SetDirty(this);
            }
            // (même jour : plusieurs voitures ; les 4 du début, jamais changés, reçoivent les 3 autres hommes des Hill)
            string[] clesHill = { "CarlVance", "WesTurner", "RoyMercer", "DaleHill", "BuckHill", "RustyHill", "EarlHill" };
            bool premiersSeulement = hommesPatrouille != null && hommesPatrouille.Length == 4;
            for (int i = 0; premiersSeulement && i < 4; i++)
                if (!hommesPatrouille[i] || hommesPatrouille[i].name != $"PnjEssai_{clesHill[i]}") premiersSeulement = false;
            if (hommesPatrouille == null || hommesPatrouille.Length == 0 || premiersSeulement)
            {
                var hommes = new System.Collections.Generic.List<GameObject>();
                foreach (var cle in clesHill)
                {
                    var p = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Ranch/Prefabs/NPC/PnjEssai_{cle}.prefab");
                    if (p) hommes.Add(p);
                }
                if (hommes.Count > 0)
                {
                    hommesPatrouille = hommes.ToArray();
                    UnityEditor.EditorUtility.SetDirty(this);
                }
            }
            // (2026-12-03) les Hill à pied (créés par l'éditeur : HommesDesHillAPied)
            // (même jour : 18 hommes pour 6 groupes de 3 ; une liste qui n'a QUE les premiers de cette liste, dans l'ordre, jamais changés,
            // reçoit les suivants qui existent)
            string[] clesAPied = { "CodyHill", "WyattHill", "TravisHill", "ClayHill", "JedHill", "LukeHill", "BooneHill", "ColtHill", "AmosHill", "EliHill", "SilasHill", "OtisHill", "VirgilHill", "FloydHill", "RoscoeHill", "AbelHill", "JasperHill", "EmmettHill" };
            bool debutDeLaListe = hommesAPied != null && hommesAPied.Length > 0 && hommesAPied.Length < clesAPied.Length;
            for (int i = 0; debutDeLaListe && i < hommesAPied.Length; i++)
                if (!hommesAPied[i] || hommesAPied[i].name != $"PnjEssai_{clesAPied[i]}") debutDeLaListe = false;
            int existants = 0;
            foreach (var cle in clesAPied) if (UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Ranch/Prefabs/NPC/PnjEssai_{cle}.prefab")) existants++;
            if (hommesAPied == null || hommesAPied.Length == 0 || (debutDeLaListe && existants > hommesAPied.Length))
            {
                var aPied = new System.Collections.Generic.List<GameObject>();
                foreach (var cle in clesAPied)
                {
                    var p = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Ranch/Prefabs/NPC/PnjEssai_{cle}.prefab");
                    if (p) aPied.Add(p);
                }
                if (aPied.Count > 0)
                {
                    hommesAPied = aPied.ToArray();
                    UnityEditor.EditorUtility.SetDirty(this);
                }
            }
            // (2026-12-03) les gardes des livraisons (créés par l'éditeur : HommesDesHillAPied)
            if (hommesGardes == null || hommesGardes.Length == 0)
            {
                var gardes = new System.Collections.Generic.List<GameObject>();
                foreach (var cle in new[] { "HoytHill", "LyleHill", "RhettHill", "ZekeHill", "BurlHill", "CashHill" })
                {
                    var p = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Ranch/Prefabs/NPC/PnjEssai_{cle}.prefab");
                    if (p) gardes.Add(p);
                }
                if (gardes.Count > 0)
                {
                    hommesGardes = gardes.ToArray();
                    UnityEditor.EditorUtility.SetDirty(this);
                }
            }
            // (2026-12-04) l'employé du bureau du comté (créé par l'éditeur : EmployeComte)
            if (!employeBureauComte)
            {
                employeBureauComte = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/NPC/PnjEmployeComte.prefab");
                if (employeBureauComte) UnityEditor.EditorUtility.SetDirty(this);
            }
            // (2026-12-07) l'enclos de livraison des commandes de bêtes (CommandesBetes)
            if (!enclosLivraisonBetes)
            {
                enclosLivraisonBetes = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Commerces/EnclosVente.prefab");
                if (enclosLivraisonBetes) UnityEditor.EditorUtility.SetDirty(this);
            }
            // (2026-12-07) l'éleveur de chaque ranch client (s'il manque)
            if (clientsBetes != null)
                foreach (var c in clientsBetes)
                {
                    if (c == null || c.eleveur) continue;
                    foreach (var (client, prefab) in PrefabsEleveurs)
                        if (c.nom == client)
                        {
                            c.eleveur = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
                            if (c.eleveur) UnityEditor.EditorUtility.SetDirty(this);
                        }
                }
            if (!modeleBovin)
            {
                modeleBovin = UnityEditor.AssetDatabase.LoadAssetAtPath<Bovin>("Assets/Ranch/Prefabs/Animaux/Bovin.prefab");
                if (modeleBovin) UnityEditor.EditorUtility.SetDirty(this);
            }
            if (!modeleGrange)
            {
                // (2026-12-04) la Grange est sur l'enfant « Stock » du prefab, pas sur sa racine : LoadAssetAtPath<Grange> ne la trouvait pas
                // (2026-12-04) la grange compacte d'abord (outil « Grange compacte »), sinon la grande
                var prefabGrange = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Ferme/GrangeCompacte.prefab");
                if (!prefabGrange) prefabGrange = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Ferme/Grange.prefab");
                modeleGrange = prefabGrange ? prefabGrange.GetComponentInChildren<Grange>(true) : null;
                if (modeleGrange) UnityEditor.EditorUtility.SetDirty(this);
            }
            // (2026-12-04, Benjamin : « ma brouette n'est pas enregistrée » : sauvée, mais rien pour la recréer sur la carte principale)
            if (!modeleBrouette)
            {
                modeleBrouette = UnityEditor.AssetDatabase.LoadAssetAtPath<Brouette>("Assets/Ranch/Prefabs/Objets/Brouette.prefab");
                if (modeleBrouette) UnityEditor.EditorUtility.SetDirty(this);
            }
            if (!modeleEcurie)
            {
                modeleEcurie = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Chevaux/Ecurie.prefab");
                if (modeleEcurie) UnityEditor.EditorUtility.SetDirty(this);
            }
            if (!modeleCarriere)
            {
                modeleCarriere = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Chevaux/Carriere.prefab");
                if (modeleCarriere) UnityEditor.EditorUtility.SetDirty(this);
            }
            if (!modeleMaisonTerrain)
            {
                modeleMaisonTerrain = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Ferme/MaisonDepart.prefab");
                if (modeleMaisonTerrain) UnityEditor.EditorUtility.SetDirty(this);
            }
            if (!modeleCheval)
            {
                modeleCheval = UnityEditor.AssetDatabase.LoadAssetAtPath<Cheval>("Assets/Ranch/Prefabs/Chevaux/Cheval.prefab");
                if (modeleCheval) UnityEditor.EditorUtility.SetDirty(this);
            }
            if (!foinVendu)
            {
                foinVendu = UnityEditor.AssetDatabase.LoadAssetAtPath<Nourriture>("Assets/Ranch/Nourritures/FoinMoyen.asset");
                if (foinVendu) UnityEditor.EditorUtility.SetDirty(this);
            }
            if (!foinQualiteVendu)
            {
                foinQualiteVendu = UnityEditor.AssetDatabase.LoadAssetAtPath<Nourriture>("Assets/Ranch/Nourritures/FoinEleve.asset");
                if (foinQualiteVendu) UnityEditor.EditorUtility.SetDirty(this);
            }
            // (audit 2026-12-02) les modèles des objets tenus achetés : sans eux, hors de l'éditeur, un achat dépendait d'un exemplaire posé
            // dans la scène
            if (modelesObjetsTenus == null || modelesObjetsTenus.Length == 0 || !System.Array.TrueForAll(modelesObjetsTenus, m => m))
            {
                var objetsTenus = new System.Collections.Generic.List<ObjetTenu>();
                foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Ranch/Prefabs/Objets" }))
                {
                    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<ObjetTenu>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                    if (!prefab) continue;
                    var t = prefab.Type;
                    if ((t == TypeObjet.Selle || t == TypeObjet.TuyauArrosage || t == TypeObjet.Brosse || t == TypeObjet.Licol || t == TypeObjet.Longe || t == TypeObjet.Fourche)
                        && !objetsTenus.Exists(x => x.Type == t)) objetsTenus.Add(prefab);
                }
                if (objetsTenus.Count > 0)
                {
                    modelesObjetsTenus = objetsTenus.ToArray();
                    UnityEditor.EditorUtility.SetDirty(this);
                }
            }
            if (modelesTerrain == null || modelesTerrain.Length < 4 || !System.Array.TrueForAll(modelesTerrain, m => m))
            {
                var terrains = new Paturage[4];
                bool tous = true;
                for (int i = 0; i < terrains.Length; i++)
                {
                    terrains[i] = UnityEditor.AssetDatabase.LoadAssetAtPath<Paturage>($"Assets/Ranch/Prefabs/Paturage/TerrainCloture{i + 1}.prefab");
                    if (!terrains[i]) tous = false;
                }
                if (tous)
                {
                    modelesTerrain = terrains;
                    UnityEditor.EditorUtility.SetDirty(this);
                }
            }
            if (modelesPoulailler != null && modelesPoulailler.Length == 3 && System.Array.TrueForAll(modelesPoulailler, m => m)) return;
            string[] noms = { "PoulaillerPetit", "PoulaillerMoyen", "PoulaillerGrand" };
            var trouves = new Poulailler[noms.Length];
            for (int i = 0; i < noms.Length; i++)
            {
                trouves[i] = UnityEditor.AssetDatabase.LoadAssetAtPath<Poulailler>($"Assets/Ranch/Prefabs/Poulailler/{noms[i]}.prefab");
                if (!trouves[i]) return;   // (un prefab manque, ou la base des assets n'est pas prête : réessayé plus tard)
            }
            modelesPoulailler = trouves;
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif

        [Tooltip("Les coffres vendus au magasin de matériel (Prefabs/Stockage/CoffrePetit, Coffre, CoffreGrand) : petit, moyen, grand. " +
                 "Le joueur les pose où il veut dans sa propriété (autour d'un poulailler, par exemple) et peut les déplacer depuis le PC. " +
                 "Leur nombre de cases et leur prix se règlent sur chaque prefab.")]
        public Coffre[] coffresAchetes = new Coffre[0];
        [Tooltip("Leurs images (magasin, inventaire), dans le même ordre.")]
        public Sprite[] imagesCoffres = new Sprite[0];

        // 0 : petit, 1 : moyen (le coffre d'origine), 2 : grand ; -1 : ce n'est pas un coffre.
        public static int RangCoffre(TypeObjet type) => type switch
        {
            TypeObjet.CoffrePetit => 0,
            TypeObjet.Coffre => 1,
            TypeObjet.CoffreGrand => 2,
            _ => -1,
        };
        public Coffre CoffreDeRang(int rang) => rang >= 0 && rang < coffresAchetes.Length ? coffresAchetes[rang] : null;
        public Sprite ImageCoffre(int rang) => rang >= 0 && rang < imagesCoffres.Length ? imagesCoffres[rang] : null;
        // Le prix est sur le prefab de chaque coffre (champ « Prix » de son composant Coffre).
        public int PrixCoffre(int rang) { var coffre = CoffreDeRang(rang); return coffre ? coffre.Prix : 0; }

        [Tooltip("Prix auquel le magasin d'alimentation rachète un œuf.")]
        [Min(0)] public int prixOeuf = 5;

        [Tooltip("Les abreuvoirs de poulailler vendus au magasin de matériel, du plus petit au plus grand (prefabs " +
                 "Prefabs/Poulailler/AbreuvoirPoule…) : simple, moyen, grand. Leur stock d'eau se règle sur chaque prefab.")]
        public Abreuvoir[] abreuvoirsPoules = new Abreuvoir[0];
        [Tooltip("Leurs images (magasin, inventaire), dans le même ordre.")]
        public Sprite[] imagesAbreuvoirsPoules = new Sprite[0];
        [Tooltip("Leurs prix, dans le même ordre.")]
        public int[] prixAbreuvoirsPoules = { 150, 600, 800 };
        [Tooltip("L'image d'une poule dans une case (le coffre d'un véhicule : la poule y prend une case, 2026-12-08).")]
        public Sprite imagePoule;

        // 0 : simple, 1 : moyen, 2 : grand ; -1 : ce n'est pas un abreuvoir de poulailler.
        public static int RangAbreuvoirPoule(TypeObjet type) => type switch
        {
            TypeObjet.AbreuvoirPouleSimple => 0,
            TypeObjet.AbreuvoirPouleMoyen => 1,
            TypeObjet.AbreuvoirPouleGrand => 2,
            _ => -1,
        };
        public Abreuvoir AbreuvoirPoule(int rang) => rang >= 0 && rang < abreuvoirsPoules.Length ? abreuvoirsPoules[rang] : null;
        public Sprite ImageAbreuvoirPoule(int rang) => rang >= 0 && rang < imagesAbreuvoirsPoules.Length ? imagesAbreuvoirsPoules[rang] : null;
        public int PrixAbreuvoirPoule(int rang) => rang >= 0 && rang < prixAbreuvoirsPoules.Length ? prixAbreuvoirsPoules[rang] : 0;

        [Tooltip("Les mangeoires de poulailler vendues au magasin de matériel, de la plus petite à la plus grande (prefabs " +
                 "Prefabs/Poulailler/Mangeoire…) : simple, moyenne, grande. Leur stock de graines se règle sur chaque prefab.")]
        public Mangeoire[] mangeoires = new Mangeoire[0];
        [Tooltip("Leurs images (magasin, inventaire), dans le même ordre.")]
        public Sprite[] imagesMangeoires = new Sprite[0];
        [Tooltip("Leurs prix, dans le même ordre.")]
        public int[] prixMangeoires = { 150, 600, 800 };

        // 0 : simple, 1 : moyenne, 2 : grande ; -1 : ce n'est pas une mangeoire.
        public static int RangMangeoire(TypeObjet type) => type switch
        {
            TypeObjet.MangeoireSimple => 0,
            TypeObjet.MangeoireMoyenne => 1,
            TypeObjet.MangeoireGrande => 2,
            _ => -1,
        };
        public Mangeoire MangeoireDeRang(int rang) => rang >= 0 && rang < mangeoires.Length ? mangeoires[rang] : null;
        public Sprite ImageMangeoire(int rang) => rang >= 0 && rang < imagesMangeoires.Length ? imagesMangeoires[rang] : null;
        public int PrixMangeoire(int rang) => rang >= 0 && rang < prixMangeoires.Length ? prixMangeoires[rang] : 0;

        // Le prefab du sac de ce type (null s'il n'y en a pas).
        public SacGraines SacDeType(TypeObjet type) => System.Array.Find(sacsGraines, s => s && s.Type == type);

        [Section("Employés")]
        [Tooltip("Salaire d'un employé par jour, payé chaque jour au PC (bouton « Payer » ; l'embauche ne coûte rien). Pas payé, il ne travaille pas. " +
                 "25 $ (2026-12-08, Benjamin : « hyper cher au début, on perd beaucoup de sous » ; avant 50) : au début (+30 %, 33 $) une mission 1★ " +
                 "de 36 $ paie sa journée. Tableau Google « equilibrage_ranch », onglet Salariés.")]
        [Min(0)] public int salaireEmploye = 25;
        [Header("Loyauté des employés (2026-11-18, première version à essayer)")]
        [Tooltip("Loyauté de départ de tout employé embauché à son prix, avant les bonus ci-dessous (une offre plus basse la baisse encore).")]
        [Range(0f, 100f)] public float loyauteDepartBase = 40f;
        [Tooltip("Bonus de loyauté de départ selon son caractère : trait Loyauté 100 = tout le bonus, 0 = rien.")]
        [Range(0f, 100f)] public float loyauteDepartCaractere = 20f;
        [Tooltip("Bonus de loyauté de départ selon la Renommée du joueur : Renommée 100 = tout le bonus, 0 = rien.")]
        [Range(0f, 100f)] public float loyauteDepartRenommee = 10f;
        [Tooltip("La loyauté de départ ne dépasse jamais cette valeur : « Loyal » se gagne ensuite.")]
        [Range(0f, 100f)] public float loyauteDepartMax = 60f;
        [Tooltip("À partir de cette loyauté, elle est VERROUILLÉE : elle ne descend plus jamais (elle peut encore monter).")]
        [Range(0f, 100f)] public float seuilVerrouLoyaute = 80f;        // (2026-11-22, Benjamin : une journée payée ne rapporte plus de loyauté ; à 50 ou moins il peut râler et ne pas travailler même payé ;
        // à 25 ou moins il peut décider de démissionner ; une prime tous les 2 jours au plus. Les anciens seuils fixes, grève < 25 et
        // démission < 10, sont remplacés par ces chances tirées chaque matin.)
        // (2026-12-03, Benjamin : « ce n'est pas du tout agréable » : embauché à 50, un salarié bien payé râlait par hasard) : SOUS ce seuil
        // seulement, plus « ou moins ».
        [Tooltip("SOUS cette loyauté (pas à 50 pile), chaque matin, il peut RÂLER : il ne travaille pas de la journée, même payé. Remonté à ce seuil (une prime), il reprend.")]
        [Range(0f, 100f)] public float seuilRaleLoyaute = 50f;
        [Tooltip("Chance de râler un matin, juste sous ce seuil (50) : plus la loyauté baisse, plus elle monte vers la chance à 0.")]
        [Range(0f, 1f)] public float chanceRaleAuSeuil = 0.15f;
        [Tooltip("Chance de râler un matin, à une loyauté de 0.")]
        [Range(0f, 1f)] public float chanceRaleAZero = 0.75f;
        [Tooltip("À cette loyauté ou moins, chaque matin, il peut décider de DÉMISSIONNER.")]
        [Range(0f, 100f)] public float seuilDemissionPossible = 25f;
        [Tooltip("Chance de démissionner un matin, à ce seuil (25) : plus la loyauté baisse, plus elle monte vers la chance à 0.")]
        [Range(0f, 1f)] public float chanceDemissionAuSeuil = 0.1f;
        [Tooltip("Chance de démissionner un matin, à une loyauté de 0.")]
        [Range(0f, 1f)] public float chanceDemissionAZero = 0.5f;
        [Tooltip("Montant d'une prime donnée à un employé (choix du dialogue « Donner une prime »).")]
        [Min(0)] public int primeEmploye = 20;
        [Tooltip("Loyauté gagnée par une prime.")]
        [Min(0f)] public float gainLoyautePrime = 5f;
        [Tooltip("Une prime au plus tous les … jours, par employé (2 : s'il en a reçu une le jour 3, la suivante le jour 5).")]
        [Min(1)] public int joursEntrePrimes = 2;

        // ───── Le salaire demandé à l'embauche, selon la RENOMMÉE du joueur (2026-11-23, Benjamin : le « statut social » de la négociation,
        // c'est la Renommée, 0 à 100, toute la ville ; pas le respect d'un clan) : trois paliers ; puis la négociation du dialogue : accepté
        // si la baisse ne dépasse pas la marge du palier, sinon il refuse et on ne peut plus le lui demander de la journée. ─────
        [Tooltip("Sous cette Renommée (0 à 100), le joueur paie PLUS cher (palier bas).")]
        [UnityEngine.Serialization.FormerlySerializedAs("statutPalierBas")]
        [Range(0f, 100f)] public float renommeePalierBas = 30f;
        [Tooltip("À partir de cette Renommée, le joueur paie MOINS cher (palier haut). Entre les deux : le salaire des réglages.")]
        [UnityEngine.Serialization.FormerlySerializedAs("statutPalierHaut")]
        [Range(0f, 100f)] public float renommeePalierHaut = 70f;
        [Tooltip("Palier bas : le salaire demandé est majoré de… (0,3 = +30 %). 0 (2026-12-10, Benjamin : « enlève le +30 % du début » ; avant 0,3).")]
        [Range(0f, 2f)] public float majorationStatutBas = 0f;
        [Tooltip("Palier haut : le salaire demandé est réduit de… (0,2 = −20 %).")]
        [Range(0f, 0.9f)] public float remiseStatutHaut = 0.2f;
        // La négociation (2026-11-23, Benjamin : « il n'y a aucune négo vu qu'à chaque fois il dit non » → une CHANCE d'accepter, et s'il
        // accepte une baisse, sa loyauté de départ baisse) : par palier de Renommée (bas / milieu / haut), pour « −10 % » et « −25 % ».
        // La chance est multipliée par (0,8 + 0,4 × trait Loyauté / 100) : un PNJ loyal de caractère se laisse plus facilement négocier.
        [Tooltip("Renommée basse : chance qu'il accepte −10 % / −25 %.")]
        public Vector2 chanceNegociationBas = new Vector2(0.5f, 0.15f);
        [Tooltip("Renommée moyenne : chance qu'il accepte −10 % / −25 %.")]
        public Vector2 chanceNegociationMoyen = new Vector2(0.8f, 0.45f);
        [Tooltip("Renommée haute : chance qu'il accepte −10 % / −25 %.")]
        public Vector2 chanceNegociationHaut = new Vector2(0.95f, 0.75f);
        [Tooltip("Renommée basse : loyauté de départ perdue s'il accepte −10 % / −25 %.")]
        public Vector2 perteLoyauteNegociationBas = new Vector2(15f, 30f);
        [Tooltip("Renommée moyenne : loyauté de départ perdue s'il accepte −10 % / −25 %.")]
        public Vector2 perteLoyauteNegociationMoyen = new Vector2(8f, 20f);
        [Tooltip("Renommée haute : loyauté de départ perdue s'il accepte −10 % / −25 %.")]
        public Vector2 perteLoyauteNegociationHaut = new Vector2(3f, 8f);
        [Tooltip("Après un refus, on ne peut plus lui demander de travailler pendant … jour(s) (1 : pas avant demain).")]
        [Min(1)] public int joursApresRefusEmbauche = 1;
        [Header("Le vol de bêtes par les Hill (2026-11-25, en essai)")]
        [Tooltip("Moins de bêtes que ça : aucun vol.")]
        [Min(1)] public int betesMinVol = 4;
        [Tooltip("Ils prennent une bête sur … (4 : 1 bête de 4 à 7, 2 de 8 à 11…).")]
        [Min(1)] public int uneBeteSur = 4;
        [Tooltip("Jamais plus de … bêtes en un vol.")]
        [Min(1)] public int betesMaxVol = 3;
        [Tooltip("(2026-12-18) Une bête volée qui porte ta marque est revendue dans l'enclos d'un acheteur : elle y reste tant de jours (puis elle est abattue ou revendue). Sans marque, elle est perdue.")]
        [Min(1)] public int joursBeteVoleeEnVente = 2;
        [Tooltip("Renommée à partir de laquelle on ne vient plus le voler.")]
        [Range(0f, 100f)] public float renommeeSansVol = 40f;
        [Tooltip("Ce qu'ils demandent, par bête voulue, pour repartir sans rien (provisoire).")]
        [Min(0)] public int prixParBeteVoulue = 300;
        [Header("Le vol de bêtes sur la carte (VolsDesHill ; 2026-11-25)")]
        [Tooltip("Le pick-up, la remorque et les deux hommes (créé tout seul par l'éditeur : OutilVolCarte).")]
        public GameObject prefabVolDesHill;
        [Tooltip("Renommée sous laquelle le risque est fort (au-dessus : faible, jusqu'à « Renommee Sans Vol »).")]
        [Range(0f, 100f)] public float renommeeRisqueFort = 20f;
        [Tooltip("Chance par jour qu'ils viennent, risque fort.")]
        [Range(0f, 1f)] public float chanceVolFort = 0.35f;
        [Tooltip("Chance par jour qu'ils viennent, risque faible.")]
        [Range(0f, 1f)] public float chanceVolFaible = 0.12f;
        [Tooltip("Jours au moins entre deux vols.")]
        [Min(1)] public int joursEntreVols = 4;
        // (2026-11-25, Benjamin : « en journée, sinon le joueur dort à chaque fois avant 20 h », « aléatoire dans toute la journée jusqu'à 23 h »)
        [Tooltip("Ils viennent à une heure au hasard entre ces deux-là.")]
        public Vector2 heuresVolBetes = new Vector2(6f, 23f);
        [Tooltip("Un employé sur place à moins de … m du pâturage peut prévenir le joueur (message).")]
        [Min(0f)] public float distanceEmployePrevient = 120f;
        [Tooltip("Le joueur à moins de … m de la clôture du pâturage est « aux alentours » : personne ne le prévient, il est là.")]
        [Min(0f)] public float distanceJoueurAuxAlentours = 40f;
        [Tooltip("À partir de cette loyauté, il prévient toujours ; en dessous, sa loyauté est sa chance (45 : 45 %).")]
        [Range(0f, 100f)] public float loyautePrevientToujours = 60f;
        public int BetesVolees(int troupeau) => troupeau < betesMinVol ? 0 : Mathf.Clamp(troupeau / uneBeteSur, 1, betesMaxVol);
        [Tooltip("Heure à laquelle les employés commencent leur journée.")]
        [Range(0f, 24f)] public float heureDebutTravail = 7f;
        [Tooltip("Heure à laquelle ils rentrent chez eux.")]
        [Range(0f, 24f)] public float heureFinTravail = 21f;
        [Tooltip("Vitesse de marche d'un employé (m/s).")]
        [Min(0.1f)] public float vitesseEmploye = 2.5f;
        [Tooltip("Soigneur : nombre de stocks (abreuvoirs, râteliers, mangeoires) qu'il peut remplir au plus.")]
        [Min(1)] public int stocksMaxSoigneur = 4;
        [Tooltip("Ramasseur : nombre de poulaillers dont il peut s'occuper au plus.")]
        [Min(1)] public int poulaillersMaxRamasseur = 2;
        [Tooltip("Nombre de tâches qu'un employé peut avoir au plus (1 à 4). Une tâche = une zone + jusqu'à 2 choses à remplir + les œufs en " +
                 "plus (2026-11-27). 2026-11-21 : remplace les rôles Soigneur / Ramasseur dans le jeu (le simulateur garde les deux réglages ci-dessus).")]
        [Min(1)] public int tachesMaxEmploye = 2;
        [Tooltip("PC, tâches des salariés : un petit objet (mangeoire, coffre…) se choisit même si la souris passe à côté, jusqu'à cette " +
                 "distance au sol (m) de son bord (2026-11-27 : « ça marche mal quand on clique sur un élément »).")]
        [Range(0f, 3f)] public float margeClicPC = 0.8f;
        [Tooltip("Abreuveur : il remplit un abreuvoir dès qu'il est en dessous de cette part de sa contenance (0,6 = 60 %).")]
        [Range(0f, 1f)] public float seuilAbreuvoirEmploye = 0.6f;
        [Tooltip("Soigneur : il remplit un râtelier dès qu'il est en dessous de cette part de sa contenance (0,5 = 50 %).")]
        [Range(0f, 1f)] public float seuilRatelierEmploye = 0.5f;
        [Tooltip("Soigneur : il remplit une mangeoire de poulailler dès qu'elle est en dessous de cette part de sa contenance.")]
        [Range(0f, 1f)] public float seuilMangeoireEmploye = 0.4f;
        [Tooltip("Soigneur : graines versées par seconde dans une mangeoire (kg/s).")]
        [Min(0.1f)] public float grainesParSecondeEmploye = 2f;
        [Tooltip("Ramasseur : secondes pour dégager et ramasser un œuf.")]
        [Min(0.1f)] public float secondesParOeufEmploye = 1.2f;

        [Section("Carte du téléphone")]
        // LA CARTE ILLUSTRÉE (2026-12-02, maquette validée : CarteIllustree) : dessinée une fois par « Ranch > Carte > Dessiner la carte
        // illustrée (carte ouverte) », reliée ici ; vide : l'appli Carte prend la carte de l'agence, sinon la dessine en jeu.
        [Tooltip("La carte illustrée de toute la vallée (dessinée par l'outil « Dessiner la carte illustrée »).")]
        public Texture2D carteIllustree;
        [Tooltip("La zone (m) que couvre la carte illustrée : x, z du coin sud-ouest, largeur, profondeur (posée par l'outil).")]
        public Rect zoneCarteIllustree;

        [Section("Moteur des clans")]
        // LE MOTEUR DES CLANS (2026-12-01, validé : « respect + taille » ; MoteurClans) : chaque jour, chaque clan tire au sort s'il
        // t'attaque. Chances PROPOSÉES.
        [Tooltip("La chance qu'un clan t'attaque un jour donné, selon ce qu'il pense de toi (ton allié : jamais).")]
        [Range(0f, 1f)] public float attaqueEnnemi = 0.35f, attaqueMalVu = 0.22f, attaqueInconnu = 0.12f, attaqueApprecie = 0.04f;
        [Tooltip("Ta TAILLE (0 à 1) : ton troupeau et tes terrains, comparés à ces nombres (au-delà : le maximum).")]
        [Min(1)] public int tailleTroupeauRef = 30, tailleTerrainsRef = 4;
        [Tooltip("Petit, la chance est multipliée par ceci ; plus tu grossis, plus elle monte jusqu'à ×1.")]
        [Range(0f, 1f)] public float chanceQuandPetit = 0.3f;
        [Tooltip("Ta renommée les fait hésiter : à 100 de renommée, la chance perd cette part (0,6 : −60 %).")]
        [Range(0f, 1f)] public float dissuasionRenommee = 0.6f;
        [Tooltip("Les Hill tes alliés te protègent : la chance des autres clans est multipliée par ceci.")]
        [Range(0f, 1f)] public float protectionHill = 0.5f;
        [Tooltip("Jamais deux attaques du même clan à moins de tant de jours.")]
        [Min(0)] public int joursEntreAttaquesClan = 2;
        [Section("Achat de foin (marchand)")]
        [Tooltip("Prix d'un stock de foin chez le marchand.")]
        public int prixStockFoin = 10;
        [Tooltip("Quantité d'un stock acheté (200 = une benne pleine).")]
        public float foinParAchat = 200f;
        [Tooltip("Le foin vendu chez Reed Feed & Supply (carte principale), livré dans la grange du terrain du joueur. Rempli tout seul (foin moyen).")]
        public Nourriture foinVendu;
        [Tooltip("Prix d'un stock de foin de qualité chez Reed (même quantité que l'autre) : les bêtes grossissent 1,5 fois plus vite, il se garde 50 min.")]
        [Min(0)] public int prixStockFoinQualite = 30;
        [Tooltip("Le foin de qualité vendu chez Reed, à côté de l'autre (vide : rempli tout seul).")]
        public Nourriture foinQualiteVendu;
        [Tooltip("La fourche, chez Reed Feed (2026-12-22, Benjamin : « des prix accessibles »).")]
        [Min(0)] public int prixFourche = 15;

        [Section("Véhicules (conduite)")]
        [Tooltip("Vitesse max (m/s).")]
        public float vitesseCamionnette = 12f;
        [Tooltip("Vitesse de braquage (degrés par seconde).")]
        public float vitesseRotationCamionnette = 70f;

        [Section("Vente des bêtes (boucher) — les prix au kilo sont sur les prefabs Vache et Taureau")]
        [Tooltip("Paliers du boucher, du moins exigeant au plus exigeant : il paie selon le plus haut palier atteint et " +
                 "refuse une bête qui n'en atteint aucun.")]
        public Boucher.Palier[] paliersBoucher =
        {
            new Boucher.Palier("Supérieur", 80f, 500f, new Vector2(18f, 24f), NiveauElevage.Bon, 1f),
            new Boucher.Palier("Excellent", 90f, 560f, new Vector2(20f, 22f), NiveauElevage.Excellent, 1.2f),
        };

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
        [Tooltip("Herbe de la carte (les brins du terrain, hors pâturages) : jours de jeu pour qu'une touffe broutée repousse entièrement. " +
                 "Elle revient peu à peu (clairsemée, puis dense) ; à moitié repoussée, elle nourrit moitié moins. La nuit sautée en dormant ne compte pas.")]
        [Min(0.01f)] public float joursRepousseHerbeCarte = 1f;
        public float MinutesRepousseHerbeCarte => joursRepousseHerbeCarte * minutesParJour;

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

        public float NoteNourriture(Nourriture n) =>
            n.qualite == QualiteNourriture.Faible ? noteNourritureFaible
            : n.qualite == QualiteNourriture.Elevee ? noteNourritureElevee : noteNourritureMoyenne;
        // Herbe que chaque bête use par minute, qu'elle ait faim ou non.
        public float ConsommationHerbeParBeteParMinute => herbeMax / (Mathf.Max(0.01f, minutesEpuisementHerbe) * betesReference);
        public float RepousseHerbeParMinute => herbeMax / Mathf.Max(0.01f, minutesRepousseHerbe);
    }
}
