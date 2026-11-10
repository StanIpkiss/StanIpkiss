using UnityEngine;

namespace Ranch
{
    // L'exercice de l'arrêt glissé (sliding stop), pour le cheval de compétition. Une piste droite dans la carrière : on y arrive au galop, on
    // freine ([S], après avoir lâché [Z]) et le cheval glisse jusqu'à l'arrêt (Cheval.Glisse). Un essai est réussi si le cheval :
    //  - a commencé à freiner dans la piste et à peu près droit (`angleMax`) ; le galop, c'est Cheval qui le demande pour glisser (sa part de SON galop) ;
    //  - s'est arrêté jusqu'au bout (sans relâcher [S]) dans la zone cible (de `debutZone` à `finZone` le long de la piste), dans la largeur de la piste.
    // Pendant une SÉANCE (lancée depuis la fiche du cheval, voir EducationCheval) chaque essai compte : 3 manches, toutes réussies pour une bonne séance ; la zone
    // s'allume en vert (réussi) ou en rouge (raté). Hors séance, l'essai est libre : il dit seulement s'il est réussi, il ne fait rien progresser.
    // Repère : l'origine est au milieu de la ligne de départ, +Z le long de la piste, +X sur le côté.
    public class ExerciceArretGlisse : MonoBehaviour
    {
        [Header("La piste")]
        [Tooltip("Longueur (m) de la piste, de la ligne de départ au bout.")]
        [SerializeField, Min(2f)] float longueur = 18f;
        [Tooltip("Largeur (m) de la piste.")]
        [SerializeField, Min(0.5f)] float largeur = 4f;
        [Tooltip("La zone cible, le long de la piste (m depuis la ligne de départ) : le cheval doit s'y arrêter.")]
        [SerializeField] Vector2 zoneCible = new Vector2(13f, 16.5f);

        [Header("Ce qu'on demande")]
        [Tooltip("Écart (degrés) maximum entre la direction du cheval au début du freinage et celle de la piste.")]
        [SerializeField, Range(1f, 90f)] float angleMax = 20f;

        public const CompetenceCompetition Competence = CompetenceCompetition.ArretGlisse;

        // Les pistes de la scène : la séance s'en sert pour dire où aller (l'objectif « Aller à la piste… »).
        static readonly System.Collections.Generic.List<ExerciceArretGlisse> toutes = new System.Collections.Generic.List<ExerciceArretGlisse>();
        public static System.Collections.Generic.IReadOnlyList<ExerciceArretGlisse> Toutes => toutes;

        // Le point (monde) est-il sur la piste, ou à moins de `marge` (m) d'elle ?
        public bool Contient(Vector3 point, float marge)
        {
            Vector3 p = transform.InverseTransformPoint(point);
            return Mathf.Abs(p.x) <= largeur / 2f + marge && p.z >= -marge && p.z <= longueur + marge;
        }

        // Le verdict (2026-11-02, Benjamin : « pas de feedback ») : il s'entend et se voit depuis la selle, sans texte. Les textes « Manche 1/3 : raté, trop
        // court… [mesures] » sont retirés (illisibles au galop ; les traces dans le sable, RetourGlisse, disent pourquoi) ; les mesures restent dans la console.
        [Header("Verdict")]
        [Tooltip("Son d'une manche réussie (vide : pas de son).")]
        [SerializeField] AudioClip sonReussite;
        [Tooltip("Son d'une manche ratée (vide : pas de son).")]
        [SerializeField] AudioClip sonRate;
        [SerializeField, Range(0f, 1f)] float volumeVerdict = 0.8f;
        [Tooltip("Secondes pendant lesquelles la zone clignote en vert ou en rouge.")]
        [SerializeField, Min(0.1f)] float dureeLueur = 2.5f;
        [Tooltip("Clignotements par seconde de la zone.")]
        [SerializeField, Min(0f)] float clignotements = 3f;

        // La zone cible clignote un moment après chaque essai (séance ou libre).
        Renderer rendu;
        MaterialPropertyBlock bloc;
        float debutLueur, finLueur;
        Color couleurLueur;
        AudioSource sourceVerdict;
        static readonly int IdCouleur = Shader.PropertyToID("_BaseColor");
        static readonly Color Vert = new Color(0.3f, 0.95f, 0.35f), Rouge = new Color(1f, 0.22f, 0.15f);

        // Le banc : le dernier verdict (vrai : réussi) et s'il s'allume encore.
        public bool DernierReussi { get; private set; }
        public bool Allumee => finLueur > 0f;

        // Tout ce qui se voit de la piste : cachée pendant la séance d'une autre compétence (Benjamin, 2026-11-05 : on la voyait, et un essai y donnait son verdict).
        Renderer[] dessin;
        bool cachee;

        void Awake()
        {
            var zone = transform.Find("Zone");
            if (zone) rendu = zone.GetComponent<Renderer>();
            dessin = GetComponentsInChildren<Renderer>(true);
        }

        static bool AutreSeanceEnCours()
        {
            foreach (var cheval in Cheval.Tous)
            {
                var education = cheval.GetComponent<EducationCheval>();
                if (education && education.EnAutreSeanceQue(Competence)) return true;
            }
            return false;
        }

        void SuivreVisibilite()
        {
            bool cacher = AutreSeanceEnCours();
            if (cacher == cachee) return;
            cachee = cacher;
            foreach (var r in dessin)
                if (r) r.enabled = !cacher;
        }

        void OnEnable()
        {
            Cheval.GlisseTerminee += Evaluer;
            toutes.Add(this);
        }

        void OnDisable()
        {
            Cheval.GlisseTerminee -= Evaluer;
            toutes.Remove(this);
        }

        void Update()
        {
            SuivreVisibilite();
            if (!rendu || finLueur <= 0f) return;
            if (Time.time >= finLueur)
            {
                finLueur = 0f;
                rendu.SetPropertyBlock(null);
                return;
            }
            // Elle clignote : allumée, puis presque éteinte (vers sa couleur d'or), à `clignotements` par seconde.
            float allume = Mathf.Cos((Time.time - debutLueur) * clignotements * Mathf.PI * 2f) * 0.5f + 0.5f;
            bloc.SetColor(IdCouleur, Color.Lerp(couleurLueur * 0.35f, couleurLueur, allume));
            rendu.SetPropertyBlock(bloc);
        }

        void Evaluer(Cheval.ResultatGlisse resultat)
        {
            var cheval = resultat.cheval;
            if (!cheval || !cheval.EnSelle) return;
            // Pendant la séance d'une autre compétence, la piste n'existe pas : ni verdict, ni son.
            if (AutreSeanceEnCours()) return;
            // Un freinage commencé hors de la piste n'est pas pour cet exercice.
            Vector3 depart = transform.InverseTransformPoint(resultat.depart);
            if (Mathf.Abs(depart.x) > largeur / 2f || depart.z < 0f || depart.z > longueur) return;

            string raison = null;
            if (!resultat.jusquAuBout) raison = $"arrêt interrompu : {resultat.coupure}, encore {resultat.vitesseFin:0.0} m/s";
            else if (Vector3.Angle(transform.InverseTransformDirection(resultat.directionDepart), Vector3.forward) > angleMax) raison = "de travers : freine droit, dans le sens de la piste";
            else
            {
                Vector3 arrivee = transform.InverseTransformPoint(resultat.arrivee);
                if (Mathf.Abs(arrivee.x) > largeur / 2f) raison = "sorti de la piste";
                else if (arrivee.z < zoneCible.x) raison = $"trop court, {zoneCible.x - arrivee.z:0.0} m avant la zone";
                else if (arrivee.z > zoneCible.y) raison = $"trop loin, {arrivee.z - zoneCible.y:0.0} m après la zone";
            }
            bool reussi = raison == null;

            // Les mesures de l'essai, pour comprendre un refus : où le cheval s'est arrêté (son milieu, depuis la ligne de départ), à quelle vitesse et
            // sous quel angle il a commencé à freiner.
            Vector3 fin = transform.InverseTransformPoint(resultat.arrivee);
            float angle = Vector3.Angle(transform.InverseTransformDirection(resultat.directionDepart), Vector3.forward);
            string mesures = $"arrêt à {fin.z:0.0} m (zone {zoneCible.x:0.#}-{zoneCible.y:0.#} m), {fin.x:+0.0;-0.0} m de côté, freinage à {resultat.vitesseDepart:0.0} m/s, angle {angle:0}°";
            Debug.Log($"Ranch : arrêt glissé {(reussi ? "réussi" : "raté : " + raison)} ({mesures}).", this);

            // En séance, la manche compte (l'objectif à gauche se met à jour, EducationCheval) ; libre, rien ne progresse. Le verdict est le même.
            var education = cheval.GetComponent<EducationCheval>();
            if (education && education.EnSeancePour(Competence)) education.Enregistrer(reussi);
            Verdict(reussi);
        }

        // La zone clignote en vert ou en rouge, et le son du verdict.
        void Verdict(bool reussi)
        {
            DernierReussi = reussi;
            if (rendu)
            {
                if (bloc == null) bloc = new MaterialPropertyBlock();
                couleurLueur = reussi ? Vert : Rouge;
                debutLueur = Time.time;
                finLueur = Time.time + dureeLueur;
            }
            var son = reussi ? sonReussite : sonRate;
            if (!son) return;
            if (!sourceVerdict)
            {
                // Entendu pareil partout (le cavalier est au bout de la piste) : un son à plat, pas dans l'espace.
                sourceVerdict = gameObject.AddComponent<AudioSource>();
                sourceVerdict.playOnAwake = false;
                sourceVerdict.spatialBlend = 0f;
            }
            sourceVerdict.PlayOneShot(son, volumeVerdict);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.white;
            Gizmos.DrawWireCube(new Vector3(0f, 0.1f, longueur / 2f), new Vector3(largeur, 0.2f, longueur));
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(new Vector3(0f, 0.1f, (zoneCible.x + zoneCible.y) / 2f), new Vector3(largeur, 0.2f, zoneCible.y - zoneCible.x));
        }
    }
}
