using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (relançable : rien de ce qui existe déjà n'est écrasé) : met en place le modèle animé du joueur (pack « Modular Man »,
    // squelette Unreal, animations complétées sous Blender, voir Docs/Joueur.md « Modèle animé du joueur »). Il faut que
    // `Modeles/Joueur/Joueur.fbx` et `Joueur_Couleurs.png` soient là (export : D:\Blender\Projects\MyRanch\Personnages\Scripts\export_unity.py).
    //  - Import du FBX : rig Humanoid (Avatar depuis le modèle), normales importées (facettes plates), pas de compression, formes du visage gardées,
    //    clips sur place (rotation, hauteur et position de la racine cuites dans la pose), sauf Turn_L / Turn_R dont la rotation (90°)
    //    reste en mouvement de racine ; boucle sur les clips cycliques. Le matériau du FBX (en chrome à l'import) est remplacé par le nôtre.
    //  - `Genere/Materiaux/JoueurCouleurs` (URP Lit mat, la palette en texture, créé une fois).
    //  - `Modeles/Joueur/JoueurCorps.controller` (créé une fois) : un état par clip (essais), plus le déplacement piloté par CorpsJoueur
    //    (`ReglerDeplacement`, ajouté aussi à un contrôleur déjà créé).
    //  - Prefab `Prefabs/Joueur/JoueurModele` (créé une fois) : le modèle tourné vers +Z, son Animator. À PART : le prefab `Joueur` n'est pas touché.
    // Lancée seule une fois quand le FBX est là mais pas le prefab (au premier chargement des scripts).
    public static class AjoutModeleJoueur
    {
        const string Dossier = "Assets/Ranch/Modeles/Joueur";
        const string CheminFbx = Dossier + "/Joueur.fbx";
        const string CheminPalette = Dossier + "/Joueur_Couleurs.png";
        // Contrôleur neuf (2026-10-26) : « Joueur.controller » avait été écrasé pendant un import alors qu'il était ouvert dans l'onglet
        // Animator de Benjamin ; une copie vide restait en mémoire et revenait à chaque partie. L'ancien fichier n'est plus utilisé.
        const string CheminControleur = Dossier + "/JoueurCorps.controller";
        const string CheminMateriau = "Assets/Ranch/Genere/Materiaux/JoueurCouleurs.mat";
        const string CheminPrefab = "Assets/Ranch/Prefabs/Joueur/JoueurModele.prefab";
        const string MateriauDuFbx = "M_Main_colors";
        const string CleAnimationsCompletees = "Ranch.AjoutModeleJoueur.AnimationsCompletees";

        static readonly string[] ClipsEnBoucle =
        {
            "Idle", "Walk_1", "Walk_cargo", "Walk_Back", "Run_1", "Strafe_L", "Strafe_R", "Crouch_idle", "Fight_idle_1", "Fall",
            "Strafe_Run_L", "Strafe_Run_R", "Run_Back", "Crouch_Low", "Crouch_Walk", "Crouch_Walk_Back", "Crouch_Strafe_L", "Crouch_Strafe_R",
        };
        // La rotation de ces clips fait partie du geste (un quart de tour) : elle sort en mouvement de racine.
        static readonly string[] ClipsQuiTournent = { "Turn_L", "Turn_R" };
        static readonly string[] ClipsAttendus =
        {
            "Idle", "Walk_1", "Walk_Back", "Run_1", "Strafe_L", "Strafe_R", "Turn_L", "Turn_R", "Jump", "Fall", "Crouch", "Crouch_idle",
        };

        // « root|Walk_1 » -> « Walk_1 »
        static string NomCourt(string nom) => nom.Contains("|") ? nom.Substring(nom.LastIndexOf('|') + 1) : nom;

        [InitializeOnLoadMethod]
        static void LancerSiIncomplet()
        {
            EditorApplication.delayCall += QuandUnityEstPret;
        }

        // Pas pendant une compilation ou un import : les assets y sont parfois introuvables, et ce qu'on y modifie peut être perdu.
        static void QuandUnityEstPret()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.delayCall += QuandUnityEstPret;
                return;
            }
            PreparerSiBesoin();
        }

        // Aussi appelée par le banc d'essai avant le mode Jeu : en batch, le delayCall ne passe pas à temps. Relance le réglage quand le prefab
        // manque, ou quand le FBX réexporté a des clips neufs (un FBX déjà réglé n'importe que les clips de sa liste) ; complète le contrôleur.
        public static void PreparerSiBesoin()
        {
            if (!System.IO.File.Exists(CheminFbx) || !System.IO.File.Exists(CheminPalette)) return;
            AssurerCalqueTete();
            var importeur = AssetImporter.GetAtPath(CheminFbx) as ModelImporter;
            bool clipsNeufs = importeur != null && importeur.clipAnimations.Length > 0
                              && importeur.clipAnimations.Length < importeur.defaultClipAnimations.Length;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefab) == null || clipsNeufs) Lancer();
            else
            {
                // Un contrôleur vidé est reconstruit ; créé par une version d'avant (sans le déplacement), il est complété ; ce qui est là
                // n'est pas refait. S'il n'existe pas encore (contrôleur neuf), il est créé et le prefab est rebranché dessus.
                var controleur = ControleurExistant();
                if (controleur == null && !System.IO.File.Exists(CheminControleur)) controleur = ConstruireControleur(ClipsDuFbx());
                if (controleur)
                {
                    ReparerSiVide(controleur);
                    ReglerDeplacement(controleur);
                    // Les clips ajoutés aux mélanges (courses, accroupi) : UNE SEULE FOIS tout seul (audit du 2026-11-17, drapeau EditorPrefs) ;
                    // un clip que Benjamin retire ensuite du contrôleur ne revient plus à chaque chargement. Le menu « importer le modèle
                    // animé » (Lancer) et un contrôleur reconstruit les complètent toujours.
                    if (!EditorPrefs.GetBool(CleAnimationsCompletees, false))
                    {
                        CompleterAnimations(controleur);
                        EditorPrefs.SetBool(CleAnimationsCompletees, true);
                    }
                    RebrancherPrefab(controleur);
                    OublierAnnulations(controleur);   // l'historique déjà accumulé (constructions d'avant)
                }
            }
        }

        [OutilRanch("Ranch/Outils/Joueur : importer le modèle animé (Modular Man)")]
        public static void Lancer()
        {
            if (!System.IO.File.Exists(CheminFbx) || !System.IO.File.Exists(CheminPalette))
            {
                Debug.LogError($"Joueur : {CheminFbx} et {CheminPalette} sont introuvables (export Blender : D:\\Blender\\Projects\\MyRanch\\Personnages\\Scripts\\export_unity.py).");
                return;
            }
            ReglerPalette();
            var materiau = Materiau();
            var clips = ReglerImport(materiau);
            if (clips == null) return;
            var controleur = ControleurExistant();
            if (controleur == null)
            {
                if (System.IO.File.Exists(CheminControleur))
                {
                    Debug.LogError($"Joueur : {CheminControleur} existe mais ne se charge pas : il n'est pas recréé (relancer le menu plus tard).");
                    return;
                }
                controleur = ConstruireControleur(clips);
            }
            ReparerSiVide(controleur);
            ReglerDeplacement(controleur);
            CompleterAnimations(controleur);
            CreerPrefab(controleur);
            RebrancherPrefab(controleur);
            AssetDatabase.SaveAssets();
            Debug.Log($"Joueur : modèle animé en place (Prefabs/Joueur/JoueurModele, {CheminControleur}).");
        }

        // Le calque de la tête du joueur (CorpsJoueur.CalqueTete) : la caméra du joueur ne le voit pas, tout le reste si. Ajouté une fois dans
        // les réglages du projet (TagManager), au premier emplacement libre (8 à 31).
        public static void AssurerCalqueTete()
        {
            if (LayerMask.NameToLayer(CorpsJoueur.CalqueTete) >= 0) return;
            var gestion = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var calques = gestion.FindProperty("layers");
            for (int i = 8; i < calques.arraySize; i++)
            {
                var calque = calques.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(calque.stringValue)) continue;
                calque.stringValue = CorpsJoueur.CalqueTete;
                gestion.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log($"Joueur : calque « {CorpsJoueur.CalqueTete} » ajouté (n° {i}) : la tête du joueur est cachée pour sa seule caméra.");
                return;
            }
            Debug.LogWarning($"Joueur : plus de calque libre pour « {CorpsJoueur.CalqueTete} » : la tête du joueur ne projettera que son ombre.");
        }

        // La palette (128 x 128, une couleur par case) : sans filtrage ni mipmaps, sinon les cases voisines bavent sur les facettes.
        static void ReglerPalette()
        {
            var importeur = AssetImporter.GetAtPath(CheminPalette) as TextureImporter;
            if (importeur == null || (importeur.filterMode == FilterMode.Point && !importeur.mipmapEnabled)) return;
            importeur.filterMode = FilterMode.Point;
            importeur.mipmapEnabled = false;
            importeur.textureCompression = TextureImporterCompression.Uncompressed;
            importeur.SaveAndReimport();
        }

        // Le matériau existant est gardé tel quel ; sinon on le crée : mat, sans métal (le FBX arrive en chrome).
        static Material Materiau()
        {
            var existant = AssetDatabase.LoadAssetAtPath<Material>(CheminMateriau);
            if (existant != null) return existant;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "JoueurCouleurs" };
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(CheminPalette));
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.15f);
            AssetDatabase.CreateAsset(m, CheminMateriau);
            return m;
        }

        // Règle l'importeur du FBX ; rend les clips par leur nom court (« Walk_1 »). Null si quelque chose manque.
        static Dictionary<string, AnimationClip> ReglerImport(Material materiau)
        {
            var importeur = AssetImporter.GetAtPath(CheminFbx) as ModelImporter;
            if (importeur == null)
            {
                Debug.LogError($"Joueur : {CheminFbx} n'a pas d'importeur de modèle.");
                return null;
            }
            importeur.animationType = ModelImporterAnimationType.Human;
            importeur.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importeur.importNormals = ModelImporterNormals.Import;
            importeur.importBlendShapes = true;    // expressions du visage (clignement, sourire...), pour plus tard
            importeur.importCameras = false;
            importeur.importLights = false;
            importeur.animationCompression = ModelImporterAnimationCompression.Off;

            var deja = importeur.GetExternalObjectMap();
            var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), MateriauDuFbx);
            if (!deja.ContainsKey(id) || deja[id] == null) importeur.AddRemap(id, materiau);

            // Un clip par prise (« root|Walk_1 »). Les réglages déjà posés sur un clip sont gardés ; un clip neuf reçoit les nôtres.
            var reglesExistants = importeur.clipAnimations;
            var regles = new List<ModelImporterClipAnimation>();
            foreach (var parDefaut in importeur.defaultClipAnimations)
            {
                var clip = reglesExistants.FirstOrDefault(c => c.takeName == parDefaut.takeName);
                if (clip == null)
                {
                    clip = parDefaut;
                    string nom = NomCourt(parDefaut.name);
                    bool boucle = ClipsEnBoucle.Contains(nom);
                    clip.loopTime = boucle;
                    clip.loopPose = boucle;
                    // Les clips sont faits sur place : la racine ne bouge pas, on cuit tout dans la pose (pas de dérive) ;
                    // hauteur d'après la pose d'origine (les pieds au sol), sauf la rotation des quarts de tour.
                    clip.lockRootRotation = !ClipsQuiTournent.Contains(nom);
                    clip.keepOriginalOrientation = true;
                    clip.lockRootHeightY = true;
                    clip.keepOriginalPositionY = true;
                    clip.lockRootPositionXZ = true;
                    clip.keepOriginalPositionXZ = true;
                }
                clip.name = parDefaut.name;
                regles.Add(clip);
            }
            importeur.clipAnimations = regles.ToArray();
            importeur.SaveAndReimport();

            var avatar = AssetDatabase.LoadAllAssetsAtPath(CheminFbx).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
                Debug.LogError("Joueur : l'Avatar Humanoid n'a pas pu être créé depuis le squelette (voir l'onglet Rig du FBX, « Configure »).");

            var clips = AssetDatabase.LoadAllAssetsAtPath(CheminFbx)
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__"))
                .GroupBy(c => NomCourt(c.name))
                .ToDictionary(g => g.Key, g => g.First());
            var manquants = ClipsAttendus.Where(n => !clips.ContainsKey(n)).ToList();
            if (manquants.Count > 0)
            {
                Debug.LogError($"Joueur : clips introuvables dans le FBX : {string.Join(", ", manquants)}. Trouvés : {string.Join(", ", clips.Keys)}.");
                return null;
            }
            return clips;
        }

        // Un état par clip (rangés en grille), Idle par défaut, aucune transition : la logique (vitesse, direction, accroupi, saut, coop)
        // se décide avec Benjamin au moment de brancher le modèle sur le Joueur.
        static AnimatorController ConstruireControleur(Dictionary<string, AnimationClip> clips)
        {
            var controleur = AnimatorController.CreateAnimatorControllerAtPath(CheminControleur);
            RemplirControleur(controleur, clips);
            return controleur;
        }

        // Le contrôleur existant, jamais recréé par-dessus : pendant un import, Unity peut ne pas le rendre alors que le fichier est là (c'est
        // ce qui l'a vidé chez Benjamin le 2026-10-26 : recréé vide, et les modifications suivantes perdues). Null si le fichier n'existe pas.
        static AnimatorController ControleurExistant()
        {
            if (!System.IO.File.Exists(CheminControleur)) return null;
            var controleur = AssetDatabase.LoadAssetAtPath<AnimatorController>(CheminControleur);
            if (controleur) return controleur;
            AssetDatabase.ImportAsset(CheminControleur, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<AnimatorController>(CheminControleur);
        }

        // Un contrôleur sans aucun état (vidé) est reconstruit DANS le même fichier : les prefabs gardent leur lien vers lui. Les mélanges
        // orphelins qui y traînent sont retirés.
        static void ReparerSiVide(AnimatorController controleur)
        {
            if (controleur.layers.Length > 0 && controleur.layers[0].stateMachine.states.Length > 0) return;
            foreach (var sous in AssetDatabase.LoadAllAssetsAtPath(CheminControleur).OfType<BlendTree>().ToArray())
                AssetDatabase.RemoveObjectFromAsset(sous);
            foreach (var p in controleur.parameters.ToArray()) controleur.RemoveParameter(p);
            if (controleur.layers.Length == 0) controleur.AddLayer("Base Layer");
            RemplirControleur(controleur, ClipsDuFbx());
            Debug.LogWarning($"Joueur : {CheminControleur} était vide (aucun état) : reconstruit dans le même fichier.");
        }

        // L'Animator du prefab JoueurModele (et donc du corps du Joueur, qui en est une instance) joue CE contrôleur.
        static void RebrancherPrefab(AnimatorController controleur)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefab) == null) return;
            var contenu = PrefabUtility.LoadPrefabContents(CheminPrefab);
            try
            {
                var animator = contenu.GetComponentInChildren<Animator>(true);
                if (!animator || animator.runtimeAnimatorController == controleur) return;
                animator.runtimeAnimatorController = controleur;
                PrefabUtility.SaveAsPrefabAsset(contenu, CheminPrefab);
                Debug.Log($"Joueur : le modèle joue maintenant {CheminControleur}.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contenu);
            }
        }

        static void Enregistrer(AnimatorController controleur)
        {
            EditorUtility.SetDirty(controleur);
            foreach (var couche in controleur.layers) EditorUtility.SetDirty(couche.stateMachine);
            AssetDatabase.SaveAssetIfDirty(controleur);
            OublierAnnulations(controleur);
        }

        // AddParameter, AddState, AddTransition… s'inscrivent dans l'historique « Annuler » de l'éditeur. Chez Benjamin, s'accroupir (Ctrl) en
        // avançant (Z en AZERTY) fait Ctrl+Z, qui marche aussi en mode Play : chaque pas accroupi défaisait la construction du contrôleur,
        // jusqu'à le vider (diagnostic du 2026-10-26 : « paramètres=0, 0 clips, accroupi=True »). On efface donc son historique.
        static void OublierAnnulations(AnimatorController controleur)
        {
            foreach (var objet in AssetDatabase.LoadAllAssetsAtPath(CheminControleur))
                if (objet) Undo.ClearUndo(objet);
            Undo.ClearUndo(controleur);
        }

        static void RemplirControleur(AnimatorController controleur, Dictionary<string, AnimationClip> clips)
        {
            var machine = controleur.layers[0].stateMachine;
            int i = 0;
            foreach (var nom in clips.Keys.OrderBy(n => n == "Idle" ? "" : n))
            {
                var etat = machine.AddState(nom, new Vector3(300 + (i % 4) * 230, -200 + (i / 4) * 70, 0));
                etat.motion = clips[nom];
                etat.writeDefaultValues = true;
                if (nom == "Idle") machine.defaultState = etat;
                i++;
            }
            ReglerDeplacement(controleur);
            CompleterAnimations(controleur);
            Enregistrer(controleur);
        }

        // ───── Le déplacement (piloté par CorpsJoueur) ─────
        // Vitesse propre des clips, pied posé (mesurée sous Blender) : les points du mélange sont à ces vitesses, en m/s.
        const float VitesseMarche = 1.53f, VitesseCourse = 3.88f, VitesseRecul = 1.53f, VitessePasDeCote = 0.68f;
        // Jump : les pieds quittent le sol à l'image 15 sur 44 (on y entre là) ; en l'air 0,47 s dans le clip contre ~0,66 s dans le jeu
        // (saut de 1,1 m, gravité 20) : lu à 0,7.
        const float DepartSaut = 14f / 43f, LectureSaut = 0.7f;

        // Paramètres : Avant, Cote (m/s dans le repère du joueur), Accroupi, AuSol, EnLAir (s), Saute (trigger). États : Deplacement (mélange
        // 2D : Idle au centre, Walk_1 et Run_1 devant, Walk_Back derrière, Strafe_L/R sur les côtés ; par défaut), Accroupi (Crouch_idle),
        // Saut (Jump), Chute (Fall). Les états d'un clip seul restent (essais). Relançable : rien n'est refait si « Avant » existe.
        static Dictionary<string, AnimationClip> ClipsDuFbx() => AssetDatabase.LoadAllAssetsAtPath(CheminFbx).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__"))
            .GroupBy(c => NomCourt(c.name)).ToDictionary(g => g.Key, g => g.First());

        public static void ReglerDeplacement(AnimatorController controleur)
        {
            if (controleur.parameters.Any(p => p.name == "Avant")) return;
            var clips = ClipsDuFbx();

            controleur.AddParameter("Avant", AnimatorControllerParameterType.Float);
            controleur.AddParameter("Cote", AnimatorControllerParameterType.Float);
            controleur.AddParameter("Accroupi", AnimatorControllerParameterType.Bool);
            controleur.AddParameter(new AnimatorControllerParameter { name = "AuSol", type = AnimatorControllerParameterType.Bool, defaultBool = true });
            controleur.AddParameter("EnLAir", AnimatorControllerParameterType.Float);
            controleur.AddParameter("Saute", AnimatorControllerParameterType.Trigger);

            var machine = controleur.layers[0].stateMachine;
            var deplacement = controleur.CreateBlendTreeInController("Deplacement", out var arbre, 0);
            deplacement.writeDefaultValues = true;
            arbre.blendType = BlendTreeType.FreeformDirectional2D;
            arbre.blendParameter = "Cote";
            arbre.blendParameterY = "Avant";
            arbre.useAutomaticThresholds = false;
            arbre.AddChild(clips["Idle"], Vector2.zero);
            arbre.AddChild(clips["Walk_1"], new Vector2(0f, VitesseMarche));
            arbre.AddChild(clips["Run_1"], new Vector2(0f, VitesseCourse));
            arbre.AddChild(clips["Walk_Back"], new Vector2(0f, -VitesseRecul));
            arbre.AddChild(clips["Strafe_L"], new Vector2(-VitessePasDeCote, 0f));
            arbre.AddChild(clips["Strafe_R"], new Vector2(VitessePasDeCote, 0f));
            machine.defaultState = deplacement;

            AnimatorState Etat(string nom, string clip, float x, float y)
            {
                var etat = machine.AddState(nom, new Vector3(x, y, 0));
                etat.motion = clips[clip];
                etat.writeDefaultValues = true;
                return etat;
            }
            var accroupi = Etat("Accroupi", "Crouch_idle", -250, 300);
            var saut = Etat("Saut", "Jump", 250, 300);
            saut.speed = LectureSaut;
            var chute = Etat("Chute", "Fall", 0, 420);

            AnimatorStateTransition Vers(AnimatorState de, AnimatorState vers, float fondu, params (string p, AnimatorConditionMode m, float s)[] conditions)
            {
                var t = de.AddTransition(vers);
                t.hasExitTime = false;
                t.hasFixedDuration = true;
                t.duration = fondu;
                foreach (var c in conditions) t.AddCondition(c.m, c.s, c.p);
                return t;
            }
            var enLAirLongtemps = ("EnLAir", AnimatorConditionMode.Greater, 0.25f);
            var auSol = ("AuSol", AnimatorConditionMode.If, 0f);
            Vers(deplacement, accroupi, 0.2f, ("Accroupi", AnimatorConditionMode.If, 0f));
            Vers(accroupi, deplacement, 0.2f, ("Accroupi", AnimatorConditionMode.IfNot, 0f));
            Vers(deplacement, saut, 0.05f, ("Saute", AnimatorConditionMode.If, 0f)).offset = DepartSaut;
            Vers(deplacement, chute, 0.2f, enLAirLongtemps);
            Vers(accroupi, chute, 0.2f, enLAirLongtemps);
            Vers(saut, deplacement, 0.1f, auSol);
            var sautLong = Vers(saut, chute, 0.2f, ("AuSol", AnimatorConditionMode.IfNot, 0f));
            sautLong.hasExitTime = true;
            sautLong.exitTime = 0.68f;   // image 30 : le clip se prépare à retoucher le sol, on est encore en l'air
            Vers(chute, deplacement, 0.1f, auSol);
            Enregistrer(controleur);
            Debug.Log("Joueur : contrôleur complété (déplacement, accroupi, saut, chute).");
        }

        // Clips ajoutés le 2026-10-26 pour la vitesse du jeu (marche à 3 m/s) et l'accroupi bas (caméra à 0,90 m) : la course de côté
        // (Strafe_Run_L/R) et arrière (Run_Back) rejoignent le mélange Deplacement, à la vitesse de Run_1 ; l'état Accroupi devient un mélange
        // (Crouch_Low au centre, Crouch_Walk devant et derrière, Crouch_Strafe sur les côtés). Relançable : ce qui est déjà là n'est pas refait.
        const float VitesseAccroupi = 1.36f, VitesseAccroupiCote = 0.99f;
        // Les courses sont posées dans le mélange à 2,5 m/s (pas à leur vitesse propre, 3,88) : à la marche du jeu (3 m/s) on joue la course
        // PURE, ralentie, plutôt qu'un mélange de deux façons de marcher qui fait glisser les pieds (mesuré au banc : pas de côté 1,64 m/s de
        // glissement mélangé). Même valeur que `seuilCourse` de CorpsJoueur.
        // 2026-10-26 (Benjamin : « on a l'impression qu'il court ») : la marche passe à 1,8 m/s et la course pure à 4 m/s (à 2,5, la marche à 1,8
        // contenait 28 % de course). Ancienne valeur, remplacée dans un contrôleur qui l'a encore : 2,5.
        const float SeuilCourse = 4f, AncienSeuilCourse = 2.5f;

        public static void CompleterAnimations(AnimatorController controleur)
        {
            var clips = ClipsDuFbx();
            var machine = controleur.layers[0].stateMachine;
            AnimatorState Etat(string nom) => machine.states.Select(e => e.state).FirstOrDefault(s => s.name == nom);
            bool change = false;

            if (Etat("Deplacement")?.motion is BlendTree arbre)
            {
                void Ajouter(string nom, Vector2 point)
                {
                    if (!clips.TryGetValue(nom, out var clip) || arbre.children.Any(e => e.motion == clip)) return;
                    arbre.AddChild(clip, point);
                    change = true;
                }
                Ajouter("Strafe_Run_L", new Vector2(-SeuilCourse, 0f));
                Ajouter("Strafe_Run_R", new Vector2(SeuilCourse, 0f));
                Ajouter("Run_Back", new Vector2(0f, -SeuilCourse));
                // Les courses posées à leur vitesse propre (3,88) ou à l'ancien seuil (2,5) : ramenées au seuil (une position changée à la main
                // est laissée).
                var enfants = arbre.children;
                string[] courses = { "Run_1", "Run_Back", "Strafe_Run_L", "Strafe_Run_R" };
                for (int i = 0; i < enfants.Length; i++)
                {
                    if (!courses.Any(n => enfants[i].motion == clips.GetValueOrDefault(n))) continue;
                    float r = enfants[i].position.magnitude;
                    if (!Mathf.Approximately(r, VitesseCourse) && !Mathf.Approximately(r, AncienSeuilCourse)) continue;
                    enfants[i].position = enfants[i].position.normalized * SeuilCourse;
                    change = true;
                }
                if (change) arbre.children = enfants;
                if (change) EditorUtility.SetDirty(arbre);
            }

            var accroupi = Etat("Accroupi");
            string[] accroupis = { "Crouch_Low", "Crouch_Walk", "Crouch_Walk_Back", "Crouch_Strafe_L", "Crouch_Strafe_R" };
            if (accroupi && !(accroupi.motion is BlendTree) && accroupis.All(clips.ContainsKey))
            {
                var melange = new BlendTree
                {
                    name = "Accroupi", blendType = BlendTreeType.FreeformDirectional2D, blendParameter = "Cote", blendParameterY = "Avant",
                    useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy,
                };
                AssetDatabase.AddObjectToAsset(melange, controleur);
                melange.AddChild(clips["Crouch_Low"], Vector2.zero);
                melange.AddChild(clips["Crouch_Walk"], new Vector2(0f, VitesseAccroupi));
                melange.AddChild(clips["Crouch_Walk_Back"], new Vector2(0f, -VitesseAccroupi));
                melange.AddChild(clips["Crouch_Strafe_L"], new Vector2(-VitesseAccroupiCote, 0f));
                melange.AddChild(clips["Crouch_Strafe_R"], new Vector2(VitesseAccroupiCote, 0f));
                accroupi.motion = melange;
                change = true;
            }
            if (change) Enregistrer(controleur);
        }

        static void CreerPrefab(AnimatorController controleur)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefab) != null) return;   // jamais écrasé : ses réglages sont à Benjamin
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(CheminFbx);
            var racine = new GameObject("JoueurModele");
            try
            {
                var modele = (GameObject)PrefabUtility.InstantiatePrefab(fbx, racine.transform);
                modele.name = "Modele";
                modele.transform.localPosition = Vector3.zero;
                modele.transform.localRotation = Quaternion.identity;

                var animator = modele.GetComponent<Animator>();
                if (animator == null) animator = modele.AddComponent<Animator>();
                animator.runtimeAnimatorController = controleur;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                // Il doit regarder vers +Z (comme le Joueur et LookRotation) : le bout du pied est devant la cheville.
                var pied = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                var orteils = animator.GetBoneTransform(HumanBodyBones.LeftToes);
                if (pied && orteils && racine.transform.InverseTransformPoint(orteils.position).z < racine.transform.InverseTransformPoint(pied.position).z)
                {
                    modele.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    Debug.Log("Joueur : modèle retourné de 180° (il regardait vers -Z).");
                }

                // Un bras levé ou un saut sort de la boîte du maillage au repos : on l'élargit pour qu'il ne disparaisse pas de l'écran.
                foreach (var rendu in modele.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var boite = rendu.localBounds;
                    boite.extents += Vector3.one * 0.3f;
                    rendu.localBounds = boite;
                }

                PrefabUtility.SaveAsPrefabAsset(racine, CheminPrefab);
            }
            finally
            {
                Object.DestroyImmediate(racine);
            }
        }
    }
}
