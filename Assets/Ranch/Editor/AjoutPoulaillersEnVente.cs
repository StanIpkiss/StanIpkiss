using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les poulaillers vendus à l'agence foncière (petit, moyen, grand), installés ensuite depuis le PC : la Propriete d'une scène
    // reçoit les trois modèles (champ « Modeles Poulailler »), ce qui les ajoute au stock de l'agence (MenuTerrains) et au PC.
    // Utilisé par les générateurs (ConstructeurNiveau1). Les prix sont dans ReglagesRanch (prixPoulaillers).
    // (2026-11-17) L'ancienne commande AjouterPoulaillersEnVente (prefabs rendus déplaçables + 4 scènes générées enregistrées sans
    // copie) est retirée : plus aucun appelant ni outil ; elle est dans l'historique git.
    public static partial class ConstructeurScene
    {
        // Les modèles des poulaillers vendus chez Reed (2026-11-18) : remplis dans ReglagesRanch à chaque compilation s'ils manquent
        // (ReglagesRanch.RemplirModelesPoulailler ; le fichier des réglages n'est touché que s'il en manquait).
        [InitializeOnLoadMethod]
        static void ModelesPoulaillerDansReglages() => EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var reglages = AssetDatabase.LoadAssetAtPath<ReglagesRanch>(CheminReglages);
            if (!reglages) return;
            // (et le véhicule de John : ReglagesRanch.prefabVehiculeJoueur, 2026-11-18)
            reglages.RemplirModelesPoulailler();
            AssetDatabase.SaveAssetIfDirty(reglages);
        };

        // Les trois prefabs, du petit au grand (null s'il en manque).
        static Poulailler[] PrefabsPoulaillers()
        {
            var prefabs = new Poulailler[Poulaillers.Length];
            for (int i = 0; i < prefabs.Length; i++)
            {
                var prefab = TrouverPrefab(Poulaillers[i].nom);
                prefabs[i] = prefab ? prefab.GetComponent<Poulailler>() : null;
            }
            return prefabs;
        }

        // Donne les trois modèles à cette Propriete (s'ils n'y sont pas déjà).
        static bool LierModelesPoulailler(Propriete propriete)
        {
            var prefabs = PrefabsPoulaillers();
            if (System.Array.Exists(prefabs, p => !p)) return false;
            var objet = new SerializedObject(propriete);
            var champ = objet.FindProperty("modelesPoulailler");
            if (champ.arraySize == prefabs.Length && champ.GetArrayElementAtIndex(0).objectReferenceValue) return false;
            champ.arraySize = prefabs.Length;
            for (int i = 0; i < prefabs.Length; i++) champ.GetArrayElementAtIndex(i).objectReferenceValue = prefabs[i];
            objet.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }
    }
}
