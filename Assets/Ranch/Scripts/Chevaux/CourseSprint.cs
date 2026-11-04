using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // La course du sprint (Benjamin, 2026-11-04) : deux tours de la piste de la carrière (Carriere, marquages au sol) en suivant des ordres d'allure tirés au hasard. Sur la ligne,
    // le feu passe au vert au bout d'un moment ([Z] avant : faux départ) ; le premier ordre est le galop. Un ordre se juge à l'allure atteinte avant la fin de son temps, puis tenue ;
    // hors de la piste, un chrono de 2 s décompte : à 0, la course est annulée. Une chance par course : la deuxième erreur l'annule. Chaque palier acquis (séance réussie) retire une seconde pour répondre. Aucun texte : le
    // repère (RepereSprint) montre le feu, l'ordre, le temps, les tours et la chance. Le résultat va à la séance (EducationCheval.JugerCourse). Cheval le mène depuis son Update.
    [System.Serializable]
    public class CourseSprint
    {
        enum Phase { Rien, VersLaLigne, AuFeu, Course }

        [Tooltip("Secondes d'attente au feu avant le vert (au hasard entre les deux).")]
        public Vector2 attenteFeu = new Vector2(1.5f, 3.5f);
        [Tooltip("Tours de piste à faire.")]
        [Min(1)] public int nombreTours = 2;
        [Tooltip("Erreurs permises : une de plus annule la course.")]
        [Min(0)] public int erreursPermises = 1;
        [Tooltip("Secondes à tenir un ordre de galop, une fois atteint (au hasard entre les deux).")]
        public Vector2 tenueGalop = new Vector2(4f, 7f);
        [Tooltip("Secondes à tenir un ordre de pas ou de trot, une fois atteint (au hasard entre les deux).")]
        public Vector2 tenueLente = new Vector2(2f, 3.5f);
        [Tooltip("Après un ordre lent, la chance que le suivant soit le galop (c'est du sprint).")]
        [Range(0f, 1f)] public float chanceGalop = 0.75f;
        [Tooltip("Secondes laissées en plus du temps qu'il met à changer d'allure.")]
        [Min(0f)] public float margeOrdre = 1.5f;
        [Tooltip("Ce temps total est multiplié par ça, avant les paliers.")]
        [Min(0.1f)] public float aisanceDebutant = 1.3f;
        [Tooltip("Secondes retirées à chaque palier acquis (une séance réussie).")]
        [Min(0f)] public float reductionParPalier = 1f;
        [Tooltip("Jamais moins de ce temps (s) pour répondre.")]
        [Min(0.1f)] public float tempsMini = 1f;
        [Tooltip("Secondes tolérées hors de l'allure demandée, une fois atteinte.")]
        [Min(0f)] public float graceAllure = 0.7f;
        [Tooltip("Le chrono hors de la piste (s) : à 0, encore dehors, la course est annulée.")]
        [Min(0f)] public float chronoHorsPiste = 2f;
        [Tooltip("Marge sur le virage : à 1, il tourne juste assez pour suivre le rayon de la piste au centre de sa largeur.")]
        [Min(1f)] public float margeVirage = 1.25f;

        const float RayonLigne = 2.5f, AngleAligne = 5f;

        public bool Actif => phase != Phase.Rien;
        public bool AuDepart => phase == Phase.AuFeu;
        public bool EnCourse => phase == Phase.Course;
        public Vector3 Depart { get; private set; }

        Phase phase;
        Carriere carriere;
        int ordre, erreurs;
        bool atteint;
        float vert, tour, angleAvant, debutOrdre, limite, finOrdre, horsAllure, horsPiste;

        public void Commencer(Carriere piste)
        {
            carriere = piste;
            Depart = piste.LigneDepart;
            phase = Phase.VersLaLigne;
            carriere.SignalerDepart(true);
        }

        public void Arreter()
        {
            phase = Phase.Rien;
            if (carriere) carriere.SignalerDepart(false);
        }

        // Tombé ou descendu en pleine course.
        public void Abandonner(Cheval cheval) => Finir(cheval, false);

        // Degrés par seconde pour suivre les virages de la piste à cette vitesse (son galop seul tourne trop large).
        public float VirageMini(float v) => carriere ? v / carriere.RayonPiste * Mathf.Rad2Deg * margeVirage : 0f;

        // Le virage (-1 à 1) qui le met dans le sens de la piste, celui des deux qui est le plus près de son nez.
        public float Alignement(Vector3 devant) => Mathf.Clamp(EcartAuSens(devant) / 20f, -1f, 1f);

        float EcartAuSens(Vector3 devant)
        {
            Vector3 sens = carriere.transform.right;
            if (Vector3.Dot(devant, sens) < 0f) sens = -sens;
            return Vector3.SignedAngle(Vector3.ProjectOnPlane(devant, Vector3.up), sens, Vector3.up);
        }

        // Une image, le cavalier en selle.
        public void Suivre(Cheval cheval, float dt)
        {
            var clavier = Keyboard.current;
            switch (phase)
            {
                case Phase.VersLaLigne:
                    // Arrivé sur la ligne (jaune), il s'y arrête tout seul : le joueur n'a rien d'autre à faire.
                    if (Vector3.ProjectOnPlane(cheval.transform.position - Depart, Vector3.up).magnitude < RayonLigne)
                    {
                        phase = Phase.AuFeu;
                        vert = -1f;
                        carriere.SignalerDepart(false);
                    }
                    break;

                case Phase.AuFeu:
                    RepereSprint.Montrer(0, 0, 1f, false, 0, nombreTours, 0, erreursPermises);
                    // Le feu compte une fois le cheval arrêté, aligné, et [Z] relâché : le tenir esquiverait le faux départ.
                    if (vert < 0f)
                    {
                        if (Mathf.Abs(cheval.Vitesse) < 0.2f && Mathf.Abs(EcartAuSens(cheval.transform.forward)) < AngleAligne
                            && (clavier == null || !clavier.wKey.isPressed))
                            vert = Time.time + Random.Range(attenteFeu.x, attenteFeu.y);
                        break;
                    }
                    // Faux départ : le feu repart.
                    if (clavier != null && clavier.wKey.wasPressedThisFrame)
                    {
                        vert = Time.time + Random.Range(attenteFeu.x, attenteFeu.y);
                        cheval.Raler(true, 1.5f);
                        Debug.Log("Ranch : sprint : faux départ.");
                    }
                    // Vidé, il ne pourrait pas partir au galop : le feu attend qu'il ait repris son souffle.
                    else if (Time.time >= vert && !(cheval.Stats && cheval.Stats.EpuiseGalop)) Partir(cheval);
                    break;

                case Phase.Course:
                    Courir(cheval, dt);
                    break;
            }
        }

        void Partir(Cheval cheval)
        {
            phase = Phase.Course;
            tour = 0f;
            angleAvant = float.NaN;
            erreurs = 0;
            horsPiste = 0f;
            ordre = 0;
            Ordonner(cheval, cheval.AllureGalop);
        }

        void Ordonner(Cheval cheval, int suivant)
        {
            float temps = (cheval.TempsPourAllure(ordre, suivant) + margeOrdre) * aisanceDebutant
                          - reductionParPalier * cheval.Education.Paliers(CompetenceCompetition.Sprint);
            temps = Mathf.Max(tempsMini, temps);
            ordre = suivant;
            atteint = false;
            horsAllure = 0f;
            debutOrdre = Time.time;
            limite = Time.time + temps;
        }

        // Après le galop, une allure lente ; après une allure lente, le plus souvent le galop.
        int OrdreSuivant(Cheval cheval)
        {
            int galop = cheval.AllureGalop;
            if (ordre != galop && Random.value < chanceGalop) return galop;
            if (ordre == galop) return Random.Range(0, galop);
            return ordre == 0 ? 1 : 0;
        }

        void Courir(Cheval cheval, float dt)
        {
            int tenue = cheval.AllureTenue;
            if (!atteint)
            {
                if (tenue == ordre)
                {
                    atteint = true;
                    Vector2 duree = ordre == cheval.AllureGalop ? tenueGalop : tenueLente;
                    finOrdre = Time.time + Random.Range(duree.x, duree.y);
                }
                else if (Time.time >= limite && !Erreur(cheval, "ordre manqué")) return;
            }
            else
            {
                horsAllure = tenue == ordre ? 0f : horsAllure + dt;
                if (horsAllure > graceAllure)
                {
                    if (!Erreur(cheval, "allure perdue")) return;
                }
                else if (Time.time >= finOrdre) Ordonner(cheval, OrdreSuivant(cheval));
            }

            // Hors de la piste : le chrono décompte ; revenu à temps, il repart de zéro ; à 0, tout est à recommencer.
            Vector3 position = cheval.transform.position;
            horsPiste = carriere.SurLaPiste(position) ? 0f : horsPiste + dt;
            if (horsPiste >= chronoHorsPiste)
            {
                Debug.Log("Ranch : sprint : hors de la piste, course annulée.");
                Finir(cheval, false);
                return;
            }

            // Les tours : l'angle balayé autour du centre de la carrière.
            Vector3 centre = carriere.Centre;
            float angle = Mathf.Atan2(position.x - centre.x, position.z - centre.z) * Mathf.Rad2Deg;
            if (!float.IsNaN(angleAvant)) tour += Mathf.DeltaAngle(angleAvant, angle);
            angleAvant = angle;

            float temps = atteint ? 1f : Mathf.Clamp01((limite - Time.time) / Mathf.Max(0.01f, limite - debutOrdre));
            RepereSprint.Montrer(1, ordre, temps, atteint, (int)(Mathf.Abs(tour) / 360f), nombreTours, erreurs, erreursPermises,
                horsPiste > 0f ? chronoHorsPiste - horsPiste : -1f);
            if (Mathf.Abs(tour) >= 360f * nombreTours) Finir(cheval, true);
        }

        // Une erreur compte ; false si elle arrête la course. Sinon, l'ordre suivant.
        bool Erreur(Cheval cheval, string raison)
        {
            erreurs++;
            Debug.Log($"Ranch : sprint : {raison} ({erreurs} erreur{(erreurs > 1 ? "s" : "")}, {erreursPermises} permise{(erreursPermises > 1 ? "s" : "")}).");
            if (erreurs > erreursPermises)
            {
                Finir(cheval, false);
                return false;
            }
            Ordonner(cheval, OrdreSuivant(cheval));
            return true;
        }

        void Finir(Cheval cheval, bool reussie)
        {
            Debug.Log($"Ranch : sprint : {(reussie ? "réussi" : "raté")}, {erreurs} erreur(s), {Mathf.Abs(tour) / 360f:0.0} tour(s).");
            phase = Phase.VersLaLigne;
            cheval.Education.JugerCourse(reussie);
        }
    }
}
