using UnityEngine;

namespace Ranch
{
    // Une barrière entre deux pâturages : [E] l'ouvre ou la ferme (le battant pivote
    // sur ses gonds). Fermée, ses lisses bloquent le passage.
    public class Barriere : MonoBehaviour, IInteractif
    {
        [Tooltip("Le battant, qui pivote autour de cet objet (les gonds).")]
        [SerializeField] Transform battant;
        [Tooltip("180 : ouvert, le battant se plaque contre la clôture (il ne gêne pas le passage des bêtes).")]
        [SerializeField] float angleOuverture = 180f;

        [Tooltip("Coché : la barrière est ouverte au lancement.")]
        [SerializeField] bool ouverteAuDepart;

        public bool Ouverte { get; private set; }

        void Awake()
        {
            Ouverte = ouverteAuDepart;
            if (Ouverte) battant.localRotation = Quaternion.Euler(0f, angleOuverture, 0f);
        }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = true;
            return Ouverte ? "Fermer la barrière" : "Ouvrir la barrière";
        }

        public void Interagir(Mains mains) => Ouverte = !Ouverte;

        public void Ouvrir() => Ouverte = true;

        void Update()
        {
            var cible = Quaternion.Euler(0f, Ouverte ? angleOuverture : 0f, 0f);
            battant.localRotation = Quaternion.RotateTowards(battant.localRotation, cible, 120f * Time.deltaTime);
        }
    }
}
