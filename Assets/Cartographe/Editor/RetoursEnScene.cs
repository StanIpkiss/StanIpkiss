using UnityEditor;
using UnityEngine;

namespace Cartographe.Editeur
{
    // Dans la vue Scene, tant que la fenêtre du Cartographe est ouverte : les retours (drapeau orange, vert une fois
    // fait), les repères, les identifiants des éléments ; et Ctrl+clic pour poser un retour à l'endroit cliqué.
    [InitializeOnLoad]
    static class RetoursEnScene
    {
        static readonly Color Orange = new Color(1f, 0.55f, 0.1f), Vert = new Color(0.4f, 0.85f, 0.4f),
            Jaune = new Color(1f, 0.85f, 0.3f), Gris = new Color(0.9f, 0.9f, 0.9f);
        static GUIStyle styleRetour, styleId, styleRepere;

        static RetoursEnScene() => SceneView.duringSceneGui += Dessiner;

        static void Dessiner(SceneView vue)
        {
            var fenetre = FenetreCartographe.Ouverte;
            if (!fenetre) return;
            Styles();

            var e = Event.current;
            if (FenetreCartographe.ModeRetourAuClic)
            {
                // Ctrl enfoncé : le clic est pour nous, la vue Scene ne change pas la sélection.
                int controle = GUIUtility.GetControlID(FocusType.Passive);
                if (e.control) HandleUtility.AddDefaultControl(controle);
                if (e.type == EventType.MouseDown && e.button == 0 && e.control)
                {
                    var rayon = HandleUtility.GUIPointToWorldRay(e.mousePosition);
                    if (PointSousLaSouris(rayon, out var point, out var touche))
                    {
                        fenetre.AjouterRetourAuPoint(point, touche);
                        e.Use();
                    }
                }
            }

            foreach (var retour in fenetre.Retours)
            {
                var p = new Vector3(retour.x, retour.y, retour.z);
                Handles.color = retour.fait ? Vert : Orange;
                Handles.DrawWireDisc(p + Vector3.up * 0.2f, Vector3.up, 1.5f, 2f);
                Handles.DrawLine(p, p + Vector3.up * 6f, 2f);
                styleRetour.normal.textColor = Handles.color;
                Handles.Label(p + Vector3.up * 6.5f, $"{retour.id} {retour.texte}", styleRetour);
            }

            bool ids = fenetre.AfficherIdentifiants;
            Vector3 oeil = vue.camera ? vue.camera.transform.position : Vector3.zero;
            foreach (var element in fenetre.Elements)
            {
                if (!element) continue;
                var p = element.transform.position;
                // Pas d'étiquette sur les arbres (il y en a des milliers), ni au-delà de 200 m : la vue resterait illisible.
                bool arbre = element.id != null && (element.id.Contains("arbre") || element.id.StartsWith("foret"));
                if (element.type != "repere" && (arbre || (p - oeil).sqrMagnitude > 200f * 200f)) continue;
                if (element.type == "repere")
                {
                    Handles.color = Jaune;
                    Handles.DrawLine(p, p + Vector3.up * 12f, 2f);
                    Handles.DrawWireDisc(p + Vector3.up * 0.2f, Vector3.up, 3f, 2f);
                    Handles.Label(p + Vector3.up * 13f, string.IsNullOrEmpty(element.etiquette) ? element.id : element.etiquette, styleRepere);
                }
                else if (ids) Handles.Label(p + Vector3.up * 1.5f, element.id, styleId);
            }
        }

        static void Styles()
        {
            styleRetour ??= new GUIStyle(EditorStyles.boldLabel) { fontSize = 13 };
            styleId ??= new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = Gris } };
            styleRepere ??= new GUIStyle(EditorStyles.boldLabel) { fontSize = 15, normal = { textColor = Jaune } };
        }

        // Le point cliqué : sur un collider (terrain, bâtiment…), sinon sur le plan y = 0.
        static bool PointSousLaSouris(Ray rayon, out Vector3 point, out GameObject touche)
        {
            touche = null;
            if (Physics.Raycast(rayon, out var impact, 10000f))
            {
                point = impact.point;
                touche = impact.collider.gameObject;
                return true;
            }
            var sol = new Plane(Vector3.up, Vector3.zero);
            if (sol.Raycast(rayon, out float distance))
            {
                point = rayon.GetPoint(distance);
                return true;
            }
            point = default;
            return false;
        }
    }
}
