using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Ranch
{
    // L'ESSAI DE LA CROISSANCE (scène Essais/Croissance.unity, 2026-12-20, Benjamin : « fais la A, et après montre-moi l'évolution »). De vraies bêtes dans
    // un vrai pâturage : elles naissent, broutent, marchent, et grandissent en accéléré (60 s de la naissance à l'adulte, réglable). Une caméra suit
    // celle qu'on choisit (fenêtre « La croissance, en direct »). Journal : Logs/Tests/croissance.txt.
    public class EssaiCroissance : MonoBehaviour
    {
        [System.Serializable]
        public class BeteDEssai
        {
            public string nom = "Vache rousse";
            public Bovin.Sexe sexe;
            [Tooltip("Son numéro : il donne sa robe (pair : rousse ; impair : noire).")]
            public int numero;
            [Range(1f, 100f)] public float sante = 90f;
            [Tooltip("1 = normal pour son âge ; moins = maigre ; plus = grasse.")]
            [Range(0.3f, 3f)] public float corpulence = 1f;
        }

        [SerializeField] Paturage paturage;
        [SerializeField] Bovin modeleVache, modeleTaureau;
        [SerializeField] List<BeteDEssai> betes = new List<BeteDEssai>();
        [Tooltip("Secondes de la naissance à l'adulte, dans cet essai (en jeu : minutes de croissance du prefab).")]
        [SerializeField, Min(5f)] float duree = 60f;

        public static EssaiCroissance Instance { get; private set; }

        const string Journal = "Logs/Tests/croissance.txt";
        readonly List<Bovin> creees = new List<Bovin>();
        readonly List<float> parts = new List<float>();
        readonly List<int> ages = new List<int>();
        readonly List<float> hauteurs = new List<float>();
        readonly List<Pieds> pieds = new List<Pieds>();
        Camera suiveuse;
        Mesh peauMesuree;
        Vector3 placeCamera;
        float prochaineMesure, debut;

        class Pieds
        {
            public CorpsBovin corps;
            public readonly List<Transform> sabots = new List<Transform>();
            public readonly List<Vector3> avant = new List<Vector3>();
            public float glisse, temps;
        }

        public IReadOnlyList<Bovin> Betes => creees;
        public float Duree { get => duree; set => duree = Mathf.Max(5f, value); }
        public bool Arretee { get; set; }
        public Bovin Suivie { get; private set; }
        public string NomDe(int i) => betes[i].nom;
        public CroissanceBovin CroissanceDe(int i) => creees[i] ? creees[i].GetComponent<CroissanceBovin>() : null;

        void Awake() => Instance = this;

        void Start()
        {
            Bovin.Immortelles = true;
            Directory.CreateDirectory(Path.GetDirectoryName(Journal));
            File.WriteAllText(Journal, $"Essai de la croissance — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}, {duree:0} s de la naissance à l'adulte\n");
            debut = Time.time;
            peauMesuree = new Mesh();
            for (int i = 0; i < betes.Count; i++)
            {
                var d = betes[i];
                var sauvee = new BeteSauvee
                {
                    numero = d.numero, sexe = (int)d.sexe, paturage = paturage.name, position = paturage.PointAleatoire(), rotationY = Random.Range(0f, 360f),
                    soif = 90f, faim = 60f, sante = d.sante, poids = 60f, ageMinutes = 0f, cumulJauges = 80f, minutesSuivies = 1f,
                };
                var bete = Instantiate(d.sexe == Bovin.Sexe.Vache ? modeleVache : modeleTaureau, sauvee.position, Quaternion.Euler(0f, sauvee.rotationY, 0f));
                bete.PreparerRestauration(sauvee, paturage);
                bete.name = d.nom;
                // ici on veut VOIR le corps changer ; en jeu, il change hors de la vue
                bete.GetComponent<CroissanceBovin>().HorsDeVue = false;
                creees.Add(bete);
                parts.Add(0f);
                ages.Add(0);
                hauteurs.Add(0f);
                pieds.Add(new Pieds());
            }
            suiveuse = new GameObject("Caméra qui suit").AddComponent<Camera>();
            suiveuse.depth = 50f;
            suiveuse.fieldOfView = 45f;
            suiveuse.nearClipPlane = 0.1f;
            suiveuse.enabled = false;
        }

        void OnDestroy()
        {
            Bovin.Immortelles = false;
            if (peauMesuree) Destroy(peauMesuree);
            if (Instance == this) Instance = null;
        }

        public void Suivre(Bovin bete)
        {
            Suivie = bete;
            suiveuse.enabled = bete;
            if (bete) placeCamera = bete.transform.position + bete.transform.right * 3.6f + bete.transform.forward * 2.4f + Vector3.up * 1.7f;
        }

        // Toutes à cet âge (0 = naissance, 1 = adulte).
        public void MettreA(float part)
        {
            for (int i = 0; i < parts.Count; i++) parts[i] = part;
            Noter($"— toutes mises à {part * 100f:0} %");
        }

        void Update()
        {
            for (int i = 0; i < creees.Count; i++)
            {
                var b = creees[i];
                var c = CroissanceDe(i);
                if (!b || !c || Time.time < debut + 0.5f) continue;
                b.EssaiSante(betes[i].sante);
                if (!Arretee) parts[i] = Mathf.Min(1f, parts[i] + Time.deltaTime / duree * c.Rythme(betes[i].sante));
                b.EssaiCroissance(parts[i], betes[i].corpulence);
                if (c.Corps && c.Age != ages[i])
                {
                    Noter($"{b.name} : devient « {c.Corps.NomAge} » à {parts[i] * 100f:0} % ({Time.time - debut:0} s) ; dos {hauteurs[i]:0.000} → {c.HauteurActuelle:0.000} m ; {c.Corps.EnClair}");
                    ages[i] = c.Age;
                }
                hauteurs[i] = c.HauteurActuelle;
            }
        }

        void LateUpdate()
        {
            for (int i = 0; i < creees.Count; i++) if (creees[i]) MesurerPieds(i);
            if (Time.time >= prochaineMesure) { prochaineMesure = Time.time + 3f; Mesurer(); }
            if (!Suivie) return;
            // elle reste de trois quarts, à hauteur d'homme, à distance constante : on voit la bête grandir dans l'image
            Vector3 centre = Suivie.transform.position, vers = placeCamera - centre;
            vers.y = 0f;
            Vector3 voulue = centre + vers.normalized * 4.3f + Vector3.up * 1.7f;
            placeCamera = Vector3.Lerp(placeCamera, voulue, 1f - Mathf.Exp(-3f * Time.deltaTime));
            suiveuse.transform.position = placeCamera;
            suiveuse.transform.rotation = Quaternion.Slerp(suiveuse.transform.rotation, Quaternion.LookRotation(centre + Vector3.up * 0.75f - placeCamera), 1f - Mathf.Exp(-10f * Time.deltaTime));
        }

        // Les sabots posés doivent rester immobiles au sol : leur glissement moyen (m/s) quand la bête marche.
        void MesurerPieds(int i)
        {
            var c = CroissanceDe(i);
            var p = pieds[i];
            if (!c || !c.Corps || Time.deltaTime <= 0f) return;
            if (p.corps != c.Corps)
            {
                p.corps = c.Corps;
                p.sabots.Clear();
                p.avant.Clear();
                foreach (var t in c.Corps.GetComponentsInChildren<Transform>())
                    if (t.name.StartsWith("Sabot_") && !t.name.EndsWith("_end")) { p.sabots.Add(t); p.avant.Add(t.position); }
                return;
            }
            int bas = 0;
            for (int k = 1; k < p.sabots.Count; k++) if (p.sabots[k].position.y < p.sabots[bas].position.y) bas = k;
            if (p.sabots.Count == 0) return;
            if (c.Corps.Peau.isVisible && (c.Corps.EnClair == "marche" || c.Corps.EnClair == "tourne"))
            {
                Vector3 d = p.sabots[bas].position - p.avant[bas];
                d.y = 0f;
                p.glisse += d.magnitude;
                p.temps += Time.deltaTime;
            }
            for (int k = 0; k < p.sabots.Count; k++) p.avant[k] = p.sabots[k].position;
        }

        void Mesurer()
        {
            var sb = new StringBuilder($"{Time.time - debut,5:0} s");
            for (int i = 0; i < creees.Count; i++)
            {
                var b = creees[i];
                var c = CroissanceDe(i);
                if (!b || !c || !c.Corps) continue;
                var p = pieds[i];
                sb.Append($" | {b.name} {parts[i] * 100f:0} % {c.Corps.NomAge} dos {c.HauteurActuelle:0.00} m {b.Poids:0} kg {c.Corps.EnClair} {c.Corps.Vitesse * c.Corps.transform.lossyScale.z:0.00} m/s cadence {c.Corps.CadenceActuelle:0.00} virage {c.Corps.Virage:0}°/s tête {c.Corps.CourbeTete:0}° corps {c.Corps.CourbeCorps:0}°");
                if (p.temps > 0.2f) sb.Append($" (pied posé glisse {p.glisse / p.temps:0.00} m/s)");
                // son point le plus bas, au-dessus du sol sous elle (0 = les pieds posés)
                c.Corps.Peau.BakeMesh(peauMesuree, true);
                float basse = float.MaxValue;
                foreach (var v in peauMesuree.vertices) basse = Mathf.Min(basse, c.Corps.Peau.transform.TransformPoint(v).y);
                float sol = b.transform.position.y, meilleur = float.MinValue;
                foreach (var h in Physics.RaycastAll(b.transform.position + Vector3.up * 2f, Vector3.down, 5f, ~0, QueryTriggerInteraction.Ignore))
                    if (!h.collider.GetComponentInParent<Bovin>() && h.point.y > meilleur) { meilleur = h.point.y; sol = h.point.y; }
                sb.Append($" pieds à {(basse - sol) * 100f:0.0} cm du sol (racine {(b.transform.position.y - sol) * 100f:0.0})");
                p.glisse = p.temps = 0f;
            }
            Noter(sb.ToString());
        }

        public static void Noter(string ligne) => File.AppendAllText(Journal, ligne + "\n");
    }
}
