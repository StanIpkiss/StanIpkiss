using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Une barrière (pâturage, poulailler) : [E] l'ouvre ou la ferme (le battant pivote sur ses gonds). Fermée,
    // le battant bloque le passage ; ouverte, les bêtes de l'enclos peuvent s'échapper par là.
    // Repère : l'objet est sur les gonds, le battant s'étend vers son -Z local sur « largeur ».
    public class Barriere : MonoBehaviour, IInteractif
    {
        [Tooltip("Le battant, qui pivote autour de cet objet (les gonds).")]
        [SerializeField] Transform battant;
        [Tooltip("180 : ouvert, le battant se plaque contre la clôture (il ne gêne pas le passage des bêtes).")]
        [SerializeField] float angleOuverture = 180f;
        [Tooltip("Largeur du passage (m), des gonds au bout du battant.")]
        [SerializeField, Min(0.1f)] float largeur = 4f;

        [Tooltip("Coché : la barrière est ouverte au lancement.")]
        [SerializeField] bool ouverteAuDepart;

        static readonly List<Barriere> toutes = new List<Barriere>();
        public static IReadOnlyList<Barriere> Toutes => toutes;

        public bool Ouverte { get; private set; }
        // Le milieu du passage, au sol.
        public Vector3 Milieu => transform.TransformPoint(0f, 0f, -largeur / 2f);

        // Le côté « dehors » du passage, vu depuis un point de l'enclos : perpendiculaire à la barrière.
        public Vector3 VersLExterieur(Vector3 dansLEnclos)
        {
            Vector3 normale = transform.right;
            normale.y = 0f;
            return Vector3.Dot(normale, Milieu - dansLEnclos) >= 0f ? normale.normalized : -normale.normalized;
        }

        void Awake()
        {
            Ouverte = ouverteAuDepart;
            if (Ouverte) battant.localRotation = Quaternion.Euler(0f, angleOuverture, 0f);
        }

        void OnEnable() => toutes.Add(this);
        void OnDisable() => toutes.Remove(this);

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = true;
            return Ouverte ? "Fermer la barrière" : "Ouvrir la barrière";
        }

        public void Interagir(Mains mains) => Ouverte = !Ouverte;

        public void Ouvrir() => Ouverte = true;
        public void Fermer() => Ouverte = false;

        void Update()
        {
            var cible = Quaternion.Euler(0f, Ouverte ? angleOuverture : 0f, 0f);
            battant.localRotation = Quaternion.RotateTowards(battant.localRotation, cible, 120f * Time.deltaTime);
        }
    }
}
