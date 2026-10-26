using UnityEngine;

namespace Ranch
{
    // L'exercice de l'arrêt glissé (sliding stop), pour le cheval de compétition. Une piste droite dans la carrière : on y arrive au galop, on
    // freine ([S], après avoir lâché [Z]) et le cheval glisse jusqu'à l'arrêt (Cheval.Glisse). Un essai est réussi si le cheval :
    //  - a commencé à freiner dans la piste, au galop (au moins `vitesseMin`) et à peu près droit (`angleMax`) ;
    //  - s'est arrêté jusqu'au bout (sans relâcher [S]) dans la zone cible (de `debutZone` à `finZone` le long de la piste), dans la largeur de la piste.
    // Pendant une SÉANCE (lancée depuis la fiche du cheval, voir EducationCheval) chaque essai compte : 5 essais, 3 réussis pour une bonne séance ; la zone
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
        [Tooltip("Vitesse (m/s) minimum au début du freinage : le galop.")]
        [SerializeField, Min(1f)] float vitesseMin = 7f;
        [Tooltip("Écart (degrés) maximum entre la direction du cheval au début du freinage et celle de la piste.")]
        [SerializeField, Range(1f, 90f)] float angleMax = 20f;

        const CompetenceCompetition Competence = CompetenceCompetition.ArretGlisse;

        Mains mains;
        // La zone cible s'allume un instant après un essai de séance.
        Renderer rendu;
        MaterialPropertyBlock bloc;
        float finLueur;
        static readonly int IdCouleur = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            var zone = transform.Find("Zone");
            if (zone) rendu = zone.GetComponent<Renderer>();
        }

        void OnEnable() => Cheval.GlisseTerminee += Evaluer;
        void OnDisable() => Cheval.GlisseTerminee -= Evaluer;

        void Update()
        {
            if (rendu && finLueur > 0f && Time.time >= finLueur)
            {
                finLueur = 0f;
                rendu.SetPropertyBlock(null);
            }
        }

        void Evaluer(Cheval.ResultatGlisse resultat)
        {
            var cheval = resultat.cheval;
            if (!cheval || !cheval.EnSelle) return;
            // Un freinage commencé hors de la piste n'est pas pour cet exercice.
            Vector3 depart = transform.InverseTransformPoint(resultat.depart);
            if (Mathf.Abs(depart.x) > largeur / 2f || depart.z < 0f || depart.z > longueur) return;

            string raison = null;
            if (resultat.refus) raison = "le cheval refuse : il n'est pas assez éduqué";
            else if (!resultat.jusquAuBout) raison = "arrêt interrompu : garde [S] jusqu'à l'arrêt";
            else if (resultat.vitesseDepart < vitesseMin) raison = $"pas assez vite : freine au galop ({resultat.vitesseDepart:0.0} m/s, il en faut {vitesseMin:0})";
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

            var education = cheval.GetComponent<EducationCheval>();
            if (education && education.EnSeancePour(Competence))
            {
                var essai = education.Enregistrer(reussi);
                Lueur(reussi);
                Annoncer($"Essai {essai.essai}/{education.EssaisParSeance} : " + (reussi ? "réussi !" : $"raté, {raison} [{mesures}]") + (essai.termine ? "\n" + essai.bilan : ""));
                return;
            }
            Annoncer(reussi ? "Arrêt glissé réussi (essai libre : lance une séance depuis la fiche du cheval pour progresser)" : $"Arrêt glissé raté, {raison} (essai libre) [{mesures}]");
        }

        // La zone verte ou rouge, un moment.
        void Lueur(bool reussi)
        {
            if (!rendu) return;
            if (bloc == null) bloc = new MaterialPropertyBlock();
            bloc.SetColor(IdCouleur, reussi ? new Color(0.3f, 0.85f, 0.35f) : new Color(0.9f, 0.25f, 0.2f));
            rendu.SetPropertyBlock(bloc);
            finLueur = Time.time + 2.5f;
        }

        void Annoncer(string message)
        {
            if (!mains) mains = FindAnyObjectByType<Mains>();
            if (mains) mains.Inventaire.Annoncer(message);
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
