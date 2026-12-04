using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Essayer la RENOMMÉE en Play (comme le statut social) : sur le composant Renommee du joueur, son palier et des boutons pour la faire
    // bouger (la barre apparaît).
    [CustomEditor(typeof(Renommee))]
    public class RenommeeEditeur : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (!Application.isPlaying) return;
            var r = (Renommee)target;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Essayer la barre (Play)", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Palier", Renommee.NomPalier(r.Palier));
            // (2026-12-04) le PLAFOND : ce que le joueur possède, et d'où il vient
            EditorGUILayout.LabelField("Plafond", $"{PlafondRenommee.Valeur:0} (la renommée ne monte pas au-dessus)");
            foreach (var part in PlafondRenommee.Parts) EditorGUILayout.LabelField("   " + part.quoi, $"+{part.valeur:0.#}");
            Renommee.IgnorerPlafond = EditorGUILayout.Toggle(new GUIContent("Ignorer le plafond (essai)",
                "Coché : les boutons ci-dessous (et tout gain) passent au-dessus du plafond, pour essayer les paliers hauts sans tout acheter."), Renommee.IgnorerPlafond);
            EditorGUILayout.BeginHorizontal();
            foreach (float ecart in new[] { -10f, -5f, -1f, 1f, 5f, 10f, 20f })
                if (GUILayout.Button(ecart > 0f ? $"+{ecart}" : ecart.ToString())) r.Changer(ecart);
            EditorGUILayout.EndHorizontal();
            Repaint();
        }
    }
}
