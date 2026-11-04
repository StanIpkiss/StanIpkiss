using UnityEngine;

namespace Ranch
{
    // Le cheval qui RÂLE (Cheval.Rale, 0 à 1 : sa mauvaise volonté en selle, voir Cheval « Sa bonne volonté » ; Docs/Education.md) : sur le modèle animé, après
    // l'animation, le cou et le regard (ordre 200), les oreilles se COUCHENT en arrière et la tête fait le geste du râle (Cheval.PhaseRale, 0 à 1) : elle se
    // LÈVE d'un coup (encolure et tête), SECOUE (un « non » nerveux, la tête qui tourne et penche), puis redescend. Le geste est partagé entre neck_2 et head.
    // L'axe qui couche chaque oreille (ear_1_L / ear_1_R) est cherché une fois (celui qui envoie le bout de l'oreille le plus vers l'arrière).
    // Posé tout seul par ChevalAnimation.
    [DefaultExecutionOrder(200)]
    public class RaleCheval : MonoBehaviour
    {
        [Tooltip("De combien (degrés) les oreilles se couchent au plus fort.")]
        [SerializeField, Range(0f, 90f)] float oreillesCouchees = 55f;
        [Tooltip("De combien (degrés) la tête se lève d'un coup au début du râle (encolure + tête).")]
        [SerializeField, Range(0f, 45f)] float leveeTete = 22f;
        [Tooltip("De combien (degrés) la tête secoue de droite à gauche, et combien d'allers-retours par seconde.")]
        [SerializeField, Range(0f, 40f)] float secousseTete = 16f;
        [SerializeField, Range(1f, 12f)] float frequenceSecousse = 5f;
        [Tooltip("Part du geste prise par l'encolure (neck_2) ; le reste par la tête.")]
        [SerializeField, Range(0f, 1f)] float partEncolure = 0.4f;

        Cheval cheval;
        Transform tete, encolure;
        Transform[] oreilles = new Transform[0];
        Vector3[] axesOreilles = new Vector3[0];
        float resistance;

        // Pour le banc : la force du râle appliquée à cette image, et les angles du geste de la tête (degrés).
        public float Applique { get; private set; }
        public float Levee { get; private set; }
        public float Secousse { get; private set; }

        void Start()
        {
            cheval = GetComponentInParent<Cheval>();
            var liste = new System.Collections.Generic.List<Transform>();
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "head" && !tete) tete = t;
                if (t.name == "neck_2" && !encolure) encolure = t;
                if (t.name == "ear_1_L" || t.name == "ear_1_R") liste.Add(t);
            }
            oreilles = liste.ToArray();
            axesOreilles = new Vector3[oreilles.Length];
            for (int i = 0; i < oreilles.Length; i++) axesOreilles[i] = AxeQuiCouche(oreilles[i]);
        }

        // L'axe local qui couche l'oreille : parmi ±X, ±Y, ±Z, celui qui, à 30°, envoie le bout (l'os enfant, ou un point le long de l'os) le plus vers l'arrière
        // du cheval.
        Vector3 AxeQuiCouche(Transform oreille)
        {
            if (!cheval) return Vector3.right;
            Transform bout = oreille.childCount > 0 ? oreille.GetChild(0) : null;
            Vector3 local = bout ? bout.localPosition : Vector3.up * 0.1f;
            if (local.sqrMagnitude < 1e-6f) local = Vector3.up * 0.1f;
            Vector3 arriere = -cheval.transform.forward;
            Vector3 meilleur = Vector3.right;
            float mieux = float.MinValue;
            foreach (var axe in new[] { Vector3.right, -Vector3.right, Vector3.up, -Vector3.up, Vector3.forward, -Vector3.forward })
            {
                Vector3 avant = oreille.TransformVector(local);
                Vector3 apres = oreille.TransformVector(Quaternion.AngleAxis(30f, axe) * local);
                float score = Vector3.Dot(apres - avant, arriere);
                if (score > mieux) { mieux = score; meilleur = axe; }
            }
            return meilleur;
        }

        void LateUpdate()
        {
            // Mené et planté (MenerEnMain.Resiste) : tête haute et oreilles couchées tant qu'il résiste (en douceur, 0,2 s).
            bool resiste = cheval && ((cheval.Longe && cheval.Longe.Tenue && cheval.MenerEnMain.Resiste) || cheval.Agite);
            resistance = Mathf.MoveTowards(resistance, resiste ? 1f : 0f, Time.deltaTime / 0.2f);
            float r = Mathf.Max(cheval ? cheval.Rale : 0f, resistance);
            Applique = r;
            Levee = Secousse = 0f;
            if (r <= 0.001f) return;
            for (int i = 0; i < oreilles.Length; i++)
                if (oreilles[i]) oreilles[i].localRotation *= Quaternion.AngleAxis(oreillesCouchees * r, axesOreilles[i]);

            // Le geste de la tête suit la phase du râle : levée vive (0 → 0,2), secousses (0,2 → 0,8, plus fortes au début), retour (0,8 → 1). Planté, la
            // tête reste levée.
            float p = cheval.PhaseRale;
            float levee = 0f, enveloppe = 0f, onde = 0f;
            if (p >= 0f)
            {
                levee = p < 0.2f ? Mathf.SmoothStep(0f, 1f, p / 0.2f) : p < 0.75f ? 1f : Mathf.SmoothStep(1f, 0f, (p - 0.75f) / 0.25f);
                enveloppe = p < 0.15f ? 0f : p < 0.8f ? Mathf.Lerp(1f, 0.5f, (p - 0.15f) / 0.65f) : Mathf.Lerp(0.5f, 0f, (p - 0.8f) / 0.2f);
                float duree = Mathf.Max(0.1f, cheval.DureeRale);
                onde = Mathf.Sin((p - 0.15f) * duree * frequenceSecousse * 2f * Mathf.PI);
            }
            levee = Mathf.Max(levee, resistance);
            if (levee <= 0f && enveloppe <= 0f) return;
            Levee = leveeTete * levee;
            Secousse = secousseTete * enveloppe * onde;

            // Lever : autour de l'axe droit du cheval (tête vers le ciel) ; secouer : autour de l'axe vertical, avec un peu de roulis (la tête penche en tournant).
            Vector3 droite = cheval.transform.right, haut = Vector3.up, avant = cheval.transform.forward;
            Quaternion geste(float part) => Quaternion.AngleAxis(Secousse * part, haut) * Quaternion.AngleAxis(Secousse * 0.5f * part, avant)
                                            * Quaternion.AngleAxis(-Levee * part, droite);
            if (encolure) encolure.rotation = geste(partEncolure) * encolure.rotation;
            if (tete) tete.rotation = geste(encolure ? 1f - partEncolure : 1f) * tete.rotation;
        }
    }
}
