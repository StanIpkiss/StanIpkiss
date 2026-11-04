using UnityEngine;

namespace Ranch
{
    // La séance de SAUT (Benjamin, 2026-10-30 : « de base le cheval ne peut pas sauter ; pour sauter il faut acquérir la compétence. Un mini-jeu dans la carrière
    // où il faut sauter la rambarde sans la toucher ; touchée, elle tombe et il doit recommencer ; il a droit à 2 erreurs ; s'il rate, il recommence à la
    // prochaine session »). Préparée depuis la fiche du cheval (box, ou pancarte de la carrière), elle démarre quand le joueur est MONTÉ sur ce cheval dans la
    // carrière.
    //  - Une manche = sauter le vertical (l'obstacle le plus haut, un cerne jaune au sol devant lui) sans toucher la barre (Cheval.SautJuge). Barre touchée
    //    (sautée trop bas, ou prise sans sauter), ou manche trop longue : une ERREUR, la barre est remise et la manche se refait. 3 manches réussies : la
    //    compétence passe au palier suivant (30 / 70 / 100). Une 3e erreur : séance ratée, et le temps d'attente court quand même.
    //  - Pendant la séance, le cheval peut sauter (hors séance, seulement une fois le Saut acquis : Cheval.PeutSauter).
    // Le reste (fiche, manches, paliers, attente, objectifs) : la base, SeanceElevage. Réglages sur la carrière (Carriere > Saut).
    public class SeanceSaut : SeanceElevage
    {
        [System.Serializable]
        public class Reglages : ReglagesSeance
        {
            [Tooltip("Erreurs permises dans une séance (barre touchée, manche trop longue) ; une de plus, la séance est ratée.")]
            [Range(0, 5)] public int erreursPermises = 2;
            [Tooltip("Secondes au plus pour sauter (une manche plus longue compte comme une erreur).")]
            [Range(10f, 180f)] public float dureeMaxManche = 60f;
            [Tooltip("Rayon (m) du cerne jaune au sol, au pied de la barre à sauter.")]
            [Range(0.5f, 4f)] public float rayonCerne = 2.2f;
            [Tooltip("Amélioration du saut (onglet Amélioration, SeanceAmeliorationSaut) : % gagnés par séance réussie sans faute (25 : 4 séances pour atteindre " +
                     "sa hauteur max).")]
            [Range(1f, 100f)] public float gainAmelioration = 25f;
        }

        public override CompetenceDeBase Competence => CompetenceDeBase.Saut;
        protected override string ObjectifDeManche => "Sauter la barre sans la toucher";
        protected override string TexteDepart => "Entrer dans la carrière, à cheval";
        protected override int ErreursPermises => r != null ? r.erreursPermises : 2;
        protected override bool ErreursComptees => true;
        protected override bool AnneauVisible => false;
        // Benjamin, 2026-10-30 : « pour pouvoir acquérir la compétence de saut, il faut Mener et Obéissance à 100 % ; sinon il ne peut pas la faire ».
        protected override bool PrerequisOk() => PrerequisSaut(Cheval);
        public static bool PrerequisSaut(Cheval cheval) => cheval && cheval.Education.Niveau(CompetenceDeBase.Mener) >= 100f
                                                           && cheval.Education.Niveau(CompetenceDeBase.Obeissance) >= 100f;

        public static string Refus(Cheval cheval, Mains mains)
        {
            if (Courante) return "Une séance est en cours";
            if (!PrerequisSaut(cheval)) return "Il faut d'abord Mener et Obéissance";
            if (AttenteDe(cheval, CompetenceDeBase.Saut) > 0f) return "Il se repose";
            return MonteDansLaCarriere(cheval, mains) ? null : "Il faut le monter dans la carrière";
        }
        public static SeanceSaut Preparer(Cheval cheval, Mains mains) => PreparerDe<SeanceSaut>(cheval, mains);
        public static SeanceSaut Lancer(Cheval cheval, Mains mains) => LancerDe<SeanceSaut>(cheval, mains);

        // Le joueur est en selle sur ce cheval, dans une carrière.
        public static bool MonteDansLaCarriere(Cheval cheval, Mains mains) =>
            cheval && mains && cheval.EnSelle && mains.Monture == cheval && Carriere.Contenant(cheval.transform.position);

        Carriere carriere;
        protected Reglages r;
        protected ObstacleSaut obstacle;
        float debutManche;
        bool attendreBarre, juge, franchi;
        public ObstacleSaut Obstacle => obstacle;
        // Pour le banc.
        public string Etat => $"jugé {juge}, franchi {franchi}, attendre la barre {attendreBarre}, manche commencée à {debutManche:F1} s (maintenant {Time.time:F1})";
        public int Franchis { get; private set; }

        protected override ReglagesSeance ReglagesDe(RondDebourrage rond) => null;
        protected override bool PretADemarrer() => MonteDansLaCarriere(Cheval, mains);
        protected override bool PeutLancer() => MonteDansLaCarriere(Cheval, mains);
        protected override void FixerLieu()
        {
            carriere = Carriere.Contenant(Cheval.transform.position);
            r = carriere ? carriere.Saut : new Reglages();
            R = r;
            obstacle = carriere ? carriere.Obstacle : null;
            Cheval.SautJuge += QuandSautJuge;
        }
        protected override bool LieuValide => carriere && obstacle;
        // Sortir de la carrière (sauter la lice, Benjamin 2026-10-30 : « saut de la clôture, ça a pris en compte un mauvais point ») n'est PAS une faute et ne
        // finit pas la séance : la manche attend qu'il revienne (SuivreManche). Seule la barre touchée est une faute.
        protected override bool DansLeLieu(Vector3 p) => carriere;
        protected override bool PretARecommencer() => MonteDansLaCarriere(Cheval, mains);
        protected override void MontrerRelance(bool montrer) { }

        void QuandSautJuge(ObstacleSaut o, bool sansToucher)
        {
            // Seulement pendant une manche (pas pendant la pause entre deux) : un saut ne compte que pour la manche où il est fait.
            if (o != obstacle || attendreBarre || EnPause || Terminee || EnAttente) return;
            // Seulement LA barre de la séance (Benjamin, 2026-10-30 : « j'ai sauté la barrière du terrain et il compte ça ; il faut que ce soit la barrière du
            // saut ») : parti et arrivé dans la carrière, près de la barre, de part et d'autre d'elle, la barre debout au départ.
            Vector3 depart = Cheval.DepartDuSaut, arrivee = Cheval.transform.position, pied = obstacle.PiedDeLaBarre;
            bool pres = Vector3.Distance(Flat(depart), Flat(pied)) < 7f && Vector3.Distance(Flat(arrivee), Flat(pied)) < 7f;
            bool dedans = carriere.Contient(depart) && carriere.Contient(arrivee);
            bool parDessus = obstacle.EstFranchiPar(depart, arrivee);
            if (!pres || !dedans || !parDessus)
            {
                Debug.Log($"Ranch : saut PAS compté pour la séance ({o.name}) : près de la barre {pres}, dans la carrière {dedans}, par-dessus {parDessus}.");
                return;
            }
            Debug.Log($"Ranch : saut compté pour la séance : {o.name}, sans toucher {sansToucher}, parti à {Vector3.Distance(Flat(depart), Flat(pied)):F1} m de la barre.");
            juge = true;
            franchi = sansToucher;
            if (sansToucher) Franchis++;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        protected override void CommencerManche()
        {
            Progression = 0f;
            debutManche = Time.time;
            juge = franchi = false;
            // La barre tombée à la manche d'avant : on attend qu'elle soit remise.
            attendreBarre = obstacle && obstacle.Tombee;
        }

        // Ce qu'il faut sauter (Benjamin, 2026-10-30 : « il faut un feedback de quelle rambarde il faut sauter ») : pendant toute la séance, la barre pulse en
        // jaune vif et le cerne jaune est au sol à son pied.
        void Signaler()
        {
            if (!obstacle) return;
            MontrerCerne(obstacle.PiedDeLaBarre, r.rayonCerne);
            obstacle.Surligner(0.55f + 0.45f * Mathf.Sin(Time.time * 5f));
        }

        protected override void SuivreHorsManche(float dt) => Signaler();

        protected override Faute SuivreManche(float dt, out bool reussie)
        {
            reussie = false;
            Signaler();
            // Le cavalier par terre (une chute : le cheval a percuté la lice…) : ce n'est PAS une erreur, seule la barre touchée en est une (Benjamin,
            // 2026-10-30). La manche attend qu'il remonte, et son temps repart de zéro.
            // Pareil s'il est sorti de la carrière : la manche attend qu'il revienne.
            if (!Cheval.EnSelle || mains.Monture != Cheval || !carriere.Contient(Cheval.transform.position))
            {
                debutManche = Time.time;
                juge = false;
                return Faute.Aucune;
            }
            if (attendreBarre)
            {
                if (obstacle.Tombee) return Faute.Aucune;
                attendreBarre = false;
                debutManche = Time.time;
            }
            if (juge)
            {
                reussie = franchi;
                return franchi ? Faute.Aucune : Faute.BarreTouchee;
            }
            // Prise sans sauter : elle tombe aussi.
            if (obstacle.Tombee) return Faute.BarreTouchee;
            if (Time.time - debutManche > r.dureeMaxManche) return Faute.TropLong;
            return Faute.Aucune;
        }

        // Entre deux manches, le signal reste ; la séance finie, il s'éteint (et la barre revient à sa hauteur).
        protected override void Arreter()
        {
            if (!Terminee) return;
            MontrerCerne(null, 0f);
            if (obstacle) { obstacle.Surligner(0f); obstacle.RemettreHauteur(); }
        }

        protected override void OnDestroy()
        {
            if (obstacle) { obstacle.Surligner(0f); obstacle.RemettreHauteur(); }
            if (Cheval) Cheval.SautJuge -= QuandSautJuge;
            base.OnDestroy();
        }
    }
}
