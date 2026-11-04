using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (relançable) : pose `RessortsCrins` (la crinière qui réagit aux mouvements) sur la racine du prefab `ChevalModele` ; le
    // prefab `Cheval` le contient et en hérite. Il faut le FBX avec les os de crinière (Blender : Horses/Scripts/os_criniere.py puis
    // export_unity.py). Un composant déjà posé (et ses réglages) est gardé.
    public static class PhysiqueCriniereCheval
    {
        const string CheminPrefab = "Assets/Ranch/Prefabs/Chevaux/ChevalModele.prefab";

        [MenuItem("Ranch/Migrations/Cheval : physique de la crinière")]
        public static void Lancer()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefab) == null)
            {
                Debug.LogError($"Cheval : {CheminPrefab} introuvable (lance d'abord « Cheval : importer le modèle animé »).");
                return;
            }
            var racine = PrefabUtility.LoadPrefabContents(CheminPrefab);
            try
            {
                bool os = false;
                foreach (var t in racine.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Crins_")) { os = true; break; }
                if (!os)
                {
                    Debug.LogError("Cheval : le modèle n'a pas d'os de crinière (Crins_*) : réexporter le cheval depuis Blender.");
                    return;
                }
                var crins = racine.GetComponent<RessortsCrins>();
                if (crins == null) crins = racine.AddComponent<RessortsCrins>();
                else
                {
                    // Réglages d'avant (2026-10-27 : « trop forte, traverse le corps », puis « trop rigide, comme des cheveux ») remplacés par
                    // ceux d'aujourd'hui ; une valeur changée à la main (aucune des anciennes) est gardée.
                    var so = new SerializedObject(crins);
                    void Remplacer(string champ, float nouveau, params float[] anciens)
                    {
                        var p = so.FindProperty(champ);
                        if (p != null && anciens.Any(a => Mathf.Approximately(p.floatValue, a))) p.floatValue = nouveau;
                    }
                    Remplacer("raideur", 0.05f, 0.18f, 0.3f);
                    Remplacer("raideurToupet", 0.1f, 0.28f, 0.4f);
                    Remplacer("amortissement", 0.15f, 0.3f, 0.4f);
                    Remplacer("gravite", 0.5f, 0.25f, 0.15f);
                    Remplacer("traine", 0.04f, 0.03f, 0.01f);
                    Remplacer("angleMax", 70f, 35f, 15f);
                    Remplacer("angleMaxToupet", 30f, 10f);
                    Remplacer("marge", 0f, 0.12f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SaveAsPrefabAsset(racine, CheminPrefab);
                Debug.Log($"Cheval : physique de la crinière en place sur {CheminPrefab} (réglages dans l'inspecteur : RessortsCrins).");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(racine);
            }
        }
    }
}
