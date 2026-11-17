using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // La secrétaire de l'agence des Fox (2026-11-12, Benjamin : « la carte ne s'ouvre plus à la porte, supprime ; crée un prefab
    // SecretaireFox ») :
    //  - « Ranch > PNJ > Créer le prefab SecretaireFox » : Prefabs/NPC/SecretaireFox, créé la première fois, jamais écrasé ensuite (c'est
    //    le sien) : un PNJ simple (capsule à son collider, en tailleur sombre), VendeurMenu (« Parler ») + AccesAgenceFox (la carte de
    //    l'agence la plus proche). À habiller avec le créateur de personnages (« Pour : SecretaireFox ») ; son dialogue ouvre la carte par
    //    la carte Faire… « Ouvrir la carte de l'agence des Fox » (ou « Ouvrir sa boutique »).
    // Sorti de Migrations/ le 2026-11-17 (audit : un créateur de prefab n'est pas une migration) ; même menu. La migration qui retire
    // l'accès par la porte de l'agence est restée dans Migrations/RetraitPorteAgenceFox.cs.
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
    }
}
