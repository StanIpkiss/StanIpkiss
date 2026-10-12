using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Inspector des réglages : chaque [Section] est un volet qu'on déplie ou replie d'un clic.
    // L'état de chaque volet est mémorisé (EditorPrefs), même après avoir relancé Unity.
    [CustomEditor(typeof(ReglagesRanch))]
    public class ReglagesRanchEditeur : Editor
    {
        const BindingFlags Champs = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var propriete = serializedObject.GetIterator();
            bool ouverte = true;
            bool entrer = true;
            while (propriete.NextVisible(entrer))
            {
                entrer = false;
                if (propriete.name == "m_Script") continue;

                var section = typeof(ReglagesRanch).GetField(propriete.name, Champs)?.GetCustomAttribute<SectionAttribute>();
                if (section != null)
                {
                    string cle = "Ranch.Section." + section.titre;
                    EditorGUILayout.Space(4f);
                    ouverte = EditorGUILayout.Foldout(EditorPrefs.GetBool(cle, false), section.titre, true, EditorStyles.foldoutHeader);
                    EditorPrefs.SetBool(cle, ouverte);
                }
                if (!ouverte) continue;

                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(propriete, true);
                EditorGUI.indentLevel--;
            }
            serializedObject.ApplyModifiedProperties();
        }
    }
}
