using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Ce qui salit : de la poussière (sable sec), de la terre, de la boue (terre détrempée : plus collante, plus sombre, et qui sèche).
    public enum MatiereSale { Poussiere, Terre, Boue }

    // Une surface du monde qui salit ce qui y marche (un cheval : voir Salissure) : une flaque de boue, un champ de terre battue…
    // Une boîte posée dans la scène (X × Z, centrée sur l'objet, tournée avec lui) ; « force » dit à quel point elle salit (1 : normal). Ce
    // n'est pas un collider : on ne marche pas dessus autrement que sur le sol qui est dessous. La météo pourra changer sa matière ou sa
    // force (la pluie qui détrempe un chemin).
    // Le terrain, lui, salit selon sa couche de sol sous les sabots (Terre → terre, Sable → poussière, Boue → boue) : voir Lire().
    public class ZoneSalissante : MonoBehaviour
    {
        [SerializeField] MatiereSale matiere = MatiereSale.Boue;
        [Tooltip("Largeur (X) et longueur (Z) de la zone, centrée sur cet objet.")]
        [SerializeField] Vector2 taille = new Vector2(8f, 6f);
        [Tooltip("À quel point elle salit (1 : normal, 0 : pas du tout).")]
        [SerializeField, Range(0f, 2f)] float force = 1f;

        static readonly List<ZoneSalissante> toutes = new List<ZoneSalissante>();

        public MatiereSale Matiere { get => matiere; set => matiere = value; }
        public float Force { get => force; set => force = value; }

        void OnEnable() => toutes.Add(this);
        void OnDisable() => toutes.Remove(this);

        bool Contient(Vector3 position)
        {
            Vector3 local = transform.InverseTransformPoint(position);
            return Mathf.Abs(local.x) <= taille.x / 2f && Mathf.Abs(local.z) <= taille.y / 2f && Mathf.Abs(position.y - transform.position.y) < 2f;
        }

        // La matière sale sous ce point (la plus forte des zones qui le contiennent, sinon le terrain, sinon rien), et sa force.
        public static bool Lire(Vector3 position, out MatiereSale matiere, out float force)
        {
            matiere = MatiereSale.Poussiere;
            force = 0f;
            bool trouve = false;
            foreach (var zone in toutes)
            {
                if (zone.force <= 0f || !zone.Contient(position)) continue;
                if (trouve && (zone.matiere < matiere || (zone.matiere == matiere && zone.force <= force))) continue;
                matiere = zone.matiere;
                force = zone.force;
                trouve = true;
            }
            if (trouve) return true;
            return LireTerrain(position, out matiere, out force);
        }

        // La couche de sol dominante du terrain, lue sur sa carte de couches : « Terre » → terre, « Sable » ou « Eboulis » → poussière,
        // « Boue » → boue ; l'herbe, la roche, l'asphalte ne salissent pas.
        static bool LireTerrain(Vector3 position, out MatiereSale matiere, out float force)
        {
            matiere = MatiereSale.Poussiere;
            force = 0f;
            Terrain terrain = null;
            foreach (var t in Terrain.activeTerrains)
            {
                var p = t.transform.position;
                var taille = t.terrainData.size;
                if (position.x >= p.x && position.x <= p.x + taille.x && position.z >= p.z && position.z <= p.z + taille.z) { terrain = t; break; }
            }
            if (!terrain) return false;
            var donnees = terrain.terrainData;
            var couches = donnees.terrainLayers;
            if (couches == null || couches.Length == 0 || donnees.alphamapResolution <= 0) return false;
            var origine = terrain.transform.position;
            int x = Mathf.Clamp(Mathf.RoundToInt((position.x - origine.x) / donnees.size.x * (donnees.alphamapWidth - 1)), 0, donnees.alphamapWidth - 1);
            int y = Mathf.Clamp(Mathf.RoundToInt((position.z - origine.z) / donnees.size.z * (donnees.alphamapHeight - 1)), 0, donnees.alphamapHeight - 1);
            float[,,] poids = donnees.GetAlphamaps(x, y, 1, 1);
            float meilleur = 0f;
            for (int i = 0; i < couches.Length && i < poids.GetLength(2); i++)
            {
                if (!couches[i] || !MatiereDeCouche(couches[i].name, out var m)) continue;
                float p = poids[0, 0, i];
                if (p > meilleur) { meilleur = p; matiere = m; }
            }
            force = meilleur;
            return meilleur > 0.15f;
        }

        static bool MatiereDeCouche(string nom, out MatiereSale matiere)
        {
            string n = nom.ToLowerInvariant();
            matiere = MatiereSale.Poussiere;
            if (n.Contains("boue") || n.Contains("mud")) { matiere = MatiereSale.Boue; return true; }
            if (n.Contains("terre") || n.Contains("dirt")) { matiere = MatiereSale.Terre; return true; }
            if (n.Contains("sable") || n.Contains("sand") || n.Contains("eboulis")) return true;
            return false;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = matiere == MatiereSale.Boue ? new Color(0.35f, 0.2f, 0.1f) : matiere == MatiereSale.Terre ? new Color(0.6f, 0.45f, 0.25f) : new Color(0.85f, 0.75f, 0.5f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0f, 0.1f, 0f), new Vector3(taille.x, 0.2f, taille.y));
        }
    }
}
