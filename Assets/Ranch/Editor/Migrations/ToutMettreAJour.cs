using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Mettre à jour la carte ouverte » : ce qui se pose dans la carte principale ouverte, dans l'ordre (chaque étape peut être relancée :
    // ce qui est déjà fait est laissé tel quel). Une étape qui échoue est signalée et n'arrête pas les suivantes.
    // Les anciennes étapes (prefabs et scènes, poussière, repères des clans…), jouées partout, sont rangées dans
    // Sauvegardes/Migrations-rangees/ depuis le 2026-11-12 (fenêtre « Ranch > Outils > Ranger les migrations jouées » pour en remettre une).
    public static partial class ConstructeurScene
    {
        [OutilRanch("Ranch/Mettre à jour la carte ouverte", priority = 101)]
        public static void MettreCarteOuverteAJour()
        {
            Etape("territoires des clans", AjouterTerritoiresClans);
            Etape("agence des Fox : terrains à vendre", AjouterAgenceFoxTerrains);
            Etape("repères des lieux", AjouterReperesLieux);
            Etape("Ton terrain : départ de John, petite propriété et suite du tutoriel", PoserTonTerrainEtLaSuite);
        }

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

        static void Etape(string nom, System.Action action)
        {
            try { action(); }
            catch (System.Exception erreur) { Debug.LogError($"Ranch : la mise à jour « {nom} » a échoué : {erreur.Message}"); }
        }
    }
}
