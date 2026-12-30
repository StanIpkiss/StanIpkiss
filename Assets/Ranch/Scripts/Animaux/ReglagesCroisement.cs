using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Ranch
{
    // Ce que la nourriture apporte. Les deux qu'on mélange choisissent la race du veau.
    public enum ProprieteMelange { Rustique, Muscle, Gras }

    public enum IconeIngredient { Foin, Luzerne, Trefle }

    // Une nourriture qu'on met dans la mangeoire, et ses propriétés (des points pour chaque part versée).
    [Serializable]
    public class IngredientMelange
    {
        public string nom = "Foin";
        public IconeIngredient icone;
        [Tooltip("La nourriture que la fourche apporte (celle de sa grosse botte).")]
        public Nourriture nourriture;
        [Tooltip("Sa couleur dans l'interface (celle du foin en paille : FormePaille.Teinte).")]
        public Color couleur = Color.white;
        [Tooltip("Ce qu'elle donne au veau, en deux ou trois mots : montré dès qu'on la verse. À garder d'accord avec les chiffres des races.")]
        public string trait = "";
        [Min(0)] public int rustique, muscle, gras;

        public int Points(ProprieteMelange p) => p == ProprieteMelange.Rustique ? rustique : p == ProprieteMelange.Muscle ? muscle : gras;
    }

    // LES RÉGLAGES DU PROTOTYPE DES CROISEMENTS (2026-12-30, Docs/Croisement.md) : les ingrédients, ce que donne chaque mélange, les durées, la vente.
    // Un seul fichier : Assets/Ranch/Races/Croisement. Ce qui est propre à une race est dans son fichier (RaceBovin).
    [CreateAssetMenu(menuName = "Ranch/Réglages du croisement", fileName = "Croisement")]
    public class ReglagesCroisement : ScriptableObject
    {
        [Serializable]
        public struct Croisement
        {
            public RaceBovin a, b;
            [Tooltip("Les deux propriétés mélangées dans la mangeoire (l'ordre et les quantités ne comptent pas).")]
            public ProprieteMelange melange, avec;
            [Tooltip("La race du veau.")]
            public RaceBovin veau;
        }

        [Header("Le mélange")]
        public IngredientMelange[] ingredients =
        {
            new IngredientMelange { nom = "Foin", icone = IconeIngredient.Foin, couleur = new Color(0.9f, 0.76f, 0.36f), rustique = 1 },
            new IngredientMelange { nom = "Luzerne", icone = IconeIngredient.Luzerne, couleur = new Color(0.27f, 0.58f, 0.3f), muscle = 1 },
            new IngredientMelange { nom = "Trèfle", icone = IconeIngredient.Trefle, couleur = new Color(0.66f, 0.84f, 0.4f), gras = 1 },
        };
        [Tooltip("Combien de coups de fourche pour mélanger.")]
        [Range(2, 15)] public int coupsPourMelanger = 3;
        [Tooltip("Les secondes que mettent les deux bêtes à tout manger.")]
        [Min(0.5f)] public float secondesRepas = 6f;

        [Header("Croiser")]
        [Tooltip("Deux races différentes, les deux propriétés mélangées dans leur mangeoire, et ce qu'elles donnent. Deux bêtes de la même race : un veau de cette race.")]
        public Croisement[] croisements = new Croisement[0];
        [Tooltip("La santé (sur 100) à partir de laquelle une bête est en bonne santé : pour croiser et pour vendre.")]
        [Range(0f, 100f)] public float santeMin = 60f;
        [Tooltip("Les secondes entre la fin de leur repas et la vache pleine.")]
        [FormerlySerializedAs("delaiApresFermeture")]
        [Min(0f)] public float delaiApresRepas = 1.5f;
        [Tooltip("Les secondes où la raison d'un refus reste à l'écran.")]
        [Min(0.5f)] public float dureeMessage = 5f;
        [Tooltip("Les minutes entre le croisement et la naissance.")]
        [Min(0.01f)] public float minutesGestation = 0.5f;
        [Tooltip("Les minutes pour qu'un veau devienne adulte.")]
        [Min(0.01f)] public float minutesCroissance = 1f;
        [Tooltip("Les minutes de repos d'une vache après une naissance.")]
        [Min(0f)] public float minutesRepos;

        [Header("La naissance (mini-jeu)")]
        [Tooltip("Les secondes où elle s'agite debout avant de se coucher.")]
        [Min(0f)] public float secondesDebout = 5f;
        [Tooltip("Les secondes d'une poussée de la vache, et le repos entre deux.")]
        [Min(0.3f)] public float dureePoussee = 1.5f;
        [Min(0f)] public float reposEntrePoussees = 1f;
        [Tooltip("La vitesse du veau (m/s) quand on tire pendant qu'elle pousse, et quand on tire entre deux poussées. Plus haut : il sort plus vite.")]
        [Range(0.05f, 1.5f)] public float vitesseQuandEllePousse = 0.32f;
        [Range(0f, 1f)] public float vitesseSansPousser = 0.06f;
        [Tooltip("Les secondes que met le veau à sécher tout seul, une fois sorti : la poche s'en va et sa robe apparaît petit à petit.")]
        [Min(1f)] public float secondesDeSechage = 10f;
        [Tooltip("Les secondes où le nom de la race reste à côté du veau.")]
        [Min(0.5f)] public float secondesDuNom = 3.5f;

        [Header("Les taureaux")]
        [Tooltip("Le poids d'un taureau, par rapport à une vache de sa race.")]
        [Min(0.1f)] public float facteurTaureau = 1.25f;

        [Header("Ce qu'on voit sur leur corps")]
        [Tooltip("De combien une race mince se creuse, et de combien une race ronde s'arrondit (1 = la forme prévue). Se lit au lancement.")]
        [Range(0f, 1.5f)] public float formeMaigre = 1f;
        [Range(0f, 1.5f)] public float formeGrosse = 1f;

        [Header("Vendre")]
        [Tooltip("Une croisée est payée au kilo tant de fois le prix de sa race.")]
        [Min(0f)] public float multiplicateurCroise = 1.5f;

        // Les points de cette propriété dans ce mélange (les numéros de ses ingrédients).
        public int Points(IReadOnlyList<int> parts, ProprieteMelange p)
        {
            int total = 0;
            foreach (int i in parts) if (i >= 0 && i < ingredients.Length) total += ingredients[i].Points(p);
            return total;
        }

        // Les deux propriétés mélangées. Null : ce n'est pas un mélange (une seule nourriture ; Benjamin : « le foin, ça suffit pas »), ou il y en a trois.
        public (ProprieteMelange, ProprieteMelange)? Paire(IReadOnlyList<int> parts)
        {
            ProprieteMelange? une = null, autre = null;
            foreach (ProprieteMelange p in Enum.GetValues(typeof(ProprieteMelange)))
            {
                if (Points(parts, p) == 0) continue;
                if (une == null) une = p;
                else if (autre == null) autre = p;
                else return null;
            }
            if (une == null || autre == null) return null;
            return (une.Value, autre.Value);
        }

        // Ce que les deux nourritures ont donné à cette race : leurs traits (rien pour une race pure).
        public List<string> Traits(RaceBovin race)
        {
            var traits = new List<string>();
            foreach (var c in croisements)
            {
                if (c.veau != race) continue;
                foreach (var p in new[] { c.melange, c.avec })
                    foreach (var i in ingredients) if (i.Points(p) > 0 && !string.IsNullOrEmpty(i.trait) && !traits.Contains(i.trait)) traits.Add(i.trait);
                break;
            }
            return traits;
        }

        // La race du veau (null : pas de mélange, ou ces deux races ne donnent rien).
        public RaceBovin Croiser(RaceBovin a, RaceBovin b, (ProprieteMelange, ProprieteMelange)? paire)
        {
            if (a == b) return a;
            if (paire == null) return null;
            var (une, autre) = paire.Value;
            foreach (var c in croisements)
                if (((c.a == a && c.b == b) || (c.a == b && c.b == a)) && ((c.melange == une && c.avec == autre) || (c.melange == autre && c.avec == une))) return c.veau;
            return null;
        }
    }
}
