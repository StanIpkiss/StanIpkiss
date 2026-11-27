using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ranch.Editeur
{
    // LE VOL DE BÊTES SUR LA CARTE PRINCIPALE (2026-11-25, Benjamin : « tu peux le brancher à la carte principale pour que ça fonctionne ? »).
    //  - le prefab VolDesHill (pick-up, remorque, deux hommes) est créé TOUT SEUL une fois s'il manque, et mis dans ReglagesRanch (champ vide) ;
    //    déjà là, il n'est jamais refait. La carte n'est pas modifiée : VolsDesHill se pose tout seul au Play ;
    //  - on l'essaie dans une scène à part, jamais sur la carte (SceneEssaiVolComplet).
    public static partial class ConstructeurScene
    {
        const string CheminPrefabVol = "Assets/Ranch/Prefabs/Vehicules/VolDesHill.prefab";

        [InitializeOnLoadMethod]
        static void PreparerVolCarte()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool("Ranch.PrefabVolTente", false)) return;
                SessionState.SetBool("Ranch.PrefabVolTente", true);
                CreerPrefabVol();
            };
            EditorApplication.delayCall += () => { if (!EditorApplication.isPlayingOrWillChangePlaymode) RemplirDialogueRecrutement(); };
        }

        // Le prefab (s'il manque) et le lien dans les réglages (s'il est vide).
        static GameObject CreerPrefabVol()
        {
            var reglages = ReglagesRanch.Charges ? ReglagesRanch.Charges : ChargerOuCreerReglages();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefabVol);
            if (!prefab)
            {
                var pickUpPrefab = TrouverPrefab("PickUp4x4");
                var remorquePrefab = TrouverPrefab("Remorque");
                var corpsPnj = AssetDatabase.LoadAssetAtPath<GameObject>(CheminCorpsPnj);
                if (!pickUpPrefab || !remorquePrefab || !corpsPnj) { Debug.LogError("Vol des Hill : il manque un prefab (PickUp4x4, Remorque ou PnjModulaire)."); return null; }
                var graphe = DialogueDuVol(out var projet);
                var scene = EditorSceneManager.NewPreviewScene();
                try
                {
                    var racine = new GameObject("VolDesHill");
                    SceneManager.MoveGameObjectToScene(racine, scene);
                    var pickUp = (GameObject)PrefabUtility.InstantiatePrefab(pickUpPrefab, racine.transform);
                    pickUp.name = "Pick-up des Hill";
                    pickUp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    var boitePickUp = BoiteVitrine(pickUp);
                    var remorque = (GameObject)PrefabUtility.InstantiatePrefab(remorquePrefab, racine.transform);
                    remorque.name = "Remorque des Hill";
                    remorque.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    var boiteRemorque = BoiteVitrine(remorque);
                    remorque.transform.position = new Vector3(0f, 0f, boitePickUp.min.z - boiteRemorque.max.z + 0.1f);
                    remorque.transform.SetParent(pickUp.transform, true);
                    pickUp.AddComponent<VehiculeEnVitrine>();   // le joueur ne monte pas dedans
                    var chargeur = HommeDesHill("Chargeur des Hill", racine.transform, new Vector3(-3f, 0f, 0f), corpsPnj, projet, graphe.Titre);
                    var guetteur = HommeDesHill("Guetteur des Hill", racine.transform, new Vector3(3f, 0f, 0f), corpsPnj, projet, graphe.Titre);
                    var vol = racine.AddComponent<VolDeBetes>();
                    Lier(vol, "pickUp", pickUp.GetComponent<VehiculeAMoteur>());
                    Lier(vol, "remorque", remorque.GetComponent<Remorque>());
                    Lier(vol, "chargeur", chargeur);
                    Lier(vol, "guetteur", guetteur);
                    Directory.CreateDirectory(Path.GetDirectoryName(CheminPrefabVol));
                    prefab = PrefabUtility.SaveAsPrefabAsset(racine, CheminPrefabVol);
                    Debug.Log($"Vol des Hill : prefab créé ({CheminPrefabVol}).");
                }
                finally { EditorSceneManager.ClosePreviewScene(scene); }
            }
            if (prefab && reglages && !reglages.prefabVolDesHill)
            {
                Regler(reglages, "prefabVolDesHill", p => p.objectReferenceValue = prefab);
                EditorUtility.SetDirty(reglages);
                AssetDatabase.SaveAssetIfDirty(reglages);
            }
            return prefab;
        }

        // Le dialogue du recrutement des habitants (RecrutementPnj) : « CandidatEmploye », mis dans les réglages s'ils n'en ont pas (rien d'autre).
        static void RemplirDialogueRecrutement()
        {
            var reglages = ReglagesRanch.Charges ? ReglagesRanch.Charges : ChargerOuCreerReglages();
            if (!reglages || reglages.dialogueRecrutement) return;
            var graphe = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminDialogueCandidat);
            if (!graphe) { Debug.LogWarning("Recrutement : pas de dialogue des candidats (lance une fois « TOUT LANCER : le recrutement »)."); return; }
            Regler(reglages, "dialogueRecrutement", p => p.objectReferenceValue = graphe);
            EditorUtility.SetDirty(reglages);
            AssetDatabase.SaveAssetIfDirty(reglages);
            Debug.Log("Recrutement : le dialogue des candidats est mis dans ReglagesRanch > Dialogue Recrutement.");
        }

        // Un homme de main : il se bat, il n'appelle personne, on peut lui parler (aussi dans la scène d'essai).
        static HommeDeMain HommeDesHill(string nom, Transform parent, Vector3 position, GameObject corpsPnj, Yarn.Unity.YarnProject projet, string noeud)
        {
            var o = new GameObject(nom);
            if (parent) o.transform.SetParent(parent, false);
            o.transform.position = position;
            var capsule = o.AddComponent<CapsuleCollider>();
            capsule.radius = 0.35f;
            capsule.height = 1.8f;
            capsule.center = new Vector3(0f, 0.9f, 0f);
            var apparence = (GameObject)PrefabUtility.InstantiatePrefab(corpsPnj, o.transform);
            apparence.name = "Apparence";
            apparence.transform.localPosition = Vector3.zero;
            apparence.transform.localRotation = Quaternion.identity;
            var caractere = o.AddComponent<CaractereIci>();
            caractere.Regler(10, 25, 85);
            var temoin = o.AddComponent<TemoinPnj>();
            Regler(temoin, "reagit", p => p.boolValue = false);
            var dialogue = o.AddComponent<DialoguePnj>();
            if (projet) Lier(dialogue, "projet", projet);
            Regler(dialogue, "noeud", p => p.stringValue = noeud);
            return o.AddComponent<HommeDeMain>();
        }

    }

    // L'inspecteur de « Vols des Hill » (en Play, sur la carte) : l'état en clair et les boutons.
    [CustomEditor(typeof(VolsDesHill))]
    public class VolsDesHillEditeur : Editor
    {
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (!Application.isPlaying) return;
            var vols = (VolsDesHill)target;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(vols.Etat, EditorStyles.wordWrappedLabel);
            EditorGUILayout.LabelField($"Chance aujourd'hui : {vols.Chance(out string pourquoi):P0} ({pourquoi})", EditorStyles.wordWrappedLabel);
            var vol = vols.EnCours;
            using (new EditorGUI.DisabledScope(vol))
                if (GUILayout.Button("Les faire venir maintenant", GUILayout.Height(28))) vols.EssaiLancer();
            if (vol && vol.PickUp)
            {
                EditorGUILayout.LabelField($"Bêtes chargées : {vol.Chargees} sur {vol.Quota} voulues · ils ont vu le joueur : {(vol.Alerte ? "oui" : "non")}");
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Suivre le pick-up")) CameraSuiviPnj.Suivre(vol.PickUp.transform);
                    if (GUILayout.Button("Suivre le chargeur")) CameraSuiviPnj.Suivre(vol.Chargeur.transform);
                    if (GUILayout.Button("Ma vue")) CameraSuiviPnj.Arreter();
                }
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Le téléphone", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(TelephoneJoueur.EssaiResume(), MessageType.None);
            foreach (var e in Employe.Tous)
                if (e && e.Recrute) EditorGUILayout.LabelField($"{e.Nom} : embauché, loyauté {e.Loyaute:0}");
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Ouvrir les contacts")) TelephoneJoueur.EssaiContacts();
                if (GUILayout.Button("L'employé envoie son message")) vols.EssaiMessage();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("L'embaucher"))
                    foreach (var e in Employe.Tous) if (e && !e.Recrute) { e.Embaucher(); break; }
                if (GUILayout.Button("Le renvoyer"))
                    foreach (var e in Employe.Tous) if (e && e.Recrute) { e.Renvoyer(); break; }
            }
            EditorGUILayout.Space();
            if (FindAnyObjectByType<EssaiVolComplet>() && GUILayout.Button("Recommencer l'essai"))
                EditorSceneManager.LoadSceneInPlayMode(SceneManager.GetActiveScene().path, new LoadSceneParameters(LoadSceneMode.Single));
            if (GUILayout.Button("Passer au lendemain"))
            {
                var temps = FindAnyObjectByType<Temps>();
                if (temps) temps.Dormir();
            }
        }
    }
}
