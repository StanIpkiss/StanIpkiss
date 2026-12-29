using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    public enum GenreOutil { Hache, Marteau, Faux }

    // UN TRAVAIL OÙ L'ON ENVOIE DES HOMMES DEPUIS LE PC (essai du ranch dans la forêt, 2026-12-29) : un morceau de forêt à couper (MorceauForet) ou un bâtiment à
    // monter (Chantier). L'homme (EmployeForet) demande une place, y va, donne ses coups, et redemande une place quand la sienne est finie.
    // Le PC (PosteForet, EcranConstruire) lit le nom, le détail et l'avancement : un travail de plus = une classe de plus, rien à changer ailleurs.
    public abstract class TravailRanch : MonoBehaviour
    {
        static readonly List<TravailRanch> tous = new List<TravailRanch>();
        public static IReadOnlyList<TravailRanch> Tous => tous;

        protected virtual void OnEnable() { if (!tous.Contains(this)) tous.Add(this); }
        protected virtual void OnDisable() => tous.Remove(this);

        // Avec l'article (« la forêt du nord », « le logement »).
        public abstract string Nom { get; }
        // Une ligne courte dans le menu du PC.
        public abstract string Detail { get; }
        public abstract float Avancement { get; }
        public abstract bool Fini { get; }
        // Y a-t-il de quoi faire maintenant ? Un champ qui pousse : non ; l'homme reste à ce travail, et fait ses autres tâches en attendant.
        public virtual bool Pret => !Fini;
        public abstract GenreOutil Outil { get; }
        // Ce que fait un homme qui y travaille (« abat un arbre »).
        public abstract string CeQuIlFait { get; }
        // Son rectangle au sol (le contour au PC), et où flottent les visages de ceux qui y vont.
        public abstract EmpriseOrientee Emprise { get; }
        public abstract Vector3 PointVisages { get; }

        // Une place pour cet homme : où il se tient, ce qu'il frappe. Faux : pas de place pour lui maintenant.
        public abstract bool Place(Employe homme, out Vector3 pied, out Vector3 vise);
        // Sa place est finie (l'arbre est tombé) : il en demande une autre.
        public abstract bool PlaceFinie(Employe homme);
        public abstract void Coup(Employe homme);
        public abstract void Quitter(Employe homme);

        public int NombreHommes
        {
            get
            {
                int n = 0;
                foreach (var e in Employe.Tous) if (e && e.Travail == this) n++;
                return n;
            }
        }
    }
}
