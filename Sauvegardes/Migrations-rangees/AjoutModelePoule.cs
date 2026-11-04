using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer : si le modèle est déjà dans le prefab, rien n'est touché) : le prefab Animaux/Poule,
    // fait de cubes, reçoit le modèle animé de Modeles/Poule.
    //  - Les cubes (Corps, Pattes, Queue, Tete) ne sont pas détruits : ils sont rangés, cachés, sous « Ancien modele (cubes) »
    //    (réactiver ce nœud et supprimer « Modele » pour revenir en arrière). Le champ « Tete » du script Poule continue de
    //    pointer la tête cachée : elle plonge dans le vide, sans effet.
    //  - « Modele » : le FBX (pivot au sol, échelle 0,5 : 0,98 m dans Blender -> une poule de ~0,5 m, comme les cubes), le
    //    matériau URP PouleModele (la texture Poule_Couleur) sur son maillage, et l'Animator branché sur Poule.controller.
    //    Il regarde vers +Z (le bec des cubes) : le sens est détecté sur les os « head » et « tail » et corrigé au besoin.
    //  - PouleAnimation sur la racine : envoie Vitesse et Mange à l'Animator d'après ce que fait le script Poule.
    // Demande que « Poule : régler le contrôleur d'animation » soit passé avant. Lancée seule une fois (une fois par
    // machine : si on retire le modèle à la main ensuite, elle ne le remet pas ; la relancer depuis le menu le remet).
    public static partial class ConstructeurScene
    {
        const string CheminModelePoule = "Assets/Ranch/Modeles/Poule/Poule.fbx";
        const string CheminTexturePoule = "Assets/Ranch/Modeles/Poule/Poule_Couleur.png";
        const string CheminControleurPoule = "Assets/Ranch/Modeles/Poule/Poule.controller";
        const float EchelleModelePoule = 0.5f;

        static string CleModelePouleFait => "Ranch.ModelePouleFait." + Application.dataPath.GetHashCode();

        [InitializeOnLoadMethod]
        static void LancerModelePouleSiPret()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorPrefs.GetBool(CleModelePouleFait, false)) return;
                var controleur = AssetDatabase.LoadAssetAtPath<AnimatorController>(CheminControleurPoule);
                if (!TrouverPrefab("Poule") || controleur == null || controleur.parameters.All(p => p.name != "Vitesse")) return;
                MettreModeleAnimeDansLaPoule();
            };
        }

        [MenuItem("Ranch/Migrations/Poule : mettre le modèle animé dans le prefab")]
        public static void MettreModeleAnimeDansLaPoule()
        {
            var prefab = TrouverPrefab("Poule");
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(CheminModelePoule);
            var controleur = AssetDatabase.LoadAssetAtPath<AnimatorController>(CheminControleurPoule);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(CheminTexturePoule);
            if (!prefab || !fbx || !controleur || !texture)
            {
                Debug.LogError("Ranch : modèle de la poule impossible : il manque le prefab Animaux/Poule, Modeles/Poule/Poule.fbx, " +
                               "Poule.controller ou Poule_Couleur.png.");
                return;
            }
            if (controleur.parameters.All(p => p.name != "Vitesse"))
            {
                Debug.LogError("Ranch : le contrôleur Poule.controller est vide : lance d'abord « Ranch > Migrations > Poule : régler le contrôleur d'animation ».");
                return;
            }

            // Un matériau URP/Lit, enregistré comme asset : le prefab le garde. Blanc : la couleur vient de la texture
            // (et la détresse, qui rougit la bête par _BaseColor, la teinte par-dessus).
            var materiau = Materiau("PouleModele", Color.white);
            if (materiau.HasProperty("_BaseMap")) materiau.SetTexture("_BaseMap", texture);
            if (materiau.HasProperty("_Smoothness")) materiau.SetFloat("_Smoothness", 0f);
            EditorUtility.SetDirty(materiau);

            string resultat = "rien";
            ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
            {
                if (contenu.transform.Find("Modele"))
                {
                    resultat = "le modèle est déjà dans le prefab, rien n'est touché";
                    return false;
                }

                // 1. Les cubes d'avant : rangés et cachés, pas détruits.
                var noms = new[] { "Corps", "Patte", "Queue", "Tete" };
                var anciens = contenu.transform.Cast<Transform>().Where(t => noms.Contains(t.name)).ToList();
                var rangement = Vide("Ancien modele (cubes)", contenu.transform, Vector3.zero);
                foreach (var ancien in anciens) ancien.SetParent(rangement, false);
                rangement.gameObject.SetActive(false);

                // 2. Le modèle animé, pivot au sol.
                var modele = (GameObject)PrefabUtility.InstantiatePrefab(fbx, contenu.transform);
                modele.name = "Modele";
                modele.transform.localPosition = Vector3.zero;
                modele.transform.localRotation = Quaternion.identity;
                modele.transform.localScale = Vector3.one * EchelleModelePoule;

                // Le bec doit regarder vers +Z (comme les cubes, et comme Regarder / LookRotation) : sinon, demi-tour.
                var os = modele.GetComponentsInChildren<Transform>(true);
                var tete = os.FirstOrDefault(t => t.name == "head");
                var queue = os.FirstOrDefault(t => t.name == "tail");
                string sens = "os head/tail introuvables : sens non vérifié";
                if (tete && queue)
                {
                    Vector3 devant = contenu.transform.InverseTransformPoint(tete.position) - contenu.transform.InverseTransformPoint(queue.position);
                    if (devant.z < 0f)
                    {
                        modele.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                        sens = "retourné de 180° (il regardait vers -Z)";
                    }
                    else sens = "regarde déjà vers +Z";
                }

                // 3. Matériau et animation.
                foreach (var rendu in modele.GetComponentsInChildren<SkinnedMeshRenderer>(true)) rendu.sharedMaterial = materiau;
                var animator = modele.GetComponent<Animator>();
                if (!animator) animator = modele.AddComponent<Animator>();
                animator.runtimeAnimatorController = controleur;
                animator.applyRootMotion = false;

                // 4. Ce qui pilote l'Animator d'après le script Poule.
                var pilote = contenu.GetComponent<PouleAnimation>();
                if (!pilote) pilote = contenu.AddComponent<PouleAnimation>();
                Lier(pilote, "animator", animator);

                resultat = $"modèle posé (échelle {EchelleModelePoule}, {sens})";
                return true;
            });

            AssetDatabase.SaveAssets();
            EditorPrefs.SetBool(CleModelePouleFait, true);
            Debug.Log($"Ranch : poule : {resultat}. Cubes d'avant cachés sous « Ancien modele (cubes) ».");
        }
    }
}
