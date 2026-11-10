using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le relief de la carte (Migrations/ReliefSud, ReliefDesert, TunnelOuest, ValleeOuest) : aucun réglage, l'ordre des étapes est géré ici.
    public class FenetreReliefSud : EditorWindow
    {
        string bilan = "";

        [MenuItem("Ranch/Migrations/Carte : relief du sud (essai, carte ouverte)")]
        static void Ouvrir() => GetWindow<FenetreReliefSud>("Relief de la carte");

        void OnGUI()
        {
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("Refaire les montagnes")) bilan = ConstructeurScene.RefaireGorgeEtMontagnes();
                if (GUILayout.Button("Tout refaire")) bilan = ConstructeurScene.ToutRefaireLaCarte();
                if (GUILayout.Button("Tout retirer")) bilan = ConstructeurScene.ToutRetirerDeLaCarte();
            }
            if (!string.IsNullOrEmpty(bilan)) EditorGUILayout.HelpBox(bilan, MessageType.Info);
        }
    }
}
