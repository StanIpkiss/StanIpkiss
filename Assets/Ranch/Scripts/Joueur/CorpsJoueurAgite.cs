using UnityEngine;

namespace Ranch
{
    // IL AGITE LES MAINS pour pousser ses bêtes vers la remorque (2026-12-20, Benjamin : « qu'il lève ses mains et qu'il les agite… pour faire comprendre que le
    // joueur s'agite »). À pied, tant qu'il pousse des bêtes choisies en les regardant (TroupeauChoisi.Pousse) : les deux mains montent dans la vue, paumes
    // vers elles, et battent l'air l'une après l'autre. Le lasso roulé reste dans la droite et bouge avec elle (Lasso.PlacerEnMain) ; un autre objet tenu : la
    // gauche seule. EN SELLE (même jour, la pose validée : « nickel ») : la droite seule, plus large ; la gauche reste au pommeau. Seulement un geste : il ne change rien à la façon dont les bêtes avancent.
    public partial class CorpsJoueur
    {
        [Header("Agiter les mains (pousser les bêtes à pied)")]
        [Tooltip("Où montent les mains, par rapport à la caméra (m) : de côté, en hauteur, devant.")]
        [SerializeField] Vector3 mainsLevees = new Vector3(0.3f, -0.02f, 0.42f);
        [Tooltip("Battements par seconde.")]
        [SerializeField, Range(0.5f, 5f)] float battementsMains = 2.2f;
        [Tooltip("Ampleur du geste (m). 0 : les mains restent levées sans bouger.")]
        [SerializeField, Range(0f, 0.2f)] float ampleurMains = 0.08f;
        [Tooltip("En selle, une seule main : le geste est plus large de tant (1 : pareil qu'à pied).")]
        [SerializeField, Range(0.5f, 2f)] float ampleurEnSelle = 1.4f;
        float agitation, phaseMains;

        // 0 : mains basses ; 1 : levées.
        public float Agitation => Mathf.SmoothStep(0f, 1f, agitation);

        void CompterAgitation(float dt)
        {
            bool libre = mains && !mains.Occupe && !mains.MenuOuvert && (!mains.Monture || EnSelle) && !mains.Vehicule && !mains.BeteMenee && !mains.Porte && !mains.PouleTenue && !mains.Brouette;
            bool voulu = libre && !Garde && TroupeauChoisi.Pousse && cameraJoueur
                         && Vector3.Dot(Vector3.ProjectOnPlane(cameraJoueur.forward, Vector3.up).normalized,
                                        Vector3.ProjectOnPlane(TroupeauChoisi.CentreConduit - transform.position, Vector3.up).normalized) > 0.4f;
            agitation = Mathf.MoveTowards(agitation, voulu ? 1f : 0f, dt / (voulu ? 0.25f : 0.35f));
            phaseMains = agitation > 0f ? phaseMains + dt * battementsMains * Mathf.PI * 2f : 0f;
        }

        // Le balancement d'une main, de −1 à 1 (les deux se répondent).
        public float Balancement(bool gauche) => Mathf.Sin(phaseMains + (gauche ? Mathf.PI * 0.8f : 0f));

        // Sa place dans la vue (repère de la caméra).
        public Vector3 MainLevee(bool gauche)
        {
            float b = Balancement(gauche), cote = gauche ? -1f : 1f, ampleur = ampleurMains * (EnSelle ? ampleurEnSelle : 1f);
            return new Vector3(cote * (mainsLevees.x + 0.5f * ampleur * b), mainsLevees.y + ampleur * b, mainsLevees.z + 0.5f * ampleur * b);
        }

        void AgiterLesMains()
        {
            float poids = Agitation;
            if (poids < 0.001f) return;
            // une main déjà prise ailleurs (téléphone, argent…) ou par l'objet tenu ne bouge pas
            if (!prise.valide) Agiter(brasDroit, doigtDroit, pouceDroit, false, poids * (1f - poidsMainLibre));
            if (!EnSelle && (!prise.valide || !prise.deuxMains)) Agiter(brasGauche, doigtGauche, pouceGauche, true, poids * (mainLibreGauche ? 1f - poidsMainLibre : 1f));
        }

        void Agiter(Transform[] bras, Transform doigt, Transform pouce, bool gauche, float poids)
        {
            if (bras == null || poids < 0.001f) return;
            PoserBras(bras, cameraJoueur.TransformPoint(MainLevee(gauche)), gauche ? -1f : 1f, poids);
            // paume vers les bêtes, les doigts en l'air, un peu ouverts vers l'extérieur ; le poignet suit le battement
            float cote = gauche ? 1f : -1f;
            Vector3 doigts = Quaternion.AngleAxis(cote * (15f + 18f * Balancement(gauche)), cameraJoueur.forward) * cameraJoueur.up;
            OrienterPaume(bras[2], doigt, pouce, gauche, doigts, (cameraJoueur.forward - cameraJoueur.up * 0.25f).normalized, poids);
        }
    }
}
