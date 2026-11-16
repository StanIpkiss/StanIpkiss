using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // La secrétaire de l'agence des Fox (2026-11-12, Benjamin : « la carte ne s'ouvre plus à la porte, supprime ; crée un prefab
    // SecretaireFox ») :
    //  - « Ranch > PNJ > Créer le prefab SecretaireFox » : Prefabs/NPC/SecretaireFox, créé la première fois, jamais écrasé ensuite (c'est
    //    le sien) : un PNJ simple (capsule à son collider, en tailleur sombre), VendeurMenu (« Parler ») + AccesAgenceFox (la carte de
    //    l'agence la plus proche). À habiller avec le créateur de personnages (« Pour : SecretaireFox ») ; son dialogue ouvre la carte par
    //    la carte Faire… « Ouvrir la carte de l'agence des Fox » (ou « Ouvrir sa boutique »).
    //  - « Ranch > Migrations > Agence des Fox : retirer l'accès par la porte (carte ouverte) » : sur « Accueil de l'agence », le collider
    //    et VendeurMenu sont retirés (on ne peut plus l'utiliser) ; MenuAgenceFox reste (la carte dessinée, les réglages). Ctrl+Z.
    public static partial class ConstructeurScene
    {
        const string NomSecretaireFox = "SecretaireFox";

        [OutilRanch("Ranch/PNJ/Créer le prefab SecretaireFox")]
        public static void CreerSecretaireFox()
        {
            if (TrouverPrefab(NomSecretaireFox))
            {
                Debug.Log($"Ranch : le prefab {NomSecretaireFox} existe déjà (jamais écrasé) : rien n'est touché.");
                Selection.activeObject = TrouverPrefab(NomSecretaireFox);
                return;
            }
            var prefab = PrefabModele(NomSecretaireFox, ConstruireModeleSecretaireFox, DossierPnj);
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            Debug.Log($"Ranch : prefab {NomSecretaireFox} créé dans Prefabs/{DossierPnj}. Habille-la avec le créateur (« Pour : {NomSecretaireFox} »), puis pose-la dans l'agence.");
        }

        static Transform ConstruireModeleSecretaireFox()
        {
            var t = new GameObject(NomSecretaireFox).transform;
            var tailleur = MateriauExistant("TailleurFox", new Color(0.16f, 0.17f, 0.2f));
            Bloc(PrimitiveType.Capsule, "Corps", t, new Vector3(0f, 1f, 0f), new Vector3(0.9f, 1f, 0.9f), tailleur);
            var vendeur = t.gameObject.AddComponent<VendeurMenu>();
            var acces = t.gameObject.AddComponent<AccesAgenceFox>();
            var so = new SerializedObject(vendeur);
            so.FindProperty("menu").objectReferenceValue = acces;
            so.FindProperty("invite").stringValue = "Parler";
            so.ApplyModifiedPropertiesWithoutUndo();
            return t;
        }

        [OutilRanch("Ranch/Migrations/Agence des Fox : retirer l'accès par la porte (carte ouverte)")]
        public static void RetirerAccesPorteAgence()
        {
            int retires = 0;
            foreach (var agence in Object.FindObjectsByType<MenuAgenceFox>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var porte = agence.gameObject;
                var vendeur = porte.GetComponent<VendeurMenu>();
                if (vendeur) { Undo.DestroyObjectImmediate(vendeur); retires++; }
                var collider = porte.GetComponent<Collider>();
                if (collider) { Undo.DestroyObjectImmediate(collider); retires++; }
            }
            if (retires > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log(retires > 0
                ? "Ranch : la porte de l'agence n'ouvre plus la carte (son collider et son vendeur sont retirés ; la carte dessinée reste). Enregistre la scène."
                : "Ranch : la porte de l'agence n'ouvrait déjà plus la carte, rien n'est touché.");
        }
    }
}
