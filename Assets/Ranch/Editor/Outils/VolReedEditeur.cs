using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les ÉTAPES de la mission des Reed, à essayer une par une en Play (2026-11-14, Benjamin : « pour le debug, mets les étapes de la
    // mission pour que je puisse tester chaque étape ») : sur l'objet « Vol pour les Reed » de la scène (posé tout seul). Chaque bouton fait
    // les étapes d'avant s'il le faut.
    [CustomEditor(typeof(VolReed))]
    public class VolReedEditeur : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("En Play : un bouton par étape de la mission.", MessageType.None);
                return;
            }
            var v = (VolReed)target;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Essayer la mission, étape par étape", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(v.EssaiResume, MessageType.None);

            if (GUILayout.Button("1. Le chef confie la mission (le pick-up devant une maison au hasard)")) v.EssaiConfier();
            if (GUILayout.Button("2. Aller à la voiture (côté conducteur)")) v.EssaiAllerALaVoiture();
            if (GUILayout.Button("3. Garer la voiture devant le chef (il vient me parler)")) v.EssaiGarerDevantChef();
            if (GUILayout.Button("4. Le chef prend la voiture (dette effacée, Reed +)")) v.EssaiChefPrend();
            EditorGUILayout.Space();
            if (GUILayout.Button("Tout recommencer (voiture retirée, dette de départ)")) v.EssaiRecommencer();
            Repaint();
        }
    }
}
