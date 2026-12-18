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

        // Les bêtes qui suivent le joueur (2026-12-17, Benjamin : plusieurs à la fois ; avant, une seule). BeteMenee : la première (null : aucune).
        readonly System.Collections.Generic.List<Bovin> menees = new System.Collections.Generic.List<Bovin>();
        public System.Collections.Generic.List<Bovin> BetesMenees
        {
            get
            {
                for (int i = menees.Count - 1; i >= 0; i--) if (!menees[i]) menees.RemoveAt(i);   // (vendue, détruite)
                return menees;
            }
        }
        public Bovin BeteMenee => BetesMenees.Count > 0 ? menees[0] : null;
        public void AjouterMenee(Bovin bete)
        {
            if (!bete || menees.Contains(bete)) return;
            if (BetesMenees.Count == 0) trace.Clear();   // (une nouvelle file : pas le vieux chemin d'avant)
            menees.Add(bete);
        }
        public void RetirerMenee(Bovin bete) => menees.Remove(bete);

        // (2026-12-18, Benjamin : « elle me suit hyper mal, elle prend pas en compte la navigation ; quand je recule, elle va tout droit ») :
        // la TRACE du joueur, un point tous les 40 cm (le plus récent à la fin) ; les bêtes qui le suivent marchent dessus, en file
        // (Bovin.SuivreLaTrace). Il revient sur ses pas ou boucle : la partie refaite est coupée (la trace ne revient jamais sur elle-même).
        readonly System.Collections.Generic.List<Vector3> trace = new System.Collections.Generic.List<Vector3>();
        int imageTrace = -1;
        const float PasTrace = 0.4f, CoupeTrace = 0.9f;
        const int MaxTrace = 150;

        public System.Collections.Generic.List<Vector3> Trace
        {
            get
            {
                if (imageTrace == Time.frameCount || !joueur) return trace;
                imageTrace = Time.frameCount;
                Vector3 p = joueur.transform.position;
                p.y = 0f;
                if (trace.Count > 0 && (trace[trace.Count - 1] - p).sqrMagnitude < PasTrace * PasTrace) return trace;
                // revenu près d'un vieux point (plus de 8 pas en arrière) : tout ce qui suit est coupé
                for (int k = 0; k < trace.Count - 8; k++)
                    if ((trace[k] - p).sqrMagnitude < CoupeTrace * CoupeTrace)
                    {
                        trace.RemoveRange(k + 1, trace.Count - k - 1);
                        break;
                    }
                trace.Add(p);
                if (trace.Count > MaxTrace) trace.RemoveRange(0, trace.Count - MaxTrace);
                return trace;
            }
        }

        // La poule tenue dans les bras (null sinon) : [G] la pose (dans un poulailler, elle y vit).
        public Poule PouleTenue { get; set; }

        // L'objet porté à deux mains (un carton, un meuble : ObjetTransportable ; hors inventaire), null sinon.
        public ObjetTransportable Porte { get; set; }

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

        // Pourquoi on ne peut pas (pour les refus) : ce qui occupe les mains, sans dire quelle touche (règle « aucun texte d'aide », audit 2026-11-17).
        public string LibererRecipient => $"Les mains sont prises par {Recipient.Nom}";
        public string LibererBrouette => "Les mains sont prises par la brouette";
    }
}
