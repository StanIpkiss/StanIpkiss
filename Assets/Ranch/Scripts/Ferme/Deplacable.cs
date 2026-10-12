using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un élément du ranch qu'on peut déplacer depuis le PC (pâturage, maison, grange, niche, source).
    // Son emprise au sol (rectangle, en local) sert à vérifier qu'il tient dans la propriété sans
    // chevaucher les autres. Déplacé, il emmène ce qu'il contient : les bêtes d'un pâturage, le joueur
    // s'il est dedans, la brouette et les véhicules garés à ses places.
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

        public string Nom => nom;
        public Sprite Image => image;
        public string Description => description;
        public Vector2 Emprise => emprise;
        public Vector2 CentreEmprise => centreEmprise;

        void OnEnable() => tous.Add(this);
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

        // Pose l'élément ailleurs ; ce qu'il contient suit le même déplacement.
        public void Poser(Vector3 position, float rotationY)
        {
            Vector3 pivot = transform.position;
            Quaternion tour = Quaternion.Euler(0f, rotationY, 0f) * Quaternion.Inverse(transform.rotation);
            Vector3 Suivre(Vector3 p) => position + tour * (p - pivot);
            Rect avant = RectangleActuel;

            var paturage = GetComponent<Paturage>();
            if (paturage)
                foreach (var bete in FindObjectsByType<Boeuf>(FindObjectsSortMode.None))
                    if (bete.Paturage == paturage && !bete.AvecLeJoueur) bete.Teleporter(Suivre(bete.transform.position), tour * bete.transform.rotation);
            var joueur = FindAnyObjectByType<Joueur>();
            if (joueur && avant.Contains(new Vector2(joueur.transform.position.x, joueur.transform.position.z)))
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
        }
    }
}
