using UnityEngine;

namespace Ranch
{
    // Le châssis bas d'une fenêtre à guillotine des maisons faites dans Blender (Docs/Maisons.md) : [E] le fait monter (ouvert) ou
    // descendre (fermé), devant le châssis haut fixe. Posé par l'importeur (ImportAssetsMaisons) sur le prefab Fenetre_Chassis_Bas.
    // La position de départ est la fenêtre fermée.
    public class FenetreGuillotine : MonoBehaviour, IInteractif
    {
        [Tooltip("De combien (m) le châssis monte : 0,481 dans le kit de Blender (jusque sous le haut du dormant).")]
        [SerializeField, Min(0.05f)] float course = 0.481f;
        [Tooltip("Secondes pour ouvrir ou fermer.")]
        [SerializeField, Min(0.1f)] float duree = 0.6f;
        [Tooltip("Coché : la fenêtre est ouverte au lancement.")]
        [SerializeField] bool ouverteAuDepart;

        public bool Ouverte { get; private set; }

        Vector3 fermee;
        float ouverture;

        void Awake()
        {
            fermee = transform.localPosition;
            Ouverte = ouverteAuDepart;
            ouverture = Ouverte ? 1f : 0f;
            Placer();
        }

        void Update()
        {
            float but = Ouverte ? 1f : 0f;
            if (Mathf.Approximately(ouverture, but)) return;
            ouverture = Mathf.MoveTowards(ouverture, but, Time.deltaTime / duree);
            Placer();
        }

        // vers le haut de la fenêtre (son axe vertical), quelle que soit l'orientation du mur
        void Placer() => transform.localPosition = fermee + transform.localRotation * Vector3.up * (course * Mathf.SmoothStep(0f, 1f, ouverture));

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = true;
            return Ouverte ? "Fermer la fenêtre" : "Ouvrir la fenêtre";
        }

        public void Interagir(Mains mains) => Ouverte = !Ouverte;
    }
}
