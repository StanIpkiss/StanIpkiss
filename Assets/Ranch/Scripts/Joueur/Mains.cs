using UnityEngine;
using UnityEngine.Serialization;

namespace Ranch
{
    // Ce que le joueur a dans les mains : un récipient d'eau (seau, bonbonne : il peut le poser ou le
    // ranger) ou la brouette qu'il pousse, la bête menée, la pancarte, le tuyau de la citerne. Une seule
    // chose à la fois ; récipients et brouette se rangent dans l'inventaire (InventaireJoueur).
    public class Mains : MonoBehaviour
    {
        [Obligatoire] [SerializeField] ReglagesRanch reglages;
        [Obligatoire] [SerializeField] Joueur joueur;
        [Obligatoire] [SerializeField] Transform cameraJoueur;
        [Tooltip("Le seau de départ (un récipient tenu en main, s'il y en a un, passe avant lui).")]
        [FormerlySerializedAs("seau")]
        [Obligatoire] [SerializeField] Seau seauDeDepart;
        [Obligatoire] [SerializeField] InventaireJoueur inventaire;

        public Joueur Joueur => joueur;
        public InventaireJoueur Inventaire => inventaire;
        public Transform CameraJoueur => cameraJoueur;

        // Où s'accrochent les objets tenus : un point sous la caméra, à zéro en temps normal ; le corps (CorpsJoueur) le rapproche de l'épaule
        // quand la main ne peut pas atteindre l'objet là où son script le place (accroupi, objet loin devant). Créé au premier besoin.
        public Transform PointDeTenue
        {
            get
            {
                if (pointDeTenue || !cameraJoueur) return pointDeTenue ? pointDeTenue : cameraJoueur;
                pointDeTenue = new GameObject("Tenue des objets").transform;
                pointDeTenue.SetParent(cameraJoueur, false);
                return pointDeTenue;
            }
        }
        Transform pointDeTenue;
        // Le récipient en main (seau ou bonbonne) ; sinon le seau de départ, où qu'il soit (EnMain faux).
        public Recipient Recipient => inventaire && inventaire.EnMain is Recipient enMain ? enMain : seauDeDepart;

        // La brouette poussée (null sinon).
        public Brouette Brouette { get; set; }

        // La bête menée au licol (null sinon).
        public Bovin BeteMenee { get; set; }

        // La poule tenue dans les bras (null sinon) : [G] la pose (dans un poulailler, elle y vit).
        public Poule PouleTenue { get; set; }

        // La pancarte d'un pâturage, tenue en main pour la lire (null sinon).
        public Pancarte Pancarte { get; set; }

        // Le véhicule conduit (null sinon).
        public Vehicule Vehicule { get; set; }

        // Le cheval monté (null sinon) : il ne marche pas, il mène son cheval ; [E] le fait descendre.
        public Cheval Monture { get; set; }

        // La chaise où le joueur est assis (null sinon) : il ne marche pas, [E] le relève.
        public ChaiseABascule Siege { get; set; }

        // Le tuyau de la voiture citerne, tenu en main (null sinon).
        public TuyauCiterne Tuyau { get; set; }

        // Vrai du début d'un mini-jeu jusqu'au retour de la caméra.
        public bool MiniJeuEnCours { get; set; }

        // Commandes du mini-jeu en cours (null sinon).
        public string Consigne { get; set; }

        // Pendant un geste : pas d'autre interaction ni de déplacement.
        public bool Occupe => MiniJeuEnCours || (Recipient && Recipient.Occupe);

        void Awake()
        {
            // Sans seau de départ ni inventaire, rien de ce qu'on tient ne marche : le dire tout de suite.
            if (!seauDeDepart) Debug.LogError("Ranch : Mains n'a pas de seau de départ (champ « Seau De Depart » vide). " +
                                              "Menu « Ranch > Mettre à jour les prefabs et les scènes ».", this);
            if (!inventaire) Debug.LogError("Ranch : Mains n'a pas d'inventaire (champ « Inventaire » vide).", this);
        }

        // Un menu de PNJ (magasin) est ouvert : la barre d'inventaire reste visible.
        public bool MenuOuvert { get; set; }

        // Comment se libérer les mains (pour les messages) : ranger l'objet (touche de sa case) ou le poser.
        public string LibererRecipient =>
            $"Range {Recipient.Nom} [{inventaire.Touche(Recipient)}] ou {(Recipient.Feminin ? "pose-la" : "pose-le")} [{reglages.toucheLacherSeau}]";
        public string LibererBrouette => $"Range la brouette [{inventaire.Touche(Brouette)}] ou lâche-la [{reglages.toucheLacherSeau}]";
    }
}
