using System.Linq;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Pendant le mode Play, les raccourcis Ctrl+touche de l'éditeur sont coupés : on s'accroupit avec Ctrl en se déplaçant avec ZQSD, ce qui
    // faisait Ctrl+Z (Annuler : vidait le contrôleur d'animation du joueur), Ctrl+S (« You must exit play mode to save the scene! »),
    // Ctrl+Q (Quitter Unity), Ctrl+D (Dupliquer l'objet sélectionné). Constaté chez Benjamin le 2026-10-26.
    // À l'entrée en Play, l'éditeur passe sur le profil de raccourcis « Ranch - en jeu » : les raccourcis du profil de Benjamin, sauf ceux avec Ctrl
    // (vides, sauf Ctrl+P et Ctrl+Maj+P : arrêter / mettre en pause) ; à la sortie, le profil d'avant revient. Rien ne change dans le jeu compilé.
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
            // Les raccourcis du profil de Benjamin, relevés avant de changer : le profil « en jeu » les reprend tous, sauf ceux avec Ctrl (un profil
            // neuf part des raccourcis d'origine d'Unity : ses raccourcis personnels sans Ctrl disparaissaient pendant le Play).
            var ids = raccourcis.GetAvailableShortcutIds().ToList();
            var siens = ids.ToDictionary(id => id, id => raccourcis.GetShortcutBinding(id));
            if (!raccourcis.GetAvailableProfileIds().Contains(Profil)) raccourcis.CreateProfile(Profil);
            raccourcis.activeProfileId = Profil;
            int coupes = 0;
            foreach (var id in ids)
            {
                var sienne = siens[id];
                bool ctrl = sienne.keyCombinationSequence.Any(k =>
                    (k.modifiers & (ShortcutModifiers.Action | ShortcutModifiers.Control)) != 0 && k.keyCode != KeyCode.P);
                var voulue = ctrl ? ShortcutBinding.empty : sienne;
                if (raccourcis.GetShortcutBinding(id).Equals(voulue)) continue;
                try
                {
                    raccourcis.RebindShortcut(id, voulue);
                    if (ctrl) coupes++;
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
