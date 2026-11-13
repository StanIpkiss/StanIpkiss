using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les poulaillers vendus à l'agence foncière (petit, moyen, grand), installés ensuite depuis le PC :
    // - chaque prefab de poulailler devient « déplaçable » (emprise au sol, photo, description) s'il ne l'était pas ;
    // - la Propriete de chaque scène reçoit les trois modèles (champ « Modeles Poulailler »), ce qui les ajoute au stock de
    //   l'agence (MenuTerrains) et au PC.
    // On peut la relancer : ce qui est déjà fait est laissé tel quel. Les prix sont dans ReglagesRanch (prixPoulaillers).
    public static partial class ConstructeurScene
    {
        static readonly string[] DescriptionsPoulaillers =
        {
            "Un petit poulailler : 2 poules, 2 nids, sa mangeoire, son abreuvoir et son coffre.",
            "Un poulailler moyen : 4 poules, 4 nids, sa mangeoire, son abreuvoir et son coffre.",
            "Un grand poulailler : 6 poules, 6 nids, sa mangeoire, son abreuvoir et son coffre.",
        };

        static readonly string[] NomsDeplacablesPoulaillers = { "le petit poulailler", "le poulailler moyen", "le grand poulailler" };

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

        public static void AjouterPoulaillersEnVente()
        {
            var faits = new List<string>();
            for (int i = 0; i < Poulaillers.Length; i++)
            {
                var prefab = TrouverPrefab(Poulaillers[i].nom);
                if (!prefab || prefab.GetComponent<Deplacable>()) continue;
                // Une copie dans la scène (pour la photographier), enregistrée sur le prefab, puis retirée.
                var copie = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                try
                {
                    RendreDeplacable(copie, NomsDeplacablesPoulaillers[i], DescriptionsPoulaillers[i]);
                    PrefabUtility.ApplyPrefabInstance(copie, InteractionMode.AutomatedAction);
                    faits.Add($"{Poulaillers[i].nom} déplaçable");
                }
                finally
                {
                    Object.DestroyImmediate(copie);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log(faits.Count == 0 ? "Ranch : les prefabs de poulailler sont déjà déplaçables." : $"Ranch : {string.Join(", ", faits)}.");
            ModifierScenesGenerees("poulaillers à l'agence foncière", _ =>
            {
                var scene = new List<string>();
                var propriete = Object.FindAnyObjectByType<Propriete>(FindObjectsInactive.Include);
                if (propriete && LierModelesPoulailler(propriete)) scene.Add("modèles de poulailler dans la Propriete");
                return scene;
            });
        }
    }
}
