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
        // Le poulailler contre le grillage duquel il est posé (null : aucun) : gardé par la sauvegarde, par son nom.
        public Poulailler Poulailler => poulailler;

        public void Preparer(int rang, Poulailler lePoulailler)
        {
            Rang = rang;
            poulailler = lePoulailler;
        }

        // ───── Sauvegarde (2026-11-17, audit : un coffre posé disparaissait au rechargement) ─────
        // Sa taille, sa place et son poulailler sont sauvés (Sauvegarde) ; son CONTENU ne l'est pas encore (comme tous les rangements).

        // Recrée un coffre posé de cette taille, à cette place, comme PoseObjets.PlacerCoffre le pose (modèle des réglages, organisable au
        // PC). Null : pas de modèle de cette taille dans les réglages.
        public static CoffrePose Recreer(ReglagesRanch reglages, int rang, Vector3 position, float rotationY)
        {
            var modele = reglages ? reglages.CoffreDeRang(rang) : null;
            if (!modele) return null;
            // L'emprise : la boîte des meshes du modèle, à son échelle (comme PoseObjets).
            var brute = Abreuvoir.BoiteDesMeshes(modele.transform);
            float echelle = modele.transform.lossyScale.x;
            var forme = new Bounds(brute.center * echelle, brute.size * echelle);
            Vector2 centreLocal = new Vector2(forme.center.x, forme.center.z), taille = new Vector2(forme.size.x, forme.size.z);
            var coffre = Instantiate(modele, position, Quaternion.Euler(0f, rotationY, 0f));
            coffre.name = modele.name;
            var pose = coffre.gameObject.AddComponent<CoffrePose>();
            pose.Preparer(rang, null);
            coffre.gameObject.AddComponent<Deplacable>().Configurer(rang == 0 ? "le petit coffre" : rang == 2 ? "le grand coffre" : "le coffre moyen",
                centreLocal, taille, reglages.ImageCoffre(rang), "Un coffre posé dans ta propriété : range-y paniers, seaux et sacs.");
            return pose;
        }

        // Recréé contre le grillage de ce poulailler : il y reprend sa place (on ne pose rien dessus).
        public void AccrocherAuPoulailler(Poulailler lePoulailler)
        {
            if (!lePoulailler) return;
            poulailler = lePoulailler;
            var deplacable = GetComponent<Deplacable>();
            Vector2 centreLocal = deplacable ? deplacable.CentreEmprise : Vector2.zero;
            Vector2 taille = deplacable ? deplacable.Emprise : new Vector2(EmpriseAuSol.width, EmpriseAuSol.height);
            Vector3 centre = transform.position + transform.rotation * new Vector3(centreLocal.x, 0f, centreLocal.y);
            // (le côté n'est pas relu par le poulailler : -1)
            lePoulailler.RetenirCoffre(gameObject, -1, centre, transform.forward, taille);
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
