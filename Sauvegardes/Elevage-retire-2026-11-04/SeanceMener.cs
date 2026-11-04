using UnityEngine;

namespace Ranch
{
    // La SÉANCE DE TRAVAIL EN MAIN, le mini-jeu de la compétence Mener (Benjamin, 2026-10-29) : dans le rond de débourrage, le joueur fait des tours avec le
    // cheval mené à la longe sans le lâcher. Parfois le cheval tire sur la longe (MenerEnMain) : au joueur de faire attention à la distance (se rapprocher)
    // pour qu'elle ne tombe pas ; l'écran vibre et le cheval le montre (tête haute, il recule). Le reste (fiche, manches, paliers, attente, recommencement,
    // image) : la base, SeanceElevage.
    //  - Une manche : `dureeManche` (10 s) de MARCHE avec le cheval ; le temps ne court que pendant que le joueur marche et n'est pas collé au cheval.
    //  - Raté : la longe tombée ou lâchée, le cheval ou le joueur sorti du rond, ou la manche trop longue (`dureeMaxManche`, en temps réel).
    // Réglages sur le rond (RondDebourrage > Travail En Main).
    public class SeanceMener : SeanceElevage
    {
        [System.Serializable]
        public class Reglages : ReglagesSeance
        {
            [Tooltip("Secondes de marche avec le cheval, sans perdre la longe, pour réussir une manche.")]
            [Range(2f, 60f)] public float dureeManche = 10f;
            [Tooltip("Le joueur marche (le temps de la manche court) au-dessus de cette vitesse (m/s).")]
            [Range(0.1f, 2f)] public float vitesseMarche = 0.5f;
            [Tooltip("Durée maximale d'une manche, en temps réel (s) : rester planté ne la fait pas réussir.")]
            [Range(10f, 300f)] public float dureeMaxManche = 60f;
        }

        public override CompetenceDeBase Competence => CompetenceDeBase.Mener;
        protected override string ObjectifDeManche => "Marcher avec le cheval sans le lâcher";

        public static string Refus(Cheval cheval, Mains mains) => RefusDe(cheval, mains, CompetenceDeBase.Mener);
        public static SeanceMener Preparer(Cheval cheval, Mains mains) => PreparerDe<SeanceMener>(cheval, mains);
        public static SeanceMener Lancer(Cheval cheval, Mains mains) => LancerDe<SeanceMener>(cheval, mains);

        Reglages r;
        Longe longe;
        float debutManche, marche, vitesseJoueur;
        Vector3 joueurAvant;
        bool joueurConnu;

        protected override ReglagesSeance ReglagesDe(RondDebourrage rond) => r = rond.TravailEnMain ?? new Reglages();

        protected override void CommencerManche()
        {
            Progression = 0f;
            marche = 0f;
            debutManche = Time.time;
            longe = Cheval.Longe;
        }

        void SuivreVitesse(float dt)
        {
            Vector3 p = mains.Joueur.transform.position;
            if (joueurConnu && dt > 0f) vitesseJoueur = Mathf.Lerp(vitesseJoueur, Vector3.ProjectOnPlane(p - joueurAvant, Vector3.up).magnitude / dt, 1f - Mathf.Exp(-10f * dt));
            joueurAvant = p;
            joueurConnu = true;
        }

        protected override void SuivreHorsManche(float dt) => SuivreVitesse(dt);

        protected override Faute SuivreManche(float dt, out bool reussie)
        {
            reussie = false;
            SuivreVitesse(dt);
            if (!longe || Cheval.Longe != longe || !longe.Tenue) return Faute.LongeTombee;
            if (Time.time - debutManche > r.dureeMaxManche) return Faute.TropLong;
            // Le temps de la manche court pendant que le joueur marche avec le cheval.
            // Pas collé au cheval (MenerEnMain.TropPres : il recule, et ce temps ne compte pas : sinon, collé, la corde n'était jamais tendue et on gagnait à coup sûr).
            // Ni quand le cheval l'ENTRAÎNE (il tire, la corde tendue, le joueur glisse vers lui à 0,7 m/s) : ce n'est pas le joueur qui marche, et la manche
            // se validait toute seule pendant qu'il se faisait tirer (Benjamin, 2026-10-30).
            if (vitesseJoueur > r.vitesseMarche && !Cheval.MenerEnMain.TropPres && !Cheval.MenerEnMain.Entraine) marche += dt;
            Progression = Mathf.Clamp01(marche / r.dureeManche);
            reussie = Progression >= 1f;
            return Faute.Aucune;
        }
    }
}
