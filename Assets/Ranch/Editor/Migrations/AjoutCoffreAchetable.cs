using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer : ce qui existe déjà est laissé tel quel) : les trois coffres vendus au magasin de
    // matériel. Le coffre d'origine (Prefabs/Stockage/Coffre, 6 cases) est le moyen ; deux variantes de prefab sont créées
    // une fois : CoffrePetit (4 cases, un peu plus petit) et CoffreGrand (10 cases, plus grand : tenir tout un poulailler
    // dans ses cases). ReglagesRanch reçoit les trois prefabs et leur photo ; les prix (« Prix Coffres ») se règlent dans
    // ReglagesRanch. Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        static readonly (string nom, int cases, float echelle, int prix)[] CoffresAchetables =
        {
            ("CoffrePetit", 4, 0.8f, 60), (PrefabCoffreUnique, 0, 1f, 100), ("CoffreGrand", 10, 1.3f, 170),
        };

        public static void AjouterCoffreAchetable()
        {
            var moyen = TrouverPrefab(PrefabCoffreUnique);
            if (!moyen || !moyen.GetComponent<Coffre>())
            {
                Debug.LogWarning($"Ranch : le prefab {PrefabCoffreUnique} (Prefabs/Stockage) est introuvable : coffres non ajoutés au magasin.");
                return;
            }
            string dossier = AssetDatabase.GetAssetPath(moyen);
            dossier = dossier.Substring(0, dossier.LastIndexOf('/'));
            var prefabs = new Coffre[CoffresAchetables.Length];
            var faits = new System.Collections.Generic.List<string>();
            for (int i = 0; i < prefabs.Length; i++)
            {
                var (nom, cases, echelle, prix) = CoffresAchetables[i];
                var prefab = TrouverPrefab(nom);
                if (!prefab)
                {
                    // Une variante du coffre d'origine, avec son nombre de cases et son échelle.
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(moyen);
                    try
                    {
                        instance.name = nom;
                        instance.transform.localScale = Vector3.one * echelle;
                        Regler(instance.GetComponent<Coffre>(), "nombreCases", p => p.intValue = cases);
                        Regler(instance.GetComponent<Coffre>(), "prix", p => p.intValue = prix);
                        prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(instance, $"{dossier}/{nom}.prefab", InteractionMode.AutomatedAction);
                        faits.Add($"prefab {nom}");
                    }
                    finally
                    {
                        Object.DestroyImmediate(instance);
                    }
                }
                // Le prix est sur le prefab : posé une fois (le coffre d'origine garde le prix par défaut du champ), jamais écrasé.
                if (nom == PrefabCoffreUnique && prefab.GetComponent<Coffre>().Prix != prix)
                {
                    var contenu = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(prefab));
                    try { Regler(contenu.GetComponent<Coffre>(), "prix", p => p.intValue = prix); PrefabUtility.SaveAsPrefabAsset(contenu, AssetDatabase.GetAssetPath(prefab)); }
                    finally { PrefabUtility.UnloadPrefabContents(contenu); }
                }
                prefabs[i] = prefab.GetComponent<Coffre>();
            }

            var reglages = ChargerOuCreerReglages();
            var objet = new SerializedObject(reglages);
            var champCoffres = objet.FindProperty("coffresAchetes");
            var champImages = objet.FindProperty("imagesCoffres");
            if (champCoffres.arraySize != prefabs.Length || !champCoffres.GetArrayElementAtIndex(0).objectReferenceValue)
            {
                champCoffres.arraySize = prefabs.Length;
                for (int i = 0; i < prefabs.Length; i++) champCoffres.GetArrayElementAtIndex(i).objectReferenceValue = prefabs[i];
                faits.Add("coffres dans les réglages");
            }
            if (champImages.arraySize != prefabs.Length || !champImages.GetArrayElementAtIndex(0).objectReferenceValue)
            {
                champImages.arraySize = prefabs.Length;
                for (int i = 0; i < prefabs.Length; i++) champImages.GetArrayElementAtIndex(i).objectReferenceValue = Photographier(prefabs[i].gameObject, CoffresAchetables[i].nom);
                faits.Add("images");
            }
            objet.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(reglages);
            AssetDatabase.SaveAssets();
            Debug.Log(faits.Count == 0 ? "Ranch : les coffres sont déjà au magasin, rien n'est touché." : $"Ranch : coffres du magasin : {string.Join(", ", faits)}.");
        }
    }
}
