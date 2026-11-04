using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // La longe (Docs/Elevage.md « La longe ») : l'objet qu'on tient (prefab Objets/Longe : une corde roulée et son mousqueton, faits par le code en attendant un
    // modèle Blender), posé par terre dans le rond. La corde qu'on voit en main et attachée au cheval est dessinée par le jeu (Longe). Prefab créé une fois,
    // jamais écrasé.
    public static partial class ConstructeurScene
    {
        const string PrefabLonge = "Longe";

        static Transform ConstruireModeleLonge()
        {
            var racine = new GameObject(PrefabLonge);
            var r = racine.transform;
            var corde = MateriauExistant("CordeLonge", new Color(0.55f, 0.46f, 0.3f));
            // La corde roulée : trois tours d'une spirale à plat.
            var rouleau = new GameObject("Rouleau");
            rouleau.transform.SetParent(r, false);
            var ligne = rouleau.AddComponent<LineRenderer>();
            ligne.useWorldSpace = false;
            ligne.widthMultiplier = 0.016f;
            ligne.generateLightingData = true;
            ligne.sharedMaterial = corde;
            const int points = 72;
            ligne.positionCount = points;
            for (int i = 0; i < points; i++)
            {
                float t = i / (points - 1f), angle = t * 3f * 2f * Mathf.PI, rayon = 0.11f + 0.012f * Mathf.Sin(t * 9f);
                ligne.SetPosition(i, new Vector3(Mathf.Cos(angle) * rayon, 0.008f + t * 0.03f, Mathf.Sin(angle) * rayon));
            }
            // Le mousqueton.
            var metal = MateriauMetallique("AcierMousqueton", new Color(0.62f, 0.62f, 0.6f), 0.8f, 0.6f);
            Bloc(PrimitiveType.Sphere, "Mousqueton", r, new Vector3(0.14f, 0.02f, 0.03f), Vector3.one * 0.03f, metal, false);

            // Plus grande qu'elle : facile à viser par terre.
            var prise = racine.AddComponent<BoxCollider>();
            prise.center = new Vector3(0f, 0.03f, 0f);
            prise.size = new Vector3(0.34f, 0.08f, 0.3f);

            var longe = racine.AddComponent<Longe>();
            Lier(longe, "prise", prise);
            Regler(longe, "positionEnMain", p => p.vector3Value = new Vector3(0.25f, -0.28f, 0.55f));
            Lier(longe, "image", Photographier(racine, PrefabLonge, copie => copie.transform.rotation = Quaternion.Euler(35f, 20f, 0f)));
            return r;
        }

        // Dans un box, au mur de gauche (celui de la selle et de la brosse), plus loin vers l'entrée : un crochet et le licol, un crochet et la longe roulée à plat
        // contre le mur. Ce qui y est déjà n'est pas touché.
        static void AjouterLicolEtLongeAuBox(Transform box, GameObject prefabLicol, GameObject prefabLonge)
        {
            float mur = -(LargeurBox / 2f - 0.1f), fond = -ProfondeurBox / 2f;
            var metal = MateriauExistant("Metal", new Color(0.55f, 0.57f, 0.6f));
            if (!box.Find(PrefabLicol))
            {
                Bloc(PrimitiveType.Cube, "CrochetLicol", box, new Vector3(mur + 0.03f, 1.72f, fond + 2.5f), new Vector3(0.06f, 0.03f, 0.03f), metal, false);
                var licol = (GameObject)PrefabUtility.InstantiatePrefab(prefabLicol, box);
                licol.name = PrefabLicol;
                licol.transform.SetLocalPositionAndRotation(new Vector3(mur + 0.1f, 1.55f, fond + 2.5f), Quaternion.Euler(0f, 90f, 0f));
            }
            if (!box.Find(PrefabLonge))
            {
                Bloc(PrimitiveType.Cube, "CrochetLonge", box, new Vector3(mur + 0.03f, 1.6f, fond + 3.0f), new Vector3(0.06f, 0.03f, 0.03f), metal, false);
                var longe = (GameObject)PrefabUtility.InstantiatePrefab(prefabLonge, box);
                longe.name = PrefabLonge;
                // La spirale est à plat (XZ) : couchée contre le mur (YZ), le mousqueton en haut.
                longe.transform.SetLocalPositionAndRotation(new Vector3(mur + 0.04f, 1.48f, fond + 3.0f), Quaternion.Euler(0f, 0f, 90f));
            }
        }

        [MenuItem("Ranch/Migrations/Chevaux : licol et longe dans les box")]
        public static void AjouterLicolEtLongeAuxBox()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant cette migration.");
                return;
            }
            var box = TrouverPrefab(PrefabBoxEcurie);
            var licol = TrouverPrefab(PrefabLicol);
            if (!box || !licol)
            {
                Debug.LogWarning(!box ? "Ranch : pas de prefab de box d'écurie." : "Ranch : pas de prefab Objets/Licol : lance d'abord « Chevaux : licol (bac à sable) ».");
                return;
            }
            var longe = PrefabModele(PrefabLonge, ConstruireModeleLonge, DossierObjets);
            bool change = false;
            ModifierPrefab(AssetDatabase.GetAssetPath(box), contenu =>
            {
                if (contenu.transform.Find(PrefabLicol) && contenu.transform.Find(PrefabLonge)) return false;
                AjouterLicolEtLongeAuBox(contenu.transform, licol, longe);
                change = true;
                return true;
            });
            AssetDatabase.SaveAssets();
            Debug.Log(change ? "Ranch : un licol et une longe accrochés dans chaque box (prefab du box)." : "Ranch : les box ont déjà leur licol et leur longe, rien n'est ajouté.");
        }

        [MenuItem("Ranch/Migrations/Chevaux : longe (bac à sable)")]
        public static void AjouterLonge()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant cette migration.");
                return;
            }
            if (EditorSceneManager.GetActiveScene().path != CheminBacASable)
            {
                Debug.LogWarning($"Ranch : ouvre le bac à sable ({CheminBacASable}) avant cette migration.");
                return;
            }
            var faits = new List<string>();
            var rond = TrouverDansScene(t => t.name == PrefabRondDebourrage && !t.parent);
            if (!rond)
                Debug.LogWarning("Ranch : pas de rond de débourrage dans cette scène (lance d'abord « Chevaux : rond de débourrage et approche »), la longe n'est pas posée.");
            else if (!TrouverDansScene(t => t.name == PrefabLonge && !t.parent))
            {
                // Par terre dans le rond, à côté du licol.
                var longe = InstancierPrefab(PrefabLonge, ConstruireModeleLonge, rond.TransformPoint(new Vector3(3.2f, 0.06f, -1f)), Quaternion.identity, DossierObjets);
                longe.name = PrefabLonge;
                faits.Add("longe dans le rond");
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            }
            if (faits.Count == 0)
            {
                Debug.Log("Ranch : la longe est déjà dans le rond, rien n'est ajouté.");
                return;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Ranch : {string.Join(", ", faits)}. Enregistre la scène.");
        }
    }
}
