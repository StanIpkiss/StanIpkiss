using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le prefab de l'ARMOIRE À VÊTEMENTS (2026-11-11) : Prefabs/Ferme/ArmoireVetements, créé tout seul la première fois (puis plus jamais
    // écrasé : c'est celui de Benjamin, il fera le modèle), ou par « Ranch > Ferme > Créer le prefab de l'armoire à vêtements ».
    // Un meuble PROVISOIRE : un corps en bois (1,2 × 2 × 0,6 m), deux portes, deux poignées, le devant vers +Z ; le script ArmoireVetements.
    // À poser à la main dans la maison du joueur, son devant vers la pièce.
    [InitializeOnLoad]
    static class CreationArmoireVetements
    {
        static CreationArmoireVetements() => EditorApplication.delayCall += ConstructeurScene.CreerArmoireVetementsSiAbsente;
    }

    public static partial class ConstructeurScene
    {
        const string PrefabArmoireVetements = "ArmoireVetements";

        internal static void CreerArmoireVetementsSiAbsente()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || TrouverPrefab(PrefabArmoireVetements)) return;
            var prefab = PrefabModele(PrefabArmoireVetements, ConstruireModeleArmoireVetements, DossierFerme);
            if (prefab) Debug.Log($"Ranch : prefab de l'armoire à vêtements créé : {AssetDatabase.GetAssetPath(prefab)} (à poser dans la maison, devant vers la pièce).", prefab);
        }

        [OutilRanch("Ranch/Ferme/Créer le prefab de l'armoire à vêtements")]
        static void CreerPrefabArmoireVetements()
        {
            var existant = TrouverPrefab(PrefabArmoireVetements);
            if (existant)
            {
                Debug.Log($"Ranch : le prefab de l'armoire existe déjà ({AssetDatabase.GetAssetPath(existant)}) : il n'est pas écrasé.", existant);
                EditorGUIUtility.PingObject(existant);
                return;
            }
            EditorGUIUtility.PingObject(PrefabModele(PrefabArmoireVetements, ConstruireModeleArmoireVetements, DossierFerme));
        }

        static Transform ConstruireModeleArmoireVetements()
        {
            Material bois = MateriauEnclos("Cloture", new Color(0.55f, 0.38f, 0.24f)), sombre = MateriauEnclos("Terre", new Color(0.3f, 0.22f, 0.15f));
            var racine = new GameObject(PrefabArmoireVetements).transform;
            racine.gameObject.AddComponent<ArmoireVetements>();
            const float l = 1.2f, h = 2f, p = 0.6f;
            Bloc(PrimitiveType.Cube, "Corps", racine, new Vector3(0f, h / 2f, 0f), new Vector3(l, h, p), bois);
            Bloc(PrimitiveType.Cube, "Corniche", racine, new Vector3(0f, h + 0.04f, 0f), new Vector3(l + 0.08f, 0.08f, p + 0.06f), sombre, false);
            foreach (float cote in new[] { -1f, 1f })
            {
                Bloc(PrimitiveType.Cube, "Porte", racine, new Vector3(cote * l / 4f, h / 2f + 0.05f, p / 2f + 0.012f), new Vector3(l / 2f - 0.04f, h - 0.24f, 0.02f), bois, false);
                Bloc(PrimitiveType.Cube, "Poignee", racine, new Vector3(cote * 0.06f, h / 2f + 0.05f, p / 2f + 0.04f), new Vector3(0.025f, 0.16f, 0.025f), sombre, false);
            }
            return racine;
        }
    }
}
