using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // La poule en vente au marché aux bêtes (prix : sur le prefab de la poule). Chaque MenuMarche des scènes générées reçoit
    // le prefab de la poule et sa photo (champs « Modele Poule » et « Image Poule »). On peut la relancer : un menu qui a
    // déjà son modèle est laissé tel quel. Le générateur (ConstruireMarchandBetes) fait la même chose pour une scène neuve.
    public static partial class ConstructeurScene
    {
        public static void AjouterVentePoules()
        {
            var poule = TrouverPrefab("Poule");
            if (!poule || !poule.GetComponent<Poule>())
            {
                Debug.LogWarning("Ranch : le prefab Poule est introuvable (Prefabs/Animaux/Poule) : poule non mise en vente.");
                return;
            }
            ModifierScenesGenerees("poule en vente au marché aux bêtes", _ =>
            {
                var scene = new List<string>();
                foreach (var menu in Object.FindObjectsByType<MenuMarche>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    var objet = new SerializedObject(menu);
                    var modele = objet.FindProperty("modelePoule");
                    if (modele == null || modele.objectReferenceValue) continue;
                    modele.objectReferenceValue = poule.GetComponent<Poule>();
                    objet.FindProperty("imagePoule").objectReferenceValue = Photographier(poule, "Poule");
                    objet.ApplyModifiedPropertiesWithoutUndo();
                    scene.Add($"poule en vente dans {menu.name}");
                }
                return scene;
            });
        }
    }
}
