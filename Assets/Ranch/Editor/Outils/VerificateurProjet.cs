using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Ranch.Editeur
{
    // Le vérificateur du projet (voir Docs/Outils.md) : attrape AVANT de jouer la famille de défauts qui revient (« seau sur la tête »,
    // liens perdus du Joueur, doublons) :
    //  - script manquant sur un objet ;
    //  - lien cassé (il visait un objet ou un asset qui n'existe plus) ;
    //  - surcharge de prefab orpheline (elle visait un objet du prefab qui a été recréé : la valeur réglée est ignorée en silence) ;
    //  - lien [Obligatoire] vide ;
    //  - plus d'un Joueur dans une scène ;
    //  - un enum sérialisé dont une valeur a changé de numéro (on ajoute toujours à la fin : sinon tout ce qui était réglé change).
    // Ne modifie ni les scènes ni les prefabs ; seule écriture : Editor/Outils/EnumsReference.txt, quand il apprend une NOUVELLE valeur d'enum (un
    // numéro changé, lui, n'est jamais réécrit : c'est l'erreur à signaler, jusqu'à « Accepter les enums actuels »). Rapport dans la fenêtre et dans
    // Logs/Verification/rapport.txt. Le banc lance la vérification de la scène ouverte avant chaque essai.
    public static class VerificateurProjet
    {
        public enum Gravite { Erreur, Attention }

        public class Probleme
        {
            public Gravite gravite;
            public string ou, quoi;
            public Object objet;   // à sélectionner (null si la scène a été refermée)
            public override string ToString() => $"{(gravite == Gravite.Erreur ? "ERREUR" : "attention")} | {ou} | {quoi}";
        }

        const string DossierPrefabs = "Assets/Ranch/Prefabs";
        const string FichierEnums = "Assets/Ranch/Editor/Outils/EnumsReference.txt";
        static string FichierRapport => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs", "Verification", "rapport.txt");

        [OutilRanch("Ranch/Outils/Vérifier le projet (prefabs, scènes, enums)")]
        static void MenuTout() => FenetreVerification.Montrer(VerifierTout());

        [OutilRanch("Ranch/Outils/Vérifier la scène ouverte")]
        static void MenuScene() => FenetreVerification.Montrer(VerifierSceneOuverte());

        // Rapide : les scènes ouvertes et les enums. Appelé par le banc avant chaque essai.
        public static List<Probleme> VerifierSceneOuverte()
        {
            var liste = new List<Probleme>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded) VerifierScene(scene, liste, true);
            }
            VerifierEnums(liste);
            VerifierEquipements(liste, false);
            Ecrire(liste, "scène ouverte");
            return liste;
        }

        // Tout : les prefabs du jeu, les scènes du jeu (ouvertes à côté, en lecture, refermées sans rien enregistrer), les enums.
        public static List<Probleme> VerifierTout()
        {
            var liste = new List<Probleme>();
            try
            {
                var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { DossierPrefabs }).Select(AssetDatabase.GUIDToAssetPath).ToList();
                for (int i = 0; i < prefabs.Count; i++)
                {
                    EditorUtility.DisplayProgressBar("Vérifier le projet", prefabs[i], i / (float)prefabs.Count * 0.5f);
                    var racine = AssetDatabase.LoadAssetAtPath<GameObject>(prefabs[i]);
                    if (racine) VerifierHierarchie(racine, prefabs[i], liste, false);
                }
                foreach (var chemin in AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/Ranch" }).Select(AssetDatabase.GUIDToAssetPath))
                    foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(chemin).Where(a => a is ScriptableObject))
                        VerifierObjet(asset, chemin, liste, false);

                var scenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Ranch" }).Select(AssetDatabase.GUIDToAssetPath).ToList();
                for (int i = 0; i < scenes.Count; i++)
                {
                    EditorUtility.DisplayProgressBar("Vérifier le projet", scenes[i], 0.5f + i / (float)scenes.Count * 0.5f);
                    var scene = SceneManager.GetSceneByPath(scenes[i]);
                    bool dejaOuverte = scene.IsValid() && scene.isLoaded;
                    if (!dejaOuverte) scene = EditorSceneManager.OpenScene(scenes[i], OpenSceneMode.Additive);
                    try { VerifierScene(scene, liste, dejaOuverte); }
                    finally { if (!dejaOuverte) EditorSceneManager.CloseScene(scene, true); }
                }
                VerifierEnums(liste);
                VerifierEquipements(liste, true);
            }
            finally { EditorUtility.ClearProgressBar(); }
            Ecrire(liste, "tout le projet");
            return liste;
        }

        static void VerifierScene(Scene scene, List<Probleme> liste, bool garderLiens)
        {
            int joueurs = 0;
            foreach (var racine in scene.GetRootGameObjects())
            {
                VerifierHierarchie(racine, scene.path, liste, garderLiens);
                joueurs += racine.GetComponentsInChildren<Joueur>(true).Length;
            }
            if (joueurs > 1)
                liste.Add(new Probleme { gravite = Gravite.Erreur, ou = scene.path, quoi = $"{joueurs} joueurs dans la scène (un seul attendu)" });
        }

        static void VerifierHierarchie(GameObject racine, string ou, List<Probleme> liste, bool garderLiens)
        {
            // Les prefabs imbriqués partagent les surcharges de leur instance : une seule ligne par instance.
            var instancesVues = new HashSet<Object>();
            foreach (var t in racine.GetComponentsInChildren<Transform>(true))
            {
                var go = t.gameObject;
                string lieu = ou + " : " + Chemin(t);
                int manquants = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
                if (manquants > 0)
                    liste.Add(new Probleme { gravite = Gravite.Erreur, ou = lieu, quoi = $"{manquants} script(s) manquant(s)", objet = garderLiens ? go : racine });

                // Surcharges orphelines : elles visent un objet du prefab qui n'existe plus (prefab recréé, objet renommé puis supprimé…).
                if (PrefabUtility.IsAnyPrefabInstanceRoot(go) && instancesVues.Add(PrefabUtility.GetPrefabInstanceHandle(go)))
                {
                    var orphelines = (PrefabUtility.GetPropertyModifications(go) ?? new PropertyModification[0])
                        .Where(m => m.target == null).Select(m => m.propertyPath).Distinct().ToList();
                    if (orphelines.Count > 0)
                        liste.Add(new Probleme
                        {
                            gravite = Gravite.Erreur, ou = lieu, objet = garderLiens ? go : racine,
                            quoi = $"{orphelines.Count} réglage(s) de prefab ignoré(s) (l'objet visé n'existe plus dans le prefab) : " +
                                   string.Join(", ", orphelines.Take(6)) + (orphelines.Count > 6 ? "…" : ""),
                        });
                }

                foreach (var c in go.GetComponents<Component>())
                    if (c) VerifierObjet(c, lieu, liste, garderLiens, racine);
            }
        }

        static void VerifierObjet(Object o, string lieu, List<Probleme> liste, bool garderLiens, Object racine = null)
        {
            Object aMontrer = garderLiens ? o : racine ? racine : o;
            var so = new SerializedObject(o);
            var p = so.GetIterator();
            while (p.Next(true))
            {
                if (p.propertyType != SerializedPropertyType.ObjectReference) continue;
                if (p.objectReferenceValue == null && p.objectReferenceInstanceIDValue != 0)
                    liste.Add(new Probleme { gravite = Gravite.Erreur, ou = lieu, objet = aMontrer, quoi = $"{o.GetType().Name}.{p.propertyPath} : lien cassé (l'objet visé a disparu)" });
            }
            for (var type = o.GetType(); type != null && type != typeof(MonoBehaviour); type = type.BaseType)
                foreach (var champ in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (champ.GetCustomAttribute<ObligatoireAttribute>() == null) continue;
                    var prop = so.FindProperty(champ.Name);
                    if (prop != null && prop.propertyType == SerializedPropertyType.ObjectReference && prop.objectReferenceValue == null)
                        liste.Add(new Probleme { gravite = Gravite.Erreur, ou = lieu, objet = aMontrer, quoi = $"{o.GetType().Name}.{champ.Name} est vide (lien obligatoire)" });
                }
        }

        // Les équipements du cheval (prefabs de Prefabs/Chevaux/Equipements, posés par EquipementCheval) : ils doivent suivre les os du cheval, donc avoir des
        // maillages ANIMÉS (SkinnedMeshRenderer avec des os) — un FBX importé sans squelette (Rig « None ») en fait des maillages rigides qui ne suivent plus la
        // tête, et un objet tenu construit dessus sort vide (le licol du 2026-10-29). Ils doivent aussi être lisibles (Read/Write : les mini-jeux lisent leurs
        // sommets), comme la peau « Corps » du modèle du cheval (la coque de la tête des mini-jeux du mousqueton). Et chaque licol doit viser une pièce.
        const string DossierEquipements = "Assets/Ranch/Prefabs/Chevaux/Equipements";

        // « tout » : aussi les licols et la peau du cheval dans tous les prefabs (la vérification complète ; avant chaque essai, seulement les équipements).
        static void VerifierEquipements(List<Probleme> liste, bool tout)
        {
            if (AssetDatabase.IsValidFolder(DossierEquipements))
                foreach (var chemin in AssetDatabase.FindAssets("t:Prefab", new[] { DossierEquipements }).Select(AssetDatabase.GUIDToAssetPath))
                {
                    var piece = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                    if (!piece) continue;
                    var animes = piece.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    var source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(piece);
                    var importeur = source ? AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(source)) as ModelImporter : null;
                    if (animes.Length == 0 || animes.All(r => r.bones.Length == 0))
                        liste.Add(new Probleme
                        {
                            gravite = Gravite.Erreur, ou = chemin, objet = piece,
                            quoi = "équipement sans maillage animé (il ne suivra pas les os du cheval)" +
                                   (importeur && importeur.animationType == ModelImporterAnimationType.None ? " : son FBX est importé avec Rig « None » (mettre Generic, sans avatar)" : ""),
                        });
                    foreach (var r in animes)
                        if (r.sharedMesh && !r.sharedMesh.isReadable)
                            liste.Add(new Probleme { gravite = Gravite.Attention, ou = chemin + " : " + r.name, objet = piece, quoi = "maillage non lisible (Read/Write désactivé dans l'import du FBX)" });
                }

            if (!tout) return;
            foreach (var chemin in AssetDatabase.FindAssets("t:Prefab", new[] { DossierPrefabs }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var racine = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                if (!racine) continue;
                foreach (var licol in racine.GetComponentsInChildren<Licol>(true))
                    if (!licol.PieceSurLeCheval || !licol.PieceSurLeCheval.GetComponentInChildren<SkinnedMeshRenderer>(true))
                        liste.Add(new Probleme { gravite = Gravite.Erreur, ou = chemin + " : " + Chemin(licol.transform), objet = racine, quoi = "Licol sans pièce animée à poser sur le cheval (pieceSurLeCheval)" });
                if (racine.GetComponent<Cheval>())
                    foreach (var peau in racine.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                        if (peau.name == "Corps" && peau.sharedMesh && !peau.sharedMesh.isReadable)
                            liste.Add(new Probleme { gravite = Gravite.Erreur, ou = chemin + " : " + Chemin(peau.transform), objet = racine, quoi = "peau « Corps » non lisible : les mini-jeux du mousqueton (licol, longe) ne voient pas la tête" });
            }
        }

        // Les enums du jeu : chaque nom garde son numéro. Le fichier de référence apprend les nouvelles valeurs (ajoutées à la fin) ;
        // un numéro changé reste signalé jusqu'à « Accepter les enums actuels ».
        static void VerifierEnums(List<Probleme> liste)
        {
            var reference = LireEnums();
            var actuels = EnumsActuels();
            bool appris = false;
            foreach (var e in actuels)
            {
                if (!reference.TryGetValue(e.Key, out int ancien)) { reference[e.Key] = e.Value; appris = true; continue; }
                if (ancien != e.Value)
                    liste.Add(new Probleme
                    {
                        gravite = Gravite.Erreur, ou = "enum " + e.Key.Substring(0, e.Key.LastIndexOf('.')),
                        quoi = $"{e.Key} valait {ancien}, vaut maintenant {e.Value} : tout ce qui était réglé ou sauvé avec cette valeur change (ajouter à la fin)",
                    });
            }
            foreach (var nom in reference.Keys.Where(n => !actuels.ContainsKey(n) && actuels.Keys.Any(a => a.StartsWith(n.Substring(0, n.LastIndexOf('.') + 1)))))
                liste.Add(new Probleme { gravite = Gravite.Attention, ou = "enum", quoi = $"{nom} a disparu (les objets réglés ou sauvés avec lui deviennent invalides)" });
            if (appris) EcrireEnums(reference);
        }

        [OutilRanch("Ranch/Outils/Accepter les enums actuels (après un changement voulu)")]
        static void AccepterEnums()
        {
            EcrireEnums(EnumsActuels());
            Debug.Log("Ranch : référence des enums remise à jour.");
        }

        static Dictionary<string, int> EnumsActuels()
        {
            var d = new Dictionary<string, int>();
            foreach (var type in typeof(Joueur).Assembly.GetTypes().Where(t => t.IsEnum && t.Namespace == "Ranch"))
                foreach (var nom in System.Enum.GetNames(type))
                    d[type.FullName + "." + nom] = System.Convert.ToInt32(System.Enum.Parse(type, nom));
            return d;
        }

        static Dictionary<string, int> LireEnums()
        {
            var d = new Dictionary<string, int>();
            if (!File.Exists(FichierEnums)) return d;
            foreach (var ligne in File.ReadAllLines(FichierEnums))
            {
                int egal = ligne.LastIndexOf('=');
                if (egal > 0 && int.TryParse(ligne.Substring(egal + 1), out int v)) d[ligne.Substring(0, egal)] = v;
            }
            return d;
        }

        static void EcrireEnums(Dictionary<string, int> d)
        {
            File.WriteAllLines(FichierEnums, new[] { "# Numéros des enums du jeu (Ranch > Outils > Vérifier le projet). Ne pas modifier à la main." }
                .Concat(d.OrderBy(x => x.Key).Select(x => $"{x.Key}={x.Value}")));
            AssetDatabase.ImportAsset(FichierEnums);
        }

        static void Ecrire(List<Probleme> liste, string portee)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FichierRapport));
            File.WriteAllLines(FichierRapport, new[] { $"Vérification ({portee}) du {System.DateTime.Now:yyyy-MM-dd HH:mm} : {liste.Count} problème(s)" }
                .Concat(liste.Select(p => p.ToString())));
            if (liste.Count > 0) Debug.LogWarning($"Ranch : la vérification ({portee}) a trouvé {liste.Count} problème(s) : Ranch > Outils > Vérifier… (rapport dans Logs/Verification).");
        }

        static string Chemin(Transform t)
        {
            var parts = new List<string>();
            for (; t; t = t.parent) parts.Add(t.name);
            parts.Reverse();
            return string.Join("/", parts);
        }
    }

    public class FenetreVerification : EditorWindow
    {
        List<VerificateurProjet.Probleme> liste = new List<VerificateurProjet.Probleme>();
        Vector2 defilement;

        public static void Montrer(List<VerificateurProjet.Probleme> probleme)
        {
            var f = GetWindow<FenetreVerification>("Vérification");
            f.liste = probleme;
            f.Show();
        }

        void OnGUI()
        {
            if (liste.Count == 0) { EditorGUILayout.HelpBox("Aucun problème trouvé.", MessageType.Info); return; }
            EditorGUILayout.LabelField($"{liste.Count} problème(s)", EditorStyles.boldLabel);
            defilement = EditorGUILayout.BeginScrollView(defilement);
            foreach (var p in liste)
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(p.gravite == VerificateurProjet.Gravite.Erreur ? "Erreur" : "Attention", GUILayout.Width(60));
                    EditorGUILayout.LabelField($"{p.ou}\n{p.quoi}", EditorStyles.wordWrappedMiniLabel);
                    using (new EditorGUI.DisabledScope(!p.objet))
                        if (GUILayout.Button("Voir", GUILayout.Width(40))) { Selection.activeObject = p.objet; EditorGUIUtility.PingObject(p.objet); }
                }
            EditorGUILayout.EndScrollView();
        }
    }
}
