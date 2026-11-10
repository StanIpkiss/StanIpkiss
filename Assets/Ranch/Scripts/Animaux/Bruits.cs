using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les bruits qui font peur (Benjamin, 2026-11-05) : ce qui fait du bruit et ce qui l'entend ne se connaissent pas. Une source appelle Bruits.Emettre(bruit, position), en une
    // ligne, sans savoir qui est là ; chaque bête à portée reçoit Entendre avec la force qui lui parvient, et décide seule de sa réaction (PeurCheval pour le cheval).
    // Nouveau bruit : un champ `Bruit` sur son script, Bruits.Emettre au moment voulu. Nouvelle bête : IEntendBruits, Bruits.Inscrire / Retirer. Recette : Docs/Peur.md.
    // À la FIN de la liste (GenreBruit est sérialisé sur les sources). Le genre permettra d'habituer une bête à un bruit plutôt qu'à un autre.
    public enum GenreBruit { Autre, Klaxon }

    // Un bruit, réglé dans l'inspecteur de sa source.
    [System.Serializable]
    public struct Bruit
    {
        public GenreBruit genre;
        [Tooltip("Sa force, tout près (0 à 1). Repères du cheval : au-dessus de 0,15 il s'alerte, de 0,35 il fait un écart, de 0,7 il prend une grosse frayeur.")]
        [Range(0f, 1f)] public float force;
        [Tooltip("Distance (m) à laquelle plus personne ne l'entend : sa force baisse en ligne droite jusque-là.")]
        [Min(1f)] public float portee;

        public Bruit(GenreBruit genre, float force, float portee)
        {
            this.genre = genre;
            this.force = force;
            this.portee = portee;
        }
    }

    // Ce qu'une bête reçoit : le bruit, d'où il vient, à quelle distance et avec quelle force (celle qui lui parvient).
    public readonly struct BruitEntendu
    {
        public readonly Bruit bruit;
        public readonly Vector3 origine;
        public readonly float distance, force;

        public BruitEntendu(Bruit bruit, Vector3 origine, float distance, float force)
        {
            this.bruit = bruit;
            this.origine = origine;
            this.distance = distance;
            this.force = force;
        }
    }

    // Une bête qui entend : s'inscrit dans OnEnable (Bruits.Inscrire), se retire dans OnDisable.
    public interface IEntendBruits
    {
        Vector3 PositionOreilles { get; }
        void Entendre(in BruitEntendu bruit);
    }

    public static class Bruits
    {
        static readonly List<IEntendBruits> oreilles = new List<IEntendBruits>();

        public static void Inscrire(IEntendBruits bete) => oreilles.Add(bete);
        public static void Retirer(IEntendBruits bete) => oreilles.Remove(bete);

        public static void Emettre(Bruit bruit, Vector3 origine)
        {
            // À l'envers : une bête peut se retirer de la liste en réagissant.
            for (int i = oreilles.Count - 1; i >= 0; i--)
            {
                var bete = oreilles[i];
                float distance = Vector3.Distance(bete.PositionOreilles, origine);
                if (distance >= bruit.portee) continue;
                bete.Entendre(new BruitEntendu(bruit, origine, distance, bruit.force * (1f - distance / bruit.portee)));
            }
        }
    }
}
