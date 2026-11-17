using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (2026-11-12, Benjamin : « la carte ne s'ouvre plus à la porte, supprime ») — carte ouverte, Ctrl+Z :
    // « Ranch > Migrations > Agence des Fox : retirer l'accès par la porte (carte ouverte) » : sur « Accueil de l'agence », le collider
    // et VendeurMenu sont retirés (on ne peut plus l'utiliser) ; MenuAgenceFox reste (la carte dessinée, les réglages). La carte s'ouvre
    // maintenant par la secrétaire (Editor/Pnj/SecretaireFox.cs). Séparée du créateur de la secrétaire le 2026-11-17 (audit).
    public static partial class ConstructeurScene
    {
        [OutilRanch("Ranch/Migrations/Agence des Fox : retirer l'accès par la porte (carte ouverte)")]
        public static void RetirerAccesPorteAgence()
        {
            int retires = 0;
            foreach (var agence in Object.FindObjectsByType<MenuAgenceFox>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var porte = agence.gameObject;
                var vendeur = porte.GetComponent<VendeurMenu>();
                if (vendeur) { Undo.DestroyObjectImmediate(vendeur); retires++; }
                var collider = porte.GetComponent<Collider>();
                if (collider) { Undo.DestroyObjectImmediate(collider); retires++; }
            }
            if (retires > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log(retires > 0
                ? "Ranch : la porte de l'agence n'ouvre plus la carte (son collider et son vendeur sont retirés ; la carte dessinée reste). Enregistre la scène."
                : "Ranch : la porte de l'agence n'ouvrait déjà plus la carte, rien n'est touché.");
        }
    }
}
