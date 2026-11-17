using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Ranch > Carte > Gizmo au centre » (2026-11-12, Benjamin : « remets le gizmo comme il faut sur la casse auto » : la racine du groupe
    // « Casse auto » est à l'origine de la scène, ses pièces posées autour de leur vraie place ; déplacée, le gizmo restait loin d'elle).
    // Le pivot de l'objet sélectionné (sans sélection : « Casse auto ») va au centre de ce qu'il dessine, posé sur le sol ; ses enfants
    // sont décalés d'autant : RIEN ne bouge à l'écran. Ctrl+Z défait.
    // Il MODIFIE la scène (ce n'est pas un outil pour regarder) : dans la fenêtre des outils, « Pivot au centre de l'objet (modifie
    // la scène) », catégorie Carte principale, plus dans l'onglet Voir (2026-11-17).
    public static class CentrerGizmo
    {
        [OutilRanch("Ranch/Carte/Gizmo au centre (sélection, sinon la casse auto)")]
        static void Centrer()
        {
            var cible = Selection.activeTransform;
            if (!cible)
            {
                var casse = GameObject.Find("Casse auto");
                cible = casse ? casse.transform : null;
            }
            if (!cible) { Debug.LogWarning("Gizmo au centre : rien de sélectionné et pas de « Casse auto » dans la scène ouverte."); return; }

            bool trouve = false;
            var boite = new Bounds();
            foreach (var r in cible.GetComponentsInChildren<Renderer>(true))
            {
                if (!trouve) { boite = r.bounds; trouve = true; }
                else boite.Encapsulate(r.bounds);
            }
            if (!trouve) { Debug.LogWarning($"Gizmo au centre : {cible.name} ne dessine rien, rien n'est touché."); return; }

            var centre = boite.center;
            centre.y = TerritoireClan.Sol(centre, boite.min.y);
            Undo.SetCurrentGroupName("Gizmo au centre");
            int groupe = Undo.GetCurrentGroup();
            // les enfants gardent leur place dans le monde
            var enfants = new List<(Transform t, Vector3 position, Quaternion rotation)>();
            foreach (Transform enfant in cible) enfants.Add((enfant, enfant.position, enfant.rotation));
            Undo.RecordObject(cible, "Gizmo au centre");
            cible.position = centre;
            foreach (var (t, position, rotation) in enfants)
            {
                Undo.RecordObject(t, "Gizmo au centre");
                t.SetPositionAndRotation(position, rotation);
            }
            Undo.CollapseUndoOperations(groupe);
            EditorSceneManager.MarkSceneDirty(cible.gameObject.scene);
            Selection.activeTransform = cible;
            Debug.Log($"Gizmo au centre : {cible.name} a son pivot au centre de ce qu'il dessine ({centre.x:0}, {centre.z:0}), rien n'a bougé à l'écran.");
        }
    }
}
