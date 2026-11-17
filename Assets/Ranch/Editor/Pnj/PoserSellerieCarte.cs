using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Ranch > PNJ > Poser la sellerie (boutique BOOTS & SADDLES, carte principale) » (2026-11-11, Benjamin : « un vendeur qui vend
    // spécialement les choses des chevaux » ; « tu peux le faire ? »). Sur la scène ouverte (CartePrincipale) :
    //  - le prefab du sellier, Prefabs/NPC/PnjSellier, créé la première fois (jamais écrasé ensuite) : une copie du marchand de la
    //    quincaillerie (PnjMarchandMateriel : corps, VendeurMenu, horaires) dont la boutique du tutoriel est remplacée par une Boutique
    //    réglable : « Boots & Saddles », Harnachement (selle, licol, longe), Soins (brosse, tuyau d'arrosage), Bétail (lasso) ;
    //  - copie du fichier de la scène avant (Sauvegardes/CartePrincipale-avant-sellerie.unity) ;
    //  - le pose derrière le comptoir de la boutique « BOOTS & SADDLES » (sinon sur le trottoir devant), sous « PNJ de Beckwood », avec
    //    ses horaires ; relançable (un sellier déjà près de l'enseigne n'est pas reposé).
    // Le prefab du sellier est créé TOUT SEUL après la compilation s'il manque (comme l'enclos de vente) : il n'y a plus qu'à le poser.
    // Audit du 2026-11-17 : cherché PAR SON NOM dans tout Prefabs/ (rangé ailleurs que NPC/, il n'est plus recréé en double), et UNE SEULE
    // FOIS (drapeau « fait » dans EditorPrefs, posé dès que le prefab existe) : supprimé ensuite par Benjamin, il ne revient pas tout seul
    // (le menu « Poser la sellerie » le refait si besoin).
    [InitializeOnLoad]
    static class CreationSellier
    {
        const string CleFait = "Ranch.CreationSellier.Fait";

        static CreationSellier() => EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorPrefs.GetBool(CleFait, false)) return;
            if (ConstructeurScene.SellierExistant() || ConstructeurScene.PrefabDuSellier()) EditorPrefs.SetBool(CleFait, true);
        };
    }

    public static partial class ConstructeurScene
    {
        const string EnseigneSellerie = "BOOTS & SADDLES", NomEnseigneSellerie = "SELLERIE";
        const string PrefabSellier = "Assets/Ranch/Prefabs/NPC/PnjSellier.prefab";
        const string SauvegardeAvantSellerie = "Sauvegardes/CartePrincipale-avant-sellerie.unity";

        [OutilRanch("Ranch/PNJ/Poser la sellerie (boutique BOOTS & SADDLES → SELLERIE, carte principale)")]
        public static void PoserSellerieCarte()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Sellerie : sortir du mode Play d'abord."); return; }
            if (scene.name != "CartePrincipale") { Debug.LogError("Sellerie : ouvrir la scène CartePrincipale d'abord."); return; }
            // l'enseigne : « BOOTS & SADDLES », ou déjà renommée « SELLERIE » (relancée)
            var enseigne = TrouverEnseigne(EnseigneSellerie, "TAILOR") ?? TrouverEnseigne(NomEnseigneSellerie, "TAILOR");
            if (!enseigne) { Debug.LogError($"Sellerie : aucune enseigne « {EnseigneSellerie} » (ni « {NomEnseigneSellerie} ») dans la scène."); return; }

            foreach (var b in Object.FindObjectsByType<Boutique>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (Vector3.Distance(b.transform.position, enseigne.position) < 25f)
                {
                    var t = enseigne.GetComponent<TMPro.TMP_Text>();
                    if (t && t.text != NomEnseigneSellerie)
                    {
                        Undo.RecordObject(t, "Enseigne de la sellerie");
                        t.text = NomEnseigneSellerie;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                        EditorSceneManager.MarkSceneDirty(scene);
                    }
                    Debug.Log($"Sellerie : déjà posée ({b.name}) ; enseigne « {NomEnseigneSellerie} ».", b);
                    Selection.activeGameObject = b.gameObject;
                    EditorGUIUtility.PingObject(b.gameObject);
                    return;
                }

            var prefab = PrefabDuSellier();
            if (!prefab) return;

            if (!string.IsNullOrEmpty(scene.path) && File.Exists(scene.path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SauvegardeAvantSellerie));
                File.Copy(scene.path, SauvegardeAvantSellerie, true);
            }

            var faits = new List<string>();
            // l'enseigne renommée « SELLERIE » (Benjamin, 2026-11-11 : « modifie la pancarte avec écrit sellerie »)
            var texteEnseigne = enseigne.GetComponent<TMPro.TMP_Text>();
            if (texteEnseigne && texteEnseigne.text != NomEnseigneSellerie)
            {
                Undo.RecordObject(texteEnseigne, "Enseigne de la sellerie");
                texteEnseigne.text = NomEnseigneSellerie;
                PrefabUtility.RecordPrefabInstancePropertyModifications(texteEnseigne);
                faits.Add($"enseigne renommée « {NomEnseigneSellerie} »");
            }
            Vector3 position, regarde;
            var comptoir = PlaceCommercantDuBatiment(enseigne) ?? PlaceCommercantPres(enseigne.position, 12f);
            if (comptoir)
            {
                position = comptoir.position;
                regarde = comptoir.position + comptoir.forward;
                faits.Add("derrière le comptoir");
            }
            else
            {
                Vector3 dehors = -enseigne.forward;
                dehors.y = 0f;
                if (dehors.sqrMagnitude < 0.01f) dehors = Vector3.forward;
                dehors.Normalize();
                position = Sol(enseigne.position + dehors * 2.2f);
                regarde = position + dehors;
                faits.Add("sur le trottoir devant la boutique (pas de pièce aménagée trouvée)");
            }

            var sellier = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            Vector3 direction = regarde - position;
            direction.y = 0f;
            sellier.transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction.sqrMagnitude > 0.001f ? direction : Vector3.forward));
            sellier.name = "Sellier";
            Undo.RegisterCreatedObjectUndo(sellier, "Sellier");
            var racine = GameObject.Find("PNJ de Beckwood");
            if (!racine)
            {
                racine = new GameObject("PNJ de Beckwood");
                Undo.RegisterCreatedObjectUndo(racine, "PNJ de Beckwood");
            }
            sellier.transform.SetParent(racine.transform, true);
            faits.AddRange(DonnerHorairesAuxCommercants());

            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = sellier;
            EditorGUIUtility.PingObject(sellier);
            if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.Frame(new Bounds(position + Vector3.up, Vector3.one * 6f), false);
            Debug.Log($"Sellerie : sellier posé ({string.Join(", ", faits)}) à {position}. Copie de la scène d'avant : {SauvegardeAvantSellerie}. " +
                      "Le déplacer si besoin, puis enregistrer la scène (Ctrl+S).", sellier);
        }

        // Le prefab du sellier déjà fait, où qu'il soit rangé sous Prefabs/ (recherche par nom, comme TrouverPrefab) ; null s'il n'existe pas.
        internal static GameObject SellierExistant() => TrouverPrefab("PnjSellier");

        // Le prefab du sellier : fait une fois à partir du marchand de la quincaillerie, jamais écrasé ensuite (c'est celui de Benjamin).
        // Créé dans Prefabs/NPC ; s'il a été rangé ailleurs, c'est celui-là qui sert.
        internal static GameObject PrefabDuSellier()
        {
            var deja = SellierExistant();
            if (deja) return deja;
            // le modèle : le marchand de la quincaillerie (renommé par Benjamin : PnjMarchandQuincaillerie, avant PnjMarchandMateriel), sinon
            // n'importe quel marchand de Prefabs/NPC (un PNJ avec VendeurMenu)
            string modele = null;
            foreach (var nom in new[] { "PnjMarchandQuincaillerie", "PnjMarchandMateriel", "PnjMarchandBoutique", "PnjMarchandAlimentation" })
            {
                string chemin = $"Assets/Ranch/Prefabs/NPC/{nom}.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(chemin)) { modele = chemin; break; }
            }
            if (modele == null)
                foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Ranch/Prefabs/NPC" }))
                {
                    string chemin = AssetDatabase.GUIDToAssetPath(guid);
                    var go = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                    if (go && go.GetComponentInChildren<VendeurMenu>(true)) { modele = chemin; break; }
                }
            if (modele == null) { Debug.LogError("Sellerie : aucun marchand dans Prefabs/NPC pour servir de modèle."); return null; }
            if (!AssetDatabase.CopyAsset(modele, PrefabSellier)) { Debug.LogError("Sellerie : copie du prefab impossible."); return null; }
            var contenu = PrefabUtility.LoadPrefabContents(PrefabSellier);
            try
            {
                contenu.name = "PnjSellier";
                // la boutique du tutoriel (et tout autre menu) remplacée par une boutique réglable
                foreach (var ancien in contenu.GetComponentsInChildren<MenuPnj>(true)) Object.DestroyImmediate(ancien);
                var boutique = contenu.AddComponent<Boutique>();
                Boutique.Article A(TypeObjet objet, string categorie) => new Boutique.Article { objet = objet, categorie = categorie };
                boutique.Regler("Boots & Saddles", ChargerOuCreerReglages(), new List<Boutique.Article>
                {
                    A(TypeObjet.Selle, "Harnachement"),
                    A(TypeObjet.Licol, "Harnachement"),
                    A(TypeObjet.Longe, "Harnachement"),
                    A(TypeObjet.Brosse, "Soins"),
                    A(TypeObjet.TuyauArrosage, "Soins"),
                    A(TypeObjet.Lasso, "Bétail"),
                });
                var vendeur = contenu.GetComponentInChildren<VendeurMenu>(true);
                if (!vendeur) vendeur = contenu.AddComponent<VendeurMenu>();
                var so = new SerializedObject(vendeur);
                so.FindProperty("menu").objectReferenceValue = boutique;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(contenu, PrefabSellier);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contenu);
            }
            Debug.Log($"Sellerie : prefab du sellier créé : {PrefabSellier} (copie de {modele}, Boutique « Boots & Saddles »).");
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabSellier);
        }
    }
}
