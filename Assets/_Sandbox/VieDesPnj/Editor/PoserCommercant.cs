using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Étape 1 des PNJ (Docs/Pnj.md) : UN commerçant dans Beckwood (choix de Benjamin du 2026-11-09 : dans sa carte principale, un seul,
    // au GENERAL STORE). « Ranch > PNJ > Poser le commerçant du General Store (carte principale) » :
    //  - seulement sur la scène CartePrincipale ouverte ; copie du fichier de la scène avant (Sauvegardes/CartePrincipale-avant-commercant.unity) ;
    //  - ajoute « PNJ de Beckwood » (racine) avec le prefab PnjModulaire, posé à sa place derrière le comptoir, avec sa RoutineCommercant ;
    //  - toujours le même homme (graine fixe) ; rien d'autre n'est touché ; relançable (déjà posé : rien) ; la scène est marquée modifiée,
    //    Benjamin l'enregistre.
    // Il faut que les commerces aient leur pièce (« Ranch > Migrations > Commerces : porte et pièce au rez-de-chaussée »).
    // (2026-11-17) Il ne disparaît plus : ensuite, « Commerçant et promeneur : en faire des habitants » lui donne un cerveau, son travail
    // au comptoir et une vraie maison (CommercantPromeneurHabitants.cs) ; sans cerveau, il reste dans sa boutique.
    public static class PoserCommercant
    {
        const string Boutique = "GENERAL STORE";
        const string CheminPrefab = "Assets/_Sandbox/VieDesPnj/Prefabs/PnjModulaire.prefab";
        const string Sauvegarde = "Sauvegardes/CartePrincipale-avant-commercant.unity";
        const int Graine = 1907;

        [OutilRanch("Ranch/PNJ/Poser le commerçant du General Store (carte principale)")]
        public static void Poser()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("PNJ : sortir du mode Play d'abord."); return; }
            if (scene.name != "CartePrincipale") { Debug.LogError("PNJ : ouvrir la scène CartePrincipale d'abord."); return; }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefab);
            if (!prefab) { Debug.LogError($"PNJ : {CheminPrefab} introuvable (« Ranch > PNJ > Préparer l'essai des apparences »)."); return; }

            Transform boutique = null;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name == Boutique && t.Find("PieceRdc/PlaceCommercant")) { boutique = t; break; }
            if (!boutique)
            {
                Debug.LogError($"PNJ : « {Boutique} » sans pièce aménagée dans la scène : lancer d'abord « Ranch > Migrations > Commerces : porte et pièce au rez-de-chaussée ».");
                return;
            }

            var racine = GameObject.Find("PNJ de Beckwood");
            string nom = $"Commerçant {Boutique}";
            if (racine && racine.transform.Find(nom))
            {
                // déjà posé : on le complète (sa fiche, le dialogue, le collider pour être visé), rien d'autre ne bouge
                Completer(racine.transform.Find(nom).gameObject);
                EditorSceneManager.MarkSceneDirty(scene);
                return;
            }

            if (!string.IsNullOrEmpty(scene.path) && File.Exists(scene.path) && !File.Exists(Sauvegarde))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Sauvegarde));
                File.Copy(scene.path, Sauvegarde);
            }
            if (!racine)
            {
                racine = new GameObject("PNJ de Beckwood");
                Undo.RegisterCreatedObjectUndo(racine, "PNJ de Beckwood");
            }

            var place = boutique.Find("PieceRdc/PlaceCommercant");
            var pnj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            Undo.RegisterCreatedObjectUndo(pnj, nom);
            pnj.name = nom;
            pnj.transform.SetParent(racine.transform, false);
            pnj.transform.SetPositionAndRotation(place.position, place.rotation);

            var apparence = pnj.GetComponent<ApparencePnj>();
            if (apparence)
            {
                var so = new SerializedObject(apparence);
                so.FindProperty("graine").intValue = Graine;   // toujours le même homme
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            var routine = pnj.AddComponent<RoutineCommercant>();
            var sr = new SerializedObject(routine);
            sr.FindProperty("commerce").objectReferenceValue = boutique;
            sr.ApplyModifiedPropertiesWithoutUndo();
            Completer(pnj);

            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = pnj;
            Debug.Log($"PNJ : « {nom} » posé derrière le comptoir (graine {Graine}). Copie de la scène d'avant : {Sauvegarde}. Enregistrer la scène (Ctrl+S), "
                      + "puis « Commerçant et promeneur : en faire des habitants » (son cerveau, son travail, sa maison).");
        }

        // Le personnage choisi par Benjamin (sa fiche « Commercant1 », 2026-11-09), le dialogue, et une capsule pour être visé (sur le
        // modèle).
        const string NomFiche = "Commercant1";

        static void Completer(GameObject pnj)
        {
            var faits = new System.Collections.Generic.List<string>();
            var apparence = pnj.GetComponent<ApparencePnj>();
            ProfilPnj fiche = null;
            foreach (var guid in AssetDatabase.FindAssets("t:ProfilPnj", new[] { ProfilPnj.Dossier }))
            {
                var f = AssetDatabase.LoadAssetAtPath<ProfilPnj>(AssetDatabase.GUIDToAssetPath(guid));
                if (f && f.nom == NomFiche) { fiche = f; break; }
            }
            if (apparence && fiche)
            {
                Undo.RecordObject(apparence, "Fiche du commerçant");
                var so = new SerializedObject(apparence);
                so.FindProperty("profil").objectReferenceValue = fiche;
                so.ApplyModifiedProperties();
                faits.Add($"fiche « {fiche.nom} »");
            }
            else if (!fiche) Debug.LogWarning($"PNJ : pas de fiche nommée « {NomFiche} » dans {ProfilPnj.Dossier} : il garde son apparence au hasard.");

            // le dialogue Yarn (avec mémoire) remplace l'ancien dialogue écrit en dur
            var ancien = pnj.GetComponent<DialogueCommercant>();
            if (ancien) { Undo.DestroyObjectImmediate(ancien); faits.Add("ancien dialogue retiré"); }
            var dialogue = pnj.GetComponent<DialoguePnj>();
            if (!dialogue) { dialogue = Undo.AddComponent<DialoguePnj>(pnj); faits.Add("dialogue Yarn"); }
            var projetYarn = PreparerDialogues.Preparer();
            var sd = new SerializedObject(dialogue);
            if (projetYarn && !sd.FindProperty("projet").objectReferenceValue)
            {
                sd.FindProperty("projet").objectReferenceValue = projetYarn;
                sd.FindProperty("noeud").stringValue = "Commercant";
                sd.ApplyModifiedProperties();
                faits.Add("projet de dialogues relié (nœud « Commercant »)");
            }

            // la cabine d'essayage a besoin du personnage modulable (rangé dans le catalogue, une fois)
            var catalogue = AssetDatabase.LoadAssetAtPath<CataloguePiecesPnj>("Assets/_Sandbox/VieDesPnj/CataloguePiecesPnj.asset");
            if (catalogue && !catalogue.prefabPersonnage)
            {
                catalogue.prefabPersonnage = AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefab);
                EditorUtility.SetDirty(catalogue);
                AssetDatabase.SaveAssets();
                faits.Add("personnage de la cabine d'essayage");
            }

            var animator = pnj.GetComponentInChildren<Animator>(true);
            var modele = animator ? animator.gameObject : pnj;
            if (!modele.GetComponent<Collider>())
            {
                var capsule = Undo.AddComponent<CapsuleCollider>(modele);
                // dans le repère du modèle : il peut être tourné de 180°, la capsule est verticale et centrée, ça ne change rien
                capsule.center = new Vector3(0f, 0.9f / Mathf.Max(0.01f, modele.transform.lossyScale.y) * pnj.transform.lossyScale.y, 0f);
                capsule.height = 1.8f / Mathf.Max(0.01f, modele.transform.lossyScale.y) * pnj.transform.lossyScale.y;
                capsule.radius = 0.3f / Mathf.Max(0.01f, modele.transform.lossyScale.x) * pnj.transform.lossyScale.x;
                faits.Add("capsule pour être visé");
            }
            Debug.Log($"PNJ : « {pnj.name} » complété : {(faits.Count > 0 ? string.Join(", ", faits) : "rien à faire")}. Enregistrer la scène (Ctrl+S).");
        }
    }
}
