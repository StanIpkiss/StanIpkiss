using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ranch
{
    // L'herbe de la carte, dessinée par script (voir Docs/Exterieur.md) : le terrain d'Unity n'a pas de LOD pour ses détails, et les plaques d'herbe sont
    // trop lourdes sans LOD. Les couches d'herbe du terrain restent LA donnée (broutage, dégagement, sauvegarde : HerbeTerrain, qui n'a pas changé de rôle) ;
    // le terrain ne les dessine plus (detailObjectDistance à 0), ce script les lit et pose des plaques en quinconce, par carrés, autour de la caméra.
    //  - Près : la vraie plaque, à son stade de pousse (rase, moyenne, pleine). Plus loin : LOD1, puis LOD2. Au-delà de distanceMax : le sol.
    //  - Un carré quitte la zone : il est oublié. Un carré change (broutage, repousse, bâtiment posé) : il est refait.
    // Rien dans le jeu ne vise ce script : il suit HerbeTerrain.CasesChangees.
    // Hors Play (2026-11-08, Benjamin : « j'aimerais le voir dans l'éditeur ») : l'herbe est aussi dessinée dans la vue Scene, autour de sa caméra, au
    // moment où elle est rendue (RenderPipelineManager.beginCameraRendering) ; « visibleDansEditeur » l'éteint. Après une retouche du terrain à la main,
    // désactiver puis réactiver l'objet pour refaire les carrés.
    [ExecuteAlways]
    public class HerbeDessinee : MonoBehaviour
    {
        [Tooltip("Dessiner aussi l'herbe dans la vue Scene, hors Play (autour de la caméra de la vue).")]
        [SerializeField] bool visibleDansEditeur = true;
        float dernierRafraichissement;

        const float TailleCarre = 16f;
        const int MaxParCarre = 620, MaxParAppel = 1000;

        [Header("Les plaques")]
        [SerializeField] Mesh plaqueRase;
        [SerializeField] Mesh plaqueMoyenne;
        [SerializeField] Mesh plaquePleine;
        [SerializeField] Mesh plaqueLod1;
        [SerializeField] Mesh plaqueLod2;
        [SerializeField] Material materiau;

        [Header("Distances (m)")]
        [Tooltip("Jusqu'ici, la vraie plaque (la plus lourde).")]
        [SerializeField, Min(1f)] float distanceLod1 = 8f;
        [Tooltip("Jusqu'ici, LOD1 ; au-delà, LOD2.")]
        [SerializeField, Min(2f)] float distanceLod2 = 25f;
        [Tooltip("Plus loin, plus d'herbe : le sol prend le relais. C'est le réglage qui pèse le plus.")]
        [SerializeField, Min(10f)] float distanceMax = 100f;
        [Tooltip("Sur ces derniers mètres, l'herbe s'abaisse jusqu'au sol au lieu d'apparaître d'un coup.")]
        [SerializeField, Min(1f)] float fondu = 15f;

        [Header("Où")]
        [Tooltip("Vide : le terrain du jeu (TerrainJeu.Principal), dont l'herbe est dans ses couches de détails. Sinon ce terrain-là (la vitrine).")]
        [SerializeField] Terrain terrainVise;
        [Tooltip("Pour un terrain sans couches de détails : l'herbe pousse là où cette couche de sol domine (son nom, ex. « Sol_Herbe »).")]
        [SerializeField] string coucheHerbe = "";
        [Tooltip("Part de la couche d'herbe au-dessus de laquelle le sol est entièrement couvert (en dessous, l'herbe se clairsème).")]
        [SerializeField, Range(0.05f, 1f)] float seuilCoucheHerbe = 0.6f;

        [Header("Pose")]
        [Tooltip("Écart entre deux plaques voisines. 0,68 : elles se touchent toutes.")]
        [SerializeField, Min(0.3f)] float pas = 0.68f;
        [Tooltip("Décalage au hasard de chaque plaque.")]
        [SerializeField, Min(0f)] float desordre = 0.1f;
        [Tooltip("Touffes du terrain (toutes couches) pour qu'une case soit entièrement couverte ; en dessous, l'herbe se clairsème.")]
        [SerializeField, Min(0.1f)] float touffesPourTapisComplet = 2f;
        [Tooltip("Variation de la taille d'une plaque à l'autre (0,15 : ±15 %).")]
        [SerializeField, Range(0f, 0.4f)] float variationTaille = 0.12f;
        [Tooltip("0 : droite sur une pente ; 1 : couchée sur le sol.")]
        [SerializeField, Range(0f, 1f)] float suitLaPente = 0.5f;
        [Tooltip("Pas d'herbe sur cette couche de sol (le désert).")]
        [SerializeField] string coucheSansHerbe = "Sable";
        [SerializeField, Range(0f, 1f)] float seuilSansHerbe = 0.4f;
        [Tooltip("Temps maximum par image pour préparer de nouveaux carrés (millisecondes).")]
        [SerializeField, Min(0.1f)] float millisecondesParImage = 2f;

        [Header("Mesure (lecture seule, en Play)")]
        [SerializeField] int carresGardes;
        [SerializeField] int plaquesDessinees;
        [SerializeField] int trianglesDessines;
        [SerializeField] int appelsDeDessin;

        // Les plaques et leurs réglages, pour l'herbe des pâturages (HerbePaturage lit le prefab) : 0 rase, 1 moyenne, 2 pleine, 3 LOD1, 4 LOD2.
        public Mesh Plaque(int genre) => genre switch { 0 => plaqueRase, 1 => plaqueMoyenne, 2 => plaquePleine, 3 => plaqueLod1, _ => plaqueLod2 };
        public static float HauteurStade(int stade) => HauteurDuStade[stade];
        public Material Materiau => materiau;
        public float DistanceLod1 => distanceLod1;
        public float DistanceLod2 => distanceLod2;
        public float DistanceMax => distanceMax;
        public float Pas => pas;
        public float VariationTaille => variationTaille;

        // Un carré : les plaques déjà calculées. La matrice porte la hauteur du stade (pour LOD1 et LOD2) ; la vraie plaque du stade la retire.
        class Carre
        {
            public Vector2Int cle;
            public readonly Matrix4x4[] matrices = new Matrix4x4[MaxParCarre];
            public readonly byte[] stades = new byte[MaxParCarre];
            public int nombre;
            public Bounds boite;
            public bool sale;
            // Le poids de la couche « sans herbe » du sol sur la zone du carré (le sol ne change pas en jeu) : gardé pour ne pas relire les cartes de sol à chaque refonte.
            public float[] poidsSol;
            public int solX0, solZ0, solW, solH, solIndice, solGeneration;
            public bool solPret;
        }

        static readonly float[] HauteurDuStade = { 0.27f, 0.58f, 1f };
        static readonly int IdFondu = Shader.PropertyToID("_HerbeFondu");

        readonly Dictionary<Vector2Int, Carre> carres = new Dictionary<Vector2Int, Carre>();
        readonly Stack<Carre> libres = new Stack<Carre>();
        readonly List<Vector2Int> aPoser = new List<Vector2Int>();
        readonly List<Vector2Int> aOublier = new List<Vector2Int>();
        readonly Plane[] plans = new Plane[6];
        readonly Stopwatch chrono = new Stopwatch();
        readonly Matrix4x4[][] tampons = new Matrix4x4[5][];
        readonly int[] remplis = new int[5];
        readonly Mesh[] maillages = new Mesh[5];
        readonly int[] trianglesPar = new int[5];
        // Le tampon des touffes par case, réutilisé d'un carré à l'autre (pas = largeur de la zone lue).
        int[] sommeTampon = new int[0];
        // Le frustum un peu élargi, pour écarter les plaques hors champ : normales (x, y, z) et distances des 6 plans.
        readonly Plane[] plansLarges = new Plane[6];
        readonly float[] planNormales = new float[18];
        readonly float[] planDistances = new float[6];
        float rayonMaillage, ventMaillage;

        Terrain terrain;
        int generationSol;
        TerrainData donnees;
        int indexSansHerbe = -1, indexHerbe = -1, nombreCouches;
        Vector2Int dernierCarre = new Vector2Int(int.MaxValue, int.MaxValue);
        bool listeAJour;
        RenderParams parametres;

        void OnEnable()
        {
            HerbeTerrain.CasesChangees += QuandCasesChangent;
            for (int i = 0; i < tampons.Length; i++) tampons[i] ??= new Matrix4x4[MaxParAppel];
            maillages[0] = plaqueRase;
            maillages[1] = plaqueMoyenne;
            maillages[2] = plaquePleine;
            maillages[3] = plaqueLod1;
            maillages[4] = plaqueLod2;
            for (int i = 0; i < 5; i++) trianglesPar[i] = maillages[i] ? (int)maillages[i].GetIndexCount(0) / 3 : 0;
            CalculerRayonDesPlaques();
            parametres = new RenderParams(materiau)
            {
                layer = gameObject.layer,
                shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off,
                receiveShadows = true,
                lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off,
                motionVectorMode = MotionVectorGenerationMode.ForceNoMotion,
            };
            if (!Application.isPlaying) RenderPipelineManager.beginCameraRendering += DessinerDansEditeur;
        }

        // Oublie toutes les plaques calculées : elles seront reposées d'après la carte d'herbe actuelle (2026-11-08 : après un nouveau semis de
        // l'éditeur, l'herbe gardée en mémoire restait affichée, routes comprises). Appelé par SemerHerbeCarte.
        public void Rafraichir()
        {
            foreach (var c in carres.Values) libres.Push(c);
            carres.Clear();
            aPoser.Clear();
            listeAJour = false;
            dernierCarre = new Vector2Int(int.MaxValue, int.MaxValue);
            generationSol++;      // les poids de sol gardés par les carrés ne valent plus
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= DessinerDansEditeur;
            HerbeTerrain.CasesChangees -= QuandCasesChangent;
            Shader.SetGlobalVector(IdFondu, Vector4.zero);     // l'herbe du terrain des autres scènes n'est pas concernée
            foreach (var c in carres.Values) libres.Push(c);
            carres.Clear();
            dernierCarre = new Vector2Int(int.MaxValue, int.MaxValue);
        }

        bool Pret()
        {
            var voulu = terrainVise ? terrainVise : TerrainJeu.Principal;
            if (!terrain || terrain != voulu)
            {
                terrain = voulu;
                generationSol++;      // les poids de sol gardés par les carrés ne valent plus
                donnees = terrain ? terrain.terrainData : null;
                indexSansHerbe = indexHerbe = -1;
                nombreCouches = 0;
                if (donnees)
                {
                    nombreCouches = donnees.detailPrototypes.Length;   // lu une fois : chaque lecture recopie tout le tableau
                    var couches = donnees.terrainLayers;
                    for (int i = 0; i < couches.Length; i++)
                    {
                        if (couches[i] && couches[i].name == coucheSansHerbe) indexSansHerbe = i;
                        if (couches[i] && !string.IsNullOrEmpty(coucheHerbe) && couches[i].name == coucheHerbe) indexHerbe = i;
                    }
                }
            }
            return donnees && materiau && plaquePleine && plaqueLod1 && plaqueLod2 && plaqueRase && plaqueMoyenne
                && (donnees.detailWidth > 0 && nombreCouches > 0 || indexHerbe >= 0);
        }

        // Hors Play : juste avant que la vue Scene soit rendue, l'herbe autour de sa caméra, pour elle seule.
        void DessinerDansEditeur(ScriptableRenderContext contexte, Camera camera)
        {
            if (Application.isPlaying || !visibleDansEditeur || !camera || camera.cameraType != CameraType.SceneView || !Pret()) return;
#if UNITY_EDITOR
            // Un prefab ouvert (Benjamin, 2026-11-10 : de l'herbe partout dans le prefab du boucher) : la vue Scene montre le prefab,
            // pas la carte, donc pas d'herbe.
            if (UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage() != null
                || UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(camera.scene)) return;
            // Pendant que le terrain est sélectionné (Benjamin peint l'herbe avec l'outil « Paint Details », 2026-11-09), les plaques sont refaites
            // toutes les demi-secondes : la peinture apparaît sans désactiver l'objet. Refaites, pas oubliées : pas de clignotement.
            if (terrain && UnityEditor.Selection.activeGameObject == terrain.gameObject && Time.realtimeSinceStartup - dernierRafraichissement > 0.5f)
            {
                dernierRafraichissement = Time.realtimeSinceStartup;
                foreach (var c in carres.Values) c.sale = true;
                listeAJour = false;
            }
#endif
            Vector3 oeil = camera.transform.position;
            Shader.SetGlobalVector(IdFondu, new Vector4(distanceMax - fondu, distanceMax, 0f, 0f));
            MettreAJourLesCarres(oeil);
            parametres.camera = camera;
            Dessiner(camera, oeil);
            parametres.camera = null;
            carresGardes = carres.Count;
#if UNITY_EDITOR
            // des carrés restent à poser (2 ms par image) : la vue se redessine pour les finir
            if (aPoser.Count > 0) UnityEditor.SceneView.RepaintAll();
#endif
        }

        void Update()
        {
            if (!Application.isPlaying) return;     // hors Play : DessinerDansEditeur
            var camera = Camera.main;
            if (!camera || !Pret()) return;
            Vector3 oeil = camera.transform.position;
            Shader.SetGlobalVector(IdFondu, new Vector4(distanceMax - fondu, distanceMax, 0f, 0f));
            MettreAJourLesCarres(oeil);
            Dessiner(camera, oeil);
            carresGardes = carres.Count;
        }

        // ───── Les carrés autour de la caméra ─────

        static Vector2Int CleDe(float x, float z) => new Vector2Int(Mathf.FloorToInt(x / TailleCarre), Mathf.FloorToInt(z / TailleCarre));

        // Le carré du plus petit écart (m) entre la case de l'œil et ce carré, l'œil pouvant être n'importe où dans sa case (0 pour la case et ses voisines).
        static float EcartCarre2(Vector2Int ici, Vector2Int cle)
        {
            float dx = Mathf.Max(0, Mathf.Abs(cle.x - ici.x) - 1) * TailleCarre;
            float dz = Mathf.Max(0, Mathf.Abs(cle.y - ici.y) - 1) * TailleCarre;
            return dx * dx + dz * dz;
        }

        void MettreAJourLesCarres(Vector3 oeil)
        {
            var ici = CleDe(oeil.x, oeil.z);
            if (ici != dernierCarre || !listeAJour)
            {
                dernierCarre = ici;
                listeAJour = true;
                // Seuls les carrés qui peuvent entrer dans la portée d'affichage depuis la case de l'œil (ou depuis une case voisine, d'où une marge d'une case et demie)
                // sont posés ; un carré n'est oublié qu'une case plus loin encore, pour ne pas le refaire en allers-retours sur une limite.
                float portee = distanceMax + TailleCarre * 1.5f + 2f;
                float portee2 = portee * portee, oubli = portee + TailleCarre, oubli2 = oubli * oubli;
                int r = Mathf.CeilToInt(portee / TailleCarre) + 1;
                aPoser.Clear();
                for (int j = -r; j <= r; j++)
                    for (int i = -r; i <= r; i++)
                    {
                        var cle = new Vector2Int(ici.x + i, ici.y + j);
                        if (EcartCarre2(ici, cle) > portee2) continue;
                        if (!carres.TryGetValue(cle, out var c) || c.sale) aPoser.Add(cle);
                    }
                aPoser.Sort((a, b) => (a - ici).sqrMagnitude.CompareTo((b - ici).sqrMagnitude));

                aOublier.Clear();
                foreach (var cle in carres.Keys)
                    if (EcartCarre2(ici, cle) > oubli2) aOublier.Add(cle);
                foreach (var cle in aOublier)
                {
                    libres.Push(carres[cle]);
                    carres.Remove(cle);
                }
            }

            chrono.Restart();
            int fait = 0;
            while (fait < aPoser.Count && (fait == 0 || chrono.Elapsed.TotalMilliseconds < millisecondesParImage))
            {
                Poser(aPoser[fait]);
                fait++;
            }
            aPoser.RemoveRange(0, fait);
        }

        void Poser(Vector2Int cle)
        {
            if (!carres.TryGetValue(cle, out var c))
            {
                c = libres.Count > 0 ? libres.Pop() : new Carre();
                c.cle = cle;
                c.solPret = false;      // un carré recyclé vient d'un autre endroit
                carres[cle] = c;
            }
            c.sale = false;
            c.nombre = 0;
            if (nombreCouches == 0)
            {
                PoserSurLaCouche(c);
                return;
            }

            Vector3 origine = terrain.transform.position, taille = donnees.size;
            float x0 = cle.x * TailleCarre, z0 = cle.y * TailleCarre;
            int largeur = donnees.detailWidth, hauteur = donnees.detailHeight;
            float coteX = taille.x / largeur, coteZ = taille.z / hauteur;
            int i0 = Mathf.Clamp(Mathf.FloorToInt((x0 - desordre - origine.x) / coteX), 0, largeur - 1);
            int j0 = Mathf.Clamp(Mathf.FloorToInt((z0 - desordre - origine.z) / coteZ), 0, hauteur - 1);
            int i1 = Mathf.Clamp(Mathf.CeilToInt((x0 + TailleCarre + desordre - origine.x) / coteX), 0, largeur - 1);
            int j1 = Mathf.Clamp(Mathf.CeilToInt((z0 + TailleCarre + desordre - origine.z) / coteZ), 0, hauteur - 1);
            int w = i1 - i0 + 1, h = j1 - j0 + 1;
            if (sommeTampon.Length < w * h) sommeTampon = new int[w * h];
            var somme = sommeTampon;      // à plat : la case (i, j) est en j * w + i
            Array.Clear(somme, 0, w * h);
            bool quelqueChose = false;
            for (int l = 0; l < nombreCouches; l++)
            {
                var couche = donnees.GetDetailLayer(i0, j0, w, h, l);
                for (int j = 0; j < h; j++)
                    for (int i = 0; i < w; i++)
                    {
                        somme[j * w + i] += couche[j, i];
                        quelqueChose |= couche[j, i] > 0;
                    }
            }
            if (!quelqueChose)
            {
                return;
            }

            float[] poidsSol = null;      // poids de la couche « sans herbe », à plat : la case (si, sj) est en sj * solW + si
            int solX0 = 0, solZ0 = 0, solW = 0, solH = 0;
            float coteSolX = 1f, coteSolZ = 1f;
            if (indexSansHerbe >= 0)
            {
                int resolution = donnees.alphamapResolution;
                coteSolX = taille.x / resolution;
                coteSolZ = taille.z / resolution;
                solX0 = Mathf.Clamp(Mathf.FloorToInt((x0 - desordre - origine.x) / coteSolX), 0, resolution - 1);
                solZ0 = Mathf.Clamp(Mathf.FloorToInt((z0 - desordre - origine.z) / coteSolZ), 0, resolution - 1);
                solW = Mathf.Clamp(Mathf.CeilToInt((TailleCarre + 2f * desordre) / coteSolX) + 1, 1, resolution - solX0);
                solH = Mathf.Clamp(Mathf.CeilToInt((TailleCarre + 2f * desordre) / coteSolZ) + 1, 1, resolution - solZ0);
                // Les cartes de sol ne sont écrites que par les outils de l'éditeur, jamais en jeu : relues seulement si la zone, la couche ou le terrain ont changé.
                if (!c.solPret || c.solGeneration != generationSol || c.solIndice != indexSansHerbe
                    || c.solX0 != solX0 || c.solZ0 != solZ0 || c.solW != solW || c.solH != solH)
                {
                    var sol = donnees.GetAlphamaps(solX0, solZ0, solW, solH);
                    if (c.poidsSol == null || c.poidsSol.Length < solW * solH) c.poidsSol = new float[solW * solH];
                    for (int j = 0; j < solH; j++)
                        for (int i = 0; i < solW; i++)
                            c.poidsSol[j * solW + i] = sol[j, i, indexSansHerbe];
                    c.solX0 = solX0;
                    c.solZ0 = solZ0;
                    c.solW = solW;
                    c.solH = solH;
                    c.solIndice = indexSansHerbe;
                    c.solGeneration = generationSol;
                    c.solPret = true;
                }
                poidsSol = c.poidsSol;
            }

            float bas = float.MaxValue, haut = float.MinValue;
            int rangee0 = Mathf.FloorToInt(z0 / pas), rangee1 = Mathf.CeilToInt((z0 + TailleCarre) / pas);
            for (int rangee = rangee0; rangee <= rangee1; rangee++)
            {
                float decalage = (rangee & 1) == 0 ? 0f : pas * 0.5f;
                int col0 = Mathf.FloorToInt((x0 - decalage) / pas), col1 = Mathf.CeilToInt((x0 + TailleCarre - decalage) / pas);
                for (int col = col0; col <= col1; col++)
                {
                    float gx = col * pas + decalage, gz = rangee * pas;
                    if (gx < x0 || gx >= x0 + TailleCarre || gz < z0 || gz >= z0 + TailleCarre) continue;      // chaque plaque n'est que dans un carré
                    if (c.nombre >= MaxParCarre) break;
                    float px = gx + (Hasard(col, rangee, 1) - 0.5f) * 2f * desordre;
                    float pz = gz + (Hasard(col, rangee, 2) - 0.5f) * 2f * desordre;
                    int ci = Mathf.FloorToInt((px - origine.x) / coteX) - i0, cj = Mathf.FloorToInt((pz - origine.z) / coteZ) - j0;
                    if (ci < 0 || cj < 0 || ci >= w || cj >= h) continue;
                    float couverture = somme[cj * w + ci] / touffesPourTapisComplet;
                    if (couverture <= 0f || Hasard(col, rangee, 3) >= couverture) continue;
                    if (poidsSol != null)
                    {
                        int si = Mathf.Clamp(Mathf.FloorToInt((px - origine.x) / coteSolX) - solX0, 0, solW - 1);
                        int sj = Mathf.Clamp(Mathf.FloorToInt((pz - origine.z) / coteSolZ) - solZ0, 0, solH - 1);
                        if (poidsSol[sj * solW + si] > seuilSansHerbe) continue;
                    }

                    float pousse = HerbeTerrain.PartRepoussee(donnees, new Vector2Int(ci + i0, cj + j0));
                    int stade = pousse < 0.45f ? 0 : pousse < 0.85f ? 1 : 2;
                    var position = new Vector3(px, 0f, pz);
                    position.y = terrain.SampleHeight(position) + origine.y;
                    Vector3 normale = donnees.GetInterpolatedNormal((px - origine.x) / taille.x, (pz - origine.z) / taille.z);
                    var pente = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, normale), suitLaPente);
                    var rotation = pente * Quaternion.Euler(0f, Hasard(col, rangee, 4) * 360f, 0f);
                    float echelle = 1f + (Hasard(col, rangee, 5) - 0.5f) * 2f * variationTaille;
                    float hauteurPlaque = echelle * HauteurDuStade[stade];
                    c.matrices[c.nombre] = Matrix4x4.TRS(position, rotation, new Vector3(echelle, hauteurPlaque, echelle));
                    c.stades[c.nombre] = (byte)stade;
                    c.nombre++;
                    bas = Mathf.Min(bas, position.y);
                    haut = Mathf.Max(haut, position.y);
                }
            }
            if (c.nombre == 0) return;
            var centre = new Vector3(x0 + TailleCarre / 2f, (bas + haut) / 2f, z0 + TailleCarre / 2f);
            c.boite = new Bounds(centre, new Vector3(TailleCarre + 2f, haut - bas + 2f, TailleCarre + 2f));
        }

        // Un terrain sans couches de détails (la vitrine) : l'herbe pleine partout où la couche d'herbe du sol domine, seulement sur le terrain.
        void PoserSurLaCouche(Carre c)
        {
            Vector3 origine = terrain.transform.position, taille = donnees.size;
            float x0 = c.cle.x * TailleCarre, z0 = c.cle.y * TailleCarre;
            if (x0 + TailleCarre < origine.x || z0 + TailleCarre < origine.z || x0 > origine.x + taille.x || z0 > origine.z + taille.z) return;
            int resolution = donnees.alphamapResolution;
            float coteX = taille.x / resolution, coteZ = taille.z / resolution;
            int sx0 = Mathf.Clamp(Mathf.FloorToInt((x0 - desordre - origine.x) / coteX), 0, resolution - 1);
            int sz0 = Mathf.Clamp(Mathf.FloorToInt((z0 - desordre - origine.z) / coteZ), 0, resolution - 1);
            int sw = Mathf.Clamp(Mathf.CeilToInt((TailleCarre + 2f * desordre) / coteX) + 1, 1, resolution - sx0);
            int sh = Mathf.Clamp(Mathf.CeilToInt((TailleCarre + 2f * desordre) / coteZ) + 1, 1, resolution - sz0);
            var sol = donnees.GetAlphamaps(sx0, sz0, sw, sh);

            float bas = float.MaxValue, haut = float.MinValue;
            int rangee0 = Mathf.FloorToInt(z0 / pas), rangee1 = Mathf.CeilToInt((z0 + TailleCarre) / pas);
            for (int rangee = rangee0; rangee <= rangee1; rangee++)
            {
                float decalage = (rangee & 1) == 0 ? 0f : pas * 0.5f;
                int col0 = Mathf.FloorToInt((x0 - decalage) / pas), col1 = Mathf.CeilToInt((x0 + TailleCarre - decalage) / pas);
                for (int col = col0; col <= col1; col++)
                {
                    float gx = col * pas + decalage, gz = rangee * pas;
                    if (gx < x0 || gx >= x0 + TailleCarre || gz < z0 || gz >= z0 + TailleCarre) continue;
                    if (c.nombre >= MaxParCarre) break;
                    float px = gx + (Hasard(col, rangee, 1) - 0.5f) * 2f * desordre;
                    float pz = gz + (Hasard(col, rangee, 2) - 0.5f) * 2f * desordre;
                    if (px < origine.x || pz < origine.z || px >= origine.x + taille.x || pz >= origine.z + taille.z) continue;
                    int si = Mathf.Clamp(Mathf.FloorToInt((px - origine.x) / coteX) - sx0, 0, sw - 1);
                    int sj = Mathf.Clamp(Mathf.FloorToInt((pz - origine.z) / coteZ) - sz0, 0, sh - 1);
                    float couverture = sol[sj, si, indexHerbe] / seuilCoucheHerbe;
                    if (couverture <= 0f || Hasard(col, rangee, 3) >= couverture) continue;

                    var position = new Vector3(px, 0f, pz);
                    position.y = terrain.SampleHeight(position) + origine.y;
                    Vector3 normale = donnees.GetInterpolatedNormal((px - origine.x) / taille.x, (pz - origine.z) / taille.z);
                    var pente = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, normale), suitLaPente);
                    var rotation = pente * Quaternion.Euler(0f, Hasard(col, rangee, 4) * 360f, 0f);
                    float echelle = 1f + (Hasard(col, rangee, 5) - 0.5f) * 2f * variationTaille;
                    c.matrices[c.nombre] = Matrix4x4.TRS(position, rotation, new Vector3(echelle, echelle, echelle));
                    c.stades[c.nombre] = 2;
                    c.nombre++;
                    bas = Mathf.Min(bas, position.y);
                    haut = Mathf.Max(haut, position.y);
                }
            }
            if (c.nombre == 0) return;
            var centre = new Vector3(x0 + TailleCarre / 2f, (bas + haut) / 2f, z0 + TailleCarre / 2f);
            c.boite = new Bounds(centre, new Vector3(TailleCarre + 2f, haut - bas + 2f, TailleCarre + 2f));
        }

        // Toujours le même nombre pour la même plaque : l'herbe ne change pas quand un carré est refait.
        static float Hasard(int x, int y, int graine)
        {
            uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(graine * 83492791);
            h ^= h >> 13;
            h *= 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777216f;
        }

        void QuandCasesChangent(TerrainData d, RectInt cases)
        {
            if (d != donnees || !terrain) return;
            Vector3 o = terrain.transform.position;
            float coteX = d.size.x / d.detailWidth, coteZ = d.size.z / d.detailHeight;
            var a = CleDe(o.x + cases.xMin * coteX - desordre, o.z + cases.yMin * coteZ - desordre);
            var b = CleDe(o.x + cases.xMax * coteX + desordre, o.z + cases.yMax * coteZ + desordre);
            for (int j = a.y; j <= b.y; j++)
                for (int i = a.x; i <= b.x; i++)
                    if (carres.TryGetValue(new Vector2Int(i, j), out var c))
                    {
                        c.sale = true;
                        listeAJour = false;
                    }
        }

        // ───── Le dessin ─────

        void Dessiner(Camera camera, Vector3 oeil)
        {
            GeometryUtility.CalculateFrustumPlanes(camera, plans);
            float max2 = distanceMax * distanceMax, lod1 = distanceLod1 * distanceLod1, lod2 = distanceLod2 * distanceLod2;
            plaquesDessinees = trianglesDessines = appelsDeDessin = 0;
            for (int i = 0; i < remplis.Length; i++) remplis[i] = 0;
            parametres.worldBounds = new Bounds(oeil, Vector3.one * (distanceMax * 2f + 40f));

            // Pour les carrés proches, chaque plaque est écartée si sa sphère est hors d'un frustum élargi (les côtés de 25 %, pour qu'une caméra qui tourne avant ce
            // calcul, dans la même image, ne laisse pas de trou au bord) ; sphère = plaque + échelle maximale + inclinaison + vent du shader + marge.
            GeometryUtility.CalculateFrustumPlanes(Matrix4x4.Scale(new Vector3(0.8f, 0.8f, 1f)) * camera.projectionMatrix * camera.worldToCameraMatrix, plansLarges);
            for (int p = 0; p < 6; p++)
            {
                Vector3 n = plansLarges[p].normal;
                float longueur = Mathf.Max(n.magnitude, 1e-6f);      // normales unitaires, par sécurité
                planNormales[p * 3] = n.x / longueur;
                planNormales[p * 3 + 1] = n.y / longueur;
                planNormales[p * 3 + 2] = n.z / longueur;
                planDistances[p] = plansLarges[p].distance / longueur;
            }
            float rayonPlaque = Mathf.Max(1.5f, rayonMaillage * (1f + variationTaille)) + ventMaillage + 0.5f;

            foreach (var c in carres.Values)
            {
                if (c.nombre == 0) continue;
                float proche = c.boite.SqrDistance(oeil);
                if (proche > max2 || !GeometryUtility.TestPlanesAABB(plans, c.boite)) continue;
                if (proche >= lod2)
                {
                    // tout le carré est loin : ses matrices telles quelles, sans les parcourir
                    var loin = parametres;
                    loin.worldBounds = c.boite;
                    Graphics.RenderMeshInstanced(loin, plaqueLod2, 0, c.matrices, c.nombre);
                    Compter(4, c.nombre);
                    continue;
                }
                for (int k = 0; k < c.nombre; k++)
                {
                    ref Matrix4x4 m = ref c.matrices[k];
                    if (HorsChamp(m.m03, m.m13, m.m23, rayonPlaque)) continue;
                    float dx = m.m03 - oeil.x, dy = m.m13 - oeil.y, dz = m.m23 - oeil.z;
                    float d = dx * dx + dy * dy + dz * dz;
                    if (d >= lod2) Ajouter(4, m);
                    else if (d >= lod1) Ajouter(3, m);
                    else
                    {
                        int stade = c.stades[k];
                        Ajouter(stade, stade == 2 ? m : SansHauteurDuStade(m, stade));
                    }
                }
            }
            for (int i = 0; i < remplis.Length; i++) Vider(i);
        }

        // Le rayon de la sphère qui contient une plaque quelle que soit sa rotation (au pied, à l'échelle 1), et le plus loin que le vent du shader déplace une pointe.
        void CalculerRayonDesPlaques()
        {
            rayonMaillage = ventMaillage = 0f;
            for (int i = 0; i < maillages.Length; i++)
            {
                if (!maillages[i]) continue;
                Bounds b = maillages[i].bounds;
                float ex = Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x)), ey = Mathf.Max(Mathf.Abs(b.min.y), Mathf.Abs(b.max.y)), ez = Mathf.Max(Mathf.Abs(b.min.z), Mathf.Abs(b.max.z));
                rayonMaillage = Mathf.Max(rayonMaillage, Mathf.Sqrt(ex * ex + ey * ey + ez * ez));
                ventMaillage = Mathf.Max(ventMaillage, 1.2f * Mathf.Max(b.max.y, 0f));      // vent commun : la pointe est poussée de 1,2 fois sa hauteur au plus
            }
            if (materiau && materiau.HasProperty("_ForceVent")) ventMaillage = Mathf.Max(ventMaillage, materiau.GetFloat("_ForceVent") * 1.75f);      // vent propre au matériau
        }

        bool HorsChamp(float x, float y, float z, float rayon)
        {
            for (int p = 0, i = 0; p < 6; p++, i += 3)
                if (planNormales[i] * x + planNormales[i + 1] * y + planNormales[i + 2] * z + planDistances[p] < -rayon) return true;
            return false;
        }

        // La plaque rase ou moyenne a déjà sa hauteur : on retire celle que porte la matrice pour LOD1 et LOD2.
        static Matrix4x4 SansHauteurDuStade(Matrix4x4 m, int stade)
        {
            float f = 1f / HauteurDuStade[stade];
            m.m01 *= f;
            m.m11 *= f;
            m.m21 *= f;
            return m;
        }

        void Ajouter(int genre, in Matrix4x4 m)
        {
            tampons[genre][remplis[genre]++] = m;
            if (remplis[genre] == MaxParAppel) Vider(genre);
        }

        void Vider(int genre)
        {
            int n = remplis[genre];
            if (n == 0) return;
            Graphics.RenderMeshInstanced(parametres, maillages[genre], 0, tampons[genre], n);
            Compter(genre, n);
            remplis[genre] = 0;
        }

        void Compter(int genre, int n)
        {
            plaquesDessinees += n;
            trianglesDessines += n * trianglesPar[genre];
            appelsDeDessin++;
        }
    }
}
