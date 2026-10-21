using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Dessine les repères de la carte (RepereCarte) dans la vue Scene : une colonne de couleur, un disque au sol et le
    // nom en gros au sommet (sa taille ne dépend pas de la distance : on le lit de loin).
    static class RepereCarteEditeur
    {
        static GUIStyle style;

        [DrawGizmo(GizmoType.NonSelected | GizmoType.Selected | GizmoType.Pickable)]
        static void Dessiner(RepereCarte repere, GizmoType type)
        {
            Vector3 pied = repere.transform.position, sommet = pied + Vector3.up * repere.hauteur;
            Gizmos.color = repere.couleur;
            Gizmos.DrawLine(pied, sommet);
            Gizmos.DrawSphere(sommet, 1.5f);
            Handles.color = repere.couleur;
            Handles.DrawWireDisc(pied + Vector3.up * 0.3f, Vector3.up, 8f, 3f);

            style ??= new GUIStyle(EditorStyles.boldLabel) { fontSize = 16, alignment = TextAnchor.LowerCenter };
            style.normal.textColor = repere.couleur;
            Handles.Label(sommet + Vector3.up * 3f, repere.nom, style);
        }
    }
}
