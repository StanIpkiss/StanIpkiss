using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // ELLE S'ORIENTE (2026-12-20, Benjamin : « quand elle tourne, il n'y a pas d'orientation, il n'y a rien » ; Docs/Animaux.md). Par-dessus les animations :
    // 1. la tête et l'encolure regardent d'abord là où elle veut aller, puis le dos se courbe dans le virage et la croupe suit ;
    // 2. un sabot posé reste posé (avant, il glissait avec le corps qui tourne) ; s'il est trop tiré, il se relève et fait un pas ;
    // 3. au pas, ses foulées sont plus longues que dans l'animation : elle avance aussi vite en remuant moins les pattes.
    // Rien à sauvegarder : tout se déduit de son mouvement.
    public partial class CorpsBovin
    {
        [Header("Elle s'oriente")]
        [Tooltip("Jusqu'où la tête et l'encolure se tournent vers là où elle veut aller (degrés).")]
        [SerializeField, Range(0f, 70f)] float angleTete = 42f;
        [Tooltip("De combien le corps se courbe dans un virage, au plus (degrés).")]
        [SerializeField, Range(0f, 30f)] float angleCorps = 14f;
        [Tooltip("Temps que met la tête à se tourner, puis le corps à se courber (s). Plus grand : plus lourd.")]
        [SerializeField, Min(0.05f)] float tempsTete = 0.35f, tempsCorps = 0.55f;
        [Tooltip("Les sabots posés ne glissent pas.")]
        [SerializeField] bool piedsAuSol = true;

        class Pied
        {
            public Transform sabot;
            public ChaineProcedurale patte;
            public Vector3 repos, anime, ancre, decalage, depart;
            public Quaternion sens;
            public bool tenu;
            public float leve = -1f;
            // où il est ; pendant la lutte : posé où, d'où part son pas (CorpsBovinPas)
            public Vector3 monde, sol, departPas, maisonAvant, allure;
            public float pas = -1f, dureePas = 0.2f;
        }

        Transform dos, bassin, cou, cou2, osTete, queue;
        Pied[] pieds;
        // Les os qu'on tourne : leur pose animée et ce qu'on y a écrit (si l'animation n'a pas réécrit la pose, on repart d'elle, sans cumuler).
        Transform[] tournes;
        Quaternion[] animes, ecrits;
        bool dejaEcrit;
        float courbeTete, courbeCorps, vTete, vCorps, partPas;
        Dictionary<string, Transform> os;

        public Transform Os(string nom) { LierOs(); return os.TryGetValue(nom, out var t) ? t : null; }
        public float CourbeTete => courbeTete;
        public float CourbeCorps => courbeCorps;
        public float Virage => virage;

        void Awake() => LierOs();

        // Dans la pose du prefab (les quatre sabots au sol), avant la première image d'animation.
        void LierOs()
        {
            if (os != null) return;
            os = new Dictionary<string, Transform>();
            foreach (var t in GetComponentsInChildren<Transform>(true)) os[t.name] = t;
            dos = Os("Dos"); bassin = Os("Bassin"); cou = Os("Cou"); cou2 = Os("Cou2"); osTete = Os("Tete"); queue = Os("Queue1");
            var liste = new List<Transform> { dos, bassin, cou, cou2, osTete };
            pieds = new Pied[4];
            var noms = new[] { "AV.L", "AV.R", "AR.L", "AR.R" };
            for (int i = 0; i < 4; i++)
            {
                var chaine = new[] { Os("Haut_" + noms[i]), Os("Milieu_" + noms[i]), Os("Bas_" + noms[i]) };
                var sabot = Os("Sabot_" + noms[i]);
                var patte = new ChaineProcedurale { angleMax = new[] { 28f, 24f, 20f }, part = new[] { 0.75f, 0.5f, 0.3f }, passes = 5 };
                if (sabot) patte.Lier(chaine, chaine[2].InverseTransformPoint(sabot.position));
                pieds[i] = new Pied { sabot = sabot, patte = patte, repos = sabot ? transform.InverseTransformPoint(sabot.position) : Vector3.zero };
                liste.AddRange(chaine);
                liste.Add(sabot);
            }
            tournes = liste.ToArray();
            if (System.Array.Exists(tournes, t => !t)) { Debug.LogWarning($"Ranch : {name} : il manque un os, elle ne s'oriente pas.", this); tournes = new Transform[0]; }
            else { LierLutte(liste); LierNaissance(); tournes = liste.ToArray(); }
            animes = new Quaternion[tournes.Length];
            ecrits = new Quaternion[tournes.Length];
        }

        void ReprendreVirage(CorpsBovin ancien)
        {
            courbeTete = ancien.courbeTete;
            courbeCorps = ancien.courbeCorps;
            partPas = ancien.partPas;
        }

        // Plus personne ne la voit : ses sabots se reposeront là où elle sera.
        void LacherLeSol()
        {
            pasDeLutte = false;
            foreach (var p in pieds) { p.tenu = false; p.leve = -1f; p.decalage = Vector3.zero; p.monde = p.sabot ? p.sabot.position : Vector3.zero; }
        }

        static bool Pareil(Quaternion a, Quaternion b) => a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w;

        void Orienter(float dt)
        {
            if (tournes.Length == 0) return;
            RendreLeCorps();
            for (int i = 0; i < tournes.Length; i++)
            {
                var r = tournes[i].localRotation;
                if (dejaEcrit && Pareil(r, ecrits[i])) tournes[i].localRotation = animes[i];
                else animes[i] = r;
            }

            // où elle veut aller (écart avec là où elle regarde), et de combien elle tourne déjà ; la tête au sol, presque rien
            float ecart = bete.EcartDeCap, libre = 1f - 0.75f * tete;
            float voulueTete = Mathf.Clamp(ecart * 0.6f + virage * 0.3f, -angleTete, angleTete) * libre;
            float vouluCorps = Mathf.Clamp(virage * 0.32f + ecart * 0.05f, -angleCorps, angleCorps) * libre;
            if (dt > 0f)
            {
                courbeTete = Mathf.SmoothDamp(courbeTete, voulueTete, ref vTete, tempsTete, 200f, dt);
                courbeCorps = Mathf.SmoothDamp(courbeCorps, vouluCorps, ref vCorps, tempsCorps, 100f, dt);
            }

            // les sabots tels que l'animation les pose, avant de courber le corps
            foreach (var p in pieds)
            {
                p.anime = transform.InverseTransformPoint(p.sabot.position);
                p.sens = p.sabot.rotation;
            }

            Lutter(dt);
            MettreBas(dt);
            Vector3 haut = transform.up;
            float avantCorps = courbeCorps * 0.5f, encolure = courbeTete - avantCorps;
            Tourner(dos, avantCorps, haut);
            Tourner(bassin, -courbeCorps * 0.5f, haut);
            Tourner(cou, encolure * 0.3f, haut);
            Tourner(cou2, encolure * 0.35f, haut);
            Tourner(osTete, encolure * 0.35f, haut);
            if (couchee > 0f) LacherLeSol();   // (couchée : CorpsBovinNaissance)
            else PoserLesPieds(dt, haut);

            for (int i = 0; i < tournes.Length; i++) ecrits[i] = tournes[i].localRotation;
            dejaEcrit = true;
        }

        static void Tourner(Transform o, float angle, Vector3 axe) => o.rotation = Quaternion.AngleAxis(angle, axe) * o.rotation;

        void PoserLesPieds(float dt, Vector3 haut)
        {
            var repere = bete.transform.parent;   // (dans un van qui roule, le sol est celui du van)
            float course = etat == Marche ? animator.GetFloat(Allure) - 1f : 0f;
            partPas = Mathf.MoveTowards(partPas, etat == Marche ? 1f - course : 0f, 3f * dt);
            bool tenir = piedsAuSol && course < 0.5f;
            float taille = hauteur * Mathf.Abs(transform.lossyScale.y), tropLoin = 0.17f * taille;
            if (PasDeLutte(dt, haut, taille)) return;
            bool unEnLair = false;
            foreach (var p in pieds) unEnLair |= p.leve >= 0f;

            for (int i = 0; i < pieds.Length; i++)
            {
                var p = pieds[i];
                Vector3 enLair = SabotLeve(i, taille) + Pietiner(i, taille);   // (elle rue, ou se dresse : CorpsBovinLutte ; elle met bas : CorpsBovinNaissance)
                bool pose = p.anime.y < p.repos.y + 0.008f * hauteur;
                Vector3 v = p.anime;
                v.z = p.repos.z + (v.z - p.repos.z) * Mathf.Lerp(1f, longueurPas, partPas);
                Vector3 place = transform.TransformPoint(v);

                if (p.leve >= 0f)
                {
                    // un pas pour se replacer
                    p.leve += dt / 0.32f;
                    float u = Mathf.Clamp01(p.leve);
                    p.decalage = p.depart * (1f - u * u * (3f - 2f * u));
                    if (p.leve >= 1f) { p.leve = -1f; p.decalage = Vector3.zero; }
                }
                else if (pose && tenir)
                {
                    if (!p.tenu)
                    {
                        p.tenu = true;
                        Vector3 ici = place + p.decalage;
                        p.ancre = repere ? repere.InverseTransformPoint(ici) : ici;
                    }
                    Vector3 d = Vector3.ProjectOnPlane((repere ? repere.TransformPoint(p.ancre) : p.ancre) - place, haut);
                    float l = d.magnitude;
                    if (l > 1f) { d = Vector3.zero; p.tenu = false; }      // (téléportée)
                    else if (l > tropLoin && (!unEnLair || l > tropLoin * 1.4f))
                    {
                        p.tenu = false;
                        p.depart = d;
                        p.leve = 0f;
                        unEnLair = true;
                    }
                    p.decalage = d;
                }
                else
                {
                    p.tenu = false;
                    // en l'air : le sabot va se poser un peu plus loin dans le virage, pour que le corps tourne au-dessus de lui
                    Vector3 plus = Vector3.zero;
                    if (tenir && etat == Marche)
                        plus = Vector3.ClampMagnitude(Quaternion.AngleAxis(virage * 0.3f, haut) * (place - transform.position) - (place - transform.position), 0.1f * taille);
                    p.decalage = Vector3.Lerp(p.decalage, plus, 1f - Mathf.Exp(-9f * dt));
                }

                if (enLair != Vector3.zero) { p.tenu = false; p.leve = -1f; }
                Vector3 but = place + p.decalage + enLair;
                if (p.leve >= 0f) but += haut * (Mathf.Sin(Mathf.Clamp01(p.leve) * Mathf.PI) * 0.05f * taille);
                p.monde = but;
                PlierLaPatte(p.patte, i >= 2);
                if ((but - p.sabot.position).sqrMagnitude > 1e-6f) p.patte.Resoudre(but);
                p.sabot.rotation = p.sens;
            }
        }

        // ───── Sa peau, là où elle est en ce moment : la marque au fer, la corde au cou ─────

        static readonly List<Vector3> sommets = new List<Vector3>();
        static readonly Dictionary<Mesh, int[]> triangles = new Dictionary<Mesh, int[]>();

        // Le milieu de son encolure.
        public Vector3 PointCou => Os("Cou") && Os("Tete") ? Vector3.Lerp(cou.position, osTete.position, 0.5f) : transform.position + Vector3.up;

        // Sa hanche, côté droit (1) ou gauche (−1) : le point sur la peau et la direction vers l'extérieur.
        public bool Hanche(int cote, out Vector3 point, out Vector3 normale)
        {
            float taille = hauteur * Mathf.Abs(transform.lossyScale.y);
            Vector3 dehors = transform.right * (cote >= 0 ? 1f : -1f);
            Vector3 centre = Vector3.Lerp(bassin.position, queue.position, 0.65f) - transform.up * (0.07f * taille);
            SurfacePrete();
            return Toucher(centre + dehors * taille, -dehors, 2f * taille, out point, out normale);
        }

        // Le tour de son encolure, en biais : le garrot en haut, devant le poitrail en bas. Des points du monde, à « marge » de la peau ; le premier en haut.
        public List<Vector3> TourEncolure(int nombre, float marge, out Vector3 centre)
        {
            float taille = hauteur * Mathf.Abs(transform.lossyScale.y);
            Vector3 devant = transform.forward, haut = transform.up;
            centre = cou.position + devant * (0.10f * taille) - haut * (0.10f * taille);
            Vector3 axe = (devant * 0.9f + haut * 0.43f).normalized;
            Vector3 versHaut = Vector3.ProjectOnPlane(haut, axe).normalized, cote = Vector3.Cross(versHaut, axe);
            SurfacePrete();
            var tour = new List<Vector3>();
            for (int i = 0; i < nombre; i++)
            {
                float a = i / (float)nombre * Mathf.PI * 2f;
                Vector3 d = versHaut * Mathf.Cos(a) + cote * Mathf.Sin(a);
                if (Toucher(centre + d * (0.6f * taille), -d, 0.6f * taille, out Vector3 p, out _)) tour.Add(p + d * marge);
            }
            return tour;
        }

        void SurfacePrete()
        {
            PeauAnimee.Sommets(peau, sommets, null);
            if (!triangles.ContainsKey(peau.sharedMesh)) triangles[peau.sharedMesh] = peau.sharedMesh.triangles;
        }

        // Le premier point de la peau touché par ce rayon (après SurfacePrete).
        bool Toucher(Vector3 o, Vector3 d, float portee, out Vector3 point, out Vector3 normale)
        {
            var t = triangles[peau.sharedMesh];
            float premier = portee;
            point = o;
            normale = -d;
            bool touche = false;
            if (sommets.Count != peau.sharedMesh.vertexCount) return false;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 p0 = sommets[t[i]], e1 = sommets[t[i + 1]] - p0, e2 = sommets[t[i + 2]] - p0, q = Vector3.Cross(d, e2);
                float det = Vector3.Dot(e1, q);
                if (det > -1e-10f && det < 1e-10f) continue;
                float inv = 1f / det;
                Vector3 w = o - p0;
                float u = Vector3.Dot(w, q) * inv;
                if (u < 0f || u > 1f) continue;
                Vector3 r = Vector3.Cross(w, e1);
                float v = Vector3.Dot(d, r) * inv;
                if (v < 0f || u + v > 1f) continue;
                float dist = Vector3.Dot(e2, r) * inv;
                if (dist <= 0f || dist >= premier) continue;
                premier = dist;
                touche = true;
                normale = Vector3.Cross(e1, e2).normalized;
            }
            if (!touche) return false;
            point = o + d * premier;
            if (Vector3.Dot(normale, d) > 0f) normale = -normale;
            return true;
        }
    }
}
