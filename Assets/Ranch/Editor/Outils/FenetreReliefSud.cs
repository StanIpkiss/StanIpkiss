using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le relief de la carte (Carte/ReliefSud, ReliefDesert, TunnelOuest, ValleeOuest) : aucun réglage, l'ordre des étapes est géré ici.
    // Chaque bouton demande confirmation (2026-11-17, audit) ; la copie du relief et de la scène est faite par la passe elle-même (CopieAvantPasse).
    public class FenetreReliefSud : EditorWindow
    {
        string bilan = "";

        // Ce qui est dit pour chaque bouton : ce qui est gardé, ce qui ne l'est pas, où est la copie.
        const string Garde =
            "\n\nAvant tout : copie du relief (Genere/Carte/Relief.asset : hauteurs, sol peint, herbe) et de la scène telle qu'elle est enregistrée, " +
            "dans Sauvegardes/Avant-passe-relief_<date>/. Si la copie échoue, rien n'est fait." +
            "\n\nTes sculptures du relief sont remises après la passe. La peinture du sol faite à la main dans les zones refaites ne l'est pas : " +
            "elle reste dans la copie.";

        [OutilRanch("Ranch/Carte/Relief, désert et montagnes (fenêtre)")]
        static void Ouvrir() => GetWindow<FenetreReliefSud>("Relief de la carte");

        static bool Confirmer(string titre, string texte) =>
            Application.isBatchMode || EditorUtility.DisplayDialog(titre, texte + Garde, "Faire", "Annuler");

        void OnGUI()
        {
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("Refaire les montagnes") && Confirmer("Refaire les montagnes ?",
                        "Retire puis refait la gorge, la vallée de l'ouest et toutes les montagnes, puis le décor (nature, arbres, pierres, herbe). " +
                        "Ton herbe peinte à la main est remise."))
                    bilan = ConstructeurScene.RefaireGorgeEtMontagnes();
                if (GUILayout.Button("Tout refaire") && Confirmer("Tout refaire ?",
                        "Retire puis refait le relief du sud, le désert agrandi, la gorge, la vallée de l'ouest et les montagnes, puis le décor " +
                        "(nature, arbres, pierres, herbe). Ton herbe peinte à la main est remise."))
                    bilan = ConstructeurScene.ToutRefaireLaCarte();
                if (GUILayout.Button("Tout retirer") && Confirmer("Tout retirer ?",
                        "Revient à la carte d'origine : plus de relief du sud, de désert agrandi, de gorge, de vallée de l'ouest ni de montagnes " +
                        "refaites. Le décor posé par ces passes est retiré ou caché. Ton herbe peinte à la main dans ces zones n'est pas " +
                        "remise (elle reste dans la copie)."))
                    bilan = ConstructeurScene.ToutRetirerDeLaCarte();
            }
            if (!string.IsNullOrEmpty(bilan)) EditorGUILayout.HelpBox(bilan, MessageType.Info);
        }
    }
}
