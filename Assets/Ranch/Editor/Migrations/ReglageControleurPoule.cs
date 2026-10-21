using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer : ce qui est déjà réglé est laissé tel quel) : règle l'import de
    // Modeles/Poule/Poule.fbx puis complète Modeles/Poule/Poule.controller. Le fichier garde son identité, et les états
    // déjà posés dans le contrôleur (un clip glissé dedans) sont réutilisés, pas refaits : on y ajoute les paramètres,
    // les transitions et les noms. Un clip qui n'a pas encore d'état reçoit le sien.
    //  - Import : boucle sur hen_idle / hen_walk / hen_eat, pas de compression des animations (les coups de tête secs
    //    restent secs), normales importées (facettes plates). Les clips ne sont PAS renommés : leur identifiant dépend
    //    de leur nom, renommer casserait les contrôleurs qui s'y réfèrent.
    //  - Contrôleur : paramètres Vitesse et HauteurRepas (float), Mange (bool) ; états Repos (par défaut), Marche, Manger
    //    (un mélange : geste du sol à HauteurRepas 0, geste dans un bac à 0,15) ; les deux clips de raccord de la marche
    //    (hen_idle_to_walk, hen_walk_to_idle) sont des états qui s'enchaînent seuls et retombent exactement sur la première
    //    image de l'état suivant. Manger se fait par un fondu de 0,25 s (les clips hen_idle_to_eat / hen_eat_to_idle, faits
    //    pour le geste du sol, ne sont plus utilisés).
    //  Marche : Vitesse > 0,1. Arrêt : Vitesse < 0,1 (ou Mange). Manger : Mange vrai, immobile.
    // Lancée seule une fois si le contrôleur n'a pas encore ses paramètres (au premier chargement des scripts).
    public static class ReglageControleurPoule
    {
        const string CheminFbx = "Assets/Ranch/Modeles/Poule/Poule.fbx";
        const string CheminControleur = "Assets/Ranch/Modeles/Poule/Poule.controller";
        const float SeuilVitesse = 0.1f;
        const float FonduEntree = 0.1f;   // secondes de fondu entre l'état courant (n'importe quelle phase) et le clip de raccord
        const float HauteurBac = 0.15f;   // hauteur du bec (m, poule adulte) dans le clip hen_eat_raised

        static readonly string[] ObsoletesEtats = { "Repos vers Manger", "Manger vers Repos", "Manger en hauteur" };

        static readonly string[] ClipsEnBoucle = { "hen_idle", "hen_walk", "hen_eat", "hen_eat_raised" };
        static readonly string[] ClipsAttendus =
        {
            "hen_idle", "hen_walk", "hen_eat", "hen_eat_raised",
            "hen_idle_to_walk", "hen_walk_to_idle", "hen_idle_to_eat", "hen_eat_to_idle",
        };

        // « hen_armature|hen_walk » -> « hen_walk »
        static string NomCourt(string nom) => nom.Contains("|") ? nom.Substring(nom.LastIndexOf('|') + 1) : nom;

        [InitializeOnLoadMethod]
        static void LancerSiIncomplet()
        {
            EditorApplication.delayCall += () =>
            {
                if (!System.IO.File.Exists(CheminFbx)) return;
                var controleur = AssetDatabase.LoadAssetAtPath<AnimatorController>(CheminControleur);
                if (controleur != null && ABesoinDeReglage(controleur)) Regler();
            };
        }

        // Pas encore réglé (paramètre manquant), un état sans clip, ou des clips en double dans l'import du FBX.
        static bool ABesoinDeReglage(AnimatorController controleur)
        {
            if (!controleur.parameters.Any(p => p.name == "HauteurRepas")) return true;
            if (controleur.layers.Length == 0) return true;
            if (controleur.layers[0].stateMachine.states.Any(e => e.state.motion == null)) return true;
            var importeur = AssetImporter.GetAtPath(CheminFbx) as ModelImporter;
            return importeur != null && importeur.clipAnimations.Length != importeur.defaultClipAnimations.Length;
        }

        [MenuItem("Ranch/Migrations/Poule : régler le contrôleur d'animation")]
        public static void Regler()
        {
            var clips = ReglerImport();
            if (clips == null) return;
            ConstruireControleur(clips);
        }

        // Règle l'importeur du FBX et rend les clips par leur nom court. Null si quelque chose manque.
        static Dictionary<string, AnimationClip> ReglerImport()
        {
            var importeur = AssetImporter.GetAtPath(CheminFbx) as ModelImporter;
            if (importeur == null)
            {
                Debug.LogError($"Poule : {CheminFbx} introuvable.");
                return null;
            }
            importeur.animationType = ModelImporterAnimationType.Generic;
            importeur.importNormals = ModelImporterNormals.Import;
            importeur.animationCompression = ModelImporterAnimationCompression.Off;

            // Un clip par prise du FBX, avec le nom de la prise (« hen_armature|hen_walk ») : l'identifiant d'un clip dépend de
            // son nom, le renommer casse les contrôleurs. Les réglages déjà posés sur une prise sont gardés ; une prise
            // neuve (un clip exporté depuis Blender) est ajoutée ; un doublon ou un clip qui n'existe plus est retiré.
            var deja = importeur.clipAnimations;
            var actuels = new List<ModelImporterClipAnimation>();
            foreach (var parDefaut in importeur.defaultClipAnimations)
            {
                var clip = deja.FirstOrDefault(c => c.takeName == parDefaut.takeName && c.name == parDefaut.name)
                           ?? deja.FirstOrDefault(c => c.takeName == parDefaut.takeName)
                           ?? parDefaut;
                clip.name = parDefaut.name;
                actuels.Add(clip);
            }
            var regles = new List<ModelImporterClipAnimation>();
            foreach (var clip in actuels)
            {
                bool boucle = ClipsEnBoucle.Contains(NomCourt(clip.name));
                clip.loopTime = boucle;
                clip.loopPose = boucle;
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
                Debug.LogError($"Poule : clips introuvables dans le FBX : {string.Join(", ", manquants)}. Trouvés : {string.Join(", ", clips.Keys)}.");
                return null;
            }
            return clips;
        }

        static void ConstruireControleur(Dictionary<string, AnimationClip> clips)
        {
            var controleur = AssetDatabase.LoadAssetAtPath<AnimatorController>(CheminControleur);
            if (controleur == null) controleur = AnimatorController.CreateAnimatorControllerAtPath(CheminControleur);

            // Paramètres : on ajoute ceux qui manquent (avec le bon type), on ne touche pas aux autres.
            void Parametre(string nom, AnimatorControllerParameterType type)
            {
                var existant = controleur.parameters.FirstOrDefault(p => p.name == nom);
                if (existant != null && existant.type == type) return;
                if (existant != null) controleur.RemoveParameter(existant);
                controleur.AddParameter(nom, type);
            }
            Parametre("Vitesse", AnimatorControllerParameterType.Float);
            Parametre("Mange", AnimatorControllerParameterType.Bool);
            // Hauteur (m, ramenée à une poule adulte) du point picoré : 0 au sol, ~0,15 dans un bac. Elle fait mélanger au
            // contrôleur le geste du sol et celui du bac.
            Parametre("HauteurRepas", AnimatorControllerParameterType.Float);

            if (controleur.layers.Length == 0) controleur.AddLayer("Base Layer");
            var machine = controleur.layers[0].stateMachine;

            // Un état dont le clip n'existe plus (clip renommé ou retiré du FBX) est retiré : on le refait avec le bon clip.
            foreach (var cas in machine.states.ToArray())
                if (cas.state.motion == null) machine.RemoveState(cas.state);

            // Les états des versions d'avant : Manger est maintenant un seul état (mélange sol / bac), sans clips de raccord.
            foreach (var cas in machine.states.Where(e => ObsoletesEtats.Contains(e.state.name)).ToArray())
                machine.RemoveState(cas.state);

            // Un état par clip : celui qui existe déjà (clip glissé dans le contrôleur), sinon un nouveau.
            AnimatorState Etat(string nom, string clip, float x, float y)
            {
                var etat = machine.states.Select(e => e.state).FirstOrDefault(s => s.motion == clips[clip]);
                if (etat == null) etat = machine.AddState(nom, new Vector3(x, y, 0));
                else
                {
                    // Position posée sur l'état existant : on retire et on remet pour la fixer (l'API n'a pas de setter direct).
                    var cases = machine.states;
                    for (int i = 0; i < cases.Length; i++)
                        if (cases[i].state == etat) cases[i].position = new Vector3(x, y, 0);
                    machine.states = cases;
                }
                etat.name = nom;
                etat.motion = clips[clip];
                etat.writeDefaultValues = true;
                foreach (var t in etat.transitions.ToArray()) etat.RemoveTransition(t);   // on refait ses transitions
                return etat;
            }

            var repos = Etat("Repos", "hen_idle", 260, 0);
            var marche = Etat("Marche", "hen_walk", 760, -160);
            var reposVersMarche = Etat("Repos vers Marche", "hen_idle_to_walk", 510, -160);
            var marcheVersRepos = Etat("Marche vers Repos", "hen_walk_to_idle", 510, -300);

            // Manger : un mélange (arbre 1D sur HauteurRepas) du geste du sol (0) et du geste dans un bac (0,15). Les deux
            // clips ont la même durée et les mêmes coups de bec : ils restent synchrones. Un état déjà posé par ce nom, ou
            // portant le clip du sol, est réutilisé.
            AnimatorState EtatManger(float x, float y)
            {
                var etat = machine.states.Select(e => e.state).FirstOrDefault(s => s.name == "Manger")
                           ?? machine.states.Select(e => e.state).FirstOrDefault(s => s.motion == clips["hen_eat"]);
                if (etat == null) etat = machine.AddState("Manger", new Vector3(x, y, 0));
                else
                {
                    var cases = machine.states;
                    for (int i = 0; i < cases.Length; i++)
                        if (cases[i].state == etat) cases[i].position = new Vector3(x, y, 0);
                    machine.states = cases;
                }
                etat.name = "Manger";
                etat.writeDefaultValues = true;
                foreach (var t in etat.transitions.ToArray()) etat.RemoveTransition(t);
                var arbre = etat.motion as BlendTree;
                if (arbre == null)
                {
                    arbre = new BlendTree { name = "Manger" };
                    AssetDatabase.AddObjectToAsset(arbre, controleur);
                    etat.motion = arbre;
                }
                arbre.blendType = BlendTreeType.Simple1D;
                arbre.blendParameter = "HauteurRepas";
                arbre.useAutomaticThresholds = false;
                while (arbre.children.Length > 0) arbre.RemoveChild(0);
                arbre.AddChild(clips["hen_eat"], 0f);
                arbre.AddChild(clips["hen_eat_raised"], HauteurBac);
                return etat;
            }
            var manger = EtatManger(760, 160);
            machine.defaultState = repos;

            // Un fondu court depuis l'état courant (qui peut être à n'importe quelle phase), ou une sortie automatique à la
            // fin d'un clip de raccord (sans fondu : il retombe pile sur la première image de l'état suivant).
            AnimatorStateTransition Fondu(AnimatorState de, AnimatorState vers, float duree = FonduEntree)
            {
                var t = de.AddTransition(vers);
                t.hasExitTime = false;
                t.hasFixedDuration = true;
                t.duration = duree;
                t.offset = 0f;
                return t;
            }
            void Suite(AnimatorState de, AnimatorState vers)
            {
                var t = de.AddTransition(vers);
                t.hasExitTime = true;
                t.exitTime = 1f;
                t.hasFixedDuration = true;
                t.duration = 0f;
                t.offset = 0f;
            }

            var versMarche = Fondu(repos, reposVersMarche);
            versMarche.AddCondition(AnimatorConditionMode.Greater, SeuilVitesse, "Vitesse");
            versMarche.AddCondition(AnimatorConditionMode.IfNot, 0, "Mange");
            Suite(reposVersMarche, marche);

            var arret = Fondu(marche, marcheVersRepos);
            arret.AddCondition(AnimatorConditionMode.Less, SeuilVitesse, "Vitesse");
            var arretPourManger = Fondu(marche, marcheVersRepos);
            arretPourManger.AddCondition(AnimatorConditionMode.If, 0, "Mange");
            Suite(marcheVersRepos, repos);

            // Manger : un fondu un peu plus long (la posture courbée est loin du repos), dans les deux sens.
            var versManger = Fondu(repos, manger, 0.25f);
            versManger.AddCondition(AnimatorConditionMode.If, 0, "Mange");
            var finManger = Fondu(manger, repos, 0.25f);
            finManger.AddCondition(AnimatorConditionMode.IfNot, 0, "Mange");

            // L'ancien paramètre MangeEnHauteur n'est plus lu par personne.
            var ancienParametre = controleur.parameters.FirstOrDefault(p => p.name == "MangeEnHauteur");
            if (ancienParametre != null) controleur.RemoveParameter(ancienParametre);

            EditorUtility.SetDirty(controleur);
            AssetDatabase.SaveAssets();
            Debug.Log("Poule : contrôleur réglé (Vitesse, Mange, HauteurRepas ; Repos, Marche, Manger = mélange sol / bac). Import du FBX : boucles, sans compression.");
        }
    }
}
