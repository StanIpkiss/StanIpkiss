using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Réparation : dans le prefab Joueur, le seau (et la bonbonne) gardaient des réglages visant d'anciens
    // identifiants du prefab Seau (recréé depuis) : Unity les ignorait, le seau se retrouvait sur la tête dans
    // la vue Scene. Les réglages orphelins sont retirés, le seau remis à sa place en main et relié au corps
    // du joueur. En jeu, le récipient se place de toute façon tout seul (Recipient.positionEnMain).
    // Ajoute aussi la bonbonne rangée si elle manque (prefab fait à partir d'un joueur qui n'en avait pas) :
    // relancer ensuite « Réparer les liens du seau et de la bonbonne » pour que l'inventaire la retrouve.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Réparer le seau du joueur")]
        public static void ReparerSeauJoueur()
        {
            var prefab = TrouverPrefab(PrefabJoueur);
            if (!prefab)
            {
                Debug.LogWarning("Ranch : pas de prefab Joueur dans Assets/Ranch/Prefabs, rien à réparer.");
                return;
            }
            var faits = new List<string>();
            ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
            {
                var corps = contenu.GetComponent<CharacterController>();
                // La bonbonne rangée (modèle des bonbonnes achetées) manquait : elle est ajoutée sous la caméra.
                var camera = contenu.GetComponentInChildren<Camera>(true);
                var modeleBonbonne = TrouverPrefab("Bonbonne");
                if (camera && modeleBonbonne && !contenu.GetComponentInChildren<Bonbonne>(true))
                {
                    var bonbonne = (GameObject)PrefabUtility.InstantiatePrefab(modeleBonbonne, camera.transform);
                    bonbonne.name = "Bonbonne";
                    Regler(bonbonne.GetComponent<Bonbonne>(), "rangeAuDepart", p => p.boolValue = true);
                    faits.Add("bonbonne ajoutée");
                }
                foreach (var recipient in contenu.GetComponentsInChildren<Recipient>(true))
                {
                    if (PrefabUtility.IsOutermostPrefabInstanceRoot(recipient.gameObject))
                        PrefabUtility.RemoveUnusedOverrides(new[] { recipient.gameObject }, InteractionMode.AutomatedAction);
                    var position = new SerializedObject(recipient).FindProperty("positionEnMain").vector3Value;
                    recipient.transform.SetLocalPositionAndRotation(position, Quaternion.identity);
                    if (corps) Lier(recipient, "porteur", corps);
                    faits.Add(recipient.name);
                }
                return faits.Count > 0;
            });
            AssetDatabase.SaveAssets();
            Debug.Log(faits.Count > 0 ? $"Ranch : remis en main dans le prefab Joueur : {string.Join(", ", faits)}."
                : "Ranch : aucun seau ni bonbonne dans le prefab Joueur.");
        }
    }
}
