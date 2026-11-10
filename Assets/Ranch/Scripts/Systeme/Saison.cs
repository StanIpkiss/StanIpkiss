using System;
using UnityEngine;

namespace Ranch
{
    public enum SaisonDuJeu { Printemps, Ete, Automne, Hiver }

    // La saison du jeu : une seule horloge, déduite des jours écoulés (Temps), rien à sauvegarder. Elle donne à tous les shaders, d'un coup, le poids de
    // chaque saison (_SaisonPoids : x printemps, y été, z automne, w hiver ; leur somme fait 1) et passe de l'une à l'autre en douceur.
    // Chaque asset décide seul de ce qu'il fait de la saison (comme les bruits pour les bêtes) : personne ne vise un arbre depuis ici.
    // Lire : Saison.Actuelle, Saison.Poids ; s'abonner : Saison.Changee. Sans objet Saison dans la scène, les shaders retombent sur l'été.
    // Réglages (2026-11-08) : section « Saisons et vent » de ReglagesRanch (jours par saison, saison de départ, durée du passage, saison montrée
    // dans l'éditeur) ; les champs ci-dessous ne servent que si aucun ReglagesRanch n'est chargé. L'horloge (Temps) est trouvée seule si elle
    // n'est pas reliée (sur la carte, elle ne l'était pas : la saison ne changeait jamais d'elle-même). Hors Play, la saison de l'éditeur.
    [ExecuteAlways]
    public class Saison : MonoBehaviour
    {
        static readonly int IdPoids = Shader.PropertyToID("_SaisonPoids");

        [Tooltip("Facultatif : trouvée seule si vide.")]
        [SerializeField] Temps temps;
        [Tooltip("Facultatif : les réglages chargés (ReglagesRanch.Charges) si vide.")]
        [SerializeField] ReglagesRanch reglages;
        [Tooltip("Seulement sans ReglagesRanch : la saison du jour 1.")]
        [SerializeField] SaisonDuJeu saisonDeDepart = SaisonDuJeu.Printemps;
        [Tooltip("Seulement sans ReglagesRanch : durée du passage d'une saison à la suivante (secondes).")]
        [SerializeField, Min(0.01f)] float dureeTransition = 4f;

        ReglagesRanch Reglages => reglages ? reglages : ReglagesRanch.Charges;
        SaisonDuJeu SaisonDeDepart => Reglages ? Reglages.saisonDeDepart : saisonDeDepart;
        float DureeTransition => Reglages ? Reglages.dureeTransitionSaison : dureeTransition;

        // Hors Play : les shaders montrent cette saison (ReglagesRanch.saisonDansEditeur), toute la scène d'un coup.
        public static void MontrerDansEditeur(SaisonDuJeu s)
        {
            if (Application.isPlaying) return;
            Shader.SetGlobalVector(IdPoids, Cible(s));
#if UNITY_EDITOR
            UnityEditor.SceneView.RepaintAll();
#endif
        }

        static Saison instance;
        int decalage;      // les saisons sautées à la main

        public static SaisonDuJeu Actuelle { get; private set; }
        public static Vector4 Poids { get; private set; } = new Vector4(0f, 1f, 0f, 0f);
        public static event Action<SaisonDuJeu> Changee;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reinitialiser()
        {
            instance = null;
            Changee = null;
        }

        // Passe à la saison suivante (essais ; le jeu, lui, suit les jours).
        public static void Suivante()
        {
            if (instance) instance.decalage++;
        }

        void OnEnable()
        {
            if (!Application.isPlaying)
            {
                MontrerDansEditeur(Reglages ? Reglages.saisonDansEditeur : SaisonDuJeu.Ete);
                return;
            }
            if (!temps) temps = FindAnyObjectByType<Temps>();
            instance = this;
            Actuelle = Voulue();
            Poids = Cible(Actuelle);
            Shader.SetGlobalVector(IdPoids, Poids);
        }

        void OnDisable()
        {
            if (!Application.isPlaying) return;
            if (instance == this) instance = null;
            Shader.SetGlobalVector(IdPoids, Vector4.zero);   // les shaders retombent sur l'été
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            var voulue = Voulue();
            if (voulue != Actuelle)
            {
                Actuelle = voulue;
                Debug.Log($"Saison : {voulue}");
                Changee?.Invoke(voulue);
            }
            Vector4 cible = Cible(Actuelle);
            if (Poids == cible) return;
            Poids = Vector4.MoveTowards(Poids, cible, Time.deltaTime / DureeTransition);
            Shader.SetGlobalVector(IdPoids, Poids);
        }

        SaisonDuJeu Voulue()
        {
            int ecoulees = temps && Reglages ? temps.JoursEcoules / Mathf.Max(1, Reglages.joursParSaison) : 0;
            return (SaisonDuJeu)(((int)SaisonDeDepart + ecoulees + decalage) % 4);
        }

        static Vector4 Cible(SaisonDuJeu s)
        {
            var v = Vector4.zero;
            v[(int)s] = 1f;
            return v;
        }
    }
}
