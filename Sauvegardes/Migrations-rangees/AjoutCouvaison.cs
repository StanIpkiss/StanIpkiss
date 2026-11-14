using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer : un poulailler qui a déjà le modèle de poule est laissé tel quel) : donne à chaque
    // prefab de poulailler le prefab de la poule (champ « Modele Poule »), pour que les œufs laissés à couver éclosent en
    // poussins. Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        public static void AjouterCouvaison()
        {
            var poule = TrouverPrefab("Poule");
            if (!poule || !poule.GetComponent<Poule>())
            {
                Debug.LogWarning("Ranch : le prefab Poule est introuvable (Prefabs/Animaux/Poule) : couvaison non ajoutée.");
                return;
            }
            var faits = new List<string>();
            foreach (var (nom, _, _) in Poulaillers)
            {
                var prefab = TrouverPrefab(nom);
                if (!prefab) continue;
                ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
                {
                    var poulailler = contenu.GetComponent<Poulailler>();
                    if (!poulailler) return false;
                    var objet = new SerializedObject(poulailler);
                    var champ = objet.FindProperty("modelePoule");
                    if (champ == null || champ.objectReferenceValue) return false;
                    champ.objectReferenceValue = poule.GetComponent<Poule>();
                    objet.ApplyModifiedPropertiesWithoutUndo();
                    faits.Add(nom);
                    return true;
                });
            }
            AssetDatabase.SaveAssets();
            Debug.Log(faits.Count == 0
                ? "Ranch : les poulaillers ont déjà leur modèle de poule, rien n'est touché."
                : $"Ranch : couvaison ajoutée à {string.Join(", ", faits)}.");
        }
    }
}
