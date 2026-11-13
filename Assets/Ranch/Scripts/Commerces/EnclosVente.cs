using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // L'ENCLOS DE VENTE à côté d'un acheteur (2026-11-10, Benjamin : « une zone où le joueur pourra déposer les bêtes qu'il veut vendre,
    // 5 au plus ; s'il ne les a pas mises dans l'enclos, le boucher le lui dit »). Le joueur y mène ses bêtes au licol et les lâche dedans :
    // une bête laissée hors d'un pâturage reste où elle est. Le boucher le plus proche (à moins de PorteeAcheteur m) ne regarde plus que les
    // bêtes de son enclos (Boucher.BetesApportees) : son menu les liste, son dialogue sait s'il y en a (condition « Des bêtes attendent
    // dans l'enclos du boucher »).
    // Zone : un rectangle `taille` (X, Z) centré sur l'objet, tourné avec lui ; au plus `capacite` bêtes comptées (les premières).
    // Prefab Prefabs/Commerces/EnclosVente (clôture provisoire : Benjamin fera les assets) ; à poser à côté de la boutique.
    public class EnclosVente : MonoBehaviour
    {
        [Tooltip("La taille de l'enclos (m) : X en largeur, Y = la profondeur (Z local).")]
        [SerializeField] Vector2 taille = new Vector2(8f, 6f);
        [Tooltip("Le nombre de bêtes que l'acheteur regarde au plus.")]
        [SerializeField, Min(1)] int capacite = 5;

        public const float PorteeAcheteur = 50f;
        public int Capacite => capacite;

        static readonly List<EnclosVente> tous = new List<EnclosVente>();
        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        // L'enclos le plus proche de cet acheteur (null s'il n'y en a pas à portée).
        public static EnclosVente Pres(Vector3 position)
        {
            EnclosVente meilleur = null;
            float plusPres = PorteeAcheteur;
            foreach (var e in tous)
            {
                if (!e) continue;
                float d = Vector3.Distance(e.transform.position, position);
                if (d < plusPres) { plusPres = d; meilleur = e; }
            }
            return meilleur;
        }

        public bool Contient(Vector3 position)
        {
            Vector3 local = transform.InverseTransformPoint(position);
            return Mathf.Abs(local.x) <= taille.x / 2f && Mathf.Abs(local.z) <= taille.y / 2f;
        }

        // L'enclos de vente où se trouve ce point (null : aucun). Une bête lâchée dedans y reste : elle n'en sort pas d'elle-même et ne
        // fuit pas le joueur (Bovin) ; on l'en sort au licol ou au lasso.
        public static EnclosVente Contenant(Vector3 position)
        {
            foreach (var e in tous)
                if (e && e.Contient(position)) return e;
            return null;
        }

        [Tooltip("Une bête qui flâne dans l'enclos reste à cette distance (m) de la clôture.")]
        [SerializeField, Min(0f)] float margeBetes = 1.3f;

        // Un point au hasard dans l'enclos, loin de la clôture (où une bête qui attend flâne).
        public Vector3 PointInterieur()
        {
            float x = Mathf.Max(0f, taille.x / 2f - margeBetes), z = Mathf.Max(0f, taille.y / 2f - margeBetes);
            return transform.TransformPoint(new Vector3(Random.Range(-x, x), 0f, Random.Range(-z, z)));
        }

        // Les bêtes dans l'enclos (pas celle qu'on tient encore au licol), au plus `capacite`, les plus proches du centre d'abord.
        public List<Bovin> Betes(Mains mains = null)
        {
            var liste = new List<Bovin>();
            foreach (var b in Bovin.Toutes)
                if (b && b.isActiveAndEnabled && Contient(b.transform.position) && (!mains || mains.BeteMenee != b)) liste.Add(b);
            liste.Sort((a, b) => Vector3.SqrMagnitude(a.transform.position - transform.position).CompareTo(Vector3.SqrMagnitude(b.transform.position - transform.position)));
            if (liste.Count > capacite) liste.RemoveRange(capacite, liste.Count - capacite);
            return liste;
        }

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.9f, 0.6f, 0.2f, 0.8f);
            Gizmos.DrawWireCube(new Vector3(0f, 0.5f, 0f), new Vector3(taille.x, 1f, taille.y));
        }
    }
}
