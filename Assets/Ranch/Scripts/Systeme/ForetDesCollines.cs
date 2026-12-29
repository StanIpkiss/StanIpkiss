using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ranch
{
    // LA FORÊT DES COLLINES (2026-12-08, Docs/Exterieur.md « Forêt des collines ») : les sapins des collines où le joueur ne va jamais (hors de la zone
    // jouable), dessinés EN SÉRIE au lieu d'être des arbres du terrain. Un arbre du terrain coûte au processeur à chaque image (sa visibilité, son niveau
    // de détail, son dessin, pour chaque morceau) ; ici, les sapins sont rangés par cases : une case entière est vue ou pas, change de niveau de détail
    // d'un coup, et tous les sapins d'un même morceau partent en un seul dessin (Graphics.RenderMeshInstanced).
    //  - Au pied des collines : les vrais sapins (mêmes prefabs, mêmes niveaux de détail aux mêmes distances, même vent, mêmes saisons, même neige).
    //  - Plus loin : la canopée (cônes en série + nappe), aux couleurs des sapins, qui suit les saisons.
    // Les données (ForetDesCollinesDonnees) sont faites par l'outil de la carte ; ce script ne fait que dessiner, en jeu et dans l'éditeur.
    // Matériaux : une copie de chaque matériau des sapins, faite au lancement (le dessin en série le demande) : les réglages du vrai matériau comptent.
    [ExecuteAlways]
    public class ForetDesCollines : MonoBehaviour
    {
        [SerializeField] ForetDesCollinesDonnees donnees;
        [Tooltip("Côté des cases (m) : une case entière est vue ou pas, et change de niveau de détail d'un coup (au plus près de la caméra).")]
        [SerializeField, Min(8f)] float cote = 32f;
        [Tooltip("Les sapins et la canopée portent des ombres (seulement dans la distance des ombres du jeu).")]
        [SerializeField] bool ombres = true;
        [Tooltip("La canopée (cônes et nappe) disparaît au-delà de tant de mètres de la caméra.")]
        [SerializeField, Min(100f)] float distanceCanopee = 2500f;
        // (2026-12-09, Benjamin : « les LOD des arbres changent vite alors qu'on est proche, faut faire attention ») Les seuils des prefabs
        // (0,3 / 0,1) faisaient passer un sapin au niveau simplifié dès 26 à 47 m (biais 2). Les changements de niveau sont repoussés d'autant
        // (la disparition au loin ne bouge pas) : 2 = un sapin reste détaillé jusqu'à 50 à 95 m. Plus haut : plus beau de près, un peu plus cher.
        [Tooltip("Repousse les changements de niveau de détail des sapins (1 = les seuils du prefab ; 2 = deux fois plus loin). La disparition au loin ne change pas.")]
        [SerializeField, Range(1f, 4f)] float eloignementDetail = 2f;
        [Tooltip("Marge avant de repasser à un niveau plus simple (0,15 = 15 % plus loin que le seuil) : un sapin à la limite ne clignote plus entre deux niveaux.")]
        [SerializeField, Range(0f, 0.5f)] float margeDetail = 0.15f;

        const int ParDessin = 1023;

        // Un « lot » : un maillage (un sous-maillage), un matériau, ses ombres. Tous ses exemplaires vus partent en un dessin.
        class Lot
        {
            public Mesh maillage;
            public int sousMaillage;
            public Material materiau;
            public ShadowCastingMode ombre;
            public Matrix4x4[] tampon = new Matrix4x4[256];
            public int nombre;
        }

        // Une case de sapins d'une même sorte : par niveau de détail, ses exemplaires rangés par lot.
        class CaseSapins
        {
            public Bounds bornes;
            public float taille;                         // taille du sapin le plus grand de la case (m) : décide du niveau, comme son LODGroup
            public float[] seuils;                       // seuils de la sorte (hauteur relative à l'écran), décroissants
            public (int lot, Matrix4x4[] matrices)[][] niveaux;
            public int niveauJeu = -1;                   // le niveau montré à la caméra du jeu (la marge avant de simplifier part de lui)
        }

        // Le seuil du niveau n : repoussé par eloignementDetail, sauf le dernier (la disparition au loin, inchangée).
        float Seuil(float[] seuils, int n) => n < seuils.Length - 1 ? seuils[n] / eloignementDetail : seuils[n];

        class CaseCanopee
        {
            public Bounds bornes;
            public (int lot, Matrix4x4[] matrices)[] lots;
        }

        readonly List<Lot> lots = new List<Lot>();
        readonly List<CaseSapins> casesSapins = new List<CaseSapins>();
        readonly List<CaseCanopee> casesCanopee = new List<CaseCanopee>();
        readonly List<(Mesh maillage, Bounds bornes)> nappe = new List<(Mesh, Bounds)>();
        readonly Dictionary<Material, Material> copies = new Dictionary<Material, Material>();
        readonly Plane[] plans = new Plane[6];
        Bounds bornesTout;
        int lotNappe = -1;
        bool pret;

        // (2026-12-08, les arbres de la zone aussi dessinés en série, objet « Arbres de la zone (en série) ») ceux qui cherchaient les arbres du
        // terrain (carte du téléphone, place d'une maison) lisent aussi ceux-ci : Pieds() rend le pied de chaque arbre dessiné en série.
        static readonly List<ForetDesCollines> actives = new List<ForetDesCollines>();

        public static IEnumerable<Vector3> Pieds()
        {
            foreach (var f in actives)
            {
                if (!f || !f.donnees) continue;
                if (f.donnees.sapins != null) foreach (var a in f.donnees.sapins) yield return a.pied;
                if (f.donnees.pointes != null) foreach (var a in f.donnees.pointes) yield return a.pied;
            }
        }

        // Un arbre dessiné en série a-t-il son pied dans ce rectangle ? (2026-12-29, PosteDeGestion : on ne pose rien sur les sapins du ranch.)
        // Les pieds sont rangés par carrés, une fois : la question revient à chaque image pendant qu'on déplace un objet.
        const float CarrePieds = 8f, MargePied = 0.4f;
        static Dictionary<(int, int), List<Vector2>> piedsParCarre;

        public static bool ArbreDans(EmpriseOrientee rectangle)
        {
            if (piedsParCarre == null)
            {
                piedsParCarre = new Dictionary<(int, int), List<Vector2>>();
                foreach (var p in Pieds())
                {
                    var cle = (Mathf.FloorToInt(p.x / CarrePieds), Mathf.FloorToInt(p.z / CarrePieds));
                    if (!piedsParCarre.TryGetValue(cle, out var liste)) piedsParCarre[cle] = liste = new List<Vector2>();
                    liste.Add(new Vector2(p.x, p.z));
                }
            }
            var large = rectangle.Agrandie(MargePied);
            Vector2 min = large.Coin(0), max = min;
            for (int k = 1; k < 4; k++) { min = Vector2.Min(min, large.Coin(k)); max = Vector2.Max(max, large.Coin(k)); }
            for (int x = Mathf.FloorToInt(min.x / CarrePieds); x <= Mathf.FloorToInt(max.x / CarrePieds); x++)
                for (int z = Mathf.FloorToInt(min.y / CarrePieds); z <= Mathf.FloorToInt(max.y / CarrePieds); z++)
                    if (piedsParCarre.TryGetValue((x, z), out var liste))
                        foreach (var pied in liste)
                            if (large.Contient(pied)) return true;
            return false;
        }

        public int NombreSapins => donnees && donnees.sapins != null ? donnees.sapins.Length : 0;
        public int NombrePointes => donnees && donnees.pointes != null ? donnees.pointes.Length : 0;

        void OnEnable()
        {
            Preparer();
            RenderPipelineManager.beginCameraRendering += Dessiner;
            if (!actives.Contains(this)) actives.Add(this);
            piedsParCarre = null;
        }

        void OnDisable()
        {
            actives.Remove(this);
            piedsParCarre = null;
            RenderPipelineManager.beginCameraRendering -= Dessiner;
            Vider();
        }

        // un réglage changé dans l'inspecteur : tout est refait au prochain dessin (pas pendant OnValidate, où Unity refuse de détruire)
        void OnValidate() => aRefaire = true;
        // (outils de la carte) les données ont changé : tout est refait au prochain dessin
        public void Refaire() { aRefaire = true; piedsParCarre = null; }
        bool aRefaire;

        void Vider()
        {
            foreach (var copie in copies.Values)
                if (copie) DestroyImmediate(copie);
            copies.Clear();
            lots.Clear();
            casesSapins.Clear();
            casesCanopee.Clear();
            nappe.Clear();
            lotNappe = -1;
            pret = false;
        }

        // ───── Préparation (une fois) ─────

        Material Copie(Material source)
        {
            if (!source) return null;
            if (copies.TryGetValue(source, out var copie)) return copie;
            copie = new Material(source) { name = source.name + " (en série)", enableInstancing = true, hideFlags = HideFlags.HideAndDontSave };
            copies[source] = copie;
            return copie;
        }

        int LotDe(Dictionary<(Mesh, int, Material, ShadowCastingMode), int> index, Mesh maillage, int sousMaillage, Material materiau, ShadowCastingMode ombre)
        {
            var cle = (maillage, sousMaillage, materiau, ombre);
            if (index.TryGetValue(cle, out int i)) return i;
            lots.Add(new Lot { maillage = maillage, sousMaillage = sousMaillage, materiau = materiau, ombre = ombre });
            return index[cle] = lots.Count - 1;
        }

        void Preparer()
        {
            if (pret || !donnees) return;
            var index = new Dictionary<(Mesh, int, Material, ShadowCastingMode), int>();
            bool premier = true;
            void Englober(Bounds b)
            {
                if (premier) { bornesTout = b; premier = false; }
                else bornesTout.Encapsulate(b);
            }

            // 1. les sortes de sapins : leurs niveaux de détail, morceau par morceau (maillage, place dans le prefab, matériaux, ombre)
            var sortes = donnees.sortes ?? new GameObject[0];
            var morceaux = new List<(Mesh maillage, Matrix4x4 dansPrefab, Material[] materiaux, ShadowCastingMode ombre)>[sortes.Length][];
            var seuils = new float[sortes.Length][];
            var tailles = new float[sortes.Length];
            for (int s = 0; s < sortes.Length; s++)
            {
                var prefab = sortes[s];
                if (!prefab) continue;
                var groupe = prefab.GetComponent<LODGroup>();
                var niveaux = groupe ? groupe.GetLODs() : new[] { new LOD(0.01f, prefab.GetComponentsInChildren<Renderer>(true)) };
                var racine = prefab.transform.worldToLocalMatrix;
                morceaux[s] = new List<(Mesh, Matrix4x4, Material[], ShadowCastingMode)>[niveaux.Length];
                seuils[s] = new float[niveaux.Length];
                tailles[s] = groupe ? groupe.size : 10f;
                for (int n = 0; n < niveaux.Length; n++)
                {
                    seuils[s][n] = niveaux[n].screenRelativeTransitionHeight;
                    morceaux[s][n] = new List<(Mesh, Matrix4x4, Material[], ShadowCastingMode)>();
                    foreach (var r in niveaux[n].renderers)
                    {
                        if (!r || !(r is MeshRenderer)) continue;
                        var filtre = r.GetComponent<MeshFilter>();
                        if (!filtre || !filtre.sharedMesh) continue;
                        morceaux[s][n].Add((filtre.sharedMesh, racine * r.transform.localToWorldMatrix, r.sharedMaterials, r.shadowCastingMode));
                    }
                }
            }

            // 2. les sapins du pied, rangés par cases (et par sorte : chaque sorte a ses seuils)
            var parCase = new Dictionary<(int, int, int), List<ForetDesCollinesDonnees.Arbre>>();
            foreach (var a in donnees.sapins ?? new ForetDesCollinesDonnees.Arbre[0])
            {
                if (a.sorte < 0 || a.sorte >= sortes.Length || morceaux[a.sorte] == null) continue;
                var cle = (Mathf.FloorToInt(a.pied.x / cote), Mathf.FloorToInt(a.pied.z / cote), a.sorte);
                if (!parCase.TryGetValue(cle, out var l)) parCase[cle] = l = new List<ForetDesCollinesDonnees.Arbre>();
                l.Add(a);
            }
            foreach (var kv in parCase)
            {
                int s = kv.Key.Item3;
                var niveaux = morceaux[s];
                var listes = new Dictionary<int, List<Matrix4x4>>[niveaux.Length];
                for (int n = 0; n < niveaux.Length; n++) listes[n] = new Dictionary<int, List<Matrix4x4>>();
                var bornes = new Bounds(kv.Value[0].pied, Vector3.zero);
                float taille = 0f;
                foreach (var a in kv.Value)
                {
                    var m = Matrix4x4.TRS(a.pied, Quaternion.Euler(0f, a.rotation * Mathf.Rad2Deg, 0f), new Vector3(a.largeur, a.hauteur, a.largeur));
                    float t = tailles[s] * Mathf.Max(a.largeur, a.hauteur);
                    taille = Mathf.Max(taille, t);
                    bornes.Encapsulate(new Bounds(a.pied + Vector3.up * (t * 0.5f), Vector3.one * t));
                    for (int n = 0; n < niveaux.Length; n++)
                        foreach (var (maillage, dansPrefab, materiaux, ombre) in niveaux[n])
                            for (int sm = 0; sm < maillage.subMeshCount; sm++)
                            {
                                var materiau = materiaux.Length > 0 ? Copie(materiaux[Mathf.Min(sm, materiaux.Length - 1)]) : null;
                                if (!materiau) continue;
                                int lot = LotDe(index, maillage, sm, materiau, ombres ? ombre : ShadowCastingMode.Off);
                                if (!listes[n].TryGetValue(lot, out var liste)) listes[n][lot] = liste = new List<Matrix4x4>();
                                liste.Add(m * dansPrefab);
                            }
                }
                var c = new CaseSapins { bornes = bornes, taille = taille, seuils = seuils[s], niveaux = new (int, Matrix4x4[])[niveaux.Length][] };
                for (int n = 0; n < niveaux.Length; n++)
                {
                    var tableau = new (int, Matrix4x4[])[listes[n].Count];
                    int k = 0;
                    foreach (var l in listes[n]) tableau[k++] = (l.Key, l.Value.ToArray());
                    c.niveaux[n] = tableau;
                }
                casesSapins.Add(c);
                Englober(bornes);
            }

            // 3. la canopée : les pointes (cônes en série), par cases ; la nappe, morceau par morceau
            var canopee = Copie(donnees.materiauCanopee);
            var ombreCanopee = ombres ? ShadowCastingMode.On : ShadowCastingMode.Off;
            var cones = donnees.cones ?? new Mesh[0];
            var parCaseCanopee = new Dictionary<(int, int), (Bounds bornes, Dictionary<int, List<Matrix4x4>> lots)>();
            if (canopee)
                foreach (var a in donnees.pointes ?? new ForetDesCollinesDonnees.Arbre[0])
                {
                    if (a.sorte < 0 || a.sorte >= cones.Length || !cones[a.sorte]) continue;
                    var cle = (Mathf.FloorToInt(a.pied.x / cote), Mathf.FloorToInt(a.pied.z / cote));
                    var b = new Bounds(a.pied + Vector3.up * (a.hauteur * 0.5f), new Vector3(a.largeur * 2f, a.hauteur, a.largeur * 2f));
                    if (!parCaseCanopee.TryGetValue(cle, out var c)) c = (b, new Dictionary<int, List<Matrix4x4>>());
                    else c.bornes.Encapsulate(b);
                    int lot = LotDe(index, cones[a.sorte], 0, canopee, ombreCanopee);
                    if (!c.lots.TryGetValue(lot, out var liste)) c.lots[lot] = liste = new List<Matrix4x4>();
                    liste.Add(Matrix4x4.TRS(a.pied, Quaternion.Euler(0f, a.rotation * Mathf.Rad2Deg, 0f), new Vector3(a.largeur, a.hauteur, a.largeur)));
                    parCaseCanopee[cle] = c;
                }
            foreach (var c in parCaseCanopee.Values)
            {
                var tableau = new (int, Matrix4x4[])[c.lots.Count];
                int k = 0;
                foreach (var l in c.lots) tableau[k++] = (l.Key, l.Value.ToArray());
                casesCanopee.Add(new CaseCanopee { bornes = c.bornes, lots = tableau });
                Englober(c.bornes);
            }
            if (canopee)
                foreach (var m in donnees.nappe ?? new Mesh[0])
                {
                    if (!m) continue;
                    nappe.Add((m, m.bounds));
                    Englober(m.bounds);
                }
            if (nappe.Count > 0) lotNappe = LotDe(index, nappe[0].maillage, 0, canopee, ombreCanopee);
            pret = true;
        }

        // ───── Dessin (chaque caméra, chaque image) ─────

        void Ajouter(int lot, Matrix4x4[] matrices)
        {
            var l = lots[lot];
            int besoin = l.nombre + matrices.Length;
            if (besoin > l.tampon.Length)
            {
                int taille = l.tampon.Length;
                while (taille < besoin) taille *= 2;
                System.Array.Resize(ref l.tampon, taille);
            }
            System.Array.Copy(matrices, 0, l.tampon, l.nombre, matrices.Length);
            l.nombre = besoin;
        }

        void Dessiner(ScriptableRenderContext contexte, Camera camera)
        {
            if (aRefaire)
            {
                aRefaire = false;
                Vider();
                Preparer();
            }
            if (!pret || !camera) return;
            if (camera.cameraType != CameraType.Game && camera.cameraType != CameraType.SceneView) return;
            if ((camera.cullingMask & (1 << gameObject.layer)) == 0) return;
            GeometryUtility.CalculateFrustumPlanes(camera, plans);
            Vector3 oeil = camera.transform.position;
            // hauteur relative à l'écran d'un objet de taille t à la distance d : t / (d × k) (comme un LODGroup, biais des réglages compris)
            float k = 2f * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(QualitySettings.lodBias, 0.01f);

            foreach (var c in casesSapins)
            {
                if (!GeometryUtility.TestPlanesAABB(plans, c.bornes)) continue;
                float d = Mathf.Max(Mathf.Sqrt(c.bornes.SqrDistance(oeil)), 0.01f);
                float relative = c.taille / (d * k);
                int niveau = -1;
                for (int n = 0; n < c.seuils.Length; n++)
                    if (relative >= Seuil(c.seuils, n)) { niveau = n; break; }
                // (2026-12-09) la caméra du jeu : on ne simplifie qu'une fois nettement passé le seuil (plus de va-et-vient à la limite)
                if (camera.cameraType == CameraType.Game)
                {
                    int avant = c.niveauJeu;
                    if (avant >= 0 && (niveau < 0 || niveau > avant) && relative * (1f + margeDetail) >= Seuil(c.seuils, avant)) niveau = avant;
                    c.niveauJeu = niveau;
                }
                if (niveau < 0) continue;                       // plus petit que le dernier seuil : le vrai sapin aurait disparu aussi
                foreach (var (lot, matrices) in c.niveaux[niveau]) Ajouter(lot, matrices);
            }
            float loinCarre = distanceCanopee * distanceCanopee;
            foreach (var c in casesCanopee)
            {
                if (c.bornes.SqrDistance(oeil) > loinCarre || !GeometryUtility.TestPlanesAABB(plans, c.bornes)) continue;
                foreach (var (lot, matrices) in c.lots) Ajouter(lot, matrices);
            }

            for (int i = 0; i < lots.Count; i++)
            {
                var l = lots[i];
                if (l.nombre == 0) continue;
                var rp = new RenderParams(l.materiau)
                {
                    camera = camera,
                    layer = gameObject.layer,
                    shadowCastingMode = l.ombre,
                    receiveShadows = true,
                    // (2026-12-09) sans sondes cuites : « Off », même lumière, plus de recherche de sonde par arbre (SondesLumiere)
                    lightProbeUsage = SondesLumiere.Usage,
                    worldBounds = bornesTout,
                };
                for (int debut = 0; debut < l.nombre; debut += ParDessin)
                    Graphics.RenderMeshInstanced(rp, l.maillage, l.sousMaillage, l.tampon, Mathf.Min(ParDessin, l.nombre - debut), debut);
                l.nombre = 0;
            }

            if (lotNappe >= 0)
            {
                var ln = lots[lotNappe];
                var rp = new RenderParams(ln.materiau)
                {
                    camera = camera,
                    layer = gameObject.layer,
                    shadowCastingMode = ln.ombre,
                    receiveShadows = true,
                    lightProbeUsage = SondesLumiere.Usage,
                };
                foreach (var (maillage, bornes) in nappe)
                {
                    if (bornes.SqrDistance(oeil) > loinCarre || !GeometryUtility.TestPlanesAABB(plans, bornes)) continue;
                    rp.worldBounds = bornes;
                    Graphics.RenderMesh(rp, maillage, 0, Matrix4x4.identity);
                }
            }
        }
    }
}
