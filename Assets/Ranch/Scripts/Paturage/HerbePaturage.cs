using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // L'HERBE D'UN PÂTURAGE, EN BRINS ET PAR ENDROITS (prototype, 2026-12-16, Docs/Fumier.md ; Benjamin : « on a un système d'herbe qui permet
    // de grandir, j'aimerais qu'on l'utilise pour les pâturages et qu'on voie la différence »). Posé sur un Paturage : sans lui, rien ne change.
    //  - Les mêmes plaques d'herbe que sur la carte (le prefab HerbeDessinee : maillages, matériau, distances), rase → moyenne → pleine.
    //  - Le pâturage est découpé en cases : les bêtes broutent autour d'elles, le fumier épandu fait repousser là où il est tombé. Le total reste
    //    Paturage.Herbe (0 à herbeMax), que tout le jeu lit : les cases suivent ce chiffre, et leur repousse l'augmente.
    //  - Le sol prend sa couleur case par case (de la terre nue au vert, sous les brins), plus sombre là où il y a du fumier.
    [RequireComponent(typeof(Paturage))]
    public class HerbePaturage : MonoBehaviour
    {
        [Tooltip("Le prefab HerbeDessinee : ses plaques, son matériau et ses distances.")]
        [SerializeField] HerbeDessinee modele;

        [Header("Ce qu'on voit")]
        [Tooltip("Hauteur des brins par rapport à ceux de la carte (1 : pareils, 22 cm quand l'herbe est pleine).")]
        [SerializeField, Min(0.2f)] float hauteur = 1.5f;
        [Tooltip("Côté d'une case (m).")]
        [SerializeField, Min(0.4f)] float tailleCase = 0.8f;

        [Header("L'herbe")]
        [Tooltip("Ce que mangent les bêtes ici, par rapport au réglage du jeu (1 : pareil, 6 bêtes vident ce pâturage en 1 min 30 ; 0,214 : en 7 min).")]
        [SerializeField, Range(0f, 1f)] float partConsommee = 0.214f;
        [Tooltip("COMPOST : secondes pour que l'herbe repousse de la terre nue à pleine, là où on l'a épandu.")]
        [SerializeField, Min(1f)] float secondesRepousse = 120f;
        [Tooltip("FUMIER SEUL : pareil, mais plus long (il doit d'abord se décomposer).")]
        [SerializeField, Min(1f)] float secondesRepousseFumier = 360f;
        [Tooltip("Rayon (m) couvert en épandant.")]
        [SerializeField, Min(0.5f)] float rayonEpandage = 1.6f;
        [Tooltip("Combien de fois l'herbe d'une case peut repousser avec ce qu'on y a épandu ; au-delà, il faut avancer.")]
        [SerializeField, Min(0.5f)] float repoussesMax = 4f;

        const float Intervalle = 0.2f;
        const int MaxParAppel = 1000;

        struct Plaque
        {
            public Vector3 position;
            public Quaternion rotation;
            public float x, z, echelle, seuil;
            public bool cachee;
            public bool visible;
            public byte stade;
            public Matrix4x4 matrice;
        }

        Paturage paturage;
        int nx, nz;
        float[] pousse, engrais;      // par case : l'herbe (0 à 1) ; les repousses à venir
        float[] degout;               // minutes pendant lesquelles les bêtes n'y broutent pas (fumier frais)
        bool[] epandue;
        bool[] frais;                 // le dernier épandage ici : du fumier seul (repousse lente), pas du compost
        Plaque[] plaques = new Plaque[0];
        Texture2D carte;
        Color32[] couleurs;
        int[] caseDuTexel;
        float minutes, prochain, prochainsObstacles;
        Vector3 dernierePosition;
        Quaternion derniereRotation;
        bool pret;
        readonly List<Transform> dansLHerbe = new List<Transform>();
        readonly List<Vector3> broutent = new List<Vector3>();
        readonly Matrix4x4[][] tampons = new Matrix4x4[5][];
        readonly int[] remplis = new int[5];
        readonly Plane[] plans = new Plane[6];
        Bounds boite;
        RenderParams parametres;

        // L'essai : les bêtes broutent plus vite, pour voir l'herbe baisser (fenêtre « Fumier : en direct »). Jamais gardé d'un Play à l'autre.
        [System.NonSerialized] public float vitesseEssai = 1f;
        public float PartConsommee => partConsommee * vitesseEssai;
        // Pour le journal : les touffes plantées, debout (assez d'herbe sous elles), dessinées à la dernière image.
        public string Mesure
        {
            get
            {
                int debout = 0;
                foreach (var q in plaques) if (q.visible) debout++;
                return $"touffes : {plaques.Length} plantées, {debout} debout, {dessinees} dessinées" +
                       (!modele ? ", PAS DE MODÈLE" : !modele.Materiau ? ", PAS DE MATÉRIAU" : !modele.Plaque(0) || !modele.Plaque(2) ? ", PAS DE MAILLAGE" : "");
            }
        }
        int dessinees;
        // L'herbe à venir grâce au fumier, dans l'unité de Paturage.Herbe.
        public float Reserve { get; private set; }
        float PointsParCase => paturage.HerbeMax / pousse.Length;

        void Awake()
        {
            paturage = GetComponent<Paturage>();
            nx = Mathf.Max(2, Mathf.RoundToInt(paturage.Taille.x / tailleCase));
            nz = Mathf.Max(2, Mathf.RoundToInt(paturage.Taille.y / tailleCase));
            pousse = new float[nx * nz];
            engrais = new float[nx * nz];
            degout = new float[nx * nz];
            epandue = new bool[nx * nz];
            frais = new bool[nx * nz];
            for (int i = 0; i < tampons.Length; i++) tampons[i] = new Matrix4x4[MaxParAppel];
#if UNITY_EDITOR
            // pas relié dans cette scène (faite avant, ou composant ajouté tout seul) : le prefab de l'herbe de la carte, directement
            if (!modele) modele = UnityEditor.AssetDatabase.LoadAssetAtPath<HerbeDessinee>("Assets/Ranch/Prefabs/Exterieur/Herbe/HerbeDessinee.prefab");
#endif
            if (!modele) Debug.LogWarning($"Ranch : {name} : pas de modèle d'herbe (HerbeDessinee) : les brins ne se voient pas.", this);
        }

        // Ce qui est posé dans l'herbe (un tas de fumier) l'aplatit autour : on continue de le voir.
        public void AplatirSous(Transform objet) => dansLHerbe.Add(objet);

        // ───── Lire ─────

        int Case(float x, float z) =>
            Mathf.Clamp((int)((z / paturage.Taille.y + 0.5f) * nz), 0, nz - 1) * nx + Mathf.Clamp((int)((x / paturage.Taille.x + 0.5f) * nx), 0, nx - 1);

        Vector3 Centre(int c) => new Vector3(((c % nx + 0.5f) / nx - 0.5f) * paturage.Taille.x, 0f, ((c / nx + 0.5f) / nz - 0.5f) * paturage.Taille.y);

        // L'herbe ici (0 à 1), fondue entre les cases voisines.
        float Part(float x, float z)
        {
            float fx = Mathf.Clamp((x / paturage.Taille.x + 0.5f) * nx - 0.5f, 0f, nx - 1), fz = Mathf.Clamp((z / paturage.Taille.y + 0.5f) * nz - 0.5f, 0f, nz - 1);
            int i = Mathf.Min((int)fx, nx - 2), j = Mathf.Min((int)fz, nz - 2);
            float a = fx - i, b = fz - j;
            return Mathf.Lerp(Mathf.Lerp(pousse[j * nx + i], pousse[j * nx + i + 1], a), Mathf.Lerp(pousse[(j + 1) * nx + i], pousse[(j + 1) * nx + i + 1], a), b);
        }

        public float PartEn(Vector3 monde)
        {
            Vector3 local = transform.InverseTransformPoint(monde);
            return Part(local.x, local.z);
        }

        // L'herbe que les bêtes veulent bien manger ici (rien là où il y a du fumier frais).
        public float Appetissante(Vector3 monde)
        {
            Vector3 local = transform.InverseTransformPoint(monde);
            return degout[Case(local.x, local.z)] > 0f ? 0f : Part(local.x, local.z);
        }

        // Pour le journal : l'herbe moyenne (0 à 1) là où on a épandu, et ailleurs.
        public void Comparer(out float ici, out float ailleurs)
        {
            float a = 0f, b = 0f;
            int na = 0, nb = 0;
            for (int c = 0; c < pousse.Length; c++)
                if (epandue[c]) { a += pousse[c]; na++; }
                else { b += pousse[c]; nb++; }
            ici = na > 0 ? a / na : 0f;
            ailleurs = nb > 0 ? b / nb : 0f;
        }

        // ───── La sauvegarde (FumierPaturage) ─────

        public void Sauver(EtatFumier etat)
        {
            if (pousse == null) return;   // (pâturage rangé au stock, jamais réveillé)
            etat.pousse = (float[])pousse.Clone();
            etat.engrais = (float[])engrais.Clone();
            etat.degout = (float[])degout.Clone();
            etat.epandue = (bool[])epandue.Clone();
            etat.frais = (bool[])frais.Clone();
        }

        // (une autre taille de pâturage : l'herbe se répartit d'elle-même d'après son total)
        public void Restaurer(EtatFumier etat)
        {
            int n = pousse != null ? pousse.Length : -1;
            if (etat.pousse?.Length != n || etat.engrais?.Length != n || etat.degout?.Length != n || etat.epandue?.Length != n) return;
            etat.pousse.CopyTo(pousse, 0);
            etat.engrais.CopyTo(engrais, 0);
            etat.degout.CopyTo(degout, 0);
            etat.epandue.CopyTo(epandue, 0);
            if (etat.frais?.Length == n) etat.frais.CopyTo(frais, 0);
        }

        // ───── L'épandage ─────

        // Reste-t-il de la place pour du fumier autour de ce point ?
        public bool PeutEpandre(Vector3 monde)
        {
            Vector3 local = transform.InverseTransformPoint(monde);
            float place = 0f;
            int n = 0;
            for (int c = 0; c < engrais.Length; c++)
            {
                if (Poids(c, local, rayonEpandage * rayonEpandage) <= 0f) continue;
                place += repoussesMax - engrais[c];
                n++;
            }
            return n > 0 && place / n > repoussesMax * 0.1f;
        }

        // Épand de quoi faire repousser « points » d'herbe autour d'ici (« fumierSeul » : il repousse plus lentement ; « minutesDegout » : les bêtes n'y touchent pas) ; rend ce que
        // le sol a pris.
        public float Epandre(Vector3 monde, float points, float minutesDegout, bool fumierSeul)
        {
            Vector3 local = transform.InverseTransformPoint(monde);
            float r2 = rayonEpandage * rayonEpandage, poids = 0f;
            for (int c = 0; c < engrais.Length; c++) poids += Poids(c, local, r2);
            if (poids <= 0f) return 0f;
            float aVerser = points / PointsParCase, pris = 0f;
            for (int c = 0; c < engrais.Length; c++)
            {
                float p = Poids(c, local, r2);
                if (p <= 0f) continue;
                float ajout = Mathf.Min(aVerser * p / poids, repoussesMax - engrais[c]);
                engrais[c] += ajout;
                epandue[c] = true;
                if (p > 0.1f)
                {
                    degout[c] = minutesDegout;
                    frais[c] = fumierSeul;   // (du compost par-dessus : ça accélère)
                }
                pris += ajout;
            }
            Reserve += pris * PointsParCase;
            return pris * PointsParCase;
        }

        float Poids(int c, Vector3 local, float r2)
        {
            Vector3 centre = Centre(c);
            float dx = centre.x - local.x, dz = centre.z - local.z;
            return Mathf.Max(0f, 1f - (dx * dx + dz * dz) / r2);
        }

        // ───── La vie de l'herbe (5 fois par seconde, après Paturage) ─────

        void LateUpdate()
        {
            minutes += paturage.DeltaMinutes;
            if (Time.time < prochain && pret) return;
            prochain = Time.time + Intervalle;
            if (!pret || transform.position != dernierePosition || transform.rotation != derniereRotation) Planter();
            Vivre(minutes);
            minutes = 0f;
            if (Time.time >= prochainsObstacles) CacherSousLesObjets();
            Habiller();
            ColorerLeSol();
        }

        void Vivre(float dt)
        {
            // ce qui repousse grâce au fumier
            float pas = dt * 60f / secondesRepousse, pasFumier = dt * 60f / secondesRepousseFumier, gagne = 0f, reste = 0f;
            for (int c = 0; c < pousse.Length; c++)
            {
                if (degout[c] > 0f) degout[c] -= dt;
                if (engrais[c] <= 0f) continue;
                float plus = Mathf.Min(frais[c] ? pasFumier : pas, Mathf.Min(engrais[c], 1f - pousse[c]));
                engrais[c] -= plus;
                pousse[c] += plus;
                gagne += plus;
                reste += engrais[c];
            }
            if (gagne > 0f) paturage.PousserHerbe(gagne * PointsParCase);
            Reserve = reste * PointsParCase;

            // le chiffre du pâturage a bougé (les bêtes, un cheval, la repousse naturelle) : les cases le rejoignent
            float total = 0f;
            foreach (float p in pousse) total += p;
            float ecart = paturage.Herbe / PointsParCase - total;
            if (Mathf.Abs(ecart) > pousse.Length * 0.06f) Repartir(paturage.Herbe / paturage.HerbeMax);
            else if (ecart > 0f)
            {
                float manque = pousse.Length - total;
                if (manque > 0.001f)
                    for (int c = 0; c < pousse.Length; c++) pousse[c] += (1f - pousse[c]) * Mathf.Min(1f, ecart / manque);
            }
            else if (ecart < 0f) Brouter(-ecart, total);
        }

        // Un saut (au lancement, une partie chargée, l'essai) : de l'herbe par plaques, pas un tapis égal.
        void Repartir(float part)
        {
            float total = 0f;
            for (int c = 0; c < pousse.Length; c++)
            {
                Vector3 p = Centre(c);
                float bruit = Mathf.PerlinNoise(p.x * 0.35f + 31.7f, p.z * 0.35f + 12.3f) - 0.5f;
                pousse[c] = Mathf.Clamp01(part + bruit * 2.4f * part * (1f - part) * 2f);
                total += pousse[c];
            }
            float voulu = part * pousse.Length;
            if (total > voulu && total > 0f)
                for (int c = 0; c < pousse.Length; c++) pousse[c] *= voulu / total;
            else if (total < voulu)
                for (int c = 0; c < pousse.Length; c++) pousse[c] += (1f - pousse[c]) * Mathf.Min(1f, (voulu - total) / Mathf.Max(0.001f, pousse.Length - total));
        }

        // Les bêtes broutent autour d'elles (devant leur bouche d'abord, l'herbe haute de préférence) ; sans bête : partout un peu.
        void Brouter(float quantite, float total)
        {
            if (total <= 0.001f) return;
            broutent.Clear();
            foreach (var b in Bovin.Toutes)
                if (b && b.Paturage == paturage && paturage.Contient(b.transform.position))
                    broutent.Add(transform.InverseTransformPoint(b.transform.position + b.transform.forward * 1.3f));
            if (broutent.Count == 0)
            {
                float garde = Mathf.Max(0f, 1f - quantite / total);
                for (int c = 0; c < pousse.Length; c++) pousse[c] *= garde;
                return;
            }
            foreach (var bouche in broutent)
            {
                float reste = quantite / broutent.Count;
                for (int bouchee = 0; bouchee < 12 && reste > 0.0001f; bouchee++)
                {
                    int meilleure = -1;
                    float score = float.MaxValue;
                    for (int c = 0; c < pousse.Length; c++)
                    {
                        if (pousse[c] < 0.01f || degout[c] > 0f) continue;
                        Vector3 centre = Centre(c);
                        float dx = centre.x - bouche.x, dz = centre.z - bouche.z;
                        float s = Mathf.Sqrt(dx * dx + dz * dz) - pousse[c] * 1.4f;
                        if (s < score) { score = s; meilleure = c; }
                    }
                    if (meilleure < 0)
                    {
                        // il ne reste que de l'herbe qu'elles refusent : elle n'est pas mangée
                        float garde = 0f;
                        foreach (float p in pousse) garde += p;
                        paturage.RestaurerHerbe(garde * PointsParCase);
                        return;
                    }
                    float pris = Mathf.Min(reste, Mathf.Min(0.25f, pousse[meilleure]));
                    pousse[meilleure] -= pris;
                    reste -= pris;
                }
            }
        }

        // ───── Les brins ─────

        // Les plaques en quinconce, comme sur la carte, posées sur le sol ; refaites si le pâturage est déplacé.
        void Planter()
        {
            pret = true;
            dernierePosition = transform.position;
            derniereRotation = transform.rotation;
            prochainsObstacles = 0f;
            PreparerLeSol();
            if (!modele) return;
            var liste = new List<Plaque>();
            float pas = modele.Pas, demiX = paturage.Taille.x / 2f - 0.35f, demiZ = paturage.Taille.y / 2f - 0.35f;
            var hasard = new System.Random(4127);
            float H() => (float)hasard.NextDouble();
            boite = new Bounds(transform.position, Vector3.zero);
            int rangee = 0;
            for (float z = -demiZ; z <= demiZ; z += pas, rangee++)
                for (float x = -demiX + (rangee % 2 == 0 ? 0f : pas / 2f); x <= demiX; x += pas)
                {
                    float px = Mathf.Clamp(x + (H() - 0.5f) * 0.2f, -demiX, demiX), pz = Mathf.Clamp(z + (H() - 0.5f) * 0.2f, -demiZ, demiZ);
                    Vector3 p = AuSol(px, pz);
                    Vector3 pente = Vector3.Cross(AuSol(px, pz + 0.4f) - p, AuSol(px + 0.4f, pz) - p).normalized;
                    var debout = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, pente), 0.5f);
                    liste.Add(new Plaque
                    {
                        position = p, x = px, z = pz, rotation = debout * Quaternion.Euler(0f, H() * 360f, 0f),
                        echelle = 1f + (H() - 0.5f) * 2f * modele.VariationTaille,
                        seuil = 0.02f + H() * 0.3f,     // peu d'herbe : quelques touffes, pas un tapis entier
                    });
                    boite.Encapsulate(p);
                }
            boite.Expand(2f);
            plaques = liste.ToArray();
            parametres = new RenderParams(modele.Materiau)
            {
                layer = gameObject.layer,
                shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off,
                receiveShadows = true,
                lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off,
                motionVectorMode = MotionVectorGenerationMode.ForceNoMotion,
                worldBounds = boite,
            };
        }

        Vector3 AuSol(float x, float z)
        {
            Vector3 p = transform.TransformPoint(new Vector3(x, 0f, z));
            p.y = TerrainJeu.Sol(p, transform.position.y) + 0.02f;
            return p;
        }

        // Pas de brins à travers les bacs et les râteliers.
        void CacherSousLesObjets()
        {
            prochainsObstacles = Time.time + 3f;
            var boites = new List<Bounds>();
            void Ajouter(Component objet)
            {
                if (!objet) return;
                bool premier = true;
                Bounds b = default;
                foreach (var r in objet.GetComponentsInChildren<MeshRenderer>())
                    if (premier) { b = r.bounds; premier = false; }
                    else b.Encapsulate(r.bounds);
                if (!premier) boites.Add(b);
            }
            foreach (var a in paturage.Abreuvoirs) Ajouter(a);
            foreach (var r in paturage.Rateliers) Ajouter(r);
            for (int i = 0; i < plaques.Length; i++)
            {
                Vector3 p = plaques[i].position;
                plaques[i].cachee = false;
                foreach (var b in boites)
                    if (p.x > b.min.x - 0.25f && p.x < b.max.x + 0.25f && p.z > b.min.z - 0.25f && p.z < b.max.z + 0.25f) { plaques[i].cachee = true; break; }
            }
        }

        // La hauteur de chaque plaque, d'après l'herbe qu'il y a sous elle.
        void Habiller()
        {
            dansLHerbe.RemoveAll(t => !t);
            for (int i = 0; i < plaques.Length; i++)
            {
                ref var q = ref plaques[i];
                float p = Part(q.x, q.z);
                q.visible = !q.cachee && p > q.seuil;
                if (!q.visible) continue;
                foreach (var t in dansLHerbe)
                {
                    Vector3 o = t.position;
                    float d2 = (o.x - q.position.x) * (o.x - q.position.x) + (o.z - q.position.z) * (o.z - q.position.z);
                    if (d2 < 0.16f) { q.visible = false; break; }
                    if (d2 < 0.7f) p = Mathf.Min(p, 0.15f);
                }
                if (!q.visible) continue;
                float haut = Mathf.Lerp(0.2f, 1f, p);
                q.stade = (byte)(haut < 0.42f ? 0 : haut < 0.8f ? 1 : 2);
                float large = q.echelle * Mathf.Lerp(0.5f, 1f, (p - q.seuil) / 0.15f);      // une touffe qui naît s'élargit
                q.matrice = Matrix4x4.TRS(q.position, q.rotation, new Vector3(large, q.echelle * hauteur * haut, large));
            }
        }

        void Update()
        {
            dessinees = 0;
            var camera = Camera.main;
            if (!camera || !modele || !pret) return;
            Vector3 oeil = camera.transform.position, devant = camera.transform.forward;
            float max2 = modele.DistanceMax * modele.DistanceMax, lod1 = modele.DistanceLod1 * modele.DistanceLod1, lod2 = modele.DistanceLod2 * modele.DistanceLod2;
            if (boite.SqrDistance(oeil) > max2) return;
            GeometryUtility.CalculateFrustumPlanes(camera, plans);
            if (!GeometryUtility.TestPlanesAABB(plans, boite)) return;
            for (int i = 0; i < plaques.Length; i++)
            {
                ref var q = ref plaques[i];
                if (!q.visible) continue;
                Vector3 vers = q.position - oeil;
                if (Vector3.Dot(vers, devant) < -1.5f) continue;
                float d = vers.sqrMagnitude;
                if (d > max2) continue;
                int genre = d >= lod2 ? 4 : d >= lod1 ? 3 : q.stade;
                var m = q.matrice;
                if (genre < 3)
                {
                    // la vraie plaque a déjà la hauteur de son stade
                    float f = 1f / HerbeDessinee.HauteurStade(genre);
                    m.m01 *= f;
                    m.m11 *= f;
                    m.m21 *= f;
                }
                tampons[genre][remplis[genre]++] = m;
                if (remplis[genre] == MaxParAppel) Dessiner(genre);
            }
            for (int g = 0; g < 5; g++) Dessiner(g);
        }

        void Dessiner(int genre)
        {
            int n = remplis[genre];
            remplis[genre] = 0;
            var maillage = modele.Plaque(genre);
            if (n == 0 || !maillage) return;
            Graphics.RenderMeshInstanced(parametres, maillage, 0, tampons[genre], n);
            dessinees += n;
        }

        // ───── Le sol ─────

        void PreparerLeSol()
        {
            var sol = paturage.Sol;
            var materiau = paturage.MateriauSol;
            if (!sol || !materiau) return;
            if (!carte)
            {
                carte = new Texture2D(nx, nz, TextureFormat.RGBA32, false) { name = "Herbe du pâturage", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                couleurs = new Color32[nx * nz];
                caseDuTexel = new int[nx * nz];
                materiau.mainTexture = carte;
                materiau.mainTextureScale = Vector2.one;
                materiau.mainTextureOffset = Vector2.zero;
                materiau.color = Color.white;
            }
            // (le plan d'Unity fait 10 m et a ses UV retournés ; la grille du relief garde la même convention)
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    Vector3 p = sol.transform.TransformPoint(new Vector3((0.5f - (i + 0.5f) / nx) * 10f, 0f, (0.5f - (j + 0.5f) / nz) * 10f));
                    p = transform.InverseTransformPoint(p);
                    caseDuTexel[j * nx + i] = Case(p.x, p.z);
                }
        }

        static readonly Color SolFume = new Color(0.1f, 0.07f, 0.045f), SolFrais = new Color(0.34f, 0.22f, 0.07f);   // compost, fumier frais

        void ColorerLeSol()
        {
            if (!carte) return;
            bool change = false;
            for (int t = 0; t < couleurs.Length; t++)
            {
                int c = caseDuTexel[t];
                Color32 voulue = Color.Lerp(paturage.CouleurSousLesBrins(pousse[c]), frais[c] ? SolFrais : SolFume, 0.75f * Mathf.Clamp01(engrais[c] / 1.5f) * (1f - 0.6f * pousse[c]));
                voulue.a = 255;
                if (voulue.r == couleurs[t].r && voulue.g == couleurs[t].g && voulue.b == couleurs[t].b && couleurs[t].a == 255) continue;
                couleurs[t] = voulue;
                change = true;
            }
            if (!change) return;
            carte.SetPixels32(couleurs);
            carte.Apply(false);
        }

        void OnDestroy()
        {
            if (carte) Destroy(carte);
        }
    }
}
