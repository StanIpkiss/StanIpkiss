using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Ranch.Editeur
{
    // LES VRAIS BOVINS (2026-12-20, Docs/Animaux.md « La croissance »), exportés par D:\Blender\…\Bovins\Scripts\export_unity.py dans Modeles/Bovins :
    // réglages d'import, matières, un contrôleur d'animation et sa variante par âge, un prefab de corps par âge. Puis les bêtes du jeu (Vache, Taureau,
    // Bovin, et celles du décor) : leurs cubes laissent la place aux vrais corps, UNE fois ; leurs réglages (poids, prix, faim…) ne sont pas touchés, et les
    // scènes qui les utilisent suivent. Relancer après un nouvel export : tailles et vitesses remises d'après Bovins.json, ressenti gardé.
    public static partial class ConstructeurScene
    {
        const string DossierModelesBovins = "Assets/Ranch/Modeles/Bovins", DossierCorpsBovins = "Assets/Ranch/Prefabs/Animaux/Bovins";

        [System.Serializable] class MesuresBovins { public MesureBovin[] ages; }
        [System.Serializable] class MesureBovin { public string fichier, nom; public float hauteur, avant, arriere, pas, course; }

        [OutilRanch("Ranch/Construire/Les bovins et leurs âges (depuis Blender)")]
        static void PreparerBovins() => ConstruireBovins();

        static bool ConstruireBovins()
        {
            string json = $"{DossierModelesBovins}/Bovins.json";
            if (!File.Exists(json)) { Debug.LogError($"Bovins : il manque {json} (export Blender)."); return false; }
            var mesures = JsonUtility.FromJson<MesuresBovins>(File.ReadAllText(json)).ages;
            CreerDossier(DossierModelesBovins, "Materiaux");
            CreerDossier(DossierModelesBovins, "Animations");
            CreerDossier("Assets/Ranch/Prefabs/Animaux", "Bovins");
            foreach (var m in mesures) ReglerImportBovin($"{DossierModelesBovins}/{m.fichier}.fbx");

            var matieres = new Dictionary<string, Material>
            {
                ["Bovin_Taureau"] = MatiereBovin("Taureau", "Bovin_Taureau", Color.white, 0.08f),
                ["Bovin_Vache"] = MatiereBovin("VacheRousse", "Bovin_VacheRousse", Color.white, 0.08f),
                ["Noire"] = MatiereBovin("VacheNoire", "Bovin_VacheNoire", Color.white, 0.08f),
                ["Bovin_Oeil"] = MatiereBovin("Oeil", "Bovin_Oeil", Color.white, 0.7f),
                ["Bovin_OeilTaureau"] = MatiereBovin("OeilTaureau", "Bovin_OeilTaureau", Color.white, 0.7f),
                // (les couleurs de Blender, linéaires)
                ["Bovin_Bouche"] = MatiereBovin("Bouche", null, new Color(0.047f, 0.011f, 0.014f).gamma, 0.2f),
                ["Bovin_Langue"] = MatiereBovin("Langue", null, new Color(0.27f, 0.073f, 0.064f).gamma, 0.3f),
            };

            AnimatorController commun = null;
            var corps = new Dictionary<string, CorpsBovin>();
            foreach (var m in mesures)
            {
                var clips = AssetDatabase.LoadAllAssetsAtPath($"{DossierModelesBovins}/{m.fichier}.fbx").OfType<AnimationClip>()
                    .Where(c => !c.name.StartsWith("__")).ToDictionary(c => c.name);
                if (clips.Count != 6) { Debug.LogError($"Bovins : {m.fichier} a {clips.Count} animations au lieu de 6 ({string.Join(", ", clips.Keys)})."); return false; }
                if (!commun) commun = ControleurBovin(clips);
                // une variante pour CHAQUE corps : branché droit sur le contrôleur commun refait, le petit veau glissait sans bouger les pattes
                var animations = VarianteControleur(commun, m.fichier, clips);
                var pose = CorpsDuBovin(m, animations, matieres);
                if (!pose) return false;
                corps[m.fichier] = pose;
            }

            CorpsBovin[] Ages(string debut) => mesures.Where(m => m.fichier.StartsWith(debut)).Select(m => corps[m.fichier]).ToArray();
            var agesVache = Ages("Vache");
            var agesTaureau = Ages("Taureau");
            var robesVache = new[] { matieres["Bovin_Vache"], matieres["Noire"] };
            var robesTaureau = new[] { matieres["Bovin_Taureau"] };
            if (!MettreLeVraiCorps("Vache", agesVache, robesVache, null, null) || !MettreLeVraiCorps("Taureau", agesTaureau, robesTaureau, null, null)
                || !MettreLeVraiCorps("Bovin", agesVache, robesVache, agesTaureau, robesTaureau)) return false;
            MettreCorpsDuDecor("VacheDecor", agesVache[agesVache.Length - 1], matieres["Noire"]);
            MettreCorpsDuDecor("TaureauDecor", agesTaureau[agesTaureau.Length - 1], null);
            // les premiers essais (variantes), remplacés par les vraies bêtes
            foreach (var essai in new[] { "VacheModele", "TaureauModele" }) AssetDatabase.DeleteAsset($"{DossierCorpsBovins}/{essai}.prefab");
            AssetDatabase.SaveAssets();
            PhotographierBetes();
            Debug.Log("Bovins : 8 corps prêts ; Vache, Taureau, Bovin et les bêtes du décor ont leur vrai corps ; photos du marché refaites.");
            return true;
        }

        static void ReglerImportBovin(string chemin)
        {
            var i = (ModelImporter)AssetImporter.GetAtPath(chemin);
            i.animationType = ModelImporterAnimationType.Generic;
            i.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            i.importNormals = ModelImporterNormals.Import;   // les facettes plates
            i.importTangents = ModelImporterTangents.None;
            i.importCameras = i.importLights = i.importBlendShapes = false;
            i.importAnimation = true;
            i.animationCompression = ModelImporterAnimationCompression.Off;
            i.optimizeGameObjects = false;
            i.isReadable = true;                              // (la corde du lasso se serre sur la peau)
            var clips = i.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = c.takeName.Split('|').Last();
                c.loopTime = true;
                if (c.name != "Graze") continue;
                // brouter : seulement la partie tête au sol (la descente et la remontée se font au mélange)
                float debut = c.firstFrame;
                c.firstFrame = debut + 45f;
                c.lastFrame = debut + 105f;
                c.loopPose = true;
            }
            i.clipAnimations = clips;
            i.SaveAndReimport();
        }

        static Material MatiereBovin(string nom, string texture, Color couleur, float brillance)
        {
            if (texture != null)
            {
                string image = $"{DossierModelesBovins}/{texture}.png";
                var i = (TextureImporter)AssetImporter.GetAtPath(image);
                bool oeil = texture.Contains("Oeil");
                if (!oeil && i.filterMode != FilterMode.Point)
                {
                    // une palette : un pixel par facette, jamais mélangé avec son voisin
                    i.filterMode = FilterMode.Point;
                    i.mipmapEnabled = false;
                    i.textureCompression = TextureImporterCompression.Uncompressed;
                    i.npotScale = TextureImporterNPOTScale.None;
                    i.SaveAndReimport();
                }
            }
            string chemin = $"{DossierModelesBovins}/Materiaux/Bovin{nom}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = couleur };
            m.SetFloat("_Smoothness", brillance);
            if (texture != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{DossierModelesBovins}/{texture}.png"));
            AssetDatabase.CreateAsset(m, chemin);
            return m;
        }

        // Trois états, choisis par CorpsBovin : à l'arrêt (tête levée ↔ au sol), en marche (pas ↔ course, à la cadence voulue), demi-tour sur place.
        static AnimatorController ControleurBovin(Dictionary<string, AnimationClip> clips)
        {
            string chemin = $"{DossierModelesBovins}/Animations/Bovin.controller";
            // vidé et rempli, jamais supprimé : les corps qui s'en servent le gardent
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(chemin);
            if (!c) c = AnimatorController.CreateAnimatorControllerAtPath(chemin);
            foreach (var e in c.layers[0].stateMachine.states) c.layers[0].stateMachine.RemoveState(e.state);
            foreach (var reste in AssetDatabase.LoadAllAssetsAtPath(chemin)) if (reste is BlendTree) Object.DestroyImmediate(reste, true);
            while (c.parameters.Length > 0) c.RemoveParameter(0);
            foreach (var p in new[] { "Allure", "Cadence", "Tete", "Sens" }) c.AddParameter(new AnimatorControllerParameter { name = p, type = AnimatorControllerParameterType.Float, defaultFloat = p == "Cadence" || p == "Allure" ? 1f : 0f });
            AnimatorState Etat(string nom, string parametre, bool cadence, (string clip, float seuil)[] liste)
            {
                var etat = c.CreateBlendTreeInController(nom, out BlendTree arbre, 0);
                arbre.blendType = BlendTreeType.Simple1D;
                arbre.blendParameter = parametre;
                arbre.useAutomaticThresholds = false;
                foreach (var (clip, seuil) in liste) arbre.AddChild(clips[clip], seuil);
                if (cadence) { etat.speedParameterActive = true; etat.speedParameter = "Cadence"; }
                return etat;
            }
            var arret = Etat("Arret", "Tete", false, new[] { ("Idle", 0f), ("Graze", 1f) });
            arret.speed = 0.75f;   // au repos, tout est plus lent (2026-12-20, « ça se balance trop »)
            Etat("Marche", "Allure", true, new[] { ("Walk", 1f), ("Run", 2f) });
            Etat("Tour", "Sens", true, new[] { ("Turn_Left", -1f), ("Turn_Right", 1f) });
            c.layers[0].stateMachine.defaultState = arret;
            EditorUtility.SetDirty(c);
            AssetDatabase.SaveAssets();
            return c;
        }

        static AnimatorOverrideController VarianteControleur(AnimatorController commun, string fichier, Dictionary<string, AnimationClip> clips)
        {
            string chemin = $"{DossierModelesBovins}/Animations/{fichier}.overrideController";
            var v = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(chemin);
            if (!v) { v = new AnimatorOverrideController(); AssetDatabase.CreateAsset(v, chemin); }
            v.runtimeAnimatorController = commun;
            var paires = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            foreach (var ancien in commun.animationClips.Distinct()) paires.Add(new KeyValuePair<AnimationClip, AnimationClip>(ancien, clips[ancien.name]));
            v.ApplyOverrides(paires);
            EditorUtility.SetDirty(v);
            return v;
        }

        static CorpsBovin CorpsDuBovin(MesureBovin m, RuntimeAnimatorController animations, Dictionary<string, Material> matieres)
        {
            string chemin = $"{DossierCorpsBovins}/Corps_{m.fichier}.prefab";
            var existe = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            GameObject objet;
            if (existe) objet = (GameObject)PrefabUtility.InstantiatePrefab(existe);
            else
            {
                objet = new GameObject($"Corps_{m.fichier}");
                var modele = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{DossierModelesBovins}/{m.fichier}.fbx"));
                modele.name = "Modele";
                modele.transform.SetParent(objet.transform, false);
                objet.AddComponent<CorpsBovin>();
            }
            var peau = objet.GetComponentInChildren<SkinnedMeshRenderer>();
            var noms = AssetDatabase.LoadAssetAtPath<GameObject>($"{DossierModelesBovins}/{m.fichier}.fbx").GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterials;
            if (noms.Any(n => !n || !matieres.ContainsKey(n.name)))
            {
                Debug.LogError($"Bovins : matière inconnue dans {m.fichier} ({string.Join(", ", noms.Select(n => n ? n.name : "vide"))}).");
                Object.DestroyImmediate(objet);
                return null;
            }
            peau.sharedMaterials = noms.Select(n => matieres[n.name]).ToArray();
            var animator = objet.GetComponentInChildren<Animator>();
            if (!animator) animator = objet.transform.Find("Modele").gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = animations;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var corps = objet.GetComponent<CorpsBovin>();
            Lier(corps, "animator", animator);
            Lier(corps, "peau", peau);
            Regler(corps, "nomAge", p => p.stringValue = m.nom);
            foreach (var (champ, valeur) in new[] { ("hauteur", m.hauteur), ("avant", m.avant), ("arriere", m.arriere), ("vitessePas", m.pas), ("vitesseCourse", m.course) })
                Regler(corps, champ, p => p.floatValue = valeur);
            PrefabUtility.SaveAsPrefabAsset(objet, chemin);
            Object.DestroyImmediate(objet);
            return AssetDatabase.LoadAssetAtPath<GameObject>(chemin).GetComponent<CorpsBovin>();
        }

        // Une bête du jeu : ses cubes s'en vont, ses corps par âge arrivent. Une seule fois (ensuite, ses réglages sont à Benjamin).
        static bool MettreLeVraiCorps(string nom, CorpsBovin[] ages, Material[] robes, CorpsBovin[] agesMale, Material[] robesMale)
        {
            var prefab = TrouverPrefab(nom);
            if (!prefab || !prefab.GetComponent<Bovin>()) { Debug.LogError($"Bovins : pas de prefab {nom}."); return false; }
            if (prefab.GetComponent<CroissanceBovin>()) return true;
            string chemin = AssetDatabase.GetAssetPath(prefab);
            var racine = PrefabUtility.LoadPrefabContents(chemin);
            try
            {
                var b = racine.GetComponent<Bovin>();
                foreach (var champ in new[] { "tete", "queue", "pis" }) Regler(b, champ, p => p.objectReferenceValue = null);
                foreach (var champ in new[] { "cornes", "rendusRobe" }) Regler(b, champ, p => p.arraySize = 0);
                RetirerLesCubes(racine.transform);
                var corps = (GameObject)PrefabUtility.InstantiatePrefab(ages[ages.Length - 1].gameObject, racine.transform);
                corps.name = "Corps adulte";
                var croissance = racine.AddComponent<CroissanceBovin>();
                Lier(croissance, "corpsEnPlace", corps.GetComponent<CorpsBovin>());
                RemplirListe(croissance, "ages", ages);
                RemplirListe(croissance, "robes", robes);
                if (agesMale != null) { RemplirListe(croissance, "agesMale", agesMale); RemplirListe(croissance, "robesMale", robesMale); }
                PrefabUtility.SaveAsPrefabAsset(racine, chemin);
            }
            finally { PrefabUtility.UnloadPrefabContents(racine); }
            return true;
        }

        // Une bête immobile du décor (ranch des Hill) : le vrai corps, qui respire et regarde autour de lui.
        static void MettreCorpsDuDecor(string nom, CorpsBovin modele, Material robe)
        {
            var prefab = TrouverPrefab(nom);
            if (!prefab || prefab.GetComponentInChildren<CorpsBovin>(true)) return;
            string chemin = AssetDatabase.GetAssetPath(prefab);
            var racine = PrefabUtility.LoadPrefabContents(chemin);
            try
            {
                RetirerLesCubes(racine.transform);
                var corps = (GameObject)PrefabUtility.InstantiatePrefab(modele.gameObject, racine.transform);
                if (robe) corps.GetComponent<CorpsBovin>().Habiller(robe);
                PrefabUtility.SaveAsPrefabAsset(racine, chemin);
            }
            finally { PrefabUtility.UnloadPrefabContents(racine); }
        }

        static void RetirerLesCubes(Transform racine)
        {
            for (int i = racine.childCount - 1; i >= 0; i--) Object.DestroyImmediate(racine.GetChild(i).gameObject);
        }

        static void RemplirListe(Object cible, string champ, Object[] liste) => Regler(cible, champ, p =>
        {
            p.arraySize = liste.Length;
            for (int i = 0; i < liste.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = liste[i];
        });
    }
}
