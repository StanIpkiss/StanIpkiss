using System;
using UnityEngine;

namespace Ranch
{
    // UNE RACE DE BOVINS (prototype du 2026-12-30, Docs/Croisement.md) : sa robe, son corps, son poids, son appétit et ce qu'elle vaut. Un fichier par race dans
    // Assets/Ranch/Races. Les poids sont ceux d'une vache : un taureau est plus lourd (ReglagesCroisement.facteurTaureau). Une bête sans race (le jeu
    // d'aujourd'hui) n'est pas concernée.
    [CreateAssetMenu(menuName = "Ranch/Race de bovin", fileName = "Race")]
    public class RaceBovin : ScriptableObject
    {
        [Tooltip("Le nom montré au joueur.")]
        public string nom = "Hereford";
        [Tooltip("Coché : née d'un croisement. Elle ne s'achète pas, ne se recroise pas, et se vend plus cher.")]
        public bool croisee;
        [Tooltip("Les réglages communs : les ingrédients, les durées, les croisements.")]
        public ReglagesCroisement reglages;

        [Header("Sa robe")]
        public Color corps = Color.gray;
        public Color tete = Color.white;
        [Tooltip("Le ventre, le bas des pattes et le bout de la queue.")]
        public Color dessous = Color.white;

        [Header("Son corps, adulte")]
        [Tooltip("−1 : mince ; 0 : normale ; 1 : toute ronde.")]
        [Range(-1f, 1f)] public float corpulence;
        [Tooltip("Sa taille (1 = celle des autres).")]
        [Range(0.7f, 1.3f)] public float taille = 1f;

        [Header("Son poids (kg, une vache ; un taureau : × le facteur des réglages)")]
        [Min(1f)] public float poidsNaissance = 40f;
        [Min(1f)] public float poidsAdulte = 400f;
        [Tooltip("Ce qu'elle mange (1 = comme les autres, 0,5 = deux fois moins).")]
        [Min(0f)] public float appetit = 1f;

        [Header("Son prix à l'abattoir")]
        [Tooltip("Prix au kilo ($). Une croisée est payée en plus × le multiplicateur des réglages.")]
        [Min(0f)] public float prixKg = 2f;

        public float PrixKg => prixKg * (croisee && reglages ? reglages.multiplicateurCroise : 1f);

        // ───── La robe : trois couleurs et quelques tons, dans une petite image (FormeRace dit à chaque facette laquelle prendre) ─────

        [NonSerialized] Texture2D image;
        [NonSerialized] Material matiere;

        // La matière de sa robe, copiée une fois de celle du modèle (mêmes reflets).
        public Material Robe(Material modele)
        {
            if (!image) Peindre();
            if (matiere) return matiere;
            matiere = new Material(modele) { name = $"Robe {nom}" };
            matiere.SetTexture("_BaseMap", image);
            matiere.SetColor("_BaseColor", Color.white);
            return matiere;
        }

        void Peindre()
        {
            if (!image)
            {
                image = new Texture2D(FormeRace.Tons, FormeRace.Zones, TextureFormat.RGBA32, false)
                {
                    name = $"Robe {nom}", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
                };
                if (matiere) matiere.SetTexture("_BaseMap", image);
            }
            for (int ton = 0; ton < FormeRace.Tons; ton++)
            {
                float f = Mathf.Lerp(0.9f, 1.1f, ton / (FormeRace.Tons - 1f));
                for (int zone = 0; zone < FormeRace.Zones; zone++)
                {
                    Color c = (zone == FormeRace.Corps ? corps : zone == FormeRace.Tete ? tete : dessous) * f;
                    c.a = 1f;
                    image.SetPixel(ton, zone, c);
                }
            }
            image.Apply(false);
        }

        // (couleurs changées dans l'inspecteur pendant le jeu : on les voit tout de suite)
        void OnValidate() { if (image) Peindre(); }
    }
}
