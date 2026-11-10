using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La mémoire des PNJ (Docs/Pnj.md, 3.2 et 3.5 ; 2026-11-09, demande de Benjamin : « il faut que le commerçant se souvienne de qui
    // il a parlé, des missions faites avec le joueur »). Pour chaque PNJ (son identifiant, celui de sa fiche) :
    //  - des SOUVENIRS : une clé (« rencontre_joueur », « livraison_foin »…), le jour et l'heure de la dernière fois, combien de fois,
    //    une importance de 0 à 1. Un souvenir s'efface après joursDeMemoire × importance jours (1 = jamais oublié) ;
    //  - une RELATION avec le joueur : confiance, respect, peur (de -100 à 100). Le joueur ne voit jamais ces chiffres.
    // Les dialogues (Yarn Spinner) la lisent et l'écrivent ; les événements (étape 6) l'écriront aussi.
    // Données de la partie : ToJson / DepuisJson pour la sauvegarde (à brancher sur Sauvegarde avec l'accord de Benjamin).
    public static class MemoirePnj
    {
        [Serializable]
        public class Souvenir
        {
            public string cle;
            public int jour;
            public float heure;
            public int fois;
            [Range(0f, 1f)] public float importance;
        }

        [Serializable]
        public class Memoire
        {
            public string pnj;
            public List<Souvenir> souvenirs = new List<Souvenir>();
            public float confiance, respect, peur;

            public Souvenir Trouver(string cle) => souvenirs.Find(s => s.cle == cle);
        }

        [Serializable]
        class Tout { public List<Memoire> memoires = new List<Memoire>(); }

        // Jours de jeu au bout desquels un souvenir d'importance 0,5 est oublié : 15 (importance 1 : jamais).
        public static float joursDeMemoire = 30f;

        static readonly Dictionary<string, Memoire> memoires = new Dictionary<string, Memoire>();
        static Temps temps;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RemettreAZero() { memoires.Clear(); temps = null; joursDeMemoire = 30f; }

        // Change à chaque souvenir ou relation modifiés (pour les panneaux de lecture).
        public static int Version { get; private set; }

        public static Memoire De(string pnj)
        {
            if (string.IsNullOrEmpty(pnj)) pnj = "?";
            if (!memoires.TryGetValue(pnj, out var m)) memoires[pnj] = m = new Memoire { pnj = pnj };
            return m;
        }

        static (int jour, float heure) Maintenant()
        {
            if (!temps) temps = UnityEngine.Object.FindAnyObjectByType<Temps>();
            return temps ? (temps.Jour, temps.Heure) : (1, 0f);
        }

        // Il retient (ou se rappelle à nouveau) ce souvenir ; l'importance ne fait que monter.
        public static void Retenir(string pnj, string cle, float importance = 0.5f)
        {
            var m = De(pnj);
            var s = m.Trouver(cle);
            if (s == null) m.souvenirs.Add(s = new Souvenir { cle = cle });
            var (jour, heure) = Maintenant();
            s.jour = jour;
            s.heure = heure;
            s.fois++;
            s.importance = Mathf.Max(s.importance, Mathf.Clamp01(importance));
            Version++;
        }

        public static void Oublier(string pnj, string cle)
        {
            if (De(pnj).souvenirs.RemoveAll(s => s.cle == cle) > 0) Version++;
        }

        // Vrai s'il s'en souvient encore (pas effacé par le temps).
        public static bool Souvient(string pnj, string cle)
        {
            var s = De(pnj).Trouver(cle);
            if (s == null) return false;
            if (s.importance >= 1f) return true;
            return JoursDepuis(s) <= joursDeMemoire * s.importance;
        }

        public static int Fois(string pnj, string cle) => Souvient(pnj, cle) ? De(pnj).Trouver(cle).fois : 0;

        // Jours de jeu depuis la dernière fois (-1 : aucun souvenir).
        public static int JoursDepuis(string pnj, string cle)
        {
            var s = De(pnj).Trouver(cle);
            return s == null ? -1 : JoursDepuis(s);
        }

        static int JoursDepuis(Souvenir s) => Maintenant().jour - s.jour;

        public enum Sentiment { Confiance, Respect, Peur }

        public static float Relation(string pnj, Sentiment quoi)
        {
            var m = De(pnj);
            return quoi == Sentiment.Confiance ? m.confiance : quoi == Sentiment.Respect ? m.respect : m.peur;
        }

        public static void ChangerRelation(string pnj, Sentiment quoi, float ecart)
        {
            var m = De(pnj);
            switch (quoi)
            {
                case Sentiment.Confiance: m.confiance = Mathf.Clamp(m.confiance + ecart, -100f, 100f); break;
                case Sentiment.Respect: m.respect = Mathf.Clamp(m.respect + ecart, -100f, 100f); break;
                case Sentiment.Peur: m.peur = Mathf.Clamp(m.peur + ecart, -100f, 100f); break;
            }
            Version++;
        }

        // Ce qu'il sait, en clair (panneau de lecture, signalement [F11]).
        public static string Resume(string pnj)
        {
            var m = De(pnj);
            var lignes = new List<string> { $"confiance {m.confiance:0}, respect {m.respect:0}, peur {m.peur:0}" };
            foreach (var s in m.souvenirs)
                lignes.Add($"{s.cle} : {s.fois} fois, dernière jour {s.jour} à {Temps.FormatHeure(s.heure)}, importance {s.importance:0.##}" +
                           (Souvient(pnj, s.cle) ? "" : " (oublié)"));
            return string.Join("\n", lignes);
        }

        public static string ToJson()
        {
            var tout = new Tout();
            tout.memoires.AddRange(memoires.Values);
            return JsonUtility.ToJson(tout);
        }

        public static void DepuisJson(string json)
        {
            memoires.Clear();
            if (string.IsNullOrEmpty(json)) return;
            var tout = JsonUtility.FromJson<Tout>(json);
            if (tout?.memoires != null)
                foreach (var m in tout.memoires) memoires[m.pnj] = m;
            Version++;
        }
    }
}
