using System.Linq;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Pendant le mode Play, les raccourcis Ctrl+touche de l'éditeur sont coupés : on s'accroupit avec Ctrl en se déplaçant avec ZQSD, ce qui
    // faisait Ctrl+Z (Annuler : vidait le contrôleur d'animation du joueur), Ctrl+S (« You must exit play mode to save the scene! »),
    // Ctrl+Q (Quitter Unity), Ctrl+D (Dupliquer l'objet sélectionné). Constaté chez Benjamin le 2026-10-26.
    // À l'entrée en Play, l'éditeur passe sur le profil de raccourcis « Ranch - en jeu » (les raccourcis avec Ctrl y sont vides, sauf Ctrl+P et
    // Ctrl+Maj+P : arrêter / mettre en pause) ; à la sortie, le profil d'avant revient. Rien ne change dans le jeu compilé.
    [InitializeOnLoad]
    public static class RaccourcisEnJeu
    {
        public const string Profil = "Ranch - en jeu";
        const string ClePrecedent = "Ranch.RaccourcisEnJeu.ProfilPrecedent";

        static RaccourcisEnJeu()
        {
            if (Application.isBatchMode) return;
            EditorApplication.playModeStateChanged += etat =>
            {
                if (etat == PlayModeStateChange.EnteredPlayMode) Activer();
                else if (etat == PlayModeStateChange.EnteredEditMode) Restaurer();
            };
            // Unity fermé en plein jeu : le profil « en jeu » serait resté actif.
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode) Restaurer();
                else Activer();
            };
        }

        public static void Activer()
        {
            var raccourcis = ShortcutManager.instance;
            if (raccourcis.activeProfileId == Profil) return;
            EditorPrefs.SetString(ClePrecedent, raccourcis.activeProfileId);
            if (!raccourcis.GetAvailableProfileIds().Contains(Profil)) raccourcis.CreateProfile(Profil);
            raccourcis.activeProfileId = Profil;
            int coupes = 0;
            foreach (var id in raccourcis.GetAvailableShortcutIds().ToList())
            {
                var liaison = raccourcis.GetShortcutBinding(id);
                bool ctrl = liaison.keyCombinationSequence.Any(k =>
                    (k.modifiers & (ShortcutModifiers.Action | ShortcutModifiers.Control)) != 0 && k.keyCode != KeyCode.P);
                if (!ctrl) continue;
                try
                {
                    raccourcis.RebindShortcut(id, ShortcutBinding.empty);
                    coupes++;
                }
                catch (System.Exception) { }   // quelques raccourcis internes ne se modifient pas
            }
            Debug.Log($"Ranch : mode Play : {coupes} raccourcis Ctrl de l'éditeur coupés (Ctrl+Z, Ctrl+S, Ctrl+Q, Ctrl+D… ne gênent plus l'accroupi). Ctrl+P marche toujours.");
        }

        public static void Restaurer()
        {
            var raccourcis = ShortcutManager.instance;
            if (raccourcis.activeProfileId != Profil) return;
            string avant = EditorPrefs.GetString(ClePrecedent, "Default");
            if (!raccourcis.GetAvailableProfileIds().Contains(avant)) avant = "Default";
            raccourcis.activeProfileId = avant;
        }
    }
}
