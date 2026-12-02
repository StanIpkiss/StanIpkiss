using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La carrière (prefab Chevaux/Carriere : un rectangle de sable clos par une lice, un cavaletti et un vertical) : son emprise, et sa piste de sprint, tracée au lancement. L'objet est centré sur la carrière, sa longueur le long de X.
    public class Carriere : MonoBehaviour, IEnclos
    {
        [Tooltip("Longueur (le long de X) et largeur (m) de la carrière, lice comprise.")]
        [SerializeField] Vector2 taille = new Vector2(36f, 20f);
        [Tooltip("La piste de sprint, marquée au sol tout autour : sa distance (m) à la lice, et sa largeur.")]
        [SerializeField, Min(0f)] float margeLice = 1f;
        [SerializeField, Min(1f)] float largeurPiste = 4f;

        static readonly List<Carriere> tous = new List<Carriere>();
        public static IReadOnlyList<Carriere> Tous => tous;

        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        public Vector3 Centre => transform.position;

        public bool Contient(Vector3 point)
        {
            Vector3 local = transform.InverseTransformPoint(point);
            return Mathf.Abs(local.x) <= taille.x / 2f && Mathf.Abs(local.z) <= taille.y / 2f;
        }

        // Vers le milieu de la carrière, de 0 (à plus de `marge` de la lice) à 1 (contre elle), dans le monde : la pente qui ramène un ballon.
        public Vector3 RenvoiDesBords(Vector3 point, float marge)
        {
            Vector3 local = transform.InverseTransformPoint(point);
            float x = Mathf.Clamp01((Mathf.Abs(local.x) - (taille.x / 2f - marge)) / marge) * -Mathf.Sign(local.x);
            float z = Mathf.Clamp01((Mathf.Abs(local.z) - (taille.y / 2f - marge)) / marge) * -Mathf.Sign(local.z);
            return transform.TransformDirection(new Vector3(x, 0f, z));
        }

        public static Carriere Contenant(Vector3 point)
        {
            foreach (var c in tous)
                if (c.Contient(point)) return c;
            return null;
        }

        // (2026-12-02 : la carrière publique ET celles achetées chez l'éleveur) celle où est ce point, sinon la plus proche ; null : aucune.
        public static Carriere LaPlusProche(Vector3 point)
        {
            var ici = Contenant(point);
            if (ici) return ici;
            Carriere meilleure = null;
            float d = float.MaxValue;
            foreach (var c in tous)
            {
                if (!c) continue;
                float dc = (c.transform.position - point).sqrMagnitude;
                if (dc < d) { d = dc; meilleure = c; }
            }
            return meilleure;
        }

        // La piste de sprint : un ovale (deux droites et deux demi-cercles) le long de la lice.
        public float RayonPiste => taille.y / 2f - margeLice - largeurPiste / 2f;
        float DemiDroite => (taille.x - taille.y) / 2f;
        // La ligne de départ et d'arrivée : au milieu de la droite côté entrée.
        public Vector3 LigneDepart => transform.TransformPoint(0f, 0f, -RayonPiste);

        public bool SurLaPiste(Vector3 point)
        {
            Vector3 local = transform.InverseTransformPoint(point);
            float x = Mathf.Max(0f, Mathf.Abs(local.x) - DemiDroite);
            return Mathf.Abs(Mathf.Sqrt(x * x + local.z * local.z) - RayonPiste) <= largeurPiste / 2f;
        }

        const float EpaisseurDepart = 0.4f;
        static readonly Color CouleurMarquage = new Color(1f, 1f, 1f, 0.8f);

        void Start()
        {
            const float Epaisseur = 0.15f;
            float bord = largeurPiste / 2f;
            Tracer("Marquage exterieur", Contour(RayonPiste + bord), true, Epaisseur);
            Tracer("Marquage interieur", Contour(RayonPiste - bord), true, Epaisseur);
            ligneDepart = Tracer("Ligne de depart", new[] { new Vector3(0f, -RayonPiste - bord), new Vector3(0f, -RayonPiste + bord) }, false, EpaisseurDepart);
        }

        LineRenderer ligneDepart;

        // La ligne de départ en jaune : c'est là qu'il faut aller.
        public void SignalerDepart(bool signalee)
        {
            if (!ligneDepart) return;
            ligneDepart.startColor = ligneDepart.endColor = signalee ? new Color(1f, 0.85f, 0.1f) : CouleurMarquage;
            ligneDepart.widthMultiplier = EpaisseurDepart * (signalee ? 2f : 1f);
        }

        // Le tour de l'ovale, à ce rayon, à plat (x, z).
        Vector3[] Contour(float rayon)
        {
            const int PointsParVirage = 24;
            var points = new Vector3[PointsParVirage * 2];
            for (int i = 0; i < PointsParVirage; i++)
            {
                float a = Mathf.PI * i / (PointsParVirage - 1);
                points[i] = new Vector3(DemiDroite + Mathf.Sin(a) * rayon, Mathf.Cos(a) * rayon);
                points[PointsParVirage + i] = new Vector3(-DemiDroite - Mathf.Sin(a) * rayon, -Mathf.Cos(a) * rayon);
            }
            return points;
        }

        // Une ligne peinte, couchée sur le sable.
        LineRenderer Tracer(string nom, Vector3[] points, bool boucle, float epaisseur)
        {
            const float HauteurSol = 0.07f;
            var ligne = new GameObject(nom).AddComponent<LineRenderer>();
            ligne.transform.SetParent(transform, false);
            ligne.transform.SetLocalPositionAndRotation(Vector3.up * HauteurSol, Quaternion.Euler(90f, 0f, 0f));
            // Le matériau commun des traits (blanc, Sprites/Default ; la couleur vient du LineRenderer) : aucun matériau créé par carrière.
            ligne.sharedMaterial = MateriauxPartages.Trait();
            ligne.startColor = ligne.endColor = CouleurMarquage;
            ligne.alignment = LineAlignment.TransformZ;
            ligne.useWorldSpace = false;
            ligne.loop = boucle;
            ligne.widthMultiplier = epaisseur;
            ligne.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ligne.positionCount = points.Length;
            ligne.SetPositions(points);
            return ligne;
        }

        // L'obstacle de la séance : le plus haut de la carrière (le vertical).
        public ObstacleSaut Obstacle
        {
            get
            {
                ObstacleSaut haut = null;
                float h = float.MinValue;
                foreach (var o in GetComponentsInChildren<ObstacleSaut>())
                {
                    float y = o.HauteurBarre;
                    if (y > h) { h = y; haut = o; }
                }
                return haut;
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.3f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.up * 0.1f, new Vector3(taille.x, 0.2f, taille.y));
        }
    }
}
