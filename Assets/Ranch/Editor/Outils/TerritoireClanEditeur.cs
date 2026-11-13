using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le tracé d'un territoire de clan à la souris, dans la vue Scene (objet sélectionné) :
    //  - glisser une boule : le coin bouge (à plat, il reste posé sur le sol) ;
    //  - cliquer un « + » au milieu d'un côté : un coin de plus à cet endroit ;
    //  - Ctrl + clic sur une boule : le coin est retiré (il en reste au moins 3).
    // Tout se défait avec Ctrl+Z.
    [CustomEditor(typeof(TerritoireClan))]
    public class TerritoireClanEditeur : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.HelpBox("Vue Scene : glisser une boule pour bouger un coin, « + » pour en ajouter un, Ctrl + clic sur une boule pour le retirer.", MessageType.None);
        }

        void OnSceneGUI()
        {
            var t = (TerritoireClan)target;
            int n = t.points.Count;
            if (n == 0) return;
            bool retirer = Event.current.control;

            for (int i = 0; i < n; i++)
            {
                Vector3 monde = t.Monde(i);
                monde.y = TerritoireClan.Sol(monde, monde.y) + 0.5f;
                float taille = HandleUtility.GetHandleSize(monde) * 0.12f;
                if (retirer)
                {
                    Handles.color = Color.red;
                    if (n > 3 && Handles.Button(monde, Quaternion.identity, taille, taille, Handles.SphereHandleCap))
                    {
                        Undo.RecordObject(t, "Retirer un coin du territoire");
                        t.points.RemoveAt(i);
                        EditorUtility.SetDirty(t);
                        return;
                    }
                    continue;
                }
                Handles.color = t.couleur;
                EditorGUI.BeginChangeCheck();
                Vector3 nouveau = Handles.Slider2D(monde, Vector3.up, Vector3.right, Vector3.forward, taille, Handles.SphereHandleCap, Vector2.zero);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(t, "Bouger un coin du territoire");
                    var local = t.transform.InverseTransformPoint(nouveau);
                    local.y = 0f;
                    t.points[i] = local;
                    EditorUtility.SetDirty(t);
                }
            }

            if (retirer) return;
            // les « + » au milieu de chaque côté
            Handles.color = Color.white;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = t.Monde(i), b = t.Monde((i + 1) % n);
                Vector3 milieu = (a + b) / 2f;
                milieu.y = TerritoireClan.Sol(milieu, milieu.y) + 0.5f;
                float taille = HandleUtility.GetHandleSize(milieu) * 0.08f;
                if (Handles.Button(milieu, Quaternion.LookRotation(Vector3.up), taille, taille, Handles.RectangleHandleCap))
                {
                    Undo.RecordObject(t, "Ajouter un coin au territoire");
                    var local = t.transform.InverseTransformPoint(milieu);
                    local.y = 0f;
                    t.points.Insert(i + 1, local);
                    EditorUtility.SetDirty(t);
                    return;
                }
                Handles.DrawLine(milieu + Vector3.right * taille, milieu - Vector3.right * taille);
                Handles.DrawLine(milieu + Vector3.forward * taille, milieu - Vector3.forward * taille);
            }
        }
    }
}
