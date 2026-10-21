using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un élément du ranch qu'on peut déplacer depuis le PC (pâturage, maison, grange, niche, source).
    // Son emprise au sol (rectangle, en local) sert à vérifier qu'il tient dans la propriété sans
    // chevaucher les autres. Déplacé, il emmène ce qu'il contient : les bêtes d'un pâturage, le joueur
    // s'il est dedans, la brouette et les véhicules garés à ses places.
    // Un rectangle au sol (X, Z) tourné d'un angle autour de son centre (rotation Y d'Unity, en degrés).
    public readonly struct EmpriseOrientee
    {
        public readonly Vector2 centre, demi;
        readonly Vector2 axeX, axeZ;

        public EmpriseOrientee(Vector2 centre, Vector2 demi, float rotationY)
        {
            this.centre = centre;
            this.demi = demi;
            float a = rotationY * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            // Où vont les axes locaux X et Z de l'objet une fois tourné de « rotationY » autour de Y.
            axeX = new Vector2(c, -s);
            axeZ = new Vector2(s, c);
        }

        public float Surface => 4f * demi.x * demi.y;

        public Vector2 Coin(int i)
        {
            float sx = (i == 1 || i == 2) ? 1f : -1f, sz = i >= 2 ? 1f : -1f;
            return centre + axeX * (sx * demi.x) + axeZ * (sz * demi.y);
        }

        public bool Contient(Vector2 point)
        {
            Vector2 d = point - centre;
            return Mathf.Abs(Vector2.Dot(d, axeX)) <= demi.x && Mathf.Abs(Vector2.Dot(d, axeZ)) <= demi.y;
        }

        // Se chevauchent-ils de plus de « tolerance » mètres (se toucher, ou presque, est permis) ? Axes séparateurs.
        public bool Chevauche(EmpriseOrientee autre, float tolerance)
        {
            foreach (var axe in new[] { axeX, axeZ, autre.axeX, autre.axeZ })
            {
                float rayonA = demi.x * Mathf.Abs(Vector2.Dot(axeX, axe)) + demi.y * Mathf.Abs(Vector2.Dot(axeZ, axe));
                float rayonB = autre.demi.x * Mathf.Abs(Vector2.Dot(autre.axeX, axe)) + autre.demi.y * Mathf.Abs(Vector2.Dot(autre.axeZ, axe));
                if (Mathf.Abs(Vector2.Dot(autre.centre - centre, axe)) >= rayonA + rayonB - tolerance) return false;
            }
            return true;
        }
    }

    public class Deplacable : MonoBehaviour
    {
        static readonly List<Deplacable> tous = new List<Deplacable>();
        public static IReadOnlyList<Deplacable> Tous => tous;

        [SerializeField] string nom = "l'élément";
        [Tooltip("Centre de l'emprise au sol, dans le repère de l'objet (X, Z).")]
        [SerializeField] Vector2 centreEmprise;
        [Tooltip("Taille de l'emprise au sol (X, Z), rotation nulle.")]
        [SerializeField] Vector2 emprise = new Vector2(4f, 4f);
        [Header("Au PC (panneau des éléments du joueur)")]
        [SerializeField] Sprite image;
        [SerializeField, TextArea] string description;

        // Un élément créé par le code (un coffre acheté et posé) : ses réglages d'organisation au PC.
        public void Configurer(string nomElement, Vector2 centre, Vector2 tailleEmprise, Sprite imageElement, string texte)
        {
            nom = nomElement;
            centreEmprise = centre;
            emprise = tailleEmprise;
            image = imageElement;
            description = texte;
        }

        public string Nom => nom;
        public Sprite Image => image;
        public string Description => description;
        public Vector2 Emprise => emprise;
        public Vector2 CentreEmprise => centreEmprise;

        // Quel que soit le prefab : à son apparition, l'herbe du terrain ne traverse pas ses meshes (HerbeTerrain).
        void OnEnable()
        {
            tous.Add(this);
            if (!GetComponent<Paturage>()) HerbeTerrain.DegagerSous(transform);
        }
        void OnDisable() => tous.Remove(this);

        // Le rectangle occupé au sol (X, Z) pour une position et une rotation (multiple de 90°) données.
        public static Rect Rectangle(Vector3 position, float rotationY, Vector2 centreLocal, Vector2 taille)
        {
            var rotation = Quaternion.Euler(0f, rotationY, 0f);
            Vector3 centre = position + rotation * new Vector3(centreLocal.x, 0f, centreLocal.y);
            bool tourne = Mathf.RoundToInt(rotationY / 90f) % 2 != 0;
            Vector2 t = tourne ? new Vector2(taille.y, taille.x) : taille;
            return new Rect(centre.x - t.x / 2f, centre.z - t.y / 2f, t.x, t.y);
        }

        public Rect RectangleActuel => Rectangle(transform.position, transform.eulerAngles.y, centreEmprise, emprise);

        // L'emprise au sol ORIENTÉE (pour n'importe quel angle) : dans une propriété tournée (alignée sur la route), les éléments se placent
        // dans l'axe de la propriété, pas dans celui de la carte.
        public static EmpriseOrientee EmpriseDe(Vector3 position, float rotationY, Vector2 centreLocal, Vector2 taille)
        {
            Vector3 centre = position + Quaternion.Euler(0f, rotationY, 0f) * new Vector3(centreLocal.x, 0f, centreLocal.y);
            return new EmpriseOrientee(new Vector2(centre.x, centre.z), taille / 2f, rotationY);
        }

        public EmpriseOrientee EmpriseActuelle => EmpriseDe(transform.position, transform.eulerAngles.y, centreEmprise, emprise);

        // Pose l'élément ailleurs ; ce qu'il contient suit le même déplacement.
        public void Poser(Vector3 position, float rotationY)
        {
            Vector3 pivot = transform.position;
            Quaternion tour = Quaternion.Euler(0f, rotationY, 0f) * Quaternion.Inverse(transform.rotation);
            Vector3 Suivre(Vector3 p) => position + tour * (p - pivot);
            var avant = EmpriseActuelle;

            var paturage = GetComponent<Paturage>();
            if (paturage)
                foreach (var bete in Bovin.Toutes)
                    if (bete.Paturage == paturage && !bete.AvecLeJoueur) bete.Teleporter(Suivre(bete.transform.position), tour * bete.transform.rotation);
            var poulailler = GetComponent<Poulailler>();
            if (poulailler) poulailler.SuivreDeplacement(Suivre, tour);
            var joueur = FindAnyObjectByType<Joueur>();
            if (joueur && avant.Contient(new Vector2(joueur.transform.position.x, joueur.transform.position.z)))
            {
                var corps = joueur.GetComponent<CharacterController>();
                corps.enabled = false;
                joueur.transform.SetPositionAndRotation(Suivre(joueur.transform.position), tour * joueur.transform.rotation);
                corps.enabled = true;
            }

            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotationY, 0f));
            Physics.SyncTransforms();
            foreach (var brouette in FindObjectsByType<Brouette>(FindObjectsSortMode.None)) brouette.Recaler();
            foreach (var vehicule in FindObjectsByType<Vehicule>(FindObjectsSortMode.None)) vehicule.SuivrePlace();
            // Un bâtiment posé ici : l'herbe ne traverse pas ses meshes (un pâturage, lui, garde son herbe).
            if (!paturage) HerbeTerrain.DegagerSous(transform);
        }
    }
}
