using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ranch.Editeur
{
    // Le lasso (prefab Objets/Lasso, créé une fois, jamais écrasé) : un rouleau de corde (trois spires) qu'on tient en
    // main ; la boucle et la corde lancées sont dessinées en jeu par le script (deux LineRenderer). Un lasso est posé
    // dans le bac à sable (il sert aussi de modèle aux lassos achetés au magasin de matériel). Pour un bac à sable déjà
    // construit : Migrations/AjoutLasso.
    public static partial class ConstructeurScene
    {
        const string PrefabLasso = "Lasso";
        // Rayon du rouleau (m) et épaisseur de la corde (rayon, m).
        const float RayonRouleauLasso = 0.13f, EpaisseurCordeLasso = 0.008f;
        // Dans le bac à sable : au sol, entre les pâturages et la carrière.
        static readonly Vector3 LassoBac = new Vector3(-3.5f, 0f, 17.5f);
        // En main : en bas à droite de l'écran.
        static readonly Vector3 LassoEnMain = new Vector3(0.28f, -0.32f, 0.55f);

        // Un lasso posé dans la scène ouverte, s'il n'y en a pas déjà un. Vrai s'il a été posé.
        static bool PoserLasso()
        {
            if (Object.FindAnyObjectByType<Lasso>(FindObjectsInactive.Include)) return false;
            var lasso = InstancierPrefab(PrefabLasso, ConstruireModeleLasso, LassoBac, Quaternion.Euler(0f, 30f, 0f), DossierObjets);
            lasso.name = PrefabLasso;
            return true;
        }

        // Pivot au sol, le rouleau à plat (il se tient debout en main : voir Lasso, rotation en main).
        static Transform ConstruireModeleLasso()
        {
            var corde = MateriauExistant("CordeLasso", new Color(0.66f, 0.55f, 0.36f));
            var racine = new GameObject(PrefabLasso);
            var t = racine.transform;

            var rouleau = Vide("Rouleau", t, Vector3.zero);
            rouleau.gameObject.AddComponent<MeshFilter>().sharedMesh = MaillageRouleauLasso();
            rouleau.gameObject.AddComponent<MeshRenderer>().sharedMaterial = corde;

            var boucle = TraitDeCorde("Boucle", t, corde, 0.022f, true);
            var trait = TraitDeCorde("Corde", t, corde, 0.018f, false);

            // Plus grande que le rouleau : facile à viser posé au sol.
            var prise = racine.AddComponent<BoxCollider>();
            prise.center = new Vector3(0f, 0.03f, 0f);
            prise.size = new Vector3(0.32f, 0.07f, 0.32f);

            var lasso = racine.AddComponent<Lasso>();
            Lier(lasso, "rouleau", rouleau);
            Regler(lasso, "rayonRouleau", p => p.floatValue = RayonRouleauLasso);
            Lier(lasso, "boucle", boucle);
            Lier(lasso, "corde", trait);
            Lier(lasso, "prise", prise);
            Regler(lasso, "positionEnMain", p => p.vector3Value = LassoEnMain);
            // Photo du rouleau seul, un peu penché.
            Lier(lasso, "image", Photographier(racine, PrefabLasso, copie =>
            {
                foreach (var ligne in copie.GetComponentsInChildren<LineRenderer>(true)) Object.DestroyImmediate(ligne.gameObject);
                copie.transform.rotation = Quaternion.Euler(-35f, 20f, 0f);
            }));
            return t;
        }

        // Un trait de corde dessiné dans le monde (le script lui donne ses points), caché au départ.
        static LineRenderer TraitDeCorde(string nom, Transform parent, Material materiau, float largeur, bool ferme)
        {
            var objet = new GameObject(nom);
            objet.transform.SetParent(parent, false);
            var trait = objet.AddComponent<LineRenderer>();
            trait.useWorldSpace = true;
            trait.loop = ferme;
            trait.positionCount = 0;
            trait.widthMultiplier = largeur;
            trait.sharedMaterial = materiau;
            trait.numCornerVertices = 2;
            trait.numCapVertices = 2;
            trait.alignment = LineAlignment.View;
            trait.generateLightingData = true;
            trait.shadowCastingMode = ShadowCastingMode.On;
            trait.enabled = false;
            return trait;
        }

        // Le rouleau : trois spires de corde un peu décalées, posées à plat l'une sur l'autre (Genere/Maillages, créé une fois).
        static Mesh MaillageRouleauLasso()
        {
            string chemin = $"{DossierGenere}/Maillages/RouleauLasso.asset";
            var existant = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
            if (existant) return existant;
            CreerDossier(DossierGenere, "Maillages");

            const int Tour = 40, Section = 6;
            const float e = EpaisseurCordeLasso;
            var sommets = new List<Vector3>();
            var normales = new List<Vector3>();
            var triangles = new List<int>();
            // Chaque spire : son rayon, sa hauteur, son décalage (une corde roulée à la main n'est pas parfaite).
            var spires = new[] { (RayonRouleauLasso, 0f, 0f, 0f), (RayonRouleauLasso - 0.008f, 2f * e, 0.006f, -0.004f),
                (RayonRouleauLasso + 0.006f, 4f * e, -0.005f, 0.005f) };
            foreach (var (rayon, hauteur, dx, dz) in spires)
            {
                int premier = sommets.Count;
                for (int i = 0; i <= Tour; i++)
                {
                    float u = i / (float)Tour * Mathf.PI * 2f;
                    var dehors = new Vector3(Mathf.Cos(u), 0f, Mathf.Sin(u));
                    var centre = new Vector3(dx, hauteur + e, dz) + dehors * rayon;
                    for (int j = 0; j <= Section; j++)
                    {
                        float v = j / (float)Section * Mathf.PI * 2f;
                        var normale = dehors * Mathf.Cos(v) + Vector3.up * Mathf.Sin(v);
                        sommets.Add(centre + normale * e);
                        normales.Add(normale);
                    }
                }
                for (int i = 0; i < Tour; i++)
                    for (int j = 0; j < Section; j++)
                    {
                        int a = premier + i * (Section + 1) + j, b = a + Section + 1;
                        triangles.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                    }
            }
            var maillage = new Mesh { name = "RouleauLasso" };
            maillage.SetVertices(sommets);
            maillage.SetNormals(normales);
            maillage.SetTriangles(triangles, 0);
            maillage.RecalculateBounds();
            AssetDatabase.CreateAsset(maillage, chemin);
            return maillage;
        }
    }
}
