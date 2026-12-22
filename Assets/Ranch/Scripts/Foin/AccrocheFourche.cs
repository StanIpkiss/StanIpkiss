using UnityEngine;

namespace Ranch
{
    // LA PLACE DE LA FOURCHE sur le support de la grosse botte (2026-12-22, Benjamin : « il faudrait qu'on puisse la remettre sur le support ») : deux chevilles
    // sur un poteau. Fourche en main, on regarde les chevilles, [E] : elle s'y raccroche, avec le foin qu'elle porte s'il en reste.
    // Accrochée, c'est elle qu'on vise pour la reprendre : la zone des chevilles s'efface.
    public class AccrocheFourche : MonoBehaviour, IInteractif
    {
        [Tooltip("Où elle s'accroche, et dans quel sens (dents vers l'avant de ce repère).")]
        [SerializeField] Transform place;
        [Tooltip("La zone qu'on regarde pour la remettre.")]
        [SerializeField] Collider zone;

        bool Prise => Rangee;

        // La fourche qui y est rangée (null : aucune).
        public Fourche Rangee
        {
            get
            {
                foreach (var f in Fourche.Toutes)
                    if (f && f.EstPose && (f.transform.position - place.position).sqrMagnitude < 0.04f) return f;
                return null;
            }
        }

        // Le support a bougé (au PC) : elle le suit.
        public void Remettre(Fourche fourche) => fourche.Accrocher(place);

        // Au chargement : une fourche sauvée sur ses chevilles y retourne (sinon elle flotterait à plat).
        public static void Reprendre(Fourche fourche, Vector3 sauvee)
        {
            foreach (var a in FindObjectsByType<AccrocheFourche>(FindObjectsSortMode.None))
                if ((a.place.position - sauvee).sqrMagnitude < 0.09f) { a.Remettre(fourche); return; }
        }

        void Update()
        {
            bool libre = !Prise;
            if (zone.enabled != libre) zone.enabled = libre;
        }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (!mains.Inventaire || mains.Inventaire.EnMain is not Fourche fourche) return null;
            peutAgir = !fourche.Occupee && !Prise;
            return "Ranger la fourche";
        }

        public void Interagir(Mains mains)
        {
            if (!mains.Inventaire || mains.Inventaire.EnMain is not Fourche fourche || fourche.Occupee || Prise) return;
            mains.Inventaire.Retirer(fourche);
            fourche.Accrocher(place);
        }
    }
}
