using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (2026-12-09, optimisation validée par Benjamin, point 13 : « l'occlusion n'est pas calculée : ce qui est caché derrière un
    // bâtiment est quand même dessiné »). Sur la scène ouverte (la carte principale, puis la carte de debug) :
    // 1. une copie de la scène part dans Sauvegardes/ ;
    // 2. les objets FIXES sont marqués « Occludee Static » (cachables) et, parmi eux, les gros objets opaques « Occluder Static » (ceux
    //    qui cachent : murs, bâtiments, rochers) ; le relief aussi cache (les collines) ;
    //    ne sont JAMAIS marqués : ce qui bouge ou s'ouvre (portes, barrières, fenêtres, pièces de véhicules, objets qu'on prend ou qu'on
    //    déplace, bêtes, PNJ, tout ce qui a un Rigidbody ou un Animator), les maillages animés, les interfaces ; ni le verre (transparent) ;
    // 3. Unity calcule l'occlusion en arrière-plan (l'éditeur reste utilisable ; plusieurs minutes sur la carte) ; à la fin, la scène est
    //    enregistrée et le bilan écrit dans Logs/Tests/occlusion.txt.
    // Rien ne change à l'image : un objet n'est plus dessiné que s'il est entièrement caché. Les objets qui bougent sont cachés aussi
    // (Unity les teste contre les murs calculés), sans être marqués.
    // « Occlusion : retirer » efface le calcul (les marques restent, sans effet sans calcul) ; la copie de la scène permet de tout reprendre.
    public static class OcclusionCarte
    {
        const string Journal = "Logs/Tests/occlusion.txt";
        // Un objet qui cache : au moins deux côtés de cette taille (un mur, un bâtiment ; pas une clôture ni un poteau).
        const float CoteOccultant = 3f;

        static string bilan;
        static double debut;

        [OutilRanch("Ranch/Migrations/Occlusion : marquer et calculer (scène ouverte)")]
        static void Calculer()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Ranch : occlusion : sors du Play d'abord."); return; }
            if (StaticOcclusionCulling.isRunning) { Debug.Log("Ranch : occlusion : un calcul est déjà en cours."); return; }
            var scene = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path)) { Debug.LogWarning("Ranch : occlusion : la scène ouverte n'est pas enregistrée."); return; }
            if (!EditorUtility.DisplayDialog("Occlusion",
                    $"Marquer les objets fixes de « {scene.name} » et calculer l'occlusion ?\n\nUne copie de la scène est faite avant. " +
                    "Le calcul tourne en arrière-plan (plusieurs minutes) ; la scène est enregistrée à la fin.", "Lancer", "Annuler"))
                return;
            if (scene.isDirty) EditorSceneManager.SaveScene(scene);
            string copie = SauvegardeAvant.Faire("Occlusion", scene.path);

            int occultants = 0, cachables = 0, refuses = 0, terrains = 0;
            foreach (var racine in scene.GetRootGameObjects())
            {
                foreach (var r in racine.GetComponentsInChildren<MeshRenderer>(false))
                {
                    if (!r.enabled || Bouge(r.transform)) { refuses++; continue; }
                    var drapeaux = GameObjectUtility.GetStaticEditorFlags(r.gameObject);
                    var voulus = drapeaux | StaticEditorFlags.OccludeeStatic;
                    if (Occultant(r)) { voulus |= StaticEditorFlags.OccluderStatic; occultants++; }
                    cachables++;
                    if (voulus != drapeaux) GameObjectUtility.SetStaticEditorFlags(r.gameObject, voulus);
                }
                foreach (var t in racine.GetComponentsInChildren<Terrain>(false))
                {
                    var drapeaux = GameObjectUtility.GetStaticEditorFlags(t.gameObject);
                    var voulus = drapeaux | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;
                    if (voulus != drapeaux) GameObjectUtility.SetStaticEditorFlags(t.gameObject, voulus);
                    terrains++;
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            // Une grande carte ouverte : des cellules un peu plus grosses que les valeurs de Unity (5 m ; trous de 0,25 m), sinon le calcul
            // dure des heures pour un gain nul (un objet de moins de 10 m ne cache presque rien à l'échelle de la vallée).
            StaticOcclusionCulling.smallestOccluder = 10f;
            StaticOcclusionCulling.smallestHole = 0.5f;
            StaticOcclusionCulling.backfaceThreshold = 100f;

            bilan = $"Scène : {scene.path}\nCopie d'avant : {copie}\n" +
                    $"Objets fixes marqués cachables : {cachables} (dont {occultants} qui cachent) ; relief : {terrains} terrain(s) ; " +
                    $"laissés tels quels (bougent, s'ouvrent, animés, interfaces) : {refuses}\n" +
                    $"Réglages : plus petit objet qui cache {StaticOcclusionCulling.smallestOccluder} m, plus petit trou {StaticOcclusionCulling.smallestHole} m\n";
            debut = EditorApplication.timeSinceStartup;
            if (!StaticOcclusionCulling.GenerateInBackground())
            {
                Debug.LogError("Ranch : occlusion : Unity a refusé de lancer le calcul.");
                return;
            }
            EditorApplication.update -= Suivre;
            EditorApplication.update += Suivre;
            Debug.Log($"Ranch : occlusion : {cachables} objets fixes marqués ({occultants} qui cachent) ; calcul lancé en arrière-plan. Copie : {copie}");
        }

        static void Suivre()
        {
            if (StaticOcclusionCulling.isRunning) return;
            EditorApplication.update -= Suivre;
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            float minutes = (float)((EditorApplication.timeSinceStartup - debut) / 60.0);
            var t = new StringBuilder();
            t.AppendLine($"Occlusion calculée : {System.DateTime.Now:yyyy-MM-dd HH:mm:ss} ({minutes:0.0} min)");
            t.Append(bilan);
            t.AppendLine($"Taille des données : {StaticOcclusionCulling.umbraDataSize / 1024f / 1024f:0.0} Mo");
            Directory.CreateDirectory(Path.GetDirectoryName(Journal));
            File.WriteAllText(Journal, t.ToString(), Encoding.UTF8);
            Debug.Log($"Ranch : occlusion calculée en {minutes:0.0} min, scène enregistrée ; {Journal}");
        }

        [OutilRanch("Ranch/Migrations/Occlusion : retirer le calcul (scène ouverte)")]
        static void Retirer()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || StaticOcclusionCulling.isRunning) return;
            StaticOcclusionCulling.Clear();
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Ranch : occlusion retirée de la scène ouverte (les objets ne sont plus cachés par le calcul).");
        }

        // Ce qui bouge, s'ouvre, se prend ou vit : jamais marqué fixe.
        static bool Bouge(Transform t)
        {
            if (t.GetComponentInParent<Rigidbody>(true) || t.GetComponentInParent<Animator>(true) || t.GetComponentInParent<Animation>(true)) return true;
            if (t.GetComponentInParent<Canvas>(true)) return true;
            return t.GetComponentInParent<Porte>(true) || t.GetComponentInParent<PorteMaison>(true) || t.GetComponentInParent<PorteBox>(true)
                || t.GetComponentInParent<FenetreGuillotine>(true) || t.GetComponentInParent<Barriere>(true) || t.GetComponentInParent<PieceOuvrante>(true)
                || t.GetComponentInParent<Deplacable>(true) || t.GetComponentInParent<Vehicule>(true) || t.GetComponentInParent<Animal>(true)
                || t.GetComponentInParent<ObjetTenu>(true) || t.GetComponentInParent<ObjetTransportable>(true)
                || t.GetComponentInParent<CorpsPnj>(true);
        }

        // Un objet qui cache : opaque partout, assez grand sur deux côtés.
        static bool Occultant(MeshRenderer r)
        {
            foreach (var m in r.sharedMaterials)
                if (!m || m.renderQueue >= 2450) return false;
            var taille = r.bounds.size;
            int grands = (taille.x >= CoteOccultant ? 1 : 0) + (taille.y >= CoteOccultant ? 1 : 0) + (taille.z >= CoteOccultant ? 1 : 0);
            return grands >= 2;
        }
    }
}
