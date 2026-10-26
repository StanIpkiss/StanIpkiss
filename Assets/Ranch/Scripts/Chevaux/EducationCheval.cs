using UnityEngine;

namespace Ranch
{
    // Les quatre compétences d'un cheval de compétition (le western : reining et cutting). Voir Docs/Education.md.
    public enum CompetenceCompetition { CowSense, ArretGlisse, Spin, Rollback }

    // L'éducation d'un cheval, pour l'instant vers la compétition : un NIVEAU (0 à 100) par compétence. Sans éducation, le cheval fait le mouvement
    // maladroitement ; la qualité du mouvement suit le niveau (voir Cheval.QualiteGlisse). À `seuil`, la compétence est « acquise » : c'est ce que
    // l'acheteur vérifiera. Quand les quatre sont acquises, c'est un cheval de compétition.
    //
    // Le niveau ne monte QUE pendant une SÉANCE, lancée depuis la fiche du cheval (FicheCheval) : une compétence, `essaisParSeance` essais sur la piste
    // de l'exercice ; il en faut `reussitesVisees` de réussis pour que la séance soit bonne. À la fin, le niveau monte (par réussite, par échec, plus un
    // bonus si la séance est bonne) et le cheval se fatigue : trop fatigué, il ne fait pas de séance, il doit se reposer.
    // Ajouté au cheval à la première séance (pas besoin de le poser sur le prefab) ; non sauvegardé, comme le cheval.
    public class EducationCheval : MonoBehaviour
    {
        const int Nombre = 4;

        [Tooltip("Niveau (0-100) à partir duquel une compétence est acquise.")]
        [SerializeField, Range(1f, 100f)] float seuil = 70f;

        [Header("Un cheval qui n'est pas éduqué")]
        [Tooltip("Chance (0 à 1) qu'un cheval sans aucune éducation refuse le mouvement demandé ; elle baisse avec le niveau et tombe à 0 quand la compétence est acquise.")]
        [SerializeField, Range(0f, 1f)] float refusMaximum = 0.7f;

        [Header("Séances")]
        [Tooltip("Essais dans une séance.")]
        [SerializeField, Min(1)] int essaisParSeance = 5;
        [Tooltip("Essais réussis pour que la séance soit bonne.")]
        [SerializeField, Min(1)] int reussitesVisees = 3;
        [Tooltip("Niveau gagné par essai réussi, et par essai raté (on apprend un peu en essayant), en fin de séance.")]
        [SerializeField, Min(0f)] float gainParReussite = 10f;
        [SerializeField, Min(0f)] float gainParEchec = 2f;
        [Tooltip("Niveau gagné en plus quand la séance est bonne.")]
        [SerializeField, Min(0f)] float bonusSeanceBonne = 8f;

        [Header("Fatigue")]
        [Tooltip("Fatigue (0-100) ajoutée par une séance.")]
        [SerializeField, Min(0f)] float fatigueParSeance = 35f;
        [Tooltip("Au-dessus de cette fatigue, le cheval refuse une séance.")]
        [SerializeField, Range(0f, 100f)] float fatigueMax = 65f;
        [Tooltip("Fatigue perdue par minute de jeu, au repos.")]
        [SerializeField, Min(0f)] float recuperationParMinute = 2.5f;

        [Header("État (modifiable en Play pour tester)")]
        [Tooltip("Niveau de chaque compétence (dans l'ordre : cow sense, arrêt glissé, spin, rollback).")]
        [SerializeField] float[] niveaux = new float[Nombre];
        [SerializeField, Range(0f, 100f)] float fatigue;

        // La séance en cours (pas sauvegardée).
        CompetenceCompetition seanceCompetence;
        int essais, reussitesSeance;
        string bilan;
        float finBilan;

        public struct ResultatEssai
        {
            public int essai, reussites;
            public bool termine;
            public string bilan;
        }

        void Awake() => Verifier();
        void OnValidate() => Verifier();

        void Verifier()
        {
            if (niveaux == null || niveaux.Length != Nombre) niveaux = new float[Nombre];
        }

        void Update()
        {
            if (fatigue > 0f) fatigue = Mathf.Max(0f, fatigue - recuperationParMinute * Temps.MinutesEcoulees);
        }

        // ───── Les niveaux ─────

        public float Niveau(CompetenceCompetition c) => niveaux[(int)c];

        // LA RÈGLE de toutes les compétences (arrêt glissé, puis spin, rollback, cow sense) : plus le cheval est éduqué, mieux il fait le mouvement
        // et moins il refuse. « Qualité » : 0 (aucune éducation : maladroit, refuse souvent) à 1 (acquise : parfait, ne refuse plus).
        public float Qualite(CompetenceCompetition c) => Mathf.Clamp01(niveaux[(int)c] / seuil);

        // La chance (0 à 1) que le cheval refuse ce mouvement maintenant.
        public float ChanceDeRefus(CompetenceCompetition c) => refusMaximum * Mathf.Pow(1f - Qualite(c), 1.5f);

        // Un cheval jamais éduqué (sans composant) : toutes les chances de refuser.
        public const float ChanceDeRefusSansEducation = 0.7f;
        public float Seuil => seuil;
        public bool Acquise(CompetenceCompetition c) => niveaux[(int)c] >= seuil;
        public float Fatigue => fatigue;
        public int EssaisParSeance => essaisParSeance;
        public int ReussitesVisees => reussitesVisees;

        // Les quatre compétences : un cheval de compétition.
        public bool EstDeCompetition
        {
            get
            {
                for (int i = 0; i < Nombre; i++)
                    if (niveaux[i] < seuil) return false;
                return true;
            }
        }

        public static string Nom(CompetenceCompetition c) => c switch
        {
            CompetenceCompetition.CowSense => "Cow sense",
            CompetenceCompetition.ArretGlisse => "Arrêt glissé",
            CompetenceCompetition.Spin => "Spin",
            _ => "Rollback",
        };

        // ───── Les séances ─────

        public bool EnSeance { get; private set; }
        public bool EnSeancePour(CompetenceCompetition c) => EnSeance && seanceCompetence == c;
        public CompetenceCompetition Competence => seanceCompetence;
        public int Essais => essais;
        public int ReussitesDeLaSeance => reussitesSeance;

        // Lance une séance ; faux (avec la raison) si le cheval est trop fatigué ou déjà en séance.
        public bool DemarrerSeance(CompetenceCompetition c, out string refus)
        {
            refus = null;
            if (EnSeance) refus = "Une séance est déjà en cours";
            else if (fatigue > fatigueMax) refus = "Le cheval est trop fatigué : laisse-le se reposer";
            if (refus != null) return false;
            EnSeance = true;
            seanceCompetence = c;
            essais = reussitesSeance = 0;
            bilan = null;
            return true;
        }

        // Abandon : rien n'est gagné, rien n'est perdu.
        public void AnnulerSeance() => EnSeance = false;

        // Un essai de la séance (réussi ou non) ; à la fin de la séance, le niveau monte, le cheval se fatigue, et le bilan est donné.
        public ResultatEssai Enregistrer(bool reussi)
        {
            essais++;
            if (reussi) reussitesSeance++;
            var resultat = new ResultatEssai { essai = essais, reussites = reussitesSeance };
            if (essais < essaisParSeance) return resultat;

            int rates = essais - reussitesSeance;
            bool bonne = reussitesSeance >= reussitesVisees;
            float gain = reussitesSeance * gainParReussite + rates * gainParEchec + (bonne ? bonusSeanceBonne : 0f);
            bool avant = Acquise(seanceCompetence);
            niveaux[(int)seanceCompetence] = Mathf.Min(100f, niveaux[(int)seanceCompetence] + gain);
            fatigue = Mathf.Min(100f, fatigue + fatigueParSeance);
            string titre = bonne ? "Bonne séance" : "Séance difficile";
            bilan = $"{titre} : {reussitesSeance} réussi{(reussitesSeance > 1 ? "s" : "")} sur {essais}. {Nom(seanceCompetence)} +{gain:0} (niveau {niveaux[(int)seanceCompetence]:0} %)."
                    + (!avant && Acquise(seanceCompetence) ? " Compétence acquise !" : "")
                    + " Le cheval est fatigué.";
            finBilan = Time.time + 12f;
            EnSeance = false;
            resultat.termine = true;
            resultat.bilan = bilan;
            return resultat;
        }

        // Ce qui s'affiche pendant qu'on monte : la séance en cours, ou son bilan un moment après (null : rien).
        public string TexteSeance
        {
            get
            {
                if (EnSeance)
                    return $"Séance : {Nom(seanceCompetence)}    essai {essais + 1}/{essaisParSeance}    réussis {reussitesSeance}/{reussitesVisees}";
                return bilan != null && Time.time < finBilan ? bilan : null;
            }
        }

        // Les lignes affichées avec le cheval qu'on vise : seulement ce qui est entamé (rien pour un cheval qu'on n'a pas éduqué).
        public string Resume
        {
            get
            {
                if (EstDeCompetition) return "Cheval de compétition";
                string texte = "";
                for (int i = 0; i < Nombre; i++)
                {
                    var c = (CompetenceCompetition)i;
                    if (niveaux[i] <= 0f) continue;
                    texte += (texte.Length > 0 ? "\n" : "") + (Acquise(c) ? $"{Nom(c)} : acquis" : $"{Nom(c)} : {niveaux[i]:0} %");
                }
                return texte;
            }
        }
    }
}
