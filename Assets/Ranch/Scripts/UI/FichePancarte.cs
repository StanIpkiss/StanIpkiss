using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // La pancarte tenue en main : une planche verticale devant le joueur (enfant de la caméra),
    // avec un texte écrit dessus (canvas dans le monde) : le pâturage, ses bêtes sur le max,
    // puis les bêtes, quelques-unes à la fois : la molette fait défiler la liste. Pour un poulailler :
    // ses poules sur le max, les œufs dans les nids, ses mangeoires et abreuvoirs, puis les poules.
    public class FichePancarte : MonoBehaviour
    {
        [SerializeField] ReglagesRanch reglages;
        [Tooltip("La planche tenue en main (cachée quand on ne tient rien).")]
        [SerializeField] GameObject pancarteEnMain;
        [SerializeField] TMP_Text texte;
        [Tooltip("Nombre de bêtes écrites à la fois sur la pancarte.")]
        [SerializeField, Min(1)] int betesVisibles = 4;

        readonly List<Bovin> betes = new List<Bovin>();
        Paturage paturage;
        Poulailler poulailler;
        int premiere;

        void Awake() => pancarteEnMain.SetActive(false);

        public void Afficher(Paturage source)
        {
            paturage = source;
            poulailler = null;
            premiere = 0;
            pancarteEnMain.SetActive(true);
        }

        public void Afficher(Poulailler source)
        {
            poulailler = source;
            paturage = null;
            premiere = 0;
            pancarteEnMain.SetActive(true);
        }

        public void Cacher()
        {
            paturage = null;
            poulailler = null;
            pancarteEnMain.SetActive(false);
        }

        // La molette fait défiler une liste de « total » lignes (vers le bas : les suivantes).
        void Defiler(int total)
        {
            var souris = Mouse.current;
            if (souris != null)
            {
                float molette = souris.scroll.ReadValue().y;
                if (molette < 0f) premiere++;
                else if (molette > 0f) premiere--;
            }
            premiere = Mathf.Clamp(premiere, 0, Mathf.Max(0, total - betesVisibles));
        }

        // Toujours dans le même ordre à l'écran (celui de leur création).
        static readonly System.Comparison<Bovin> ParInstance = (a, b) => a.GetInstanceID().CompareTo(b.GetInstanceID());

        void Update()
        {
            if (poulailler)
            {
                EcrirePoulailler();
                return;
            }
            if (!paturage) return;
            // Les bêtes qui vivent ici (même celle qu'on mène au licol ou qui est dans la remorque).
            betes.Clear();
            for (int i = 0; i < Bovin.Toutes.Count; i++)
                if (Bovin.Toutes[i].Paturage == paturage) betes.Add(Bovin.Toutes[i]);
            betes.Sort(ParInstance);

            Defiler(betes.Count);

            string nom = paturage.NomAffiche;
            var lignes = new StringBuilder();
            lignes.Append($"<b>{char.ToUpper(nom[0])}{nom.Substring(1)}</b>\nNiveau {paturage.Niveau} · {paturage.Occupants} / {paturage.CapaciteBetes} bêtes\n");
            if (betes.Count == 0) lignes.Append("\n<i>Aucune bête.</i>");
            int fin = Mathf.Min(betes.Count, premiere + betesVisibles);
            if (betes.Count > betesVisibles)
                lignes.Append($"<size=13>{(premiere > 0 ? "▲ " : "")}{premiere + 1}–{fin} sur {betes.Count} · molette pour défiler{(fin < betes.Count ? " ▼" : "")}</size>\n");
            for (int i = premiere; i < fin; i++)
            {
                var bete = betes[i];
                bool male = bete.SexeBete == Bovin.Sexe.Taureau;
                string type = bete.EstAdulte ? (male ? "Taureau" : "Vache") : (male ? "Veau mâle" : "Veau femelle");
                int secondes = Mathf.CeilToInt(bete.MinutesAvantNaissance * 60f);
                lignes.Append($"\n<b>{bete.Nom}</b> · {type}\n");
                lignes.Append($"{bete.Poids:0} kg · {bete.AgeMois:0} mois · qualité {bete.Qualite:0} ({reglages.QualiteElevage(bete)})\n");
                if (secondes > 0) lignes.Append($"Pleine : naissance dans {secondes / 60}:{secondes % 60:00}\n");
            }
            texte.text = lignes.ToString();
        }

        // Le poulailler : ses poules sur le max, les œufs dans les nids, le niveau de chaque mangeoire et abreuvoir,
        // puis les poules, quelques-unes à la fois.
        void EcrirePoulailler()
        {
            var poules = poulailler.Poules;
            Defiler(poules.Count);
            var lignes = new StringBuilder();
            lignes.Append($"<b>Poulailler « {poulailler.name} »</b>\n{poulailler.NombreDePoules} / {poulailler.MaxPoules} poules · {poulailler.Oeufs} œufs dans les nids\n");
            var niveaux = new List<string>();
            foreach (var mangeoire in poulailler.Mangeoires)
                if (mangeoire) niveaux.Add($"mangeoire {Pourcent(mangeoire.Contenance > 0f ? mangeoire.Contenu.quantite / mangeoire.Contenance : 0f)}");
            foreach (var abreuvoir in poulailler.Abreuvoirs)
                if (abreuvoir) niveaux.Add($"abreuvoir {Pourcent(abreuvoir.Niveau)}");
            if (niveaux.Count > 0) lignes.Append($"<size=14>{string.Join(" · ", niveaux)}</size>\n");
            if (poules.Count == 0) lignes.Append("\n<i>Aucune poule.</i>");
            int fin = Mathf.Min(poules.Count, premiere + betesVisibles);
            if (poules.Count > betesVisibles)
                lignes.Append($"<size=13>{(premiere > 0 ? "▲ " : "")}{premiere + 1}–{fin} sur {poules.Count} · molette pour défiler{(fin < poules.Count ? " ▼" : "")}</size>\n");
            for (int i = premiere; i < fin; i++)
            {
                var poule = poules[i];
                if (!poule) continue;
                lignes.Append($"\n<b>{poule.Nom} {i + 1}</b> · {poule.Poids:0.0} kg · qualité {poule.Qualite:0}\n");
                lignes.Append($"faim {poule.Faim:0} · soif {poule.Soif:0} · santé {poule.Sante:0}\n");
            }
            texte.text = lignes.ToString();
        }

        static string Pourcent(float niveau) => $"{Mathf.RoundToInt(Mathf.Clamp01(niveau) * 100f)} %";
    }
}
