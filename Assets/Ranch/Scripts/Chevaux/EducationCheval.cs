using UnityEngine;

namespace Ranch
{
    // Les quatre compétences d'un cheval de compétition. Voir Docs/Education.md. (Saut prend la place du cow sense, retiré le 2026-11-04 : le travail du bétail, c'est le ranch,
    // pas la compétition ; même place dans le tableau.)
    public enum CompetenceCompetition { Saut, ArretGlisse, Sprint }

    // L'éducation d'un cheval, pour l'instant vers la compétition : un NIVEAU (0 à 100) par compétence. Sans éducation, le cheval fait le mouvement
    // maladroitement ; la qualité du mouvement suit le niveau (voir Cheval.QualiteGlisse). À `Seuil`, la compétence est « acquise » : c'est ce que
    // l'acheteur vérifiera. Quand les quatre sont acquises, c'est un cheval de compétition.
    //
    // Le niveau ne monte QUE pendant une SÉANCE, lancée depuis la fiche du cheval (FicheCheval) : une compétence, `manchesParSeance` manches sur la piste
    // de l'exercice ; il en faut `manchesAReussir` de réussies (3 sur 3) pour que la séance soit bonne. L'objectif s'écrit à gauche (Objectifs). À la fin, le niveau monte (par réussite, par échec, plus un
    // bonus si la séance est bonne) et le cheval se fatigue : trop fatigué, il ne fait pas de séance, il doit se reposer.
    // Ajouté au cheval à la première séance ou dès qu'on le monte (pas besoin de le poser sur le prefab) ; non sauvegardé, comme le cheval.
    public class EducationCheval : MonoBehaviour
    {
        const int Nombre = 3;

        // Une compétence est acquise, maîtrisée, à 100 % : rien avant (Benjamin, 2026-11-05 : il n'y a pas de 70 %).
        const float Seuil = 100f;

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
        [Tooltip("Niveau de chaque compétence (dans l'ordre : saut, arrêt glissé, sprint).")]
        [SerializeField] float[] niveaux = new float[Nombre];
        [Tooltip("Niveau de désensibilisation (cheval de particulier) : à 100, plus rien ne lui fait peur.")]
        [SerializeField, Range(0f, 100f)] float desensibilisation;
        [Tooltip("Niveau de « Tenir la corde » (cheval de particulier) : acquise, il tient la bête prise au lasso quand le cavalier descend.")]
        [SerializeField, Range(0f, 100f)] float tenirCorde;
        [Tooltip("Niveau de « Diriger le troupeau » (cheval de particulier) : acquise, il pousse les vraies bêtes de plus loin.")]
        [SerializeField, Range(0f, 100f)] float troupeau;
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
            if (niveaux == null) niveaux = new float[Nombre];
            // Une compétence de plus ou de moins : les niveaux déjà acquis restent.
            else if (niveaux.Length != Nombre) System.Array.Resize(ref niveaux, Nombre);
        }

        void Update()
        {
            if (fatigue > 0f) fatigue = Mathf.Max(0f, fatigue - recuperationParMinute * Temps.MinutesEcoulees);
            SuivreLieu();
            // Tombé ou descendu en pleine course : elle est ratée.
            if (EnSeance && cheval && cheval.Sprint.EnCourse && !cheval.EnSelle) cheval.Sprint.Abandonner(cheval);
        }

        // ───── Les niveaux ─────

        public float Niveau(CompetenceCompetition c) => niveaux[(int)c];
        public void PoserNiveau(CompetenceCompetition c, float niveau) => niveaux[(int)c] = Mathf.Clamp(niveau, 0f, 100f);

        // Plus le cheval est éduqué, mieux il fait le mouvement : « Qualité » 0 (aucune éducation : maladroit) à 1 (acquise : parfait). Il ne refuse
        // jamais (règle du refus retirée le 2026-10-28 : la phase d'éducation est à refaire).
        public float Qualite(CompetenceCompetition c) => Mathf.Clamp01(niveaux[(int)c] / Seuil);

        public bool Acquise(CompetenceCompetition c) => niveaux[(int)c] >= Seuil;
        public float Fatigue => fatigue;
        // Le débogage : reposé d'un coup.
        public void Reposer() => fatigue = 0f;
        public int EssaisParSeance => Manches;
        // Le sprint : une séance, c'est une course (ses deux tours, sa chance).
        int Manches => seanceCompetence == CompetenceCompetition.Sprint ? 1 : manchesParSeance;
        public int ReussitesVisees => manchesAReussir;

        // Toutes les compétences : un cheval de compétition.
        public bool EstDeCompetition
        {
            get
            {
                for (int i = 0; i < Nombre; i++)
                    if (niveaux[i] < Seuil) return false;
                return true;
            }
        }

        public static string Nom(CompetenceCompetition c) => c switch
        {
            CompetenceCompetition.Saut => "Saut",
            CompetenceCompetition.ArretGlisse => "Arrêt glissé",
            _ => "Sprint",
        };

        // À quoi sert chaque compétence, sur la fiche : ce qu'elle apporte au cheval, jamais une touche.
        public static string Description(CompetenceCompetition c) => c switch
        {
            CompetenceCompetition.Saut => "Il saute plus haut et se reçoit mieux.",
            CompetenceCompetition.ArretGlisse => "Au galop, il s'arrête en glissant, droit et sur une belle distance.",
            _ => "Il galope plus vite, jusqu'à 20 % de plus.",
        };
        public const string DescriptionDesensibilisation = "Il reste calme face aux bruits forts, même tout près.";
        public const string DescriptionCorde = "Il tient la corde d'une bête prise au lasso, et te laisse les mains libres.";
        public const string DescriptionTroupeau = "Il pousse les bêtes de plus loin pour les rabattre.";

        // ───── Les séances ─────

        public bool EnSeance { get; private set; }
        public bool EnSeancePour(CompetenceCompetition c) => EnSeance && !EnParticulier && seanceCompetence == c;
        // Une séance d'une compétence de particulier.
        bool EnParticulier => EnDesensibilisation || EnCorde || EnTroupeau;
        // Une séance est en cours, pour une autre compétence que celle-ci (y compris celles du particulier).
        public bool EnAutreSeanceQue(CompetenceCompetition c) => EnSeance && !EnSeancePour(c);
        public CompetenceCompetition Competence => seanceCompetence;
        public int Essais => essais;
        public int ReussitesDeLaSeance => reussitesSeance;

        // Lance une séance ; faux (avec la raison) si le cheval est trop fatigué ou déjà en séance.
        public bool DemarrerSeance(CompetenceCompetition c, out string refus)
        {
            refus = null;
            if (EnSeance) refus = "Une séance est déjà en cours";
            else if (fatigue > fatigueMax) refus = "Le cheval est trop fatigué : laisse-le se reposer";
            else if (c == CompetenceCompetition.Saut && !TrouverObstacle()) refus = "Il n'y a pas d'obstacle ici";
            else if (c == CompetenceCompetition.Sprint && Carriere.Tous.Count == 0) refus = "Il n'y a pas de carrière ici";
            if (refus != null) return false;
            EnSeance = true;
            seanceCompetence = c;
            essais = reussitesSeance = 0;
            resultatsManches.Clear();
            bilan = null;
            if (c == CompetenceCompetition.Sprint)
            {
                if (!cheval) cheval = GetComponent<Cheval>();
                cheval.Sprint.Commencer(Carriere.Tous[0]);
            }
            // D'abord, où aller (Benjamin, 2026-11-02 : « il faut indiquer là où le joueur doit aller ») ; l'objectif des manches vient une fois arrivé.
            surLePlace = !LieuDeLExercice() && !obstacleSeance && c != CompetenceCompetition.Sprint;
            if (surLePlace) EcrireObjectif();
            else Objectifs.Ajouter(ObjLieu, TexteLieu(c));
            return true;
        }

        // Abandon : rien n'est gagné, rien n'est perdu.
        public void AnnulerSeance()
        {
            EnSeance = false;
            if (EnDesensibilisation)
            {
                EnDesensibilisation = false;
                if (!cheval) cheval = GetComponent<Cheval>();
                cheval.Desensibilisation.Arreter();
                return;
            }
            if (EnCorde)
            {
                EnCorde = false;
                if (!cheval) cheval = GetComponent<Cheval>();
                cheval.SeanceCorde.Arreter();
                return;
            }
            if (EnTroupeau)
            {
                EnTroupeau = false;
                if (!cheval) cheval = GetComponent<Cheval>();
                cheval.SeanceTroupeau.Arreter();
                return;
            }
            LacherObstacle();
            ArreterCourse();
            Objectifs.Retirer(ObjLieu);
            Objectifs.Retirer(ObjSeance);
        }

        // ───── La désensibilisation (cheval de particulier) ─────

        public const string NomDesensibilisation = "Désensibilisation";
        public float NiveauDesensibilisation => desensibilisation;
        // La sauvegarde (ChevalSauvegarde).
        public void Sauver(ChevalSauve s)
        {
            s.niveaux = (float[])niveaux.Clone();
            s.desensibilisation = desensibilisation;
            s.tenirCorde = tenirCorde;
            s.troupeau = troupeau;
            s.fatigue = fatigue;
            s.seance = -1;
            if (!EnSeance) return;
            if (!cheval) cheval = GetComponent<Cheval>();
            if (EnDesensibilisation) { s.seance = 10; (s.seanceA, s.seanceB) = cheval.Desensibilisation.Avancee; }
            else if (EnCorde) { s.seance = 11; (s.seanceA, s.seanceB) = cheval.SeanceCorde.Avancee; }
            else if (EnTroupeau) { s.seance = 12; (s.seanceA, s.seanceTemps) = cheval.SeanceTroupeau.Avancee; }
            else
            {
                s.seance = (int)seanceCompetence;
                s.seanceA = essais;
                s.seanceB = reussitesSeance;
                s.manches = resultatsManches.ToArray();
            }
        }

        // La séance sauvegardée reprend (après Restaurer, le cheval à sa place) : le joueur retourne sur le lieu, son avancée est gardée.
        public void ReprendreSeance(ChevalSauve s, Mains mains)
        {
            if (s.seance < 0 || EnSeance) return;
            if (!cheval) cheval = GetComponent<Cheval>();
            float fatigueAvant = fatigue;
            fatigue = 0f;   // (la séance était déjà commencée : la fatigue ne la refuse pas)
            string refus = null;
            bool ok;
            switch (s.seance)
            {
                case 10:
                    ok = DemarrerDesensibilisation(out refus);
                    if (ok) cheval.Desensibilisation.Reprendre(s.seanceA, s.seanceB);
                    break;
                case 11:
                    ok = mains && DemarrerCorde(mains, out refus);
                    if (!mains) refus = "pas de joueur";
                    if (ok) cheval.SeanceCorde.Reprendre(s.seanceA, s.seanceB);
                    break;
                case 12:
                    ok = DemarrerTroupeau(out refus);
                    if (ok) cheval.SeanceTroupeau.Reprendre(s.seanceA, s.seanceTemps);
                    break;
                default:
                    ok = s.seance < Nombre && DemarrerSeance((CompetenceCompetition)s.seance, out refus);
                    if (s.seance >= Nombre) refus = "séance inconnue";
                    if (ok)
                    {
                        essais = s.seanceA;
                        reussitesSeance = s.seanceB;
                        resultatsManches.Clear();
                        if (s.manches != null) resultatsManches.AddRange(s.manches);
                        if (surLePlace) EcrireObjectif();
                    }
                    break;
            }
            fatigue = fatigueAvant;
            if (!ok) Debug.LogWarning($"Ranch : sauvegarde : la séance de {cheval.name} ne reprend pas : {refus}.", this);
        }

        public void Restaurer(ChevalSauve s)
        {
            if (s.niveaux != null) for (int i = 0; i < niveaux.Length && i < s.niveaux.Length; i++) niveaux[i] = Mathf.Clamp(s.niveaux[i], 0f, 100f);
            desensibilisation = Mathf.Clamp(s.desensibilisation, 0f, 100f);
            tenirCorde = Mathf.Clamp(s.tenirCorde, 0f, 100f);
            troupeau = Mathf.Clamp(s.troupeau, 0f, 100f);
            fatigue = Mathf.Clamp(s.fatigue, 0f, 100f);
        }

        public void PoserDesensibilisation(float niveau) => desensibilisation = Mathf.Clamp(niveau, 0f, 100f);
        public bool DesensibilisationAcquise => desensibilisation >= Seuil;
        // Ce qui reste de sa peur : 1 sans éducation, 0 à 100 %.
        public float PartPeur => 1f - desensibilisation / 100f;
        public bool EnDesensibilisation { get; private set; }

        // ───── Une seule spécialisation par cheval (règle de Benjamin, 2026-11-02) ─────

        public enum Specialisation { Competition, Particulier }

        // La spécialisation que le cheval quitterait pour celle-ci, s'il y a des compétences commencées ou acquises (son nom, comme l'onglet de la fiche) ; null : rien à perdre, pas de question à poser.
        public string SpecialisationQuittee(Specialisation voulue)
        {
            if (voulue == Specialisation.Competition) return desensibilisation > 0f || tenirCorde > 0f || troupeau > 0f ? "Particulier" : null;
            foreach (float niveau in niveaux)
                if (niveau > 0f) return "Compétition";
            return null;
        }

        // Il passe à cette spécialisation : toutes les compétences de l'autre sont effacées, et une séance en cours est abandonnée.
        public void ChangerDeSpecialisation(Specialisation voulue)
        {
            if (EnSeance) AnnulerSeance();
            if (voulue == Specialisation.Particulier) System.Array.Clear(niveaux, 0, niveaux.Length);
            else desensibilisation = tenirCorde = troupeau = 0f;
        }

        // Lance la séance : les objets sont posés dans la carrière ; faux (avec la raison) si elle ne peut pas commencer.
        public bool DemarrerDesensibilisation(out string refus)
        {
            refus = null;
            if (EnSeance) refus = "Une séance est déjà en cours";
            else if (fatigue > fatigueMax) refus = "Le cheval est trop fatigué : laisse-le se reposer";
            else if (Carriere.Tous.Count == 0) refus = "Il n'y a pas de carrière ici";
            if (refus != null) return false;
            if (!cheval) cheval = GetComponent<Cheval>();
            EnSeance = EnDesensibilisation = true;
            bilan = null;
            var ici = Carriere.Contenant(cheval.transform.position);
            cheval.Desensibilisation.Commencer(ici ? ici : Carriere.Tous[0], Palier(desensibilisation));
            return true;
        }

        // Ses séances déjà réussies à ce niveau, pour durcir la suivante ; à 100 %, on reste à la difficulté de la dernière.
        static int Palier(float niveau, int seances = SeancesEnSerie) => Mathf.Min(seances - 1, Mathf.FloorToInt(niveau * seances / 100f + 0.001f));

        // La séance est finie (SeanceDesensibilisation).
        public void TerminerDesensibilisation(bool reussie, int faits, int total)
        {
            TerminerParticulier(NomDesensibilisation, ref desensibilisation, reussie, faits, total);
            EnDesensibilisation = false;
        }

        // 3 séances réussies = 100 % (sauf `seances` plus court) ; une séance ratée n'apporte rien.
        void TerminerParticulier(string nom, ref float niveau, bool reussie, int faits, int total, int seances = SeancesEnSerie)
        {
            bool avant = niveau >= Seuil;
            float gain = reussie ? 100f / seances : 0f;
            niveau = Mathf.Min(100f, niveau + gain);
            if (niveau > 99.9f) niveau = 100f;
            fatigue = Mathf.Min(100f, fatigue + fatigueParSeance);
            bilan = $"{(reussie ? "Bonne séance" : "Séance difficile")} : {faits} sur {total}. {nom} +{gain:0} (niveau {niveau:0} %)."
                    + (!avant && niveau >= Seuil ? " Compétence acquise !" : "") + " Le cheval est fatigué.";
            finBilan = Time.time + 12f;
            EnSeance = false;
        }

        // ───── Tenir la corde (cheval de particulier) ─────

        public const string NomCorde = "Tenir la corde";
        public float NiveauCorde => tenirCorde;
        public void PoserCorde(float niveau) => tenirCorde = Mathf.Clamp(niveau, 0f, 100f);
        public bool CordeAcquise => tenirCorde >= Seuil;
        public bool EnCorde { get; private set; }

        // Lance la séance : le faux taureau est posé dans la carrière ; faux (avec la raison) si elle ne peut pas commencer.
        public bool DemarrerCorde(Mains mains, out string refus)
        {
            refus = null;
            if (EnSeance) refus = "Une séance est déjà en cours";
            else if (fatigue > fatigueMax) refus = "Le cheval est trop fatigué : laisse-le se reposer";
            else if (Carriere.Tous.Count == 0) refus = "Il n'y a pas de carrière ici";
            else if (!mains.Inventaire.APlace) refus = "Inventaire plein";
            if (refus != null) return false;
            if (!cheval) cheval = GetComponent<Cheval>();
            EnSeance = EnCorde = true;
            bilan = null;
            var ici = Carriere.Contenant(cheval.transform.position);
            cheval.SeanceCorde.Commencer(cheval, mains, ici ? ici : Carriere.Tous[0], Palier(tenirCorde));
            return true;
        }

        public void TerminerCorde(bool reussie, int faites, int total)
        {
            TerminerParticulier(NomCorde, ref tenirCorde, reussie, faites, total);
            EnCorde = false;
        }

        // ───── Diriger le troupeau (cheval de particulier) ─────

        public const string NomTroupeau = "Diriger le troupeau";
        // 2 séances suffisent pour celle-ci (Benjamin, 2026-11-05).
        const int SeancesTroupeau = 2;
        public float NiveauTroupeau => troupeau;
        public void PoserTroupeau(float niveau) => troupeau = Mathf.Clamp(niveau, 0f, 100f);
        public bool TroupeauAcquis => troupeau >= Seuil;
        public bool EnTroupeau { get; private set; }

        // Lance la séance : les ballons et l'enclos sont posés dans la carrière ; faux (avec la raison) si elle ne peut pas commencer.
        public bool DemarrerTroupeau(out string refus)
        {
            refus = null;
            if (EnSeance) refus = "Une séance est déjà en cours";
            else if (fatigue > fatigueMax) refus = "Le cheval est trop fatigué : laisse-le se reposer";
            else if (Carriere.Tous.Count == 0) refus = "Il n'y a pas de carrière ici";
            if (refus != null) return false;
            if (!cheval) cheval = GetComponent<Cheval>();
            EnSeance = EnTroupeau = true;
            bilan = null;
            var ici = Carriere.Contenant(cheval.transform.position);
            cheval.SeanceTroupeau.Commencer(cheval, ici ? ici : Carriere.Tous[0], Palier(troupeau, SeancesTroupeau));
            return true;
        }

        public void TerminerTroupeau(bool reussie, int faits, int total)
        {
            TerminerParticulier(NomTroupeau, ref troupeau, reussie, faits, total, SeancesTroupeau);
            EnTroupeau = false;
        }

        // ───── La séance de saut ─────

        // L'obstacle du saut : le plus haut de la scène (le vertical) ; sa barre est posée à ce que le cheval peut passer à son niveau, et brille.
        const float ArriveeObstacle = 20f;
        const int SeancesEnSerie = 3;
        // Les paliers acquis d'une compétence en série : ses séances réussies.
        public int Paliers(CompetenceCompetition c) => Mathf.FloorToInt(Niveau(c) * SeancesEnSerie / 100f + 0.001f);
        ObstacleSaut obstacleSeance;

        bool TrouverObstacle()
        {
            if (!cheval) cheval = GetComponent<Cheval>();
            ObstacleSaut plusHaut = null;
            foreach (var obstacle in ObstacleSaut.Tous)
                if (obstacle && (!plusHaut || obstacle.HauteurBarre > plusHaut.HauteurBarre)) plusHaut = obstacle;
            obstacleSeance = plusHaut;
            if (!obstacleSeance || !cheval) return false;
            obstacleSeance.PoserHauteur(cheval.BarreDeSeance);
            obstacleSeance.Surligner(1f);
            return true;
        }

        void LacherObstacle()
        {
            if (!obstacleSeance) return;
            obstacleSeance.RemettreHauteur();
            obstacleSeance.Surligner(0f);
            obstacleSeance = null;
        }

        // Un saut jugé (Cheval.JugerLeSaut) : sur l'obstacle de la séance, c'est une manche.
        public void JugerSaut(ObstacleSaut obstacle, bool sansToucher)
        {
            if (EnSeancePour(CompetenceCompetition.Saut) && surLePlace && obstacle == obstacleSeance) Enregistrer(sansToucher);
        }

        // Le sprint : une course finie (CourseSprint) est une manche.
        public void JugerCourse(bool reussie)
        {
            if (EnSeancePour(CompetenceCompetition.Sprint)) Enregistrer(reussie);
        }

        void ArreterCourse()
        {
            if (!cheval) cheval = GetComponent<Cheval>();
            if (cheval) cheval.Sprint.Arreter();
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
            CompetenceCompetition.Saut => "Aller à l'obstacle, dans la carrière",
            CompetenceCompetition.Sprint => "Se placer sur la ligne de départ",
            _ => "Aller à la carrière",
        };

        // La piste de l'exercice de la séance (null : aucune dans la scène, pas d'objectif de lieu).
        ExerciceArretGlisse LieuDeLExercice() =>
            seanceCompetence == ExerciceArretGlisse.Competence && ExerciceArretGlisse.Toutes.Count > 0 ? ExerciceArretGlisse.Toutes[0] : null;

        void SuivreLieu()
        {
            if (!EnSeance || surLePlace || EnParticulier) return;
            var piste = LieuDeLExercice();
            if (!cheval) cheval = GetComponent<Cheval>();
            if (piste && !(cheval && cheval.EnSelle && piste.Contient(cheval.transform.position, MargeArrivee))) return;
            if (obstacleSeance && !(cheval && cheval.EnSelle && Vector3.Distance(cheval.transform.position, obstacleSeance.PiedDeLaBarre) < ArriveeObstacle)) return;
            if (seanceCompetence == CompetenceCompetition.Sprint && !(cheval && cheval.Sprint.AuDepart)) return;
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
            CompetenceCompetition.Saut => "Sauter l'obstacle sans toucher la barre",
            CompetenceCompetition.Sprint => "Faire les deux tours de piste aux allures demandées",
            _ => $"Réussir le {Nom(c).ToLowerInvariant()}",
        };

        void EcrireObjectif()
        {
            var points = new System.Text.StringBuilder();
            for (int i = 0; i < Manches; i++)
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
            // Le saut et le sprint (Benjamin, 2026-11-04) : les manches se réussissent d'affilée : une erreur finit la séance.
            bool enSerie = seanceCompetence == CompetenceCompetition.Saut || seanceCompetence == CompetenceCompetition.Sprint;
            if (essais < Manches && !(enSerie && !reussi)) return resultat;

            int rates = essais - reussitesSeance;
            bool bonne = reussitesSeance >= Mathf.Min(manchesAReussir, Manches);
            // L'objectif : coché si la séance est réussie, sinon en rouge avec le compte.
            if (bonne) Objectifs.Cocher(ObjSeance);
            else Objectifs.Echouer(ObjSeance, $"{reussitesSeance} réussie{(reussitesSeance > 1 ? "s" : "")} sur {essais}");
            float gain = reussitesSeance * gainParReussite + rates * gainParEchec + (bonne ? bonusSeanceBonne : 0f);
            // Trois séances réussies, et la compétence est à 100 % ; une séance ratée n'apporte rien.
            if (enSerie) gain = bonne ? 100f / SeancesEnSerie : 0f;
            bool avant = Acquise(seanceCompetence);
            niveaux[(int)seanceCompetence] = Mathf.Min(100f, niveaux[(int)seanceCompetence] + gain);
            fatigue = Mathf.Min(100f, fatigue + fatigueParSeance);
            string titre = bonne ? "Bonne séance" : "Séance difficile";
            bilan = $"{titre} : {reussitesSeance} réussi{(reussitesSeance > 1 ? "s" : "")} sur {essais}. {Nom(seanceCompetence)} +{gain:0} (niveau {niveaux[(int)seanceCompetence]:0} %)."
                    + (!avant && Acquise(seanceCompetence) ? " Compétence acquise !" : "")
                    + " Le cheval est fatigué.";
            finBilan = Time.time + 12f;
            EnSeance = false;
            LacherObstacle();
            ArreterCourse();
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
