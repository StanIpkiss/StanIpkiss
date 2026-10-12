using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (à lancer une fois) : dans le prefab Panier, les œufs visibles flottaient au-dessus du fond.
    // Ils sont reposés dessus (position et rotation des œufs seulement ; rien d'autre n'est touché).
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Poser les œufs au fond du panier")]
        public static void PoserOeufsAuFondDuPanier()
        {
            var prefab = TrouverPrefab("Panier");
            if (!prefab)
            {
                Debug.LogWarning("Ranch : pas de prefab Panier dans Assets/Ranch/Prefabs, rien à corriger.");
                return;
            }
            int faits = 0;
            ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
            {
                var panier = contenu.GetComponent<Panier>();
                if (!panier) return false;
                var oeufs = new SerializedObject(panier).FindProperty("oeufsVisibles");
                for (int i = 0; i < oeufs.arraySize && i < NombreOeufsPanier; i++)
                {
                    var oeuf = oeufs.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
                    if (!oeuf) continue;
                    PlaceOeufPanier(i, out Vector3 position, out Quaternion rotation);
                    oeuf.transform.SetLocalPositionAndRotation(position, rotation);
                    faits++;
                }
                return faits > 0;
            });
            AssetDatabase.SaveAssets();
            Debug.Log(faits > 0 ? $"Ranch : {faits} œufs reposés au fond du panier ({AssetDatabase.GetAssetPath(prefab)})."
                : "Ranch : aucun œuf trouvé dans le prefab Panier.");
        }
    }
}
