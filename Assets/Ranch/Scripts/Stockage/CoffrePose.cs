using UnityEngine;

namespace Ranch
{
    // Un coffre acheté et posé par le joueur : sa taille (rang 0 petit, 1 moyen, 2 grand) et, s'il est contre le grillage d'un
    // poulailler, ce poulailler. Vide, le joueur peut le ramasser (touche de dépose, en le visant) : il retourne dans son
    // inventaire et libère sa place le long du grillage.
    public class CoffrePose : MonoBehaviour
    {
        // La touche qui ramasse, réglée par Interaction (celle qui lâche les objets).
        public static string ToucheRamasser = "G";

        static readonly System.Collections.Generic.List<CoffrePose> tous = new System.Collections.Generic.List<CoffrePose>();
        public static System.Collections.Generic.IReadOnlyList<CoffrePose> Tous => tous;
        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        // Ce que cet objet occupe vraiment au sol (la boîte de ses meshes, dans le monde) : (x, z).
        public Rect EmpriseAuSol => EmpriseDe(gameObject);

        public static Rect EmpriseDe(GameObject objet)
        {
            bool premier = true;
            Bounds boite = default;
            foreach (var rendu in objet.GetComponentsInChildren<Renderer>())
            {
                if (premier) boite = rendu.bounds;
                else boite.Encapsulate(rendu.bounds);
                premier = false;
            }
            return new Rect(boite.min.x, boite.min.z, boite.size.x, boite.size.z);
        }

        public int Rang { get; private set; }
        Poulailler poulailler;

        public void Preparer(int rang, Poulailler lePoulailler)
        {
            Rang = rang;
            poulailler = lePoulailler;
        }

        public bool Videe => !TryGetComponent<Stockage>(out var rangement) || rangement.Occupees == 0;

        // Le joueur le reprend : il quitte le monde.
        public void Ramasser()
        {
            if (poulailler) poulailler.OublierCoffre(gameObject);
            Destroy(gameObject);
        }
    }
}
