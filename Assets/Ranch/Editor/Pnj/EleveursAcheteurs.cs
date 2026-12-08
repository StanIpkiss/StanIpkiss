using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // LES ÉLEVEURS DES RANCHS CLIENTS (2026-12-07, Benjamin : les autres ranchs achètent des bêtes, « un éleveur à l'enclos » ;
    // Docs/CommandesBetes.md) : un vrai personnage par ranch (fiche au hasard, corps, dialogue de base : « Voir les bêtes » ouvre le menu de
    // vente, MenuBoucher, par l'action « Ouvrir sa boutique »), comme l'employée du comté : Prefabs/NPC/PnjEleveurFleuve, …Reed. Jamais les
    // Hill (Benjamin, 2026-12-07 : « ils ne m'achètent jamais les bêtes, ce sont mes rivaux »).
    // Créés SEULEMENT s'ils manquent (à la compilation), jamais retouchés ensuite ; puis ReglagesRanch.clientsBetes[…].eleveur les reçoit
    // (s'il est vide). Leur apparence se retouche dans le créateur de personnages. Posés en jeu à côté de l'enclos de livraison
    // (CommandesBetes), aucune scène touchée.
    public static partial class ConstructeurScene
    {
        static readonly (string prefab, string nomPrefab, string fiche, string nom, string graphe, string titre)[] Eleveurs =
        {
            ("Assets/Ranch/Prefabs/NPC/PnjEleveurFleuve.prefab", "PnjEleveurFleuve", "Assets/Ranch/CreatorPersonnages/EleveurFleuve.asset",
             "Lou Brennan", "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/EleveurFleuve.asset", "EleveurFleuve"),
            ("Assets/Ranch/Prefabs/NPC/PnjEleveurReed.prefab", "PnjEleveurReed", "Assets/Ranch/CreatorPersonnages/EleveurReed.asset",
             "Ellis Reed", "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/EleveurReed.asset", "EleveurReed"),
            // (2026-12-07, Benjamin : le parc d'engraissement « pareil » : il n'avait personne pour acheter) son gérant, à son enclos
            ("Assets/Ranch/Prefabs/NPC/PnjParcEngraissement.prefab", "PnjParcEngraissement", "Assets/Ranch/CreatorPersonnages/ParcEngraissement.asset",
             "Dale Whitaker", "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/ParcEngraissement.asset", "ParcEngraissement"),
        };

        [InitializeOnLoadMethod]
        static void EleveursSiAbsents() => EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            bool cree = false;
            foreach (var e in Eleveurs)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(e.prefab)) continue;
                var fiche = FicheDeMarchand(e.fiche, e.nom, e.graphe, e.titre, new[]
                {
                    ("Bonjour. Vous venez pour notre commande de bêtes ?", new[] { "Voir les bêtes", "Pas maintenant." }),
                    ("Re-bonjour @NomJoueur. Vous amenez les bêtes ?", new[] { "Voir les bêtes", "Pas maintenant." }),
                });
                if (PrefabEleveur(e.prefab, e.nomPrefab, fiche, e.nom)) cree = true;
            }
            // leurs répliques dans le projet de dialogues (créés avant que l'écriture d'un nouveau dialogue le recompile : il les ignorait)
            var projet = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(PreparerDialogues.CheminProjet);
            if (projet)
                foreach (var e in Eleveurs)
                    if (System.Array.IndexOf(projet.NodeNames, e.titre) < 0 && System.IO.File.Exists($"{PreparerDialogues.Dossier}/{e.titre}.yarn"))
                    {
                        Debug.Log($"Éleveurs : « {e.titre} » manquait au projet de dialogues : projet recompilé.");
                        AssetDatabase.ImportAsset(PreparerDialogues.CheminProjet, ImportAssetOptions.ForceUpdate);
                        break;
                    }
            var reglages = AssetDatabase.LoadAssetAtPath<ReglagesRanch>(CheminReglages);
            if (!reglages) return;
            bool manque = false;
            if (reglages.clientsBetes != null)
                foreach (var c in reglages.clientsBetes)
                    foreach (var (client, _) in ReglagesRanch.PrefabsEleveurs)
                        if (c != null && c.nom == client && !c.eleveur) manque = true;
            if (cree || manque)
            {
                reglages.RemplirModelesPoulailler();
                AssetDatabase.SaveAssetIfDirty(reglages);
            }
        };

        // Le prefab d'un éleveur : une copie d'un marchand (son corps, sa façon de parler), sans boutique ni horaires (il attend à l'enclos
        // tant qu'il y a une commande), avec EleveurAcheteur ; son apparence = sa fiche.
        static GameObject PrefabEleveur(string chemin, string nomPrefab, ProfilPnj fiche, string quoi)
        {
            string modele = null;
            foreach (var nom in new[] { "PnjMarchandQuincaillerie", "PnjMarchandMateriel", "PnjSellier", "PnjMarchandAlimentation" })
            {
                string c = $"Assets/Ranch/Prefabs/NPC/{nom}.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(c)) { modele = c; break; }
            }
            if (modele == null) { Debug.LogError($"Éleveur {quoi} : aucun marchand dans Prefabs/NPC pour servir de modèle."); return null; }
            if (!AssetDatabase.CopyAsset(modele, chemin)) { Debug.LogError($"Éleveur {quoi} : copie du prefab impossible."); return null; }
            var contenu = PrefabUtility.LoadPrefabContents(chemin);
            try
            {
                contenu.name = nomPrefab;
                foreach (var menu in contenu.GetComponentsInChildren<MenuPnj>(true)) Object.DestroyImmediate(menu);
                foreach (var vendeur in contenu.GetComponentsInChildren<VendeurMenu>(true)) Object.DestroyImmediate(vendeur);
                foreach (var horaires in contenu.GetComponentsInChildren<HorairesOuverture>(true)) Object.DestroyImmediate(horaires);
                var acheteur = contenu.AddComponent<EleveurAcheteur>();
                Lier(acheteur, "reglages", AssetDatabase.LoadAssetAtPath<ReglagesRanch>(CheminReglages));
                var apparence = contenu.GetComponentInChildren<ApparencePnj>(true);
                if (apparence && fiche)
                {
                    var soa = new SerializedObject(apparence);
                    soa.FindProperty("profil").objectReferenceValue = fiche;
                    soa.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SaveAsPrefabAsset(contenu, chemin);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contenu);
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (fiche && !fiche.porteur)
            {
                fiche.porteur = prefab;
                EditorUtility.SetDirty(fiche);
                AssetDatabase.SaveAssetIfDirty(fiche);
            }
            Debug.Log($"Éleveur {quoi} : prefab créé : {chemin} (copie de {modele} ; fiche « {(fiche ? fiche.nom : "-")} »).");
            return prefab;
        }
    }
}
