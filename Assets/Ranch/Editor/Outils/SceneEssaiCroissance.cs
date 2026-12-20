using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA SCÈNE D'ESSAI DE LA CROISSANCE (2026-12-20, Benjamin : « fais la A, et après montre-moi l'évolution ») : Essais/Croissance.unity, générée. Au sud, un
    // pâturage avec quatre vraies bêtes qui naissent et grandissent en une minute ; au nord, les âges côte à côte (taureau, vache rousse, vache noire).
    public static partial class ConstructeurScene
    {
        const string CheminEssaiCroissance = "Assets/Ranch/Scenes/Essais/Croissance.unity";

        [OutilRanch("Ranch/Essais/TOUT LANCER : la croissance des bêtes")]
        static void ToutLancerCroissance()
        {
            if (Application.isPlaying && EssaiCroissance.Instance) { FenetreCroissance.Ouvrir(); EssaiCroissance.Instance.MettreA(0f); return; }
            if (ApresLePlay(ToutLancerCroissance)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(CheminEssaiCroissance)) EditorSceneManager.OpenScene(CheminEssaiCroissance);
            else if (!ConstruireEssaiCroissance()) return;
            FenetreCroissance.Ouvrir();
            EditorApplication.EnterPlaymode();
        }

        [OutilRanch("Ranch/Essais/Refaire la scène de la croissance")]
        static void RefaireEssaiCroissance()
        {
            if (ApresLePlay(RefaireEssaiCroissance)) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) ConstruireEssaiCroissance();
        }

        static bool ConstruireEssaiCroissance()
        {
            if (!ConstruireBovins()) return false;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            ConstruireEnvironnement(m, m.prairie);   // 100 × 100 m
            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);
            ConstruireJoueur(m, reglages, new Vector3(0f, 0.05f, -5f), out _, out var mains, out var interaction);
            mains.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);
            ConstruireAffichageHeure(temps);
            BrancherClicsInterface();

            var terrain = (GameObject)PrefabUtility.InstantiatePrefab(TrouverPrefab(NomPrefabTerrain(2)), scene);
            terrain.name = "Le pâturage";
            terrain.transform.SetPositionAndRotation(new Vector3(0f, 0f, -18f), Quaternion.Euler(0f, 180f, 0f));
            var paturage = terrain.GetComponent<Paturage>();

            // les âges côte à côte, de trois quarts
            var rangees = new (string nom, string[] corps, Material robe)[]
            {
                ("Vache rousse", new[] { "Vache_1_Petite", "Vache_2_Genisse", "Vache_3_Jeune", "Vache_4_Adulte" }, null),
                ("Vache noire", new[] { "Vache_1_Petite", "Vache_2_Genisse", "Vache_3_Jeune", "Vache_4_Adulte" },
                    AssetDatabase.LoadAssetAtPath<Material>($"{DossierModelesBovins}/Materiaux/BovinVacheNoire.mat")),
                ("Taureau", new[] { "Taureau_1_Veau", "Taureau_2_Jeune", "Taureau_3_PresqueAdulte", "Taureau_4_Adulte" }, null),
            };
            for (int r = 0; r < rangees.Length; r++)
            {
                var rangee = new GameObject($"Les âges : {rangees[r].nom}").transform;
                for (int i = 0; i < 4; i++)
                {
                    var corps = (GameObject)PrefabUtility.InstantiatePrefab(TrouverPrefab("Corps_" + rangees[r].corps[i]), scene);
                    corps.transform.SetParent(rangee);
                    corps.transform.SetPositionAndRotation(new Vector3(-4.5f + i * 3f, 0f, 4f + r * 4f), Quaternion.Euler(0f, 215f, 0f));
                    if (rangees[r].robe) corps.GetComponent<CorpsBovin>().Habiller(rangees[r].robe);
                }
            }

            var essai = new GameObject("Essai de la croissance").AddComponent<EssaiCroissance>();
            Lier(essai, "paturage", paturage);
            Lier(essai, "modeleVache", TrouverPrefab("Vache").GetComponent<Bovin>());
            Lier(essai, "modeleTaureau", TrouverPrefab("Taureau").GetComponent<Bovin>());
            Regler(essai, "betes", p =>
            {
                var lignes = new (string nom, Bovin.Sexe sexe, int numero, float sante, float corpulence)[]
                {
                    ("Vache rousse", Bovin.Sexe.Vache, 2, 90f, 1f), ("Vache noire", Bovin.Sexe.Vache, 3, 90f, 1f), ("Taureau", Bovin.Sexe.Taureau, 4, 90f, 1f),
                    ("Vache négligée", Bovin.Sexe.Vache, 6, 12f, 0.6f),
                };
                p.arraySize = lignes.Length;
                for (int i = 0; i < lignes.Length; i++)
                {
                    var e = p.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("nom").stringValue = lignes[i].nom;
                    e.FindPropertyRelative("sexe").enumValueIndex = (int)lignes[i].sexe;
                    e.FindPropertyRelative("numero").intValue = lignes[i].numero;
                    e.FindPropertyRelative("sante").floatValue = lignes[i].sante;
                    e.FindPropertyRelative("corpulence").floatValue = lignes[i].corpulence;
                }
            });
            EditorSceneManager.SaveScene(scene, CheminEssaiCroissance);
            Debug.Log($"Scène de la croissance : {CheminEssaiCroissance}.");
            return true;
        }

        // Claude la construit et la regarde tourner sans déranger Benjamin (seulement s'il l'a permis : « Laisser Claude lancer les essais ici ») : le fichier
        // Logs/Tests/demande_croissance.txt ; jamais en Play ni avec une scène pas enregistrée ; sa scène est rouverte à la fin.
        const string DemandeCroissance = "Logs/Tests/demande_croissance.txt", EtatCroissance = "Logs/Tests/etat_croissance.txt", CleCroissance = "Ranch.EssaiCroissance.Scene";
        static double prochainCoupCroissance;
        static int photoCroissance;

        [InitializeOnLoadMethod]
        static void SurveillerCroissance()
        {
            if (Application.isBatchMode) return;
            EditorApplication.update += () =>
            {
                if (EditorApplication.isPlaying) { PhotosCroissance(); return; }
                if (EditorApplication.timeSinceStartup < prochainCoupCroissance) return;
                prochainCoupCroissance = EditorApplication.timeSinceStartup + 1.0;
                if (!File.Exists(DemandeCroissance) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                string quoi = File.ReadAllText(DemandeCroissance).Trim();
                File.Delete(DemandeCroissance);
                var ouverte = EditorSceneManager.GetActiveScene();
                if (quoi == "bovins")   // (les prefabs seulement : construits dans une scène à part, celle de Benjamin n'est pas touchée)
                {
                    var apart = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                    EditorSceneManager.SetActiveScene(apart);
                    bool bon = false;
                    try { bon = ConstruireBovins(); }
                    finally { EditorSceneManager.SetActiveScene(ouverte); EditorSceneManager.CloseScene(apart, true); }
                    var clip = AssetDatabase.LoadAllAssetsAtPath($"{DossierModelesBovins}/Vache_4_Adulte.fbx");
                    string mesure = "";
                    foreach (var o in clip)
                        if (o is AnimationClip c && (c.name == "Walk" || c.name == "Idle"))
                        {
                            // le balancement du museau dans le clip importé, tel qu'il se jouera (cm, de côté et de haut en bas)
                            var modele = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"{DossierModelesBovins}/Vache_4_Adulte.fbx"));
                            modele.hideFlags = HideFlags.HideAndDontSave;
                            Transform tete = null;
                            foreach (var t in modele.GetComponentsInChildren<Transform>()) if (t.name == "Tete") tete = t;
                            Vector3 min = Vector3.one * 99f, max = -min;
                            for (int k = 0; k <= 40; k++) { c.SampleAnimation(modele, c.length * k / 40f); var q = tete.TransformPoint(new Vector3(0f, 0.12f, 0f)); min = Vector3.Min(min, q); max = Vector3.Max(max, q); }
                            mesure += $" ; {c.name} {c.length:0.00} s, tête {(max.x - min.x) * 100f:0.0} cm de côté, {(max.y - min.y) * 100f:0.0} cm de haut";
                            Object.DestroyImmediate(modele);
                        }
                    File.WriteAllText(EtatCroissance, (bon ? "fini : bovins" : "échec : voir la console") + mesure);
                    return;
                }
                if (!EditorPrefs.GetBool("Ranch.EssaisDansEditeur", false) || ouverte.isDirty || EditorSceneManager.sceneCount != 1 || string.IsNullOrEmpty(ouverte.path))
                {
                    File.WriteAllText(EtatCroissance, $"refusé : pas permis, ou la scène ouverte ({ouverte.path}) a des changements pas enregistrés");
                    return;
                }
                string avant = ouverte.path;
                try
                {
                    if (quoi.Contains("bovins") && !ConstruireBovins()) { File.WriteAllText(EtatCroissance, "échec : voir la console"); return; }
                    if (quoi.Contains("scene")) ConstruireEssaiCroissance();
                    if (quoi.Contains("jouer"))
                    {
                        if (EditorSceneManager.GetActiveScene().path != CheminEssaiCroissance) EditorSceneManager.OpenScene(CheminEssaiCroissance);
                        SessionState.SetString(CleCroissance, avant);
                        SessionState.SetBool("Ranch.ArrierePlanAvant", Application.runInBackground);
                        SessionState.SetBool("Ranch.EssaiEnCours", true);
                        File.WriteAllText(EtatCroissance, "en cours");
                        photoCroissance = 0;
                        EditorApplication.EnterPlaymode();
                        return;
                    }
                    if (EditorSceneManager.GetActiveScene().path != avant) EditorSceneManager.OpenScene(avant);
                    File.WriteAllText(EtatCroissance, "fini : " + quoi);
                }
                catch (System.Exception e)
                {
                    File.WriteAllText(EtatCroissance, "échec : " + e);
                    if (!EditorApplication.isPlayingOrWillChangePlaymode && EditorSceneManager.GetActiveScene().path != avant) EditorSceneManager.OpenScene(avant);
                }
            };
            EditorApplication.playModeStateChanged += etat =>
            {
                string avant = SessionState.GetString(CleCroissance, "");
                if (etat != PlayModeStateChange.EnteredEditMode || avant == "") return;
                SessionState.EraseString(CleCroissance);
                EditorApplication.delayCall += () => { EditorSceneManager.OpenScene(avant); File.WriteAllText(EtatCroissance, "fini : joué"); };
            };
        }

        static void PhotosCroissance()
        {
            var essai = EssaiCroissance.Instance;
            if (!essai || SessionState.GetString(CleCroissance, "") == "") return;
            float t = Time.timeSinceLevelLoad;
            if (photoCroissance == 0 && t > 1.5f) { essai.Suivre(essai.Betes[0]); photoCroissance = 1; }
            if (photoCroissance >= 1 && photoCroissance <= 8 && t > 4f + (photoCroissance - 1) * 8.5f)
            {
                var b = essai.Betes[0].transform;
                Photo($"croissance_{photoCroissance}", b.position + new Vector3(3f, 1.6f, 3f), b.position + Vector3.up * 0.7f, 45f);
                if (photoCroissance == 8)
                {
                    Photo("croissance_ages", new Vector3(3f, 3.2f, -3.5f), new Vector3(0f, 0.6f, 7f), 55f);
                    Photo("croissance_troupeau", new Vector3(7f, 4f, -7f), new Vector3(0f, 0.5f, -18f), 60f);
                    for (int i = 1; i < 4; i++) { var a = essai.Betes[i].transform; Photo($"croissance_bete{i}", a.position + new Vector3(3f, 1.6f, 3f), a.position + Vector3.up * 0.7f, 45f); }
                }
                photoCroissance++;
            }
            if (t > 78f) EditorApplication.ExitPlaymode();
        }

        static void Photo(string nom, Vector3 oeil, Vector3 cible, float angle)
        {
            var camera = new GameObject("Photo").AddComponent<Camera>();
            camera.transform.SetPositionAndRotation(oeil, Quaternion.LookRotation(cible - oeil));
            camera.fieldOfView = angle;
            var rt = RenderTexture.GetTemporary(640, 440, 24);
            camera.targetTexture = rt;
            camera.Render();
            var avant = RenderTexture.active;
            RenderTexture.active = rt;
            var image = new Texture2D(640, 440, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 640, 440), 0, 0);
            RenderTexture.active = avant;
            File.WriteAllBytes($"Logs/Tests/{nom}.jpg", image.EncodeToJPG(85));
            RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(image);
            Object.Destroy(camera.gameObject);
        }
    }

    // LA CROISSANCE EN DIRECT (méthode de debug) : pour Benjamin et Claude, jamais pour le joueur.
    public class FenetreCroissance : EditorWindow
    {
        [OutilRanch("Ranch/Essais/La croissance, en direct")]
        public static void Ouvrir() => GetWindow<FenetreCroissance>("La croissance : en direct");

        void OnInspectorUpdate() => Repaint();

        void OnGUI()
        {
            var essai = EssaiCroissance.Instance;
            if (!Application.isPlaying || !essai) { EditorGUILayout.HelpBox("Lance « TOUT LANCER : la croissance des bêtes » : tout se pilote ici pendant le Play.", MessageType.Info); return; }
            if (GUILayout.Button("REVOIR DEPUIS LA NAISSANCE", GUILayout.Height(36f))) { essai.Arretee = false; essai.MettreA(0f); }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(essai.Arretee ? "Reprendre" : "Arrêter le temps", GUILayout.Height(26f))) essai.Arretee = !essai.Arretee;
            foreach (float s in new[] { 30f, 60f, 180f })
                if (GUILayout.Toggle(Mathf.Approximately(essai.Duree, s), $"en {s:0} s", "Button", GUILayout.Height(26f))) essai.Duree = s;
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space();
            for (int i = 0; i < essai.Betes.Count; i++)
            {
                var b = essai.Betes[i];
                var c = essai.CroissanceDe(i);
                if (!b || !c || !c.Corps) continue;
                EditorGUILayout.BeginHorizontal();
                EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(false, 24f), b.PartCroissance, $"{essai.NomDe(i)} : {c.Corps.NomAge}, {c.HauteurActuelle:0.00} m, {c.Corps.EnClair} {Mathf.Abs(c.Corps.Vitesse * c.Corps.transform.lossyScale.z):0.0} m/s, tête tournée de {c.Corps.CourbeTete:0}°");
                bool suivie = essai.Suivie == b;
                if (GUILayout.Button(suivie ? "Revenir à John" : "Suivre", GUILayout.Width(110f), GUILayout.Height(24f))) essai.Suivre(suivie ? null : b);
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.HelpBox("La vache négligée a une mauvaise santé et mange mal : elle reste maigre et grandit moins vite.\nDerrière toi, les âges côte à côte.", MessageType.None);
            bool hors = GUILayout.Toggle(essai.CroissanceDe(0) && essai.CroissanceDe(0).HorsDeVue, " Comme en jeu : le corps change seulement quand John ne regarde pas");
            for (int i = 0; i < essai.Betes.Count; i++) if (essai.CroissanceDe(i)) essai.CroissanceDe(i).HorsDeVue = hors;
            EditorGUILayout.LabelField("Réglages : prefabs Vache et Taureau > Croissance Bovin (allure, virage) ; prefabs Bovins/Corps_… > Corps Bovin (foulées, tête, courbure). Journal : Logs/Tests/croissance.txt", EditorStyles.wordWrappedMiniLabel);
        }
    }
}
