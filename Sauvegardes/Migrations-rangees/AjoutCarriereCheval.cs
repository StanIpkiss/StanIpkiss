using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (scène ouverte : le bac à sable ; on peut la relancer) : la carrière (prefab Chevaux/Carriere) au nord des
    // pâturages, et un cheval à monter (prefab Chevaux/Cheval) dedans, s'ils n'y sont pas. Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Carrière et cheval (bac à sable)")]
        public static void AjouterCarriereEtCheval()
        {
            if (EditorSceneManager.GetActiveScene().path != CheminBacASable)
            {
                Debug.LogWarning($"Ranch : ouvre le bac à sable ({CheminBacASable}) avant cette migration.");
                return;
            }
            var faits = new List<string>();
            PoserCarriereEtCheval(faits);
            if (faits.Count == 0)
            {
                Debug.Log("Ranch : la carrière et le cheval sont déjà dans le bac à sable, rien n'est ajouté.");
                return;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"Ranch : ajouté au bac à sable : {string.Join(", ", faits)}. Enregistre la scène, puis monte sur le cheval ([E]).");
        }
    }
}
