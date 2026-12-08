using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ranch.Editeur
{
    using Arbre = ForetDesCollinesDonnees.Arbre;

    // LA FORÊT DES COLLINES (2026-12-08, Benjamin : « on enlève tous les arbres des collines non jouables, tout le tour de la map ; tester des
    // effets de feuillage qui rendent beau mais ne coûtent pas de performance » ; « pas dans la map au centre ») : les sapins des collines (à plus
    // de MargeHorsZone m hors de la zone jouable) quittent le terrain et sont dessinés par ForetDesCollines (Scripts/Systeme), Docs/Exterieur.md.
    // CHOIX DE BENJAMIN (2026-12-08, après l'essai) :
    //  - au pied des collines (jusqu'à DebutCanopee m du bord), les vrais sapins, dessinés EN SÉRIE (mêmes prefabs, mêmes niveaux de détail) ;
    //  - au-delà, la CANOPÉE EN RELIEF : la pointe de chaque sapin (deux étages de 5 pans, des cônes en série) et une nappe à grandes facettes
    //    qui suit la colline là où les sapins sont serrés. Shader Ranch/ForetCanopee, aux couleurs des sapins, qui suit les saisons ;
    //    lisière (nappe en retrait, sapins du bord un par un, dessous sombre) et couleurs (bosquets, teintes) retouchées ;
    //  - « il en faudrait beaucoup plus, sinon les montagnes seront nues » : l'outil de la carte plante d'autres sapins dans les collines
    //    (ForetCollinesCarte.cs) ; ils ne passent jamais par le terrain.
    // (Le premier essai fusionnait les maillages des sapins par carrés : ~240 Ko par sapin sur le disque, abandonné le même jour.)
    public static class ForetCollines
    {
        // Au-delà de tant de mètres hors de la zone jouable, un arbre est « dans les collines » (les murs invisibles sont à 18 m du bord).
        public const float MargeHorsZone = 20f;
        // Faux sapins au pied, canopée au-delà de tant de mètres hors de la zone jouable (« pas au pied des collines : on peut voir ça de près »).
        public const float DebutCanopee = 150f;
        const string DossierMateriaux = "Assets/Ranch/Genere/Materiaux/Exterieur/Foret";
        const string CheminCanopee = DossierMateriaux + "/M_ForetCanopee.mat";
        const string SapinSaisons = "Assets/Ranch/Genere/Materiaux/Exterieur/M_Sapin_Saisons.mat";

        public static Arbre DuTerrain(TerrainData donnees, Vector3 origine, TreeInstance a) => new Arbre
        {
            pied = origine + Vector3.Scale(a.position, donnees.size),
            rotation = a.rotation,
            largeur = a.widthScale,
            hauteur = a.heightScale,
            sorte = a.prototypeIndex,
        };

        public static float HorsZone(Arbre a) => ConstructeurScene.DistanceHorsZoneJouable(a.pied.x, a.pied.z);

        // ───── Ce qu'on sait de chaque sorte de sapin (son prefab d'arbre du terrain) : sa hauteur et sa ramure ─────

        static (float hauteur, float rayon)[] LireSortes(TreePrototype[] prototypes)
        {
            var sortes = new (float, float)[prototypes.Length];
            for (int i = 0; i < prototypes.Length; i++)
            {
                sortes[i] = (10f, 2.5f);
                var prefab = prototypes[i].prefab;
                if (!prefab) continue;
                var racine = prefab.transform.worldToLocalMatrix;
                var groupe = prefab.GetComponent<LODGroup>();
                var renderers = groupe && groupe.GetLODs().Length > 0 ? groupe.GetLODs()[0].renderers : prefab.GetComponentsInChildren<Renderer>(true);
                var bornes = new Bounds();
                bool premiere = true;
                foreach (var r in renderers)
                {
                    if (!r) continue;
                    var filtre = r.GetComponent<MeshFilter>();
                    if (!filtre || !filtre.sharedMesh) continue;
                    var dansPrefab = racine * r.transform.localToWorldMatrix;
                    var b = filtre.sharedMesh.bounds;
                    for (int c = 0; c < 8; c++)
                    {
                        var coin = dansPrefab.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1)));
                        if (premiere) { bornes = new Bounds(coin, Vector3.zero); premiere = false; }
                        else bornes.Encapsulate(coin);
                    }
                }
                if (!premiere) sortes[i] = (Mathf.Max(1f, bornes.max.y), Mathf.Max(0.5f, Mathf.Max(bornes.extents.x, bornes.extents.z)));
            }
            return sortes;
        }

        // ───── Les données de la forêt ─────

        // collines : TOUS les sapins des collines (vrais et plantés) ; sol : la hauteur du sol (monde) ; chemin : le fichier des données, gardé
        // d'une construction à l'autre (les scènes le visent) : seuls son contenu et ses maillages sont refaits.
        public static ForetDesCollinesDonnees ConstruireDonnees(IList<Arbre> collines, TreePrototype[] prototypes, System.Func<float, float, float> sol,
                                                                string chemin, string origine, out string bilan)
        {
            var sapins = collines.Where(a => HorsZone(a) <= DebutCanopee).ToArray();
            var cones = ConstruireCones();
            var (pointes, nappe, triangles) = ConstruireCanopee(collines, prototypes, sol);

            Directory.CreateDirectory(Path.GetDirectoryName(chemin));
            var donnees = AssetDatabase.LoadAssetAtPath<ForetDesCollinesDonnees>(chemin);
            if (donnees)
            {
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(chemin))
                    if (o is Mesh) Object.DestroyImmediate(o, true);
            }
            else
            {
                donnees = ScriptableObject.CreateInstance<ForetDesCollinesDonnees>();
                AssetDatabase.CreateAsset(donnees, chemin);
            }
            donnees.sortes = prototypes.Select(p => p.prefab).ToArray();
            donnees.sapins = sapins;
            donnees.pointes = pointes;
            donnees.cones = cones;
            donnees.nappe = nappe;
            donnees.materiauCanopee = MateriauCanopee();
            foreach (var m in cones.Concat(nappe)) AssetDatabase.AddObjectToAsset(m, donnees);
            bilan = $"{collines.Count} sapins dans les collines ({origine}) : {sapins.Length} au pied (jusqu'à {DebutCanopee:0} m du bord), dessinés en série ; " +
                    $"{pointes.Length} plus loin, en canopée ({nappe.Length} morceaux de nappe, {triangles:N0} triangles de nappe)";
            donnees.bilan = bilan;
            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssets();
            return donnees;
        }

        // ───── Canopée en relief ─────

        // La nappe sort du sol sur les derniers m avant DebutCanopee (parmi les sapins du pied, qui cachent son bord) et sur les premiers après.
        const float FonduAvant = 12f, FonduApres = 6f;
        // Pas de la nappe (m) ; décalage au hasard de ses sommets (m : la grille ne se voit plus) ; portée d'un sapin dans la nappe (m) ;
        // densités de sapins où la nappe commence à sortir du sol et où elle est pleine (la nappe reste en retrait de la lisière : les sapins
        // du bord se voient un par un, avec leurs deux étages) ; côté d'un morceau de nappe (m).
        const float PasNappe = 4f, DecalageNappe = 1.4f, PorteeSapin = 6f, DensiteNappe = 0.5f, DensitePleine = 0.92f, MorceauNappe = 96f;

        // Les couleurs (multipliées à la couleur de saison du matériau ; 1 = la couleur du matériau × Luminosité) :
        // la nappe est sombre en bas (l'ombre sous les branches, la lisière) et plus claire en haut ;
        const float NappeBas = 0.5f, NappeHaut = 0.92f;
        // des bosquets plus clairs ou plus sombres (taille ~ 1 / FrequenceBosquets m) et un écart par facette ;
        const float FrequenceBosquets = 0.018f, EcartBosquets = 0.12f, EcartFacette = 0.06f;
        // les sapins : plus clairs que la nappe (leur cime prend le soleil), l'étage du haut encore un peu plus ;
        const float SapinHautEnPlus = 0.06f, SapinDessous = 0.4f;
        // et chaque sapin, chaque bosquet, tire un peu vers le jaune ou vers le bleu.
        static readonly Color TeinteJaune = new Color(1.04f, 1.02f, 0.86f), TeinteBleue = new Color(0.9f, 0.98f, 1.08f);
        // Les cônes : 2 formes (0 : en lisière ou seul, il descend presque au sol, dessous sombre ; 1 : en forêt, il sort de la nappe) × 4 teintes.
        static readonly float[] TeintesCones = { 0.1f, 0.38f, 0.62f, 0.9f }, ClartesCones = { 1.04f, 0.94f, 1.08f, 0.98f }, HasardsCones = { 0.2f, 0.45f, 0.7f, 0.92f };
        const float BaseLisiere = 0.08f, BaseForet = 0.45f, RayonForet = 0.75f;

        // Une facette : 3 sommets à elle (facettes plates), sa normale vers le ciel (ou vers le sol : dessous), sa couleur.
        // teinte : la clarté × la teinte, rangée sur 0..1 (÷ 1,2) ; le shader la multiplie par _Luminosite. hasard : nuance d'automne, neige.
        class Facettes
        {
            public readonly List<Vector3> positions = new List<Vector3>();
            public readonly List<Vector3> normales = new List<Vector3>();
            public readonly List<Color32> couleurs = new List<Color32>();

            public void Ajouter(Vector3 a, Vector3 b, Vector3 c, Color teinte, float hasard, bool dessous = false)
            {
                var n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-8f) return;
                n.Normalize();
                if ((n.y < 0f) != dessous) { (b, c) = (c, b); n = -n; }
                byte Octet(float v) => (byte)Mathf.Clamp(v / 1.2f * 255f, 0f, 255f);
                var couleur = new Color32(Octet(teinte.r), Octet(teinte.g), Octet(teinte.b), (byte)(Mathf.Clamp01(hasard) * 255f));
                positions.Add(a); positions.Add(b); positions.Add(c);
                normales.Add(n); normales.Add(n); normales.Add(n);
                couleurs.Add(couleur); couleurs.Add(couleur); couleurs.Add(couleur);
            }

            public Mesh Maillage(string nom)
            {
                if (positions.Count == 0) return null;
                var m = new Mesh { name = nom, indexFormat = positions.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.SetVertices(positions);
                m.SetNormals(normales);
                m.SetColors(couleurs);
                var indices = new int[positions.Count];
                for (int i = 0; i < indices.Length; i++) indices[i] = i;
                m.SetTriangles(indices, 0);
                m.RecalculateBounds();
                return m;
            }
        }

        // Les cônes de la canopée (rayon 1, hauteur 1 : chaque pointe les met à la taille de son sapin).
        static Mesh[] ConstruireCones()
        {
            var cones = new List<Mesh>();
            for (int forme = 0; forme < 2; forme++)
                for (int t = 0; t < TeintesCones.Length; t++)
                {
                    var f = new Facettes();
                    float baseH = forme == 0 ? BaseLisiere : BaseForet, rBase = forme == 0 ? 1f : RayonForet;
                    var teinte = Teinte(TeintesCones[t]);
                    float clarte = ClartesCones[t], hasard = HasardsCones[t];
                    // étage du bas : de la base aux 3/4 ; étage du haut : de la moitié à la cime, plus étroit, tourné d'un demi-pan
                    float tronc = 1f - baseH;
                    var bas = (y: baseH, rayon: rBase, cime: baseH + 0.75f * tronc, depart: 0f);
                    var haut = (y: baseH + 0.45f * tronc, rayon: rBase * 0.68f, cime: 1f, depart: Mathf.PI / 5f);
                    foreach (var (y, rayon, cime, depart) in new[] { bas, haut })
                    {
                        bool estHaut = cime >= 1f;
                        var pointe = Vector3.up * cime;
                        var centre = Vector3.up * y;
                        for (int k = 0; k < 5; k++)
                        {
                            float a1 = depart + k * Mathf.PI * 2f / 5f, a2 = depart + (k + 1) * Mathf.PI * 2f / 5f;
                            var p1 = centre + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * rayon;
                            var p2 = centre + new Vector3(Mathf.Cos(a2), 0f, Mathf.Sin(a2)) * rayon;
                            float c = clarte + (estHaut ? SapinHautEnPlus : 0f) + (Hasard(t * 31f + k + (estHaut ? 7f : 0f) + forme * 13f) - 0.5f) * 0.1f;
                            f.Ajouter(pointe, p1, p2, teinte * c, hasard);
                            // le dessous de l'étage du bas, pour le sapin de lisière : on le voit d'en bas
                            if (!estHaut && forme == 0) f.Ajouter(centre, p2, p1, teinte * SapinDessous, hasard, dessous: true);
                        }
                    }
                    cones.Add(f.Maillage($"Cône de canopée {(forme == 0 ? "lisière" : "forêt")} {t}"));
                }
            return cones.ToArray();
        }

        static (Arbre[] pointes, Mesh[] nappe, long triangles) ConstruireCanopee(IList<Arbre> arbres, TreePrototype[] prototypes, System.Func<float, float, float> sol)
        {
            var sortes = LireSortes(prototypes);
            float HauteurDe(Arbre a) => (a.sorte >= 0 && a.sorte < sortes.Length ? sortes[a.sorte].hauteur : 10f) * a.hauteur;
            float RayonDe(Arbre a) => (a.sorte >= 0 && a.sorte < sortes.Length ? sortes[a.sorte].rayon : 2.5f) * a.largeur;

            // les sapins rangés par cases de 16 m (pour trouver vite les voisins d'un point)
            var cases = new Dictionary<(int, int), List<Arbre>>();
            foreach (var a in arbres)
            {
                var cle = (Mathf.FloorToInt(a.pied.x / 16f), Mathf.FloorToInt(a.pied.z / 16f));
                if (!cases.TryGetValue(cle, out var l)) cases[cle] = l = new List<Arbre>();
                l.Add(a);
            }
            // densité de sapins autour d'un point (0 : aucun ; 1 : forêt serrée) et hauteur moyenne des sapins voisins
            (float densite, float hauteur) Autour(float x, float z)
            {
                float somme = 0f, hauteurs = 0f;
                int cx = Mathf.FloorToInt(x / 16f), cz = Mathf.FloorToInt(z / 16f);
                for (int i = -1; i <= 1; i++)
                    for (int j = -1; j <= 1; j++)
                    {
                        if (!cases.TryGetValue((cx + i, cz + j), out var l)) continue;
                        foreach (var a in l)
                        {
                            float dx = a.pied.x - x, dz = a.pied.z - z;
                            float w = Mathf.Exp(-(dx * dx + dz * dz) / (2f * PorteeSapin * PorteeSapin));
                            somme += w;
                            hauteurs += w * HauteurDe(a);
                        }
                    }
                return (1f - Mathf.Exp(-somme), somme > 1e-4f ? hauteurs / somme : 0f);
            }

            // 1. les pointes : chaque sapin au-delà de DebutCanopee, un cône à sa taille (forme selon la forêt autour, teinte au hasard)
            var pointes = new List<Arbre>();
            foreach (var arbre in arbres)
            {
                if (HorsZone(arbre) <= DebutCanopee) continue;
                float serre = Mathf.InverseLerp(DensiteNappe, DensitePleine, Autour(arbre.pied.x, arbre.pied.z).densite);
                int forme = serre < 0.5f ? 0 : 1;
                int teinte = Mathf.Min(TeintesCones.Length - 1, Mathf.FloorToInt(Hasard(arbre.pied.x * 2.1f + arbre.pied.z * 0.3f) * TeintesCones.Length));
                pointes.Add(new Arbre
                {
                    pied = arbre.pied, rotation = arbre.rotation, largeur = RayonDe(arbre) * 0.85f, hauteur = HauteurDe(arbre),
                    sorte = forme * TeintesCones.Length + teinte,
                });
            }

            // 2. la nappe, par morceaux de MorceauNappe m : une grille (sommets décalés au hasard) qui sort du sol là où les sapins sont serrés et
            //    au-delà de DebutCanopee. Le hasard des sommets dépend de leur place dans le monde : les morceaux voisins se raccordent.
            var morceaux = new HashSet<(int, int)>();
            foreach (var a in arbres)
                if (HorsZone(a) > DebutCanopee - FonduAvant - PorteeSapin * 2f)
                    morceaux.Add((Mathf.FloorToInt(a.pied.x / MorceauNappe), Mathf.FloorToInt(a.pied.z / MorceauNappe)));
            Color TeinteNappe(Vector3 a, Vector3 b, Vector3 c, float d)
            {
                var m = (a + b + c) / 3f;
                float bosquet = Mathf.PerlinNoise(m.x * FrequenceBosquets + 11.3f, m.z * FrequenceBosquets + 5.9f);
                float clarte = Mathf.Lerp(NappeBas, NappeHaut, Mathf.SmoothStep(0f, 1f, d))
                               + (bosquet - 0.5f) * 2f * EcartBosquets + (Hasard(m.x * 0.91f + m.z * 2.3f) - 0.5f) * 2f * EcartFacette;
                float vers = Mathf.PerlinNoise(m.x * FrequenceBosquets * 0.7f + 41.7f, m.z * FrequenceBosquets * 0.7f + 17.2f);
                return Teinte(vers) * clarte;
            }
            float HasardNappe(Vector3 a, Vector3 c)
            {
                // l'automne par bosquets (pas une facette sur deux) : surtout le bosquet, un peu la facette
                float bosquet = Mathf.PerlinNoise(a.x * FrequenceBosquets * 1.6f + 3.3f, a.z * FrequenceBosquets * 1.6f + 9.1f);
                return Mathf.Clamp01(Mathf.Lerp(bosquet, Hasard(a.x * 1.3f + c.z), 0.3f));
            }
            var nappe = new List<Mesh>();
            long triangles = 0;
            int n = Mathf.RoundToInt(MorceauNappe / PasNappe);
            foreach (var (mx, mz) in morceaux)
            {
                float x0 = mx * MorceauNappe, z0 = mz * MorceauNappe;
                var sommets = new Vector3[n + 1, n + 1];
                var dessus = new float[n + 1, n + 1];       // hauteur au-dessus du sol, rapportée à la nappe pleine (0 au sol, 1 en haut)
                var dehors = new bool[n + 1, n + 1];
                for (int j = 0; j <= n; j++)
                    for (int i = 0; i <= n; i++)
                    {
                        float gx = x0 + i * PasNappe, gz = z0 + j * PasNappe;
                        float x = gx + (Hasard(gx * 0.37f + gz * 1.13f) - 0.5f) * 2f * DecalageNappe;
                        float z = gz + (Hasard(gx * 1.71f - gz * 0.29f) - 0.5f) * 2f * DecalageNappe;
                        var (densite, hauteur) = Autour(x, z);
                        float part = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DensiteNappe, DensitePleine, densite));
                        if (part > 0f)
                        {
                            float loin = Mathf.InverseLerp(DebutCanopee - FonduAvant, DebutCanopee + FonduApres, ConstructeurScene.DistanceHorsZoneJouable(x, z));
                            part *= Mathf.SmoothStep(0f, 1f, loin);
                        }
                        dehors[i, j] = part <= 0f;
                        // la nappe monte aux deux tiers des sapins, avec une bosse au hasard (le dessus d'une forêt n'est pas plat)
                        float bosse = (Mathf.PerlinNoise(x * 0.11f + 3.1f, z * 0.11f + 7.7f) - 0.5f) * 0.25f;
                        sommets[i, j] = new Vector3(x, sol(x, z) + (part > 0f ? part * hauteur * (0.6f + bosse) : -1.5f), z);
                        dessus[i, j] = part > 0f ? part : 0f;
                    }
                var f = new Facettes();
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                    {
                        var a = sommets[i, j]; var b = sommets[i + 1, j]; var c = sommets[i + 1, j + 1]; var d = sommets[i, j + 1];
                        if (!(dehors[i, j] && dehors[i + 1, j] && dehors[i + 1, j + 1]))
                            f.Ajouter(a, b, c, TeinteNappe(a, b, c, (dessus[i, j] + dessus[i + 1, j] + dessus[i + 1, j + 1]) / 3f), HasardNappe(a, c));
                        if (!(dehors[i, j] && dehors[i + 1, j + 1] && dehors[i, j + 1]))
                            f.Ajouter(a, c, d, TeinteNappe(a, c, d, (dessus[i, j] + dessus[i + 1, j + 1] + dessus[i, j + 1]) / 3f), HasardNappe(d, b));
                    }
                var maillage = f.Maillage($"Nappe {mx} {mz}");
                if (!maillage) continue;
                nappe.Add(maillage);
                triangles += f.positions.Count / 3;
            }
            return (pointes.ToArray(), nappe.ToArray(), triangles);
        }

        static float Hasard(float x) => Mathf.Abs(Mathf.Sin(x * 12.9898f + 78.233f) * 43758.5453f) % 1f;

        // 0 : vers le jaune, 0,5 : neutre, 1 : vers le bleu.
        static Color Teinte(float t) => t < 0.5f ? Color.Lerp(TeinteJaune, Color.white, t * 2f) : Color.Lerp(Color.white, TeinteBleue, (t - 0.5f) * 2f);

        // Le matériau de la canopée : créé une fois aux couleurs des sapins (M_Sapin_Saisons), jamais écrasé ensuite (on le règle à la main).
        static Material MateriauCanopee()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(CheminCanopee);
            if (m) return m;
            var shader = Shader.Find("Ranch/ForetCanopee");
            if (!shader) { Debug.LogError("Forêt des collines : shader Ranch/ForetCanopee introuvable."); return null; }
            Directory.CreateDirectory(DossierMateriaux);
            m = new Material(shader) { enableInstancing = true };
            var sapin = AssetDatabase.LoadAssetAtPath<Material>(SapinSaisons);
            if (sapin)
                foreach (var nom in new[] { "_AiguillesPrintemps", "_Aiguilles", "_AiguillesHiver", "_Nuance0", "_Nuance1", "_Nuance2", "_Nuance3", "_Neige" })
                    if (sapin.HasProperty(nom)) m.SetColor(nom, sapin.GetColor(nom));
            AssetDatabase.CreateAsset(m, CheminCanopee);
            return m;
        }
    }
}
