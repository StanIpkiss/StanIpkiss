using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // L'herbe du terrain (les « détails » d'Unity) : seule cette classe y touche en jeu.
    //  - Elle ne traverse pas ce qui est posé au sol. À la construction de la carte, le générateur dégage déjà l'herbe sous ce qui est posé
    //    (DegagerHerbe, dans l'éditeur) ; DegagerSous fait la même chose en jeu, pour tout ce qui arrive ou bouge ensuite, quel que soit le
    //    prefab : il regarde les MESHES de l'objet (pas une liste à tenir à jour par prefab). Un mesh compte s'il touche le sol (un toit ou un
    //    balcon en l'air laisse l'herbe pousser dessous) ; son emprise est celle de sa boîte, tournée avec lui (un mur, un plancher, un poteau, un lit…).
    //    Une case dégagée ne repousse pas.
    //  - Elle se broute et repousse (HerbeTerrainBroutage.cs).
    // Dans l'éditeur, les changements faits au terrain pendant le Play resteraient dans son asset : les cases changées sont remises comme
    // avant à la fermeture du jeu (Application.quitting).
    public static partial class HerbeTerrain
    {
        // Un mesh posé plus haut que cela au-dessus du sol ne touche pas le sol (m).
        const float HauteurMaxDuPied = 0.6f;
        // Un mesh plus large que cela (m²) est un sol (plan, terrain posé), pas un bâtiment : il n'est pas pris en compte.
        const float SurfaceMax = 900f;

        // Les cases changées, par terrain : leur valeur d'origine pour chaque couche d'herbe (0 : pas d'herbe de cette couche).
        static readonly Dictionary<TerrainData, Dictionary<Vector2Int, int[]>> originaux = new Dictionary<TerrainData, Dictionary<Vector2Int, int[]>>();
        // Les cases sous un bâtiment : vides pour de bon.
        static readonly Dictionary<TerrainData, HashSet<Vector2Int>> degagees = new Dictionary<TerrainData, HashSet<Vector2Int>>();
        static bool abonne;

        // Des cases ont changé (i, j de la carte d'herbe) : pour ce qui dessine l'herbe (HerbeDessinee).
        public static event System.Action<TerrainData, RectInt> CasesChangees;

        static void Signaler(TerrainData donnees, int i0, int j0, int i1, int j1) =>
            CasesChangees?.Invoke(donnees, new RectInt(i0, j0, i1 - i0 + 1, j1 - j0 + 1));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reinitialiser()
        {
            originaux.Clear();
            degagees.Clear();
            abonne = false;
            CasesChangees = null;
            ReinitialiserBroutage();
        }

        // Vide l'herbe sous tous les meshes de cet objet qui touchent le sol. « marge » : mètres de plus autour de chaque mesh.
        public static void DegagerSous(Transform racine, float marge = 0.25f)
        {
            var terrain = TerrainJeu.Principal;
            // (Un terrain sans données, vide dans l'inspecteur : rien à dégager ; avant le 2026-11-02, NullReferenceException.)
            if (!terrain || !racine || !terrain.terrainData) return;
            var donnees = terrain.terrainData;
            int largeur = donnees.detailWidth, hauteur = donnees.detailHeight, nombre = donnees.detailPrototypes.Length;
            if (largeur == 0 || hauteur == 0 || nombre == 0) return;
            Vector3 origine = terrain.transform.position;
            float coteX = donnees.size.x / largeur, coteZ = donnees.size.z / hauteur;

            var cases = new HashSet<Vector2Int>();
            foreach (var rendu in racine.GetComponentsInChildren<MeshRenderer>())
            {
                var filtre = rendu.GetComponent<MeshFilter>();
                if (!rendu.enabled || !filtre || !filtre.sharedMesh) continue;
                Bounds b = rendu.bounds;
                if (b.size.x * b.size.z > SurfaceMax) continue;
                float sol = terrain.SampleHeight(b.center) + origine.y;
                if (b.min.y > sol + HauteurMaxDuPied) continue;
                Bounds local = filtre.sharedMesh.bounds;
                Transform t = rendu.transform;
                Vector3 echelle = t.lossyScale;
                float margeX = marge / Mathf.Max(0.001f, Mathf.Abs(echelle.x)), margeZ = marge / Mathf.Max(0.001f, Mathf.Abs(echelle.z));
                int i0 = Mathf.Clamp(Mathf.FloorToInt((b.min.x - marge - origine.x) / coteX), 0, largeur - 1);
                int i1 = Mathf.Clamp(Mathf.FloorToInt((b.max.x + marge - origine.x) / coteX), 0, largeur - 1);
                int j0 = Mathf.Clamp(Mathf.FloorToInt((b.min.z - marge - origine.z) / coteZ), 0, hauteur - 1);
                int j1 = Mathf.Clamp(Mathf.FloorToInt((b.max.z + marge - origine.z) / coteZ), 0, hauteur - 1);
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                        if (CaseSousLeMesh(t, local, b.center.y, origine.x + (i + 0.5f) * coteX, origine.z + (j + 0.5f) * coteZ,
                                coteX, coteZ, margeX, margeZ))
                            cases.Add(new Vector2Int(i, j));
            }
            if (cases.Count == 0) return;
            Vider(donnees, cases);
            if (!degagees.TryGetValue(donnees, out var sousBatiments)) degagees[donnees] = sousBatiments = new HashSet<Vector2Int>();
            foreach (var c in cases)
            {
                sousBatiments.Add(c);
                OublierMangee(donnees, c);   // un bâtiment posé sur de l'herbe broutée : elle ne repoussera pas
            }
        }

        // Le mesh couvre-t-il un bout de cette case ? Le centre et quatre points près des coins, dans la boîte du mesh (repère du mesh).
        static bool CaseSousLeMesh(Transform t, Bounds local, float y, float x, float z, float coteX, float coteZ, float margeX, float margeZ)
        {
            Vector3 c = local.center, e = local.extents;
            for (int k = 0; k < 5; k++)
            {
                float dx = k == 0 ? 0f : (k % 2 == 0 ? 0.3f : -0.3f) * coteX, dz = k == 0 ? 0f : (k < 3 ? 0.3f : -0.3f) * coteZ;
                Vector3 p = t.InverseTransformPoint(new Vector3(x + dx, y, z + dz));
                if (Mathf.Abs(p.x - c.x) <= e.x + margeX && Mathf.Abs(p.z - c.z) <= e.z + margeZ) return true;
            }
            return false;
        }

        // Met ces cases à zéro (toutes les couches d'herbe) en gardant leur valeur d'origine (celle d'avant tout changement).
        static void Vider(TerrainData donnees, ICollection<Vector2Int> cases)
        {
            int nombre = donnees.detailPrototypes.Length;
            if (nombre == 0 || cases.Count == 0) return;
            SAbonner();
            if (!originaux.TryGetValue(donnees, out var deCeTerrain)) originaux[donnees] = deCeTerrain = new Dictionary<Vector2Int, int[]>();
            int i0 = int.MaxValue, i1 = int.MinValue, j0 = int.MaxValue, j1 = int.MinValue;
            foreach (var c in cases)
            {
                i0 = Mathf.Min(i0, c.x);
                i1 = Mathf.Max(i1, c.x);
                j0 = Mathf.Min(j0, c.y);
                j1 = Mathf.Max(j1, c.y);
            }
            // Les cases vues pour la première fois : leur valeur d'origine est celle d'aujourd'hui.
            var nouvelles = new HashSet<Vector2Int>();
            foreach (var c in cases)
                if (!deCeTerrain.ContainsKey(c))
                {
                    deCeTerrain[c] = new int[nombre];
                    nouvelles.Add(c);
                }
            for (int l = 0; l < nombre; l++)
            {
                var couche = donnees.GetDetailLayer(i0, j0, i1 - i0 + 1, j1 - j0 + 1, l);
                bool change = false;
                foreach (var c in cases)
                {
                    int valeur = couche[c.y - j0, c.x - i0];
                    if (nouvelles.Contains(c)) deCeTerrain[c][l] = valeur;
                    if (valeur == 0) continue;
                    couche[c.y - j0, c.x - i0] = 0;
                    change = true;
                }
                if (change) donnees.SetDetailLayer(i0, j0, l, couche);
            }
            Signaler(donnees, i0, j0, i1, j1);
        }

        static void SAbonner()
        {
            if (abonne) return;
            abonne = true;
            Application.quitting += Restaurer;
        }

        // À la fermeture du jeu : l'herbe revient comme elle était (sinon l'asset du terrain garderait les trous faits pendant le Play).
        static void Restaurer()
        {
            Application.quitting -= Restaurer;
            abonne = false;
            foreach (var terrain in originaux)
            {
                if (!terrain.Key) continue;
                foreach (var entree in terrain.Value)
                    for (int l = 0; l < entree.Value.Length; l++)
                        terrain.Key.SetDetailLayer(entree.Key.x, entree.Key.y, l, new int[,] { { entree.Value[l] } });
            }
            originaux.Clear();
            degagees.Clear();
            ReinitialiserBroutage();
        }
    }
}
