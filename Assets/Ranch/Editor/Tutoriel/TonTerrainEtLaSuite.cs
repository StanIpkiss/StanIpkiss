using UnityEngine;

namespace Ranch.Editeur
{
    // Le chantier du tutoriel posé sur la carte principale, appelé par « Construire la carte principale » (ConstructeurCartePrincipale) et par
    // « Mettre à jour la carte ouverte » (Migrations/ToutMettreAJour.cs). Sorti de Migrations/ le 2026-11-17 (audit : un générateur ne doit
    // pas dépendre d'un fichier qu'on peut ranger) ; même nom, même signature.
    public static partial class ConstructeurScene
    {
        // Tout ce que la carte principale a de plus après le tutoriel, dans l'ordre (chaque étape laisse en l'état ce qui est déjà posé) :
        // le repère de départ de John, la petite propriété (piquets, clôture, chemin), puis la suite du tutoriel avec les magasins de la ville,
        // et la petite maison livrée avec le terrain (cachée jusqu'à l'achat). Code dans Editor/Tutoriel/.
        // Appelée aussi par « Construire la carte principale » : reconstruire la carte ne fait plus perdre ce chantier.
        public static void PoserTonTerrainEtLaSuite()
        {
            AjouterDepartApresTutoriel();
            CompleterTonTerrain();
            PoserSuiteTutoriel();
            PoserMaisonDuTerrain();
        }

        // Une étape d'une suite : une erreur est signalée et n'arrête pas les étapes suivantes.
        static void Etape(string nom, System.Action action)
        {
            try { action(); }
            catch (System.Exception erreur) { Debug.LogError($"Ranch : la mise à jour « {nom} » a échoué : {erreur.Message}"); }
        }
    }
}
