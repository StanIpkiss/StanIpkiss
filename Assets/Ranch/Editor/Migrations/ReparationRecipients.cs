using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Réparation : rebranche, s'ils sont vides, les liens précis vers le seau et la bonbonne de départ du joueur
    // (ceux tenus sous sa caméra). Rien d'autre n'est touché, un lien déjà rempli n'est jamais changé.
    public static partial class ConstructeurScene
    {
        // (composant, champ, la bonbonne plutôt que le seau)
        static readonly (System.Type type, string champ, bool bonbonne)[] LiensRecipients =
        {
            (typeof(Mains), "seauDeDepart", false),
            (typeof(InventaireJoueur), "modeleSeau", false),
            (typeof(InventaireJoueur), "modeleBonbonne", true),
            (typeof(Tutoriel), "seau", false),
        };

        [MenuItem("Ranch/Migrations/Réparer les liens du seau et de la bonbonne")]
        public static void ReparerLiensRecipients() =>
            ModifierScenesGenerees("liens du seau et de la bonbonne", _ =>
            {
                var faits = new List<string>();
                var joueur = Object.FindAnyObjectByType<Joueur>(FindObjectsInactive.Include);
                if (!joueur) return faits;
                var seaux = joueur.GetComponentsInChildren<Seau>(true);
                var bonbonnes = joueur.GetComponentsInChildren<Bonbonne>(true);
                if (seaux.Length > 1 || bonbonnes.Length > 1)
                    Debug.LogWarning($"Ranch : {seaux.Length} seaux et {bonbonnes.Length} bonbonnes sous le joueur, le premier de chaque est pris.", joueur);
                var seau = seaux.Length > 0 ? seaux[0] : null;
                var bonbonne = bonbonnes.Length > 0 ? bonbonnes[0] : null;

                foreach (var (type, champ, estBonbonne) in LiensRecipients)
                {
                    Object valeur = estBonbonne ? bonbonne : seau;
                    if (!valeur) continue;
                    foreach (var objet in Object.FindObjectsByType(type, FindObjectsInactive.Include, FindObjectsSortMode.None))
                    {
                        var so = new SerializedObject(objet);
                        var p = so.FindProperty(champ);
                        if (p == null || p.objectReferenceValue) continue;
                        p.objectReferenceValue = valeur;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        faits.Add($"{type.Name}.{champ}");
                    }
                }
                return faits;
            });
    }
}
