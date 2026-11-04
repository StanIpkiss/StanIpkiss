using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le licol (Docs/Elevage.md « Le licol ») : la pièce que porte le cheval (prefab Chevaux/Equipements/Licol_Simple, le FBX de EquipementsCheval.blend, fait sur
    // le squelette du cheval) et l'objet qu'on tient (prefab Objets/Licol : le même maillage, figé dans sa forme de repos, à taille réelle). Prefabs créés une fois,
    // jamais écrasés. Il faut que `Modeles/Equipements/Licol_Simple.fbx` soit là.
    public static partial class ConstructeurScene
    {
        const string PrefabLicol = "Licol", PrefabLicolPorte = "Licol_Simple";
        const string FbxLicol = "Assets/Ranch/Modeles/Equipements/Licol_Simple.fbx";
        const string MateriauEquipement = "Assets/Ranch/Genere/Materiaux/EquipementCuir.mat";
        const string DossierEquipements = "Assets/Ranch/Prefabs/Chevaux/Equipements";
        // Le modèle du cheval est à l'échelle 2,8 dans Unity (le nœud « Modele » du prefab) : ses équipements aussi.
        const float EchelleChevalBlender = 2.8f;

        // L'import du FBX d'un équipement : pas d'animation ni d'Animator, normales importées (facettes plates), son matériau remplacé par EquipementCuir
        // (shader Ranch/CouleurSommets : la couleur est dans les sommets). Null si quelque chose manque.
        static GameObject ImporterEquipement(string cheminFbx)
        {
            if (!System.IO.File.Exists(cheminFbx))
            {
                Debug.LogError($"Ranch : {cheminFbx} est introuvable (export Blender depuis EquipementsCheval.blend).");
                return null;
            }
            var materiau = AssetDatabase.LoadAssetAtPath<Material>(MateriauEquipement);
            if (materiau == null)
            {
                var shader = Shader.Find("Ranch/CouleurSommets");
                if (shader == null)
                {
                    Debug.LogError("Ranch : le shader Ranch/CouleurSommets est introuvable.");
                    return null;
                }
                materiau = new Material(shader) { name = "EquipementCuir" };
                materiau.SetFloat("_Lissage", 0.15f);
                AssetDatabase.CreateAsset(materiau, MateriauEquipement);
            }
            var importeur = AssetImporter.GetAtPath(cheminFbx) as ModelImporter;
            if (importeur == null)
            {
                Debug.LogError($"Ranch : {cheminFbx} n'a pas d'importeur de modèle.");
                return null;
            }
            // Avec son squelette (Generic, sans avatar) : en « None », Unity en fait des maillages rigides (sans poids) qui ne suivent plus la tête.
            // L'Animator que ça ajoute est retiré par EquipementCheval quand la pièce est posée.
            importeur.animationType = ModelImporterAnimationType.Generic;
            importeur.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importeur.importAnimation = false;
            // Lisible : le mini-jeu du licol lit les sommets de la têtière (le haut de la nuque).
            importeur.isReadable = true;
            importeur.importNormals = ModelImporterNormals.Import;
            importeur.importBlendShapes = false;
            importeur.importCameras = false;
            importeur.importLights = false;
            var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), "Equipement_CouleursSommets");
            var deja = importeur.GetExternalObjectMap();
            if (!deja.ContainsKey(id) || deja[id] == null) importeur.AddRemap(id, materiau);
            importeur.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<GameObject>(cheminFbx);
        }

        // La pièce portée : le FBX tel quel (EquipementCheval branche ses os sur ceux du cheval).
        static GameObject PrefabPieceLicol(GameObject fbx)
        {
            string chemin = $"{DossierEquipements}/{PrefabLicolPorte}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (prefab) return prefab;
            if (!AssetDatabase.IsValidFolder(DossierEquipements)) AssetDatabase.CreateFolder("Assets/Ranch/Prefabs/Chevaux", "Equipements");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            instance.name = PrefabLicolPorte;
            prefab = PrefabUtility.SaveAsPrefabAsset(instance, chemin);
            Object.DestroyImmediate(instance);
            return prefab;
        }

        // L'objet tenu (prefab Objets/Licol) : les maillages du licol, figés dans leur forme de repos (sans os), centrés et à taille réelle.
        static Transform ConstruireModeleLicol(GameObject fbx, GameObject piece)
        {
            var racine = new GameObject(PrefabLicol);
            var r = racine.transform;
            var forme = new GameObject("Forme").transform;
            forme.SetParent(r, false);
            var source = (GameObject)Object.Instantiate(fbx);
            foreach (var rendu in source.GetComponentsInChildren<Renderer>(true))
            {
                var maillage = rendu is SkinnedMeshRenderer peau ? peau.sharedMesh : rendu.GetComponent<MeshFilter>()?.sharedMesh;
                if (!maillage) continue;
                var morceau = new GameObject(rendu.name);
                morceau.transform.SetPositionAndRotation(rendu.transform.position, rendu.transform.rotation);
                morceau.transform.localScale = rendu.transform.lossyScale;
                morceau.transform.SetParent(forme, true);
                morceau.AddComponent<MeshFilter>().sharedMesh = maillage;
                morceau.AddComponent<MeshRenderer>().sharedMaterials = rendu.sharedMaterials;
            }
            Object.DestroyImmediate(source);
            forme.localScale = Vector3.one * EchelleChevalBlender;
            // Centré sur lui-même : ses boîtes réunies.
            var boite = new Bounds();
            bool premiere = true;
            foreach (var rendu in forme.GetComponentsInChildren<Renderer>())
            {
                if (premiere) boite = rendu.bounds;
                else boite.Encapsulate(rendu.bounds);
                premiere = false;
            }
            forme.localPosition = -boite.center;

            // Plus grande que lui : facile à viser par terre.
            var prise = racine.AddComponent<BoxCollider>();
            prise.size = boite.size + Vector3.one * 0.06f;

            var licol = racine.AddComponent<Licol>();
            Lier(licol, "prise", prise);
            Lier(licol, "pieceSurLeCheval", piece);
            Regler(licol, "positionEnMain", p => p.vector3Value = new Vector3(0.25f, -0.25f, 0.55f));
            Lier(licol, "image", Photographier(racine, PrefabLicol, copie => copie.transform.rotation = Quaternion.Euler(20f, 120f, 0f)));
            return r;
        }

        [MenuItem("Ranch/Migrations/Chevaux : licol (bac à sable)")]
        public static void AjouterLicol()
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
            var fbx = ImporterEquipement(FbxLicol);
            if (!fbx) return;
            var piece = PrefabPieceLicol(fbx);
            var faits = new List<string> { $"prefab {PrefabLicolPorte}" };
            // Réparation (2026-10-29) : la première version importait le FBX sans squelette et laissait le prefab Objets/Licol vide (ni maillage, une prise
            // de 6 cm). Seulement s'il n'a aucun rendu : un licol qui marche n'est jamais écrasé. Même chemin : l'instance de la scène suit.
            var licolVide = TrouverPrefab(PrefabLicol);
            if (licolVide && !licolVide.GetComponentInChildren<Renderer>(true))
            {
                string chemin = AssetDatabase.GetAssetPath(licolVide);
                var neuf = ConstruireModeleLicol(fbx, piece);
                PrefabUtility.SaveAsPrefabAsset(neuf.gameObject, chemin);
                Object.DestroyImmediate(neuf.gameObject);
                faits.Add("prefab Licol réparé (il était vide)");
            }
            var rond = TrouverDansScene(t => t.name == PrefabRondDebourrage && !t.parent);
            if (!rond)
                Debug.LogWarning("Ranch : pas de rond de débourrage dans cette scène (lance d'abord « Chevaux : rond de débourrage et approche »), le licol n'est pas posé.");
            else if (!TrouverDansScene(t => t.name == PrefabLicol && !t.parent))
            {
                // Par terre dans le rond, à côté de la brosse.
                var licol = InstancierPrefab(PrefabLicol, () => ConstruireModeleLicol(fbx, piece), rond.TransformPoint(new Vector3(2.6f, 0.08f, -1f)), Quaternion.Euler(90f, 0f, 0f), DossierObjets);
                licol.name = PrefabLicol;
                faits.Add("licol dans le rond");
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Ranch : {string.Join(", ", faits)}. Enregistre la scène.");
        }
    }
}
