using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Ce qu'il y a sous un pas, pour son bruit (les sabots du cheval : SabotsCheval ; plus tard les pas du joueur et des bêtes).
    public enum TypeSol { Terre, Herbe, Sable, Cailloux, Bois, Beton, Boue, Eau, Neige }

    // Le sol d'un objet pour le bruit des pas : un plancher, un pont, la dalle d'une écurie… Posé sur l'objet du sol (son collider, ou un parent).
    // Sans lui, le sol est deviné (voir Lire).
    public class SolSonore : MonoBehaviour
    {
        [SerializeField] TypeSol type = TypeSol.Bois;

        public TypeSol Type { get => type; set => type = value; }

        static readonly Dictionary<Collider, TypeSol> devines = new Dictionary<Collider, TypeSol>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => devines.Clear();

        // Le sol au point `point`, sur le collider `sol` (celui que touche un rayon vers le bas), dans cet ordre :
        //  1. un SolSonore sur l'objet (ou un parent) : il décide ;
        //  2. sur le terrain : une ZoneSalissante (flaque de boue, champ de terre : boue, terre, ou sable pour la poussière), sinon sa couche peinte
        //     dominante, d'après son nom (Herbe, HerbeSeche -> herbe ; Asphalte -> béton ; Roche, Eboulis -> cailloux…). Une zone ne s'applique qu'au
        //     terrain : un pont ou un plancher au-dessus d'une flaque sonne comme lui-même, pas « boue » ;
        //  3. un SolPoussiereux (le sable de la carrière) : sable ;
        //  4. un autre objet : d'après le nom de son matériau ou de l'objet (« BetonEcurie » -> béton, « Planche » -> bois…), sinon terre.
        public static TypeSol Lire(Collider sol, Vector3 point)
        {
            var marque = sol ? sol.GetComponentInParent<SolSonore>() : null;
            if (marque) return marque.type;
            if (!sol || sol is TerrainCollider)
            {
                if (ZoneSalissante.LireZones(point, out var matiere, out _))
                    return matiere == MatiereSale.Boue ? TypeSol.Boue : matiere == MatiereSale.Terre ? TypeSol.Terre : TypeSol.Sable;
                return sol ? DuTerrain(point) : TypeSol.Terre;
            }
            if (!devines.TryGetValue(sol, out var type))
            {
                type = Deviner(sol);
                devines[sol] = type;
            }
            return type;
        }

        // La somme des poids par sol (gardée : pas d'allocation à chaque pas).
        static readonly float[] somme = new float[System.Enum.GetValues(typeof(TypeSol)).Length];

        // La couche la plus présente sous le point (les couches qui donnent le même sol s'additionnent : Herbe + HerbeSeche).
        static TypeSol DuTerrain(Vector3 point)
        {
            if (!CoucheTerrain.Poids(point, out var couches, out var poids)) return TypeSol.Terre;
            System.Array.Clear(somme, 0, somme.Length);
            for (int i = 0; i < couches.Length && i < poids.GetLength(2); i++)
                if (couches[i]) somme[(int)(ParNom(couches[i].name) ?? TypeSol.Terre)] += poids[0, 0, i];
            int meilleur = 0;
            for (int i = 1; i < somme.Length; i++) if (somme[i] > somme[meilleur]) meilleur = i;
            return (TypeSol)meilleur;
        }

        static TypeSol Deviner(Collider sol)
        {
            if (sol.GetComponentInParent<SolPoussiereux>()) return TypeSol.Sable;
            var rendu = sol.GetComponent<Renderer>();
            if (rendu && rendu.sharedMaterial && ParNom(rendu.sharedMaterial.name) is TypeSol duMateriau) return duMateriau;
            return ParNom(sol.name) ?? TypeSol.Terre;
        }

        // Le sol d'après un nom (de couche, de matériau, d'objet), en français ou en anglais ; null s'il ne dit rien.
        public static TypeSol? ParNom(string nom)
        {
            string n = nom.ToLowerInvariant();
            if (Contient(n, "boue", "mud")) return TypeSol.Boue;
            if (Contient(n, "neige", "snow")) return TypeSol.Neige;
            // « eau » seulement en début de mot (pas « plateau », « bureau »).
            if (n.StartsWith("eau") || Contient(n, " eau", "_eau", "water", "riviere", "river", "etang")) return TypeSol.Eau;
            if (Contient(n, "herbe", "grass", "prairie", "pelouse")) return TypeSol.Herbe;
            if (Contient(n, "sable", "sand", "poussiere")) return TypeSol.Sable;
            if (Contient(n, "eboulis", "gravier", "gravel", "caillou", "pierre", "roche", "rock", "stone")) return TypeSol.Cailloux;
            if (Contient(n, "bois", "wood", "planche", "plank", "parquet")) return TypeSol.Bois;
            if (Contient(n, "beton", "concrete", "asphalte", "asphalt", "route", "road", "bitume", "pave", "dalle", "trottoir")) return TypeSol.Beton;
            if (Contient(n, "terre", "dirt", "soil", "chemin", "piste")) return TypeSol.Terre;
            return null;
        }

        static bool Contient(string n, params string[] mots)
        {
            foreach (var m in mots) if (n.Contains(m)) return true;
            return false;
        }
    }
}
