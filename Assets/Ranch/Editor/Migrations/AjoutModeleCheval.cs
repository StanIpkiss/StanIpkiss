using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ranch.Editeur
{
    // Migration (relançable : rien de ce qui existe déjà n'est écrasé) : met en place le modèle animé du cheval (Quarter Horse, fait sous
    // Blender, voir Docs/Chevaux.md « Modèle animé du cheval »). Il faut que `Modeles/Cheval/Cheval.fbx` et `Cheval_Iris.png` soient là.
    //  - Import du FBX : rig Generic, normales importées (facettes plates), pas de compression, boucle sur les clips cycliques, et ses trois
    //    matériaux remplacés par ceux de `Genere/Materiaux` (un remplacement déjà posé est gardé).
    //  - Matériaux (créés une fois) : `ChevalPelage` et `ChevalCrins` (shader Ranch/CouleurSommets : la couleur est dans les sommets ;
    //    les crins sont visibles des deux côtés), `ChevalOeil` (URP Lit, texture de l'iris).
    //  - `Modeles/Cheval/Cheval.controller` (créé une fois : pour le refaire, le supprimer puis relancer).
    //  - Prefab `Prefabs/Chevaux/ChevalModele` (créé une fois) : le modèle à l'échelle d'un vrai cheval, son Animator, le regard
    //    (`RegardCheval`). C'est un prefab À PART : le prefab `Cheval` (cubes, avec son script, ses réglages et sa saleté) n'est pas touché.
    // Lancée seule une fois quand le FBX est là mais pas le prefab (au premier chargement des scripts).
    public static class AjoutModeleCheval
    {
        const string Dossier = "Assets/Ranch/Modeles/Cheval";
        const string CheminFbx = Dossier + "/Cheval.fbx";
        const string CheminIris = Dossier + "/Cheval_Iris.png";
        const string CheminControleur = Dossier + "/Cheval.controller";
        const string DossierMateriaux = "Assets/Ranch/Genere/Materiaux";
        const string CheminPrefab = "Assets/Ranch/Prefabs/Chevaux/ChevalModele.prefab";

        // Le modèle fait 0,57 m au garrot dans Blender ; ×2,8 : un dos à 1,6 m, comme le cheval en cubes.
        const float EchelleModele = 2.8f;

        // Seuils de vitesse (m/s) des allures, avec une marge de retour (hystérésis) pour que l'état ne clignote pas.
        const float SeuilMarche = 0.3f, SeuilArret = 0.2f;
        const float SeuilTrot = 3f, RetourMarche = 2.6f;
        const float SeuilCanter = 6f, RetourTrot = 5.6f;
        const float SeuilGalop = 8f, RetourCanter = 7.6f;
        const float Fondu = 0.2f;

        static readonly string[] ClipsEnBoucle =
        {
            "walk", "walk_back", "trot", "canter", "gallop", "idle_main", "idle_eating", "idle_look_left", "idle_look_right", "turn_left", "turn_right",
        };
        static readonly string[] ClipsAttendus = ClipsEnBoucle.Concat(new[] { "rear", "jump_full" }).ToArray();

        // « Squelette|walk » -> « walk »
        static string NomCourt(string nom) => nom.Contains("|") ? nom.Substring(nom.LastIndexOf('|') + 1) : nom;

        [InitializeOnLoadMethod]
        static void LancerSiIncomplet()
        {
            EditorApplication.delayCall += () =>
            {
                if (!System.IO.File.Exists(CheminFbx) || !System.IO.File.Exists(CheminIris)) return;
                if (AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefab) == null) Lancer();
            };
        }

        [MenuItem("Ranch/Migrations/Cheval : importer le modèle animé (Quarter Horse)")]
        public static void Lancer()
        {
            if (!System.IO.File.Exists(CheminFbx) || !System.IO.File.Exists(CheminIris))
            {
                Debug.LogError($"Cheval : {CheminFbx} et {CheminIris} sont introuvables (export Blender : D:\\Blender\\Projects\\MyRanch\\Animals\\Horses\\Scripts\\export_unity.py).");
                return;
            }
            var shader = Shader.Find("Ranch/CouleurSommets");
            if (shader == null)
            {
                Debug.LogError("Cheval : le shader Ranch/CouleurSommets est introuvable (Assets/Ranch/Shaders/CouleurSommets.shader).");
                return;
            }

            var pelage = Materiau("ChevalPelage", () => new Material(shader) { name = "ChevalPelage" }, m => m.SetFloat("_Lissage", 0.12f));
            var crins = Materiau("ChevalCrins", () => new Material(shader) { name = "ChevalCrins" }, m =>
            {
                m.SetFloat("_Lissage", 0.05f);
                m.SetFloat("_Cull", 0f);   // des rubans : visibles des deux côtés
            });
            var oeil = Materiau("ChevalOeil", () =>
            {
                var lit = Shader.Find("Universal Render Pipeline/Lit");
                var m = new Material(lit) { name = "ChevalOeil" };
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(CheminIris));
                m.SetFloat("_Smoothness", 0.7f);
                return m;
            }, null);

            var clips = ReglerImport(pelage, crins, oeil);
            if (clips == null) return;
            var controleur = AssetDatabase.LoadAssetAtPath<AnimatorController>(CheminControleur) ?? ConstruireControleur(clips);
            CreerPrefab(controleur);
            AssetDatabase.SaveAssets();
            Debug.Log("Cheval : modèle animé en place (Prefabs/Chevaux/ChevalModele, Modeles/Cheval/Cheval.controller).");
        }

        // Le matériau existant est gardé tel quel ; sinon on le crée.
        static Material Materiau(string nom, System.Func<Material> creer, System.Action<Material> regler)
        {
            string chemin = $"{DossierMateriaux}/{nom}.mat";
            var existant = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (existant != null) return existant;
            var m = creer();
            regler?.Invoke(m);
            AssetDatabase.CreateAsset(m, chemin);
            return m;
        }

        // Règle l'importeur du FBX ; rend les clips par leur nom court (« walk »). Null si quelque chose manque.
        static Dictionary<string, AnimationClip> ReglerImport(Material pelage, Material crins, Material oeil)
        {
            var importeur = AssetImporter.GetAtPath(CheminFbx) as ModelImporter;
            if (importeur == null)
            {
                Debug.LogError($"Cheval : {CheminFbx} n'a pas d'importeur de modèle.");
                return null;
            }
            importeur.animationType = ModelImporterAnimationType.Generic;
            importeur.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importeur.importNormals = ModelImporterNormals.Import;
            importeur.importBlendShapes = true;     // morphologies Athletique / Robuste (shape keys de Blender, 2026-11-02)
            importeur.importCameras = false;
            importeur.importLights = false;
            importeur.animationCompression = ModelImporterAnimationCompression.Off;
            importeur.optimizeGameObjects = false;   // les os restent des Transform (le regard tourne les globes)
            importeur.isReadable = true;             // PelageModele lit les mèches et le corps (la brosse couche les mèches qu'elle touche)

            // Les trois matériaux du FBX sont remplacés par les nôtres (sauf si un remplacement est déjà posé).
            var deja = importeur.GetExternalObjectMap();
            void Remplacer(string nom, Material materiau)
            {
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), nom);
                if (!deja.ContainsKey(id) || deja[id] == null) importeur.AddRemap(id, materiau);
            }
            Remplacer("Cheval_Pelage", pelage);
            Remplacer("Cheval_Crins", crins);
            Remplacer("Cheval_Oeil", oeil);

            // Un clip par prise (« Squelette|walk »). Les réglages déjà posés sur un clip sont gardés ; un clip neuf reçoit sa boucle.
            var reglesExistants = importeur.clipAnimations;
            var regles = new List<ModelImporterClipAnimation>();
            foreach (var parDefaut in importeur.defaultClipAnimations)
            {
                var clip = reglesExistants.FirstOrDefault(c => c.takeName == parDefaut.takeName);
                if (clip == null)
                {
                    clip = parDefaut;
                    bool boucle = ClipsEnBoucle.Contains(NomCourt(parDefaut.name));
                    clip.loopTime = boucle;
                    clip.loopPose = boucle;
                }
                clip.name = parDefaut.name;
                regles.Add(clip);
            }
            importeur.clipAnimations = regles.ToArray();
            importeur.SaveAndReimport();

            var clips = AssetDatabase.LoadAllAssetsAtPath(CheminFbx)
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__"))
                .GroupBy(c => NomCourt(c.name))
                .ToDictionary(g => g.Key, g => g.First());
            var manquants = ClipsAttendus.Where(n => !clips.ContainsKey(n)).ToList();
            if (manquants.Count > 0)
            {
                Debug.LogError($"Cheval : clips introuvables dans le FBX : {string.Join(", ", manquants)}. Trouvés : {string.Join(", ", clips.Keys)}.");
                return null;
            }
            return clips;
        }

        // ───── Le contrôleur ─────
        // Paramètres : Vitesse (m/s au sol), Mange, Recule (bool), Tourne (-1 gauche, +1 droite, sur place), et les gestes ponctuels Cabre, Saute,
        // RegardeGauche, RegardeDroite (trigger). États : Repos (par défaut), Marche, Trot, Canter, Galop, Manger, Recul, TourneGauche, TourneDroite,
        // Cabrage, Saut, RegardGauche, RegardDroite. Pas de script qui le pilote pour l'instant (voir Docs/Chevaux.md).
        static AnimatorController ConstruireControleur(Dictionary<string, AnimationClip> clips)
        {
            var controleur = AnimatorController.CreateAnimatorControllerAtPath(CheminControleur);
            controleur.AddParameter("Vitesse", AnimatorControllerParameterType.Float);
            controleur.AddParameter("Tourne", AnimatorControllerParameterType.Float);
            controleur.AddParameter("Mange", AnimatorControllerParameterType.Bool);
            controleur.AddParameter("Recule", AnimatorControllerParameterType.Bool);
            controleur.AddParameter("Galop", AnimatorControllerParameterType.Bool);
            controleur.AddParameter("Cabre", AnimatorControllerParameterType.Trigger);
            controleur.AddParameter("Saute", AnimatorControllerParameterType.Trigger);
            controleur.AddParameter("RegardeGauche", AnimatorControllerParameterType.Trigger);
            controleur.AddParameter("RegardeDroite", AnimatorControllerParameterType.Trigger);

            var machine = controleur.layers[0].stateMachine;
            AnimatorState Etat(string nom, string clip, float x, float y)
            {
                var etat = machine.AddState(nom, new Vector3(x, y, 0));
                etat.motion = clips[clip];
                etat.writeDefaultValues = true;
                return etat;
            }
            var repos = Etat("Repos", "idle_main", 0, 0);
            var marche = Etat("Marche", "walk", 300, -240);
            var trot = Etat("Trot", "trot", 560, -240);
            var canter = Etat("Canter", "canter", 820, -240);
            var galop = Etat("Galop", "gallop", 1080, -240);
            var manger = Etat("Manger", "idle_eating", -300, -120);
            var recul = Etat("Recul", "walk_back", 300, -60);
            var tourneGauche = Etat("TourneGauche", "turn_left", -300, 60);
            var tourneDroite = Etat("TourneDroite", "turn_right", -300, 180);
            var cabrage = Etat("Cabrage", "rear", 300, 120);
            var saut = Etat("Saut", "jump_full", 700, 120);
            var regardGauche = Etat("RegardGauche", "idle_look_left", 0, 240);
            var regardDroite = Etat("RegardDroite", "idle_look_right", 0, 340);
            machine.defaultState = repos;

            // Un fondu de `Fondu` s depuis l'état courant, à n'importe quelle phase.
            void Fondu_(AnimatorState de, AnimatorState vers, params (string nom, AnimatorConditionMode mode, float seuil)[] conditions)
            {
                var t = de.AddTransition(vers);
                t.hasExitTime = false;
                t.hasFixedDuration = true;
                t.duration = Fondu;
                foreach (var c in conditions) t.AddCondition(c.mode, c.seuil, c.nom);
            }
            // Une sortie à la fin du clip (un geste ponctuel), puis ce qui convient à la vitesse du moment.
            void FinDuGeste(AnimatorState de, AnimatorState vers, params (string nom, AnimatorConditionMode mode, float seuil)[] conditions)
            {
                var t = de.AddTransition(vers);
                t.hasExitTime = true;
                t.exitTime = 0.92f;
                t.hasFixedDuration = true;
                t.duration = Fondu;
                foreach (var c in conditions) t.AddCondition(c.mode, c.seuil, c.nom);
            }
            (string, AnimatorConditionMode, float) PlusQue(float v) => ("Vitesse", AnimatorConditionMode.Greater, v);
            (string, AnimatorConditionMode, float) MoinsQue(float v) => ("Vitesse", AnimatorConditionMode.Less, v);
            (string, AnimatorConditionMode, float) Vrai(string nom) => (nom, AnimatorConditionMode.If, 0f);
            (string, AnimatorConditionMode, float) Faux(string nom) => (nom, AnimatorConditionMode.IfNot, 0f);

            // Repos
            Fondu_(repos, marche, PlusQue(SeuilMarche));
            Fondu_(repos, manger, Vrai("Mange"));
            Fondu_(repos, recul, Vrai("Recule"));
            Fondu_(repos, tourneGauche, ("Tourne", AnimatorConditionMode.Less, -0.3f), MoinsQue(SeuilMarche));
            Fondu_(repos, tourneDroite, ("Tourne", AnimatorConditionMode.Greater, 0.3f), MoinsQue(SeuilMarche));
            Fondu_(repos, cabrage, Vrai("Cabre"));
            Fondu_(repos, saut, Vrai("Saute"));
            Fondu_(repos, regardGauche, Vrai("RegardeGauche"));
            Fondu_(repos, regardDroite, Vrai("RegardeDroite"));
            // Les allures : on monte d'une, on descend d'une (ou à l'arrêt directement) ; un saut depuis n'importe laquelle.
            Fondu_(marche, repos, MoinsQue(SeuilArret));
            Fondu_(marche, trot, PlusQue(SeuilTrot));
            Fondu_(marche, recul, Vrai("Recule"));
            Fondu_(marche, cabrage, Vrai("Cabre"));
            Fondu_(trot, marche, MoinsQue(RetourMarche));
            Fondu_(trot, canter, PlusQue(SeuilCanter));
            Fondu_(trot, repos, MoinsQue(SeuilArret));
            Fondu_(canter, trot, MoinsQue(RetourTrot));
            Fondu_(canter, galop, PlusQue(SeuilGalop));
            Fondu_(canter, repos, MoinsQue(SeuilArret));
            Fondu_(galop, canter, MoinsQue(RetourCanter));
            Fondu_(galop, repos, MoinsQue(SeuilArret));
            foreach (var allure in new[] { marche, trot, canter, galop }) Fondu_(allure, saut, Vrai("Saute"));
            // Les états de repos particuliers
            Fondu_(manger, repos, Faux("Mange"));
            Fondu_(manger, marche, PlusQue(SeuilMarche));
            Fondu_(recul, repos, Faux("Recule"));
            Fondu_(tourneGauche, repos, ("Tourne", AnimatorConditionMode.Greater, -0.15f));
            Fondu_(tourneGauche, marche, PlusQue(SeuilMarche));
            Fondu_(tourneDroite, repos, ("Tourne", AnimatorConditionMode.Less, 0.15f));
            Fondu_(tourneDroite, marche, PlusQue(SeuilMarche));
            // Les gestes ponctuels
            FinDuGeste(cabrage, repos);
            FinDuGeste(regardGauche, repos);
            FinDuGeste(regardDroite, repos);
            FinDuGeste(saut, galop, PlusQue(SeuilGalop));
            FinDuGeste(saut, canter, PlusQue(SeuilCanter));
            FinDuGeste(saut, trot, PlusQue(SeuilTrot));
            FinDuGeste(saut, marche, PlusQue(SeuilMarche));
            FinDuGeste(saut, repos);

            AjouterGalopDirect(controleur);
            RegleDepartDuSaut(controleur);
            AssetDatabase.SaveAssets();
            MangerAHauteur(controleur);
            return controleur;
        }

        // Le galop demandé ([Maj], paramètre Galop) : on passe directement de la marche, du trot ou du canter au galop, sans suivre la vitesse
        // d'allure en allure (marche > trot > canter > galop), avec un fondu un peu plus long. Tant que Galop est vrai, le galop ne retombe pas
        // sur le canter faute de vitesse (il accélère encore). Relançable sur un contrôleur existant : ce qui est déjà là n'est pas refait.
        const float FonduGalopDirect = 0.6f, AncienFonduGalopDirect = 0.35f;

        [MenuItem("Ranch/Migrations/Cheval : régler le contrôleur (galop direct, départ du saut)")]
        public static void AjouterGalopDirectAuControleur()
        {
            var controleur = AssetDatabase.LoadAssetAtPath<AnimatorController>(CheminControleur);
            if (controleur == null)
            {
                Debug.LogError($"Cheval : {CheminControleur} introuvable (lance d'abord « Cheval : importer le modèle animé »).");
                return;
            }
            AjouterGalopDirect(controleur);
            RegleDepartDuSaut(controleur);
            MangerAHauteur(controleur);
            AssetDatabase.SaveAssets();
            Debug.Log("Cheval : contrôleur réglé (galop direct depuis la marche, le trot et le canter ; départ du saut ; manger à hauteur).");
        }

        // Manger à toute hauteur (2026-10-28, animation procédurale, Docs/Procedural.md) : l'état « Manger » mélange les deux clips entiers selon
        // `HauteurRepas` (0 : idle_eating, la tête au sol, comme avant ; 1 : idle_main, la tête haute). Le dos, le cou et les pattes bougent ensemble
        // comme dans les clips (les sabots restent posés) ; CouProcedural ne fait ensuite que les derniers centimètres. Les deux clips ont la même
        // durée (12 s) : la descente de la tête reste au même moment. Relançable : déjà fait, rien ne change.
        static void MangerAHauteur(AnimatorController controleur)
        {
            if (!controleur.parameters.Any(p => p.name == "HauteurRepas")) controleur.AddParameter("HauteurRepas", AnimatorControllerParameterType.Float);
            var machine = controleur.layers[0].stateMachine;
            var manger = machine.states.Select(e => e.state).FirstOrDefault(s => s.name == "Manger");
            var repos = machine.states.Select(e => e.state).FirstOrDefault(s => s.name == "Repos");
            if (manger == null || repos == null || manger.motion is BlendTree) return;
            if (!(manger.motion is AnimationClip auSol) || !(repos.motion is AnimationClip teteHaute)) return;
            var arbre = new BlendTree
            {
                name = "MangerAHauteur",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "HauteurRepas",
                useAutomaticThresholds = false,
                hideFlags = HideFlags.HideInHierarchy,
            };
            arbre.AddChild(auSol, 0f);
            arbre.AddChild(teteHaute, 1f);
            AssetDatabase.AddObjectToAsset(arbre, controleur);
            manger.motion = arbre;
            EditorUtility.SetDirty(controleur);
        }

        // Le clip jump_full démarre accroupi (les postérieurs ne poussent qu'à 0,47 s de ses 1,1 s) alors que le cheval quitte le sol tout de suite :
        // on entre dans le clip à 0,39 s (offset 0,355), avec un fondu court. ChevalAnimation règle la vitesse de lecture pour qu'il retombe
        // avec le cheval. Relançable ; un offset ou un fondu changés à la main (autres valeurs que celles d'origine) sont gardés.
        const float OffsetSaut = 0.39f / 1.1f, FonduSaut = 0.08f;

        static void RegleDepartDuSaut(AnimatorController controleur)
        {
            var machine = controleur.layers[0].stateMachine;
            var saut = machine.states.Select(e => e.state).FirstOrDefault(s => s.name == "Saut");
            if (saut == null) return;
            foreach (var etat in machine.states.Select(e => e.state))
                foreach (var t in etat.transitions)
                {
                    if (t.destinationState != saut) continue;
                    if (Mathf.Approximately(t.offset, 0f)) t.offset = OffsetSaut;
                    if (Mathf.Approximately(t.duration, Fondu)) t.duration = FonduSaut;
                }
            EditorUtility.SetDirty(controleur);
        }

        static void AjouterGalopDirect(AnimatorController controleur)
        {
            if (!controleur.parameters.Any(p => p.name == "Galop")) controleur.AddParameter("Galop", AnimatorControllerParameterType.Bool);
            var machine = controleur.layers[0].stateMachine;
            AnimatorState Etat(string nom) => machine.states.Select(e => e.state).FirstOrDefault(s => s.name == nom);
            var galop = Etat("Galop");
            if (galop == null) return;
            foreach (var nom in new[] { "Marche", "Trot", "Canter" })
            {
                var de = Etat(nom);
                if (de == null) continue;
                bool dejaLa = de.transitions.Any(t => t.destinationState == galop && t.conditions.Any(c => c.parameter == "Galop"));
                if (dejaLa)
                {
                    // Un fondu plus long qu'avant (0,35 s -> 0,6 s) ; une durée que Benjamin a changée est laissée.
                    foreach (var existante in de.transitions)
                        if (existante.destinationState == galop && existante.conditions.Any(c => c.parameter == "Galop") && Mathf.Approximately(existante.duration, AncienFonduGalopDirect))
                            existante.duration = FonduGalopDirect;
                    continue;
                }
                var t = new AnimatorStateTransition { destinationState = galop, hasExitTime = false, hasFixedDuration = true, duration = FonduGalopDirect };
                t.AddCondition(AnimatorConditionMode.If, 0f, "Galop");
                AssetDatabase.AddObjectToAsset(t, controleur);
                // En premier : elle passe avant la montée d'allure par la vitesse.
                de.transitions = new[] { t }.Concat(de.transitions).ToArray();
            }
            // Le galop ne retombe pas sur le canter tant que Galop est demandé.
            foreach (var t in galop.transitions)
            {
                if (t.destinationState == null || t.destinationState.name != "Canter") continue;
                if (t.conditions.Any(c => c.parameter == "Galop")) continue;
                t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Galop");
            }
            EditorUtility.SetDirty(controleur);
        }

        // ───── Le prefab ─────
        static void CreerPrefab(AnimatorController controleur)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefab) != null) return;   // jamais écrasé : ses réglages sont à Benjamin
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(CheminFbx);
            var racine = new GameObject("ChevalModele");
            try
            {
                var modele = (GameObject)PrefabUtility.InstantiatePrefab(fbx, racine.transform);
                modele.name = "Modele";
                modele.transform.localScale = Vector3.one * EchelleModele;

                var animator = modele.GetComponent<Animator>();
                if (animator == null) animator = modele.AddComponent<Animator>();
                animator.runtimeAnimatorController = controleur;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                // Les crins ne projettent pas d'ombre (des rubans) ; les boîtes englobantes sont élargies : un cheval qui se cabre ou saute
                // sort de celle du maillage au repos et disparaîtrait de l'écran.
                foreach (var rendu in modele.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (rendu.name == "Criniere" || rendu.name == "Queue") rendu.shadowCastingMode = ShadowCastingMode.Off;
                    var boite = rendu.localBounds;
                    boite.extents += Vector3.one * 0.45f;
                    rendu.localBounds = boite;
                }

                var regard = racine.AddComponent<RegardCheval>();
                var so = new SerializedObject(regard);
                so.FindProperty("oeilGauche").objectReferenceValue = Chercher(modele.transform, "eye_L");
                so.FindProperty("oeilDroit").objectReferenceValue = Chercher(modele.transform, "eye_R");
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(racine, CheminPrefab);
            }
            finally
            {
                Object.DestroyImmediate(racine);
            }
        }

        static Transform Chercher(Transform racine, string nom)
        {
            foreach (var t in racine.GetComponentsInChildren<Transform>(true))
                if (t.name == nom) return t;
            Debug.LogWarning($"Cheval : l'os « {nom} » est introuvable dans le modèle.");
            return null;
        }
    }
}
