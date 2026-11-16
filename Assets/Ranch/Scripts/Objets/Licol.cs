using UnityEngine;

namespace Ranch
{
    // Le licol : un objet qu'on prend ([E]) et qu'on tient en main. En main, « Mettre le licol » dans la colonne des actions du cheval lance son mini-jeu (MiniJeuLicol) :
    // la base est enfilée sur le nez, la têtière pend ouverte, et le joueur branche à la souris ses deux mousquetons sur les anneaux des joues. Fini, le licol est
    // porté par le cheval (EquipementCheval, la pièce `pieceSurLeCheval`) et quitte l'inventaire. [G] le laisse par terre. Non sauvegardé. Docs/Elevage.md.
    public class Licol : ObjetTenu, IObjetAMousqueton
    {
        public override TypeObjet Type => TypeObjet.Licol;
        public override string Nom => "le licol";

        [Header("Sur le cheval")]
        [Tooltip("La pièce que porte le cheval une fois le licol mis (prefab Prefabs/Chevaux/Equipements/Licol_Simple, même squelette que le cheval).")]
        [SerializeField] GameObject pieceSurLeCheval;

        [Header("Mini-jeu : brancher les deux mousquetons")]
        [Tooltip("Distance (m) de la caméra à la tête, sur le côté.")]
        [SerializeField, Range(0.4f, 3f)] float distanceCamera = 1.1f;
        [Tooltip("Rayon (pixels à 1080 de haut) autour d'un mousqueton où un clic le saisit.")]
        [SerializeField, Range(10f, 150f)] float rayonSaisie = 55f;
        [Tooltip("Distance (m) du mousqueton à l'anneau de joue où il se clipse en le lâchant.")]
        [SerializeField, Range(0.01f, 0.3f)] float rayonClip = 0.07f;
        [Tooltip("Largeur (m) de la têtière ouverte, dessinée pendant le mini-jeu.")]
        [SerializeField, Range(0.005f, 0.08f)] float largeurSangle = 0.025f;
        [Tooltip("De combien (m) la têtière ouverte passe à l'extérieur de la tête (plus : elle s'en écarte ; moins : elle y rentre).")]
        [SerializeField, Range(0f, 0.3f)] float ecartTete = 0.07f;
        [Tooltip("Distance (m) minimale entre la peau et la têtière ouverte ou le bout tenu : ils ne rentrent jamais dans la tête.")]
        [SerializeField, Range(0.002f, 0.05f)] float margeTete = 0.012f;
        [Tooltip("De combien (m) la têtière ouverte part derrière les oreilles (sa nuque, en arrière de leur base).")]
        [SerializeField, Range(0f, 0.15f)] float reculNuque = 0.08f;
        [Tooltip("Longueur (m) du bout de têtière qui pend sous l'anneau, avant d'être branché.")]
        [SerializeField, Range(0.05f, 0.6f)] float pendant = 0.18f;
        [Tooltip("Secondes pour que la caméra passe d'un côté de la tête à l'autre.")]
        [SerializeField, Range(0.1f, 3f)] float dureeChangementCote = 0.8f;
        [SerializeField, Range(0f, 1f)] float volumeClip = 0.8f;

        public GameObject PieceSurLeCheval => pieceSurLeCheval;
        public float DistanceCamera => distanceCamera;
        public float RayonSaisie => rayonSaisie;
        public float RayonClip => rayonClip;
        public float LargeurSangle => largeurSangle;
        public float EcartTete => ecartTete;
        public float MargeTete => margeTete;
        public float ReculNuque => reculNuque;
        public float Pendant => pendant;
        public float DureeChangementCote => dureeChangementCote;
        public float VolumeClip => volumeClip;

        MiniJeuLicol miniJeu;
        public MiniJeuLicol MiniJeu => miniJeu;

        // Met le licol à ce cheval : le mini-jeu (un objet à part, créé à la première fois : il déplace son propre repère avec la tête du cheval).
        public void MettreSur(Cheval cheval, Mains mains)
        {
            if (!miniJeu) miniJeu = new GameObject("MiniJeuLicol").AddComponent<MiniJeuLicol>();
            miniJeu.Lancer(cheval, mains, this);
        }

        void OnDestroy()
        {
            if (miniJeu) Destroy(miniJeu.gameObject);
        }
    }
}
