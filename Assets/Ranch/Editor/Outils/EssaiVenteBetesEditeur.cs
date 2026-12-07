using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // L'état en clair de l'essai de la vente des bêtes (scène VenteBetes) : en Play, chaque bête (où elle est, son palier chez le boucher, son
    // âge, son poids), l'argent et les ventes ; « Voir » cadre la vue Scene sur elle.
    [CustomEditor(typeof(EssaiVenteBetes))]
    public class EssaiVenteBetesEditeur : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var essai = (EssaiVenteBetes)target;
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("En Play : chaque bête, où elle est et ce que le boucher en pense. Journal : Logs/Tests/vente_betes.txt.", MessageType.Info);
                return;
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Argent : {Argent.Solde} $   ·   ventes : {essai.Ventes} ({essai.Gagne} $)", EditorStyles.boldLabel);
            foreach (var b in essai.Betes)
            {
                EditorGUILayout.BeginHorizontal();
                if (!b)
                {
                    EditorGUILayout.LabelField("(vendue)");
                    EditorGUILayout.EndHorizontal();
                    continue;
                }
                EditorGUILayout.LabelField($"{b.name} « {b.Nom} »", EditorStyles.boldLabel, GUILayout.Width(250f));
                EditorGUILayout.LabelField($"{EssaiVenteBetes.Ou(b)} · {essai.PalierBoucher(b)}");
                if (GUILayout.Button("Voir", GUILayout.Width(50f)) && SceneView.lastActiveSceneView)
                    SceneView.lastActiveSceneView.Frame(new Bounds(b.transform.position + Vector3.up, Vector3.one * 6f), false);
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.LabelField("    " + essai.Decrire(b), EditorStyles.miniLabel);
            }
            Repaint();
        }
    }
}
