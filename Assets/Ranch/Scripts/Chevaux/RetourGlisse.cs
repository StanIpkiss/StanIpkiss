using UnityEngine;

namespace Ranch
{
    // Le retour de l'arrêt glissé (2026-11-02, Benjamin : « pas de feedback pour l'arrêt glissé ») : ce qu'on voit et entend de la glisse, sur le cheval.
    //  - Deux TRACES dans le sable sous les postérieurs (os `b_leg_5_L` / `b_leg_5_R` du modèle animé) pendant la glisse : elles restent jusqu'à la glisse
    //    suivante. On y lit tout de suite si elle était longue et droite, ou courte et de travers.
    //  - Le SON de la glisse (`sonGlisse`, en boucle) : son volume et sa hauteur suivent la vitesse, il s'éteint à l'arrêt. Vide : rien (sons à venir).
    // La glisse ressentie en selle (caméra) est dans Cheval (« Glisse ressentie ») ; le verdict (son de réussite / de raté) dans ExerciceArretGlisse.
    // Ajouté par Cheval s'il n'est pas sur le prefab (le mettre sur le prefab pour lui donner un son).
    public class RetourGlisse : MonoBehaviour
    {
        [Header("Traces")]
        [Tooltip("Largeur (m) d'une trace.")]
        [SerializeField, Min(0.01f)] float largeurTrace = 0.16f;
        [Tooltip("Couleur des traces (le sable retourné, plus sombre).")]
        [SerializeField] Color couleurTrace = new Color(0.36f, 0.27f, 0.17f);
        [Tooltip("Matériau des traces (vide : un matériau simple de la couleur ci-dessus).")]
        [SerializeField] Material materiauTrace;
        [Tooltip("Un nouveau point de trace tous les ... m.")]
        [SerializeField, Min(0.02f)] float pasTrace = 0.12f;
        [Tooltip("Hauteur (m) des traces au-dessus du sol (contre le scintillement).")]
        [SerializeField, Min(0f)] float decollement = 0.012f;

        [Header("Son de la glisse")]
        [Tooltip("Le raclement des sabots dans le sable, en boucle (vide : pas de son).")]
        [SerializeField] AudioClip sonGlisse;
        [SerializeField, Range(0f, 1f)] float volumeGlisse = 0.9f;
        [Tooltip("Hauteur du son : au début de la glisse (vite), puis à la fin (lent).")]
        [SerializeField] Vector2 hauteurDebutFin = new Vector2(1.1f, 0.8f);

        static readonly string[] NomsPosterieurs = { "b_leg_5_L", "b_leg_5_R" };

        Cheval cheval;
        Transform[] posterieurs;
        LineRenderer[] traces;
        Transform racineTraces;
        AudioSource source;
        bool glissait;

        // Le banc : le nombre de points de chaque trace et sa longueur (m).
        public int PointsTrace => traces != null && traces[0] ? traces[0].positionCount : 0;
        public float LongueurTrace
        {
            get
            {
                if (traces == null || !traces[0]) return 0f;
                float l = 0f;
                for (int i = 1; i < traces[0].positionCount; i++) l += Vector3.Distance(traces[0].GetPosition(i - 1), traces[0].GetPosition(i));
                return l;
            }
        }
        public float VolumeSon => source ? source.volume : 0f;

        void Awake() => cheval = GetComponent<Cheval>();

        void Start()
        {
            // Les postérieurs du modèle animé (absents sur l'ancien cheval en cubes : la trace part alors de l'arrière du cheval).
            posterieurs = new Transform[NomsPosterieurs.Length];
            foreach (var t in GetComponentsInChildren<Transform>(true))
                for (int i = 0; i < NomsPosterieurs.Length; i++)
                    if (t.name == NomsPosterieurs[i]) posterieurs[i] = t;
        }

        void OnDestroy()
        {
            if (racineTraces) Destroy(racineTraces.gameObject);
        }

        void LateUpdate()
        {
            if (!cheval) return;
            bool glisse = cheval.Glisse;
            if (glisse && !glissait) Commencer();
            glissait = glisse;
            if (glisse) Tracer();
            SuivreSon(glisse);
        }

        // Une nouvelle glisse : les traces d'avant s'effacent.
        void Commencer()
        {
            if (!racineTraces) CreerTraces();
            foreach (var t in traces) t.positionCount = 0;
        }

        void CreerTraces()
        {
            // À part du cheval (dans le monde) : les traces restent où il a glissé.
            racineTraces = new GameObject($"Traces de glisse ({name})").transform;
            // Couchées à plat : un LineRenderer « TransformZ » se tourne vers l'axe Z de son objet, ici vers le bas.
            racineTraces.rotation = Quaternion.Euler(90f, 0f, 0f);
            var materiau = materiauTrace;
            if (!materiau)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                materiau = new Material(shader ? shader : Shader.Find("Sprites/Default")) { color = couleurTrace };
                if (materiau.HasProperty("_BaseColor")) materiau.SetColor("_BaseColor", couleurTrace);
            }
            traces = new LineRenderer[NomsPosterieurs.Length];
            for (int i = 0; i < traces.Length; i++)
            {
                var objet = new GameObject("Trace " + (i == 0 ? "gauche" : "droite"));
                objet.transform.SetParent(racineTraces, false);
                var l = objet.AddComponent<LineRenderer>();
                l.useWorldSpace = true;
                l.alignment = LineAlignment.TransformZ;
                l.sharedMaterial = materiau;
                l.widthMultiplier = largeurTrace;
                // Plus étroite au début (le sabot s'enfonce) et au bout (il s'arrête).
                l.widthCurve = new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.15f, 1f), new Keyframe(0.9f, 1f), new Keyframe(1f, 0.6f));
                l.numCapVertices = 2;
                l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                l.receiveShadows = false;
                l.positionCount = 0;
                traces[i] = l;
            }
        }

        // Un point de plus sous chaque postérieur (s'il a avancé de `pasTrace`), posé sur le sol.
        void Tracer()
        {
            if (!cheval.AuSol) return;
            for (int i = 0; i < traces.Length; i++)
            {
                Vector3 sabot = posterieurs[i] ? posterieurs[i].position
                    : transform.TransformPoint(new Vector3(i == 0 ? -0.2f : 0.2f, 0f, -0.7f));
                if (!Physics.Raycast(sabot + Vector3.up * 0.5f, Vector3.down, out var sol, 2f, ~0, QueryTriggerInteraction.Ignore)) continue;
                Vector3 point = sol.point + sol.normal * decollement;
                var l = traces[i];
                int n = l.positionCount;
                if (n > 0 && Vector3.Distance(l.GetPosition(n - 1), point) < pasTrace) continue;
                l.positionCount = n + 1;
                l.SetPosition(n, point);
            }
        }

        void SuivreSon(bool glisse)
        {
            if (!sonGlisse)
            {
                if (source && source.isPlaying) source.Stop();
                return;
            }
            if (!source)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.clip = sonGlisse;
                source.loop = true;
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.minDistance = 3f;
                source.maxDistance = 40f;
            }
            float force = cheval.ForceGlisse;
            source.volume = volumeGlisse * force;
            source.pitch = Mathf.Lerp(hauteurDebutFin.y, hauteurDebutFin.x, force);
            if (force > 0.01f && !source.isPlaying) source.Play();
            else if (force <= 0.01f && source.isPlaying && !glisse) source.Stop();
        }
    }
}
