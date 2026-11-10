using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les arbres en l'air (2026-11-08, Benjamin : « nettoie tous les arbres qui se trouvent en l'air dans la map ») : après les passes de la carte,
    // seul le groupe « Paysage » est recalé, et d'un écart relatif (un arbre qui flottait flotte toujours) ; les arbres du décor de la vallée (bosquets,
    // autour des étangs) ne le sont pas, et les routes aplanissent encore le sol après eux. Ici, chaque arbre de la scène (instance d'un prefab
    // d'arbre, quel que soit son groupe) est posé sur le terrain qui est sous lui : s'il flotte de plus de SeuilEnLAir m, ou s'il est enterré de plus
    // de SeuilEnterre m. Il garde sa position en x, z et sa rotation. Rejouable ; Ctrl+Z l'annule. Appelé aussi à la fin de « Refaire les montagnes »
    // et de « Tout refaire ».
    public static partial class ConstructeurScene
    {
        const float SeuilEnLAir = 0.25f, SeuilEnterre = 1.5f, EnfoncementArbre = 0.1f;

        static bool EstUnArbre(GameObject go)
        {
            if (!PrefabUtility.IsOutermostPrefabInstanceRoot(go)) return false;
            string chemin = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
            if (string.IsNullOrEmpty(chemin)) return false;
            return chemin.Contains("/Exterieur/Arbres/") || chemin.EndsWith("/Decor/Sapin.prefab") || chemin.EndsWith("/Decor/Arbre.prefab");
        }

        // Le terrain sous ce point : le sol du jeu d'abord, sinon un terrain de décor qui le couvre.
        static Terrain TerrainSous(Vector3 p)
        {
            Terrain trouve = null;
            foreach (var t in Terrain.activeTerrains)
            {
                if (!t || !t.terrainData) continue;
                Vector3 o = t.transform.position, s = t.terrainData.size;
                if (p.x < o.x || p.z < o.z || p.x > o.x + s.x || p.z > o.z + s.z) continue;
                if (t.name == "Relief") return t;
                if (!trouve) trouve = t;
            }
            return trouve;
        }

        [MenuItem("Ranch/Migrations/Carte : poser au sol les arbres en l'air")]
        static void MenuArbresAuSol() => PoserArbresAuSol(true);

        internal static string PoserArbresAuSol(bool annulable)
        {
            var scene = EditorSceneManager.GetActiveScene();
            int vus = 0, enLAir = 0, enterres = 0, horsTerrain = 0, defusionnes = 0;
            float pireEnLAir = 0f, pireEnterre = 0f;
            Vector3 ouPire = Vector3.zero;
            foreach (var racine in scene.GetRootGameObjects())
                foreach (var t in racine.GetComponentsInChildren<Transform>(true))
                {
                    if (!EstUnArbre(t.gameObject)) continue;
                    vus++;
                    // Jamais fusionné par le regroupement statique (2026-11-08 : son vent partait à des kilomètres, des nappes vertes en jeu).
                    foreach (var morceau in t.GetComponentsInChildren<Transform>(true))
                    {
                        var drapeaux = GameObjectUtility.GetStaticEditorFlags(morceau.gameObject);
                        if ((drapeaux & StaticEditorFlags.BatchingStatic) == 0) continue;
                        if (annulable) Undo.RecordObject(morceau.gameObject, "Arbres posés au sol");
                        GameObjectUtility.SetStaticEditorFlags(morceau.gameObject, drapeaux & ~StaticEditorFlags.BatchingStatic);
                        defusionnes++;
                    }
                    var terrain = TerrainSous(t.position);
                    if (!terrain)
                    {
                        horsTerrain++;
                        continue;
                    }
                    float sol = terrain.SampleHeight(t.position) + terrain.transform.position.y;
                    float ecart = t.position.y - sol;
                    if (ecart > SeuilEnLAir)
                    {
                        enLAir++;
                        if (ecart > pireEnLAir) { pireEnLAir = ecart; ouPire = t.position; }
                    }
                    else if (ecart < -SeuilEnterre)
                    {
                        enterres++;
                        pireEnterre = Mathf.Max(pireEnterre, -ecart);
                    }
                    else continue;
                    if (annulable) Undo.RecordObject(t, "Arbres posés au sol");
                    t.position = new Vector3(t.position.x, sol - EnfoncementArbre, t.position.z);
                }
            if (enLAir + enterres + defusionnes > 0) EditorSceneManager.MarkSceneDirty(scene);
            if (defusionnes > 0) Debug.Log($"Ranch : {defusionnes} morceaux d'arbres retirés du regroupement statique (leur vent a besoin de leur propre repère).");
            string bilan = $"arbres posés au sol : {vus} arbres vus, {enLAir} en l'air (jusqu'à {pireEnLAir:0.0} m, le pire en {ouPire.x:0}, {ouPire.z:0}), "
                + $"{enterres} enterrés (jusqu'à {pireEnterre:0.0} m), {horsTerrain} hors des terrains. Enregistre la scène.";
            Debug.Log("Ranch : " + bilan);
            return bilan;
        }
    }
}
