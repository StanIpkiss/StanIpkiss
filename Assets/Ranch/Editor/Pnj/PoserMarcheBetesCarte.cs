using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le MARCHÉ AUX BÊTES de la carte principale (2026-11-14, Benjamin : « ajouter tous les commerçants sur la map, et leur dialogue » ;
    // le marché d'abord ; « je le place moi-même »).
    //  - le prefab du marchand, Prefabs/NPC/PnjMarcheBetes, créé la première fois (jamais écrasé ensuite) : une copie du marchand de la
    //    quincaillerie (corps modulable, VendeurMenu, horaires) dont la boutique est remplacée par MenuMarche (veau femelle, veau mâle,
    //    vache, taureau ; prix sur les prefabs Vache / Taureau ; la bête achetée apparaît à « ArriveeBetes », 3,5 m devant lui, au
    //    licol). Les poules restent chez Reed Feed (qui les vend déjà) ;
    //  - sa fiche, CreatorPersonnages/MarchandBetes (apparence tirée au hasard, à retoucher dans le créateur) et son dialogue de base,
    //    Dialogues/Graphes/MarchandBetes (même forme que celui de la quincaillerie : bonjour → « Voir les bêtes » → au revoir) ;
    //  - « Ranch > PNJ > Poser le marché aux bêtes ici » : sur l'objet sélectionné dans la scène, sinon au centre de la vue Scene ; copie
    //    de la scène avant (Sauvegardes/CartePrincipale-avant-marche-betes.unity), sous « PNJ de Beckwood », horaires. Déjà posé : il est
    //    seulement sélectionné (on le déplace à la main).
    // Les briques communes (endroit, copie, prefab de marchand, fiche, dialogue) servent aussi au matériel agricole (PoserMaterielAgricoleCarte).
    public static partial class ConstructeurScene
    {
        const string PrefabMarcheBetes = "Assets/Ranch/Prefabs/NPC/PnjMarcheBetes.prefab";
        const string FicheMarcheBetes = "Assets/Ranch/CreatorPersonnages/MarchandBetes.asset";
        const string GrapheMarcheBetes = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/MarchandBetes.asset";
        const string SauvegardeAvantMarche = "Sauvegardes/CartePrincipale-avant-marche-betes.unity";

        [OutilRanch("Ranch/PNJ/Poser le marché aux bêtes ici (objet sélectionné ou centre de la vue, carte principale)")]
        public static void PoserMarcheBetesCarte()
        {
            if (!SceneCartePrincipale("Marché aux bêtes", out var scene)) return;
            // déjà posé : on le montre (Benjamin le déplace à la main)
            foreach (var m in Object.FindObjectsByType<MenuMarche>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (m.gameObject.scene == scene && m.GetComponentInParent<VendeurMenu>())
                {
                    MontrerDejaPose("Marché aux bêtes", m.gameObject);
                    return;
                }
            var prefab = PrefabDuMarchandDeBetes();
            if (!prefab) return;
            var marchand = PoserMarchandIci(scene, prefab, "Marchand de bêtes", SauvegardeAvantMarche, "Marché aux bêtes");
            if (!marchand) return;
            Debug.Log("Marché aux bêtes : les bêtes achetées arrivent à « ArriveeBetes » (3,5 m devant lui, à déplacer si besoin). " +
                      "Enregistrer la scène (Ctrl+S).", marchand);
        }

        // Le prefab du marchand de bêtes : fait une fois à partir du marchand de la quincaillerie, jamais écrasé ensuite.
        internal static GameObject PrefabDuMarchandDeBetes()
        {
            var deja = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabMarcheBetes);
            if (deja) return deja;
            var bovin = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Animaux/Bovin.prefab");
            if (!bovin || !bovin.GetComponent<Bovin>()) { Debug.LogError("Marché aux bêtes : prefab Prefabs/Animaux/Bovin introuvable."); return null; }
            var fiche = FicheDeMarchand(FicheMarcheBetes, "Marchand de bêtes", GrapheMarcheBetes, "MarchandBetes", new[]
            {
                ("Bonjour @NomJoueur. Vous cherchez des bêtes ? J'ai des veaux et des adultes.", new[] { "Voir les bêtes", "Non, au revoir." }),
                ("Ah, @NomJoueur. Il vous en faut une autre ?", new[] { "Voir les bêtes", "Pas aujourd'hui." }),
            });
            return PrefabDeMarchand(PrefabMarcheBetes, "PnjMarcheBetes", fiche, "Marché aux bêtes", contenu =>
            {
                var marche = contenu.AddComponent<MenuMarche>();
                var arrivee = new GameObject("ArriveeBetes").transform;
                arrivee.SetParent(contenu.transform, false);
                arrivee.localPosition = new Vector3(0f, 0f, 3.5f);
                var so = new SerializedObject(marche);
                so.FindProperty("reglages").objectReferenceValue = ChargerOuCreerReglages();
                so.FindProperty("modele").objectReferenceValue = bovin.GetComponent<Bovin>();
                so.FindProperty("pointArrivee").objectReferenceValue = arrivee;
                var images = ImagesBetes();
                var champImages = so.FindProperty("images");
                champImages.arraySize = images.Length;
                for (int i = 0; i < images.Length; i++) champImages.GetArrayElementAtIndex(i).objectReferenceValue = images[i];
                so.ApplyModifiedPropertiesWithoutUndo();
                return marche;
            });
        }

        // ───── briques communes des marchands posés « ici » ─────

        static bool SceneCartePrincipale(string quoi, out UnityEngine.SceneManagement.Scene scene)
        {
            scene = EditorSceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError($"{quoi} : sortir du mode Play d'abord."); return false; }
            if (scene.name != "CartePrincipale") { Debug.LogError($"{quoi} : ouvrir la scène CartePrincipale d'abord."); return false; }
            return true;
        }

        static void MontrerDejaPose(string quoi, GameObject objet)
        {
            Debug.Log($"{quoi} : déjà posé ({objet.name}) : sélectionné, à déplacer à la main si besoin.", objet);
            Selection.activeGameObject = objet;
            EditorGUIUtility.PingObject(objet);
        }

        // Pose le marchand sur l'objet sélectionné dans la scène, sinon au centre de la vue Scene, tourné vers la caméra de la vue ; copie
        // de la scène avant ; sous « PNJ de Beckwood » ; horaires.
        static GameObject PoserMarchandIci(UnityEngine.SceneManagement.Scene scene, GameObject prefab, string nom, string sauvegarde, string quoi)
        {
            var vueScene = SceneView.lastActiveSceneView;
            Vector3 ici;
            string ou;
            if (Selection.activeTransform && Selection.activeTransform.gameObject.scene == scene)
            {
                ici = Selection.activeTransform.position;
                ou = $"sur « {Selection.activeTransform.name} »";
            }
            else if (vueScene)
            {
                ici = vueScene.pivot;
                ou = "au centre de la vue Scene";
            }
            else { Debug.LogError($"{quoi} : sélectionner un objet dans la scène (ou ouvrir la vue Scene) pour dire où le poser."); return null; }
            ici = Sol(ici);
            Vector3 regarde = vueScene ? vueScene.camera.transform.position - ici : Vector3.forward;
            return PoserMarchandA(scene, prefab, nom, sauvegarde, quoi, ici, regarde, ou);
        }

        // (2026-12-02) Pose le marchand à cet endroit précis, tourné vers « regarde » (l'éleveur et les acheteurs autour de la carrière publique).
        static GameObject PoserMarchandA(UnityEngine.SceneManagement.Scene scene, GameObject prefab, string nom, string sauvegarde, string quoi,
            Vector3 ici, Vector3 regarde, string ou)
        {
            var vueScene = SceneView.lastActiveSceneView;
            regarde.y = 0f;
            if (regarde.sqrMagnitude < 0.01f) regarde = Vector3.forward;

            if (!string.IsNullOrEmpty(scene.path) && File.Exists(scene.path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(sauvegarde));
                File.Copy(scene.path, sauvegarde, true);
            }

            var marchand = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            marchand.transform.SetPositionAndRotation(ici, Quaternion.LookRotation(regarde.normalized));
            marchand.name = nom;
            Undo.RegisterCreatedObjectUndo(marchand, quoi);
            var racine = GameObject.Find("PNJ de Beckwood");
            if (!racine)
            {
                racine = new GameObject("PNJ de Beckwood");
                Undo.RegisterCreatedObjectUndo(racine, "PNJ de Beckwood");
            }
            marchand.transform.SetParent(racine.transform, true);
            var faits = new List<string> { ou };
            faits.AddRange(DonnerHorairesAuxCommercants());

            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = marchand;
            EditorGUIUtility.PingObject(marchand);
            if (vueScene) vueScene.Frame(new Bounds(ici + Vector3.up, Vector3.one * 8f), false);
            Debug.Log($"{quoi} : {nom} posé ({string.Join(", ", faits)}) à {ici}. Copie de la scène d'avant : {sauvegarde}.", marchand);
            return marchand;
        }

        // Le prefab d'un marchand : une copie du marchand de la quincaillerie (corps, VendeurMenu, horaires), sa boutique remplacée par le
        // menu que donne « regler », son apparence = sa fiche. Fait une fois, jamais écrasé ensuite.
        static GameObject PrefabDeMarchand(string chemin, string nomPrefab, ProfilPnj fiche, string quoi, System.Func<GameObject, MenuPnj> regler)
        {
            var deja = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (deja) return deja;
            string modele = null;
            foreach (var nom in new[] { "PnjMarchandQuincaillerie", "PnjMarchandMateriel", "PnjSellier", "PnjMarchandAlimentation" })
            {
                string c = $"Assets/Ranch/Prefabs/NPC/{nom}.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(c)) { modele = c; break; }
            }
            if (modele == null) { Debug.LogError($"{quoi} : aucun marchand dans Prefabs/NPC pour servir de modèle."); return null; }
            if (!AssetDatabase.CopyAsset(modele, chemin)) { Debug.LogError($"{quoi} : copie du prefab impossible."); return null; }
            var contenu = PrefabUtility.LoadPrefabContents(chemin);
            try
            {
                contenu.name = nomPrefab;
                // l'ancienne boutique (et tout autre menu) remplacée
                foreach (var ancien in contenu.GetComponentsInChildren<MenuPnj>(true)) Object.DestroyImmediate(ancien);
                var menu = regler(contenu);
                var vendeur = contenu.GetComponentInChildren<VendeurMenu>(true);
                if (!vendeur) vendeur = contenu.AddComponent<VendeurMenu>();
                var sov = new SerializedObject(vendeur);
                sov.FindProperty("menu").objectReferenceValue = menu;
                sov.ApplyModifiedPropertiesWithoutUndo();
                // son apparence : sa fiche à lui (sinon il aurait le visage et le dialogue du quincaillier)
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
            Debug.Log($"{quoi} : prefab créé : {chemin} (copie de {modele} ; fiche « {(fiche ? fiche.nom : "-")} »).");
            return prefab;
        }

        // Sa fiche (apparence au hasard, à retoucher dans le créateur de personnages) et son dialogue de base ; jamais écrasés.
        static ProfilPnj FicheDeMarchand(string cheminFiche, string nom, string cheminGraphe, string titre, (string texte, string[] choix)[] phrases)
        {
            var fiche = AssetDatabase.LoadAssetAtPath<ProfilPnj>(cheminFiche);
            if (!fiche)
            {
                // le catalogue des pièces : celui d'une autre fiche
                CataloguePiecesPnj catalogue = null;
                foreach (var guid in AssetDatabase.FindAssets("t:ProfilPnj"))
                {
                    var autre = AssetDatabase.LoadAssetAtPath<ProfilPnj>(AssetDatabase.GUIDToAssetPath(guid));
                    if (autre && autre.catalogue) { catalogue = autre.catalogue; break; }
                }
                fiche = ScriptableObject.CreateInstance<ProfilPnj>();
                fiche.nom = nom;
                fiche.identifiant = System.Guid.NewGuid().ToString("N").Substring(0, 12);
                fiche.catalogue = catalogue;
                fiche.TirerAuHasard(System.Environment.TickCount);
                fiche.caractere = new CaracterePnj();
                AssetDatabase.CreateAsset(fiche, cheminFiche);
            }
            if (!fiche.dialogue)
            {
                fiche.dialogue = DialogueDeMarchand(fiche, cheminGraphe, titre, phrases);
                EditorUtility.SetDirty(fiche);
            }
            AssetDatabase.SaveAssetIfDirty(fiche);
            return fiche;
        }

        // Son dialogue de base : la forme de celui de la quincaillerie (une première fois / il le connaît déjà ; le premier choix ouvre sa
        // boutique ; le second : au revoir), avec ses phrases à lui (dans l'ordre des répliques du modèle).
        static GrapheDialogue DialogueDeMarchand(ProfilPnj fiche, string chemin, string titre, (string texte, string[] choix)[] phrases)
        {
            var g = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(chemin);
            if (g) return g;
            const string Modele = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/MarchandMateriel.asset";
            if (!AssetDatabase.LoadAssetAtPath<GrapheDialogue>(Modele) || !AssetDatabase.CopyAsset(Modele, chemin))
            {
                Debug.LogWarning($"{fiche.nom} : dialogue de la quincaillerie introuvable : créer son dialogue dans « Ranch > Dialogues ».");
                return null;
            }
            g = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(chemin);
            g.titre = titre;
            g.personnage = fiche;
            int n = 0;
            foreach (var c in g.cartes)
            {
                if (c.type != GrapheDialogue.TypeCarte.Replique || n >= phrases.Length) continue;
                var (texte, choix) = phrases[n++];
                c.texte = texte;
                for (int i = 0; i < c.choix.Count && i < choix.Length; i++) c.choix[i].texte = choix[i];
            }
            EditorUtility.SetDirty(g);
            AssetDatabase.SaveAssetIfDirty(g);
            ExportYarn.Ecrire(g);
            return g;
        }
    }
}
