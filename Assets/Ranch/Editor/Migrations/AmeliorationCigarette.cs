using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer) : met le prefab Cigarette aux réglages actuels du placement (en main, à la
    // bouche) et de la fumée (matériau à volutes, filet du bout, bouffée recrachée et ses débits). Le reste du prefab
    // (braise, lumière, consumation) n'est pas touché ; aucune scène non plus.
    public static partial class ConstructeurScene
    {
        // Les champs du geste et de la fumée remis aux valeurs par défaut du script.
        static readonly string[] ChampsGesteCigarette =
        {
            "rotationEnMain", "positionBouche", "rotationBouche",
            "debitBout", "dureeCrachat", "debitCrachat", "vitesseCrachat", "penteCrachat", "dispersionCrachat",
        };

        [MenuItem("Ranch/Migrations/Cigarette : placement et fumée améliorés")]
        public static void AmeliorerCigarette()
        {
            var prefab = TrouverPrefab(PrefabCigarette);
            if (!prefab)
            {
                Debug.LogWarning("Ranch : pas de prefab Cigarette : crée-le avec « Ranch > Créer le prefab de la cigarette ».");
                return;
            }
            string chemin = AssetDatabase.GetAssetPath(prefab);
            var racine = PrefabUtility.LoadPrefabContents(chemin);
            try
            {
                var cigarette = racine.GetComponent<Cigarette>();
                var liens = new SerializedObject(cigarette);
                var materiau = MateriauFumee();
                if (liens.FindProperty("fumeeBout").objectReferenceValue is ParticleSystem bout) ReglerFumeeBout(bout, materiau);
                if (liens.FindProperty("fumeeCrachee").objectReferenceValue is ParticleSystem crachee) ReglerFumeeCrachee(crachee, materiau);

                var modele = new GameObject("CigaretteParDefaut").AddComponent<Cigarette>();
                var defaut = new SerializedObject(modele);
                foreach (var champ in ChampsGesteCigarette) liens.CopyFromSerializedProperty(defaut.FindProperty(champ));
                liens.FindProperty("positionEnMain").vector3Value = CigaretteEnMain;
                liens.ApplyModifiedPropertiesWithoutUndo();
                Object.DestroyImmediate(modele.gameObject);

                PrefabUtility.SaveAsPrefabAsset(racine, chemin);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(racine);
            }
            Debug.Log("Ranch : cigarette mise à jour (placement plus proche, nouvelle fumée).");
        }
    }
}
