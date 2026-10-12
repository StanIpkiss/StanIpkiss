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
    // puis les bêtes, quelques-unes à la fois : la molette fait défiler la liste.
    public class FichePancarte : MonoBehaviour
    {
        [SerializeField] ReglagesRanch reglages;
        [Tooltip("La planche tenue en main (cachée quand on ne tient rien).")]
        [SerializeField] GameObject pancarteEnMain;
        [SerializeField] TMP_Text texte;
        [Tooltip("Nombre de bêtes écrites à la fois sur la pancarte.")]
        [SerializeField, Min(1)] int betesVisibles = 4;

        readonly List<Boeuf> betes = new List<Boeuf>();
        Paturage paturage;
        int premiere;

        void Awake() => pancarteEnMain.SetActive(false);

        public void Afficher(Paturage source)
        {
            paturage = source;
            premiere = 0;
            pancarteEnMain.SetActive(true);
        }

        public void Cacher()
        {
            paturage = null;
            pancarteEnMain.SetActive(false);
        }

        void Update()
        {
            if (!paturage) return;
            // Les bêtes qui vivent ici (même celle qu'on mène au licol ou qui est dans la remorque).
            betes.Clear();
            foreach (var bete in FindObjectsByType<Boeuf>(FindObjectsSortMode.InstanceID))
                if (bete.Paturage == paturage) betes.Add(bete);

            // La molette fait défiler la liste (vers le bas : les bêtes suivantes).
            int derniereDebut = Mathf.Max(0, betes.Count - betesVisibles);
            var souris = Mouse.current;
            if (souris != null)
            {
                float molette = souris.scroll.ReadValue().y;
                if (molette < 0f) premiere++;
                else if (molette > 0f) premiere--;
            }
            premiere = Mathf.Clamp(premiere, 0, derniereDebut);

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
                bool male = bete.SexeBete == Boeuf.Sexe.Taureau;
                string type = bete.EstAdulte ? (male ? "Taureau" : "Vache") : (male ? "Veau mâle" : "Veau femelle");
                int secondes = Mathf.CeilToInt(bete.MinutesAvantNaissance * 60f);
                lignes.Append($"\n<b>{bete.Nom}</b> · {type}\n");
                lignes.Append($"{bete.Poids:0} kg · {bete.AgeMois:0} mois · qualité {bete.Qualite:0} ({reglages.QualiteElevage(bete)})\n");
                if (secondes > 0) lignes.Append($"Pleine : naissance dans {secondes / 60}:{secondes % 60:00}\n");
            }
            texte.text = lignes.ToString();
        }
    }
}
