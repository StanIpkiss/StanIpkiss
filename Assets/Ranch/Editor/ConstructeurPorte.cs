using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Une PORTE très simple (2026-11-13, Benjamin : « rajoute un asset très basique ; quand le PNJ est face à une porte, qu'il l'ouvre ») :
    //  - « Ranch > Construire la porte (prefab) » : Prefabs/Objets/Porte (une fois, jamais écrasée). Pour une ouverture de 1,20 × 2,50 m :
    //    origine au sol, au milieu de l'ouverture ; le battant (1,14 × 2,45 m, 5 cm) pivote sur l'axe des gonds (à gauche, x −0,57),
    //    poignée des deux côtés ; composant Porte.
    //  - « Ranch > Migrations > Agence des Fox : porte du bureau du patron » : pose la porte dans l'ouverture du bureau (prefab
    //    InterieurAgenceFox, x 4, z −10 ; copie d'avant dans Sauvegardes/). Relançable (une porte déjà là : rien).
    public static partial class ConstructeurScene
    {
        const string NomPorte = "Porte";
        const float LargeurBattant = 1.14f, HauteurBattant = 2.45f;

        [OutilRanch("Ranch/Construire la porte (prefab)")]
        public static void CreerPorte()
        {
            if (TrouverPrefab(NomPorte)) { Debug.Log("Ranch : le prefab Porte existe déjà (jamais écrasé)."); Selection.activeObject = TrouverPrefab(NomPorte); return; }
            var prefab = PrefabModele(NomPorte, ConstruirePorte, DossierObjets);
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            Debug.Log($"Ranch : prefab Porte créé dans Prefabs/{DossierObjets}.");
        }

        static Transform ConstruirePorte()
        {
            var t = new GameObject(NomPorte).transform;
            var bois = MateriauExistant("BoisPorte", new Color(0.45f, 0.3f, 0.18f));
            var metal = MateriauExistant("PoigneePorte", new Color(0.75f, 0.72f, 0.62f));
            var battant = new GameObject("Battant").transform;   // son origine = l'axe des gonds
            battant.SetParent(t, false);
            battant.localPosition = new Vector3(-LargeurBattant / 2f, 0f, 0f);
            Bloc(PrimitiveType.Cube, "Panneau", battant, new Vector3(LargeurBattant / 2f, 0.025f + HauteurBattant / 2f, 0f), new Vector3(LargeurBattant, HauteurBattant, 0.05f), bois);
            foreach (float cote in new[] { -1f, 1f })
                Bloc(PrimitiveType.Cube, "Poignee", battant, new Vector3(LargeurBattant - 0.1f, 1.0f, cote * 0.05f), new Vector3(0.12f, 0.03f, 0.03f), metal, false);
            var porte = t.gameObject.AddComponent<Porte>();
            var so = new SerializedObject(porte);
            so.FindProperty("battant").objectReferenceValue = battant;
            so.ApplyModifiedPropertiesWithoutUndo();
            return t;
        }

        [OutilRanch("Ranch/Migrations/Agence des Fox : porte du bureau du patron")]
        public static void PoserPorteBureauPatron()
        {
            var interieur = TrouverPrefab(NomInterieurAgence);
            if (!interieur) { Debug.LogError("Ranch : prefab InterieurAgenceFox introuvable (lancer d'abord « Agence des Fox : intérieur et bureau du patron »)."); return; }
            var porte = TrouverPrefab(NomPorte);
            if (!porte) porte = PrefabModele(NomPorte, ConstruirePorte, DossierObjets);
            string chemin = AssetDatabase.GetAssetPath(interieur);
            var contenu = PrefabUtility.LoadPrefabContents(chemin);
            try
            {
                if (contenu.transform.Find("Porte du bureau")) { Debug.Log("Ranch : le bureau du patron a déjà sa porte."); return; }
                Directory.CreateDirectory("Sauvegardes");
                if (!File.Exists("Sauvegardes/InterieurAgenceFox-avant-porte.prefab")) File.Copy(chemin, "Sauvegardes/InterieurAgenceFox-avant-porte.prefab");
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(porte, contenu.transform);
                instance.name = "Porte du bureau";
                // au sol (dessus du plancher à 0,1 m), au milieu de l'ouverture de la cloison
                instance.transform.SetLocalPositionAndRotation(new Vector3(XBureauPatron, 0.1f, ZCloisonAgence), Quaternion.identity);
                PrefabUtility.SaveAsPrefabAsset(contenu, chemin);
                Debug.Log("Ranch : porte posée dans l'ouverture du bureau du patron (copie d'avant : Sauvegardes/InterieurAgenceFox-avant-porte.prefab).");
            }
            finally { PrefabUtility.UnloadPrefabContents(contenu); }
        }
    }
}
