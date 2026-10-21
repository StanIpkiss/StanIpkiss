using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Menu « Ranch > Migrations > Sauvegarde dans le Bac à sable (scène ouverte) » (on peut la relancer : une scène qui a déjà
    // son composant Sauvegarde est laissée telle quelle) : ajoute à la scène BacASable ouverte le composant Sauvegarde,
    // câblé comme dans les autres scènes, avec « chargerAuLancement » décoché : la partie repart à neuf à chaque Play et seule
    // la partie choisie dans le menu de partie ([F10]) est relue. Sans ce composant, le menu ne peut ni sauvegarder ni charger.
    // Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Sauvegarde dans le Bac à sable (scène ouverte)")]
        public static void AjouterSauvegardeBacASable()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant cette migration.");
                return;
            }
            if (Object.FindAnyObjectByType<Sauvegarde>(FindObjectsInactive.Include))
            {
                Debug.Log("Ranch : cette scène a déjà un composant Sauvegarde, rien n'est touché.");
                return;
            }
            var camionnette = Object.FindAnyObjectByType<Camionnette>(FindObjectsInactive.Include);
            var grange = Object.FindAnyObjectByType<Grange>(FindObjectsInactive.Include);
            var prefabBovin = TrouverPrefab("Bovin");
            if (!camionnette || !grange || !prefabBovin || !Object.FindAnyObjectByType<Joueur>())
            {
                Debug.LogWarning("Ranch : ouvre la scène BacASable (il faut le joueur, la camionnette, la grange et le prefab Bovin) avant cette migration.");
                return;
            }
            var sauvegarde = ConstruireSauvegarde(ChargerOuCreerReglages(), ChargerOuCreerNourritures(), prefabBovin.GetComponent<Bovin>(), camionnette, grange);
            Regler(sauvegarde, "chargerAuLancement", p => p.boolValue = false);
            Undo.RegisterCreatedObjectUndo(sauvegarde.gameObject, "Sauvegarde dans le Bac à sable");
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Ranch : composant Sauvegarde ajouté à la scène (enregistre-la). [F10] en jeu : sauvegarder et charger.", sauvegarde);
        }
    }
}
