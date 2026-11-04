using UnityEngine;

namespace Ranch
{
    // Une porte des maisons faites dans Blender (Docs/Maisons.md) : porte en planches, portes d'entrée, porte intérieure. [E] l'ouvre
    // ou la ferme en tournant autour de l'axe de ses gonds (l'origine du prefab). Posé par l'importeur (ImportAssetsMaisons).
    // La rotation de départ est la porte fermée. Les collisions (enfants UCX_) tournent avec elle.
    public class PorteMaison : MonoBehaviour, IInteractif
    {
        [Tooltip("Angle d'ouverture (degrés, autour de l'axe vertical) : -90 pour les portes d'entrée (vers l'intérieur), +90 pour la porte intérieure.")]
        [SerializeField, Range(-120f, 120f)] float angleOuvert = -90f;
        [Tooltip("Secondes pour ouvrir ou fermer.")]
        [SerializeField, Min(0.1f)] float duree = 0.7f;
        [Tooltip("Coché : la porte est ouverte au lancement.")]
        [SerializeField] bool ouverteAuDepart;

        public bool Ouverte { get; private set; }

        Quaternion fermee;
        float ouverture;

        void Awake()
        {
            fermee = transform.localRotation;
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

        void Placer() => transform.localRotation = fermee * Quaternion.Euler(0f, angleOuvert * Mathf.SmoothStep(0f, 1f, ouverture), 0f);

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = true;
            return Ouverte ? "Fermer la porte" : "Ouvrir la porte";
        }

        public void Interagir(Mains mains) => Ouverte = !Ouverte;
    }
}
