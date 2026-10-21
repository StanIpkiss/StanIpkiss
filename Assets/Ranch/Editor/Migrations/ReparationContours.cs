using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Menu « Ranch > Migrations > Contours : bouchon de l'abreuvoir et contour du PC » (relançable ; aussi dans « Mettre à jour les prefabs et
    // les scènes »). Le matériau « Contour » servait à deux choses : le liseré blanc du bouchon de l'abreuvoir (shader Ranch/Contour : faces
    // arrière seulement) ET le trait du PC (URP Unlit). Chaque fois que la maison était reconstruite, le trait du PC remettait « Contour » en
    // URP Unlit : le bouchon redevenait tout blanc. Maintenant :
    // - « Contour » ne sert qu'au bouchon : il retrouve son shader (liseré seulement) ;
    // - le trait du PC a son propre matériau « ContourPC » (les prefabs de maison qui ont un PC le reçoivent).
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Contours : bouchon de l'abreuvoir et contour du PC")]
        public static void ReparerContours()
        {
            MateriauContour(out bool repare);
            var materielPC = Materiau("ContourPC", Color.white, nonEclaire: true);
            int prefabsChanges = 0;
            foreach (var nom in new[] { "MaisonRanch", "MaisonStanley", NomMaisonDepart })
            {
                var prefab = TrouverPrefab(nom);
                if (!prefab) continue;
                string chemin = AssetDatabase.GetAssetPath(prefab);
                var contenu = PrefabUtility.LoadPrefabContents(chemin);
                try
                {
                    bool change = false;
                    foreach (var poste in contenu.GetComponentsInChildren<PosteDeGestion>(true))
                    {
                        var trait = poste.transform.Find("Contour");
                        var ligne = trait ? trait.GetComponent<LineRenderer>() : null;
                        if (!ligne || ligne.sharedMaterial == materielPC) continue;
                        ligne.sharedMaterial = materielPC;
                        change = true;
                    }
                    if (change)
                    {
                        PrefabUtility.SaveAsPrefabAsset(contenu, chemin);
                        prefabsChanges++;
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(contenu);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Ranch : contours : {(repare ? "le liseré du bouchon est réparé (« Contour » retrouve son shader)" : "le matériau du bouchon était déjà bon")} ; " +
                      $"{prefabsChanges} prefab(s) de maison ont maintenant leur propre trait de PC (« ContourPC »).");
        }
    }
}
