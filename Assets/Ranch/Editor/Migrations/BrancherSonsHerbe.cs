using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les sons tirés de la foulée de galop sur herbe que Benjamin a donnée (« Grass1 1.wav », 2026-10-26), découpés hors d'Unity (mono, début calé
    // sur le premier coup, crête à -1 dBFS) dans Sons/Cheval/Sabots/Herbe/ : la foulée entière (Herbe_Galop_Foulee1) et ses 4 coups (Herbe_Coup1-4).
    // Branchés dans SonsSabots, lignes Herbe et Terre (la terre en attendant ses vrais sons : les autres sols la reprennent) : pas et trot = les
    // 4 coups (dans l'ordre), galop = la foulée. Les listes de ces deux lignes sont remplacées (les cases vides, dont l'ancien Grass1 supprimé, partent).
    // Lancée seule une fois, et depuis le menu.
    public static class BrancherSonsHerbe
    {
        const string Dossier = "Assets/Ranch/Sons/Cheval/Sabots/Herbe/";
        static string Cle => "Ranch.SonsHerbe1." + Application.dataPath.GetHashCode();

        [InitializeOnLoadMethod]
        static void UneFois() => EditorApplication.delayCall += QuandPret;

        static void QuandPret()
        {
            if (Application.isBatchMode || EditorPrefs.GetBool(Cle, false)) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += QuandPret;
                return;
            }
            if (!AssetDatabase.LoadAssetAtPath<AudioClip>(Dossier + "Herbe_Galop_Foulee1.wav")) return;
            EditorPrefs.SetBool(Cle, true);
            Brancher();
        }

        [MenuItem("Ranch/Migrations/Cheval : brancher les sons d'herbe (foulée de galop découpée)")]
        public static void Brancher()
        {
            var sons = AssetDatabase.LoadAssetAtPath<SonsSabots>("Assets/Ranch/Sons/Cheval/SonsSabots.asset");
            var foulee = AssetDatabase.LoadAssetAtPath<AudioClip>(Dossier + "Herbe_Galop_Foulee1.wav");
            var coups = Enumerable.Range(1, 4).Select(i => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Dossier}Herbe_Coup{i}.wav")).Where(c => c).ToArray();
            if (!sons || !foulee || coups.Length == 0) { Debug.LogError("Ranch : sons d'herbe : SonsSabots ou les fichiers de Sabots/Herbe manquent."); return; }
            var reglages = new SerializedObject(sons);
            var lignes = reglages.FindProperty("sols");
            foreach (var sol in new[] { TypeSol.Herbe, TypeSol.Terre })
                for (int i = 0; i < lignes.arraySize; i++)
                {
                    var ligne = lignes.GetArrayElementAtIndex(i);
                    if (ligne.FindPropertyRelative("sol").enumValueIndex != (int)sol) continue;
                    Remplir(ligne.FindPropertyRelative("pas"), coups);
                    Remplir(ligne.FindPropertyRelative("trot"), coups);
                    Remplir(ligne.FindPropertyRelative("galop"), new[] { foulee });
                }
            reglages.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(sons);
            AssetDatabase.SaveAssets();
            Debug.Log($"Ranch : sons d'herbe branchés (Herbe et Terre) : pas et trot = {coups.Length} coups, galop = la foulée.");
        }

        static void Remplir(SerializedProperty liste, AudioClip[] clips)
        {
            liste.arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++) liste.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
        }
    }
}
