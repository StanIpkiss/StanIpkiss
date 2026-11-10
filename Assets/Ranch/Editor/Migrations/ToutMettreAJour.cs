using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Deux commandes à la place de la longue liste des migrations (chacune peut être relancée : ce qui est déjà fait est
    // laissé tel quel) :
    // - « Mettre à jour les prefabs et les scènes » : toutes les mises à jour des prefabs (poulaillers, pâturages,
    //   maison, ouvrier) et des scènes générées (jour et nuit, horaires, boucher, ouvrier, joueur), dans l'ordre ;
    // - « Mettre à jour la carte ouverte » : ce qui se pose dans la carte principale ouverte (poussière, repères des clans, départ de John,
    //   petite propriété et suite du tutoriel).
    // Une étape qui échoue est signalée et n'arrête pas les suivantes.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Mettre à jour les prefabs et les scènes", priority = 100)]
        public static void MettreToutAJour()
        {
            Etape("graines et mangeoires", AjouterGraines);
            Etape("remplissage de la mangeoire", AjouterRemplissageMangeoire);
            Etape("abreuvoirs des poules", AjouterAbreuvoirsPoules);
            Etape("abreuvoirs siphoïdes des poules", TransformerAbreuvoirsPoulesEnSiphon);
            Etape("détresse des bêtes", AjouterDetresseAuxBetes);
            Etape("ramassage des œufs", AjouterRamassageAuxPoulaillers);
            Etape("barrières des poulaillers", AjouterBarrieresPoulaillers);
            Etape("couvaison des poulaillers (œufs → poussins)", AjouterCouvaison);
            Etape("poulaillers à vendre à l'agence foncière", AjouterPoulaillersEnVente);
            Etape("prefabs Vache et Taureau (séparés du Bovin)", AjouterVacheEtTaureau);
            Etape("poule à vendre au marché aux bêtes", AjouterVentePoules);
            Etape("coffre à vendre au magasin de matériel", AjouterCoffreAchetable);
            Etape("coffres des poulaillers", AjouterCoffresPoulaillers);
            Etape("pancartes des poulaillers", AjouterPancartesPoulaillers);
            Etape("barrières des pâturages", AjouterBarrieresPaturages);
            Etape("coffres des pâturages", AjouterCoffresPaturages);
            Etape("pancartes des pâturages", AjouterPancartesPaturages);
            Etape("armoire de la maison", AjouterArmoireMaison);
            Etape("visage de l'ouvrier", AjouterVisageOuvrier);
            Etape("jour et nuit", AjouterJourNuitAuxScenes);
            Etape("horaires des commerçants", AjouterHorairesAuxScenes);
            Etape("boucher", AjouterBoucherAuxScenes);
            Etape("ouvrier à embaucher", AjouterOuvrier);
            Etape("composants en double du joueur", ReparerDoublonsJoueur);
            Etape("contours (bouchon de l'abreuvoir, PC)", ReparerContours);
            Etape("pancartes des chevaux à l'horizontale", MettrePancartesALHorizontale);
            Etape("prefabs des objets des séances du cheval", AjouterPrefabsSeancesCheval);
            Debug.Log("Ranch : mise à jour des prefabs et des scènes terminée (le détail de chaque étape est juste au-dessus).");
        }

        [MenuItem("Ranch/Mettre à jour la carte ouverte", priority = 101)]
        public static void MettreCarteOuverteAJour()
        {
            Etape("poussière du désert", AjouterPoussiereSceneOuverte);
            Etape("repères des clans", AjouterReperesClans);
            Etape("Ton terrain : départ de John, petite propriété et suite du tutoriel", PoserTonTerrainEtLaSuite);
        }

        // Tout ce que la carte principale a de plus après le tutoriel, dans l'ordre (chaque étape laisse en l'état ce qui est déjà posé) :
        // le repère de départ de John, la petite propriété (piquets, clôture, chemin), puis la suite du tutoriel avec les magasins de la ville,
        // et la petite maison livrée avec le terrain (cachée jusqu'à l'achat).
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
