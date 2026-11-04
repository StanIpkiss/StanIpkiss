using UnityEngine;

namespace Ranch
{
    // Les quatre compétences d'un cheval de compétition (le western : reining et cutting). Voir Docs/Education.md.
    public enum CompetenceCompetition { CowSense, ArretGlisse, Spin, Rollback }

    // Les compétences de base, celles de tout cheval monté (Benjamin, 2026-10-29) : l'OBÉISSANCE (sa bonne volonté en selle : sans elle, il râle et casse son
    // allure) et le SAUT (sans lui, il saute bas, maladroitement, et accroche la barre). Elles montent sans séance : en le montant, en sautant.
    // MENER (Benjamin, 2026-10-29) : mené à la longe, sans elle, il se plante, ne s'arrête pas quand le joueur s'arrête, râle et tire la tête (MenerEnMain) ;
    // elle monte par les séances de travail en main dans le rond (SeanceMener). Toujours ajouter à la fin (l'ordre est celui du tableau).
    public enum CompetenceDeBase { Obeissance, Saut, Mener }
    // L'onglet AMÉLIORATION de la fiche (Benjamin, 2026-10-30) : amener le cheval au maximum de ses capacités. Pour l'instant : le saut (sa hauteur max).
    public enum Amelioration { Saut }

    // L'éducation d'un cheval, pour l'instant vers la compétition : un NIVEAU (0 à 100) par compétence. Sans éducation, le cheval fait le mouvement
    // maladroitement ; la qualité du mouvement suit le niveau (voir Cheval.QualiteGlisse). À `seuil`, la compétence est « acquise » : c'est ce que
    // l'acheteur vérifiera. Quand les quatre sont acquises, c'est un cheval de compétition.
    //
    // Le niveau ne monte QUE pendant une SÉANCE, lancée depuis la fiche du cheval (FicheCheval) : une compétence, `manchesParSeance` manches sur la piste
    // de l'exercice ; il en faut `manchesAReussir` de réussies (3 sur 3) pour que la séance soit bonne. L'objectif s'écrit à gauche (Objectifs). À la fin, le niveau monte (par réussite, par échec, plus un
    // bonus si la séance est bonne) et le cheval se fatigue : trop fatigué, il ne fait pas de séance, il doit se reposer.
    // Ajouté au cheval à la première séance ou dès qu'on le monte (pas besoin de le poser sur le prefab) ; non sauvegardé, comme le cheval.
    // Plus deux compétences de BASE (CompetenceDeBase : obéissance, saut), qui montent sans séance (Cheval s'en sert en selle et au saut).
    public class EducationCheval : MonoBehaviour
    {
        const int Nombre = 4, NombreDeBase = 3, NombreAmeliorations = 1;

        [Tooltip("Niveau (0-100) à partir duquel une compétence est acquise.")]
        [SerializeField, Range(1f, 100f)] float seuil = 70f;
        [Tooltip("Niveau (0-100) que chaque compétence d'ÉLEVAGE (Mener, Obéissance, Saut) doit atteindre pour que le cheval soit élevé. Pas élevé : pas d'éducation " +
                 "(la section ÉDUCATION de la fiche est grisée, « Cheval non élevé »).")]
        [SerializeField, Range(0f, 100f)] float niveauEleve = 70f;

        // Benjamin, 2026-11-02 : « 3 manches sur 3 pour réussir » (avant : 5 essais dont 3 réussis). Champs renommés exprès : les anciennes valeurs
        // enregistrées sur les chevaux (5, 6…) ne s'appliquent plus.
        [Header("Séances")]
        [Tooltip("Manches dans une séance.")]
        [SerializeField, Min(1)] int manchesParSeance = 3;
        [Tooltip("Manches réussies pour que la séance soit bonne (3 sur 3 : toutes).")]
        [SerializeField, Min(1)] int manchesAReussir = 3;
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
        [Tooltip("Niveau de chaque compétence de base (dans l'ordre : obéissance, saut, mener). Un cheval qui vient d'être débourré ou acheté : 0, il est au plus bas.")]
        [SerializeField] float[] niveauxDeBase = new float[NombreDeBase];
        [Tooltip("Niveau de chaque amélioration (0-100, dans l'ordre : saut). 0 : au plus bas ; 100 : au maximum de ses capacités (le saut : sa hauteur max, sur Cheval).")]
        [SerializeField] float[] niveauxAmelioration = new float[NombreAmeliorations];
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
            // Une compétence de base de plus : le tableau s'allonge sans perdre les niveaux déjà là.
            if (niveauxDeBase == null) niveauxDeBase = new float[NombreDeBase];
            else if (niveauxDeBase.Length != NombreDeBase) System.Array.Resize(ref niveauxDeBase, NombreDeBase);
            if (niveauxAmelioration == null) niveauxAmelioration = new float[NombreAmeliorations];
            else if (niveauxAmelioration.Length != NombreAmeliorations) System.Array.Resize(ref niveauxAmelioration, NombreAmeliorations);
        }

        // ───── Les améliorations (onglet Amélioration ; leurs séances : SeanceAmeliorationSaut) ─────

        public float Niveau(Amelioration a) => niveauxAmelioration[(int)a];
        public void PoserNiveau(Amelioration a, float niveau) => niveauxAmelioration[(int)a] = Mathf.Clamp(niveau, 0f, 100f);
        public void Progresser(Amelioration a, float gain) { if (gain > 0f) niveauxAmelioration[(int)a] = Mathf.Min(100f, niveauxAmelioration[(int)a] + gain); }
        public static string Nom(Amelioration a) => "Saut";
        float[] attentesAmelioration = new float[NombreAmeliorations];
        public float AttenteRestante(Amelioration a) => attentesAmelioration[(int)a];
        public void Attendre(Amelioration a, float minutes) => attentesAmelioration[(int)a] = Mathf.Max(attentesAmelioration[(int)a], minutes);
        public void AnnulerAttente(Amelioration a) => attentesAmelioration[(int)a] = 0f;

        // ───── Les compétences de base (sans séance) ─────

        public float Niveau(CompetenceDeBase c) => niveauxDeBase[(int)c];
        // 0 (au plus bas : il fait tout, mais mal) à 1 (acquise).
        public float Qualite(CompetenceDeBase c) => Mathf.Clamp01(niveauxDeBase[(int)c] / seuil);
        public bool Acquise(CompetenceDeBase c) => niveauxDeBase[(int)c] >= seuil;
        // 0 à 1 sur tout le niveau (100 : parfait), pas jusqu'au seuil : Mener (Benjamin, 2026-10-29 : le cheval ne se laisse vraiment diriger qu'à 100 %).
        public float Maitrise(CompetenceDeBase c) => Mathf.Clamp01(niveauxDeBase[(int)c] / 100f);

        // Le cheval apprend un peu (en le montant, en sautant) : pas de séance, pas de fatigue.
        public void Progresser(CompetenceDeBase c, float gain)
        {
            if (gain <= 0f) return;
            niveauxDeBase[(int)c] = Mathf.Min(100f, niveauxDeBase[(int)c] + gain);
        }

        public static string Nom(CompetenceDeBase c) => c switch
        {
            CompetenceDeBase.Obeissance => "Obéissance",
            CompetenceDeBase.Saut => "Saut",
            _ => "Mener",
        };

        // L'attente après une séance réussie (Benjamin, 2026-10-30 : « une fois une compétence finie, il y a un temps où le joueur ne pourra pas recommencer »),
        // en minutes de jeu réelles (pause comprise : elle ne court pas) ; la fiche du box l'affiche. Non sauvegardée.
        float[] attentesDeBase = new float[NombreDeBase];
        public float AttenteRestante(CompetenceDeBase c) => attentesDeBase[(int)c];
        public void Attendre(CompetenceDeBase c, float minutes) => attentesDeBase[(int)c] = Mathf.Max(attentesDeBase[(int)c], minutes);
        // Débogage (Ranch > Débogage > Élevage) : plus d'attente, et un niveau posé directement.
        public void AnnulerAttente(CompetenceDeBase c) => attentesDeBase[(int)c] = 0f;
        public void PoserNiveau(CompetenceDeBase c, float niveau) => niveauxDeBase[(int)c] = Mathf.Clamp(niveau, 0f, 100f);

        // Élevé : toutes les compétences d'ÉLEVAGE à `niveauEleve`. Sinon, pas d'éducation (Benjamin, 2026-10-30 : « s'il n'a pas élevé le cheval, évidemment
        // il ne peut pas faire les compétences »).
        public bool Eleve
        {
            get
            {
                for (int i = 0; i < NombreDeBase; i++)
                    if (niveauxDeBase[i] < niveauEleve) return false;
                return true;
            }
        }

        void Update()
        {
            if (fatigue > 0f) fatigue = Mathf.Max(0f, fatigue - recuperationParMinute * Temps.MinutesEcoulees);
            for (int i = 0; i < attentesDeBase.Length; i++)
                if (attentesDeBase[i] > 0f) attentesDeBase[i] = Mathf.Max(0f, attentesDeBase[i] - Temps.MinutesEcoulees);
            for (int i = 0; i < attentesAmelioration.Length; i++)
                if (attentesAmelioration[i] > 0f) attentesAmelioration[i] = Mathf.Max(0f, attentesAmelioration[i] - Temps.MinutesEcoulees);
            SuivreLieu();
        }

        // ───── Les niveaux ─────

        public float Niveau(CompetenceCompetition c) => niveaux[(int)c];
        public void PoserNiveau(CompetenceCompetition c, float niveau) => niveaux[(int)c] = Mathf.Clamp(niveau, 0f, 100f);

        // Plus le cheval est éduqué, mieux il fait le mouvement : « Qualité » 0 (aucune éducation : maladroit) à 1 (acquise : parfait). Il ne refuse
        // jamais (règle du refus retirée le 2026-10-28 : la phase d'éducation est à refaire).
        public float Qualite(CompetenceCompetition c) => Mathf.Clamp01(niveaux[(int)c] / seuil);

        public float Seuil => seuil;
        public bool Acquise(CompetenceCompetition c) => niveaux[(int)c] >= seuil;
        public float Fatigue => fatigue;
        public int EssaisParSeance => manchesParSeance;
        public int ReussitesVisees => manchesAReussir;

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
            if (!Eleve) refus = "Cheval non élevé";
            else if (EnSeance) refus = "Une séance est déjà en cours";
            else if (fatigue > fatigueMax) refus = "Le cheval est trop fatigué : laisse-le se reposer";
            if (refus != null) return false;
            EnSeance = true;
            seanceCompetence = c;
            essais = reussitesSeance = 0;
            resultatsManches.Clear();
            bilan = null;
            // D'abord, où aller (Benjamin, 2026-11-02 : « il faut indiquer là où le joueur doit aller ») ; l'objectif des manches vient une fois arrivé.
            surLePlace = !LieuDeLExercice();
            if (surLePlace) EcrireObjectif();
            else Objectifs.Ajouter(ObjLieu, TexteLieu(c));
            return true;
        }

        // Abandon : rien n'est gagné, rien n'est perdu.
        public void AnnulerSeance()
        {
            EnSeance = false;
            Objectifs.Retirer(ObjLieu);
            Objectifs.Retirer(ObjSeance);
        }

        // ───── Où aller ─────

        const string ObjLieu = "seance.lieu";
        // Arrivé à moins de ça (m) de la piste, monté : l'objectif du lieu est fait.
        const float MargeArrivee = 6f;
        bool surLePlace;
        Cheval cheval;

        static string TexteLieu(CompetenceCompetition c) => c switch
        {
            CompetenceCompetition.ArretGlisse => "Aller à la piste d'arrêt glissé, dans la carrière",
            _ => "Aller à la carrière",
        };

        // La piste de l'exercice de la séance (null : aucune dans la scène, pas d'objectif de lieu).
        ExerciceArretGlisse LieuDeLExercice() =>
            seanceCompetence == ExerciceArretGlisse.Competence && ExerciceArretGlisse.Toutes.Count > 0 ? ExerciceArretGlisse.Toutes[0] : null;

        void SuivreLieu()
        {
            if (!EnSeance || surLePlace) return;
            var piste = LieuDeLExercice();
            if (!cheval) cheval = GetComponent<Cheval>();
            if (piste && !(cheval && cheval.EnSelle && piste.Contient(cheval.transform.position, MargeArrivee))) return;
            surLePlace = true;
            Objectifs.Cocher(ObjLieu);
            EcrireObjectif();
        }

        // L'objectif de la séance, à gauche (Objectifs, règle du 2026-10-30), suivi d'un point par manche comme les séances d'élevage : vert réussie,
        // rouge ratée, blanc en cours, gris à faire.
        const string ObjSeance = "seance.competition";
        readonly System.Collections.Generic.List<bool> resultatsManches = new System.Collections.Generic.List<bool>();

        static string ObjectifDe(CompetenceCompetition c) => c switch
        {
            CompetenceCompetition.ArretGlisse => "Réussir l'arrêt glissé dans la zone dorée",
            _ => $"Réussir le {Nom(c).ToLowerInvariant()}",
        };

        void EcrireObjectif()
        {
            var points = new System.Text.StringBuilder();
            for (int i = 0; i < manchesParSeance; i++)
            {
                string couleur = i < resultatsManches.Count ? (resultatsManches[i] ? "#5DF05D" : "#FF594D") : i == resultatsManches.Count ? "#FFFFFF" : "#FFFFFF55";
                points.Append($" <color={couleur}><size=180%><voffset=-0.12em>•</voffset></size></color>");
            }
            Objectifs.Ajouter(ObjSeance, ObjectifDe(seanceCompetence) + points);
        }

        // Une manche de la séance (réussie ou non) ; à la fin de la séance, le niveau monte, le cheval se fatigue, et le bilan est donné.
        public ResultatEssai Enregistrer(bool reussi)
        {
            essais++;
            if (reussi) reussitesSeance++;
            resultatsManches.Add(reussi);
            EcrireObjectif();
            var resultat = new ResultatEssai { essai = essais, reussites = reussitesSeance };
            if (essais < manchesParSeance) return resultat;

            int rates = essais - reussitesSeance;
            bool bonne = reussitesSeance >= manchesAReussir;
            // L'objectif : coché si la séance est réussie, sinon en rouge avec le compte.
            if (bonne) Objectifs.Cocher(ObjSeance);
            else Objectifs.Echouer(ObjSeance, $"{reussitesSeance} réussie{(reussitesSeance > 1 ? "s" : "")} sur {essais}");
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

        // Ce qui s'affiche en bas pendant qu'on monte : le bilan, un moment après la séance (null : rien). La séance en cours est dans l'objectif, à gauche
        // (la ligne « Séance : … essai 2/5 » du bas est retirée le 2026-11-02).
        public string TexteSeance => !EnSeance && bilan != null && Time.time < finBilan ? bilan : null;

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
