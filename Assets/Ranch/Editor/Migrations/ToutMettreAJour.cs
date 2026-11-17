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
        // Etape et PoserTonTerrainEtLaSuite (aussi appelées par « Construire la carte principale ») sont dans
        // Editor/Tutoriel/TonTerrainEtLaSuite.cs depuis le 2026-11-17 : un générateur ne dépend pas de Migrations/.
    }
}
