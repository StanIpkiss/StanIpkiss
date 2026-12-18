using UnityEngine;

namespace Ranch
{
    // L'horloge unique du ranch : tout ce qui évolue avec le temps lit DeltaMinutes ici (ou
    // Temps.MinutesEcoulees, pour ce qui n'a pas de lien vers elle) : toutes les durées et vitesses
    // des réglages sont en minutes réelles.
    // Elle tient aussi l'heure du jour (0 à 24) et le numéro du jour : une journée dure
    // reglages.minutesParJour minutes réelles.
    // Exécutée avant les autres scripts pour que DeltaMinutes soit à jour dans leur Update.
    [DefaultExecutionOrder(-100)]
    public class Temps : MonoBehaviour
    {
        [SerializeField] ReglagesRanch reglages;

        static Temps horloge;

        // Minutes réelles écoulées pendant cette frame.
        public float DeltaMinutes { get; private set; }

        // Les minutes de cette frame sur l'horloge de la scène (sans horloge : le temps réel, comme elle).
        public static float MinutesEcoulees => horloge ? horloge.DeltaMinutes : Time.deltaTime / 60f;

        // L'heure du jour, jusqu'à 24 (minuit, où elle reste bloquée jusqu'à ce qu'on dorme).
        public float Heure { get; private set; }
        public int Jour { get; private set; } = 1;
        // Le jour de jeu de l'horloge de la scène (sans horloge : 1).
        public static int JourActuel => horloge ? horloge.Jour : 1;
        // L'horloge de la scène (null sans horloge).
        public static Temps Horloge => horloge;
        public bool Minuit => Heure >= 24f;

        // Vrai : l'heure n'avance plus (le tutoriel la fige pour que les commerces restent ouverts).
        // Le reste du ranch continue de vivre.
        public bool HeureFigee { get; set; }

        public string HeureAffichee => Minuit ? "minuit" : FormatHeure(Heure);

        // « 06:30 » : le format de toutes les heures affichées (horloge, horaires des commerces).
        public static string FormatHeure(float heure) => $"{(int)heure:00}:{(int)(heure % 1f * 60f):00}";

        // Le nom d'un jour de jeu (2026-11-18, Benjamin : le jour 1 est un LUNDI ; une semaine de la dette finit un dimanche), en français
        // (traduit à l'affichage par Langue.T).
        static readonly string[] NomsDesJours = { "lundi", "mardi", "mercredi", "jeudi", "vendredi", "samedi", "dimanche" };
        public static string NomDuJour(int jour) => NomsDesJours[((Mathf.Max(1, jour) - 1) % 7)];

        // Les jours passés au ranch : une nuit = un jour (on commence au jour 1, aucun jour écoulé).
        public int JoursEcoules => Jour - 1;

        // « 1 an, 2 semaines et 3 jours » (7 jours par semaine, 365 par an).
        public static string Duree(int jours)
        {
            int ans = jours / 365, resteAnnee = jours % 365;
            int semaines = resteAnnee / 7, reste = resteAnnee % 7;
            var morceaux = new System.Collections.Generic.List<string>();
            if (ans > 0) morceaux.Add(Langue.T(ans == 1 ? "1 an" : $"{ans} ans"));
            if (semaines > 0) morceaux.Add(Langue.T(semaines == 1 ? "1 semaine" : $"{semaines} semaines"));
            if (reste > 0 || morceaux.Count == 0) morceaux.Add(Langue.T(reste <= 1 ? $"{reste} jour" : $"{reste} jours"));
            if (morceaux.Count == 1) return morceaux[0];
            return string.Join(", ", morceaux.GetRange(0, morceaux.Count - 1)) + Langue.T(" et ") + morceaux[morceaux.Count - 1];
        }

        void Awake()
        {
            if (horloge && horloge != this) Debug.LogWarning("Ranch : deux horloges (Temps) dans la scène, seule la dernière compte.", this);
            horloge = this;
            if (!reglages)
            {
                Debug.LogError("Ranch : Temps n'a pas de réglages (champ « Reglages » vide).", this);
                enabled = false;
                return;
            }
            Heure = reglages.heureDepart;
        }

        void OnDestroy()
        {
            if (horloge == this) horloge = null;
        }

        void Update()
        {
            DeltaMinutes = Time.deltaTime / 60f;
            if (HeureFigee) return;
            // À minuit l'horloge s'arrête : la journée ne continue qu'après une nuit dans le lit.
            // (Le reste du ranch, lui, continue de vivre : les bêtes ont toujours soif et faim.)
            Heure = Mathf.Min(Heure + DeltaMinutes * 24f / reglages.minutesParJour, 24f);
        }

        // La NUIT SAUTÉE (le joueur a dormi) : seulement Dormir(), jamais Restaurer (une partie chargée, un essai qui règle l'heure).
        // Les PNJ s'en servent pour se réveiller chez eux (2026-11-17, audit : ils prenaient tout saut d'horloge pour une nuit).
        public static event System.Action NuitSautee;

        // On dort jusqu'au matin du jour suivant.
        // Seule l'horloge saute : les bêtes, l'herbe, l'eau n'avancent pas pendant la nuit sautée.
        public void Dormir()
        {
            Jour++;
            Heure = reglages.heureReveil;
            NuitSautee?.Invoke();
        }

        // L'heure absolue du jeu (jour × 24 + heure) : celle des échéances. Sans horloge : 0 (rien n'arrive à échéance).
        public static float Maintenant => horloge ? horloge.Jour * 24f + horloge.Heure : 0f;

        // Les minutes réelles à jouer d'ici cette heure absolue, les nuits dormies de minuit au réveil (pendant ce temps-là, rien ne grandit).
        public static float MinutesJusqua(float heureAbsolue)
        {
            if (!horloge) return 0f;
            var r = horloge.reglages;
            int jour = Mathf.FloorToInt(heureAbsolue / 24f), nuits = jour - horloge.Jour;
            float heures = nuits <= 0 ? heureAbsolue - Maintenant
                : 24f - horloge.Heure + (nuits - 1) * (24f - r.heureReveil) + Mathf.Max(0f, heureAbsolue % 24f - r.heureReveil);
            return Mathf.Max(0f, heures) * r.minutesParJour / 24f;
        }

        public void Restaurer(int jour, float heure)
        {
            Jour = jour;
            Heure = Mathf.Clamp(heure, 0f, 24f);
        }
    }
}
