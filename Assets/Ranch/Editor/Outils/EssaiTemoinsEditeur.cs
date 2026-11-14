using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les boutons de la scène d'essai des témoins (en Play) et ce que fait chaque témoin, ses chances.
    [CustomEditor(typeof(EssaiTemoins))]
    public class EssaiTemoinsEditeur : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("En Play : les boutons d'essai et ce que fait chaque témoin.", MessageType.None);
                return;
            }
            var e = (EssaiTemoins)target;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Essayer", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Refermer la voiture")) e.RefermerVoiture();
            if (GUILayout.Button("Témoins à leur place, tout oublié")) e.RemettreTemoins();
            if (GUILayout.Button("Ma vie pleine")) e.SoignerJoueur();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Jour (10 h)")) e.Heure(10f);
            if (GUILayout.Button("Soir (21 h)")) e.Heure(21f);
            if (GUILayout.Button("Nuit (2 h)")) e.Heure(2f);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Les témoins", EditorStyles.boldLabel);
            foreach (var t in e.Temoins)
            {
                var racine = DialoguePnj.RacineDe(t.transform);
                EditorGUILayout.LabelField(racine.name, EditorStyles.miniBoldLabel);
                var vie = racine.GetComponent<Vie>();
                EditorGUILayout.LabelField("   " + t.EtatLu + (vie ? $"   ·   vie {vie.Valeur:0}/{vie.Maximum:0}{(vie.EstKO ? " (K.O.)" : "")}" : ""));
                EditorGUILayout.LabelField("   " + t.ChancesLues, EditorStyles.miniLabel);
            }
            Repaint();
        }
    }
}
