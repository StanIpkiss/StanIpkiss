using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Ranch > Essais > Achats libres (terrain acheté, 5 000 €) » (2026-11-11, Benjamin : « comment simuler un achat sans avoir de
    // terrain ? »). En Play : chaque pancarte « À VENDRE » du terrain du joueur est achetée sans payer (comme [F9]), le joueur reçoit
    // 5 000 €, et les restrictions du tutoriel (« Pas maintenant ») sont levées jusqu'à la fin de ce Play. Rien n'est touché hors Play.
    public static class EssaiAchats
    {
        const int Argent = 5000;

        [OutilRanch("Ranch/Essais/Achats libres (terrain acheté, 5 000 €)")]
        static void Lancer()
        {
            if (!EditorApplication.isPlaying) { Debug.LogError("Achats libres : lancer le Play d'abord."); return; }
            int terrains = 0;
            foreach (var panneau in Object.FindObjectsByType<PanneauTerrain>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (panneau && !panneau.Achete) { panneau.AcheterGratuitement(); terrains++; }
            Ranch.Argent.Ajouter(Argent);
            EtapeAchat.AchatsLibres = true;
            Debug.Log($"Achats libres : {terrains} terrain(s) acheté(s) sans payer, +{Argent} €, restrictions du tutoriel levées jusqu'à la fin du Play.");
        }
    }
}
